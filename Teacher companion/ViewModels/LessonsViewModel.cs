using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using Microsoft.EntityFrameworkCore;
using PDFiumCore;
using SkiaSharp;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    #region Curriculum Node
    public partial class CurriculumNodeViewModel : ObservableObject
    {
        public string Title { get; set; } = string.Empty;
        public int SessionId { get; set; }
        public bool IsSession => SessionId > 0;
        public ObservableCollection<CurriculumNodeViewModel> Children { get; set; } = new();
    }
    #endregion

    public partial class LessonsViewModel : ViewModelBase
    {
        #region Fields
        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;
        private readonly PdfPrinterService _pdfService = new();

        private static bool _vlcInitialized = false;
        private readonly LibVLC _libVlc;
        private readonly MediaPlayer _mediaPlayer;
        private readonly DispatcherTimer _uiSyncTimer;

        private int _selectedSessionId = -1;
        private bool _isUpdatingFromTimer = false;
        private ProjectionWindow? _activeProjectionWindow;

        private FpdfDocumentT? _cardPdfDocument;
        private FpdfDocumentT? _worksheetPdfDocument;
        #endregion

        #region Properties

        #region Drawer & Navigation
        [ObservableProperty]
        private bool _isDrawerOpen = false;

        [ObservableProperty]
        private string _activeLessonBreadcrumb = "Select a session from the curriculum drawer";

        [ObservableProperty]
        private CurriculumNodeViewModel? _selectedCurriculumNode;

        [ObservableProperty]
        private ObservableCollection<CurriculumNodeViewModel> _curriculumNodes = new();

        [ObservableProperty]
        private string _currentGrade = "3AP";
        #endregion

        #region Tab State
        [ObservableProperty]
        private int _activeTabIndex = 0;

        [ObservableProperty]
        private string _targetVocabulary = string.Empty;

        [ObservableProperty]
        private string _targetStructures = string.Empty;

        [ObservableProperty]
        private bool _showWorksheetAnswers = false;
        #endregion

        #region Unified PDF Viewer State & Controls
        [ObservableProperty]
        private string _activeCardPdfPath = string.Empty;

        [ObservableProperty]
        private string _activeCardTitle = "Official Teaching Card";

        [ObservableProperty]
        private Bitmap? _currentPdfPageImage;

        [ObservableProperty]
        private int _currentPdfPage = 1;

        [ObservableProperty]
        private int _totalPdfPages = 1;

        [ObservableProperty]
        private bool _canGoToPreviousPdfPage;

        [ObservableProperty]
        private bool _canGoToNextPdfPage;

        [ObservableProperty]
        private string _activeWorksheetPath = string.Empty;

        [ObservableProperty]
        private string _activeWorksheetTitle = "Official Worksheet";

        [ObservableProperty]
        private Bitmap? _currentWorksheetPageImage;

        [ObservableProperty]
        private int _currentWorksheetPage = 1;

        [ObservableProperty]
        private int _totalWorksheetPages = 1;

        [ObservableProperty]
        private bool _canGoToPreviousWorksheetPage;

        [ObservableProperty]
        private bool _canGoToNextWorksheetPage;

        [ObservableProperty]
        private double _zoomFactor = 1.0;

        public int CurrentPage
        {
            get => ActiveTabIndex == 1 ? CurrentWorksheetPage : CurrentPdfPage;
            set
            {
                int total = TotalPages;
                int clampedValue = total > 0 ? Math.Clamp(value, 1, total) : 1;

                if (ActiveTabIndex == 1)
                {
                    RenderWorksheetPage(clampedValue);
                }
                else
                {
                    RenderPdfPage(clampedValue);
                }
                OnPropertyChanged(nameof(CurrentPage));
            }
        }

        public int TotalPages => ActiveTabIndex == 1 ? TotalWorksheetPages : TotalPdfPages;
        #endregion

        #region Resources & Slides State
        [ObservableProperty]
        private ObservableCollection<LessonResource> _flashcardSlides = new();

        [ObservableProperty]
        private LessonResource? _currentSlide;

        [ObservableProperty]
        private int _currentSlideIndex = 0;

        [ObservableProperty]
        private int _totalSlides = 0;

        [ObservableProperty]
        private string _currentSlideTitle = "No slides loaded";

        [ObservableProperty]
        private bool _isImageExpanded = false;

        [ObservableProperty]
        private double _imageZoomScale = 1.0;

        [ObservableProperty]
        private bool _showEscToast = false;

        [ObservableProperty]
        private bool _isNavDockVisible = false;
        #endregion

        #region Audio Player State
        [ObservableProperty]
        private ObservableCollection<LessonResource> _audioTracks = new();

        [ObservableProperty]
        private LessonResource? _currentAudioTrack;

        [ObservableProperty]
        private bool _isPlayingAudio = false;

        [ObservableProperty]
        private double _audioProgress = 0;

        [ObservableProperty]
        private double _audioDuration = 100;

        [ObservableProperty]
        private string _currentAudioPosition = "00:00";

        [ObservableProperty]
        private string _totalAudioDuration = "00:00";

        [ObservableProperty]
        private int _volumeLevel = 80;

        public string PlayPauseIconData => IsPlayingAudio
            ? "M14,19H18V5H14M6,19H10V5H6V19Z"
            : "M8,5.14V19.14L19,12.14L8,5.14Z";
        #endregion

        #endregion

        #region Constructor
        public LessonsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

            try
            {
                fpdfview.FPDF_InitLibrary();
            }
            catch
            {
                // Already initialized
            }

            if (!_vlcInitialized)
            {
                Core.Initialize();
                _vlcInitialized = true;
            }

            _libVlc = new LibVLC();
            _mediaPlayer = new MediaPlayer(_libVlc);

            _mediaPlayer.EndReached += (sender, e) =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    IsPlayingAudio = false;
                    _mediaPlayer.Stop();

                    _isUpdatingFromTimer = true;
                    AudioProgress = 0;
                    CurrentAudioPosition = "00:00";
                    _isUpdatingFromTimer = false;
                });
            };

            _uiSyncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _uiSyncTimer.Tick += OnUiSyncTimerTick;
            _uiSyncTimer.Start();

            string rawGrade = App.ClassData?.SelectedGrade ?? "3AP";
            CurrentGrade = NormalizeGradeToDbLevel(rawGrade);

            _ = LoadCurriculumTreeAsync();
        }
        #endregion

        #region Property Change Handlers
        partial void OnActiveTabIndexChanged(int value)
        {
            if (value != 2 && IsPlayingAudio)
            {
                try
                {
                    _mediaPlayer.Pause();
                    IsPlayingAudio = false;
                }
                catch { }
            }

            OnPropertyChanged(nameof(CurrentPage));
            OnPropertyChanged(nameof(TotalPages));
        }

        partial void OnZoomFactorChanged(double value)
        {
            if (ActiveTabIndex == 1)
            {
                RenderWorksheetPage(CurrentWorksheetPage);
            }
            else
            {
                RenderPdfPage(CurrentPdfPage);
            }
        }

        partial void OnIsPlayingAudioChanged(bool value)
        {
            OnPropertyChanged(nameof(PlayPauseIconData));
        }

        partial void OnVolumeLevelChanged(int value)
        {
            try
            {
                _mediaPlayer.Volume = Math.Clamp(value, 0, 100);
            }
            catch { }
        }

        partial void OnAudioProgressChanged(double value)
        {
            if (!_isUpdatingFromTimer && _mediaPlayer != null && (_mediaPlayer.IsPlaying || _mediaPlayer.Media != null))
            {
                long targetMs = (long)(value * 1000);
                _mediaPlayer.Time = targetMs;
                CurrentAudioPosition = TimeSpan.FromMilliseconds(targetMs).ToString(@"mm\:ss");
            }
        }

        partial void OnCurrentAudioTrackChanged(LessonResource? value)
        {
            if (value != null)
            {
                if (_mediaPlayer.IsPlaying)
                {
                    _mediaPlayer.Stop();
                }

                IsPlayingAudio = false;
                _isUpdatingFromTimer = true;
                AudioProgress = 0;
                CurrentAudioPosition = "00:00";
                _isUpdatingFromTimer = false;
            }
        }

        partial void OnCurrentSlideChanged(LessonResource? value)
        {
            if (value != null && FlashcardSlides.Contains(value))
            {
                CurrentSlideIndex = FlashcardSlides.IndexOf(value) + 1;
                UpdateSlideTitle();
                ImageZoomScale = 1.0;
            }
        }

        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                _ = SelectSessionAsync(value.SessionId);
            }
        }
        #endregion

        #region Commands

        #region Drawer & Main Navigation Commands
        [RelayCommand]
        private void ToggleDrawer()
        {
            IsDrawerOpen = !IsDrawerOpen;
        }

        [RelayCommand]
        private void CloseDrawer()
        {
            IsDrawerOpen = false;
        }

        [RelayCommand]
        private async Task GoBack()
        {
            await StopAudioIfPlayingAsync();
            CloseProjection();
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
        #endregion

        #region PDF Navigation & Export Commands
        [RelayCommand]
        private void PreviousPage()
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
            }
        }

        [RelayCommand]
        private void NextPage()
        {
            if (CurrentPage < TotalPages)
            {
                CurrentPage++;
            }
        }

        [RelayCommand]
        private void ZoomIn()
        {
            if (ZoomFactor < 3.0)
            {
                ZoomFactor += 0.25;
            }
        }

        [RelayCommand]
        private void ZoomOut()
        {
            if (ZoomFactor > 0.5)
            {
                ZoomFactor -= 0.25;
            }
        }

        [RelayCommand]
        private void ResetZoom()
        {
            ZoomFactor = 1.0;
        }

        [RelayCommand]
        private void ExportPdf()
        {
            if (ActiveTabIndex == 1)
            {
                ExportWorksheetCopy();
            }
            else
            {
                ExportPdfCopy();
            }
        }

        [RelayCommand]
        private void PrintImage()
        {
            if (CurrentSlide != null && !string.IsNullOrWhiteSpace(CurrentSlide.FullPath) && File.Exists(CurrentSlide.FullPath))
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = CurrentSlide.FullPath,
                        UseShellExecute = true,
                        Verb = "print"
                    };
                    Process.Start(psi);
                }
                catch
                {
                    _pdfService.OpenPdf(CurrentSlide.FullPath);
                }
            }
        }
        #endregion

        #region Slide & Projection Commands
        [RelayCommand]
        private void OpenImageExpansion()
        {
            if (CurrentSlide != null)
            {
                ImageZoomScale = 1.0;
                IsImageExpanded = true;
            }
        }

        [RelayCommand]
        private void CloseImageExpansion()
        {
            IsImageExpanded = false;
            ImageZoomScale = 1.0;
        }

        public void ToggleDoubleTapZoom()
        {
            ImageZoomScale = ImageZoomScale == 1.0 ? 2.0 : 1.0;
        }

        [RelayCommand]
        public void OpenProjection()
        {
            if (CurrentSlide == null) return;

            IsImageExpanded = false;
            ShowEscToast = true;
            IsNavDockVisible = false;

            _activeProjectionWindow = new ProjectionWindow
            {
                DataContext = this
            };

            _activeProjectionWindow.Show();

            DispatcherTimer.RunOnce(() =>
            {
                ShowEscToast = false;
            }, TimeSpan.FromSeconds(2));
        }

        [RelayCommand]
        public void CloseProjection()
        {
            if (_activeProjectionWindow != null)
            {
                _activeProjectionWindow.Close();
                _activeProjectionWindow = null;
            }
        }

        [RelayCommand]
        private void NextSlide()
        {
            if (TotalSlides > 0 && CurrentSlideIndex < TotalSlides)
            {
                CurrentSlideIndex++;
                CurrentSlide = FlashcardSlides[CurrentSlideIndex - 1];
                UpdateSlideTitle();
            }
        }

        [RelayCommand]
        private void PrevSlide()
        {
            if (TotalSlides > 0 && CurrentSlideIndex > 1)
            {
                CurrentSlideIndex--;
                CurrentSlide = FlashcardSlides[CurrentSlideIndex - 1];
                UpdateSlideTitle();
            }
        }
        #endregion

        #region Audio Commands
        [RelayCommand]
        public async Task PlayAudioAsync(LessonResource? resource)
        {
            await ExecutePlayAudioAsync(resource, forceRestart: false);
        }

        [RelayCommand]
        private void NextAudioTrack()
        {
            if (AudioTracks.Count == 0 || CurrentAudioTrack == null) return;

            int currentIndex = AudioTracks.IndexOf(CurrentAudioTrack);
            if (currentIndex < AudioTracks.Count - 1)
            {
                CurrentAudioTrack = AudioTracks[currentIndex + 1];
            }
        }

        [RelayCommand]
        private void PrevAudioTrack()
        {
            if (AudioTracks.Count == 0 || CurrentAudioTrack == null) return;

            int currentIndex = AudioTracks.IndexOf(CurrentAudioTrack);
            if (currentIndex > 0)
            {
                CurrentAudioTrack = AudioTracks[currentIndex - 1];
            }
        }
        #endregion

        #endregion

        #region Core Implementation Methods

        #region Data Loading & Session Initialization
        [RelayCommand]
        public async Task LoadCurriculumTreeAsync()
        {
            CurriculumNodes.Clear();

            try
            {
                var sequences = await _dbContext.Set<SequenceModel>()
                    .AsNoTracking()
                    .Where(s => s.Level == CurrentGrade)
                    .Include(s => s.Sections)
                        .ThenInclude(sec => sec.Sessions)
                    .OrderBy(s => s.SequenceIndex)
                    .ToListAsync();

                foreach (var seq in sequences)
                {
                    var seqNode = new CurriculumNodeViewModel { Title = seq.SequenceTitle ?? string.Empty };

                    if (seq.Sections != null)
                    {
                        foreach (var sec in seq.Sections)
                        {
                            var secNode = new CurriculumNodeViewModel { Title = sec.SectionTitle ?? string.Empty };

                            if (sec.Sessions != null)
                            {
                                foreach (var sess in sec.Sessions)
                                {
                                    var sessNode = new CurriculumNodeViewModel
                                    {
                                        Title = sess.SessionTypeName ?? string.Empty,
                                        SessionId = sess.Id
                                    };
                                    secNode.Children.Add(sessNode);
                                }
                            }
                            seqNode.Children.Add(secNode);
                        }
                    }
                    CurriculumNodes.Add(seqNode);
                }

                ActiveLessonBreadcrumb = $"{CurrentGrade} : Select a session from the drawer";
            }
            catch (Exception ex)
            {
                ActiveLessonBreadcrumb = $"Error loading curriculum tree: {ex.Message}";
            }
        }

        public async Task SelectSessionAsync(int sessionId)
        {
            _selectedSessionId = sessionId;
            IsDrawerOpen = false;
            await StopAudioIfPlayingAsync();

            try
            {
                var sessionEntity = await _dbContext.Set<SessionModel>()
                    .AsNoTracking()
                    .Include(s => s.Section)
                        .ThenInclude(sec => sec!.Sequence)
                    .FirstOrDefaultAsync(s => s.Id == _selectedSessionId);

                string sequenceTitle = sessionEntity?.Section?.Sequence?.SequenceTitle ?? "Sequence";
                string sectionTitle = sessionEntity?.Section?.SectionTitle ?? "Section";
                string sessionTypeName = sessionEntity?.SessionTypeName ?? "Session";

                if (sessionEntity != null)
                {
                    ActiveLessonBreadcrumb = $"{CurrentGrade} : {sequenceTitle} : {sectionTitle} : {sessionTypeName}";
                }
                else
                {
                    ActiveLessonBreadcrumb = $"{CurrentGrade} : Selected Session";
                }

                var activeCard = await _dbContext.Set<TeachingCardModel>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.SessionModelId == _selectedSessionId && c.IsActiveCard);

                activeCard ??= await _dbContext.Set<TeachingCardModel>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.SessionModelId == _selectedSessionId);

                if (activeCard != null)
                {
                    ActiveCardTitle = activeCard.CardTitle ?? "Official Teaching Card";

                    string expectedPdfPath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Resources",
                        "TeachingCards",
                        $"Session_{_selectedSessionId}_Card_{activeCard.Id}.pdf"
                    );

                    if (File.Exists(expectedPdfPath))
                    {
                        ActiveCardPdfPath = expectedPdfPath;
                    }
                    else
                    {
                        var pdfService = new PdfPrinterService();
                        ActiveCardPdfPath = pdfService.GeneratePdfSilent(
                            activeCard,
                            "Teacher",
                            "Primary School",
                            CurrentGrade ?? "3AP",
                            sequenceTitle,
                            sectionTitle,
                            sessionTypeName
                        );
                    }

                    _cardPdfDocument = fpdfview.FPDF_LoadDocument(ActiveCardPdfPath, null);
                    RenderPdfPage(1);
                }
                else
                {
                    ActiveCardTitle = "No Teaching Card Available";
                    ActiveCardPdfPath = string.Empty;
                    _cardPdfDocument = null;
                    CurrentPdfPageImage = null;
                }

                var activeWorksheet = await _dbContext.Set<WorksheetModel>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(w => w.SessionModelId == _selectedSessionId && w.IsActiveWorksheet);

                activeWorksheet ??= await _dbContext.Set<WorksheetModel>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(w => w.SessionModelId == _selectedSessionId);

                if (activeWorksheet != null)
                {
                    ActiveWorksheetTitle = activeWorksheet.WorksheetTitle ?? "Official Worksheet";

                    string expectedWorksheetPath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Resources",
                        "Worksheets",
                        $"Session_{_selectedSessionId}_Worksheet_{activeWorksheet.Id}.pdf"
                    );

                    if (File.Exists(expectedWorksheetPath))
                    {
                        ActiveWorksheetPath = expectedWorksheetPath;
                    }
                    else
                    {
                        var pdfService = new PdfPrinterService();
                        ActiveWorksheetPath = pdfService.GenerateWorksheetPdfSilent(
                            activeWorksheet,
                            "Pupil",
                            "Primary School",
                            CurrentGrade ?? "3AP",
                            sequenceTitle,
                            sectionTitle,
                            sessionTypeName
                        );
                    }

                    _worksheetPdfDocument = fpdfview.FPDF_LoadDocument(ActiveWorksheetPath, null);
                    RenderWorksheetPage(1);
                }
                else
                {
                    ActiveWorksheetTitle = "No Worksheet Available";
                    ActiveWorksheetPath = string.Empty;
                    _worksheetPdfDocument = null;
                    CurrentWorksheetPageImage = null;
                }

                var allResources = await _dbContext.LessonResources
                    .AsNoTracking()
                    .Where(r => r.SessionModelId == _selectedSessionId)
                    .ToListAsync();

                var pictures = allResources
                    .Where(r => r.Type == ResourceType.Image || r.Type == ResourceType.TeachingCard || r.Type == ResourceType.Worksheet)
                    .ToList();

                var audios = allResources
                    .Where(r => r.Type == ResourceType.Audio)
                    .ToList();

                FlashcardSlides = new ObservableCollection<LessonResource>(pictures);
                AudioTracks = new ObservableCollection<LessonResource>(audios);

                TotalSlides = FlashcardSlides.Count;
                if (TotalSlides > 0)
                {
                    CurrentSlideIndex = 1;
                    CurrentSlide = FlashcardSlides[0];
                    UpdateSlideTitle();
                }
                else
                {
                    CurrentSlideIndex = 0;
                    CurrentSlide = null;
                    CurrentSlideTitle = "No visual slides for this session";
                }

                CurrentAudioTrack = AudioTracks.FirstOrDefault();
            }
            catch (Exception ex)
            {
                ActiveLessonBreadcrumb = $"Error loading session resources: {ex.Message}";
            }

            OnPropertyChanged(nameof(CurrentPage));
            OnPropertyChanged(nameof(TotalPages));
        }

        private string NormalizeGradeToDbLevel(string? rawGrade)
        {
            if (string.IsNullOrWhiteSpace(rawGrade)) return "3AP";
            string clean = rawGrade.Trim().ToUpper();
            if (clean.Contains("3")) return "3AP";
            if (clean.Contains("4")) return "4AP";
            if (clean.Contains("5")) return "5AP";
            return "3AP";
        }

        private void UpdateSlideTitle()
        {
            CurrentSlideTitle = $"Slide {CurrentSlideIndex} of {TotalSlides}";
        }
        #endregion

        #region PDF Rendering Internal Logic (PDFiumCore)
        private void RenderPdfPage(int pageNumber)
        {
            if (_cardPdfDocument == null)
            {
                CurrentPdfPageImage = null;
                TotalPdfPages = 1;
                return;
            }

            try
            {
                TotalPdfPages = fpdfview.FPDF_GetPageCount(_cardPdfDocument);
                if (TotalPdfPages <= 0)
                {
                    CurrentPdfPageImage = null;
                    return;
                }

                int pageIndex = Math.Clamp(pageNumber - 1, 0, TotalPdfPages - 1);
                CurrentPdfPage = pageIndex + 1;

                var page = fpdfview.FPDF_LoadPage(_cardPdfDocument, pageIndex);
                if (page == null) return;

                double width = fpdfview.FPDF_GetPageWidth(page);
                double height = fpdfview.FPDF_GetPageHeight(page);

                int renderWidth = Math.Max(10, (int)(width * 2 * ZoomFactor));
                int renderHeight = Math.Max(10, (int)(height * 2 * ZoomFactor));

                using var bitmap = new SKBitmap(new SKImageInfo(renderWidth, renderHeight, SKColorType.Bgra8888, SKAlphaType.Premul));
                var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(renderWidth, renderHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);

                if (fpdfBitmap != null)
                {
                    fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, renderWidth, renderHeight, 0xFFFFFFFF);
                    fpdfview.FPDF_RenderPageBitmap(fpdfBitmap, page, 0, 0, renderWidth, renderHeight, 0, 4);
                    fpdfview.FPDFBitmapDestroy(fpdfBitmap);
                }

                fpdfview.FPDF_ClosePage(page);

                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                using var stream = data.AsStream();

                CurrentPdfPageImage = new Bitmap(stream);

                CanGoToPreviousPdfPage = CurrentPdfPage > 1;
                CanGoToNextPdfPage = CurrentPdfPage < TotalPdfPages;
            }
            catch
            {
                CurrentPdfPageImage = null;
            }
            OnPropertyChanged(nameof(CurrentPage));
            OnPropertyChanged(nameof(TotalPages));
        }

        private void ExportPdfCopy()
        {
            if (File.Exists(ActiveCardPdfPath))
            {
                string exportFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string destPath = Path.Combine(exportFolder, Path.GetFileName(ActiveCardPdfPath));
                File.Copy(ActiveCardPdfPath, destPath, overwrite: true);
                _pdfService.OpenPdf(destPath);
            }
        }

        private void RenderWorksheetPage(int pageNumber)
        {
            if (_worksheetPdfDocument == null)
            {
                CurrentWorksheetPageImage = null;
                TotalWorksheetPages = 1;
                return;
            }

            try
            {
                TotalWorksheetPages = fpdfview.FPDF_GetPageCount(_worksheetPdfDocument);
                if (TotalWorksheetPages <= 0)
                {
                    CurrentWorksheetPageImage = null;
                    return;
                }

                int pageIndex = Math.Clamp(pageNumber - 1, 0, TotalWorksheetPages - 1);
                CurrentWorksheetPage = pageIndex + 1;

                var page = fpdfview.FPDF_LoadPage(_worksheetPdfDocument, pageIndex);
                if (page == null) return;

                double width = fpdfview.FPDF_GetPageWidth(page);
                double height = fpdfview.FPDF_GetPageHeight(page);

                int renderWidth = Math.Max(10, (int)(width * 2 * ZoomFactor));
                int renderHeight = Math.Max(10, (int)(height * 2 * ZoomFactor));

                using var bitmap = new SKBitmap(new SKImageInfo(renderWidth, renderHeight, SKColorType.Bgra8888, SKAlphaType.Premul));
                var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(renderWidth, renderHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);

                if (fpdfBitmap != null)
                {
                    fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, renderWidth, renderHeight, 0xFFFFFFFF);
                    fpdfview.FPDF_RenderPageBitmap(fpdfBitmap, page, 0, 0, renderWidth, renderHeight, 0, 4);
                    fpdfview.FPDFBitmapDestroy(fpdfBitmap);
                }

                fpdfview.FPDF_ClosePage(page);

                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                using var stream = data.AsStream();

                CurrentWorksheetPageImage = new Bitmap(stream);

                CanGoToPreviousWorksheetPage = CurrentWorksheetPage > 1;
                CanGoToNextWorksheetPage = CurrentWorksheetPage < TotalWorksheetPages;
            }
            catch
            {
                CurrentWorksheetPageImage = null;
            }
            OnPropertyChanged(nameof(CurrentPage));
            OnPropertyChanged(nameof(TotalPages));
        }

        private void ExportWorksheetCopy()
        {
            if (File.Exists(ActiveWorksheetPath))
            {
                string exportFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string destPath = Path.Combine(exportFolder, Path.GetFileName(ActiveWorksheetPath));
                File.Copy(ActiveWorksheetPath, destPath, overwrite: true);
                _pdfService.OpenPdf(destPath);
            }
        }
        #endregion

        #region Audio Player Internal Logic
        public Task ExecutePlayAudioAsync(LessonResource? resource = null, bool forceRestart = false)
        {
            var trackToPlay = resource ?? CurrentAudioTrack;

            if (trackToPlay == null || string.IsNullOrWhiteSpace(trackToPlay.FullPath) || !File.Exists(trackToPlay.FullPath))
            {
                return Task.CompletedTask;
            }

            try
            {
                if (IsPlayingAudio && !forceRestart)
                {
                    _mediaPlayer.Pause();
                    IsPlayingAudio = false;
                    return Task.CompletedTask;
                }

                if (_mediaPlayer.State == VLCState.Paused && !forceRestart && AudioProgress > 0)
                {
                    _mediaPlayer.Play();
                    IsPlayingAudio = true;
                    return Task.CompletedTask;
                }

                CurrentAudioTrack = trackToPlay;
                _mediaPlayer.Stop();

                using var media = new Media(_libVlc, new Uri(trackToPlay.FullPath));

                _mediaPlayer.Play(media);
                IsPlayingAudio = true;

                OnVolumeLevelChanged(VolumeLevel);
            }
            catch
            {
                IsPlayingAudio = false;
            }

            return Task.CompletedTask;
        }

        private void OnUiSyncTimerTick(object? sender, EventArgs e)
        {
            if (!IsPlayingAudio || _mediaPlayer == null) return;

            try
            {
                long timeMs = _mediaPlayer.Time;
                long lengthMs = _mediaPlayer.Length;

                _isUpdatingFromTimer = true;

                if (lengthMs > 0)
                {
                    AudioDuration = lengthMs / 1000.0;
                    TotalAudioDuration = TimeSpan.FromMilliseconds(lengthMs).ToString(@"mm\:ss");
                }

                if (timeMs >= 0)
                {
                    AudioProgress = timeMs / 1000.0;
                    CurrentAudioPosition = TimeSpan.FromMilliseconds(timeMs).ToString(@"mm\:ss");
                }

                _isUpdatingFromTimer = false;
            }
            catch
            {
                _isUpdatingFromTimer = false;
            }
        }

        private Task StopAudioIfPlayingAsync()
        {
            if (_mediaPlayer != null && (_mediaPlayer.IsPlaying || _mediaPlayer.State == VLCState.Paused))
            {
                _mediaPlayer.Stop();
            }
            IsPlayingAudio = false;

            _isUpdatingFromTimer = true;
            AudioProgress = 0;
            CurrentAudioPosition = "00:00";
            _isUpdatingFromTimer = false;

            return Task.CompletedTask;
        }
        #endregion

        #endregion
    }
}
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Docnet.Core;
using Docnet.Core.Models;
using LibVLCSharp.Shared;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class CurriculumNodeViewModel : ObservableObject
    {
        public string Title { get; set; } = string.Empty;
        public int SessionId { get; set; } // Database primary key link
        public bool IsSession => SessionId > 0;
        public ObservableCollection<CurriculumNodeViewModel> Children { get; set; } = new();
    }

    public partial class LessonsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;

        // LibVLCSharp Core Engines
        private static bool _vlcInitialized = false;
        private readonly LibVLC _libVlc;
        private readonly MediaPlayer _mediaPlayer;
        private readonly DispatcherTimer _uiSyncTimer;

        private int _selectedSessionId = -1;
        private bool _isUpdatingFromTimer = false;

        // --- Projection Window Reference ---
        private ProjectionWindow? _activeProjectionWindow;

        // --- Drawer State & Hierarchy ---
        [ObservableProperty]
        private bool _isSelectionDrawerOpen = false;

        [ObservableProperty]
        private string _activeLessonBreadcrumb = "Select a session from the curriculum drawer";

        [ObservableProperty]
        private CurriculumNodeViewModel? _selectedCurriculumNode;

        [ObservableProperty]
        private ObservableCollection<CurriculumNodeViewModel> _curriculumNodes = new();

        // Current Grade Level formatted for DB query (e.g. "3AP", "4AP", "5AP")
        [ObservableProperty]
        private string _currentGrade = "3AP";

        // --- Tab State ---
        [ObservableProperty]
        private int _activeTabIndex = 0;

        // --- Tab 1: Teaching Card Data ---
        [ObservableProperty]
        private string _targetVocabulary = string.Empty;

        [ObservableProperty]
        private string _targetStructures = string.Empty;

        // --- Tab 2: Worksheet State ---
        [ObservableProperty]
        private bool _showWorksheetAnswers = false;

        // --- Tab 3: Presentation Resources & Audio State ---
        [ObservableProperty]
        private ObservableCollection<LessonResource> _flashcardSlides = new();

        [ObservableProperty]
        private ObservableCollection<LessonResource> _audioTracks = new();

        [ObservableProperty]
        private LessonResource? _currentSlide;

        [ObservableProperty]
        private int _currentSlideIndex = 0;

        [ObservableProperty]
        private int _totalSlides = 0;

        [ObservableProperty]
        private string _currentSlideTitle = "No slides loaded";

        [ObservableProperty]
        private bool _isPlayingAudio = false;

        [ObservableProperty]
        private LessonResource? _currentAudioTrack;

        // --- IN-SCREEN IMAGE EXPANSION OVERLAY STATE ---
        [ObservableProperty]
        private bool _isImageExpanded = false;

        [ObservableProperty]
        private double _imageZoomScale = 1.0;

        // --- FULL-SCREEN PROJECTION WINDOW STATE ---
        [ObservableProperty]
        private bool _showEscToast = false;

        [ObservableProperty]
        private bool _isNavDockVisible = false;

        // --- AUDIO CONTROL PROPERTIES & COMMANDS ---

        [ObservableProperty]
        private double _audioProgress = 0; // Current position in seconds

        [ObservableProperty]
        private double _audioDuration = 100; // Total length in seconds

        [ObservableProperty]
        private string _currentAudioPosition = "00:00";

        [ObservableProperty]
        private string _totalAudioDuration = "00:00";

        [ObservableProperty]
        private int _volumeLevel = 80;

        // Dynamic Play/Pause PathIcon vector data
        public string PlayPauseIconData => IsPlayingAudio
            ? "M14,19H18V5H14M6,19H10V5H6V19Z"  // Pause Icon
            : "M8,5.14V19.14L19,12.14L8,5.14Z"; // Play Icon

        public LessonsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

            // Initialize LibVLC core safely across platforms once
            if (!_vlcInitialized)
            {
                Core.Initialize();
                _vlcInitialized = true;
            }

            _libVlc = new LibVLC();
            _mediaPlayer = new MediaPlayer(_libVlc);

            // Hook up native LibVLC events for playback end -> Reset player completely
            _mediaPlayer.EndReached += (sender, e) =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    IsPlayingAudio = false;
                    _mediaPlayer.Stop(); // Reset VLC state from Ended to Stopped

                    _isUpdatingFromTimer = true;
                    AudioProgress = 0;
                    CurrentAudioPosition = "00:00";
                    _isUpdatingFromTimer = false;
                });
            };

            // UI Sync Timer to update scrubber smoothly
            _uiSyncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _uiSyncTimer.Tick += OnUiSyncTimerTick;
            _uiSyncTimer.Start();

            // Retrieve raw grade from singleton ("Grade 3", "Grade 4", etc.)
            string rawGrade = App.ClassData?.SelectedGrade ?? "3AP";
            CurrentGrade = NormalizeGradeToDbLevel(rawGrade);

            _ = LoadCurriculumTreeAsync();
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

        // --- TAB SWITCHING: AUTO-PAUSE AUDIO WHEN LEAVING TAB 3 ---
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

        // Triggers when user drags or clicks the audio slider
        partial void OnAudioProgressChanged(double value)
        {
            if (!_isUpdatingFromTimer && _mediaPlayer != null && (_mediaPlayer.IsPlaying || _mediaPlayer.Media != null))
            {
                long targetMs = (long)(value * 1000);
                _mediaPlayer.Time = targetMs;
                CurrentAudioPosition = TimeSpan.FromMilliseconds(targetMs).ToString(@"mm\:ss");
            }
        }

        // Set selected audio track cleanly without auto-playing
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

        // Update slide title dynamically on slide change & reset zoom
        partial void OnCurrentSlideChanged(LessonResource? value)
        {
            if (value != null && FlashcardSlides.Contains(value))
            {
                CurrentSlideIndex = FlashcardSlides.IndexOf(value) + 1;
                UpdateSlideTitle();
                ImageZoomScale = 1.0; // Reset zoom on slide swap
            }
        }

        // Triggers automatically as soon as the teacher clicks any node in the TreeView
        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                _ = SelectSessionAsync(value.SessionId);
            }
        }

        // --- IN-SCREEN IMAGE EXPANSION COMMANDS ---

        [RelayCommand]
        private void OpenImageExpansion()
        {
            if (CurrentSlide != null)
            {
                ImageZoomScale = 1.0; // Centered and fitted at 100% initially
                IsImageExpanded = true;
            }
        }

        [RelayCommand]
        private void CloseImageExpansion()
        {
            IsImageExpanded = false;
            ImageZoomScale = 1.0;
        }

        // Double-click local focal point zoom toggle (100% <-> 200%)
        public void ToggleDoubleTapZoom()
        {
            ImageZoomScale = ImageZoomScale == 1.0 ? 2.0 : 1.0;
        }

        // --- FULL-SCREEN PROJECTION MODE COMMANDS ---

        [RelayCommand]
        public void OpenProjection()
        {
            if (CurrentSlide == null) return;

            // Hide active in-screen lightbox if open
            IsImageExpanded = false;

            // Show initial 2-second ESC Toast
            ShowEscToast = true;
            IsNavDockVisible = false;

            _activeProjectionWindow = new ProjectionWindow
            {
                DataContext = this
            };

            _activeProjectionWindow.Show();

            // Auto-hide the Toast notification after 2 seconds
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

        // --- CURRICULUM TREE INITIALIZATION ---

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

        // --- SESSION RESOURCE SELECTION ---

        public async Task SelectSessionAsync(int sessionId)
        {
            _selectedSessionId = sessionId;
            IsSelectionDrawerOpen = false;
            await StopAudioIfPlayingAsync();

            try
            {
                // 1. Load Session & Sequence Breadcrumb Info safely with null coalescing and checks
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

                // 2. Load Teaching Card PDF for Tab 1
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

                    RenderPdfPage(1);
                }
                else
                {
                    ActiveCardTitle = "No Teaching Card Available";
                    ActiveCardPdfPath = string.Empty;
                    CurrentPdfPageImage = null;
                }

                // 2.5. Load Worksheet PDF for Tab 2 (WorksheetModel) - Independent Fallback & Generation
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

                    RenderWorksheetPage(1);
                }
                else
                {
                    ActiveWorksheetTitle = "No Worksheet Available";
                    ActiveWorksheetPath = string.Empty;
                    CurrentWorksheetPageImage = null;
                }

                // 3. Load Images, Flashcards & Audios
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
        }

        // --- PRESENTATION SLIDE CONTROLS ---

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

        private void UpdateSlideTitle()
        {
            CurrentSlideTitle = $"Slide {CurrentSlideIndex} of {TotalSlides}";
        }

        // --- AUDIO PLAYER CONTROLS ---

        [RelayCommand]
        public async Task PlayAudioAsync(LessonResource? resource)
        {
            await ExecutePlayAudioAsync(resource, forceRestart: false);
        }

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
                    // PAUSE
                    _mediaPlayer.Pause();
                    IsPlayingAudio = false;
                    return Task.CompletedTask;
                }

                // RESUME (Only if paused mid-track and not at 00:00)
                if (_mediaPlayer.State == VLCState.Paused && !forceRestart && AudioProgress > 0)
                {
                    _mediaPlayer.Play();
                    IsPlayingAudio = true;
                    return Task.CompletedTask;
                }

                // FRESH PLAY / RESTART FROM 00:00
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

        // --- NAVIGATION & DRAWER COMMANDS ---

        [RelayCommand]
        private void ToggleSelectionDrawer()
        {
            IsSelectionDrawerOpen = !IsSelectionDrawerOpen;
        }

        [RelayCommand]
        private void CloseSelectionDrawer()
        {
            IsSelectionDrawerOpen = false;
        }

        [RelayCommand]
        private async Task GoBack()
        {
            await StopAudioIfPlayingAsync();
            CloseProjection(); // Close projection if running
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        private readonly PdfPrinterService _pdfService = new();

        #region Teaching card
        // --- PDF Viewer State ---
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

        // --- PDF RENDERING & PAGE NAVIGATION ---
        private void RenderPdfPage(int pageNumber)
        {
            if (string.IsNullOrWhiteSpace(ActiveCardPdfPath) || !File.Exists(ActiveCardPdfPath))
            {
                CurrentPdfPageImage = null;
                return;
            }

            try
            {
                using var docReader = DocLib.Instance.GetDocReader(ActiveCardPdfPath, new PageDimensions(1080, 1530));
                TotalPdfPages = docReader.GetPageCount();

                if (TotalPdfPages <= 0)
                {
                    CurrentPdfPageImage = null;
                    return;
                }

                int pageIndex = Math.Clamp(pageNumber - 1, 0, TotalPdfPages - 1);
                CurrentPdfPage = pageIndex + 1;

                using var pageReader = docReader.GetPageReader(pageIndex);
                byte[] rawBytes = pageReader.GetImage();

                int width = pageReader.GetPageWidth();
                int height = pageReader.GetPageHeight();

                var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var skBitmap = new SKBitmap();

                GCHandle handle = GCHandle.Alloc(rawBytes, GCHandleType.Pinned);
                try
                {
                    skBitmap.InstallPixels(imageInfo, handle.AddrOfPinnedObject(), imageInfo.RowBytes);
                    using var skImage = SKImage.FromBitmap(skBitmap);
                    using var data = skImage.Encode(SKEncodedImageFormat.Png, 100);
                    using var stream = data.AsStream();

                    CurrentPdfPageImage = new Bitmap(stream);
                }
                finally
                {
                    handle.Free();
                }

                CanGoToPreviousPdfPage = CurrentPdfPage > 1;
                CanGoToNextPdfPage = CurrentPdfPage < TotalPdfPages;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur Rendu PDF : {ex.Message}");
                CurrentPdfPageImage = null;
            }
        }

        [RelayCommand]
        private void PreviousPdfPage()
        {
            if (CanGoToPreviousPdfPage)
            {
                RenderPdfPage(CurrentPdfPage - 1);
            }
        }

        [RelayCommand]
        private void NextPdfPage()
        {
            if (CanGoToNextPdfPage)
            {
                RenderPdfPage(CurrentPdfPage + 1);
            }
        }

        // --- EXPORT & PRINT ACTIONS ---
        [RelayCommand]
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

        [RelayCommand]
        private void PrintPdf()
        {
            if (File.Exists(ActiveCardPdfPath))
            {
                _pdfService.OpenPdf(ActiveCardPdfPath);
            }
        }
        #endregion

        #region Worksheet
        // --- Worksheet PDF Viewer State ---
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

        // --- Worksheet PDF Rendering & Page Navigation ---
        private void RenderWorksheetPage(int pageNumber)
        {
            if (string.IsNullOrWhiteSpace(ActiveWorksheetPath) || !File.Exists(ActiveWorksheetPath))
            {
                CurrentWorksheetPageImage = null;
                return;
            }

            try
            {
                using var docReader = DocLib.Instance.GetDocReader(ActiveWorksheetPath, new PageDimensions(1080, 1530));
                TotalWorksheetPages = docReader.GetPageCount();

                if (TotalWorksheetPages <= 0)
                {
                    CurrentWorksheetPageImage = null;
                    return;
                }

                int pageIndex = Math.Clamp(pageNumber - 1, 0, TotalWorksheetPages - 1);
                CurrentWorksheetPage = pageIndex + 1;

                using var pageReader = docReader.GetPageReader(pageIndex);
                byte[] rawBytes = pageReader.GetImage();

                int width = pageReader.GetPageWidth();
                int height = pageReader.GetPageHeight();

                var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var skBitmap = new SKBitmap();

                GCHandle handle = GCHandle.Alloc(rawBytes, GCHandleType.Pinned);
                try
                {
                    skBitmap.InstallPixels(imageInfo, handle.AddrOfPinnedObject(), imageInfo.RowBytes);
                    using var skImage = SKImage.FromBitmap(skBitmap);
                    using var data = skImage.Encode(SKEncodedImageFormat.Png, 100);
                    using var stream = data.AsStream();

                    CurrentWorksheetPageImage = new Bitmap(stream);
                }
                finally
                {
                    handle.Free();
                }

                CanGoToPreviousWorksheetPage = CurrentWorksheetPage > 1;
                CanGoToNextWorksheetPage = CurrentWorksheetPage < TotalWorksheetPages;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur Rendu Worksheet PDF : {ex.Message}");
                CurrentWorksheetPageImage = null;
            }
        }

        [RelayCommand]
        private void PreviousWorksheetPage()
        {
            if (CanGoToPreviousWorksheetPage)
            {
                RenderWorksheetPage(CurrentWorksheetPage - 1);
            }
        }

        [RelayCommand]
        private void NextWorksheetPage()
        {
            if (CanGoToNextWorksheetPage)
            {
                RenderWorksheetPage(CurrentWorksheetPage + 1);
            }
        }

        // --- Worksheet Export & Print Actions ---
        [RelayCommand]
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

        [RelayCommand]
        private void PrintWorksheet()
        {
            if (File.Exists(ActiveWorksheetPath))
            {
                _pdfService.OpenPdf(ActiveWorksheetPath);
            }
        }
        #endregion
    }
}
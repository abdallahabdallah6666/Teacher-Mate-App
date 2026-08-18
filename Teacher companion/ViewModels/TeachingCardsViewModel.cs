using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Teacher_companion.Services.Pdf;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class TeachingCardsViewModel : ViewModelBase
    {
        #region Fields & Services

        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;
        private readonly PdfPrinterService _pdfService = new();
        private TeachingCardModel? _cardToRename;

        #endregion

        #region Constructor

        public TeachingCardsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

            TeacherName = App.AccountService.FullName;
            SchoolName = App.AccountService.Schools[0];

            string rawGrade = App.ClassData?.SelectedGrade ?? "3AP";
            SelectedGrade = NormalizeGradeToDbLevel(rawGrade);
            IsDrawerOpen = false;

            _ = LoadSyllabusTreeAsync();
        }

        #endregion

        #region Observable Properties - Header & Metadata

        [ObservableProperty]
        private string _teacherName = App.AccountService.FullName;

        [ObservableProperty]
        private string _schoolName = App.AccountService.Schools[0];

        [ObservableProperty]
        private string _selectedGrade = "3AP";

        [ObservableProperty]
        private string _activeSequenceTitle = "Sequence One";

        [ObservableProperty]
        private string _activeSectionTitle = "Section 01";

        [ObservableProperty]
        private string _activeSessionTitle = "Select a session from tree";

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        #endregion

        #region Observable Properties - UI & View State

        [ObservableProperty]
        private bool _isPdfCustomizerVisible = false;

        [ObservableProperty]
        private bool _isEditMode = false;

        [ObservableProperty]
        private bool _isDrawerOpen = true;

        // Compatibility getters for TeachingCardsWindow.axaml
        public bool IsInEditMode => IsEditMode;
        public string EditButtonText => IsEditMode ? "Preview" : "Edit";

        #endregion

        #region Observable Properties - Part 2: Objectives & Framework

        [ObservableProperty]
        private string _domains = "Oral Comprehension / Oral Production";

        [ObservableProperty]
        private string _targetCompetence = string.Empty;

        [ObservableProperty]
        private string _sessionObjective = string.Empty;

        [ObservableProperty]
        private string _subsidiaryObjective = string.Empty;

        [ObservableProperty]
        private string _anticipatedProblems = string.Empty;

        [ObservableProperty]
        private string _solutions = string.Empty;

        [ObservableProperty]
        private string _materials = "Flashcards - White Board - Audio Speakers";

        [ObservableProperty]
        private string _intellectualCompetency = string.Empty;

        [ObservableProperty]
        private string _methodologicalCompetency = string.Empty;

        [ObservableProperty]
        private string _communicativeCompetency = string.Empty;

        [ObservableProperty]
        private string _personalSocialCompetency = string.Empty;

        #endregion

        #region Observable Properties - Part 3: Procedure Timeline Steps

        // Warmer Stage
        [ObservableProperty]
        private string _warmerTiming = "10 mn";

        [ObservableProperty]
        private string _warmerActivities = string.Empty;

        [ObservableProperty]
        private string _warmerInteraction = "T-L";

        // Install Stage
        [ObservableProperty]
        private string _installTiming = "25 mn";

        [ObservableProperty]
        private string _installActivities = string.Empty;

        [ObservableProperty]
        private string _installInteraction = "T-L / L-L";

        // Assessment Stage
        [ObservableProperty]
        private string _assessmentTiming = "10 mn";

        [ObservableProperty]
        private string _assessmentActivities = string.Empty;

        [ObservableProperty]
        private string _assessmentInteraction = "T-L";

        #endregion

        #region Observable Properties - Syllabus Drawer Tree

        [ObservableProperty]
        private CurriculumNodeViewModel? _selectedCurriculumNode;

        [ObservableProperty]
        private ObservableCollection<CurriculumNodeViewModel> _curriculumNodes = new();

        [ObservableProperty]
        private int _selectedSessionId = -1;

        #endregion

        #region Observable Properties - Library & Cards Overlay

        [ObservableProperty]
        private bool _isLibraryOverlayOpen = false;

        [ObservableProperty]
        private ObservableCollection<TeachingCardModel> _availableCards = new();

        [ObservableProperty]
        private TeachingCardModel? _activeCard;

        // Alias getter for XAML bindings using SessionWorksheets
        public ObservableCollection<TeachingCardModel> SessionWorksheets => AvailableCards;

        #endregion

        #region Observable Properties - Rename Modal

        [ObservableProperty]
        private bool _isRenameModalOpen = false;

        [ObservableProperty]
        private string _renameInputText = string.Empty;

        [ObservableProperty]
        private string _renameErrorMessage = string.Empty;

        #endregion

        #region Observable Properties - PDF Preview

        [ObservableProperty]
        private ObservableCollection<Bitmap> _previewPages = new();

        [ObservableProperty]
        private string _previewStatusText = "Generating PDF preview...";

        [ObservableProperty]
        private bool _isPreviewLoading = false;

        #endregion

        #region Property Change Handlers

        partial void OnIsEditModeChanged(bool value)
        {
            OnPropertyChanged(nameof(IsInEditMode));
            OnPropertyChanged(nameof(EditButtonText));

            // Trigger preview generation when switching to Preview mode (IsEditMode = false)
            if (!value)
            {
                _ = GeneratePdfPreviewAsync();
            }
        }

        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                SelectedSessionId = value.SessionId;
                _ = OnSessionSelectedAsync(SelectedSessionId);
                IsDrawerOpen = false;
            }
        }

        // Live automatic updates when switching cards, headers, or curriculum nodes
        partial void OnActiveCardChanged(TeachingCardModel? value) => InvalidatePdfPreview();
        partial void OnTeacherNameChanged(string value) => InvalidatePdfPreview();
        partial void OnSchoolNameChanged(string value) => InvalidatePdfPreview();
        partial void OnSelectedGradeChanged(string value) => InvalidatePdfPreview();
        partial void OnActiveSequenceTitleChanged(string value) => InvalidatePdfPreview();
        partial void OnActiveSectionTitleChanged(string value) => InvalidatePdfPreview();
        partial void OnActiveSessionTitleChanged(string value) => InvalidatePdfPreview();

        // Optional: Live updates for timeline edits
        partial void OnWarmerActivitiesChanged(string value) => InvalidatePdfPreview();
        partial void OnInstallActivitiesChanged(string value) => InvalidatePdfPreview();
        partial void OnAssessmentActivitiesChanged(string value) => InvalidatePdfPreview();

        #endregion

        //Done
        #region PDF Preview Generation

        private void InvalidatePdfPreview()
        {
            // Only re-render automatically if we are currently viewing the preview
            if (!IsEditMode)
            {
                _ = GeneratePdfPreviewAsync();
            }
        }

        private async Task GeneratePdfPreviewAsync()
        {
            if (ActiveCard == null)
            {
                PreviewStatusText = "No active card selected for preview.";
                return;
            }

            try
            {
                IsPreviewLoading = true;
                PreviewStatusText = "Rendering PDF pages...";
                PreviewPages.Clear();

                // Build your QuestPDF document using current view model state
                var pdfDoc = new TeachingCardPdfDocument(
                    ActiveCard,
                    TeacherName,
                    SchoolName,
                    SelectedGrade,
                    ActiveSequenceTitle,
                    ActiveSectionTitle,
                    ActiveSessionTitle
                );

                // Render PDF pages off the UI thread via PDFium + SkiaSharp service
                var pageImages = await Task.Run(() => PdfRasterizerService.RenderPdfPages(pdfDoc));

                // Populate UI collection
                PreviewPages.Clear();
                foreach (var bmp in pageImages)
                {
                    PreviewPages.Add(bmp);
                }
            }
            catch (Exception ex)
            {
                PreviewStatusText = $"Failed to render preview: {ex.Message}";
            }
            finally
            {
                IsPreviewLoading = false;
            }
        }

        #endregion

        //Done
        #region Navigation Commands

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        #endregion

        //Done
        #region Drawer Commands

        [RelayCommand]
        private void ToggleDrawer() => IsDrawerOpen = !IsDrawerOpen;

        [RelayCommand]
        private void OpenDrawer() => IsDrawerOpen = true;

        [RelayCommand]
        private void CloseDrawer() => IsDrawerOpen = false;

        #endregion

        //Done
        #region View Mode Commands (Edit / Preview)

        [RelayCommand]
        private void OpenPdfCustomizer()
        {
            if (ActiveCard == null)
                return;

            IsPdfCustomizerVisible = true;
        }

        [RelayCommand]
        private void ClosePdfCustomizer()
        {
            IsPdfCustomizerVisible = false;
        }

        [RelayCommand]
        private void SwitchToPreviewMode()
        {
            if (IsEditMode)
            {
                SyncCanvasToActiveCard();
            }
            IsEditMode = false;
            StatusMessage = "Switched to Preview Mode";
        }

        [RelayCommand]
        private void SwitchToEditMode()
        {
            IsEditMode = true;
            StatusMessage = "Switched to Edit Mode";
        }

        [RelayCommand]
        private void Edit()
        {
            if (IsEditMode)
                SwitchToPreviewMode();
            else
                SwitchToEditMode();
        }

        #endregion

        //Done
        #region Syllabus & Session Management Commands

        [RelayCommand]
        public async Task LoadSyllabusTreeAsync()
        {
            CurriculumNodes.Clear();

            try
            {
                var sequences = await _dbContext.Set<SequenceModel>()
                    .AsNoTracking()
                    .Where(s => s.Level == SelectedGrade)
                    .Include(s => s.Sections)
                        .ThenInclude(sec => sec.Sessions)
                    .OrderBy(s => s.SequenceIndex)
                    .ToListAsync();

                foreach (var seq in sequences)
                {
                    var seqNode = new CurriculumNodeViewModel { Title = seq.SequenceTitle };

                    foreach (var sec in seq.Sections)
                    {
                        var secNode = new CurriculumNodeViewModel { Title = sec.SectionTitle };

                        foreach (var sess in sec.Sessions)
                        {
                            var sessNode = new CurriculumNodeViewModel
                            {
                                Title = sess.SessionTypeName,
                                SessionId = sess.Id
                            };
                            secNode.Children.Add(sessNode);
                        }
                        seqNode.Children.Add(secNode);
                    }
                    CurriculumNodes.Add(seqNode);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading syllabus: {ex.Message}";
            }
        }

        private async Task OnSessionSelectedAsync(int sessionId)
        {
            try
            {
                var sessionEntity = await _dbContext.Set<SessionModel>()
                    .AsNoTracking()
                    .Include(s => s.Section!)
                        .ThenInclude(sec => sec!.Sequence)
                    .FirstOrDefaultAsync(s => s.Id == sessionId);

                if (sessionEntity?.Section?.Sequence != null)
                {
                    ActiveSequenceTitle = sessionEntity.Section.Sequence.SequenceTitle;
                    ActiveSectionTitle = sessionEntity.Section.SectionTitle;
                    ActiveSessionTitle = sessionEntity.SessionTypeName;
                }

                await FetchCardsForCurrentSessionAsync();

                var defaultCard = AvailableCards.FirstOrDefault(c => c.IsActiveCard) ?? AvailableCards.FirstOrDefault();
                if (defaultCard != null)
                {
                    SelectCard(defaultCard);
                }
                else
                {
                    ClearWorkspaceFields();
                    StatusMessage = $"Session selected: '{ActiveSessionTitle}'. No card yet. Create one in Library!";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading session metadata: {ex.Message}";
            }
        }

        #endregion

        //Done
        #region Library & Card Operations Commands

        [RelayCommand]
        private void OpenLibrary()
        {
            if (SelectedSessionId <= 0)
            {
                StatusMessage = "Please select a lesson session from the syllabus drawer first!";
                return;
            }

            _ = FetchCardsForCurrentSessionAsync();
            IsLibraryOverlayOpen = true;
        }

        [RelayCommand]
        private void CloseLibrary() => IsLibraryOverlayOpen = false;

        [RelayCommand]
        private void ToggleLibraryOverlay() => IsLibraryOverlayOpen = !IsLibraryOverlayOpen;

        [RelayCommand]
        private async Task CreateNewCardAsync()
        {
            if (SelectedSessionId <= 0) return;

            string baseTitle = "Card Version";
            int count = AvailableCards.Count + 1;
            string newTitle = $"{baseTitle} {count}";

            while (AvailableCards.Any(c => c.CardTitle.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
            {
                count++;
                newTitle = $"{baseTitle} {count}";
            }

            var newCard = new TeachingCardModel
            {
                SessionModelId = SelectedSessionId,
                CardTitle = newTitle,
                IsActiveCard = AvailableCards.Count == 0,
                Domains = "Oral Comprehension / Oral Production",
                Materials = "Flashcards - White Board - Audio Speakers",
                WarmerTiming = "10 mn",
                WarmerInteraction = "T-L",
                InstallTiming = "25 mn",
                InstallInteraction = "T-L / L-L",
                AssessmentTiming = "10 mn",
                AssessmentInteraction = "T-L"
            };

            _dbContext.Set<TeachingCardModel>().Add(newCard);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();
            SelectCard(newCard);
        }

        [RelayCommand]
        private void SelectCard(TeachingCardModel? card)
        {
            if (card == null) return;

            ActiveCard = card;

            Domains = string.IsNullOrEmpty(card.Domains) ? "Oral Comprehension / Oral Production" : card.Domains;
            Materials = string.IsNullOrEmpty(card.Materials) ? "Flashcards - White Board - Audio Speakers" : card.Materials;
            TargetCompetence = card.TargetCompetence ?? string.Empty;
            SessionObjective = card.SessionObjective ?? string.Empty;
            SubsidiaryObjective = card.SubsidiaryObjective ?? string.Empty;
            AnticipatedProblems = card.AnticipatedProblems ?? string.Empty;
            Solutions = card.Solutions ?? string.Empty;

            IntellectualCompetency = card.IntellectualCompetency ?? string.Empty;
            MethodologicalCompetency = card.MethodologicalCompetency ?? string.Empty;
            CommunicativeCompetency = card.CommunicativeCompetency ?? string.Empty;
            PersonalSocialCompetency = card.PersonalSocialCompetency ?? string.Empty;

            WarmerTiming = string.IsNullOrEmpty(card.WarmerTiming) ? "10 mn" : card.WarmerTiming;
            WarmerActivities = card.WarmerActivities ?? string.Empty;
            WarmerInteraction = string.IsNullOrEmpty(card.WarmerInteraction) ? "T-L" : card.WarmerInteraction;

            InstallTiming = string.IsNullOrEmpty(card.InstallTiming) ? "25 mn" : card.InstallTiming;
            InstallActivities = card.InstallActivities ?? string.Empty;
            InstallInteraction = string.IsNullOrEmpty(card.InstallInteraction) ? "T-L / L-L" : card.InstallInteraction;

            AssessmentTiming = string.IsNullOrEmpty(card.AssessmentTiming) ? "10 mn" : card.AssessmentTiming;
            AssessmentActivities = card.AssessmentActivities ?? string.Empty;
            AssessmentInteraction = string.IsNullOrEmpty(card.AssessmentInteraction) ? "T-L" : card.AssessmentInteraction;

            IsLibraryOverlayOpen = false;
            StatusMessage = $"Loaded Card: '{card.CardTitle}'";
        }

        [RelayCommand]
        private async Task ToggleSetActiveCardAsync(TeachingCardModel? card)
        {
            if (card == null || SelectedSessionId <= 0) return;

            try
            {
                var allSessionCards = await _dbContext.Set<TeachingCardModel>()
                    .Where(c => c.SessionModelId == SelectedSessionId)
                    .ToListAsync();

                foreach (var c in allSessionCards)
                {
                    c.IsActiveCard = (c.Id == card.Id);
                }

                await _dbContext.SaveChangesAsync();
                await FetchCardsForCurrentSessionAsync();

                StatusMessage = $"Set '{card.CardTitle}' as Default Card for live class!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error setting default card: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task DuplicateCardAsync(TeachingCardModel? card)
        {
            if (card == null) return;

            string dupTitle = $"{card.CardTitle} (Copy)";
            int counter = 1;
            while (AvailableCards.Any(c => c.CardTitle.Equals(dupTitle, StringComparison.OrdinalIgnoreCase)))
            {
                counter++;
                dupTitle = $"{card.CardTitle} (Copy {counter})";
            }

            var duplicate = new TeachingCardModel
            {
                SessionModelId = card.SessionModelId,
                CardTitle = dupTitle,
                IsActiveCard = false,
                Domains = card.Domains,
                Materials = card.Materials,
                TargetCompetence = card.TargetCompetence,
                SessionObjective = card.SessionObjective,
                SubsidiaryObjective = card.SubsidiaryObjective,
                AnticipatedProblems = card.AnticipatedProblems,
                Solutions = card.Solutions,
                IntellectualCompetency = card.IntellectualCompetency,
                MethodologicalCompetency = card.MethodologicalCompetency,
                CommunicativeCompetency = card.CommunicativeCompetency,
                PersonalSocialCompetency = card.PersonalSocialCompetency,
                WarmerTiming = card.WarmerTiming,
                WarmerActivities = card.WarmerActivities,
                WarmerInteraction = card.WarmerInteraction,
                InstallTiming = card.InstallTiming,
                InstallActivities = card.InstallActivities,
                InstallInteraction = card.InstallInteraction,
                AssessmentTiming = card.AssessmentTiming,
                AssessmentActivities = card.AssessmentActivities,
                AssessmentInteraction = card.AssessmentInteraction
            };

            _dbContext.Set<TeachingCardModel>().Add(duplicate);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();
            StatusMessage = $"Duplicated card to '{dupTitle}'";
        }

        [RelayCommand]
        private async Task RemoveCardAsync(TeachingCardModel? card)
        {
            if (card == null) return;

            _dbContext.Set<TeachingCardModel>().Remove(card);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();

            if (ActiveCard?.Id == card.Id)
            {
                var nextCard = AvailableCards.FirstOrDefault();
                if (nextCard != null)
                {
                    SelectCard(nextCard);
                }
                else
                {
                    ActiveCard = null;
                    ClearWorkspaceFields();
                }
            }

            StatusMessage = "Card removed successfully.";
        }

        private async Task FetchCardsForCurrentSessionAsync()
        {
            try
            {
                AvailableCards.Clear();
                OnPropertyChanged(nameof(SessionWorksheets));
                var cards = await _dbContext.Set<TeachingCardModel>()
                    .Where(c => c.SessionModelId == SelectedSessionId)
                    .ToListAsync();

                foreach (var card in cards)
                {
                    AvailableCards.Add(card);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error fetching cards: {ex.Message}";
            }
        }

        #endregion

        //Done
        #region Rename Modal Commands

        [RelayCommand]
        private void OpenRenameDialog(TeachingCardModel? card)
        {
            if (card == null) return;

            _cardToRename = card;
            RenameInputText = card.CardTitle;
            RenameErrorMessage = string.Empty;
            IsRenameModalOpen = true;
        }

        [RelayCommand]
        private void CancelRename()
        {
            IsRenameModalOpen = false;
            _cardToRename = null;
            RenameInputText = string.Empty;
            RenameErrorMessage = string.Empty;
        }

        [RelayCommand]
        private async Task ConfirmRenameAsync()
        {
            var cardToRename = _cardToRename;
            if (cardToRename == null) return;

            string cleanName = RenameInputText.Trim();

            if (string.IsNullOrWhiteSpace(cleanName))
            {
                RenameErrorMessage = "Title cannot be empty.";
                return;
            }

            bool exists = AvailableCards.Any(c => c.Id != cardToRename.Id &&
                                                  c.CardTitle.Equals(cleanName, StringComparison.OrdinalIgnoreCase));
            if (exists)
            {
                RenameErrorMessage = "A card with this title already exists in this lesson!";
                return;
            }

            try
            {
                var dbCard = await _dbContext.Set<TeachingCardModel>().FindAsync(cardToRename.Id);
                if (dbCard != null)
                {
                    dbCard.CardTitle = cleanName;
                    await _dbContext.SaveChangesAsync();
                }

                if (ActiveCard?.Id == cardToRename.Id)
                {
                    ActiveCard.CardTitle = cleanName;
                }

                IsRenameModalOpen = false;
                _cardToRename = null;
                await FetchCardsForCurrentSessionAsync();
                StatusMessage = $"Renamed card to '{cleanName}'";
            }
            catch (Exception ex)
            {
                RenameErrorMessage = $"Rename error: {ex.Message}";
            }
        }

        #endregion

        //Done
        #region AI Commands

        [RelayCommand]
        public async Task GenerateWarmerAiAsync()
        {
            if (IsAiBusy()) return;

            try
            {
                StatusMessage = "Initializing AI Model for Warmer...";
                string prompt = BuildAiPrompt("Warmer / Hook Stage", "5-10 minutes", "Generate 1 short, engaging lead-in activity or quick review game to activate prior knowledge.");

                StatusMessage = "Generating Warmer stage with AI...";
                WarmerActivities = string.Empty;

                await foreach (var token in LocalQwenAiService.Instance.GenerateContentStreamAsync(prompt))
                {
                    WarmerActivities += token;
                }

                StatusMessage = "Warmer activities generated successfully!";
            }
            catch (FileNotFoundException)
            {
                StatusMessage = "AI Model file missing. Please check model path in Settings.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Warmer AI Error: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task GenerateInstallActivitiesAiAsync()
        {
            if (IsAiBusy()) return;

            try
            {
                StatusMessage = "Initializing AI Model for Practice Activities...";
                string prompt = BuildAiPrompt("Install / Practice Stage", "20-25 minutes", "Generate 2-3 step-by-step core practice activities or interactive tasks suitable for young learners.");

                StatusMessage = "Generating Installation Activities with AI...";
                InstallActivities = string.Empty;

                await foreach (var token in LocalQwenAiService.Instance.GenerateContentStreamAsync(prompt))
                {
                    InstallActivities += token;
                }

                StatusMessage = "Install activities generated successfully!";
            }
            catch (FileNotFoundException)
            {
                StatusMessage = "AI Model file missing. Please check model path in Settings.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Install AI Error: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task GenerateAssessmentAiAsync()
        {
            if (IsAiBusy()) return;

            try
            {
                StatusMessage = "Initializing AI Model for Assessment...";
                string prompt = BuildAiPrompt("Assessment / Closure Stage", "5-10 minutes", "Generate 1 quick exit ticket, wrap-up check for understanding, or short formative assessment task.");

                StatusMessage = "Generating Assessment stage with AI...";
                AssessmentActivities = string.Empty;

                await foreach (var token in LocalQwenAiService.Instance.GenerateContentStreamAsync(prompt))
                {
                    AssessmentActivities += token;
                }

                StatusMessage = "Assessment activities generated successfully!";
            }
            catch (FileNotFoundException)
            {
                StatusMessage = "AI Model file missing. Please check model path in Settings.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Assessment AI Error: {ex.Message}";
            }
        }

        #region Helper Prompt Builders & Guards

        private bool IsAiBusy()
        {
            if (StatusMessage.StartsWith("Generating", StringComparison.OrdinalIgnoreCase) ||
                StatusMessage.StartsWith("Initializing AI", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }

        private string BuildAiPrompt(string stageName, string duration, string specificInstructions)
        {
            var sb = new System.Text.StringBuilder();

            sb.AppendLine($"Target Grade: {SelectedGrade}");
            sb.AppendLine($"Sequence/Unit: {ActiveSequenceTitle}");
            sb.AppendLine($"Section: {ActiveSectionTitle}");
            sb.AppendLine($"Lesson Session: {ActiveSessionTitle}");

            if (!string.IsNullOrWhiteSpace(SessionObjective))
                sb.AppendLine($"Main Lesson Objective: {SessionObjective}");

            if (!string.IsNullOrWhiteSpace(TargetCompetence))
                sb.AppendLine($"Target Competence: {TargetCompetence}");

            sb.AppendLine();
            sb.AppendLine($"Stage: {stageName} ({duration})");
            sb.AppendLine($"Instructions: {specificInstructions}");
            sb.AppendLine("Format: Clear bullet points using concise, age-appropriate English.");

            return sb.ToString();
        }

        #endregion

        #endregion

        #region Save & PDF Export Commands

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (SelectedSessionId <= 0)
            {
                StatusMessage = "Please select a session from the tree first!";
                return;
            }

            try
            {
                if (ActiveCard == null)
                {
                    ActiveCard = new TeachingCardModel
                    {
                        SessionModelId = SelectedSessionId,
                        CardTitle = "Default Card",
                        IsActiveCard = true
                    };
                    _dbContext.Set<TeachingCardModel>().Add(ActiveCard);
                }

                SyncCanvasToActiveCard();
                await _dbContext.SaveChangesAsync();

                string cachedPdfPath = _pdfService.GeneratePdfSilent(
                    ActiveCard,
                    TeacherName,
                    SchoolName,
                    SelectedGrade,
                    ActiveSequenceTitle,
                    ActiveSectionTitle,
                    ActiveSessionTitle
                );

                StatusMessage = $"Saved '{ActiveCard.CardTitle}' & updated PDF cache silently!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Save error: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task ExportAndPrintPdfAsync()
        {
            if (SelectedSessionId <= 0)
            {
                StatusMessage = "Please select a session from the drawer first!";
                return;
            }

            try
            {
                if (ActiveCard == null)
                {
                    ActiveCard = new TeachingCardModel
                    {
                        SessionModelId = SelectedSessionId,
                        CardTitle = "Default Card",
                        IsActiveCard = true
                    };
                    _dbContext.Set<TeachingCardModel>().Add(ActiveCard);
                }

                SyncCanvasToActiveCard();
                await _dbContext.SaveChangesAsync();

                string filePath = _pdfService.GeneratePdfSilent(
                    ActiveCard,
                    TeacherName,
                    SchoolName,
                    SelectedGrade,
                    ActiveSequenceTitle,
                    ActiveSectionTitle,
                    ActiveSessionTitle);

                StatusMessage = $"PDF Generated: {Path.GetFileName(filePath)}";
                _pdfService.OpenPdf(filePath);
            }
            catch (Exception ex)
            {
                StatusMessage = $"PDF Export Error: {ex.Message}";
            }
        }

        #endregion

        #region Alias & Compatibility Commands

        [RelayCommand]
        private async Task SetActiveStarWorksheetAsync(TeachingCardModel? card) => await ToggleSetActiveCardAsync(card);

        [RelayCommand]
        private void SelectAndLoadWorksheet(TeachingCardModel? card) => SelectCard(card);

        [RelayCommand]
        private async Task DuplicateWorksheetAsync(TeachingCardModel? card) => await DuplicateCardAsync(card);

        [RelayCommand]
        private void OpenRenameDialogForWorksheet(TeachingCardModel? card) => OpenRenameDialog(card);

        [RelayCommand]
        private async Task DeleteWorksheetFromLibraryAsync(TeachingCardModel? card) => await RemoveCardAsync(card);

        [RelayCommand]
        private void RenameCardAsync(TeachingCardModel? card) => OpenRenameDialog(card);

        [RelayCommand]
        private async Task PrintAsync() => await ExportAndPrintPdfAsync();

        #endregion

        #region Private Helper Methods

        private string NormalizeGradeToDbLevel(string? rawGrade)
        {
            if (string.IsNullOrWhiteSpace(rawGrade)) return "3AP";
            string clean = rawGrade.Trim().ToUpper();
            if (clean.Contains("3")) return "3AP";
            if (clean.Contains("4")) return "4AP";
            if (clean.Contains("5")) return "5AP";
            return "3AP";
        }

        private void ClearWorkspaceFields()
        {
            Domains = "Oral Comprehension / Oral Production";
            Materials = "Flashcards - White Board - Audio Speakers";
            TargetCompetence = string.Empty;
            SessionObjective = string.Empty;
            SubsidiaryObjective = string.Empty;
            AnticipatedProblems = string.Empty;
            Solutions = string.Empty;
            IntellectualCompetency = string.Empty;
            MethodologicalCompetency = string.Empty;
            CommunicativeCompetency = string.Empty;
            PersonalSocialCompetency = string.Empty;

            WarmerTiming = "10 mn";
            WarmerActivities = string.Empty;
            WarmerInteraction = "T-L";

            InstallTiming = "25 mn";
            InstallActivities = string.Empty;
            InstallInteraction = "T-L / L-L";

            AssessmentTiming = "10 mn";
            AssessmentActivities = string.Empty;
            AssessmentInteraction = "T-L";
        }

        private void SyncCanvasToActiveCard()
        {
            if (ActiveCard == null) return;

            ActiveCard.Domains = Domains;
            ActiveCard.Materials = Materials;
            ActiveCard.TargetCompetence = TargetCompetence;
            ActiveCard.SessionObjective = SessionObjective;
            ActiveCard.SubsidiaryObjective = SubsidiaryObjective;
            ActiveCard.AnticipatedProblems = AnticipatedProblems;
            ActiveCard.Solutions = Solutions;

            ActiveCard.IntellectualCompetency = IntellectualCompetency;
            ActiveCard.MethodologicalCompetency = MethodologicalCompetency;
            ActiveCard.CommunicativeCompetency = CommunicativeCompetency;
            ActiveCard.PersonalSocialCompetency = PersonalSocialCompetency;

            ActiveCard.WarmerTiming = WarmerTiming;
            ActiveCard.WarmerActivities = WarmerActivities;
            ActiveCard.WarmerInteraction = WarmerInteraction;

            ActiveCard.InstallTiming = InstallTiming;
            ActiveCard.InstallActivities = InstallActivities;
            ActiveCard.InstallInteraction = InstallInteraction;

            ActiveCard.AssessmentTiming = AssessmentTiming;
            ActiveCard.AssessmentActivities = AssessmentActivities;
            ActiveCard.AssessmentInteraction = AssessmentInteraction;
        }

        #endregion
    }
}
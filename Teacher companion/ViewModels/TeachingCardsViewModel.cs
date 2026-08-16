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
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class TeachingCardsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;
        private readonly PdfPrinterService _pdfService = new();

        // --- Auto-Filled Header Metadata ---
        [ObservableProperty]
        private string _teacherName = "Teacher";

        [ObservableProperty]
        private string _schoolName = "Primary School";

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

        // --- Floating Library Overlay State ---
        [ObservableProperty]
        private bool _isLibraryOverlayOpen = false;

        [ObservableProperty]
        private ObservableCollection<TeachingCardModel> _availableCards = new();

        [ObservableProperty]
        private TeachingCardModel? _activeCard;

        // --- Part 2: Objectives & Framework (Manual Entry) ---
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

        // --- Part 3: Procedure Timeline Steps (Manual Entry) ---
        [ObservableProperty]
        private string _warmerTiming = "10 mn";

        [ObservableProperty]
        private string _warmerActivities = string.Empty;

        [ObservableProperty]
        private string _warmerInteraction = "T-L";

        [ObservableProperty]
        private string _installTiming = "25 mn";

        [ObservableProperty]
        private string _installActivities = string.Empty;

        [ObservableProperty]
        private string _installInteraction = "T-L / L-L";

        [ObservableProperty]
        private string _assessmentTiming = "10 mn";

        [ObservableProperty]
        private string _assessmentActivities = string.Empty;

        [ObservableProperty]
        private string _assessmentInteraction = "T-L";

        // --- Syllabus Drawer Tree State ---
        [ObservableProperty]
        private CurriculumNodeViewModel? _selectedCurriculumNode;

        [ObservableProperty]
        private ObservableCollection<CurriculumNodeViewModel> _curriculumNodes = new();

        [ObservableProperty]
        private int _selectedSessionId = -1;

        // --- Rename Modal State ---
        [ObservableProperty]
        private bool _isRenameModalOpen = false;

        [ObservableProperty]
        private string _renameInputText = string.Empty;

        [ObservableProperty]
        private string _renameErrorMessage = string.Empty;

        private TeachingCardModel? _cardToRename;

        public TeachingCardsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

            // 1. Fetch Teacher/School/Grade from App Singleton Context
            TeacherName = "Teacher";
            SchoolName = "Primary School";

            string rawGrade = App.ClassData?.SelectedGrade ?? "3AP";
            SelectedGrade = NormalizeGradeToDbLevel(rawGrade);

            // 2. Populate Syllabus Tree using Grade
            _ = LoadSyllabusTreeAsync();
        }

        // --- COMMAND: SET ACTIVE / DEFAULT CARD (⭐) ---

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

        // --- RENAME MODAL ACTIONS ---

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

        private string NormalizeGradeToDbLevel(string? rawGrade)
        {
            if (string.IsNullOrWhiteSpace(rawGrade)) return "3AP";
            string clean = rawGrade.Trim().ToUpper();
            if (clean.Contains("3")) return "3AP";
            if (clean.Contains("4")) return "4AP";
            if (clean.Contains("5")) return "5AP";
            return "3AP";
        }

        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                SelectedSessionId = value.SessionId;
                _ = OnSessionSelectedAsync(SelectedSessionId);
            }
        }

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
        private void CloseLibrary()
        {
            IsLibraryOverlayOpen = false;
        }

        private async Task FetchCardsForCurrentSessionAsync()
        {
            try
            {
                AvailableCards.Clear();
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

        [RelayCommand]
        private async Task RenameCardAsync(TeachingCardModel? card)
        {
            if (card == null) return;
            StatusMessage = $"Rename active for '{card.CardTitle}'";
            await Task.CompletedTask;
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

        [RelayCommand]
        private void Edit()
        {
            StatusMessage = "Edit Mode Active on Canvas";
        }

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
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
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
    }
}
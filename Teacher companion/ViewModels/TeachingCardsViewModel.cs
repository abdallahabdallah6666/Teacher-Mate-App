using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using HtmlAgilityPack;
using System.Net;

namespace Teacher_companion.ViewModels
{
    public partial class TeachingCardsViewModel : ViewModelBase
    {
        #region Fields & Services

            private readonly IWindowService _windowService;
            private readonly AppDbContext _dbContext;
            private readonly PdfPrinterService _pdfService = new();
            private TeachingCardModel? _cardToRename;

            private bool _isAiBusy;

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

            _ = InitializeSyllabusAndSelectFirstSessionAsync();
        }

        private async Task InitializeSyllabusAndSelectFirstSessionAsync()
        {
            await LoadSyllabusTreeAsync();

            // Traverse the loaded tree hierarchy to find the first valid SessionId
            var firstSessionId = CurriculumNodes
                .SelectMany(seq => seq.Children)      // Traverse Sections
                .SelectMany(sec => sec.Children)      // Traverse Sessions
                .FirstOrDefault(sess => sess.SessionId > 0)
                ?.SessionId;

            if (firstSessionId.HasValue && firstSessionId.Value > 0)
            {
                SelectedSessionId = firstSessionId.Value;
                await OnSessionSelectedAsync(firstSessionId.Value);
            }
        }

        #endregion

        #region Observable Propreties - AI alert

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isAlertModalOpen = false;

        [ObservableProperty]
        private string _alertMessageText = "Don't forget to enter a Session Objective first so the AI knows what to generate!";

        [ObservableProperty]
        private string _alertTitleText = "Notice";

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

        #endregion

        #region Observable Properties - Syllabus Drawer Tree

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isDrawerOpen = true;

        [ObservableProperty]
        private CurriculumNodeViewModel? _selectedCurriculumNode;

        [ObservableProperty]
        private ObservableCollection<CurriculumNodeViewModel> _curriculumNodes = new();

        [ObservableProperty]
        private int _selectedSessionId = -1;

        #endregion

        #region Observable Properties - Library & Cards Overlay

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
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

        #region Property Change Handlers

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isEditorLoading = true;

        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                SelectedSessionId = value.SessionId;
                _ = OnSessionSelectedAsync(SelectedSessionId);
                IsDrawerOpen = false;
            }
        }

        partial void OnActiveCardChanged(TeachingCardModel? value)
        {
            if (value != null)
            {

            }
        }

        public bool IsWebViewOpen => !(IsDrawerOpen || IsLibraryOverlayOpen || IsAlertModalOpen) && !IsEditorLoading;

        #endregion

        #region Navigation Commands

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        #endregion

        #region Drawer Commands

        [RelayCommand]
        private void ToggleDrawer() => IsDrawerOpen = !IsDrawerOpen;

        [RelayCommand]
        private void OpenDrawer() => IsDrawerOpen = true;

        [RelayCommand]
        private void CloseDrawer() => IsDrawerOpen = false;

        #endregion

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
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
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

                var defaultCard = AvailableCards.FirstOrDefault(c => c.IsActiveCard)
                                  ?? AvailableCards.FirstOrDefault();

                if (defaultCard != null)
                {
                    SelectCard(defaultCard);
                }
                else
                {
                    ActiveCard = null;
                }
            }
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
            }
        }

        #endregion

        #region Library & Card Operations Commands

        [RelayCommand]
        private void OpenLibrary()
        {
            if (SelectedSessionId <= 0)
            {
                return;
            }

            _ = FetchCardsForCurrentSessionAsync();
            IsLibraryOverlayOpen = true;
        }

        [RelayCommand]
        private async Task CloseLibraryAsync() 
        {
            foreach(var card in AvailableCards)
            {
                if(card.CardTitle == ActiveCard.CardTitle)
                {
                    IsLibraryOverlayOpen = false;
                    return;
                }
            }

            if (AvailableCards.Count > 0)
            {
                ActiveCard = AvailableCards[0];
                IsLibraryOverlayOpen = false;
            }
            else
            {
                await CreateNewCardAsync();
                ActiveCard = AvailableCards[0];
                IsLibraryOverlayOpen = false;
            }
        } 

        [RelayCommand]
        private async Task CreateNewCardAsync()
        {
            if (SelectedSessionId <= 0)
                return;

            string baseTitle = "Card Version";
            int count = AvailableCards.Count + 1;
            string newTitle = $"{baseTitle} {count}";

            while (AvailableCards.Any(c =>
                c.CardTitle.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
            {
                count++;
                newTitle = $"{baseTitle} {count}";
            }

            // ============================================================
            // LOAD DEFAULT TEMPLATE
            // ============================================================

            string templatePath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "teaching-card-template.html");

            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException(
                    "The Teaching Card template could not be found.",
                    templatePath);
            }

            string templateHtml = await File.ReadAllTextAsync(templatePath);

            // ============================================================
            // FILL APP-CONTROLLED FIELDS
            // ============================================================

            var sessionDetails = SessionCompetencyProvider.GetDetails(ActiveSessionTitle);

            string domain = sessionDetails?.Domain ?? string.Empty;
            string competence = sessionDetails?.Competence ?? string.Empty;

            // 2. Perform replacements with HTML encoding for all user & provider strings
            templateHtml = templateHtml
                .Replace("{{TeacherName}}", System.Net.WebUtility.HtmlEncode(TeacherName ?? string.Empty))
                .Replace("{{SchoolName}}", System.Net.WebUtility.HtmlEncode(SchoolName ?? string.Empty))
                .Replace("{{SelectedGrade}}", System.Net.WebUtility.HtmlEncode(GradeNameParser(SelectedGrade) ?? string.Empty))
                .Replace("{{ActiveSequenceTitle}}", System.Net.WebUtility.HtmlEncode(ActiveSequenceTitle ?? string.Empty))
                .Replace("{{ActiveSectionTitle}}", System.Net.WebUtility.HtmlEncode(ActiveSectionTitle ?? string.Empty))
                .Replace("{{ActiveSessionTitle}}", System.Net.WebUtility.HtmlEncode(ActiveSessionTitle ?? string.Empty))
                .Replace("{{Domains}}", System.Net.WebUtility.HtmlEncode(domain))
                .Replace("{{TargetComptence}}", System.Net.WebUtility.HtmlEncode(competence));

            // ============================================================
            // CREATE CARD
            // ============================================================

            var newCard = new TeachingCardModel
            {
                SessionModelId = SelectedSessionId,
                CardTitle = newTitle,
                IsActiveCard = AvailableCards.Count == 0,
                HtmlContent = templateHtml
            };

            _dbContext.Set<TeachingCardModel>().Add(newCard);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();

        }

        [RelayCommand]
        private void SelectCard(TeachingCardModel? card)
        {
            if (card == null) return;

            ActiveCard = card;

            IsLibraryOverlayOpen = false;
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
            }
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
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
                HtmlContent = card.HtmlContent
            };

            _dbContext.Set<TeachingCardModel>().Add(duplicate);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();
        }

        [RelayCommand]
        private async Task RemoveCardAsync(TeachingCardModel? card)
        {
            if (card == null) return;

            if (card.IsActiveCard)
            {
                foreach(var teachingcard in AvailableCards)
                {
                    if (!teachingcard.IsActiveCard)
                    {
                        teachingcard.IsActiveCard = true;
                        break;
                    }
                }
            }
            _dbContext.Set<TeachingCardModel>().Remove(card);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();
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
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
            }
        }

        #endregion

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

            bool exists = AvailableCards.Any(c =>
                c.Id != cardToRename.Id &&
                c.CardTitle.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                RenameErrorMessage = "A card with this title already exists in this lesson!";
                return;
            }

            try
            {
                var dbCard = await _dbContext.Set<TeachingCardModel>()
                    .FindAsync(cardToRename.Id);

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
            }
            catch (Exception ex)
            {
                RenameErrorMessage = $"Rename error: {ex.Message}";
            }
        }

        #endregion

        #region Generate With Ai Command

        [RelayCommand]
        private void GenerateWithAi()
        {
            if (ActiveCard == null)
                return;

            if(IsCellEmptyById(ActiveCard.HtmlContent, "SessionObj"))
            {
                IsAlertModalOpen = true;
                return;
            }

        }

        [RelayCommand]
        private void AcknowledgeAlert() { IsAlertModalOpen = false; }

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

        private string GradeNameParser(string? rawGrade)
        {
            string GradeName = NormalizeGradeToDbLevel(rawGrade);
            if(NormalizeGradeToDbLevel(rawGrade).Contains("3"))
            {
                GradeName = "3PS";
            }
            else if(NormalizeGradeToDbLevel(rawGrade).Contains("4"))
            {
                GradeName = "4PS";
            }
            else if(NormalizeGradeToDbLevel(rawGrade).Contains("5"))
            {
                GradeName = "5PS";
            }

            return GradeName;
        }
        public static bool IsCellEmptyById(string htmlContent, string elementId)
        {
            if (string.IsNullOrWhiteSpace(htmlContent)) return true;

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);

            // Find element with matching id attribute
            var cellNode = doc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");

            if (cellNode == null)
                return true; // Cell missing from HTML

            // Decode HTML entities (e.g. &nbsp;) and check for whitespace
            string decodedText = WebUtility.HtmlDecode(cellNode.InnerText);
            return string.IsNullOrWhiteSpace(decodedText);
        }

        #endregion
    }
}
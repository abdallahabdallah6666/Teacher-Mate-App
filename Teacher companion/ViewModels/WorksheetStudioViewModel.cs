using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class WorksheetStudioViewModel : ViewModelBase
    {
        #region Fields & Services

        private readonly IWindowService _windowService;
        private WorksheetModel? _cardToRename;
        private CancellationTokenSource? _autoSaveCts;

        #endregion

        #region Constructor

        public WorksheetStudioViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            TeacherName = App.AccountService.FullName;
            SchoolName = App.AccountService.Schools.FirstOrDefault() ?? string.Empty;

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

        #region Observable Properties - AI Overlays

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isAlertModalOpen = false;

        [ObservableProperty]
        private string _alertMessageText = "Don't forget to enter a Session Objective first so the AI knows what to generate!";

        [ObservableProperty]
        private string _alertTitleText = "Notice";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isAiGenerating;

        [ObservableProperty]
        private string _aiStatusMessage = "Generating teaching card content...";

        #endregion

        #region Observable Properties - Header & Metadata

        [ObservableProperty]
        private string _teacherName = string.Empty;

        [ObservableProperty]
        private string _schoolName = string.Empty;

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
        private ObservableCollection<WorksheetModel> _availableCards = new();

        [ObservableProperty]
        private WorksheetModel? _activeCard;

        // Alias getter for XAML bindings using SessionWorksheets
        public ObservableCollection<WorksheetModel> SessionWorksheets => AvailableCards;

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

        partial void OnActiveCardChanged(WorksheetModel? value)
        {
            if (value != null)
            {
                ActiveCard = value;
            }
        }

        public bool IsWebViewOpen => !(IsDrawerOpen || IsLibraryOverlayOpen || IsAlertModalOpen || IsAiGenerating) && !IsEditorLoading;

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
                var sequences = await RunDbAsync(async db =>
                    await db.Set<SequenceModel>()
                        .AsNoTracking()
                        .Where(s => s.Level == SelectedGrade)
                        .Include(s => s.Sections)
                            .ThenInclude(sec => sec.Sessions)
                        .OrderBy(s => s.SequenceIndex)
                        .ToListAsync());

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
                // Intentionally ignored
            }
        }

        private async Task OnSessionSelectedAsync(int sessionId)
        {
            try
            {
                var sessionEntity = await RunDbAsync(async db =>
                    await db.Set<SessionModel>()
                        .AsNoTracking()
                        .Include(s => s.Section!)
                            .ThenInclude(sec => sec!.Sequence)
                        .FirstOrDefaultAsync(s => s.Id == sessionId));

                if (sessionEntity?.Section?.Sequence != null)
                {
                    ActiveSequenceTitle = sessionEntity.Section.Sequence.SequenceTitle;
                    ActiveSectionTitle = sessionEntity.Section.SectionTitle;
                    ActiveSessionTitle = sessionEntity.SessionTypeName;
                }

                await FetchCardsForCurrentSessionAsync();

                var defaultCard = AvailableCards.FirstOrDefault(c => c.IsActiveWorksheet)
                                  ?? AvailableCards.FirstOrDefault();

                if (defaultCard != null)
                {
                    SelectCard(defaultCard);
                }
                else
                {
                    await CreateNewCardAsync();
                    if (AvailableCards.Count > 0)
                    {
                        ActiveCard = AvailableCards[0];
                    }
                }
            }
            catch (Exception)
            {
                // Intentionally ignored
            }
        }

        #endregion

        #region Library & Card Operations Commands

        [RelayCommand]
        private void OpenLibrary()
        {
            if (SelectedSessionId <= 0) return;

            _ = FetchCardsForCurrentSessionAsync();
            IsLibraryOverlayOpen = true;
        }

        [RelayCommand]
        private async Task CloseLibraryAsync()
        {
            if (ActiveCard == null) return;

            if (AvailableCards.Any(card => card.WorksheetTitle == ActiveCard.WorksheetTitle))
            {
                IsLibraryOverlayOpen = false;
                return;
            }

            if (AvailableCards.Count > 0)
            {
                ActiveCard = AvailableCards[0];
                IsLibraryOverlayOpen = false;
            }
            else
            {
                await CreateNewCardAsync();
                if (AvailableCards.Count > 0)
                {
                    ActiveCard = AvailableCards[0];
                }
                IsLibraryOverlayOpen = false;
            }
        }

        [RelayCommand]
        private async Task CreateNewCardAsync()
        {
            if (SelectedSessionId <= 0) return;

            string baseTitle = "Card Version";
            int count = AvailableCards.Count + 1;
            string newTitle = $"{baseTitle} {count}";

            while (AvailableCards.Any(c => c.WorksheetTitle.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
            {
                count++;
                newTitle = $"{baseTitle} {count}";
            }

            // Load default template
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

            // Fill app-controlled fields
            var sessionDetails = SessionCompetencyProvider.GetDetails(ActiveSessionTitle);
            string domain = sessionDetails?.Domain ?? string.Empty;
            string competence = sessionDetails?.Competence ?? string.Empty;

            templateHtml = templateHtml
                .Replace("{{TeacherName}}", WebUtility.HtmlEncode(TeacherName ?? string.Empty))
                .Replace("{{SchoolName}}", WebUtility.HtmlEncode(SchoolName ?? string.Empty))
                .Replace("{{SelectedGrade}}", WebUtility.HtmlEncode(GradeNameParser(SelectedGrade) ?? string.Empty))
                .Replace("{{ActiveSequenceTitle}}", WebUtility.HtmlEncode(ActiveSequenceTitle ?? string.Empty))
                .Replace("{{ActiveSectionTitle}}", WebUtility.HtmlEncode(ActiveSectionTitle ?? string.Empty))
                .Replace("{{ActiveSessionTitle}}", WebUtility.HtmlEncode(ActiveSessionTitle ?? string.Empty))
                .Replace("{{Domains}}", WebUtility.HtmlEncode(domain))
                .Replace("{{TargetComptence}}", WebUtility.HtmlEncode(competence));

            var newCard = new WorksheetModel
            {
                SessionModelId = SelectedSessionId,
                WorksheetTitle = newTitle,
                IsActiveWorksheet = AvailableCards.Count == 0,
                HtmlContent = templateHtml
            };

            await RunDbAsync(async db =>
            {
                db.Set<WorksheetModel>().Add(newCard);
                await db.SaveChangesAsync();
            });

            await FetchCardsForCurrentSessionAsync();
        }

        [RelayCommand]
        private void SelectCard(WorksheetModel? card)
        {
            if (card == null) return;

            ActiveCard = card;
            IsLibraryOverlayOpen = false;
        }

        [RelayCommand]
        private async Task ToggleSetActiveCardAsync(WorksheetModel? card)
        {
            if (card == null || SelectedSessionId <= 0) return;

            try
            {
                await RunDbAsync(async db =>
                {
                    var allSessionCards = await db.Set<WorksheetModel>()
                        .Where(c => c.SessionModelId == SelectedSessionId)
                        .ToListAsync();

                    foreach (var c in allSessionCards)
                    {
                        c.IsActiveWorksheet = (c.Id == card.Id);
                    }

                    await db.SaveChangesAsync();
                });

                await FetchCardsForCurrentSessionAsync();
            }
            catch (Exception)
            {
                // Intentionally ignored
            }
        }

        [RelayCommand]
        private async Task DuplicateCardAsync(WorksheetModel? card)
        {
            if (card == null) return;

            string dupTitle = $"{card.WorksheetTitle} (Copy)";
            int counter = 1;

            while (AvailableCards.Any(c => c.WorksheetTitle.Equals(dupTitle, StringComparison.OrdinalIgnoreCase)))
            {
                counter++;
                dupTitle = $"{card.WorksheetTitle} (Copy {counter})";
            }

            var duplicate = new WorksheetModel
            {
                SessionModelId = card.SessionModelId,
                WorksheetTitle = dupTitle,
                IsActiveWorksheet = false,
                HtmlContent = card.HtmlContent
            };

            await RunDbAsync(async db =>
            {
                db.Set<WorksheetModel>().Add(duplicate);
                await db.SaveChangesAsync();
            });

            await FetchCardsForCurrentSessionAsync();
        }

        [RelayCommand]
        private async Task RemoveCardAsync(WorksheetModel? card)
        {
            if (card == null) return;

            await RunDbAsync(async db =>
            {
                if (card.IsActiveWorksheet)
                {
                    var activeReplacement = await db.Set<WorksheetModel>()
                        .Where(c => c.SessionModelId == SelectedSessionId && c.Id != card.Id)
                        .FirstOrDefaultAsync();

                    if (activeReplacement != null)
                    {
                        activeReplacement.IsActiveWorksheet = true;
                    }
                }

                var entityToRemove = await db.Set<WorksheetModel>().FindAsync(card.Id);
                if (entityToRemove != null)
                {
                    db.Set<WorksheetModel>().Remove(entityToRemove);
                    await db.SaveChangesAsync();
                }
            });

            await FetchCardsForCurrentSessionAsync();
        }

        private async Task FetchCardsForCurrentSessionAsync()
        {
            try
            {
                AvailableCards.Clear();
                OnPropertyChanged(nameof(SessionWorksheets));

                var cards = await RunDbAsync(async db =>
                    await db.Set<WorksheetModel>()
                        .AsNoTracking()
                        .Where(c => c.SessionModelId == SelectedSessionId)
                        .ToListAsync());

                foreach (var card in cards)
                {
                    AvailableCards.Add(card);
                }
            }
            catch (Exception)
            {
                // Intentionally ignored
            }
        }

        #endregion

        #region Rename Modal Commands

        [RelayCommand]
        private void OpenRenameDialog(WorksheetModel? card)
        {
            if (card == null) return;

            _cardToRename = card;
            RenameInputText = card.WorksheetTitle;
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
            if (_cardToRename == null) return;

            string cleanName = RenameInputText.Trim();

            if (string.IsNullOrWhiteSpace(cleanName))
            {
                RenameErrorMessage = "Title cannot be empty.";
                return;
            }

            bool exists = AvailableCards.Any(c =>
                c.Id != _cardToRename.Id &&
                c.WorksheetTitle.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                RenameErrorMessage = "A card with this title already exists in this lesson!";
                return;
            }

            try
            {
                int cardId = _cardToRename.Id;

                await RunDbAsync(async db =>
                {
                    var dbCard = await db.Set<WorksheetModel>().FindAsync(cardId);
                    if (dbCard != null)
                    {
                        dbCard.WorksheetTitle = cleanName;
                        await db.SaveChangesAsync();
                    }
                });

                _cardToRename.WorksheetTitle = cleanName;

                IsRenameModalOpen = false;
                _cardToRename = null;
                RenameInputText = string.Empty;
                RenameErrorMessage = string.Empty;
            }
            catch (Exception ex)
            {
                RenameErrorMessage = $"Rename error: {ex.Message}";
            }
        }

        #endregion

        #region Generate With Ai Command

        [RelayCommand]
        private async Task GenerateWithAiAsync(CancellationToken cancellationToken)
        {
            IsAlertModalOpen = true;
        }


        [RelayCommand]
        private void AcknowledgeAlert() { IsAlertModalOpen = false; }

        #endregion

        #region Private Helper Methods

        private string CleanRawAiResponse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            return raw.Replace("```json", "", StringComparison.OrdinalIgnoreCase)
                      .Replace("```", "")
                      .Replace("json", "", StringComparison.OrdinalIgnoreCase)
                      .Replace("'", "")
                      .Trim();
        }

        private string CleanTextFormatting(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string cleaned = input.Replace("`", "")
                                  .Replace("'", "")
                                  .Trim();

            cleaned = cleaned.Replace("\r\n", "<br/>")
                             .Replace("\n", "<br/>")
                             .Replace("\r", "<br/>");

            return Regex.Replace(cleaned, @"(<br\s*/?>\s*){3,}", "<br/><br/>");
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

        private string GradeNameParser(string? rawGrade)
        {
            string gradeLevel = NormalizeGradeToDbLevel(rawGrade);
            if (gradeLevel.Contains("3")) return "3PS";
            if (gradeLevel.Contains("4")) return "4PS";
            if (gradeLevel.Contains("5")) return "5PS";

            return "3PS";
        }

        public static bool IsCellEmptyById(string htmlContent, string elementId)
        {
            if (string.IsNullOrWhiteSpace(htmlContent)) return true;

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);

            var cellNode = doc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");
            if (cellNode == null) return true;

            string decodedText = WebUtility.HtmlDecode(cellNode.InnerText);
            return string.IsNullOrWhiteSpace(decodedText);
        }

        private string GetCellInnerTextById(string html, string elementId)
        {
            if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(elementId))
                return string.Empty;

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var node = doc.GetElementbyId(elementId);
            if (node == null) return string.Empty;

            string innerText = HtmlEntity.DeEntitize(node.InnerText ?? string.Empty);
            return innerText.Trim();
        }

        private string UpdateCellContentById(string htmlContent, string elementId, string newContent)
        {
            if (string.IsNullOrWhiteSpace(htmlContent) || string.IsNullOrWhiteSpace(elementId))
                return htmlContent ?? string.Empty;

            var htmlDoc = new HtmlDocument();
            htmlDoc.LoadHtml(htmlContent);

            var node = htmlDoc.GetElementbyId(elementId)
                       ?? htmlDoc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");

            if (node != null)
            {
                node.InnerHtml = newContent ?? string.Empty;
                return htmlDoc.DocumentNode.OuterHtml;
            }

            return htmlContent;
        }

        public void DebounceAutoSaveActiveCard(string newHtml)
        {
            if (ActiveCard == null) return;

            ActiveCard.HtmlContent = newHtml;

            _autoSaveCts?.Cancel();
            _autoSaveCts = new CancellationTokenSource();
            var token = _autoSaveCts.Token;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(1000, token);
                    if (token.IsCancellationRequested) return;

                    await SaveActiveCardContentAsync(ActiveCard.Id, newHtml);
                }
                catch (TaskCanceledException)
                {
                    // Expected when user continues typing
                }
            }, token);
        }

        public async Task SaveActiveCardContentAsync(int cardId, string htmlContent)
        {
            if (cardId <= 0) return;

            await RunDbAsync(async db =>
            {
                var card = await db.Set<WorksheetModel>().FindAsync(cardId);
                if (card != null)
                {
                    card.HtmlContent = htmlContent;
                    await db.SaveChangesAsync();
                }
            });
        }

        #endregion
    }
}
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
using Teacher_companion.Pdf;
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
                private readonly TeachingCardHtmlBuilderService _htmlBuilder = new();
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

        public bool IsWebViewOpen => !(IsDrawerOpen || IsLibraryOverlayOpen) && !IsEditorLoading;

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
        private async Task OpenDrawer()
        {
            IsDrawerOpen = true;

            try
            {
                var options = new PdfEngineOptions();

                var engine = new WkHtmlToPdfEngine(options);

                string html = """
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8">

            <style>
                @page {
                    size: A4;
                    margin: 0;
                }

                html, body {
                    margin: 0;
                    padding: 0;
                }

                body {
                    font-family: Arial, sans-serif;
                    padding: 20mm;
                    color: #333;
                }

                h1 {
                    text-align: center;
                    color: #1a365d;
                }

                table {
                    width: 100%;
                    border-collapse: collapse;
                    margin-top: 20px;
                }

                th, td {
                    border: 1px solid #b0c4de;
                    padding: 10px;
                }

                th {
                    background: #f0f4f8;
                }
            </style>
        </head>

        <body>

            <h1>TEACHING PREPARATION CARD</h1>

            <p>
                This PDF was generated directly from Teacher Companion.
            </p>

            <table>
                <tr>
                    <th>Stage</th>
                    <th>Procedure / Activities</th>
                    <th>Interaction</th>
                </tr>

                <tr>
                    <td>Warmer</td>
                    <td>Greeting and classroom interaction</td>
                    <td>T ↔ Ps</td>
                </tr>

                <tr>
                    <td>Practice</td>
                    <td>Students practise the target language.</td>
                    <td>Pair work</td>
                </tr>

                <tr>
                    <td>Assessment</td>
                    <td>Teacher checks student performance.</td>
                    <td>T ↔ Ps</td>
                </tr>
            </table>

        </body>
        </html>
        """;

                // Create temporary HTML file
                string htmlPath = Path.Combine(
                    Path.GetTempPath(),
                    $"teaching-card-{Guid.NewGuid():N}.html");

                // PDF destination
                string desktopPath =
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.Desktop);

                string pdfPath = Path.Combine(
                    desktopPath,
                    "TeachingCard-Test.pdf");

                // Write HTML
                await File.WriteAllTextAsync(
                    htmlPath,
                    html);

                // Convert HTML → PDF
                await engine.ConvertAsync(
                    htmlPath,
                    pdfPath);

                // Open generated PDF
                Process.Start(new ProcessStartInfo
                {
                    FileName = pdfPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);

                // Useful while testing:
                System.Diagnostics.Debug.WriteLine(
                    $"PDF conversion failed:\n{ex}");
            }
        }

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
                HtmlContent = string.Empty
            };

            _dbContext.Set<TeachingCardModel>().Add(newCard);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();
            //SelectCard(newCard);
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

            _dbContext.Set<TeachingCardModel>().Remove(card);
            await _dbContext.SaveChangesAsync();

            await FetchCardsForCurrentSessionAsync();

            /*if (ActiveCard?.Id == card.Id)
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
                    ClearAndDisposePreviewPages();
                }
            }*/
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

        private void SyncCanvasToActiveCard()
        {
            if (ActiveCard == null) return;

            ActiveCard.HtmlContent = _htmlBuilder.BuildHtml(this);
        }

        #endregion
    }
}

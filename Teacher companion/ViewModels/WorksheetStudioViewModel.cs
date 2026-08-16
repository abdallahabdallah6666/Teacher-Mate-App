using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Pdf;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public class WorksheetSyllabusNode
    {
        public string Title { get; set; } = string.Empty;
        public int? SessionId { get; set; }
        public ObservableCollection<WorksheetSyllabusNode> Children { get; set; } = new();
    }

    public partial class WorksheetStudioViewModel : ViewModelBase
    {
        private readonly PdfPrinterService _pdfService = new();
        // --- Font & PDF Customization Settings ---
        [ObservableProperty]
        private string _selectedFontFamily = "Arial";

        [ObservableProperty]
        private string _primaryAccentHex = "#2563EB";

        [ObservableProperty]
        private int _bodyFontSize = 10;

        [ObservableProperty]
        private string _taskBorderHex = "#CBD5E1";

        // --- Live PDF Preview Overlay State ---
        [ObservableProperty]
        private bool _isPdfPreviewOpen = false;

        [ObservableProperty]
        private Bitmap? _previewPageBitmap;

        [ObservableProperty]
        private int _currentPreviewPage = 1;

        [ObservableProperty]
        private int _totalPreviewPages = 1;

        [ObservableProperty]
        private string _currentPreviewPageText = "Page 1 of 1";

        private List<byte[]> _renderedPagePdfImages = new();
        private readonly AppDbContext _dbContext;
        private readonly IWindowService _WindowService;

        // --- Grade & Session State ---
        [ObservableProperty]
        private string _currentGrade = "3AP";

        [ObservableProperty]
        private int _selectedSessionId;

        [ObservableProperty]
        private string _activeSessionTitle = "Select a Session from Drawer";

        // --- Syllabus Tree Collection ---
        [ObservableProperty]
        private ObservableCollection<WorksheetSyllabusNode> _curriculumNodes = new();

        [ObservableProperty]
        private WorksheetSyllabusNode? _selectedCurriculumNode;

        // --- Active Worksheet State ---
        [ObservableProperty]
        private WorksheetModel? _activeWorksheet;

        [ObservableProperty]
        private ObservableCollection<TaskBlockBase> _activeWorksheetTasks = new();

        [ObservableProperty]
        private string _worksheetTitle = "Worksheet 01";

        [ObservableProperty]
        private WorksheetLayoutMode _layoutMode = WorksheetLayoutMode.PortraitSingleA4;

        [ObservableProperty]
        private bool _isTwoPupilsMode;

        // --- Dynamic Canvas Width ---
        [ObservableProperty]
        private double _canvasPaperWidth = 720;

        // --- Overlays & Drawers Controls ---
        [ObservableProperty]
        private bool _isSyllabusDrawerOpen;

        [ObservableProperty]
        private bool _isTaskTypePickerOpen;

        [ObservableProperty]
        private bool _isTaskEditorOpen;

        [ObservableProperty]
        private bool _isLibraryOverlayOpen;

        [ObservableProperty]
        private bool _isRenameDialogOpen;

        [ObservableProperty]
        private string _renameInputText = string.Empty;

        [ObservableProperty]
        private WorksheetModel? _targetRenamingSheet;

        // --- Active Editing Task State & Inputs ---
        [ObservableProperty]
        private TaskBlockBase? _editingTaskBlock;

        // ⚡ 10 EXPLICIT BOOLEAN FLAGS FOR THE 10 SEPARATE PANELS
        [ObservableProperty] private bool _isMatchEditorOpen;
        [ObservableProperty] private bool _isFillGapsEditorOpen;
        [ObservableProperty] private bool _isCircleOddEditorOpen;
        [ObservableProperty] private bool _isHandwritingEditorOpen;
        [ObservableProperty] private bool _isColorCodeEditorOpen;
        [ObservableProperty] private bool _isPictureOrderEditorOpen;
        [ObservableProperty] private bool _isLabelPictureEditorOpen;
        [ObservableProperty] private bool _isWordUnscrambleEditorOpen;
        [ObservableProperty] private bool _isWordSearchEditorOpen;
        [ObservableProperty] private bool _isSentenceJumbleEditorOpen;

        // Dedicated Sub-Collections for Editors
        [ObservableProperty]
        private ObservableCollection<MatchPair> _editingMatchPairs = new();

        [ObservableProperty]
        private ObservableCollection<CircleQuestionGroup> _editingCircleGroups = new();

        [ObservableProperty]
        private ObservableCollection<string> _editingTargetWords = new();

        [ObservableProperty]
        private ObservableCollection<string> _editingListItems = new();

        [ObservableProperty]
        private string _newTargetWordInput = string.Empty;

        [ObservableProperty]
        private string _newItemInputText = string.Empty;

        [ObservableProperty]
        private string _editingDiagramImagePath = string.Empty;

        // --- Library Collection ---
        [ObservableProperty]
        private ObservableCollection<WorksheetModel> _sessionWorksheets = new();

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        public WorksheetStudioViewModel(IWindowService windowService)
        {
            _dbContext = App.DbContext;
            _WindowService = windowService;

            CurrentGrade = App.ClassData?.SelectedGrade ?? "3AP";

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

        public async Task LoadCurriculumTreeAsync()
        {
            CurriculumNodes.Clear();

            try
            {
                string dbLevel = NormalizeGradeToDbLevel(CurrentGrade);

                var sequences = await _dbContext.Set<SequenceModel>()
                    .AsNoTracking()
                    .Where(s => s.Level == dbLevel)
                    .Include(s => s.Sections)
                        .ThenInclude(sec => sec.Sessions)
                    .OrderBy(s => s.SequenceIndex)
                    .ToListAsync();

                foreach (var seq in sequences)
                {
                    var seqNode = new WorksheetSyllabusNode { Title = seq.SequenceTitle };

                    if (seq.Sections != null)
                    {
                        foreach (var sec in seq.Sections.OrderBy(sec => sec.SectionTitle))
                        {
                            var secNode = new WorksheetSyllabusNode { Title = sec.SectionTitle };

                            if (sec.Sessions != null)
                            {
                                foreach (var sess in sec.Sessions.OrderBy(sess => sess.SessionTypeName))
                                {
                                    var sessNode = new WorksheetSyllabusNode
                                    {
                                        Title = sess.SessionTypeName,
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

                StatusMessage = $"{dbLevel}: Syllabus loaded successfully ({CurriculumNodes.Count} sequences)";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading syllabus: {ex.Message}";
            }
        }

        partial void OnSelectedCurriculumNodeChanged(WorksheetSyllabusNode? value)
        {
            if (value?.SessionId != null && value.SessionId.Value > 0)
            {
                _ = SelectSessionAsync(value.SessionId.Value);
            }
        }

        public async Task SelectSessionAsync(int sessionId)
        {
            SelectedSessionId = sessionId;
            IsSyllabusDrawerOpen = false;

            try
            {
                var sessionEntity = await _dbContext.Set<SessionModel>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == SelectedSessionId);

                ActiveSessionTitle = sessionEntity?.SessionTypeName ?? "Active Session";

                await LoadSessionWorksheetsAsync(SelectedSessionId);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error selecting session: {ex.Message}";
            }
        }

        public async Task RefreshLibraryListOnlyAsync(int sessionId)
        {
            if (sessionId <= 0) return;

            var dbWorksheets = await _dbContext.Set<WorksheetModel>()
                .AsNoTracking()
                .Where(w => w.SessionModelId == sessionId)
                .ToListAsync();

            var unsavedForThisSession = SessionWorksheets
                .Where(w => w.Id == 0 && w.SessionModelId == sessionId)
                .ToList();

            var combined = new List<WorksheetModel>(dbWorksheets);
            foreach (var unsaved in unsavedForThisSession)
            {
                if (!combined.Contains(unsaved))
                {
                    combined.Add(unsaved);
                }
            }

            SessionWorksheets = new ObservableCollection<WorksheetModel>(combined);
        }

        public async Task LoadSessionWorksheetsAsync(int sessionId)
        {
            try
            {
                SessionWorksheets.Clear();
                await RefreshLibraryListOnlyAsync(sessionId);

                var active = SessionWorksheets.FirstOrDefault(w => w.IsActiveWorksheet)
                          ?? SessionWorksheets.FirstOrDefault();

                if (active != null)
                {
                    LoadWorksheetToCanvas(active, closeOverlay: false);
                }
                else
                {
                    CreateNewWorksheetInternal(closeOverlay: false);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading worksheets: {ex.Message}";
            }
        }

        // =========================================================================
        // 2. LIBRARY ACTIONS
        // =========================================================================
        public void LoadWorksheetToCanvas(WorksheetModel worksheet, bool closeOverlay = true)
        {
            if (worksheet == null) return;

            ActiveWorksheet = worksheet;
            WorksheetTitle = worksheet.WorksheetTitle;
            SetLayoutMode(worksheet.LayoutMode);

            ActiveWorksheetTasks = new ObservableCollection<TaskBlockBase>(worksheet.Tasks ?? new List<TaskBlockBase>());
            RenumberTasks();
            StatusMessage = $"Loaded sheet: '{WorksheetTitle}'";

            if (closeOverlay)
            {
                IsLibraryOverlayOpen = false;
            }
        }

        [RelayCommand]
        private void SelectAndLoadWorksheet(WorksheetModel worksheet)
        {
            LoadWorksheetToCanvas(worksheet, closeOverlay: true);
        }

        [RelayCommand]
        private void CreateNewWorksheet()
        {
            CreateNewWorksheetInternal(closeOverlay: false);
        }

        private void CreateNewWorksheetInternal(bool closeOverlay = false)
        {
            if (SelectedSessionId <= 0)
            {
                StatusMessage = "Please select a session from the drawer first!";
                IsSyllabusDrawerOpen = true;
                return;
            }

            ActiveWorksheet = new WorksheetModel
            {
                Id = 0,
                SessionModelId = SelectedSessionId,
                WorksheetTitle = $"Worksheet {SessionWorksheets.Count + 1}",
                LayoutMode = LayoutMode,
                TargetGrade = CurrentGrade,
                IsActiveWorksheet = false,
                Tasks = new List<TaskBlockBase>()
            };

            WorksheetTitle = ActiveWorksheet.WorksheetTitle;
            ActiveWorksheetTasks.Clear();

            if (!SessionWorksheets.Contains(ActiveWorksheet))
            {
                SessionWorksheets.Add(ActiveWorksheet);
            }

            if (closeOverlay)
            {
                IsLibraryOverlayOpen = false;
            }

            StatusMessage = $"Created fresh blank sheet: '{WorksheetTitle}'";
        }

        [RelayCommand]
        private async Task DuplicateWorksheetAsync(WorksheetModel worksheet)
        {
            if (worksheet == null || SelectedSessionId <= 0) return;

            try
            {
                var duplicated = new WorksheetModel
                {
                    SessionModelId = SelectedSessionId,
                    WorksheetTitle = $"{worksheet.WorksheetTitle} (Copy)",
                    LayoutMode = worksheet.LayoutMode,
                    TargetGrade = worksheet.TargetGrade,
                    IsActiveWorksheet = false,
                    Tasks = worksheet.Tasks != null ? worksheet.Tasks.Select(t => t).ToList() : new List<TaskBlockBase>()
                };

                _dbContext.Set<WorksheetModel>().Add(duplicated);
                await _dbContext.SaveChangesAsync();

                await RefreshLibraryListOnlyAsync(SelectedSessionId);
                StatusMessage = $"Duplicated '{worksheet.WorksheetTitle}'";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Duplicate error: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task SetActiveStarWorksheetAsync(WorksheetModel worksheet)
        {
            if (worksheet == null || SelectedSessionId <= 0) return;

            try
            {
                var sheets = await _dbContext.Set<WorksheetModel>()
                    .Where(w => w.SessionModelId == SelectedSessionId)
                    .ToListAsync();

                foreach (var s in sheets)
                {
                    s.IsActiveWorksheet = (s.Id == worksheet.Id);
                }

                await _dbContext.SaveChangesAsync();

                await RefreshLibraryListOnlyAsync(SelectedSessionId);
                StatusMessage = $"Set '{worksheet.WorksheetTitle}' as default star worksheet!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Star error: {ex.Message}";
            }
        }

        [RelayCommand]
        private void OpenRenameDialog(WorksheetModel worksheet)
        {
            TargetRenamingSheet = worksheet;
            RenameInputText = worksheet.WorksheetTitle;
            IsRenameDialogOpen = true;
        }

        [RelayCommand]
        private async Task ConfirmRenameAsync()
        {
            if (TargetRenamingSheet != null && !string.IsNullOrWhiteSpace(RenameInputText))
            {
                try
                {
                    string newTitle = RenameInputText.Trim();

                    if (TargetRenamingSheet.Id > 0)
                    {
                        var trackedEntity = await _dbContext.Set<WorksheetModel>()
                            .FirstOrDefaultAsync(w => w.Id == TargetRenamingSheet.Id);

                        if (trackedEntity != null)
                        {
                            trackedEntity.WorksheetTitle = newTitle;
                            await _dbContext.SaveChangesAsync();
                        }
                    }

                    TargetRenamingSheet.WorksheetTitle = newTitle;
                    if (ActiveWorksheet?.Id == TargetRenamingSheet.Id || ActiveWorksheet == TargetRenamingSheet)
                    {
                        ActiveWorksheet.WorksheetTitle = newTitle;
                        WorksheetTitle = newTitle;
                    }

                    await RefreshLibraryListOnlyAsync(SelectedSessionId);
                    StatusMessage = $"Renamed worksheet to '{newTitle}'!";
                }
                catch (Exception ex)
                {
                    StatusMessage = $"Rename error: {ex.Message}";
                }
            }

            IsRenameDialogOpen = false;
            TargetRenamingSheet = null;
        }

        [RelayCommand]
        private async Task DeleteWorksheetFromLibraryAsync(WorksheetModel worksheet)
        {
            if (worksheet == null) return;

            try
            {
                bool wasActiveOnCanvas = (ActiveWorksheet != null && (ActiveWorksheet.Id == worksheet.Id || ActiveWorksheet == worksheet));

                if (worksheet.Id > 0)
                {
                    var trackedEntity = await _dbContext.Set<WorksheetModel>()
                        .FirstOrDefaultAsync(w => w.Id == worksheet.Id);

                    if (trackedEntity != null)
                    {
                        _dbContext.Set<WorksheetModel>().Remove(trackedEntity);
                        await _dbContext.SaveChangesAsync();
                    }

                    string pdfPath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Resources", "Worksheets",
                        $"Session_{SelectedSessionId}_Sheet_{worksheet.Id}.pdf");

                    if (File.Exists(pdfPath)) File.Delete(pdfPath);
                }

                SessionWorksheets.Remove(worksheet);

                await RefreshLibraryListOnlyAsync(SelectedSessionId);

                if (wasActiveOnCanvas)
                {
                    var fallback = SessionWorksheets.FirstOrDefault(w => w.IsActiveWorksheet) ?? SessionWorksheets.FirstOrDefault();
                    if (fallback != null)
                    {
                        LoadWorksheetToCanvas(fallback, closeOverlay: false);
                    }
                    else
                    {
                        CreateNewWorksheetInternal(closeOverlay: false);
                    }
                }

                StatusMessage = $"Deleted worksheet '{worksheet.WorksheetTitle}'";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Delete error: {ex.Message}";
            }
        }

        // =========================================================================
        // 3. NAVIGATION & TOGGLES
        // =========================================================================
        [RelayCommand]
        private void GoBack()
        {
            _WindowService.OpenWindow<TeacherDeskViewModel>();
            _WindowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private async Task ToggleSyllabusDrawerAsync()
        {
            IsSyllabusDrawerOpen = !IsSyllabusDrawerOpen;
            if (IsSyllabusDrawerOpen && CurriculumNodes.Count == 0)
            {
                await LoadCurriculumTreeAsync();
            }
        }

        [RelayCommand]
        private void ToggleLibraryOverlay()
        {
            IsLibraryOverlayOpen = !IsLibraryOverlayOpen;
        }

        [RelayCommand]
        private void SetLayoutMode(WorksheetLayoutMode mode)
        {
            LayoutMode = mode;
            IsTwoPupilsMode = LayoutMode == WorksheetLayoutMode.LandscapeTwoPupilsSplit;
            CanvasPaperWidth = IsTwoPupilsMode ? 1150 : 720;

            if (ActiveWorksheet != null)
            {
                ActiveWorksheet.LayoutMode = mode;
            }
        }

        // =========================================================================
        // 4. TASK CREATION & DEDICATED PANEL ROUTING
        // =========================================================================
        [RelayCommand]
        private void OpenTaskTypePicker()
        {
            if (SelectedSessionId <= 0)
            {
                StatusMessage = "Please select a session from the drawer first!";
                IsSyllabusDrawerOpen = true;
                return;
            }

            IsTaskTypePickerOpen = true;
        }

        [RelayCommand]
        private void CloseTaskTypePicker()
        {
            IsTaskTypePickerOpen = false;
        }

        [RelayCommand]
        private void AddNewTask(string taskTypeDiscriminator)
        {
            IsTaskTypePickerOpen = false;

            TaskBlockBase newTask = taskTypeDiscriminator switch
            {
                "match" => new MatchTaskBlock
                {
                    InstructionText = "Match column A with column B:",
                    Pairs = new List<MatchPair>
                    {
                        new() { LeftText = "father", RightText = "dad" },
                        new() { LeftText = "mother", RightText = "mom" }
                    }
                },
                "fillGaps" => new FillGapsTaskBlock
                {
                    InstructionText = "Fill in the blanks with target words:",
                    RawPassage = "Hello, my name is Akram. I live with my [father] and my [mother]."
                },
                "circleOdd" => new CircleOddBlock
                {
                    InstructionText = "Circle the odd word out:",
                    Items = new List<CircleQuestionGroup>
                    {
                        new() { Options = new List<string> { "Father", "Mother", "Car" } }
                    }
                },
                "handwriting" => new HandwritingBlock
                {
                    InstructionText = "Trace and write the target words:",
                    TargetWords = new List<string> { "family", "brother" }
                },
                "colorCode" => new FreeCustomBlock
                {
                    InstructionText = "Color words with 'sh' RED, and words with 'ch' BLUE:",
                    ContentText = "ship, chair, shoe, chin, shell"
                },
                "pictureOrder" => new FreeCustomBlock
                {
                    InstructionText = "Number the pictures in the correct order (1, 2, 3, 4):",
                    ContentText = "1. Wake up\n2. Brush teeth\n3. Eat breakfast\n4. Go to school"
                },
                "labelPicture" => new FreeCustomBlock
                {
                    InstructionText = "Label the diagram using the word bank:",
                    ContentText = "Roof, Door, Window, Garden"
                },
                "wordUnscramble" => new HandwritingBlock
                {
                    InstructionText = "Unscramble the letters to spell correct words:",
                    TargetWords = new List<string> { "f-a-t-h-e-r", "m-o-t-h-e-r" }
                },
                "wordSearch" => new FreeCustomBlock
                {
                    InstructionText = "Find and circle the hidden family words in the grid:",
                    ContentText = "MOTHER\nFATHER\nSISTER\nBROTHER"
                },
                "sentenceJumble" => new FreeCustomBlock
                {
                    InstructionText = "Put the words in order to form correct sentences:",
                    ContentText = "[is] [my] [This] [father] .\n[live] [I] [in] [Algiers] ."
                },
                _ => new FreeCustomBlock
                {
                    InstructionText = "Read the passage carefully:",
                    ContentText = "My name is Amina. I am 8 years old."
                }
            };

            ExecuteEditTask(newTask, taskTypeDiscriminator);
        }

        [RelayCommand]
        private void EditTask(TaskBlockBase taskBlock)
        {
            ExecuteEditTask(taskBlock, null);
        }

        private void CloseAllPanels()
        {
            IsMatchEditorOpen = false;
            IsFillGapsEditorOpen = false;
            IsCircleOddEditorOpen = false;
            IsHandwritingEditorOpen = false;
            IsColorCodeEditorOpen = false;
            IsPictureOrderEditorOpen = false;
            IsLabelPictureEditorOpen = false;
            IsWordUnscrambleEditorOpen = false;
            IsWordSearchEditorOpen = false;
            IsSentenceJumbleEditorOpen = false;
        }

        private void ExecuteEditTask(TaskBlockBase taskBlock, string? typeKey)
        {
            EditingTaskBlock = taskBlock;
            CloseAllPanels();

            string key = typeKey ?? taskBlock switch
            {
                MatchTaskBlock => "match",
                FillGapsTaskBlock => "fillGaps",
                CircleOddBlock => "circleOdd",
                HandwritingBlock => "handwriting",
                _ => "fillGaps"
            };

            // ⚡ ACTIVATE STRICTLY ONE PANEL
            switch (key)
            {
                case "match": IsMatchEditorOpen = true; break;
                case "fillGaps": IsFillGapsEditorOpen = true; break;
                case "circleOdd": IsCircleOddEditorOpen = true; break;
                case "handwriting": IsHandwritingEditorOpen = true; break;
                case "colorCode": IsColorCodeEditorOpen = true; break;
                case "pictureOrder": IsPictureOrderEditorOpen = true; break;
                case "labelPicture": IsLabelPictureEditorOpen = true; break;
                case "wordUnscramble": IsWordUnscrambleEditorOpen = true; break;
                case "wordSearch": IsWordSearchEditorOpen = true; break;
                case "sentenceJumble": IsSentenceJumbleEditorOpen = true; break;
                default: IsFillGapsEditorOpen = true; break;
            }

            EditingMatchPairs.Clear();
            if (taskBlock is MatchTaskBlock matchBlock && matchBlock.Pairs != null)
            {
                foreach (var pair in matchBlock.Pairs) EditingMatchPairs.Add(pair);
            }

            EditingCircleGroups.Clear();
            if (taskBlock is CircleOddBlock circleBlock && circleBlock.Items != null)
            {
                foreach (var grp in circleBlock.Items) EditingCircleGroups.Add(grp);
            }

            EditingTargetWords.Clear();
            if (taskBlock is HandwritingBlock writeBlock && writeBlock.TargetWords != null)
            {
                foreach (var w in writeBlock.TargetWords) EditingTargetWords.Add(w);
            }

            EditingListItems.Clear();
            if (taskBlock is FreeCustomBlock customBlock && !string.IsNullOrEmpty(customBlock.ContentText))
            {
                var splitItems = customBlock.ContentText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var item in splitItems) EditingListItems.Add(item.Trim());
            }

            IsTaskEditorOpen = true;
        }

        // Sub-Actions
        [RelayCommand]
        private void AddMatchPair()
        {
            EditingMatchPairs.Add(new MatchPair { LeftText = "word", RightText = "item" });
        }

        [RelayCommand]
        private void DeleteMatchPair(MatchPair pair)
        {
            EditingMatchPairs.Remove(pair);
        }

        [RelayCommand]
        private async Task BrowsePairImageAsync(MatchPair pair)
        {
            try
            {
                var topLevel = TopLevel.GetTopLevel(null);
                if (topLevel == null) return;

                var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Select Image for Matching Pair",
                    AllowMultiple = false,
                    FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
                });

                if (files.Count > 0)
                {
                    pair.ImagePath = files[0].Path.LocalPath;
                    pair.RightText = Path.GetFileName(pair.ImagePath);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Image error: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task BrowseDiagramImageAsync()
        {
            try
            {
                var topLevel = TopLevel.GetTopLevel(null);
                if (topLevel == null) return;

                var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Select Central Diagram Image",
                    AllowMultiple = false,
                    FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
                });

                if (files.Count > 0)
                {
                    EditingDiagramImagePath = files[0].Path.LocalPath;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Diagram image error: {ex.Message}";
            }
        }

        [RelayCommand]
        private void AddTargetWord()
        {
            if (!string.IsNullOrWhiteSpace(NewTargetWordInput))
            {
                EditingTargetWords.Add(NewTargetWordInput.Trim());
                NewTargetWordInput = string.Empty;
            }
        }

        [RelayCommand]
        private void DeleteTargetWord(string word)
        {
            EditingTargetWords.Remove(word);
        }

        [RelayCommand]
        private void AddListItem()
        {
            if (!string.IsNullOrWhiteSpace(NewItemInputText))
            {
                EditingListItems.Add(NewItemInputText.Trim());
                NewItemInputText = string.Empty;
            }
        }

        [RelayCommand]
        private void DeleteListItem(string item)
        {
            EditingListItems.Remove(item);
        }

        [RelayCommand]
        private void SaveTaskEdit()
        {
            if (EditingTaskBlock == null) return;

            if (EditingTaskBlock is MatchTaskBlock matchBlock)
            {
                matchBlock.Pairs = EditingMatchPairs.ToList();
            }
            else if (EditingTaskBlock is CircleOddBlock circleBlock)
            {
                circleBlock.Items = EditingCircleGroups.ToList();
            }
            else if (EditingTaskBlock is HandwritingBlock writeBlock)
            {
                writeBlock.TargetWords = EditingTargetWords.ToList();
            }
            else if (EditingTaskBlock is FreeCustomBlock customBlock && EditingListItems.Count > 0)
            {
                customBlock.ContentText = string.Join("\n", EditingListItems);
            }

            if (!ActiveWorksheetTasks.Contains(EditingTaskBlock))
            {
                ActiveWorksheetTasks.Add(EditingTaskBlock);
            }

            RenumberTasks();
            CloseAllPanels();
            IsTaskEditorOpen = false;
            EditingTaskBlock = null;
        }

        [RelayCommand]
        private void DeleteTask(TaskBlockBase taskBlock)
        {
            if (ActiveWorksheetTasks.Contains(taskBlock))
            {
                ActiveWorksheetTasks.Remove(taskBlock);
                RenumberTasks();
            }
        }

        [RelayCommand]
        private void MoveTaskUp(TaskBlockBase taskBlock)
        {
            int index = ActiveWorksheetTasks.IndexOf(taskBlock);
            if (index > 0)
            {
                ActiveWorksheetTasks.Move(index, index - 1);
                RenumberTasks();
            }
        }

        [RelayCommand]
        private void MoveTaskDown(TaskBlockBase taskBlock)
        {
            int index = ActiveWorksheetTasks.IndexOf(taskBlock);
            if (index >= 0 && index < ActiveWorksheetTasks.Count - 1)
            {
                ActiveWorksheetTasks.Move(index, index + 1);
                RenumberTasks();
            }
        }

        private void RenumberTasks()
        {
            for (int i = 0; i < ActiveWorksheetTasks.Count; i++)
            {
                ActiveWorksheetTasks[i].TaskNumber = i + 1;
            }
        }

        // =========================================================================
        // 5. SAVE & PRINT PDF
        // =========================================================================
        [RelayCommand]
        private async Task SaveWorksheetAsync()
        {
            if (SelectedSessionId <= 0)
            {
                StatusMessage = "Select a session from the drawer first!";
                IsSyllabusDrawerOpen = true;
                return;
            }

            try
            {
                RenumberTasks();

                if (ActiveWorksheet == null)
                {
                    ActiveWorksheet = new WorksheetModel();
                }

                ActiveWorksheet.SessionModelId = SelectedSessionId;
                ActiveWorksheet.WorksheetTitle = WorksheetTitle;
                ActiveWorksheet.LayoutMode = LayoutMode;
                ActiveWorksheet.TargetGrade = CurrentGrade;
                ActiveWorksheet.Tasks = ActiveWorksheetTasks.ToList();

                if (ActiveWorksheet.Id == 0)
                {
                    bool hasActive = await _dbContext.Set<WorksheetModel>()
                        .AnyAsync(w => w.SessionModelId == SelectedSessionId && w.IsActiveWorksheet);

                    ActiveWorksheet.IsActiveWorksheet = !hasActive;
                    _dbContext.Set<WorksheetModel>().Add(ActiveWorksheet);
                }

                await _dbContext.SaveChangesAsync();

                string targetDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Worksheets");
                Directory.CreateDirectory(targetDir);
                string pdfPath = Path.Combine(targetDir, $"Session_{SelectedSessionId}_Sheet_{ActiveWorksheet.Id}.pdf");

                // Offload CPU-bound PDF generation to background thread
                await Task.Run(() =>
                {
                    var pdfDoc = new WorksheetPdfDocument(ActiveWorksheet, "Primary School");
                    pdfDoc.GeneratePdf(pdfPath);
                });

                await RefreshLibraryListOnlyAsync(SelectedSessionId);

                StatusMessage = $"Saved '{WorksheetTitle}' successfully!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Save error: {ex.Message}";
            }
        }

        [RelayCommand]
        private async Task PrintPdfAsync()
        {
            await SaveWorksheetAsync();

            if (ActiveWorksheet != null && ActiveWorksheet.Id > 0)
            {
                string pdfPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Resources", "Worksheets",
                    $"Session_{SelectedSessionId}_Sheet_{ActiveWorksheet.Id}.pdf");

                if (File.Exists(pdfPath))
                {
                    new Process
                    {
                        StartInfo = new ProcessStartInfo(pdfPath) { UseShellExecute = true }
                    }.Start();
                }
            }
        }

        // =========================================================================
        // LIVE PDF PREVIEW ENGINE
        // =========================================================================

        [RelayCommand]
        private async Task OpenPdfPreviewAsync()
        {
            try
            {
                if (ActiveWorksheet == null) return;
                ActiveWorksheet.WorksheetTitle = WorksheetTitle;
                ActiveWorksheet.TargetGrade = CurrentGrade;
                ActiveWorksheet.Tasks = ActiveWorksheetTasks.ToList();

                // Offload PDF generation and image rendering to background thread via Task.Run
                _renderedPagePdfImages = await Task.Run(() => RenderPdfToImages());
                TotalPreviewPages = Math.Max(1, _renderedPagePdfImages.Count);
                CurrentPreviewPage = 1;

                DisplayCurrentPreviewPage();
                IsPdfPreviewOpen = true;
            }
            catch (Exception ex)
            {
                StatusMessage = $"PDF Preview Error: {ex.Message}";
            }
        }

        private void DisplayCurrentPreviewPage()
        {
            if (_renderedPagePdfImages.Count > 0 && CurrentPreviewPage <= _renderedPagePdfImages.Count)
            {
                using var ms = new MemoryStream(_renderedPagePdfImages[CurrentPreviewPage - 1]);
                PreviewPageBitmap = new Bitmap(ms);
                CurrentPreviewPageText = $"Page {CurrentPreviewPage} of {TotalPreviewPages}";
            }
        }

        [RelayCommand]
        private void PreviousPreviewPage()
        {
            if (CurrentPreviewPage > 1)
            {
                CurrentPreviewPage--;
                DisplayCurrentPreviewPage();
            }
        }

        [RelayCommand]
        private void NextPreviewPage()
        {
            if (CurrentPreviewPage < TotalPreviewPages)
            {
                CurrentPreviewPage++;
                DisplayCurrentPreviewPage();
            }
        }

        [RelayCommand]
        private void ClosePdfPreview()
        {
            IsPdfPreviewOpen = false;
            PreviewPageBitmap?.Dispose();
            PreviewPageBitmap = null;
        }

        private List<byte[]> RenderPdfToImages()
        {
            var imageList = new List<byte[]>();
            try
            {
                var images = Document.Create(container =>
                {
                    var doc = new WorksheetPdfDocument(ActiveWorksheet!, "Primary School");
                    doc.Compose(container);
                }).GenerateImages();

                foreach (var img in images)
                {
                    imageList.Add(img);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Rendering Error: {ex.Message}";
            }
            return imageList;
        }
    }
}
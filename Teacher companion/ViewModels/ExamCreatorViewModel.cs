using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.ViewModels
{
    public partial class ExamCreatorViewModel : ObservableObject
    {
        private readonly IWindowService _windowService;

        [ObservableProperty]
        private ObservableCollection<string> _selectedSyllabusTitles = new();

        [ObservableProperty]
        private ObservableCollection<SyllabusNodeViewModel> _syllabusScopeTree = new();

        [ObservableProperty]
        private ExamDraft? _targetRenamingDraft;

        [ObservableProperty]
        private string _renameInputText = string.Empty;

        [ObservableProperty]
        private bool _isRenameDialogOpen;

        // --- Core State Properties ---
        [ObservableProperty]
        private int _selectedSemesterIndex = 0;

        [ObservableProperty]
        private ExamDraft _currentDraft = new();

        [ObservableProperty]
        private ObservableCollection<ExamDraft> _savedDraftsLibrary = new();

        [ObservableProperty]
        private ExamTask? _editingTask;

        [ObservableProperty]
        private bool _isOverflowingPage = false;

        // --- Modal Visibility States ---
        [ObservableProperty]
        private bool _isTaskPickerOpen = false;

        [ObservableProperty]
        private bool _isTaskEditorOpen = false;

        [ObservableProperty]
        private bool _isPassageEditorOpen = false;

        [ObservableProperty]
        private bool _isWrittenProductionEditorOpen = false;

        [ObservableProperty]
        private bool _isDraftsLibraryOpen = false;

        public bool IsAnyModalOpen => IsTaskPickerOpen || IsTaskEditorOpen || IsRenameDialogOpen || IsPassageEditorOpen || IsWrittenProductionEditorOpen || IsDraftsLibraryOpen;

        // --- Curriculum Visibility Rules (Read-Only Computed) ---
        public bool IsTextComprehensionAllowed => CurrentDraft?.Grade != GradeLevel.AP3;
        public bool IsPassageVisible => CurrentDraft != null && CurrentDraft.Grade != GradeLevel.AP3;
        public bool IsWrittenProductionVisible => CurrentDraft?.Grade == GradeLevel.AP5;

        public ExamCreatorViewModel(IWindowService windowService)
        {
            int classroomId = App.ClassData?.SelectedClassroomId ?? 0;
            string selectedGrade = App.ClassData?.SelectedGrade ?? "3AP"; // Default fallback if null
            string displayLabel = App.ClassData?.FullClassroomDisplayLabel ?? $"Grade {selectedGrade}";

            _windowService = windowService;

            // 1. Initialize sample draft FIRST before running sync routines
            _currentDraft = new ExamDraft
            {
                Title = selectedGrade + " - Trimester 1 Exam",
                Grade = GradeLevel.AP5,
                Trimester = "1st Term",
                SchoolName = "PRIMARY SCHOOL NAME",
                AcademicYear = "2025/2026",
                Duration = "1 Hour",
                IsDefault = true,
                Passage = new ReadingPassage { Title = "At the Restaurant", TextContent = "Hello, my name is Amine. I live in Setif..." },
                WrittenProduction = new WrittenProductionTask()
            };

            // 2. Read the grade selected by the user before entering this view
            LoadSelectedGradeFromClassData();

            // 3. Sync semester tab state now that _currentDraft is populated
            SyncSemesterTabFromDraft();

            _savedDraftsLibrary.Add(_currentDraft);
            UpdateDerivedStates();

            // 4. Load the initial syllabus tree right when the ViewModel instantiates
            string initialGrade = App.ClassData?.SelectedGrade ?? "3AP";
            int initialTrimestre = SelectedSemesterIndex + 1;

            // Fire-and-forget safely
            _ = LoadSyllabusTreeForGradeAndTrimestreAsync(initialGrade, initialTrimestre);
        }

        partial void OnSelectedSemesterIndexChanged(int value)
        {
            if (CurrentDraft == null) return;

            // 1. Convert tab index to official trimester string label
            string selectedTrimesterLabel = (value + 1) switch
            {
                1 => "1st Term",
                2 => "2nd Term",
                3 => "3rd Term",
                _ => "1st Term"
            };

            // 2. Update CurrentDraft.Trimester
            CurrentDraft.Trimester = selectedTrimesterLabel;

            // 3. Force Avalonia UI to refresh header bindings
            OnPropertyChanged(nameof(CurrentDraft));

            // 4. Update derived states & reload the fixed syllabus tree for this active trim
            UpdateDerivedStates();

            int activeTrimestre = value + 1;
            string gradeStr = App.ClassData?.SelectedGrade ?? CurrentDraft.Grade.ToString();

            // Fire off the asynchronous tree loader safely
            _ = LoadSyllabusTreeForGradeAndTrimestreAsync(gradeStr, activeTrimestre);
        }

        private void SyncSemesterTabFromDraft()
        {
            if (CurrentDraft == null) return;

            // Update through the generated property to avoid direct backing field warnings
            SelectedSemesterIndex = CurrentDraft.Trimester switch
            {
                "1st Term" or "1" => 0,
                "2nd Term" or "2" => 1,
                "3rd Term" or "3" => 2,
                _ => 0
            };
        }

        public async Task<string[]> GetTrimesterSequencesAndSectionsAsync(int trimesterNumber)
        {
            // Clamp trimester parameter between 1 and 3
            int term = Math.Clamp(trimesterNumber, 1, 3);

            // 1. Get active grade from App.ClassData singleton
            string selectedGrade = App.ClassData?.SelectedGrade ?? "3AP";

            // 2. Instantiate a fresh short-lived DbContext instance to prevent thread concurrency & ObjectDisposedExceptions
            using var dbContext = new AppDbContext();

            // 3. Query sequences ordered by Primary Key / natural sequence order
            var allSequences = await dbContext.Sequences
                .Include(s => s.Sections)
                .Where(s => s.Level == selectedGrade)
                .OrderBy(s => s.Id) // Sorted chronologically by DB insertion/order ID
                .ToListAsync();

            if (allSequences.Count == 0)
            {
                return Array.Empty<string>();
            }

            // 4. Divide sequences evenly across 3 trimesters
            int totalCount = allSequences.Count;
            int baseItemsPerTerm = totalCount / 3;
            int remainder = totalCount % 3;

            int startIndex = 0;
            int itemsForThisTerm = baseItemsPerTerm;

            for (int i = 1; i <= term; i++)
            {
                int currentTermCount = baseItemsPerTerm + (i <= remainder ? 1 : 0);
                if (i == term)
                {
                    itemsForThisTerm = currentTermCount;
                    break;
                }
                startIndex += currentTermCount;
            }

            var targetSequences = allSequences.Skip(startIndex).Take(itemsForThisTerm).ToList();

            // 5. Map titles and sub-sections into string array
            var resultList = new List<string>();

            for (int seqIdx = 0; seqIdx < targetSequences.Count; seqIdx++)
            {
                var seq = targetSequences[seqIdx];
                int sequenceDisplayNum = startIndex + seqIdx + 1; // Gives 1, 2, 3... across the year

                resultList.Add($"Sequence {sequenceDisplayNum}: {seq.SequenceTitle}");

                if (seq.Sections != null)
                {
                    var sortedSections = seq.Sections.OrderBy(sec => sec.Id).ToList();
                    for (int secIdx = 0; secIdx < sortedSections.Count; secIdx++)
                    {
                        var sec = sortedSections[secIdx];
                        resultList.Add($"  - Section {secIdx + 1}: {sec.SectionTitle}");
                    }
                }
            }

            return resultList.ToArray();
        }

        private void LoadSelectedGradeFromClassData()
        {
            // Fetch selected grade string from your singleton (e.g., "3AP", "4AP", "5AP")
            string selectedGradeStr = App.ClassData?.SelectedGrade ?? "3AP";

            // Convert string to your GradeLevel enum
            if (selectedGradeStr.Contains("3"))
            {
                CurrentDraft.Grade = GradeLevel.AP3;
            }
            else if (selectedGradeStr.Contains("4"))
            {
                CurrentDraft.Grade = GradeLevel.AP4;
            }
            else if (selectedGradeStr.Contains("5"))
            {
                CurrentDraft.Grade = GradeLevel.AP5;
            }

            // Notify Avalonia so bindings like IsPassageVisible update immediately
            OnPropertyChanged(nameof(CurrentDraft));
            OnPropertyChanged(nameof(IsPassageVisible));
        }

        partial void OnCurrentDraftChanged(ExamDraft value)
        {
            SyncSemesterTabFromDraft();
            UpdateDerivedStates();
        }

        private void UpdateDerivedStates()
        {
            OnPropertyChanged(nameof(IsTextComprehensionAllowed));
            OnPropertyChanged(nameof(IsPassageVisible));
            OnPropertyChanged(nameof(IsWrittenProductionVisible));

            if (CurrentDraft != null)
            {
                double total = CurrentDraft.CurrentTotalPoints;
                IsOverflowingPage = total > CurrentDraft.MaxScore;
            }
        }

        // --- Navigation Command ---
        [RelayCommand]
        private void GoBackToSettingsHub()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        // --- Modal Management Commands ---
        [RelayCommand]
        private void CloseModals()
        {
            IsTaskPickerOpen = false;
            IsTaskEditorOpen = false;
            IsPassageEditorOpen = false;
            IsWrittenProductionEditorOpen = false;
            IsDraftsLibraryOpen = false;
            IsRenameDialogOpen = false;
            OnPropertyChanged(nameof(IsAnyModalOpen));
        }

        [RelayCommand]
        private void OpenTaskPicker()
        {
            if (CurrentDraft.IsMaxScoreReached) return;
            CloseModals();
            IsTaskPickerOpen = true;
            OnPropertyChanged(nameof(IsAnyModalOpen));
        }

        [RelayCommand]
        private void OpenPassageEditor()
        {
            CloseModals();
            IsPassageEditorOpen = true;
            OnPropertyChanged(nameof(IsAnyModalOpen));
        }

        [RelayCommand]
        private void OpenWrittenProductionEditor()
        {
            CloseModals();
            IsWrittenProductionEditorOpen = true;
            OnPropertyChanged(nameof(IsAnyModalOpen));
        }

        [RelayCommand]
        private void DismissOverflowWarning()
        {
            IsOverflowingPage = false;
        }

        // --- Task Bank & Task Management Commands ---
        [RelayCommand]
        private void SelectTaskType(string taskTypeStr)
        {
            CloseModals();

            if (Enum.TryParse<TaskType>(taskTypeStr, out var taskType))
            {
                var newTask = new ExamTask
                {
                    TaskNumber = CurrentDraft.Tasks.Count + 1,
                    Type = taskType,
                    Instruction = GetDefaultInstructionForType(taskType),
                    Points = 1.0
                };

                CurrentDraft.Tasks.Add(newTask);
                EditingTask = newTask;
                IsTaskEditorOpen = true;
                OnPropertyChanged(nameof(IsAnyModalOpen));
                UpdateDerivedStates();
            }
        }

        private string GetDefaultInstructionForType(TaskType type) => type switch
        {
            TaskType.TrueFalse => "Read and write 'True' or 'False'.",
            TaskType.YesNoQuestion => "Answer the following questions with 'Yes' or 'No'.",
            TaskType.WhQuestion => "Answer the following questions using the text.",
            TaskType.TableExtraction => "Complete the table with the missing words from the text.",
            TaskType.ReorderWords => "Reorder the words to form a correct sentence.",
            TaskType.Dictation => "Copy the following sentence in cursive handwriting.",
            TaskType.OddWord => "Read and cross out the odd word in each line.",
            TaskType.ColorSound => "Color the words containing the target sound.",
            TaskType.FillGaps => "Complete the text with words from the list below.",
            TaskType.Match => "Match each item in Column A with its pair in Column B.",
            _ => "Complete the task accordingly."
        };

        [RelayCommand]
        private void EditTask(ExamTask task)
        {
            EditingTask = task;
            CloseModals();
            IsTaskEditorOpen = true;
            OnPropertyChanged(nameof(IsAnyModalOpen));
        }

        [RelayCommand]
        private void DeleteTask(ExamTask task)
        {
            CurrentDraft.Tasks.Remove(task);
            RenumberTasks();
            UpdateDerivedStates();
        }

        [RelayCommand]
        private void MoveTaskUp(ExamTask task)
        {
            int index = CurrentDraft.Tasks.IndexOf(task);
            if (index > 0)
            {
                CurrentDraft.Tasks.RemoveAt(index);
                CurrentDraft.Tasks.Insert(index - 1, task);
                RenumberTasks();
            }
        }

        [RelayCommand]
        private void MoveTaskDown(ExamTask task)
        {
            int index = CurrentDraft.Tasks.IndexOf(task);
            if (index >= 0 && index < CurrentDraft.Tasks.Count - 1)
            {
                CurrentDraft.Tasks.RemoveAt(index);
                CurrentDraft.Tasks.Insert(index + 1, task);
                RenumberTasks();
            }
        }

        private void RenumberTasks()
        {
            for (int i = 0; i < CurrentDraft.Tasks.Count; i++)
            {
                CurrentDraft.Tasks[i].TaskNumber = i + 1;
            }
        }

        [RelayCommand]
        private void IncrementTaskPoints()
        {
            if (EditingTask != null && !CurrentDraft.IsMaxScoreReached)
            {
                EditingTask.Points += 0.5;
                UpdateDerivedStates();
            }
        }

        [RelayCommand]
        private void DecrementTaskPoints()
        {
            if (EditingTask != null && EditingTask.Points > 0.5)
            {
                EditingTask.Points -= 0.5;
                UpdateDerivedStates();
            }
        }

        [RelayCommand]
        private void SaveTaskChanges()
        {
            CloseModals();
            UpdateDerivedStates();
        }

        [RelayCommand]
        private void SavePassageChanges()
        {
            CloseModals();
        }

        [RelayCommand]
        private void SaveWrittenProductionChanges()
        {
            CloseModals();
            UpdateDerivedStates();
        }

        [RelayCommand]
        private void AddToolboxColumn() { }

        [RelayCommand]
        private void OpenPreview() { }

        [RelayCommand]
        private void ExportPdf() { }

        [RelayCommand]
        private void SaveExam() { }

        #region Exam Drafts Library Actions & Persistence System

        // =========================================================================
        // 1. CANVAS & MODAL NAVIGATION
        // =========================================================================

        public void LoadDraftToCanvas(ExamDraft? draft, bool closeOverlay = true)
        {
            if (draft == null) return;

            CurrentDraft = draft;
            OnPropertyChanged(nameof(CurrentDraft));
            OnPropertyChanged(nameof(IsPassageVisible));
            OnPropertyChanged(nameof(IsWrittenProductionVisible));

            if (closeOverlay)
            {
                // 1. Close specific modal flags
                IsDraftsLibraryOpen = false;

                // 2. Master reset to dismiss the dark backdrop grid immediately
                CloseModals();
            }
        }

        [RelayCommand]
        private void SelectAndLoadDraft(ExamDraft? draft)
        {
            LoadDraftToCanvas(draft, closeOverlay: true);
        }

        [RelayCommand]
        private async Task OpenDraftsLibraryAsync()
        {
            CloseModals();
            await LoadDraftsLibraryAsync();
            IsDraftsLibraryOpen = true;
            OnPropertyChanged(nameof(IsAnyModalOpen));
        }

        // =========================================================================
        // 2. LIBRARY MUTATION COMMANDS (CRUD)
        // =========================================================================

        [RelayCommand]
        private async Task CreateNewDraftAsync()
        {
            int classroomId = App.ClassData?.SelectedClassroomId ?? 0;
            string activeGradeStr = App.ClassData?.SelectedGrade ?? "3AP";

            GradeLevel parsedGrade = ParseGradeLevel(activeGradeStr);

            var newDraft = new ExamDraft
            {
                Id = Guid.NewGuid().ToString(),
                Title = $"Exam Draft {SavedDraftsLibrary.Count + 1}",
                SelectedClassroomId = classroomId,
                Grade = parsedGrade,
                Trimester = CurrentDraft.Trimester,
                SchoolName = CurrentDraft.SchoolName,
                AcademicYear = CurrentDraft.AcademicYear,
                Duration = "1 Hour",
                IsDefault = false
            };

            await SaveDraftToDbAsync(newDraft);
            SavedDraftsLibrary.Add(newDraft);

            LoadDraftToCanvas(newDraft, closeOverlay: true);
        }

        [RelayCommand]
        private async Task SetActiveStarDraftAsync(ExamDraft? draft)
        {
            if (draft == null) return;

            try
            {
                int classroomId = draft.SelectedClassroomId != 0
                    ? draft.SelectedClassroomId
                    : (App.ClassData?.SelectedClassroomId ?? 0);

                string gradeStr = App.ClassData?.SelectedGrade ?? draft.Grade.ToString();
                string trimesterStr = draft.Trimester;

                var dbContext = App.DbContext;

                var entities = await dbContext.ExamDrafts
                    .Where(d => d.SelectedClassroomId == classroomId &&
                                d.Grade == gradeStr &&
                                d.Trimester == trimesterStr)
                    .ToListAsync();

                foreach (var entity in entities)
                {
                    entity.IsDefault = (entity.Id == draft.Id);
                }

                await dbContext.SaveChangesAsync();

                foreach (var d in SavedDraftsLibrary)
                {
                    d.IsDefault = (d.Id == draft.Id);
                }
            }
            catch
            {
                // Fail-safe handler
            }
        }

        [RelayCommand]
        private async Task DuplicateDraftAsync(ExamDraft? draft)
        {
            if (draft == null) return;

            try
            {
                int classroomId = draft.SelectedClassroomId != 0
                    ? draft.SelectedClassroomId
                    : (App.ClassData?.SelectedClassroomId ?? 0);

                var duplicatedDraft = new ExamDraft
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = $"{draft.Title} (Copy)",
                    SelectedClassroomId = classroomId,
                    Grade = draft.Grade,
                    ClassGroup = draft.ClassGroup,
                    SchoolName = draft.SchoolName,
                    AcademicYear = draft.AcademicYear,
                    Trimester = draft.Trimester,
                    Duration = draft.Duration,
                    MaxScore = draft.MaxScore,
                    IsDefault = false,
                    Passage = draft.Passage != null ? new ReadingPassage
                    {
                        Title = draft.Passage.Title,
                        TextContent = draft.Passage.TextContent,
                        ImagePath = draft.Passage.ImagePath
                    } : null,
                    WrittenProduction = draft.WrittenProduction != null ? new WrittenProductionTask
                    {
                        Instruction = draft.WrittenProduction.Instruction,
                        Points = draft.WrittenProduction.Points,
                        ParagraphTemplate = draft.WrittenProduction.ParagraphTemplate,
                        ToolboxColumns = draft.WrittenProduction.ToolboxColumns
                    } : null
                };

                foreach (var t in draft.Tasks)
                {
                    duplicatedDraft.Tasks.Add(new ExamTask
                    {
                        Id = Guid.NewGuid().ToString(),
                        TaskNumber = t.TaskNumber,
                        Type = t.Type,
                        Instruction = t.Instruction,
                        Points = t.Points,
                        Data = t.Data
                    });
                }

                await SaveDraftToDbAsync(duplicatedDraft);
                SavedDraftsLibrary.Add(duplicatedDraft);
            }
            catch
            {
                // Fail-safe handler
            }
        }

        [RelayCommand]
        private void OpenRenameDialog(ExamDraft? draft)
        {
            if (draft == null) return;

            TargetRenamingDraft = draft;
            RenameInputText = draft.Title;
            IsRenameDialogOpen = true;
        }

        [RelayCommand]
        private async Task ConfirmRenameAsync()
        {
            if (TargetRenamingDraft != null && !string.IsNullOrWhiteSpace(RenameInputText))
            {
                string newTitle = RenameInputText.Trim();

                // Avoid exact duplicate titles in the active library view
                if (SavedDraftsLibrary.Any(d => d != TargetRenamingDraft && d.Title.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
                {
                    return;
                }

                TargetRenamingDraft.Title = newTitle;

                // If the draft being renamed is currently loaded on canvas, sync its header title too
                if (CurrentDraft?.Id == TargetRenamingDraft.Id)
                {
                    CurrentDraft.Title = newTitle;
                    OnPropertyChanged(nameof(CurrentDraft));
                }

                await SaveDraftToDbAsync(TargetRenamingDraft);
            }

            IsRenameDialogOpen = false;
            TargetRenamingDraft = null;
        }

        [RelayCommand]
        private async Task DeleteDraftFromLibraryAsync(ExamDraft? draft)
        {
            if (draft == null) return;

            try
            {
                bool wasActiveOnCanvas = (CurrentDraft != null && (CurrentDraft.Id == draft.Id || CurrentDraft == draft));

                var dbContext = App.DbContext;
                var trackedEntity = await dbContext.ExamDrafts
                    .FirstOrDefaultAsync(d => d.Id == draft.Id);

                if (trackedEntity != null)
                {
                    dbContext.ExamDrafts.Remove(trackedEntity);
                    await dbContext.SaveChangesAsync();
                }

                SavedDraftsLibrary.Remove(draft);

                if (wasActiveOnCanvas)
                {
                    var fallback = SavedDraftsLibrary.FirstOrDefault(d => d.IsDefault) ?? SavedDraftsLibrary.FirstOrDefault();
                    if (fallback != null)
                    {
                        LoadDraftToCanvas(fallback, closeOverlay: false);
                    }
                    else
                    {
                        await CreateNewDraftAsync();
                    }
                }
            }
            catch
            {
                // Fail-safe handler
            }
        }

        // =========================================================================
        // 3. DATABASE PERSISTENCE HELPERS
        // =========================================================================

        private async Task LoadDraftsLibraryAsync()
        {
            int classroomId = App.ClassData?.SelectedClassroomId ?? 0;
            string activeGrade = App.ClassData?.SelectedGrade ?? CurrentDraft.Grade.ToString();
            string activeTrimester = CurrentDraft.Trimester;

            var dbContext = App.DbContext;

            var entities = await dbContext.ExamDrafts
                .Where(d => d.SelectedClassroomId == classroomId &&
                            d.Grade == activeGrade &&
                            d.Trimester == activeTrimester)
                .OrderByDescending(d => d.LastModified)
                .ToListAsync();

            SavedDraftsLibrary.Clear();

            foreach (var entity in entities)
            {
                if (!string.IsNullOrEmpty(entity.DraftJsonData))
                {
                    try
                    {
                        var draft = JsonSerializer.Deserialize<ExamDraft>(entity.DraftJsonData);
                        if (draft != null)
                        {
                            draft.Id = entity.Id;
                            draft.IsDefault = entity.IsDefault;
                            SavedDraftsLibrary.Add(draft);
                        }
                    }
                    catch
                    {
                        // Ignored corrupt record deserialization
                    }
                }
            }
        }

        private async Task SaveDraftToDbAsync(ExamDraft draft)
        {
            if (draft == null) return;

            int classroomId = draft.SelectedClassroomId != 0
                ? draft.SelectedClassroomId
                : (App.ClassData?.SelectedClassroomId ?? 0);

            string gradeStr = App.ClassData?.SelectedGrade ?? draft.Grade.ToString();

            var dbContext = App.DbContext;

            string jsonPayload = JsonSerializer.Serialize(draft);

            var existingEntity = await dbContext.ExamDrafts
                .FirstOrDefaultAsync(d => d.Id == draft.Id);

            if (existingEntity != null)
            {
                existingEntity.Title = draft.Title;
                existingEntity.Trimester = draft.Trimester;
                existingEntity.IsDefault = draft.IsDefault;
                existingEntity.LastModified = DateTime.Now;
                existingEntity.DraftJsonData = jsonPayload;
            }
            else
            {
                var newEntity = new ExamDraftEntity
                {
                    Id = draft.Id,
                    SelectedClassroomId = classroomId,
                    Grade = gradeStr,
                    Trimester = draft.Trimester,
                    Title = draft.Title,
                    IsDefault = draft.IsDefault,
                    LastModified = DateTime.Now,
                    DraftJsonData = jsonPayload
                };
                dbContext.ExamDrafts.Add(newEntity);
            }

            await dbContext.SaveChangesAsync();
        }

        private async Task<ExamDraft> LoadOrCreateDraftForContextAsync(int classroomId, string grade, string trimester)
        {
            var dbContext = App.DbContext;

            var existingEntity = await dbContext.ExamDrafts
                .Where(d => d.SelectedClassroomId == classroomId &&
                            d.Grade == grade &&
                            d.Trimester == trimester)
                .OrderByDescending(d => d.LastModified)
                .FirstOrDefaultAsync();

            if (existingEntity != null && !string.IsNullOrEmpty(existingEntity.DraftJsonData))
            {
                try
                {
                    var restoredDraft = JsonSerializer.Deserialize<ExamDraft>(existingEntity.DraftJsonData);
                    if (restoredDraft != null)
                    {
                        restoredDraft.Id = existingEntity.Id;
                        restoredDraft.IsDefault = existingEntity.IsDefault;
                        return restoredDraft;
                    }
                }
                catch
                {
                    // Fallback on corrupt JSON
                }
            }

            Enum.TryParse<GradeLevel>(grade, true, out var parsedGrade);

            return new ExamDraft
            {
                Id = Guid.NewGuid().ToString(),
                Title = $"{grade} - {trimester} Exam",
                SelectedClassroomId = classroomId,
                Grade = parsedGrade,
                Trimester = trimester,
                SchoolName = "PRIMARY SCHOOL NAME",
                AcademicYear = "2025/2026",
                Duration = "1 Hour"
            };
        }

        private GradeLevel ParseGradeLevel(string? rawGrade)
        {
            if (string.IsNullOrWhiteSpace(rawGrade))
                return GradeLevel.AP3;

            string cleaned = rawGrade.Trim().ToUpper();

            // Map common string representations (4AP, 4PS, Grade4, 4) to Enum
            if (cleaned.Contains("3")) return GradeLevel.AP3;
            if (cleaned.Contains("4")) return GradeLevel.AP4;
            if (cleaned.Contains("5")) return GradeLevel.AP5;

            // Direct Enum TryParse fallback
            if (Enum.TryParse<GradeLevel>(cleaned, true, out var result))
                return result;

            return GradeLevel.AP3;
        }

        #endregion

        #region Text Passage
        #region AI
        [RelayCommand]
        private async Task GenerateAiPassage()
        {
            // ============================================================
            // 1. Get current draft information
            // ============================================================

            string gradeStr = CurrentDraft.Grade.ToString();
            string trimesterStr = CurrentDraft.Trimester ?? string.Empty;

            // ============================================================
            // 2. Extract trimester number
            // ============================================================

            int trimesterNum = 1;

            if (!string.IsNullOrWhiteSpace(trimesterStr))
            {
                var digits = new string(
                    trimesterStr.Where(char.IsDigit).ToArray());

                if (int.TryParse(digits, out int parsedNum))
                {
                    trimesterNum = parsedNum;
                }
            }

            // ============================================================
            // 3. Get syllabus information from database
            // ============================================================

            string[] syllabusItems =
                await GetTrimesterSequencesAndSectionsAsync(trimesterNum);

            string syllabusContext;

            if (syllabusItems.Length > 0)
            {
                syllabusContext = string.Join(
                    "\n",
                    syllabusItems);
            }
            else
            {
                syllabusContext =
                    $"General Grade {gradeStr} English curriculum topics.";
            }

            // ============================================================
            // 4. Build AI prompt
            // ============================================================
            //
            // Keep the prompt compact because Qwen3-0.6B has much less
            // capacity than the old 1.5B model.
            //
            // ============================================================

            string prompt =
                $"Create a short English reading passage for Algerian " +
                $"primary school pupils.\n\n" +

                $"GRADE: {gradeStr}\n" +
                $"TERM: {trimesterStr}\n\n" +

                $"SYLLABUS TOPICS:\n" +
                $"{syllabusContext}\n\n" +

                $"REQUIREMENTS:\n" +
                $"- The passage must be relevant to the syllabus topics.\n" +
                $"- Write exactly 3 complete sentences.\n" +
                $"- Write approximately 40 words.\n" +
                $"- Use simple English appropriate for {gradeStr} pupils.\n" +
                $"- Use age-appropriate vocabulary.\n" +
                $"- Do not introduce unrelated topics.\n" +
                $"- Do not use bullet points.\n" +
                $"- Do not number the sentences.\n" +
                $"- Return only the title and the passage.\n\n" +

                $"FORMAT:\n" +
                $"TITLE: My School\n" +
                $"My name is Amina and I am nine years old. " +
                $"I study at Primary School in Setif. " +
                $"I love my school and my friends.";

            // ============================================================
            // 5. Prepare passage UI
            // ============================================================

            CurrentDraft.Passage ??= new ReadingPassage();

            CurrentDraft.Passage.Title = "Generating...";
            CurrentDraft.Passage.TextContent = "Generating passage...";

            // ============================================================
            // 6. Generate AI response
            // ============================================================

            var responseBuilder = new System.Text.StringBuilder();

            int tokenCounter = 0;
            bool hasReceivedFirstToken = false;

            await foreach (
                var token in LocalQwenAiService.Instance
                    .GenerateContentStreamAsync(prompt))
            {
                if (string.IsNullOrEmpty(token))
                    continue;

                responseBuilder.Append(token);

                tokenCounter++;

                if (!hasReceivedFirstToken &&
                    !string.IsNullOrWhiteSpace(token))
                {
                    hasReceivedFirstToken = true;
                }

                // --------------------------------------------------------
                // Update UI periodically instead of every token.
                // This keeps Avalonia responsive.
                // --------------------------------------------------------

                if (hasReceivedFirstToken &&
                    tokenCounter % 5 == 0)
                {
                    string snapshot = responseBuilder.ToString();

                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        string liveTitle = ExtractTitle(snapshot);

                        if (!string.IsNullOrWhiteSpace(liveTitle))
                        {
                            CurrentDraft.Passage.Title = liveTitle;
                        }

                        CurrentDraft.Passage.TextContent =
                            CleanPassageBody(snapshot);
                    });
                }
            }

            // ============================================================
            // 7. Finalize AI response
            // ============================================================

            string fullAiResponse =
                responseBuilder.ToString().Trim();

            if (!string.IsNullOrWhiteSpace(fullAiResponse))
            {
                string finalTitle =
                    ExtractTitle(fullAiResponse);

                CurrentDraft.Passage.Title =
                    !string.IsNullOrWhiteSpace(finalTitle)
                        ? finalTitle
                        : $"Reading Passage ({gradeStr})";

                CurrentDraft.Passage.TextContent =
                    CleanPassageBody(fullAiResponse);
            }
            else
            {
                CurrentDraft.Passage.Title =
                    $"Reading Passage ({gradeStr})";

                CurrentDraft.Passage.TextContent =
                    "The AI could not generate a passage.";
            }

            // ============================================================
            // 8. Update dependent UI states
            // ============================================================

            UpdateDerivedStates();
        }


        // ================================================================
        // Extract TITLE from AI response
        // ================================================================

        private static string ExtractTitle(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return string.Empty;

            var lines = rawText.Split(
                new[] { "\r\n", "\r", "\n" },
                StringSplitOptions.None);

            foreach (var line in lines)
            {
                string cleanLine = line
                    .Replace("*", "")
                    .Replace("#", "")
                    .Trim();

                if (cleanLine.StartsWith(
                    "TITLE:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return cleanLine
                        .Substring("TITLE:".Length)
                        .Trim();
                }
            }

            return string.Empty;
        }


        // ================================================================
        // Clean AI passage body
        // ================================================================

        private static string CleanPassageBody(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return string.Empty;

            var lines = rawText.Split(
                new[] { "\r\n", "\r", "\n" },
                StringSplitOptions.None);

            var bodyLines = new List<string>();

            foreach (var line in lines)
            {
                string cleanLine = line
                    .Replace("*", "")
                    .Replace("#", "")
                    .Trim();

                if (string.IsNullOrWhiteSpace(cleanLine))
                    continue;

                // Remove TITLE line.
                if (cleanLine.StartsWith(
                    "TITLE:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Remove optional PASSAGE label.
                if (cleanLine.StartsWith(
                    "PASSAGE:",
                    StringComparison.OrdinalIgnoreCase))
                {
                    cleanLine = cleanLine
                        .Substring("PASSAGE:".Length)
                        .Trim();
                }

                if (!string.IsNullOrWhiteSpace(cleanLine))
                {
                    bodyLines.Add(cleanLine);
                }
            }

            return string.Join(" ", bodyLines).Trim();
        }

        #endregion

        [RelayCommand]
        private void ImportPassageImage() { }

        #endregion

        #region Syllabus
        private async Task LoadSyllabusTreeForGradeAndTrimestreAsync(string gradeLevelStr, int activeTrimestre)
        {
            string initialGrade = NormalizeGradeToAP(gradeLevelStr);
            var dbContext = App.DbContext;

            // 1. Query sequences from your database matching the active grade level
            var dbSequences = await dbContext.Set<SequenceModel>()
                .Include(s => s.Sections)
                    .ThenInclude(sec => sec.Sessions)
                .Where(s => s.Level == initialGrade)
                .OrderBy(s => s.SequenceIndex)
                .ToListAsync();

            SyllabusScopeTree.Clear();

            // 2. Wrap database models into our SyllabusNodeViewModel tree structure
            foreach (var dbSeq in dbSequences)
            {
                var seqNode = new SyllabusNodeViewModel
                {
                    Title = $"{dbSeq.SequenceIdText}: {dbSeq.SequenceTitle}",
                    OriginalId = dbSeq.Id,
                    Type = NodeType.Sequence
                };

                foreach (var dbSec in dbSeq.Sections)
                {
                    var secNode = new SyllabusNodeViewModel
                    {
                        Title = dbSec.SectionTitle,
                        OriginalId = dbSec.Id,
                        Type = NodeType.Section,
                        Parent = seqNode
                    };

                    // Calculate if this sequence/section theoretically belongs to the active trimester
                    int assignedTrimestre = (dbSeq.SequenceIndex / 2) + 1;
                    bool isTheoreticallyInTrim = (assignedTrimestre == activeTrimestre);

                    foreach (var dbSession in dbSec.Sessions)
                    {
                        var sessionNode = new SyllabusNodeViewModel
                        {
                            Title = $"{dbSession.SessionTypeName} - {dbSession.SectionTitle}",
                            OriginalId = dbSession.Id,
                            Type = NodeType.Session,
                            Parent = secNode,
                            IsStandardForTrimestre = isTheoreticallyInTrim,
                            IsSelected = isTheoreticallyInTrim // Auto-check if taught in this trim!
                        };

                        secNode.Children.Add(sessionNode);
                    }

                    secNode.IsSelected = secNode.Children.Any(c => c.IsSelected);
                    seqNode.Children.Add(secNode);
                }

                seqNode.IsSelected = seqNode.Children.Any(c => c.IsSelected);
                SyllabusScopeTree.Add(seqNode);
            }
        }

        public void RefreshSelectedSyllabusTitles()
        {
            SelectedSyllabusTitles.Clear();

            if (SyllabusScopeTree == null) return;

            foreach (var node in SyllabusScopeTree)
            {
                CollectCheckedNodesRecursive(node);
            }
        }

        private void CollectCheckedNodesRecursive(SyllabusNodeViewModel node)
        {
            if (node == null) return;

            // Check if this node itself is a leaf/session or if you only collect items with no further children
            // (If sessions are leaves, adjust this condition to match your model, e.g., node.IsSession or node.Children.Count == 0)
            if (node.IsSelected)
            {
                // Add only if it's a target item (or add all checked nodes depending on your preference)
                SelectedSyllabusTitles.Add(node.Title);
            }

            // Traverse children if your property is named 'Children' or 'SubNodes' 
            // (Change 'Children' to whatever property holds your sub-items if it's different)
            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    CollectCheckedNodesRecursive(child);
                }
            }
        }

        private string NormalizeGradeToAP(string rawGrade)
        {
            if (string.IsNullOrWhiteSpace(rawGrade)) return "3AP";

            // Convert to upper for easy comparison
            string clean = rawGrade.ToUpperInvariant();

            // If it already ends with AP (e.g. "4AP"), return as is
            if (clean.Contains("AP"))
            {
                // Extracts just the number and AP if there's extra text like "GRADE 4AP"
                if (clean.Contains("3")) return "3AP";
                if (clean.Contains("4")) return "4AP";
                if (clean.Contains("5")) return "5AP";
            }

            // Otherwise, parse out numbers from strings like "Grade 4", "4th Year", etc.
            if (clean.Contains("3")) return "3AP";
            if (clean.Contains("5")) return "5AP";

            // Default fallback to 4AP or 3AP depending on your preference
            return "4AP";
        }
        #endregion

        #region Match
        [RelayCommand]
        private void AddMatchPair()
        {
            if (EditingTask != null)
            {
                EditingTask.Data ??= new TeacherCompanion.Models.Exam.TaskDataContent();

                // Ensure collection is initialized (it's already an ObservableCollection now)
                EditingTask.Data.MatchPairs ??= new ObservableCollection<TeacherCompanion.Models.Exam.MatchPair>();

                EditingTask.Data.MatchPairs.Add(new TeacherCompanion.Models.Exam.MatchPair
                {
                    ItemLeft = string.Empty,
                    ItemRight = string.Empty
                });

                OnPropertyChanged(nameof(EditingTask));
            }
        }

        [RelayCommand]
        private void RemoveMatchPair(TeacherCompanion.Models.Exam.MatchPair pair)
        {
            if (EditingTask?.Data?.MatchPairs != null && pair != null)
            {
                EditingTask.Data.MatchPairs.Remove(pair);
                OnPropertyChanged(nameof(EditingTask));
            }
        }

        [RelayCommand]
        private async Task PickImageLeft(TeacherCompanion.Models.Exam.MatchPair pair)
        {
            if (pair == null) return;

            // Get the active window storage provider directly from Avalonia app lifetime
            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow?.StorageProvider is { } provider)
            {
                var files = await provider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
                {
                    Title = "Select Column A Picture",
                    AllowMultiple = false,
                    FileTypeFilter = new[] { Avalonia.Platform.Storage.FilePickerFileTypes.ImageAll }
                });

                if (files != null && files.Count > 0)
                {
                    pair.ImagePathLeft = files[0].Path.LocalPath;
                    OnPropertyChanged(nameof(EditingTask));
                }
            }
        }

        [RelayCommand]
        private async Task PickImageRight(TeacherCompanion.Models.Exam.MatchPair pair)
        {
            if (pair == null) return;

            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow?.StorageProvider is { } provider)
            {
                var files = await provider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
                {
                    Title = "Select Column B Picture",
                    AllowMultiple = false,
                    FileTypeFilter = new[] { Avalonia.Platform.Storage.FilePickerFileTypes.ImageAll }
                });

                if (files != null && files.Count > 0)
                {
                    pair.ImagePathRight = files[0].Path.LocalPath;
                    OnPropertyChanged(nameof(EditingTask));
                }
            }
        }

        [RelayCommand]
        private void ShuffleMatchPairs()
        {
            if (EditingTask?.Data?.MatchPairs == null || EditingTask.Data.MatchPairs.Count <= 1) return;

            var rnd = new Random();
            var shuffledRights = EditingTask.Data.MatchPairs.Select(p => p.ItemRight).OrderBy(_ => rnd.Next()).ToList();
            var shuffledImagesRight = EditingTask.Data.MatchPairs.Select(p => p.ImagePathRight).OrderBy(_ => rnd.Next()).ToList();

            for (int i = 0; i < EditingTask.Data.MatchPairs.Count; i++)
            {
                EditingTask.Data.MatchPairs[i].ItemRight = shuffledRights[i];
                EditingTask.Data.MatchPairs[i].ImagePathRight = shuffledImagesRight[i];
            }

            OnPropertyChanged(nameof(EditingTask));
        }
        #endregion
    }
}
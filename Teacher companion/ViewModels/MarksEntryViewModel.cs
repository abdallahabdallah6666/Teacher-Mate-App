using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class MarksEntryViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext _db;
        private readonly int _classroomId;
        private bool _isSuppressingCacheTriggers = false;

        // --- In-Memory Scratchpad "Ghost Save" Cache Dictionary ---
        // Key: Tuple of (PupilId, TermIndex) -> Value: Temporary state data holding uncommitted changes
        private readonly Dictionary<(int PupilId, int TermIndex), GhostMarkEntryState> _ghostCache = new();

        // --- Class Roster Collection & Selection Trackers ---
        public ObservableCollection<PupilModel> PupilRoster { get; } = new();

        [ObservableProperty]
        private PupilModel? _selectedPupil;

        // --- Exit Dialog & Validation State Flags ---
        [ObservableProperty]
        private bool _isExitPromptVisible = false;

        [ObservableProperty]
        private bool _hasErrors = false;

        // --- Tab Indicator System (0 = Trim 1, 1 = Trim 2, 2 = Trim 3) ---
        [ObservableProperty]
        private int _selectedSemesterIndex = 0;

        // --- Continuous Evaluation Mark Fields (Scores bound to your view textboxes) ---
        [ObservableProperty]
        private string _readingAndSongsMark = string.Empty;

        [ObservableProperty]
        private string _writtenExpressionMark = string.Empty;

        [ObservableProperty]
        private string _oralInteractionMark = string.Empty;

        // --- Exams & Tests Mark Fields ---
        [ObservableProperty]
        private string _examMark = string.Empty;

        // --- Criteria Checklist Collections & Item Properties ---
        public List<string> CriteriaGrades { get; } = new() { "Excellent", "Good", "Fair", "Needs Improvement" };

        [ObservableProperty] private string? _selectedParticipationGrade;
        [ObservableProperty] private string? _selectedAttendanceGrade;
        [ObservableProperty] private string? _selectedEffortGrade;
        [ObservableProperty] private string? _selectedHomeworkGrade;
        [ObservableProperty] private string? _selectedBehaviorGrade;
        [ObservableProperty] private string? _selectedRespectGrade;

        // --- Constructor ---
        public MarksEntryViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _db = App.DbContext;
            _classroomId = App.ClassData.SelectedClassroomId;

            // 1. Fetch Class Roster from DB
            LoadClassRosterFromDb();

            // 2. Auto-Select the first pupil in line right away
            if (PupilRoster.Count > 0)
            {
                SelectedPupil = PupilRoster[0];
            }
        }

        private void LoadClassRosterFromDb()
        {
            PupilRoster.Clear();
            var pupils = _db.Pupils
                .Where(p => p.ClassId == _classroomId)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToList();

            foreach (var pupil in pupils)
            {
                PupilRoster.Add(pupil);
            }
        }

        // --- Lifecycle Interceptors (Swapping selections seamlessly) ---

        partial void OnSelectedPupilChanging(PupilModel? oldValue, PupilModel? newValue)
        {
            // Ghost save active textboxes values state into memory array before shifting the student pointer
            if (oldValue != null) SaveActiveFieldsToGhostCache(oldValue.Id, SelectedSemesterIndex);
        }

        partial void OnSelectedPupilChanged(PupilModel? oldValue, PupilModel? newValue)
        {
            if (newValue != null) LoadTargetEntryFromGhostOrDb(newValue.Id, SelectedSemesterIndex);
        }

        partial void OnSelectedSemesterIndexChanging(int oldValue, int newValue)
        {
            // Ghost save matching active term index selection bounds before tab switch execution completes
            if (SelectedPupil != null) SaveActiveFieldsToGhostCache(SelectedPupil.Id, oldValue);
        }

        partial void OnSelectedSemesterIndexChanged(int oldValue, int newValue)
        {
            // Pull evaluation records matching the target active trim index selection
            if (SelectedPupil != null) LoadTargetEntryFromGhostOrDb(SelectedPupil.Id, newValue);
        }

        // --- Input Monitoring Event Triggers (Real-Time Validations) ---

        protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (!_isSuppressingCacheTriggers &&
                (e.PropertyName == nameof(ReadingAndSongsMark) ||
                 e.PropertyName == nameof(WrittenExpressionMark) ||
                 e.PropertyName == nameof(OralInteractionMark) ||
                 e.PropertyName == nameof(ExamMark)))
            {
                RunInputFieldsValidationChecks();
            }
        }

        // --- In-Memory Ghost Cache Operations Framework ---

        private void SaveActiveFieldsToGhostCache(int pupilId, int termIndex)
        {
            var state = new GhostMarkEntryState
            {
                ReadingMark = ReadingAndSongsMark,
                WrittenMark = WrittenExpressionMark,
                OralMark = OralInteractionMark,
                ExamMark = ExamMark,
                Participation = SelectedParticipationGrade,
                Attendance = SelectedAttendanceGrade,
                Effort = SelectedEffortGrade,
                Homework = SelectedHomeworkGrade,
                Behavior = SelectedBehaviorGrade,
                Respect = SelectedRespectGrade
            };

            _ghostCache[(pupilId, termIndex)] = state;
        }

        private void LoadTargetEntryFromGhostOrDb(int pupilId, int termIndex)
        {
            _isSuppressingCacheTriggers = true;

            // Step A: Check if there's an active edited state in the in-memory scratchpad first
            if (_ghostCache.TryGetValue((pupilId, termIndex), out var cachedState))
            {
                ReadingAndSongsMark = cachedState.ReadingMark;
                WrittenExpressionMark = cachedState.WrittenMark;
                OralInteractionMark = cachedState.OralMark;
                ExamMark = cachedState.ExamMark;
                SelectedParticipationGrade = cachedState.Participation;
                SelectedAttendanceGrade = cachedState.Attendance;
                SelectedEffortGrade = cachedState.Effort;
                SelectedHomeworkGrade = cachedState.Homework;
                SelectedBehaviorGrade = cachedState.Behavior;
                SelectedRespectGrade = cachedState.Respect;
            }
            else
            {
                // Step B: REAL SQL SERVER LOAD OPERATION ✅
                // Semester maps to database property (Index 0 = Semester 1, 1 = Semester 2, 2 = Semester 3)
                int databaseSemester = termIndex + 1;

                var existingDbMark = _db.StudentMarks
                    .FirstOrDefault(m => m.PupilID == pupilId && m.Semester == databaseSemester);

                if (existingDbMark != null)
                {
                    ReadingAndSongsMark = existingDbMark.ReadingAndSongsMark?.ToString() ?? string.Empty;
                    WrittenExpressionMark = existingDbMark.WrittenExpressionMark?.ToString() ?? string.Empty;
                    OralInteractionMark = existingDbMark.OralInteractionMark?.ToString() ?? string.Empty;
                    ExamMark = existingDbMark.ExamMark?.ToString() ?? string.Empty;

                    // Reverse Mapping: DB Chars ("A","B","C","D") mapped back to UI display strings
                    SelectedParticipationGrade = MapCharToGradeString(existingDbMark.SelectedParticipationGrade);
                    SelectedAttendanceGrade = MapCharToGradeString(existingDbMark.SelectedAttendanceGrade);
                    SelectedEffortGrade = MapCharToGradeString(existingDbMark.SelectedEffortGrade);
                    SelectedHomeworkGrade = MapCharToGradeString(existingDbMark.SelectedHomeworkGrade);
                    SelectedBehaviorGrade = MapCharToGradeString(existingDbMark.SelectedBehaviorGrade);
                    SelectedRespectGrade = MapCharToGradeString(existingDbMark.SelectedRespectGrade);
                }
                else
                {
                    // Safe empty default initialization if student has zero database records for this term yet
                    ReadingAndSongsMark = string.Empty;
                    WrittenExpressionMark = string.Empty;
                    OralInteractionMark = string.Empty;
                    ExamMark = string.Empty;

                    SelectedParticipationGrade = CriteriaGrades[1]; // Defaults to "Good"
                    SelectedAttendanceGrade = CriteriaGrades[1];
                    SelectedEffortGrade = CriteriaGrades[1];
                    SelectedHomeworkGrade = CriteriaGrades[1];
                    SelectedBehaviorGrade = CriteriaGrades[1];
                    SelectedRespectGrade = CriteriaGrades[1];
                }
            }

            _isSuppressingCacheTriggers = false;
            RunInputFieldsValidationChecks();
        }

        private void RunInputFieldsValidationChecks()
        {
            HasErrors = IsInvalidScore(ReadingAndSongsMark) ||
                        IsInvalidScore(WrittenExpressionMark) ||
                        IsInvalidScore(OralInteractionMark) ||
                        IsInvalidScore(ExamMark);
        }

        private bool IsInvalidScore(string markText)
        {
            if (string.IsNullOrWhiteSpace(markText)) return false;
            string sanitized = markText.Replace(',', '.').Trim();
            if (double.TryParse(sanitized, out double val))
            {
                return val < 0.0 || val > 20.0;
            }
            return true;
        }

        // --- MAPPING UTILITIES FOR SQL SERVER CHAR COLUMNS ---
        private string MapCharToGradeString(string? dbChar)
        {
            return dbChar?.Trim().ToUpper() switch
            {
                "A" => "Excellent",
                "B" => "Good",
                "C" => "Fair",
                "D" => "Needs Improvement",
                _ => "Good" // Fallback to your Good default
            };
        }

        private string MapGradeStringToChar(string? gradeString)
        {
            return gradeString switch
            {
                "Excellent" => "A",
                "Good" => "B",
                "Fair" => "C",
                "Needs Improvement" => "D",
                _ => "B" // Fallback to B (Good)
            };
        }

        // --- Unified Interactive Exit Confirmation Dialog Triggers ---

        [RelayCommand]
        private void GoBack()
        {
            IsExitPromptVisible = true;
        }

        [RelayCommand]
        private void ConfirmSaveAndQuit()
        {
            if (SelectedPupil != null) SaveActiveFieldsToGhostCache(SelectedPupil.Id, SelectedSemesterIndex);

            try
            {
                // Determine the active academic cycle year safely
                string currentAcademicYear = $"{DateTime.Now.Year}-{DateTime.Now.Year + 1}";

                // 2. REAL SQL SERVER BULK TRANSACTION WRITE BACK ✅
                foreach (var entry in _ghostCache)
                {
                    int pupilId = entry.Key.PupilId;
                    int databaseSemester = entry.Key.TermIndex + 1; // 1, 2, or 3
                    GhostMarkEntryState cachedRecord = entry.Value;

                    // Query using your model properties layout rules
                    var dbMarkRecord = _db.StudentMarks
                        .FirstOrDefault(m => m.PupilID == pupilId && m.Semester == databaseSemester);

                    if (dbMarkRecord == null)
                    {
                        dbMarkRecord = new StudentMarks
                        {
                            PupilID = pupilId,
                            Semester = databaseSemester,
                            AcademicYear = currentAcademicYear
                        };
                        _db.StudentMarks.Add(dbMarkRecord);
                    }

                    // Convert and parse numeric inputs
                    dbMarkRecord.ReadingAndSongsMark = double.TryParse(cachedRecord.ReadingMark?.Replace(',', '.'), out var rm) ? rm : (double?)null;
                    dbMarkRecord.WrittenExpressionMark = double.TryParse(cachedRecord.WrittenMark?.Replace(',', '.'), out var wm) ? wm : (double?)null;
                    dbMarkRecord.OralInteractionMark = double.TryParse(cachedRecord.OralMark?.Replace(',', '.'), out var om) ? om : (double?)null;
                    dbMarkRecord.ExamMark = double.TryParse(cachedRecord.ExamMark?.Replace(',', '.'), out var em) ? em : (double?)null;

                    // Forward Mapping: Save UI Dropdown values as single character tags ("A", "B", "C", "D")
                    dbMarkRecord.SelectedParticipationGrade = MapGradeStringToChar(cachedRecord.Participation);
                    dbMarkRecord.SelectedAttendanceGrade = MapGradeStringToChar(cachedRecord.Attendance);
                    dbMarkRecord.SelectedEffortGrade = MapGradeStringToChar(cachedRecord.Effort);
                    dbMarkRecord.SelectedHomeworkGrade = MapGradeStringToChar(cachedRecord.Homework);
                    dbMarkRecord.SelectedBehaviorGrade = MapGradeStringToChar(cachedRecord.Behavior);
                    dbMarkRecord.SelectedRespectGrade = MapGradeStringToChar(cachedRecord.Respect);
                }

                // Push tracking entries to SQL Server Context
                _db.SaveChanges();

                IsExitPromptVisible = false;
                TerminateView();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SQL SERVER TRANSACTION ERROR] Commit phase failed: {ex.Message}");
            }
        }

        [RelayCommand]
        private void DiscardChangesAndQuit()
        {
            _ghostCache.Clear();
            IsExitPromptVisible = false;
            TerminateView();
        }

        [RelayCommand]
        private void CancelExitPrompt()
        {
            IsExitPromptVisible = false;
        }

        private void TerminateView()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }

    public class GhostMarkEntryState
    {
        public string ReadingMark { get; set; } = string.Empty;
        public string WrittenMark { get; set; } = string.Empty;
        public string OralMark { get; set; } = string.Empty;
        public string ExamMark { get; set; } = string.Empty;
        public string? Participation { get; set; }
        public string? Attendance { get; set; }
        public string? Effort { get; set; }
        public string? Homework { get; set; }
        public string? Behavior { get; set; }
        public string? Respect { get; set; }
    }
}
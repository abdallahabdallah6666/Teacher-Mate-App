using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class AssessmentViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly int _classroomId;

        // --- Read-Only Memory Pockets (UI elements bind directly here) ---
        public ObservableCollection<PupilModel> PupilRoster { get; } = new();
        public ObservableCollection<AssessmentStateLocalDto> AssessmentStates { get; } = new();

        public List<DateTime> ActiveLessonDates { get; } = new();
        public Dictionary<DateTime, List<CompetencyCriterion>> SyllabusMap { get; } = new();

        // Holds the Y-Axis Criteria Rows for the Matrix Grid
        public ObservableCollection<CriterionScorecardRow> CriteriaScorecard { get; } = new();

        // Pure 3-part composite cache key: (PupilId, CriterionId, DateKey) -> prevents cross-cell bleeding!
        private readonly Dictionary<(int PupilId, int CriterionId, string DateKey), string> _ghostSaveCache = new();

        [ObservableProperty]
        private int _selectedSemesterIndex = 0;

        [ObservableProperty]
        private PupilModel? _selectedPupil;

        public event EventHandler? OnDataMatrixPopulated;

        public AssessmentViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _classroomId = App.ClassData.SelectedClassroomId;

            // Defer initial load until UI control tree binding finishes
            Dispatcher.UIThread.Post(async () =>
            {
                await LoadDataAsync();
            });
        }

        partial void OnSelectedSemesterIndexChanged(int value)
        {
            _ = LoadDataAsync();
        }

        partial void OnSelectedPupilChanged(PupilModel? value)
        {
            if (value != null)
            {
                BuildScorecard();
            }
        }

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            try
            {
                var (pupils, trackingRecords) = await RunDbAsync(db =>
                {
                    // 1. Fetch Class Roster
                    var classPupils = db.Pupils
                        .AsNoTracking()
                        .Where(p => p.ClassId == _classroomId)
                        .OrderBy(p => p.LastName)
                        .ThenBy(p => p.FirstName)
                        .ToList();

                    // 2. Build the vacation-bounded date slice calculations
                    BuildLessonDatesSystem(db);

                    // 3. Fetch existing continuous assessment tracking rows
                    var pupilIds = classPupils.Select(p => p.Id).ToList();
                    var records = db.DailyCompetencyTracking
                        .AsNoTracking()
                        .Where(t => pupilIds.Contains(t.PupilId))
                        .ToList();

                    return (classPupils, records);
                });

                // Populate UI Collections on UI Thread
                PupilRoster.Clear();
                foreach (var pupil in pupils)
                {
                    PupilRoster.Add(pupil);
                }

                AssessmentStates.Clear();
                var groupedRecords = trackingRecords.GroupBy(t => t.PupilId);

                foreach (var group in groupedRecords)
                {
                    var dto = new AssessmentStateLocalDto { PupilId = group.Key };

                    foreach (var record in group)
                    {
                        string dateStr = record.TrackingDate.ToString("dd/MM");
                        string stateCompositeKey = $"{record.CompetencyCriterionId}_{dateStr}";

                        dto.Grades[stateCompositeKey] = record.SkillLevel;
                    }

                    AssessmentStates.Add(dto);
                }

                // Auto-select first pupil if unselected
                if (PupilRoster.Any() && SelectedPupil == null)
                {
                    SelectedPupil = PupilRoster.First();
                }

                // Rebuild scorecard layout cells matching current tab timelines
                BuildScorecard();

                // Notify view code-behind to generate X-Axis Date columns
                OnDataMatrixPopulated?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Matrix Error] Data context resolution failed: {ex.Message}");
            }
        }

        public void BuildScorecard()
        {
            CriteriaScorecard.Clear();

            var officialCriteriaNames = new Dictionary<int, string>
            {
                { 1, "Oral Production / Performance" },
                { 2, "Reading Fluency & Phonicking" },
                { 3, "Written Expression & Composition" },
                { 4, "Listening Comprehension" },
                { 5, "Vocabulary & Lexical Drill" },
                { 6, "Grammatical Accuracy" },
                { 7, "Spelling & Orthography" },
                { 8, "Pronunciation & Intonation" },
                { 9, "Songs, Rhymes & Chant Drills" },
                { 10, "Interactive Group Response" },
                { 11, "Classroom Participation" },
                { 12, "Homework Quality & Completion" },
                { 13, "Notebook Neatness & Copying" },
                { 14, "Behavior & Respect" },
                { 15, "Attendance & Punctuality" },
                { 16, "Effort & Academic Perseverance" }
            };

            if (SelectedPupil == null) return;

            var studentState = AssessmentStates.FirstOrDefault(s => s.PupilId == SelectedPupil.Id);

            foreach (var kvp in officialCriteriaNames)
            {
                var row = new CriterionScorecardRow
                {
                    CriterionId = kvp.Key,
                    CriterionName = kvp.Value
                };

                foreach (var lessonDate in ActiveLessonDates)
                {
                    string dateKey = lessonDate.ToString("dd/MM");
                    var cacheKey = (SelectedPupil.Id, kvp.Key, dateKey);
                    string stateCompositeKey = $"{kvp.Key}_{dateKey}";

                    // PRIORITY 1: Check memory scratchpad cache
                    if (_ghostSaveCache.TryGetValue(cacheKey, out string? pendingGhostGrade))
                    {
                        row.GradesByDate[dateKey] = pendingGhostGrade;
                    }
                    // PRIORITY 2: Fallback to student state lookup matching specific cell context
                    else if (studentState != null && studentState.Grades.TryGetValue(stateCompositeKey, out string? existingGrade))
                    {
                        row.GradesByDate[dateKey] = existingGrade;
                    }
                    else
                    {
                        row.GradesByDate[dateKey] = "-"; // Baseline placeholder
                    }
                }

                CriteriaScorecard.Add(row);
            }
        }

        private void BuildLessonDatesSystem(AppDbContext db)
        {
            ActiveLessonDates.Clear();

            List<DayOfWeek> scheduleWeekdays = db.ScheduleSlots
                .Where(fss => fss.ClassroomId == _classroomId)
                .Select(fss => fss.Day)
                .Distinct()
                .ToList();

            AcademicYearSetting? activeYear = db.AcademicYearSettings
                .FirstOrDefault(ay => ay.IsActive);

            if (activeYear == null || !scheduleWeekdays.Any())
            {
                Debug.WriteLine("[Matrix Engine] Configuration missing.");
                ActiveLessonDates.Add(DateTime.Now.Date);
                return;
            }

            List<VacationPeriod> vacations = db.VacationPeriods
                .Where(v => v.AcademicYearSettingId == activeYear.Id)
                .OrderBy(v => v.StartDate)
                .ToList();

            if (vacations.Count < 2)
            {
                Debug.WriteLine("[Matrix Engine Warning] At least 2 vacation blocks needed.");
                ActiveLessonDates.Add(DateTime.Now.Date);
                return;
            }

            DateTime semesterStart;
            DateTime semesterEnd;

            int currentTab = SelectedSemesterIndex;

            if (currentTab == 0) // Trimestre 1
            {
                semesterStart = activeYear.SchoolStartDate.Date;
                semesterEnd = vacations[0].StartDate.Date;
            }
            else if (currentTab == 1) // Trimestre 2
            {
                semesterStart = vacations[0].EndDate.Date;
                semesterEnd = vacations[1].StartDate.Date;
            }
            else // Trimestre 3
            {
                semesterStart = vacations[1].EndDate.Date;
                semesterEnd = activeYear.SchoolEndDate.Date;
            }

            List<DateTime> validYearTeachingDates = new();

            for (DateTime current = semesterStart; current <= semesterEnd; current = current.AddDays(1))
            {
                if (scheduleWeekdays.Contains(current.DayOfWeek))
                {
                    bool isHoliday = vacations.Any(v => current.Date >= v.StartDate.Date && current.Date <= v.EndDate.Date);
                    if (!isHoliday)
                    {
                        validYearTeachingDates.Add(current.Date);
                    }
                }
            }

            List<SequenceModel> annualProgressionTree = db.Sequences
                .Include(s => s.Sections)
                    .ThenInclude(sec => sec.Sessions)
                .OrderBy(s => s.SequenceIndex)
                .ToList();

            int totalAvailableLessonsCount = annualProgressionTree
                .SelectMany(s => s.Sections)
                .Sum(sec => sec.Sessions.Count);

            int databaseSemester = SelectedSemesterIndex + 1;
            int itemsPerPage = 15;
            int skipCount = (databaseSemester - 1) * itemsPerPage;

            int takeCount = Math.Min(itemsPerPage, totalAvailableLessonsCount - skipCount);

            if (takeCount > 0 && validYearTeachingDates.Any())
            {
                List<DateTime> trimesterSessions = validYearTeachingDates
                    .OrderBy(d => d)
                    .Take(Math.Min(takeCount, validYearTeachingDates.Count))
                    .ToList();

                ActiveLessonDates.AddRange(trimesterSessions);
            }
            else
            {
                ActiveLessonDates.Add(DateTime.Now.Date);
            }
        }

        public void UpdateCriterionGhostSave(int pupilId, int criterionId, string dateKey, string selectedSkillLevel)
        {
            var cacheKey = (pupilId, criterionId, dateKey);

            _ghostSaveCache[cacheKey] = selectedSkillLevel;

            var studentState = AssessmentStates.FirstOrDefault(s => s.PupilId == pupilId);
            if (studentState == null)
            {
                studentState = new AssessmentStateLocalDto { PupilId = pupilId };
                AssessmentStates.Add(studentState);
            }

            string stateCompositeKey = $"{criterionId}_{dateKey}";
            studentState.Grades[stateCompositeKey] = selectedSkillLevel;
        }

        public async Task SaveAndExitViewAsync()
        {
            if (!_ghostSaveCache.Any()) return;

            try
            {
                await RunDbAsync(db =>
                {
                    var touchedPupilIds = _ghostSaveCache.Keys.Select(k => k.PupilId).Distinct().ToList();

                    var existingDbRecords = db.DailyCompetencyTracking
                        .Where(t => touchedPupilIds.Contains(t.PupilId))
                        .ToList();

                    foreach (var cacheItem in _ghostSaveCache)
                    {
                        int currentPupilId = cacheItem.Key.PupilId;
                        int currentCriterionId = cacheItem.Key.CriterionId;
                        string currentDateKey = cacheItem.Key.DateKey; // "dd/MM"
                        string currentSkillLevel = cacheItem.Value;

                        // Precise Year Resolution against ActiveLessonDates context
                        DateTime resolvedDate = ActiveLessonDates.FirstOrDefault(d => d.ToString("dd/MM") == currentDateKey);
                        if (resolvedDate == default)
                        {
                            int parsedDay = int.Parse(currentDateKey.Split('/')[0]);
                            int parsedMonth = int.Parse(currentDateKey.Split('/')[1]);
                            resolvedDate = new DateTime(DateTime.Now.Year, parsedMonth, parsedDay);
                        }

                        var existingRecord = existingDbRecords.FirstOrDefault(r =>
                            r.PupilId == currentPupilId &&
                            r.CompetencyCriterionId == currentCriterionId &&
                            r.TrackingDate.Date == resolvedDate.Date);

                        if (existingRecord != null)
                        {
                            existingRecord.SkillLevel = currentSkillLevel;
                            existingRecord.LastUpdated = DateTime.Now;
                            db.DailyCompetencyTracking.Update(existingRecord);
                        }
                        else
                        {
                            var newRecord = new DailyCompetencyTracking
                            {
                                PupilId = currentPupilId,
                                CompetencyCriterionId = currentCriterionId,
                                SkillLevel = currentSkillLevel,
                                TrackingDate = resolvedDate,
                                LastUpdated = DateTime.Now
                            };
                            db.DailyCompetencyTracking.Add(newRecord);
                        }
                    }

                    db.SaveChanges();
                });

                _ghostSaveCache.Clear();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Final Save Error] Exit sync layout fault: {ex.Message}");
            }
        }

        [RelayCommand]
        public async Task GoBack()
        {
            await SaveAndExitViewAsync();

            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }

    // --- DTOs ---
    public class AssessmentStateLocalDto
    {
        public int PupilId { get; set; }
        public Dictionary<string, string> Grades { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class CriterionScorecardRow
    {
        public int CriterionId { get; set; }
        public string CriterionName { get; set; } = string.Empty;
        public Dictionary<string, string> GradesByDate { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
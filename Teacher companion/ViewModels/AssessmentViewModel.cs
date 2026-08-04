using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Data;
using Teacher_companion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class AssessmentViewModel : ObservableObject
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

		public AssessmentViewModel(IWindowService windowService)
		{
			_windowService = windowService;
			_classroomId = App.ClassData.SelectedClassroomId;

			_ = LoadDataAsync();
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
				int databaseSemester = SelectedSemesterIndex + 1; // 1, 2, or 3

				using (var db = new AppDbContext())
				{
					// 1. Fetch Class Roster
					var pupils = await db.Pupils
						.Where(p => p.ClassId == _classroomId)
						.OrderBy(p => p.LastName)
						.ThenBy(p => p.FirstName)
						.ToListAsync();

					PupilRoster.Clear();
					foreach (var pupil in pupils) PupilRoster.Add(pupil);

					// 2 & 3. Run the vacation-bounded date slice calculations
					await BuildLessonDatesSystem(db);

					// 4. Fetch existing continuous assessment tracking rows
					var pupilIds = pupils.Select(p => p.Id).ToList();
					var trackingRecords = await db.DailyCompetencyTracking
						.Where(t => pupilIds.Contains(t.PupilId))
						.ToListAsync();

					AssessmentStates.Clear();
					var groupedRecords = trackingRecords.GroupBy(t => t.PupilId);

					foreach (var group in groupedRecords)
					{
						var dto = new AssessmentStateLocalDto { PupilId = group.Key };

						foreach (var record in group)
						{
							// FIX: Using your exact model's TrackingDate property to map loaded values!
							string dateStr = record.TrackingDate.ToString("dd/MM");
							string stateCompositeKey = $"{record.CompetencyCriterionId}_{dateStr}";

							dto.Grades[stateCompositeKey] = record.SkillLevel;
						}

						AssessmentStates.Add(dto);
					}
				}

				// Auto-select the first student so the grid isn't empty on launch
				if (PupilRoster.Any() && SelectedPupil == null)
				{
					SelectedPupil = PupilRoster.First();
				}

				// Rebuild scorecard layout cells matching current tab timelines
				BuildScorecard();

				// Tell the code-behind to generate the X-Axis Date columns
				OnDataMatrixPopulated?.Invoke(this, EventArgs.Empty);
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[Matrix Error] Data context resolution failed: {ex.Message}");
			}
		}

		public event EventHandler? OnDataMatrixPopulated;

		public void BuildScorecard()
		{
			CriteriaScorecard.Clear();

			// Clean 16 Hardcoded Criteria Matrix Blueprint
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

				// Map cells out to every individual column date on the X-Axis separately!
				foreach (var lessonDate in ActiveLessonDates)
				{
					string dateKey = lessonDate.ToString("dd/MM");
					var cacheKey = (SelectedPupil.Id, kvp.Key, dateKey);
					string stateCompositeKey = $"{kvp.Key}_{dateKey}";

					// PRIORITY 1: Check memory ghost scratchpad cache first
					if (_ghostSaveCache.TryGetValue(cacheKey, out string? pendingGhostGrade))
					{
						row.GradesByDate[dateKey] = pendingGhostGrade;
					}
					// PRIORITY 2: Fallback to student state lookup matching specific isolated cell composite key context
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

		private async Task BuildLessonDatesSystem(AppDbContext db)
		{
			ActiveLessonDates.Clear();

			List<DayOfWeek> scheduleWeekdays = await db.ScheduleSlots
				.Where(fss => fss.ClassroomId == _classroomId)
				.Select(fss => fss.Day)
				.Distinct()
				.ToListAsync();

			AcademicYearSetting? activeYear = await db.AcademicYearSettings
				.FirstOrDefaultAsync(ay => ay.IsActive);

			if (activeYear == null || !scheduleWeekdays.Any())
			{
				System.Diagnostics.Debug.WriteLine("[Matrix Engine] Configuration missing.");
				ActiveLessonDates.Add(DateTime.Now.Date);
				return;
			}

			List<VacationPeriod> vacations = await db.VacationPeriods
				.Where(v => v.AcademicYearSettingId == activeYear.Id)
				.OrderBy(v => v.StartDate)
				.ToListAsync();

			if (vacations.Count < 2)
			{
				System.Diagnostics.Debug.WriteLine("[Matrix Engine Warning] At least 2 vacation blocks needed.");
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

			List<DateTime> validYearTeachingDates = new List<DateTime>();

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

			List<SequenceModel> annualProgressionTree = await db.Sequences
				.Include(s => s.Sections)
					.ThenInclude(sec => sec.Sessions)
				.OrderBy(s => s.SequenceIndex)
				.ToListAsync();

			int totalAvailableLessonsCount = 0;
			foreach (SequenceModel sequence in annualProgressionTree)
			{
				foreach (SectionModel section in sequence.Sections)
				{
					totalAvailableLessonsCount += section.Sessions.Count;
				}
			}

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

			// Save to local ghost write cache instantly
			_ghostSaveCache[cacheKey] = selectedSkillLevel;

			// Mirror it out cleanly inside our localized active data layout memory pocket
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
				using (var db = new AppDbContext())
				{
					var touchedPupilIds = _ghostSaveCache.Keys.Select(k => k.PupilId).Distinct().ToList();

					var existingDbRecords = await db.DailyCompetencyTracking
						.Where(t => touchedPupilIds.Contains(t.PupilId))
						.ToListAsync();

					foreach (var cacheItem in _ghostSaveCache)
					{
						int currentPupilId = cacheItem.Key.PupilId;
						int currentCriterionId = cacheItem.Key.CriterionId;
						string currentDateKey = cacheItem.Key.DateKey; // "dd/MM"
						string currentSkillLevel = cacheItem.Value;

						int parsedDay = int.Parse(currentDateKey.Split('/')[0]);
						int parsedMonth = int.Parse(currentDateKey.Split('/')[1]);
						int targetYear = DateTime.Now.Year;

						DateTime resolvedDate = new DateTime(targetYear, parsedMonth, parsedDay);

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
								TrackingDate = resolvedDate, // Saves verified date target to your model!
								LastUpdated = DateTime.Now
							};
							db.DailyCompetencyTracking.Add(newRecord);
						}
					}

					await db.SaveChangesAsync();
					_ghostSaveCache.Clear();
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[Final Save Error] Exit sync layout fault: {ex.Message}");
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
		// Key string format is "CriterionId_DateKey" to keep cell structures separated
		public Dictionary<string, string> Grades { get; set; } = new(StringComparer.OrdinalIgnoreCase);
	}

	public class CriterionScorecardRow
	{
		public int CriterionId { get; set; }
		public string CriterionName { get; set; } = string.Empty;
		public Dictionary<string, string> GradesByDate { get; set; } = new(StringComparer.OrdinalIgnoreCase);
	}
}
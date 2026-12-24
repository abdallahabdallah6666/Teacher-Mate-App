using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public enum ActiveViewMode
	{
		DailySchedule,
		AnnualDistribution3AP,
		AnnualDistribution4AP,
		AnnualDistribution5AP
	}

	public partial class PlannerViewModel : ViewModelBase
	{
		#region Fields & Dependencies

		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
		private readonly int SessionNumber = 2;

		#endregion

		#region Properties

		public AnnualDistribution3APViewModel Distribution3AP { get; }
		public AnnualDistribution4APViewModel Distribution4AP { get; }
		public AnnualDistribution5APViewModel Distribution5AP { get; }

		[ObservableProperty]
		private bool _isSidebarOpen;

		[ObservableProperty]
		private bool _isListButtonVisible = true;

		[ObservableProperty]
		private ActiveViewMode _currentView = ActiveViewMode.DailySchedule;

		[ObservableProperty]
		private bool _isWizardOpen = true;

		[ObservableProperty]
		private bool _isSetupWizardVisible;

		public ObservableCollection<PlannerRowViewModel> ClassRows { get; } = new();
		public ObservableCollection<TimetableRowValue> TimetableRows { get; } = new();

		#endregion

		#region Constructor

		public PlannerViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			Distribution3AP = new AnnualDistribution3APViewModel();
			Distribution4AP = new AnnualDistribution4APViewModel();
			Distribution5AP = new AnnualDistribution5APViewModel();

			LoadClassrooms();
			DetermineWizardVisibility();
		}

		#endregion

		#region Commands

		[RelayCommand]
		private void ToggleSidebar()
		{
			IsSidebarOpen = !IsSidebarOpen;
		}

		[RelayCommand]
		private void SwitchView(ActiveViewMode mode)
		{
			CurrentView = mode;
			IsSidebarOpen = false;
			IsListButtonVisible = true;

			try
			{
				switch (mode)
				{
					case ActiveViewMode.AnnualDistribution3AP:
						Distribution3AP?.LoadSyllabusFromDb();
						break;

					case ActiveViewMode.AnnualDistribution4AP:
						Distribution4AP?.LoadSyllabusFromDb();
						break;

					case ActiveViewMode.AnnualDistribution5AP:
						Distribution5AP?.LoadSyllabusFromDb();
						break;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] SwitchView error: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not load the selected annual distribution.",
					details: ex.ToString(),
					title: "Distribution Error");
			}
		}

		[RelayCommand]
		private void RemoveSession(FinalScheduleSlot slot)
		{
			var row = ClassRows.FirstOrDefault(r => r.Classroom.Id == slot.ClassroomId);
			if (row != null)
			{
				row.Slots.Remove(slot);
				row.UpdateTracking();

				RefreshSaveButtonState();
			}
		}

		[RelayCommand(CanExecute = nameof(IsScheduleComplete))]
		private async Task SaveScheduleAsync()
		{
			try
			{
				List<FinalScheduleSlot> stagedSlots = ClassRows
					.SelectMany(row => row.Slots.Select(slot => new FinalScheduleSlot
					{
						ClassroomId = row.Classroom.Id,
						Day = slot.Day,
						StartTime = slot.StartTime,
						EndTime = slot.EndTime
					}))
					.ToList();

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							await db.Database.ExecuteSqlRawAsync("DELETE FROM ScheduleSlots");
							await db.ScheduleSlots.AddRangeAsync(stagedSlots);
							await db.SaveChangesAsync();
						});
					},
					userMessage: "Could not save the weekly schedule to the database.");

				if (!saved)
					return;

				await GenerateWeeklyTimetableMatrixAsync();

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					IsWizardOpen = false;
					IsSetupWizardVisible = false;
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] SaveSchedule failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while saving the schedule.",
					details: ex.ToString(),
					title: "Save Failed");
			}
		}

		[RelayCommand]
		private async Task OpenWizardForModificationAsync()
		{
			try
			{
				List<FinalScheduleSlot> savedSlots = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						savedSlots = await RunDbAsync(async db =>
							await db.ScheduleSlots.AsNoTracking().ToListAsync());
					},
					userMessage: "Could not load saved schedule slots for modification.");

				if (!loaded)
					return;

				LoadClassrooms();

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					foreach (var slot in savedSlots)
					{
						var matchingRow = ClassRows.FirstOrDefault(r => r.Classroom.Id == slot.ClassroomId);
						if (matchingRow != null)
						{
							matchingRow.Slots.Add(slot);
							matchingRow.UpdateTracking();
						}
					}

					RefreshSaveButtonState();
					IsWizardOpen = true;
					IsSetupWizardVisible = true;
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] OpenWizardForModification failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while opening the schedule wizard.",
					details: ex.ToString(),
					title: "Wizard Error");
			}
		}

		[RelayCommand]
		private async Task CloseWizardAsync()
		{
			try
			{
				bool hasSavedSchedule = false;

				bool checkedDb = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						hasSavedSchedule = await RunDbAsync(async db =>
							await db.ScheduleSlots.AsNoTracking().AnyAsync());
					},
					userMessage: "Could not verify whether a saved schedule exists.");

				if (!checkedDb)
					return;

				if (hasSavedSchedule)
				{
					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						IsWizardOpen = false;
						IsSetupWizardVisible = false;
					});

					LoadClassrooms();
					await GenerateWeeklyTimetableMatrixAsync();
				}
				else
				{
					GoBack();
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] CloseWizard failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while closing the wizard.",
					details: ex.ToString(),
					title: "Wizard Error");
			}
		}

		[RelayCommand]
		private async Task PrintToPdfAsync()
		{
			try
			{
				List<FinalScheduleSlot> scheduleSlots = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						scheduleSlots = await RunDbAsync(async db =>
							await db.ScheduleSlots
								.AsNoTracking()
								.Include(s => s.Classroom)
								.ToListAsync());
					},
					userMessage: "Could not load schedule slots for PDF export.");

				if (!loaded)
					return;

				if (scheduleSlots == null || !scheduleSlots.Any())
				{
					Debug.WriteLine("[ViewModel] No schedule slots found in the database to print.");
					_errorOverlayService.ShowNotice(
						"There are no saved schedule slots to export to PDF.",
						title: "PDF Export Notice");
					return;
				}

				var pdfService = new PdfPrinterService();
				string school = App.AccountService?.Schools?.FirstOrDefault() ?? string.Empty;

				string? pdfPath = pdfService.GenerateAndOpenPlanningPdf(
					scheduleSlots: scheduleSlots,
					teacher: App.AccountService?.FullName ?? string.Empty,
					school: school,
					academicYear: "2026/2027",
					title: "Weekly Schedule"
				);

				if (string.IsNullOrEmpty(pdfPath))
				{
					Debug.WriteLine("[ViewModel] Failed to generate or open the schedule PDF.");
					_errorOverlayService.ShowNotice(
						"Could not generate or open the schedule PDF.",
						title: "PDF Export Error");
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] PrintToPdf failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while exporting the schedule PDF.",
					details: ex.ToString(),
					title: "PDF Export Error");
			}
		}

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		#endregion

		#region Scheduling & Setup Methods

		private void LoadClassrooms()
		{
			try
			{
				using var context = App.CreateDbContext();
				var classrooms = context.Classrooms
					.AsNoTracking()
					.OrderBy(c => c.Grade)
					.ThenBy(c => c.Name)
					.ToList();

				ClassRows.Clear();
				foreach (var classroom in classrooms)
				{
					ClassRows.Add(new PlannerRowViewModel(classroom, _errorOverlayService));
				}

				RefreshSaveButtonState();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] LoadClassrooms failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not load classrooms from the database.",
					details: ex.ToString(),
					title: "Classroom Load Error");
			}
		}

		private void DetermineWizardVisibility()
		{
			try
			{
				using var context = App.CreateDbContext();
				bool hasSavedSchedule = context.ScheduleSlots.AsNoTracking().Any();

				IsWizardOpen = !hasSavedSchedule;
				IsSetupWizardVisible = !hasSavedSchedule;

				if (hasSavedSchedule)
				{
					GenerateWeeklyTimetableMatrix();
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] DetermineWizardVisibility failed: {ex.Message}");
				IsWizardOpen = true;
				IsSetupWizardVisible = true;
				_errorOverlayService.ShowNotice(
					"Could not check saved schedule state; opening the setup wizard.",
					details: ex.ToString(),
					title: "Schedule Notice");
			}
		}

		public bool IsScheduleComplete()
		{
			if (!ClassRows.Any()) return false;
			return ClassRows.All(row => row.SessionCount == SessionNumber);
		}

		public void RefreshSaveButtonState()
		{
			SaveScheduleCommand.NotifyCanExecuteChanged();
		}

		public bool IsTimeSlotAvailable(DayOfWeek day, TimeSpan startTime, TimeSpan duration)
		{
			var endTime = startTime.Add(duration);

			bool hasConflict = ClassRows.Any(r => r.Slots.Any(slot =>
				slot.Day == day &&
				startTime < slot.EndTime &&
				endTime > slot.StartTime));

			return !hasConflict;
		}

		public bool TryAddSession(PlannerRowViewModel row, DayOfWeek day, TimeSpan startTime)
		{
			if (!row.CanAddSession || row.Slots.Any(s => s.Day == day))
			{
				return false;
			}

			if (!IsTimeSlotAvailable(day, startTime, row.SessionDuration))
			{
				return false;
			}

			var endTime = startTime.Add(row.SessionDuration);

			var newSlot = new FinalScheduleSlot
			{
				ClassroomId = row.Classroom.Id,
				Day = day,
				StartTime = startTime,
				EndTime = endTime
			};

			row.Slots.Add(newSlot);
			row.UpdateTracking();

			RefreshSaveButtonState();
			return true;
		}

		#endregion

		#region Timetable Matrix Calculation

		public void GenerateWeeklyTimetableMatrix()
		{
			try
			{
				using var context = App.CreateDbContext();
				var allSlots = context.ScheduleSlots
					.AsNoTracking()
					.Include(s => s.Classroom)
					.ToList();

				var builtRows = BuildTimetableRows(allSlots);

				TimetableRows.Clear();
				foreach (var row in builtRows)
				{
					TimetableRows.Add(row);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] GenerateWeeklyTimetableMatrix failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not build the weekly timetable matrix.",
					details: ex.ToString(),
					title: "Timetable Error");
			}
		}

		public async Task GenerateWeeklyTimetableMatrixAsync()
		{
			try
			{
				List<FinalScheduleSlot> allSlots = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						allSlots = await RunDbAsync(async db =>
							await db.ScheduleSlots
								.AsNoTracking()
								.Include(s => s.Classroom)
								.ToListAsync());
					},
					userMessage: "Could not reload schedule slots for the timetable.");

				if (!loaded)
					return;

				var builtRows = BuildTimetableRows(allSlots);

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					TimetableRows.Clear();
					foreach (var row in builtRows)
					{
						TimetableRows.Add(row);
					}
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PlannerViewModel] GenerateWeeklyTimetableMatrixAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not refresh the weekly timetable matrix.",
					details: ex.ToString(),
					title: "Timetable Error");
			}
		}

		private List<TimetableRowValue> BuildTimetableRows(List<FinalScheduleSlot> allSlots)
		{
			var rows = new List<TimetableRowValue>();
			var targetDays = new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday };

			foreach (var day in targetDays)
			{
				var row = new TimetableRowValue
				{
					Day = day,
					DayName = day.ToString()
				};

				var daySlots = allSlots.Where(s => s.Day == day).ToList();

				foreach (var slot in daySlots)
				{
					if (slot.Classroom == null) continue;

					var card = new TimetableCardViewModel
					{
						Grade = $"Grade {slot.Classroom.Grade}",
						ClassName = slot.Classroom.Name,
						TimeInfo = $"{slot.StartTime:hh\\:mm} - {slot.EndTime:hh\\:mm}",
						ColorHex = GetColorForGrade(slot.Classroom.Grade)
					};

					double durationMins = (slot.EndTime - slot.StartTime).TotalMinutes;
					double startHour = slot.StartTime.TotalHours;

					double periodStart = 0;
					double totalPeriodMins = 90.0;
					TimetableCellPeriod? targetPeriod = null;

					if (startHour >= 8.0 && startHour < 9.5)
					{
						targetPeriod = row.Period1;
						periodStart = 8.0 * 60;
					}
					else if (startHour >= 9.75 && startHour < 11.25)
					{
						targetPeriod = row.Period2;
						periodStart = 9.75 * 60;
					}
					else if (startHour >= 13.0 && startHour < 15.1)
					{
						targetPeriod = row.Period3;
						periodStart = 13.0 * 60;
						totalPeriodMins = 120.0;
					}

					if (targetPeriod != null)
					{
						targetPeriod.ClassCard = card;

						double slotStartMins = slot.StartTime.TotalMinutes - periodStart;
						if (slotStartMins < 0) slotStartMins = 0;

						double startRatio = slotStartMins / totalPeriodMins;
						double durationRatio = durationMins / totalPeriodMins;

						targetPeriod.StartPercent = (int)Math.Round(startRatio * 100);
						targetPeriod.DurationPercent = (int)Math.Round(durationRatio * 100);

						if (targetPeriod.StartPercent < 0) targetPeriod.StartPercent = 0;
						if (targetPeriod.StartPercent + targetPeriod.DurationPercent > 100)
						{
							targetPeriod.DurationPercent = 100 - targetPeriod.StartPercent;
						}
					}
				}

				rows.Add(row);
			}

			return rows;
		}

		private string GetColorForGrade(int grade)
		{
			string[] palette = new[] {
				"#1E3A8A", "#064E3B", "#581C87", "#7C2D12", "#4C1D95", "#881337"
			};

			int index = Math.Abs(grade) % palette.Length;
			return palette[index];
		}

		#endregion
	}

	#region Helper Data Models

	public class TimetableRowValue
	{
		public string DayName { get; set; } = string.Empty;
		public DayOfWeek Day { get; set; }
		public TimetableCellPeriod Period1 { get; set; } = new();
		public TimetableCellPeriod Period2 { get; set; } = new();
		public TimetableCellPeriod Period3 { get; set; } = new();
	}

	public class TimetableCellPeriod
	{
		public TimetableCardViewModel? ClassCard { get; set; }
		public int StartPercent { get; set; } = 0;
		public int DurationPercent { get; set; } = 100;
	}

	public class TimetableCardViewModel
	{
		public string Grade { get; set; } = string.Empty;
		public string ClassName { get; set; } = string.Empty;
		public string TimeInfo { get; set; } = string.Empty;
		public string ColorHex { get; set; } = "#334155";
	}

	#endregion
}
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
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class RollCallViewModel : ViewModelBase
	{
		#region Fields & Services

		public readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
		private bool _showSummaryPanelTransition = false;
		private PupilModel? _lastActionPupil;
		private PupilModel? _selectedSummaryPupil;

		#endregion

		#region Properties & Collections

		public ObservableCollection<PupilModel> PupilRoster { get; } = new();

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CurrentPupilName))]
		[NotifyPropertyChangedFor(nameof(IsSummaryModalVisible))]
		[NotifyPropertyChangedFor(nameof(AreNavigationControlsEnabled))]
		[NotifyPropertyChangedFor(nameof(AreTabContentsEnabled))]
		private PupilModel? _currentPupil;

		public string CurrentPupilName => CurrentPupil != null
			? $"{CurrentPupil.FirstName} {CurrentPupil.LastName}"
			: "Roll Call Complete";

		public bool IsSummaryModalVisible => CurrentPupil == null && _showSummaryPanelTransition && PupilRoster.Count > 0;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(AreNavigationControlsEnabled))]
		private bool _isFirstRunOfToday = true;

		public bool AreNavigationControlsEnabled => !IsSummaryModalVisible || !IsFirstRunOfToday;

		public bool AreTabContentsEnabled => !IsSummaryModalVisible;

		public int TotalPupilsCount => PupilRoster.Count;
		public int PresentCount => PupilRoster.Count(p => p.AttendanceStatus == "Present");
		public int AbsentCount => PupilRoster.Count(p => p.AttendanceStatus == "Absent");

		public System.Collections.IEnumerable PresentPupils => PupilRoster.Where(p => p.AttendanceStatus == "Present");
		public System.Collections.IEnumerable AbsentPupils => PupilRoster.Where(p => p.AttendanceStatus == "Absent");

		[ObservableProperty]
		private bool _isUndoVisible = false;

		public PupilModel? SelectedSummaryPupil
		{
			get => _selectedSummaryPupil;
			set
			{
				if (value == null) return;

				value.AttendanceStatus = value.AttendanceStatus == "Present" ? "Absent" : "Present";
				RefreshSummaryMetrics();

				_selectedSummaryPupil = null;
				OnPropertyChanged(nameof(SelectedSummaryPupil));
			}
		}

		#endregion

		#region Constructor

		public RollCallViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			if (App.ClassData.SelectedClassroomId > 0)
			{
				Dispatcher.UIThread.Post(async () => await LoadClassRosterAsync(App.ClassData.SelectedClassroomId));
			}
		}

		#endregion

		#region Data Loading

		public async Task LoadClassRosterAsync(int classroomId)
		{
			try
			{
				DateTime today = DateTime.Today;
				List<PupilModel> pupils = new();
				List<PupilAbsence> todaysSavedAbsences = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						(pupils, todaysSavedAbsences) = await RunDbAsync(async db =>
						{
							var pList = await db.Pupils
								.AsNoTracking()
								.Where(p => p.ClassId == classroomId)
								.OrderBy(p => p.LastName)
								.ThenBy(p => p.FirstName)
								.ToListAsync();

							var pIds = pList.Select(p => p.Id).ToList();

							var aList = await db.PupilAbsences
								.AsNoTracking()
								.Where(a => pIds.Contains(a.PupilId) && a.AbsenceDate.Date == today)
								.ToListAsync();

							return (pList, aList);
						});
					},
					userMessage: "Could not load the class roster or today's attendance records.");

				if (!loaded)
					return;

				foreach (var pupil in pupils)
				{
					var savedRecord = todaysSavedAbsences.FirstOrDefault(a => a.PupilId == pupil.Id);
					pupil.AttendanceStatus = savedRecord != null
						? (savedRecord.IsPresent ? "Present" : "Absent")
						: "Unmarked";
				}

				bool recordsExistForToday = todaysSavedAbsences.Any();

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					PupilRoster.Clear();
					foreach (var pupil in pupils)
					{
						PupilRoster.Add(pupil);
					}

					if (recordsExistForToday)
					{
						IsFirstRunOfToday = false;
						CurrentPupil = null;
						_showSummaryPanelTransition = true;
						RefreshSummaryMetrics();
					}
					else
					{
						IsFirstRunOfToday = true;
						_showSummaryPanelTransition = false;
						CurrentPupil = PupilRoster.FirstOrDefault(p => p.AttendanceStatus == "Unmarked" || string.IsNullOrEmpty(p.AttendanceStatus))
									   ?? PupilRoster.FirstOrDefault();
					}
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[RollCallViewModel] LoadClassRosterAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading the roll call roster.",
					details: ex.ToString(),
					title: "Roster Load Error");
			}
		}

		#endregion

		#region Commands

		[RelayCommand]
		private void Agree()
		{
			if (CurrentPupil == null) return;

			_lastActionPupil = CurrentPupil;
			CurrentPupil.AttendanceStatus = "Present";

			ShowUndoNotification();
			AdvanceToNextPupil();
		}

		[RelayCommand]
		private void DontAgree()
		{
			if (CurrentPupil == null) return;

			_lastActionPupil = CurrentPupil;
			CurrentPupil.AttendanceStatus = "Absent";

			ShowUndoNotification();
			AdvanceToNextPupil();
		}

		[RelayCommand]
		private void Undo()
		{
			if (_lastActionPupil == null) return;

			_lastActionPupil.AttendanceStatus = "Unmarked";
			CurrentPupil = _lastActionPupil;

			_lastActionPupil = null;
			IsUndoVisible = false;
			_showSummaryPanelTransition = false;

			RefreshSummaryMetrics();
		}

		[RelayCommand]
		private async Task SubmitAttendanceAsync()
		{
			if (PupilRoster.Count == 0) return;

			try
			{
				DateTime today = DateTime.Today;
				var pupilIds = PupilRoster.Select(p => p.Id).ToList();

				var rosterSnapshots = PupilRoster.Select(p => new
				{
					p.Id,
					IsPresent = p.AttendanceStatus == "Present"
				}).ToList();

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var existingAbsences = await db.PupilAbsences
								.Where(a => pupilIds.Contains(a.PupilId) && a.AbsenceDate.Date == today)
								.ToListAsync();

							if (existingAbsences.Any())
							{
								db.PupilAbsences.RemoveRange(existingAbsences);
							}

							foreach (var item in rosterSnapshots)
							{
								var logEntry = new PupilAbsence
								{
									PupilId = item.Id,
									AbsenceDate = today,
									IsPresent = item.IsPresent,
									LastUpdated = DateTime.UtcNow
								};

								db.PupilAbsences.Add(logEntry);
							}

							await db.SaveChangesAsync();
						});
					},
					userMessage: "Could not save today's attendance records to the database.");

				if (!saved)
					return;

				await Dispatcher.UIThread.InvokeAsync(GoBack);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Database transactional write failure: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while submitting attendance.",
					details: ex.ToString(),
					title: "Attendance Save Failed");
			}
		}

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		#endregion

		#region Helper Methods

		private async void ShowUndoNotification()
		{
			IsUndoVisible = true;
			var captureInstance = _lastActionPupil;

			// Keeps the static bottom toast visible long enough for easy clicks
			await Task.Delay(3000);

			if (_lastActionPupil == captureInstance)
			{
				IsUndoVisible = false;
			}
		}

		private async void AdvanceToNextPupil()
		{
			if (CurrentPupil == null || PupilRoster.Count == 0) return;

			int currentIndex = PupilRoster.IndexOf(CurrentPupil);
			int nextIndex = currentIndex + 1;

			if (nextIndex < PupilRoster.Count)
			{
				CurrentPupil = PupilRoster[nextIndex];
			}
			else
			{
				var transitionCheckInstance = _lastActionPupil;
				CurrentPupil = null;
				_showSummaryPanelTransition = false;
				OnPropertyChanged(nameof(IsSummaryModalVisible));

				// Aligns with the 3000ms toast display time prior to showing summary
				await Task.Delay(3000);

				if (_lastActionPupil == transitionCheckInstance)
				{
					IsUndoVisible = false;
					_showSummaryPanelTransition = true;
					RefreshSummaryMetrics();
				}
			}
		}

		private void RefreshSummaryMetrics()
		{
			OnPropertyChanged(nameof(IsSummaryModalVisible));
			OnPropertyChanged(nameof(PresentPupils));
			OnPropertyChanged(nameof(AbsentPupils));
			OnPropertyChanged(nameof(PresentCount));
			OnPropertyChanged(nameof(AbsentCount));
			OnPropertyChanged(nameof(TotalPupilsCount));
			OnPropertyChanged(nameof(AreNavigationControlsEnabled));
			OnPropertyChanged(nameof(AreTabContentsEnabled));
		}

		#endregion
	}
}
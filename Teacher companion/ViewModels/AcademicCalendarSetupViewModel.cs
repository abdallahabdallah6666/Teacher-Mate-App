using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class AcademicCalendarSetupViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;

		[ObservableProperty]
		private DateTime _schoolStartDate;

		// Sync DatePicker bridge property when SchoolStartDate updates from DB
		partial void OnSchoolStartDateChanged(DateTime value)
		{
			OnPropertyChanged(nameof(SelectedStartDate));
		}

		public DateTimeOffset? SelectedStartDate
		{
			get => new DateTimeOffset(SchoolStartDate);
			set
			{
				if (value.HasValue)
				{
					SchoolStartDate = value.Value.DateTime;
				}
			}
		}

		[ObservableProperty]
		private DateTime _schoolEndDate;

		// Sync DatePicker bridge property when SchoolEndDate updates from DB
		partial void OnSchoolEndDateChanged(DateTime value)
		{
			OnPropertyChanged(nameof(SelectedEndDate));
		}

		public DateTimeOffset? SelectedEndDate
		{
			get => new DateTimeOffset(SchoolEndDate);
			set
			{
				if (value.HasValue)
				{
					SchoolEndDate = value.Value.DateTime;
				}
			}
		}

		public ObservableCollection<VacationPeriod> Vacations { get; } = new();

		public AcademicCalendarSetupViewModel(
			IWindowService? windowService = null,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService ?? App.WindowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
			_ = LoadDataAsync();
		}

		private async Task LoadDataAsync()
		{
			DateTime startDate = DateTime.Today;
			DateTime endDate = DateTime.Today.AddMonths(9);
			List<VacationPeriod> vacationList = new();

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					var result = await RunDbAsync(db =>
					{
						var settings = db.AcademicYearSettings.AsNoTracking().FirstOrDefault();
						DateTime start = settings?.SchoolStartDate ?? DateTime.Today;
						DateTime end = settings?.SchoolEndDate ?? DateTime.Today.AddMonths(9);

						var vacations = db.VacationPeriods.AsNoTracking().ToList();

						return (start, end, vacations);
					});

					startDate = result.start;
					endDate = result.end;
					vacationList = result.vacations;
				},
				userMessage: "Could not load academic calendar settings.");

			if (!loaded)
				return;

			SchoolStartDate = startDate;
			SchoolEndDate = endDate;

			Vacations.Clear();
			foreach (var vacation in vacationList)
			{
				Vacations.Add(vacation);
			}
		}

		[RelayCommand]
		private void AddVacation()
		{
			Vacations.Add(new VacationPeriod
			{
				Name = "New Break",
				StartDate = DateTime.Today,
				EndDate = DateTime.Today
			});
		}

		[RelayCommand]
		private void RemoveVacation(VacationPeriod v)
		{
			if (Vacations.Contains(v))
			{
				Vacations.Remove(v);
			}
		}

		[RelayCommand]
		private async Task GoBackToSettingsHubAsync()
		{
			bool saved = await SaveCalendarAsync();
			if (!saved)
				return;

			_windowService?.OpenWindow<DataManagementSettingsViewModel>();
			_windowService?.CloseCurrentWindow(this);
		}

		private async Task<bool> SaveCalendarAsync()
		{
			if (SchoolEndDate.Date < SchoolStartDate.Date)
			{
				_errorOverlayService.ShowNotice(
					"School end date cannot be earlier than the school start date.",
					title: "Invalid Calendar Range");
				return false;
			}

			try
			{
				// Snapshot UI items before entering background DB task
				var vacationSnapshots = Vacations.Select(v => new VacationPeriod
				{
					Name = v.Name,
					StartDate = v.StartDate,
					EndDate = v.EndDate
				}).ToList();

				DateTime start = SchoolStartDate;
				DateTime end = SchoolEndDate;

				return await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(db =>
						{
							// 1. Fetch or create AcademicYearSetting instance
							var settings = db.AcademicYearSettings.FirstOrDefault();
							if (settings == null)
							{
								settings = new AcademicYearSetting();
								db.AcademicYearSettings.Add(settings);
							}

							settings.SchoolStartDate = start;
							settings.SchoolEndDate = end;
							settings.IsActive = true;

							db.SaveChanges();

							// 2. Clear old linked vacation records
							var oldVacations = db.VacationPeriods
								.Where(v => v.AcademicYearSettingId == settings.Id)
								.ToList();

							db.VacationPeriods.RemoveRange(oldVacations);

							// 3. Insert fresh vacation records per attempt
							foreach (var snapshot in vacationSnapshots)
							{
								db.VacationPeriods.Add(new VacationPeriod
								{
									Name = snapshot.Name,
									StartDate = snapshot.StartDate,
									EndDate = snapshot.EndDate,
									AcademicYearSettingId = settings.Id
								});
							}

							db.SaveChanges();
						});
					},
					userMessage: "Could not save academic calendar settings.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Save calendar error: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while preparing calendar changes.",
					details: ex.Message,
					title: "Save Failed");
				return false;
			}
		}
	}
}
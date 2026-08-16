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

        public AcademicCalendarSetupViewModel(IWindowService? windowService = null)
        {
            _windowService = windowService ?? App.WindowService;
            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            var (startDate, endDate, vacationList) = await RunDbAsync(db =>
            {
                var settings = db.AcademicYearSettings.AsNoTracking().FirstOrDefault();
                DateTime start = settings?.SchoolStartDate ?? DateTime.Today;
                DateTime end = settings?.SchoolEndDate ?? DateTime.Today.AddMonths(9);

                var vacations = db.VacationPeriods.AsNoTracking().ToList();

                return (start, end, vacations);
            });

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
            await SaveCalendarAsync();

            _windowService?.OpenWindow<DataManagementSettingsViewModel>();
            _windowService?.CloseCurrentWindow(this);
        }

        private async Task SaveCalendarAsync()
        {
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

                    // 3. Insert fresh vacation records
                    foreach (var vacation in vacationSnapshots)
                    {
                        vacation.Id = 0;
                        vacation.AcademicYearSettingId = settings.Id;
                        db.VacationPeriods.Add(vacation);
                    }

                    db.SaveChanges();
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Save calendar error: {ex.Message}");
            }
        }
    }
}
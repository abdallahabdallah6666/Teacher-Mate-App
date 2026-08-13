using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class AcademicCalendarSetupViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly AppDbContext _context;

		// Inside AcademicCalendarSetupViewModel.cs

		// 1. Keep your existing _schoolStartDate (the actual data field)
		[ObservableProperty]
		private DateTime _schoolStartDate;

		// 2. Add this bridge property to bind to the UI
		public DateTimeOffset? SelectedStartDate
		{
			get => new DateTimeOffset(SchoolStartDate);
			set
			{
				if (value.HasValue)
				{
					SchoolStartDate = value.Value.DateTime;
					OnPropertyChanged(nameof(SchoolStartDate));
				}
			}
		}

		// 3. Repeat for SchoolEndDate
		[ObservableProperty]
		private DateTime _schoolEndDate;

		public DateTimeOffset? SelectedEndDate
		{
			get => new DateTimeOffset(SchoolEndDate);
			set
			{
				if (value.HasValue)
				{
					SchoolEndDate = value.Value.DateTime;
					OnPropertyChanged(nameof(SchoolEndDate));
				}
			}
		}

		public ObservableCollection<VacationPeriod> Vacations { get; } = new();

		public AcademicCalendarSetupViewModel(IWindowService windowService)
		{
			_windowService = windowService;
			_context = App.DbContext;
			LoadData();
		}

		private void LoadData()
		{
			var settings = _context.AcademicYearSettings.FirstOrDefault();
			if (settings != null)
			{
				SchoolStartDate = settings.SchoolStartDate;
				SchoolEndDate = settings.SchoolEndDate;
			}
			else
			{
				SchoolStartDate = DateTime.Today;
				SchoolEndDate = DateTime.Today.AddMonths(9);
			}

			var vacations = _context.VacationPeriods.ToList();
			Vacations.Clear();
			foreach (var v in vacations) Vacations.Add(v);
		}

		[RelayCommand]
		private void AddVacation()
		{
			Vacations.Add(new VacationPeriod { Name = "New Break", StartDate = DateTime.Today, EndDate = DateTime.Today });
		}

		[RelayCommand]
		private void RemoveVacation(VacationPeriod v)
		{
			if (Vacations.Contains(v)) Vacations.Remove(v);
		}

		// --- Back Navigation & Auto-Save Command ---
		[RelayCommand]
		private async Task GoBackToSettingsHubAsync()
		{
			// The only save call that exists now
			await SaveCalendarAsync();

			_windowService.OpenWindow<DataManagementSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		// Primary save method
		private async Task SaveCalendarAsync()
		{
			try
			{
				// 1. Ensure the parent setting is tracked
				var settings = await _context.AcademicYearSettings.FirstOrDefaultAsync()
							   ?? new AcademicYearSetting();

				settings.SchoolStartDate = SchoolStartDate;
				settings.SchoolEndDate = SchoolEndDate;
				settings.IsActive = true;

				if (settings.Id == 0) _context.AcademicYearSettings.Add(settings);
				else _context.AcademicYearSettings.Update(settings);

				// 2. IMPORTANT: Force EF to clear ONLY the vacation records linked to this setting
				// We use .AsNoTracking() for the old data to avoid state conflicts
				var oldVacations = await _context.VacationPeriods
												 .Where(v => v.AcademicYearSettingId == settings.Id)
												 .ToListAsync();

				_context.VacationPeriods.RemoveRange(oldVacations);
				await _context.SaveChangesAsync(); // Save the deletion first

				// 3. Now add the fresh ones
				foreach (var v in Vacations)
				{
					// Reset the ID to 0 so EF treats them as NEW inserts
					v.Id = 0;
					v.AcademicYearSettingId = settings.Id;
					_context.VacationPeriods.Add(v);
				}

				// 4. Final Commit
				await _context.SaveChangesAsync();
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Save error: {ex.Message}");
			}
		}
	}
}
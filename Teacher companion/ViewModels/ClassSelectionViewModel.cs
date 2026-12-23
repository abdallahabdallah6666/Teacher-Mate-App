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
	public partial class ClassSelectionViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;

		[ObservableProperty]
		private int _selectedTabIndex = 0;

		public ObservableCollection<Classroom> Classes3AP { get; } = new();
		public ObservableCollection<Classroom> Classes4AP { get; } = new();
		public ObservableCollection<Classroom> Classes5AP { get; } = new();

		public ClassSelectionViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		public async Task InitializeAsync()
		{
			// Read the saved tab index back out when reopening this screen
			SelectedTabIndex = AppState.SelectedGradeTabIndex;

			await LoadAllClassesFromDatabaseAsync();
		}

		private async Task LoadAllClassesFromDatabaseAsync()
		{
			try
			{
				List<Classroom> items3 = new();
				List<Classroom> items4 = new();
				List<Classroom> items5 = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						var (data3, data4, data5) = await RunDbAsync(db =>
						{
							// --- 1. POPULATE 3AP ---
							var d3 = db.Classrooms
								.AsNoTracking()
								.Where(c => c.Grade == 3)
								.OrderBy(c => c.Name)
								.Select(c => new
								{
									c.Id,
									c.Grade,
									c.Name,
									c.Pupils,
									Count = c.Pupils.Count
								})
								.ToList();

							// --- 2. POPULATE 4AP ---
							var d4 = db.Classrooms
								.AsNoTracking()
								.Where(c => c.Grade == 4)
								.OrderBy(c => c.Name)
								.Select(c => new
								{
									c.Id,
									c.Grade,
									c.Name,
									c.Pupils,
									Count = c.Pupils.Count
								})
								.ToList();

							// --- 3. POPULATE 5AP ---
							var d5 = db.Classrooms
								.AsNoTracking()
								.Where(c => c.Grade == 5)
								.OrderBy(c => c.Name)
								.Select(c => new
								{
									c.Id,
									c.Grade,
									c.Name,
									c.Pupils,
									Count = c.Pupils.Count
								})
								.ToList();

							return (d3, d4, d5);
						});

						items3 = data3.Select(x => new Classroom
						{
							Id = x.Id,
							Grade = x.Grade,
							Name = x.Name,
							Pupils = x.Pupils,
							IsPlaceholder = false,
							PupilCount = x.Count
						}).ToList();

						items4 = data4.Select(x => new Classroom
						{
							Id = x.Id,
							Grade = x.Grade,
							Name = x.Name,
							Pupils = x.Pupils,
							IsPlaceholder = false,
							PupilCount = x.Count
						}).ToList();

						items5 = data5.Select(x => new Classroom
						{
							Id = x.Id,
							Grade = x.Grade,
							Name = x.Name,
							Pupils = x.Pupils,
							IsPlaceholder = false,
							PupilCount = x.Count
						}).ToList();
					},
					userMessage: "Could not load classrooms from the database.");

				if (!loaded)
					return;

				// Update UI collections on UI thread
				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					Classes3AP.Clear();
					foreach (var item in items3) Classes3AP.Add(item);
					if (Classes3AP.Count < 6)
					{
						Classes3AP.Add(new Classroom { Name = "+", IsPlaceholder = true, Grade = 3, PupilCount = -1 });
					}

					Classes4AP.Clear();
					foreach (var item in items4) Classes4AP.Add(item);
					if (Classes4AP.Count < 6)
					{
						Classes4AP.Add(new Classroom { Name = "+", IsPlaceholder = true, Grade = 4, PupilCount = -1 });
					}

					Classes5AP.Clear();
					foreach (var item in items5) Classes5AP.Add(item);
					if (Classes5AP.Count < 6)
					{
						Classes5AP.Add(new Classroom { Name = "+", IsPlaceholder = true, Grade = 5, PupilCount = -1 });
					}
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[DB ERROR] Load failure: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading classrooms.",
					details: ex.Message,
					title: "Classroom Load Failed");
			}
		}

		[RelayCommand]
		private async Task AddClassAsync()
		{
			int grade = SelectedTabIndex switch
			{
				0 => 3,
				1 => 4,
				2 => 5,
				_ => 3
			};

			var list = grade switch
			{
				3 => Classes3AP,
				4 => Classes4AP,
				5 => Classes5AP,
				_ => Classes3AP
			};

			int realClassCount = list.Count(c => !c.IsPlaceholder);

			if (realClassCount >= 6)
			{
				_errorOverlayService.ShowNotice(
					$"You have reached the maximum of 6 classes for {grade}AP.",
					title: "Class Limit Reached");
				return;
			}

			char nextLetter = (char)('A' + realClassCount);

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(db =>
					{
						var newClass = new Classroom
						{
							Grade = grade,
							Name = nextLetter.ToString(),
							IsPlaceholder = false
						};

						db.Classrooms.Add(newClass);
						db.SaveChanges();
					});
				},
				userMessage: $"Could not add class {grade}AP - {nextLetter}.");

			if (!saved)
				return;

			await LoadAllClassesFromDatabaseAsync();
		}

		[RelayCommand]
		private void OpenClassData(Classroom? selectedClass)
		{
			if (selectedClass == null || selectedClass.IsPlaceholder) return;

			AppState.SelectedClassroomId = selectedClass.Id;
			AppState.SelectedGradeTabIndex = SelectedTabIndex;

			_windowService.OpenWindow<PupilClassDataViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<DataManagementSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}
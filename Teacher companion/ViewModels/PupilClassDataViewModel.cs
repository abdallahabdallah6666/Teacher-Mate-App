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
	public partial class PupilUiModel : ObservableObject
	{
		[ObservableProperty] private int _id;
		[ObservableProperty] private string _firstName = string.Empty;
		[ObservableProperty] private string _lastName = string.Empty;
		[ObservableProperty] private string _arabicFirstName = string.Empty;
		[ObservableProperty] private string _arabicLastName = string.Empty;
		[ObservableProperty] private string _gender = "Male";
		[ObservableProperty] private DateTimeOffset _birthDate = DateTimeOffset.Now;
	}

	public partial class PupilClassDataViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;

		[ObservableProperty] private ObservableCollection<PupilUiModel> _pupils = new();

		// Header capsule data binding
		[ObservableProperty] private string _currentClassNameDisplay = "Loading...";

		// Required Form Input Properties with automatic command re-evaluation
		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AddPupilToClassCommand))]
		private string _inputFirstName = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AddPupilToClassCommand))]
		private string _inputLastName = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AddPupilToClassCommand))]
		private int _inputGenderIndex = -1; // -1 = unselected, 0 = Male, 1 = Female

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(AddPupilToClassCommand))]
		private DateTimeOffset? _inputBirthDate = null; // Strictly Nullable DateTimeOffset?

		// Optional Form Input Properties (Arabic names)
		[ObservableProperty] private string _inputArabicFirstName = string.Empty;
		[ObservableProperty] private string _inputArabicLastName = string.Empty;

		// Edit Mode State Tracking
		[ObservableProperty] private bool _isEditingMode = false;
		private int _editingPupilId = 0;

		public PupilClassDataViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			Dispatcher.UIThread.Post(async () => await LoadPupilsFromDatabaseAsync());
		}

		private async Task LoadPupilsFromDatabaseAsync()
		{
			try
			{
				int targetClassId = AppState.SelectedClassroomId;
				string classDisplay = "Unknown Class";
				List<PupilUiModel> stagedPupils = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var currentClass = await db.Classrooms
								.AsNoTracking()
								.FirstOrDefaultAsync(c => c.Id == targetClassId);

							classDisplay = currentClass != null
								? $"{currentClass.Grade}AP - {currentClass.Name}"
								: "Unknown Class";

							List<PupilModel> pupilsFromDb = await db.Pupils
								.AsNoTracking()
								.Where(p => p.ClassId == targetClassId)
								.ToListAsync();

							stagedPupils = pupilsFromDb.Select(p => new PupilUiModel
							{
								Id = p.Id,
								FirstName = p.FirstName ?? string.Empty,
								LastName = p.LastName ?? string.Empty,
								ArabicFirstName = p.ArabicFirstName ?? string.Empty,
								ArabicLastName = p.ArabicLastName ?? string.Empty,
								Gender = p.Gender ?? "Male",
								BirthDate = new DateTimeOffset(p.BirthDate)
							}).ToList();
						});
					},
					userMessage: "Could not load pupils from the database.");

				if (!loaded)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					CurrentClassNameDisplay = classDisplay;
					Pupils.Clear();
					foreach (PupilUiModel pupil in stagedPupils)
					{
						Pupils.Add(pupil);
					}
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[DB ERROR] Failed to load pupils: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading pupils.",
					details: ex.ToString(),
					title: "Roster Load Error");
			}
		}

		// --- VALIDATION METHOD FOR CANEXECUTE ---
		private bool CanAddPupilToClass()
		{
			return !string.IsNullOrWhiteSpace(InputFirstName) &&
				   !string.IsNullOrWhiteSpace(InputLastName) &&
				   InputGenderIndex >= 0 &&
				   InputBirthDate.HasValue;
		}

		// Called when a row's Edit button is clicked
		[RelayCommand]
		private void PrepareEditPupil(PupilUiModel? pupil)
		{
			if (pupil == null) return;

			IsEditingMode = true;
			_editingPupilId = pupil.Id;

			// Populate top inputs with existing row data
			InputFirstName = pupil.FirstName;
			InputLastName = pupil.LastName;
			InputArabicFirstName = pupil.ArabicFirstName;
			InputArabicLastName = pupil.ArabicLastName;
			InputGenderIndex = pupil.Gender == "Female" ? 1 : 0;
			InputBirthDate = pupil.BirthDate;
		}

		[RelayCommand(CanExecute = nameof(CanAddPupilToClass))]
		private async Task AddPupilToClassAsync()
		{
			if (!InputBirthDate.HasValue) return;

			try
			{
				bool isEditing = IsEditingMode;
				int editingId = _editingPupilId;
				int targetClassId = AppState.SelectedClassroomId;
				string firstName = InputFirstName.Trim();
				string lastName = InputLastName.Trim();
				string arabicFirstName = InputArabicFirstName.Trim();
				string arabicLastName = InputArabicLastName.Trim();
				string gender = InputGenderIndex == 1 ? "Female" : "Male";
				DateTime birthDate = InputBirthDate.Value.DateTime;

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							if (isEditing)
							{
								var existingPupil = await db.Pupils
									.FirstOrDefaultAsync(p => p.Id == editingId);

								if (existingPupil != null)
								{
									existingPupil.FirstName = firstName;
									existingPupil.LastName = lastName;
									existingPupil.ArabicFirstName = arabicFirstName;
									existingPupil.ArabicLastName = arabicLastName;
									existingPupil.Gender = gender;
									existingPupil.BirthDate = birthDate;
									existingPupil.ClassId = targetClassId;

									try
									{
										db.Entry(existingPupil).Property("ClassroomId").CurrentValue = targetClassId;
									}
									catch
									{
										// Shadow property fallback
									}

									await db.SaveChangesAsync();
								}
							}
							else
							{
								var newPupil = new PupilModel
								{
									FirstName = firstName,
									LastName = lastName,
									ArabicFirstName = arabicFirstName,
									ArabicLastName = arabicLastName,
									Gender = gender,
									BirthDate = birthDate,
									ClassId = targetClassId
								};

								db.Pupils.Add(newPupil);

								try
								{
									db.Entry(newPupil).Property("ClassroomId").CurrentValue = targetClassId;
								}
								catch
								{
									// Shadow property fallback
								}

								await db.SaveChangesAsync();
							}
						});
					},
					userMessage: isEditing
						? "Could not update pupil details in the database."
						: "Could not add the new pupil to the database.");

				if (!saved)
					return;

				await LoadPupilsFromDatabaseAsync();

				await Dispatcher.UIThread.InvokeAsync(ResetForm);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[CRUD ERROR] Failed to save pupil: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while saving pupil data.",
					details: ex.ToString(),
					title: "Save Failed");
			}
		}

		[RelayCommand]
		private async Task DeletePupilAsync(PupilUiModel? pupil)
		{
			if (pupil == null) return;

			try
			{
				int pupilId = pupil.Id;
				bool wasDeleted = false;

				bool completed = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var pupilFromDb = await db.Pupils
								.FirstOrDefaultAsync(p => p.Id == pupilId);

							if (pupilFromDb != null)
							{
								db.Pupils.Remove(pupilFromDb);
								await db.SaveChangesAsync();
								wasDeleted = true;
							}
						});
					},
					userMessage: "Could not delete the pupil from the database.");

				if (!completed || !wasDeleted)
					return;

				await LoadPupilsFromDatabaseAsync();

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (IsEditingMode && _editingPupilId == pupilId)
					{
						ResetForm();
					}
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[CRUD ERROR] Failed to delete pupil: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while deleting the pupil.",
					details: ex.ToString(),
					title: "Delete Failed");
			}
		}

		private void ResetForm()
		{
			InputFirstName = string.Empty;
			InputLastName = string.Empty;
			InputArabicFirstName = string.Empty;
			InputArabicLastName = string.Empty;
			InputGenderIndex = -1;
			InputBirthDate = null;
			IsEditingMode = false;
			_editingPupilId = 0;
		}

		[RelayCommand]
		private async Task ImportPupilListAsync()
		{
			await Task.CompletedTask;
		}

		[RelayCommand]
		private void GoBackToClassSelection()
		{
			_windowService.OpenWindow<ClassSelectionViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}
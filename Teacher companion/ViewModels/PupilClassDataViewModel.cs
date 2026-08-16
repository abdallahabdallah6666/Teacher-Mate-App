using System;
using System.Collections.Generic;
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
    public partial class PupilUiModel : ObservableObject
    {
        [ObservableProperty] private int _id;
        [ObservableProperty] private string _firstName = string.Empty;
        [ObservableProperty] private string _lastName = string.Empty;
        [ObservableProperty] private string _gender = "Male";
        [ObservableProperty] private DateTimeOffset _birthDate = DateTimeOffset.Now;
    }

    public partial class PupilClassDataViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        [ObservableProperty] private ObservableCollection<PupilUiModel> _pupils = new();

        // Header capsule data binding
        [ObservableProperty] private string _currentClassNameDisplay = "Loading...";

        // Form Input Properties for XAML Bindings
        [ObservableProperty] private string _inputFirstName = string.Empty;
        [ObservableProperty] private string _inputLastName = string.Empty;
        [ObservableProperty] private int _inputGenderIndex = 0; // 0 = Male, 1 = Female
        [ObservableProperty] private DateTimeOffset _inputBirthDate = DateTimeOffset.Now;

        // Edit Mode State Tracking
        [ObservableProperty] private bool _isEditingMode = false;
        private int _editingPupilId = 0;

        public PupilClassDataViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            LoadPupilsFromDatabase();
        }

        private void LoadPupilsFromDatabase()
        {
            try
            {
                int targetClassId = AppState.SelectedClassroomId;
                using var context = new AppDbContext();

                // --- FETCH CLASS DETAILS FOR THE CAPSULE ---
                var currentClass = context.Classrooms.FirstOrDefault(c => c.Id == targetClassId);
                if (currentClass != null)
                {
                    CurrentClassNameDisplay = $"{currentClass.Grade}AP - {currentClass.Name}";
                }
                else
                {
                    CurrentClassNameDisplay = "Unknown Class";
                }
                // -------------------------------------------

                List<PupilModel> pupilsFromDb = context.Pupils
                    .AsNoTracking()
                    .Where(p => p.ClassId == targetClassId)
                    .ToList();

                Pupils.Clear();
                foreach (PupilModel p in pupilsFromDb)
                {
                    Pupils.Add(new PupilUiModel
                    {
                        Id = p.Id,
                        FirstName = p.FirstName ?? string.Empty,
                        LastName = p.LastName ?? string.Empty,
                        Gender = p.Gender ?? "Male",
                        BirthDate = new DateTimeOffset(p.BirthDate)
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB ERROR] Failed to load pupils: {ex.Message}");
            }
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
            InputGenderIndex = pupil.Gender == "Female" ? 1 : 0;
            InputBirthDate = pupil.BirthDate;
        }

        [RelayCommand]
        private async Task AddPupilToClassAsync()
        {
            if (string.IsNullOrWhiteSpace(InputFirstName) || string.IsNullOrWhiteSpace(InputLastName))
                return;

            try
            {
                using var context = new AppDbContext();

                if (IsEditingMode)
                {
                    // --- EDIT MODE BRANCH ---
                    var existingPupil = await context.Pupils.FirstOrDefaultAsync(p => p.Id == _editingPupilId);
                    if (existingPupil != null)
                    {
                        existingPupil.FirstName = InputFirstName.Trim();
                        existingPupil.LastName = InputLastName.Trim();
                        existingPupil.Gender = InputGenderIndex == 1 ? "Female" : "Male";
                        existingPupil.BirthDate = InputBirthDate.DateTime;
                        existingPupil.ClassId = AppState.SelectedClassroomId;

                        // Safely set shadow property if present
                        try
                        {
                            context.Entry(existingPupil).Property("ClassroomId").CurrentValue = AppState.SelectedClassroomId;
                        }
                        catch
                        {
                            // Shadow property might not be configured in EF model mapping; fallback cleanly
                        }

                        await context.SaveChangesAsync();
                    }
                }
                else
                {
                    // --- NEW RECORD BRANCH ---
                    var newPupil = new PupilModel
                    {
                        FirstName = InputFirstName.Trim(),
                        LastName = InputLastName.Trim(),
                        Gender = InputGenderIndex == 1 ? "Female" : "Male",
                        BirthDate = InputBirthDate.DateTime,
                        ClassId = AppState.SelectedClassroomId
                    };

                    context.Pupils.Add(newPupil);

                    try
                    {
                        context.Entry(newPupil).Property("ClassroomId").CurrentValue = AppState.SelectedClassroomId;
                    }
                    catch
                    {
                        // Fallback if shadow property doesn't exist
                    }

                    await context.SaveChangesAsync();
                }

                // Refresh the UI list
                LoadPupilsFromDatabase();

                // Reset form and state tracking completely
                ResetForm();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CRUD ERROR] Failed to save pupil: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task DeletePupilAsync(PupilUiModel? pupil)
        {
            if (pupil == null) return;

            try
            {
                using var context = new AppDbContext();

                var pupilFromDb = await context.Pupils.FirstOrDefaultAsync(p => p.Id == pupil.Id);
                if (pupilFromDb != null)
                {
                    context.Pupils.Remove(pupilFromDb);
                    await context.SaveChangesAsync();

                    // Refresh the local collection list view
                    LoadPupilsFromDatabase();

                    // Clear form if currently editing the deleted student
                    if (IsEditingMode && _editingPupilId == pupil.Id)
                    {
                        ResetForm();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[CRUD ERROR] Failed to delete pupil: {ex.Message}");
            }
        }

        private void ResetForm()
        {
            InputFirstName = string.Empty;
            InputLastName = string.Empty;
            InputGenderIndex = 0;
            InputBirthDate = DateTimeOffset.Now;
            IsEditingMode = false;
            _editingPupilId = 0;
        }

        [RelayCommand]
        private void GoBackToClassSelection()
        {
            _windowService.OpenWindow<ClassSelectionViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
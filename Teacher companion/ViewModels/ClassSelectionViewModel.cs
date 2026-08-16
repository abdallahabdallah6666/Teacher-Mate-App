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
    public partial class ClassSelectionViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        [ObservableProperty]
        private int _selectedTabIndex = 0;

        public ObservableCollection<Classroom> Classes3AP { get; } = new();
        public ObservableCollection<Classroom> Classes4AP { get; } = new();
        public ObservableCollection<Classroom> Classes5AP { get; } = new();

        public ClassSelectionViewModel(IWindowService windowService)
        {
            _windowService = windowService;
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

                // Update UI collections on UI thread
                Classes3AP.Clear();
                foreach (var x in data3)
                {
                    Classes3AP.Add(new Classroom
                    {
                        Id = x.Id,
                        Grade = x.Grade,
                        Name = x.Name,
                        Pupils = x.Pupils,
                        IsPlaceholder = false,
                        PupilCount = x.Count
                    });
                }
                if (Classes3AP.Count < 6)
                {
                    Classes3AP.Add(new Classroom { Name = "+", IsPlaceholder = true, Grade = 3, PupilCount = -1 });
                }

                Classes4AP.Clear();
                foreach (var x in data4)
                {
                    Classes4AP.Add(new Classroom
                    {
                        Id = x.Id,
                        Grade = x.Grade,
                        Name = x.Name,
                        Pupils = x.Pupils,
                        IsPlaceholder = false,
                        PupilCount = x.Count
                    });
                }
                if (Classes4AP.Count < 6)
                {
                    Classes4AP.Add(new Classroom { Name = "+", IsPlaceholder = true, Grade = 4, PupilCount = -1 });
                }

                Classes5AP.Clear();
                foreach (var x in data5)
                {
                    Classes5AP.Add(new Classroom
                    {
                        Id = x.Id,
                        Grade = x.Grade,
                        Name = x.Name,
                        Pupils = x.Pupils,
                        IsPlaceholder = false,
                        PupilCount = x.Count
                    });
                }
                if (Classes5AP.Count < 6)
                {
                    Classes5AP.Add(new Classroom { Name = "+", IsPlaceholder = true, Grade = 5, PupilCount = -1 });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[DB ERROR] Load failure: {ex.Message}");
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
                return;

            char nextLetter = (char)('A' + realClassCount);

            var newClass = new Classroom
            {
                Grade = grade,
                Name = nextLetter.ToString(),
                IsPlaceholder = false
            };

            await RunDbAsync(db =>
            {
                db.Classrooms.Add(newClass);
                db.SaveChanges();
            });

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
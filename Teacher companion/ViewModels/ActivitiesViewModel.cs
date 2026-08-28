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
using TeacherCompanion.Models;
using Teacher_companion.Services;

// Explicitly resolve ambiguity between TeacherCompanion.Models.Activity and System.Diagnostics.Activity
using Activity = TeacherCompanion.Models.Activity;

namespace Teacher_companion.ViewModels
{
    public partial class ActivitiesViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private bool _isFiltering;
        private bool _isInitialized;

        [ObservableProperty]
        private ObservableCollection<Activity> _filteredActivities = new();

        [ObservableProperty]
        private string _selectedTimingFilter = "All Timings";

        [ObservableProperty]
        private string _selectedCompetencyFilter = "All Competencies";

        [ObservableProperty]
        private string _selectedTaskTypeFilter = "All Types";

        public ObservableCollection<string> TimingFilters { get; } = new()
        {
            "All Timings", "Warm-up", "Mid-session", "Conclusion"
        };

        public ObservableCollection<string> CompetencyFilters { get; } = new()
        {
            "All Competencies", "Oral Production / Interaction", "Listening Comprehension", "Reading Comprehension", "Written Production"
        };

        public ObservableCollection<string> TaskTypeFilters { get; } = new()
        {
            "All Types", "Individual", "Collaborative"
        };

        [ObservableProperty]
        private Activity? _selectedActivity;

        [ObservableProperty]
        private bool _isModalOpen;

        // Modal Specific Collection Bindings
        [ObservableProperty]
        private ObservableCollection<string> _modalCompetenciesList = new();

        [ObservableProperty]
        private ObservableCollection<string> _modalMaterialsList = new();

        [ObservableProperty]
        private ObservableCollection<string> _modalStepsList = new();

        public ActivitiesViewModel(IWindowService? windowService)
        {
            _windowService = windowService ?? App.WindowService;

            // Load initial data after UI binding completes
            Dispatcher.UIThread.Post(async () =>
            {
                _isInitialized = true;
                await ApplyFiltersAsync();
            });
        }

        partial void OnSelectedTimingFilterChanged(string value) => OnFilterChanged();
        partial void OnSelectedCompetencyFilterChanged(string value) => OnFilterChanged();
        partial void OnSelectedTaskTypeFilterChanged(string value) => OnFilterChanged();

        partial void OnSelectedActivityChanged(Activity? value)
        {
            PopulateModalDetails(value);
        }

        private async void OnFilterChanged()
        {
            // Do not query DB until window initialization completes
            if (!_isInitialized) return;
            await ApplyFiltersAsync();
        }

        private async Task ApplyFiltersAsync()
        {
            if (_isFiltering) return;
            _isFiltering = true;

            try
            {
                // Snapshot UI and session state variables before entering background DB execution
                string selectedGradeStr = App.ClassData?.SelectedGrade ?? "3";
                int gradeLevel = ParseGrade(selectedGradeStr);
                string timingFilter = SelectedTimingFilter;
                string taskTypeFilter = SelectedTaskTypeFilter;
                string competencyFilter = SelectedCompetencyFilter;

                var result = await RunDbAsync(db =>
                {
                    var query = db.Activities
                        .AsNoTracking()
                        .Where(a => a.GradeLevel <= gradeLevel);

                    if (!string.IsNullOrEmpty(timingFilter) && timingFilter != "All Timings")
                    {
                        query = query.Where(a => a.Timing == timingFilter);
                    }

                    if (!string.IsNullOrEmpty(taskTypeFilter) && taskTypeFilter != "All Types")
                    {
                        query = query.Where(a => a.TaskType == taskTypeFilter);
                    }

                    if (!string.IsNullOrEmpty(competencyFilter) && competencyFilter != "All Competencies")
                    {
                        var targetCompetency = MapCompetencyFilterToEnum(competencyFilter);
                        if (targetCompetency.HasValue)
                        {
                            query = query.Where(a => (a.Competencies & targetCompetency.Value) == targetCompetency.Value);
                        }
                    }

                    // Pull full entities including the database SvgIcon string
                    return query.ToList();
                });

                // Update UI collection safely on the UI thread
                FilteredActivities.Clear();
                foreach (var activity in result)
                {
                    FilteredActivities.Add(activity);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ActivitiesViewModel Error] {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
            }
            finally
            {
                _isFiltering = false;
            }
        }

        private static ActivityCompetencies? MapCompetencyFilterToEnum(string filterText)
        {
            return filterText switch
            {
                "Oral Production / Interaction" => ActivityCompetencies.OralProductionInteraction,
                "Listening Comprehension" => ActivityCompetencies.ListeningComprehension,
                "Reading Comprehension" => ActivityCompetencies.ReadingComprehension,
                "Written Production" => ActivityCompetencies.WrittenProduction,
                _ => null
            };
        }

        private void PopulateModalDetails(Activity? activity)
        {
            ModalCompetenciesList.Clear();
            ModalMaterialsList.Clear();
            ModalStepsList.Clear();

            if (activity == null) return;

            // Extract Competency Flags into displayable strings using generic type Enum.GetValues<T>()
            foreach (ActivityCompetencies flag in Enum.GetValues<ActivityCompetencies>())
            {
                if (flag != ActivityCompetencies.None && activity.Competencies.HasFlag(flag))
                {
                    ModalCompetenciesList.Add(FormatCompetencyEnum(flag));
                }
            }

            // Populate Materials List (splits by comma or newline)
            if (!string.IsNullOrWhiteSpace(activity.MaterialsNeeded))
            {
                var materials = activity.MaterialsNeeded.Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var material in materials)
                {
                    var trimmed = material.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        ModalMaterialsList.Add(trimmed);
                    }
                }
            }

            // Parse steps safely from Description
            if (!string.IsNullOrWhiteSpace(activity.Description))
            {
                var sentences = activity.Description.Split(new[] { '.', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var sentence in sentences)
                {
                    var trimmed = sentence.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        ModalStepsList.Add(trimmed);
                    }
                }
            }
        }

        private static string FormatCompetencyEnum(ActivityCompetencies competency)
        {
            return competency switch
            {
                ActivityCompetencies.OralProductionInteraction => "Oral Production / Interaction",
                ActivityCompetencies.ListeningComprehension => "Listening Comprehension",
                ActivityCompetencies.ReadingComprehension => "Reading Comprehension",
                ActivityCompetencies.WrittenProduction => "Written Production",
                _ => competency.ToString()
            };
        }

        [RelayCommand]
        private async Task ResetFiltersAsync()
        {
            _isInitialized = false; // Pause triggers during reset

            SelectedTimingFilter = "All Timings";
            SelectedCompetencyFilter = "All Competencies";
            SelectedTaskTypeFilter = "All Types";

            _isInitialized = true;
            await ApplyFiltersAsync();
        }

        private int ParseGrade(string gradeStr)
        {
            if (string.IsNullOrWhiteSpace(gradeStr)) return 3;

            foreach (var c in gradeStr)
            {
                if (char.IsDigit(c))
                {
                    return int.Parse(c.ToString());
                }
            }

            return 3;
        }

        [RelayCommand]
        private void OpenActivityDetails(Activity? activity)
        {
            if (activity == null) return;
            SelectedActivity = activity;
            IsModalOpen = true;
        }

        [RelayCommand]
        private void CloseModal()
        {
            IsModalOpen = false;
            SelectedActivity = null;
        }

        [RelayCommand]
        private void GoBack()
        {
            _windowService?.OpenWindow<TeacherDeskViewModel>();
            _windowService?.CloseCurrentWindow(this);
        }
    }
}
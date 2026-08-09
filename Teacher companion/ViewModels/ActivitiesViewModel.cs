using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Teacher_companion.Data;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class ActivitiesViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext? _dbContext;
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
            "All Types", "Individual", "Collaborative / Group"
        };

        [ObservableProperty]
        private Activity? _selectedActivity;

        [ObservableProperty]
        private bool _isModalOpen;

        public ActivitiesViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            // Safe fallback if App.DbContext is null
            _dbContext = App.DbContext;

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

        private async void OnFilterChanged()
        {
            // Do not query DB until window initialization completes
            if (!_isInitialized) return;
            await ApplyFiltersAsync();
        }

        private async Task ApplyFiltersAsync()
        {
            if (_isFiltering || _dbContext == null) return;
            _isFiltering = true;

            try
            {
                // Safe null-check for ClassData
                string selectedGradeStr = App.ClassData?.SelectedGrade ?? "3";
                int gradeLevel = ParseGrade(selectedGradeStr);

                var query = _dbContext.Activities
                    .AsNoTracking()
                    .Include(a => a.ActivityCompetencies)
                    .ThenInclude(ac => ac.Competency)
                    .Where(a => a.GradeLevel <= gradeLevel);

                if (!string.IsNullOrEmpty(SelectedTimingFilter) && SelectedTimingFilter != "All Timings")
                {
                    query = query.Where(a => a.Timing == SelectedTimingFilter);
                }

                if (!string.IsNullOrEmpty(SelectedTaskTypeFilter) && SelectedTaskTypeFilter != "All Types")
                {
                    query = query.Where(a => a.TaskType == SelectedTaskTypeFilter);
                }

                if (!string.IsNullOrEmpty(SelectedCompetencyFilter) && SelectedCompetencyFilter != "All Competencies")
                {
                    query = query.Where(a => a.ActivityCompetencies.Any(ac => ac.Competency.Name == SelectedCompetencyFilter));
                }

                var result = await query.ToListAsync();

                // Update UI thread safely
                FilteredActivities.Clear();
                foreach (var activity in result)
                {
                    FilteredActivities.Add(activity);
                }
            }
            catch (Exception ex)
            {
                // Prevent app crash and log exception to Visual Studio Output window
                Debug.WriteLine($"[ActivitiesViewModel Error] {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
            }
            finally
            {
                _isFiltering = false;
            }
        }

        [RelayCommand]
        private async Task ResetFiltersAsync()
        {
            _isInitialized = false; // Pause trigger during reset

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

        /// <summary>
        /// Opens the overlay modal and binds the clicked activity data.
        /// </summary>
        [RelayCommand]
        private void OpenActivityDetails(Activity activity)
        {
            if (activity == null) return;
            SelectedActivity = activity;
            IsModalOpen = true;
        }

        /// <summary>
        /// Closes the overlay modal.
        /// </summary>
        [RelayCommand]
        private void CloseModal()
        {
            IsModalOpen = false;
            SelectedActivity = null;
        }

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
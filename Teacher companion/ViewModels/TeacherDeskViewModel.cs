using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class TeacherDeskViewModel : ObservableObject
    {
        private readonly IWindowService _windowService;
        public static string LastOpenedView { get; set; } = string.Empty;
        private readonly DispatcherTimer _timer;

        [ObservableProperty] private string _currentDate = string.Empty;
        [ObservableProperty] private string _currentTime = string.Empty;
        [ObservableProperty] private string? _activeFeature;

        // Added to bind with the view's TabControl SelectedIndex
        [ObservableProperty] private int _selectedTabIndex;

        public TeacherDeskViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            UpdateDateTime();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (s, e) => UpdateDateTime();
            _timer.Start();

            // Initialize the popup view model using the global timerService from App
            PopupViewModel = new ClassroomToolsPopupViewModel();

            // Handle routing back to the right tab
            switch (LastOpenedView)
            {
                case "SeatsPlan":
                case "Lessons":
                case "Worksheets":
                case "ExamCreator":
                case "Activities":
                case "SchoolTextBooks":
                    SelectedTabIndex = 1; // Directs to the Pupils tab index
                    break;
                default:
                    SelectedTabIndex = 0; // Directs to the Home tab index
                    break;
            }

            // Clear the state memory so it's fresh for next cycles
            LastOpenedView = string.Empty;
        }

        private void UpdateDateTime()
        {
            CurrentDate = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
            CurrentTime = DateTime.Now.ToString("hh:mm:ss tt");
        }

        [RelayCommand]
        private void GoBackToLaunch()
        {
            Debug.WriteLine(App.DbContext.Database.GetDbConnection().ConnectionString);
            _windowService.OpenWindow<LaunchViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenPlanner()
        {
            _windowService.OpenWindow<PlannerViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private async Task OpenWizard(string featureName)
        {
            ActiveFeature = featureName;

            // Pass "GradesOnly" for features that only need Grade level (Lessons, TeachingCards, Worksheets)
            object? options = (featureName == "Lessons" || featureName == "TeachingCards" || featureName == "Worksheets" || featureName == "Activities" || featureName == "DidacticGuide" || featureName == "SchoolTextBooks") ? "GradesOnly" : null;

            var result = await App.WizardService.ShowWizardAsync(options);

            if (result != null)
            {
                // Wizard finished successfully
                OnWizardComplete(result);
            }
        }

        private void OnWizardComplete(string result)
        {
            LastOpenedView = ActiveFeature ?? string.Empty;

            if (ActiveFeature == "Lessons")
            {
                _windowService.OpenWindow<LessonsViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "RollCall")
            {
                _windowService.OpenWindow<RollCallViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "MarksEntry")
            {
                _windowService.OpenWindow<MarksEntryViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "Assessment")
            {
                _windowService.OpenWindow<AssessmentViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "SeatsPlan")
            {
                LastOpenedView = "SeatsPlan";
                _windowService.OpenWindow<SeatsPlanViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "TeachingCards")
            {
                LastOpenedView = "TeachingCards";
                _windowService.OpenWindow<TeachingCardsViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "Worksheets")
            {
                LastOpenedView = "Worksheets";
                _windowService.OpenWindow<WorksheetStudioViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "ExamCreator")
            {
                LastOpenedView = "ExamCreator";
                _windowService.OpenWindow<ExamCreatorViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "Activities")
            {
                LastOpenedView = "Activities";
                _windowService.OpenWindow<ActivitiesViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "DidacticGuide")
            {
                LastOpenedView = "DidacticGuide";
                _windowService.OpenWindow<DidacticGuideViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
            else if (ActiveFeature == "SchoolTextBooks")
            {
                LastOpenedView = "SchoolTextBooks";
                _windowService.OpenWindow<SchoolTextBooksViewModel>();
                _windowService.CloseCurrentWindow(this);
            }
        }

        [ObservableProperty]
        private bool _isPopupOpen;

        public ClassroomToolsPopupViewModel PopupViewModel { get; }

        [RelayCommand]
        private void TogglePopup()
        {
            IsPopupOpen = !IsPopupOpen;
        }

        [RelayCommand]
        private void ClosePopup()
        {
            IsPopupOpen = false;
        }
    }
}
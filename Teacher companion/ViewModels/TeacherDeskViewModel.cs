using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Threading;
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

			// Handle routing back to the right tab
			switch (LastOpenedView)
			{
				case "Progress":
				case "Balance":
				case "SeatsPlan":
					SelectedTabIndex = 2; // Directs to the Statistics tab index
					break;
				case "Lessons":
				case "Worksheets":
				case "ExamCreator":
				case "Activities":
					SelectedTabIndex = 1; // Directs to the Pupils tab index
					break;
				default:
					SelectedTabIndex = 0; // Directs to the Home tab index
					break;
			}

			// Clear the state memory so it's fresh for next cycles
			LastOpenedView = string.Empty;
		}

		[RelayCommand]
		private void GoBackToLaunch()
		{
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
		private void OpenLearningProgress()
		{
			// Populate tracking state before opening
			LastOpenedView = "Progress";

			_windowService.OpenWindow<LearningProgressViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void OpenBalanceSheet()
		{
			// Populate tracking state before opening
			LastOpenedView = "Balance";

			_windowService.OpenWindow<BalanceSheetViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private async Task OpenWizard(string featureName)
		{
			ActiveFeature = featureName;

			// Pass "GradesOnly" for features that only need Grade level (Lessons, TeachingCards, Worksheets)
			object? options = (featureName == "Lessons" || featureName == "TeachingCards" || featureName == "Worksheets" || featureName == "Activities") ? "GradesOnly" : null;

			var result = await App.WizardService.ShowWizardAsync(options);

			if (result != null)
			{
				// Wizard finished successfully
				OnWizardComplete(result);
			}
		}

		private void OnWizardComplete(string result)
		{
			// 1. Set the static memory tracker so the next view knows it came from here
			LastOpenedView = ActiveFeature ?? string.Empty;

			// 2. Use the wizard's result and ActiveFeature to decide where to go
			if (ActiveFeature == "Lessons")
			{
				_windowService.OpenWindow<LessonsViewModel>();
				_windowService.CloseCurrentWindow(this);
			}
			else if (ActiveFeature == "RollCall")
			{
				// Note: The wizard itself should have already populated App.ClassData.SelectedClassroomId
				// right before it closed. If it succeeded, we open the window as normal.
				if (App.ClassData.SelectedClassroomId > 0)
				{
					_windowService.OpenWindow<RollCallViewModel>();
					_windowService.CloseCurrentWindow(this);
				}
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
        }

		private void UpdateDateTime()
		{
			CurrentDate = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
			CurrentTime = DateTime.Now.ToString("hh:mm:ss tt");
		}
	}
}
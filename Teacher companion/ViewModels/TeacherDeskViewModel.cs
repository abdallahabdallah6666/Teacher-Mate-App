using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels;

public partial class TeacherDeskViewModel : ViewModelBase
{
	private readonly IWindowService _windowService;
	private readonly IErrorOverlayService _errorOverlayService;

	public static string LastOpenedView { get; set; } = string.Empty;
	public NotesPopupViewModel NotesViewModel { get; set; }
	public ClassroomToolsPopupViewModel PopupViewModel { get; }

	private readonly DispatcherTimer _timer;

	[ObservableProperty] private string _currentDate = string.Empty;
	[ObservableProperty] private string _currentTime = string.Empty;
	[ObservableProperty] private string? _activeFeature;
	[ObservableProperty] private bool _isPopupOpen;
	[ObservableProperty] private bool _isNotesOpen;
	[ObservableProperty] private int _selectedTabIndex;

	public TeacherDeskViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

		UpdateDateTime();
		_timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
		_timer.Tick += (s, e) => UpdateDateTime();
		_timer.Start();

		// Initialize popup view models with shared error overlay service
		PopupViewModel = new ClassroomToolsPopupViewModel(_errorOverlayService);
		NotesViewModel = new NotesPopupViewModel(_errorOverlayService);

		// Handle routing back to the right tab
		SelectedTabIndex = LastOpenedView switch
		{
			"TeachingCards" or "Gallery" or "Worksheets" or "ExamCreator" or "Activities" or "Planner" => 1,
			_ => 0
		};

		// Clear the state memory so it's fresh for next cycles
		LastOpenedView = string.Empty;
	}

	private void UpdateDateTime()
	{
		// CultureInfo.InvariantCulture forces English formatting for date and time names
		CurrentDate = DateTime.Now.ToString("dddd, MMMM dd, yyyy", CultureInfo.InvariantCulture);
		CurrentTime = DateTime.Now.ToString("hh:mm:ss tt", CultureInfo.InvariantCulture);
	}

	[RelayCommand]
	private void GoBackToLaunch()
		=> Navigate(() =>
		{
			if (App.DbContext != null)
			{
				try
				{
					Debug.WriteLine(App.DbContext.Database.GetDbConnection().ConnectionString);
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[TeacherDeskViewModel] Connection string inspection failed: {ex.Message}");
				}
			}

			_windowService.OpenWindow<LaunchViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not return to the launch screen.");

	[RelayCommand]
	private void OpenPlanner()
		=> Navigate(() =>
		{
			LastOpenedView = "Planner";
			_windowService.OpenWindow<PlannerViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open the planner.");

	[RelayCommand]
	private void OpenGallery()
		=> Navigate(() =>
		{
			LastOpenedView = "Gallery";
			_windowService.OpenWindow<GalleryViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open the gallery.");

	[RelayCommand]
	private async Task OpenWizard(string featureName)
	{
		ActiveFeature = featureName;

		// Pass "GradesOnly" for features that only need Grade level (Lessons, TeachingCards, Worksheets, etc.)
		object? options = (featureName == "Lessons" || featureName == "TeachingCards" || featureName == "Worksheets" || featureName == "Activities" || featureName == "DidacticGuide" || featureName == "SchoolTextBooks")
			? "GradesOnly"
			: null;

		if (App.WizardService == null)
		{
			Debug.WriteLine("[TeacherDeskViewModel] App.WizardService is null.");
			_errorOverlayService.ShowNotice(
				"The setup wizard service is not available right now.",
				title: "Wizard Notice");
			return;
		}

		try
		{
			var result = await App.WizardService.ShowWizardAsync(options);

			if (result != null)
			{
				// Wizard finished successfully
				OnWizardComplete(result);
			}
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[TeacherDeskViewModel] OpenWizard failed for '{featureName}': {ex.Message}");
			_errorOverlayService.ShowNotice(
				"Could not complete the setup wizard for the selected feature.",
				details: ex.ToString(),
				title: "Wizard Error");
		}
	}

	private void OnWizardComplete(string result)
	{
		if (string.IsNullOrEmpty(ActiveFeature)) return;

		LastOpenedView = ActiveFeature;

		Navigate(() =>
		{
			switch (ActiveFeature)
			{
				case "Lessons":
					_windowService.OpenWindow<LessonsViewModel>();
					break;
				case "RollCall":
					_windowService.OpenWindow<RollCallViewModel>();
					break;
				case "MarksEntry":
					_windowService.OpenWindow<MarksEntryViewModel>();
					break;
				case "SeatsPlan":
					_windowService.OpenWindow<SeatsPlanViewModel>();
					break;
				case "TeachingCards":
					_windowService.OpenWindow<TeachingCardsViewModel>();
					break;
				case "Worksheets":
					_windowService.OpenWindow<WorksheetStudioViewModel>();
					break;
				case "ExamCreator":
					_windowService.OpenWindow<ExamCreatorViewModel>();
					break;
				case "Activities":
					_windowService.OpenWindow<ActivitiesViewModel>();
					break;
				case "SchoolTextBooks":
					_windowService.OpenWindow<SchoolTextBooksViewModel>();
					break;
				default:
					return;
			}

			_windowService.CloseCurrentWindow(this);
		}, "Could not open the requested feature.");
	}

	[RelayCommand]
	private void LockApp()
		=> Navigate(() =>
		{
			App.IsAppUnlocked = false; // Force lock on return
			_windowService.OpenWindow<LaunchViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not lock the application.");

	[RelayCommand]
	private void TogglePopup()
	{
		IsPopupOpen = !IsPopupOpen;
	}

	[RelayCommand]
	private void ToggleNotes()
	{
		IsNotesOpen = !IsNotesOpen;
	}

	[RelayCommand]
	private void ClosePopup()
	{
		IsPopupOpen = false;
	}

	[RelayCommand]
	private void CloseNotes()
	{
		IsNotesOpen = false;
	}

	private void Navigate(Action action, string message)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[TeacherDeskViewModel] Navigation failed: {ex.Message}");
			_errorOverlayService.ShowNotice(message, details: ex.ToString(), title: "Navigation Error");
		}
	}
}
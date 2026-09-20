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

    public TeacherDeskViewModel(IWindowService windowService)
    {
        _windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));

        UpdateDateTime();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (s, e) => UpdateDateTime();
        _timer.Start();

        // Initialize popup view models
        PopupViewModel = new ClassroomToolsPopupViewModel();
        NotesViewModel = new NotesPopupViewModel();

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
    {
        if (App.DbContext != null)
        {
            Debug.WriteLine(App.DbContext.Database.GetDbConnection().ConnectionString);
        }

        _windowService.OpenWindow<LaunchViewModel>();
        _windowService.CloseCurrentWindow(this);
    }

    [RelayCommand]
    private void OpenPlanner()
    {
        LastOpenedView = "Planner";
        _windowService.OpenWindow<PlannerViewModel>();
        _windowService.CloseCurrentWindow(this);
    }

	[RelayCommand]
	private void OpenGallery()
	{
		LastOpenedView = "Gallery";
		_windowService.OpenWindow<GalleryViewModel>();
		_windowService.CloseCurrentWindow(this);
	}

	[RelayCommand]
    private async Task OpenWizard(string featureName)
    {
        ActiveFeature = featureName;

        // Pass "GradesOnly" for features that only need Grade level (Lessons, TeachingCards, Worksheets)
        object? options = (featureName == "Lessons" || featureName == "TeachingCards" || featureName == "Worksheets" || featureName == "Activities" || featureName == "DidacticGuide" || featureName == "SchoolTextBooks") ? "GradesOnly" : null;

        if (App.WizardService == null) return;
        var result = await App.WizardService.ShowWizardAsync(options);

        if (result != null)
        {
            // Wizard finished successfully
            OnWizardComplete(result);
        }
    }

    private void OnWizardComplete(string result)
    {
        if (string.IsNullOrEmpty(ActiveFeature)) return;

        LastOpenedView = ActiveFeature;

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
            case "Assessment":
                _windowService.OpenWindow<AssessmentViewModel>();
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
            case "DidacticGuide":
                _windowService.OpenWindow<DidacticGuideViewModel>();
                break;
            case "SchoolTextBooks":
                _windowService.OpenWindow<SchoolTextBooksViewModel>();
                break;
		}

        _windowService.CloseCurrentWindow(this);
    }

    [RelayCommand]
    private void LockApp()
    {
        App.IsAppUnlocked = false; // Force lock on return
        _windowService.OpenWindow<LaunchViewModel>();
        _windowService.CloseCurrentWindow(this);
    }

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
}
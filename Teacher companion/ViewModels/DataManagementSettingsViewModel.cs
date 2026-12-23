using System;
using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class DataManagementSettingsViewModel : ViewModelBase
	{
		private readonly IWindowService? _windowService;
		private readonly IErrorOverlayService _errorOverlayService;

		public DataManagementSettingsViewModel(
			IWindowService? windowService = null,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService ?? App.WindowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		// --- Back Navigation Command ---
		[RelayCommand]
		private void GoBackToSettingsHub()
		{
			NavigateTo<SettingsHubViewModel>("Could not open Settings Hub.");
		}

		// --- Forward Navigation Command ---
		[RelayCommand]
		private void OpenClassSelection()
		{
			NavigateTo<ClassSelectionViewModel>("Could not open Class Selection.");
		}

		[RelayCommand]
		private void OpenSyllabusManagement()
		{
			NavigateTo<SyllabusSettingsViewModel>("Could not open Syllabus Management.");
		}

		[RelayCommand]
		private void OpenResourceManagement()
		{
			NavigateTo<ResourceSettingsViewModel>("Could not open Resource Management.");
		}

		[RelayCommand]
		private void OpenAcademicInfoManagement()
		{
			NavigateTo<AcademicCalendarSetupViewModel>("Could not open Academic Calendar Setup.");
		}

		private void NavigateTo<TViewModel>(string failureMessage) where TViewModel : ViewModelBase
		{
			try
			{
				if (_windowService is null)
				{
					_errorOverlayService.ShowNotice(
						failureMessage,
						details: "Window service is not available.",
						title: "Navigation Notice");
					return;
				}

				_windowService.OpenWindow<TViewModel>();
				_windowService.CloseCurrentWindow(this);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[DataManagementSettingsViewModel] Navigation error: {ex.Message}");
				_errorOverlayService.ShowNotice(
					failureMessage,
					details: ex.Message,
					title: "Navigation Error");
			}
		}
	}
}
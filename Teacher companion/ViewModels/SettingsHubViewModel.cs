using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;
using System;

namespace Teacher_companion.ViewModels
{
	public partial class SettingsHubViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;

		public SettingsHubViewModel(IWindowService windowService)
		{
			_windowService = windowService;
		}

		// --- Back Navigation Command ---
		[RelayCommand]
		private void GoBackToLaunch()
		{
			_windowService.OpenWindow<LaunchViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		// --- Navigation Commands for Each Menu Item ---
		[RelayCommand]
		private void OpenGeneralSettings()
		{
			_windowService.OpenWindow<GeneralSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void OpenSessionSettings()
		{
			_windowService.OpenWindow<SessionSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void OpenSecuritySettings()
		{
			_windowService.OpenWindow<SecuritySettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void OpenStorageSettings()
		{
			_windowService.OpenWindow<StorageSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void OpenDatabaseSettings()
		{
			_windowService.OpenWindow<DatabaseSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		[RelayCommand]
		private void OpenAcademicCalendarSetup()
		{
			_windowService.OpenWindow<AcademicCalendarSetupViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}
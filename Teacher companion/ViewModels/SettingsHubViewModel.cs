using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;
using System;
using System.Diagnostics;

namespace Teacher_companion.ViewModels;

public partial class SettingsHubViewModel : ViewModelBase
{
	private readonly IWindowService _windowService;
	private readonly IErrorOverlayService _errorOverlayService;

	public SettingsHubViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
	}

	// --- Back Navigation Command ---
	[RelayCommand]
	private void GoBackToLaunch()
		=> Navigate(() =>
		{
			_windowService.OpenWindow<LaunchViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not return to the launch screen.");

	// --- Navigation Commands for Each Menu Item ---
	[RelayCommand]
	private void OpenGeneralSettings()
		=> Navigate(() =>
		{
			_windowService.OpenWindow<GeneralSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open General settings.");

	[RelayCommand]
	private void OpenSessionSettings()
		=> Navigate(() =>
		{
			_windowService.OpenWindow<AccountSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open Account settings.");

	[RelayCommand]
	private void OpenSecuritySettings()
		=> Navigate(() =>
		{
			_windowService.OpenWindow<SecuritySettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open Security settings.");

	[RelayCommand]
	private void OpenStorageSettings()
		=> Navigate(() =>
		{
			_windowService.OpenWindow<StorageSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open Storage settings.");

	[RelayCommand]
	private void OpenDataManagementSettings()
		=> Navigate(() =>
		{
			_windowService.OpenWindow<DataManagementSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}, "Could not open Data management settings.");

	private void Navigate(Action action, string message)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Settings navigation failed: {ex.Message}");
			_errorOverlayService.ShowNotice(message, ex.ToString(), "Navigation Notice");
		}
	}
}
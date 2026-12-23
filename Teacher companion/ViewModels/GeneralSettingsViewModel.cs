using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class GeneralSettingsViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
		private readonly ISettingsService _settingsService = App.SettingsService;
		private readonly ISettingsApplierService _settingsApplierService = App.SettingsApplierService;

		private GeneralSettingsModel _currentSettings = new();
		private bool _isInitialLoading = true;
		private bool _isSaving;

		// Dropdown data sources for ComboBox ItemsSource bindings
		public IReadOnlyList<AppLanguage> AvailableLanguages { get; } = Enum.GetValues<AppLanguage>();
		public IReadOnlyList<AppTheme> AvailableThemes { get; } = Enum.GetValues<AppTheme>();
		public IReadOnlyList<ColorStyle> AvailableColorStyles { get; } = Enum.GetValues<ColorStyle>();
		public IReadOnlyList<AppResolution> AvailableResolutions { get; } = Enum.GetValues<AppResolution>();

		[ObservableProperty]
		private AppLanguage _selectedLanguage = AppLanguage.English;

		[ObservableProperty]
		private AppTheme _selectedTheme = AppTheme.System;

		[ObservableProperty]
		private ColorStyle _selectedColorStyle = ColorStyle.Blue;

		[ObservableProperty]
		private int _masterAudioVolume = 80;

		[ObservableProperty]
		private bool _isMuted;

		[ObservableProperty]
		private AppResolution _selectedResolution = AppResolution.Res_1920x1080;

		// Parameterless constructor delegates to the primary constructor
		public GeneralSettingsViewModel()
			: this(App.WindowService, ErrorOverlayService.Instance)
		{
		}

		// Primary constructor with optional IErrorOverlayService injection
		public GeneralSettingsViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			// Load saved settings on initialization
			Dispatcher.UIThread.Post(async () =>
			{
				await LoadSettingsAsync();
			});
		}

		private async Task LoadSettingsAsync()
		{
			_isInitialLoading = true;

			try
			{
				if (_settingsService != null)
				{
					GeneralSettingsModel loadedSettings = new();

					bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
						operation: async () =>
						{
							loadedSettings = await _settingsService.GetSettingsAsync();
						},
						userMessage: "Could not load general settings.");

					if (!loaded)
						return;

					_currentSettings = loadedSettings;

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						// Set reactive UI fields without triggering double-saves
						SelectedLanguage = _currentSettings.Language;
						SelectedTheme = _currentSettings.Theme;
						SelectedColorStyle = _currentSettings.ColorStyle;
						MasterAudioVolume = _currentSettings.MasterAudioVolume;
						SelectedResolution = _currentSettings.Resolution;

						// Set initial mute state if volume is zero
						if (_currentSettings.MasterAudioVolume == 0)
						{
							IsMuted = true;
							OnPropertyChanged(nameof(IsMuted));
						}
					});
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[GeneralSettingsViewModel] Load error: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading general settings.",
					details: ex.Message,
					title: "Settings Load Failed");
			}
			finally
			{
				_isInitialLoading = false;
			}
		}

		// --- Reactive Property Changed Callbacks ---

		partial void OnSelectedLanguageChanged(AppLanguage value)
		{
			if (_isInitialLoading) return;
			_currentSettings.Language = value;
			_ = SaveSettingsAsync();
		}

		partial void OnSelectedThemeChanged(AppTheme value)
		{
			if (_isInitialLoading) return;
			_currentSettings.Theme = value;
			_settingsApplierService?.ApplyTheme(value);
			_ = SaveSettingsAsync();
		}

		partial void OnSelectedColorStyleChanged(ColorStyle value)
		{
			if (_isInitialLoading) return;
			_currentSettings.ColorStyle = value;
			_settingsApplierService?.ApplyColorStyle(value);
			_ = SaveSettingsAsync();
		}

		partial void OnMasterAudioVolumeChanged(int value)
		{
			if (_isInitialLoading) return;

			int effectiveVolume = IsMuted ? 0 : value;
			_currentSettings.MasterAudioVolume = effectiveVolume;
			_settingsApplierService?.ApplyAudioVolume(effectiveVolume);

			if (!IsMuted)
			{
				_ = SaveSettingsAsync();
			}
		}

		partial void OnIsMutedChanged(bool value)
		{
			if (_isInitialLoading) return;

			int effectiveVolume = value ? 0 : MasterAudioVolume;
			_currentSettings.MasterAudioVolume = effectiveVolume;
			_settingsApplierService?.ApplyAudioVolume(effectiveVolume);
			_ = SaveSettingsAsync();
		}

		partial void OnSelectedResolutionChanged(AppResolution value)
		{
			if (_isInitialLoading) return;
			_currentSettings.Resolution = value;
			_ = SaveSettingsAsync();
		}

		private async Task SaveSettingsAsync()
		{
			if (_settingsService == null || _isSaving) return;

			_isSaving = true;
			try
			{
				await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await _settingsService.SaveSettingsAsync(_currentSettings);
					},
					userMessage: "Could not save general settings.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[GeneralSettingsViewModel] Save error: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while saving general settings.",
					details: ex.Message,
					title: "Settings Save Failed");
			}
			finally
			{
				_isSaving = false;
			}
		}

		// --- Navigation ---

		[RelayCommand]
		private void GoBackToSettingsHub()
		{
			_windowService?.OpenWindow<SettingsHubViewModel>();
			_windowService?.CloseCurrentWindow(this);
		}
	}
}
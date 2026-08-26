using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class GeneralSettingsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly ISettingsService _settingsService = App.SettingsService;
        private readonly ISettingsApplierService _settingsApplierService = App.SettingsApplierService;

        private GeneralSettingsModel _currentSettings = new();
        private bool _isInitialLoading = true;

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

        // Parameterless constructor delegates to the single-parameter window service constructor
        public GeneralSettingsViewModel()
            : this(App.WindowService)
        {
        }

        // Primary constructor with only IWindowService parameter
        public GeneralSettingsViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            // Load saved settings on initialization
            _ = LoadSettingsAsync();
        }

        private async Task LoadSettingsAsync()
        {
            _isInitialLoading = true;

            if (_settingsService != null)
            {
                _currentSettings = await _settingsService.GetSettingsAsync();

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
            }

            _isInitialLoading = false;
        }

        // --- Reactive Property Changed Callbacks ---

        partial void OnSelectedLanguageChanged(AppLanguage value)
        {
            if (_isInitialLoading) return;
            _currentSettings.Language = value;
            _settingsApplierService?.ApplyLanguage(value);
            SaveSettings();
        }

        partial void OnSelectedThemeChanged(AppTheme value)
        {
            if (_isInitialLoading) return;
            _currentSettings.Theme = value;
            _settingsApplierService?.ApplyTheme(value);
            SaveSettings();
        }

        partial void OnSelectedColorStyleChanged(ColorStyle value)
        {
            if (_isInitialLoading) return;
            _currentSettings.ColorStyle = value;
            _settingsApplierService?.ApplyColorStyle(value);
            SaveSettings();
        }

        partial void OnMasterAudioVolumeChanged(int value)
        {
            if (_isInitialLoading) return;

            int effectiveVolume = IsMuted ? 0 : value;
            _currentSettings.MasterAudioVolume = effectiveVolume;
            _settingsApplierService?.ApplyAudioVolume(effectiveVolume);

            if (!IsMuted)
            {
                SaveSettings();
            }
        }

        partial void OnIsMutedChanged(bool value)
        {
            if (_isInitialLoading) return;

            int effectiveVolume = value ? 0 : MasterAudioVolume;
            _currentSettings.MasterAudioVolume = effectiveVolume;
            _settingsApplierService?.ApplyAudioVolume(effectiveVolume);
            SaveSettings();
        }

        partial void OnSelectedResolutionChanged(AppResolution value)
        {
            if (_isInitialLoading) return;
            _currentSettings.Resolution = value;
            _settingsApplierService?.ApplyResolution(value);
            SaveSettings();
        }

        private void SaveSettings()
        {
            if (_settingsService == null) return;
            _ = Task.Run(async () => await _settingsService.SaveSettingsAsync(_currentSettings));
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
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class DataManagementSettingsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        public DataManagementSettingsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
        }

        // --- Back Navigation Command ---
        [RelayCommand]
        private void GoBackToSettingsHub()
        {
            _windowService.OpenWindow<SettingsHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        // --- Forward Navigation Command ---
        [RelayCommand]
        private void OpenClassSelection()
        {
            _windowService.OpenWindow<ClassSelectionViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenSyllabusManagement()
        {
            _windowService.OpenWindow<SyllabusSettingsViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenResourceManagement()
        {
            _windowService.OpenWindow<ResourceSettingsViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenAcademicInfoManagement()
        {
            _windowService.OpenWindow<AcademicCalendarSetupViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
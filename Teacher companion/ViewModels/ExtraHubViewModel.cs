using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class ExtraHubViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        public ExtraHubViewModel(IWindowService windowService)
        {
            _windowService = windowService;
        }

        [RelayCommand]
        private void OpenSupport()
        {
            
        }

        [RelayCommand]
        private void CheckForUpdates()
        {
            
        }

        [RelayCommand]
        private void OpenCredits()
        {
            _windowService.OpenWindow<CreditsViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenUserGuide()
        {
            _windowService.OpenWindow<UserGuideViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenAssistantAI()
        {
            _windowService.OpenWindow<AssistantAIViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void GoBackToLaunch()
        {
            _windowService.OpenWindow<LaunchViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
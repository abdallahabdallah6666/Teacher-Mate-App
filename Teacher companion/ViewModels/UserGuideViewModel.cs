using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class UserGuideViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        public UserGuideViewModel(IWindowService windowService)
        {
            _windowService = windowService;
        }

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<ExtraHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
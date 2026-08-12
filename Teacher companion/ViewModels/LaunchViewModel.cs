using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class LaunchViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        [ObservableProperty]
        private string _fullName = string.Empty;

        [ObservableProperty]
        private string _wilaya = string.Empty;

        [ObservableProperty]
        private Bitmap? _selectedAvatarBitmap;

        public LaunchViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            LoadUserData();
        }

        public void LoadUserData()
        {
            var accountService = App.AccountService;
            if (accountService != null)
            {
                FullName = string.IsNullOrWhiteSpace(accountService.FullName) ? "Teacher" : accountService.FullName;
                Wilaya = string.IsNullOrWhiteSpace(accountService.Wilaya) ? "Not Set" : accountService.Wilaya;
                SelectedAvatarBitmap = accountService.SelectedAvatarBitmap;
            }
        }

        [RelayCommand]
        private void OpenTeacherDesk()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenSettingsHub()
        {
            _windowService.OpenWindow<SettingsHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
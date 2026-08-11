using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class AccountSettingsViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;

		public AccountSettingsViewModel(IWindowService windowService)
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
	}
}
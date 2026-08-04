using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class LaunchViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;

		public LaunchViewModel(IWindowService windowService)
		{
			_windowService = windowService;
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
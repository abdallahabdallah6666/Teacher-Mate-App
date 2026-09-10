using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class GalleryViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;

		public GalleryViewModel(IWindowService windowService)
		{
			_windowService = windowService;
		}

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}

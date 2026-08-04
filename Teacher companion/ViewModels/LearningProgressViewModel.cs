using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class LearningProgressViewModel : ObservableObject
	{
		private readonly IWindowService _windowService;

		// This constructor MUST exist to match your Activator.CreateInstance(..., this) call
		public LearningProgressViewModel(IWindowService windowService)
		{
			_windowService = windowService;
		}

		[RelayCommand]
		private void GoBack()
		{
			// Now you have access to the service to navigate back
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}

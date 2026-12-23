using Avalonia.Controls;
using Teacher_companion.Services;

namespace Teacher_companion.Views.Modules.Extra
{
	public partial class UserGuideWindow : Window
	{
		public UserGuideWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
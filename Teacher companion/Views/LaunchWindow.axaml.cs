using Avalonia.Controls;
using Teacher_companion.Services;

namespace Teacher_companion.Views
{
	public partial class LaunchWindow : Window
	{
		public LaunchWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
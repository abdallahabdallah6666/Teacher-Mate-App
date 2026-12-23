using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Teacher_companion.Services;

namespace Teacher_companion
{
	public partial class LicenseScreen : Window
	{
		public LicenseScreen()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
using Avalonia.Controls;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class ResourceSettingsWindow : Window
	{
		public ResourceSettingsWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
using Avalonia.Controls;
using Teacher_companion.Services;

namespace Teacher_companion.Views.Modules.Extra
{
	public partial class CreditsWindow : Window
	{
		public CreditsWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
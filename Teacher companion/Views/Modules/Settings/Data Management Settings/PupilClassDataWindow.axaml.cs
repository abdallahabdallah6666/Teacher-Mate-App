using Avalonia.Controls;
using Teacher_companion.Services;

namespace Teacher_companion.Views
{
	public partial class PupilClassDataWindow : Window
	{
		public PupilClassDataWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
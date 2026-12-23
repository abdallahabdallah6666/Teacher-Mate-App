using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Teacher_companion.Services;

namespace Teacher_companion;

public partial class SeatsPlanWindow : Window
{
	public SeatsPlanWindow()
	{
		InitializeComponent();
		GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
	}
}
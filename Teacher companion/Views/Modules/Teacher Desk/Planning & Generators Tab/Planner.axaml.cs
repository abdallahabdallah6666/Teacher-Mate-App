using Avalonia.Controls;
using Teacher_companion.Services;

namespace Teacher_companion;

public partial class Planner : Window
{
	public Planner()
	{
		InitializeComponent();
		GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
	}
}
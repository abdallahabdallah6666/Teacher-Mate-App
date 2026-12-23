using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Teacher_companion.Services;

namespace Teacher_companion;

public partial class GeneralSettingsWindow : Window
{
	public GeneralSettingsWindow()
	{
		InitializeComponent();
		GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
	}
}
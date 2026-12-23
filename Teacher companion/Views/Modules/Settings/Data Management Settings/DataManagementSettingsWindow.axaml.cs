using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Teacher_companion.Services;

namespace Teacher_companion;

public partial class DataManagementSettingsWindow : Window
{
	public DataManagementSettingsWindow()
	{
		InitializeComponent();
		GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
	}
}
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Teacher_companion.Services;

namespace Teacher_companion;

public partial class StorageSettingsWindow : Window
{
    public StorageSettingsWindow()
    {
        InitializeComponent();
		GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
	}
}
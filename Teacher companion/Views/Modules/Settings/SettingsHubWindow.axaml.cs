using Avalonia;
using Avalonia.Controls;
using System;
using Teacher_companion.Services;

namespace Teacher_companion
{
	public partial class SettingsHubWindow : Window
	{
		public SettingsHubWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);

			// Hook into the DataContext life cycle
			DataContextChanged += OnDataContextChanged;
		}

		private void OnDataContextChanged(object? sender, EventArgs e)
		{
			// Keeping this perfectly clean. 
			// If your settings layout needs specific window lifetime management, 
			// you can add it here. Otherwise, it safely binds properties via XAML.
		}
	}
}
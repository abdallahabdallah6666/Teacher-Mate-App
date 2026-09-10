// Views/NotificationWindow.axaml.cs
using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;

namespace TeacherMate.Views;

public partial class NotificationWindow : Window
{
	public NotificationWindow()
	{
		InitializeComponent();
	}

	public NotificationWindow(string message) : this()
	{
		MessageText.Text = message;
	}

	public async void ShowToast(int durationMs = 3000)
	{
		Show();
		PositionOnScreen();

		await Task.Delay(durationMs);
		Close();
	}

	private void PositionOnScreen()
	{
		if (Screens.Primary is { } primaryScreen)
		{
			var workingArea = primaryScreen.WorkingArea;
			// Position in bottom-right corner
			int x = workingArea.X + workingArea.Width - (int)Width - 20;
			int y = workingArea.Y + workingArea.Height - (int)Height - 20;
			Position = new Avalonia.PixelPoint(x, y);
		}
	}

	private void Close_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
	{
		Close();
	}
}
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Services;

namespace Teacher_companion.Controls;

public partial class ErrorOverlay : UserControl
{
	private IErrorOverlayService? _service;
	private CancellationTokenSource? _copyResetCts;

	public ErrorOverlay()
	{
		InitializeComponent();
	}

	public void Attach(IErrorOverlayService service)
	{
		if (_service is not null)
			_service.ActiveRequestChanged -= OnActiveRequestChanged;

		_service = service;
		_service.ActiveRequestChanged += OnActiveRequestChanged;

		OnActiveRequestChanged(_service.CurrentRequest);
	}

	private void OnActiveRequestChanged(ErrorPromptRequest? request)
	{
		if (request is null)
		{
			IsVisible = false;
			return;
		}

		TitleText.Text = request.Title;
		MessageText.Text = request.Message;

		var hasDetails = !string.IsNullOrWhiteSpace(request.Details);
		DetailsText.Text = request.Details ?? string.Empty;
		DetailsExpander.IsVisible = hasDetails;
		DetailsExpander.IsExpanded = false;

		_copyResetCts?.Cancel();
		CopyButton.Content = "Copy details";

		var isBlocking = request.Severity == ErrorSeverity.Blocking;

		OkButton.IsVisible = !isBlocking;
		BlockingButtons.IsVisible = isBlocking;

		if (isBlocking)
		{
			AccentBadge.Background = Brush.Parse("#33EF4444");
			AccentIcon.Foreground = Brush.Parse("#EF4444");
			AccentIcon.Text = "×";
		}
		else
		{
			AccentBadge.Background = Brush.Parse("#33F59E0B");
			AccentIcon.Foreground = Brush.Parse("#F59E0B");
			AccentIcon.Text = "!";
		}

		IsVisible = true;
	}

	private async void OnCopyDetailsClick(object? sender, RoutedEventArgs e)
	{
		var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
		if (clipboard is null || string.IsNullOrEmpty(DetailsText.Text))
			return;

		await clipboard.SetTextAsync(DetailsText.Text);

		_copyResetCts?.Cancel();
		_copyResetCts?.Dispose();
		var cts = new CancellationTokenSource();
		_copyResetCts = cts;

		CopyButton.Content = "Copied!";

		try
		{
			await Task.Delay(1500, cts.Token);
			if (!cts.IsCancellationRequested)
				CopyButton.Content = "Copy details";
		}
		catch (OperationCanceledException)
		{
			// Superseded by a newer copy or prompt change.
		}
	}

	private void OnOkClick(object? sender, RoutedEventArgs e)
		=> _service?.ResolveCurrent(ErrorDecision.Dismissed);

	private void OnRetryClick(object? sender, RoutedEventArgs e)
		=> _service?.ResolveCurrent(ErrorDecision.Retry);

	private void OnShutDownClick(object? sender, RoutedEventArgs e)
	{
		_service?.ResolveCurrent(ErrorDecision.ShutDown);

		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			desktop.Shutdown(1);
	}
}
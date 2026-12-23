using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public record CreditItem(string Title, string License, string Description, string Url);

	public partial class CreditsViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlay;

		[ObservableProperty]
		private string _appVersion = "v1.0.0";

		public ObservableCollection<CreditItem> OpenSourceLibraries { get; } = new();

		public CreditsViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlay = null)
		{
			_windowService = windowService;
			_errorOverlay = errorOverlay ?? ErrorOverlayService.Instance;

			var version = Assembly.GetExecutingAssembly().GetName().Version;
			if (version != null)
			{
				AppVersion = $"v{version.Major}.{version.Minor}.{version.Build}";
			}

			LoadCreditsData();
		}

		private void LoadCreditsData()
		{
			OpenSourceLibraries.Clear();

			OpenSourceLibraries.Add(new CreditItem(
				"Avalonia UI",
				"MIT License",
				"Cross-platform XAML framework for desktop application UI.",
				"https://avaloniaui.net"
			));

			OpenSourceLibraries.Add(new CreditItem(
				"LLamaSharp",
				"MIT License",
				"C# bindings for local GGUF model execution and offline AI chat capabilities.",
				"https://github.com/SciSharp/LLamaSharp"
			));

			OpenSourceLibraries.Add(new CreditItem(
				"PDFiumCore",
				"BSD-3-Clause",
				"Native PDF rasterization engine for high-speed page previews.",
				"https://github.com/bblanchon/PDFiumCore"
			));

			OpenSourceLibraries.Add(new CreditItem(
				"DZ SOFTWARE STUDIO",
				AppVersion,
				"Creator studio behind Teacher Companion, built for Algerian primary school English educators.",
				"https://dz-software-studio.lovable.app/"
			));
		}

		[RelayCommand]
		private void OpenUrl(string? url)
		{
			if (string.IsNullOrWhiteSpace(url)) return;

			if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
				(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
			{
				_errorOverlay.ShowNotice(
					$"Blocked unsupported link: {url}",
					title: "Browser Notice");
				return;
			}

			try
			{
				string targetUrl = uri.AbsoluteUri;

				if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
				{
					Process.Start(new ProcessStartInfo(targetUrl) { UseShellExecute = true });
				}
				else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
				{
					Process.Start("xdg-open", targetUrl);
				}
				else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
				{
					Process.Start("open", targetUrl);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to launch browser: {ex.Message}");
				_errorOverlay.ShowNotice(
					$"Could not open the link in your browser: {url}",
					ex.ToString(),
					"Browser Notice");
			}
		}

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<ExtraHubViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}
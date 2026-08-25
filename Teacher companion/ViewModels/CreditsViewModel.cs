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

        [ObservableProperty]
        private string _appVersion = "v1.0.0";

        public ObservableCollection<CreditItem> OpenSourceLibraries { get; } = new();

        public CreditsViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            var version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
            {
                AppVersion = $"v{version.Major}.{version.Minor}.{version.Build}";
            }

            LoadCreditsData();
        }

        private void LoadCreditsData()
        {
            OpenSourceLibraries.Add(new CreditItem(
                "Avalonia UI",
                "MIT License",
                "Cross-platform XAML framework for desktop application UI.",
                "https://avaloniaui.net"
            ));

            OpenSourceLibraries.Add(new CreditItem(
                "QuestPDF & SkiaSharp",
                "Community / MIT",
                "High-performance document layout engine and 2D graphic rendering.",
                "https://www.questpdf.com"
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
        }

        [RelayCommand]
        private void OpenUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            try
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    Process.Start("xdg-open", url);
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    Process.Start("open", url);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to launch browser: {ex.Message}");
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
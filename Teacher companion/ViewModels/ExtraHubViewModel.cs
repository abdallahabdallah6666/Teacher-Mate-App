using System;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class ExtraHubViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        // ==================================================================
        // UPDATE STATE
        // ==================================================================

        [ObservableProperty]
        private bool _isUpdateAvailable;

        [ObservableProperty]
        private bool _isCheckingForUpdates;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private string _downloadUrl = string.Empty;

        // ==================================================================
        // CONSTRUCTOR
        // ==================================================================

        public ExtraHubViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            // Opening Extra Hub performs exactly ONE update check.
            _ = CheckForUpdatesOnOpenAsync();
        }

        // ==================================================================
        // CHECK WHEN EXTRA HUB OPENS
        // ==================================================================

        private async Task CheckForUpdatesOnOpenAsync()
        {
            try
            {
                await PerformUpdateCheckAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Extra Hub update check failed: {ex.Message}");
            }
        }

        // ==================================================================
        // MANUAL CHECK BUTTON
        // ==================================================================

        [RelayCommand]
        private async Task CheckForUpdatesAsync()
        {
            if (IsCheckingForUpdates)
            {
                return;
            }

            await PerformUpdateCheckAsync();
        }

        // ==================================================================
        // COMMON UPDATE CHECK
        // ==================================================================

        private async Task PerformUpdateCheckAsync()
        {
            // --------------------------------------------------------------
            // Prevent another check from starting while one is already
            // running in this Extra Hub instance.
            // --------------------------------------------------------------

            if (IsCheckingForUpdates)
            {
                return;
            }

            IsCheckingForUpdates = true;
            StatusMessage = "Checking for updates...";

            try
            {
                // ----------------------------------------------------------
                // Create a completely fresh UpdateService for this check.
                //
                // Create -> Check -> Dispose.
                // ----------------------------------------------------------

                using var updateService = new UpdateService();

                var (isAvailable, info) =
                    await updateService.CheckForUpdatesAsync();

                IsUpdateAvailable = isAvailable;

                if (isAvailable && info != null)
                {
                    DownloadUrl =
                        info.DownloadUrl ?? string.Empty;

                    StatusMessage =
                        $"Version {info.LatestVersion} is available!";
                }
                else
                {
                    DownloadUrl = string.Empty;

                    StatusMessage =
                        "You are on the latest version.";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Update check failed: {ex.Message}");

                IsUpdateAvailable = false;
                DownloadUrl = string.Empty;

                StatusMessage =
                    "Unable to check for updates.";
            }
            finally
            {
                IsCheckingForUpdates = false;
            }
        }

        // ==================================================================
        // DOWNLOAD UPDATE
        // ==================================================================

        [RelayCommand]
        private void DownloadUpdate()
        {
            if (string.IsNullOrWhiteSpace(DownloadUrl))
            {
                return;
            }

            try
            {
                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName = DownloadUrl,
                        UseShellExecute = true
                    });
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Failed to open download link: {ex.Message}");
            }
        }

        // ==================================================================
        // SUPPORT
        // ==================================================================

        [RelayCommand]
        private void OpenSupport()
        {
            try
            {
                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName =
                            "https://teacher-companion-1.ai.studio/",
                        UseShellExecute = true
                    });
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Failed to open support link: {ex.Message}");
            }
        }

        // ==================================================================
        // CREDITS
        // ==================================================================

        [RelayCommand]
        private void OpenCredits()
        {
            _windowService.OpenWindow<CreditsViewModel>();

            _windowService.CloseCurrentWindow(this);
        }

        // ==================================================================
        // USER GUIDE
        // ==================================================================

        [RelayCommand]
        private void OpenUserGuide()
        {
            _windowService.OpenWindow<UserGuideViewModel>();

            _windowService.CloseCurrentWindow(this);
        }

        // ==================================================================
        // AI ASSISTANT
        // ==================================================================

        [RelayCommand]
        private void OpenAssistantAI()
        {
            _windowService.OpenWindow<AssistantAIViewModel>();

            _windowService.CloseCurrentWindow(this);
        }

        // ==================================================================
        // BACK
        // ==================================================================

        [RelayCommand]
        private void GoBackToLaunch()
        {
            _windowService.OpenWindow<LaunchViewModel>();

            _windowService.CloseCurrentWindow(this);
        }
    }
}
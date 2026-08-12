using DesktopNotifications;
using DesktopNotifications.Apple;
using DesktopNotifications.FreeDesktop;
using LibVLCSharp.Shared;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
    public class NotificationService : IDisposable
    {
        private INotificationManager? _notificationManager;
        private LibVLC? _libVlc;
        private MediaPlayer? _mediaPlayer;
        private Media? _currentMedia;
        private bool _isInitialized;

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            // 1. Initialize Desktop Toast Notifications
            try
            {
                // WRAPPED THE WINDOWS BLOCK IN #if WINDOWS
#if WINDOWS
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    _notificationManager = new CustomWindowsNotificationManager();
                }
                else
#endif

                if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    _notificationManager = new FreeDesktopNotificationManager();
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    _notificationManager = new AppleNotificationManager();
                }

                if (_notificationManager != null)
                {
                    await _notificationManager.Initialize();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NotificationService] NotificationManager Error: {ex}");
            }

            // 2. Initialize LibVLC Audio Engine
            try
            {
                Core.Initialize();
                _libVlc = new LibVLC();
                _mediaPlayer = new MediaPlayer(_libVlc);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NotificationService] LibVLC Core.Initialize Error: {ex.Message}");
            }

            _isInitialized = true;
        }

        public async Task SendNotificationAsync(string title, string message, string? soundFilePath = null)
        {
            if (!_isInitialized)
            {
                await InitializeAsync();
            }

            PlayAlarmSound(soundFilePath);

            if (_notificationManager != null)
            {
                try
                {
                    var notification = new Notification
                    {
                        Title = title,
                        Body = message
                    };

                    await _notificationManager.ShowNotification(notification, null);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[NotificationService] ShowNotification Error: {ex.Message}");
                }
            }
        }

        private void PlayAlarmSound(string? soundFilePath)
        {
            try
            {
                string audioPath = soundFilePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "alarm.mp3");

                if (_mediaPlayer != null && _libVlc != null && File.Exists(audioPath))
                {
                    if (_mediaPlayer.IsPlaying)
                    {
                        _mediaPlayer.Stop();
                        _currentMedia?.Dispose();
                    }

                    _currentMedia = new Media(_libVlc, new Uri(audioPath));
                    _mediaPlayer.Play(_currentMedia);
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[NotificationService] Audio playback error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _currentMedia?.Dispose();
            _notificationManager?.Dispose();
            _mediaPlayer?.Dispose();
            _libVlc?.Dispose();
        }
    }
}
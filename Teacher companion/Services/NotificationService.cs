using DesktopNotifications;
using DesktopNotifications.Apple;
using DesktopNotifications.FreeDesktop;
using LibVLCSharp.Shared;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
    public sealed class NotificationService : IDisposable
    {
        private INotificationManager? _notificationManager;
        private LibVLC? _libVlc;
        private MediaPlayer? _mediaPlayer;
        private Media? _currentMedia;

        private bool _isInitialized;
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private readonly object _audioLock = new();

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            await _initLock.WaitAsync();
            try
            {
                if (_isInitialized) return;

                // 1. Initialize Desktop Toast Notifications
                try
                {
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
                    _libVlc = new LibVLC("--no-video", "--quiet"); // Headless audio mode
                    _mediaPlayer = new MediaPlayer(_libVlc);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[NotificationService] LibVLC Core.Initialize Error: {ex.Message}");
                }

                _isInitialized = true;
            }
            finally
            {
                _initLock.Release();
            }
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
            lock (_audioLock)
            {
                try
                {
                    string audioPath = soundFilePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "alarm.mp3");
                    string fullPath = Path.GetFullPath(audioPath);

                    if (_mediaPlayer == null || _libVlc == null || !File.Exists(fullPath))
                    {
                        return;
                    }

                    if (_mediaPlayer.IsPlaying)
                    {
                        _mediaPlayer.Stop();
                    }

                    // Dispose previous media instance before assigning new one
                    _currentMedia?.Dispose();

                    _currentMedia = new Media(_libVlc, new Uri(fullPath));
                    _mediaPlayer.Play(_currentMedia);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[NotificationService] Audio playback error: {ex.Message}");
                }
            }
        }

        public void Dispose()
        {
            lock (_audioLock)
            {
                if (_mediaPlayer != null)
                {
                    if (_mediaPlayer.IsPlaying)
                    {
                        _mediaPlayer.Stop();
                    }
                    _mediaPlayer.Dispose();
                    _mediaPlayer = null;
                }

                _currentMedia?.Dispose();
                _currentMedia = null;

                _notificationManager?.Dispose();
                _notificationManager = null;

                _libVlc?.Dispose();
                _libVlc = null;
            }

            _initLock.Dispose();
        }
    }
}
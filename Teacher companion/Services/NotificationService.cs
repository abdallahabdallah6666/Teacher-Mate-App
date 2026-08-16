using LibVLCSharp.Shared;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
    public sealed class NotificationService : IDisposable
    {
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

                // Initialize LibVLC Audio Engine for Alarms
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

            // Trigger the audio alarm directly
            PlayAlarmSound(soundFilePath);

            // Optional: Log or handle notification intent internally if needed
            Debug.WriteLine($"[Alarm Triggered] Title: {title} | Message: {message}");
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

                _libVlc?.Dispose();
                _libVlc = null;
            }

            _initLock.Dispose();
        }
    }
}
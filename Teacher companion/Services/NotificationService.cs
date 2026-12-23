using Avalonia.Threading;
using LibVLCSharp.Shared;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Views;
using TeacherMate.Views;

namespace Teacher_companion.Services
{
	public sealed class NotificationService : IDisposable
	{
		private static readonly Lazy<NotificationService> _instance =
			new Lazy<NotificationService>(() => new NotificationService());

		public static NotificationService Instance => _instance.Value;

		private readonly IErrorOverlayService _errorOverlayService;

		private LibVLC? _libVlc;
		private MediaPlayer? _mediaPlayer;
		private Media? _currentMedia;

		private bool _isInitialized;
		private readonly SemaphoreSlim _initLock = new(1, 1);
		private readonly object _audioLock = new();

		public NotificationService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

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
					_errorOverlayService.ShowNotice(
						"Could not initialize the audio engine for notifications; visual alerts will still work.",
						details: ex.ToString(),
						title: "Notification Audio Notice");
				}

				_isInitialized = true;
			}
			finally
			{
				_initLock.Release();
			}
		}

		public async Task SendNotificationAsync(string title, string message, string? soundFilePath = null, int durationMs = 5000)
		{
			if (!_isInitialized)
			{
				await InitializeAsync();
			}

			// 1. Trigger the audio alarm if provided/available
			PlayAlarmSound(soundFilePath);

			// 2. Trigger the notification window on Avalonia UI thread
			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				try
				{
					var window = new NotificationWindow(message);
					window.ShowToast(durationMs); // Displays window top-most and auto-closes
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[NotificationService] UI Window Error: {ex.Message}");
					_errorOverlayService.ShowNotice(
						$"Could not display notification: {message}",
						details: ex.ToString(),
						title: string.IsNullOrWhiteSpace(title) ? "Notification Error" : title);
				}
			});

			Debug.WriteLine($"[Alarm Triggered] Title: {title} | Message: {message}");
		}

		public void ShowNotification(string message, int durationMs = 3000)
		{
			_ = SendNotificationAsync(title: "Notification", message: message, durationMs: durationMs);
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
					_errorOverlayService.ShowNotice(
						"Could not play the notification alarm sound.",
						details: ex.ToString(),
						title: "Notification Audio Notice");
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
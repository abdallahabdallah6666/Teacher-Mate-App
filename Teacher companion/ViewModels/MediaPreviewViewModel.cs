using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using PDFiumCore;
using SkiaSharp;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Models;
using Teacher_companion.Services;

// Alias to resolve ambiguity between Teacher_companion.Models.MediaType and LibVLCSharp.Shared.MediaType
using AppMediaType = Teacher_companion.Models.MediaType;

namespace Teacher_companion.ViewModels
{
	public partial class MediaPreviewViewModel : ViewModelBase, IDisposable
	{
		private readonly IErrorOverlayService _errorOverlayService;
		private MediaPlayer? _mediaPlayer;
		private int _previousVolume = 100;
		private bool _isMuted;
		private bool _isDisposed; // Guard flag to prevent event callbacks from accessing dead memory

		// PDF Engine Fields
		private FpdfDocumentT? _pdfDocument;
		private string? _tempPdfPath;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsImage))]
		[NotifyPropertyChangedFor(nameof(IsVideo))]
		[NotifyPropertyChangedFor(nameof(IsAudio))]
		[NotifyPropertyChangedFor(nameof(IsDocument))]
		private MediaItem _mediaItem;

		[ObservableProperty]
		private Bitmap? _currentPageBitmap;

		[ObservableProperty]
		private bool _isPlaying;

		[ObservableProperty]
		private float _playbackPosition; // 0.0 to 1.0

		[ObservableProperty]
		private string _currentTimeText = "0:00";

		[ObservableProperty]
		private string _durationText = "0:00";

		[ObservableProperty]
		private int _volumeLevel = 100;

		// PDF Navigation & Zoom Observable Properties
		[ObservableProperty]
		private int _currentPageNumber = 1;

		[ObservableProperty]
		private int _totalPagesCount = 1;

		[ObservableProperty]
		private double _zoomFactor = 1.0;

		// Expose MediaPlayer publicly so VideoView can bind to it
		public MediaPlayer? MediaPlayer => _mediaPlayer;

		public MediaPreviewViewModel(
			MediaItem mediaItem,
			IErrorOverlayService? errorOverlayService = null)
		{
			_mediaItem = mediaItem ?? throw new ArgumentNullException(nameof(mediaItem));
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			if (IsImage && !string.IsNullOrWhiteSpace(GetResolvedFilePath()))
			{
				LoadFullImage();
			}
			else if (IsAudio || IsVideo)
			{
				InitializeVlcPlayer();
			}
			else if (IsDocument && !string.IsNullOrWhiteSpace(GetResolvedFilePath()))
			{
				InitializePdfViewer();
			}
		}

		// --- TYPE FLAGS FOR VIEW SWITCHING ---
		public bool IsImage => MediaItem.MediaType == AppMediaType.Image;
		public bool IsVideo => MediaItem.MediaType == AppMediaType.Video;
		public bool IsAudio => MediaItem.MediaType == AppMediaType.Audio;
		public bool IsDocument => MediaItem.MediaType == AppMediaType.Document;

		/// <summary>
		/// Resolves the file path using the database-saved FilePath, with a fallback to GalleryDir.
		/// </summary>
		private string GetResolvedFilePath()
		{
			if (!string.IsNullOrWhiteSpace(MediaItem.FilePath) && File.Exists(MediaItem.FilePath))
			{
				return MediaItem.FilePath;
			}

			if (!string.IsNullOrWhiteSpace(MediaItem.FileName))
			{
				string fallbackPath = Path.Combine(App.PathService.GalleryDir, MediaItem.FileName);
				if (File.Exists(fallbackPath))
				{
					return fallbackPath;
				}
				return MediaItem.FilePath ?? fallbackPath;
			}

			return string.Empty;
		}

		private void LoadFullImage()
		{
			try
			{
				string fullPath = GetResolvedFilePath();
				if (File.Exists(fullPath))
				{
					CurrentPageBitmap = new Bitmap(fullPath);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MediaPreviewViewModel] Failed to load image: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not load the image preview.",
					details: ex.ToString(),
					title: "Preview Error");
			}
		}

		private void InitializeVlcPlayer()
		{
			try
			{
				var libVlcInstance = App.SharedLibVLC;
				if (libVlcInstance == null)
				{
					_errorOverlayService.ShowNotice(
						"Media playback engine is not available.",
						title: "Playback Notice");
					return;
				}

				_mediaPlayer = new MediaPlayer(libVlcInstance)
				{
					Volume = VolumeLevel
				};

				string fullPath = GetResolvedFilePath();
				if (File.Exists(fullPath))
				{
					var media = new Media(libVlcInstance, new Uri(fullPath));
					_mediaPlayer.Media = media;
					_mediaPlayer.Play(); // Auto-play when opened
				}

				_mediaPlayer.Playing += (s, e) =>
				{
					if (_isDisposed) return;
					Dispatcher.UIThread.Post(() =>
					{
						if (!_isDisposed) IsPlaying = true;
					});
				};

				_mediaPlayer.Paused += (s, e) =>
				{
					if (_isDisposed) return;
					Dispatcher.UIThread.Post(() =>
					{
						if (!_isDisposed) IsPlaying = false;
					});
				};

				_mediaPlayer.Stopped += (s, e) =>
				{
					if (_isDisposed) return;
					Dispatcher.UIThread.Post(() =>
					{
						if (_isDisposed) return;
						IsPlaying = false;
						PlaybackPosition = 0f;
						CurrentTimeText = "0:00";
					});
				};

				_mediaPlayer.TimeChanged += (s, e) =>
				{
					if (_isDisposed) return;
					Dispatcher.UIThread.Post(() =>
					{
						if (_isDisposed || _mediaPlayer == null) return;
						try
						{
							CurrentTimeText = FormatTime(e.Time);
							if (_mediaPlayer.Length > 0)
							{
								PlaybackPosition = (float)e.Time / _mediaPlayer.Length;
								DurationText = FormatTime(_mediaPlayer.Length);
							}
						}
						catch
						{
							// Suppress native pointer read exceptions during teardown
						}
					});
				};
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MediaPreviewViewModel] LibVLC Init failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not initialize media playback for this file.",
					details: ex.ToString(),
					title: "Playback Error");
			}
		}

		#region PDF Rendering & Navigation Logic

		private void InitializePdfViewer()
		{
			try
			{
				try
				{
					fpdfview.FPDF_InitLibrary();
				}
				catch { }

				string fullPath = GetResolvedFilePath();
				if (File.Exists(fullPath))
				{
					var pdfBytes = File.ReadAllBytes(fullPath);
					_tempPdfPath = App.PathService.GetTempFilePath("pdf");
					File.WriteAllBytes(_tempPdfPath, pdfBytes);

					_pdfDocument = fpdfview.FPDF_LoadDocument(_tempPdfPath, null);
					if (_pdfDocument is not null)
					{
						TotalPagesCount = fpdfview.FPDF_GetPageCount(_pdfDocument);
						CurrentPageNumber = 1;
						RenderPage(CurrentPageNumber);
					}
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MediaPreviewViewModel] PDF Init failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not open the PDF preview.",
					details: ex.ToString(),
					title: "PDF Preview Error");
			}
		}

		private void CloseCurrentPdfDocument()
		{
			if (_pdfDocument is not null)
			{
				try
				{
					fpdfview.FPDF_CloseDocument(_pdfDocument);
				}
				catch { }
				_pdfDocument = null;
			}

			if (!string.IsNullOrEmpty(_tempPdfPath) && File.Exists(_tempPdfPath))
			{
				try
				{
					File.Delete(_tempPdfPath);
				}
				catch { }
				_tempPdfPath = null;
			}
		}

		private void RenderPage(int pageNumber)
		{
			if (_pdfDocument is null || pageNumber < 1 || pageNumber > TotalPagesCount) return;

			try
			{
				int pageIndex = pageNumber - 1;
				var page = fpdfview.FPDF_LoadPage(_pdfDocument, pageIndex);
				if (page is null) return;

				double width = fpdfview.FPDF_GetPageWidth(page);
				double height = fpdfview.FPDF_GetPageHeight(page);

				int renderWidth = (int)(width * 2 * ZoomFactor);
				int renderHeight = (int)(height * 2 * ZoomFactor);

				using var bitmap = new SKBitmap(new SKImageInfo(renderWidth, renderHeight, SKColorType.Bgra8888, SKAlphaType.Premul));

				var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(renderWidth, renderHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);
				if (fpdfBitmap is not null)
				{
					fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, renderWidth, renderHeight, 0xFFFFFFFF);

					fpdfview.FPDF_RenderPageBitmap(
						fpdfBitmap,
						page,
						0, 0,
						renderWidth, renderHeight,
						0,
						4);

					fpdfview.FPDFBitmapDestroy(fpdfBitmap);
				}

				fpdfview.FPDF_ClosePage(page);

				using var image = SKImage.FromBitmap(bitmap);
				using var data = image.Encode(SKEncodedImageFormat.Png, 100);
				using var stream = data.AsStream();

				CurrentPageBitmap = new Bitmap(stream);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MediaPreviewViewModel] Failed to render page {pageNumber}: {ex.Message}");
				_errorOverlayService.ShowNotice(
					$"Could not render PDF page {pageNumber}.",
					details: ex.ToString(),
					title: "PDF Render Error");
			}
		}

		partial void OnCurrentPageNumberChanged(int value)
		{
			if (value < 1)
			{
				CurrentPageNumber = 1;
				return;
			}
			if (value > TotalPagesCount && TotalPagesCount > 0)
			{
				CurrentPageNumber = TotalPagesCount;
				return;
			}
			RenderPage(value);
		}

		partial void OnZoomFactorChanged(double value)
		{
			RenderPage(CurrentPageNumber);
		}

		[RelayCommand]
		private void PreviousPage()
		{
			if (CurrentPageNumber > 1) CurrentPageNumber--;
		}

		[RelayCommand]
		private void NextPage()
		{
			if (CurrentPageNumber < TotalPagesCount) CurrentPageNumber++;
		}

		[RelayCommand]
		private void ZoomIn()
		{
			if (ZoomFactor < 3.0) ZoomFactor += 0.25;
		}

		[RelayCommand]
		private void ZoomOut()
		{
			if (ZoomFactor > 0.5) ZoomFactor -= 0.25;
		}

		[RelayCommand]
		private void ResetZoom()
		{
			ZoomFactor = 1.0;
		}

		#endregion

		[RelayCommand]
		private void TogglePlayPause()
		{
			if (_mediaPlayer == null || _isDisposed) return;

			if (_mediaPlayer.IsPlaying)
			{
				_mediaPlayer.Pause();
			}
			else
			{
				if (_mediaPlayer.Media == null && App.SharedLibVLC != null)
				{
					string fullPath = GetResolvedFilePath();
					if (File.Exists(fullPath))
					{
						_mediaPlayer.Media = new Media(App.SharedLibVLC, new Uri(fullPath));
					}
				}
				_mediaPlayer.Play();
			}
		}

		[RelayCommand]
		private void SkipBackward()
		{
			if (_mediaPlayer == null || _isDisposed) return;
			long newTime = Math.Max(0, _mediaPlayer.Time - 10000);
			_mediaPlayer.Time = newTime;
		}

		[RelayCommand]
		private void SkipForward()
		{
			if (_mediaPlayer == null || _isDisposed) return;
			long newTime = Math.Min(_mediaPlayer.Length, _mediaPlayer.Time + 10000);
			_mediaPlayer.Time = newTime;
		}

		[RelayCommand]
		private void ToggleMute()
		{
			if (_mediaPlayer == null || _isDisposed) return;

			_isMuted = !_isMuted;
			if (_isMuted)
			{
				_previousVolume = VolumeLevel;
				VolumeLevel = 0;
				_mediaPlayer.Mute = true;
			}
			else
			{
				VolumeLevel = _previousVolume > 0 ? _previousVolume : 50;
				_mediaPlayer.Mute = false;
				_mediaPlayer.Volume = VolumeLevel;
			}
		}

		partial void OnVolumeLevelChanged(int value)
		{
			if (_mediaPlayer != null && !_isDisposed)
			{
				_mediaPlayer.Volume = value;
				if (value > 0 && _isMuted)
				{
					_isMuted = false;
					_mediaPlayer.Mute = false;
				}
			}
		}

		partial void OnPlaybackPositionChanged(float value)
		{
			// If user drags the slider manually, seek position
			if (_mediaPlayer != null && !_isDisposed && _mediaPlayer.Length > 0 && Math.Abs(_mediaPlayer.Position - value) > 0.01f)
			{
				_mediaPlayer.Position = value;
			}
		}

		private static string FormatTime(long ms)
		{
			var timeSpan = TimeSpan.FromMilliseconds(ms);
			return timeSpan.Hours > 0
				? timeSpan.ToString(@"h\:mm\:ss")
				: timeSpan.ToString(@"m\:ss");
		}

		// --- SHARED EXPORT COMMAND ---
		[RelayCommand]
		private async Task ExportAsync()
		{
			if (MediaItem == null) return;

			string sourcePath = GetResolvedFilePath();
			if (!File.Exists(sourcePath))
			{
				_errorOverlayService.ShowNotice(
					"The source media file could not be found on disk.",
					title: "Export Notice");
				return;
			}

			var storageProvider = GetActiveWindowStorageProvider();
			if (storageProvider == null)
			{
				_errorOverlayService.ShowNotice(
					"Could not open the save dialog because no active window was found.",
					title: "Export Notice");
				return;
			}

			var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
			{
				Title = "Export Media File",
				SuggestedFileName = MediaItem.Title,
				DefaultExtension = Path.GetExtension(sourcePath).TrimStart('.')
			});

			if (file != null)
			{
				try
				{
					using var destinationStream = await file.OpenWriteAsync();
					using var sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read);
					await sourceStream.CopyToAsync(destinationStream);
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[MediaPreviewViewModel] Export failed: {ex.Message}");
					_errorOverlayService.ShowNotice(
						"Could not export the media file.",
						details: ex.ToString(),
						title: "Export Error");
				}
			}
		}

		private static IStorageProvider? GetActiveWindowStorageProvider()
		{
			if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				var activeWindow = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
				return activeWindow?.StorageProvider;
			}
			return null;
		}

		public void Dispose()
		{
			if (_isDisposed) return;
			_isDisposed = true; // Instantly block all incoming event callbacks and dispatches

			try
			{
				CloseCurrentPdfDocument();

				if (_mediaPlayer != null)
				{
					_mediaPlayer.Stop();
					_mediaPlayer.Media = null;
					_mediaPlayer = null;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MediaPreviewViewModel] Dispose error: {ex.Message}");
			}
		}
	}
}
using System;
using System.IO;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Teacher_companion.Models
{
	public enum MediaType
	{
		Image,
		Video,
		Document,
		Audio,
		Unknown
	}

	public enum ContentType
	{
		TeachingCard,
		Worksheet,
		Exam,
		Flashcard,
		Resource,
		Guide,
		Didactics,
		Administrative,
		Other
	}

	public partial class MediaItem : ObservableObject
	{
		[ObservableProperty]
		private string _id = Guid.NewGuid().ToString();

		[ObservableProperty]
		private string _title = string.Empty;

		[ObservableProperty]
		private string _filePath = string.Empty;

		[ObservableProperty]
		private long _fileSizeBytes;

		[ObservableProperty]
		private DateTime _createdDate = DateTime.Now;

		[ObservableProperty]
		private string _grade = "All";

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(ContentTypeDisplay))]
		private ContentType _contentType = ContentType.Other;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsImage))]
		[NotifyPropertyChangedFor(nameof(IsVideo))]
		[NotifyPropertyChangedFor(nameof(IsDocument))]
		[NotifyPropertyChangedFor(nameof(IsAudio))]
		private MediaType _mediaType = MediaType.Unknown;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasThumbnail))]
		private Bitmap? _thumbnail;

		// --- INTERACTIVE & SELECTION STATES FOR XAML ---

		[ObservableProperty]
		private bool _isSelected;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(FavoriteIcon))]
		private bool _isFavorite;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(HasDuration))]
		private string? _durationText;

		// --- TYPE INDICATOR FLAGS FOR XAML BINDING ---
		public bool IsImage => MediaType == MediaType.Image;
		public bool IsVideo => MediaType == MediaType.Video;
		public bool IsDocument => MediaType == MediaType.Document;
		public bool IsAudio => MediaType == MediaType.Audio;

		// Checks if a thumbnail image is loaded and ready
		public bool HasThumbnail => Thumbnail != null;

		// Checks if duration string exists (for Video / Audio overlays)
		public bool HasDuration => !string.IsNullOrEmpty(DurationText);

		// Dynamic star icon for quick toggling
		public string FavoriteIcon => IsFavorite ? "★" : "☆";
 
		// User-friendly display string for ContentType in UI
		public string ContentTypeDisplay => FormatContentType(ContentType);

		// Formatted details string for card UI (e.g., "12.4 MB • Grade 3")
		public string DetailsText => $"{FormatFileSize(FileSizeBytes)} • {Grade}";

		/// <summary>
		/// Factory constructor to initialize a MediaItem from a local file path.
		/// </summary>
		public static MediaItem FromFile(string filePath, string grade = "All", ContentType contentType = ContentType.Other)
		{
			var fileInfo = new FileInfo(filePath);
			var type = DetectMediaType(fileInfo.Extension);

			var item = new MediaItem
			{
				Title = Path.GetFileNameWithoutExtension(fileInfo.Name),
				FilePath = filePath,
				FileSizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
				CreatedDate = fileInfo.Exists ? fileInfo.CreationTime : DateTime.Now,
				Grade = grade,
				ContentType = contentType,
				MediaType = type
			};

			return item;
		}

		private static MediaType DetectMediaType(string extension)
		{
			return extension.ToLowerInvariant() switch
			{
				".jpg" or ".jpeg" or ".png" or ".bmp" or ".webp" or ".gif" => MediaType.Image,
				".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".webm" => MediaType.Video,
				".pdf" or ".doc" or ".docx" or ".ppt" or ".pptx" or ".txt" => MediaType.Document,
				".mp3" or ".wav" or ".aac" or ".ogg" or ".m4a" or ".flac" => MediaType.Audio,
				_ => MediaType.Unknown
			};
		}

		private static string FormatContentType(ContentType type)
		{
			return type switch
			{
				ContentType.TeachingCard => "Teaching Card",
				ContentType.Worksheet => "Worksheet",
				ContentType.Exam => "Exam",
				ContentType.Flashcard => "Flashcard",
				ContentType.Resource => "Resource",
				ContentType.Guide => "Guide",
				ContentType.Didactics => "Didactics",
				ContentType.Administrative => "Administrative",
				_ => "Other"
			};
		}

		private static string FormatFileSize(long bytes)
		{
			if (bytes <= 0) return "0 B";
			string[] units = { "B", "KB", "MB", "GB", "TB" };
			int digitGroup = (int)(Math.Log10(bytes) / Math.Log10(1024));
			return $"{bytes / Math.Pow(1024, digitGroup):0.#} {units[digitGroup]}";
		}
	}
}
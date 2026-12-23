using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Svg.Skia;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Teacher_companion.Services;

namespace Teacher_companion
{
	public class AttendanceToBrushConverter : IValueConverter
	{
		public static readonly AttendanceToBrushConverter Instance = new();

		private static readonly IBrush PresentBrush = new SolidColorBrush(Color.Parse("#10B981"));
		private static readonly IBrush AbsentBrush = new SolidColorBrush(Color.Parse("#F43F5E"));
		private static readonly IBrush FallbackBrush = new SolidColorBrush(Color.Parse("#334155"));

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isPresent)
			{
				return isPresent ? PresentBrush : AbsentBrush;
			}
			return FallbackBrush;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class StudyDayToBackgroundConverter : IValueConverter
	{
		public static readonly StudyDayToBackgroundConverter Instance = new();

		private static readonly IBrush NonStudyDayBrush = new SolidColorBrush(Color.Parse("#0F172A"));

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isStudyDay)
			{
				return isStudyDay ? Brushes.Transparent : NonStudyDayBrush;
			}
			return Brushes.Transparent;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class BoolToOpacityConverter : IValueConverter
	{
		public static readonly BoolToOpacityConverter Instance = new();

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			return (value is bool boolValue && boolValue) ? 1.0 : 0.25;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class GenderToColorConverter : IValueConverter
	{
		public static readonly GenderToColorConverter Instance = new();

		private static readonly IBrush FemaleBrush = new SolidColorBrush(Color.Parse("#F472B6"));
		private static readonly IBrush MaleBrush = new SolidColorBrush(Color.Parse("#38BDF8"));

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isFemale)
			{
				return isFemale ? FemaleBrush : MaleBrush;
			}
			return Brushes.Gray;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class SeatedOpacityConverter : IValueConverter
	{
		public static readonly SeatedOpacityConverter Instance = new();

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			return (value is bool isSeated && isSeated) ? 0.4 : 1.0;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class BoolToStarConverter : IValueConverter
	{
		public static readonly BoolToStarConverter Instance = new();

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			return value is true ? "⭐" : "☆";
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class EnumToBoolConverter : IValueConverter
	{
		public static readonly EnumToBoolConverter Instance = new();

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value == null || parameter == null) return false;

			string targetValue = parameter.ToString() ?? string.Empty;
			string enumValue = value.ToString() ?? string.Empty;

			return enumValue.Equals(targetValue, StringComparison.OrdinalIgnoreCase);
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is true && parameter != null && targetType != null)
			{
				return Enum.Parse(Nullable.GetUnderlyingType(targetType) ?? targetType, parameter.ToString()!, ignoreCase: true);
			}
			return AvaloniaProperty.UnsetValue;
		}
	}

	public class SvgStringToImageConverter : IValueConverter
	{
		private static readonly object NoticeLock = new();
		private static DateTime _lastNoticeUtc = DateTime.MinValue;

		private IErrorOverlayService _errorOverlayService = Services.ErrorOverlayService.Instance;

		public IErrorOverlayService ErrorOverlayService
		{
			get => _errorOverlayService;
			set => _errorOverlayService = value ?? Services.ErrorOverlayService.Instance;
		}

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is string svgString && !string.IsNullOrWhiteSpace(svgString))
			{
				try
				{
					using var stream = new MemoryStream(Encoding.UTF8.GetBytes(svgString));
					// Use SvgSource.LoadFromStream instead of constructor + Load()
					var svgSource = SvgSource.LoadFromStream(stream);
					return new SvgImage { Source = svgSource };
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[SvgStringToImageConverter] Failed to parse SVG: {ex.Message}");
					ReportNoticeOnce(ex);
					return null;
				}
			}

			return null;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}

		private void ReportNoticeOnce(Exception ex)
		{
			bool shouldNotify = false;
			lock (NoticeLock)
			{
				var now = DateTime.UtcNow;
				if ((now - _lastNoticeUtc).TotalSeconds >= 10)
				{
					_lastNoticeUtc = now;
					shouldNotify = true;
				}
			}

			if (shouldNotify)
			{
				ErrorOverlayService.ShowNotice(
					"Could not render an SVG graphic.",
					details: ex.ToString(),
					title: "SVG Render Notice");
			}
		}
	}

	public class IsTrueConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isTrue && isTrue)
			{
				// Active background brush for True selection (Emerald Green / Accent)
				return SolidColorBrush.Parse("#10B981");
			}

			// Default inactive button background
			return SolidColorBrush.Parse("#334155");
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}

	public class IsFalseConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isTrue && !isTrue)
			{
				// Active background brush for False selection (Rose Red / Highlight)
				return SolidColorBrush.Parse("#EF4444");
			}

			// Default inactive button background
			return SolidColorBrush.Parse("#334155");
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}

	public class PlayPauseIconConverter : IValueConverter
	{
		// Play triangle path
		private const string PlayPath = "M8 5v14l11-7z";

		// Pause dual bars path
		private const string PausePath = "M6 5h4v14H6zm8 0h4v14h-4z";

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isPlaying && isPlaying)
			{
				return PausePath;
			}
			return PlayPath;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
}
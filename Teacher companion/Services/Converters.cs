using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Teacher_companion
{
	/// <summary>
	/// Converts a true/false attendance state into green (Present) or red (Absent) brushes.
	/// </summary>
	public class AttendanceToBrushConverter : IValueConverter
	{
		public static readonly AttendanceToBrushConverter Instance = new AttendanceToBrushConverter();

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isPresent)
			{
				// Returns Solid Green (#10B981) if Present, Solid Red (#F43F5E) if Absent
				return isPresent
					? SolidColorBrush.Parse("#10B981")
					: SolidColorBrush.Parse("#F43F5E");
			}
			return SolidColorBrush.Parse("#334155"); // Fallback Slate gray
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}

	/// <summary>
	/// Gray-mutes cells if it is a non-studying day (weekend/holiday).
	/// </summary>
	public class StudyDayToBackgroundConverter : IValueConverter
	{
		public static readonly StudyDayToBackgroundConverter Instance = new StudyDayToBackgroundConverter();

		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isStudyDay)
			{
				// Muted transparent background for active days, deep muted navy (#0F172A) for non-study cells
				return isStudyDay
					? Brushes.Transparent
					: SolidColorBrush.Parse("#0F172A");
			}
			return Brushes.Transparent;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}

	public class BoolToOpacityConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			return (value is bool boolValue && boolValue) ? 1.0 : 0.25;
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotImplementedException();
	}

	public class GenderToColorConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value is bool isFemale)
			{
				// Pink for girls (#F472B6), Light Blue for boys (#38BDF8)
				return isFemale ? SolidColorBrush.Parse("#F472B6") : SolidColorBrush.Parse("#38BDF8");
			}
			return Brushes.Gray;
		}
		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
	}

	public class SeatedOpacityConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			return (value is bool isSeated && isSeated) ? 0.4 : 1.0;
		}
		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotImplementedException();
	}

	public class BoolToStarConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			return value is true ? "⭐" : "☆";
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}

	public class EnumToBoolConverter : IValueConverter
	{
		public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			if (value == null || parameter == null) return false;

			string targetValue = parameter.ToString() ?? string.Empty;
			string enumValue = value.ToString() ?? string.Empty;

			return enumValue.Equals(targetValue, StringComparison.OrdinalIgnoreCase);
		}

		public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
}

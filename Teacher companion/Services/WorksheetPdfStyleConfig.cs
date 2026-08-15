using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;

namespace Teacher_companion.Pdf
{
    public class WorksheetPdfStyleConfig
    {
        public string PrimaryFontFamily { get; set; } = "Arial";
        public string HeaderFontFamily { get; set; } = "Arial";

        public string PrimaryAccentHex { get; set; } = "#2563EB"; // Royal Blue default
        public string TaskBorderHex { get; set; } = "#CBD5E1";    // Slate Light default
        public string BackgroundHex { get; set; } = "#FFFFFF";

        public int BodyFontSize { get; set; } = 10;
        public int InstructionFontSize { get; set; } = 11;
        public int TitleFontSize { get; set; } = 15;

        public float LineSpacing { get; set; } = 1.3f;

        // Strongly-typed QuestPDF Color properties with safe parsing fallbacks
        public Color PrimaryAccentColor => TryParseHex(PrimaryAccentHex, Colors.Blue.Medium);
        public Color TaskBorderColor => TryParseHex(TaskBorderHex, Colors.Grey.Lighten1);
        public Color BackgroundColor => TryParseHex(BackgroundHex, Colors.White);

        private static Color TryParseHex(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;

            try
            {
                string formattedHex = hex.StartsWith('#') ? hex : $"#{hex}";
                return Color.FromHex(formattedHex);
            }
            catch
            {
                return fallback;
            }
        }
    }

    public static class WorksheetPdfStyleExtensions
    {
        public static IContainer PrimaryCardStyle(this IContainer container, WorksheetPdfStyleConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            return container
                .Border(1)
                .BorderColor(config.TaskBorderColor)
                .Background(config.BackgroundColor)
                .Padding(8);
        }

        public static TextStyle TaskInstructionStyle(this TextStyle style, WorksheetPdfStyleConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            return style
                .FontFamily(config.PrimaryFontFamily)
                .FontSize(config.InstructionFontSize)
                .Bold()
                .FontColor(config.PrimaryAccentColor)
                .LineHeight(config.LineSpacing);
        }

        public static TextStyle TitleStyle(this TextStyle style, WorksheetPdfStyleConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            return style
                .FontFamily(config.HeaderFontFamily)
                .FontSize(config.TitleFontSize)
                .Bold()
                .FontColor(config.PrimaryAccentColor);
        }

        public static TextStyle BodyStyle(this TextStyle style, WorksheetPdfStyleConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            return style
                .FontFamily(config.PrimaryFontFamily)
                .FontSize(config.BodyFontSize)
                .LineHeight(config.LineSpacing);
        }
    }
}
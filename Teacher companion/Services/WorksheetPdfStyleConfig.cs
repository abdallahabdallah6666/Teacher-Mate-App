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
		public string TaskBorderHex { get; set; } = "#CBD5E1";

		public int BodyFontSize { get; set; } = 10;
		public int InstructionFontSize { get; set; } = 11;
		public int TitleFontSize { get; set; } = 15;

		public float LineSpacing { get; set; } = 1.3f;
	}

	public static class WorksheetPdfStyleExtensions
	{
		public static IContainer PrimaryCardStyle(this IContainer container, WorksheetPdfStyleConfig config)
		{
			return container
				.Border(1)
				.BorderColor(config.TaskBorderHex)
				.Background(Colors.White)
				.Padding(8);
		}

		public static TextStyle TaskInstructionStyle(this TextStyle style, WorksheetPdfStyleConfig config)
		{
			return style
				.FontFamily(config.PrimaryFontFamily)
				.FontSize(config.InstructionFontSize)
				.Bold()
				.FontColor(config.PrimaryAccentHex);
		}
	}
}
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.Documents
{
	#region Data Transfer Models

	public class MarksEntryPdfModel
	{
		public string ClassName { get; set; } = string.Empty;
		public int Semester { get; set; }
		public string AcademicYear { get; set; } = string.Empty;
		public string SchoolName { get; set; } = string.Empty;
		public string TeacherName { get; set; } = string.Empty;
		public List<StudentMarkPrintItem> StudentMarksList { get; set; } = new();
	}

	public class StudentMarkPrintItem
	{
		public string StudentFullName { get; set; } = string.Empty;
		public StudentMarks MarksData { get; set; } = new();
	}

	#endregion

	#region QuestPDF Document Implementation

	public class MarksEntryPdfDocument : IDocument
	{
		private readonly MarksEntryPdfModel _model;
		private readonly IErrorOverlayService _errorOverlayService;

		public MarksEntryPdfDocument(
			MarksEntryPdfModel model,
			IErrorOverlayService? errorOverlayService = null)
		{
			_model = model ?? throw new ArgumentNullException(nameof(model));
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

		public byte[]? TryGeneratePdfBytes(string userMessage = "Could not generate the marks register PDF.")
		{
			try
			{
				return this.GeneratePdf();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MarksEntryPdfDocument] GeneratePdf failed: {ex.Message}");
				_errorOverlayService.ShowNotice(userMessage, details: ex.ToString(), title: "PDF Export Error");
				return null;
			}
		}

		public bool TryGeneratePdfFile(
			string outputPath,
			string userMessage = "Could not save the marks register PDF.")
		{
			if (string.IsNullOrWhiteSpace(outputPath))
			{
				_errorOverlayService.ShowNotice("Output file path is empty.", title: "PDF Export Error");
				return false;
			}

			try
			{
				string? directory = Path.GetDirectoryName(outputPath);
				if (!string.IsNullOrWhiteSpace(directory))
				{
					Directory.CreateDirectory(directory);
				}

				this.GeneratePdf(outputPath);
				return true;
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MarksEntryPdfDocument] GeneratePdf('{outputPath}') failed: {ex.Message}");
				_errorOverlayService.ShowNotice(userMessage, details: ex.ToString(), title: "PDF Export Error");
				return false;
			}
		}

		public void Compose(IDocumentContainer container)
		{
			container.Page(page =>
			{
				// Landscape fits continuous assessment columns + exam scores cleanly
				page.Size(PageSizes.A4.Landscape());
				page.Margin(1, Unit.Centimetre);
				page.DefaultTextStyle(x => x.FontSize(9).FontFamily("Arial"));

				page.Header().Row(row =>
				{
					row.RelativeItem().Column(col =>
					{
						col.Item().Text(_model.SchoolName).Bold().FontSize(12);
						col.Item().Text($"Class: {_model.ClassName} | Academic Year: {_model.AcademicYear}").FontSize(10);
					});
					row.ConstantItem(220).AlignRight().Column(col =>
					{
						col.Item().Text($"Semester {_model.Semester} Evaluation Register").Bold().FontSize(12);
						col.Item().Text($"Teacher: {_model.TeacherName}").FontSize(10);
					});
				});

				page.Content().PaddingVertical(10).Table(table =>
				{
					table.ColumnsDefinition(columns =>
					{
						columns.ConstantColumn(25);   // #
						columns.RelativeColumn(3);    // Student Name
						columns.RelativeColumn(1.5f); // Reading & Songs
						columns.RelativeColumn(1.5f); // Written Expression
						columns.RelativeColumn(1.5f); // Oral Interaction
						columns.RelativeColumn(1.2f); // Exam Mark
						columns.RelativeColumn(2.5f); // Observations / Remarks
					});

					table.Header(header =>
					{
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("#").Bold();
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("Student Name").Bold();
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("Reading & Songs").Bold();
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("Written Expr.").Bold();
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("Oral Inter.").Bold();
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("Exam").Bold();
						header.Cell().BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).Text("Observations").Bold();
					});

					int index = 1;
					var studentMarksList = _model.StudentMarksList ?? new List<StudentMarkPrintItem>();
					foreach (var item in studentMarksList)
					{
						var marks = item.MarksData;

						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text((index++).ToString());
						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.StudentFullName);
						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(marks?.ReadingAndSongsMark?.ToString("0.00") ?? "-");
						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(marks?.WrittenExpressionMark?.ToString("0.00") ?? "-");
						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(marks?.OralInteractionMark?.ToString("0.00") ?? "-");
						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(marks?.ExamMark?.ToString("0.00") ?? "-");
						table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(marks?.SelectedObservation ?? "");
					}
				});

				page.Footer().AlignRight().Text(x =>
				{
					x.Span("Page ");
					x.CurrentPageNumber();
					x.Span(" of ");
					x.TotalPages();
				});
			});
		}
	}

	#endregion
}
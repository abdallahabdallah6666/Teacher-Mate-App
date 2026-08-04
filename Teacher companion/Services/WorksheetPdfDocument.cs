using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using System.Text.RegularExpressions;
using Teacher_companion.Models;

namespace Teacher_companion.Pdf
{
	public class WorksheetPdfDocument : IDocument
	{
		public WorksheetModel Worksheet { get; }
		public string SchoolName { get; }

		public WorksheetPdfDocument(WorksheetModel worksheet, string schoolName = "Primary School")
		{
			Worksheet = worksheet;
			SchoolName = schoolName;
		}

		public void Compose(IDocumentContainer container)
		{
			if (Worksheet.LayoutMode == WorksheetLayoutMode.LandscapeTwoPupilsSplit)
			{
				// =========================================================================
				// 1. LANDSCAPE DUAL-PUPIL MODE (2 x A5 Side-by-Side on A4 Page)
				// =========================================================================
				container.Page(page =>
				{
					page.Size(PageSizes.A4.Landscape());
					page.Margin(0.8f,Unit.Centimetre);
					page.PageColor(Colors.White);
					page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

					page.Content().Row(row =>
					{
						// --- LEFT PUPIL SHEET (MASTER) ---
						row.RelativeItem(1).PaddingRight(12).Column(col =>
						{
							ComposeSingleSheet(col);
						});

						// --- CENTER SCISSOR CUT LINE ---
						row.ConstantItem(24).AlignCenter().AlignMiddle().Column(col =>
						{
							col.Item().AlignCenter().Text("✂").FontSize(14).FontColor(Colors.Grey.Medium);
							col.Item().PaddingVertical(4).AlignCenter().Text("|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|\n|")
								.FontSize(8).FontColor(Colors.Grey.Lighten1);
						});

						// --- RIGHT PUPIL SHEET (LIVE MIRROR) ---
						row.RelativeItem(1).PaddingLeft(12).Column(col =>
						{
							ComposeSingleSheet(col);
						});
					});
				});
			}
			else
			{
				// =========================================================================
				// 2. PORTRAIT SINGLE A4 MODE
				// =========================================================================
				container.Page(page =>
				{
					page.Size(PageSizes.A4);
					page.Margin(1.5f,Unit.Centimetre);
					page.PageColor(Colors.White);
					page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

					page.Content().Column(col =>
					{
						ComposeSingleSheet(col);
					});
				});
			}
		}

		// =========================================================================
		// CORE SINGLE PUPIL SHEET COMPOSER
		// =========================================================================
		private void ComposeSingleSheet(ColumnDescriptor col)
		{
			// --- HEADER ---
			col.Item().BorderBottom(1).BorderColor(Colors.Black).PaddingBottom(6).Column(header =>
			{
				header.Item().Row(r =>
				{
					r.RelativeItem().Text(SchoolName).Bold().FontSize(11);
					r.RelativeItem().AlignRight().Text($"Level: {Worksheet.TargetGrade}").Bold().FontSize(11);
				});

				header.Item().PaddingTop(4).Row(r =>
				{
					if (Worksheet.ShowPupilNameField)
						r.RelativeItem(2).Text("Name: .......................................").FontSize(9);

					if (Worksheet.ShowDateField)
						r.RelativeItem(1).Text("Date: .../.../20...").FontSize(9);

					if (Worksheet.ShowMarkField)
						r.ConstantItem(60).Border(1).BorderColor(Colors.Black).Padding(2).AlignCenter()
							.Text($"... / {Worksheet.TotalMarkScore}").Bold().FontSize(10);
				});
			});

			// --- WORKSHEET TITLE BANNER ---
			col.Item().PaddingVertical(8).AlignCenter().Text(Worksheet.WorksheetTitle).Bold().FontSize(14).Underline();

			// --- TASK BLOCKS LOOP ---
			col.Item().Column(tasksCol =>
			{
				tasksCol.Spacing(12);

				foreach (var task in Worksheet.Tasks)
				{
					tasksCol.Item().Column(taskBox =>
					{
						// Task Header
						taskBox.Item().Row(r =>
						{
							r.RelativeItem().Text($"Task {task.TaskNumber}: {task.InstructionText}").Bold().FontSize(10);
							r.ConstantItem(50).AlignRight().Text($"({task.Points} pts)").Italic().FontSize(9);
						});

						taskBox.Item().PaddingTop(4);

						// Render Specific Task Type Block
						switch (task)
						{
							case MatchTaskBlock matchBlock:
								RenderMatchTask(taskBox, matchBlock);
								break;

							case FillGapsTaskBlock gapBlock:
								RenderFillGapsTask(taskBox, gapBlock);
								break;

							case CircleOddBlock circleBlock:
								RenderCircleTask(taskBox, circleBlock);
								break;

							case HandwritingBlock writeBlock:
								RenderHandwritingTask(taskBox, writeBlock);
								break;

							case FreeCustomBlock customBlock:
								RenderCustomBlock(taskBox, customBlock);
								break;
						}
					});
				}
			});
		}

		// =========================================================================
		// TASK TYPE RENDERERS
		// =========================================================================

		private void RenderMatchTask(ColumnDescriptor col, MatchTaskBlock block)
		{
			col.Item().Table(table =>
			{
				table.ColumnsDefinition(cols =>
				{
					cols.RelativeColumn();
					cols.ConstantColumn(40);
					cols.RelativeColumn();
				});

				foreach (var pair in block.Pairs)
				{
					// Left Column Item
					table.Cell().Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).Text($"• {pair.LeftText}");

					// Connection Dots
					table.Cell().AlignCenter().AlignMiddle().Text("•       •").FontSize(8).FontColor(Colors.Grey.Medium);

					// Right Column Item (Text or Image)
					var rightCell = table.Cell().Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).AlignRight();

					if (!string.IsNullOrWhiteSpace(pair.ImagePath) && File.Exists(pair.ImagePath))
					{
						rightCell.Height(30).Image(pair.ImagePath, ImageScaling.FitHeight);
					}
					else
					{
						rightCell.Text($"{pair.RightText} •");
					}
				}
			});
		}

		private void RenderFillGapsTask(ColumnDescriptor col, FillGapsTaskBlock block)
		{
			var matches = Regex.Matches(block.RawPassage ?? string.Empty, @"\[(.*?)\]");

			// Word Bank Box
			if (block.ShowWordBank && matches.Count > 0)
			{
				col.Item().PaddingBottom(6).AlignCenter()
					.Border(1).BorderColor(Colors.Grey.Medium).Padding(4)
					.Row(r =>
					{
						r.Spacing(12);
						foreach (Match m in matches)
						{
							r.AutoItem().Text(m.Groups[1].Value).Bold().FontSize(9);
						}
					});
			}

			// Clean Text replacing [word] with blanks "___________"
			string cleanPassage = Regex.Replace(block.RawPassage ?? string.Empty, @"\[(.*?)\]", " ____________ ");
			col.Item().Text(cleanPassage).FontSize(10).LineHeight(1.4f);
		}

		private void RenderCircleTask(ColumnDescriptor col, CircleOddBlock block)
		{
			foreach (var group in block.Items)
			{
				col.Item().PaddingVertical(2).Row(r =>
				{
					r.Spacing(16);
					foreach (var opt in group.Options)
					{
						r.AutoItem().Border(1).BorderColor(Colors.Grey.Lighten1).PaddingHorizontal(8).PaddingVertical(3)
							.Text(opt).FontSize(10);
					}
				});
			}
		}

		private void RenderHandwritingTask(ColumnDescriptor col, HandwritingBlock block)
		{
			foreach (var word in block.TargetWords)
			{
				col.Item().PaddingVertical(3).Row(r =>
				{
					r.ConstantItem(90).Text(word).Bold().FontSize(12);
					r.RelativeItem().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(2)
						.Text(". . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . .")
						.FontColor(Colors.Grey.Lighten1).FontSize(10);
				});
			}
		}

		private void RenderCustomBlock(ColumnDescriptor col, FreeCustomBlock block)
		{
			var item = col.Item();

			if (block.ShowBorderBox)
			{
				item.Border(1).BorderColor(Colors.Grey.Medium).Padding(6).Text(block.ContentText).FontSize(10);
			}
			else
			{
				item.Text(block.ContentText).FontSize(10);
			}
		}
	}
}
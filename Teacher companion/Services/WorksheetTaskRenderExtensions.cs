using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using Teacher_companion.Models;

namespace Teacher_companion.Pdf
{
	public static class WorksheetTaskRenderExtensions
	{
		// 1. COLOR BY CODE / RULE RENDERER
		public static void RenderColorCodeTask(this ColumnDescriptor col, ColorCodeBlock block)
		{
			// Legend Box
			col.Item().PaddingBottom(6).Border(1).BorderColor(Colors.Grey.Medium).Padding(6).Row(row =>
			{
				row.Spacing(12);
				foreach (var rule in block.ColorRules) // e.g. "sh = RED", "ch = BLUE"
				{
					row.AutoItem().Text($"[  ] {rule.Key} : {rule.ColorName}")
					   .Bold().FontSize(9);
				}
			});

			// Target Words Grid
			col.Item().Grid(grid =>
			{
				grid.Columns(4);
				foreach (var word in block.WordItems)
				{
					grid.Item().Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2)
						.AlignCenter().Text(word).FontSize(10);
				}
			});
		}

		// 2. PICTURE SEQUENCE ORDER RENDERER
		public static void RenderPictureOrderTask(this ColumnDescriptor col, PictureOrderBlock block)
		{
			col.Item().Row(row =>
			{
				row.Spacing(8);
				foreach (var frame in block.Frames)
				{
					row.RelativeItem().Border(1).BorderColor(Colors.Grey.Medium).Padding(4).Column(frameCol =>
					{
						// Image Placeholder Frame
						if (!string.IsNullOrWhiteSpace(frame.ImagePath) && File.Exists(frame.ImagePath))
						{
							frameCol.Item().Height(60).Image(frame.ImagePath, ImageScaling.FitHeight);
						}
						else
						{
							frameCol.Item().Height(60).AlignCenter().AlignMiddle()
									.Text("[ Image Frame ]").Italic().FontSize(8).FontColor(Colors.Grey.Medium);
						}

						// Order Square
						frameCol.Item().PaddingTop(4).AlignCenter()
								.Border(1).BorderColor(Colors.Black).Width(18).Height(18)
								.AlignCenter().AlignMiddle().Text(" ").FontSize(8);
					});
				}
			});
		}

		// 3. LABEL DIAGRAM RENDERER
		public static void RenderLabelPictureTask(this ColumnDescriptor col, LabelPictureBlock block)
		{
			// Word Bank Header
			if (block.WordBank != null && block.WordBank.Count > 0)
			{
				col.Item().PaddingBottom(8).AlignCenter().Border(1).BorderColor(Colors.Grey.Medium).Padding(4).Row(r =>
				{
					r.Spacing(10);
					foreach (var word in block.WordBank)
					{
						r.AutoItem().Text(word).Bold().FontSize(9);
					}
				});
			}

			// Central Illustration Image
			if (!string.IsNullOrWhiteSpace(block.DiagramImagePath) && File.Exists(block.DiagramImagePath))
			{
				col.Item().Height(140).AlignCenter().Image(block.DiagramImagePath, ImageScaling.FitHeight);
			}

			// Pointer Blank Fields
			col.Item().Grid(grid =>
			{
				grid.Columns(2);
				for (int i = 1; i <= block.PointerCount; i++)
				{
					grid.Item().Padding(4).Text($"{i}. _______________________").FontSize(10);
				}
			});
		}

		// 4. WORD UNSCRAMBLE RENDERER
		public static void RenderWordUnscrambleTask(this ColumnDescriptor col, WordUnscrambleBlock block)
		{
			col.Item().Grid(grid =>
			{
				grid.Columns(2);
				foreach (var word in block.ScrambledWords)
				{
					grid.Item().PaddingVertical(4).Row(r =>
					{
						r.ConstantItem(80).Text(word.ScrambledText).Bold().FontSize(11);
						r.RelativeItem().Text("→  __________________").FontSize(10);
					});
				}
			});
		}

		// 5. WORD SEARCH GRID RENDERER
		public static void RenderWordSearchTask(this ColumnDescriptor col, WordSearchBlock block)
		{
			col.Item().Row(r =>
			{
				// Left Side: Letter Grid
				r.RelativeItem(2).Border(1).BorderColor(Colors.Black).Padding(6).Grid(grid =>
				{
					grid.Columns(block.GridSize); // e.g. 8x8 or 10x10
					for (int row = 0; row < block.GridSize; row++)
					{
						for (int c = 0; c < block.GridSize; c++)
						{
							char ch = block.GridMatrix[row, c];
							grid.Item().AlignCenter().Text(ch.ToString()).Bold().FontSize(10);
						}
					}
				});

				// Right Side: Word Search Target Bank
				r.RelativeItem(1).PaddingLeft(12).Column(bankCol =>
				{
					bankCol.Item().Text("Find Words:").Bold().Underline().FontSize(10);
					foreach (var targetWord in block.TargetWords)
					{
						bankCol.Item().Text($"[  ] {targetWord}").FontSize(9);
					}
				});
			});
		}

		// 6. SENTENCE BUILDER / JUMBLE RENDERER
		public static void RenderSentenceJumbleTask(this ColumnDescriptor col, SentenceJumbleBlock block)
		{
			foreach (var sentence in block.JumbledSentences)
			{
				col.Item().PaddingVertical(3).Column(sc =>
				{
					// Scrambled Word Blocks Header
					sc.Item().Text($"•  {sentence.JumbledText}").FontSize(10).Italic();

					// Writing Guide Blank Line
					sc.Item().PaddingTop(2).Text("   ✍️ ____________________________________________________")
					  .FontSize(10).FontColor(Colors.Grey.Darken1);
				});
			}
		}
	}
}
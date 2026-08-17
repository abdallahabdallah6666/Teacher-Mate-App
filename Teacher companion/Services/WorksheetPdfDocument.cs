using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TeacherCompanion.Models;

namespace Teacher_companion.Pdf
{
    public class WorksheetPdfDocument : IDocument
    {
        public WorksheetModel Worksheet { get; }
        public string SchoolName { get; }

        public WorksheetPdfDocument(WorksheetModel worksheet, string schoolName = "Primary School")
        {
            Worksheet = worksheet ?? throw new ArgumentNullException(nameof(worksheet));
            SchoolName = string.IsNullOrWhiteSpace(schoolName) ? "Primary School" : schoolName;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            if (Worksheet.LayoutMode == WorksheetLayoutMode.LandscapeTwoPupilsSplit)
            {
                ComposeDualPupilLandscapePage(container);
            }
            else
            {
                ComposeSinglePupilPortraitPage(container);
            }
        }

        // =========================================================================
        // PAGE LAYOUT COMPOSERS
        // =========================================================================

        private void ComposeDualPupilLandscapePage(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(0.8f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Content().Row(row =>
                {
                    // Left pupil sheet
                    row.RelativeItem(1).PaddingRight(12).Column(ComposeSingleSheet);

                    // Cut Line Divider
                    row.ConstantItem(24).AlignMiddle().Column(col =>
                    {
                        col.Item().AlignCenter().Text("✂").FontSize(14).FontColor(Colors.Grey.Medium);
                        col.Item().PaddingTop(4).LineVertical(1).LineColor(Colors.Grey.Lighten1);
                    });

                    // Right pupil sheet
                    row.RelativeItem(1).PaddingLeft(12).Column(ComposeSingleSheet);
                });
            });
        }

        private void ComposeSinglePupilPortraitPage(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                page.Content().Column(ComposeSingleSheet);
            });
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
                    {
                        r.RelativeItem(2).Text("Name: .......................................").FontSize(9);
                    }

                    if (Worksheet.ShowDateField)
                    {
                        r.RelativeItem(1).Text("Date: .../.../20...").FontSize(9);
                    }

                    if (Worksheet.ShowMarkField)
                    {
                        r.ConstantItem(60).Border(1).BorderColor(Colors.Black).Padding(2).AlignCenter()
                            .Text($"... / {Worksheet.TotalMarkScore}").Bold().FontSize(10);
                    }
                });
            });

            // --- WORKSHEET TITLE BANNER ---
            if (!string.IsNullOrWhiteSpace(Worksheet.WorksheetTitle))
            {
                col.Item().PaddingVertical(8).AlignCenter().Text(Worksheet.WorksheetTitle).Bold().FontSize(14).Underline();
            }

            // --- TASK BLOCKS ---
            if (Worksheet.Tasks == null || Worksheet.Tasks.Count == 0)
            {
                return;
            }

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

        private static void RenderMatchTask(ColumnDescriptor col, MatchTaskBlock block)
        {
            if (block.Pairs == null) return;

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
                    table.Cell().Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).Text($"• {pair.LeftText}");

                    table.Cell().AlignCenter().AlignMiddle().Text("•       •").FontSize(8).FontColor(Colors.Grey.Medium);

                    var rightCell = table.Cell().Padding(4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).AlignRight();

                    if (!string.IsNullOrWhiteSpace(pair.ImagePath) && File.Exists(pair.ImagePath))
                    {
                        // Modern QuestPDF image API call (chained .FitHeight())
                        rightCell.Height(30).Image(pair.ImagePath).FitHeight();
                    }
                    else
                    {
                        rightCell.Text($"{pair.RightText} •");
                    }
                }
            });
        }

        private static void RenderFillGapsTask(ColumnDescriptor col, FillGapsTaskBlock block)
        {
            string passage = block.RawPassage ?? string.Empty;
            var matches = Regex.Matches(passage, @"\[(.*?)\]");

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

            // Clean Text replacing [word] with blanks
            string cleanPassage = Regex.Replace(passage, @"\[(.*?)\]", " ____________ ");
            col.Item().Text(cleanPassage).FontSize(10).LineHeight(1.4f);
        }

        private static void RenderCircleTask(ColumnDescriptor col, CircleOddBlock block)
        {
            if (block.Items == null) return;

            foreach (var group in block.Items)
            {
                if (group.Options == null) continue;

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

        private static void RenderHandwritingTask(ColumnDescriptor col, HandwritingBlock block)
        {
            if (block.TargetWords == null) return;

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

        private static void RenderCustomBlock(ColumnDescriptor col, FreeCustomBlock block)
        {
            var item = col.Item();

            if (block.ShowBorderBox)
            {
                item.Border(1).BorderColor(Colors.Grey.Medium).Padding(6).Text(block.ContentText ?? string.Empty).FontSize(10);
            }
            else
            {
                item.Text(block.ContentText ?? string.Empty).FontSize(10);
            }
        }

        private string ConvertWorksheetToHtml(WorksheetModel worksheet, string schoolName)
        {
            var html = new System.Text.StringBuilder();

            // Header Info
            html.Append($"<p><strong>{schoolName}</strong> &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <strong>Level:</strong> {worksheet.TargetGrade}</p>");

            if (worksheet.ShowPupilNameField || worksheet.ShowDateField)
            {
                html.Append("<p>");
                if (worksheet.ShowPupilNameField) html.Append("Name: ....................................... &nbsp;&nbsp;&nbsp;&nbsp;");
                if (worksheet.ShowDateField) html.Append("Date: .../.../20...");
                html.Append("</p>");
            }

            html.Append("<hr />");

            // Worksheet Title Banner
            if (!string.IsNullOrWhiteSpace(worksheet.WorksheetTitle))
            {
                html.Append($"<h2 style=\"text-align: center;\"><u>{System.Net.WebUtility.HtmlEncode(worksheet.WorksheetTitle)}</u></h2>");
            }

            // Tasks
            if (worksheet.Tasks != null)
            {
                foreach (var task in worksheet.Tasks)
                {
                    html.Append($"<p><strong>Task {task.TaskNumber}: {System.Net.WebUtility.HtmlEncode(task.InstructionText)}</strong> <em>({task.Points} pts)</em></p>");

                    switch (task)
                    {
                        case MatchTaskBlock matchBlock:
                            if (matchBlock.Pairs != null)
                            {
                                html.Append("<ul>");
                                foreach (var pair in matchBlock.Pairs)
                                {
                                    html.Append($"<li>{System.Net.WebUtility.HtmlEncode(pair.LeftText)} &mdash; {System.Net.WebUtility.HtmlEncode(pair.RightText)}</li>");
                                }
                                html.Append("</ul>");
                            }
                            break;

                        case FillGapsTaskBlock gapBlock:
                            string passage = gapBlock.RawPassage ?? string.Empty;
                            // Replace [word] brackets with clean underline blanks for editing
                            string formattedPassage = System.Text.RegularExpressions.Regex.Replace(passage, @"\[(.*?)\]", " ____________ ");
                            html.Append($"<p>{System.Net.WebUtility.HtmlEncode(formattedPassage)}</p>");
                            break;

                        case CircleOddBlock circleBlock:
                            if (circleBlock.Items != null)
                            {
                                foreach (var group in circleBlock.Items)
                                {
                                    if (group.Options != null)
                                    {
                                        html.Append($"<p>{string.Join(" &nbsp;&nbsp;|&nbsp;&nbsp; ", group.Options.Select(System.Net.WebUtility.HtmlEncode))}</p>");
                                    }
                                }
                            }
                            break;

                        case HandwritingBlock writeBlock:
                            if (writeBlock.TargetWords != null)
                            {
                                foreach (var word in writeBlock.TargetWords)
                                {
                                    html.Append($"<p><strong>{System.Net.WebUtility.HtmlEncode(word)}</strong> &nbsp;&nbsp;&nbsp; . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . . .</p>");
                                }
                            }
                            break;

                        case FreeCustomBlock customBlock:
                            html.Append($"<p>{System.Net.WebUtility.HtmlEncode(customBlock.ContentText ?? string.Empty)}</p>");
                            break;
                    }

                    html.Append("<br />");
                }
            }

            return html.ToString();
        }
    }
}
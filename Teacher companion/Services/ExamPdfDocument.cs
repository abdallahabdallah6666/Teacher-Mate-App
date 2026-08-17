using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.Services.Pdf
{
    public class ExamPdfDocument : IDocument
    {
        private readonly ExamDraft _draft;

        public ExamPdfDocument(ExamDraft draft)
        {
            _draft = draft ?? new ExamDraft();
        }

        public DocumentMetadata GetMetadata() => new DocumentMetadata
        {
            Title = _draft.Title,
            Author = "Teacher Companion App",
            Subject = $"{_draft.Grade} - {_draft.Trimester}"
        };

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.2f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(11).FontColor(Colors.Grey.Darken4));

                // 1. Official Header Block
                page.Header().Element(ComposeExamHeader);

                // 2. Paper Body Content
                page.Content().PaddingVertical(10).Column(column =>
                {
                    column.Spacing(12);

                    // Pinned Reading Passage (4AP & 5AP)
                    if (_draft.Grade != GradeLevel.AP3 && _draft.Passage != null)
                    {
                        column.Item().ShowEntire().Element(ComposeReadingPassage);
                    }

                    // Dynamic Tasks List
                    foreach (var task in _draft.Tasks.OrderBy(t => t.TaskNumber))
                    {
                        column.Item().ShowEntire().Element(c => ComposeExamTask(c, task));
                    }

                    // Pinned Written Production / Situation of Integration (5AP Only)
                    if (_draft.Grade == GradeLevel.AP5 && _draft.WrittenProduction != null)
                    {
                        column.Item().ShowEntire().Element(ComposeWrittenProduction);
                    }
                });

                // 3. Page Footer
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }

        #region Component Layout Composers

        private void ComposeExamHeader(IContainer container)
        {
            container.Border(1.5f).BorderColor(Colors.Black).Padding(8).Column(column =>
            {
                // Top Row: School Name | Trimester | Academic Year
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text(_draft.SchoolName).Bold().FontSize(11);
                    row.RelativeItem().AlignCenter().Text(_draft.Trimester).Bold().FontSize(11);
                    row.RelativeItem().AlignRight().Text($"Academic Year: {_draft.AcademicYear}").FontSize(10).FontColor(Colors.Grey.Darken2);
                });

                column.Item().PaddingVertical(4).LineHorizontal(1).LineColor(Colors.Black);

                // Bottom Row: Level | Duration | Score Box
                column.Item().Row(row =>
                {
                    row.RelativeItem().AlignLeft().Text(t =>
                    {
                        t.Span("Level: ").FontColor(Colors.Grey.Darken2);
                        t.Span($"{_draft.Grade} - {_draft.ClassGroup}").Bold();
                    });

                    row.RelativeItem().AlignCenter().Text(t =>
                    {
                        t.Span("Duration: ").FontColor(Colors.Grey.Darken2);
                        t.Span(_draft.Duration).Bold();
                    });

                    row.RelativeItem().AlignRight().Border(1).BorderColor(Colors.Black).PaddingHorizontal(8).PaddingVertical(2).Text(t =>
                    {
                        t.Span("Mark: ").Bold();
                        t.Span($"  / {_draft.MaxScore:0.##}").Bold();
                    });
                });
            });
        }

        private void ComposeReadingPassage(IContainer container)
        {
            var passage = _draft.Passage!;

            container.Border(1).BorderColor(Colors.Grey.Lighten1).Background(Colors.Grey.Lighten5).Padding(10).Column(column =>
            {
                column.Spacing(6);

                if (!string.IsNullOrWhiteSpace(passage.Title))
                {
                    column.Item().AlignCenter().Text(passage.Title).Bold().FontSize(12).Underline();
                }

                if (!string.IsNullOrWhiteSpace(passage.TextContent))
                {
                    column.Item().Text(passage.TextContent).FontSize(11).LineHeight(1.3f);
                }

                // Visual Support Image
                if (!string.IsNullOrWhiteSpace(passage.ImagePath) && File.Exists(passage.ImagePath))
                {
                    column.Item().AlignCenter().Width(160).Image(passage.ImagePath);
                }
            });
        }

        private void ComposeExamTask(IContainer container, ExamTask task)
        {
            container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(column =>
            {
                column.Spacing(6);

                // Task Line: "Task 1: Instruction ... (1.5 pts)"
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span($"Task {task.TaskNumber}: ").Bold().FontColor(Colors.Blue.Darken2);
                        t.Span(task.Instruction).SemiBold();
                    });

                    row.ConstantItem(60).AlignRight().Text($"({task.Points:0.##} pts)").Bold().FontColor(Colors.Blue.Darken3);
                });

                // Task Body
                column.Item().PaddingLeft(10).Text("[ Task Exercise Content ]").Italic().FontColor(Colors.Grey.Darken1);
            });
        }

        private void ComposeWrittenProduction(IContainer container)
        {
            var prod = _draft.WrittenProduction!;

            container.Border(1.5f).BorderColor(Colors.Blue.Darken2).Padding(10).Column(column =>
            {
                column.Spacing(8);

                column.Item().Row(row =>
                {
                    row.RelativeItem().Text("Situation of Integration / Written Production").Bold().FontSize(12).FontColor(Colors.Blue.Darken2);
                    row.ConstantItem(60).AlignRight().Text($"({prod.Points:0.##} pts)").Bold().FontColor(Colors.Blue.Darken3);
                });

                if (!string.IsNullOrWhiteSpace(prod.Instruction))
                {
                    column.Item().Text(prod.Instruction).SemiBold();
                }

                if (!string.IsNullOrWhiteSpace(prod.ParagraphTemplate))
                {
                    column.Item().PaddingVertical(4).Text(prod.ParagraphTemplate).FontSize(11).LineHeight(1.3f);
                }

                // Toolbox Grid Table
                if (prod.ToolboxColumns != null && prod.ToolboxColumns.Any())
                {
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            foreach (var _ in prod.ToolboxColumns)
                            {
                                cols.RelativeColumn();
                            }
                        });

                        // Headers
                        foreach (var col in prod.ToolboxColumns)
                        {
                            table.Cell().Border(1).BorderColor(Colors.Grey.Darken1).Background(Colors.Grey.Lighten3).Padding(4).AlignCenter().Text(col.CategoryHeader).Bold();
                        }

                        // Words List
                        foreach (var col in prod.ToolboxColumns)
                        {
                            string wordsText = col.Words != null ? string.Join(", ", col.Words) : string.Empty;
                            table.Cell().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(6).AlignCenter().Text(wordsText).FontSize(10);
                        }
                    });
                }
            });
        }

        #endregion

        // =========================================================================
        // HTML CONVERTER HELPER METHOD FOR EXAM DRAFTS
        // =========================================================================
        public static string ConvertExamToHtml(ExamDraft draft)
        {
            var html = new StringBuilder();
            draft ??= new ExamDraft();

            string tableStyle = "width: 100%; border-collapse: collapse; border: 1.5px solid #000; font-family: Arial; font-size: 13px; margin-bottom: 15px;";
            string cellStyle = "border: 1px solid #000; padding: 6px;";
            string headerCellStyle = "border: 1px solid #000; background-color: #f0f0f0; padding: 6px; text-align: center; font-weight: bold;";

            // 1. Official Header Table
            html.Append($"<table style=\"{tableStyle}\">");
            html.Append("<tbody>");
            html.Append("<tr>");
            html.Append($"<td style=\"{cellStyle}\"><strong>{WebUtility.HtmlEncode(draft.SchoolName)}</strong></td>");
            html.Append($"<td style=\"{cellStyle}; text-align: center;\"><strong>{WebUtility.HtmlEncode(draft.Trimester)}</strong></td>");
            html.Append($"<td style=\"{cellStyle}; text-align: right;\">Academic Year: {WebUtility.HtmlEncode(draft.AcademicYear)}</td>");
            html.Append("</tr>");
            html.Append("<tr>");
            html.Append($"<td style=\"{cellStyle}\"><strong>Level:</strong> {draft.Grade} - {WebUtility.HtmlEncode(draft.ClassGroup)}</td>");
            html.Append($"<td style=\"{cellStyle}; text-align: center;\"><strong>Duration:</strong> {WebUtility.HtmlEncode(draft.Duration)}</td>");
            html.Append($"<td style=\"{cellStyle}; text-align: right;\"><strong>Mark:</strong> &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; / {draft.MaxScore:0.##}</td>");
            html.Append("</tr>");
            html.Append("</tbody>");
            html.Append("</table>");

            // 2. Reading Passage (If 4AP or 5AP)
            if (draft.Grade != GradeLevel.AP3 && draft.Passage != null)
            {
                html.Append("<div style=\"border: 1px solid #ccc; background-color: #f9f9f9; padding: 10px; margin-bottom: 15px;\">");
                if (!string.IsNullOrWhiteSpace(draft.Passage.Title))
                {
                    html.Append($"<p style=\"text-align: center;\"><u><strong>{WebUtility.HtmlEncode(draft.Passage.Title)}</strong></u></p>");
                }
                if (!string.IsNullOrWhiteSpace(draft.Passage.TextContent))
                {
                    html.Append($"<p style=\"line-height: 1.3;\">{WebUtility.HtmlEncode(draft.Passage.TextContent)}</p>");
                }
                html.Append("</div>");
            }

            // 3. Dynamic Tasks
            foreach (var task in draft.Tasks.OrderBy(t => t.TaskNumber))
            {
                html.Append($"<div style=\"border: 1px solid #ddd; padding: 8px; margin-bottom: 10px;\">");
                html.Append($"<p><strong><span style=\"color: #0056b3;\">Task {task.TaskNumber}:</span> {WebUtility.HtmlEncode(task.Instruction)}</strong>");
                html.Append($"<span style=\"float: right; color: #004085;\"><strong>({task.Points:0.##} pts)</strong></span></p>");
                html.Append("<p style=\"padding-left: 10px; font-style: italic; color: #666;\">[ Task Exercise Content ]</p>");
                html.Append("</div>");
            }

            // 4. Written Production (5AP Only)
            if (draft.Grade == GradeLevel.AP5 && draft.WrittenProduction != null)
            {
                var prod = draft.WrittenProduction;
                html.Append("<div style=\"border: 1.5px solid #0056b3; padding: 10px; margin-bottom: 15px;\">");
                html.Append($"<p><strong><span style=\"color: #0056b3;\">Situation of Integration / Written Production</span></strong>");
                html.Append($"<span style=\"float: right; color: #004085;\"><strong>({prod.Points:0.##} pts)</strong></span></p>");

                if (!string.IsNullOrWhiteSpace(prod.Instruction))
                {
                    html.Append($"<p><strong>{WebUtility.HtmlEncode(prod.Instruction)}</strong></p>");
                }
                if (!string.IsNullOrWhiteSpace(prod.ParagraphTemplate))
                {
                    html.Append($"<p style=\"line-height: 1.3;\">{WebUtility.HtmlEncode(prod.ParagraphTemplate)}</p>");
                }

                // Toolbox Table
                if (prod.ToolboxColumns != null && prod.ToolboxColumns.Any())
                {
                    html.Append($"<table style=\"width: 100%; border-collapse: collapse; border: 1px solid #999; margin-top: 8px;\">");
                    html.Append("<thead><tr>");
                    foreach (var col in prod.ToolboxColumns)
                    {
                        html.Append($"<th style=\"{headerCellStyle}\">{WebUtility.HtmlEncode(col.CategoryHeader)}</th>");
                    }
                    html.Append("</tr></thead><tbody><tr>");
                    foreach (var col in prod.ToolboxColumns)
                    {
                        string wordsText = col.Words != null ? string.Join(", ", col.Words) : string.Empty;
                        html.Append($"<td style=\"{cellStyle}; text-align: center;\">{WebUtility.HtmlEncode(wordsText)}</td>");
                    }
                    html.Append("</tr></tbody>");
                    html.Append("</table>");
                }
                html.Append("</div>");
            }

            return html.ToString();
        }
    }
}
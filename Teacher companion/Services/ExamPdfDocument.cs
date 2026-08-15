using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.IO;
using System.Linq;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.Services.Pdf
{
    public class ExamPdfDocument : IDocument
    {
        private readonly ExamDraft _draft;

        public ExamPdfDocument(ExamDraft draft)
        {
            _draft = draft;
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
                        // .ShowEntire() prevents a single task card from awkwardly breaking across pages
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
    }
}
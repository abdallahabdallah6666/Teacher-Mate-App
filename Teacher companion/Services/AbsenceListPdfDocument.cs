using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using QuestPDFColors = QuestPDF.Helpers.Colors;

namespace Teacher_companion.Documents
{
    #region Data Models for PDF Generation

    public class AbsenceListPdfModel
    {
        public string MonthName { get; set; } = string.Empty;
        public string Year { get; set; } = DateTime.Now.Year.ToString();
        public string ClassName { get; set; } = string.Empty;
        public string PresenceRate { get; set; } = "100.0%";
        public string AbsenceRate { get; set; } = "0.0%";
        public List<DayInfo> ActiveDays { get; set; } = new();
        public List<StudentAttendance> Students { get; set; } = new();
    }

    public class DayInfo
    {
        public int DayNumber { get; set; }
        public string DayOfWeekLabel { get; set; } = string.Empty;

        public string ShortLabel =>
            string.IsNullOrWhiteSpace(DayOfWeekLabel)
                ? ""
                : DayOfWeekLabel[..1].ToUpper();
    }

    public class StudentAttendance
    {
        public int Id { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string? Gender { get; set; }
        public Dictionary<int, string> AttendanceByDay { get; set; } = new();
        public int TotalAbsences { get; set; }
        public int TotalPresences { get; set; }
        public string? Observation { get; set; }
    }

    #endregion

    #region PDF Document Implementation

    public class AbsenceListPdfDocument : IDocument
    {
        private readonly AbsenceListPdfModel _model;

        public AbsenceListPdfDocument(AbsenceListPdfModel model)
        {
            _model = model;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Portrait());

                page.MarginTop(1.2f, Unit.Centimetre);
                page.MarginBottom(1.5f, Unit.Centimetre);
                page.MarginLeft(2.5f, Unit.Centimetre);
                page.MarginRight(1.0f, Unit.Centimetre);

                page.PageColor(QuestPDFColors.White);

                page.DefaultTextStyle(x =>
                    x.FontSize(5.0f)
                     .FontFamily("Arial"));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
        }

        private void ComposeHeader(IContainer container)
        {
            int totalPupils = _model.Students?.Count ?? 0;

            int totalBoys = _model.Students?.Count(s =>
                string.Equals(s.Gender, "M", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Gender, "Boy", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Gender, "Garçon", StringComparison.OrdinalIgnoreCase)) ?? 0;

            int totalGirls = _model.Students?.Count(s =>
                string.Equals(s.Gender, "F", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Gender, "Girl", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Gender, "Fille", StringComparison.OrdinalIgnoreCase)) ?? 0;

            container.Column(col =>
            {
                col.Spacing(1);

                // Month / Year
                col.Item()
                    .Row(row =>
                    {
                        row.RelativeItem()
                            .AlignLeft()
                            .Text(x =>
                            {
                                x.Span("Mois : ").Bold();
                                x.Span(_model.MonthName);
                            });

                        row.RelativeItem()
                            .AlignRight()
                            .Text(x =>
                            {
                                x.Span("Année : ").Bold();
                                x.Span(_model.Year);
                            });
                    });

                // Compact information box
                col.Item()
                    .Border(0.5f)
                    .BorderColor(QuestPDFColors.Grey.Medium)
                    .PaddingVertical(2)
                    .PaddingHorizontal(3)
                    .Row(row =>
                    {
                        row.RelativeItem()
                            .AlignCenter()
                            .Text(x =>
                            {
                                x.Span("Classe").Bold();
                                x.Span(" : ");
                                x.Span(_model.ClassName);
                            });

                        row.ConstantItem(0.02f, Unit.Centimetre)
                            .Height(10)
                            .Background(QuestPDFColors.Grey.Medium);

                        row.RelativeItem()
                            .AlignCenter()
                            .Text(x =>
                            {
                                x.Span("Élèves").Bold();
                                x.Span(" : ");
                                x.Span(totalPupils.ToString());
                            });

                        row.ConstantItem(0.02f, Unit.Centimetre)
                            .Height(10)
                            .Background(QuestPDFColors.Grey.Medium);

                        row.RelativeItem()
                            .AlignCenter()
                            .Text(x =>
                            {
                                x.Span("Garçons").Bold();
                                x.Span(" : ");
                                x.Span(totalBoys.ToString());
                            });

                        row.ConstantItem(0.02f, Unit.Centimetre)
                            .Height(10)
                            .Background(QuestPDFColors.Grey.Medium);

                        row.RelativeItem()
                            .AlignCenter()
                            .Text(x =>
                            {
                                x.Span("Filles").Bold();
                                x.Span(" : ");
                                x.Span(totalGirls.ToString());
                            });
                    });
            });
        }

        private void ComposeContent(IContainer container)
        {
            container
                .PaddingTop(2)
                .Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        var activeDays = _model.ActiveDays ?? new List<DayInfo>();

                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(0.7f, Unit.Centimetre);
                            columns.ConstantColumn(4.5f, Unit.Centimetre);
                            columns.ConstantColumn(1.2f, Unit.Centimetre);
                            columns.ConstantColumn(1.2f, Unit.Centimetre);

                            foreach (var _ in activeDays)
                            {
                                columns.RelativeColumn(1.0f);
                            }

                            columns.ConstantColumn(1.2f, Unit.Centimetre);
                            columns.ConstantColumn(1.2f, Unit.Centimetre);
                            columns.ConstantColumn(3.0f, Unit.Centimetre);
                        });

                        float headerSubRowHeight = 10.0f;

                        table.Header(header =>
                        {
                            // N°
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text("N°")
                                .Bold();

                            // Élève
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text("Élève")
                                .Bold();

                            // Date d'entrée
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text("Date d'entrée")
                                .Bold()
                                .FontSize(4.0f);

                            // Date de sortie
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text("Date de sortie")
                                .Bold()
                                .FontSize(4.0f);

                            // Day initials
                            foreach (var day in activeDays)
                            {
                                header.Cell()
                                    .Border(0.4f)
                                    .Background(QuestPDFColors.Grey.Lighten2)
                                    .MinHeight(headerSubRowHeight)
                                    .AlignCenter()
                                    .AlignMiddle()
                                    .Text(day.ShortLabel)
                                    .FontSize(4.0f)
                                    .Bold();
                            }

                            // Total Présence - first column
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(x =>
                                {
                                    x.Span("Total")
                                        .Bold()
                                        .FontSize(3.8f);

                                    x.EmptyLine();

                                    x.Span("Présence")
                                        .Bold()
                                        .FontSize(3.8f);
                                });

                            // Total Présence - second column
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(x =>
                                {
                                    x.Span("Total")
                                        .Bold()
                                        .FontSize(3.8f);

                                    x.EmptyLine();

                                    x.Span("Présence")
                                        .Bold()
                                        .FontSize(3.8f);
                                });

                            // Observation
                            header.Cell()
                                .RowSpan(2)
                                .Border(0.4f)
                                .Background(QuestPDFColors.Grey.Lighten2)
                                .MinHeight(headerSubRowHeight * 2)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text("Observation")
                                .Bold()
                                .FontSize(4.0f);

                            // Day numbers
                            foreach (var day in activeDays)
                            {
                                header.Cell()
                                    .Border(0.4f)
                                    .Background(QuestPDFColors.Grey.Lighten2)
                                    .MinHeight(headerSubRowHeight)
                                    .AlignCenter()
                                    .AlignMiddle()
                                    .Text(day.DayNumber.ToString())
                                    .FontSize(4.0f)
                                    .Bold();
                            }
                        });

                        int studentCount = _model.Students?.Count ?? 0;

                        // Reduced to help fit everything on one A4 page.
                        float targetRowHeight = 10.8f;

                        for (int i = 1; i <= 50; i++)
                        {
                            var student =
                                i <= studentCount
                                    ? _model.Students![i - 1]
                                    : null;

                            // N°
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(i.ToString());

                            // Student name
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .PaddingHorizontal(1)
                                .Text(student?.StudentName ?? string.Empty)
                                .FontSize(6.0f);

                            // Entry date
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(string.Empty);

                            // Exit date
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(string.Empty);

                            // Attendance
                            foreach (var day in activeDays)
                            {
                                string status = string.Empty;

                                if (student != null &&
                                    student.AttendanceByDay.TryGetValue(
                                        day.DayNumber,
                                        out var dayStatus))
                                {
                                    status = dayStatus;

                                    if (string.Equals(
                                        status,
                                        "A",
                                        StringComparison.OrdinalIgnoreCase))
                                    {
                                        status = "X";
                                    }
                                }

                                table.Cell()
                                    .Border(0.4f)
                                    .MinHeight(targetRowHeight)
                                    .AlignCenter()
                                    .AlignMiddle()
                                    .Text(status)
                                    .Bold();
                            }

                            // Total absences
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(
                                    student != null && student.TotalAbsences > 0
                                        ? student.TotalAbsences.ToString()
                                        : string.Empty);

                            // Total presences
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .Text(
                                    student != null && student.TotalPresences > 0
                                        ? student.TotalPresences.ToString()
                                        : string.Empty);

                            // Observation
                            table.Cell()
                                .Border(0.4f)
                                .MinHeight(targetRowHeight)
                                .AlignCenter()
                                .AlignMiddle()
                                .PaddingHorizontal(1)
                                .Text(student?.Observation ?? string.Empty);
                        }
                    });

                    // Bottom information
                    col.Item()
                        .PaddingTop(3)
                        .Column(bottom =>
                        {
                            // All three statistics on one line
                            bottom.Item()
                                .PaddingVertical(2)
                                .Row(row =>
                                {
                                    int totalAbsences =
                                        _model.Students?.Sum(s => s.TotalAbsences) ?? 0;

                                    row.RelativeItem()
                                        .Text(x =>
                                        {
                                            x.Span("Nombre d'absences : ")
                                                .Bold()
                                                .FontSize(5.5f);

                                            x.Span(totalAbsences.ToString())
                                                .Bold()
                                                .FontSize(5.5f);
                                        });

                                    row.RelativeItem()
                                        .AlignCenter()
                                        .Text(x =>
                                        {
                                            x.Span("Taux de présence : ")
                                                .Bold()
                                                .FontSize(5.5f);

                                            x.Span(_model.PresenceRate)
                                                .Bold()
                                                .FontSize(5.5f);
                                        });

                                    row.RelativeItem()
                                        .AlignRight()
                                        .Text(x =>
                                        {
                                            x.Span("Taux d'absence : ")
                                                .Bold()
                                                .FontSize(5.5f);

                                            x.Span(_model.AbsenceRate)
                                                .Bold()
                                                .FontSize(5.5f);
                                        });
                                });

                            // Signature section
                            bottom.Item()
                                .PaddingTop(12)
                                .Row(row =>
                                {
                                    // Teacher
                                    row.RelativeItem()
                                        .PaddingHorizontal(4)
                                        .Border(0.5f)
                                        .MinHeight(28)
                                        .Column(signature =>
                                        {
                                            signature.Item()
                                                .AlignCenter()
                                                .Text("Enseignant")
                                                .Bold()
                                                .FontSize(5.5f);

                                            signature.Item()
                                                .PaddingTop(14)
                                                .AlignCenter()
                                                .Text("Signature")
                                                .FontSize(4.5f);
                                        });

                                    // Director
                                    row.RelativeItem()
                                        .PaddingHorizontal(4)
                                        .Border(0.5f)
                                        .MinHeight(28)
                                        .Column(signature =>
                                        {
                                            signature.Item()
                                                .AlignCenter()
                                                .Text("Directeur")
                                                .Bold()
                                                .FontSize(5.5f);

                                            signature.Item()
                                                .PaddingTop(14)
                                                .AlignCenter()
                                                .Text("Signature")
                                                .FontSize(4.5f);
                                        });

                                    // Inspector
                                    row.RelativeItem()
                                        .PaddingHorizontal(4)
                                        .Border(0.5f)
                                        .MinHeight(28)
                                        .Column(signature =>
                                        {
                                            signature.Item()
                                                .AlignCenter()
                                                .Text("Inspecteur")
                                                .Bold()
                                                .FontSize(5.5f);

                                            signature.Item()
                                                .PaddingTop(14)
                                                .AlignCenter()
                                                .Text("Signature")
                                                .FontSize(4.5f);
                                        });
                                });
                        });
                });
        }

        private void ComposeFooter(IContainer container)
        {
            container
                .AlignRight()
                .Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
        }
    }

    #endregion
}
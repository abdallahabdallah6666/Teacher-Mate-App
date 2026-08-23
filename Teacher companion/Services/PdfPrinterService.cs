using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Teacher_companion.Documents; // Ensure AbsenceListPdfModel & AbsenceListPdfDocument are accessible here
using Teacher_companion.Pdf;
using Teacher_companion.Services.Pdf;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
    public class PdfPrinterService
    {
        static PdfPrinterService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        #region Absence / Attendance Register PDF Methods

        public string? GenerateAbsenceListPdfSilent(AbsenceListPdfModel model)
        {
            try
            {
                var document = new AbsenceListPdfDocument(model);

                string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "AbsenceRegisters");
                Directory.CreateDirectory(resourcesFolder);

                string safeMonth = string.IsNullOrWhiteSpace(model.MonthName) ? "Month" : model.MonthName.Replace(" ", "_");
                string fileName = $"AbsenceRegister_{safeMonth}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string filePath = Path.Combine(resourcesFolder, fileName);
                string tempFilePath = filePath + ".tmp";

                using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    document.GeneratePdf(fileStream);
                }

                ReplaceFileSafely(tempFilePath, filePath);

                return filePath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PdfPrinterService] Error generating absence list PDF: {ex.Message}");
                return null;
            }
        }

        public string? GenerateAndOpenAbsenceListPdf(AbsenceListPdfModel model)
        {
            string? filePath = GenerateAbsenceListPdfSilent(model);
            if (!string.IsNullOrEmpty(filePath))
            {
                OpenPdf(filePath);
            }
            return filePath;
        }

        #endregion

        #region Teaching Card PDF Methods

        public string? GeneratePdfSilent(
            TeachingCardModel card,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session,
            string? htmlContent = null)
        {
            if (!string.IsNullOrEmpty(htmlContent))
            {
                card.HtmlContent = htmlContent;
            }

            card.HtmlContent ??= string.Empty;

            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "TeachingCards");
            Directory.CreateDirectory(resourcesFolder);

            string fileName = $"Session_{card.SessionModelId}_Card_{card.Id}.pdf";
            string filePath = Path.Combine(resourcesFolder, fileName);
            string tempFilePath = filePath + ".tmp";

            try
            {
                var doc = new TeachingCardPdfDocument(card, teacher, school, level, sequence, section, session);

                using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    doc.GeneratePdf(fileStream);
                }

                ReplaceFileSafely(tempFilePath, filePath);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PdfPrinterService] Layout exception caught: {ex.Message}. Generating fallback PDF.");

                try
                {
                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        QuestPDF.Fluent.Document.Create(container =>
                        {
                            container.Page(page =>
                            {
                                page.Size(PageSizes.A4);
                                page.Margin(1.0f, Unit.Centimetre);
                                page.PageColor(Colors.White);
                                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial").FontColor(Colors.Grey.Darken3));

                                page.Header().Row(row =>
                                {
                                    row.RelativeItem().Column(col =>
                                    {
                                        col.Item().Text($"{school} - {level}").Bold().FontSize(11);
                                        col.Item().Text($"{sequence} > {section} > {session}").Italic().FontSize(9);
                                    });
                                    row.ConstantItem(150).AlignRight().Text($"Teacher: {teacher}").FontSize(9);
                                });

                                page.Content().PaddingVertical(10).Column(col =>
                                {
                                    col.Spacing(10);
                                    col.Item().Text("Layout Warning").Bold().FontColor(Colors.Red.Medium).FontSize(12);
                                    col.Item().Text("The customized layout exceeded standard page constraints or contained unsupported tags. Displaying raw text preview:").Italic();
                                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                                    col.Item().Text(string.IsNullOrWhiteSpace(card.HtmlContent) ? "No content available." : card.HtmlContent);
                                });

                                page.Footer().AlignRight().Text(x =>
                                {
                                    x.Span("Page ");
                                    x.CurrentPageNumber();
                                    x.Span(" of ");
                                    x.TotalPages();
                                });
                            });
                        }).GeneratePdf(fileStream);
                    }

                    ReplaceFileSafely(tempFilePath, filePath);
                }
                catch (Exception fallbackEx)
                {
                    Debug.WriteLine($"[PdfPrinterService] Fallback PDF generation failed completely: {fallbackEx.Message}");
                    CleanupTempFile(tempFilePath);
                    return null;
                }
            }

            return filePath;
        }

        public string? GenerateAndOpenPdf(
            TeachingCardModel card,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session,
            string? htmlContent = null)
        {
            string? filePath = GeneratePdfSilent(card, teacher, school, level, sequence, section, session, htmlContent);
            if (!string.IsNullOrEmpty(filePath))
            {
                OpenPdf(filePath);
            }
            return filePath;
        }

        #endregion

        #region Worksheet PDF Methods

        public string? GenerateWorksheetPdfSilent(
            WorksheetModel worksheet,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            try
            {
                var document = new WorksheetPdfDocument(worksheet, school);

                string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Worksheets");
                Directory.CreateDirectory(resourcesFolder);

                string fileName = $"Session_{worksheet.SessionModelId}_Worksheet_{worksheet.Id}.pdf";
                string filePath = Path.Combine(resourcesFolder, fileName);
                string tempFilePath = filePath + ".tmp";

                using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    document.GeneratePdf(fileStream);
                }

                ReplaceFileSafely(tempFilePath, filePath);

                return filePath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PdfPrinterService] Error generating worksheet PDF: {ex.Message}");
                return null;
            }
        }

        public string? GenerateAndOpenWorksheetPdf(
            WorksheetModel worksheet,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            string? filePath = GenerateWorksheetPdfSilent(worksheet, teacher, school, level, sequence, section, session);
            if (!string.IsNullOrEmpty(filePath))
            {
                OpenPdf(filePath);
            }
            return filePath;
        }

        #endregion

        #region Planning Schedule PDF Methods

        public string? GeneratePlanningPdfSilent(
            IEnumerable<FinalScheduleSlot> scheduleSlots,
            string teacher,
            string school,
            string academicYear,
            string title = "Weekly Schedule")
        {
            try
            {
                var document = new PlanningPdfDocument(title, teacher, school, academicYear, scheduleSlots);

                string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Plannings");
                Directory.CreateDirectory(resourcesFolder);

                string fileName = $"Weekly_Schedule_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string filePath = Path.Combine(resourcesFolder, fileName);
                string tempFilePath = filePath + ".tmp";

                using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    document.GeneratePdf(fileStream);
                }

                ReplaceFileSafely(tempFilePath, filePath);

                return filePath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PdfPrinterService] Error generating schedule planning PDF: {ex.Message}");
                return null;
            }
        }

        public string? GenerateAndOpenPlanningPdf(
            IEnumerable<FinalScheduleSlot> scheduleSlots,
            string teacher,
            string school,
            string academicYear,
            string title = "Weekly Schedule")
        {
            string? filePath = GeneratePlanningPdfSilent(scheduleSlots, teacher, school, academicYear, title);
            if (!string.IsNullOrEmpty(filePath))
            {
                OpenPdf(filePath);
            }
            return filePath;
        }

        #endregion

        #region System Helpers

        public void OpenPdf(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = filePath,
                        UseShellExecute = true
                    }
                };
                process.Start();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PdfPrinterService] Error launching PDF viewer: {ex.Message}");
            }
        }

        private static void ReplaceFileSafely(string tempFilePath, string destinationFilePath)
        {
            if (File.Exists(destinationFilePath))
            {
                File.Delete(destinationFilePath);
            }
            File.Move(tempFilePath, destinationFilePath);
        }

        private static void CleanupTempFile(string tempFilePath)
        {
            if (File.Exists(tempFilePath))
            {
                try { File.Delete(tempFilePath); } catch { }
            }
        }

        #endregion
    }
}
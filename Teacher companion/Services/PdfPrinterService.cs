using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.IO;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
    public class PdfPrinterService
    {
        static PdfPrinterService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        /// <summary>
        /// Silently generates the teaching card PDF directly inside the app's internal resources folder.
        /// </summary>
        public string GeneratePdfSilent(
            TeachingCardModel card,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            var doc = new Pdf.TeachingCardPdfDocument(card, teacher, school, level, sequence, section, session);

            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "TeachingCards");
            Directory.CreateDirectory(resourcesFolder);

            string fileName = $"Session_{card.SessionModelId}_Card_{card.Id}.pdf";
            string filePath = Path.Combine(resourcesFolder, fileName);

            doc.GeneratePdf(filePath);
            return filePath;
        }

        /// <summary>
        /// Silently generates the worksheet PDF directly inside the app's internal resources folder.
        /// </summary>
        public string GenerateWorksheetPdfSilent(
            WorksheetModel worksheet,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            var document = new Teacher_companion.Pdf.WorksheetPdfDocument(worksheet, school);

            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Worksheets");
            Directory.CreateDirectory(resourcesFolder);

            string fileName = $"Session_{worksheet.SessionModelId}_Worksheet_{worksheet.Id}.pdf";
            string filePath = Path.Combine(resourcesFolder, fileName);

            // Direct IDocument execution without wrapping in Document.Create
            document.GeneratePdf(filePath);

            return filePath;
        }

        /// <summary>
        /// Generates the teaching card PDF and opens it in default viewer.
        /// </summary>
        public string GenerateAndOpenPdf(
            TeachingCardModel card,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            string filePath = GeneratePdfSilent(card, teacher, school, level, sequence, section, session);
            OpenPdf(filePath);
            return filePath;
        }

        /// <summary>
        /// Generates the worksheet PDF and opens it in default viewer.
        /// </summary>
        public string GenerateAndOpenWorksheetPdf(
            WorksheetModel worksheet,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            string filePath = GenerateWorksheetPdfSilent(worksheet, teacher, school, level, sequence, section, session);
            OpenPdf(filePath);
            return filePath;
        }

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
    }
}
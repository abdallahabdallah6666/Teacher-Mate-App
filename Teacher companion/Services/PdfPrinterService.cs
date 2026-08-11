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
		/// Silently generates the PDF file directly inside the app's internal resources folder.
		/// Returns the absolute path of the generated PDF.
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

			// Path: [AppDirectory]/Resources/TeachingCards/
			string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "TeachingCards");
			Directory.CreateDirectory(resourcesFolder);

			// Consistent naming format using Session ID to easily retrieve in LessonsView
			string fileName = $"Session_{card.SessionModelId}_Card_{card.Id}.pdf";
			string filePath = Path.Combine(resourcesFolder, fileName);

			// Generate and save to disk silently
			doc.GeneratePdf(filePath);

			return filePath;
		}

        public string GenerateWorksheetPdfSilent(
			WorksheetModel worksheet,
			string teacher,
			string school,
			string level,
			string sequence,
			string section,
			string session)
        {
            // 1. Instantiate your document class passing the model and school name
            var document = new Teacher_companion.Pdf.WorksheetPdfDocument(worksheet, school);

            // 2. Path: [AppDirectory]/Resources/Worksheets/
            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Worksheets");
            Directory.CreateDirectory(resourcesFolder);

            // 3. Consistent naming format using Session ID and Worksheet ID
            string fileName = $"Session_{worksheet.SessionModelId}_Worksheet_{worksheet.Id}.pdf";
            string filePath = Path.Combine(resourcesFolder, fileName);

            // 4. Generate and save to disk silently using QuestPDF's Document.Create pipeline
            Document.Create(container =>
            {
                document.Compose(container);
            })
            .GeneratePdf(filePath);

            return filePath;
        }

        /// <summary>
        /// Generates the PDF and opens it in default viewer for manual printing.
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

		public void OpenPdf(string filePath)
		{
			if (!File.Exists(filePath)) return;

			try
			{
				var p = new Process
				{
					StartInfo = new ProcessStartInfo
					{
						FileName = filePath,
						UseShellExecute = true
					}
				};
				p.Start();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Error launching PDF: {ex.Message}");
			}
		}
	}
}
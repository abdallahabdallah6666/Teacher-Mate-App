using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Teacher_companion.Documents;
using Teacher_companion.Services.Pdf;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public class PdfPrinterService
	{
		private readonly IErrorOverlayService _errorOverlayService;

		static PdfPrinterService()
		{
			QuestPDF.Settings.License = LicenseType.Community;
		}

		public PdfPrinterService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		#region Absence / Attendance Register PDF Methods

		public string? GenerateAbsenceListPdfSilent(AbsenceListPdfModel model)
		{
			string safeMonth = string.IsNullOrWhiteSpace(model.MonthName) ? "Month" : model.MonthName.Replace(" ", "_");
			string fileName = $"AbsenceRegister_{safeMonth}_{DateTime.Now:yyyyMMdd_HHmmss}";

			// Map to centralized Reports directory using PathService
			string targetPath = App.PathService.GetUserExportPath(ExportCategory.Report, fileName, "pdf");
			string? directoryPath = Path.GetDirectoryName(targetPath);

			if (string.IsNullOrEmpty(directoryPath)) return null;

			return GeneratePdfInternal(
				directoryPath,
				Path.GetFileName(targetPath),
				stream =>
				{
					var document = new AbsenceListPdfDocument(model);
					document.GeneratePdf(stream);
				},
				"Could not generate the absence register PDF.");
		}

		public async Task<string?> GenerateAbsenceListPdfSilentAsync(AbsenceListPdfModel model)
		{
			return await Task.Run(() => GenerateAbsenceListPdfSilent(model)).ConfigureAwait(false);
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

		public async Task<string?> GenerateAndOpenAbsenceListPdfAsync(AbsenceListPdfModel model)
		{
			string? filePath = await GenerateAbsenceListPdfSilentAsync(model).ConfigureAwait(false);
			if (!string.IsNullOrEmpty(filePath))
			{
				OpenPdf(filePath);
			}
			return filePath;
		}

		#endregion

		#region Marks Entry / Student Marks PDF Methods

		public string? GenerateMarksEntryPdfSilent(MarksEntryPdfModel model)
		{
			string safeClass = string.IsNullOrWhiteSpace(model.ClassName) ? "Class" : model.ClassName.Replace(" ", "_");
			string fileName = $"MarksEntry_{safeClass}_Semester{model.Semester}_{DateTime.Now:yyyyMMdd_HHmmss}";

			// Map to centralized Reports directory using PathService
			string targetPath = App.PathService.GetUserExportPath(ExportCategory.Report, fileName, "pdf");
			string? directoryPath = Path.GetDirectoryName(targetPath);

			if (string.IsNullOrEmpty(directoryPath)) return null;

			return GeneratePdfInternal(
				directoryPath,
				Path.GetFileName(targetPath),
				stream =>
				{
					var document = new MarksEntryPdfDocument(model);
					document.GeneratePdf(stream);
				},
				"Could not generate the marks entry PDF.");
		}

		public async Task<string?> GenerateMarksEntryPdfSilentAsync(MarksEntryPdfModel model)
		{
			return await Task.Run(() => GenerateMarksEntryPdfSilent(model)).ConfigureAwait(false);
		}

		public string? GenerateAndOpenMarksEntryPdf(MarksEntryPdfModel model)
		{
			string? filePath = GenerateMarksEntryPdfSilent(model);
			if (!string.IsNullOrEmpty(filePath))
			{
				OpenPdf(filePath);
			}
			return filePath;
		}

		public async Task<string?> GenerateAndOpenMarksEntryPdfAsync(MarksEntryPdfModel model)
		{
			string? filePath = await GenerateMarksEntryPdfSilentAsync(model).ConfigureAwait(false);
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
			string fileName = $"Weekly_Schedule_{DateTime.Now:yyyyMMdd_HHmmss}";

			// Map to centralized Reports/Media directory using PathService
			string targetPath = App.PathService.GetUserExportPath(ExportCategory.Report, fileName, "pdf");
			string? directoryPath = Path.GetDirectoryName(targetPath);

			if (string.IsNullOrEmpty(directoryPath)) return null;

			return GeneratePdfInternal(
				directoryPath,
				Path.GetFileName(targetPath),
				stream =>
				{
					var document = new PlanningPdfDocument(title, teacher, school, academicYear, scheduleSlots);
					document.GeneratePdf(stream);
				},
				"Could not generate the weekly schedule PDF.");
		}

		public async Task<string?> GeneratePlanningPdfSilentAsync(
			IEnumerable<FinalScheduleSlot> scheduleSlots,
			string teacher,
			string school,
			string academicYear,
			string title = "Weekly Schedule")
		{
			return await Task.Run(() => GeneratePlanningPdfSilent(scheduleSlots, teacher, school, academicYear, title)).ConfigureAwait(false);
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

		public async Task<string?> GenerateAndOpenPlanningPdfAsync(
			IEnumerable<FinalScheduleSlot> scheduleSlots,
			string teacher,
			string school,
			string academicYear,
			string title = "Weekly Schedule")
		{
			string? filePath = await GeneratePlanningPdfSilentAsync(scheduleSlots, teacher, school, academicYear, title).ConfigureAwait(false);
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
				_errorOverlayService.ShowNotice(
					"Could not open the generated PDF in your default viewer.",
					details: ex.ToString(),
					title: "PDF Viewer Error");
			}
		}

		private string? GeneratePdfInternal(
			string directoryPath,
			string fileName,
			Action<Stream> generateAction,
			string failureMessage)
		{
			string tempFilePath = string.Empty;
			try
			{
				Directory.CreateDirectory(directoryPath);

				string destinationPath = Path.Combine(directoryPath, fileName);
				tempFilePath = destinationPath + ".tmp";

				using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
				{
					generateAction(fileStream);
				}

				ReplaceFileSafely(tempFilePath, destinationPath);
				return destinationPath;
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PdfPrinterService] Error generating PDF ({fileName}): {ex.Message}");
				CleanupTempFile(tempFilePath);
				_errorOverlayService.ShowNotice(
					failureMessage,
					details: ex.ToString(),
					title: "PDF Export Error");
				return null;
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
			if (!string.IsNullOrEmpty(tempFilePath) && File.Exists(tempFilePath))
			{
				try { File.Delete(tempFilePath); } catch { }
			}
		}

		#endregion
	}
}
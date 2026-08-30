using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Teacher_companion.Documents;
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
            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "AbsenceRegisters");
            string safeMonth = string.IsNullOrWhiteSpace(model.MonthName) ? "Month" : model.MonthName.Replace(" ", "_");
            string fileName = $"AbsenceRegister_{safeMonth}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return GeneratePdfInternal(resourcesFolder, fileName, stream =>
            {
                var document = new AbsenceListPdfDocument(model);
                document.GeneratePdf(stream);
            });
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
            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "MarksEntries");
            string safeClass = string.IsNullOrWhiteSpace(model.ClassName) ? "Class" : model.ClassName.Replace(" ", "_");
            string fileName = $"MarksEntry_{safeClass}_Semester{model.Semester}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return GeneratePdfInternal(resourcesFolder, fileName, stream =>
            {
                var document = new MarksEntryPdfDocument(model);
                document.GeneratePdf(stream);
            });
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
            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Worksheets");
            string fileName = $"Session_{worksheet.SessionModelId}_Worksheet_{worksheet.Id}.pdf";

            return GeneratePdfInternal(resourcesFolder, fileName, stream =>
            {
                var document = new WorksheetPdfDocument(worksheet, school);
                document.GeneratePdf(stream);
            });
        }

        public async Task<string?> GenerateWorksheetPdfSilentAsync(
            WorksheetModel worksheet,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            return await Task.Run(() => GenerateWorksheetPdfSilent(worksheet, teacher, school, level, sequence, section, session)).ConfigureAwait(false);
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

        public async Task<string?> GenerateAndOpenWorksheetPdfAsync(
            WorksheetModel worksheet,
            string teacher,
            string school,
            string level,
            string sequence,
            string section,
            string session)
        {
            string? filePath = await GenerateWorksheetPdfSilentAsync(worksheet, teacher, school, level, sequence, section, session).ConfigureAwait(false);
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
            string resourcesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Plannings");
            string fileName = $"Weekly_Schedule_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return GeneratePdfInternal(resourcesFolder, fileName, stream =>
            {
                var document = new PlanningPdfDocument(title, teacher, school, academicYear, scheduleSlots);
                document.GeneratePdf(stream);
            });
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
            }
        }

        private static string? GeneratePdfInternal(string directoryPath, string fileName, Action<Stream> generateAction)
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
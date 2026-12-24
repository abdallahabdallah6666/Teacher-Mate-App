using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ClosedXML.Excel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Documents;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class MarksEntryViewModel : ViewModelBase
	{
		#region Fields & Dependencies

		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
		private readonly int _classroomId;
		private readonly PdfPrinterService _pdfPrinterService = new();
		private readonly Dictionary<(int PupilId, int TermIndex), GhostMarkEntryState> _ghostCache = new();

		#endregion

		#region Properties & Observable Fields

		public ObservableCollection<PupilModel> PupilRoster { get; } = new();

		public ObservableCollection<string> Observations { get; } = new()
		{
			"Excellent",
			"Very good",
			"Good",
			"Average",
			"Bad"
		};

		[ObservableProperty]
		private PupilModel? _selectedPupil;

		[ObservableProperty]
		private bool _isExitPromptVisible = false;

		[ObservableProperty]
		private int _selectedSemesterIndex = 0;

		[ObservableProperty]
		private decimal? _readingAndSongsMark;

		[ObservableProperty]
		private decimal? _writtenExpressionMark;

		[ObservableProperty]
		private decimal? _oralInteractionMark;

		[ObservableProperty]
		private decimal? _examMark;

		[ObservableProperty]
		private string? _selectedObservation;

		#endregion

		#region Constructor

		public MarksEntryViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
			_classroomId = App.ClassData.SelectedClassroomId;

			LoadClassRosterFromDb();

			if (PupilRoster.Count > 0)
			{
				SelectedPupil = PupilRoster[0];
			}
		}

		#endregion

		#region Data Loading Methods

		private void LoadClassRosterFromDb()
		{
			try
			{
				using var db = App.CreateDbContext();
				var pupils = db.Pupils
					.AsNoTracking()
					.Where(p => p.ClassId == _classroomId)
					.OrderBy(p => p.LastName)
					.ThenBy(p => p.FirstName)
					.ToList();

				PupilRoster.Clear();
				foreach (var pupil in pupils)
				{
					PupilRoster.Add(pupil);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MarksEntryViewModel] Roster load failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not load the class roster from the database.",
					details: ex.ToString(),
					title: "Roster Load Error");
			}
		}

		#endregion

		#region Property Change Handlers

		partial void OnSelectedPupilChanging(PupilModel? oldValue, PupilModel? newValue)
		{
			if (oldValue != null)
			{
				SaveActiveFieldsToGhostCache(oldValue.Id, SelectedSemesterIndex);
			}
		}

		partial void OnSelectedPupilChanged(PupilModel? oldValue, PupilModel? newValue)
		{
			if (newValue != null)
			{
				LoadTargetEntryFromGhostOrDb(newValue.Id, SelectedSemesterIndex);
			}
		}

		partial void OnSelectedSemesterIndexChanging(int oldValue, int newValue)
		{
			if (SelectedPupil != null)
			{
				SaveActiveFieldsToGhostCache(SelectedPupil.Id, oldValue);
			}
		}

		partial void OnSelectedSemesterIndexChanged(int oldValue, int newValue)
		{
			if (SelectedPupil != null)
			{
				LoadTargetEntryFromGhostOrDb(SelectedPupil.Id, newValue);
			}
		}

		#endregion

		#region Cache Management

		private void SaveActiveFieldsToGhostCache(int pupilId, int termIndex)
		{
			var state = new GhostMarkEntryState
			{
				ReadingMark = ReadingAndSongsMark,
				WrittenMark = WrittenExpressionMark,
				OralMark = OralInteractionMark,
				ExamMark = ExamMark,
				SelectedObservation = SelectedObservation
			};

			_ghostCache[(pupilId, termIndex)] = state;
		}

		private void LoadTargetEntryFromGhostOrDb(int pupilId, int termIndex)
		{
			if (_ghostCache.TryGetValue((pupilId, termIndex), out var cachedState))
			{
				ReadingAndSongsMark = cachedState.ReadingMark;
				WrittenExpressionMark = cachedState.WrittenMark;
				OralInteractionMark = cachedState.OralMark;
				ExamMark = cachedState.ExamMark;
				SelectedObservation = cachedState.SelectedObservation;
			}
			else
			{
				int databaseSemester = termIndex + 1;

				try
				{
					using var db = App.CreateDbContext();
					var existingDbMark = db.StudentMarks
						.AsNoTracking()
						.FirstOrDefault(m => m.PupilID == pupilId && m.Semester == databaseSemester);

					if (existingDbMark != null)
					{
						ReadingAndSongsMark = existingDbMark.ReadingAndSongsMark.HasValue
							? (decimal?)existingDbMark.ReadingAndSongsMark.Value
							: null;

						WrittenExpressionMark = existingDbMark.WrittenExpressionMark.HasValue
							? (decimal?)existingDbMark.WrittenExpressionMark.Value
							: null;

						OralInteractionMark = existingDbMark.OralInteractionMark.HasValue
							? (decimal?)existingDbMark.OralInteractionMark.Value
							: null;

						ExamMark = existingDbMark.ExamMark.HasValue
							? (decimal?)existingDbMark.ExamMark.Value
							: null;

						SelectedObservation = existingDbMark.SelectedObservation;
					}
					else
					{
						ReadingAndSongsMark = null;
						WrittenExpressionMark = null;
						OralInteractionMark = null;
						ExamMark = null;
						SelectedObservation = null;
					}
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[MarksEntryViewModel] Load mark failed: {ex.Message}");
					_errorOverlayService.ShowNotice(
						"Could not load saved marks for the selected pupil.",
						details: ex.ToString(),
						title: "Marks Load Error");
				}
			}
		}

		#endregion

		#region Commands - Documents & Export

		[RelayCommand]
		private async Task PrintPdfAsync()
		{
			if (SelectedPupil != null)
			{
				SaveActiveFieldsToGhostCache(SelectedPupil.Id, SelectedSemesterIndex);
			}

			try
			{
				int targetTermIndex = SelectedSemesterIndex;
				int databaseSemester = targetTermIndex + 1;
				int startYear = DateTime.Now.Month >= 9 ? DateTime.Now.Year : DateTime.Now.Year - 1;
				string currentAcademicYear = $"{startYear}/{startYear + 1}";

				List<PupilModel> rosterSnapshot = PupilRoster.ToList();
				Dictionary<(int PupilId, int TermIndex), GhostMarkEntryState> cacheSnapshot =
					_ghostCache.ToDictionary(k => k.Key, v => v.Value);

				List<StudentMarks> dbMarks = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						var pupilIds = rosterSnapshot.Select(p => p.Id).ToList();
						dbMarks = await RunDbAsync(async db =>
							await db.StudentMarks
								.AsNoTracking()
								.Where(m => pupilIds.Contains(m.PupilID) && m.Semester == databaseSemester)
								.ToListAsync());
					},
					userMessage: "Could not read student marks from the database for PDF export.");

				if (!loaded)
					return;

				var dbMarksByPupil = dbMarks.ToDictionary(m => m.PupilID);

				var printItems = rosterSnapshot.Select(pupil =>
				{
					StudentMarks marks;

					if (cacheSnapshot.TryGetValue((pupil.Id, targetTermIndex), out var cachedRecord))
					{
						marks = new StudentMarks
						{
							PupilID = pupil.Id,
							Semester = databaseSemester,
							AcademicYear = currentAcademicYear,
							ReadingAndSongsMark = (double?)cachedRecord.ReadingMark,
							WrittenExpressionMark = (double?)cachedRecord.WrittenMark,
							OralInteractionMark = (double?)cachedRecord.OralMark,
							ExamMark = (double?)cachedRecord.ExamMark,
							SelectedObservation = cachedRecord.SelectedObservation
						};
					}
					else if (dbMarksByPupil.TryGetValue(pupil.Id, out var existing))
					{
						marks = existing;
					}
					else
					{
						marks = new StudentMarks
						{
							PupilID = pupil.Id,
							Semester = databaseSemester,
							AcademicYear = currentAcademicYear
						};
					}

					return new StudentMarkPrintItem
					{
						StudentFullName = $"{pupil.LastName} {pupil.FirstName}".Trim(),
						MarksData = marks
					};
				}).ToList();

				var pdfModel = new MarksEntryPdfModel
				{
					ClassName = App.ClassData?.FullClassroomDisplayLabel ?? "Class",
					Semester = databaseSemester,
					AcademicYear = currentAcademicYear,
					TeacherName = App.AccountService?.FullName ?? string.Empty,
					SchoolName = App.AccountService?.Schools?.FirstOrDefault() ?? string.Empty,
					StudentMarksList = printItems
				};

				string? generatedPath = await _pdfPrinterService.GenerateAndOpenMarksEntryPdfAsync(pdfModel);

				if (string.IsNullOrEmpty(generatedPath))
				{
					Debug.WriteLine("[MarksEntryViewModel] PDF generation returned a null or empty file path.");
					_errorOverlayService.ShowNotice(
						"PDF generation did not produce an output file.",
						title: "PDF Export Notice");
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[MarksEntryViewModel] Failed to print PDF: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not generate or open the marks PDF.",
					details: ex.ToString(),
					title: "PDF Export Error");
			}
		}

		[RelayCommand]
		private async Task FillExcelListAsync()
		{
			try
			{
				// 1. Resolve active window & native Avalonia StorageProvider
				IStorageProvider? storageProvider = null;

				if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
				{
					var activeWindow = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
					storageProvider = activeWindow?.StorageProvider;
				}

				if (storageProvider == null)
				{
					Debug.WriteLine("[FillExcelList] Unable to locate valid StorageProvider.");
					_errorOverlayService.ShowNotice(
						"Could not open the file picker because no active window was found.",
						title: "Excel Export Notice");
					return;
				}

				// 2. Launch native OS file picker for .xlsx
				var fileResults = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
				{
					Title = "Select Ministerial Excel Template",
					AllowMultiple = false,
					FileTypeFilter = new[]
					{
						new FilePickerFileType("Excel Workbooks (*.xlsx)")
						{
							Patterns = new[] { "*.xlsx" }
						}
					}
				});

				var selectedFile = fileResults.FirstOrDefault();
				if (selectedFile == null) return;

				string inputFilePath = selectedFile.Path.LocalPath;

				if (PupilRoster.Count == 0)
				{
					Debug.WriteLine("[FillExcelList] No class or pupils available to export.");
					_errorOverlayService.ShowNotice(
						"There are no pupils in the current roster to export.",
						title: "Excel Export Notice");
					return;
				}

				// 3. Extract raw display label and parse target parameters
				string rawDisplayLabel = App.ClassData?.FullClassroomDisplayLabel ?? string.Empty;
				var (targetGrade, targetGroupNumber) = ParseClassroomDisplayLabel(rawDisplayLabel);

				// 4. Ensure active unsaved UI inputs are flushed to ghost cache
				if (SelectedPupil != null)
				{
					SaveActiveFieldsToGhostCache(SelectedPupil.Id, SelectedSemesterIndex);
				}

				int targetTermIndex = SelectedSemesterIndex;
				int databaseSemester = targetTermIndex + 1;
				var classRosterList = PupilRoster.ToList();
				var cacheSnapshot = _ghostCache.ToDictionary(k => k.Key, v => v.Value);

				List<StudentMarks> dbMarks = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						var pupilIds = classRosterList.Select(p => p.Id).ToList();
						dbMarks = await RunDbAsync(async db =>
							await db.StudentMarks
								.AsNoTracking()
								.Where(m => pupilIds.Contains(m.PupilID) && m.Semester == databaseSemester)
								.ToListAsync());
					},
					userMessage: "Could not read student marks from the database for Excel export.");

				if (!loaded)
					return;

				var dbMarksByPupil = dbMarks.ToDictionary(m => m.PupilID);

				using var workbook = new XLWorkbook(inputFilePath);
				IXLWorksheet? foundSheet = null;

				// 5. Locate target worksheet by checking metadata header in Cell A5
				foreach (var sheet in workbook.Worksheets)
				{
					if (sheet.Name.Equals("Worksheet", StringComparison.OrdinalIgnoreCase)) continue;

					string headerMetadata = sheet.Cell(5, 1).GetString(); // Cell A5

					if (headerMetadata.Contains(targetGrade) &&
						headerMetadata.Contains($"الفوج التربوي : {targetGrade}") &&
						headerMetadata.Contains($"{targetGroupNumber} مادة : اللغة الإنجليزية"))
					{
						foundSheet = sheet;
						break;
					}
				}

				// Fallback: Default to first non-Worksheet metadata tab
				foundSheet ??= workbook.Worksheets.FirstOrDefault(s => !s.Name.Equals("Worksheet", StringComparison.OrdinalIgnoreCase));

				if (foundSheet is not IXLWorksheet targetSheet)
				{
					Debug.WriteLine("[FillExcelList] Could not map target classroom to any sheet in template.");
					_errorOverlayService.ShowNotice(
						"Could not match the current classroom to any worksheet in the selected Excel template.",
						title: "Excel Mapping Notice");
					return;
				}

				// 6. Iterate student records starting at Row 8
				int currentRow = 8;
				int mappedCount = 0;

				while (!targetSheet.Cell(currentRow, 1).IsEmpty())
				{
					string excelFamilyName = targetSheet.Cell(currentRow, 2).GetString().Trim(); // Col B: اللقب
					string excelName = targetSheet.Cell(currentRow, 3).GetString().Trim();        // Col C: الاسم

					DateTime? excelBirthDate = null;
					var dateCell = targetSheet.Cell(currentRow, 4);
					if (dateCell.DataType == XLDataType.DateTime)
					{
						excelBirthDate = dateCell.GetDateTime();
					}
					else if (DateTime.TryParse(dateCell.GetString(), out var parsedDate))
					{
						excelBirthDate = parsedDate;
					}

					// --- Multi-Tier Student Resolution via Matching Engine ---
					PupilModel? matchedPupil = PupilMatchingService.ResolveStudentMatch(
						excelFamilyName,
						excelName,
						excelBirthDate,
						classRosterList);

					// Write marks if resolution matched a pupil
					if (matchedPupil != null)
					{
						GhostMarkEntryState? state = null;

						if (cacheSnapshot.TryGetValue((matchedPupil.Id, targetTermIndex), out var cachedState))
						{
							state = cachedState;
						}
						else if (dbMarksByPupil.TryGetValue(matchedPupil.Id, out var dbMark))
						{
							state = new GhostMarkEntryState
							{
								ReadingMark = dbMark.ReadingAndSongsMark.HasValue ? (decimal?)dbMark.ReadingAndSongsMark.Value : null,
								WrittenMark = dbMark.WrittenExpressionMark.HasValue ? (decimal?)dbMark.WrittenExpressionMark.Value : null,
								OralMark = dbMark.OralInteractionMark.HasValue ? (decimal?)dbMark.OralInteractionMark.Value : null,
								ExamMark = dbMark.ExamMark.HasValue ? (decimal?)dbMark.ExamMark.Value : null,
								SelectedObservation = dbMark.SelectedObservation
							};
						}

						if (state != null)
						{
							if (state.OralMark.HasValue)
								targetSheet.Cell(currentRow, 5).Value = (double)state.OralMark.Value;     // Col E: 01 Oral
							if (state.ReadingMark.HasValue)
								targetSheet.Cell(currentRow, 6).Value = (double)state.ReadingMark.Value;  // Col F: 02 Reading
							if (state.WrittenMark.HasValue)
								targetSheet.Cell(currentRow, 7).Value = (double)state.WrittenMark.Value;  // Col G: 04 Written
							if (state.ExamMark.HasValue)
								targetSheet.Cell(currentRow, 8).Value = (double)state.ExamMark.Value;     // Col H: 09 Exam
							if (!string.IsNullOrWhiteSpace(state.SelectedObservation))
								targetSheet.Cell(currentRow, 9).Value = state.SelectedObservation;        // Col I: obs

							mappedCount++;
						}
					}

					currentRow++;
				}

				// 7. Save output file using centralized App.PathService
				string baseFileName = $"{Path.GetFileNameWithoutExtension(inputFilePath)}_Filled";
				string savePath = App.PathService.GetUserExportPath(ExportCategory.Report, baseFileName, "xlsx");

				workbook.SaveAs(savePath);
				Debug.WriteLine($"[FillExcelList] Successfully populated {mappedCount} students into '{savePath}'.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[FillExcelList ERROR] Failed to populate Excel document: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not populate the ministerial Excel workbook.",
					details: ex.ToString(),
					title: "Excel Export Error");
			}
		}

		#endregion

		#region Commands - Lifecycle & Navigation

		[RelayCommand]
		private void GoBack()
		{
			IsExitPromptVisible = true;
		}

		[RelayCommand]
		private async Task ConfirmSaveAndQuitAsync()
		{
			if (SelectedPupil != null)
			{
				SaveActiveFieldsToGhostCache(SelectedPupil.Id, SelectedSemesterIndex);
			}

			try
			{
				int startYear = DateTime.Now.Month >= 9 ? DateTime.Now.Year : DateTime.Now.Year - 1;
				string currentAcademicYear = $"{startYear}-{startYear + 1}";
				var cacheSnapshot = _ghostCache.ToDictionary(k => k.Key, v => v.Value);

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							foreach (var entry in cacheSnapshot)
							{
								int pupilId = entry.Key.PupilId;
								int databaseSemester = entry.Key.TermIndex + 1;
								GhostMarkEntryState cachedRecord = entry.Value;

								var dbMarkRecord = await db.StudentMarks
									.FirstOrDefaultAsync(m => m.PupilID == pupilId && m.Semester == databaseSemester);

								if (dbMarkRecord == null)
								{
									dbMarkRecord = new StudentMarks
									{
										PupilID = pupilId,
										Semester = databaseSemester,
										AcademicYear = currentAcademicYear
									};

									db.StudentMarks.Add(dbMarkRecord);
								}

								dbMarkRecord.ReadingAndSongsMark = (double?)cachedRecord.ReadingMark;
								dbMarkRecord.WrittenExpressionMark = (double?)cachedRecord.WrittenMark;
								dbMarkRecord.OralInteractionMark = (double?)cachedRecord.OralMark;
								dbMarkRecord.ExamMark = (double?)cachedRecord.ExamMark;
								dbMarkRecord.SelectedObservation = cachedRecord.SelectedObservation;
							}

							await db.SaveChangesAsync();
						});
					},
					userMessage: "Could not save marks to the database.");

				if (!saved)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					IsExitPromptVisible = false;
					TerminateView();
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[DB TRANSACTION ERROR] Commit phase failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while saving student marks.",
					details: ex.ToString(),
					title: "Save Failed");
			}
		}

		[RelayCommand]
		private void DiscardChangesAndQuit()
		{
			_ghostCache.Clear();
			IsExitPromptVisible = false;
			TerminateView();
		}

		[RelayCommand]
		private void CancelExitPrompt()
		{
			IsExitPromptVisible = false;
		}

		private void TerminateView()
		{
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		#endregion

		#region Helper methods

		public static (string ArabicGrade, int GroupNumber) ParseClassroomDisplayLabel(string displayLabel)
		{
			// Default fallback values
			string arabicGrade = string.Empty;
			int groupNumber = 1;

			if (string.IsNullOrWhiteSpace(displayLabel))
				return (arabicGrade, groupNumber);

			// 1. Convert Grade Number -> Arabic Text
			if (displayLabel.Contains("3"))
				arabicGrade = "ثالثة";
			else if (displayLabel.Contains("4"))
				arabicGrade = "رابعة";
			else if (displayLabel.Contains("5"))
				arabicGrade = "خامسة";

			// 2. Convert Letter Group (A, B, C...) or Number -> Integer Group (1, 2, 3...)
			var parts = displayLabel.Split(new[] { '-', ' ' }, StringSplitOptions.RemoveEmptyEntries);
			string lastPart = parts.LastOrDefault()?.Trim().ToUpperInvariant() ?? "A";

			if (char.IsLetter(lastPart[0]))
			{
				// 'A' -> 1, 'B' -> 2, 'C' -> 3, etc.
				groupNumber = lastPart[0] - 'A' + 1;
			}
			else if (int.TryParse(lastPart, out int parsedNum))
			{
				groupNumber = parsedNum;
			}

			return (arabicGrade, groupNumber);
		}

		#endregion
	}

	#region Supporting State Models

	public class GhostMarkEntryState
	{
		public decimal? ReadingMark { get; set; }
		public decimal? WrittenMark { get; set; }
		public decimal? OralMark { get; set; }
		public decimal? ExamMark { get; set; }
		public string? SelectedObservation { get; set; }
	}

	#endregion
}
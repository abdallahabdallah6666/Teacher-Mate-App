using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.ViewModels
{
	public partial class ExamCreatorViewModel : ObservableObject
	{
		private readonly IWindowService _windowService;

		// --- Core State Properties ---
		[ObservableProperty]
		private int _selectedSemesterIndex = 0;

		[ObservableProperty]
		private ExamDraft _currentDraft = new();

		[ObservableProperty]
		private ObservableCollection<ExamDraft> _savedDraftsLibrary = new();

		[ObservableProperty]
		private ExamTask? _editingTask;

		[ObservableProperty]
		private bool _isOverflowingPage = false;

		// --- Modal Visibility States ---
		[ObservableProperty]
		private bool _isTaskPickerOpen = false;

		[ObservableProperty]
		private bool _isTaskEditorOpen = false;

		[ObservableProperty]
		private bool _isPassageEditorOpen = false;

		[ObservableProperty]
		private bool _isWrittenProductionEditorOpen = false;

		[ObservableProperty]
		private bool _isDraftsLibraryOpen = false;

		[ObservableProperty]
		private bool _isAiWarningOpen = false;

		public bool IsAnyModalOpen => IsTaskPickerOpen || IsTaskEditorOpen || IsPassageEditorOpen || IsWrittenProductionEditorOpen || IsDraftsLibraryOpen || IsAiWarningOpen;

		// --- Curriculum Visibility Rules (Read-Only Computed) ---
		public bool IsTextComprehensionAllowed => CurrentDraft?.Grade != GradeLevel.AP3;
		public bool IsPassageVisible => CurrentDraft != null && CurrentDraft.Grade != GradeLevel.AP3;
		public bool IsWrittenProductionVisible => CurrentDraft?.Grade == GradeLevel.AP5;

		public ExamCreatorViewModel(IWindowService windowService)
		{
			int classroomId = App.ClassData?.SelectedClassroomId ?? 0;
			string selectedGrade = App.ClassData?.SelectedGrade ?? "3AP"; // Default fallback if null
			string displayLabel = App.ClassData?.FullClassroomDisplayLabel ?? $"Grade {selectedGrade}";

			_windowService = windowService;
			SyncSemesterTabFromDraft();
			// Initialize with sample draft data
			_currentDraft = new ExamDraft
			{
				Title = selectedGrade + " - Trimester 1 Exam",
				Grade = GradeLevel.AP5,
				Trimester = "1st Term",
				SchoolName = "PRIMARY SCHOOL NAME",
				AcademicYear = "2025/2026",
				Duration = "1 Hour",
				IsDefault = true,
				Passage = new ReadingPassage { Title = "At the Restaurant", TextContent = "Hello, my name is Amine. I live in Setif..." },
				WrittenProduction = new WrittenProductionTask()
			};

			// 2. Read the grade selected by the user before entering this view
			LoadSelectedGradeFromClassData();

			_savedDraftsLibrary.Add(_currentDraft);
			UpdateDerivedStates();
		}

		partial void OnSelectedSemesterIndexChanged(int value)
		{
			if (CurrentDraft == null) return;

			// 1. Convert tab index to official trimester string label
			string selectedTrimesterLabel = (value + 1) switch
			{
				1 => "1st Term",
				2 => "2nd Term",
				3 => "3rd Term",
				_ => "1st Term"
			};

			// 2. Update CurrentDraft.Trimester
			CurrentDraft.Trimester = selectedTrimesterLabel;

			// 3. Force Avalonia UI to refresh header bindings
			OnPropertyChanged(nameof(CurrentDraft));

			// 4. Update derived states (e.g., passage rules, syllabus context)
			UpdateDerivedStates();
		}

		private void SyncSemesterTabFromDraft()
		{
			if (CurrentDraft == null) return;

			// Map the string trimester to tab index (0, 1, or 2)
			// We update _selectedSemesterIndex directly to avoid triggering OnSelectedSemesterIndexChanged infinite loops
			_selectedSemesterIndex = CurrentDraft.Trimester switch
			{
				"1st Term" or "1" => 0,
				"2nd Term" or "2" => 1,
				"3rd Term" or "3" => 2,
				_ => 0
			};

			OnPropertyChanged(nameof(SelectedSemesterIndex));
		}

		public async Task<string[]> GetTrimesterSequencesAndSectionsAsync(int trimesterNumber)
		{
			// Clamp trimester parameter between 1 and 3
			int term = Math.Clamp(trimesterNumber, 1, 3);

			// 1. Get active grade from App.ClassData singleton
			string selectedGrade = App.ClassData?.SelectedGrade ?? "3AP";

			using var dbContext = new AppDbContext();

			// 2. Query sequences ordered by Primary Key / natural sequence order
			var allSequences = await dbContext.Sequences
				.Include(s => s.Sections)
				.Where(s => s.Level == selectedGrade)
				.OrderBy(s => s.Id) // Sorted chronologically by DB insertion/order ID
				.ToListAsync();

			if (allSequences.Count == 0)
			{
				return Array.Empty<string>();
			}

			// 3. Divide sequences evenly across 3 trimesters
			int totalCount = allSequences.Count;
			int baseItemsPerTerm = totalCount / 3;
			int remainder = totalCount % 3;

			int startIndex = 0;
			int itemsForThisTerm = baseItemsPerTerm;

			for (int i = 1; i <= term; i++)
			{
				int currentTermCount = baseItemsPerTerm + (i <= remainder ? 1 : 0);
				if (i == term)
				{
					itemsForThisTerm = currentTermCount;
					break;
				}
				startIndex += currentTermCount;
			}

			var targetSequences = allSequences.Skip(startIndex).Take(itemsForThisTerm).ToList();

			// 4. Map titles and sub-sections into string array
			var resultList = new List<string>();

			for (int seqIdx = 0; seqIdx < targetSequences.Count; seqIdx++)
			{
				var seq = targetSequences[seqIdx];
				int sequenceDisplayNum = startIndex + seqIdx + 1; // Gives 1, 2, 3... across the year

				resultList.Add($"Sequence {sequenceDisplayNum}: {seq.SequenceTitle}");

				if (seq.Sections != null)
				{
					var sortedSections = seq.Sections.OrderBy(sec => sec.Id).ToList();
					for (int secIdx = 0; secIdx < sortedSections.Count; secIdx++)
					{
						var sec = sortedSections[secIdx];
						resultList.Add($"  - Section {secIdx + 1}: {sec.SectionTitle}");
					}
				}
			}

			return resultList.ToArray();
		}

		private void LoadSelectedGradeFromClassData()
		{
			// Fetch selected grade string from your singleton (e.g., "3AP", "4AP", "5AP")
			string selectedGradeStr = App.ClassData?.SelectedGrade ?? "3AP";

			// Convert string to your GradeLevel enum
			if (selectedGradeStr.Contains("3"))
			{
				CurrentDraft.Grade = GradeLevel.AP3;
			}
			else if (selectedGradeStr.Contains("4"))
			{
				CurrentDraft.Grade = GradeLevel.AP4;
			}
			else if (selectedGradeStr.Contains("5"))
			{
				CurrentDraft.Grade = GradeLevel.AP5;
			}

			// Notify Avalonia so bindings like IsPassageVisible update immediately
			OnPropertyChanged(nameof(CurrentDraft));
			OnPropertyChanged(nameof(IsPassageVisible));
		}

		partial void OnCurrentDraftChanged(ExamDraft value)
		{
			SyncSemesterTabFromDraft();
			UpdateDerivedStates();
		}

		private void UpdateDerivedStates()
		{
			OnPropertyChanged(nameof(IsTextComprehensionAllowed));
			OnPropertyChanged(nameof(IsPassageVisible));
			OnPropertyChanged(nameof(IsWrittenProductionVisible));

			if (CurrentDraft != null)
			{
				double total = CurrentDraft.CurrentTotalPoints;
				IsOverflowingPage = total > CurrentDraft.MaxScore;
			}
		}

		// --- Navigation Command ---
		[RelayCommand]
		private void GoBackToSettingsHub()
		{
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		// --- Modal Management Commands ---
		[RelayCommand]
		private void CloseModals()
		{
			IsTaskPickerOpen = false;
			IsTaskEditorOpen = false;
			IsPassageEditorOpen = false;
			IsWrittenProductionEditorOpen = false;
			IsDraftsLibraryOpen = false;
			IsAiWarningOpen = false;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private void OpenTaskPicker()
		{
			if (CurrentDraft.IsMaxScoreReached) return;
			CloseModals();
			IsTaskPickerOpen = true;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private void OpenPassageEditor()
		{
			CloseModals();
			IsPassageEditorOpen = true;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private void OpenWrittenProductionEditor()
		{
			CloseModals();
			IsWrittenProductionEditorOpen = true;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private void OpenDraftsLibrary()
		{
			CloseModals();
			IsDraftsLibraryOpen = true;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private void DismissOverflowWarning()
		{
			IsOverflowingPage = false;
		}

		// --- Task Bank & Task Management Commands ---
		[RelayCommand]
		private void SelectTaskType(string taskTypeStr)
		{
			CloseModals();

			if (Enum.TryParse<TaskType>(taskTypeStr, out var taskType))
			{
				var newTask = new ExamTask
				{
					TaskNumber = CurrentDraft.Tasks.Count + 1,
					Type = taskType,
					Instruction = GetDefaultInstructionForType(taskType),
					Points = 1.0
				};

				CurrentDraft.Tasks.Add(newTask);
				EditingTask = newTask;
				IsTaskEditorOpen = true;
				OnPropertyChanged(nameof(IsAnyModalOpen));
				UpdateDerivedStates();
			}
		}

		private string GetDefaultInstructionForType(TaskType type) => type switch
		{
			TaskType.TrueFalse => "Read and write 'True' or 'False'.",
			TaskType.YesNoQuestion => "Answer the following questions with 'Yes' or 'No'.",
			TaskType.WhQuestion => "Answer the following questions using the text.",
			TaskType.TableExtraction => "Complete the table with the missing words from the text.",
			TaskType.ReorderWords => "Reorder the words to form a correct sentence.",
			TaskType.Dictation => "Copy the following sentence in cursive handwriting.",
			TaskType.OddWord => "Read and cross out the odd word in each line.",
			TaskType.ColorSound => "Color the words containing the target sound.",
			TaskType.FillGaps => "Complete the text with words from the list below.",
			TaskType.Match => "Match each item in Column A with its pair in Column B.",
			_ => "Complete the task accordingly."
		};

		[RelayCommand]
		private void EditTask(ExamTask task)
		{
			EditingTask = task;
			CloseModals();
			IsTaskEditorOpen = true;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private void DeleteTask(ExamTask task)
		{
			CurrentDraft.Tasks.Remove(task);
			RenumberTasks();
			UpdateDerivedStates();
		}

		[RelayCommand]
		private void MoveTaskUp(ExamTask task)
		{
			int index = CurrentDraft.Tasks.IndexOf(task);
			if (index > 0)
			{
				CurrentDraft.Tasks.RemoveAt(index);
				CurrentDraft.Tasks.Insert(index - 1, task);
				RenumberTasks();
			}
		}

		[RelayCommand]
		private void MoveTaskDown(ExamTask task)
		{
			int index = CurrentDraft.Tasks.IndexOf(task);
			if (index >= 0 && index < CurrentDraft.Tasks.Count - 1)
			{
				CurrentDraft.Tasks.RemoveAt(index);
				CurrentDraft.Tasks.Insert(index + 1, task);
				RenumberTasks();
			}
		}

		private void RenumberTasks()
		{
			for (int i = 0; i < CurrentDraft.Tasks.Count; i++)
			{
				CurrentDraft.Tasks[i].TaskNumber = i + 1;
			}
		}

		[RelayCommand]
		private void IncrementTaskPoints()
		{
			if (EditingTask != null && !CurrentDraft.IsMaxScoreReached)
			{
				EditingTask.Points += 0.5;
				UpdateDerivedStates();
			}
		}

		[RelayCommand]
		private void DecrementTaskPoints()
		{
			if (EditingTask != null && EditingTask.Points > 0.5)
			{
				EditingTask.Points -= 0.5;
				UpdateDerivedStates();
			}
		}

		[RelayCommand]
		private void SaveTaskChanges()
		{
			CloseModals();
			UpdateDerivedStates();
		}

		[RelayCommand]
		private void SavePassageChanges()
		{
			CloseModals();
		}

		[RelayCommand]
		private void SaveWrittenProductionChanges()
		{
			CloseModals();
			UpdateDerivedStates();
		}

		// --- Drafts Library Rules & Actions ---
		[RelayCommand]
		private void CreateNewDraft()
		{
			string newTitle = $"New Exam Draft {SavedDraftsLibrary.Count + 1}";
			var newDraft = new ExamDraft
			{
				Title = newTitle,
				Grade = GradeLevel.AP5,
				Trimester = "1st Term",
				SchoolName = "PRIMARY SCHOOL NAME",
				AcademicYear = "2025/2026",
				Duration = "1 Hour",
				IsDefault = false
			};

			SavedDraftsLibrary.Add(newDraft);
			CurrentDraft = newDraft;
			CloseModals();
		}

		[RelayCommand]
		private void SetDefaultDraft(ExamDraft draft)
		{
			foreach (var d in SavedDraftsLibrary)
			{
				d.IsDefault = (d == draft);
			}
		}

		[RelayCommand]
		private void RenameDraft(ExamDraft draft)
		{
			string updatedTitle = draft.Title + " (Updated)";
			if (SavedDraftsLibrary.Any(d => d != draft && d.Title.Equals(updatedTitle, StringComparison.OrdinalIgnoreCase)))
			{
				return;
			}
			draft.Title = updatedTitle;
		}

		[RelayCommand]
		private void DuplicateDraft(ExamDraft draft)
		{
			string copyTitle = draft.Title + " (Copy)";
			var duplicated = new ExamDraft
			{
				Title = copyTitle,
				Grade = draft.Grade,
				Trimester = draft.Trimester,
				SchoolName = draft.SchoolName,
				AcademicYear = draft.AcademicYear,
				Duration = draft.Duration,
				IsDefault = false,
				Passage = draft.Passage != null ? new ReadingPassage { Title = draft.Passage.Title, TextContent = draft.Passage.TextContent } : null,
				WrittenProduction = draft.WrittenProduction != null ? new WrittenProductionTask { Instruction = draft.WrittenProduction.Instruction } : null
			};

			foreach (var t in draft.Tasks)
			{
				duplicated.Tasks.Add(new ExamTask { TaskNumber = t.TaskNumber, Type = t.Type, Instruction = t.Instruction, Points = t.Points });
			}

			SavedDraftsLibrary.Add(duplicated);
		}

		[RelayCommand]
		private void DeleteDraft(ExamDraft draft)
		{
			if (SavedDraftsLibrary.Count > 1)
			{
				SavedDraftsLibrary.Remove(draft);
				if (CurrentDraft == draft)
				{
					CurrentDraft = SavedDraftsLibrary.First();
				}
			}
		}

		// --- AI & Export Toolbar Placeholders ---
		[RelayCommand]
		private void RequestAiGeneration()
		{
			CloseModals();
			IsAiWarningOpen = true;
			OnPropertyChanged(nameof(IsAnyModalOpen));
		}

		[RelayCommand]
		private async Task ConfirmAiGeneration()
		{
			CloseModals();
		}

		[RelayCommand]
		private async Task GenerateAiPassage()
		{
			string gradeStr = CurrentDraft.Grade.ToString(); // e.g., AP3, AP4, AP5
			string trimesterStr = CurrentDraft.Trimester;    // e.g., "1st Term", "2nd Term", "3rd Term"

			// 1. Extract numeric integer from trimester string (defaults to 1 if parsing fails)
			int trimesterNum = 1;
			if (!string.IsNullOrEmpty(trimesterStr))
			{
				var digits = new string(trimesterStr.Where(char.IsDigit).ToArray());
				if (int.TryParse(digits, out int parsedNum))
				{
					trimesterNum = parsedNum;
				}
			}

			// 2. Query DB for sequences & sections belonging to this trimester
			string[] syllabusItems = await GetTrimesterSequencesAndSectionsAsync(trimesterNum);
			string syllabusContext = syllabusItems.Length > 0
				? string.Join("\n", syllabusItems)
				: $"General Grade {gradeStr} curriculum topics";

			// 3. Inject sequence titles into the prompt
			string prompt = $"Write an English reading passage for Algerian primary school Grade {gradeStr}, {trimesterStr}.\n" +
							$"TARGET CURRICULUM SYLLABUS TOPICS:\n{syllabusContext}\n\n" +
							$"REQUIREMENTS:\n" +
							$"- The text MUST be strictly relevant to the syllabus topics above.\n" +
							$"- First line must start with 'TITLE: '\n" +
							$"- Followed by a paragraph of EXACTLY 3 to 4 complete sentences.\n" +
							$"- Do not use bullet points or line numbers.\n\n" +
							$"FORMAT:\n" +
							$"TITLE: My School\n" +
							$"My name is Amina and I am nine years old. I study at Primary School in Setif. Every day I walk to school with my best friend. I love learning English and playing in the courtyard.";

			CurrentDraft.Passage ??= new ReadingPassage();
			CurrentDraft.Passage.Title = "Generating Title...";
			CurrentDraft.Passage.TextContent = "Generating passage...";

			string fullAiResponse = string.Empty;
			int tokenCounter = 0;
			bool hasReceivedFirstToken = false;

			await Task.Run(async () =>
			{
				await foreach (var token in LocalQwenAiService.Instance.GenerateContentStreamAsync(prompt))
				{
					fullAiResponse += token;
					tokenCounter++;

					if (!hasReceivedFirstToken && !string.IsNullOrWhiteSpace(token))
					{
						hasReceivedFirstToken = true;
					}

					if (hasReceivedFirstToken && tokenCounter % 6 == 0)
					{
						var currentSnapshot = fullAiResponse;
						Avalonia.Threading.Dispatcher.UIThread.Post(() =>
						{
							CurrentDraft.Passage.TextContent = CleanPassageBody(currentSnapshot);

							string liveTitle = ExtractTitle(currentSnapshot);
							if (!string.IsNullOrEmpty(liveTitle))
							{
								CurrentDraft.Passage.Title = liveTitle;
							}
						});
					}
				}
			});

			if (!string.IsNullOrEmpty(fullAiResponse))
			{
				string finalTitle = ExtractTitle(fullAiResponse);
				CurrentDraft.Passage.Title = !string.IsNullOrEmpty(finalTitle)
					? finalTitle
					: $"Reading Passage ({gradeStr})";

				CurrentDraft.Passage.TextContent = CleanPassageBody(fullAiResponse);
			}

			UpdateDerivedStates();
		}

		private static string ExtractTitle(string rawText)
		{
			var lines = rawText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
			foreach (var line in lines)
			{
				string cleanLine = line.Replace("*", "").Trim();
				int colonIndex = cleanLine.IndexOf(':');
				if (colonIndex != -1)
				{
					string prefix = cleanLine.Substring(0, colonIndex).Trim();
					if (prefix.Equals("TITLE", StringComparison.OrdinalIgnoreCase))
					{
						return cleanLine.Substring(colonIndex + 1).Trim();
					}
				}
			}
			return string.Empty;
		}

		private static string CleanPassageBody(string rawText)
		{
			var lines = rawText.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
			var bodyLines = new List<string>();

			foreach (var line in lines)
			{
				string cleanLine = line.Replace("*", "").Trim();

				// Skip title line completely
				int colonIndex = cleanLine.IndexOf(':');
				if (colonIndex != -1)
				{
					string prefix = cleanLine.Substring(0, colonIndex).Trim().ToLower();
					if (prefix == "title" || prefix == "passage")
					{
						continue;
					}
				}

				if (!string.IsNullOrWhiteSpace(cleanLine))
				{
					bodyLines.Add(cleanLine);
				}
			}

			return string.Join(" ", bodyLines);
		}

		[RelayCommand]
		private void ImportPassageImage() { }

		[RelayCommand]
		private void AddToolboxColumn() { }

		[RelayCommand]
		private void OpenPreview() { }

		[RelayCommand]
		private void ExportPdf() { }

		[RelayCommand]
		private void SaveExam() { }

	}
}
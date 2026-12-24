using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;	
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using Avalonia.Media.Imaging;

namespace Teacher_companion.ViewModels
{
    public partial class ExamCreatorViewModel : ViewModelBase
    {
		#region Fields & Services

		private readonly IWindowService _windowService;
		private ExamModel? _cardToRename;
		private CancellationTokenSource? _autoSaveCts;
		private readonly GeminiService _geminiService;
		private readonly int _selecetdClassroomId;
		private string _textContent;

		#endregion

		#region Constructor

		public ExamCreatorViewModel(IWindowService windowService)
		{
			_windowService = windowService;
			_geminiService = new GeminiService();
			_textContent = "";
			_selecetdClassroomId = App.ClassData?.SelectedClassroomId ?? 0;

			TeacherName = App.AccountService.FullName;
			SchoolName = App.AccountService.Schools.FirstOrDefault() ?? string.Empty;

			string rawGrade = App.ClassData?.SelectedGrade ?? "3AP";
			string rawClass = App.ClassData?.FullClassroomDisplayLabel ?? "A";

			SelectedClass = NormalizeClassName(rawClass);
			SelectedGrade = NormalizeGradeToDbLevel(rawGrade);


			if (SelectedGrade.Contains('4'))
			{ 
				IsTextBasedTabEnabled = true;
				SelectedTaskPickerTabIndex = 0;
			}
			else if (SelectedGrade.Contains('5'))
			{
				IsTextBasedTabEnabled = true;
				IsWrittenProductionTabEnabled = true;
				SelectedTaskPickerTabIndex = 0;
			}

				IsDrawerOpen = false;

			// Run initial database fetches
			_ = InitializeAsync();
		}

		private async Task InitializeAsync()
		{
			try
			{
				await Task.WhenAll(
					LoadExamsFromDbAsync(),
					LoadCurriculumTreeAsync()
				);
				SelectDefaultSequences();
			}
			catch (Exception ex)
			{
				// Log or handle initialization errors safely
				System.Diagnostics.Debug.WriteLine($"Failed to load initial data: {ex.Message}");
			}
		}

		public async Task LoadExamsFromDbAsync()
		{
			try
			{
				AvailableCards.Clear();
				OnPropertyChanged(nameof(SessionExams));

				var cards = await RunDbAsync(async db =>
					await db.Set<ExamModel>()
						.AsNoTracking()
						.Where(c => c.ExamTerm == SelectedTerm && c.ClassroomId == _selecetdClassroomId)
						.ToListAsync());

				foreach (var card in cards)
				{
					AvailableCards.Add(card);
				}
			}
			catch (Exception)
			{
				// Intentionally ignored
			}

			// 3. Set ActiveCard after populating the collection
			if (AvailableCards.Count > 0)
			{
				SelectActiveCard();
			}
			else
			{
				await CreateNewCardAsync();
			}
				
		}

		private void SelectActiveCard()
		{
			ActiveCard = AvailableCards.FirstOrDefault(card =>
				card.ExamTerm == SelectedTerm &&
				card.IsActiveExam &&
				card.ClassroomId == _selecetdClassroomId)
				?? AvailableCards.FirstOrDefault();
		}

		public void SelectDefaultSequences()
		{
			// Determine how many sequences to check based on the grade character
			int countToSelect = 0;

			if (SelectedGrade != null)
			{
				if (SelectedGrade.Contains('3') || SelectedGrade.Contains('4'))
				{
					countToSelect = 2;
				}
				else if (SelectedGrade.Contains('5'))
				{
					countToSelect = 1;
				}
			}

			// Uncheck all nodes first to reset the state
			foreach (var node in CheckableCurriculumNodes)
			{
				node.IsChecked = false;
			}

			// Check the required number of sequences from the top
			for (int i = 0; i < Math.Min(countToSelect, CheckableCurriculumNodes.Count); i++)
			{
				CheckableCurriculumNodes[i].IsChecked = true;
			}
		}

		public void SelectSequencesForTerm(int term)
		{
			if (SelectedGrade == null || term < 1 || term > 3)
				return;

			int skip = 0;
			int take = 0;

			if (SelectedGrade.Contains('3'))
			{
				// 6 sequences -> 2, 2, 2
				take = 2;
				skip = (term - 1) * 2;
			}
			else if (SelectedGrade.Contains('4'))
			{
				// 5 sequences -> 2, 2, 1
				if (term == 1) { skip = 0; take = 2; }
				else if (term == 2) { skip = 2; take = 2; }
				else if (term == 3) { skip = 4; take = 1; }
			}
			else if (SelectedGrade.Contains('5'))
			{
				// 3 sequences -> 1, 1, 1
				take = 1;
				skip = term - 1;
			}

			// Reset all nodes
			foreach (var node in CheckableCurriculumNodes)
			{
				node.IsChecked = false;
			}

			// Check target range safely
			for (int i = skip; i < skip + take && i < CheckableCurriculumNodes.Count; i++)
			{
				CheckableCurriculumNodes[i].IsChecked = true;
			}
		}

		#endregion

		#region Observable Properties - AI Overlays

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isConfirmModalOpen = false;

		[ObservableProperty]
		private string _confirmMessageText = "The AI generation will clear the actual Exam content. Do you want to proceed?";

		[ObservableProperty]
		private string _confirmTitleText = "Clear Exam?";

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isAiGenerating;

		[ObservableProperty]
		private string _aiStatusMessage = "Generating Exam content...";

		#endregion

		#region Observable Properties - Header & Metadata

		[ObservableProperty]
		private string _teacherName = string.Empty;

		[ObservableProperty]
		private string _schoolName = string.Empty;

		[ObservableProperty]
		private string _selectedGrade = "3AP";

		[ObservableProperty]
		private string _selectedClass = "A";

		[ObservableProperty]
		private string _activeSequenceTitle = "Sequence One";

		[ObservableProperty]
		private string _activeSectionTitle = "Section 01";

		[ObservableProperty]
		private string _activeSessionTitle = "Select a session from tree";

		[ObservableProperty]
		private string _selectedTerm = "First";

		[ObservableProperty]
		private int _term = 1;
		

		public List<string> AvailableTerms { get; } = new() { "First", "Second", "Third" };

		#endregion

		#region Observable Properties - Library & Cards Overlay

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isLibraryOverlayOpen = false;

		[ObservableProperty]
		private ObservableCollection<ExamModel> _availableCards = new();

		[ObservableProperty]
		private ExamModel? _activeCard;

		// Alias getter for XAML bindings using SessionExams
		public ObservableCollection<ExamModel> SessionExams => AvailableCards;

		#endregion

		#region Observable Properties - Rename Modal

		[ObservableProperty]
		private bool _isRenameModalOpen = false;

		[ObservableProperty]
		private string _renameInputText = string.Empty;

		[ObservableProperty]
		private string _renameErrorMessage = string.Empty;

		#endregion

		#region Property Change Handlers

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isEditorLoading = true;

		partial void OnActiveCardChanged(ExamModel? value)
		{
			if (value != null)
			{
				ActiveCard = value;
			}
		}

		partial void OnSelectedTermChanged(string value)
		{
			_ = FetchCardsForCurrentTermAsync();
			SelectActiveCard();
			Term = SelectedTerm.Contains('1') || SelectedTerm.Contains("First") ? 1 :
				   SelectedTerm.Contains('2') || SelectedTerm.Contains("Second") ? 2 :
				   SelectedTerm.Contains('3') || SelectedTerm.Contains("Third") ? 3 : 1;
			SelectSequencesForTerm(Term);
		}

		public bool IsWebViewOpen => !(IsDrawerOpen || IsLibraryOverlayOpen || IsConfirmModalOpen || IsAiGenerating ||
			IsTaskTypePickerOpen || IsMatchEditorOpen || IsFillInTheBlanksEditorOpen || IsCategorySortingEditorOpen ||
			IsOddOneOutEditorOpen || IsHandwritingEditorOpen || IsPictureOrderingEditorOpen || IsDiagramLabelingEditorOpen ||
			IsWordUnscrambleEditorOpen || IsSentenceScrambleEditorOpen || IsImageWordMatchEditorOpen || IsTextPassageEditorOpen ||
			IsTrueFalseEditorOpen || IsWhQuestionsEditorOpen || IsMultipleChoiceEditorOpen || IsIdCardEditorOpen || 
			IsTableTaskEditorOpen || IsWrittenProductionEditorOpen) && !IsEditorLoading;

		#endregion

		#region Tasks

		#region Task Type Picker Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isTaskTypePickerOpen = false;

		[RelayCommand]
		private void OpenTaskTypePicker()
		{
			IsTaskTypePickerOpen = true;
		}

		[RelayCommand]
		private void CloseTaskTypePicker()
		{
			IsTaskTypePickerOpen = false;
		}

		[ObservableProperty]
		private int _selectedTaskPickerTabIndex = 1;

		[ObservableProperty]
		private bool _isStandaloneTabEnabled = true;

		[ObservableProperty]
		private bool _isWrittenProductionTabEnabled = false;

		[ObservableProperty]
		private bool _isTextBasedTabEnabled = false;

		[RelayCommand]
		private void AddNewTask(string taskType)
		{
			if (string.IsNullOrWhiteSpace(taskType))
				return;

			switch (taskType)
			{
				case "match":
					OpenMatchEditorForNewTask();
					break;

				case "fillGaps":
					OpenFillInTheBlanksEditorForNewTask();
					break;

				case "colorCode":
				case "categorySort":
					OpenCategorySortingEditorForNewTask();
					break;

				case "circleOdd":
					OpenOddOneOutEditorForNewTask();
					break;

				case "handwriting":
					OpenHandwritingEditorForNewTask();
					break;

				case "pictureOrder":
					OpenPictureOrderingEditorForNewTask();
					break;

				case "labelPicture":
					OpenDiagramLabelingEditorForNewTask();
					break;

				case "wordUnscramble":
					OpenWordUnscrambleEditorForNewTask();
					break;

				case "picturesChoices":
					OpenImageWordMatchEditorForNewTask();
					break;

				case "sentenceJumble":
					OpenSentenceScrambleEditorForNewTask();
					break;

				case "textPassage":
					OpenTextPassageEditorForNewTask();
					break;

				case "trueFalse":
					OpenTrueFalseEditorForNewTask();
					break;

				case "mcq":
					OpenMultipleChoiceEditorForNewTask();
					break;

				case "whQuestions":
					OpenWhQuestionsEditorForNewTask();
					break;

				case "idCardFilling":
					OpenIdCardEditorForNewTask();
					break;

				case "textExtraction":
					OpenTableTaskEditorForNewTask();
					break;

				case "writtenProduction":
					OpenWrittenProductionEditorForNewTask();
					break;

				default:
					System.Diagnostics.Debug.WriteLine($"Unknown task type selected: {taskType}");
					break;
			}

			CloseTaskTypePicker();
		}

		#endregion

		#region Matching Pairs Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isMatchEditorOpen = false;

		// Task metadata
		[ObservableProperty]
		private string _matchInstructionText = "Match column A with column B:";

		public ObservableCollection<MatchPairItem> EditingMatchPairs { get; } = new();

		private void OpenMatchEditorForNewTask()
		{
			MatchInstructionText = "Match column A with column B:";

			EditingMatchPairs.Clear();
			AddMatchPair(); // Add 1 initial row

			IsMatchEditorOpen = true;
		}

		[RelayCommand]
		private void AddMatchPair()
		{
			EditingMatchPairs.Add(new MatchPairItem
			{
				UniqueId = Guid.NewGuid().ToString("N")
			});
		}

		[RelayCommand]
		private void DeleteMatchPair(MatchPairItem pair)
		{
			if (pair != null && EditingMatchPairs.Contains(pair))
			{
				// Clean up left image file if it belongs to the app's TaskImages folder
				if (!string.IsNullOrEmpty(pair.LeftImagePath))
				{
					try
					{
						string appImagesDirectory = System.IO.Path.Combine(
							Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
							"TeacherCompanion",
							"TaskImages");

						if (pair.LeftImagePath.StartsWith(appImagesDirectory, StringComparison.OrdinalIgnoreCase)
							&& System.IO.File.Exists(pair.LeftImagePath))
						{
							System.IO.File.Delete(pair.LeftImagePath);
						}
					}
					catch
					{
						// Suppress IO exceptions if file is locked or already deleted
					}
				}

				// Clean up right image file if it belongs to the app's TaskImages folder
				if (!string.IsNullOrEmpty(pair.RightImagePath))
				{
					try
					{
						string appImagesDirectory = System.IO.Path.Combine(
							Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
							"TeacherCompanion",
							"TaskImages");

						if (pair.RightImagePath.StartsWith(appImagesDirectory, StringComparison.OrdinalIgnoreCase)
							&& System.IO.File.Exists(pair.RightImagePath))
						{
							System.IO.File.Delete(pair.RightImagePath);
						}
					}
					catch
					{
						// Suppress IO exceptions if file is locked or already deleted
					}
				}

				EditingMatchPairs.Remove(pair);
			}
		}

		[RelayCommand]
		private void ShuffleMatchPairs()
		{
			if (EditingMatchPairs.Count <= 1) return;

			var rng = Random.Shared;

			// Extract all right-side data so we can shuffle them independently of the left side
			var rightData = EditingMatchPairs.Select(p => new
			{
				p.RightText,
				p.RightImagePath,
				p.IsRightImageLocked
			}).ToList();

			// Shuffle the right-side collection using Fisher-Yates
			int n = rightData.Count;
			while (n > 1)
			{
				n--;
				int k = rng.Next(n + 1);
				var temp = rightData[k];
				rightData[k] = rightData[n];
				rightData[n] = temp;
			}

			// Apply the shuffled right-side values back to the rows
			for (int i = 0; i < EditingMatchPairs.Count; i++)
			{
				EditingMatchPairs[i].RightText = rightData[i].RightText;
				EditingMatchPairs[i].RightImagePath = rightData[i].RightImagePath;
				EditingMatchPairs[i].IsRightImageLocked = rightData[i].IsRightImageLocked;
			}
		}

		[RelayCommand]
		private async Task BrowseLeftImageAsync(MatchPairItem pair)
		{
			if (pair == null) return;

			var sourcePath = await SelectImagePathAsync();
			if (!string.IsNullOrEmpty(sourcePath) && System.IO.File.Exists(sourcePath))
			{
				string appImagesDirectory = System.IO.Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"TaskImages");

				System.IO.Directory.CreateDirectory(appImagesDirectory);

				string fileName = $"{Guid.NewGuid()}_{System.IO.Path.GetFileName(sourcePath)}";
				string destinationPath = System.IO.Path.Combine(appImagesDirectory, fileName);

				System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

				pair.LeftImagePath = destinationPath;
				pair.LeftText = System.IO.Path.GetFileName(sourcePath); // Shows original image filename with extension
				pair.IsImageLocked = true;
			}
		}

		[RelayCommand]
		private async Task BrowseRightImageAsync(MatchPairItem pair)
		{
			if (pair == null) return;

			var sourcePath = await SelectImagePathAsync();
			if (!string.IsNullOrEmpty(sourcePath) && System.IO.File.Exists(sourcePath))
			{
				string appImagesDirectory = System.IO.Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"TaskImages");

				System.IO.Directory.CreateDirectory(appImagesDirectory);

				string fileName = $"{Guid.NewGuid()}_{System.IO.Path.GetFileName(sourcePath)}";
				string destinationPath = System.IO.Path.Combine(appImagesDirectory, fileName);

				System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

				pair.RightImagePath = destinationPath;
				pair.RightText = System.IO.Path.GetFileName(sourcePath); // Shows original image filename with extension
				pair.IsRightImageLocked = true;
			}
		}

		[RelayCommand]
		private void SaveMatchTask()
		{
			// Build a clean, structured object designed for HTML/WebView parsing
			var taskPayload = new
			{
				Type = "matching",
				Instruction = MatchInstructionText,
				Pairs = EditingMatchPairs.Select(p => new
				{
					Id = p.UniqueId,
					LeftText = p.LeftText,
					LeftImagePath = p.LeftImagePath,
					LeftImageBase64 = !string.IsNullOrEmpty(p.LeftImagePath) && System.IO.File.Exists(p.LeftImagePath)
						? $"data:image/{System.IO.Path.GetExtension(p.LeftImagePath).TrimStart('.')};base64,{Convert.ToBase64String(System.IO.File.ReadAllBytes(p.LeftImagePath))}"
						: null,
					RightText = p.RightText,
					RightImagePath = p.RightImagePath,
					RightImageBase64 = !string.IsNullOrEmpty(p.RightImagePath) && System.IO.File.Exists(p.RightImagePath)
						? $"data:image/{System.IO.Path.GetExtension(p.RightImagePath).TrimStart('.')};base64,{Convert.ToBase64String(System.IO.File.ReadAllBytes(p.RightImagePath))}"
						: null,
					HasLeftImage = !string.IsNullOrEmpty(p.LeftImagePath),
					HasRightImage = !string.IsNullOrEmpty(p.RightImagePath)
				}).ToList()
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			IsMatchEditorOpen = false;
			EditingMatchPairs.Clear();
		}

		[RelayCommand]
		private void CancelMatchTask()
		{
			IsMatchEditorOpen = false;
			EditingMatchPairs.Clear();
		}

		private async Task<string?> SelectImagePathAsync()
		{
			TopLevel? topLevel = null;

			if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
			{
				var targetWindow = desktop.Windows.FirstOrDefault(w => w.IsActive)
								?? desktop.MainWindow
								?? desktop.Windows.FirstOrDefault();

				if (targetWindow != null)
				{
					topLevel = TopLevel.GetTopLevel(targetWindow);
				}
			}

			if (topLevel?.StorageProvider == null || !topLevel.StorageProvider.CanOpen)
			{
				return null;
			}

			var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Select Pair Image",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
							FilePickerFileTypes.ImageAll
						}
			});

			if (files != null && files.Count > 0)
			{
				return files[0].Path.LocalPath;
			}

			return null;
		}

		#endregion

		#region Fill-in-the-Blanks Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isFillInTheBlanksEditorOpen = false;

		[ObservableProperty]
		private string _fillInTheBlanksInstructionText = "Fill in the blanks with the correct words:";

		public ObservableCollection<FillInTheBlanksItem> EditingFillInTheBlanksItems { get; } = new();

		private void OpenFillInTheBlanksEditorForNewTask()
		{
			FillInTheBlanksInstructionText = "Fill in the blanks with the correct words:";
			EditingFillInTheBlanksItems.Clear();
			AddFillInTheBlanksItem();
			IsFillInTheBlanksEditorOpen = true;
		}

		[RelayCommand]
		private void AddFillInTheBlanksItem()
		{
			EditingFillInTheBlanksItems.Add(new FillInTheBlanksItem
			{
				UniqueId = Guid.NewGuid().ToString("N")
			});
		}

		[RelayCommand]
		private void DeleteFillInTheBlanksItem(FillInTheBlanksItem item)
		{
			if (item != null && EditingFillInTheBlanksItems.Contains(item))
			{
				EditingFillInTheBlanksItems.Remove(item);
			}
		}

		[RelayCommand]
		private void SaveFillInTheBlanksTask()
		{
			var itemsList = EditingFillInTheBlanksItems.Select(i =>
			{
				string processedSentence = i.FullSentence ?? string.Empty;

				if (!string.IsNullOrEmpty(i.WordsToHide))
				{
					var targetWords = System.Text.RegularExpressions.Regex.Split(i.WordsToHide, @"[\s,\./]+")
						.Where(w => !string.IsNullOrWhiteSpace(w))
						.OrderByDescending(w => w.Length);

					foreach (var word in targetWords)
					{
						string pattern = $@"\b{System.Text.RegularExpressions.Regex.Escape(word)}\b";
						string dots = new string('.', 12); // Creates exactly 12 dots (adjust between 10 and 15 as needed)

						processedSentence = System.Text.RegularExpressions.Regex.Replace(
							processedSentence,
							pattern,
							dots,
							System.Text.RegularExpressions.RegexOptions.IgnoreCase);
					}
				}

				return new
				{
					Id = i.UniqueId,
					FullSentence = processedSentence, // Replaces the sentence text with the dotted version in JSON
					WordsToHide = i.WordsToHide
				};
			}).ToList();

			var taskPayload = new
			{
				Type = "fill-in-the-blanks",
				Instruction = FillInTheBlanksInstructionText,
				Items = itemsList
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			IsFillInTheBlanksEditorOpen = false;
			EditingFillInTheBlanksItems.Clear();
		}

		[RelayCommand]
		private void CancelFillInTheBlanksTask()
		{
			IsFillInTheBlanksEditorOpen = false;
			EditingFillInTheBlanksItems.Clear();
		}

		#endregion

		#region Category Sorting Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isCategorySortingEditorOpen = false;

		[ObservableProperty]
		private string _categoryTaskInstruction = string.Empty;

		[ObservableProperty]
		private int _selectedSortingModeIndex = 0; // 0: Color Code, 1: Column Sort, 2: Bubble Path

		[ObservableProperty]
		private ObservableCollection<CategoryGroupItemViewModel> _categoryGroups = new();

		private bool _isSuppressingAutoInstruction = false;

		partial void OnSelectedSortingModeIndexChanged(int value)
		{
			UpdateInstructionHeader();
		}

		public void OpenCategorySortingEditorForNewTask()
		{

			SelectedSortingModeIndex = 0;

			// Unhook previous listeners if reopening
			DetachCategoryGroupListeners();
			CategoryGroups.Clear();

			// Default Preset Groups
			var group1 = new CategoryGroupItemViewModel { CategoryName = "Category 1", ColorOrCode = "Red", CategoryItemsRawText = "Apple, Cherry, Strawberry" };
			var group2 = new CategoryGroupItemViewModel { CategoryName = "Category 2", ColorOrCode = "Green", CategoryItemsRawText = "Lime, Grape, Cucumber" };

			CategoryGroups.Add(group1);
			CategoryGroups.Add(group2);

			AttachCategoryGroupListeners();

			// Set initial instruction header
			UpdateInstructionHeader();

			IsCategorySortingEditorOpen = true;
		}

		[RelayCommand]
		private void AddCategoryGroup()
		{
			var newGroup = new CategoryGroupItemViewModel
			{
				CategoryName = $"Category {CategoryGroups.Count + 1}",
				ColorOrCode = GetDefaultColorName(CategoryGroups.Count),
				CategoryItemsRawText = string.Empty
			};

			newGroup.PropertyChanged += OnCategoryGroupItemPropertyChanged;
			CategoryGroups.Add(newGroup);

			UpdateInstructionHeader();
		}

		[RelayCommand]
		private void DeleteCategoryGroup(CategoryGroupItemViewModel group)
		{
			if (group != null && CategoryGroups.Contains(group))
			{
				group.PropertyChanged -= OnCategoryGroupItemPropertyChanged;
				CategoryGroups.Remove(group);

				UpdateInstructionHeader();
			}
		}

		[RelayCommand]
		private void CancelCategoryTask()
		{
			DetachCategoryGroupListeners();
			CategoryGroups.Clear();
			IsCategorySortingEditorOpen = false;
		}

		[RelayCommand]
		private async Task SaveCategoryTaskAsync()
		{
			if (string.IsNullOrWhiteSpace(CategoryTaskInstruction) || CategoryGroups.Count == 0)
				return;

			// Process and sanitize categories
			var categoryList = CategoryGroups
				.Where(g => !string.IsNullOrWhiteSpace(g.CategoryName))
				.Select(g =>
				{
					// Split comma-separated items into a clean string array
					var itemsArray = (g.CategoryItemsRawText ?? string.Empty)
						.Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
						.Select(item => item.Trim())
						.Where(item => !string.IsNullOrWhiteSpace(item))
						.ToArray();

					return new
					{
						CategoryName = g.CategoryName.Trim(),
						ColorOrCode = g.ColorOrCode?.Trim() ?? string.Empty,
						Items = itemsArray
					};
				})
				.ToList();

			// Build task JSON payload matching your template
			var taskPayload = new
			{
				Type = "category-sorting",
				ModeIndex = SelectedSortingModeIndex, // 0: Color Code, 1: Column Sort, 2: Bubble Path
				Instruction = CategoryTaskInstruction.Trim(),
				Categories = categoryList
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			// Inject into active HTML worksheet
			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			DetachCategoryGroupListeners();
			CategoryGroups.Clear();
			IsCategorySortingEditorOpen = false;

			await Task.CompletedTask;
		}

		#endregion

		#region Odd One Out Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isOddOneOutEditorOpen = false;

		[ObservableProperty]
		private string _oddOneOutInstruction = string.Empty;

		[ObservableProperty]
		private ObservableCollection<OddOneOutGroupItemViewModel> _oddOneOutGroups = new();

		public void OpenOddOneOutEditorForNewTask()
		{
			OddOneOutInstruction = "Read and cross the odd word out.";

			OddOneOutGroups.Clear();

			// Default sample groups
			OddOneOutGroups.Add(new OddOneOutGroupItemViewModel { WordsRawText = "Apple, Banana, Car, Orange", OddWord = "Car" });
			OddOneOutGroups.Add(new OddOneOutGroupItemViewModel { WordsRawText = "Cat, Dog, Table, Rabbit", OddWord = "Table" });

			IsOddOneOutEditorOpen = true;
		}

		[RelayCommand]
		private void AddOddOneOutGroup()
		{
			OddOneOutGroups.Add(new OddOneOutGroupItemViewModel());
		}

		[RelayCommand]
		private void DeleteOddOneOutGroup(OddOneOutGroupItemViewModel group)
		{
			if (group != null && OddOneOutGroups.Contains(group))
			{
				OddOneOutGroups.Remove(group);
			}
		}

		[RelayCommand]
		private void CancelOddOneOutTask()
		{
			OddOneOutGroups.Clear();
			IsOddOneOutEditorOpen = false;
		}

		[RelayCommand]
		private async Task SaveOddOneOutTaskAsync()
		{
			if (string.IsNullOrWhiteSpace(OddOneOutInstruction) || OddOneOutGroups.Count == 0)
				return;

			var itemsList = OddOneOutGroups
				.Where(g => !string.IsNullOrWhiteSpace(g.WordsRawText))
				.Select((g, index) =>
				{
					var wordsArray = (g.WordsRawText ?? string.Empty)
						.Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
						.Select(w => w.Trim())
						.Where(w => !string.IsNullOrWhiteSpace(w))
						.ToArray();

					return new
					{
						Id = index + 1,
						Words = wordsArray,
						OddWord = g.OddWord?.Trim() ?? string.Empty
					};
				})
				.ToList();

			var taskPayload = new
			{
				Type = "odd-one-out",
				Instruction = OddOneOutInstruction.Trim(),
				Groups = itemsList
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			OddOneOutGroups.Clear();
			IsOddOneOutEditorOpen = false;

			await Task.CompletedTask;
		}

		#endregion

		#region Handwriting Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isHandwritingEditorOpen = false;

		// Task metadata
		[ObservableProperty]
		private string _handwritingInstructionText = "Write neatly on the lines:";

		// Mode handling: 0 = Following (Model Text), 1 = Dictation (Empty Lines)
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsFollowingMode))]
		[NotifyPropertyChangedFor(nameof(IsDictationMode))]
		private int _selectedHandwritingModeIndex = 0;

		public bool IsFollowingMode => SelectedHandwritingModeIndex == 0;
		public bool IsDictationMode => SelectedHandwritingModeIndex == 1;

		// Dictation mode setting
		[ObservableProperty]
		private decimal _dictationLineCount = 3;

		public ObservableCollection<HandwritingLineItem> EditingHandwritingLines { get; } = new();

		public void OpenHandwritingEditorForNewTask()
		{
			HandwritingInstructionText = "Write neatly on the lines:";
			SelectedHandwritingModeIndex = 0; // Default to Following mode
			DictationLineCount = 3;

			EditingHandwritingLines.Clear();

			EditingHandwritingLines.Add(new HandwritingLineItem
			{
				UniqueId = Guid.NewGuid().ToString("N"),
				LineNumber = EditingHandwritingLines.Count + 1,
				Text = "This is my father"
			});
			EditingHandwritingLines.Add(new HandwritingLineItem
			{
				UniqueId = Guid.NewGuid().ToString("N"),
				LineNumber = EditingHandwritingLines.Count + 1,
				Text = "I am Amine"
			});

			IsHandwritingEditorOpen = true;
		}

		[RelayCommand]
		private void AddHandwritingLine()
		{
			EditingHandwritingLines.Add(new HandwritingLineItem
			{
				UniqueId = Guid.NewGuid().ToString("N"),
				LineNumber = EditingHandwritingLines.Count + 1,
				Text = string.Empty
			});
		}

		[RelayCommand]
		private void DeleteHandwritingLine(HandwritingLineItem line)
		{
			if (line != null && EditingHandwritingLines.Contains(line))
			{
				EditingHandwritingLines.Remove(line);
				ReindexHandwritingLines();
			}
		}

		private void ReindexHandwritingLines()
		{
			for (int i = 0; i < EditingHandwritingLines.Count; i++)
			{
				EditingHandwritingLines[i].LineNumber = i + 1;
			}
		}

		partial void OnSelectedHandwritingModeIndexChanged(int value)
		{
			if (value == 0 && HandwritingInstructionText == "Write down the dictation on the lines:")
			{
				HandwritingInstructionText = "Write neatly on the lines:";
			}
			else if (value == 1 && HandwritingInstructionText == "Write neatly on the lines:")
			{
				HandwritingInstructionText = "Write down the dictation on the lines:";
			}
		}

		[RelayCommand]
		private void SaveHandwritingTask()
		{
			bool isDictation = SelectedHandwritingModeIndex == 1;

			var taskPayload = new
			{
				Type = "handwriting",
				Mode = isDictation ? "dictation" : "following",
				ModeIndex = SelectedHandwritingModeIndex, // Added to match HTML parser
				Instruction = HandwritingInstructionText,
				DictationLineCount = (int)DictationLineCount, // Match HTML parser name
				LineCount = isDictation ? (int)DictationLineCount : EditingHandwritingLines.Count,
				Lines = !isDictation
					? EditingHandwritingLines
						.Where(l => !string.IsNullOrWhiteSpace(l.Text))
						.Select(l => new { Id = l.UniqueId, Text = l.Text.Trim() })
						.ToList()
					: null
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			IsHandwritingEditorOpen = false;
			EditingHandwritingLines.Clear();
		}

		[RelayCommand]
		private void CancelHandwritingTask()
		{
			IsHandwritingEditorOpen = false;
			EditingHandwritingLines.Clear();
		}

		#endregion

		#region Picture Ordering Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isPictureOrderingEditorOpen = false;

		// Task metadata
		[ObservableProperty]
		private string _pictureOrderingInstructionText = "Put the pictures in the correct order:";

		public ObservableCollection<PictureOrderingItem> EditingPictureOrderingItems { get; } = new();

		private void OpenPictureOrderingEditorForNewTask()
		{
			PictureOrderingInstructionText = "Put the pictures in the correct order:";

			EditingPictureOrderingItems.Clear();
			AddPictureOrderingItem(); // Add initial step items
			AddPictureOrderingItem();

			IsPictureOrderingEditorOpen = true;
		}

		[RelayCommand]
		private void AddPictureOrderingItem()
		{
			EditingPictureOrderingItems.Add(new PictureOrderingItem
			{
				UniqueId = Guid.NewGuid().ToString("N"),
				StepNumber = EditingPictureOrderingItems.Count + 1
			});
		}

		[RelayCommand]
		private void DeletePictureOrderingItem(PictureOrderingItem item)
		{
			if (item != null && EditingPictureOrderingItems.Contains(item))
			{
				// Clean up image file if it belongs to the app's TaskImages folder
				if (!string.IsNullOrEmpty(item.ImagePath))
				{
					try
					{
						string appImagesDirectory = System.IO.Path.Combine(
							Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
							"TeacherCompanion",
							"TaskImages");

						if (item.ImagePath.StartsWith(appImagesDirectory, StringComparison.OrdinalIgnoreCase)
							&& System.IO.File.Exists(item.ImagePath))
						{
							System.IO.File.Delete(item.ImagePath);
						}
					}
					catch
					{
						// Suppress IO exceptions if file is locked or already deleted
					}
				}

				EditingPictureOrderingItems.Remove(item);
				ReindexPictureOrderingSteps();
			}
		}

		[RelayCommand]
		private void MovePictureOrderingItemUp(PictureOrderingItem item)
		{
			if (item == null) return;

			int index = EditingPictureOrderingItems.IndexOf(item);
			if (index > 0)
			{
				EditingPictureOrderingItems.Move(index, index - 1);
				ReindexPictureOrderingSteps();
			}
		}

		[RelayCommand]
		private void MovePictureOrderingItemDown(PictureOrderingItem item)
		{
			if (item == null) return;

			int index = EditingPictureOrderingItems.IndexOf(item);
			if (index >= 0 && index < EditingPictureOrderingItems.Count - 1)
			{
				EditingPictureOrderingItems.Move(index, index + 1);
				ReindexPictureOrderingSteps();
			}
		}


		private void ReindexPictureOrderingSteps()
		{
			for (int i = 0; i < EditingPictureOrderingItems.Count; i++)
			{
				EditingPictureOrderingItems[i].StepNumber = i + 1;
			}
		}

		[RelayCommand]
		private async Task BrowsePictureOrderingImageAsync(PictureOrderingItem item)
		{
			if (item == null) return;

			var sourcePath = await SelectImagePathAsync();
			if (!string.IsNullOrEmpty(sourcePath) && System.IO.File.Exists(sourcePath))
			{
				string appImagesDirectory = System.IO.Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"TaskImages");

				System.IO.Directory.CreateDirectory(appImagesDirectory);

				string fileName = $"{Guid.NewGuid()}_{System.IO.Path.GetFileName(sourcePath)}"; string destinationPath = System.IO.Path.Combine(appImagesDirectory, fileName); System.IO.File.Copy(sourcePath, destinationPath, overwrite: true); item.ImagePath = destinationPath; item.ImageFileName = System.IO.Path.GetFileName(sourcePath); item.HasImage = true;
			}
		}

		[RelayCommand]
		private void SavePictureOrderingTask()
		{
			// Build the items list with their correct StepNumber intact
			var stepsList = EditingPictureOrderingItems.Select(p => new
			{
				Id = p.UniqueId,
				StepNumber = p.StepNumber, // Retains original sequence position for answer keys
				ImagePath = p.ImagePath,
				ImageBase64 = !string.IsNullOrEmpty(p.ImagePath) && System.IO.File.Exists(p.ImagePath)
					? $"data:image/{System.IO.Path.GetExtension(p.ImagePath).TrimStart('.')};base64,{Convert.ToBase64String(System.IO.File.ReadAllBytes(p.ImagePath))}"
					: string.Empty,
				HasImage = p.HasImage
			}).ToList();

			// Randomize the order of items before saving to JSON payload
			var randomizedSteps = stepsList.OrderBy(_ => Random.Shared.Next()).ToList();

			var taskPayload = new
			{
				Type = "picture_ordering",
				Instruction = PictureOrderingInstructionText,
				Steps = randomizedSteps
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			IsPictureOrderingEditorOpen = false;
			EditingPictureOrderingItems.Clear();
		}

		[RelayCommand]
		private void CancelPictureOrderingTask()
		{
			IsPictureOrderingEditorOpen = false;
			EditingPictureOrderingItems.Clear();
		}

		#endregion

		#region Diagram Labeling Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isDiagramLabelingEditorOpen = false;

		// Task metadata
		[ObservableProperty]
		private string _diagramInstructionText = "Label the diagram using the word bank below:";

		[ObservableProperty]
		private bool _showWordBank = true;

		[ObservableProperty]
		private string _diagramImagePath = string.Empty;

		[ObservableProperty]
		private Avalonia.Media.Imaging.Bitmap? _diagramImage;

		[ObservableProperty]
		private double _diagramImageWidth = 600;

		[ObservableProperty]
		private double _diagramImageHeight = 400;

		public ObservableCollection<DiagramLabelItem> DiagramLabels { get; } = new();

		private void OpenDiagramLabelingEditorForNewTask()
		{
			DiagramInstructionText = "Label the diagram using the word bank below:";
			ShowWordBank = true;
			DiagramImagePath = string.Empty;
			DiagramImage?.Dispose();
			DiagramImage = null;
			DiagramLabels.Clear();
			IsDiagramLabelingEditorOpen = true;
		}

		[RelayCommand]
		private async Task BrowseDiagramImageAsync()
		{
			var sourcePath = await SelectImagePathAsync();
			if (!string.IsNullOrEmpty(sourcePath) && System.IO.File.Exists(sourcePath))
			{
				string appImagesDirectory = System.IO.Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"TaskImages");

				System.IO.Directory.CreateDirectory(appImagesDirectory);

				string fileName = $"{Guid.NewGuid()}_{System.IO.Path.GetFileName(sourcePath)}";
				string destinationPath = System.IO.Path.Combine(appImagesDirectory, fileName);

				System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

				DiagramImagePath = destinationPath;

				// Load Bitmap for Avalonia UI preview & dimensions
				using var stream = System.IO.File.OpenRead(destinationPath);
				var bitmap = new Avalonia.Media.Imaging.Bitmap(stream);

				DiagramImageWidth = bitmap.Size.Width;
				DiagramImageHeight = bitmap.Size.Height;
				DiagramImage = bitmap;

				// Recalculate pixel positions for existing labels if reloading
				UpdateLabelPixelCoordinates();
			}
		}

		public void AddDiagramLabelAtPointer(double clickPixelX, double clickPixelY)
		{
			if (DiagramImageWidth <= 0 || DiagramImageHeight <= 0) return;

			int nextNumber = DiagramLabels.Count + 1;

			// Calculate normalized 0.0 - 1.0 ratios relative to original image size
			double xRatio = clickPixelX / DiagramImageWidth;
			double yRatio = clickPixelY / DiagramImageHeight;

			DiagramLabels.Add(new DiagramLabelItem
			{
				UniqueId = Guid.NewGuid().ToString("N"),
				Number = nextNumber,
				CorrectAnswer = string.Empty,
				XRatio = xRatio,
				YRatio = yRatio,
				PixelX = clickPixelX,
				PixelY = clickPixelY
			});
		}

		[RelayCommand]
		private void DeleteDiagramLabel(DiagramLabelItem item)
		{
			if (item != null && DiagramLabels.Contains(item))
			{
				DiagramLabels.Remove(item);
				ReindexDiagramLabelNumbers();
			}
		}

		private void ReindexDiagramLabelNumbers()
		{
			for (int i = 0; i < DiagramLabels.Count; i++)
			{
				DiagramLabels[i].Number = i + 1;
			}
		}

		private void UpdateLabelPixelCoordinates()
		{
			foreach (var label in DiagramLabels)
			{
				label.PixelX = label.XRatio * DiagramImageWidth;
				label.PixelY = label.YRatio * DiagramImageHeight;
			}
		}

		[RelayCommand]
		private void SaveDiagramLabelingTask()
		{
			if (string.IsNullOrEmpty(DiagramImagePath) || !System.IO.File.Exists(DiagramImagePath))
			{
				// Require a base image before saving
				return;
			}

			var labelsList = DiagramLabels.Select(l => new
			{
				Id = l.UniqueId,
				Number = l.Number,
				CorrectAnswer = l.CorrectAnswer,
				XRatio = l.XRatio,
				YRatio = l.YRatio
			}).ToList();

			// Prepare shuffled answer bank for print rendering
			var shuffledWordBank = labelsList
				.Select(l => l.CorrectAnswer)
				.Where(a => !string.IsNullOrWhiteSpace(a))
				.OrderBy(_ => Random.Shared.Next())
				.ToList();

			var taskPayload = new
			{
				Type = "diagram_labeling",
				Instruction = DiagramInstructionText,
				ShowWordBank = ShowWordBank,
				ImagePath = DiagramImagePath,
				ImageBase64 = System.IO.File.Exists(DiagramImagePath)
					? $"data:image/{System.IO.Path.GetExtension(DiagramImagePath).TrimStart('.')};base64,{Convert.ToBase64String(System.IO.File.ReadAllBytes(DiagramImagePath))}"
					: string.Empty,
				Labels = labelsList,
				WordBank = shuffledWordBank
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndCleanDiagramEditor();
		}

		[RelayCommand]
		private void CancelDiagramLabelingTask()
		{
			CloseAndCleanDiagramEditor();
		}

		private void CloseAndCleanDiagramEditor()
		{
			IsDiagramLabelingEditorOpen = false;
			DiagramLabels.Clear();
			DiagramImage?.Dispose();
			DiagramImage = null;
			DiagramImagePath = string.Empty;
		}

		#endregion

		#region Word Unscramble Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isWordUnscrambleEditorOpen = false;

		[ObservableProperty]
		private string _wordUnscrambleInstruction = string.Empty;

		[ObservableProperty]
		private ObservableCollection<WordUnscrambleItemViewModel> _wordUnscrambleItems = new();

		public void OpenWordUnscrambleEditorForNewTask()
		{
			WordUnscrambleInstruction = "Unscramble the letters to write the correct words:";
			WordUnscrambleItems.Clear();

			WordUnscrambleItems.Add(new WordUnscrambleItemViewModel("APPLE"));
			WordUnscrambleItems.Add(new WordUnscrambleItemViewModel("SCHOOL"));

			IsWordUnscrambleEditorOpen = true;
		}

		[RelayCommand]
		private void AddWordUnscrambleItem()
		{
			WordUnscrambleItems.Add(new WordUnscrambleItemViewModel());
		}

		[RelayCommand]
		private void DeleteWordUnscrambleItem(WordUnscrambleItemViewModel item)
		{
			if (item != null && WordUnscrambleItems.Contains(item))
			{
				WordUnscrambleItems.Remove(item);
			}
		}

		[RelayCommand]
		private void CancelWordUnscrambleTask()
		{
			WordUnscrambleItems.Clear();
			IsWordUnscrambleEditorOpen = false;
		}

		[RelayCommand]
		private async Task SaveWordUnscrambleTaskAsync()
		{
			if (string.IsNullOrWhiteSpace(WordUnscrambleInstruction) || WordUnscrambleItems.Count == 0)
				return;

			var itemsList = WordUnscrambleItems
				.Where(i => !string.IsNullOrWhiteSpace(i.OriginalWord))
				.Select((i, index) => new
				{
					number = index + 1,
					originalWord = i.OriginalWord.Trim(),
					scrambledWord = string.IsNullOrWhiteSpace(i.ScrambledWord) ? i.OriginalWord.Trim() : i.ScrambledWord.Trim()
				})
				.ToList();

			var taskPayload = new
			{
				type = "word-unscramble",
				instruction = WordUnscrambleInstruction.Trim(),
				items = itemsList
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true
			});

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			WordUnscrambleItems.Clear();
			IsWordUnscrambleEditorOpen = false;

			await Task.CompletedTask;
		}

		#endregion

		#region Sentence Scramble Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isSentenceScrambleEditorOpen = false;

		[ObservableProperty]
		private string _sentenceScrambleInstruction = string.Empty;

		[ObservableProperty]
		private ObservableCollection<SentenceScrambleItemViewModel> _sentenceScrambleItems = new();

		public void OpenSentenceScrambleEditorForNewTask()
		{
			SentenceScrambleInstruction = "Unscramble the words to make correct sentences:";
			SentenceScrambleItems.Clear();

			SentenceScrambleItems.Add(new SentenceScrambleItemViewModel("My name is Amine."));
			SentenceScrambleItems.Add(new SentenceScrambleItemViewModel("I love cats, dogs and bunnies."));

			IsSentenceScrambleEditorOpen = true;
		}

		[RelayCommand]
		private void AddSentenceScrambleItem()
		{
			SentenceScrambleItems.Add(new SentenceScrambleItemViewModel());
		}

		[RelayCommand]
		private void DeleteSentenceScrambleItem(SentenceScrambleItemViewModel item)
		{
			if (item != null && SentenceScrambleItems.Contains(item))
			{
				SentenceScrambleItems.Remove(item);
			}
		}

		[RelayCommand]
		private void CancelSentenceScrambleTask()
		{
			SentenceScrambleItems.Clear();
			IsSentenceScrambleEditorOpen = false;
		}

		[RelayCommand]
		private async Task SaveSentenceScrambleTaskAsync()
		{
			if (string.IsNullOrWhiteSpace(SentenceScrambleInstruction) || SentenceScrambleItems.Count == 0)
				return;

			var itemsList = SentenceScrambleItems
				.Where(i => !string.IsNullOrWhiteSpace(i.OriginalSentence))
				.Select((i, index) => new
				{
					number = index + 1,
					originalSentence = i.OriginalSentence.Trim(),
					scrambledSentence = string.IsNullOrWhiteSpace(i.ScrambledSentence) ? i.OriginalSentence.Trim() : i.ScrambledSentence.Trim()
				})
				.ToList();

			var taskPayload = new
			{
				type = "sentence-scramble",
				instruction = SentenceScrambleInstruction.Trim(),
				items = itemsList
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true
			});

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			SentenceScrambleItems.Clear();
			IsSentenceScrambleEditorOpen = false;

			await Task.CompletedTask;
		}

		#endregion

		#region Image Word Match Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isImageWordMatchEditorOpen = false;

		[ObservableProperty]
		private string _imageWordMatchInstruction = string.Empty;

		[ObservableProperty]
		private ObservableCollection<ImageWordMatchItemViewModel> _imageWordMatchItems = new();

		public void OpenImageWordMatchEditorForNewTask()
		{
			ImageWordMatchInstruction = "Look at each picture and choose the correct word:";
			ImageWordMatchItems.Clear();

			IsImageWordMatchEditorOpen = true;
		}

		[RelayCommand]
		private void AddImageWordMatchItem()
		{
			ImageWordMatchItems.Add(new ImageWordMatchItemViewModel());
		}

		[RelayCommand]
		private void DeleteImageWordMatchItem(ImageWordMatchItemViewModel item)
		{
			if (item != null && ImageWordMatchItems.Contains(item))
			{
				ImageWordMatchItems.Remove(item);
			}
		}

		[RelayCommand]
		private async Task BrowseImageAsync(ImageWordMatchItemViewModel item)
		{
			if (item == null) return;

			var sourcePath = await SelectImagePathAsync();
			if (!string.IsNullOrEmpty(sourcePath) && System.IO.File.Exists(sourcePath))
			{
				string appImagesDirectory = System.IO.Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"TaskImages");

				System.IO.Directory.CreateDirectory(appImagesDirectory);

				string fileName = $"{Guid.NewGuid()}_{System.IO.Path.GetFileName(sourcePath)}";
				string destinationPath = System.IO.Path.Combine(appImagesDirectory, fileName);

				System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

				// FIX: Assign the full destination path so File.Exists() succeeds!
				item.ImagePath = destinationPath;
				item.ImageName = Path.GetFileName(sourcePath);
			}
		}

		[RelayCommand]
		private void CancelImageWordMatchTask()
		{
			ImageWordMatchItems.Clear();
			IsImageWordMatchEditorOpen = false;
		}

		[RelayCommand]
		private async Task SaveImageWordMatchTaskAsync()
		{
			if (string.IsNullOrWhiteSpace(ImageWordMatchInstruction) || ImageWordMatchItems.Count == 0)
				return;

			var itemsList = ImageWordMatchItems
				.Where(i => !string.IsNullOrWhiteSpace(i.ImagePath) || !string.IsNullOrWhiteSpace(i.OptionsText))
				.Select((i, index) =>
				{
					string localPath = i.ImagePath?.Trim() ?? string.Empty;
					string base64Data = ConvertFileToBase64DataUri(localPath);

					// Split options supporting commas, slashes, hyphens, and pipes
					var parsedOptions = (i.OptionsText ?? string.Empty)
						.Split(new[] { ',', '/', '-', '|' }, StringSplitOptions.RemoveEmptyEntries)
						.Select(o => o.Trim())
						.Where(o => !string.IsNullOrWhiteSpace(o))
						.ToList();

					return new
					{
						number = index + 1,
						imagePath = localPath,
						imageBase64 = base64Data,
						options = parsedOptions
					};
				})
				.ToList();

			var taskPayload = new
			{
				type = "image-word-match",
				instruction = ImageWordMatchInstruction.Trim(),
				items = itemsList
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true
			});

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			ImageWordMatchItems.Clear();
			IsImageWordMatchEditorOpen = false;

			await Task.CompletedTask;
		}

		private static string ConvertFileToBase64DataUri(string filePath)
		{
			if (string.IsNullOrWhiteSpace(filePath) || !System.IO.File.Exists(filePath))
				return string.Empty;

			try
			{
				byte[] imageBytes = System.IO.File.ReadAllBytes(filePath);
				string ext = System.IO.Path.GetExtension(filePath).ToLowerInvariant().TrimStart('.');
				string mimeType = ext switch
				{
					"png" => "image/png",
					"jpg" or "jpeg" => "image/jpeg",
					"webp" => "image/webp",
					"bmp" => "image/bmp",
					_ => "image/png"
				};
				return $"data:{mimeType};base64,{Convert.ToBase64String(imageBytes)}";
			}
			catch
			{
				return string.Empty;
			}
		}

		#endregion

		#region Text Passage Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isTextPassageEditorOpen = false;

		[ObservableProperty]
		private TextPassageItemViewModel _editingTextPassage = new();

		private void OpenTextPassageEditorForNewTask()
		{
			EditingTextPassage = new TextPassageItemViewModel
			{
				InstructionText = "Read the passage carefully and answer the questions below:",
				Content = string.Empty,
				ImagePath = null,
				Image = null
			};

			IsTextPassageEditorOpen = true;
		}

		[RelayCommand]
		private async Task ImportTextPassageImageAsync()
		{
			var sourcePath = await SelectTextPassageImagePathAsync();
			if (!string.IsNullOrEmpty(sourcePath) && System.IO.File.Exists(sourcePath))
			{
				// Clean up previous image if replacing an existing one
				RemoveLocalPassageImageFile();

				string appImagesDirectory = System.IO.Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"TaskImages");

				System.IO.Directory.CreateDirectory(appImagesDirectory);

				string fileName = $"{Guid.NewGuid()}_{System.IO.Path.GetFileName(sourcePath)}";
				string destinationPath = System.IO.Path.Combine(appImagesDirectory, fileName);

				System.IO.File.Copy(sourcePath, destinationPath, overwrite: true);

				EditingTextPassage.ImagePath = destinationPath;

				using (var stream = System.IO.File.OpenRead(destinationPath))
				{
					EditingTextPassage.Image = new Bitmap(stream);
				}
			}
		}

		[RelayCommand]
		private void RemoveTextPassageImage()
		{
			RemoveLocalPassageImageFile();
			EditingTextPassage.ImagePath = null;

			EditingTextPassage.Image?.Dispose();
			EditingTextPassage.Image = null;
		}

		[RelayCommand]
		private void SaveTextPassageTask()
		{
			var taskPayload = new
			{
				Type = "textPassage",
				Instruction = EditingTextPassage.InstructionText,
				Content = EditingTextPassage.Content,
				ImagePath = EditingTextPassage.ImagePath,
				ImageBase64 = !string.IsNullOrEmpty(EditingTextPassage.ImagePath) && System.IO.File.Exists(EditingTextPassage.ImagePath)
					? $"data:image/{System.IO.Path.GetExtension(EditingTextPassage.ImagePath).TrimStart('.')};base64,{Convert.ToBase64String(System.IO.File.ReadAllBytes(EditingTextPassage.ImagePath))}"
					: null,
				HasImage = !string.IsNullOrEmpty(EditingTextPassage.ImagePath)
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetTextPassageEditor();
		}

		[RelayCommand]
		private void CancelTextPassageTask()
		{
			RemoveLocalPassageImageFile();
			CloseAndResetTextPassageEditor();
		}

		private void CloseAndResetTextPassageEditor()
		{
			IsTextPassageEditorOpen = false;

			EditingTextPassage.Image?.Dispose();
			EditingTextPassage = new TextPassageItemViewModel();
		}

		private void RemoveLocalPassageImageFile()
		{
			if (!string.IsNullOrEmpty(EditingTextPassage?.ImagePath))
			{
				try
				{
					string appImagesDirectory = System.IO.Path.Combine(
						Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
						"TeacherCompanion",
						"TaskImages");

					if (EditingTextPassage.ImagePath.StartsWith(appImagesDirectory, StringComparison.OrdinalIgnoreCase)
						&& System.IO.File.Exists(EditingTextPassage.ImagePath))
					{
						System.IO.File.Delete(EditingTextPassage.ImagePath);
					}
				}
				catch
				{
					// Suppress IO exceptions
				}
			}
		}

		private async Task<string?> SelectTextPassageImagePathAsync()
		{
			TopLevel? topLevel = null;

			if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
			{
				var targetWindow = desktop.Windows.FirstOrDefault(w => w.IsActive)
								?? desktop.MainWindow
								?? desktop.Windows.FirstOrDefault();

				if (targetWindow != null)
				{
					topLevel = TopLevel.GetTopLevel(targetWindow);
				}
			}

			if (topLevel?.StorageProvider == null || !topLevel.StorageProvider.CanOpen)
			{
				return null;
			}

			var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Select Text Passage Image",
				AllowMultiple = false,
				FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
			});

			if (files != null && files.Count > 0)
			{
				return files[0].Path.LocalPath;
			}

			return null;
		}

		#endregion

		#region True / False Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isTrueFalseEditorOpen = false;

		[ObservableProperty]
		private string _trueFalseInstructionText = "Read the statements carefully and select True or False:";

		[ObservableProperty]
		private ObservableCollection<TrueFalseItemViewModel> _editingTrueFalseItems = new();

		private void OpenTrueFalseEditorForNewTask()
		{
			TrueFalseInstructionText = "Read the statements carefully and select True or False:";
			EditingTrueFalseItems.Clear();

			// Add 2 default empty statements to start with
			EditingTrueFalseItems.Add(new TrueFalseItemViewModel { StatementText = "", IsTrue = true });
			EditingTrueFalseItems.Add(new TrueFalseItemViewModel { StatementText = "", IsTrue = false });

			IsTrueFalseEditorOpen = true;
		}

		[RelayCommand]
		private void AddTrueFalseItem()
		{
			EditingTrueFalseItems.Add(new TrueFalseItemViewModel
			{
				StatementText = string.Empty,
				IsTrue = true
			});
		}

		[RelayCommand]
		private void DeleteTrueFalseItem(TrueFalseItemViewModel item)
		{
			if (item != null && EditingTrueFalseItems.Contains(item))
			{
				EditingTrueFalseItems.Remove(item);
			}
		}

		[RelayCommand]
		private void SaveTrueFalseTask()
		{
			// Filter out statements that are empty
			var validStatements = EditingTrueFalseItems
				.Where(x => !string.IsNullOrWhiteSpace(x.StatementText))
				.Select(x => new
				{
					statement = x.StatementText.Trim(),
					isTrue = x.IsTrue
				})
				.ToList();

			var taskPayload = new
			{
				type = "trueFalse",
				instruction = TrueFalseInstructionText,
				statements = validStatements
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetTrueFalseEditor();
		}

		[RelayCommand]
		private void CancelTrueFalseTask()
		{
			CloseAndResetTrueFalseEditor();
		}

		private void CloseAndResetTrueFalseEditor()
		{
			IsTrueFalseEditorOpen = false;
			TrueFalseInstructionText = "Read the statements carefully and select True or False:";
			EditingTrueFalseItems.Clear();
		}

		#endregion

		#region WH / Open Questions Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isWhQuestionsEditorOpen = false;

		[ObservableProperty]
		private string _whQuestionsInstructionText = "Answer the following questions in complete sentences:";

		[ObservableProperty]
		private ObservableCollection<WhQuestionItemViewModel> _editingWhQuestionItems = new();

		private void OpenWhQuestionsEditorForNewTask()
		{
			WhQuestionsInstructionText = "Answer the following questions in complete sentences:";
			EditingWhQuestionItems.Clear();

			// Add 2 default empty questions to start with
			EditingWhQuestionItems.Add(new WhQuestionItemViewModel { QuestionText = "", AnswerLines = 2 });
			EditingWhQuestionItems.Add(new WhQuestionItemViewModel { QuestionText = "", AnswerLines = 2 });

			IsWhQuestionsEditorOpen = true;
		}

		[RelayCommand]
		private void AddWhQuestionItem()
		{
			EditingWhQuestionItems.Add(new WhQuestionItemViewModel
			{
				QuestionText = string.Empty,
				AnswerLines = 2
			});
		}

		[RelayCommand]
		private void DeleteWhQuestionItem(WhQuestionItemViewModel item)
		{
			if (item != null && EditingWhQuestionItems.Contains(item))
			{
				EditingWhQuestionItems.Remove(item);
			}
		}

		[RelayCommand]
		private void SaveWhQuestionsTask()
		{
			// Filter out questions with empty text
			var validQuestions = EditingWhQuestionItems
				.Where(x => !string.IsNullOrWhiteSpace(x.QuestionText))
				.Select(x => new
				{
					question = x.QuestionText.Trim(),
					lines = Math.Clamp(x.AnswerLines, 1, 10)
				})
				.ToList();

			var taskPayload = new
			{
				type = "whQuestions",
				instruction = WhQuestionsInstructionText,
				questions = validQuestions
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetWhQuestionsEditor();
		}

		[RelayCommand]
		private void CancelWhQuestionsTask()
		{
			CloseAndResetWhQuestionsEditor();
		}

		private void CloseAndResetWhQuestionsEditor()
		{
			IsWhQuestionsEditorOpen = false;
			WhQuestionsInstructionText = "Answer the following questions in complete sentences:";
			EditingWhQuestionItems.Clear();
		}

		#endregion

		#region Multiple Choice Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isMultipleChoiceEditorOpen = false;

		[ObservableProperty]
		private string _multipleChoiceInstructionText = "Choose the correct answer for each question:";

		[ObservableProperty]
		private ObservableCollection<MultipleChoiceQuestionViewModel> _editingMultipleChoiceQuestions = new();

		private void OpenMultipleChoiceEditorForNewTask()
		{
			MultipleChoiceInstructionText = "Choose the correct answer for each question:";
			EditingMultipleChoiceQuestions.Clear();

			// Add 1 default question with 3 options
			AddMultipleChoiceQuestion();

			IsMultipleChoiceEditorOpen = true;
		}

		[RelayCommand]
		private void AddMultipleChoiceQuestion()
		{
			var question = new MultipleChoiceQuestionViewModel
			{
				QuestionText = string.Empty
			};

			question.AddOption();
			question.AddOption();
			question.AddOption();

			if (question.Options.Count > 0)
			{
				question.Options[0].IsCorrect = true;
			}

			EditingMultipleChoiceQuestions.Add(question);
		}

		[RelayCommand]
		private void DeleteMultipleChoiceQuestion(MultipleChoiceQuestionViewModel question)
		{
			if (question != null && EditingMultipleChoiceQuestions.Contains(question))
			{
				EditingMultipleChoiceQuestions.Remove(question);
			}
		}

		[RelayCommand]
		private void SaveMultipleChoiceTask()
		{
			var validQuestions = EditingMultipleChoiceQuestions
				.Where(q => !string.IsNullOrWhiteSpace(q.QuestionText))
				.Select(q => new
				{
					question = q.QuestionText.Trim(),
					options = q.Options
						.Where(o => !string.IsNullOrWhiteSpace(o.OptionText))
						.Select(o => new
						{
							text = o.OptionText.Trim(),
							isCorrect = o.IsCorrect
						})
						.ToList()
				})
				.Where(q => q.options.Count > 0)
				.ToList();

			var taskPayload = new
			{
				type = "multipleChoice",
				instruction = MultipleChoiceInstructionText,
				questions = validQuestions
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetMultipleChoiceEditor();
		}

		[RelayCommand]
		private void CancelMultipleChoiceTask()
		{
			CloseAndResetMultipleChoiceEditor();
		}

		private void CloseAndResetMultipleChoiceEditor()
		{
			IsMultipleChoiceEditorOpen = false;
			MultipleChoiceInstructionText = "Choose the correct answer for each question:";
			EditingMultipleChoiceQuestions.Clear();
		}

		#endregion

		#region ID / Information Card Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isIdCardEditorOpen = false;

		[ObservableProperty]
		private string _idCardInstructionText = "Read the text carefully and complete the information card:";

		[ObservableProperty]
		private string _idCardTitle = "Information Card";

		public ObservableCollection<IdCardFieldItemViewModel> EditingIdCardFields { get; } = new();

		private void OpenIdCardEditorForNewTask()
		{
			IdCardInstructionText = "Read the text carefully and complete the information card:";
			IdCardTitle = "Information Card";

			EditingIdCardFields.Clear();
			EditingIdCardFields.Add(new IdCardFieldItemViewModel { FieldLabel = "Full Name:" });
			EditingIdCardFields.Add(new IdCardFieldItemViewModel { FieldLabel = "Age:" });
			EditingIdCardFields.Add(new IdCardFieldItemViewModel { FieldLabel = "Country:" });
			EditingIdCardFields.Add(new IdCardFieldItemViewModel { FieldLabel = "Occupation:" });

			IsIdCardEditorOpen = true;
		}

		[RelayCommand]
		private void AddIdCardField()
		{
			EditingIdCardFields.Add(new IdCardFieldItemViewModel
			{
				FieldLabel = string.Empty
			});
		}

		[RelayCommand]
		private void DeleteIdCardField(IdCardFieldItemViewModel field)
		{
			if (field != null && EditingIdCardFields.Contains(field))
			{
				EditingIdCardFields.Remove(field);
			}
		}

		[RelayCommand]
		private void SaveIdCardTask()
		{
			var validFields = EditingIdCardFields
				.Where(f => !string.IsNullOrWhiteSpace(f.FieldLabel))
				.Select(f => f.FieldLabel.Trim())
				.ToList();

			var taskPayload = new
			{
				type = "idCard",
				instruction = IdCardInstructionText,
				title = IdCardTitle,
				fields = validFields
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetIdCardEditor();
		}

		[RelayCommand]
		private void CancelIdCardTask()
		{
			CloseAndResetIdCardEditor();
		}

		private void CloseAndResetIdCardEditor()
		{
			IsIdCardEditorOpen = false;
			IdCardInstructionText = "Read the text carefully and complete the information card:";
			IdCardTitle = "Information Card";
			EditingIdCardFields.Clear();
		}

		#endregion

		#region Table Extraction Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isTableTaskEditorOpen = false;

		[ObservableProperty]
		private string _tableInstructionText = "Read the text carefully and complete the table:";

		[ObservableProperty]
		private int _tableRowCount = 1;

		public ObservableCollection<TableColumnItemViewModel> EditingTableColumns { get; } = new();

		private void OpenTableTaskEditorForNewTask()
		{
			TableInstructionText = "Read the text carefully and complete the table:";
			TableRowCount = 4;

			EditingTableColumns.Clear();
			EditingTableColumns.Add(new TableColumnItemViewModel { HeaderName = "Name" });
			EditingTableColumns.Add(new TableColumnItemViewModel { HeaderName = "Age" });
			EditingTableColumns.Add(new TableColumnItemViewModel { HeaderName = "Country" });

			IsTableTaskEditorOpen = true;
		}

		[RelayCommand]
		private void AddTableColumn()
		{
			EditingTableColumns.Add(new TableColumnItemViewModel
			{
				HeaderName = string.Empty
			});
		}

		[RelayCommand]
		private void DeleteTableColumn(TableColumnItemViewModel column)
		{
			if (column != null && EditingTableColumns.Contains(column))
			{
				EditingTableColumns.Remove(column);
			}
		}

		[RelayCommand]
		private void SaveTableTask()
		{
			var validColumns = EditingTableColumns
				.Where(c => !string.IsNullOrWhiteSpace(c.HeaderName))
				.Select(c => c.HeaderName.Trim())
				.ToList();

			var taskPayload = new
			{
				type = "tableExtraction",
				instruction = TableInstructionText,
				rowCount = TableRowCount < 1 ? 1 : TableRowCount,
				columns = validColumns
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetTableTaskEditor();
		}

		[RelayCommand]
		private void CancelTableTask()
		{
			CloseAndResetTableTaskEditor();
		}

		private void CloseAndResetTableTaskEditor()
		{
			IsTableTaskEditorOpen = false;
			TableInstructionText = "Read the text carefully and complete the table:";
			TableRowCount = 4;
			EditingTableColumns.Clear();
		}

		#endregion

		#region Written Production Task Editor Modal

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isWrittenProductionEditorOpen = false;

		[ObservableProperty]
		private string _writtenContextText = string.Empty;

		[ObservableProperty]
		private string _writtenInstructionText = string.Empty;

		[ObservableProperty]
		private string _writtenVocabularyText = string.Empty;

		[ObservableProperty]
		private string _writtenConnectorsText = string.Empty;

		[ObservableProperty]
		private string _writtenGrammarText = string.Empty;

		[ObservableProperty]
		private int _writtenLineCount = 8;

		private void OpenWrittenProductionEditorForNewTask()
		{
			WrittenContextText = "Your friend is planning to visit your town next summer and wants to learn more about it.";
			WrittenInstructionText = "Write a paragraph of 60 to 80 words describing your town using the words and connectors from the toolbox.";
			WrittenVocabularyText = "beautiful, historic, famous, local food, crowded";
			WrittenConnectorsText = "First, In addition, Because, Finally";
			WrittenGrammarText = "Use the Present Simple tense and at least 3 adjectives.";
			WrittenLineCount = 8;

			IsWrittenProductionEditorOpen = true;
		}

		[RelayCommand]
		private void SaveWrittenProduction()
		{
			var taskPayload = new
			{
				type = "writtenProduction",
				context = WrittenContextText,
				instruction = WrittenInstructionText,
				toolbox = new
				{
					vocabulary = WrittenVocabularyText,
					connectors = WrittenConnectorsText,
					grammar = WrittenGrammarText
				},
				lineCount = WrittenLineCount < 3 ? 3 : WrittenLineCount
			};

			var jsonOptions = new System.Text.Json.JsonSerializerOptions
			{
				WriteIndented = true,
				PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
			};

			string jsonString = System.Text.Json.JsonSerializer.Serialize(taskPayload, jsonOptions);

			if (ActiveCard != null && !string.IsNullOrEmpty(ActiveCard.HtmlContent))
			{
				ActiveCard.HtmlContent = AppendTaskToHtmlExamString(ActiveCard.HtmlContent, jsonString);
			}

			CloseAndResetWrittenProductionEditor();
		}

		[RelayCommand]
		private void CancelWrittenProduction()
		{
			CloseAndResetWrittenProductionEditor();
		}

		private void CloseAndResetWrittenProductionEditor()
		{
			IsWrittenProductionEditorOpen = false;
			WrittenContextText = string.Empty;
			WrittenInstructionText = string.Empty;
			WrittenVocabularyText = string.Empty;
			WrittenConnectorsText = string.Empty;
			WrittenGrammarText = string.Empty;
			WrittenLineCount = 8;
		}

		#endregion

		#endregion

		#region Navigation Commands

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		#endregion

		#region Syllabus Drawer Tree

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
		private bool _isDrawerOpen;

		public ObservableCollection<CheckableCurriculumNode> CheckableCurriculumNodes { get; } = new();

		[RelayCommand]
		private void ToggleDrawer()
		{
			IsDrawerOpen = !IsDrawerOpen;
		}

		[RelayCommand]
		private void OpenDrawer() => IsDrawerOpen = true;

		[RelayCommand]
		private void CloseDrawer() => IsDrawerOpen = false;

		public async Task LoadCurriculumTreeAsync()
		{
			// 1. Retrieve entity hierarchy
			var sequences = await RunDbAsync(async db =>
				await db.Set<SequenceModel>()
					.AsNoTracking()
					.Where(s => s.Level == SelectedGrade)
					.Include(s => s.Sections)
						.ThenInclude(sec => sec.Sessions)
					.OrderBy(s => s.SequenceIndex)
					.ToListAsync());

			// 2. Build the visual node tree
			CheckableCurriculumNodes.Clear();

			foreach (var seq in sequences)
			{
				var seqNode = new CheckableCurriculumNode
				{
					Title = string.IsNullOrWhiteSpace(seq.SequenceTitle)
						? seq.SequenceIdText
						: $"{seq.SequenceIdText}: {seq.SequenceTitle}",
					RawEntity = seq
				};

				foreach (var sec in seq.Sections.OrderBy(s => s.Id))
				{
					var secNode = new CheckableCurriculumNode
					{
						Title = string.IsNullOrWhiteSpace(sec.SectionTitle)
							? $"Section {sec.Id}"
							: sec.SectionTitle,
						RawEntity = sec,
						Parent = seqNode
					};

					foreach (var session in sec.Sessions.OrderBy(s => s.Id))
					{
						var sessionNode = new CheckableCurriculumNode
						{
							Title = string.IsNullOrWhiteSpace(session.SessionTypeName)
								? $"Session {session.Id}"
								: session.SessionTypeName,
							RawEntity = session,
							Parent = secNode
						};

						secNode.Children.Add(sessionNode);
					}

					seqNode.Children.Add(secNode);
				}

				CheckableCurriculumNodes.Add(seqNode);
			}
		}

		#endregion

		#region Library & Card Operations Commands

		[RelayCommand]
		private void OpenLibrary()
		{
			_ = FetchCardsForCurrentTermAsync();
			IsLibraryOverlayOpen = true;
		}

		[RelayCommand]
		private async Task CloseLibraryAsync()
		{
			if (ActiveCard == null) return;

			if (AvailableCards.Any(card => card.ExamTitle == ActiveCard.ExamTitle))
			{
				IsLibraryOverlayOpen = false;
				return;
			}

			if (AvailableCards.Count > 0)
			{
				ActiveCard = AvailableCards[0];
				IsLibraryOverlayOpen = false;
			}
			else
			{
				await CreateNewCardAsync();
				if (AvailableCards.Count > 0)
				{
					ActiveCard = AvailableCards[0];
				}
				IsLibraryOverlayOpen = false;
			}
		}

		[RelayCommand]
		private async Task CreateNewCardAsync()
		{
			string baseTitle = "Card Version";
			int count = AvailableCards.Count + 1;
			string newTitle = $"{baseTitle} {count}";

			while (AvailableCards.Any(c => c.ExamTitle.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
			{
				count++;
				newTitle = $"{baseTitle} {count}";
			}

			// Load default template
			string templatePath = Path.Combine(
				AppContext.BaseDirectory,
				"Assets",
				"HTMLTemplates",
				"ExamTemplate.html");

			if (!File.Exists(templatePath))
			{
				throw new FileNotFoundException(
					"The Exam template could not be found.",
					templatePath);
			}

			string templateHtml = await File.ReadAllTextAsync(templatePath);

			// Fill app-controlled fields

			templateHtml = templateHtml
				.Replace("{{TeacherName}}", WebUtility.HtmlEncode(TeacherName ?? string.Empty))
				.Replace("{{SchoolName}}", WebUtility.HtmlEncode(SchoolName ?? string.Empty))
				.Replace("{{SelectedGrade}}", WebUtility.HtmlEncode(GradeNameParser(SelectedGrade) ?? "3AP"))
				.Replace("{{SelectedTerm}}", WebUtility.HtmlEncode(SelectedTerm ?? String.Empty))
				.Replace("{{ClassName}}", WebUtility.HtmlEncode(SelectedClass ?? "A"));

			var newCard = new ExamModel
			{
				ClassroomId = _selecetdClassroomId,
				ExamTerm = SelectedTerm ?? "First",
				ExamTitle = newTitle,
				IsActiveExam = AvailableCards.Count == 0,
				HtmlContent = templateHtml
			};

			await RunDbAsync(async db =>
			{
				db.Set<ExamModel>().Add(newCard);
				await db.SaveChangesAsync();
			});

			await FetchCardsForCurrentTermAsync();
		}

		[RelayCommand]
		private void SelectCard(ExamModel? card)
		{
			if (card == null) return;

			ActiveCard = card;
			IsLibraryOverlayOpen = false;
		}

		[RelayCommand]
		private async Task ToggleSetActiveCardAsync(ExamModel? card)
		{
			try
			{
				await RunDbAsync(async db =>
				{
					var allSessionCards = await db.Set<ExamModel>()
						.Where(c => c.ExamTerm == SelectedTerm)
						.ToListAsync();

					foreach (var c in allSessionCards)
					{
						if(card != null)
							c.IsActiveExam = (c.Id == card.Id);
					}

					await db.SaveChangesAsync();
				});

				await FetchCardsForCurrentTermAsync();
			}
			catch (Exception)
			{
				// Intentionally ignored
			}
		}

		[RelayCommand]
		private async Task DuplicateCardAsync(ExamModel? card)
		{
			if (card == null) return;

			string dupTitle = $"{card.ExamTitle} (Copy)";
			int counter = 1;

			while (AvailableCards.Any(c => c.ExamTitle.Equals(dupTitle, StringComparison.OrdinalIgnoreCase)))
			{
				counter++;
				dupTitle = $"{card.ExamTitle} (Copy {counter})";
			}

			var duplicate = new ExamModel
			{
				ClassroomId = _selecetdClassroomId,
				ExamTerm = SelectedTerm,
				ExamTitle = dupTitle,
				IsActiveExam = false,
				HtmlContent = card.HtmlContent
			};

			await RunDbAsync(async db =>
			{
				db.Set<ExamModel>().Add(duplicate);
				await db.SaveChangesAsync();
			});

			await FetchCardsForCurrentTermAsync();
		}

		[RelayCommand]
		private async Task RemoveCardAsync(ExamModel? card)
		{
			if (card == null) return;

			await RunDbAsync(async db =>
			{
				if (card.IsActiveExam)
				{
					var activeReplacement = await db.Set<ExamModel>()
						.Where(c => c.ExamTerm == SelectedTerm && c.Id != card.Id)
						.FirstOrDefaultAsync();

					if (activeReplacement != null)
					{
						activeReplacement.IsActiveExam = true;
					}
				}

				var entityToRemove = await db.Set<ExamModel>().FindAsync(card.Id);
				if (entityToRemove != null)
				{
					db.Set<ExamModel>().Remove(entityToRemove);
					await db.SaveChangesAsync();
				}
			});

			await FetchCardsForCurrentTermAsync();
		}

		private async Task FetchCardsForCurrentTermAsync()
		{
			try
			{
				AvailableCards.Clear();
				OnPropertyChanged(nameof(SessionExams));

				var cards = await RunDbAsync(async db =>
					await db.Set<ExamModel>()
						.AsNoTracking()
						.Where(c => c.ExamTerm == SelectedTerm && c.ClassroomId == _selecetdClassroomId)
						.ToListAsync());

				foreach (var card in cards)
				{
					AvailableCards.Add(card);
				}
			}
			catch (Exception)
			{
				// Intentionally ignored
			}
		}

		#endregion

		#region Rename Modal Commands

		[RelayCommand]
		private void OpenRenameDialog(ExamModel? card)
		{
			if (card == null) return;

			_cardToRename = card;
			RenameInputText = card.ExamTitle;
			RenameErrorMessage = string.Empty;
			IsRenameModalOpen = true;
		}

		[RelayCommand]
		private void CancelRename()
		{
			IsRenameModalOpen = false;
			_cardToRename = null;
			RenameInputText = string.Empty;
			RenameErrorMessage = string.Empty;
		}

		[RelayCommand]
		private async Task ConfirmRenameAsync()
		{
			if (_cardToRename == null) return;

			string cleanName = RenameInputText.Trim();

			if (string.IsNullOrWhiteSpace(cleanName))
			{
				RenameErrorMessage = "Title cannot be empty.";
				return;
			}

			bool exists = AvailableCards.Any(c =>
				c.Id != _cardToRename.Id &&
				c.ExamTitle.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

			if (exists)
			{
				RenameErrorMessage = "A card with this title already exists in this lesson!";
				return;
			}

			try
			{
				int cardId = _cardToRename.Id;

				await RunDbAsync(async db =>
				{
					var dbCard = await db.Set<ExamModel>().FindAsync(cardId);
					if (dbCard != null)
					{
						dbCard.ExamTitle = cleanName;
						await db.SaveChangesAsync();
					}
				});

				_cardToRename.ExamTitle = cleanName;

				IsRenameModalOpen = false;
				_cardToRename = null;
				RenameInputText = string.Empty;
				RenameErrorMessage = string.Empty;
			}
			catch (Exception ex)
			{
				RenameErrorMessage = $"Rename error: {ex.Message}";
			}
		}

		#endregion

		#region Generate With AI Commands

		[RelayCommand]
		private async Task GenerateWithAiAsync(CancellationToken cancellationToken)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			if (IsCellEmptyById(ActiveCard.HtmlContent, "ExamContent"))
			{
				IsAiGenerating = true;

				await Task.Delay(50, cancellationToken);

				// Run heavy AI logic on background thread safely
				await Task.Run(() => ExecuteAiGenerationAsync(cancellationToken), cancellationToken);

				await SaveActiveCardContentAsync(ActiveCard.Id, ActiveCard.HtmlContent);
			}
			else
			{
				IsConfirmModalOpen = true;
			}
		}

		[RelayCommand]
		private void CancelConfirm()
		{
			IsConfirmModalOpen = false;
		}

		[RelayCommand]
		private async Task ProceedConfirmAsync(CancellationToken cancellationToken)
		{
			if (ActiveCard == null)
				return;
			else
			{
				IsConfirmModalOpen = false;
				IsAiGenerating = true;

				await Task.Delay(50, cancellationToken);

				// Run heavy AI logic on background thread safely
				await Task.Run(() => ExecuteAiGenerationAsync(cancellationToken), cancellationToken);



				await SaveActiveCardContentAsync(ActiveCard.Id, ActiveCard.HtmlContent);

			}
		}
		#endregion

		#region Private Helper Methods & Classes

		#region AI generation

		private async Task ExecuteAiGenerationAsync(CancellationToken cancellationToken)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			try
			{
				var sectionTitles = GetSelectedSectionTitles();
				ActiveSectionTitle = sectionTitles.Length > 0
				? string.Join(", ", sectionTitles)
				: "Section 01";

				var sequenceTitles = GetSelectedSequenceTitles();
				ActiveSequenceTitle = sequenceTitles.Length > 0
				? string.Join(", ", sectionTitles)
				: "Sequence 01";

				// ---------------------------------------------------------
				// SHOW INITIAL LOADING STATE
				// ---------------------------------------------------------
				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					AiStatusMessage = "Selecting grade-appropriate tasks...";

					string initialLoadingHtml = """
<div style="text-align: center; padding: 40px; font-family: sans-serif; color: #555;">
	<div class="spinner"
		 style="border: 4px solid #f3f3f3;
				border-top: 4px solid #3498db;
				border-radius: 50%;
				width: 36px;
				height: 36px;
				animation: spin 1s linear infinite;
				margin: 0 auto 15px auto;">
	</div>

	<p style="font-size: 16px; font-weight: bold; margin: 0;">
		Generating AI Exam Tasks...
	</p>

	<style>
		@keyframes spin {
			0% { transform: rotate(0deg); }
			100% { transform: rotate(360deg); }
		}
	</style>
</div>
""";

					ActiveCard.HtmlContent =
						UpdateCellContentById(
							ActiveCard.HtmlContent,
							"ExamContent",
							initialLoadingHtml);
				});

				// ---------------------------------------------------------
				// MASTER TASK REPOSITORY
				// ---------------------------------------------------------
				var availableTasks = new Dictionary<int, (string Name, Func<CancellationToken, Task> Action)>()
		{
			{ 2, ("Fill in the Blanks", GenerateFillInBlanksTaskAsync) },
			{ 3, ("Matching Task", GenerateMatchingTaskAsync) },
			{ 4, ("Word Unscramble", GenerateWordUnscrambleTaskAsync) },
			{ 7, ("Sentence Scramble", GenerateSentenceScrambleTaskAsync) },
			{ 8, ("Handwriting Task", GenerateHandwritingTaskAsync) },
			{ 9, ("Odd One Out", GenerateOddOneOutTaskAsync) },
			{ 10, ("Category Sorting", GenerateCategorySortingTaskAsync) },
			{ 11, ("Text Passage", GenerateTextPassageTaskAsync) },
			{ 12, ("True / False", GenerateTrueFalseTaskAsync) },
			{ 13, ("WH Questions", GenerateWhQuestionsTaskAsync) },
			{ 14, ("Multiple Choice", GenerateMultipleChoiceTaskAsync) },
			{ 15, ("ID / Information Card", GenerateIdCardTaskAsync) },
			{ 16, ("Table Extraction", GenerateTableTaskAsync) },
			{ 17, ("Written Production", GenerateWrittenProductionTaskAsync) }
		};

				// Text-related comprehension pool: T/F (12), WH (13), MCQ (14), ID Card (15), Table (16)
				var textRelatedPool = new List<int> { 12, 13, 14, 15, 16 };

				// ---------------------------------------------------------
				// GRADE-AWARE TASK SELECTION LOGIC (4 TASKS PER EXAM)
				// ---------------------------------------------------------
				var selectedTaskIds = new List<int>();

				if (!string.IsNullOrEmpty(SelectedGrade) && SelectedGrade.Contains('3'))
				{
					// 3rd Grade: 4 random tasks from allowed pool
					// Forbidden: 11 (Text), 12 (T/F), 14 (MCQ), 15 (ID Card), 16 (Table), 17 (Written Prod)
					var forbidden3rdGrade = new HashSet<int> { 11, 12, 14, 15, 16, 17 };

					var allowedPool = availableTasks.Keys
						.Where(id => !forbidden3rdGrade.Contains(id))
						.OrderBy(_ => Random.Shared.Next())
						.Take(4)
						.ToList();

					selectedTaskIds.AddRange(allowedPool);
				}
				else if (!string.IsNullOrEmpty(SelectedGrade) && SelectedGrade.Contains('4'))
				{
					// 4th Grade: Mandatory Text Passage (11) + 1 Text-Related Task + 2 general random tasks
					// Forbidden: 17 (Written Production)
					selectedTaskIds.Add(11); // Task 1: Text Passage

					// Task 2: Mandatory Text-Related Task
					int textRelatedTask = textRelatedPool
						.OrderBy(_ => Random.Shared.Next())
						.First();
					selectedTaskIds.Add(textRelatedTask);

					// Tasks 3 & 4: Remaining random tasks
					var forbidden4thGrade = new HashSet<int> { 11, 17, textRelatedTask };

					var remainingPool = availableTasks.Keys
						.Where(id => !forbidden4thGrade.Contains(id))
						.OrderBy(_ => Random.Shared.Next())
						.Take(2)
						.ToList();

					selectedTaskIds.AddRange(remainingPool);
				}
				else // Default / 5th Grade
				{
					// 5th Grade: Mandatory Text Passage (11) + 1 Text-Related Task + 1 general random task + Written Production (17)
					selectedTaskIds.Add(11); // Task 1: Text Passage

					// Task 2: Mandatory Text-Related Task
					int textRelatedTask = textRelatedPool
						.OrderBy(_ => Random.Shared.Next())
						.First();
					selectedTaskIds.Add(textRelatedTask);

					// Task 3: 1 random task from remaining pool
					var forbidden5thGrade = new HashSet<int> { 11, 17, textRelatedTask };

					var middleTask = availableTasks.Keys
						.Where(id => !forbidden5thGrade.Contains(id))
						.OrderBy(_ => Random.Shared.Next())
						.First();

					selectedTaskIds.Add(middleTask); // Task 3
					selectedTaskIds.Add(17);          // Task 4: Written Production last
				}

				// ---------------------------------------------------------
				// CLEAR LOADING HTML
				// ---------------------------------------------------------
				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (ActiveCard?.HtmlContent != null)
					{
						ActiveCard.HtmlContent =
							UpdateCellContentById(
								ActiveCard.HtmlContent,
								"ExamContent",
								"");
					}
				});

				// ---------------------------------------------------------
				// GENERATE SELECTED TASKS
				// ---------------------------------------------------------
				int currentTaskIndex = 1;
				int totalTasks = selectedTaskIds.Count;

				foreach (var taskId in selectedTaskIds)
				{
					cancellationToken.ThrowIfCancellationRequested();

					var task = availableTasks[taskId];

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						AiStatusMessage = $"Generating task {currentTaskIndex}/{totalTasks}: {task.Name}...";
					});

					// Execute AI generation in background thread
					await task.Action(cancellationToken);

					currentTaskIndex++;
				}
			}
			catch (OperationCanceledException)
			{
				// Generation was cancelled.
			}
			catch (Exception ex)
			{
				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					AiStatusMessage = $"Error: {ex.Message}";
				});
			}
			finally
			{
				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					IsAiGenerating = false;
					AiStatusMessage = string.Empty;
				});
			}
		}

		private async Task GenerateFillInBlanksTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Prompt focused purely on curriculum context without fixed themes
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate 3 A1-level English sentences for primary school pupils directly relevant to the curriculum context above.

	Rules:
	- For each sentence, choose ONE key vocabulary target word relevant to the context.
	- The target word must appear naturally in the sentence.
	- The target word must appear exactly once.
	- Each sentence must be different and distinct.
	- Random seed: {{Guid.NewGuid():N}}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate fill-in-the-blank practice items for A1 learners based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 3 items.
	- Each sentence must contain 5-12 words.
	- Each sentence must contain exactly one vocabulary target word.
	- The target word must appear naturally and exactly once.
	- Target words must be single words.
	- Target words must be different.
	- Sentences must be suitable for primary school pupils.
	- Use simple A1 English.
	- Do not use unnecessary punctuation inside the target word.

	Return ONLY a valid JSON object.

	Required structure:

	{
	  "instruction": "Fill in the blanks with the correct words:",
	  "items": [
		{
		  "fullSentence": "Sentence text here.",
		  "wordsToHide": "targetword"
		}
	  ]
	}
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse =
						await _geminiService.GenerateContentAsync(
							prompt: prompt,
							systemInstructionText: systemInstruction,
							cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("items", out var itemsProp) ||
						itemsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedItems = new List<(string Sentence, string TargetWord)>();

					foreach (var itemElement in itemsProp.EnumerateArray())
					{
						string sentence = itemElement.TryGetProperty("fullSentence", out var s)
							? s.GetString()?.Trim() ?? ""
							: "";

						string targetWord = itemElement.TryGetProperty("wordsToHide", out var w)
							? w.GetString()?.Trim() ?? ""
							: "";

						if (!string.IsNullOrWhiteSpace(sentence) && !string.IsNullOrWhiteSpace(targetWord))
						{
							generatedItems.Add((sentence, targetWord));
						}
					}

					if (generatedItems.Count != 3)
						continue;

					// -----------------------------------------------------
					// VALIDATION
					// -----------------------------------------------------

					bool valid = true;
					var targetWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
					var sentences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

					foreach (var (sentence, targetWord) in generatedItems)
					{
						if (targetWord.Any(char.IsWhiteSpace) ||
							!targetWords.Add(targetWord) ||
							!sentences.Add(sentence))
						{
							valid = false;
							break;
						}

						if (CountWholeWordOccurrences(sentence, targetWord) != 1)
						{
							valid = false;
							break;
						}

						int wordCount = sentence.Split(
							new[] { ' ', '\t', '\r', '\n' },
							StringSplitOptions.RemoveEmptyEntries).Length;

						if (wordCount < 5 || wordCount > 12)
						{
							valid = false;
							break;
						}
					}

					if (!valid)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Fill in the blanks with the correct words:"
						: "Fill in the blanks with the correct words:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						FillInTheBlanksInstructionText = instruction;
						EditingFillInTheBlanksItems.Clear();

						foreach (var (sentence, targetWord) in generatedItems)
						{
							EditingFillInTheBlanksItems.Add(
								new FillInTheBlanksItem
								{
									UniqueId = Guid.NewGuid().ToString("N"),
									FullSentence = sentence,
									WordsToHide = targetWord
								});
						}

						SaveFillInTheBlanksTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingFillInTheBlanksItems.Clear();
			});

			throw new InvalidOperationException(
				$"Fill-in-the-blanks generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateMatchingTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Context-driven prompt with random seed
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate exactly 4 UNIQUE matching pairs for primary school English pupils at A1 level directly relevant to the curriculum context above.

	Rules:
	- Exactly 4 pairs.
	- Every left item must have exactly one clear, logical right match.
	- Use simple A1 vocabulary suitable for young primary school learners.
	- Do not repeat words within the same column or across pairs.
	- Relationships must be clear and unambiguous.
	- Random seed: {{Guid.NewGuid():N}}

	Return ONLY valid JSON.

	Required structure:

	{
	  "instruction": "Match column A with column B:",
	  "pairs": [
		{ "left": "Apple", "right": "Red" },
		{ "left": "Banana", "right": "Yellow" },
		{ "left": "Grass", "right": "Green" },
		{ "left": "Sky", "right": "Blue" }
	  ]
	}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate high-quality A1 English matching activities based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 4 pairs.
	- Each pair must have a clear logical relationship.
	- Vocabulary must be suitable for primary school pupils.
	- Do not duplicate words in the left or right columns.

	Return ONLY a valid JSON object.
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("pairs", out var pairsProp) ||
						pairsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedPairs = new List<MatchPairItem>();

					foreach (var pairElement in pairsProp.EnumerateArray())
					{
						string left = pairElement.TryGetProperty("left", out var l)
							? l.GetString()?.Trim() ?? ""
							: "";

						string right = pairElement.TryGetProperty("right", out var r)
							? r.GetString()?.Trim() ?? ""
							: "";

						if (!string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right))
						{
							generatedPairs.Add(new MatchPairItem
							{
								UniqueId = Guid.NewGuid().ToString("N"),
								LeftText = left,
								RightText = right
							});
						}
					}

					if (generatedPairs.Count != 4)
						continue;

					// -----------------------------------------------------
					// VALIDATION
					// -----------------------------------------------------

					bool valid = true;
					var leftWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
					var rightWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

					foreach (var pair in generatedPairs)
					{
						if (!leftWords.Add(pair.LeftText) || !rightWords.Add(pair.RightText))
						{
							valid = false;
							break;
						}
					}

					if (!valid)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Match column A with column B:"
						: "Match column A with column B:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						MatchInstructionText = instruction;
						EditingMatchPairs.Clear();

						foreach (var pair in generatedPairs)
						{
							EditingMatchPairs.Add(pair);
						}

						ShuffleMatchPairs();
						SaveMatchTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingMatchPairs.Clear();
			});

			throw new InvalidOperationException(
				$"Matching task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateWordUnscrambleTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Context-driven prompt with random seed
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate exactly 3 simple vocabulary words for primary school English pupils at A1 level directly relevant to the curriculum context above.

	Rules:
	- Words must be common A1 vocabulary appropriate for young learners based on the context.
	- Each word must contain between 3 and 10 letters.
	- Do not repeat words.
	- Do not include spaces or punctuation inside any word.
	- Random seed: {{Guid.NewGuid():N}}

	Return ONLY valid JSON.

	Required structure:

	{
	  "instruction": "Unscramble the letters to write the correct words:",
	  "words": [
		"APPLE",
		"BANANA",
		"SCHOOL"
	  ]
	}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate simple A1 English word unscramble exercises for primary school pupils based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 3 words.
	- Words must be suitable for young learners.
	- Every word must contain between 3 and 10 letters.
	- Words must be single words without spaces or special characters.
	- Words must be unique.

	Return ONLY a valid JSON object.
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("words", out var wordsProp) ||
						wordsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedWords = new List<string>();

					foreach (var wordElement in wordsProp.EnumerateArray())
					{
						string word = wordElement.GetString()?.Trim() ?? "";

						if (!string.IsNullOrWhiteSpace(word))
						{
							generatedWords.Add(word.ToUpperInvariant());
						}
					}

					if (generatedWords.Count != 3)
						continue;

					// -----------------------------------------------------
					// VALIDATION
					// -----------------------------------------------------

					bool valid = true;
					var uniqueWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

					foreach (string word in generatedWords)
					{
						// Must be a single word, between 3 and 10 characters, and non-duplicate
						if (word.Any(char.IsWhiteSpace) ||
							word.Length < 3 ||
							word.Length > 10 ||
							!uniqueWords.Add(word))
						{
							valid = false;
							break;
						}
					}

					if (!valid)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Unscramble the letters to write the correct words:"
						: "Unscramble the letters to write the correct words:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(async () =>
					{
						WordUnscrambleInstruction = instruction;
						WordUnscrambleItems.Clear();

						foreach (string word in generatedWords)
						{
							WordUnscrambleItems.Add(new WordUnscrambleItemViewModel(word));
						}

						await SaveWordUnscrambleTaskAsync();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				WordUnscrambleItems.Clear();
			});

			throw new InvalidOperationException(
				$"Word unscramble task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateSentenceScrambleTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Context-driven prompt with random seed
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate exactly 2 simple English sentences for primary school pupils at A1 level directly relevant to the curriculum context above.

	Rules:
	- Each sentence must contain 5 to 10 words.
	- Use simple vocabulary suitable for young learners.
	- Sentences must be grammatically correct.
	- Sentences must be distinct and non-repetitive.
	- Random seed: {{Guid.NewGuid():N}}

	Return ONLY valid JSON.

	Required structure:

	{
	  "instruction": "Unscramble the words to make correct sentences:",
	  "sentences": [
		"My name is Amine.",
		"I love my school."
	  ]
	}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate A1 English sentence-scramble activities for primary school pupils based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 2 sentences.
	- Each sentence must contain between 5 and 10 words.
	- Sentences must be grammatically correct and suitable for young learners.
	- Sentences must be unique.

	Return ONLY a valid JSON object.
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("sentences", out var sentencesProp) ||
						sentencesProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedSentences = new List<string>();

					foreach (var sentenceElement in sentencesProp.EnumerateArray())
					{
						string sentence = sentenceElement.GetString()?.Trim() ?? "";

						if (!string.IsNullOrWhiteSpace(sentence))
						{
							generatedSentences.Add(sentence);
						}
					}

					if (generatedSentences.Count != 2)
						continue;

					// -----------------------------------------------------
					// VALIDATION
					// -----------------------------------------------------

					bool valid = true;
					var uniqueSentences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

					foreach (string sentence in generatedSentences)
					{
						int wordCount = sentence.Split(
							new[] { ' ', '\t', '\r', '\n' },
							StringSplitOptions.RemoveEmptyEntries).Length;

						// Each sentence must be 5-10 words and non-duplicate
						if (wordCount < 5 || wordCount > 10 || !uniqueSentences.Add(sentence))
						{
							valid = false;
							break;
						}
					}

					if (!valid)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Unscramble the words to make correct sentences:"
						: "Unscramble the words to make correct sentences:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(async () =>
					{
						SentenceScrambleInstruction = instruction;
						SentenceScrambleItems.Clear();

						foreach (string sentence in generatedSentences)
						{
							SentenceScrambleItems.Add(new SentenceScrambleItemViewModel(sentence));
						}

						await SaveSentenceScrambleTaskAsync();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				SentenceScrambleItems.Clear();
			});

			throw new InvalidOperationException(
				$"Sentence scramble task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateHandwritingTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Context-driven prompt with random seed
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate exactly 2 simple English sentences for handwriting practice for primary school pupils at A1 level directly relevant to the curriculum context above.

	Rules:
	- Each sentence must contain 4 to 8 words.
	- Use very simple vocabulary suitable for young learners.
	- Sentences must be grammatically correct.
	- Sentences must be distinct and non-repetitive.
	- modeIndex must be 0.
	- Random seed: {{Guid.NewGuid():N}}

	Return ONLY valid JSON.

	Required structure:

	{
	  "modeIndex": 0,
	  "instruction": "Write neatly on the lines:",
	  "lines": [
		"This is my family.",
		"I love my school."
	  ]
	}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate handwriting practice material for primary school English pupils based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 2 sentences.
	- Each sentence must contain between 4 and 8 words.
	- modeIndex must be 0.
	- Sentences must be suitable for young learners.
	- Sentences must be unique.

	Return ONLY a valid JSON object.
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("lines", out var linesProp) ||
						linesProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedLines = new List<string>();

					foreach (var lineElement in linesProp.EnumerateArray())
					{
						string text = lineElement.GetString()?.Trim() ?? "";

						if (!string.IsNullOrWhiteSpace(text))
						{
							generatedLines.Add(text);
						}
					}

					if (generatedLines.Count != 2)
						continue;

					// -----------------------------------------------------
					// VALIDATION
					// -----------------------------------------------------

					bool valid = true;
					var uniqueLines = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

					foreach (string line in generatedLines)
					{
						int wordCount = line.Split(
							new[] { ' ', '\t', '\r', '\n' },
							StringSplitOptions.RemoveEmptyEntries).Length;

						// Each line must be 4-8 words and non-duplicate
						if (wordCount < 4 || wordCount > 8 || !uniqueLines.Add(line))
						{
							valid = false;
							break;
						}
					}

					if (!valid)
						continue;

					int modeIndex = root.TryGetProperty("modeIndex", out var modeProp) &&
						modeProp.ValueKind == JsonValueKind.Number
							? modeProp.GetInt32()
							: 0;

					if (modeIndex < 0 || modeIndex > 2)
						modeIndex = 0;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Write neatly on the lines:"
						: "Write neatly on the lines:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						SelectedHandwritingModeIndex = modeIndex;
						HandwritingInstructionText = instruction;

						EditingHandwritingLines.Clear();

						for (int i = 0; i < generatedLines.Count; i++)
						{
							EditingHandwritingLines.Add(new HandwritingLineItem
							{
								UniqueId = Guid.NewGuid().ToString("N"),
								LineNumber = i + 1,
								Text = generatedLines[i]
							});
						}

						SaveHandwritingTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingHandwritingLines.Clear();
			});

			throw new InvalidOperationException(
				$"Handwriting task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateOddOneOutTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Context-driven prompt with random seed
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate exactly 3 NEW Odd One Out groups for primary school English pupils at A1 level directly relevant to the curriculum context above.

	Rules:
	- Exactly 3 groups.
	- Each group contains exactly 4 words.
	- Exactly 1 word is the odd one out.
	- The other 3 words must clearly belong to the same category.
	- The odd word must be an obvious semantic outlier.
	- Use simple A1 vocabulary.
	- Generate different categories across the groups.
	- The odd word must appear exactly once in its group's words array.
	- Random seed: {{Guid.NewGuid():N}}

	Return ONLY valid JSON.

	Required structure:

	{
	  "instruction": "Read and cross the odd word out.",
	  "groups": [
		{
		  "words": ["Apple", "Banana", "Bus", "Peach"],
		  "oddWord": "Bus"
		}
	  ]
	}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate simple Odd One Out activities for primary school English pupils based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 3 groups.
	- Exactly 4 words per group.
	- Exactly one odd word per group.
	- The odd word must actually be present in the words array.
	- The odd word must occur only once per group.

	Return ONLY a valid JSON object.
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("groups", out var groupsProp) ||
						groupsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedGroups = new List<(List<string> Words, string OddWord)>();

					foreach (var groupElement in groupsProp.EnumerateArray())
					{
						var words = new List<string>();

						if (groupElement.TryGetProperty("words", out var wordsProp) &&
							wordsProp.ValueKind == JsonValueKind.Array)
						{
							foreach (var wordElement in wordsProp.EnumerateArray())
							{
								string word = wordElement.GetString()?.Trim() ?? "";

								if (!string.IsNullOrWhiteSpace(word))
									words.Add(word);
							}
						}

						string oddWord = groupElement.TryGetProperty("oddWord", out var oddProp)
							? oddProp.GetString()?.Trim() ?? ""
							: "";

						// -----------------------------------------------------
						// VALIDATION PER GROUP
						// -----------------------------------------------------

						bool hasFourWords = words.Count == 4;
						bool wordsAreUnique = words.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4;
						bool oddWordExistsExactlyOnce = words.Count(w =>
							string.Equals(w, oddWord, StringComparison.OrdinalIgnoreCase)) == 1;

						if (hasFourWords && wordsAreUnique && !string.IsNullOrWhiteSpace(oddWord) && oddWordExistsExactlyOnce)
						{
							generatedGroups.Add((words, oddWord));
						}
					}

					if (generatedGroups.Count != 3)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Read and cross the odd word out."
						: "Read and cross the odd word out.";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(async () =>
					{
						OddOneOutInstruction = instruction;
						OddOneOutGroups.Clear();

						foreach (var group in generatedGroups)
						{
							OddOneOutGroups.Add(new OddOneOutGroupItemViewModel
							{
								WordsRawText = string.Join(", ", group.Words),
								OddWord = group.OddWord
							});
						}

						await SaveOddOneOutTaskAsync();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				OddOneOutGroups.Clear();
			});

			throw new InvalidOperationException(
				$"Odd One Out task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateCategorySortingTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			// Build context header
			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Context-driven prompt with random seed
			string prompt = $$"""
	Curriculum Context:
	{{contextInfo}}

	Generate exactly 2 sorting categories for primary school English learners at A1 level directly relevant to the curriculum context above.

	Rules:
	- Exactly 2 categories.
	- Exactly 3 items in each category.
	- Items must clearly belong to their category.
	- Use simple A1 vocabulary suitable for young learners.
	- Categories must be distinct and non-overlapping.
	- Do not use ambiguous items.
	- sortingModeIndex must be 0.
	- Random seed: {{Guid.NewGuid():N}}

	Return ONLY valid JSON.

	Required structure:

	{
	  "sortingModeIndex": 0,
	  "categories": [
		{
		  "categoryName": "Animals",
		  "colorOrCode": "Red",
		  "items": ["Cat", "Dog", "Lion"]
		},
		{
		  "categoryName": "Fruits",
		  "colorOrCode": "Green",
		  "items": ["Apple", "Banana", "Orange"]
		}
	  ]
	}
	""";

			string systemInstruction = """
	You are Teacher Mate AI, an assistant for primary school English teachers.

	Generate category-sorting activities for primary school English pupils based on the provided curriculum context.

	STRICT RULES:
	- Generate exactly 2 categories.
	- Exactly 3 items per category.
	- Items must clearly belong to their category.
	- sortingModeIndex must be 0.
	- Category names and items must be simple, distinct, and unambiguous.

	Return ONLY a valid JSON object.
	""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("categories", out var categoriesProp) ||
						categoriesProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedGroups = new List<CategoryGroupItemViewModel>();

					foreach (var categoryElement in categoriesProp.EnumerateArray())
					{
						string name = categoryElement.TryGetProperty("categoryName", out var n)
							? n.GetString()?.Trim() ?? ""
							: "";

						string color = categoryElement.TryGetProperty("colorOrCode", out var c)
							? c.GetString()?.Trim() ?? ""
							: "";

						var items = new List<string>();

						if (categoryElement.TryGetProperty("items", out var itemsProp) &&
							itemsProp.ValueKind == JsonValueKind.Array)
						{
							foreach (var itemElement in itemsProp.EnumerateArray())
							{
								string item = itemElement.GetString()?.Trim() ?? "";

								if (!string.IsNullOrWhiteSpace(item))
									items.Add(item);
							}
						}

						// -----------------------------------------------------
						// VALIDATION PER CATEGORY
						// -----------------------------------------------------

						bool hasThreeItems = items.Count == 3;
						bool itemsAreUnique = items.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3;

						if (!string.IsNullOrWhiteSpace(name) && hasThreeItems && itemsAreUnique)
						{
							generatedGroups.Add(new CategoryGroupItemViewModel
							{
								CategoryName = name,
								ColorOrCode = color,
								CategoryItemsRawText = string.Join(", ", items)
							});
						}
					}

					// Validate category count and uniqueness of category names
					bool uniqueCategoryNames = generatedGroups
						.Select(g => g.CategoryName)
						.Distinct(StringComparer.OrdinalIgnoreCase)
						.Count() == 2;

					if (generatedGroups.Count != 2 || !uniqueCategoryNames)
						continue;

					int modeIndex = root.TryGetProperty("sortingModeIndex", out var modeProp) &&
						modeProp.ValueKind == JsonValueKind.Number
							? modeProp.GetInt32()
							: 0;

					if (modeIndex < 0 || modeIndex > 2)
						modeIndex = 0;

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(async () =>
					{
						SelectedSortingModeIndex = modeIndex;

						DetachCategoryGroupListeners();
						CategoryGroups.Clear();

						foreach (var group in generatedGroups)
						{
							if (string.IsNullOrWhiteSpace(group.ColorOrCode))
							{
								group.ColorOrCode = GetDefaultColorName(CategoryGroups.Count);
							}

							group.PropertyChanged += OnCategoryGroupItemPropertyChanged;
							CategoryGroups.Add(group);
						}

						AttachCategoryGroupListeners();
						UpdateInstructionHeader();

						await SaveCategoryTaskAsync();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				DetachCategoryGroupListeners();
				CategoryGroups.Clear();
			});

			throw new InvalidOperationException(
				$"Category sorting task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateIdCardTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Extract generated text passage content if present
			string passageText = !string.IsNullOrWhiteSpace(_textContent) ? _textContent : string.Empty;

			string passageContext = !string.IsNullOrWhiteSpace(passageText)
				? $"Reading Passage Context:\n\"{passageText}\"\n\nTask Requirement: Create an ID / Information Card based specifically on the details provided in the passage above (e.g., extract the person's name, age, pet, color, etc.)."
				: "Task Requirement: Create a general ID / Information Card for primary school English pupils.";

			string prompt = $$"""
Curriculum Context:
{{contextInfo}}

{{passageContext}}

Rules:
- Generate an appropriate instruction string (e.g., "Read the text carefully and complete the information card:").
- Generate a card title matching the subject (e.g., "Student Profile", "Identity Card", "Pet Card").
- Generate 4 to 6 relevant field labels corresponding to the information present in the text passage (e.g., "Name:", "Age:", "Pet:", "Favorite Color:").
- Field labels must be concise, relevant to young A1 learners, and formatted nicely.
- Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON.

Required structure:

{
  "instruction": "Read the text carefully and complete the information card:",
  "title": "Information Card",
  "fields": [
    { "label": "Full Name:" },
    { "label": "Age:" },
    { "label": "Country:" },
    { "label": "Favorite Food:" }
  ]
}
""";

			string systemInstruction = """
You are Teacher Mate AI, an assistant for primary school English teachers.

Generate high-quality A1 English Information Card tasks based on the provided text passage or curriculum context.

STRICT RULES:
- Generate 4 to 6 field labels directly extractable from the provided reading passage (if available).
- Field labels should end with a colon or be clear attribute names.

Return ONLY a valid JSON object.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("fields", out var fieldsProp) ||
						fieldsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedFields = new List<IdCardFieldItemViewModel>();

					foreach (var fieldElement in fieldsProp.EnumerateArray())
					{
						string label = string.Empty;
						if (fieldElement.TryGetProperty("label", out var l))
						{
							label = l.GetString()?.Trim() ?? "";
						}

						if (!string.IsNullOrWhiteSpace(label))
						{
							generatedFields.Add(new IdCardFieldItemViewModel
							{
								FieldLabel = label
							});
						}
					}

					if (generatedFields.Count < 3)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Read the text carefully and complete the information card:"
						: "Read the text carefully and complete the information card:";

					string title = root.TryGetProperty("title", out var titleProp)
						? titleProp.GetString()?.Trim() ?? "Information Card"
						: "Information Card";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						IdCardInstructionText = instruction;
						IdCardTitle = title;
						EditingIdCardFields.Clear();

						foreach (var field in generatedFields)
						{
							EditingIdCardFields.Add(field);
						}

						SaveIdCardTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingIdCardFields.Clear();
			});

			throw new InvalidOperationException(
				$"ID Card task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateTableTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Extract generated text passage content if present
			string passageText = !string.IsNullOrWhiteSpace(_textContent) ? _textContent : string.Empty;

			string passageContext = !string.IsNullOrWhiteSpace(passageText)
				? $"Reading Passage Context:\n\"{passageText}\"\n\nTask Requirement: Create a Table Extraction exercise based specifically on extracting structured information from the reading passage above."
				: "Task Requirement: Create a general Table Extraction exercise for primary school English pupils.";

			string prompt = $$"""
Curriculum Context:
{{contextInfo}}

{{passageContext}}

Rules:
- Generate an instruction string for a table extraction exercise (e.g., "Read the text carefully and complete the table:").
- Set rowCount to an integer between 2 and 5 corresponding to the entities/items mentioned in the passage (or standard rows needed).
- Generate 3 to 5 clear, concise table column headers directly matching information provided in the passage (e.g., "Name", "Age", "Pet", "City").
- Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON.

Required structure:

{
  "instruction": "Read the text carefully and complete the table:",
  "rowCount": 3,
  "columns": [
    { "headerName": "Name" },
    { "headerName": "Age" },
    { "headerName": "City" }
  ]
}
""";

			string systemInstruction = """
You are Teacher Mate AI, an assistant for primary school English teachers.

Generate high-quality A1 English Table Extraction tasks with clear column headers directly extractable from the provided text passage or curriculum context.

STRICT RULES:
- Column headers must directly align with details mentioned in the provided text passage (if present).
- Generate 3 to 5 column headers appropriate for A1 primary school learners.
- Set rowCount to an integer between 2 and 6.

Return ONLY a valid JSON object.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("columns", out var colsProp) ||
						colsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedColumns = new List<TableColumnItemViewModel>();

					foreach (var colElement in colsProp.EnumerateArray())
					{
						string headerName = string.Empty;
						if (colElement.TryGetProperty("headerName", out var h))
						{
							headerName = h.GetString()?.Trim() ?? "";
						}
						else if (colElement.ValueKind == JsonValueKind.String)
						{
							headerName = colElement.GetString()?.Trim() ?? "";
						}

						if (!string.IsNullOrWhiteSpace(headerName))
						{
							generatedColumns.Add(new TableColumnItemViewModel
							{
								HeaderName = headerName
							});
						}
					}

					if (generatedColumns.Count < 2)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Read the text carefully and complete the table:"
						: "Read the text carefully and complete the table:";

					int rowCount = root.TryGetProperty("rowCount", out var rcProp) && rcProp.TryGetInt32(out int rc)
						? Math.Clamp(rc, 1, 10)
						: 4;

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						TableInstructionText = instruction;
						TableRowCount = rowCount;
						EditingTableColumns.Clear();

						foreach (var column in generatedColumns)
						{
							EditingTableColumns.Add(column);
						}

						SaveTableTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingTableColumns.Clear();
			});

			throw new InvalidOperationException(
				$"Table Extraction task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateMultipleChoiceTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Extract generated text passage content if present
			string passageText = !string.IsNullOrWhiteSpace(_textContent) ? _textContent : string.Empty;

			string passageContext = !string.IsNullOrWhiteSpace(passageText)
				? $"Reading Passage Context:\n\"{passageText}\"\n\nTask Requirement: Generate reading comprehension questions based specifically on the facts provided in the passage above."
				: "Task Requirement: Generate general A1 multiple choice questions based on the curriculum context.";

			string prompt = $$"""
Curriculum Context:
{{contextInfo}}

{{passageContext}}

Rules:
- Generate 3 to 4 multiple choice questions suitable for young A1 learners.
- If a text passage is provided, questions MUST directly test comprehension of that passage.
- Each question must have 3 or 4 options.
- EXACTLY ONE option per question must be correct (isCorrect = true), and the others false.
- Vocabulary and questions must be clear, concise, and age-appropriate.
- Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON.

Required structure:

{
  "instruction": "Choose the correct answer for each question:",
  "questions": [
    {
      "question": "How old is Tom?",
      "options": [
        { "text": "Eight years old", "isCorrect": true },
        { "text": "Ten years old", "isCorrect": false },
        { "text": "Five years old", "isCorrect": false }
      ]
    }
  ]
}
""";

			string systemInstruction = """
You are Teacher Mate AI, an assistant for primary school English teachers.

Generate high-quality A1 English Multiple Choice comprehension activities based on the provided text passage or curriculum context.

STRICT RULES:
- If a reading passage is provided, base all questions directly on its facts.
- Generate 3 to 4 questions.
- Each question must have 3 to 4 options.
- Exactly one option per question must have "isCorrect": true.

Return ONLY a valid JSON object.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("questions", out var questionsProp) ||
						questionsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedQuestions = new List<MultipleChoiceQuestionViewModel>();

					foreach (var qElement in questionsProp.EnumerateArray())
					{
						string qText = qElement.TryGetProperty("question", out var q)
							? q.GetString()?.Trim() ?? ""
							: "";

						if (string.IsNullOrWhiteSpace(qText))
							continue;

						if (!qElement.TryGetProperty("options", out var optsProp) ||
							optsProp.ValueKind != JsonValueKind.Array)
						{
							continue;
						}

						var questionViewModel = new MultipleChoiceQuestionViewModel
						{
							QuestionText = qText
						};

						// Clear default options initialized by constructor if any
						questionViewModel.Options.Clear();

						bool hasCorrectOption = false;

						foreach (var optElement in optsProp.EnumerateArray())
						{
							string optText = optElement.TryGetProperty("text", out var t)
								? t.GetString()?.Trim() ?? ""
								: "";

							bool isCorrect = optElement.TryGetProperty("isCorrect", out var ic) && ic.GetBoolean();

							if (!string.IsNullOrWhiteSpace(optText))
							{
								var optionItem = new MultipleChoiceOptionViewModel
								{
									OptionText = optText,
									IsCorrect = isCorrect
								};

								if (isCorrect)
									hasCorrectOption = true;

								questionViewModel.Options.Add(optionItem);
							}
						}

						// Ensure at least 2 options and at least 1 correct answer
						if (questionViewModel.Options.Count >= 2)
						{
							if (!hasCorrectOption && questionViewModel.Options.Count > 0)
							{
								questionViewModel.Options[0].IsCorrect = true;
							}

							generatedQuestions.Add(questionViewModel);
						}
					}

					if (generatedQuestions.Count == 0)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Choose the correct answer for each question:"
						: "Choose the correct answer for each question:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						MultipleChoiceInstructionText = instruction;
						EditingMultipleChoiceQuestions.Clear();

						foreach (var question in generatedQuestions)
						{
							EditingMultipleChoiceQuestions.Add(question);
						}

						SaveMultipleChoiceTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingMultipleChoiceQuestions.Clear();
			});

			throw new InvalidOperationException(
				$"Multiple Choice task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateWhQuestionsTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Extract generated text passage content if present
			string passageText = !string.IsNullOrWhiteSpace(_textContent) ? _textContent : string.Empty;

			string passageContext = !string.IsNullOrWhiteSpace(passageText)
				? $"Reading Passage Context:\n\"{passageText}\"\n\nTask Requirement: Generate open-ended WH questions based specifically on the facts provided in the reading passage above."
				: "Task Requirement: Generate general A1 open-ended WH questions based on the curriculum context.";

			string prompt = $$"""
Curriculum Context:
{{contextInfo}}

{{passageContext}}

Rules:
- Generate 3 to 5 open-ended WH-questions (What, Where, When, Who, Why, How) suited for young A1 learners.
- If a text passage is provided, questions MUST directly ask about details in that passage (e.g., "Where does Tom live?", "Who is Spot?").
- For each question, specify "lines" as an integer between 1 and 3 for student writing space.
- Keep vocabulary clear, simple, and age-appropriate.
- Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON.

Required structure:

{
  "instruction": "Answer the following questions in complete sentences:",
  "questions": [
    { "question": "Where does Tom live?", "lines": 2 },
    { "question": "What is his dog's name?", "lines": 1 },
    { "question": "When does Tom play in the garden?", "lines": 2 }
  ]
}
""";

			string systemInstruction = """
You are Teacher Mate AI, an assistant for primary school English teachers.

Generate high-quality A1 English open-ended WH questions based on the provided text passage or curriculum context.

STRICT RULES:
- If a reading passage is provided, base all questions directly on its facts.
- Generate 3 to 5 age-appropriate WH questions (What, Where, Who, When, Why, How).
- Set lines between 1 and 4 for each question.

Return ONLY a valid JSON object.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("questions", out var questionsProp) ||
						questionsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedQuestions = new List<WhQuestionItemViewModel>();

					foreach (var qElement in questionsProp.EnumerateArray())
					{
						string qText = qElement.TryGetProperty("question", out var q)
							? q.GetString()?.Trim() ?? ""
							: "";

						int lines = qElement.TryGetProperty("lines", out var l) && l.TryGetInt32(out int lineCount)
							? Math.Clamp(lineCount, 1, 10)
							: 2;

						if (!string.IsNullOrWhiteSpace(qText))
						{
							generatedQuestions.Add(new WhQuestionItemViewModel
							{
								QuestionText = qText,
								AnswerLines = lines
							});
						}
					}

					if (generatedQuestions.Count < 2)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Answer the following questions in complete sentences:"
						: "Answer the following questions in complete sentences:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						WhQuestionsInstructionText = instruction;
						EditingWhQuestionItems.Clear();

						foreach (var item in generatedQuestions)
						{
							EditingWhQuestionItems.Add(item);
						}

						SaveWhQuestionsTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingWhQuestionItems.Clear();
			});

			throw new InvalidOperationException(
				$"WH Questions task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateTrueFalseTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			// Extract generated text passage content if present
			string passageText = !string.IsNullOrWhiteSpace(_textContent) ? _textContent : string.Empty;

			string passageContext = !string.IsNullOrWhiteSpace(passageText)
				? $"Reading Passage Context:\n\"{passageText}\"\n\nTask Requirement: Generate True/False statements based specifically on the facts provided in the reading passage above."
				: "Task Requirement: Generate general A1 True/False statements based on the curriculum context.";

			string prompt = $$"""
Curriculum Context:
{{contextInfo}}

{{passageContext}}

Rules:
- Generate 4 to 6 clear statements suitable for young A1 learners.
- If a text passage is provided, statements MUST directly evaluate facts in that passage (e.g., true facts vs altered details).
- For each statement, specify boolean "isTrue" (true or false).
- Provide a balanced mix of true and false statements.
- Vocabulary must be clear, simple, and directly relevant to the reading passage.
- Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON.

Required structure:

{
  "instruction": "Read the statements carefully and write True or False:",
  "statements": [
    { "statement": "Tom lives in a big yellow house.", "isTrue": true },
    { "statement": "Tom has a big cat named Spot.", "isTrue": false },
    { "statement": "Tom plays in the garden every morning.", "isTrue": true },
    { "statement": "Tom is ten years old.", "isTrue": false }
  ]
}
""";

			string systemInstruction = """
You are Teacher Mate AI, an assistant for primary school English teachers.

Generate high-quality A1 English True/False comprehension activities with a balanced set of accurate and false statements based on the provided text passage or curriculum context.

STRICT RULES:
- If a reading passage is provided, base all statements directly on its facts.
- Generate 4 to 6 age-appropriate statements.
- Include a balanced mix of true and false items.

Return ONLY a valid JSON object.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					if (!root.TryGetProperty("statements", out var statementsProp) ||
						statementsProp.ValueKind != JsonValueKind.Array)
					{
						continue;
					}

					var generatedStatements = new List<TrueFalseItemViewModel>();

					foreach (var stmtElement in statementsProp.EnumerateArray())
					{
						string stmtText = stmtElement.TryGetProperty("statement", out var s)
							? s.GetString()?.Trim() ?? ""
							: "";

						bool isTrue = stmtElement.TryGetProperty("isTrue", out var it) && it.GetBoolean();

						if (!string.IsNullOrWhiteSpace(stmtText))
						{
							generatedStatements.Add(new TrueFalseItemViewModel
							{
								StatementText = stmtText,
								IsTrue = isTrue
							});
						}
					}

					if (generatedStatements.Count < 2)
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Read the statements carefully and select True or False:"
						: "Read the statements carefully and select True or False:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						TrueFalseInstructionText = instruction;
						EditingTrueFalseItems.Clear();

						foreach (var item in generatedStatements)
						{
							EditingTrueFalseItems.Add(item);
						}

						SaveTrueFalseTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingTrueFalseItems.Clear();
			});

			throw new InvalidOperationException(
				$"True/False task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private async Task GenerateTextPassageTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSectionTitle)
			? "General Primary English (Algerian Primary Curriculum: Grade 4 & Grade 5)"
			: $"Topic: {ActiveSectionTitle}";

			string prompt = $$"""
Target Audience: Algerian Primary School pupils (Grade 4 and Grade 5 - A1 level).
Topic Context:
{{contextInfo}}

Instructions:
1. Generate an ORIGINAL short reading passage (3 to 6 simple sentences) directly related to the Topic Context provided above.
2. DO NOT use or adapt example texts; construct a completely new passage based on the topic.
3. Use vocabulary and grammar relevant to Algerian 4th and 5th-grade English learners.
4. Use Present Simple or Present Continuous tenses with simple sentence structures.

Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON in the exact format shown below:

{
  "instruction": "Read the passage carefully.",
  "content": "<YOUR_GENERATED_PASSAGE_HERE>"
}
""";

			string systemInstruction = """
You are Teacher Mate AI, a specialized assistant for primary school English teachers in Algeria.

Your task is to generate original, age-appropriate A1 English reading passages tailored for 4th and 5th-grade Algerian primary pupils.

STRICT RULES:
- ALWAYS generate new, unique content strictly based on the provided Topic Context.
- NEVER copy, adapt, or output text from example prompts.
- Keep passages between 3 to 6 sentences using simple, clear A1 English.
- Return ONLY a raw valid JSON object. No Markdown headers, no wrappers, and no conversational text.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					string content = root.TryGetProperty("content", out var contentProp)
						? contentProp.GetString()?.Trim() ?? ""
						: "";

					if (string.IsNullOrWhiteSpace(content))
						continue;

					string instruction = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? "Read the passage carefully and answer the questions below:"
						: "Read the passage carefully and answer the questions below:";

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						// Clean up previous image if exists
						RemoveLocalPassageImageFile();

						// Re-instantiate the stateful ViewModel
						EditingTextPassage = new TextPassageItemViewModel
						{
							InstructionText = instruction,
							Content = content,
							ImagePath = null,
							Image = null
						};

						_textContent = content;
						SaveTextPassageTask();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				EditingTextPassage = new TextPassageItemViewModel();
			});

			throw new InvalidOperationException(
				$"Text Passage task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private string ExtractJsonFromText(string text)
		{
			if (string.IsNullOrWhiteSpace(text))
				return "{}";

			string cleaned = text.Trim();

			// ---------------------------------------------------------
			// Remove Markdown code fences
			// ---------------------------------------------------------
			if (cleaned.StartsWith(
					"```json",
					StringComparison.OrdinalIgnoreCase))
			{
				cleaned = cleaned.Substring(7);
			}
			else if (cleaned.StartsWith("```"))
			{
				cleaned = cleaned.Substring(3);
			}

			if (cleaned.EndsWith("```"))
			{
				cleaned = cleaned.Substring(
					0,
					cleaned.Length - 3);
			}

			cleaned = cleaned.Trim();

			// ---------------------------------------------------------
			// Locate JSON object or array
			// ---------------------------------------------------------
			int firstObject = cleaned.IndexOf('{');
			int lastObject = cleaned.LastIndexOf('}');

			int firstArray = cleaned.IndexOf('[');
			int lastArray = cleaned.LastIndexOf(']');

			bool hasObject =
				firstObject >= 0 &&
				lastObject > firstObject;

			bool hasArray =
				firstArray >= 0 &&
				lastArray > firstArray;

			if (hasObject &&
				(!hasArray || firstObject < firstArray))
			{
				return cleaned.Substring(
					firstObject,
					lastObject - firstObject + 1);
			}

			if (hasArray)
			{
				return cleaned.Substring(
					firstArray,
					lastArray - firstArray + 1);
			}

			return cleaned;
		}

		private async Task GenerateWrittenProductionTaskAsync(CancellationToken ct)
		{
			if (ActiveCard?.HtmlContent == null)
				return;

			string contextInfo = string.IsNullOrWhiteSpace(ActiveSequenceTitle) && string.IsNullOrWhiteSpace(ActiveSectionTitle)
				? "General A1 Primary English"
				: $"Sequence: {ActiveSequenceTitle}\nSection: {ActiveSectionTitle}";

			string prompt = $$"""
Curriculum Context:
{{contextInfo}}

Generate a Written Production task with a context, helper toolbox, and final instruction for primary school English pupils at A1 level.

Rules:
- Context: A short situation/prompt inviting the student to write (1-2 sentences).
- Instruction: Clear bottom-line task instruction (e.g. word count target or focus).
- Toolbox:
  - vocabulary: 4-6 helpful words/phrases comma-separated.
  - connectors: 3-4 simple linking words (e.g., First, And, Because, In addition).
  - grammar: 1-2 concise grammar/structure hints (e.g., Use Present Simple tense).
- lineCount: An integer between 6 and 12 indicating writing lines needed.
- Random seed: {{Guid.NewGuid():N}}

Return ONLY valid JSON.

Required structure:

{
  "context": "Your new pen pal from London wants to know all about your daily morning routine.",
  "instruction": "Write a short paragraph of 40 to 60 words describing what you do every morning using the toolbox hints.",
  "toolbox": {
    "vocabulary": "wake up, brush teeth, breakfast, school bag, walk",
    "connectors": "First, Then, After that, Finally",
    "grammar": "Use the Present Simple tense (I wake up, I eat)."
  },
  "lineCount": 8
}
""";

			string systemInstruction = """
You are Teacher Mate AI, an assistant for primary school English teachers.

Generate high-quality A1 English written production prompts equipped with vocabulary, connector, and grammar helper toolboxes.

STRICT RULES:
- Content must be strictly age-appropriate for primary school learners.
- The instruction must be clear and explicit.
- The toolbox must provide direct assistance for the writing topic.

Return ONLY a valid JSON object.
""";

			const int maxAttempts = 3;
			Exception? lastException = null;

			for (int attempt = 1; attempt <= maxAttempts; attempt++)
			{
				ct.ThrowIfCancellationRequested();

				try
				{
					string rawJsonResponse = await _geminiService.GenerateContentAsync(
						prompt: prompt,
						systemInstructionText: systemInstruction,
						cancellationToken: ct);

					ct.ThrowIfCancellationRequested();

					if (string.IsNullOrWhiteSpace(rawJsonResponse))
						continue;

					string cleanedJson = ExtractJsonFromText(rawJsonResponse);

					using var doc = JsonDocument.Parse(cleanedJson);
					var root = doc.RootElement;

					string contextText = root.TryGetProperty("context", out var ctxProp)
						? ctxProp.GetString()?.Trim() ?? ""
						: "";

					string instructionText = root.TryGetProperty("instruction", out var instProp)
						? instProp.GetString()?.Trim() ?? ""
						: "";

					if (string.IsNullOrWhiteSpace(contextText) || string.IsNullOrWhiteSpace(instructionText))
						continue;

					string vocab = "";
					string connectors = "";
					string grammar = "";

					if (root.TryGetProperty("toolbox", out var tbProp) && tbProp.ValueKind == JsonValueKind.Object)
					{
						vocab = tbProp.TryGetProperty("vocabulary", out var v) ? v.GetString()?.Trim() ?? "" : "";
						connectors = tbProp.TryGetProperty("connectors", out var c) ? c.GetString()?.Trim() ?? "" : "";
						grammar = tbProp.TryGetProperty("grammar", out var g) ? g.GetString()?.Trim() ?? "" : "";
					}

					int lineCount = root.TryGetProperty("lineCount", out var linesProp) && linesProp.TryGetInt32(out int l)
						? Math.Clamp(l, 4, 15)
						: 8;

					// -----------------------------------------------------
					// UPDATE STATE ON UI THREAD
					// -----------------------------------------------------

					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						WrittenContextText = contextText;
						WrittenInstructionText = instructionText;
						WrittenVocabularyText = vocab;
						WrittenConnectorsText = connectors;
						WrittenGrammarText = grammar;
						WrittenLineCount = lineCount;

						SaveWrittenProduction();
					});

					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					lastException = ex;
				}
			}

			throw new InvalidOperationException(
				$"Written Production task generation failed: " +
				$"{lastException?.Message ?? "Invalid format returned."}");
		}

		private static int CountWholeWordOccurrences(string sentence, string targetWord)
		{
			if (string.IsNullOrWhiteSpace(sentence) ||
				string.IsNullOrWhiteSpace(targetWord))
			{
				return 0;
			}

			return System.Text.RegularExpressions.Regex.Matches(
				sentence,
				$@"\b{System.Text.RegularExpressions.Regex.Escape(targetWord)}\b",
				System.Text.RegularExpressions.RegexOptions.IgnoreCase)
			.Count;
		}

		private string[] GetSelectedSectionTitles()
		{
			var sectionTitles = new List<string>();

			foreach (var seqNode in CheckableCurriculumNodes)
			{
				// Traverses sequences that are fully (true) or partially (null) checked
				if (seqNode.IsChecked != false)
				{
					foreach (var secNode in seqNode.Children)
					{
						// Captures sections that are fully (true) or partially (null) checked
						if (secNode.IsChecked != false && secNode.RawEntity is SectionModel sec)
						{
							string title = string.IsNullOrWhiteSpace(sec.SectionTitle)
								? $"Section {sec.Id}"
								: sec.SectionTitle;

							sectionTitles.Add(title);
						}
					}
				}
			}

			return sectionTitles.ToArray();
		}

		private string[] GetSelectedSequenceTitles()
		{
			var sequenceTitles = new List<string>();

			foreach (var seqNode in CheckableCurriculumNodes)
			{
				// Traverses sequences that are fully (true) or partially (null) checked
				if (seqNode.IsChecked != false)
				{
							string title = string.IsNullOrWhiteSpace(seqNode.Title)
								? $"Section {seqNode.Title}"
								: seqNode.Title;

							sequenceTitles.Add(title);
				}
			}

			return sequenceTitles.ToArray();
		}

		#endregion

		#region Grade & Class parsing

		private string NormalizeGradeToDbLevel(string? rawGrade)
		{
			if (string.IsNullOrWhiteSpace(rawGrade)) return "3AP";

			string clean = rawGrade.Trim().ToUpper();

			if (clean.Contains("3")) return "3AP";
			if (clean.Contains("4")) return "4AP";
			if (clean.Contains("5")) return "5AP";

			return "3AP";
		}

		private string GradeNameParser(string? rawGrade)
		{
			string gradeLevel = NormalizeGradeToDbLevel(rawGrade);
			if (gradeLevel.Contains("3")) return "3PS";
			if (gradeLevel.Contains("4")) return "4PS";
			if (gradeLevel.Contains("5")) return "5PS";

			return "3PS";
		}

		public static string NormalizeClassName(string? rawClass)
		{
			if (string.IsNullOrWhiteSpace(rawClass))
				return string.Empty;

			string[] parts = rawClass.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

			return parts.Length switch
			{
				> 1 => parts[^1],
				1 => parts[0],
				_ => string.Empty
			};
		}

		#endregion

		#region HTML operations

		public static bool IsCellEmptyById(string htmlContent, string elementId)
		{
			if (string.IsNullOrWhiteSpace(htmlContent)) return true;

			var doc = new HtmlDocument();
			doc.LoadHtml(htmlContent);

			var cellNode = doc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");
			if (cellNode == null) return true;

			string decodedText = WebUtility.HtmlDecode(cellNode.InnerText);
			return string.IsNullOrWhiteSpace(decodedText);
		}

		private string GetCellInnerTextById(string html, string elementId)
		{
			if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(elementId))
				return string.Empty;

			var doc = new HtmlDocument();
			doc.LoadHtml(html);

			var node = doc.GetElementbyId(elementId);
			if (node == null) return string.Empty;

			string innerText = HtmlEntity.DeEntitize(node.InnerText ?? string.Empty);
			return innerText.Trim();
		}

		private string UpdateCellContentById(string htmlContent, string elementId, string newContent)
		{
			if (string.IsNullOrWhiteSpace(htmlContent) || string.IsNullOrWhiteSpace(elementId))
				return htmlContent ?? string.Empty;

			var htmlDoc = new HtmlDocument();
			htmlDoc.LoadHtml(htmlContent);

			var node = htmlDoc.GetElementbyId(elementId)
					   ?? htmlDoc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");

			if (node != null)
			{
				node.InnerHtml = newContent ?? string.Empty;
				return htmlDoc.DocumentNode.OuterHtml;
			}

			return htmlContent;
		}

		public string AppendTaskToHtmlExamString(string htmlContent, string taskJson)
		{
			if (string.IsNullOrEmpty(htmlContent)) return htmlContent;

			string htmlSnippet = ConvertTaskJsonToHtml(taskJson);

			var doc = new HtmlDocument();
			doc.LoadHtml(htmlContent);

			// Locate the element with id="ExamContent"
			var ExamNode = doc.GetElementbyId("ExamContent");
			if (ExamNode != null)
			{
				// Create a fragment from the HTML snippet and append it as a child to ExamContent
				var snippetNode = HtmlNode.CreateNode(htmlSnippet);
				ExamNode.AppendChild(snippetNode);

				return doc.DocumentNode.OuterHtml;
			}
			return htmlContent;
		}

		private static string ConvertTaskJsonToHtml(string taskJson)
		{
			try
			{
				using var doc = System.Text.Json.JsonDocument.Parse(taskJson);
				var root = doc.RootElement;

				string type = root.TryGetProperty("type", out var tProp) ? tProp.GetString() ?? "general" : "general";
				string instruction = root.TryGetProperty("instruction", out var iProp) ? iProp.GetString() ?? "Complete the task:" : "Complete the task:";

				if (type == "matching")
				{
					var sb = new System.Text.StringBuilder();
					sb.AppendLine("<div class=\"task-card matching-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff; text-align: center;\">");
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					// Centered container using inline-grid and margin auto
					sb.AppendLine("  <div class=\"matching-columns-container\" style=\"display: inline-grid; grid-template-columns: auto auto; gap: 80px; align-items: start; margin: 0 auto; text-align: left;\">");

					var leftItems = new List<(string Text, string Base64, bool HasImg)>();
					var rightItems = new List<(string Text, string Base64, bool HasImg)>();

					if (root.TryGetProperty("pairs", out var pairsProp) && pairsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						foreach (var pair in pairsProp.EnumerateArray())
						{
							string leftText = pair.TryGetProperty("leftText", out var lt) ? lt.GetString() ?? "" : "";
							string rightText = pair.TryGetProperty("rightText", out var rt) ? rt.GetString() ?? "" : "";
							string leftImg = pair.TryGetProperty("leftImageBase64", out var li) ? li.GetString() ?? "" : "";
							string rightImg = pair.TryGetProperty("rightImageBase64", out var ri) ? ri.GetString() ?? "" : "";

							bool hasLeftImg = !string.IsNullOrEmpty(leftImg);
							bool hasRightImg = !string.IsNullOrEmpty(rightImg);

							// If an image is present, omit displaying the filename/text inside the bubble
							if (hasLeftImg) leftText = string.Empty;
							if (hasRightImg) rightText = string.Empty;

							leftItems.Add((leftText, leftImg, hasLeftImg));
							rightItems.Add((rightText, rightImg, hasRightImg));
						}
					}

					// Left Column (Text -> Point)
					sb.AppendLine("    <div class=\"match-column left-column\" style=\"display: flex; flex-direction: column; gap: 8px;\">");
					for (int i = 0; i < leftItems.Count; i++)
					{
						sb.AppendLine($"      <div class=\"match-item\" style=\"display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 8px 12px; min-height: 62px; box-sizing: border-box; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");
						sb.AppendLine("        <div style=\"display: flex; align-items: center; gap: 8px;\">");
						if (leftItems[i].HasImg)
						{
							sb.AppendLine($"          <img src=\"{leftItems[i].Base64}\" style=\"width: 60px; height: 60px; object-fit: cover; border-radius: 4px; flex-shrink: 0;\" />");
						}
						if (!string.IsNullOrEmpty(leftItems[i].Text))
						{
							sb.AppendLine($"          <span style=\"word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(leftItems[i].Text)}</span>");
						}
						sb.AppendLine("        </div>");
						// Connection point on the right edge of left items
						sb.AppendLine("        <span style=\"font-weight: bold; font-size: 20px; color: #0284c7; line-height: 1;\">•</span>");
						sb.AppendLine("      </div>");
					}
					sb.AppendLine("    </div>");

					// Right Column (Point -> Text)
					sb.AppendLine("    <div class=\"match-column right-column\" style=\"display: flex; flex-direction: column; gap: 8px;\">");
					for (int i = 0; i < rightItems.Count; i++)
					{
						sb.AppendLine($"      <div class=\"match-item\" style=\"display: flex; align-items: center; gap: 12px; padding: 8px 12px; min-height: 62px; box-sizing: border-box; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");
						// Connection point on the left edge of right items
						sb.AppendLine("        <span style=\"font-weight: bold; font-size: 20px; color: #0284c7; line-height: 1;\">•</span>");
						if (rightItems[i].HasImg)
						{
							sb.AppendLine($"        <img src=\"{rightItems[i].Base64}\" style=\"width: 60px; height: 60px; object-fit: cover; border-radius: 4px; flex-shrink: 0;\" />");
						}
						if (!string.IsNullOrEmpty(rightItems[i].Text))
						{
							sb.AppendLine($"        <span style=\"word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(rightItems[i].Text)}</span>");
						}
						sb.AppendLine("      </div>");
					}
					sb.AppendLine("    </div>");

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "fill-in-the-blanks")
				{
					var sb = new System.Text.StringBuilder();
					sb.AppendLine("<div class=\"task-card fill-blanks-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					var allWordsToHide = new List<string>();
					var itemsList = new List<(string Sentence, string Words)>();

					if (root.TryGetProperty("items", out var itemsProp) && itemsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						foreach (var item in itemsProp.EnumerateArray())
						{
							string fullSentence = item.TryGetProperty("fullSentence", out var fs) ? fs.GetString() ?? "" : "";
							string wordsToHide = item.TryGetProperty("wordsToHide", out var wth) ? wth.GetString() ?? "" : "";
							itemsList.Add((fullSentence, wordsToHide));

							if (!string.IsNullOrEmpty(wordsToHide))
							{
								var splitWords = System.Text.RegularExpressions.Regex.Split(wordsToHide, @"[\s,\./]+")
									.Where(w => !string.IsNullOrWhiteSpace(w));
								allWordsToHide.AddRange(splitWords);
							}
						}
					}

					// Word Bank Box
					if (allWordsToHide.Count > 0)
					{
						allWordsToHide = allWordsToHide.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(_ => Guid.NewGuid()).ToList();
						sb.AppendLine("  <div class=\"word-bank\" style=\"display: flex; gap: 10px; flex-wrap: wrap; padding: 10px 14px; background: #f0f9ff; border: 1px solid #bae6fd; border-radius: 6px; margin-bottom: 14px; align-items: center;\">");
						sb.AppendLine("    <span style=\"font-weight: bold; color: #0369a1; font-size: 13px;\">Word Bank:</span>");
						foreach (var ans in allWordsToHide)
						{
							sb.AppendLine($"    <span style=\"background: #ffffff; padding: 4px 10px; border-radius: 4px; border: 1px solid #7dd3fc; font-weight: 500; color: #0c4a6e; font-size: 13px;\">{System.Net.WebUtility.HtmlEncode(ans)}</span>");
						}
						sb.AppendLine("  </div>");
					}

					// Sentences List
					sb.AppendLine("  <div class=\"sentences-container\" style=\"display: flex; flex-direction: column; gap: 10px;\">");
					for (int i = 0; i < itemsList.Count; i++)
					{
						int num = i + 1;
						string sentence = System.Net.WebUtility.HtmlEncode(itemsList[i].Sentence);
						string wordsToHide = itemsList[i].Words;

						var targetWords = System.Text.RegularExpressions.Regex.Split(wordsToHide, @"[\s,\./]+")
							.Where(w => !string.IsNullOrWhiteSpace(w))
							.OrderByDescending(w => w.Length)
							.ToList();

						foreach (var word in targetWords)
						{
							string pattern = $@"\b{System.Text.RegularExpressions.Regex.Escape(word)}\b";
							int blankWidth = Math.Max(50, word.Length * 12);
							string underlineHtml = $"<span style=\"display: inline-block; width: {blankWidth}px; border-bottom: 2px solid #64748b; margin: 0 4px;\"></span>";

							sentence = System.Text.RegularExpressions.Regex.Replace(sentence, pattern, underlineHtml, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
						}

						sb.AppendLine($"    <div style=\"display: flex; align-items: center; gap: 8px; padding: 6px 8px; font-size: 14px; color: #334155;\">");
						sb.AppendLine($"      <span style=\"font-weight: bold; color: #0284c7; min-width: 20px;\">{num}.</span>");
						sb.AppendLine($"      <span>{sentence}</span>");
						sb.AppendLine("    </div>");
					}
					sb.AppendLine("  </div>");

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "category-sorting")
				{
					var sb = new System.Text.StringBuilder();
					sb.AppendLine("<div class=\"task-card category-sorting-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					int modeIndex = root.TryGetProperty("modeIndex", out var mProp) ? mProp.GetInt32() : 0;

					var categories = new List<(string Name, string Code, List<string> Items)>();
					var allItemsPool = new List<string>();

					if (root.TryGetProperty("categories", out var catsProp) && catsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						foreach (var cat in catsProp.EnumerateArray())
						{
							string catName = cat.TryGetProperty("categoryName", out var cn) ? cn.GetString() ?? "" : "";
							string colorCode = cat.TryGetProperty("colorOrCode", out var cc) ? cc.GetString() ?? "" : "";
							var itemList = new List<string>();

							if (cat.TryGetProperty("items", out var itemsArray) && itemsArray.ValueKind == System.Text.Json.JsonValueKind.Array)
							{
								foreach (var item in itemsArray.EnumerateArray())
								{
									string val = item.GetString() ?? "";
									if (!string.IsNullOrWhiteSpace(val))
									{
										itemList.Add(val);
										allItemsPool.Add(val);
									}
								}
							}

							categories.Add((catName, colorCode, itemList));
						}
					}

					// Shuffle pool of items so students can sort/color them
					allItemsPool = allItemsPool.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(_ => Guid.NewGuid()).ToList();

					if (modeIndex == 0) // Color Code Mode
					{
						// Key Badges
						sb.AppendLine("  <div class=\"category-key-container\" style=\"display: flex; gap: 12px; flex-wrap: wrap; margin-bottom: 16px;\">");
						foreach (var cat in categories)
						{
							sb.AppendLine($"    <div style=\"display: flex; align-items: center; gap: 6px; padding: 6px 12px; background: #f8fafc; border: 1px solid #cbd5e1; border-radius: 20px; font-size: 13px;\">");
							sb.AppendLine($"      <span style=\"font-weight: 700; color: #0284c7;\">{System.Net.WebUtility.HtmlEncode(cat.Name)}:</span>");
							sb.AppendLine($"      <span style=\"font-weight: 600; color: #0f172a;\">{System.Net.WebUtility.HtmlEncode(cat.Code)}</span>");
							sb.AppendLine("    </div>");
						}
						sb.AppendLine("  </div>");

						// Word Bubbles Grid
						sb.AppendLine("  <div class=\"items-grid\" style=\"display: flex; flex-wrap: wrap; gap: 10px;\">");
						foreach (var item in allItemsPool)
						{
							sb.AppendLine($"    <div style=\"padding: 8px 14px; border: 1px solid #94a3b8; border-radius: 6px; background: #ffffff; font-weight: 500; font-size: 14px; color: #334155;\">{System.Net.WebUtility.HtmlEncode(item)}</div>");
						}
						sb.AppendLine("  </div>");
					}
					else if (modeIndex == 1) // Column Sort Mode
					{
						// Pool of words at top
						sb.AppendLine("  <div class=\"items-pool\" style=\"display: flex; flex-wrap: wrap; gap: 8px; padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 16px;\">");
						foreach (var item in allItemsPool)
						{
							sb.AppendLine($"    <span style=\"padding: 4px 10px; background: #ffffff; border: 1px solid #cbd5e1; border-radius: 4px; font-size: 13px;\">{System.Net.WebUtility.HtmlEncode(item)}</span>");
						}
						sb.AppendLine("  </div>");

						// Dynamic Column Table
						sb.AppendLine("  <table style=\"width: 100%; border-collapse: collapse; margin-top: 8px;\">");
						sb.AppendLine("    <thead>");
						sb.AppendLine("      <tr>");
						foreach (var cat in categories)
						{
							sb.AppendLine($"        <th style=\"border: 1px solid #cbd5e1; padding: 8px; background: #f1f5f9; text-align: center; font-size: 14px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(cat.Name)}</th>");
						}
						sb.AppendLine("      </tr>");
						sb.AppendLine("    </thead>");
						sb.AppendLine("    <tbody>");
						for (int r = 0; r < 4; r++) // Empty rows for student responses
						{
							sb.AppendLine("      <tr>");
							foreach (var cat in categories)
							{
								sb.AppendLine("        <td style=\"border: 1px solid #cbd5e1; height: 36px;\"></td>");
							}
							sb.AppendLine("      </tr>");
						}
						sb.AppendLine("    </tbody>");
						sb.AppendLine("  </table>");
					}
					else // Mode 2: Bubble / Path Sort Mode
					{
						// Pool of words
						sb.AppendLine("  <div class=\"items-pool\" style=\"display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 16px;\">");
						foreach (var item in allItemsPool)
						{
							sb.AppendLine($"    <span style=\"padding: 6px 12px; background: #f1f5f9; border: 1px solid #cbd5e1; border-radius: 16px; font-size: 13px; font-weight: 500;\">{System.Net.WebUtility.HtmlEncode(item)}</span>");
						}
						sb.AppendLine("  </div>");

						// Target Group Boxes
						sb.AppendLine("  <div style=\"display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 12px;\">");
						foreach (var cat in categories)
						{
							sb.AppendLine("    <div style=\"border: 2px dashed #94a3b8; border-radius: 8px; padding: 12px; min-height: 100px; background: #fafafa;\">");
							sb.AppendLine($"      <div style=\"font-weight: bold; font-size: 13px; color: #475569; margin-bottom: 8px; text-align: center;\">{System.Net.WebUtility.HtmlEncode(cat.Name)}</div>");
							sb.AppendLine("    </div>");
						}
						sb.AppendLine("  </div>");
					}

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "odd-one-out")
				{
					var sb = new System.Text.StringBuilder();
					sb.AppendLine("<div class=\"task-card odd-one-out-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					sb.AppendLine("  <div class=\"odd-groups-container\" style=\"display: flex; flex-direction: column; gap: 10px;\">");

					if (root.TryGetProperty("groups", out var groupsProp) && groupsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						int groupIndex = 1;
						foreach (var group in groupsProp.EnumerateArray())
						{
							var words = new List<string>();
							if (group.TryGetProperty("words", out var wordsProp) && wordsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
							{
								foreach (var word in wordsProp.EnumerateArray())
								{
									string w = word.GetString() ?? "";
									if (!string.IsNullOrWhiteSpace(w))
										words.Add(w);
								}
							}

							if (words.Count == 0)
								continue;

							sb.AppendLine("    <div class=\"odd-group-row\" style=\"display: flex; align-items: center; gap: 12px; padding: 10px 14px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");
							sb.AppendLine($"      <span style=\"font-weight: bold; color: #0284c7; min-width: 24px;\">{groupIndex}.</span>");
							sb.AppendLine("      <div class=\"odd-words-list\" style=\"display: flex; flex-wrap: wrap; gap: 24px; align-items: center;\">");

							foreach (var w in words)
							{
								sb.AppendLine($"        <span style=\"font-size: 15px; font-weight: 500; color: #334155;\">{System.Net.WebUtility.HtmlEncode(w)}</span>");
							}

							sb.AppendLine("      </div>");
							sb.AppendLine("    </div>");

							groupIndex++;
						}
					}

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "handwriting")
				{
					var sb = new System.Text.StringBuilder();
					sb.AppendLine("<div class=\"task-card handwriting-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 16px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					int modeIndex = root.TryGetProperty("modeIndex", out var mProp) ? mProp.GetInt32() : 0;

					// High-visibility, PDF-safe ruling block with SOLID sub-lines
					string rulingBlockHtml = @"
			<div style=""width: 100%; height: 50px; border-top: 2px solid #334155; border-bottom: 2px solid #334155; box-sizing: border-box; display: flex; flex-direction: column;"">
				<div style=""height: 12.5px; border-bottom: 1px solid #cbd5e1; box-sizing: border-box;""></div>
				<div style=""height: 12.5px; border-bottom: 1px solid #cbd5e1; box-sizing: border-box;""></div>
				<div style=""height: 12.5px; border-bottom: 1px solid #cbd5e1; box-sizing: border-box;""></div>
				<div style=""height: 12.5px; box-sizing: border-box;""></div>
			</div>";

					if (modeIndex == 0) // Following Mode
					{
						sb.AppendLine("  <div class=\"handwriting-lines-container\" style=\"display: flex; flex-direction: column; gap: 24px;\">");

						if (root.TryGetProperty("lines", out var linesProp) && linesProp.ValueKind == System.Text.Json.JsonValueKind.Array)
						{
							foreach (var line in linesProp.EnumerateArray())
							{
								string text = line.TryGetProperty("text", out var lp) ? lp.GetString() ?? "" : "";

								sb.AppendLine("    <div class=\"handwriting-item\" style=\"display: flex; flex-direction: column; gap: 8px;\">");
								if (!string.IsNullOrEmpty(text))
								{
									sb.AppendLine($"      <div class=\"handwriting-model\" style=\"font-size: 28px; font-family: 'Comic Sans MS', 'Bubblegum Sans', cursive, sans-serif; letter-spacing: 2px; color: #64748b; user-select: none; margin-bottom: 4px;\">{System.Net.WebUtility.HtmlEncode(text)}</div>");
								}

								sb.AppendLine(rulingBlockHtml);
								sb.AppendLine("    </div>");
							}
						}

						sb.AppendLine("  </div>");
					}
					else // Dictation Mode
					{
						int lineCount = root.TryGetProperty("dictationLineCount", out var dProp) ? dProp.GetInt32() : 3;

						sb.AppendLine("  <div class=\"dictation-lines-container\" style=\"display: flex; flex-direction: column; gap: 28px;\">");
						for (int i = 0; i < lineCount; i++)
						{
							sb.AppendLine("    <div class=\"dictation-item\" style=\"display: flex; flex-direction: column;\">");
							sb.AppendLine($"      <div style=\"font-size: 13px; font-weight: bold; color: #0284c7; margin-bottom: 6px;\">{i + 1}.</div>");
							sb.AppendLine(rulingBlockHtml);
							sb.AppendLine("    </div>");
						}
						sb.AppendLine("  </div>");
					}

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "picture_ordering" || type == "pictureOrder" || type == "ordering")
				{
					var sb = new System.Text.StringBuilder();
					sb.AppendLine("<div class=\"task-card picture-ordering-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 16px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					sb.AppendLine("  <div class=\"ordering-grid\" style=\"display: flex; flex-wrap: wrap; gap: 16px; justify-content: flex-start; align-items: stretch;\">");

					// Support both 'steps' and 'items' property keys gracefully
					bool hasSteps = root.TryGetProperty("steps", out var stepsProp) && stepsProp.ValueKind == System.Text.Json.JsonValueKind.Array;
					if (!hasSteps)
					{
						hasSteps = root.TryGetProperty("items", out stepsProp) && stepsProp.ValueKind == System.Text.Json.JsonValueKind.Array;
					}

					if (hasSteps)
					{
						int stepCounter = 1;
						foreach (var step in stepsProp.EnumerateArray())
						{
							string text = step.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "";

							// Check imageBase64 or imagePath
							string imgBase64 = step.TryGetProperty("imageBase64", out var img) ? img.GetString() ?? "" : "";
							if (string.IsNullOrEmpty(imgBase64) && step.TryGetProperty("imagePath", out var path))
							{
								imgBase64 = path.GetString() ?? "";
							}

							int stepNumber = step.TryGetProperty("stepNumber", out var num) ? num.GetInt32() : stepCounter;
							bool hasImg = !string.IsNullOrEmpty(imgBase64);

							sb.AppendLine("    <div class=\"ordering-card\" style=\"display: flex; flex-direction: column; align-items: center; justify-content: space-between; width: 130px; padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; box-sizing: border-box; text-align: center;\">");

							if (hasImg)
							{
								sb.AppendLine($"      <img src=\"{imgBase64}\" style=\"width: 110px; height: 110px; object-fit: cover; border-radius: 6px; border: 1px solid #cbd5e1; margin-bottom: 8px;\" />");
							}
							else
							{
								sb.AppendLine("      <div style=\"width: 110px; height: 110px; background: #e2e8f0; border-radius: 6px; display: flex; align-items: center; justify-content: center; color: #64748b; font-size: 12px; margin-bottom: 8px;\">No Image</div>");
							}

							if (!string.IsNullOrEmpty(text))
							{
								sb.AppendLine($"      <span style=\"font-size: 13px; color: #334155; word-break: break-word; margin-bottom: 8px; line-height: 1.2;\">{System.Net.WebUtility.HtmlEncode(text)}</span>");
							}

							// Sequence answer circle box
							sb.AppendLine("      <div class=\"order-box\" style=\"margin-top: auto; width: 32px; height: 32px; border: 2px dashed #0284c7; border-radius: 50%; display: flex; align-items: center; justify-content: center; background: #ffffff; font-weight: bold; color: #0284c7; font-size: 14px;\">");
							sb.AppendLine("      </div>");

							sb.AppendLine("    </div>");
							stepCounter++;
						}
					}

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "diagram_labeling" || type == "diagramLabeling" || type == "diagram")
				{
					var sb = new System.Text.StringBuilder();

					// Reduced outer margin (16px) and padding (13px) ~20%
					sb.AppendLine("<div class=\"task-card diagram-labeling-task\" style=\"margin: 16px 0; padding: 13px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Task Instruction (Font size reduced ~20% from default body)
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 13px; color: #1e293b; font-size: 13px;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					// Extract Diagram Base Image
					string imgBase64 = root.TryGetProperty("imageBase64", out var img) ? img.GetString() ?? "" : "";
					if (string.IsNullOrEmpty(imgBase64) && root.TryGetProperty("imagePath", out var path))
					{
						imgBase64 = path.GetString() ?? "";
					}

					bool showWordBank = root.TryGetProperty("showWordBank", out var wbProp) && wbProp.GetBoolean();

					// Main Interactive Diagram Image Container capped at 80% max-width
					sb.AppendLine("  <div class=\"diagram-container\" style=\"position: relative; display: inline-block; max-width: 80%; margin: 0 auto 13px auto;\">");

					if (!string.IsNullOrEmpty(imgBase64))
					{
						sb.AppendLine($"    <img src=\"{imgBase64}\" style=\"display: block; max-width: 100%; height: auto; border-radius: 5px; border: 1px solid #cbd5e1;\" />");
					}
					else
					{
						// Fallback box reduced from 400x250 -> 320x200
						sb.AppendLine("    <div style=\"width: 320px; height: 200px; background: #e2e8f0; border-radius: 5px; display: flex; align-items: center; justify-content: center; color: #64748b; font-size: 12px;\">No Diagram Image Loaded</div>");
					}

					// Render Pin Badges scaled down ~20% (24px -> 19px circle)
					if (root.TryGetProperty("labels", out var labelsProp) && labelsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						int labelCounter = 1;
						foreach (var label in labelsProp.EnumerateArray())
						{
							int number = label.TryGetProperty("number", out var num) ? num.GetInt32() : labelCounter;

							double xRatio = label.TryGetProperty("xRatio", out var x) ? x.GetDouble() : 0.0;
							double yRatio = label.TryGetProperty("yRatio", out var y) ? y.GetDouble() : 0.0;

							string leftPct = (xRatio * 100).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
							string topPct = (yRatio * 100).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

							sb.AppendLine($"    <div class=\"diagram-badge\" style=\"position: absolute; left: {leftPct}%; top: {topPct}%; transform: translate(-50%, -50%); width: 19px; height: 19px; background: #38bdf8; border: 1.5px solid #ffffff; border-radius: 50%; color: #ffffff; font-weight: bold; font-size: 10px; display: flex; align-items: center; justify-content: center; box-shadow: 0 1px 3px rgba(0,0,0,0.15);\">");
							sb.AppendLine($"      {number}");
							sb.AppendLine("    </div>");

							labelCounter++;
						}
					}

					sb.AppendLine("  </div>"); // End diagram-container

					// Render Shuffled Word Bank Box (Scaled padding & fonts)
					if (showWordBank && root.TryGetProperty("wordBank", out var wordBankProp) && wordBankProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						sb.AppendLine("  <div class=\"word-bank-box\" style=\"margin-bottom: 13px; padding: 8px 11px; background: #f8fafc; border: 1px dashed #cbd5e1; border-radius: 5px;\">");
						sb.AppendLine("    <span style=\"font-weight: 600; font-size: 10px; color: #475569; text-transform: uppercase; letter-spacing: 0.4px; display: block; margin-bottom: 5px;\">Word Bank:</span>");
						sb.AppendLine("    <div style=\"display: flex; flex-wrap: wrap; gap: 6px;\">");

						foreach (var word in wordBankProp.EnumerateArray())
						{
							string wordText = word.GetString() ?? "";
							if (!string.IsNullOrWhiteSpace(wordText))
							{
								sb.AppendLine($"      <span style=\"padding: 3px 8px; background: #ffffff; border: 1px solid #cbd5e1; border-radius: 4px; font-size: 11px; color: #334155; font-weight: 500;\">{System.Net.WebUtility.HtmlEncode(wordText)}</span>");
							}
						}

						sb.AppendLine("    </div>");
						sb.AppendLine("  </div>");
					}

					// Render Answer Writing Lines (Grid columns reduced from 180px -> 144px)
					if (root.TryGetProperty("labels", out var labelsList) && labelsList.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						sb.AppendLine("  <div class=\"answer-lines-grid\" style=\"display: grid; grid-template-columns: repeat(auto-fill, minmax(144px, 1fr)); gap: 10px;\">");

						int lineCounter = 1;
						foreach (var label in labelsList.EnumerateArray())
						{
							int number = label.TryGetProperty("number", out var num) ? num.GetInt32() : lineCounter;

							sb.AppendLine("    <div style=\"display: flex; align-items: center; gap: 6px;\">");
							sb.AppendLine($"      <span style=\"font-weight: bold; color: #0284c7; font-size: 12px; min-width: 16px;\">{number}.</span>");
							sb.AppendLine("      <div style=\"flex: 1; border-bottom: 1.5px dashed #94a3b8; height: 16px;\"></div>");
							sb.AppendLine("    </div>");

							lineCounter++;
						}

						sb.AppendLine("  </div>");
					}

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "word-unscramble" || type == "wordUnscramble" || type == "unscramble")
				{
					var sb = new System.Text.StringBuilder();

					// Outer Task Container
					sb.AppendLine("<div class=\"task-card word-unscramble-task\" style=\"margin: 16px 0; padding: 13px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Task Instruction
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 13px; color: #1e293b; font-size: 13px;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					bool hasItems = root.TryGetProperty("items", out var itemsProp) || root.TryGetProperty("Items", out itemsProp);

					if (hasItems && itemsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						sb.AppendLine("  <div class=\"unscramble-grid\" style=\"display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 12px;\">");

						int itemCounter = 1;
						foreach (var item in itemsProp.EnumerateArray())
						{
							int number = item.TryGetProperty("number", out var num) || item.TryGetProperty("Number", out num) ? num.GetInt32() : itemCounter;
							string scrambled = item.TryGetProperty("scrambledWord", out var s) || item.TryGetProperty("ScrambledWord", out s) ? s.GetString() ?? "" : "";

							sb.AppendLine("    <div class=\"unscramble-item\" style=\"display: flex; align-items: flex-start; gap: 8px; padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");

							// Item Number
							sb.AppendLine($"      <span style=\"font-weight: bold; color: #0284c7; font-size: 13px; min-width: 18px;\">{number}.</span>");

							// Stacked Container: Scrambled Letters (Top) + Answer Line (Bottom)
							sb.AppendLine("      <div style=\"display: flex; flex-direction: column; align-items: center; gap: 8px; flex: 1;\">");

							// Top: Scrambled Letters (Hyphen-separated)
							sb.AppendLine($"        <span style=\"font-weight: 700; font-size: 15px; letter-spacing: 1px; color: #0f172a; font-family: monospace; text-align: center;\">{System.Net.WebUtility.HtmlEncode(scrambled)}</span>");

							// Bottom: Dashed Write-In Line
							sb.AppendLine("        <div style=\"width: 100%; max-width: 160px; border-bottom: 1.5px dashed #94a3b8; height: 12px;\"></div>");

							sb.AppendLine("      </div>"); // End stacked container
							sb.AppendLine("    </div>"); // End item

							itemCounter++;
						}

						sb.AppendLine("  </div>"); // End grid
					}

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "sentence-scramble" || type == "sentenceScramble")
				{
					var sb = new System.Text.StringBuilder();

					// Outer Task Container
					sb.AppendLine("<div class=\"task-card sentence-scramble-task\" style=\"margin: 16px 0; padding: 13px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Task Instruction Header
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 14px; color: #1e293b; font-size: 13px;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					bool hasItems = root.TryGetProperty("items", out var itemsProp) || root.TryGetProperty("Items", out itemsProp);

					if (hasItems && itemsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						sb.AppendLine("  <div class=\"sentence-scramble-list\" style=\"display: flex; flex-direction: column; gap: 14px;\">");

						int itemCounter = 1;
						foreach (var item in itemsProp.EnumerateArray())
						{
							int number = item.TryGetProperty("number", out var num) || item.TryGetProperty("Number", out num) ? num.GetInt32() : itemCounter;
							string scrambled = item.TryGetProperty("scrambledSentence", out var s) || item.TryGetProperty("ScrambledSentence", out s) ? s.GetString() ?? "" : "";

							sb.AppendLine("    <div class=\"sentence-scramble-item\" style=\"display: flex; align-items: flex-start; gap: 8px; padding: 10px 12px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");

							// Item Number
							sb.AppendLine($"      <span style=\"font-weight: bold; color: #0284c7; font-size: 13px; min-width: 20px;\">{number}.</span>");

							// Stacked Block: Scrambled Tokens (Top) + Full-width Answer Line (Bottom)
							sb.AppendLine("      <div style=\"display: flex; flex-direction: column; gap: 10px; flex: 1;\">");

							// Top: Scrambled words and standalone punctuation (no brackets)
							sb.AppendLine($"        <span style=\"font-weight: 600; font-size: 14px; color: #0f172a; line-height: 1.4;\">{System.Net.WebUtility.HtmlEncode(scrambled)}</span>");

							// Bottom: Dashed write-in line for the student response
							sb.AppendLine("        <div style=\"width: 100%; border-bottom: 1.5px dashed #94a3b8; height: 14px;\"></div>");

							sb.AppendLine("      </div>"); // End stacked block
							sb.AppendLine("    </div>"); // End item

							itemCounter++;
						}

						sb.AppendLine("  </div>"); // End list
					}

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "image-word-match" || type == "imageWordMatch")
				{
					var sb = new System.Text.StringBuilder();

					// Outer Task Container
					sb.AppendLine("<div class=\"task-card image-word-match-task\" style=\"margin: 16px 0; padding: 13px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Task Instruction Header
					sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 14px; color: #1e293b; font-size: 13px;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

					bool hasItems = root.TryGetProperty("items", out var itemsProp) || root.TryGetProperty("Items", out itemsProp);

					if (hasItems && itemsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						// Grid display for image cards (2 columns, printable layout)
						sb.AppendLine("  <div class=\"image-word-match-grid\" style=\"display: grid; grid-template-columns: repeat(2, 1fr); gap: 14px;\">");

						int itemCounter = 1;
						foreach (var item in itemsProp.EnumerateArray())
						{
							int number = item.TryGetProperty("number", out var num) || item.TryGetProperty("Number", out num) ? num.GetInt32() : itemCounter;

							// Check for Base64 URI first, fallback to imagePath
							string imageSource = item.TryGetProperty("imageBase64", out var b64) || item.TryGetProperty("ImageBase64", out b64) ? b64.GetString() ?? "" : "";
							if (string.IsNullOrWhiteSpace(imageSource))
							{
								imageSource = item.TryGetProperty("imagePath", out var img) || item.TryGetProperty("ImagePath", out img) ? img.GetString() ?? "" : "";
							}

							// Parse options array (Supports string array OR raw delimited string fallback)
							List<string> options = new List<string>();
							bool hasOpts = item.TryGetProperty("options", out var opts) || item.TryGetProperty("Options", out opts);

							if (hasOpts)
							{
								if (opts.ValueKind == System.Text.Json.JsonValueKind.Array)
								{
									foreach (var opt in opts.EnumerateArray())
									{
										string val = opt.GetString() ?? "";
										if (!string.IsNullOrWhiteSpace(val)) options.Add(val.Trim());
									}
								}
								else if (opts.ValueKind == System.Text.Json.JsonValueKind.String)
								{
									string rawOpts = opts.GetString() ?? "";
									options = rawOpts.Split(new[] { ',', '/', '-', '|' }, StringSplitOptions.RemoveEmptyEntries)
													 .Select(o => o.Trim())
													 .Where(o => !string.IsNullOrWhiteSpace(o))
													 .ToList();
								}
							}

							// Vertical layout card
							sb.AppendLine("    <div class=\"image-word-match-item\" style=\"display: flex; flex-direction: column; align-items: center; gap: 10px; padding: 12px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; position: relative;\">");

							// Item Number
							sb.AppendLine($"      <span style=\"position: absolute; top: 8px; left: 10px; font-weight: bold; color: #0284c7; font-size: 13px;\">{number}.</span>");

							// Expanded Image Container (110px x 110px)
							sb.AppendLine("      <div style=\"width: 110px; height: 110px; background: #ffffff; border: 1px solid #cbd5e1; border-radius: 6px; display: flex; align-items: center; justify-content: center; overflow: hidden; flex-shrink: 0; margin-top: 4px;\">");
							if (!string.IsNullOrWhiteSpace(imageSource))
							{
								string formattedPath = imageSource.StartsWith("data:") || imageSource.StartsWith("http")
									? imageSource
									: $"file:///{imageSource.Replace('\\', '/')}";

								sb.AppendLine($"        <img src=\"{formattedPath}\" style=\"max-width: 100%; max-height: 100%; object-fit: contain;\" />");
							}
							else
							{
								sb.AppendLine("        <span style=\"color: #94a3b8; font-size: 10px;\">No Image</span>");
							}
							sb.AppendLine("      </div>");

							// Options Row Beneath (Hyphen-separated)
							if (options.Count > 0)
							{
								string formattedOptions = string.Join(" - ", options.Select(o => System.Net.WebUtility.HtmlEncode(o)));
								sb.AppendLine($"      <div style=\"font-size: 13px; font-weight: 600; color: #0f172a; text-align: center; line-height: 1.4; width: 100%; word-break: break-word;\">{formattedOptions}</div>");
							}

							sb.AppendLine("    </div>"); // End item card

							itemCounter++;
						}

						sb.AppendLine("  </div>"); // End grid
					}

					sb.AppendLine("</div>");
					return sb.ToString();
				}

				if (type == "textPassage")
				{
					var sb = new System.Text.StringBuilder();

					string content = root.TryGetProperty("content", out var contentProp) ? contentProp.GetString() ?? "" : "";
					string imgBase64 = root.TryGetProperty("imageBase64", out var imgProp) ? imgProp.GetString() ?? "" : "";
					bool hasImage = !string.IsNullOrEmpty(imgBase64);

					sb.AppendLine("<div class=\"task-card text-passage-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Instruction Header
					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");
					}

					// Passage Container: Flex layout side-by-side if image exists, or full width if text-only
					sb.AppendLine("  <div class=\"passage-container\" style=\"display: flex; gap: 16px; align-items: flex-start; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; padding: 16px;\">");

					// Left Column: Reading Passage Content
					sb.AppendLine("    <div class=\"passage-text\" style=\"flex: 1; color: #334155; font-size: 14px; line-height: 1.6; white-space: pre-wrap; word-break: break-word;\">");
					sb.AppendLine($"      {System.Net.WebUtility.HtmlEncode(content)}");
					sb.AppendLine("    </div>");

					// Right Column: Optional Passage Image
					if (hasImage)
					{
						sb.AppendLine("    <div class=\"passage-image-container\" style=\"flex-shrink: 0; max-width: 200px;\">");
						sb.AppendLine($"      <img src=\"{imgBase64}\" style=\"width: 100%; max-height: 250px; object-fit: contain; border-radius: 6px; border: 1px solid #cbd5e1;\" />");
						sb.AppendLine("    </div>");
					}

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");

					return sb.ToString();
				}

				if (type == "trueFalse")
				{
					var sb = new System.Text.StringBuilder();

					sb.AppendLine("<div class=\"task-card true-false-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Instruction Header
					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");
					}

					// Statements Container Table / List
					sb.AppendLine("  <div class=\"true-false-statements\" style=\"display: flex; flex-direction: column; gap: 8px;\">");

					if (root.TryGetProperty("statements", out var statementsProp) && statementsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						int index = 1;
						foreach (var statementItem in statementsProp.EnumerateArray())
						{
							string statementText = statementItem.TryGetProperty("statement", out var st) ? st.GetString() ?? "" : "";
							bool isTrue = statementItem.TryGetProperty("isTrue", out var it) && it.GetBoolean();

							sb.AppendLine("    <div class=\"tf-row\" style=\"display: flex; align-items: center; justify-content: space-between; gap: 16px; padding: 10px 14px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");

							// Statement Number and Text
							sb.AppendLine("      <div style=\"display: flex; gap: 10px; align-items: flex-start; flex: 1;\">");
							sb.AppendLine($"        <span style=\"font-weight: 600; color: #64748b; min-width: 20px;\">{index}.</span>");
							sb.AppendLine($"        <span style=\"color: #334155; font-size: 14px; line-height: 1.5; word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(statementText)}</span>");
							sb.AppendLine("      </div>");

							// True / False Selection Checkboxes for Printable/Interactive View
							sb.AppendLine("      <div style=\"display: flex; gap: 12px; align-items: center; flex-shrink: 0; font-weight: 600; font-size: 13px; color: #475569;\">");
							sb.AppendLine("        <label style=\"display: inline-flex; align-items: center; gap: 4px;\">[ &nbsp; ] T</label>");
							sb.AppendLine("        <label style=\"display: inline-flex; align-items: center; gap: 4px;\">[ &nbsp; ] F</label>");
							sb.AppendLine("      </div>");

							sb.AppendLine("    </div>");
							index++;
						}
					}

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");

					return sb.ToString();
				}

				if (type == "whQuestions")
				{
					var sb = new System.Text.StringBuilder();

					sb.AppendLine("<div class=\"task-card wh-questions-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Instruction Header
					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 14px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");
					}

					// Questions Container
					sb.AppendLine("  <div class=\"wh-questions-list\" style=\"display: flex; flex-direction: column; gap: 16px;\">");

					if (root.TryGetProperty("questions", out var questionsProp) && questionsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						int index = 1;
						foreach (var qItem in questionsProp.EnumerateArray())
						{
							string questionText = qItem.TryGetProperty("question", out var qt) ? qt.GetString() ?? "" : "";
							int linesCount = qItem.TryGetProperty("lines", out var l) ? l.GetInt32() : 2;

							sb.AppendLine("    <div class=\"wh-question-item\" style=\"display: flex; flex-direction: column; gap: 8px;\">");

							// Question Label & Text
							sb.AppendLine("      <div style=\"display: flex; gap: 8px; align-items: flex-start; font-size: 14px; color: #1e293b; font-weight: 500;\">");
							sb.AppendLine($"        <span style=\"font-weight: 600; color: #64748b; min-width: 22px;\">{index}.</span>");
							sb.AppendLine($"        <span style=\"line-height: 1.5; word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(questionText)}</span>");
							sb.AppendLine("      </div>");

							// Blank Writing Lines
							sb.AppendLine("      <div class=\"answer-lines\" style=\"padding-left: 30px; display: flex; flex-direction: column; gap: 12px; margin-top: 4px;\">");
							for (int i = 0; i < linesCount; i++)
							{
								sb.AppendLine("        <div style=\"border-bottom: 1px dashed #94a3b8; height: 16px; width: 100%;\"></div>");
							}
							sb.AppendLine("      </div>");

							sb.AppendLine("    </div>");
							index++;
						}
					}

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");

					return sb.ToString();
				}

				if (type == "multipleChoice")
				{
					var sb = new System.Text.StringBuilder();

					sb.AppendLine("<div class=\"task-card multiple-choice-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 14px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");
					}

					sb.AppendLine("  <div class=\"mc-questions-list\" style=\"display: flex; flex-direction: column; gap: 16px;\">");

					if (root.TryGetProperty("questions", out var questionsProp) && questionsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						int qIndex = 1;
						foreach (var qItem in questionsProp.EnumerateArray())
						{
							string questionText = qItem.TryGetProperty("question", out var qt) ? qt.GetString() ?? "" : "";

							sb.AppendLine("    <div class=\"mc-question-item\" style=\"display: flex; flex-direction: column; gap: 8px;\">");

							// Question Label & Text
							sb.AppendLine("      <div style=\"display: flex; gap: 8px; align-items: flex-start; font-size: 14px; color: #1e293b; font-weight: 500;\">");
							sb.AppendLine($"        <span style=\"font-weight: 600; color: #64748b; min-width: 22px;\">{qIndex}.</span>");
							sb.AppendLine($"        <span style=\"line-height: 1.5; word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(questionText)}</span>");
							sb.AppendLine("      </div>");

							// Options Grid (A, B, C, D style)
							sb.AppendLine("      <div class=\"mc-options\" style=\"padding-left: 30px; display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 10px; margin-top: 4px;\">");

							if (qItem.TryGetProperty("options", out var optionsProp) && optionsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
							{
								int optIndex = 0;
								foreach (var optItem in optionsProp.EnumerateArray())
								{
									string optionText = optItem.TryGetProperty("text", out var ot) ? ot.GetString() ?? "" : "";
									char letter = (char)('A' + optIndex);

									sb.AppendLine("        <div style=\"display: flex; align-items: center; gap: 8px; font-size: 13px; color: #334155; background: #f8fafc; padding: 6px 10px; border: 1px solid #e2e8f0; border-radius: 6px;\">");
									sb.AppendLine($"          <span style=\"font-weight: 700; color: #6366f1;\">{letter})</span>");
									sb.AppendLine($"          <span style=\"word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(optionText)}</span>");
									sb.AppendLine("        </div>");

									optIndex++;
								}
							}

							sb.AppendLine("      </div>");
							sb.AppendLine("    </div>");
							qIndex++;
						}
					}

					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");

					return sb.ToString();
				}

				if (type == "idCard")
				{
					var sb = new System.Text.StringBuilder();

					string title = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() ?? "" : "Information Card";

					sb.AppendLine("<div class=\"task-card id-card-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Instruction Header
					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 14px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");
					}

					// ID Card Frame
					sb.AppendLine("  <div class=\"id-card-frame\" style=\"max-width: 440px; margin: 0 auto; border: 2px solid #0284c7; border-radius: 8px; background: #ffffff; overflow: hidden; box-shadow: 0 2px 4px rgba(0,0,0,0.05);\">");

					// Card Title Header Banner
					sb.AppendLine($"    <div style=\"background: #0284c7; color: #ffffff; padding: 8px 16px; font-weight: 700; font-size: 14px; text-align: center; text-transform: uppercase; letter-spacing: 0.5px;\">{System.Net.WebUtility.HtmlEncode(title)}</div>");

					// Card Fields List
					sb.AppendLine("    <div style=\"display: flex; flex-direction: column; gap: 12px; padding: 16px;\">");

					if (root.TryGetProperty("fields", out var fieldsProp) && fieldsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						foreach (var field in fieldsProp.EnumerateArray())
						{
							string label = field.ValueKind == System.Text.Json.JsonValueKind.String ? field.GetString() ?? "" : "";

							if (!string.IsNullOrWhiteSpace(label))
							{
								// Ensure label ends with a colon for neat layout
								string formattedLabel = label.EndsWith(":") ? label : label + ":";

								sb.AppendLine("      <div style=\"display: flex; align-items: flex-end; gap: 8px; font-size: 13px;\">");
								sb.AppendLine($"        <span style=\"font-weight: 700; color: #334155; white-space: nowrap;\">{System.Net.WebUtility.HtmlEncode(formattedLabel)}</span>");
								sb.AppendLine("        <div style=\"flex: 1; border-bottom: 1px dashed #94a3b8; height: 16px;\"></div>");
								sb.AppendLine("      </div>");
							}
						}
					}

					sb.AppendLine("    </div>");
					sb.AppendLine("  </div>");
					sb.AppendLine("</div>");

					return sb.ToString();
				}

				if (type == "tableExtraction")
				{
					var sb = new System.Text.StringBuilder();

					int rowCount = root.TryGetProperty("rowCount", out var rowProp) && rowProp.TryGetInt32(out int rc) ? rc : 4;

					sb.AppendLine("<div class=\"task-card table-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Instruction
					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 14px; color: #1e293b; text-align: left;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");
					}

					// Table Element
					sb.AppendLine("  <table style=\"width: 100%; border-collapse: collapse; margin-top: 8px; font-size: 13px;\">");

					// Table Header Row
					if (root.TryGetProperty("columns", out var colsProp) && colsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
					{
						sb.AppendLine("    <thead>");
						sb.AppendLine("      <tr style=\"background-color: #f1f5f9;\">");

						foreach (var col in colsProp.EnumerateArray())
						{
							string colName = col.ValueKind == System.Text.Json.JsonValueKind.String ? col.GetString() ?? "" : "";
							if (!string.IsNullOrWhiteSpace(colName))
							{
								sb.AppendLine($"        <th style=\"border: 1px solid #64748b; padding: 10px; font-weight: 700; color: #0f172a; text-align: center;\">{System.Net.WebUtility.HtmlEncode(colName)}</th>");
							}
						}

						sb.AppendLine("      </tr>");
						sb.AppendLine("    </thead>");

						// Table Body Rows
						sb.AppendLine("    <tbody>");
						for (int r = 0; r < rowCount; r++)
						{
							sb.AppendLine("      <tr>");
							foreach (var col in colsProp.EnumerateArray())
							{
								string colName = col.ValueKind == System.Text.Json.JsonValueKind.String ? col.GetString() ?? "" : "";
								if (!string.IsNullOrWhiteSpace(colName))
								{
									sb.AppendLine("        <td style=\"border: 1px solid #cbd5e1; padding: 14px 8px; height: 32px;\"></td>");
								}
							}
							sb.AppendLine("      </tr>");
						}
						sb.AppendLine("    </tbody>");
					}

					sb.AppendLine("  </table>");
					sb.AppendLine("</div>");

					return sb.ToString();
				}

				if (type == "writtenProduction")
				{
					var sb = new System.Text.StringBuilder();

					string context = root.TryGetProperty("context", out var ctx) ? ctx.GetString() ?? "" : "";
					int lineCount = root.TryGetProperty("lineCount", out var lines) && lines.TryGetInt32(out int l) ? l : 8;

					sb.AppendLine("<div class=\"task-card written-production-task\" style=\"margin: 20px 0; padding: 18px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");

					// Context / Situation
					if (!string.IsNullOrWhiteSpace(context))
					{
						sb.AppendLine($"  <p style=\"font-size: 14px; color: #334155; margin-bottom: 12px; font-style: italic;\">{System.Net.WebUtility.HtmlEncode(context)}</p>");
					}

					// Toolbox Block
					if (root.TryGetProperty("toolbox", out var tb))
					{
						string vocab = tb.TryGetProperty("vocabulary", out var v) ? v.GetString() ?? "" : "";
						string connectors = tb.TryGetProperty("connectors", out var c) ? c.GetString() ?? "" : "";
						string grammar = tb.TryGetProperty("grammar", out var g) ? g.GetString() ?? "" : "";

						if (!string.IsNullOrWhiteSpace(vocab) || !string.IsNullOrWhiteSpace(connectors) || !string.IsNullOrWhiteSpace(grammar))
						{
							sb.AppendLine("  <div style=\"border: 1px dashed #f59e0b; background-color: #fffbebfb; padding: 10px 14px; border-radius: 6px; margin-bottom: 14px;\">");
							sb.AppendLine("    <span style=\"font-weight: 700; color: #b45309; font-size: 12px; text-transform: uppercase; display: block; margin-bottom: 4px;\">🧰 Toolbox</span>");

							if (!string.IsNullOrWhiteSpace(vocab))
								sb.AppendLine($"    <div style=\"font-size: 12px; color: #1e293b;\"><strong>Vocabulary:</strong> {System.Net.WebUtility.HtmlEncode(vocab)}</div>");

							if (!string.IsNullOrWhiteSpace(connectors))
								sb.AppendLine($"    <div style=\"font-size: 12px; color: #1e293b;\"><strong>Connectors:</strong> {System.Net.WebUtility.HtmlEncode(connectors)}</div>");

							if (!string.IsNullOrWhiteSpace(grammar))
								sb.AppendLine($"    <div style=\"font-size: 12px; color: #1e293b;\"><strong>Grammar Hints:</strong> {System.Net.WebUtility.HtmlEncode(grammar)}</div>");

							sb.AppendLine("  </div>");
						}
					}

					// Instruction / Bottom Line
					if (!string.IsNullOrWhiteSpace(instruction))
					{
						sb.AppendLine($"  <div style=\"background-color: #f3e8ff; border-left: 4px solid #8b5cf6; padding: 10px; margin-bottom: 16px;\">");
						sb.AppendLine($"    <p style=\"font-weight: 700; color: #6b21a8; font-size: 13px; margin: 0;\">Task: {System.Net.WebUtility.HtmlEncode(instruction)}</p>");
						sb.AppendLine("  </div>");
					}

					// Dotted Writing Lines
					sb.AppendLine("  <div style=\"margin-top: 10px;\">");
					for (int i = 0; i < lineCount; i++)
					{
						sb.AppendLine("    <div style=\"border-bottom: 1px dotted #94a3b8; height: 26px; width: 100%;\"></div>");
					}
					sb.AppendLine("  </div>");

					sb.AppendLine("</div>");

					return sb.ToString();
				}

				// Fallback for general tasks
				return $"<div class=\"task-card\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px;\"><p><b>{System.Net.WebUtility.HtmlEncode(instruction)}</b></p></div>";
			}
			catch
			{
				return $"<div class=\"task-card\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1;\"><pre>{System.Net.WebUtility.HtmlEncode(taskJson)}</pre></div>";
			}
		}

		#endregion

		#region Saving logic

		// Define this delegate in your ViewModel
		public Func<ExamModel, Task<string?>>? RequestSilentPdfExportAsync { get; set; }

		public void DebounceAutoSaveActiveCard(string newHtml)
		{
			if (ActiveCard == null) return;

			ActiveCard.HtmlContent = newHtml;

			_autoSaveCts?.Cancel();
			_autoSaveCts = new CancellationTokenSource();
			var token = _autoSaveCts.Token;

			_ = Task.Run(async () =>
			{
				try
				{
					await Task.Delay(1000, token);
					if (token.IsCancellationRequested) return;

					await SaveActiveCardContentAsync(ActiveCard.Id, newHtml);
				}
				catch (TaskCanceledException)
				{
					// Expected when user continues typing
				}
			}, token);
		}

		public async Task SaveActiveCardContentAsync(int cardId, string htmlContent)
		{
			if (cardId <= 0) return;

			ExamModel? currentCard = null;

			// 1. Persist HTML content to SQLite first
			await RunDbAsync(async db =>
			{
				currentCard = await db.Set<ExamModel>().FindAsync(cardId);
				if (currentCard != null)
				{
					currentCard.HtmlContent = htmlContent;
					await db.SaveChangesAsync();
				}
			});

			// 2. Trigger the silent PDF generation callback on the UI thread
			if (currentCard != null && RequestSilentPdfExportAsync != null)
			{
				await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () =>
				{
					string? savedPdfPath = await RequestSilentPdfExportAsync(currentCard);

					if (!string.IsNullOrEmpty(savedPdfPath))
					{
						// 3. Save the generated PDF path directly into the ExamModel Path column
						await RunDbAsync(async db =>
						{
							var cardToUpdate = await db.Set<ExamModel>().FindAsync(cardId);
							if (cardToUpdate != null)
							{
								cardToUpdate.Path = savedPdfPath;
								currentCard.Path = savedPdfPath; // Keep in-memory model in sync
								await db.SaveChangesAsync();
							}
						});

						System.Diagnostics.Debug.WriteLine($"[AutoSave] Exam silent PDF cached and path stored at: {savedPdfPath}");
					}
				});
			}
		}

		#endregion

		#region Tasks Classes

		public partial class MatchPairItem : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
		{
			[ObservableProperty]
			private string _uniqueId = string.Empty;

			[ObservableProperty]
			private string _leftText = string.Empty;

			[ObservableProperty]
			private string _leftImagePath = string.Empty;

			[ObservableProperty]
			private string _rightText = string.Empty;

			[ObservableProperty]
			private string _rightImagePath = string.Empty;

			[ObservableProperty]
			private bool _isImageLocked = false;

			[ObservableProperty]
			private bool _isRightImageLocked = false;
		}

		public partial class FillInTheBlanksItem : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
		{
			[ObservableProperty]
			private string _uniqueId = string.Empty;

			[ObservableProperty]
			private string _fullSentence = string.Empty;

			[ObservableProperty]
			private string _wordsToHide = string.Empty;
		}

		public partial class CategoryGroupItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _categoryName = string.Empty;

			[ObservableProperty]
			private string _colorOrCode = string.Empty;

			[ObservableProperty]
			private string _categoryItemsRawText = string.Empty;
		}

		public partial class OddOneOutGroupItemViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
		{
			[ObservableProperty]
			private string _wordsRawText = string.Empty;

			[ObservableProperty]
			private string _oddWord = string.Empty;

			public OddOneOutGroupItemViewModel() { }
		}

		public partial class HandwritingLineItem : ObservableObject
		{
			[ObservableProperty]
			private string _uniqueId = Guid.NewGuid().ToString("N");

			[ObservableProperty]
			private int _lineNumber = 1;

			[ObservableProperty]
			private string _text = string.Empty;
		}

		public partial class PictureOrderingItem : ObservableObject
		{
			[ObservableProperty]
			private string _uniqueId = System.Guid.NewGuid().ToString();

			[ObservableProperty]
			private int _stepNumber;

			[ObservableProperty]
			private string _imagePath = string.Empty;

			[ObservableProperty]
			private string _imageFileName = string.Empty;

			[ObservableProperty]
			private bool _hasImage = false;
		}

		public partial class DiagramLabelItem : ObservableObject
		{
			[ObservableProperty]
			private string _uniqueId = System.Guid.NewGuid().ToString();

			[ObservableProperty]
			private int _number;

			[ObservableProperty]
			private string _correctAnswer = string.Empty;

			// Stored as normalized ratios (0.0 to 1.0) relative to image dimensions
			// to ensure accuracy when rendered in Avalonia or printed via QuestPDF
			[ObservableProperty]
			private double _xRatio;

			[ObservableProperty]
			private double _yRatio;

			// Pixel coordinates bound directly to Canvas.Left and Canvas.Top in the overlay UI
			[ObservableProperty]
			private double _pixelX;

			[ObservableProperty]
			private double _pixelY;
		}

		public partial class WordUnscrambleItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _originalWord = string.Empty;

			[ObservableProperty]
			private string _scrambledWord = string.Empty;

			public WordUnscrambleItemViewModel() { }

			public WordUnscrambleItemViewModel(string originalWord, string scrambledWord = "")
			{
				OriginalWord = originalWord;
				ScrambledWord = string.IsNullOrWhiteSpace(scrambledWord) ? ScrambleText(originalWord) : scrambledWord;
			}

			partial void OnOriginalWordChanged(string value)
			{
				ScrambledWord = ScrambleText(value);
			}

			[RelayCommand]
			private void GenerateScramble()
			{
				ScrambledWord = ScrambleText(OriginalWord);
			}

			private static string ScrambleText(string input)
			{
				if (string.IsNullOrWhiteSpace(input)) return string.Empty;

				var cleanInput = input.Replace(" ", "").Replace("-", "").ToUpper();
				if (cleanInput.Length <= 1) return cleanInput;

				var chars = cleanInput.ToCharArray();
				var rng = System.Random.Shared;

				// Shuffle until guaranteed different from the original word (for length > 1)
				do
				{
					for (int i = chars.Length - 1; i > 0; i--)
					{
						int k = rng.Next(i + 1);
						(chars[i], chars[k]) = (chars[k], chars[i]);
					}
				} while (new string(chars) == cleanInput && cleanInput.Distinct().Count() > 1);

				// Joins with hyphens (e.g., "P-P-L-E-A")
				return string.Join("-", chars);
			}
		}

		public partial class SentenceScrambleItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _originalSentence = string.Empty;

			[ObservableProperty]
			private string _scrambledSentence = string.Empty;

			public SentenceScrambleItemViewModel() { }

			public SentenceScrambleItemViewModel(string originalSentence, string scrambledSentence = "")
			{
				OriginalSentence = originalSentence;
				ScrambledSentence = string.IsNullOrWhiteSpace(scrambledSentence)
					? ScrambleSentenceWords(originalSentence)
					: scrambledSentence;
			}

			partial void OnOriginalSentenceChanged(string value)
			{
				ScrambledSentence = ScrambleSentenceWords(value);
			}

			[RelayCommand]
			private void GenerateScramble()
			{
				ScrambledSentence = ScrambleSentenceWords(OriginalSentence);
			}

			private static string ScrambleSentenceWords(string input)
			{
				if (string.IsNullOrWhiteSpace(input)) return string.Empty;

				// Extracts words and punctuation marks (e.g., '.', '?', '!', ',', ';') as separate tokens
				var tokens = Regex.Matches(input, @"\w+|[^\w\s]")
								  .Cast<Match>()
								  .Select(m => m.Value)
								  .ToArray();

				if (tokens.Length <= 1) return input;

				var rng = Random.Shared;
				var shuffled = tokens.ToArray();

				// Reshuffle tokens until they differ from the original order
				do
				{
					for (int i = shuffled.Length - 1; i > 0; i--)
					{
						int k = rng.Next(i + 1);
						(shuffled[i], shuffled[k]) = (shuffled[k], shuffled[i]);
					}
				} while (shuffled.SequenceEqual(tokens) && tokens.Distinct().Count() > 1);

				// Format separated by slashes (e.g., "cat / . / sleeping / is / on / the / mat / The")
				return string.Join(" / ", shuffled);
			}
		}

		public partial class ImageWordMatchItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _imagePath = string.Empty;

			[ObservableProperty]
			private string _imageName = string.Empty;

			[ObservableProperty]
			private string _correctWord = string.Empty;

			[ObservableProperty]
			private string _optionsText = string.Empty;

			public ImageWordMatchItemViewModel() { }

			public ImageWordMatchItemViewModel(string imagePath, string correctWord = "", string optionsText = "")
			{
				ImagePath = imagePath;
				CorrectWord = correctWord;
				OptionsText = optionsText;
			}
		}

		public partial class TrueFalseItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _statementText = string.Empty;

			[ObservableProperty]
			private bool _isTrue = true;

			[RelayCommand]
			private void SetIsTrue()
			{
				IsTrue = true;
			}

			[RelayCommand]
			private void SetIsFalse()
			{
				IsTrue = false;
			}
		}

		public partial class WhQuestionItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _questionText = string.Empty;

			[ObservableProperty]
			private int _answerLines = 2;
		}

		public partial class MultipleChoiceQuestionViewModel : ObservableObject
		{
			public string QuestionId { get; } = Guid.NewGuid().ToString("N");

			[ObservableProperty]
			private string _questionText = string.Empty;

			public ObservableCollection<MultipleChoiceOptionViewModel> Options { get; } = new();

			[RelayCommand]
			public void AddOption()
			{
				var opt = new MultipleChoiceOptionViewModel { OptionText = string.Empty, IsCorrect = false };
				if (Options.Count == 0)
				{
					opt.IsCorrect = true;
				}
				Options.Add(opt);
			}

			[RelayCommand]
			public void DeleteOption(MultipleChoiceOptionViewModel option)
			{
				if (option != null && Options.Contains(option))
				{
					Options.Remove(option);

					// Ensure at least one option stays selected as correct if available
					if (option.IsCorrect && Options.Count > 0)
					{
						Options[0].IsCorrect = true;
					}
				}
			}
		}

		public partial class MultipleChoiceOptionViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _optionText = string.Empty;

			[ObservableProperty]
			private bool _isCorrect = false;
		}

		public partial class IdCardFieldItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _fieldLabel = string.Empty;
		}

		public partial class TableColumnItemViewModel : ObservableObject
		{
			[ObservableProperty]
			private string _headerName = string.Empty;
		}

		public partial class TextPassageItemViewModel : ObservableObject
			{
				[ObservableProperty]
				private string _instructionText = "Read the passage carefully and answer the questions below:";

				[ObservableProperty]
				private string _content = string.Empty;

				[ObservableProperty]
				private string? _imagePath;

				[ObservableProperty]
				private Bitmap? _image;
		}

		#endregion

		#region Automatic Instruction Formatting Engine

		private void AttachCategoryGroupListeners()
		{
			foreach (var group in CategoryGroups)
			{
				group.PropertyChanged -= OnCategoryGroupItemPropertyChanged;
				group.PropertyChanged += OnCategoryGroupItemPropertyChanged;
			}
		}

		private void DetachCategoryGroupListeners()
		{
			foreach (var group in CategoryGroups)
			{
				group.PropertyChanged -= OnCategoryGroupItemPropertyChanged;
			}
		}

		private void OnCategoryGroupItemPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
		{
			// Auto-update instruction whenever CategoryName or ColorOrCode changes
			if (e.PropertyName == nameof(CategoryGroupItemViewModel.CategoryName) ||
				e.PropertyName == nameof(CategoryGroupItemViewModel.ColorOrCode))
			{
				UpdateInstructionHeader();
			}
		}

		private void UpdateInstructionHeader()
		{
			if (_isSuppressingAutoInstruction || CategoryGroups.Count == 0)
				return;

			var validGroups = CategoryGroups
				.Where(g => !string.IsNullOrWhiteSpace(g.CategoryName))
				.ToList();

			if (!validGroups.Any())
				return;

			switch (SelectedSortingModeIndex)
			{
				case 0: // Color Code Mode
					var colorParts = validGroups
						.Select(g => $"{g.CategoryName.Trim().ToLower()} {g.ColorOrCode.Trim().ToUpper()}")
						.ToList();

					if (colorParts.Count == 1)
					{
						CategoryTaskInstruction = $"Color the {colorParts[0]}.";
					}
					else
					{
						string joinedColors = string.Join(", ", colorParts.Take(colorParts.Count - 1)) + " and " + colorParts.Last();
						CategoryTaskInstruction = $"Color the {joinedColors}.";
					}
					break;

				case 1: // Column Sort
					var catNamesColumn = validGroups.Select(g => g.CategoryName.Trim()).ToList();
					string joinedCatNamesCol = catNamesColumn.Count > 1
						? string.Join(", ", catNamesColumn.Take(catNamesColumn.Count - 1)) + " or " + catNamesColumn.Last()
						: catNamesColumn.FirstOrDefault() ?? "";

					CategoryTaskInstruction = $"Classify the words into the correct columns ({joinedCatNamesCol}).";
					break;

				case 2: // Bubble / Path Sort
					var catNamesBubble = validGroups.Select(g => g.CategoryName.Trim()).ToList();
					string joinedCatNamesBubble = catNamesBubble.Count > 1
						? string.Join(", ", catNamesBubble.Take(catNamesBubble.Count - 1)) + " and " + catNamesBubble.Last()
						: catNamesBubble.FirstOrDefault() ?? "";

					CategoryTaskInstruction = $"Group the words into their target areas ({joinedCatNamesBubble}).";
					break;
			}
		}

		private string GetDefaultColorName(int index)
		{
			string[] palette = { "Red", "Green", "Blue", "Yellow", "Orange", "Purple", "Pink", "Brown" };
			return palette[index % palette.Length];
		}

		#endregion

		#endregion
	}
}
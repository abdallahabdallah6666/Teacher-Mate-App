using Avalonia.Controls;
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
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using Avalonia.Platform.Storage;

namespace Teacher_companion.ViewModels
{
    public partial class WorksheetStudioViewModel : ViewModelBase
    {
        #region Fields & Services

        private readonly IWindowService _windowService;
        private WorksheetModel? _cardToRename;
        private CancellationTokenSource? _autoSaveCts;

        #endregion

        #region Constructor

        public WorksheetStudioViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            TeacherName = App.AccountService.FullName;
            SchoolName = App.AccountService.Schools.FirstOrDefault() ?? string.Empty;

            string rawGrade = App.ClassData?.SelectedGrade ?? "3AP";
            SelectedGrade = NormalizeGradeToDbLevel(rawGrade);
            IsDrawerOpen = false;

            _ = InitializeSyllabusAndSelectFirstSessionAsync();
        }

        private async Task InitializeSyllabusAndSelectFirstSessionAsync()
        {
            await LoadSyllabusTreeAsync();

            // Traverse the loaded tree hierarchy to find the first valid SessionId
            var firstSessionId = CurriculumNodes
                .SelectMany(seq => seq.Children)      // Traverse Sections
                .SelectMany(sec => sec.Children)      // Traverse Sessions
                .FirstOrDefault(sess => sess.SessionId > 0)
                ?.SessionId;

            if (firstSessionId.HasValue && firstSessionId.Value > 0)
            {
                SelectedSessionId = firstSessionId.Value;
                await OnSessionSelectedAsync(firstSessionId.Value);
            }
        }

        #endregion

        #region Observable Properties - AI Overlays

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isAlertModalOpen = false;

        [ObservableProperty]
        private string _alertMessageText = "Don't forget to enter a Session Objective first so the AI knows what to generate!";

        [ObservableProperty]
        private string _alertTitleText = "Notice";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isAiGenerating;

        [ObservableProperty]
        private string _aiStatusMessage = "Generating teaching card content...";

        #endregion

        #region Observable Properties - Header & Metadata

        [ObservableProperty]
        private string _teacherName = string.Empty;

        [ObservableProperty]
        private string _schoolName = string.Empty;

        [ObservableProperty]
        private string _selectedGrade = "3AP";

        [ObservableProperty]
        private string _activeSequenceTitle = "Sequence One";

        [ObservableProperty]
        private string _activeSectionTitle = "Section 01";

        [ObservableProperty]
        private string _activeSessionTitle = "Select a session from tree";

        #endregion

        #region Observable Properties - Syllabus Drawer Tree

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isDrawerOpen = true;

        [ObservableProperty]
        private CurriculumNodeViewModel? _selectedCurriculumNode;

        [ObservableProperty]
        private ObservableCollection<CurriculumNodeViewModel> _curriculumNodes = new();

        [ObservableProperty]
        private int _selectedSessionId = -1;

        #endregion

        #region Observable Properties - Library & Cards Overlay

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsWebViewOpen))]
        private bool _isLibraryOverlayOpen = false;

        [ObservableProperty]
        private ObservableCollection<WorksheetModel> _availableCards = new();

        [ObservableProperty]
        private WorksheetModel? _activeCard;

        // Alias getter for XAML bindings using SessionWorksheets
        public ObservableCollection<WorksheetModel> SessionWorksheets => AvailableCards;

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

        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                SelectedSessionId = value.SessionId;
                _ = OnSessionSelectedAsync(SelectedSessionId);
                IsDrawerOpen = false;
            }
        }

        partial void OnActiveCardChanged(WorksheetModel? value)
        {
            if (value != null)
            {
                ActiveCard = value;
            }
        }

        public bool IsWebViewOpen => !(IsDrawerOpen || IsLibraryOverlayOpen || IsAlertModalOpen || IsAiGenerating || 
            IsTaskTypePickerOpen || IsMatchEditorOpen || IsFillInTheBlanksEditorOpen || IsCategorySortingEditorOpen) && !IsEditorLoading;

        #endregion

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
                    // Initialize Odd One Out
                    break;

                case "handwriting":
                    // Initialize Handwriting Lines
                    break;

                case "pictureOrder":
                    // Initialize Picture Order
                    break;

                case "labelPicture":
                    // Initialize Label Diagram
                    break;

                case "wordUnscramble":
                    // Initialize Word Unscramble
                    break;

                case "wordSearch":
                    // Initialize Word Search
                    break;

                case "sentenceJumble":
                    // Initialize Sentence Builder
                    break;

                default:
                    System.Diagnostics.Debug.WriteLine($"Unknown task type selected: {taskType}");
                    break;
            }

            CloseTaskTypePicker();
        }

        #endregion

        #region Tasks

            #region Matching Pairs Task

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
                private async Task GenerateMatchTaskWithAiAsync()
                {
                    try
                    {
                        string sequenceContext = !string.IsNullOrWhiteSpace(ActiveSequenceTitle) ? ActiveSequenceTitle : "Primary English";
                        string sectionContext = !string.IsNullOrWhiteSpace(ActiveSectionTitle) ? ActiveSectionTitle : "Vocabulary";

                        string prompt = $$"""
        Create a simple matching exercise for young primary-school English learners.

        CONTEXT:
        Sequence: {{sequenceContext}}
        Section: {{sectionContext}}

        RULES:
        1. Create exactly 4 pairs.
        2. Use simple, real English vocabulary appropriate for young children.
        3. Each pair must have a clear and obvious connection.
        4. The LEFT item and RIGHT item must be different words or short phrases.
        5. Do NOT repeat any word between the left and right sides.
        6. Each item must contain 1-3 words maximum.
        7. Do NOT use placeholders such as "Item 1", "Word A", "Example", etc.
        8. Do NOT use colors as the only difference between items.
        9. Do NOT create weak or vague connections.
        10. Prefer clear relationships such as:
           - animal → its sound
           - animal → its baby
           - object → where it is found
           - person → action
           - number → number word
           - object → its use
           - food → category
           - classroom object → classroom location
        11. All 4 pairs must be different from each other.
        12. The exercise must be suitable for primary-school English learners.

        IMPORTANT:
        The RIGHT item must be the correct match for the LEFT item.
        Example:
        "cat" → "meow"
        "dog" → "bark"
        "book" → "read"
        "pencil" → "write"

        Return ONLY a valid raw JSON object.
        Do NOT use markdown.
        Do NOT use ```.

        JSON FORMAT:
        {
          "instruction": "Match the items:",
          "pairs": [
            {"left": "...", "right": "..."},
            {"left": "...", "right": "..."},
            {"left": "...", "right": "..."},
            {"left": "...", "right": "..."}
          ]
        }
        """;

                        string rawResponse = await Teacher_companion.Services.LocalQwenAiService.Instance.GenerateContentAsync(
                            prompt,
                            Teacher_companion.Services.SystemPromptContext.PupilMaterial);

                        if (string.IsNullOrWhiteSpace(rawResponse))
                            return;

                        // Clean markdown code blocks if the model includes them
                        string cleanJson = rawResponse.Trim();
                        int jsonStart = cleanJson.IndexOf('{');
                        int jsonEnd = cleanJson.LastIndexOf('}');
                        if (jsonStart >= 0 && jsonEnd > jsonStart)
                        {
                            cleanJson = cleanJson.Substring(jsonStart, jsonEnd - jsonStart + 1);
                        }

                        using var jsonDoc = System.Text.Json.JsonDocument.Parse(cleanJson);
                        var root = jsonDoc.RootElement;

                        if (root.TryGetProperty("instruction", out var instProp))
                        {
                            MatchInstructionText = instProp.GetString() ?? "Match column A with column B:";
                        }

                        EditingMatchPairs.Clear();

                        if (root.TryGetProperty("pairs", out var pairsProp) && pairsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                        {
                            foreach (var pairElement in pairsProp.EnumerateArray())
                            {
                                string left = pairElement.TryGetProperty("left", out var lProp) ? lProp.GetString() ?? string.Empty : string.Empty;
                                string right = pairElement.TryGetProperty("right", out var rProp) ? rProp.GetString() ?? string.Empty : string.Empty;

                                if (!string.IsNullOrWhiteSpace(left) && !string.IsNullOrWhiteSpace(right))
                                {
                                    EditingMatchPairs.Add(new MatchPairItem
                                    {
                                        UniqueId = Guid.NewGuid().ToString("N"),
                                        LeftText = left,
                                        LeftImagePath = string.Empty,
                                        RightText = right,
                                        RightImagePath = string.Empty,
                                        IsImageLocked = false,
                                        IsRightImageLocked = false
                                    });
                                }
                            }
                            ShuffleMatchPairs();
                        }

                        if (EditingMatchPairs.Count == 0)
                        {
                            AddMatchPair();
                            AddMatchPair();
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[AI Generation Error] Failed to generate match task: {ex.Message}");
                        if (EditingMatchPairs.Count == 0)
                        {
                            AddMatchPair();
                        }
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
                        ActiveCard.HtmlContent = AppendTaskToHtmlWorksheetString(ActiveCard.HtmlContent, jsonString);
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

            #region Fill-in-the-Blanks Task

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
            private async Task GenerateFillInTheBlanksTaskWithAiAsync()
            {
                try
                {
                    string sequenceContext = !string.IsNullOrWhiteSpace(ActiveSequenceTitle) ? ActiveSequenceTitle : "Primary English";
                    string sectionContext = !string.IsNullOrWhiteSpace(ActiveSectionTitle) ? ActiveSectionTitle : "Vocabulary";

                    string prompt = $$"""
                            Generate a fill-in-the-blanks exercise.

                            CONTEXT:
                            Sequence: {{sequenceContext}}
                            Section: {{sectionContext}}

                            Generate EXACTLY 3 items.

                            For each item:
                            - "fullSentence" = a complete sentence.
                            - "wordsToHide" = exactly ONE word from that sentence.
                            - The hidden word must appear exactly once in the sentence.
                            - The sentence must contain 2-6 words.
                            - Use simple vocabulary suitable for young primary-school children.
                            - Make all 3 sentences different.
                            - Make the sentences relevant to the context.

                            IMPORTANT:
                            Do NOT write the exercise yourself.
                            Do NOT write "Fill in the blanks".
                            Do NOT create a word bank.
                            Do NOT number the items.
                            Do NOT add explanations.
                            Do NOT add any text outside the JSON.

                            OUTPUT ONLY THIS JSON STRUCTURE:

                            {
                              "instruction": "Fill in the blanks:",
                              "items": [
                                {
                                  "fullSentence": "The cat is sleeping.",
                                  "wordsToHide": "sleeping"
                                },
                                {
                                  "fullSentence": "I eat an apple.",
                                  "wordsToHide": "apple"
                                },
                                {
                                  "fullSentence": "The boy can run.",
                                  "wordsToHide": "run"
                                }
                              ]
                            }
                            """;

                    string rawResponse = await Teacher_companion.Services.LocalQwenAiService.Instance.GenerateContentAsync(
                        prompt,
                        Teacher_companion.Services.SystemPromptContext.PupilMaterial);

                    if (string.IsNullOrWhiteSpace(rawResponse))
                        return;

                    string cleanJson = rawResponse.Trim();
                    int jsonStart = cleanJson.IndexOf('{');
                    int jsonEnd = cleanJson.LastIndexOf('}');
                    if (jsonStart >= 0 && jsonEnd > jsonStart)
                    {
                        cleanJson = cleanJson.Substring(jsonStart, jsonEnd - jsonStart + 1);
                    }

                    using var jsonDoc = System.Text.Json.JsonDocument.Parse(cleanJson);
                    var root = jsonDoc.RootElement;

                    if (root.TryGetProperty("instruction", out var instProp))
                    {
                        FillInTheBlanksInstructionText = instProp.GetString() ?? "Fill in the blanks:";
                    }

                    EditingFillInTheBlanksItems.Clear();

                    if (root.TryGetProperty("items", out var itemsProp) && itemsProp.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        foreach (var itemElement in itemsProp.EnumerateArray())
                        {
                            string fullSentence = itemElement.TryGetProperty("fullSentence", out var fsProp) ? fsProp.GetString() ?? string.Empty : string.Empty;
                            string wordsToHide = itemElement.TryGetProperty("wordsToHide", out var wthProp) ? wthProp.GetString() ?? string.Empty : string.Empty;

                            if (!string.IsNullOrWhiteSpace(fullSentence) && !string.IsNullOrWhiteSpace(wordsToHide))
                            {
                                EditingFillInTheBlanksItems.Add(new FillInTheBlanksItem
                                {
                                    UniqueId = Guid.NewGuid().ToString("N"),
                                    FullSentence = fullSentence,
                                    WordsToHide = wordsToHide
                                });
                            }
                        }
                    }

                    if (EditingFillInTheBlanksItems.Count == 0)
                    {
                        AddFillInTheBlanksItem();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AI Generation Error] Failed to generate fill-in-the-blanks task: {ex.Message}");
                    if (EditingFillInTheBlanksItems.Count == 0)
                    {
                        AddFillInTheBlanksItem();
                    }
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
                    ActiveCard.HtmlContent = AppendTaskToHtmlWorksheetString(ActiveCard.HtmlContent, jsonString);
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

            private bool _isEditingExistingCategoryTask = false;
            private string? _editingCategoryTaskId = null;

            public void OpenCategorySortingEditorForNewTask()
            {
                _isEditingExistingCategoryTask = false;
                _editingCategoryTaskId = null;

                CategoryTaskInstruction = "Color the words according to the key below:";
                SelectedSortingModeIndex = 0;

                CategoryGroups.Clear();
                CategoryGroups.Add(new CategoryGroupItemViewModel { CategoryName = "Category 1", ColorOrCode = "Red", CategoryItemsRawText = "Apple, Cherry, Strawberry" });
                CategoryGroups.Add(new CategoryGroupItemViewModel { CategoryName = "Category 2", ColorOrCode = "Green", CategoryItemsRawText = "Lime, Grape, Cucumber" });

                IsCategorySortingEditorOpen = true;
            }

            [RelayCommand]
            private void AddCategoryGroup()
            {
                CategoryGroups.Add(new CategoryGroupItemViewModel
                {
                    CategoryName = $"Category {CategoryGroups.Count + 1}",
                    ColorOrCode = "Blue",
                    CategoryItemsRawText = ""
                });
            }

            [RelayCommand]
            private void DeleteCategoryGroup(CategoryGroupItemViewModel group)
            {
                if (group != null && CategoryGroups.Contains(group))
                {
                    CategoryGroups.Remove(group);
                }
            }

            [RelayCommand]
            private void CancelCategoryTask()
            {
                IsCategorySortingEditorOpen = false;
                CategoryGroups.Clear();
            }

            [RelayCommand]
            private async Task SaveCategoryTaskAsync()
            {
                if (string.IsNullOrWhiteSpace(CategoryTaskInstruction) || CategoryGroups.Count == 0)
                    return;


                IsCategorySortingEditorOpen = false;
                await Task.CompletedTask;
            }

            [RelayCommand]
            private async Task GenerateCategoriesWithAiAsync()
            {
                await Task.CompletedTask;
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

        #region Drawer Commands

        [RelayCommand]
        private void ToggleDrawer() => IsDrawerOpen = !IsDrawerOpen;

        [RelayCommand]
        private void OpenDrawer() => IsDrawerOpen = true;

        [RelayCommand]
        private void CloseDrawer() => IsDrawerOpen = false;

        #endregion

        #region Syllabus & Session Management Commands

        [RelayCommand]
        public async Task LoadSyllabusTreeAsync()
        {
            CurriculumNodes.Clear();

            try
            {
                var sequences = await RunDbAsync(async db =>
                    await db.Set<SequenceModel>()
                        .AsNoTracking()
                        .Where(s => s.Level == SelectedGrade)
                        .Include(s => s.Sections)
                            .ThenInclude(sec => sec.Sessions)
                        .OrderBy(s => s.SequenceIndex)
                        .ToListAsync());

                foreach (var seq in sequences)
                {
                    var seqNode = new CurriculumNodeViewModel { Title = seq.SequenceTitle };

                    foreach (var sec in seq.Sections)
                    {
                        var secNode = new CurriculumNodeViewModel { Title = sec.SectionTitle };

                        foreach (var sess in sec.Sessions)
                        {
                            var sessNode = new CurriculumNodeViewModel
                            {
                                Title = sess.SessionTypeName,
                                SessionId = sess.Id
                            };

                            secNode.Children.Add(sessNode);
                        }

                        seqNode.Children.Add(secNode);
                    }

                    CurriculumNodes.Add(seqNode);
                }
            }
            catch (Exception)
            {
                // Intentionally ignored
            }
        }

        private async Task OnSessionSelectedAsync(int sessionId)
        {
            try
            {
                var sessionEntity = await RunDbAsync(async db =>
                    await db.Set<SessionModel>()
                        .AsNoTracking()
                        .Include(s => s.Section!)
                            .ThenInclude(sec => sec!.Sequence)
                        .FirstOrDefaultAsync(s => s.Id == sessionId));

                if (sessionEntity?.Section?.Sequence != null)
                {
                    ActiveSequenceTitle = sessionEntity.Section.Sequence.SequenceTitle;
                    ActiveSectionTitle = sessionEntity.Section.SectionTitle;
                    ActiveSessionTitle = sessionEntity.SessionTypeName;
                }

                await FetchCardsForCurrentSessionAsync();

                var defaultCard = AvailableCards.FirstOrDefault(c => c.IsActiveWorksheet)
                                  ?? AvailableCards.FirstOrDefault();

                if (defaultCard != null)
                {
                    SelectCard(defaultCard);
                }
                else
                {
                    await CreateNewCardAsync();
                    if (AvailableCards.Count > 0)
                    {
                        ActiveCard = AvailableCards[0];
                    }
                }
            }
            catch (Exception)
            {
                // Intentionally ignored
            }
        }

        #endregion

        #region Library & Card Operations Commands

        [RelayCommand]
        private void OpenLibrary()
        {
            if (SelectedSessionId <= 0) return;

            _ = FetchCardsForCurrentSessionAsync();
            IsLibraryOverlayOpen = true;
        }

        [RelayCommand]
        private async Task CloseLibraryAsync()
        {
            if (ActiveCard == null) return;

            if (AvailableCards.Any(card => card.WorksheetTitle == ActiveCard.WorksheetTitle))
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
            if (SelectedSessionId <= 0) return;

            string baseTitle = "Card Version";
            int count = AvailableCards.Count + 1;
            string newTitle = $"{baseTitle} {count}";

            while (AvailableCards.Any(c => c.WorksheetTitle.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
            {
                count++;
                newTitle = $"{baseTitle} {count}";
            }

            // Load default template
            string templatePath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "HTMLTemplates",
                "WorksheetTemplate.html");

            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException(
                    "The Worksheet template could not be found.",
                    templatePath);
            }

            string templateHtml = await File.ReadAllTextAsync(templatePath);

            // Fill app-controlled fields

            templateHtml = templateHtml
                .Replace("{{TeacherName}}", WebUtility.HtmlEncode(TeacherName ?? string.Empty))
                .Replace("{{SchoolName}}", WebUtility.HtmlEncode(SchoolName ?? string.Empty))
                .Replace("{{SelectedGrade}}", WebUtility.HtmlEncode(GradeNameParser(SelectedGrade) ?? string.Empty))
                .Replace("{{ActiveSequenceTitle}}", WebUtility.HtmlEncode(ActiveSequenceTitle ?? string.Empty))
                .Replace("{{ActiveSectionTitle}}", WebUtility.HtmlEncode(ActiveSectionTitle ?? string.Empty))
                .Replace("{{ActiveSessionTitle}}", WebUtility.HtmlEncode(ActiveSessionTitle ?? string.Empty));

            var newCard = new WorksheetModel
            {
                SessionModelId = SelectedSessionId,
                WorksheetTitle = newTitle,
                IsActiveWorksheet = AvailableCards.Count == 0,
                HtmlContent = templateHtml
            };

            await RunDbAsync(async db =>
            {
                db.Set<WorksheetModel>().Add(newCard);
                await db.SaveChangesAsync();
            });

            await FetchCardsForCurrentSessionAsync();
        }

        [RelayCommand]
        private void SelectCard(WorksheetModel? card)
        {
            if (card == null) return;

            ActiveCard = card;
            IsLibraryOverlayOpen = false;
        }

        [RelayCommand]
        private async Task ToggleSetActiveCardAsync(WorksheetModel? card)
        {
            if (card == null || SelectedSessionId <= 0) return;

            try
            {
                await RunDbAsync(async db =>
                {
                    var allSessionCards = await db.Set<WorksheetModel>()
                        .Where(c => c.SessionModelId == SelectedSessionId)
                        .ToListAsync();

                    foreach (var c in allSessionCards)
                    {
                        c.IsActiveWorksheet = (c.Id == card.Id);
                    }

                    await db.SaveChangesAsync();
                });

                await FetchCardsForCurrentSessionAsync();
            }
            catch (Exception)
            {
                // Intentionally ignored
            }
        }

        [RelayCommand]
        private async Task DuplicateCardAsync(WorksheetModel? card)
        {
            if (card == null) return;

            string dupTitle = $"{card.WorksheetTitle} (Copy)";
            int counter = 1;

            while (AvailableCards.Any(c => c.WorksheetTitle.Equals(dupTitle, StringComparison.OrdinalIgnoreCase)))
            {
                counter++;
                dupTitle = $"{card.WorksheetTitle} (Copy {counter})";
            }

            var duplicate = new WorksheetModel
            {
                SessionModelId = card.SessionModelId,
                WorksheetTitle = dupTitle,
                IsActiveWorksheet = false,
                HtmlContent = card.HtmlContent
            };

            await RunDbAsync(async db =>
            {
                db.Set<WorksheetModel>().Add(duplicate);
                await db.SaveChangesAsync();
            });

            await FetchCardsForCurrentSessionAsync();
        }

        [RelayCommand]
        private async Task RemoveCardAsync(WorksheetModel? card)
        {
            if (card == null) return;

            await RunDbAsync(async db =>
            {
                if (card.IsActiveWorksheet)
                {
                    var activeReplacement = await db.Set<WorksheetModel>()
                        .Where(c => c.SessionModelId == SelectedSessionId && c.Id != card.Id)
                        .FirstOrDefaultAsync();

                    if (activeReplacement != null)
                    {
                        activeReplacement.IsActiveWorksheet = true;
                    }
                }

                var entityToRemove = await db.Set<WorksheetModel>().FindAsync(card.Id);
                if (entityToRemove != null)
                {
                    db.Set<WorksheetModel>().Remove(entityToRemove);
                    await db.SaveChangesAsync();
                }
            });

            await FetchCardsForCurrentSessionAsync();
        }

        private async Task FetchCardsForCurrentSessionAsync()
        {
            try
            {
                AvailableCards.Clear();
                OnPropertyChanged(nameof(SessionWorksheets));

                var cards = await RunDbAsync(async db =>
                    await db.Set<WorksheetModel>()
                        .AsNoTracking()
                        .Where(c => c.SessionModelId == SelectedSessionId)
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
        private void OpenRenameDialog(WorksheetModel? card)
        {
            if (card == null) return;

            _cardToRename = card;
            RenameInputText = card.WorksheetTitle;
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
                c.WorksheetTitle.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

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
                    var dbCard = await db.Set<WorksheetModel>().FindAsync(cardId);
                    if (dbCard != null)
                    {
                        dbCard.WorksheetTitle = cleanName;
                        await db.SaveChangesAsync();
                    }
                });

                _cardToRename.WorksheetTitle = cleanName;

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

        #region Generate With Ai Command

        [RelayCommand]
        private async Task GenerateWithAiAsync(CancellationToken cancellationToken)
        {
            IsAlertModalOpen = true;
            await Task.CompletedTask;
        }


        [RelayCommand]
        private void AcknowledgeAlert() { IsAlertModalOpen = false; }

        #endregion

        #region Private Helper Methods & Classes

        private string CleanRawAiResponse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            return raw.Replace("```json", "", StringComparison.OrdinalIgnoreCase)
                      .Replace("```", "")
                      .Replace("json", "", StringComparison.OrdinalIgnoreCase)
                      .Replace("'", "")
                      .Trim();
        }

        private string CleanTextFormatting(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string cleaned = input.Replace("`", "")
                                  .Replace("'", "")
                                  .Trim();

            cleaned = cleaned.Replace("\r\n", "<br/>")
                             .Replace("\n", "<br/>")
                             .Replace("\r", "<br/>");

            return Regex.Replace(cleaned, @"(<br\s*/?>\s*){3,}", "<br/><br/>");
        }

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

            await RunDbAsync(async db =>
            {
                var card = await db.Set<WorksheetModel>().FindAsync(cardId);
                if (card != null)
                {
                    card.HtmlContent = htmlContent;
                    await db.SaveChangesAsync();
                }
            });
        }

        public static string AppendTaskToHtmlWorksheetString(string htmlContent, string taskJson)
        {
            if (string.IsNullOrEmpty(htmlContent)) return htmlContent;

            string htmlSnippet = ConvertTaskJsonToHtml(taskJson);

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);

            // Locate the element with id="WorksheetContent"
            var worksheetNode = doc.GetElementbyId("WorksheetContent");
            if (worksheetNode != null)
            {
                // Create a fragment from the HTML snippet and append it as a child to WorksheetContent
                var snippetNode = HtmlNode.CreateNode(htmlSnippet);
                worksheetNode.AppendChild(snippetNode);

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
                    sb.AppendLine("<div class=\"task-card matching-task\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff;\">");
                    sb.AppendLine($"  <p class=\"task-instruction\" style=\"font-weight: 600; margin-bottom: 12px; color: #1e293b;\">{System.Net.WebUtility.HtmlEncode(instruction)}</p>");

                    // Two-column layout with separated items
                    sb.AppendLine("  <div class=\"matching-columns-container\" style=\"display: grid; grid-template-columns: 1fr 1fr; gap: 20px;\">");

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

                    // Left Column (A, B, C...)
                    sb.AppendLine("    <div class=\"match-column left-column\" style=\"display: flex; flex-direction: column; gap: 8px;\">");
                    for (int i = 0; i < leftItems.Count; i++)
                    {
                        char marker = (char)('A' + i);
                        // 36px * 1.2 = ~43px for 20% larger image, adjusted min-height to match
                        sb.AppendLine($"      <div class=\"match-item\" style=\"display: flex; align-items: center; gap: 8px; padding: 8px 12px; min-height: 62px; box-sizing: border-box; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");
                        sb.AppendLine($"        <span style=\"font-weight: bold; color: #0284c7; min-width: 20px;\">{marker}.</span>");
                        if (leftItems[i].HasImg)
                        {
                            sb.AppendLine($"        <img src=\"{leftItems[i].Base64}\" style=\"width: 60px; height: 60px; object-fit: cover; border-radius: 4px; flex-shrink: 0;\" />");
                        }
                        if (!string.IsNullOrEmpty(leftItems[i].Text))
                        {
                            sb.AppendLine($"        <span style=\"word-break: break-word;\">{System.Net.WebUtility.HtmlEncode(leftItems[i].Text)}</span>");
                        }
                        sb.AppendLine("      </div>");
                    }
                    sb.AppendLine("    </div>");

                    // Right Column (1, 2, 3...)
                    sb.AppendLine("    <div class=\"match-column right-column\" style=\"display: flex; flex-direction: column; gap: 8px;\">");
                    for (int i = 0; i < rightItems.Count; i++)
                    {
                        int markerNum = i + 1;
                        sb.AppendLine($"      <div class=\"match-item\" style=\"display: flex; align-items: center; gap: 8px; padding: 8px 12px; min-height: 62px; box-sizing: border-box; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px;\">");
                        sb.AppendLine($"        <span style=\"font-weight: bold; color: #0284c7; min-width: 20px;\">{markerNum}.</span>");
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

                // Fallback for general tasks
                return $"<div class=\"task-card\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1; border-radius: 8px;\"><p><b>{System.Net.WebUtility.HtmlEncode(instruction)}</b></p></div>";
            }
            catch
            {
                return $"<div class=\"task-card\" style=\"margin: 20px 0; padding: 16px; border: 1px solid #cbd5e1;\"><pre>{System.Net.WebUtility.HtmlEncode(taskJson)}</pre></div>";
            }
        }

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

        #endregion
    }
}
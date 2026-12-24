using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class TeachingCardsViewModel : ViewModelBase
    {
        #region Fields & Services

        private readonly IWindowService _windowService;
        private TeachingCardModel? _cardToRename;
		private readonly GeminiService _geminiService;

		#endregion

		#region Constructor

		public TeachingCardsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
			_geminiService = new GeminiService();

			TeacherName = App.AccountService.FullName;
            SchoolName = App.AccountService.Schools[0];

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

        #region Observable Propreties - AI Overlays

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
        private string _teacherName = App.AccountService.FullName;

        [ObservableProperty]
        private string _schoolName = App.AccountService.Schools[0];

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
        private ObservableCollection<TeachingCardModel> _availableCards = new();

        [ObservableProperty]
        private TeachingCardModel? _activeCard;

        // Alias getter for XAML bindings using SessionWorksheets
        public ObservableCollection<TeachingCardModel> SessionWorksheets => AvailableCards;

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

        private CancellationTokenSource? _autoSaveCts;

        partial void OnSelectedCurriculumNodeChanged(CurriculumNodeViewModel? value)
        {
            if (value != null && value.SessionId > 0)
            {
                SelectedSessionId = value.SessionId;
                _ = OnSessionSelectedAsync(SelectedSessionId);
                IsDrawerOpen = false;
            }
        }

        partial void OnActiveCardChanged(TeachingCardModel? value)
        {
            if (value != null)
            {
                ActiveCard = value;
            }
        }

        public bool IsWebViewOpen => !(IsDrawerOpen || IsLibraryOverlayOpen || IsAlertModalOpen || IsAiGenerating) && !IsEditorLoading;

        #endregion

        #region Navigation Commands

        [RelayCommand]
        private void GoBack()
        {
            DebounceAutoSaveActiveCard(ActiveCard!.HtmlContent);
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
                        .ToListAsync()
                );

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
                // Error intentionally ignored because StatusMessage has been removed.
            }
        }

        private async Task OnSessionSelectedAsync(int sessionId)
        {
            try
            {
				// 1. Retrieve the Session first
				var sessionEntity = await RunDbAsync(async db =>
					await db.Set<SessionModel>()
						.AsNoTracking()
						.FirstOrDefaultAsync(s => s.Id == sessionId)
				);

				if (sessionEntity != null)
				{
					// Save Session title
					ActiveSessionTitle = sessionEntity.SessionTypeName;

					// 2. Retrieve the Section using SectionModelId
					var sectionEntity = await RunDbAsync(async db =>
						await db.Set<SectionModel>()
							.AsNoTracking()
							.FirstOrDefaultAsync(sec => sec.Id == sessionEntity.SectionModelId)
					);

					if (sectionEntity != null)
					{
						// Save Section title
						ActiveSectionTitle = sectionEntity.SectionTitle;

						// 3. Retrieve the Sequence using SequenceModelId
						var sequenceEntity = await RunDbAsync(async db =>
							await db.Set<SequenceModel>()
								.AsNoTracking()
								.FirstOrDefaultAsync(seq => seq.Id == sectionEntity.SequenceModelId)
						);

						if (sequenceEntity != null)
						{
							// Save Sequence title
							ActiveSequenceTitle = sequenceEntity.SequenceTitle;
						}
					}
				}

				await FetchCardsForCurrentSessionAsync();

                var defaultCard = AvailableCards.FirstOrDefault(c => c.IsActiveCard)
                                  ?? AvailableCards.FirstOrDefault();

                if (defaultCard != null)
                {
                    SelectCard(defaultCard);
                }
                else
                {
                    await CreateNewCardAsync();
                    ActiveCard = AvailableCards[0];
                }
            }
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
            }
        }

        #endregion

        #region Library & Card Operations Commands

        [RelayCommand]
        private void OpenLibrary()
        {
            if (SelectedSessionId <= 0)
            {
                return;
            }

            _ = FetchCardsForCurrentSessionAsync();
            IsLibraryOverlayOpen = true;
        }

        [RelayCommand]
        private async Task CloseLibraryAsync()
        {
            if (ActiveCard == null)
                return;

            foreach (var card in AvailableCards)
            {
                if (card.CardTitle == ActiveCard.CardTitle)
                {
                    IsLibraryOverlayOpen = false;
                    return;
                }
            }

            if (AvailableCards.Count > 0)
            {
                ActiveCard = AvailableCards[0];
                IsLibraryOverlayOpen = false;
            }
            else
            {
                await CreateNewCardAsync();
                ActiveCard = AvailableCards[0];
                IsLibraryOverlayOpen = false;
            }
        }

        [RelayCommand]
        private async Task CreateNewCardAsync()
        {
            if (SelectedSessionId <= 0)
                return;

            string baseTitle = "Card Version";
            int count = AvailableCards.Count + 1;
            string newTitle = $"{baseTitle} {count}";

            while (AvailableCards.Any(c =>
                c.CardTitle.Equals(newTitle, StringComparison.OrdinalIgnoreCase)))
            {
                count++;
                newTitle = $"{baseTitle} {count}";
            }

            // ============================================================
            // LOAD DEFAULT TEMPLATE
            // ============================================================

            string templatePath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "HTMLTemplates",
                "TeachingCardTemplate.html");

            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException(
                    "The Teaching Card template could not be found.",
                    templatePath);
            }

            string templateHtml = await File.ReadAllTextAsync(templatePath);

            // ============================================================
            // FILL APP-CONTROLLED FIELDS
            // ============================================================

            var sessionDetails = SessionCompetencyProvider.GetDetails(ActiveSessionTitle);

            string domain = sessionDetails?.Domain ?? string.Empty;
            string competence = sessionDetails?.Competence ?? string.Empty;

            // 2. Perform replacements with HTML encoding for all user & provider strings
            templateHtml = templateHtml
                .Replace("{{TeacherName}}", System.Net.WebUtility.HtmlEncode(TeacherName ?? string.Empty))
                .Replace("{{SchoolName}}", System.Net.WebUtility.HtmlEncode(SchoolName ?? string.Empty))
                .Replace("{{SelectedGrade}}", System.Net.WebUtility.HtmlEncode(GradeNameParser(SelectedGrade) ?? string.Empty))
                .Replace("{{ActiveSequenceTitle}}", System.Net.WebUtility.HtmlEncode(ActiveSequenceTitle ?? string.Empty))
                .Replace("{{ActiveSectionTitle}}", System.Net.WebUtility.HtmlEncode(ActiveSectionTitle ?? string.Empty))
                .Replace("{{ActiveSessionTitle}}", System.Net.WebUtility.HtmlEncode(ActiveSessionTitle ?? string.Empty))
                .Replace("{{Domains}}", System.Net.WebUtility.HtmlEncode(domain))
                .Replace("{{TargetComptence}}", System.Net.WebUtility.HtmlEncode(competence));

            // ============================================================
            // CREATE CARD
            // ============================================================

            var newCard = new TeachingCardModel
            {
                SessionModelId = SelectedSessionId,
                CardTitle = newTitle,
                IsActiveCard = AvailableCards.Count == 0,
                HtmlContent = templateHtml
            };

            await RunDbAsync(async db =>
            {
                db.Set<TeachingCardModel>().Add(newCard);
                await db.SaveChangesAsync();
            });

            await FetchCardsForCurrentSessionAsync();

        }

        [RelayCommand]
        private void SelectCard(TeachingCardModel? card)
        {
            if (card == null) return;

            ActiveCard = card;

            IsLibraryOverlayOpen = false;
        }

        [RelayCommand]
        private async Task ToggleSetActiveCardAsync(TeachingCardModel? card)
        {
            if (card == null || SelectedSessionId <= 0) return;

            try
            {
                await RunDbAsync(async db =>
                {
                    var allSessionCards = await db.Set<TeachingCardModel>()
                        .Where(c => c.SessionModelId == SelectedSessionId)
                        .ToListAsync();

                    foreach (var c in allSessionCards)
                    {
                        c.IsActiveCard = (c.Id == card.Id);
                    }

                    await db.SaveChangesAsync();
                });

                await FetchCardsForCurrentSessionAsync();
            }
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
            }
        }

        [RelayCommand]
        private async Task DuplicateCardAsync(TeachingCardModel? card)
        {
            if (card == null) return;

            string dupTitle = $"{card.CardTitle} (Copy)";
            int counter = 1;

            while (AvailableCards.Any(c => c.CardTitle.Equals(dupTitle, StringComparison.OrdinalIgnoreCase)))
            {
                counter++;
                dupTitle = $"{card.CardTitle} (Copy {counter})";
            }

            var duplicate = new TeachingCardModel
            {
                SessionModelId = card.SessionModelId,
                CardTitle = dupTitle,
                IsActiveCard = false,
                HtmlContent = card.HtmlContent
            };

            await RunDbAsync(async db =>
            {
                db.Set<TeachingCardModel>().Add(duplicate);
                await db.SaveChangesAsync();
            });

            await FetchCardsForCurrentSessionAsync();
        }

        [RelayCommand]
        private async Task RemoveCardAsync(TeachingCardModel? card)
        {
            if (card == null) return;

            await RunDbAsync(async db =>
            {
                if (card.IsActiveCard)
                {
                    var activeReplacement = await db.Set<TeachingCardModel>()
                        .Where(c => c.SessionModelId == SelectedSessionId && c.Id != card.Id)
                        .FirstOrDefaultAsync();

                    if (activeReplacement != null)
                    {
                        activeReplacement.IsActiveCard = true;
                    }
                }

                var entityToRemove = await db.Set<TeachingCardModel>().FindAsync(card.Id);
                if (entityToRemove != null)
                {
                    db.Set<TeachingCardModel>().Remove(entityToRemove);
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
                    await db.Set<TeachingCardModel>()
                        .AsNoTracking()
                        .Where(c => c.SessionModelId == SelectedSessionId)
                        .ToListAsync()
                );

                foreach (var card in cards)
                {
                    AvailableCards.Add(card);
                }
            }
            catch (Exception)
            {
                // Error intentionally ignored because StatusMessage has been removed.
            }
        }

        #endregion

        #region Rename Modal Commands

        [RelayCommand]
        private void OpenRenameDialog(TeachingCardModel? card)
        {
            if (card == null) return;

            _cardToRename = card;
            RenameInputText = card.CardTitle;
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

            // Check for duplicates within the current lesson/session (case-insensitive)
            bool exists = AvailableCards.Any(c =>
                c.Id != _cardToRename.Id &&
                c.CardTitle.Equals(cleanName, StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                RenameErrorMessage = "A card with this title already exists in this lesson!";
                return;
            }

            try
            {
                int cardId = _cardToRename.Id;

                // 1. Persist to Database
                await RunDbAsync(async db =>
                {
                    var dbCard = await db.Set<TeachingCardModel>().FindAsync(cardId);
                    if (dbCard != null)
                    {
                        dbCard.CardTitle = cleanName;
                        await db.SaveChangesAsync();
                    }
                });

                // 2. Update memory reference directly
                // Because TeachingCardModel uses [ObservableProperty], setting this updates the UI,
                // side lists, and ActiveCard simultaneously without needing a full DB fetch!
                _cardToRename.CardTitle = cleanName;

                // 3. Reset Modal State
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
			if (ActiveCard == null)
			{
				ShowAlert("No active lesson card is selected.", "Missing Card");
				return;
			}

			// 1. Guard check for empty Session Objective
			if (IsCellEmptyById(ActiveCard.HtmlContent, "SessionObj"))
			{
				ShowAlert(MissingObjectiveMessage, DefaultAlertTitle);
				return;
			}

			IsAiGenerating = true;

			try
			{
				// 2. Extract objective text from the SessionObj HTML cell
				string sessionObj = GetCellInnerTextById(ActiveCard.HtmlContent, "SessionObj");

				// 3. Context-driven prompt tailored for teaching procedure steps
				string userPrompt = $$"""
Target Grade: {{SelectedGrade}} (Algerian Primary Syllabus)
Sequence: {{ActiveSequenceTitle}}
Section: {{ActiveSectionTitle}}
Session Title: {{ActiveSessionTitle}}
Lesson Objective: {{sessionObj.Trim()}}

Task: Create a concise, engaging classroom procedure breakdown tailored specifically to the lesson objective above. Keep descriptions direct and roughly 5% shorter and more compact than standard outputs.

STRICT STRUCTURAL REQUIREMENTS:
- For "warmer": Provide a quick activity using bold sub-headers (e.g., **Warm-Up Activity**, **Additional Activity**) and bullet points (*).
- For "installing_resources": Provide a detailed, progressive teaching sequence explicitly structured as **Step 1: ...**, **Step 2: ...**, **Step 3: ...**, **Step 4: ...**, **Step 5: ...**, **Step 6: ...** with bullet points (*) detailing teacher instructions, examples, and pupil tasks under each step.
- For "assessment": Provide evaluation tasks using bold sub-headers and bullet points (*).
- Put EACH Step header and EACH bullet point on its own distinct line using line breaks (\n).
- Do NOT include conversational intros/outros (e.g., "Sure, here is..."). Start immediately with the structured activities.

Return ONLY a JSON object matching this exact schema:
{
  "warmer": "**Warm-Up Activity**\n* Step 1 description...\n* Step 2 description...\n\n**Additional Activity**\n* Step 1...",
  "installing_resources": "**Step 1: Introduce the concept**\n* Point 1...\n* Point 2...\n\n**Step 3: Practice**\n* Point 1...",
  "assessment": "**Evaluation Task**\n* Step 1...\n* Step 2..."
}
""";

				string systemInstruction = """
You are Teacher Mate AI, an expert primary school English teaching assistant.

Generate structured, step-by-step teaching card content strictly formatted as JSON.
Never include conversational text outside the JSON object.
""";

				// 4. Call Gemini Service
				string jsonResponse;
				try
				{
					jsonResponse = await _geminiService.GenerateContentAsync(
						prompt: userPrompt,
						systemInstructionText: systemInstruction,
						cancellationToken: cancellationToken
					);
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					return;
				}
				catch (HttpRequestException ex)
				{
					ShowAlert($"Network error while contacting AI service: {ex.Message}", "Connection Error");
					return;
				}
				catch (TaskCanceledException)
				{
					ShowAlert("The AI request timed out. Please try again.", "Request Timeout");
					return;
				}
				catch (Exception ex)
				{
					ShowAlert($"AI generation failed: {ex.Message}", "AI Error");
					return;
				}

				cancellationToken.ThrowIfCancellationRequested();

				if (string.IsNullOrWhiteSpace(jsonResponse))
				{
					ShowAlert("The AI returned an empty response. Please try again.", "Empty Response");
					return;
				}

				// 5. Variables to store generated steps
				string warmerText;
				string installingResourcesText;
				string assessmentText;

				// 6. Clean JSON syntax wrapper and parse response
				try
				{
					string cleanJson = ExtractJsonFromText(jsonResponse);

					using var doc = System.Text.Json.JsonDocument.Parse(cleanJson);
					var root = doc.RootElement;

					warmerText = root.TryGetProperty("warmer", out var warmerProp)
						? CleanTextFormatting(warmerProp.GetString())
						: string.Empty;

					installingResourcesText = root.TryGetProperty("installing_resources", out var resProp)
						? CleanTextFormatting(resProp.GetString())
						: string.Empty;

					assessmentText = root.TryGetProperty("assessment", out var assessProp)
						? CleanTextFormatting(assessProp.GetString())
						: string.Empty;

					if (string.IsNullOrWhiteSpace(warmerText) &&
						string.IsNullOrWhiteSpace(installingResourcesText) &&
						string.IsNullOrWhiteSpace(assessmentText))
					{
						ShowAlert("The AI response did not contain any expected procedure sections.", "Invalid Format");
						return;
					}
				}
				catch (System.Text.Json.JsonException ex)
				{
					ShowAlert($"Could not parse the AI response as JSON: {ex.Message}", "Parse Error");
					return;
				}
				catch (Exception ex)
				{
					ShowAlert($"Unexpected error while reading AI output: {ex.Message}", "Parse Error");
					return;
				}

				// 7. Update active card HTML content
				string updatedHtml;
				int cardId;

				try
				{
					updatedHtml = ActiveCard.HtmlContent;
					updatedHtml = UpdateCellContentById(updatedHtml, "WarmerCell", warmerText);
					updatedHtml = UpdateCellContentById(updatedHtml, "InstallingResourcesCell", installingResourcesText);
					updatedHtml = UpdateCellContentById(updatedHtml, "AssessmentCell", assessmentText);

					ActiveCard.HtmlContent = updatedHtml;
					cardId = ActiveCard.Id;
				}
				catch (Exception ex)
				{
					ShowAlert($"Failed to update the lesson card HTML: {ex.Message}", "Update Error");
					return;
				}

				// 8. Sync to database
				try
				{
					await SaveActiveCardContentAsync(cardId, ActiveCard.HtmlContent);
				}
				catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
				{
					return;
				}
				catch (Exception ex)
				{
					ShowAlert($"Content was generated, but saving to the database failed: {ex.Message}", "Save Error");
				}
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				// User cancelled; do not show an error warning.
			}
			catch (Exception ex)
			{
				ShowAlert($"An unexpected error occurred: {ex.Message}", "Unexpected Error");
			}
			finally
			{
				IsAiGenerating = false;
			}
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

		[RelayCommand]
        private void AcknowledgeAlert() { IsAlertModalOpen = false; }

		#endregion

		#region Private Helper Methods

		private const string DefaultAlertTitle = "Notice";
		private const string MissingObjectiveMessage =
			"Don't forget to enter a Session Objective first so the AI knows what to generate!";

		private void ShowAlert(string message, string title = DefaultAlertTitle)
		{
			AlertTitleText = title;
			AlertMessageText = message;
			IsAlertModalOpen = true;
		}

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

            // Convert newlines into line breaks for UI/table cell rendering while maintaining line structure
            cleaned = cleaned.Replace("\r\n", "<br/>")
                             .Replace("\n", "<br/>")
                             .Replace("\r", "<br/>");

            // Prevent more than two consecutive break tags
            return System.Text.RegularExpressions.Regex.Replace(cleaned, @"(<br\s*/?>\s*){3,}", "<br/><br/>");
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
            string GradeName = NormalizeGradeToDbLevel(rawGrade);
            if (NormalizeGradeToDbLevel(rawGrade).Contains("3"))
            {
                GradeName = "3PS";
            }
            else if (NormalizeGradeToDbLevel(rawGrade).Contains("4"))
            {
                GradeName = "4PS";
            }
            else if (NormalizeGradeToDbLevel(rawGrade).Contains("5"))
            {
                GradeName = "5PS";
            }

            return GradeName;
        }

        public static bool IsCellEmptyById(string htmlContent, string elementId)
        {
            if (string.IsNullOrWhiteSpace(htmlContent)) return true;

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);

            // Find element with matching id attribute
            var cellNode = doc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");

            if (cellNode == null)
                return true; // Cell missing from HTML

            // Decode HTML entities (e.g. &nbsp;) and check for whitespace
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
            if (node == null)
                return string.Empty;

            // Decode HTML entities (e.g., &nbsp;, &amp;) and trim white space
            string innerText = HtmlEntity.DeEntitize(node.InnerText ?? string.Empty);
            return innerText.Trim();
        }

        private string UpdateCellContentById(string htmlContent, string elementId, string newContent)
        {
            if (string.IsNullOrWhiteSpace(htmlContent) || string.IsNullOrWhiteSpace(elementId))
                return htmlContent ?? string.Empty;

            var htmlDoc = new HtmlDocument();
            htmlDoc.LoadHtml(htmlContent);

            // Attempt ID lookup, fallback to XPath lookup
            var node = htmlDoc.GetElementbyId(elementId)
                       ?? htmlDoc.DocumentNode.SelectSingleNode($"//*[@id='{elementId}']");

            if (node != null)
            {
                node.InnerHtml = newContent ?? string.Empty;
                return htmlDoc.DocumentNode.OuterHtml;
            }

            return htmlContent;
        }

		public Func<TeachingCardModel, Task<string?>>? RequestSilentPdfExportAsync { get; set; }

		public void DebounceAutoSaveActiveCard(string newHtml)
		{
			if (ActiveCard == null) return;

			// 1. Update in-memory property
			ActiveCard.HtmlContent = newHtml;

			// 2. Cancel previous timer if user is still typing
			_autoSaveCts?.Cancel();
			_autoSaveCts = new CancellationTokenSource();
			var token = _autoSaveCts.Token;

			// 3. Wait 1 second after last keystroke before persisting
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

			TeachingCardModel? currentCard = null;

			await RunDbAsync(async db =>
			{
				currentCard = await db.Set<TeachingCardModel>().FindAsync(cardId);
				if (currentCard != null)
				{
					currentCard.HtmlContent = htmlContent;
					await db.SaveChangesAsync();
				}
			});

			// Once text is saved, trigger the silent PDF generation callback on the UI thread
			if (currentCard != null && RequestSilentPdfExportAsync != null)
			{
				await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () =>
				{
					string? savedPdfPath = await RequestSilentPdfExportAsync(currentCard);

					if (!string.IsNullOrEmpty(savedPdfPath))
					{
						// Save the generated PDF path directly into the TeachingCardModel Path column
						await RunDbAsync(async db =>
						{
							var cardToUpdate = await db.Set<TeachingCardModel>().FindAsync(cardId);
							if (cardToUpdate != null)
							{
								cardToUpdate.Path = savedPdfPath;
								currentCard.Path = savedPdfPath; // Keep in-memory model in sync
								await db.SaveChangesAsync();
							}
						});

						System.Diagnostics.Debug.WriteLine($"[AutoSave] Silent PDF cached and path stored at: {savedPdfPath}");
					}
				});
			}
		}

		#endregion
	}
}
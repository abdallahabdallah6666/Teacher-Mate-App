using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class AssistantAIViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlay;
		private CancellationTokenSource? _cts;

		[ObservableProperty]
		private string _userPrompt = string.Empty;

		[ObservableProperty]
		private bool _isThinking;

		public ObservableCollection<ChatMessageModel> ChatMessages { get; } = new();

		public AssistantAIViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlay = null)
		{
			_windowService = windowService;
			_errorOverlay = errorOverlay ?? ErrorOverlayService.Instance;

			// Warm up the LLM model in the background immediately when the view opens
			_ = Task.Run(async () =>
			{
				try
				{
					await LocalSmolLmAIService.Instance.InitializeModelAsync();
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"[AI Warmup Error] {ex.Message}");
					_errorOverlay.ShowNotice(
						"Local AI model warm-up failed. It will retry when you send a message.",
						ex.ToString(),
						"AI Warm-up Notice");
				}
			});
		}

		[RelayCommand]
		private async Task SendMessageAsync()
		{
			if (string.IsNullOrWhiteSpace(UserPrompt) || IsThinking)
				return;

			string rawUserQuery = UserPrompt;
			UserPrompt = string.Empty;

			// 1. Add User Message to UI
			ChatMessages.Add(new ChatMessageModel
			{
				SenderName = "YOU",
				SenderColor = Brush.Parse("#38BDF8"),
				Text = rawUserQuery,
				Alignment = HorizontalAlignment.Right,
				BubbleBackground = Brush.Parse("#1E293B"),
				BubbleBorder = Brush.Parse("#334155"),
				IsUser = true
			});

			// 2. Set thinking state and set up cancellation
			IsThinking = true;
			_cts = new CancellationTokenSource();
			var token = _cts.Token;

			// 3. Prepare AI Response Message Container
			var aiMessage = new ChatMessageModel
			{
				SenderName = "AI ASSISTANT",
				SenderColor = Brush.Parse("#818CF8"),
				Text = string.Empty,
				Alignment = HorizontalAlignment.Left,
				BubbleBackground = Brush.Parse("#111827"),
				BubbleBorder = Brush.Parse("#1F2937"),
				IsUser = false,
				IsThinking = true
			};
			ChatMessages.Add(aiMessage);

			try
			{
				// 4. Query Database for Relevant Guide Context with blocking retry
				string retrievedContext = string.Empty;

				bool guidesLoaded = await _errorOverlay.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await Task.Run(() =>
						{
							token.ThrowIfCancellationRequested();

							using var dbContext = new AppDbContext();

							// Split user query into keywords
							var keywords = rawUserQuery
								.Split(new[] { ' ', ',', '.', '?', '!' }, StringSplitOptions.RemoveEmptyEntries)
								.Where(w => w.Length > 2)
								.ToList();

							List<GuideDocument> guides;

							if (keywords.Count > 0)
							{
								guides = dbContext.GuideDocuments
									.AsEnumerable()
									.Where(g => keywords.Any(kw =>
										g.Title.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
										g.Content.Contains(kw, StringComparison.OrdinalIgnoreCase)))
									.Take(3)
									.ToList();
							}
							else
							{
								guides = dbContext.GuideDocuments.Take(3).ToList();
							}

							if (guides.Count > 0)
							{
								var sbContext = new StringBuilder();
								sbContext.AppendLine("=== RETRIEVED MANUAL GUIDES ===");
								foreach (var guide in guides)
								{
									sbContext.AppendLine($"[Module: {guide.Title}]");
									sbContext.AppendLine(guide.Content);
									sbContext.AppendLine();
								}
								sbContext.AppendLine("=== END GUIDES ===");
								retrievedContext = sbContext.ToString();
							}
						}, token);
					},
					userMessage: "Could not search the manual guides in the database.",
					cancellationToken: token);

				if (!guidesLoaded)
				{
					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						aiMessage.Text = "Search cancelled because the manual database could not be reached.";
					});
					return;
				}

				// 5. Construct a structured, hallucination-proof RAG prompt
				string structuredPrompt;
				if (string.IsNullOrWhiteSpace(retrievedContext))
				{
					structuredPrompt = $"User Question: {rawUserQuery}\n\nCRITICAL RULE: The manual database has no record of this. You MUST reply with exactly: 'I cannot find that in the Teacher Mate documentation.' Do not make up an answer.";
				}
				else
				{
					structuredPrompt = $@"<context>
{retrievedContext}
</context>

<rules>
1. You are strictly restricted to the <context> provided above.
2. If the answer cannot be found explicitly inside the <context>, you MUST output: 'I cannot find that information in the Teacher Mate manual.'
3. NEVER use outside knowledge. NEVER guess.
</rules>

User Question: {rawUserQuery}
Answer:";
				}

				var sb = new StringBuilder();

				// 6. Stream response tokens safely into the UI (stateless query)
				await foreach (var streamToken in LocalSmolLmAIService.Instance
					.GenerateContentStreamAsync(structuredPrompt, null, token))
				{
					sb.Append(streamToken);
					string updatedText = sb.ToString();

					Dispatcher.UIThread.Post(() =>
					{
						aiMessage.Text = updatedText;
					});
				}
			}
			catch (OperationCanceledException)
			{
				Dispatcher.UIThread.Post(() =>
				{
					aiMessage.Text += " [Generation cancelled.]";
				});
			}
			catch (Exception ex)
			{
				Dispatcher.UIThread.Post(() =>
				{
					aiMessage.Text = $"Error: {ex.Message}";
				});

				_errorOverlay.ShowNotice(
					"The AI assistant could not finish generating a response.",
					ex.ToString(),
					"AI Generation Error");
			}
			finally
			{
				Dispatcher.UIThread.Post(() =>
				{
					aiMessage.IsThinking = false;
				});

				IsThinking = false;
				_cts?.Dispose();
				_cts = null;
			}
		}

		[RelayCommand]
		private void ClearHistory()
		{
			if (IsThinking)
				_cts?.Cancel();

			ChatMessages.Clear();
			LocalSmolLmAIService.Instance.ResetSession();
		}

		[RelayCommand]
		private void GoBack()
		{
			if (IsThinking)
				_cts?.Cancel();

			LocalSmolLmAIService.Instance.ResetSession();

			_windowService.OpenWindow<ExtraHubViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}

	public partial class ChatMessageModel : ObservableObject
	{
		public string SenderName { get; set; } = string.Empty;
		public IBrush SenderColor { get; set; } = Brushes.White;
		public HorizontalAlignment Alignment { get; set; } = HorizontalAlignment.Left;
		public IBrush BubbleBackground { get; set; } = Brushes.Transparent;
		public IBrush BubbleBorder { get; set; } = Brushes.Transparent;
		public bool IsUser { get; set; }

		[ObservableProperty]
		private bool _isThinking;

		[ObservableProperty]
		private string _text = string.Empty;
	}
}
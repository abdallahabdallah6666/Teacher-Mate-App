using System;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class AssistantAIViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private CancellationTokenSource? _cts;

        [ObservableProperty]
        private string _userPrompt = string.Empty;

        [ObservableProperty]
        private bool _isThinking;

        public ObservableCollection<ChatMessageModel> ChatMessages { get; } = new();

        public AssistantAIViewModel(IWindowService windowService)
        {
            _windowService = windowService;
        }

        [RelayCommand]
        private async Task SendMessageAsync()
        {
            if (string.IsNullOrWhiteSpace(UserPrompt) || IsThinking)
                return;

            string promptToSend = UserPrompt;
            UserPrompt = string.Empty;

            // 1. Add User Message
            ChatMessages.Add(new ChatMessageModel
            {
                SenderName = "YOU",
                SenderColor = Brush.Parse("#38BDF8"),
                Text = promptToSend,
                Alignment = HorizontalAlignment.Right,
                BubbleBackground = Brush.Parse("#1E293B"),
                BubbleBorder = Brush.Parse("#334155"),
                IsUser = true
            });

            // 2. Set thinking state and set up cancellation
            IsThinking = true;
            _cts = new CancellationTokenSource();

            // 3. Prepare AI Response Message Container with inline thinking state active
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
                var sb = new StringBuilder();

                // 4. Stream response tokens safely into the UI
                await foreach (var token in LocalSmolLmAIService.Instance
                    .GenerateContentStreamAsync(promptToSend, SystemRole.AppSupport, _cts.Token))
                {
                    sb.Append(token);
                    string updatedText = sb.ToString();

                    // Ensure smooth Avalonia UI updates on the main UI thread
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
            }
            finally
            {
                // Turn off inline message bubble thinking state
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

            // Reset local context so next entry starts fresh
            LocalSmolLmAIService.Instance.ResetSession();

            _windowService.OpenWindow<ExtraHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }

    /// <summary>
    /// Data model representing individual chat message bubbles.
    /// </summary>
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
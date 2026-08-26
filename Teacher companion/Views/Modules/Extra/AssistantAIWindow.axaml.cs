using Avalonia.Controls;
using Avalonia.Threading;
using System.Collections.Specialized;
using System.ComponentModel;
using Teacher_companion.ViewModels;

namespace Teacher_companion.Views.Modules.Extra
{
    public partial class AssistantAIWindow : Window
    {
        private AssistantAIViewModel? _viewModel;

        public AssistantAIWindow()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object? sender, System.EventArgs e)
        {
            // Unsubscribe from old ViewModel
            if (_viewModel != null)
            {
                _viewModel.ChatMessages.CollectionChanged -= ChatMessagesOnCollectionChanged;
                DetachItemListeners();
            }

            _viewModel = DataContext as AssistantAIViewModel;

            // Subscribe to new ViewModel
            if (_viewModel != null)
            {
                _viewModel.ChatMessages.CollectionChanged += ChatMessagesOnCollectionChanged;
                AttachItemListeners();
            }
        }

        private void ChatMessagesOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            AttachItemListeners();
            ScrollToBottom();
        }

        private void AttachItemListeners()
        {
            if (_viewModel == null) return;

            foreach (var item in _viewModel.ChatMessages)
            {
                if (item is INotifyPropertyChanged notifyItem)
                {
                    notifyItem.PropertyChanged -= OnMessagePropertyChanged;
                    notifyItem.PropertyChanged += OnMessagePropertyChanged;
                }
            }
        }

        private void DetachItemListeners()
        {
            if (_viewModel == null) return;

            foreach (var item in _viewModel.ChatMessages)
            {
                if (item is INotifyPropertyChanged notifyItem)
                {
                    notifyItem.PropertyChanged -= OnMessagePropertyChanged;
                }
            }
        }

        private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Scroll down as real-time LLM tokens append to message text
            if (e.PropertyName == "Text")
            {
                ScrollToBottom();
            }
        }

        private void ScrollToBottom()
        {
            Dispatcher.UIThread.Post(() =>
            {
                ChatScrollViewer?.ScrollToEnd();
            }, DispatcherPriority.Background);
        }
    }
}
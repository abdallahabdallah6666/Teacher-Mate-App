using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
    public partial class TeachingCardsWindow : Window
    {
        private string _editorContent = string.Empty;
        private bool _isEditorLoaded = false;
        private bool _isWindowLoaded = false;

        private TeachingCardsViewModel? ViewModel => DataContext as TeachingCardsViewModel;

        public TeachingCardsWindow()
        {
            InitializeComponent();

            // Defer loading the editor until the View is fully loaded in the visual tree
            Loaded += TeachingCardsWindow_Loaded;
        }

        private void TeachingCardsWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            Loaded -= TeachingCardsWindow_Loaded;
            _isWindowLoaded = true;
            LoadEditor();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (DataContext is TeachingCardsViewModel vm)
            {
                vm.PropertyChanged -= ViewModel_PropertyChanged;
                vm.PropertyChanged += ViewModel_PropertyChanged;

                // Sync initial active card content if window and editor are ready
                if (_isWindowLoaded)
                {
                    _ = RefreshEditorContent();
                }
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == IsVisibleProperty)
            {
                bool isVisible = change.GetNewValue<bool>();

                if (EditorWebView != null)
                {
                    EditorWebView.IsVisible = isVisible;
                    EditorWebView.IsHitTestVisible = isVisible;
                }

                if (isVisible && _isWindowLoaded)
                {
                    _ = RefreshEditorContent();
                }
            }
        }

        // ============================================================
        // WEBVIEW INITIALIZATION & SYNCING
        // ============================================================

        private void LoadEditor()
        {
            if (ViewModel != null)
            {
                ViewModel.IsEditorLoading = true;
            }

            string editorPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "editor.html");

            if (File.Exists(editorPath))
            {
                EditorWebView.Source = new Uri(editorPath);
            }
            else if (ViewModel != null)
            {
                ViewModel.IsEditorLoading = false;
            }
        }

        private async void EditorWebView_NavigationCompleted(
            object? sender,
            WebViewNavigationCompletedEventArgs e)
        {
            try
            {
                if (!e.IsSuccess)
                    return;

                _isEditorLoaded = true;
                await RefreshEditorContent();
            }
            finally
            {
                if (ViewModel != null)
                {
                    ViewModel.IsEditorLoading = false;
                }
            }
        }

        private void EditorWebView_WebMessageReceived(
            object? sender,
            WebMessageReceivedEventArgs e)
        {
            if (ViewModel?.ActiveCard == null)
                return;

            _editorContent = e.Body ?? string.Empty;
            ViewModel.ActiveCard.HtmlContent = _editorContent;
        }

        private async void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TeachingCardsViewModel.ActiveCard))
            {
                await RefreshEditorContent();
            }
        }

        private async Task RefreshEditorContent()
        {
            if (!IsVisible || !_isEditorLoaded || !_isWindowLoaded || EditorWebView == null || ViewModel?.ActiveCard == null)
                return;

            string htmlContent = ViewModel.ActiveCard.HtmlContent ?? string.Empty;
            await SetEditorContent(htmlContent);
        }

        private async Task SetEditorContent(string html)
        {
            if (!IsVisible || !_isEditorLoaded || !_isWindowLoaded || EditorWebView == null)
                return;

            string json = JsonSerializer.Serialize(html);

            await EditorWebView.InvokeScript($"setContent({json})");
        }
    }
}
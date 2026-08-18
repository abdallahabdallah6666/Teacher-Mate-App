using Avalonia.Controls;
using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
    public partial class TeachingCardsWindow : Window
    {
        private TeachingCardsViewModel? ViewModel => DataContext as TeachingCardsViewModel;
        private bool _isUpdatingFromWebView = false;
        private bool _isWebViewLoaded = false; // Flag to prevent early script execution

        public TeachingCardsWindow()
        {
            InitializeComponent();
            LoadMiniEditor();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (DataContext is TeachingCardsViewModel vm)
            {
                vm.PropertyChanged -= ViewModel_PropertyChanged;
                vm.PropertyChanged += ViewModel_PropertyChanged;
            }
        }

        private void LoadMiniEditor()
        {
            string editorPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "mini_editor.html");

            if (File.Exists(editorPath))
            {
                InstallActivitiesWebView.Source = new Uri(editorPath);
            }
        }

        private void MainScrollViewer_ScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            InstallActivitiesWebView.InvalidateArrange();
            InstallActivitiesWebView.InvalidateMeasure();
        }

        private async void InstallActivitiesWebView_NavigationCompleted(
            object? sender,
            WebViewNavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess)
                return;

            _isWebViewLoaded = true; // Mark WebView as ready

            if (ViewModel != null && !string.IsNullOrEmpty(ViewModel.InstallActivities))
            {
                await PushContentToWebViewAsync(ViewModel.InstallActivities);
            }
        }

        private async void InstallActivitiesWebView_WebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
        {
            if (ViewModel == null)
                return;

            string message = e.Body?.Trim('"', ' ', '\r', '\n') ?? string.Empty;

            if (message == "generateInstallActivitiesAi")
            {
                await ViewModel.GenerateInstallActivitiesAiAsync();
            }
            else
            {
                _isUpdatingFromWebView = true;
                try
                {
                    ViewModel.InstallActivities = e.Body ?? string.Empty;
                }
                finally
                {
                    _isUpdatingFromWebView = false;
                }
            }
        }

        private async void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TeachingCardsViewModel.InstallActivities))
            {
                if (_isUpdatingFromWebView)
                    return;

                if (ViewModel != null && InstallActivitiesWebView != null)
                {
                    await PushContentToWebViewAsync(ViewModel.InstallActivities ?? string.Empty);
                }
            }

            if (e.PropertyName == nameof(TeachingCardsViewModel.IsPdfCustomizerVisible))
            {
                if (ViewModel != null && ViewModel.IsPdfCustomizerVisible && ViewModel.ActiveCard != null)
                {
                    PdfCustomizerModal.InitializeData(
                        ViewModel.ActiveCard,
                        ViewModel.TeacherName,
                        ViewModel.SchoolName,
                        ViewModel.SelectedGrade,
                        ViewModel.ActiveSequenceTitle,
                        ViewModel.ActiveSectionTitle,
                        ViewModel.ActiveSessionTitle
                    );
                }
            }
        }

        private async System.Threading.Tasks.Task PushContentToWebViewAsync(string content)
        {
            // Guard against calling InvokeScript before the page is completely loaded
            if (!_isWebViewLoaded || InstallActivitiesWebView == null)
                return;

            string formattedContent = content
                .Replace("\r\n", "<br/>")
                .Replace("\n", "<br/>");

            string json = JsonSerializer.Serialize(formattedContent);
            await InstallActivitiesWebView.InvokeScript($"setHtmlContent({json})");
        }
    }
}
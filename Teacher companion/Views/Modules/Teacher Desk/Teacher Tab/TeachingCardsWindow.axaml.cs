using Avalonia.Controls;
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
        private TeachingCardsViewModel? ViewModel => DataContext as TeachingCardsViewModel;
        private bool _isMiniEditorLoaded = false;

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

            _isMiniEditorLoaded = true;

            if (ViewModel?.ActiveCard != null && !string.IsNullOrEmpty(ViewModel.ActiveCard.HtmlContent))
            {
                await PushContentToMiniEditorAsync(ViewModel.ActiveCard.HtmlContent);
            }
        }

        private async void InstallActivitiesWebView_WebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
        {
            if (ViewModel == null)
                return;

            string message = e.Body?.Trim('"', ' ', '\r', '\n') ?? string.Empty;

            if (message.Equals("generateInstallActivitiesAi", StringComparison.OrdinalIgnoreCase) ||
                message.Equals("generateAi", StringComparison.OrdinalIgnoreCase))
            {
                await ViewModel.GenerateInstallActivitiesAiAsync();

                if (ViewModel.ActiveCard != null)
                {
                    string html = ViewModel.ActiveCard.HtmlContent ?? string.Empty;
                    await PushContentToMiniEditorAsync(html);
                }
            }
            else if (ViewModel.ActiveCard != null)
            {
                string updatedHtml = e.Body ?? string.Empty;
                ViewModel.ActiveCard.HtmlContent = updatedHtml;
            }
        }

        private async void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TeachingCardsViewModel.ActiveCard))
            {
                if (ViewModel?.ActiveCard != null)
                {
                    string html = ViewModel.ActiveCard.HtmlContent ?? string.Empty;

                    if (InstallActivitiesWebView != null && _isMiniEditorLoaded)
                    {
                        await PushContentToMiniEditorAsync(html);
                    }
                }
            }

            if (e.PropertyName == nameof(TeachingCardsViewModel.IsPdfCustomizerVisible) ||
                e.PropertyName == "IsPdfCustomizerOpen")
            {
                bool isCustomizerOpen = ViewModel?.IsPdfCustomizerVisible ?? false;

                if (ViewModel != null && isCustomizerOpen && ViewModel.ActiveCard != null)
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

        private async Task PushContentToMiniEditorAsync(string content)
        {
            if (!_isMiniEditorLoaded || InstallActivitiesWebView == null)
                return;

            string json = JsonSerializer.Serialize(content);
            await InstallActivitiesWebView.InvokeScript(string.Format("setHtmlContent({0})", json));
        }
    }
}
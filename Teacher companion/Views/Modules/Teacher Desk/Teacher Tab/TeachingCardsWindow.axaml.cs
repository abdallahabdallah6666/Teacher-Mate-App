using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using TeacherCompanion.Models;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
    public partial class TeachingCardsWindow : Window
    {
        #region Private Fields

        private string _editorContent = string.Empty;
        private bool _isEditorLoaded = false;
        private bool _isWindowLoaded = false;
        private bool _isUpdatingFromWebView = false;
        private TeachingCardModel? _subscribedCard;

        #endregion

        #region Properties & Helpers

        private TeachingCardsViewModel? ViewModel => DataContext as TeachingCardsViewModel;

        #endregion

        #region Constructor & Lifecycle

        public TeachingCardsWindow()
        {
            InitializeComponent();

            // Defer loading the editor until the View is fully attached to the visual tree.
            Loaded += TeachingCardsWindow_Loaded;
            Unloaded += TeachingCardsWindow_Unloaded;
        }

        private void TeachingCardsWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            Loaded -= TeachingCardsWindow_Loaded;

            _isWindowLoaded = true;
            LoadEditor();
        }

        private void TeachingCardsWindow_Unloaded(object? sender, RoutedEventArgs e)
        {
            Unloaded -= TeachingCardsWindow_Unloaded;

            // Unsubscribe from active card events
            if (_subscribedCard != null)
            {
                _subscribedCard.PropertyChanged -= ActiveCard_PropertyChanged;
                _subscribedCard = null;
            }

            // Unsubscribe from ViewModel events
            if (DataContext is TeachingCardsViewModel vm)
            {
                vm.PropertyChanged -= ViewModel_PropertyChanged;
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            // Clean up old DataContext & ActiveCard listeners if present
            if (_subscribedCard != null)
            {
                _subscribedCard.PropertyChanged -= ActiveCard_PropertyChanged;
                _subscribedCard = null;
            }

            if (DataContext is TeachingCardsViewModel oldVm)
            {
                oldVm.PropertyChanged -= ViewModel_PropertyChanged;
            }

            // Attach to new DataContext
            if (DataContext is TeachingCardsViewModel newVm)
            {
                newVm.PropertyChanged += ViewModel_PropertyChanged;

                // Bind to active card if already set
                SubscribeToActiveCard(newVm.ActiveCard);

                if (_isWindowLoaded)
                {
                    _ = RefreshEditorContentAsync();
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
                    _ = RefreshEditorContentAsync();
                }
            }
        }

        #endregion

        #region ViewModel & Model Subscriptions

        private async void ViewModel_PropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            if (_isUpdatingFromWebView)
                return;

            if (e.PropertyName == nameof(TeachingCardsViewModel.ActiveCard))
            {
                SubscribeToActiveCard(ViewModel?.ActiveCard);
                await RefreshEditorContentAsync();
            }
        }

        private void SubscribeToActiveCard(TeachingCardModel? newCard)
        {
            if (_subscribedCard != null)
            {
                _subscribedCard.PropertyChanged -= ActiveCard_PropertyChanged;
            }

            _subscribedCard = newCard;

            if (_subscribedCard != null)
            {
                _subscribedCard.PropertyChanged += ActiveCard_PropertyChanged;
            }
        }

        private async void ActiveCard_PropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            // Ignore updates initiated by user typing inside WebView
            if (_isUpdatingFromWebView)
                return;

            // Trigger JS update when C# code modifies HtmlContent directly
            if (e.PropertyName == nameof(TeachingCardModel.HtmlContent))
            {
                await RefreshEditorContentAsync();
            }
        }

        #endregion

        #region WebView Initialization & Synchronization

        private void LoadEditor()
        {
            if (ViewModel != null)
            {
                ViewModel.IsEditorLoading = true;
            }

            string editorPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "Editors",
                "TeachingCardEditor.html");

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

                await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await RefreshEditorContentAsync();
                });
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

            try
            {
                // Flag prevents cyclic re-push back to JS when typing triggers INotifyPropertyChanged
                _isUpdatingFromWebView = true;
                ViewModel.DebounceAutoSaveActiveCard(_editorContent);
            }
            finally
            {
                _isUpdatingFromWebView = false;
            }
        }

        private async Task RefreshEditorContentAsync()
        {
            if (!IsVisible ||
                !_isEditorLoaded ||
                !_isWindowLoaded ||
                EditorWebView == null ||
                ViewModel?.ActiveCard == null)
            {
                return;
            }

            string htmlContent = ViewModel.ActiveCard.HtmlContent ?? string.Empty;
            await SetEditorContentAsync(htmlContent);
        }

        private async Task SetEditorContentAsync(string html)
        {
            if (!IsVisible ||
                !_isEditorLoaded ||
                !_isWindowLoaded ||
                EditorWebView == null)
            {
                return;
            }

            string json = JsonSerializer.Serialize(html);

            await EditorWebView.InvokeScript($"setContent({json});");
        }

		#endregion

		#region PDF Export

		private async Task ExportEditorToPdfAsync()
		{
			if (ViewModel?.ActiveCard == null ||
				string.IsNullOrWhiteSpace(ViewModel.ActiveCard.HtmlContent))
			{
				return;
			}

			if (!_isEditorLoaded || EditorWebView == null)
				return;

			try
			{
				await using Stream pdfStream = await EditorWebView.PrintToPdfStreamAsync();

				// 1. Resolve and ensure the dedicated LocalApplicationData directory
				string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
				string pdfDirectory = Path.Combine(localAppData, "TeacherMate", "PDFs");

				if (!Directory.Exists(pdfDirectory))
				{
					Directory.CreateDirectory(pdfDirectory);
				}

				// 2. Sanitize title and form path
				string title = ViewModel.ActiveCard.CardTitle ?? "Teaching Card";

				foreach (char invalidChar in Path.GetInvalidFileNameChars())
				{
					title = title.Replace(invalidChar, '_');
				}

				string pdfPath = Path.Combine(pdfDirectory, $"{title}.pdf");

				// 3. Save PDF stream to file
				await using FileStream fileStream = File.Create(pdfPath);
				await pdfStream.CopyToAsync(fileStream);

				// 4. Open exported PDF with default viewer
				Process.Start(new ProcessStartInfo
				{
					FileName = pdfPath,
					UseShellExecute = true
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"PDF export failed: {ex}");
			}
		}

		private async void ExportPdfButton_Click(object? sender, RoutedEventArgs e)
        {
            await ExportEditorToPdfAsync();
        }

        #endregion
    }
}
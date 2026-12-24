using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Threading;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;
using TeacherCompanion.Models;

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

			EditorWebView.EnvironmentRequested += EditorWebView_EnvironmentRequested;

			// Defer loading the editor until the View is fully attached to the visual tree.
			Loaded += TeachingCardsWindow_Loaded;
			Unloaded += TeachingCardsWindow_Unloaded;
		}

		private void EditorWebView_EnvironmentRequested(
			object? sender,
			WebViewEnvironmentRequestedEventArgs e)
		{
			if (e is WindowsWebView2EnvironmentRequestedEventArgs webView2Args)
			{
				string userDataFolder = Path.Combine(App.PathService.AppDataDir, "WebView2Data");
				Directory.CreateDirectory(userDataFolder);

				webView2Args.UserDataFolder = userDataFolder;
				webView2Args.ProfileName = "TeacherMateProfile";
			}
		}

		private void TeachingCardsWindow_Loaded(object? sender, RoutedEventArgs e)
		{
			Loaded -= TeachingCardsWindow_Loaded;

			_isWindowLoaded = true;
			LoadEditor();
			RegisterSilentPdfExportCallback();
		}

		private void TeachingCardsWindow_Unloaded(object? sender, RoutedEventArgs e)
		{
			Unloaded -= TeachingCardsWindow_Unloaded;

			if (EditorWebView != null)
			{
				EditorWebView.EnvironmentRequested -= EditorWebView_EnvironmentRequested;
			}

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
				vm.RequestSilentPdfExportAsync = null;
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
				oldVm.RequestSilentPdfExportAsync = null;
			}

			// Attach to new DataContext
			if (DataContext is TeachingCardsViewModel newVm)
			{
				newVm.PropertyChanged += ViewModel_PropertyChanged;

				// Register silent PDF export callback
				RegisterSilentPdfExportCallback();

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

		private void RegisterSilentPdfExportCallback()
		{
			if (ViewModel == null) return;

			// Wire up the silent background PDF export callback for auto-saves
			ViewModel.RequestSilentPdfExportAsync = async (card) =>
			{
				if (EditorWebView == null || !_isEditorLoaded) return null;

				try
				{
					// 1. Stream the PDF from the WebView silently without opening a viewer
					await using Stream pdfStream = await EditorWebView.PrintToPdfStreamAsync();

					// 2. Get the secure internal cache path directly from PathService
					string pdfPath = App.PathService.CacheTeachingCard(card.Id, card.CardTitle ?? "Teaching Card", "pdf");

					// 3. Ensure the target cache directory exists
					string? directoryPath = Path.GetDirectoryName(pdfPath);
					if (!string.IsNullOrEmpty(directoryPath))
					{
						Directory.CreateDirectory(directoryPath);
					}

					// 4. Save PDF stream silently to disk
					await using FileStream fileStream = File.Create(pdfPath);
					await pdfStream.CopyToAsync(fileStream);

					return pdfPath;
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"Silent PDF export failed: {ex.Message}");
					return null;
				}
			};
		}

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

		#region PDF Export (Explicit Manual Export)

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

				// 1. Sanitize title
				string title = ViewModel.ActiveCard.CardTitle ?? "Teaching Card";

				foreach (char invalidChar in Path.GetInvalidFileNameChars())
				{
					title = title.Replace(invalidChar, '_');
				}

				// 2. Route through centralized App.PathService using clean title
				string pdfPath = App.PathService.GetUserExportPath(ExportCategory.TeachingCard, title, "pdf");
				string? directoryPath = Path.GetDirectoryName(pdfPath);
				if (!string.IsNullOrEmpty(directoryPath))
				{
					Directory.CreateDirectory(directoryPath);
				}

				// 3. Save PDF stream to file
				await using FileStream fileStream = File.Create(pdfPath);
				await pdfStream.CopyToAsync(fileStream);

				// 4. Open exported PDF with default viewer (Manual action keeps Process.Start)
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
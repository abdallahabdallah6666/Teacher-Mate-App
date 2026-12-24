using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Threading;
using DocumentFormat.OpenXml.Office2013.Drawing.ChartStyle;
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
	public partial class ExamCreatorView : Window
	{
		#region Private Fields

		private string _editorContent = string.Empty;
		private bool _isEditorLoaded = false;
		private bool _isWindowLoaded = false;
		private bool _isUpdatingFromWebView = false;
		private ExamModel? _subscribedExam;

		#endregion

		#region Properties & Helpers

		private ExamCreatorViewModel? ViewModel => DataContext as ExamCreatorViewModel;

		#endregion

		#region Constructor & Lifecycle

		public ExamCreatorView()
		{
			InitializeComponent();

			EditorWebView.EnvironmentRequested += EditorWebView_EnvironmentRequested;

			// Defer loading the editor until the View is fully attached to the visual tree.
			Loaded += ExamCreatorView_Loaded;
			Unloaded += ExamCreatorView_Unloaded;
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

		private void ExamCreatorView_Loaded(object? sender, RoutedEventArgs e)
		{
			Loaded -= ExamCreatorView_Loaded;

			_isWindowLoaded = true;
			LoadEditor();
			RegisterSilentPdfExportCallback();
		}

		private void ExamCreatorView_Unloaded(object? sender, RoutedEventArgs e)
		{
			Unloaded -= ExamCreatorView_Unloaded;

			if (EditorWebView != null)
			{
				EditorWebView.EnvironmentRequested -= EditorWebView_EnvironmentRequested;
			}

			// Unsubscribe from active exam events
			if (_subscribedExam != null)
			{
				_subscribedExam.PropertyChanged -= ActiveCard_PropertyChanged;
				_subscribedExam = null;
			}

			// Unsubscribe from ViewModel events
			if (DataContext is ExamCreatorViewModel vm)
			{
				vm.PropertyChanged -= ViewModel_PropertyChanged;
				vm.RequestSilentPdfExportAsync = null;
			}
		}

		protected override void OnDataContextChanged(EventArgs e)
		{
			base.OnDataContextChanged(e);

			// Clean up old DataContext & ActiveCard listeners if present
			if (_subscribedExam != null)
			{
				_subscribedExam.PropertyChanged -= ActiveCard_PropertyChanged;
				_subscribedExam = null;
			}

			if (DataContext is ExamCreatorViewModel oldVm)
			{
				oldVm.PropertyChanged -= ViewModel_PropertyChanged;
				oldVm.RequestSilentPdfExportAsync = null;
			}

			// Attach to new DataContext
			if (DataContext is ExamCreatorViewModel newVm)
			{
				newVm.PropertyChanged += ViewModel_PropertyChanged;

				// Register silent PDF export callback
				RegisterSilentPdfExportCallback();

				// Bind to active exam if already set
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
			ViewModel.RequestSilentPdfExportAsync = async (exam) =>
			{
				if (EditorWebView == null || !_isEditorLoaded) return null;

				try
				{
					// 1. Stream the PDF from the WebView silently without opening a viewer
					await using Stream pdfStream = await EditorWebView.PrintToPdfStreamAsync();

					// 2. Get the secure internal cache path directly from PathService
					string pdfPath = App.PathService.CacheExam(exam.Id, exam.ExamTitle ?? "Exam", "pdf");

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

			if (e.PropertyName == nameof(ExamCreatorViewModel.ActiveCard))
			{
				SubscribeToActiveCard(ViewModel?.ActiveCard);
				await RefreshEditorContentAsync();
			}
		}

		private void SubscribeToActiveCard(ExamModel? newExam)
		{
			if (_subscribedExam != null)
			{
				_subscribedExam.PropertyChanged -= ActiveCard_PropertyChanged;
			}

			_subscribedExam = newExam;

			if (_subscribedExam != null)
			{
				_subscribedExam.PropertyChanged += ActiveCard_PropertyChanged;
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
			if (e.PropertyName == nameof(ExamModel.HtmlContent))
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
				"ExamEditor.html");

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

				string title = ViewModel.ActiveCard.ExamTitle ?? "Exam";

				foreach (char invalidChar in Path.GetInvalidFileNameChars())
				{
					title = title.Replace(invalidChar, '_');
				}

				// Route manual exports through centralized App.PathService using ExportCategory.Exam
				string pdfPath = App.PathService.GetUserExportPath(ExportCategory.Exam, title, "pdf");
				string? directoryPath = Path.GetDirectoryName(pdfPath);
				if (!string.IsNullOrEmpty(directoryPath))
				{
					Directory.CreateDirectory(directoryPath);
				}

				await using FileStream fileStream = File.Create(pdfPath);
				await pdfStream.CopyToAsync(fileStream);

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

		private void OnDiagramCanvasPointerPressed(object? sender, PointerPressedEventArgs e)
		{
			// Only trigger on primary (left) mouse click
			var pointProps = e.GetCurrentPoint(sender as Control).Properties;
			if (!pointProps.IsLeftButtonPressed) return;

			if (sender is Canvas canvas && ViewModel != null)
			{
				// Get click position relative to the Canvas bounds
				var position = e.GetPosition(canvas);

				// Forward pixel X and Y directly to your ExamCreatorViewModel
				ViewModel.AddDiagramLabelAtPointer(position.X, position.Y);
			}
		}
	}
}
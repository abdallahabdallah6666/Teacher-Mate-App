using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class GalleryWindow : Window
	{
		private bool _isEditorLoaded;
		private bool _isWindowLoaded;

		public GalleryWindow()
		{
			InitializeComponent();
			DataContextChanged += OnDataContextChanged;
			Opened += (s, e) => { _isWindowLoaded = true; };

			// Initial load of the local HTML editor template
			LoadEditor();
		}

		private void OnDataContextChanged(object? sender, EventArgs e)
		{
			if (DataContext is GalleryViewModel vm)
			{
				vm.PropertyChanged += ViewModel_PropertyChanged;
			}
		}

		private async void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			// Trigger content update when modal opens or selected item changes
			if (e.PropertyName == nameof(GalleryViewModel.IsModalVisible) ||
				e.PropertyName == nameof(GalleryViewModel.SelectedHtmlContent))
			{
				if (DataContext is GalleryViewModel vm && vm.IsModalVisible)
				{
					await RefreshEditorContentAsync();
				}
			}
		}

		#region WebView Initialization & Synchronization

		private void LoadEditor()
		{
			string editorPath = Path.Combine(
				AppContext.BaseDirectory,
				"Assets",
				"Editors",
				"TeachingCardEditor.html"); // Adjust file name if using a viewer template

			if (File.Exists(editorPath))
			{
				EditorWebView.Source = new Uri(editorPath);
			}
		}

		private async void EditorWebView_NavigationCompleted(
			object? sender,
			WebViewNavigationCompletedEventArgs e)
		{
			if (!e.IsSuccess)
				return;

			_isEditorLoaded = true;

			await Dispatcher.UIThread.InvokeAsync(async () =>
			{
				await RefreshEditorContentAsync();
			});
		}

		private void EditorWebView_WebMessageReceived(
			object? sender,
			WebMessageReceivedEventArgs e)
		{
			// e.Body contains the string/JSON message from JavaScript
			string receivedData = e.Body ?? string.Empty;

			if (!string.IsNullOrWhiteSpace(receivedData))
			{
				System.Diagnostics.Debug.WriteLine($"WebView Message Received: {receivedData}");
			}
		}

		private async Task RefreshEditorContentAsync()
		{
			if (!IsVisible ||
				!_isEditorLoaded ||
				!_isWindowLoaded ||
				EditorWebView == null ||
				DataContext is not GalleryViewModel vm ||
				!vm.IsModalVisible)
			{
				return;
			}

			string htmlContent = vm.SelectedHtmlContent ?? string.Empty;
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

			// Calls the JS function inside TeachingCardEditor.html to load the content
			await EditorWebView.InvokeScript($"setContent({json});");
		}

		#endregion
	}
}
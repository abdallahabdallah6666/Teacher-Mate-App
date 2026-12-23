using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class GalleryWindow : Window
	{
		private GalleryViewModel? _subscribedViewModel;
		private bool _hasStartedLoad;

		public GalleryWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);

			DataContextChanged += OnDataContextChanged;
			Opened += OnWindowOpened;
			Closed += OnWindowClosed;
		}

		private void OnDataContextChanged(object? sender, EventArgs e)
		{
			if (_subscribedViewModel != null)
			{
				_subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
				_subscribedViewModel = null;
			}

			if (DataContext is GalleryViewModel vm)
			{
				_subscribedViewModel = vm;
				_subscribedViewModel.PropertyChanged += OnViewModelPropertyChanged;
			}
		}

		private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(GalleryViewModel.MediaItems))
			{
				Dispatcher.UIThread.Post(QueueVisibleThumbnails, DispatcherPriority.Background);
			}
		}

		private async void OnWindowOpened(object? sender, EventArgs e)
		{
			if (_hasStartedLoad || DataContext is not GalleryViewModel vm)
				return;

			_hasStartedLoad = true;
			await vm.BeginPostRenderLoadAsync();
			QueueVisibleThumbnails();
		}

		private void OnWindowClosed(object? sender, EventArgs e)
		{
			if (_subscribedViewModel != null)
			{
				_subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
				_subscribedViewModel = null;
			}

			DataContextChanged -= OnDataContextChanged;
			Opened -= OnWindowOpened;
			Closed -= OnWindowClosed;
		}

		private void GalleryScrollViewer_ScrollChanged(object? sender, ScrollChangedEventArgs e)
		{
			QueueVisibleThumbnails();
		}

		private void QueueVisibleThumbnails()
		{
			if (DataContext is not GalleryViewModel vm)
				return;

			var viewportHeight = GalleryScrollViewer.Viewport.Height;
			var offsetY = GalleryScrollViewer.Offset.Y;
			if (viewportHeight <= 0 || vm.MediaItems.Count == 0)
				return;

			// Matches GalleryWindow.axaml: Border Height="230" + Margin="6" (242px/row), 6 columns.
			const double rowHeight = 242;
			const int columns = 6;
			const int bufferRows = 1;

			int firstRow = Math.Max(0, (int)(offsetY / rowHeight) - bufferRows);
			int lastRow = (int)((offsetY + viewportHeight) / rowHeight) + bufferRows;

			int startIndex = firstRow * columns;
			if (startIndex >= vm.MediaItems.Count)
				return;

			int count = Math.Min(vm.MediaItems.Count - startIndex, (lastRow - firstRow + 1) * columns);
			var visible = vm.MediaItems.Skip(startIndex).Take(count);

			vm.RequestThumbnailsForVisibleRange(visible);
		}
	}
}
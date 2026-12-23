using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class Lessons : Window
	{
		public Lessons()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}

		private void OnImageDoubleTapped(object? sender, TappedEventArgs e)
		{
			if (sender is Image img && DataContext is LessonsViewModel vm)
			{
				// Get click location relative to the image size
				var clickPoint = e.GetPosition(img);

				if (img.Bounds.Width > 0 && img.Bounds.Height > 0)
				{
					double relativeX = clickPoint.X / img.Bounds.Width;
					double relativeY = clickPoint.Y / img.Bounds.Height;

					// Set the origin of the transform to the exact double-clicked point
					img.RenderTransformOrigin = new RelativePoint(relativeX, relativeY, RelativeUnit.Relative);
				}

				// Toggle 100% <-> 200% zoom
				vm.ToggleDoubleTapZoom();
			}
		}
	}
}
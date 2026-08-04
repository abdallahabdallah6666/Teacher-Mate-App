using Avalonia.Controls;
using Avalonia.Input;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class ProjectionWindow : Window
	{
		public ProjectionWindow()
		{
			InitializeComponent();
		}

		// Global ESC key listener to exit fullscreen instantly
		private void OnProjectionKeyDown(object? sender, KeyEventArgs e)
		{
			if (e.Key == Key.Escape)
			{
				if (DataContext is LessonsViewModel vm)
				{
					vm.CloseProjection();
				}
			}
		}

		// Bottom Edge Hover Detection
		private void OnBottomBarPointerEntered(object? sender, PointerEventArgs e)
		{
			if (DataContext is LessonsViewModel vm)
			{
				vm.IsNavDockVisible = true;
			}
		}

		private void OnBottomBarPointerExited(object? sender, PointerEventArgs e)
		{
			if (DataContext is LessonsViewModel vm)
			{
				vm.IsNavDockVisible = false;
			}
		}
	}
}
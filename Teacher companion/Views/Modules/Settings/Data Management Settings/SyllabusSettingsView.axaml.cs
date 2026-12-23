using Avalonia.Controls;
using System;
using System.ComponentModel;
using System.Diagnostics;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class SyllabusSettingsWindow : Window
	{
		private readonly IErrorOverlayService _errorOverlay = ErrorOverlayService.Instance;
		private bool _isSavingAndClosing = false;

		public SyllabusSettingsWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
			DataContextChanged += SyllabusSettingsWindow_DataContextChanged;
			Closing += SyllabusSettingsWindow_Closing;
		}

		private void SyllabusSettingsWindow_DataContextChanged(object? sender, System.EventArgs e)
		{
			if (DataContext is SyllabusSettingsViewModel vm)
			{
				vm.RequestClose += () => Close();
			}
		}

		// Ensures Ghost Save completes BEFORE the window is destroyed (e.g. clicking 'X')
		private async void SyllabusSettingsWindow_Closing(object? sender, CancelEventArgs e)
		{
			if (_isSavingAndClosing) return;

			e.Cancel = true;
			_isSavingAndClosing = true;

			if (DataContext is SyllabusSettingsViewModel vm)
			{
				var saved = await _errorOverlay.RunWithBlockingRetryAsync(
					async () => await vm.SaveChangesAsync(),
					"Could not save your syllabus changes before closing.");

				if (!saved)
				{
					_isSavingAndClosing = false;
					return;
				}
			}

			Close();
		}
	}
}
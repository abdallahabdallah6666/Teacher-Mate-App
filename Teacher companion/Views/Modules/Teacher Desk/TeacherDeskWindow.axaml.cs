using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class TeacherDeskWindow : Window
	{
		public TeacherDeskWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
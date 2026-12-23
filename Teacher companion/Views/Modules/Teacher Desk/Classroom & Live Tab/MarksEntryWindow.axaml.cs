using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Teacher_companion.Services;

namespace Teacher_companion
{
	public partial class MarksEntryWindow : Window
	{
		public MarksEntryWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);
		}
	}
}
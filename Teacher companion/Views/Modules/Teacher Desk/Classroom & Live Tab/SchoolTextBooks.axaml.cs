using Avalonia.Controls;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class SchoolTextBooks : Window
	{
		public SchoolTextBooks()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);

			DataContextChanged += (s, e) =>
			{
				if (DataContext is SchoolTextBooksViewModel vm)
				{
					vm.PageChangedCallback = () =>
					{
						PageScrollViewer.Offset = new Avalonia.Vector(0, 0);
					};
				}
			};
		}
	}
}
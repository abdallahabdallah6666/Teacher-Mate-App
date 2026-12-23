using Avalonia.Controls;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class RollCallWindow : Window
	{
		public RollCallWindow()
		{
			InitializeComponent();
			GlobalErrorOverlay.Attach(ErrorOverlayService.Instance);

			// Find the TabItems by their XAML names and hook up their respective ViewModels
			var absencesTab = this.FindControl<TabItem>("AbsencesListTab");
			if (absencesTab != null)
			{
				absencesTab.DataContext = new AbsencesListViewModel();
			}
		}
	}
}
using Avalonia.Controls;
using Avalonia.Threading;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class ClassSelectionWindow : Window
	{
		public ClassSelectionWindow()
		{
			InitializeComponent();

			Opened += async (_, _) =>
			{
				if (DataContext is ClassSelectionViewModel vm)
				{
					await vm.InitializeAsync();
				}
			};
		}
	}
}
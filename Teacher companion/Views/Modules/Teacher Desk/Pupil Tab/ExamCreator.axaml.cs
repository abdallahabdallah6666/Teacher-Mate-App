using Avalonia.Controls;
using Avalonia.Input;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class ExamCreator : Window
	{
		public ExamCreator()
		{
			InitializeComponent();
		}

		// Ferme les modales si on clique sur le fond noir en dehors de la carte centrale
		private void OnBackdropClicked(object? sender, PointerPressedEventArgs e)
		{
			if (DataContext is ExamCreatorViewModel vm)
			{
				if (vm.CloseModalsCommand.CanExecute(null))
				{
					vm.CloseModalsCommand.Execute(null);
				}
			}
		}

		// Empêche la propagation du clic de la carte modale vers le fond noir
		private void OnModalContentClicked(object? sender, PointerPressedEventArgs e)
		{
			e.Handled = true;
		}
	}
}
using Avalonia.Controls;
using Avalonia.Input;
using Teacher_companion.ViewModels;

namespace Teacher_companion
{
	public partial class Planner : Window
	{
		public Planner()
		{
			InitializeComponent();
		}

		private void MainSplitView_PointerMoved(object? sender, PointerEventArgs e)
		{
			if (DataContext is PlannerViewModel vm)
			{
				var currentPos = e.GetPosition(this);

				// Left-side threshold definitions
				double triggerZoneEdge = 25;  // 25px wide strip on the far left edge
				double closeZoneEdge = 340;   // Sidebar width + 20px padding buffer out to the right

				if (!vm.IsSidebarOpen)
				{
					// Trigger open if pointer enters the leftmost activation strip
					if (currentPos.X <= triggerZoneEdge)
					{
						vm.IsSidebarOpen = true;
					}
				}
				else
				{
					// Automatically hide if pointer moves back to the right past the panel boundary
					if (currentPos.X > closeZoneEdge)
					{
						vm.IsSidebarOpen = false;
					}
				}
			}
		}
	}
}
using CommunityToolkit.Mvvm.ComponentModel;
using Teacher_companion.Services;

namespace Teacher_companion
{
    public partial class ClassroomToolsPopupViewModel : ObservableObject
    {
        public TimerService ToolsService => App.timerService;

        [ObservableProperty]
        private int _selectedTabIndex = 0;

        public ClassroomToolsPopupViewModel()
        {
        }
    }
}
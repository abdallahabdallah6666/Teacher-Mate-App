using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class UserGuideViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;

		[ObservableProperty]
		private ObservableCollection<HelpTopic> _topics = new();

		[ObservableProperty]
		private HelpTopic? _selectedTopic;

		public UserGuideViewModel(IWindowService windowService)
		{
			_windowService = windowService;

			LoadTopics();
			SelectedTopic = Topics.FirstOrDefault();
		}

		private void LoadTopics()
		{
			Topics = new ObservableCollection<HelpTopic>
			{
				new HelpTopic
				{
					Title = "Getting Started",
					Description = "Teacher Companion is a dedicated desktop application engineered specifically for Algerian primary school English educators (Grades 3AP, 4AP, and 5AP). It simplifies lesson preparation, resource generation, and classroom documentation into one centralized workspace.",
					QuickTip = "All generated worksheets and flashcard PDFs can be printed directly or saved locally for your teaching binder."
				},
				new HelpTopic
				{
					Title = "Roll Call",
					Description = "Manage classroom attendance quickly for each session. The Roll Call module pulls your registered pupil roster, allowing you to easily assign attendance states (such as Present, Absent, or Justified) for each student and save the records directly to your local database.",
					QuickTip = "Make sure your pupil roster is up to date before starting roll call so all current students are included in the session record."
				}
			};
		}

		[RelayCommand]
		private void GoBack()
		{
			_windowService.OpenWindow<ExtraHubViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}

	public class HelpTopic
	{
		public string Title { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
		public string QuickTip { get; set; } = string.Empty;
	}
}
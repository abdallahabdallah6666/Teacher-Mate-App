using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class UserGuideViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;

		[ObservableProperty]
		private ObservableCollection<HelpTopic> _topics = new();

		[ObservableProperty]
		private HelpTopic? _selectedTopic;

		public UserGuideViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

			LoadTopics();
			SelectedTopic = Topics.FirstOrDefault();
		}

		private void LoadTopics()
		{
			try
			{
				Topics = new ObservableCollection<HelpTopic>
				{
					new HelpTopic
					{
						Title = "Getting Started",
						Description = "Welcome to Teacher Companion, your comprehensive offline-first desktop environment engineered specifically for primary school English educators in Algeria (Grades 3AP, 4AP, and 5AP). To get started:\n1. Launch the application and verify your local database connection.\n2. Navigate through the main dashboard to configure your classes, student rosters, and weekly schedules.\n3. All generated documents, lesson plans, and teaching aids are saved locally and formatted strictly to comply with official Algerian pedagogical standards.",
						QuickTip = "Ensure your local SQLite database is regularly backed up via settings to secure all your customized lesson notes and pupil records."
					},
					new HelpTopic
					{
						Title = "Main Dashboard & Navigation Hub",
						Description = "The central command center is structured to provide instant access to all application features:\n1. Use the top 'Classroom & Live' tab for daily interactive tasks (Roll Call, Lessons, Marks Entry, Seats Plan, and Official Books).\n2. Use the 'Planning & Generators' tab for curriculum building (Planner, Teaching Cards, Worksheets, Exam Creator, Activities, and Gallery).\n3. Access the persistent right-side utility panel at any time to open the multi-mode timer/stopwatch/alarms, jot down classroom notes, secure your workspace with a password lock, or return to home.",
						QuickTip = "Keep the side panel timer open during classroom activities or oral tests to seamlessly manage time pacing without switching views."
					},
					new HelpTopic
					{
						Title = "Roll Call & Attendance Management",
						Description = "Manage student attendance efficiently through a structured step-by-step workflow:\n1. Select your target grade and class to load the student roster.\n2. Initiate the live Roll Call: the interface automatically advances through pupils as you mark presence or absence.\n3. Use the temporary popup notification to instantly undo any accidental entry before final validation.\n4. Switch to the Absences tab to review monthly sessions, click 'Calculate Absence' to analyze presence rates, and export official PDF attendance registers formatted for school administration.",
						QuickTip = "The automated roster progression lets you complete daily attendance in under a minute right at the start of the session."
					},
					new HelpTopic
					{
						Title = "Lessons & Pedagogical Resources Organizer",
						Description = "A unified instructional workspace designed around the official curriculum:\n1. Select your grade level, then use the left syllabus drawer to choose a specific sequence and session.\n2. View the loaded database-backed teaching card (defaulting to your starred favorite version) on the primary tab.\n3. Switch to the Worksheet tab to review corresponding student exercises.\n4. Open the Resources tab to access session-bound audio tracks, flashcards, and pictures configured in settings, with full support for projection and file exporting.",
						QuickTip = "You can directly print or export individual teaching cards and worksheets to build a physical or digital teaching portfolio."
					},
					new HelpTopic
					{
						Title = "Marks Entry & Assessment Management",
						Description = "A specialized grading workspace tailored to the Algerian primary school evaluation framework:\n1. Select the appropriate trimester tab (Trim 1, Trim 2, Trim 3) at the top.\n2. Choose a pupil from the right-side roster to load their grading fields in the central workspace.\n3. Input scores for continuous evaluation components (Reading and Songs, Written Expression, Oral Interaction) alongside formal exams and qualitative observations.\n4. Click 'Print PDF' to generate a physical note list for manual verification, or click 'Fill Excel List' to automatically inject grades into administrative Excel files using built-in Arabic name and class auto-detection.",
						QuickTip = "Make sure your administrative Excel file is unmodified in structure so the auto-detection script can map Arabic names and classes with 100% accuracy."
					},
					new HelpTopic
					{
						Title = "Seats Plan & Classroom Layout Management",
						Description = "Interactive visual classroom seating arrangement manager:\n1. Select your grade and class before entering the seating studio.\n2. Pick any student from the right-hand Class Roster (where seated pupils are automatically grayed out and moved to the waiting list to avoid confusion).\n3. Click an empty seat (which highlights in blue when a student is selected) to place them.\n4. Differentiate male and female pupils easily via color-coded markers.\n5. Adjust classroom dimensions using the row and column control buttons at the bottom, and click any seated pupil to return them to the roster instantly.",
						QuickTip = "Clicking directly on an occupied seat instantly unassigns the student and places them back into the waiting queue for quick rearrangement."
					},
					new HelpTopic
					{
						Title = "Official Books Library & Resource Viewer",
						Description = "Centralized digital textbook and flashcard reader:\n1. Select your grade level outside to filter the library accordingly.\n2. Choose any imported title or default resource from the left-side list.\n3. Navigate through pages using the pagination controls or zoom in/out for optimal readability.\n4. Use the bottom action bar to delete titles, export items to PDF, or open the print menu.\n5. When printing, choose whether to print only the active page you are viewing or export the entire textbook.",
						QuickTip = "Import custom flashcard books or teacher resource guides to keep all your supplementary reference materials in one place."
					},
					new HelpTopic
					{
						Title = "Planner & Annual Distribution",
						Description = "Smart curriculum scheduling tool built for Algerian school timelines:\n1. Open the Weekly Schedule Configurator to map out your class timetable.\n2. Use the intelligent grid that automatically restricts rows to a maximum of two teaching sessions per class and filters out interlacing times.\n3. Benefit from preset official session durations: 1 hour for 3rd and 4th grades, and 45 minutes for 5th grade.\n4. Edit or print your master timetable to PDF whenever needed.\n5. Annual distribution roadmaps dynamically update and recalculate automatically based on any changes made to your daily program.",
						QuickTip = "Modifying your weekly schedule will instantly synchronize your annual distribution targets, keeping your pacing aligned with the academic calendar."
					},
					new HelpTopic
					{
						Title = "Teaching Card Studio & AI Generator",
						Description = "Advanced lesson card authoring environment:\n1. Select your grade and choose a session from the left syllabus drawer.\n2. Open the Cards Library to manage multiple drafts for a single session: create new versions, rename drafts, delete unwanted entries, and star your primary preferred card.\n3. Fill in core identifier fields, then click 'Generate with AI' to let the latest Gemini model automatically write and structure the lesson framework tables.\n4. Enjoy seamless keystroke-level auto-saving with instant tracking so no data is ever lost.\n5. Print or export your finished card directly to PDF.",
						QuickTip = "You can maintain multiple alternative draft versions for the same session in your Cards Library, but only one can be starred as active."
					},
					new HelpTopic
					{
						Title = "Worksheets Creation Studio & Generator",
						Description = "Modular worksheet design studio for student exercises:\n1. Navigate through sessions using the left syllabus drawer and access your Worksheet Library to manage draft versions.\n2. Choose between automated AI generation to build complete worksheets instantly or semi-manual creation using the 'Add Task' button.\n3. Select from a rich variety of digital task builders: Matching Pairs, Fill in Gaps, Odd One Out, Handwriting Lines, Color by Rule, Picture Order, Label Diagram, Word Unscramble, Pictures and Choices, and Sentence Builder.\n4. Application headers automatically populate with your teacher and class details.\n5. Export or print your finalized worksheet to PDF.",
						QuickTip = "Combine modular task builders with image attachments to create visually engaging practice sheets tailored to specific lesson vocabulary."
					},
					new HelpTopic
					{
						Title = "Exam Creation Studio & Generator",
						Description = "Comprehensive formal assessment builder:\n1. Select your target term (First, Second, or Third) to automatically filter relevant curriculum sequences in the left drawer.\n2. Choose which sequences and sessions will be covered in the examination content.\n3. Generate a complete, balanced exam automatically using integrated AI, or build it step-by-step using specialized task-building helpers categorized into Text-Based tasks, Standalone exercises, and Written Productions.\n4. Document headers are auto-filled with teacher, school, and class details.\n5. Review and print your finalized exam paper directly to PDF.",
						QuickTip = "Selecting your term first ensures that the AI generator and task suggestions pull only from the appropriate syllabus scope."
					},
					new HelpTopic
					{
						Title = "Classroom Activities & Gamified Tasks",
						Description = "Interactive pedagogical activity browser and game catalog:\n1. Activities are automatically filtered based on your selected grade level.\n2. Use the advanced filter sidebar to narrow down options by Session Timing (Warm-up, Mid-session, Wrap-up), Core Competencies, and Task Types (Individual, Whole Class, Collaborative).\n3. Click on any activity card to open the detailed breakdown view.\n4. Review step-by-step instructions and execution procedures, required classroom materials, skill focus tags, and concise pedagogical explanations.",
						QuickTip = "Use the sidebar filter to quickly locate 3-minute warm-up games or collaborative role-play activities right before starting your lesson."
					},
					new HelpTopic
					{
						Title = "Gallery & Media Vault",
						Description = "Universal media asset repository and viewer:\n1. Open the vault to view all stored teaching media without requiring a pre-filtered grade selection.\n2. Use the left-side filter panel to sort assets by Favorite status, Grade level, Media type (Audio, Image, Video, Document), and Content type.\n3. Manage your repository by importing new media files, editing asset metadata, favoriting items, or performing bulk deletions.\n4. Click any asset to launch the built-in media player or document viewer for seamless previewing and file exporting.",
						QuickTip = "The multi-format viewer lets you preview audio tracks, watch instructional videos, and inspect image flashcards directly inside the app before projecting them."
					}
				};
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load user guide topics: {ex.Message}");
				Topics = new ObservableCollection<HelpTopic>();
				_errorOverlayService.ShowNotice(
					"Could not load the user guide topics.",
					ex.ToString(),
					"User Guide Notice");
			}
		}

		[RelayCommand]
		private void GoBack()
		{
			try
			{
				_windowService.OpenWindow<ExtraHubViewModel>();
				_windowService.CloseCurrentWindow(this);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to return to Extra Hub: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not return to the Extra Hub window.",
					ex.ToString(),
					"Navigation Notice");
			}
		}
	}

	public class HelpTopic
	{
		public string Title { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
		public string QuickTip { get; set; } = string.Empty;
	}
}
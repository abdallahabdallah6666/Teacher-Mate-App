using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TeacherCompanion.Models.Exam
{
	#region Enums

	public enum GradeLevel
	{
		AP3, // 3AP - Standalone tasks only
		AP4, // 4AP - Passage + Tasks
		AP5  // 5AP - Passage + Tasks + Written Production
	}

	public enum TaskType
	{
		TrueFalse,
		YesNoQuestion,
		WhQuestion,
		TableExtraction,
		ReorderWords,
		Dictation,
		OddWord,
		ColorSound,
		FillGaps,
		Match
	}

	#endregion

	#region Database Entity (EF Core Table)

	[Table("ExamDrafts")]
	public class ExamDraftEntity
	{
		[Key]
		public string Id { get; set; } = Guid.NewGuid().ToString();

		// Composite Scoping Keys for fast library queries
		public int SelectedClassroomId { get; set; }
		public string Grade { get; set; } = "3AP";
		public string Trimester { get; set; } = "1st Term";

		public string Title { get; set; } = "Untitled Exam Draft";
		public bool IsDefault { get; set; } = false;
		public DateTime LastModified { get; set; } = DateTime.Now;

		// Serialized JSON payload containing full passage, tasks, and written production
		public string DraftJsonData { get; set; } = string.Empty;
	}

	#endregion

	#region Main Runtime Model

	public partial class ExamDraft : ObservableObject
	{
		[ObservableProperty]
		private string _id = Guid.NewGuid().ToString();

		[ObservableProperty]
		private string _title = "Untitled Exam Draft";

		[ObservableProperty]
		private bool _isDefault = false;

		[ObservableProperty]
		private DateTime _lastModified = DateTime.Now;

		// Contextual Scoping
		[ObservableProperty]
		private int _selectedClassroomId;

		[ObservableProperty]
		private GradeLevel _grade = GradeLevel.AP5;

		[ObservableProperty]
		private string _classGroup = "Group 1";

		// Header Fields
		[ObservableProperty]
		private string _schoolName = "PRIMARY SCHOOL NAME";

		[ObservableProperty]
		private string _academicYear = "2025/2026";

		[ObservableProperty]
		private string _trimester = "1st Term";

		[ObservableProperty]
		private string _duration = "1 Hour";

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsMaxScoreReached))]
		private double _maxScore = 10.0;

		// Pinned Top Anchor (4AP & 5AP)
		[ObservableProperty]
		private ReadingPassage? _passage = new();

		// Dynamic Re-orderable Tasks
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CurrentTotalPoints))]
		[NotifyPropertyChangedFor(nameof(IsMaxScoreReached))]
		private ObservableCollection<ExamTask> _tasks = new();

		// Pinned Bottom Anchor (5AP Only)
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(CurrentTotalPoints))]
		[NotifyPropertyChangedFor(nameof(IsMaxScoreReached))]
		private WrittenProductionTask? _writtenProduction;

		// Hook collection changes whenever tasks are added/removed to update total score
		partial void OnTasksChanged(ObservableCollection<ExamTask> value)
		{
			if (value != null)
			{
				value.CollectionChanged += (s, e) => NotifyScoreChanged();
			}
		}

		// Calculated Total Score
		public double CurrentTotalPoints =>
			(Tasks?.Sum(t => t.Points) ?? 0.0) + (WrittenProduction?.Points ?? 0.0);

		// Helper: Score Cap Flag
		public bool IsMaxScoreReached => CurrentTotalPoints >= MaxScore;

		public void NotifyScoreChanged()
		{
			OnPropertyChanged(nameof(CurrentTotalPoints));
			OnPropertyChanged(nameof(IsMaxScoreReached));
		}
	}

	#endregion

	#region Reading Passage

	public partial class ReadingPassage : ObservableObject
	{
		[ObservableProperty]
		private string _title = string.Empty;

		[ObservableProperty]
		private string _textContent = string.Empty;

		[ObservableProperty]
		private string? _imagePath;
	}

	#endregion

	#region Dynamic Tasks

	public partial class ExamTask : ObservableObject
	{
		[ObservableProperty]
		private string _id = Guid.NewGuid().ToString();

		[ObservableProperty]
		private int _taskNumber; // 1, 2, 3... Auto-indexed

		[ObservableProperty]
		private TaskType _type;

		[ObservableProperty]
		private string _instruction = string.Empty;

		[ObservableProperty]
		private double _points = 1.0; // Generates public double Points { get; set; }

		[ObservableProperty]
		private TaskDataContent _data = new();
	}

	public class TaskDataContent
	{
		public List<QuestionItem> Questions { get; set; } = new();

		// Updated to ObservableCollection for instant UI reactivity on add/remove rows
		public ObservableCollection<MatchPair> MatchPairs { get; set; } = new();

		public List<OddWordRow> OddWordRows { get; set; } = new();
		public List<string> WordBank { get; set; } = new();
		public string GapText { get; set; } = string.Empty;
		public List<PhonicsGroup> PhonicsGroups { get; set; } = new();
		public List<string> TableHeaders { get; set; } = new();
		public List<string> ExtractedItems { get; set; } = new();
		public List<string> UnscrambledSentences { get; set; } = new();
	}

	#endregion

	#region Task Sub-Components

	public class QuestionItem
	{
		public string PromptText { get; set; } = string.Empty;
		public string CorrectAnswer { get; set; } = string.Empty;
	}

	public partial class MatchPair : ObservableObject
	{
		[ObservableProperty]
		private string _itemLeft = string.Empty;

		[ObservableProperty]
		private string? _imagePathLeft; // Optional image support for left side

		[ObservableProperty]
		private string _itemRight = string.Empty;

		[ObservableProperty]
		private string? _imagePathRight; // Optional image support for right side
	}

	public class OddWordRow
	{
		public List<string> Words { get; set; } = new();
		public string Intruder { get; set; } = string.Empty;
	}

	public class PhonicsGroup
	{
		public string SoundTarget { get; set; } = string.Empty;
		public string ColorHex { get; set; } = "#FF0000";
		public List<string> Words { get; set; } = new();
	}

	#endregion

	#region Written Production

	public partial class WrittenProductionTask : ObservableObject
	{
		[ObservableProperty]
		private string _instruction = "Fill in the gaps using the toolbox below to complete the paragraph.";

		[ObservableProperty]
		private double _points = 3.0; // Generates public double Points { get; set; }

		[ObservableProperty]
		private string _paragraphTemplate = string.Empty;

		[ObservableProperty]
		private List<ToolboxColumn> _toolboxColumns = new();
	}

	public class ToolboxColumn
	{
		public string CategoryHeader { get; set; } = string.Empty;
		public List<string> Words { get; set; } = new();
	}

	#endregion
}
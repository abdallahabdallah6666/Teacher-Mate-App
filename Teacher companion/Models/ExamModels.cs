using System;
using System.Collections.Generic;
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

	#region Main Draft Model

	public class ExamDraft
	{
		public string Id { get; set; } = Guid.NewGuid().ToString();
		public string Title { get; set; } = "Untitled Exam Draft";
		public bool IsDefault { get; set; } = false; // Starred draft for class benchmark
		public DateTime LastModified { get; set; } = DateTime.Now;

		// Contextual Scoping
		public GradeLevel Grade { get; set; } = GradeLevel.AP5;
		public string ClassGroup { get; set; } = "Group 1"; // Class/Group identifier

		// Header Fields
		public string SchoolName { get; set; } = "PRIMARY SCHOOL NAME"; // Placeholder fallback
		public string AcademicYear { get; set; } = "2025/2026";
		public string Trimester { get; set; } = "1st Term";
		public string Duration { get; set; } = "1 Hour";
		public double MaxScore { get; set; } = 10.0;

		// Pinned Top Anchor (4AP & 5AP)
		public ReadingPassage? Passage { get; set; } = new();

		// Dynamic Re-orderable Tasks
		public List<ExamTask> Tasks { get; set; } = new();

		// Pinned Bottom Anchor (5AP Only)
		public WrittenProductionTask? WrittenProduction { get; set; }

		// Helper Property: Dynamic Calculated Total Score
		public double CurrentTotalPoints =>
			Tasks.Sum(t => t.Points) + (WrittenProduction?.Points ?? 0.0);

		// Helper: Check if point cap is reached
		public bool IsMaxScoreReached => CurrentTotalPoints >= MaxScore;
	}

	#endregion

	#region Reading Passage (Top Anchor)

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

	#region Dynamic Reorderable Tasks

	public class ExamTask
	{
		public string Id { get; set; } = Guid.NewGuid().ToString();
		public int TaskNumber { get; set; } // 1, 2, 3... Auto-indexed
		public TaskType Type { get; set; }
		public string Instruction { get; set; } = string.Empty; // e.g., "Read and match Column A with Column B"
		public double Points { get; set; } = 1.0; // Managed by 0.5 increment stepper

		// Payload containing task-specific settings
		public TaskDataContent Data { get; set; } = new();
	}

	public class TaskDataContent
	{
		// For True/False, Yes/No, WH Questions, Dictation
		public List<QuestionItem> Questions { get; set; } = new();

		// For Matching tasks (Column A -> Column B)
		public List<MatchPair> MatchPairs { get; set; } = new();

		// For Odd Word tasks (Rows of words with 1 intruder)
		public List<OddWordRow> OddWordRows { get; set; } = new();

		// For Fill Gaps / Word Bank tasks
		public List<string> WordBank { get; set; } = new();
		public string GapText { get; set; } = string.Empty;

		// For Color the Sound (Phonics)
		public List<PhonicsGroup> PhonicsGroups { get; set; } = new();

		// For Table Extraction
		public List<string> TableHeaders { get; set; } = new();
		public List<string> ExtractedItems { get; set; } = new();

		// For Reorder Words
		public List<string> UnscrambledSentences { get; set; } = new();
	}

	#endregion

	#region Task Sub-Components

	public class QuestionItem
	{
		public string PromptText { get; set; } = string.Empty;
		public string CorrectAnswer { get; set; } = string.Empty;
	}

	public class MatchPair
	{
		public string ItemLeft { get; set; } = string.Empty;  // Text or Image Path
		public string ItemRight { get; set; } = string.Empty; // Matching pair item
	}

	public class OddWordRow
	{
		public List<string> Words { get; set; } = new(); // e.g., ["Apple", "Banana", "Dog", "Orange"]
		public string Intruder { get; set; } = string.Empty; // "Dog"
	}

	public class PhonicsGroup
	{
		public string SoundTarget { get; set; } = string.Empty; // e.g., "/i:/" or "/aI/"
		public string ColorHex { get; set; } = "#FF0000";
		public List<string> Words { get; set; } = new();
	}

	#endregion

	#region Written Production (Bottom Anchor)

	public class WrittenProductionTask
	{
		public string Instruction { get; set; } = "Fill in the gaps using the toolbox below to complete the paragraph.";
		public double Points { get; set; } = 3.0; // Default allocation for 5AP production
		public string ParagraphTemplate { get; set; } = string.Empty;

		// 3 or 4 Column Toolbox Table (Nouns, Verbs, Adjectives, etc.)
		public List<ToolboxColumn> ToolboxColumns { get; set; } = new();
	}

	public class ToolboxColumn
	{
		public string CategoryHeader { get; set; } = string.Empty; // e.g., "Nouns", "Verbs", "Adjectives"
		public List<string> Words { get; set; } = new();
	}

	#endregion
}
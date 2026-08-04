using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Teacher_companion.Models
{
	// --- LAYOUT MODE ENUM ---
	public enum WorksheetLayoutMode
	{
		PortraitSingleA4,        // Standard single A4 sheet
		LandscapeTwoPupilsSplit  // 2 x A5 side-by-side with center scissor cut line
	}

	// =========================================================================
	// 1. EF CORE DATABASE ENTITY
	// =========================================================================
	[Table("Worksheets")]
	public class WorksheetModel
	{
		[Key]
		public int Id { get; set; }

		public int SessionModelId { get; set; } // Foreign Key linked to Syllabus Session

		public string WorksheetTitle { get; set; } = "Worksheet 01";

		public string TargetGrade { get; set; } = "3AP"; // 3AP, 4AP, or 5AP

		public bool IsActiveWorksheet { get; set; } = false; // Star Default (⭐) for Live Class

		public WorksheetLayoutMode LayoutMode { get; set; } = WorksheetLayoutMode.PortraitSingleA4;

		// Header Customization Flags
		public bool ShowPupilNameField { get; set; } = true;
		public bool ShowDateField { get; set; } = true;
		public bool ShowMarkField { get; set; } = true;
		public int TotalMarkScore { get; set; } = 10; // Default score: ... / 10

		// SQL JSON Column storing the dynamic list of task blocks
		public string RawTasksJson { get; set; } = "[]";

		// In-Memory Polymorphic Object Collection
		[NotMapped]
		public List<TaskBlockBase> Tasks
		{
			get
			{
				if (string.IsNullOrWhiteSpace(RawTasksJson))
					return new List<TaskBlockBase>();

				try
				{
					return JsonSerializer.Deserialize<List<TaskBlockBase>>(RawTasksJson, JsonOptions)
						   ?? new List<TaskBlockBase>();
				}
				catch
				{
					return new List<TaskBlockBase>();
				}
			}
			set
			{
				RawTasksJson = JsonSerializer.Serialize(value, JsonOptions);
			}
		}

		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			WriteIndented = false,
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
		};
	}

	// =========================================================================
	// 2. POLYMORPHIC TASK BLOCKS (JSON STORAGE SCHEMAS)
	// =========================================================================

	[JsonDerivedType(typeof(MatchTaskBlock), typeDiscriminator: "match")]
	[JsonDerivedType(typeof(FillGapsTaskBlock), typeDiscriminator: "fillGaps")]
	[JsonDerivedType(typeof(CircleOddBlock), typeDiscriminator: "circleOdd")]
	[JsonDerivedType(typeof(HandwritingBlock), typeDiscriminator: "handwriting")]
	[JsonDerivedType(typeof(FreeCustomBlock), typeDiscriminator: "freeCustom")]
	[JsonDerivedType(typeof(ColorCodeBlock), typeDiscriminator: "colorCode")]
	[JsonDerivedType(typeof(PictureOrderBlock), typeDiscriminator: "pictureOrder")]
	[JsonDerivedType(typeof(LabelPictureBlock), typeDiscriminator: "labelPicture")]
	[JsonDerivedType(typeof(WordUnscrambleBlock), typeDiscriminator: "wordUnscramble")]
	[JsonDerivedType(typeof(WordSearchBlock), typeDiscriminator: "wordSearch")]
	[JsonDerivedType(typeof(SentenceJumbleBlock), typeDiscriminator: "sentenceJumble")]
	public abstract class TaskBlockBase
	{
		public string Id { get; set; } = Guid.NewGuid().ToString("N");

		public int TaskNumber { get; set; } = 1;

		public string InstructionText { get; set; } = string.Empty;

		public double Points { get; set; } = 2.5;

		public string TaskType { get; set; } = string.Empty;
	}

	// --- TYPE 1: MATCHING TASK (Words / Pictures) ---
	public class MatchTaskBlock : TaskBlockBase
	{
		public List<MatchPair> Pairs { get; set; } = new();

		public MatchTaskBlock()
		{
			TaskType = "match";
			InstructionText = "Match column A with column B:";
		}
	}

	public class MatchPair
	{
		public string LeftText { get; set; } = string.Empty;
		public string RightText { get; set; } = string.Empty;
		public string? ImagePath { get; set; } // Local path to image on disk
	}

	// --- TYPE 2: FILL IN THE GAPS TASK ---
	public class FillGapsTaskBlock : TaskBlockBase
	{
		public bool ShowWordBank { get; set; } = true;

		/// <summary>
		/// Text passage using brackets for target words.
		/// Example: "Hello, my name is Akram. I live with my [father] and my [mother]."
		/// </summary>
		public string RawPassage { get; set; } = string.Empty;

		public FillGapsTaskBlock()
		{
			TaskType = "fillGaps";
			InstructionText = "Fill in the blanks with words from the box:";
		}
	}

	// --- TYPE 3: CIRCLE THE RIGHT ANSWER / ODD ONE OUT ---
	public class CircleOddBlock : TaskBlockBase
	{
		public List<CircleQuestionGroup> Items { get; set; } = new();

		public CircleOddBlock()
		{
			TaskType = "circleOdd";
			InstructionText = "Circle the odd word out:";
		}
	}

	public class CircleQuestionGroup
	{
		public List<string> Options { get; set; } = new(); // e.g. ["Father", "Mother", "Car"]
		public int CorrectOrOddIndex { get; set; } = 2;   // e.g. Index of "Car"
	}

	// --- TYPE 4: HANDWRITING CURSIVE TRACING ---
	public class HandwritingBlock : TaskBlockBase
	{
		public List<string> TargetWords { get; set; } = new(); // e.g. ["brother", "sister"]
		public bool ShowCursiveGuideLines { get; set; } = true;

		public HandwritingBlock()
		{
			TaskType = "handwriting";
			InstructionText = "Trace and write the target words:";
		}
	}

	// --- TYPE 5: FREE CUSTOM BLOCK ---
	public class FreeCustomBlock : TaskBlockBase
	{
		public string ContentText { get; set; } = string.Empty;
		public bool ShowBorderBox { get; set; } = false;

		public FreeCustomBlock()
		{
			TaskType = "freeCustom";
			InstructionText = "Read and complete:";
		}
	}

	// --- TYPE 6: COLOR BY CODE / RULE BLOCK ---
	public class ColorRuleItem
	{
		public string Key { get; set; } = string.Empty;       // ex: "sh"
		public string ColorName { get; set; } = string.Empty; // ex: "RED"
		public string ColorHex { get; set; } = "#EF4444";
	}

	public class ColorCodeBlock : TaskBlockBase
	{
		public List<ColorRuleItem> ColorRules { get; set; } = new();
		public List<string> WordItems { get; set; } = new();

		public ColorCodeBlock()
		{
			TaskType = "colorCode";
			InstructionText = "Color words according to the rules:";
		}
	}

	// --- TYPE 7: PICTURE SEQUENCE ORDER BLOCK ---
	public class PictureOrderFrame
	{
		public int CorrectStepNumber { get; set; }
		public string ImagePath { get; set; } = string.Empty;
		public string LabelText { get; set; } = string.Empty;
	}

	public class PictureOrderBlock : TaskBlockBase
	{
		public List<PictureOrderFrame> Frames { get; set; } = new();

		public PictureOrderBlock()
		{
			TaskType = "pictureOrder";
			InstructionText = "Number the pictures in the correct order (1-4):";
		}
	}

	// --- TYPE 8: LABEL DIAGRAM BLOCK ---
	public class LabelPictureBlock : TaskBlockBase
	{
		public string DiagramImagePath { get; set; } = string.Empty;
		public List<string> WordBank { get; set; } = new();
		public int PointerCount { get; set; } = 4;

		public LabelPictureBlock()
		{
			TaskType = "labelPicture";
			InstructionText = "Label the diagram using words from the box:";
		}
	}

	// --- TYPE 9: WORD UNSCRAMBLE BLOCK ---
	public class ScrambledWordItem
	{
		public string OriginalWord { get; set; } = string.Empty; // ex: "father"
		public string ScrambledText { get; set; } = string.Empty; // ex: "a-t-h-f-e-r"
	}

	public class WordUnscrambleBlock : TaskBlockBase
	{
		public List<ScrambledWordItem> ScrambledWords { get; set; } = new();

		public WordUnscrambleBlock()
		{
			TaskType = "wordUnscramble";
			InstructionText = "Unscramble the letters to write the correct words:";
		}
	}

	// --- TYPE 10: WORD SEARCH GRID BLOCK ---
	public class WordSearchBlock : TaskBlockBase
	{
		public int GridSize { get; set; } = 8;
		public List<string> TargetWords { get; set; } = new();

		// Propriété GridMatrix utilisée par le générateur PDF
		[NotMapped]
		public char[,] GridMatrix { get; set; } = new char[8, 8];

		public WordSearchBlock()
		{
			TaskType = "wordSearch";
			InstructionText = "Find and circle the hidden words in the grid:";
			InitializeEmptyGrid();
		}

		private void InitializeEmptyGrid()
		{
			GridMatrix = new char[GridSize, GridSize];
			Random rand = new Random();
			for (int r = 0; r < GridSize; r++)
			{
				for (int c = 0; c < GridSize; c++)
				{
					GridMatrix[r, c] = (char)('A' + rand.Next(0, 26));
				}
			}
		}
	}

	// --- TYPE 11: SENTENCE BUILDER / JUMBLE BLOCK ---
	public class JumbledSentenceItem
	{
		public string JumbledText { get; set; } = string.Empty; // ex: "[is] [my] [This] [father] ."
		public string CorrectSentence { get; set; } = string.Empty;
	}

	public class SentenceJumbleBlock : TaskBlockBase
	{
		public List<JumbledSentenceItem> JumbledSentences { get; set; } = new();

		public SentenceJumbleBlock()
		{
			TaskType = "sentenceJumble";
			InstructionText = "Reorder the words to form correct sentences:";
		}
	}
}
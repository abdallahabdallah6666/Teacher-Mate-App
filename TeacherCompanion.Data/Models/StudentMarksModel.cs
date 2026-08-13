using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeacherCompanion.Models
{
	public class StudentMarks
	{
		// Composite Primary Key configuration can be done via Fluent API in your DbContext
		public int PupilID { get; set; }
		public int Semester { get; set; } // 1, 2, or 3

		[Column(TypeName = "varchar(20)")]
		public string AcademicYear { get; set; } = string.Empty; // e.g., "2026-2027"

		// Continuous Evaluation (Using float/double or decimal for marks)
		public double? ReadingAndSongsMark { get; set; }
		public double? WrittenExpressionMark { get; set; }
		public double? OralInteractionMark { get; set; }

		// Exams
		public double? ExamMark { get; set; }

		// Criteria Dropdowns (Stored as strings "A", "B", "C", "D")
		[Column(TypeName = "char(1)")]
		public string SelectedParticipationGrade { get; set; } = string.Empty;

		[Column(TypeName = "char(1)")]
		public string SelectedAttendanceGrade { get; set; }= string.Empty;

		[Column(TypeName = "char(1)")]
		public string SelectedEffortGrade { get; set; } = string.Empty;

		[Column(TypeName = "char(1)")]
		public string SelectedHomeworkGrade { get; set; } = string.Empty;

		[Column(TypeName = "char(1)")]
		public string SelectedBehaviorGrade { get; set; } = string.Empty;

		[Column(TypeName = "char(1)")]
		public string SelectedRespectGrade { get; set; } = string.Empty;
	}
}
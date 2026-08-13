using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeacherCompanion.Models
{
	public class FinalScheduleSlot
	{
		[Key]
		public int Id { get; set; }

		// Maps perfectly to your Classroom model's primary key
		[Required]
		public int ClassroomId { get; set; }

		[ForeignKey(nameof(ClassroomId))]
		public virtual Classroom? Classroom { get; set; }

		// Restricts session day tracking (Sunday to Thursday in logic)
		[Required]
		public DayOfWeek Day { get; set; }

		// Exact timeline bounds
		[Required]
		public TimeSpan StartTime { get; set; } // e.g., 08:00:00

		[Required]
		public TimeSpan EndTime { get; set; }   // Auto-calculated when creating (e.g., 09:00:00)
	}
}
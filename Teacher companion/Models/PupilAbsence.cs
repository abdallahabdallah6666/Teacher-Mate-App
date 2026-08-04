using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teacher_companion.Models
{
	[Table("PupilAbsences")]
	public class PupilAbsence
	{
		[Key]
		[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
		public int AbsenceID { get; set; }

		[Required]
		public int PupilId { get; set; }

		[Required]
		[DataType(DataType.Date)]
		public DateTime AbsenceDate { get; set; }

		[Required]
		public bool IsPresent { get; set; }

		public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

		// FIX: Removed the [ForeignKey] attribute from here to avoid duplication
		public virtual PupilModel Pupil { get; set; } = null!;
	}
}
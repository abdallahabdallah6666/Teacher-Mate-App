using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teacher_companion.Models;

[Table("SeatingAssignments")]
public class SeatingAssignment
{
	[Key]
	[DatabaseGenerated(DatabaseGeneratedOption.None)]
	public int PupilId { get; set; } // Primary Key (One pupil can only have one desk) [cite: 154]

	[Required]
	public int DeskId { get; set; } // Foreign Key pointing directly to a specific ClassroomDesk record [cite: 155]

	[Required]
	[StringLength(20)]
	public string AcademicYear { get; set; } = string.Empty; // For historical records tracking year-by-year [cite: 155, 156]
}
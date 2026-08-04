using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teacher_companion.Models;

[Table("ClassroomDesks")]
public class ClassroomDesk
{
	[Key]
	[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
	public int DeskId { get; set; } // Unique primary identity key for every single desk [cite: 145, 146]

	[Required]
	public int ClassroomId { get; set; } // Which room does it belong to? [cite: 146]

	[Required]
	public int RowIndex { get; set; } // Vertical coordinate in the UI layout [cite: 147]

	[Required]
	public int ColumnIndex { get; set; } // Horizontal coordinate in the UI layout [cite: 147]

	[Required]
	public int TableSide { get; set; } // 0 = Left Desk, 1 = Right Desk of that double-table [cite: 149]
}
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeacherCompanion.Data.Models
{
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
}

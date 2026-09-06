using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeacherCompanion.Models
{
    [Table("ClassroomDesks")]
    public class ClassroomDesk
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DeskId { get; set; } // Unique primary identity key for every single desk

        [Required]
        public int ClassroomId { get; set; } // Which room does it belong to?

        [Required]
        public int RowIndex { get; set; } // Vertical coordinate in the UI layout

        [Required]
        public int ColumnIndex { get; set; } // Horizontal coordinate in the UI layout

        [Required]
        public int TableSide { get; set; } // 0 = Left Desk, 1 = Right Desk of that double-table
    }

    [Table("SeatingAssignments")]
    public class SeatingAssignment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int PupilId { get; set; } // Primary Key (One pupil can only have one desk)

        [Required]
        public int DeskId { get; set; } // Foreign Key pointing directly to a specific ClassroomDesk record

        [Required]
        [StringLength(20)]
        public string AcademicYear { get; set; } = string.Empty; // For historical records tracking year-by-year
    }
}

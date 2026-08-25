using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TeacherCompanion.Models
{
    [Table("StudentMarks")]
    public class StudentMarks
    {
        [Key]
        [Column(Order = 0)]
        public int PupilID { get; set; }

        [Key]
        [Column(Order = 1)]
        [Range(1, 3, ErrorMessage = "Semester must be between 1 and 3.")]
        public int Semester { get; set; }

        [Required]
        [MaxLength(20)]
        [Column(TypeName = "varchar(20)")]
        public string AcademicYear { get; set; } = string.Empty;

        // Continuous Evaluation Marks (0 to 10 scale)
        [Range(0.0, 10.0, ErrorMessage = "Reading and Songs mark must be between 0 and 10.")]
        public double? ReadingAndSongsMark { get; set; }

        [Range(0.0, 10.0, ErrorMessage = "Written Expression mark must be between 0 and 10.")]
        public double? WrittenExpressionMark { get; set; }

        [Range(0.0, 10.0, ErrorMessage = "Oral Interaction mark must be between 0 and 10.")]
        public double? OralInteractionMark { get; set; }

        // Exam Mark (0 to 10 scale)
        [Range(0.0, 10.0, ErrorMessage = "Exam mark must be between 0 and 10.")]
        public double? ExamMark { get; set; }

        // Selected Observation / Remarks
        [MaxLength(255)]
        public string? SelectedObservation { get; set; }
    }
}
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

[Table("SchoolBooks")]
public class SchoolBookModel
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    // e.g., "3AP", "4AP", "5AP", or "Custom"
    [Required]
    public string GradeLevel { get; set; } = string.Empty;

    // Absolute or relative local path to the PDF file
    [Required]
    public string FilePath { get; set; } = string.Empty;

    // True for bundled official books, false for user-imported books
    public bool IsBundled { get; set; } = false;

    // To remember the teacher's last read position
    public int LastPageRead { get; set; } = 1;

    public DateTime DateAdded { get; set; } = DateTime.UtcNow;
}
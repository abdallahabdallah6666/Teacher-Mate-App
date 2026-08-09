using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace TeacherCompanion.Models
{
    public enum MediaType
    {
        Image,
        Audio
    }

    /// <summary>
    /// Represents visual (images) and auditory (audio clips) assets linked to a syllabus section.
    /// </summary>
    public class MediaSupportModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string FilePath { get; set; } = string.Empty; // e.g., "Assets/Images/pen.png"

        public MediaType Type { get; set; }

        public string TargetWord { get; set; } = string.Empty; // e.g., "pen"
        public string TargetLetterOrSound { get; set; } = string.Empty; // e.g., "p" or "/p/"

        // Foreign Key tracking back to Section Parent
        public int SectionModelId { get; set; }

        // Inverse navigation property back to Section Parent
        [ForeignKey(nameof(SectionModelId))]
        [JsonIgnore]
        public virtual SectionModel? Section { get; set; }
    }

    /// <summary>
    /// Represents offline dictionary words used for games, spelling, and text lookup.
    /// </summary>
    public class WordDictionaryModel
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Word { get; set; } = string.Empty; // e.g., "pencil"

        public string Category { get; set; } = string.Empty; // e.g., "School Supplies", "Family", "Animals"
        public string PhonicSound { get; set; } = string.Empty; // e.g., "/p/"

        [Required]
        public string Level { get; set; } = "3AP"; // e.g., "3AP", "4AP", "5AP"

        // Optional Foreign Key to link a word directly to a Section
        public int? SectionModelId { get; set; }

        [ForeignKey(nameof(SectionModelId))]
        [JsonIgnore]
        public virtual SectionModel? Section { get; set; }
    }
}
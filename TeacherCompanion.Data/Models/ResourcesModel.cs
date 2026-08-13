using Avalonia.Media.Imaging;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using TeacherCompanion.Models;

namespace TeacherCompanion.Data.Models
{
    public enum MediaType
    {
        Image,
        Audio
    }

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

    [Table("LessonResources")]
    public class LessonResource
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public ResourceType Type { get; set; }

        /// <summary>
        /// Stores relative path in DB (e.g. "Assets/Audios/3AP_Seq1_Song.mp3")
        /// </summary>
        [Required]
        [MaxLength(500)]
        public string ResourcePath { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Title { get; set; }

        // Foreign Key tracking back directly to the Session Primary Key ID
        [Required]
        public int SessionModelId { get; set; }

        // Inverse navigation property back to Session Parent
        [ForeignKey(nameof(SessionModelId))]
        [JsonIgnore]
        public virtual SessionModel? Session { get; set; }

        /// <summary>
        /// Ignored by EF Core / Database. Dynamically resolves the absolute system path.
        /// </summary>
        [NotMapped]
        public string FullPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ResourcePath);

        /// <summary>
        /// Ignored by EF Core / Database. Decodes the image bitmap dynamically for UI thumbnail rendering.
        /// </summary>
        [NotMapped]
        public Bitmap? ImageBitmap
        {
            get
            {
                if (!string.IsNullOrEmpty(FullPath) && File.Exists(FullPath))
                {
                    try
                    {
                        return new Bitmap(FullPath);
                    }
                    catch
                    {
                        return null;
                    }
                }
                return null;
            }
        }
    }
}

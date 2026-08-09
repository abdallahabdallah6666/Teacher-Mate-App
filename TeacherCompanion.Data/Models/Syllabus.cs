using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using System.Collections.ObjectModel;


namespace TeacherCompanion.Models
{
    public partial class SessionModel
    {
        [Key]
        public int Id { get; set; }

        public string SessionTypeName { get; set; } = string.Empty;
        public string SectionTitle { get; set; } = string.Empty;

        // Foreign Key tracking back to Section Parent
        public int SectionModelId { get; set; }

        // Inverse navigation property back to Section Parent
        [ForeignKey(nameof(SectionModelId))]
        [JsonIgnore]
        public virtual SectionModel? Section { get; set; }
    }

    public class SectionModel
    {
        [Key]
        public int Id { get; set; }

        public string SectionTitle { get; set; } = string.Empty;

        // Foreign Key tracking back to Sequence Parent
        public int SequenceModelId { get; set; }

        // Inverse navigation property back to Sequence Parent
        [ForeignKey(nameof(SequenceModelId))]
        [JsonIgnore]
        public virtual SequenceModel? Sequence { get; set; }

        // Navigation property to child Sessions
        public virtual ObservableCollection<SessionModel> Sessions { get; set; } = new();
    }

    public class SequenceModel
    {
        [Key]
        public int Id { get; set; }

        // Allows filtering syllabus data by grade/level (e.g., "3AP", "4AP", "5AP")
        [Required]
        public string Level { get; set; } = "3AP";

        public int SequenceIndex { get; set; }
        public string SequenceTitle { get; set; } = string.Empty;

        // Navigation property to child Sections
        public virtual ObservableCollection<SectionModel> Sections { get; set; } = new();

        public string SequenceIdText => $"Sequence {SequenceIndex + 1:D2}";
    }
}
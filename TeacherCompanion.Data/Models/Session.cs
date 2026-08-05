using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace TeacherCompanion.Models
{
	// The "partial" keyword allows us to extend this class in the UI project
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
}

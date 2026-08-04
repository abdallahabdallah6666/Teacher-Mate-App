using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Teacher_companion.Models
{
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
}
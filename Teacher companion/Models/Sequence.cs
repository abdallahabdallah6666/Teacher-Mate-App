using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace Teacher_companion.Models
{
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
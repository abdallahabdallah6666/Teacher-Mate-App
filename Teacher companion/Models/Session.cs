using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Teacher_companion.ViewModels;

namespace Teacher_companion.Models
{
	public class SessionModel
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

		// UI-exclusive properties ignored by Entity Framework migrations
		[NotMapped]
		public PlanningCellCard SundayCard { get; set; } = new();

		[NotMapped]
		public PlanningCellCard MondayCard { get; set; } = new();

		[NotMapped]
		public PlanningCellCard TuesdayCard { get; set; } = new();

		[NotMapped]
		public PlanningCellCard WednesdayCard { get; set; } = new();

		[NotMapped]
		public PlanningCellCard ThursdayCard { get; set; } = new();
	}
}
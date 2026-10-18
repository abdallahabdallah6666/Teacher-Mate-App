using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TeacherCompanion.Models
{
	public partial class TeachingCardModel : ObservableObject
	{
		[Key]
		public int Id { get; set; }

		// Foreign key linking to Session
		public int SessionModelId { get; set; }

		[ForeignKey(nameof(SessionModelId))]
		public virtual SessionModel? Session { get; set; }

		// Card Identification Metadata
		[ObservableProperty]
		private string _cardTitle = "Card Version 1";

		[ObservableProperty]
		private bool _isActiveCard = false;

		[ObservableProperty]
		private string _htmlContent = string.Empty;

		// Cached silent PDF file path (nullable)
		[ObservableProperty]
		private string? _path;
	}
}
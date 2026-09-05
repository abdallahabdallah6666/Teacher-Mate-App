using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TeacherCompanion.Models
{
	public enum ExamLayoutMode
	{
		Portrait,
		Landscape
	}

	public partial class ExamModel : ObservableObject
	{
		[Key]
		public int Id { get; set; }

		// Foreign key linking to Session
		public int SessionModelId { get; set; }

		[ForeignKey(nameof(SessionModelId))]
		public virtual SessionModel? Session { get; set; }

		[ObservableProperty]
		private int _trimNumber = 1;

		// Worksheet Identification Metadata
		[ObservableProperty]
		private string _examTitle = "Exam Version 1";

		[ObservableProperty]
		private bool _isActiveExam = false;

		[ObservableProperty]
		private ExamLayoutMode _layoutMode = ExamLayoutMode.Portrait;

		[ObservableProperty]
		private string _htmlContent = string.Empty;
	}
}
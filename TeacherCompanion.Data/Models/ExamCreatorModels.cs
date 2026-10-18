using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TeacherCompanion.Models
{
	public partial class ExamModel : ObservableObject
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public int ClassroomId { get; set; }

		public Classroom? Classroom { get; set; }

		[ObservableProperty]
		private string _examTerm = "First";

		[ObservableProperty]
		private string _examTitle = "Exam Version 1";

		[ObservableProperty]
		private bool _isActiveExam = false;

		[ObservableProperty]
		private string _htmlContent = string.Empty;

		// Cached silent PDF file path (nullable)
		[ObservableProperty]
		private string? _path;
	}
}
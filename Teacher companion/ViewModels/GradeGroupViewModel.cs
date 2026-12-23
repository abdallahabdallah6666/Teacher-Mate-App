using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class GradeGroupViewModel : ViewModelBase
	{
		public IErrorOverlayService ErrorOverlayService { get; }

		public int GradeId { get; set; }
		public string GradeTitle { get; set; } = string.Empty;
		public ObservableCollection<Classroom> Classrooms { get; } = new();

		[ObservableProperty]
		private bool _canAddMoreClasses = true;

		public GradeGroupViewModel(IErrorOverlayService? errorOverlayService = null)
		{
			ErrorOverlayService = errorOverlayService ?? Services.ErrorOverlayService.Instance;
		}
	}
}
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Teacher_companion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class GradeGroupViewModel : ObservableObject
	{
		public int GradeId { get; set; }
		public string GradeTitle { get; set; } = string.Empty;
		public ObservableCollection<Classroom> Classrooms { get; } = new();

		[ObservableProperty] private bool _canAddMoreClasses = true;
	}
}
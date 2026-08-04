using System;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Teacher_companion.Models
{
	public partial class PupilModel : ObservableObject
	{
		public int Id { get; set; }
		public string FirstName { get; set; } = "";
		public string LastName { get; set; } = "";
		public string Gender { get; set; } = "";
		public DateTime BirthDate { get; set; }
		public int ClassId { get; set; }

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(StatusColor))]
		[property: NotMapped] // <-- FIX: This pushes the NotMapped attribute to the generated public property
		private string _attendanceStatus = "Unmarked";

		[NotMapped]
		public string StatusColor => AttendanceStatus switch
		{
			"Present" => "#10B981", // Emerald Green
			"Absent" => "#F43F5E", // Rose Red
			_ => "#475569"  // Slate Gray (Unmarked)
		};
	}
}

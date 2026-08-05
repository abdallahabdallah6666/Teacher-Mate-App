using System;
using System.ComponentModel.DataAnnotations;

namespace TeacherCompanion.Models
{
	public class AcademicYearSetting
	{
		[Key]
		public int Id { get; set; }
		public DateTime SchoolStartDate { get; set; }
		public DateTime SchoolEndDate { get; set; }
		public bool IsActive { get; set; }
	}
}
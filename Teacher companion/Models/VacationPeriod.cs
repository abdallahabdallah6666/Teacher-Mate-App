using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teacher_companion.Models
{
	public class VacationPeriod
	{
		[Key]
		public int Id { get; set; }
		public string Name { get; set; } = "New Break";
		public DateTime StartDate { get; set; }
		public DateTime EndDate { get; set; }

		public int AcademicYearSettingId { get; set; }

		// UI Proxy Properties
		[NotMapped]
		public DateTimeOffset? UiStartDate
		{
			get => new DateTimeOffset(StartDate);
			set => StartDate = value?.DateTime ?? DateTime.Today;
		}

		[NotMapped]
		public DateTimeOffset? UiEndDate
		{
			get => new DateTimeOffset(EndDate);
			set => EndDate = value?.DateTime ?? DateTime.Today;
		}
	}
}
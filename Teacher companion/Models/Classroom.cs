using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teacher_companion.Models
{
	public class Classroom
	{
		public int Id { get; set; }

		public int Grade { get; set; }

		// A - F class name
		public string Name { get; set; } = string.Empty;

		[NotMapped]
		public bool IsPlaceholder { get; set; }

		[NotMapped]
		public int PupilCount { get; set; }

		// Add this property right here for your selection logic:
		[NotMapped]
		public bool IsSelected { get; set; }

		// Navigation property
		public ICollection<PupilModel> Pupils { get; set; } = new HashSet<PupilModel>();
	}
}
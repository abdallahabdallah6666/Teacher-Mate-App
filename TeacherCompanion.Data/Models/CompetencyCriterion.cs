using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeacherCompanion.Models
{
	public class CompetencyCriterion
	{
		[Key]
		public int Id { get; set; }
		public string Category { get; set; } = string.Empty; // e.g., "Reading", "Oral Interaction"
		public string Name { get; set; }= string.Empty;     // e.g., "Accuracy", "Fluency"
		public int DisplayOrder { get; set; }
	}
}

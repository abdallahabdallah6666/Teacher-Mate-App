using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Teacher_companion.Models
{
	public class CompetencyCriterion
	{
		[Key]
		public int Id { get; set; }
		public string Category { get; set; } // e.g., "Reading", "Oral Interaction"
		public string Name { get; set; }     // e.g., "Accuracy", "Fluency"
		public int DisplayOrder { get; set; }
	}
}

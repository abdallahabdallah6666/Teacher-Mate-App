using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Teacher_companion.Models
{
	public class LessonPlan
	{
		public int Id { get; set; }
		public DateTime LessonDate { get; set; }
		public int ClassroomId { get; set; }
		public int Semester { get; set; }

		// This is the link to the 16 criteria we added
		public List<CompetencyCriterion> AssociatedCriteria { get; set; } = new();
	}
}

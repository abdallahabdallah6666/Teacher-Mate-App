using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeacherCompanion.Models
{
	public class DailyCompetencyTracking
	{
		[Key]
		public int Id { get; set; }

		public int PupilId { get; set; }
		public PupilModel? Pupil { get; set; }

		public int CompetencyCriterionId { get; set; }
		public CompetencyCriterion? CompetencyCriterion { get; set; }

		public DateTime TrackingDate { get; set; }

		// Stores "A", "B", "C", or "D"
		public string SkillLevel  { get; set; } = string.Empty;

		// Used for the Ghost Save / Sync logic
		public DateTime LastUpdated { get; set; }
	}
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TeacherCompanion.Models;

namespace TeacherCompanion.Data.Models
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
        public string SkillLevel { get; set; } = string.Empty;

        // Used for the Ghost Save / Sync logic
        public DateTime LastUpdated { get; set; }
    }

    public class CompetencyCriterion
    {
        [Key]
        public int Id { get; set; }
        public string Category { get; set; } = string.Empty; // e.g., "Reading", "Oral Interaction"
        public string Name { get; set; } = string.Empty;     // e.g., "Accuracy", "Fluency"
        public int DisplayOrder { get; set; }
    }

}

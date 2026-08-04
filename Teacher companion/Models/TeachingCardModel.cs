using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Teacher_companion.Models
{
	public class TeachingCardModel
	{
		[Key]
		public int Id { get; set; }

		// Foreign key linking to Session
		public int SessionModelId { get; set; }

		[ForeignKey(nameof(SessionModelId))]
		public virtual SessionModel? Session { get; set; }

		// Card Identification Metadata
		public string CardTitle { get; set; } = "Card Version 1";
		public bool IsActiveCard { get; set; } = false;

		// Part 2: Objectives & Framework
		public string Domains { get; set; } = string.Empty;
		public string TargetCompetence { get; set; } = string.Empty;
		public string SessionObjective { get; set; } = string.Empty;
		public string SubsidiaryObjective { get; set; } = string.Empty;
		public string AnticipatedProblems { get; set; } = string.Empty;
		public string Solutions { get; set; } = string.Empty;
		public string Materials { get; set; } = string.Empty;

		// Cross-Curricular Competences
		public string IntellectualCompetency { get; set; } = string.Empty;
		public string MethodologicalCompetency { get; set; } = string.Empty;
		public string CommunicativeCompetency { get; set; } = string.Empty;
		public string PersonalSocialCompetency { get; set; } = string.Empty;

		// Part 3: 45-Minute Procedure Steps (Warmer)
		public string WarmerTiming { get; set; } = "10 mn";
		public string WarmerActivities { get; set; } = string.Empty;
		public string WarmerInteraction { get; set; } = "T-L";

		// Install Resources
		public string InstallTiming { get; set; } = "25 mn";
		public string InstallActivities { get; set; } = string.Empty;
		public string InstallInteraction { get; set; } = "T-L / L-L";

		// Assessment
		public string AssessmentTiming { get; set; } = "10 mn";
		public string AssessmentActivities { get; set; } = string.Empty;
		public string AssessmentInteraction { get; set; } = "T-L";
	}
}
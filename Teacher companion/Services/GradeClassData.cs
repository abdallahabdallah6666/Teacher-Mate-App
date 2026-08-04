namespace Teacher_companion.Services
{
	public class GradeClassData
	{
		// Holds the unique database primary key of the selected classroom
		public int SelectedClassroomId { get; set; }

		// Holds the selected Grade string (e.g., "3AP", "4AP", "5AP")
		public string? SelectedGrade { get; set; }

		// Optional: Helpful if you want to display "Grade 3 - Class A" at the top of your header
		public string? FullClassroomDisplayLabel { get; set; }
	}
}
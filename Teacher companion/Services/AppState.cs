public static class AppState
{
	public static int SelectedClassroomId { get; set; }

	// Add this line to track the active Tab index (0 = 3AP, 1 = 4AP, 2 = 5AP)
	public static int SelectedGradeTabIndex { get; set; } = 0;
}
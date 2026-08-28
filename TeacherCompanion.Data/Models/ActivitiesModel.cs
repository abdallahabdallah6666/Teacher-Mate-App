using System;

namespace TeacherCompanion.Models;

[Flags]
public enum ActivityCompetencies
{
    None = 0,
    OralProductionInteraction = 1 << 0, // 1
    ListeningComprehension = 1 << 1, // 2
    ReadingComprehension = 1 << 2, // 4
    WrittenProduction = 1 << 3  // 8
}

public class Activity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty; // Brief summary for card

    // Content for full-screen overlay
    public string MaterialsNeeded { get; set; } = string.Empty;
    public string FullExplanation { get; set; } = string.Empty;
    public string? SvgIcon { get; set; }

    // Single-choice attributes
    public string Timing { get; set; } = string.Empty;   // "Warm-up", "Mid-session", "Conclusion"
    public string TaskType { get; set; } = string.Empty; // "Individual", "Collaborative"
    public int GradeLevel { get; set; }                  // 3, 4, or 5

    // Multi-select competencies bitmask column in SQLite
    public ActivityCompetencies Competencies { get; set; }

    // Group Scoreboard Trigger
    public bool IsGroupGame { get; set; }
}
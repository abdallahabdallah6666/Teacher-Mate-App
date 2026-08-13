
    public class Activity
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Description { get; set; }

            // Single choice attributes (Stored as strings or enums)
            public string Timing { get; set; } // e.g., "Warm-up", "Mid-session", "Conclusion"
            public string TaskType { get; set; } // e.g., "Individual", "Collaborative"

            // Grade context from your previous view
            public int GradeLevel { get; set; } // e.g., 3, 4, or 5

            /// <summary>
            /// Key stored in SQLite database to determine which dynamic modal UserControl to load.
            /// Examples: "FlashcardModal", "RoleplayModal", "ListeningModal", "Default"
            /// </summary>
            public string ModalType { get; set; } = "Default";

            // A task can have MULTIPLE competencies
            public ICollection<ActivityCompetency> ActivityCompetencies { get; set; } = new List<ActivityCompetency>();
        }

    public class Competency
    {
        public int Id { get; set; }
        public string Name { get; set; } // e.g., "Oral Production", "Listening Comprehension"

        public ICollection<ActivityCompetency> ActivityCompetencies { get; set; } = new List<ActivityCompetency>();
    }

    public class ActivityCompetency
    {
        public int ActivityId { get; set; }
        public Activity Activity { get; set; }

        public int CompetencyId { get; set; }
        public Competency Competency { get; set; }
    }


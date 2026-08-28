using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO; // Added for Path and Directory
using System.Linq;
using System.Runtime.CompilerServices; // Added for [CallerFilePath]
using TeacherCompanion.Models;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.Data
{
    public class AppDbContext : DbContext
    {
        #region Tables declaration

        #region Configuration Settings DbSets

        public DbSet<AccountSettingsModel> AccountSettings { get; set; } = null!;
        public DbSet<GeneralSettingsModel> GeneralSettings { get; set; } = null!;
        public DbSet<SecuritySettingsModel> SecuritySettings { get; set; } = null!;
        public DbSet<AcademicYearSetting> AcademicYearSettings { get; set; } = null!;
        public DbSet<VacationPeriod> VacationPeriods { get; set; } = null!;
        public DbSet<StorageSettingsModel> StorageSettings { get; set; } = null!;
        #endregion

        #region Data Management Domain DbSets

        public DbSet<Classroom> Classrooms { get; set; } = null!;
        public DbSet<PupilModel> Pupils { get; set; } = null!;
        public DbSet<SequenceModel> Sequences { get; set; } = null!;
        public DbSet<SectionModel> Sections { get; set; } = null!;
        public DbSet<SessionModel> Sessions { get; set; } = null!;
        public DbSet<LessonResource> LessonResources { get; set; } = null!;

        #endregion

        public DbSet<NoteItem> Notes { get; set; } = null!;
        public DbSet<SchoolBookModel> SchoolBooks => Set<SchoolBookModel>();
        public DbSet<MediaSupportModel> MediaSupports { get; set; }
        public DbSet<WordDictionaryModel> WordDictionaries { get; set; }
        public DbSet<Activity> Activities { get; set; }
        public DbSet<ExamDraftEntity> ExamDrafts { get; set; }
        public DbSet<WorksheetModel> Worksheets { get; set; }
        public DbSet<TeachingCardModel> TeachingCards { get; set; }
        public DbSet<LessonPlan> lessonPlans { get; set; }
        public DbSet<CompetencyCriterion> CompetencyCriteria { get; set; }
        public DbSet<DailyCompetencyTracking> DailyCompetencyTracking { get; set; }
        public DbSet<FinalScheduleSlot> ScheduleSlots { get; set; }
        public DbSet<PupilAbsence> PupilAbsences { get; set; }
        public DbSet<StudentMarks> StudentMarks { get; set; }
        public DbSet<ClassroomDesk> ClassroomDesks { get; set; }
        public DbSet<SeatingAssignment> SeatingAssignments { get; set; }

        #endregion

        public AppDbContext() { }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string dbPath = GetDatabasePath();
                optionsBuilder.UseSqlite($"Data Source={dbPath}");
            }
        }

        private static string GetDatabasePath()
        {
#if DEBUG
            // 1. Get current folder of this source file
            string currentSourceDir = GetSourceDirectory();

            // 2. Step up to project root if this file is inside 'Data' or 'DataBase' subfolders
            DirectoryInfo? dirInfo = new DirectoryInfo(currentSourceDir);
            if (dirInfo.Name.Equals("Data", StringComparison.OrdinalIgnoreCase) ||
                dirInfo.Name.Equals("DataBase", StringComparison.OrdinalIgnoreCase))
            {
                dirInfo = dirInfo.Parent;
            }

            string projectRootDir = dirInfo?.FullName ?? currentSourceDir;

            // 3. Connect directly to 'DataBase\mydatabase.db' in your source project folder
            string dataBaseFolder = Path.Combine(projectRootDir, "DataBase");
            Directory.CreateDirectory(dataBaseFolder);

            return Path.Combine(dataBaseFolder, "mydatabase.db");
#else
			// Production Mode: Stores safely in C:\Users\<User>\AppData\Local\TeacherCompanion
			string appDataFolder = Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"TeacherCompanion"
			);

			Directory.CreateDirectory(appDataFolder);
			return Path.Combine(appDataFolder, "mydatabase.db");
#endif
        }

        // Captures the exact folder path of this source code file on your machine at compile time
        private static string GetSourceDirectory([CallerFilePath] string path = "")
        {
            return Path.GetDirectoryName(path) ?? AppDomain.CurrentDomain.BaseDirectory;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<GeneralSettingsModel>().HasData(new GeneralSettingsModel
            {
                Id = 1,
                Language = AppLanguage.English,
                Theme = AppTheme.System,
                ColorStyle = ColorStyle.Blue,
                MasterAudioVolume = 80,
                Resolution = AppResolution.Res_1920x1080
            });

            #region Activity Configuration and Seeding

            modelBuilder.Entity<Activity>().HasData(
                new Activity
                {
                    Id = 1,
                    Title = "Where is the Sound?",
                    Description = "Teacher plays audio or makes a sound from a corner. Pupils listen and identify or point to the origin location.",
                    MaterialsNeeded = "Audio player, bell, or sound producer.",
                    FullExplanation = "1. Have students close their eyes.\n2. Move to a corner of the classroom and produce a target sound or phonics word.\n3. Ask students to point to where the sound came from and repeat the sound in English.",
                    SvgIcon = null,
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.OralProductionInteraction,
                    IsGroupGame = false
                },
                new Activity
                {
                    Id = 2,
                    Title = "Fly Swatter Board Race",
                    Description = "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.",
                    MaterialsNeeded = "2 Fly swatters, vocabulary flashcards, magnet pins.",
                    FullExplanation = "1. Place flashcards spread out on the board.\n2. Split class into Team A and Team B.\n3. Call out a word or sentence. First player to swat the matching card scores a point.",
                    SvgIcon = null,
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.ReadingComprehension,
                    IsGroupGame = true
                }
            );

            #endregion

            // Seed default official textbooks for 3AP, 4AP, and 5AP
            modelBuilder.Entity<SchoolBookModel>().HasData(
                new SchoolBookModel
                {
                    Id = 1,
                    Title = "English 3AP Textbook",
                    GradeLevel = "3AP",
                    FilePath = "assets\\books\\3ap.pdf",
                    IsBundled = true,
                    LastPageRead = 1
                },
                new SchoolBookModel
                {
                    Id = 2,
                    Title = "English 4AP Textbook",
                    GradeLevel = "4AP",
                    FilePath = "assets\\books\\4ap.pdf",
                    IsBundled = true,
                    LastPageRead = 1
                },
                new SchoolBookModel
                {
                    Id = 3,
                    Title = "English 5AP Textbook",
                    GradeLevel = "5AP",
                    FilePath = "assets\\books\\5ap.pdf",
                    IsBundled = true,
                    LastPageRead = 1
                }
            );

            // Configure MediaSupportModel relationship with SectionModel
            modelBuilder.Entity<MediaSupportModel>()
                .HasOne(m => m.Section)
                .WithMany()
                .HasForeignKey(m => m.SectionModelId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure WordDictionaryModel relationship with SectionModel
            modelBuilder.Entity<WordDictionaryModel>()
                .HasOne(w => w.Section)
                .WithMany()
                .HasForeignKey(w => w.SectionModelId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // Indexing for faster offline query performance during activities
            modelBuilder.Entity<MediaSupportModel>()
                .HasIndex(m => m.SectionModelId);

            modelBuilder.Entity<WordDictionaryModel>()
                .HasIndex(w => w.Level);

            modelBuilder.Entity<WordDictionaryModel>()
                .HasIndex(w => w.SectionModelId);

            // Composite index for fast filtering by Class, Grade, and Trimester in the Drafts Library
            modelBuilder.Entity<ExamDraftEntity>()
                .HasIndex(d => new { d.SelectedClassroomId, d.Grade, d.Trimester });

            // Explicitly configure Sequence -> Section relationship
            modelBuilder.Entity<SectionModel>()
                .HasOne(sec => sec.Sequence)
                .WithMany(seq => seq.Sections)
                .HasForeignKey(sec => sec.SequenceModelId)
                .OnDelete(DeleteBehavior.Cascade);

            // Explicitly configure Section -> Session relationship
            modelBuilder.Entity<SessionModel>()
                .HasOne(sess => sess.Section)
                .WithMany(sec => sec.Sessions)
                .HasForeignKey(sess => sess.SectionModelId)
                .OnDelete(DeleteBehavior.Cascade);

            // 1. Absence Tracking Guardrails
            modelBuilder.Entity<PupilAbsence>()
                .HasIndex(a => new { a.PupilId, a.AbsenceDate })
                .IsUnique();

            modelBuilder.Entity<PupilAbsence>()
                .HasOne(a => a.Pupil)
                .WithMany()
                .HasForeignKey(a => a.PupilId)
                .OnDelete(DeleteBehavior.Cascade);

            // 2. Student Evaluation Marks Configurations
            modelBuilder.Entity<StudentMarks>()
                .HasKey(m => new { m.PupilID, m.Semester, m.AcademicYear });

            modelBuilder.Entity<StudentMarks>()
                .HasOne<PupilModel>()
                .WithMany()
                .HasForeignKey(m => m.PupilID)
                .OnDelete(DeleteBehavior.Cascade);

            // ==========================================================
            // 3. SEATING PLAN CONFIGURATIONS
            // ==========================================================

            modelBuilder.Entity<ClassroomDesk>()
                .HasIndex(d => new { d.ClassroomId, d.RowIndex, d.ColumnIndex, d.TableSide })
                .IsUnique();

            modelBuilder.Entity<ClassroomDesk>()
                .HasOne<Classroom>()
                .WithMany()
                .HasForeignKey(d => d.ClassroomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SeatingAssignment>()
                .HasKey(s => new { s.PupilId, s.AcademicYear });

            modelBuilder.Entity<SeatingAssignment>()
                .HasOne<ClassroomDesk>()
                .WithMany()
                .HasForeignKey(s => s.DeskId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SeatingAssignment>()
                .HasOne<PupilModel>()
                .WithMany()
                .HasForeignKey(s => s.PupilId)
                .OnDelete(DeleteBehavior.Cascade);

            // ==========================================================
            // 4. ANNUAL DISTRIBUTION TREE RELATIONSHIPS
            // ==========================================================

            modelBuilder.Entity<SequenceModel>()
                .HasMany(s => s.Sections)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SectionModel>()
                .HasMany(s => s.Sessions)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);

            // Seed Data Configuration
            modelBuilder.Entity<Classroom>().HasData(
                new Classroom { Id = 1, Grade = 3, Name = "A" },
                new Classroom { Id = 2, Grade = 3, Name = "B" },
                new Classroom { Id = 3, Grade = 4, Name = "A" },
                new Classroom { Id = 4, Grade = 4, Name = "B" },
                new Classroom { Id = 5, Grade = 5, Name = "A" },
                new Classroom { Id = 6, Grade = 5, Name = "B" }
            );

            // ==========================================================
            // 5. COMPETENCY CRITERIA SEEDING
            // ==========================================================

            modelBuilder.Entity<CompetencyCriterion>().HasData(
                // Reading (1-4)
                new CompetencyCriterion { Id = 1, Category = "Reading", Name = "Accuracy", DisplayOrder = 1 },
                new CompetencyCriterion { Id = 2, Category = "Reading", Name = "Fluency", DisplayOrder = 2 },
                new CompetencyCriterion { Id = 3, Category = "Reading", Name = "Intonation", DisplayOrder = 3 },
                new CompetencyCriterion { Id = 4, Category = "Reading", Name = "Decoding", DisplayOrder = 4 },

                // Oral Interaction (5-8)
                new CompetencyCriterion { Id = 5, Category = "Oral Interaction", Name = "Spontaneity", DisplayOrder = 5 },
                new CompetencyCriterion { Id = 6, Category = "Oral Interaction", Name = "Vocabulary Usage", DisplayOrder = 6 },
                new CompetencyCriterion { Id = 7, Category = "Oral Interaction", Name = "Grammatical Accuracy", DisplayOrder = 7 },
                new CompetencyCriterion { Id = 8, Category = "Oral Interaction", Name = "Turn-taking", DisplayOrder = 8 },

                // Oral Comprehension (9-12)
                new CompetencyCriterion { Id = 9, Category = "Oral Comprehension", Name = "Listening for Gist", DisplayOrder = 9 },
                new CompetencyCriterion { Id = 10, Category = "Oral Comprehension", Name = "Identifying Key Details", DisplayOrder = 10 },
                new CompetencyCriterion { Id = 11, Category = "Oral Comprehension", Name = "Following Instructions", DisplayOrder = 11 },
                new CompetencyCriterion { Id = 12, Category = "Oral Comprehension", Name = "Inferencing Meaning", DisplayOrder = 12 },

                // Written Expression (13-16)
                new CompetencyCriterion { Id = 13, Category = "Written Expression", Name = "Handwriting/Neatness", DisplayOrder = 13 },
                new CompetencyCriterion { Id = 14, Category = "Written Expression", Name = "Spelling & Punctuation", DisplayOrder = 14 },
                new CompetencyCriterion { Id = 15, Category = "Written Expression", Name = "Sentence Structure", DisplayOrder = 15 },
                new CompetencyCriterion { Id = 16, Category = "Written Expression", Name = "Content Relevance", DisplayOrder = 16 }
            );
        }

        public List<string> GetAllGrades()
        {
            using var db = new AppDbContext();

            return db.Classrooms
                .Select(c => c.Grade)
                .Distinct()
                .OrderBy(g => g)
                .AsEnumerable()
                .Select(g => $"Grade {g}")
                .ToList();
        }

        public List<string> GetClassesByGrade(string gradeDisplayString)
        {
            if (string.IsNullOrWhiteSpace(gradeDisplayString))
                return new List<string>();

            // 1. Fresh DbContext instance prevents ObjectDisposedException
            using var db = new AppDbContext();

            // 2. Extract digits only ("Grade 3AP" or "Grade 3" -> "3")
            string digitPart = new string(gradeDisplayString.Where(char.IsDigit).ToArray());

            if (int.TryParse(digitPart, out int targetGrade))
            {
                return db.Classrooms
                    .Where(c => c.Grade == targetGrade)
                    .Select(c => c.Name)
                    .OrderBy(n => n)
                    .ToList();
            }

            return new List<string>();
        }
    }
}
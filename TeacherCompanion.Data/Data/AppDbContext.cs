using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using TeacherCompanion.Models.Exam;
using TeacherCompanion.Models;

namespace Teacher_companion.Data
{
	public class AppDbContext : DbContext
	{
        public DbSet<Activity> Activities { get; set; }
        public DbSet<Competency> Competencies { get; set; }
        public DbSet<ActivityCompetency> ActivityCompetencies { get; set; }
        public DbSet<ExamDraftEntity> ExamDrafts { get; set; }
		public DbSet<WorksheetModel> Worksheets { get; set; }
		public DbSet<TeachingCardModel> TeachingCards { get; set; }
		public DbSet<LessonResource> LessonResources { get; set; }
		public DbSet<SectionModel> Sections { get; set; }
		public DbSet<SequenceModel> Sequences { get; set; }
		public DbSet<SessionModel> Sessions { get; set; }
		public DbSet<LessonPlan> lessonPlans { get; set; }
		public DbSet<CompetencyCriterion> CompetencyCriteria { get; set; }
		public DbSet<DailyCompetencyTracking> DailyCompetencyTracking { get; set; }
		public DbSet<AcademicYearSetting> AcademicYearSettings { get; set; }
		public DbSet<VacationPeriod> VacationPeriods { get; set; }
		public DbSet<Classroom> Classrooms { get; set; }
		public DbSet<FinalScheduleSlot> ScheduleSlots { get; set; }
		public DbSet<PupilModel> Pupils { get; set; }
		public DbSet<PupilAbsence> PupilAbsences { get; set; }
		public DbSet<StudentMarks> StudentMarks { get; set; }

		// Seating Plan Persistence Layout Trackers
		public DbSet<ClassroomDesk> ClassroomDesks { get; set; }
		public DbSet<SeatingAssignment> SeatingAssignments { get; set; }

		public AppDbContext() { }

		public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			if (!optionsBuilder.IsConfigured)
			{
				string baseLinePath = AppDomain.CurrentDomain.BaseDirectory;

				var config = new ConfigurationBuilder()
					.SetBasePath(baseLinePath)
					.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
					.Build();

				optionsBuilder.UseSqlServer(config.GetConnectionString("DefaultConnection"));
			}
		}

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			base.OnModelCreating(modelBuilder);

            #region Activity & Competency Configuration and Seeding

            // 1. Configure Many-to-Many Relationship Composite Key
            modelBuilder.Entity<ActivityCompetency>()
                .HasKey(ac => new { ac.ActivityId, ac.CompetencyId });

            modelBuilder.Entity<ActivityCompetency>()
                .HasOne(ac => ac.Activity)
                .WithMany(a => a.ActivityCompetencies)
                .HasForeignKey(ac => ac.ActivityId);

            modelBuilder.Entity<ActivityCompetency>()
                .HasOne(ac => ac.Competency)
                .WithMany(c => c.ActivityCompetencies)
                .HasForeignKey(ac => ac.CompetencyId);

            // 2. Seed Competencies
            modelBuilder.Entity<Competency>().HasData(
                new Competency { Id = 1, Name = "Oral Production / Interaction" },
                new Competency { Id = 2, Name = "Listening Comprehension" },
                new Competency { Id = 3, Name = "Reading Comprehension" },
                new Competency { Id = 4, Name = "Written Production" }
            );

            // 3. Seed Activities (28 Educational Games mapped across 3AP, 4AP, and 5AP)
            modelBuilder.Entity<Activity>().HasData(
                // ---------------------------------------------------------
                // 1. Listening Competency (CompetencyId = 2)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 1,
                    Title = "أين الصوت؟ (Where is the Sound?)",
                    Description = "Plays a short native pronunciation of a target letter or simple word. Pupils point left or right to match two physical flashcards on the board.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "ListeningModal"
                },
                new Activity
                {
                    Id = 2,
                    Title = "صدى الأصوات (Sound Echo)",
                    Description = "Plays phonics sounds or simple 1-syllable words with a soundwave graphic. The whole class repeats the sound aloud in unison.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "ListeningModal"
                },
                new Activity
                {
                    Id = 3,
                    Title = "إملاء الحروف على اللوحة (Letter Sound Slate Dictation)",
                    Description = "Plays a letter sound or basic word twice with a 10-second timer. Pupils write the letter on their slates and raise them at the chime.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "ListeningModal"
                },
                new Activity
                {
                    Id = 4,
                    Title = "اصطاد الصوت (Catch the Target Sound)",
                    Description = "Plays a sequence of 4 simple words with brief pauses. Pupils clap their hands once only when hearing the target sound.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "ListeningModal"
                },
                new Activity
                {
                    Id = 5,
                    Title = "خمن صوت الحيوان/الشيء (Animal & Object Sound Guess)",
                    Description = "Plays a clear real-world sound effect (animals, objects, nature). Pupils raise hands to name the noun in the target language.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "ListeningModal"
                },

                // ---------------------------------------------------------
                // 2. Oral Competency (CompetencyId = 1)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 6,
                    Title = "عجلة الأسماء والتسمية (Spin & Name Wheel)",
                    Description = "Spins a wheel to select a pupil's name and displays a single picture. The chosen pupil stands and names the object aloud.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "GameTimerModal"
                },
                new Activity
                {
                    Id = 7,
                    Title = "المقعد الساخن بالصور (Picture Hot Seat)",
                    Description = "Displays a target image behind a seated pupil with a 30-second timer. Classmates make physical gestures while the pupil guesses the word.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 5,
                    ModalType = "GameTimerModal"
                },
                new Activity
                {
                    Id = 8,
                    Title = "ماذا يوجد في الصورة؟ (Flash Picture Naming)",
                    Description = "Displays a picture for 2 seconds before hiding it. Pupils raise hands to state the single object or color they saw.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 9,
                    Title = "تقليد الحركات والصوت (Action TPR & Speak)",
                    Description = "Displays an animated action prompt (jump, sleep) with a countdown. The class performs the gesture while shouting the action verb.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "RoleplayModal"
                },
                new Activity
                {
                    Id = 10,
                    Title = "ملخص الصورة الواحدة (1-Picture Lesson Recap)",
                    Description = "Displays the primary lesson image alongside a 30-second timer. Selected pupils point to parts of the picture and state their names.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 5,
                    ModalType = "GameTimerModal"
                },

                // ---------------------------------------------------------
                // 3. Reading Competency (CompetencyId = 3)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 11,
                    Title = "كشف الصورة المخبأة (3x3 Picture Unmask)",
                    Description = "Covers a vocabulary image behind numbered blocks. Pupils read block numbers aloud for the teacher to remove them and reveal the picture.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 12,
                    Title = "بطاقة الحرف والصورة (3D Letter & Image Card)",
                    Description = "Displays a large letter that flips 3D into a corresponding picture card. Pupils read the letter sound aloud before reading the word.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 13,
                    Title = "ربط الكلمة بالصورة (Word-to-Picture Match)",
                    Description = "Displays 3 images and 3 short words. Pupils read a word aloud from their desk and direct the teacher on which picture number to match.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 14,
                    Title = "ابحث عن الحرف الناقص (Find the Missing Letter)",
                    Description = "Displays a word missing its first letter next to a picture prompt. Pupils write the missing letter on their slates and hold them up.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 15,
                    Title = "القراءة السريعة للحروف (Flash Letter Speed Read)",
                    Description = "Automatically slides large letters or sight words across the screen every 3 seconds. The class reads each item in unison.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 5,
                    ModalType = "GameTimerModal"
                },

                // ---------------------------------------------------------
                // 4. Writing Competency (CompetencyId = 4)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 16,
                    Title = "إعادة ترتيب الحروف (3-Letter Unscramble)",
                    Description = "Displays 3 scrambled letter bubbles alongside a picture. Pupils unscramble and write the 3-letter word on their slates within 60 seconds.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 5,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 17,
                    Title = "تتبع الحرف في الهواء ثم اللوحة (Air Write & Slate Write)",
                    Description = "Plays a stroke-by-stroke letter writing animation. Pupils trace the letter in the air before copying it onto their slates.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "RoleplayModal"
                },
                new Activity
                {
                    Id = 18,
                    Title = "كتابة الكلمة البسيطة (Picture-to-Word Slate Writing)",
                    Description = "Displays a learned vocabulary image with a 60-second timer. Pupils write the word on their slates from memory.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 5,
                    ModalType = "FlashcardModal"
                },
                new Activity
                {
                    Id = 19,
                    Title = "سباق كتابة الحرف على السبورة (Board Relay - Letters)",
                    Description = "Displays team scoreboards and letter audio prompts. One representative per team writes the letter on the physical blackboard.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "InteractiveQuizModal"
                },
                new Activity
                {
                    Id = 20,
                    Title = "إتمام الكلمة باللوحة (Complete the Word on Slate)",
                    Description = "Displays a vocabulary word missing its final vowel or consonant. Pupils write the complete word on their slates and verify with a partner.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "GroupProjectModal"
                },

                // ---------------------------------------------------------
                // 5. Review & Evaluation (Mixed Competency Mapping)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 21,
                    Title = "لعبة إكس أو البسيطة (Simple 3x3 Tic-Tac-Toe)",
                    Description = "Renders a 3x3 grid with numbered cells. Tapping a cell reveals a picture; teams state the word orally to claim the mark (X/O).",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "InteractiveQuizModal"
                },
                new Activity
                {
                    Id = 22,
                    Title = "صناديق النقاط المخبأة (Lucky Point Chests)",
                    Description = "Shows 4 animated chests. Teams answer a basic picture prompt, and the teacher opens a chest to award bonus team points.",
                    Timing = "Conclusion",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "InteractiveQuizModal"
                },
                new Activity
                {
                    Id = 23,
                    Title = "سلم النجاح بالنقاط (2-Team Ladder Climber)",
                    Description = "Displays two 4-step ladders. Correct team responses allow the teacher to move that team's mascot one step up toward the trophy.",
                    Timing = "Conclusion",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "InteractiveQuizModal"
                },
                new Activity
                {
                    Id = 24,
                    Title = "فكر وناقش زميلك (30s Think-Pair-Slate)",
                    Description = "Runs a 30-second timer with a picture prompt. Desk neighbors whisper the name, write it on a shared slate, and display it.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 5,
                    ModalType = "GroupProjectModal"
                },
                new Activity
                {
                    Id = 25,
                    Title = "لعبة نعم أم لا (Yes/No Traffic Light)",
                    Description = "Displays a picture with a written word underneath. Pupils raise green cards (YES/Match) or red cards (NO/Mismatch).",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "GameTimerModal"
                },
                new Activity
                {
                    Id = 26,
                    Title = "اختيار الخيار الصحيح (2-Choice Quiz)",
                    Description = "Displays a picture prompt alongside options A and B. Pupils write A or B in large text on their slates and raise them.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "GameTimerModal"
                },
                new Activity
                {
                    Id = 27,
                    Title = "لعبة التمرير الموقوتة (Pass the Ball Review)",
                    Description = "Plays upbeat audio while pupils pass a soft ball down rows. When the music stops on screen, the pupil holding the ball names the projected object.",
                    Timing = "Conclusion",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "GroupProjectModal"
                },
                new Activity
                {
                    Id = 28,
                    Title = "جدار المفردات المصور (Visual Picture Wall)",
                    Description = "Displays a grid of 6 learned vocabulary images. Clicking an image zooms in with native audio pronunciation for whole-class repetition.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "FlashcardModal"
                }
            );

            // 4. Seed Junction Table Mappings (Linking all 28 activities to competencies)
            modelBuilder.Entity<ActivityCompetency>().HasData(
                // Activity 1: أين الصوت؟ (Where is the Sound?) -> Listening, Reading
                new ActivityCompetency { ActivityId = 1, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 1, CompetencyId = 3 },

                // Activity 2: صدى الأصوات (Sound Echo) -> Listening, Oral Production
                new ActivityCompetency { ActivityId = 2, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 2, CompetencyId = 1 },

                // Activity 3: إملاء الحروف على اللوحة (Letter Sound Slate Dictation) -> Listening, Written Production
                new ActivityCompetency { ActivityId = 3, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 3, CompetencyId = 4 },

                // Activity 4: اصطاد الصوت (Catch the Target Sound) -> Listening
                new ActivityCompetency { ActivityId = 4, CompetencyId = 2 },

                // Activity 5: خمن صوت الحيوان/الشيء (Animal & Object Sound Guess) -> Listening, Oral Production
                new ActivityCompetency { ActivityId = 5, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 5, CompetencyId = 1 },

                // Activity 6: عجلة الأسماء والتسمية (Spin & Name Wheel) -> Oral Production
                new ActivityCompetency { ActivityId = 6, CompetencyId = 1 },

                // Activity 7: المقعد الساخن بالصور (Picture Hot Seat) -> Oral Production
                new ActivityCompetency { ActivityId = 7, CompetencyId = 1 },

                // Activity 8: ماذا يوجد في الصورة؟ (Flash Picture Naming) -> Oral Production, Listening
                new ActivityCompetency { ActivityId = 8, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 8, CompetencyId = 2 },

                // Activity 9: تقليد الحركات والصوت (Action TPR & Speak) -> Listening, Oral Production
                new ActivityCompetency { ActivityId = 9, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 9, CompetencyId = 1 },

                // Activity 10: ملخص الصورة الواحدة (1-Picture Lesson Recap) -> Oral Production
                new ActivityCompetency { ActivityId = 10, CompetencyId = 1 },

                // Activity 11: كشف الصورة المخبأة (3x3 Picture Unmask) -> Reading, Oral Production
                new ActivityCompetency { ActivityId = 11, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 11, CompetencyId = 1 },

                // Activity 12: بطاقة الحرف والصورة (3D Letter & Image Card) -> Reading, Oral Production
                new ActivityCompetency { ActivityId = 12, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 12, CompetencyId = 1 },

                // Activity 13: ربط الكلمة بالصورة (Word-to-Picture Match) -> Reading, Oral Production
                new ActivityCompetency { ActivityId = 13, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 13, CompetencyId = 1 },

                // Activity 14: ابحث عن الحرف الناقص (Find the Missing Letter) -> Reading, Written Production
                new ActivityCompetency { ActivityId = 14, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 14, CompetencyId = 4 },

                // Activity 15: القراءة السريعة للحروف (Flash Letter Speed Read) -> Reading
                new ActivityCompetency { ActivityId = 15, CompetencyId = 3 },

                // Activity 16: إعادة ترتيب الحروف (3-Letter Unscramble) -> Reading, Written Production
                new ActivityCompetency { ActivityId = 16, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 16, CompetencyId = 4 },

                // Activity 17: تتبع الحرف في الهواء ثم اللوحة (Air Write & Slate Write) -> Written Production
                new ActivityCompetency { ActivityId = 17, CompetencyId = 4 },

                // Activity 18: كتابة الكلمة البسيطة (Picture-to-Word Slate Writing) -> Written Production
                new ActivityCompetency { ActivityId = 18, CompetencyId = 4 },

                // Activity 19: سباق كتابة الحرف على السبورة (Board Relay - Letters) -> Written Production, Listening
                new ActivityCompetency { ActivityId = 19, CompetencyId = 4 },
                new ActivityCompetency { ActivityId = 19, CompetencyId = 2 },

                // Activity 20: إتمام الكلمة باللوحة (Complete the Word on Slate) -> Reading, Written Production
                new ActivityCompetency { ActivityId = 20, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 20, CompetencyId = 4 },

                // Activity 21: لعبة إكس أو البسيطة (Simple 3x3 Tic-Tac-Toe) -> Oral Production, Reading
                new ActivityCompetency { ActivityId = 21, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 21, CompetencyId = 3 },

                // Activity 22: صناديق النقاط المخبأة (Lucky Point Chests) -> Oral Production, Reading
                new ActivityCompetency { ActivityId = 22, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 22, CompetencyId = 3 },

                // Activity 23: سلم النجاح بالنقاط (2-Team Ladder Climber) -> Oral Production, Reading
                new ActivityCompetency { ActivityId = 23, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 23, CompetencyId = 3 },

                // Activity 24: فكر وناقش زميلك (30s Think-Pair-Slate) -> Oral Production, Written Production
                new ActivityCompetency { ActivityId = 24, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 24, CompetencyId = 4 },

                // Activity 25: لعبة نعم أم لا (Yes/No Traffic Light) -> Reading, Listening
                new ActivityCompetency { ActivityId = 25, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 25, CompetencyId = 2 },

                // Activity 26: اختيار الخيار الصحيح (2-Choice Quiz) -> Reading, Written Production
                new ActivityCompetency { ActivityId = 26, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 26, CompetencyId = 4 },

                // Activity 27: لعبة التمرير الموقوتة (Pass the Ball Review) -> Listening, Oral Production
                new ActivityCompetency { ActivityId = 27, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 27, CompetencyId = 1 },

                // Activity 28: جدار المفردات المصور (Visual Picture Wall) -> Reading, Listening, Oral Production
                new ActivityCompetency { ActivityId = 28, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 28, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 28, CompetencyId = 1 }
            );

            #endregion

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

			// Ensure a physical seat position is unique per row/column coordinate inside a specific classroom
			modelBuilder.Entity<ClassroomDesk>()
				.HasIndex(d => new { d.ClassroomId, d.RowIndex, d.ColumnIndex, d.TableSide })
				.IsUnique();

			// If a classroom asset is wiped out, cascade delete its desks blueprints
			modelBuilder.Entity<ClassroomDesk>()
				.HasOne<Classroom>()
				.WithMany()
				.HasForeignKey(d => d.ClassroomId)
				.OnDelete(DeleteBehavior.Cascade);

			// Configure SeatingAssignments Composite Primary Key (Pupil can only occupy one seat per academic year)
			modelBuilder.Entity<SeatingAssignment>()
				.HasKey(s => new { s.PupilId, s.AcademicYear });

			// Cascade delete structural assignments if the physical desk asset unit or student profile is deleted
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
			// 4. NEW: ANNUAL DISTRIBUTION TREE RELATIONSHIPS
			// ==========================================================

			// Sequence holds a collection of Sections
			modelBuilder.Entity<SequenceModel>()
				.HasMany(s => s.Sections)
				.WithOne()
				.OnDelete(DeleteBehavior.Cascade);

			// Section holds a collection of Sessions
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

		// ==========================================================
		// EF CORE LIVE WIZARD QUERIES
		// ==========================================================

		public List<string> GetAllGrades()
		{
			return Classrooms
				.Select(c => c.Grade)
				.Distinct()
				.OrderBy(g => g)
				.AsEnumerable()
				.Select(g => $"Grade {g}")
				.ToList();
		}

		public List<string> GetClassesByGrade(string gradeDisplayString)
		{
			string numberPart = gradeDisplayString.Replace("Grade ", "").Trim();
			if (int.TryParse(numberPart, out int targetGrade))
			{
				return Classrooms
					.Where(c => c.Grade == targetGrade)
					.Select(c => c.Name)
					.OrderBy(n => n)
					.ToList();
			}

			return new List<string>();
		}
	}
}
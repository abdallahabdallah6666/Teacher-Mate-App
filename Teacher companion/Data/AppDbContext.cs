using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using Teacher_companion.Models;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.Data
{
	public class AppDbContext : DbContext
	{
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
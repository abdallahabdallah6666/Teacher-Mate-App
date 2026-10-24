using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO; // Added for Path and Directory
using System.Linq;
using System.Runtime.CompilerServices; // Added for [CallerFilePath]
using Teacher_companion.Models;
using TeacherCompanion.Models;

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

		#region Features Tables

		public DbSet<NoteItem> Notes { get; set; } = null!;
		public DbSet<SchoolBookModel> SchoolBooks => Set<SchoolBookModel>();
		public DbSet<Activity> Activities { get; set; }
		public ICollection<ExamModel> Exams { get; set; } = new HashSet<ExamModel>();
		public DbSet<WorksheetModel> Worksheets { get; set; }
		public DbSet<TeachingCardModel> TeachingCards { get; set; }
		public DbSet<LessonPlan> lessonPlans { get; set; }
		public DbSet<FinalScheduleSlot> ScheduleSlots { get; set; }
		public DbSet<PupilAbsence> PupilAbsences { get; set; }
		public DbSet<StudentMarks> StudentMarks { get; set; }
		public DbSet<SeatingAssignment> SeatingAssignments { get; set; }
		public DbSet<MediaItem> MediaItems { get; set; } = null!;

		#endregion

		#region Helper Tables

		public DbSet<ClassroomDesk> ClassroomDesks { get; set; }
		public DbSet<CompetencyCriterion> CompetencyCriteria { get; set; }
		public DbSet<DailyCompetencyTracking> DailyCompetencyTracking { get; set; }

		#endregion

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

        private static string GetSourceDirectory([CallerFilePath] string path = "")
        {
            return Path.GetDirectoryName(path) ?? AppDomain.CurrentDomain.BaseDirectory;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

			#region Media Gallery

			modelBuilder.Entity<MediaItem>(entity =>
			{
				// Primary Key setup (Auto-incrementing integer)
				entity.HasKey(m => m.Id);
				entity.Property(m => m.Id)
					  .ValueGeneratedOnAdd();

				// --- IGNORE UI-ONLY & COMPUTED PROPERTIES ---
				// Avalonia Image Object (Cannot be directly stored in DB)
				entity.Ignore(m => m.Thumbnail);

				// Computed Boolean Flags & Getters
				entity.Ignore(m => m.IsImage);
				entity.Ignore(m => m.IsVideo);
				entity.Ignore(m => m.IsDocument);
				entity.Ignore(m => m.IsAudio);
				entity.Ignore(m => m.HasThumbnail);
				entity.Ignore(m => m.HasDuration);

				// UI Display Strings & Icons
				entity.Ignore(m => m.FavoriteIcon);
				entity.Ignore(m => m.ContentTypeDisplay);
				entity.Ignore(m => m.DetailsText);

				// UI Interactive States (Not persisted)
				entity.Ignore(m => m.IsSelected);

				// --- CONVERT ENUMS TO STRINGS ---
				entity.Property(m => m.ContentType)
					  .HasConversion<string>();

				entity.Property(m => m.MediaType)
					  .HasConversion<string>();
			});

			#endregion

			#region General Settings

			modelBuilder.Entity<GeneralSettingsModel>().HasData(new GeneralSettingsModel
            {
                Id = 1,
                Language = AppLanguage.English,
                Theme = AppTheme.System,
                ColorStyle = ColorStyle.Blue,
                MasterAudioVolume = 80,
                Resolution = AppResolution.Res_1920x1080
            });

			#endregion

			#region Activities

			modelBuilder.Entity<Activity>().HasData(
				new Activity
				{
					Id = 1,
					Title = "Where is the Sound?",
					Description = "Teacher plays audio or makes a sound from a corner. Pupils listen and identify or point to the origin location.",
					MaterialsNeeded = "Audio player, bell, or sound producer.",
					FullExplanation = "1. Have students close their eyes.\n2. Move to a corner of the classroom and produce a target sound or phonics word.\n3. Ask students to point to where the sound came from and repeat the sound in English.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><polygon points=""11 5 6 9 2 9 2 15 6 15 11 19 11 5"" fill=""#3B82F6"" stroke=""#1D4ED8"" /><path d=""M15.54 8.46a5 5 0 0 1 0 7.07"" stroke=""#60A5FA"" /><path d=""M19.07 4.93a10 10 0 0 1 0 14.14"" stroke=""#93C5FD"" /><circle cx=""18"" cy=""12"" r=""2"" fill=""#EF4444"" stroke=""#B91C1C"" /></svg>",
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
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""3"" y=""3"" width=""10"" height=""12"" rx=""1.5"" fill=""#FEF08A"" stroke=""#CA8A04"" /><line x1=""6"" y1=""7"" x2=""10"" y2=""7"" stroke=""#854D0E"" /><line x1=""6"" y1=""10"" x2=""8"" y2=""10"" stroke=""#854D0E"" /><rect x=""14"" y=""4"" width=""7"" height=""8"" rx=""1"" fill=""#FCA5A5"" stroke=""#DC2626"" stroke-dasharray=""2 2"" /><path d=""M17.5 12v9"" stroke=""#DC2626"" stroke-width=""2.5"" /><path d=""M15.5 21h4"" stroke=""#DC2626"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Collaborative",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.ReadingComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 3,
					Title = "Simon Says Phonics",
					Description = "Physical response game listening for specific letter sounds or action verbs.",
					MaterialsNeeded = "None.",
					FullExplanation = "1. Give commands starting with 'Simon says' (e.g., 'Simon says jump on /p/').\n2. If 'Simon says' is omitted, students must stay still.\n3. Eliminates or points for correct physical action.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><circle cx=""12"" cy=""7"" r=""4"" fill=""#A7F3D0"" stroke=""#059669"" /><path d=""M6 21v-2a4 4 0 0 1 4-4h4a4 4 0 0 1 4 4v2"" stroke=""#059669"" /><path d=""M18 8l3-2m-3 5l3 1"" stroke=""#10B981"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Whole Class",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ListeningComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 4,
					Title = "Whisper Chains",
					Description = "Pass a sentence or sound sequence silently down a row to test auditory memory.",
					MaterialsNeeded = "Sentence cards.",
					FullExplanation = "1. Line students up in rows.\n2. Whisper a sentence to the first student.\n3. Students whisper down the chain. The last student writes or speaks it aloud.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"" fill=""#E0E7FF"" stroke=""#4F46E5"" /><path d=""M8 10h.01M12 10h.01M16 10h.01"" stroke=""#4338CA"" stroke-width=""3"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Collaborative",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 5,
					Title = "Word Bingo",
					Description = "Classic card grid marking game targeting vocabulary recognition.",
					MaterialsNeeded = "Bingo grids, markers or chips.",
					FullExplanation = "1. Hand out 3x3 or 4x4 word grids.\n2. Call out target words randomly.\n3. Students cover called words. First to get a row/column shouts 'Bingo!'.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""2"" fill=""#FCE7F3"" stroke=""#DB2777"" /><path d=""M3 9h18M3 15h18M9 3v18M15 3v18"" stroke=""#F472B6"" /><circle cx=""6"" cy=""6"" r=""1.5"" fill=""#DB2777"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Individual",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.ReadingComprehension,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 6,
					Title = "Pictionary Blitz",
					Description = "Drawing target vocabulary on the board for teammates to guess in English.",
					MaterialsNeeded = "Whiteboard markers, word cards.",
					FullExplanation = "1. Student picks a secret word card.\n2. Student draws it on the board without speaking or spelling letters.\n3. Team members call out guesses.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M12 19l7-7 3 3-7 7-3-3z"" fill=""#DDD6FE"" stroke=""#7C3AED"" /><path d=""M18 13l-1.5-7.5L2 2l3.5 14.5L13 18l5-5z"" fill=""#C4B5FD"" stroke=""#6D28D9"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Collaborative",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ReadingComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 7,
					Title = "Hot Seat",
					Description = "One student guesses the word on the board behind them using team clues.",
					MaterialsNeeded = "Chair facing class, whiteboard.",
					FullExplanation = "1. Place chair facing away from board.\n2. Write target word behind the student.\n3. Class gives English descriptions/synonyms until hot seat student guesses word.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M6 19v2M18 19v2M6 12h12v4H6z"" stroke=""#D97706"" /><path d=""M8 12V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v8"" fill=""#FDE68A"" stroke=""#D97706"" /><path d=""M12 14v3"" stroke=""#EF4444"" stroke-width=""2"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Whole Class",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ListeningComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 8,
					Title = "Running Dictation",
					Description = "Pair activity combining physical running, reading, memorizing, and writing.",
					MaterialsNeeded = "Text slips, paper, pencils.",
					FullExplanation = "1. Post short texts outside or around classroom.\n2. Runner visits text, memorizes a sentence, runs back and dictates to Writer.\n3. First pair with accurate text wins.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M13 4A2 2 0 1 0 13 0a2 2 0 0 0 0 4z"" fill=""#10B981"" /><path d=""M6 14l3-3 4 2 3-5M9 22l2-5 3 1 1 4"" stroke=""#059669"" /><path d=""M17 14h5v7h-5z"" fill=""#A7F3D0"" stroke=""#047857"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Pair Work",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.WrittenProduction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 9,
					Title = "Four Corners",
					Description = "Students move to physical corners labeled with choices based on teacher prompts.",
					MaterialsNeeded = "4 Corner signs (A, B, C, D or Vocab categories).",
					FullExplanation = "1. Label 4 corners of room.\n2. Ask question or play audio sound.\n3. Students run to corresponding corner and explain choice in English.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""3"" y=""3"" width=""18"" height=""18"" rx=""1"" stroke=""#475569"" /><path d=""M3 3l6 6M21 3l-6 6M3 21l6-6M21 21l-6-6"" stroke=""#0EA5E9"" /><circle cx=""12"" cy=""12"" r=""2"" fill=""#38BDF8"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Whole Class",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 10,
					Title = "Phonics Hopscotch",
					Description = "Physical grid jumping game where students read sounds/words as they land.",
					MaterialsNeeded = "Chalk or floor tape grid, beanbag.",
					FullExplanation = "1. Draw hopscotch with letters/phonemes in squares.\n2. Toss beanbag onto square.\n3. Hop to end while pronouncing sounds landed on.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""8"" y=""2"" width=""8"" height=""5"" fill=""#FED7AA"" stroke=""#EA580C"" /><rect x=""4"" y=""7"" width=""7"" height=""5"" fill=""#FFEDD5"" stroke=""#EA580C"" /><rect x=""13"" y=""7"" width=""7"" height=""5"" fill=""#FFEDD5"" stroke=""#EA580C"" /><rect x=""8"" y=""12"" width=""8"" height=""5"" fill=""#FED7AA"" stroke=""#EA580C"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Individual",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 11,
					Title = "Sentence Scramble",
					Description = "Unscramble physical word blocks or cards to build correct sentence syntax.",
					MaterialsNeeded = "Envelopes with cut-out word cards.",
					FullExplanation = "1. Give pairs an envelope with mixed words.\n2. Groups arrange words into grammatically correct sentence.\n3. Read completed sentence aloud.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""2"" y=""6"" width=""6"" height=""4"" rx=""1"" fill=""#E2E8F0"" stroke=""#475569"" /><rect x=""10"" y=""6"" width=""12"" height=""4"" rx=""1"" fill=""#CBD5E1"" stroke=""#334155"" /><path d=""M4 14l4 4 12-12"" stroke=""#16A34A"" stroke-width=""2.5"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Pair Work",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.WrittenProduction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 12,
					Title = "Flashcard Freeze",
					Description = "Dance to music and freeze when music stops to name shown flashcard.",
					MaterialsNeeded = "Audio player, vocabulary flashcards.",
					FullExplanation = "1. Play background music while students move around.\n2. Stop music and hold up card.\n3. Frozen students shout target word together.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M9 18V5l12-2v13"" stroke=""#8B5CF6"" /><circle cx=""6"" cy=""18"" r=""3"" fill=""#DDD6FE"" stroke=""#7C3AED"" /><circle cx=""18"" cy=""16"" r=""3"" fill=""#DDD6FE"" stroke=""#7C3AED"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Whole Class",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 13,
					Title = "Magic Bag Mystery",
					Description = "Tactile guessing game pulling unseen items from a mystery bag.",
					MaterialsNeeded = "Opaque cloth bag, realia objects.",
					FullExplanation = "1. Place objects inside bag.\n2. Student feels object without looking.\n3. Describe texture/shape in English before pulling out and naming.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M6 9l2-5h8l2 5v11a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2V9z"" fill=""#FDE68A"" stroke=""#D97706"" /><path d=""M12 12v4M10 14h4"" stroke=""#B45309"" stroke-width=""2"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Individual",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ListeningComprehension,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 14,
					Title = "Bamboozle Quiz",
					Description = "Team-based board grid points game with surprise event cards.",
					MaterialsNeeded = "Projector/Board grid with numbered boxes.",
					FullExplanation = "1. Teams choose box numbers.\n2. Answer grammar/vocab question behind box.\n3. Win points or trigger special power cards (swap points, lose points).",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><polygon points=""12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"" fill=""#FDE047"" stroke=""#EAB308"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Collaborative",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ReadingComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 15,
					Title = "Find Someone Who...",
					Description = "Classroom mingling activity interviewing peers to complete a survey grid.",
					MaterialsNeeded = "Printed survey worksheets, pens.",
					FullExplanation = "1. Hand out grid with questions ('Find someone who likes cats').\n2. Students walk around asking peers target questions in English.\n3. Write peer name upon affirmative answer.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"" stroke=""#2563EB"" /><circle cx=""9"" cy=""7"" r=""4"" fill=""#BFDBFE"" stroke=""#2563EB"" /><path d=""M23 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"" stroke=""#3B82F6"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Collaborative",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ListeningComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 16,
					Title = "Roleplay Market",
					Description = "Simulated buying and selling interaction practicing target transaction dialogue.",
					MaterialsNeeded = "Play money, toy items/flashcards.",
					FullExplanation = "1. Assign shopkeeper and customer roles.\n2. Use target structure ('How much is this?', 'It is...').\n3. Swap roles after transactions.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M6 2L3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4z"" fill=""#BBF7D0"" stroke=""#16A34A"" /><line x1=""3"" y1=""6"" x2=""21"" y2=""6"" stroke=""#15803D"" /><path d=""M16 10a4 4 0 0 1-8 0"" stroke=""#15803D"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Pair Work",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 17,
					Title = "Phonics Basketball",
					Description = "Shooting paper balls into a basket after correctly reading target sound cards.",
					MaterialsNeeded = "Wastebasket, paper balls, flashcards.",
					FullExplanation = "1. Student reads flashcard correctly.\n2. If correct, student gets 1 attempt to throw paper ball into basket.\n3. Score points for team.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><circle cx=""12"" cy=""12"" r=""9"" fill=""#FFEDD5"" stroke=""#C2410C"" /><path d=""M5.6 5.6l12.8 12.8M18.4 5.6L5.6 18.4M12 3v18M3 12h18"" stroke=""#EA580C"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Collaborative",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 18,
					Title = "Odd One Out",
					Description = "Analyzing sets of 4 words/images to identify and justify the non-matching item.",
					MaterialsNeeded = "Worksheets or slide deck.",
					FullExplanation = "1. Display 4 words (e.g., Apple, Banana, Dog, Orange).\n2. Students identify non-matching item.\n3. Explain reason in full sentence ('Dog because it is an animal').",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><circle cx=""6"" cy=""6"" r=""3"" fill=""#93C5FD"" stroke=""#1D4ED8"" /><circle cx=""18"" cy=""6"" r=""3"" fill=""#93C5FD"" stroke=""#1D4ED8"" /><circle cx=""6"" cy=""18"" r=""3"" fill=""#93C5FD"" stroke=""#1D4ED8"" /><rect x=""15"" y=""15"" width=""6"" height=""6"" fill=""#FCA5A5"" stroke=""#DC2626"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Individual",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 19,
					Title = "Story Sequencing Cards",
					Description = "Arranging scrambled picture cards chronologically and narrating the event sequence.",
					MaterialsNeeded = "Sets of 4-6 narrative illustration cards.",
					FullExplanation = "1. Hand out mixed picture sets to groups.\n2. Order cards logically.\n3. Present story using transition words (First, Next, Then, Finally).",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""2"" y=""4"" width=""5"" height=""7"" rx=""1"" fill=""#E2E8F0"" stroke=""#475569"" /><rect x=""9.5"" y=""4"" width=""5"" height=""7"" rx=""1"" fill=""#CBD5E1"" stroke=""#334155"" /><rect x=""17"" y=""4"" width=""5"" height=""7"" rx=""1"" fill=""#94A3B8"" stroke=""#1E293B"" /><path d=""M4 16h16M16 12l4 4-4 4"" stroke=""#0284C7"" stroke-width=""2"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Collaborative",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 20,
					Title = "Dictation Relay",
					Description = "Team writing challenge listening to spoken phrases passed along team lines.",
					MaterialsNeeded = "Whiteboards and markers for team leaders.",
					FullExplanation = "1. Line up teams facing board.\n2. Teacher whispers phrase to back student.\n3. Whisper forward; front student writes sentence on board.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M17 3a2.828 2.828 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5L17 3z"" fill=""#C7D2FE"" stroke=""#4338CA"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Collaborative",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.WrittenProduction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 21,
					Title = "20 Questions",
					Description = "Deductive yes/no questioning game to identify a hidden flashcard or object.",
					MaterialsNeeded = "Secret card or item in box.",
					FullExplanation = "1. Select mystery item/card.\n2. Class asks up to 20 Yes/No questions ('Is it big?', 'Can it fly?').\n3. Guess item before running out of attempts.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><circle cx=""12"" cy=""12"" r=""9"" fill=""#FEF08A"" stroke=""#CA8A04"" /><path d=""M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3M12 17h.01"" stroke=""#854D0E"" stroke-width=""2.5"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Whole Class",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ListeningComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 22,
					Title = "Word Chain / Last Letter",
					Description = "Spelling continuity game starting new words with the previous word's ending letter.",
					MaterialsNeeded = "Whiteboard or paper.",
					FullExplanation = "1. First student says word (e.g., 'Ca**t**').\n2. Next student creates word starting with 'T' ('**T**rage**d**y').\n3. Continue chain around class without repeating.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"" stroke=""#0284C7"" /><path d=""M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"" stroke=""#0369A1"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Whole Class",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ReadingComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 23,
					Title = "Blindfold Obstacle Course",
					Description = "Guiding a blindfolded classmate through physical markers using directional English.",
					MaterialsNeeded = "Blindfold, cones or soft obstacles.",
					FullExplanation = "1. Blindfold one student in pair.\n2. Partner gives instructions ('Take 2 steps forward', 'Turn left').\n3. Navigate safely to finish line.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7z"" fill=""#FECACA"" stroke=""#DC2626"" /><line x1=""2"" y1=""2"" x2=""22"" y2=""22"" stroke=""#991B1B"" stroke-width=""2.5"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Pair Work",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 24,
					Title = "Categories Speed Matching",
					Description = "Sorting flashcards rapidly into semantic category headers under timer pressure.",
					MaterialsNeeded = "Category headers, flashcard sets, timer.",
					FullExplanation = "1. Place headers on table (Animals, Food, Jobs).\n2. Pairs race against 60-second clock to sort mixed cards correctly.\n3. Read out sorted sets.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""3"" y=""3"" width=""8"" height=""8"" rx=""1"" fill=""#A5F3FC"" stroke=""#0891B2"" /><rect x=""13"" y=""3"" width=""8"" height=""8"" rx=""1"" fill=""#FDE68A"" stroke=""#D97706"" /><rect x=""3"" y=""13"" width=""8"" height=""8"" rx=""1"" fill=""#BBF7D0"" stroke=""#16A34A"" /><rect x=""13"" y=""13"" width=""8"" height=""8"" rx=""1"" fill=""#FBCFE8"" stroke=""#DB2777"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Pair Work",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ReadingComprehension,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 25,
					Title = "Phonics Tic-Tac-Toe",
					Description = "Grid reading game where claimed squares require accurate phoneme pronunciation.",
					MaterialsNeeded = "Laminated 3x3 phonics grids, dry-erase markers.",
					FullExplanation = "1. Players take turns selecting a square.\n2. Must pronounce phoneme or read word in square correctly to place X or O.\n3. Connect 3 in a row to win.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M9 3v18M15 3v18M3 9h18M3 15h18"" stroke=""#64748B"" stroke-width=""2"" /><path d=""M4 5l4 4M8 5l-4 4"" stroke=""#EF4444"" stroke-width=""2"" /><circle cx=""19"" cy=""19"" r=""2"" stroke=""#3B82F6"" stroke-width=""2"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Pair Work",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 26,
					Title = "Sentence Building Blocks",
					Description = "Stacking plastic bricks with printed words to construct valid sentence structures.",
					MaterialsNeeded = "Interlocking bricks with word stickers attached.",
					FullExplanation = "1. Distribute colored bricks labeled with Nouns, Verbs, Adjectives.\n2. Connect bricks physically in correct syntactic order.\n3. Write resulting sentence in notebook.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><rect x=""2"" y=""14"" width=""20"" height=""7"" rx=""1"" fill=""#60A5FA"" stroke=""#2563EB"" /><rect x=""5"" y=""7"" width=""14"" height=""7"" rx=""1"" fill=""#F87171"" stroke=""#DC2626"" /><rect x=""8"" y=""2"" width=""8"" height=""5"" rx=""1"" fill=""#34D399"" stroke=""#059669"" /></svg>",
					Timing = "Mid-session",
					TaskType = "Pair Work",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.WrittenProduction,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 27,
					Title = "Lip Reading Challenge",
					Description = "Silent speech recognition focusing on mouth shapes and phoneme articulation.",
					MaterialsNeeded = "Vocabulary target list.",
					FullExplanation = "1. Teacher or student silently mouths a target word without voice.\n2. Class observes lip movements.\n3. First to identify and shout word aloud with correct pronunciation wins.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M2 12s4.5 4 10 4 10-4 10-4-4.5-4-10-4-10 4-10 4z"" fill=""#FCA5A5"" stroke=""#E11D48"" /><path d=""M6 12c2 1 4 1.5 6 1.5s4-.5 6-1.5"" stroke=""#9F1239"" /></svg>",
					Timing = "Warm-up",
					TaskType = "Whole Class",
					GradeLevel = 3,
					Competencies = ActivityCompetencies.ListeningComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				},
				new Activity
				{
					Id = 28,
					Title = "Who Am I?",
					Description = "Headband card guessing game asking classmates yes/no identity questions.",
					MaterialsNeeded = "Elastic headbands, sticky note character cards.",
					FullExplanation = "1. Attach unknown character/animal card to student's forehead.\n2. Student asks peers questions ('Am I a mammal?', 'Do I live in water?').\n3. Deduce identity.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><circle cx=""12"" cy=""14"" r=""6"" fill=""#FED7AA"" stroke=""#EA580C"" /><rect x=""8"" y=""2"" width=""8"" height=""6"" rx=""1"" fill=""#FEF08A"" stroke=""#CA8A04"" /><text x=""12"" y=""6.5"" font-size=""5"" text-anchor=""middle"" fill=""#854D0E"">?</text></svg>",
					Timing = "Mid-session",
					TaskType = "Individual",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.OralProductionInteraction | ActivityCompetencies.ListeningComprehension,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 29,
					Title = "Word Search Race",
					Description = "Timed visual puzzle scanning to identify target spelling words in a grid.",
					MaterialsNeeded = "Printed word search puzzles, highlighters.",
					FullExplanation = "1. Hand out word search grids face down.\n2. Start timer; students find and highlight vocabulary words.\n3. First to find all target words accurately wins.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><circle cx=""11"" cy=""11"" r=""7"" fill=""#E0F2FE"" stroke=""#0284C7"" /><line x1=""21"" y1=""21"" x2=""16.65"" y2=""16.65"" stroke=""#0369A1"" stroke-width=""2.5"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Individual",
					GradeLevel = 4,
					Competencies = ActivityCompetencies.ReadingComprehension,
					IsGroupGame = false
				},
				new Activity
				{
					Id = 30,
					Title = "Grammar Auction",
					Description = "Bidding game buying correct sentences while avoiding intentional grammatical errors.",
					MaterialsNeeded = "Fake currency, list of 10 sentences (some correct, some incorrect).",
					FullExplanation = "1. Give student groups $100 play money.\n2. Display sentences one by one.\n3. Groups bid on sentences they believe are grammatically correct. Group with most correct sentences wins.",
					SvgIcon = @"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 24 24"" width=""24"" height=""24"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round""><path d=""M14 13l5 5M16 11l4-4M6 13l8-8 3 3-8 8z"" fill=""#FEF08A"" stroke=""#CA8A04"" /><rect x=""3"" y=""18"" width=""8"" height=""4"" rx=""1"" fill=""#E2E8F0"" stroke=""#475569"" /></svg>",
					Timing = "Wrap-up",
					TaskType = "Collaborative",
					GradeLevel = 5,
					Competencies = ActivityCompetencies.ReadingComprehension | ActivityCompetencies.OralProductionInteraction,
					IsGroupGame = true
				}
			);

			#endregion

			#region Exams

			modelBuilder.Entity<ExamModel>(entity =>
			{
				// Link Classroom (1) -> Exams (Many) via ClassroomId
				entity.HasOne(e => e.Classroom)
					  .WithMany(c => c.Exams)
					  .HasForeignKey(e => e.ClassroomId)
					  .OnDelete(DeleteBehavior.Cascade); // Deleting a classroom removes its exams
			});

			#endregion

			#region SchoolBooks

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

			#endregion

			#region Syllabus Tree

			modelBuilder.Entity<SectionModel>()
                .HasOne(sec => sec.Sequence)
                .WithMany(seq => seq.Sections)
                .HasForeignKey(sec => sec.SequenceModelId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SessionModel>()
                .HasOne(sess => sess.Section)
                .WithMany(sec => sec.Sessions)
                .HasForeignKey(sess => sess.SectionModelId)
                .OnDelete(DeleteBehavior.Cascade);

			#endregion

			#region Absence List

			modelBuilder.Entity<PupilAbsence>()
                .HasIndex(a => new { a.PupilId, a.AbsenceDate })
                .IsUnique();

            modelBuilder.Entity<PupilAbsence>()
                .HasOne(a => a.Pupil)
                .WithMany()
                .HasForeignKey(a => a.PupilId)
                .OnDelete(DeleteBehavior.Cascade);

			#endregion

			#region Students Marks

			modelBuilder.Entity<StudentMarks>()
                .HasKey(m => new { m.PupilID, m.Semester, m.AcademicYear });

            modelBuilder.Entity<StudentMarks>()
                .HasOne<PupilModel>()
                .WithMany()
                .HasForeignKey(m => m.PupilID)
                .OnDelete(DeleteBehavior.Cascade);

			#endregion

			#region Seatings Plan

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

			#endregion

			#region Annual distribution

			modelBuilder.Entity<SequenceModel>()
                .HasMany(s => s.Sections)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SectionModel>()
                .HasMany(s => s.Sessions)
                .WithOne()
                .OnDelete(DeleteBehavior.Cascade);

			#endregion

			#region Classroom

			modelBuilder.Entity<Classroom>().HasData(
                new Classroom { Id = 1, Grade = 3, Name = "A" },
                new Classroom { Id = 2, Grade = 3, Name = "B" },
                new Classroom { Id = 3, Grade = 4, Name = "A" },
                new Classroom { Id = 4, Grade = 4, Name = "B" },
                new Classroom { Id = 5, Grade = 5, Name = "A" },
                new Classroom { Id = 6, Grade = 5, Name = "B" }
            );

			#endregion

			#region Competency criteria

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

			#endregion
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
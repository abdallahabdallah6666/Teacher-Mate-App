using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        public DbSet<Competency> Competencies { get; set; }
        public DbSet<ActivityCompetency> ActivityCompetencies { get; set; }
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

            // 3. Seed Activities (30 Educational Games mapped across 3AP, 4AP, and 5AP)
            modelBuilder.Entity<Activity>().HasData(
                // ---------------------------------------------------------
                // CATEGORY 1: Warm-up Activities (10 Games)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 1,
                    Title = "أين الصوت؟ (Where is the Sound?)",
                    Description = "Teacher plays audio or makes a sound from a corner. Pupils listen and identify or point to the origin location.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "WhereIsTheSoundModal"
                },
                new Activity
                {
                    Id = 2,
                    Title = "صدى الأصوات (Sound Echo)",
                    Description = "Teacher says a phonics sound or word at varying pitches/volumes; pupils echo back matching the volume and tone.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "SoundEchoModal"
                },
                new Activity
                {
                    Id = 3,
                    Title = "إملاء صوت الحرف على اللوح (Letter Sound Slate Dictation)",
                    Description = "Teacher calls out a phonics sound; pupils quickly write the matching letter on their slate and show it.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "LetterSoundDictationModal"
                },
                new Activity
                {
                    Id = 4,
                    Title = "اقرأ، قص، وطابق (Read, Cut, Match)",
                    Description = "Interactive visual matching game where students link written target words to corresponding images.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "ReadCutMatchModal"
                },
                new Activity
                {
                    Id = 5,
                    Title = "خمن الصورة المخبأة (Guess the Hidden Picture)",
                    Description = "A vocabulary picture is revealed tile by tile; pupils guess the English word before it fully uncovers.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "GuessHiddenPictureModal"
                },
                new Activity
                {
                    Id = 6,
                    Title = "مكعبات الكلمات (Word Cubes)",
                    Description = "Roll digital or physical letter/word cubes to form target unit vocabulary or simple phrases.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "WordCubesModal"
                },
                new Activity
                {
                    Id = 7,
                    Title = "عجلة الحروف الأبجدية (Alphabet Wheel)",
                    Description = "Spin the interactive alphabet wheel; pupils name an object or sound starting with the selected letter.",
                    Timing = "Warm-up",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "AlphabetWheelModal"
                },
                new Activity
                {
                    Id = 8,
                    Title = "اختبار السرعة والإيماءات (Speed & Gesture Quiz)",
                    Description = "Quick gesture and action routine where pupils respond physically to target action verbs or commands.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "SpeedGestureQuizModal"
                },
                new Activity
                {
                    Id = 9,
                    Title = "صيد الحروف (Letter Catch)",
                    Description = "Pupils catch floating or called-out letters to complete a target word before time runs out.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "LetterCatchModal"
                },
                new Activity
                {
                    Id = 10,
                    Title = "شجرة نمو الكلمات (Word Growth Tree)",
                    Description = "Build a vocabulary tree by adding sub-words, phonics patterns, or category items onto branches.",
                    Timing = "Warm-up",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "WordGrowthTreeModal"
                },

                // ---------------------------------------------------------
                // CATEGORY 2: Mid-session Activities (12 Games)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 11,
                    Title = "صائد الكلمات على السبورة (Fly Swatter / Board Race)",
                    Description = "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "GuessHiddenPictureModal"
                },
                new Activity
                {
                    Id = 12,
                    Title = "ما هو الشيء المفقود؟ (What's Missing? - Kim's Game)",
                    Description = "Displays 5 vocabulary cards. Pupils close eyes, teacher removes one card, and pupils identify the missing word.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "GuessHiddenPictureModal"
                },
                new Activity
                {
                    Id = 13,
                    Title = "كشف الصورة المخبأة (3x3 Picture Unmask)",
                    Description = "Covers a vocabulary image behind a numbered tile grid. Correct student answers unlock tiles to reveal the hidden image.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 3,
                    ModalType = "GuessHiddenPictureModal"
                },
                new Activity
                {
                    Id = 14,
                    Title = "بطاقات المفردات تفاعلية (Interactive Visual Flashcards)",
                    Description = "Displays digital cards that flip when clicked to reveal picture/text pairs alongside TTS pronunciation.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "ReadCutMatchModal"
                },
                new Activity
                {
                    Id = 15,
                    Title = "شريحة الذاكرة التفاعلية (Digital Memory Match Grid)",
                    Description = "A digital card grid where students choose numbers to flip and match audio/images with written words.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "ReadCutMatchModal"
                },
                new Activity
                {
                    Id = 16,
                    Title = "مثل وخمن الحركة (Act & Guess - Charades)",
                    Description = "A student acts out an action verb (swimming, writing, eating) without speaking while the class guesses in English.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "SpeedGestureQuizModal"
                },
                new Activity
                {
                    Id = 17,
                    Title = "إعادة ترتيب الحروف (Letter / Word Unscramble)",
                    Description = "Displays scrambled letter badges. Students reorder them using word cubes to spell target vocabulary.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 5,
                    ModalType = "WordCubesModal"
                },
                new Activity
                {
                    Id = 18,
                    Title = "العنصر الدخيل (Odd One Out)",
                    Description = "Displays 4 items (three animals and one school item). Students spot the odd item and explain why in English.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 5,
                    ModalType = "SpeedGestureQuizModal"
                },
                new Activity
                {
                    Id = 19,
                    Title = "تطبيق حروف الجر (Preposition Freeze - TPR)",
                    Description = "Pupils use a pencil and pencil-case to act out prepositions following teacher commands ('Put pencil ON box').",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "SpeedGestureQuizModal"
                },
                new Activity
                {
                    Id = 20,
                    Title = "طابق الكلمة بالصورة (Word-Picture Drag & Match)",
                    Description = "Digital view displaying images and word labels; teacher matches target pairs based on student answers.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "ReadCutMatchModal"
                },
                new Activity
                {
                    Id = 21,
                    Title = "مكافحة الصوت المستهدف (Phonics Sound Detectives)",
                    Description = "Teacher reads a short story; students stand up or raise hands whenever they hear a specific target phonics sound.",
                    Timing = "Mid-session",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "WhereIsTheSoundModal"
                },
                new Activity
                {
                    Id = 22,
                    Title = "ابحث عن الشريك (Find Your Partner - Info Gap)",
                    Description = "Half the class receives picture cards, half receive word cards. They ask questions ('Do you have...?') to find their partner.",
                    Timing = "Mid-session",
                    TaskType = "Collaborative",
                    GradeLevel = 5,
                    ModalType = "ReadCutMatchModal"
                },

                // ---------------------------------------------------------
                // CATEGORY 3: Conclusion / Wrap-up Activities (8 Games)
                // ---------------------------------------------------------
                new Activity
                {
                    Id = 23,
                    Title = "إملاء الألواح السريع (Show-Me Slate Drill)",
                    Description = "Teacher says a word or sound; every student writes it on their personal mini slate and raises it simultaneously.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "LetterSoundDictationModal"
                },
                new Activity
                {
                    Id = 24,
                    Title = "تذكرة الخروج (Exit Ticket - Pass Word)",
                    Description = "Before leaving, each pupil must state 1 new English word or sound learned during today's lesson.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "WordGrowthTreeModal"
                },
                new Activity
                {
                    Id = 25,
                    Title = "فكر وناقش ثم شارك (Think-Pair-Share Tree)",
                    Description = "Students pair up to build short vocabulary branches before presenting summarized answers to the class.",
                    Timing = "Conclusion",
                    TaskType = "Collaborative",
                    GradeLevel = 5,
                    ModalType = "WordGrowthTreeModal"
                },
                new Activity
                {
                    Id = 26,
                    Title = "حقيقتان وكذبة (Two Truths & One Lie)",
                    Description = "Teacher displays 3 short sentences based on the lesson; students spot which sentence contains false vocabulary/grammar.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 5,
                    ModalType = "SpeedGestureQuizModal"
                },
                new Activity
                {
                    Id = 27,
                    Title = "اقرأ ولون (Read & Color Check)",
                    Description = "Quick activity sheet where students match and color objects based on a short written prompt.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 3,
                    ModalType = "ReadCutMatchModal"
                },
                new Activity
                {
                    Id = 28,
                    Title = "أكمل الفراغ السريع (Fill-in-the-Blank Speed Check)",
                    Description = "Display simple sentences missing key target letters; students catch missing letters to complete the words.",
                    Timing = "Conclusion",
                    TaskType = "Individual",
                    GradeLevel = 4,
                    ModalType = "LetterCatchModal"
                },
                new Activity
                {
                    Id = 29,
                    Title = "كرة الثلج للمراجعة (Snowball Toss Sound Echo)",
                    Description = "Music plays while pupils pass a paper snowball; when it stops, the holder echoes back a phonics question to answer.",
                    Timing = "Conclusion",
                    TaskType = "Collaborative",
                    GradeLevel = 4,
                    ModalType = "SoundEchoModal"
                },
                new Activity
                {
                    Id = 30,
                    Title = "تبادل البطاقات التفاعلي (Digital Quiz-Quiz-Trade)",
                    Description = "Rotates flashcard review prompts on screen every 60 seconds with a chime signaling pupils to swap and quiz.",
                    Timing = "Conclusion",
                    TaskType = "Collaborative",
                    GradeLevel = 5,
                    ModalType = "ReadCutMatchModal"
                }
            );

            // 4. Seed Junction Table Mappings (Linking all 30 activities to competencies)
            modelBuilder.Entity<ActivityCompetency>().HasData(
                // Activity 1: Where is the Sound? -> Listening, Oral
                new ActivityCompetency { ActivityId = 1, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 1, CompetencyId = 1 },

                // Activity 2: Sound Echo -> Listening, Oral
                new ActivityCompetency { ActivityId = 2, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 2, CompetencyId = 1 },

                // Activity 3: Letter Sound Slate Dictation -> Listening, Written
                new ActivityCompetency { ActivityId = 3, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 3, CompetencyId = 4 },

                // Activity 4: Read, Cut, Match -> Reading, Written
                new ActivityCompetency { ActivityId = 4, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 4, CompetencyId = 4 },

                // Activity 5: Guess the Hidden Picture -> Reading, Oral
                new ActivityCompetency { ActivityId = 5, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 5, CompetencyId = 1 },

                // Activity 6: Word Cubes -> Reading, Written
                new ActivityCompetency { ActivityId = 6, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 6, CompetencyId = 4 },

                // Activity 7: Alphabet Wheel -> Listening, Oral
                new ActivityCompetency { ActivityId = 7, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 7, CompetencyId = 1 },

                // Activity 8: Speed & Gesture Quiz -> Listening, Oral
                new ActivityCompetency { ActivityId = 8, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 8, CompetencyId = 1 },

                // Activity 9: Letter Catch -> Reading, Written
                new ActivityCompetency { ActivityId = 9, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 9, CompetencyId = 4 },

                // Activity 10: Word Growth Tree -> Oral, Written
                new ActivityCompetency { ActivityId = 10, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 10, CompetencyId = 4 },

                // Activity 11: Fly Swatter -> Listening, Reading
                new ActivityCompetency { ActivityId = 11, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 11, CompetencyId = 3 },

                // Activity 12: What's Missing? -> Reading, Oral
                new ActivityCompetency { ActivityId = 12, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 12, CompetencyId = 1 },

                // Activity 13: Picture Unmask -> Reading, Oral
                new ActivityCompetency { ActivityId = 13, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 13, CompetencyId = 1 },

                // Activity 14: Interactive Visual Flashcards -> Reading, Listening
                new ActivityCompetency { ActivityId = 14, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 14, CompetencyId = 2 },

                // Activity 15: Digital Memory Match -> Reading, Listening
                new ActivityCompetency { ActivityId = 15, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 15, CompetencyId = 2 },

                // Activity 16: Act & Guess -> Oral
                new ActivityCompetency { ActivityId = 16, CompetencyId = 1 },

                // Activity 17: Letter Unscramble -> Reading, Written
                new ActivityCompetency { ActivityId = 17, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 17, CompetencyId = 4 },

                // Activity 18: Odd One Out -> Reading, Oral
                new ActivityCompetency { ActivityId = 18, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 18, CompetencyId = 1 },

                // Activity 19: Preposition Freeze -> Listening
                new ActivityCompetency { ActivityId = 19, CompetencyId = 2 },

                // Activity 20: Word-Picture Match -> Reading
                new ActivityCompetency { ActivityId = 20, CompetencyId = 3 },

                // Activity 21: Phonics Sound Detectives -> Listening
                new ActivityCompetency { ActivityId = 21, CompetencyId = 2 },

                // Activity 22: Find Your Partner -> Oral
                new ActivityCompetency { ActivityId = 22, CompetencyId = 1 },

                // Activity 23: Show-Me Slate Drill -> Listening, Written
                new ActivityCompetency { ActivityId = 23, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 23, CompetencyId = 4 },

                // Activity 24: Exit Ticket -> Oral
                new ActivityCompetency { ActivityId = 24, CompetencyId = 1 },

                // Activity 25: Think-Pair-Share -> Oral
                new ActivityCompetency { ActivityId = 25, CompetencyId = 1 },

                // Activity 26: Two Truths & One Lie -> Reading
                new ActivityCompetency { ActivityId = 26, CompetencyId = 3 },

                // Activity 27: Read & Color -> Reading, Written
                new ActivityCompetency { ActivityId = 27, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 27, CompetencyId = 4 },

                // Activity 28: Fill-in-the-Blank -> Reading, Written
                new ActivityCompetency { ActivityId = 28, CompetencyId = 3 },
                new ActivityCompetency { ActivityId = 28, CompetencyId = 4 },

                // Activity 29: Snowball Toss -> Listening, Oral
                new ActivityCompetency { ActivityId = 29, CompetencyId = 2 },
                new ActivityCompetency { ActivityId = 29, CompetencyId = 1 },

                // Activity 30: Digital Quiz-Quiz-Trade -> Oral, Reading
                new ActivityCompetency { ActivityId = 30, CompetencyId = 1 },
                new ActivityCompetency { ActivityId = 30, CompetencyId = 3 }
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
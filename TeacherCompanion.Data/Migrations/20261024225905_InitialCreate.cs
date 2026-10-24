using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcademicYearSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SchoolStartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SchoolEndDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicYearSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AccountSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Avatar = table.Column<int>(type: "INTEGER", nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    Wilaya = table.Column<string>(type: "TEXT", nullable: false),
                    LicenseKey = table.Column<string>(type: "TEXT", nullable: false),
                    SchoolsJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Activities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    MaterialsNeeded = table.Column<string>(type: "TEXT", nullable: false),
                    FullExplanation = table.Column<string>(type: "TEXT", nullable: false),
                    SvgIcon = table.Column<string>(type: "TEXT", nullable: true),
                    Timing = table.Column<string>(type: "TEXT", nullable: false),
                    TaskType = table.Column<string>(type: "TEXT", nullable: false),
                    GradeLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    Competencies = table.Column<int>(type: "INTEGER", nullable: false),
                    IsGroupGame = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Classrooms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Grade = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Classrooms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GeneralSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Language = table.Column<int>(type: "INTEGER", nullable: false),
                    Theme = table.Column<int>(type: "INTEGER", nullable: false),
                    ColorStyle = table.Column<int>(type: "INTEGER", nullable: false),
                    MasterAudioVolume = table.Column<int>(type: "INTEGER", nullable: false),
                    Resolution = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "lessonPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LessonDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ClassroomId = table.Column<int>(type: "INTEGER", nullable: false),
                    Semester = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lessonPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MediaItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", nullable: false),
                    IsImported = table.Column<bool>(type: "INTEGER", nullable: false),
                    FileSizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Grade = table.Column<string>(type: "TEXT", nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", nullable: false),
                    MediaType = table.Column<string>(type: "TEXT", nullable: false),
                    IsFavorite = table.Column<bool>(type: "INTEGER", nullable: false),
                    DurationText = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NoteTitle = table.Column<string>(type: "TEXT", nullable: false),
                    NoteContent = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolBooks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    GradeLevel = table.Column<string>(type: "TEXT", nullable: false),
                    FilePath = table.Column<string>(type: "TEXT", nullable: false),
                    IsBundled = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastPageRead = table.Column<int>(type: "INTEGER", nullable: false),
                    DateAdded = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolBooks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SecuritySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    AutoLockDuration = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecuritySettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sequences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Level = table.Column<string>(type: "TEXT", nullable: false),
                    SequenceIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    SequenceTitle = table.Column<string>(type: "TEXT", nullable: false),
                    IsExpanded = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sequences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StorageSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PdfOutputDirectory = table.Column<string>(type: "TEXT", nullable: false),
                    DatabaseBackupDirectory = table.Column<string>(type: "TEXT", nullable: false),
                    IsAutoBackupEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    AutoBackupFrequency = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxBackupRetentionCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LastBackupDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastBackupSizeBytes = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StorageSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VacationPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    StartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AcademicYearSettingId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VacationPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VacationPeriods_AcademicYearSettings_AcademicYearSettingId",
                        column: x => x.AcademicYearSettingId,
                        principalTable: "AcademicYearSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClassroomDesks",
                columns: table => new
                {
                    DeskId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClassroomId = table.Column<int>(type: "INTEGER", nullable: false),
                    RowIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    ColumnIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    TableSide = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomDesks", x => x.DeskId);
                    table.ForeignKey(
                        name: "FK_ClassroomDesks_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExamModel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClassroomId = table.Column<int>(type: "INTEGER", nullable: false),
                    ExamTerm = table.Column<string>(type: "TEXT", nullable: false),
                    ExamTitle = table.Column<string>(type: "TEXT", nullable: false),
                    IsActiveExam = table.Column<bool>(type: "INTEGER", nullable: false),
                    HtmlContent = table.Column<string>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamModel", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamModel_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Pupils",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    ArabicFirstName = table.Column<string>(type: "TEXT", nullable: false),
                    ArabicLastName = table.Column<string>(type: "TEXT", nullable: false),
                    Gender = table.Column<string>(type: "TEXT", nullable: false),
                    BirthDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ClassId = table.Column<int>(type: "INTEGER", nullable: false),
                    ClassroomId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pupils", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pupils_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalTable: "Classrooms",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ScheduleSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClassroomId = table.Column<int>(type: "INTEGER", nullable: false),
                    Day = table.Column<int>(type: "INTEGER", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleSlots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleSlots_Classrooms_ClassroomId",
                        column: x => x.ClassroomId,
                        principalTable: "Classrooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyCriteria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    DisplayOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    LessonPlanId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyCriteria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetencyCriteria_lessonPlans_LessonPlanId",
                        column: x => x.LessonPlanId,
                        principalTable: "lessonPlans",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Sections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SectionTitle = table.Column<string>(type: "TEXT", nullable: false),
                    SequenceModelId = table.Column<int>(type: "INTEGER", nullable: false),
                    SequenceId = table.Column<int>(type: "INTEGER", nullable: true),
                    IsExpanded = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sections_Sequences_SequenceId",
                        column: x => x.SequenceId,
                        principalTable: "Sequences",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Sections_Sequences_SequenceModelId",
                        column: x => x.SequenceModelId,
                        principalTable: "Sequences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PupilAbsences",
                columns: table => new
                {
                    AbsenceID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PupilId = table.Column<int>(type: "INTEGER", nullable: false),
                    AbsenceDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsPresent = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PupilAbsences", x => x.AbsenceID);
                    table.ForeignKey(
                        name: "FK_PupilAbsences_Pupils_PupilId",
                        column: x => x.PupilId,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SeatingAssignments",
                columns: table => new
                {
                    PupilId = table.Column<int>(type: "INTEGER", nullable: false),
                    AcademicYear = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    DeskId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeatingAssignments", x => new { x.PupilId, x.AcademicYear });
                    table.ForeignKey(
                        name: "FK_SeatingAssignments_ClassroomDesks_DeskId",
                        column: x => x.DeskId,
                        principalTable: "ClassroomDesks",
                        principalColumn: "DeskId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SeatingAssignments_Pupils_PupilId",
                        column: x => x.PupilId,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudentMarks",
                columns: table => new
                {
                    PupilID = table.Column<int>(type: "INTEGER", nullable: false),
                    Semester = table.Column<int>(type: "INTEGER", nullable: false),
                    AcademicYear = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    ReadingAndSongsMark = table.Column<double>(type: "REAL", nullable: true),
                    WrittenExpressionMark = table.Column<double>(type: "REAL", nullable: true),
                    OralInteractionMark = table.Column<double>(type: "REAL", nullable: true),
                    ExamMark = table.Column<double>(type: "REAL", nullable: true),
                    SelectedObservation = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentMarks", x => new { x.PupilID, x.Semester, x.AcademicYear });
                    table.ForeignKey(
                        name: "FK_StudentMarks_Pupils_PupilID",
                        column: x => x.PupilID,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DailyCompetencyTracking",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PupilId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompetencyCriterionId = table.Column<int>(type: "INTEGER", nullable: false),
                    TrackingDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SkillLevel = table.Column<string>(type: "TEXT", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyCompetencyTracking", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyCompetencyTracking_CompetencyCriteria_CompetencyCriterionId",
                        column: x => x.CompetencyCriterionId,
                        principalTable: "CompetencyCriteria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DailyCompetencyTracking_Pupils_PupilId",
                        column: x => x.PupilId,
                        principalTable: "Pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SessionTypeName = table.Column<string>(type: "TEXT", nullable: false),
                    SectionTitle = table.Column<string>(type: "TEXT", nullable: false),
                    SectionModelId = table.Column<int>(type: "INTEGER", nullable: false),
                    SectionId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sessions_Sections_SectionId",
                        column: x => x.SectionId,
                        principalTable: "Sections",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Sessions_Sections_SectionModelId",
                        column: x => x.SectionModelId,
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LessonResources",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    ResourcePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    IsBuiltIn = table.Column<bool>(type: "INTEGER", nullable: true),
                    SessionModelId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonResources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonResources_Sessions_SessionModelId",
                        column: x => x.SessionModelId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeachingCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SessionModelId = table.Column<int>(type: "INTEGER", nullable: false),
                    CardTitle = table.Column<string>(type: "TEXT", nullable: false),
                    IsActiveCard = table.Column<bool>(type: "INTEGER", nullable: false),
                    HtmlContent = table.Column<string>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeachingCards_Sessions_SessionModelId",
                        column: x => x.SessionModelId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Worksheets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SessionModelId = table.Column<int>(type: "INTEGER", nullable: false),
                    WorksheetTitle = table.Column<string>(type: "TEXT", nullable: false),
                    IsActiveWorksheet = table.Column<bool>(type: "INTEGER", nullable: false),
                    LayoutMode = table.Column<int>(type: "INTEGER", nullable: false),
                    HtmlContent = table.Column<string>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Worksheets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Worksheets_Sessions_SessionModelId",
                        column: x => x.SessionModelId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "Competencies", "Description", "FullExplanation", "GradeLevel", "IsGroupGame", "MaterialsNeeded", "SvgIcon", "TaskType", "Timing", "Title" },
                values: new object[,]
                {
                    { 1, 3, "Teacher plays audio or makes a sound from a corner. Pupils listen and identify or point to the origin location.", "1. Have students close their eyes.\n2. Move to a corner of the classroom and produce a target sound or phonics word.\n3. Ask students to point to where the sound came from and repeat the sound in English.", 3, false, "Audio player, bell, or sound producer.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><polygon points=\"11 5 6 9 2 9 2 15 6 15 11 19 11 5\" fill=\"#3B82F6\" stroke=\"#1D4ED8\" /><path d=\"M15.54 8.46a5 5 0 0 1 0 7.07\" stroke=\"#60A5FA\" /><path d=\"M19.07 4.93a10 10 0 0 1 0 14.14\" stroke=\"#93C5FD\" /><circle cx=\"18\" cy=\"12\" r=\"2\" fill=\"#EF4444\" stroke=\"#B91C1C\" /></svg>", "Individual", "Warm-up", "Where is the Sound?" },
                    { 2, 6, "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.", "1. Place flashcards spread out on the board.\n2. Split class into Team A and Team B.\n3. Call out a word or sentence. First player to swat the matching card scores a point.", 4, true, "2 Fly swatters, vocabulary flashcards, magnet pins.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"3\" y=\"3\" width=\"10\" height=\"12\" rx=\"1.5\" fill=\"#FEF08A\" stroke=\"#CA8A04\" /><line x1=\"6\" y1=\"7\" x2=\"10\" y2=\"7\" stroke=\"#854D0E\" /><line x1=\"6\" y1=\"10\" x2=\"8\" y2=\"10\" stroke=\"#854D0E\" /><rect x=\"14\" y=\"4\" width=\"7\" height=\"8\" rx=\"1\" fill=\"#FCA5A5\" stroke=\"#DC2626\" stroke-dasharray=\"2 2\" /><path d=\"M17.5 12v9\" stroke=\"#DC2626\" stroke-width=\"2.5\" /><path d=\"M15.5 21h4\" stroke=\"#DC2626\" /></svg>", "Collaborative", "Mid-session", "Fly Swatter Board Race" },
                    { 3, 2, "Physical response game listening for specific letter sounds or action verbs.", "1. Give commands starting with 'Simon says' (e.g., 'Simon says jump on /p/').\n2. If 'Simon says' is omitted, students must stay still.\n3. Eliminates or points for correct physical action.", 3, true, "None.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"12\" cy=\"7\" r=\"4\" fill=\"#A7F3D0\" stroke=\"#059669\" /><path d=\"M6 21v-2a4 4 0 0 1 4-4h4a4 4 0 0 1 4 4v2\" stroke=\"#059669\" /><path d=\"M18 8l3-2m-3 5l3 1\" stroke=\"#10B981\" /></svg>", "Whole Class", "Warm-up", "Simon Says Phonics" },
                    { 4, 3, "Pass a sentence or sound sequence silently down a row to test auditory memory.", "1. Line students up in rows.\n2. Whisper a sentence to the first student.\n3. Students whisper down the chain. The last student writes or speaks it aloud.", 3, true, "Sentence cards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z\" fill=\"#E0E7FF\" stroke=\"#4F46E5\" /><path d=\"M8 10h.01M12 10h.01M16 10h.01\" stroke=\"#4338CA\" stroke-width=\"3\" /></svg>", "Collaborative", "Mid-session", "Whisper Chains" },
                    { 5, 6, "Classic card grid marking game targeting vocabulary recognition.", "1. Hand out 3x3 or 4x4 word grids.\n2. Call out target words randomly.\n3. Students cover called words. First to get a row/column shouts 'Bingo!'.", 3, false, "Bingo grids, markers or chips.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"3\" y=\"3\" width=\"18\" height=\"18\" rx=\"2\" fill=\"#FCE7F3\" stroke=\"#DB2777\" /><path d=\"M3 9h18M3 15h18M9 3v18M15 3v18\" stroke=\"#F472B6\" /><circle cx=\"6\" cy=\"6\" r=\"1.5\" fill=\"#DB2777\" /></svg>", "Individual", "Wrap-up", "Word Bingo" },
                    { 6, 5, "Drawing target vocabulary on the board for teammates to guess in English.", "1. Student picks a secret word card.\n2. Student draws it on the board without speaking or spelling letters.\n3. Team members call out guesses.", 4, true, "Whiteboard markers, word cards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M12 19l7-7 3 3-7 7-3-3z\" fill=\"#DDD6FE\" stroke=\"#7C3AED\" /><path d=\"M18 13l-1.5-7.5L2 2l3.5 14.5L13 18l5-5z\" fill=\"#C4B5FD\" stroke=\"#6D28D9\" /></svg>", "Collaborative", "Mid-session", "Pictionary Blitz" },
                    { 7, 3, "One student guesses the word on the board behind them using team clues.", "1. Place chair facing away from board.\n2. Write target word behind the student.\n3. Class gives English descriptions/synonyms until hot seat student guesses word.", 5, true, "Chair facing class, whiteboard.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M6 19v2M18 19v2M6 12h12v4H6z\" stroke=\"#D97706\" /><path d=\"M8 12V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v8\" fill=\"#FDE68A\" stroke=\"#D97706\" /><path d=\"M12 14v3\" stroke=\"#EF4444\" stroke-width=\"2\" /></svg>", "Whole Class", "Mid-session", "Hot Seat" },
                    { 8, 12, "Pair activity combining physical running, reading, memorizing, and writing.", "1. Post short texts outside or around classroom.\n2. Runner visits text, memorizes a sentence, runs back and dictates to Writer.\n3. First pair with accurate text wins.", 5, true, "Text slips, paper, pencils.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M13 4A2 2 0 1 0 13 0a2 2 0 0 0 0 4z\" fill=\"#10B981\" /><path d=\"M6 14l3-3 4 2 3-5M9 22l2-5 3 1 1 4\" stroke=\"#059669\" /><path d=\"M17 14h5v7h-5z\" fill=\"#A7F3D0\" stroke=\"#047857\" /></svg>", "Pair Work", "Mid-session", "Running Dictation" },
                    { 9, 3, "Students move to physical corners labeled with choices based on teacher prompts.", "1. Label 4 corners of room.\n2. Ask question or play audio sound.\n3. Students run to corresponding corner and explain choice in English.", 3, true, "4 Corner signs (A, B, C, D or Vocab categories).", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"3\" y=\"3\" width=\"18\" height=\"18\" rx=\"1\" stroke=\"#475569\" /><path d=\"M3 3l6 6M21 3l-6 6M3 21l6-6M21 21l-6-6\" stroke=\"#0EA5E9\" /><circle cx=\"12\" cy=\"12\" r=\"2\" fill=\"#38BDF8\" /></svg>", "Whole Class", "Warm-up", "Four Corners" },
                    { 10, 5, "Physical grid jumping game where students read sounds/words as they land.", "1. Draw hopscotch with letters/phonemes in squares.\n2. Toss beanbag onto square.\n3. Hop to end while pronouncing sounds landed on.", 3, false, "Chalk or floor tape grid, beanbag.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"8\" y=\"2\" width=\"8\" height=\"5\" fill=\"#FED7AA\" stroke=\"#EA580C\" /><rect x=\"4\" y=\"7\" width=\"7\" height=\"5\" fill=\"#FFEDD5\" stroke=\"#EA580C\" /><rect x=\"13\" y=\"7\" width=\"7\" height=\"5\" fill=\"#FFEDD5\" stroke=\"#EA580C\" /><rect x=\"8\" y=\"12\" width=\"8\" height=\"5\" fill=\"#FED7AA\" stroke=\"#EA580C\" /></svg>", "Individual", "Mid-session", "Phonics Hopscotch" },
                    { 11, 12, "Unscramble physical word blocks or cards to build correct sentence syntax.", "1. Give pairs an envelope with mixed words.\n2. Groups arrange words into grammatically correct sentence.\n3. Read completed sentence aloud.", 4, true, "Envelopes with cut-out word cards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"2\" y=\"6\" width=\"6\" height=\"4\" rx=\"1\" fill=\"#E2E8F0\" stroke=\"#475569\" /><rect x=\"10\" y=\"6\" width=\"12\" height=\"4\" rx=\"1\" fill=\"#CBD5E1\" stroke=\"#334155\" /><path d=\"M4 14l4 4 12-12\" stroke=\"#16A34A\" stroke-width=\"2.5\" /></svg>", "Pair Work", "Mid-session", "Sentence Scramble" },
                    { 12, 3, "Dance to music and freeze when music stops to name shown flashcard.", "1. Play background music while students move around.\n2. Stop music and hold up card.\n3. Frozen students shout target word together.", 3, true, "Audio player, vocabulary flashcards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M9 18V5l12-2v13\" stroke=\"#8B5CF6\" /><circle cx=\"6\" cy=\"18\" r=\"3\" fill=\"#DDD6FE\" stroke=\"#7C3AED\" /><circle cx=\"18\" cy=\"16\" r=\"3\" fill=\"#DDD6FE\" stroke=\"#7C3AED\" /></svg>", "Whole Class", "Warm-up", "Flashcard Freeze" },
                    { 13, 3, "Tactile guessing game pulling unseen items from a mystery bag.", "1. Place objects inside bag.\n2. Student feels object without looking.\n3. Describe texture/shape in English before pulling out and naming.", 3, false, "Opaque cloth bag, realia objects.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M6 9l2-5h8l2 5v11a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2V9z\" fill=\"#FDE68A\" stroke=\"#D97706\" /><path d=\"M12 12v4M10 14h4\" stroke=\"#B45309\" stroke-width=\"2\" /></svg>", "Individual", "Warm-up", "Magic Bag Mystery" },
                    { 14, 5, "Team-based board grid points game with surprise event cards.", "1. Teams choose box numbers.\n2. Answer grammar/vocab question behind box.\n3. Win points or trigger special power cards (swap points, lose points).", 5, true, "Projector/Board grid with numbered boxes.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><polygon points=\"12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2\" fill=\"#FDE047\" stroke=\"#EAB308\" /></svg>", "Collaborative", "Wrap-up", "Bamboozle Quiz" },
                    { 15, 3, "Classroom mingling activity interviewing peers to complete a survey grid.", "1. Hand out grid with questions ('Find someone who likes cats').\n2. Students walk around asking peers target questions in English.\n3. Write peer name upon affirmative answer.", 5, true, "Printed survey worksheets, pens.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2\" stroke=\"#2563EB\" /><circle cx=\"9\" cy=\"7\" r=\"4\" fill=\"#BFDBFE\" stroke=\"#2563EB\" /><path d=\"M23 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75\" stroke=\"#3B82F6\" /></svg>", "Collaborative", "Mid-session", "Find Someone Who..." },
                    { 16, 1, "Simulated buying and selling interaction practicing target transaction dialogue.", "1. Assign shopkeeper and customer roles.\n2. Use target structure ('How much is this?', 'It is...').\n3. Swap roles after transactions.", 4, true, "Play money, toy items/flashcards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M6 2L3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4z\" fill=\"#BBF7D0\" stroke=\"#16A34A\" /><line x1=\"3\" y1=\"6\" x2=\"21\" y2=\"6\" stroke=\"#15803D\" /><path d=\"M16 10a4 4 0 0 1-8 0\" stroke=\"#15803D\" /></svg>", "Pair Work", "Mid-session", "Roleplay Market" },
                    { 17, 5, "Shooting paper balls into a basket after correctly reading target sound cards.", "1. Student reads flashcard correctly.\n2. If correct, student gets 1 attempt to throw paper ball into basket.\n3. Score points for team.", 3, true, "Wastebasket, paper balls, flashcards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"12\" cy=\"12\" r=\"9\" fill=\"#FFEDD5\" stroke=\"#C2410C\" /><path d=\"M5.6 5.6l12.8 12.8M18.4 5.6L5.6 18.4M12 3v18M3 12h18\" stroke=\"#EA580C\" /></svg>", "Collaborative", "Wrap-up", "Phonics Basketball" },
                    { 18, 5, "Analyzing sets of 4 words/images to identify and justify the non-matching item.", "1. Display 4 words (e.g., Apple, Banana, Dog, Orange).\n2. Students identify non-matching item.\n3. Explain reason in full sentence ('Dog because it is an animal').", 4, false, "Worksheets or slide deck.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"6\" cy=\"6\" r=\"3\" fill=\"#93C5FD\" stroke=\"#1D4ED8\" /><circle cx=\"18\" cy=\"6\" r=\"3\" fill=\"#93C5FD\" stroke=\"#1D4ED8\" /><circle cx=\"6\" cy=\"18\" r=\"3\" fill=\"#93C5FD\" stroke=\"#1D4ED8\" /><rect x=\"15\" y=\"15\" width=\"6\" height=\"6\" fill=\"#FCA5A5\" stroke=\"#DC2626\" /></svg>", "Individual", "Warm-up", "Odd One Out" },
                    { 19, 5, "Arranging scrambled picture cards chronologically and narrating the event sequence.", "1. Hand out mixed picture sets to groups.\n2. Order cards logically.\n3. Present story using transition words (First, Next, Then, Finally).", 5, true, "Sets of 4-6 narrative illustration cards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"2\" y=\"4\" width=\"5\" height=\"7\" rx=\"1\" fill=\"#E2E8F0\" stroke=\"#475569\" /><rect x=\"9.5\" y=\"4\" width=\"5\" height=\"7\" rx=\"1\" fill=\"#CBD5E1\" stroke=\"#334155\" /><rect x=\"17\" y=\"4\" width=\"5\" height=\"7\" rx=\"1\" fill=\"#94A3B8\" stroke=\"#1E293B\" /><path d=\"M4 16h16M16 12l4 4-4 4\" stroke=\"#0284C7\" stroke-width=\"2\" /></svg>", "Collaborative", "Mid-session", "Story Sequencing Cards" },
                    { 20, 10, "Team writing challenge listening to spoken phrases passed along team lines.", "1. Line up teams facing board.\n2. Teacher whispers phrase to back student.\n3. Whisper forward; front student writes sentence on board.", 4, true, "Whiteboards and markers for team leaders.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M17 3a2.828 2.828 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5L17 3z\" fill=\"#C7D2FE\" stroke=\"#4338CA\" /></svg>", "Collaborative", "Wrap-up", "Dictation Relay" },
                    { 21, 3, "Deductive yes/no questioning game to identify a hidden flashcard or object.", "1. Select mystery item/card.\n2. Class asks up to 20 Yes/No questions ('Is it big?', 'Can it fly?').\n3. Guess item before running out of attempts.", 4, true, "Secret card or item in box.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"12\" cy=\"12\" r=\"9\" fill=\"#FEF08A\" stroke=\"#CA8A04\" /><path d=\"M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3M12 17h.01\" stroke=\"#854D0E\" stroke-width=\"2.5\" /></svg>", "Whole Class", "Warm-up", "20 Questions" },
                    { 22, 5, "Spelling continuity game starting new words with the previous word's ending letter.", "1. First student says word (e.g., 'Ca**t**').\n2. Next student creates word starting with 'T' ('**T**rage**d**y').\n3. Continue chain around class without repeating.", 5, true, "Whiteboard or paper.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71\" stroke=\"#0284C7\" /><path d=\"M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71\" stroke=\"#0369A1\" /></svg>", "Whole Class", "Wrap-up", "Word Chain / Last Letter" },
                    { 23, 3, "Guiding a blindfolded classmate through physical markers using directional English.", "1. Blindfold one student in pair.\n2. Partner gives instructions ('Take 2 steps forward', 'Turn left').\n3. Navigate safely to finish line.", 5, true, "Blindfold, cones or soft obstacles.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7z\" fill=\"#FECACA\" stroke=\"#DC2626\" /><line x1=\"2\" y1=\"2\" x2=\"22\" y2=\"22\" stroke=\"#991B1B\" stroke-width=\"2.5\" /></svg>", "Pair Work", "Mid-session", "Blindfold Obstacle Course" },
                    { 24, 4, "Sorting flashcards rapidly into semantic category headers under timer pressure.", "1. Place headers on table (Animals, Food, Jobs).\n2. Pairs race against 60-second clock to sort mixed cards correctly.\n3. Read out sorted sets.", 4, true, "Category headers, flashcard sets, timer.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"3\" y=\"3\" width=\"8\" height=\"8\" rx=\"1\" fill=\"#A5F3FC\" stroke=\"#0891B2\" /><rect x=\"13\" y=\"3\" width=\"8\" height=\"8\" rx=\"1\" fill=\"#FDE68A\" stroke=\"#D97706\" /><rect x=\"3\" y=\"13\" width=\"8\" height=\"8\" rx=\"1\" fill=\"#BBF7D0\" stroke=\"#16A34A\" /><rect x=\"13\" y=\"13\" width=\"8\" height=\"8\" rx=\"1\" fill=\"#FBCFE8\" stroke=\"#DB2777\" /></svg>", "Pair Work", "Mid-session", "Categories Speed Matching" },
                    { 25, 5, "Grid reading game where claimed squares require accurate phoneme pronunciation.", "1. Players take turns selecting a square.\n2. Must pronounce phoneme or read word in square correctly to place X or O.\n3. Connect 3 in a row to win.", 3, true, "Laminated 3x3 phonics grids, dry-erase markers.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M9 3v18M15 3v18M3 9h18M3 15h18\" stroke=\"#64748B\" stroke-width=\"2\" /><path d=\"M4 5l4 4M8 5l-4 4\" stroke=\"#EF4444\" stroke-width=\"2\" /><circle cx=\"19\" cy=\"19\" r=\"2\" stroke=\"#3B82F6\" stroke-width=\"2\" /></svg>", "Pair Work", "Warm-up", "Phonics Tic-Tac-Toe" },
                    { 26, 12, "Stacking plastic bricks with printed words to construct valid sentence structures.", "1. Distribute colored bricks labeled with Nouns, Verbs, Adjectives.\n2. Connect bricks physically in correct syntactic order.\n3. Write resulting sentence in notebook.", 4, false, "Interlocking bricks with word stickers attached.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"2\" y=\"14\" width=\"20\" height=\"7\" rx=\"1\" fill=\"#60A5FA\" stroke=\"#2563EB\" /><rect x=\"5\" y=\"7\" width=\"14\" height=\"7\" rx=\"1\" fill=\"#F87171\" stroke=\"#DC2626\" /><rect x=\"8\" y=\"2\" width=\"8\" height=\"5\" rx=\"1\" fill=\"#34D399\" stroke=\"#059669\" /></svg>", "Pair Work", "Mid-session", "Sentence Building Blocks" },
                    { 27, 3, "Silent speech recognition focusing on mouth shapes and phoneme articulation.", "1. Teacher or student silently mouths a target word without voice.\n2. Class observes lip movements.\n3. First to identify and shout word aloud with correct pronunciation wins.", 3, true, "Vocabulary target list.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M2 12s4.5 4 10 4 10-4 10-4-4.5-4-10-4-10 4-10 4z\" fill=\"#FCA5A5\" stroke=\"#E11D48\" /><path d=\"M6 12c2 1 4 1.5 6 1.5s4-.5 6-1.5\" stroke=\"#9F1239\" /></svg>", "Whole Class", "Warm-up", "Lip Reading Challenge" },
                    { 28, 3, "Headband card guessing game asking classmates yes/no identity questions.", "1. Attach unknown character/animal card to student's forehead.\n2. Student asks peers questions ('Am I a mammal?', 'Do I live in water?').\n3. Deduce identity.", 5, false, "Elastic headbands, sticky note character cards.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"12\" cy=\"14\" r=\"6\" fill=\"#FED7AA\" stroke=\"#EA580C\" /><rect x=\"8\" y=\"2\" width=\"8\" height=\"6\" rx=\"1\" fill=\"#FEF08A\" stroke=\"#CA8A04\" /><text x=\"12\" y=\"6.5\" font-size=\"5\" text-anchor=\"middle\" fill=\"#854D0E\">?</text></svg>", "Individual", "Mid-session", "Who Am I?" },
                    { 29, 4, "Timed visual puzzle scanning to identify target spelling words in a grid.", "1. Hand out word search grids face down.\n2. Start timer; students find and highlight vocabulary words.\n3. First to find all target words accurately wins.", 4, false, "Printed word search puzzles, highlighters.", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><circle cx=\"11\" cy=\"11\" r=\"7\" fill=\"#E0F2FE\" stroke=\"#0284C7\" /><line x1=\"21\" y1=\"21\" x2=\"16.65\" y2=\"16.65\" stroke=\"#0369A1\" stroke-width=\"2.5\" /></svg>", "Individual", "Wrap-up", "Word Search Race" },
                    { 30, 5, "Bidding game buying correct sentences while avoiding intentional grammatical errors.", "1. Give student groups $100 play money.\n2. Display sentences one by one.\n3. Groups bid on sentences they believe are grammatically correct. Group with most correct sentences wins.", 5, true, "Fake currency, list of 10 sentences (some correct, some incorrect).", "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"24\" height=\"24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"M14 13l5 5M16 11l4-4M6 13l8-8 3 3-8 8z\" fill=\"#FEF08A\" stroke=\"#CA8A04\" /><rect x=\"3\" y=\"18\" width=\"8\" height=\"4\" rx=\"1\" fill=\"#E2E8F0\" stroke=\"#475569\" /></svg>", "Collaborative", "Wrap-up", "Grammar Auction" }
                });

            migrationBuilder.InsertData(
                table: "Classrooms",
                columns: new[] { "Id", "Grade", "Name" },
                values: new object[,]
                {
                    { 1, 3, "A" },
                    { 2, 3, "B" },
                    { 3, 4, "A" },
                    { 4, 4, "B" },
                    { 5, 5, "A" },
                    { 6, 5, "B" }
                });

            migrationBuilder.InsertData(
                table: "CompetencyCriteria",
                columns: new[] { "Id", "Category", "DisplayOrder", "LessonPlanId", "Name" },
                values: new object[,]
                {
                    { 1, "Reading", 1, null, "Accuracy" },
                    { 2, "Reading", 2, null, "Fluency" },
                    { 3, "Reading", 3, null, "Intonation" },
                    { 4, "Reading", 4, null, "Decoding" },
                    { 5, "Oral Interaction", 5, null, "Spontaneity" },
                    { 6, "Oral Interaction", 6, null, "Vocabulary Usage" },
                    { 7, "Oral Interaction", 7, null, "Grammatical Accuracy" },
                    { 8, "Oral Interaction", 8, null, "Turn-taking" },
                    { 9, "Oral Comprehension", 9, null, "Listening for Gist" },
                    { 10, "Oral Comprehension", 10, null, "Identifying Key Details" },
                    { 11, "Oral Comprehension", 11, null, "Following Instructions" },
                    { 12, "Oral Comprehension", 12, null, "Inferencing Meaning" },
                    { 13, "Written Expression", 13, null, "Handwriting/Neatness" },
                    { 14, "Written Expression", 14, null, "Spelling & Punctuation" },
                    { 15, "Written Expression", 15, null, "Sentence Structure" },
                    { 16, "Written Expression", 16, null, "Content Relevance" }
                });

            migrationBuilder.InsertData(
                table: "GeneralSettings",
                columns: new[] { "Id", "ColorStyle", "Language", "MasterAudioVolume", "Resolution", "Theme" },
                values: new object[] { 1, 0, 0, 80, 3, 0 });

            migrationBuilder.InsertData(
                table: "SchoolBooks",
                columns: new[] { "Id", "DateAdded", "FilePath", "GradeLevel", "IsBundled", "LastPageRead", "Title" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 10, 24, 22, 59, 4, 634, DateTimeKind.Utc).AddTicks(4120), "assets\\books\\3ap.pdf", "3AP", true, 1, "English 3AP Textbook" },
                    { 2, new DateTime(2026, 10, 24, 22, 59, 4, 634, DateTimeKind.Utc).AddTicks(4124), "assets\\books\\4ap.pdf", "4AP", true, 1, "English 4AP Textbook" },
                    { 3, new DateTime(2026, 10, 24, 22, 59, 4, 634, DateTimeKind.Utc).AddTicks(4126), "assets\\books\\5ap.pdf", "5AP", true, 1, "English 5AP Textbook" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomDesks_ClassroomId_RowIndex_ColumnIndex_TableSide",
                table: "ClassroomDesks",
                columns: new[] { "ClassroomId", "RowIndex", "ColumnIndex", "TableSide" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyCriteria_LessonPlanId",
                table: "CompetencyCriteria",
                column: "LessonPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyCompetencyTracking_CompetencyCriterionId",
                table: "DailyCompetencyTracking",
                column: "CompetencyCriterionId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyCompetencyTracking_PupilId",
                table: "DailyCompetencyTracking",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamModel_ClassroomId",
                table: "ExamModel",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonResources_SessionModelId",
                table: "LessonResources",
                column: "SessionModelId");

            migrationBuilder.CreateIndex(
                name: "IX_PupilAbsences_PupilId_AbsenceDate",
                table: "PupilAbsences",
                columns: new[] { "PupilId", "AbsenceDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pupils_ClassroomId",
                table: "Pupils",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSlots_ClassroomId",
                table: "ScheduleSlots",
                column: "ClassroomId");

            migrationBuilder.CreateIndex(
                name: "IX_SeatingAssignments_DeskId",
                table: "SeatingAssignments",
                column: "DeskId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_SequenceId",
                table: "Sections",
                column: "SequenceId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_SequenceModelId",
                table: "Sections",
                column: "SequenceModelId");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SectionId",
                table: "Sessions",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SectionModelId",
                table: "Sessions",
                column: "SectionModelId");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingCards_SessionModelId",
                table: "TeachingCards",
                column: "SessionModelId");

            migrationBuilder.CreateIndex(
                name: "IX_VacationPeriods_AcademicYearSettingId",
                table: "VacationPeriods",
                column: "AcademicYearSettingId");

            migrationBuilder.CreateIndex(
                name: "IX_Worksheets_SessionModelId",
                table: "Worksheets",
                column: "SessionModelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountSettings");

            migrationBuilder.DropTable(
                name: "Activities");

            migrationBuilder.DropTable(
                name: "DailyCompetencyTracking");

            migrationBuilder.DropTable(
                name: "ExamModel");

            migrationBuilder.DropTable(
                name: "GeneralSettings");

            migrationBuilder.DropTable(
                name: "LessonResources");

            migrationBuilder.DropTable(
                name: "MediaItems");

            migrationBuilder.DropTable(
                name: "Notes");

            migrationBuilder.DropTable(
                name: "PupilAbsences");

            migrationBuilder.DropTable(
                name: "ScheduleSlots");

            migrationBuilder.DropTable(
                name: "SchoolBooks");

            migrationBuilder.DropTable(
                name: "SeatingAssignments");

            migrationBuilder.DropTable(
                name: "SecuritySettings");

            migrationBuilder.DropTable(
                name: "StorageSettings");

            migrationBuilder.DropTable(
                name: "StudentMarks");

            migrationBuilder.DropTable(
                name: "TeachingCards");

            migrationBuilder.DropTable(
                name: "VacationPeriods");

            migrationBuilder.DropTable(
                name: "Worksheets");

            migrationBuilder.DropTable(
                name: "CompetencyCriteria");

            migrationBuilder.DropTable(
                name: "ClassroomDesks");

            migrationBuilder.DropTable(
                name: "Pupils");

            migrationBuilder.DropTable(
                name: "AcademicYearSettings");

            migrationBuilder.DropTable(
                name: "Sessions");

            migrationBuilder.DropTable(
                name: "lessonPlans");

            migrationBuilder.DropTable(
                name: "Classrooms");

            migrationBuilder.DropTable(
                name: "Sections");

            migrationBuilder.DropTable(
                name: "Sequences");
        }
    }
}

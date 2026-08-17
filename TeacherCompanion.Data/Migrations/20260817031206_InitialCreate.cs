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
                    SelectedGrade = table.Column<string>(type: "TEXT", nullable: false),
                    EncryptedApiToken = table.Column<string>(type: "TEXT", nullable: false),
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
                    Timing = table.Column<string>(type: "TEXT", nullable: false),
                    TaskType = table.Column<string>(type: "TEXT", nullable: false),
                    GradeLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    ModalType = table.Column<string>(type: "TEXT", nullable: false)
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
                name: "Competencies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competencies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExamDrafts",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    SelectedClassroomId = table.Column<int>(type: "INTEGER", nullable: false),
                    Grade = table.Column<string>(type: "TEXT", nullable: false),
                    Trimester = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastModified = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DraftJsonData = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamDrafts", x => x.Id);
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
                name: "Notes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NoteTitle = table.Column<string>(type: "TEXT", nullable: false),
                    NoteContent = table.Column<string>(type: "TEXT", nullable: false)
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
                    SequenceTitle = table.Column<string>(type: "TEXT", nullable: false)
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
                name: "Worksheets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SessionModelId = table.Column<int>(type: "INTEGER", nullable: false),
                    WorksheetTitle = table.Column<string>(type: "TEXT", nullable: false),
                    TargetGrade = table.Column<string>(type: "TEXT", nullable: false),
                    IsActiveWorksheet = table.Column<bool>(type: "INTEGER", nullable: false),
                    LayoutMode = table.Column<int>(type: "INTEGER", nullable: false),
                    ShowPupilNameField = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowDateField = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowMarkField = table.Column<bool>(type: "INTEGER", nullable: false),
                    TotalMarkScore = table.Column<int>(type: "INTEGER", nullable: false),
                    RawTasksJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Worksheets", x => x.Id);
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
                name: "Pupils",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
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
                name: "ActivityCompetencies",
                columns: table => new
                {
                    ActivityId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompetencyId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityCompetencies", x => new { x.ActivityId, x.CompetencyId });
                    table.ForeignKey(
                        name: "FK_ActivityCompetencies_Activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "Activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActivityCompetencies_Competencies_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "Competencies",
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
                    SequenceId = table.Column<int>(type: "INTEGER", nullable: true)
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
                    AcademicYear = table.Column<string>(type: "varchar(20)", nullable: false),
                    ReadingAndSongsMark = table.Column<double>(type: "REAL", nullable: true),
                    WrittenExpressionMark = table.Column<double>(type: "REAL", nullable: true),
                    OralInteractionMark = table.Column<double>(type: "REAL", nullable: true),
                    ExamMark = table.Column<double>(type: "REAL", nullable: true),
                    SelectedParticipationGrade = table.Column<string>(type: "char(1)", nullable: false),
                    SelectedAttendanceGrade = table.Column<string>(type: "char(1)", nullable: false),
                    SelectedEffortGrade = table.Column<string>(type: "char(1)", nullable: false),
                    SelectedHomeworkGrade = table.Column<string>(type: "char(1)", nullable: false),
                    SelectedBehaviorGrade = table.Column<string>(type: "char(1)", nullable: false),
                    SelectedRespectGrade = table.Column<string>(type: "char(1)", nullable: false)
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
                name: "MediaSupports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FilePath = table.Column<string>(type: "TEXT", nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    TargetWord = table.Column<string>(type: "TEXT", nullable: false),
                    TargetLetterOrSound = table.Column<string>(type: "TEXT", nullable: false),
                    SectionModelId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaSupports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaSupports_Sections_SectionModelId",
                        column: x => x.SectionModelId,
                        principalTable: "Sections",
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
                name: "WordDictionaries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Word = table.Column<string>(type: "TEXT", nullable: false),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    PhonicSound = table.Column<string>(type: "TEXT", nullable: false),
                    Level = table.Column<string>(type: "TEXT", nullable: false),
                    SectionModelId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordDictionaries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WordDictionaries_Sections_SectionModelId",
                        column: x => x.SectionModelId,
                        principalTable: "Sections",
                        principalColumn: "Id");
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
                    Domains = table.Column<string>(type: "TEXT", nullable: false),
                    TargetCompetence = table.Column<string>(type: "TEXT", nullable: false),
                    SessionObjective = table.Column<string>(type: "TEXT", nullable: false),
                    SubsidiaryObjective = table.Column<string>(type: "TEXT", nullable: false),
                    AnticipatedProblems = table.Column<string>(type: "TEXT", nullable: false),
                    Solutions = table.Column<string>(type: "TEXT", nullable: false),
                    Materials = table.Column<string>(type: "TEXT", nullable: false),
                    IntellectualCompetency = table.Column<string>(type: "TEXT", nullable: false),
                    MethodologicalCompetency = table.Column<string>(type: "TEXT", nullable: false),
                    CommunicativeCompetency = table.Column<string>(type: "TEXT", nullable: false),
                    PersonalSocialCompetency = table.Column<string>(type: "TEXT", nullable: false),
                    WarmerTiming = table.Column<string>(type: "TEXT", nullable: false),
                    WarmerActivities = table.Column<string>(type: "TEXT", nullable: false),
                    WarmerInteraction = table.Column<string>(type: "TEXT", nullable: false),
                    InstallTiming = table.Column<string>(type: "TEXT", nullable: false),
                    InstallActivities = table.Column<string>(type: "TEXT", nullable: false),
                    InstallInteraction = table.Column<string>(type: "TEXT", nullable: false),
                    AssessmentTiming = table.Column<string>(type: "TEXT", nullable: false),
                    AssessmentActivities = table.Column<string>(type: "TEXT", nullable: false),
                    AssessmentInteraction = table.Column<string>(type: "TEXT", nullable: false)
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

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[,]
                {
                    { 1, "Teacher plays audio or makes a sound from a corner. Pupils listen and identify or point to the origin location.", 3, "WhereIsTheSoundModal", "Individual", "Warm-up", "أين الصوت؟ (Where is the Sound?)" },
                    { 2, "Teacher says a phonics sound or word at varying pitches/volumes; pupils echo back matching the volume and tone.", 3, "SoundEchoModal", "Collaborative", "Warm-up", "صدى الأصوات (Sound Echo)" },
                    { 3, "Teacher calls out a phonics sound; pupils quickly write the matching letter on their slate and show it.", 3, "LetterSoundDictationModal", "Individual", "Warm-up", "إملاء صوت الحرف على اللوح (Letter Sound Slate Dictation)" },
                    { 4, "Interactive visual matching game where students link written target words to corresponding images.", 3, "ReadCutMatchModal", "Individual", "Warm-up", "اقرأ، قص، وطابق (Read, Cut, Match)" },
                    { 5, "A vocabulary picture is revealed tile by tile; pupils guess the English word before it fully uncovers.", 4, "GuessHiddenPictureModal", "Individual", "Warm-up", "خمن الصورة المخبأة (Guess the Hidden Picture)" },
                    { 6, "Roll digital or physical letter/word cubes to form target unit vocabulary or simple phrases.", 3, "WordCubesModal", "Individual", "Warm-up", "مكعبات الكلمات (Word Cubes)" },
                    { 7, "Spin the interactive alphabet wheel; pupils name an object or sound starting with the selected letter.", 4, "AlphabetWheelModal", "Individual", "Warm-up", "عجلة الحروف الأبجدية (Alphabet Wheel)" },
                    { 8, "Quick gesture and action routine where pupils respond physically to target action verbs or commands.", 3, "SpeedGestureQuizModal", "Collaborative", "Warm-up", "اختبار السرعة والإيماءات (Speed & Gesture Quiz)" },
                    { 9, "Pupils catch floating or called-out letters to complete a target word before time runs out.", 4, "LetterCatchModal", "Collaborative", "Warm-up", "صيد الحروف (Letter Catch)" },
                    { 10, "Build a vocabulary tree by adding sub-words, phonics patterns, or category items onto branches.", 4, "WordGrowthTreeModal", "Collaborative", "Warm-up", "شجرة نمو الكلمات (Word Growth Tree)" },
                    { 11, "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.", 4, "GuessHiddenPictureModal", "Collaborative", "Mid-session", "صائد الكلمات على السبورة (Fly Swatter / Board Race)" },
                    { 12, "Displays 5 vocabulary cards. Pupils close eyes, teacher removes one card, and pupils identify the missing word.", 3, "GuessHiddenPictureModal", "Individual", "Mid-session", "ما هو الشيء المفقود؟ (What's Missing? - Kim's Game)" },
                    { 13, "Covers a vocabulary image behind a numbered tile grid. Correct student answers unlock tiles to reveal the hidden image.", 3, "GuessHiddenPictureModal", "Collaborative", "Mid-session", "كشف الصورة المخبأة (3x3 Picture Unmask)" },
                    { 14, "Displays digital cards that flip when clicked to reveal picture/text pairs alongside TTS pronunciation.", 3, "ReadCutMatchModal", "Individual", "Mid-session", "بطاقات المفردات تفاعلية (Interactive Visual Flashcards)" },
                    { 15, "A digital card grid where students choose numbers to flip and match audio/images with written words.", 4, "ReadCutMatchModal", "Collaborative", "Mid-session", "شريحة الذاكرة التفاعلية (Digital Memory Match Grid)" },
                    { 16, "A student acts out an action verb (swimming, writing, eating) without speaking while the class guesses in English.", 4, "SpeedGestureQuizModal", "Collaborative", "Mid-session", "مثل وخمن الحركة (Act & Guess - Charades)" },
                    { 17, "Displays scrambled letter badges. Students reorder them using word cubes to spell target vocabulary.", 5, "WordCubesModal", "Individual", "Mid-session", "إعادة ترتيب الحروف (Letter / Word Unscramble)" },
                    { 18, "Displays 4 items (three animals and one school item). Students spot the odd item and explain why in English.", 5, "SpeedGestureQuizModal", "Individual", "Mid-session", "العنصر الدخيل (Odd One Out)" },
                    { 19, "Pupils use a pencil and pencil-case to act out prepositions following teacher commands ('Put pencil ON box').", 3, "SpeedGestureQuizModal", "Individual", "Mid-session", "تطبيق حروف الجر (Preposition Freeze - TPR)" },
                    { 20, "Digital view displaying images and word labels; teacher matches target pairs based on student answers.", 4, "ReadCutMatchModal", "Individual", "Mid-session", "طابق الكلمة بالصورة (Word-Picture Drag & Match)" },
                    { 21, "Teacher reads a short story; students stand up or raise hands whenever they hear a specific target phonics sound.", 4, "WhereIsTheSoundModal", "Individual", "Mid-session", "مكافحة الصوت المستهدف (Phonics Sound Detectives)" },
                    { 22, "Half the class receives picture cards, half receive word cards. They ask questions ('Do you have...?') to find their partner.", 5, "ReadCutMatchModal", "Collaborative", "Mid-session", "ابحث عن الشريك (Find Your Partner - Info Gap)" },
                    { 23, "Teacher says a word or sound; every student writes it on their personal mini slate and raises it simultaneously.", 3, "LetterSoundDictationModal", "Individual", "Conclusion", "إملاء الألواح السريع (Show-Me Slate Drill)" },
                    { 24, "Before leaving, each pupil must state 1 new English word or sound learned during today's lesson.", 3, "WordGrowthTreeModal", "Individual", "Conclusion", "تذكرة الخروج (Exit Ticket - Pass Word)" },
                    { 25, "Students pair up to build short vocabulary branches before presenting summarized answers to the class.", 5, "WordGrowthTreeModal", "Collaborative", "Conclusion", "فكر وناقش ثم شارك (Think-Pair-Share Tree)" },
                    { 26, "Teacher displays 3 short sentences based on the lesson; students spot which sentence contains false vocabulary/grammar.", 5, "SpeedGestureQuizModal", "Individual", "Conclusion", "حقيقتان وكذبة (Two Truths & One Lie)" },
                    { 27, "Quick activity sheet where students match and color objects based on a short written prompt.", 3, "ReadCutMatchModal", "Individual", "Conclusion", "اقرأ ولون (Read & Color Check)" },
                    { 28, "Display simple sentences missing key target letters; students catch missing letters to complete the words.", 4, "LetterCatchModal", "Individual", "Conclusion", "أكمل الفراغ السريع (Fill-in-the-Blank Speed Check)" },
                    { 29, "Music plays while pupils pass a paper snowball; when it stops, the holder echoes back a phonics question to answer.", 4, "SoundEchoModal", "Collaborative", "Conclusion", "كرة الثلج للمراجعة (Snowball Toss Sound Echo)" },
                    { 30, "Rotates flashcard review prompts on screen every 60 seconds with a chime signaling pupils to swap and quiz.", 5, "ReadCutMatchModal", "Collaborative", "Conclusion", "تبادل البطاقات التفاعلي (Digital Quiz-Quiz-Trade)" }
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
                table: "Competencies",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Oral Production / Interaction" },
                    { 2, "Listening Comprehension" },
                    { 3, "Reading Comprehension" },
                    { 4, "Written Production" }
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
                table: "SchoolBooks",
                columns: new[] { "Id", "DateAdded", "FilePath", "GradeLevel", "IsBundled", "LastPageRead", "Title" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 8, 17, 3, 12, 5, 249, DateTimeKind.Utc).AddTicks(5752), "assets\\books\\3ap.pdf", "3AP", true, 1, "English 3AP Textbook" },
                    { 2, new DateTime(2026, 8, 17, 3, 12, 5, 249, DateTimeKind.Utc).AddTicks(5755), "assets\\books\\4ap.pdf", "4AP", true, 1, "English 4AP Textbook" },
                    { 3, new DateTime(2026, 8, 17, 3, 12, 5, 249, DateTimeKind.Utc).AddTicks(5757), "assets\\books\\5ap.pdf", "5AP", true, 1, "English 5AP Textbook" }
                });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 1, 2 },
                    { 2, 1 },
                    { 2, 2 },
                    { 3, 2 },
                    { 3, 4 },
                    { 4, 3 },
                    { 4, 4 },
                    { 5, 1 },
                    { 5, 3 },
                    { 6, 3 },
                    { 6, 4 },
                    { 7, 1 },
                    { 7, 2 },
                    { 8, 1 },
                    { 8, 2 },
                    { 9, 3 },
                    { 9, 4 },
                    { 10, 1 },
                    { 10, 4 },
                    { 11, 2 },
                    { 11, 3 },
                    { 12, 1 },
                    { 12, 3 },
                    { 13, 1 },
                    { 13, 3 },
                    { 14, 2 },
                    { 14, 3 },
                    { 15, 2 },
                    { 15, 3 },
                    { 16, 1 },
                    { 17, 3 },
                    { 17, 4 },
                    { 18, 1 },
                    { 18, 3 },
                    { 19, 2 },
                    { 20, 3 },
                    { 21, 2 },
                    { 22, 1 },
                    { 23, 2 },
                    { 23, 4 },
                    { 24, 1 },
                    { 25, 1 },
                    { 26, 3 },
                    { 27, 3 },
                    { 27, 4 },
                    { 28, 3 },
                    { 28, 4 },
                    { 29, 1 },
                    { 29, 2 },
                    { 30, 1 },
                    { 30, 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityCompetencies_CompetencyId",
                table: "ActivityCompetencies",
                column: "CompetencyId");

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
                name: "IX_ExamDrafts_SelectedClassroomId_Grade_Trimester",
                table: "ExamDrafts",
                columns: new[] { "SelectedClassroomId", "Grade", "Trimester" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonResources_SessionModelId",
                table: "LessonResources",
                column: "SessionModelId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaSupports_SectionModelId",
                table: "MediaSupports",
                column: "SectionModelId");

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
                name: "IX_WordDictionaries_Level",
                table: "WordDictionaries",
                column: "Level");

            migrationBuilder.CreateIndex(
                name: "IX_WordDictionaries_SectionModelId",
                table: "WordDictionaries",
                column: "SectionModelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountSettings");

            migrationBuilder.DropTable(
                name: "ActivityCompetencies");

            migrationBuilder.DropTable(
                name: "DailyCompetencyTracking");

            migrationBuilder.DropTable(
                name: "ExamDrafts");

            migrationBuilder.DropTable(
                name: "GeneralSettings");

            migrationBuilder.DropTable(
                name: "LessonResources");

            migrationBuilder.DropTable(
                name: "MediaSupports");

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
                name: "WordDictionaries");

            migrationBuilder.DropTable(
                name: "Worksheets");

            migrationBuilder.DropTable(
                name: "Activities");

            migrationBuilder.DropTable(
                name: "Competencies");

            migrationBuilder.DropTable(
                name: "CompetencyCriteria");

            migrationBuilder.DropTable(
                name: "ClassroomDesks");

            migrationBuilder.DropTable(
                name: "Pupils");

            migrationBuilder.DropTable(
                name: "Sessions");

            migrationBuilder.DropTable(
                name: "AcademicYearSettings");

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

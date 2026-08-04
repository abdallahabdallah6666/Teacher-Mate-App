using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddStudentMarksTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentMarks",
                columns: table => new
                {
                    PupilID = table.Column<int>(type: "int", nullable: false),
                    Semester = table.Column<int>(type: "int", nullable: false),
                    AcademicYear = table.Column<string>(type: "varchar(20)", nullable: false),
                    ReadingAndSongsMark = table.Column<double>(type: "float", nullable: true),
                    WrittenExpressionMark = table.Column<double>(type: "float", nullable: true),
                    OralInteractionMark = table.Column<double>(type: "float", nullable: true),
                    ExamMark = table.Column<double>(type: "float", nullable: true),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentMarks");
        }
    }
}

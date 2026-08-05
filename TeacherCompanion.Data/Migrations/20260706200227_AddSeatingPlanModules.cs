using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddSeatingPlanModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomDesks",
                columns: table => new
                {
                    DeskId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassroomId = table.Column<int>(type: "int", nullable: false),
                    RowIndex = table.Column<int>(type: "int", nullable: false),
                    ColumnIndex = table.Column<int>(type: "int", nullable: false),
                    TableSide = table.Column<int>(type: "int", nullable: false)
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
                name: "SeatingAssignments",
                columns: table => new
                {
                    PupilId = table.Column<int>(type: "int", nullable: false),
                    AcademicYear = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DeskId = table.Column<int>(type: "int", nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomDesks_ClassroomId_RowIndex_ColumnIndex_TableSide",
                table: "ClassroomDesks",
                columns: new[] { "ClassroomId", "RowIndex", "ColumnIndex", "TableSide" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SeatingAssignments_DeskId",
                table: "SeatingAssignments",
                column: "DeskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SeatingAssignments");

            migrationBuilder.DropTable(
                name: "ClassroomDesks");
        }
    }
}

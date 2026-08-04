using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddWorksheetsTasksTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Worksheets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionModelId = table.Column<int>(type: "int", nullable: false),
                    WorksheetTitle = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TargetGrade = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActiveWorksheet = table.Column<bool>(type: "bit", nullable: false),
                    LayoutMode = table.Column<int>(type: "int", nullable: false),
                    ShowPupilNameField = table.Column<bool>(type: "bit", nullable: false),
                    ShowDateField = table.Column<bool>(type: "bit", nullable: false),
                    ShowMarkField = table.Column<bool>(type: "bit", nullable: false),
                    TotalMarkScore = table.Column<int>(type: "int", nullable: false),
                    RawTasksJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Worksheets", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Worksheets");
        }
    }
}

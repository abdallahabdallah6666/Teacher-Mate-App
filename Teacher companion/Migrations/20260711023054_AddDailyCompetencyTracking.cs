using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyCompetencyTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompetencyCriteria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Category = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyCriteria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailyCompetencyTracking",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PupilId = table.Column<int>(type: "int", nullable: false),
                    CompetencyCriterionId = table.Column<int>(type: "int", nullable: false),
                    TrackingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SkillLevel = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "datetime2", nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_DailyCompetencyTracking_CompetencyCriterionId",
                table: "DailyCompetencyTracking",
                column: "CompetencyCriterionId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyCompetencyTracking_PupilId",
                table: "DailyCompetencyTracking",
                column: "PupilId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailyCompetencyTracking");

            migrationBuilder.DropTable(
                name: "CompetencyCriteria");
        }
    }
}

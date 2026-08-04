using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class createlessonplantable1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LessonPlanId",
                table: "CompetencyCriteria",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "lessonPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LessonDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClassroomId = table.Column<int>(type: "int", nullable: false),
                    Semester = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lessonPlans", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 1,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 2,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 3,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 4,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 5,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 6,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 7,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 8,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 9,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 10,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 11,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 12,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 13,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 14,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 15,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.UpdateData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 16,
                column: "LessonPlanId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyCriteria_LessonPlanId",
                table: "CompetencyCriteria",
                column: "LessonPlanId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompetencyCriteria_lessonPlans_LessonPlanId",
                table: "CompetencyCriteria",
                column: "LessonPlanId",
                principalTable: "lessonPlans",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompetencyCriteria_lessonPlans_LessonPlanId",
                table: "CompetencyCriteria");

            migrationBuilder.DropTable(
                name: "lessonPlans");

            migrationBuilder.DropIndex(
                name: "IX_CompetencyCriteria_LessonPlanId",
                table: "CompetencyCriteria");

            migrationBuilder.DropColumn(
                name: "LessonPlanId",
                table: "CompetencyCriteria");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateExamTable4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClassroomId1",
                table: "Exams",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 10, 10, 51, 555, DateTimeKind.Utc).AddTicks(8272));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 10, 10, 51, 555, DateTimeKind.Utc).AddTicks(8277));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 10, 10, 51, 555, DateTimeKind.Utc).AddTicks(8279));

            migrationBuilder.CreateIndex(
                name: "IX_Exams_ClassroomId1",
                table: "Exams",
                column: "ClassroomId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_Classrooms_ClassroomId1",
                table: "Exams",
                column: "ClassroomId1",
                principalTable: "Classrooms",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Exams_Classrooms_ClassroomId1",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_ClassroomId1",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ClassroomId1",
                table: "Exams");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 2, 40, 57, 739, DateTimeKind.Utc).AddTicks(8307));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 2, 40, 57, 739, DateTimeKind.Utc).AddTicks(8341));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 2, 40, 57, 739, DateTimeKind.Utc).AddTicks(8343));
        }
    }
}

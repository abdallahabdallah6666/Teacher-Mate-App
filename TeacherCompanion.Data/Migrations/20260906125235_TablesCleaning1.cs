using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class TablesCleaning1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Exams_Classrooms_ClassroomId",
                table: "Exams");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Exams",
                table: "Exams");

            migrationBuilder.RenameTable(
                name: "Exams",
                newName: "ExamModel");

            migrationBuilder.RenameIndex(
                name: "IX_Exams_ClassroomId",
                table: "ExamModel",
                newName: "IX_ExamModel_ClassroomId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ExamModel",
                table: "ExamModel",
                column: "Id");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 12, 52, 33, 890, DateTimeKind.Utc).AddTicks(39));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 12, 52, 33, 890, DateTimeKind.Utc).AddTicks(43));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 12, 52, 33, 890, DateTimeKind.Utc).AddTicks(45));

            migrationBuilder.AddForeignKey(
                name: "FK_ExamModel_Classrooms_ClassroomId",
                table: "ExamModel",
                column: "ClassroomId",
                principalTable: "Classrooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExamModel_Classrooms_ClassroomId",
                table: "ExamModel");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ExamModel",
                table: "ExamModel");

            migrationBuilder.RenameTable(
                name: "ExamModel",
                newName: "Exams");

            migrationBuilder.RenameIndex(
                name: "IX_ExamModel_ClassroomId",
                table: "Exams",
                newName: "IX_Exams_ClassroomId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Exams",
                table: "Exams",
                column: "Id");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 10, 43, 7, 940, DateTimeKind.Utc).AddTicks(9609));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 10, 43, 7, 940, DateTimeKind.Utc).AddTicks(9617));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 10, 43, 7, 940, DateTimeKind.Utc).AddTicks(9620));

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_Classrooms_ClassroomId",
                table: "Exams",
                column: "ClassroomId",
                principalTable: "Classrooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

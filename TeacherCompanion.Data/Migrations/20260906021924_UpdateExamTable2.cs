using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateExamTable2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Exams_Sessions_SessionModelId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_SessionModelId",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "SessionModelId",
                table: "Exams");

            migrationBuilder.AddColumn<string>(
                name: "ExamTerm",
                table: "Exams",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 2, 19, 23, 210, DateTimeKind.Utc).AddTicks(2256));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 2, 19, 23, 210, DateTimeKind.Utc).AddTicks(2261));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 2, 19, 23, 210, DateTimeKind.Utc).AddTicks(2264));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExamTerm",
                table: "Exams");

            migrationBuilder.AddColumn<int>(
                name: "SessionModelId",
                table: "Exams",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 1, 11, 38, 371, DateTimeKind.Utc).AddTicks(3232));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 1, 11, 38, 371, DateTimeKind.Utc).AddTicks(3239));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 6, 1, 11, 38, 371, DateTimeKind.Utc).AddTicks(3241));

            migrationBuilder.CreateIndex(
                name: "IX_Exams_SessionModelId",
                table: "Exams",
                column: "SessionModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_Sessions_SessionModelId",
                table: "Exams",
                column: "SessionModelId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class MarksEntryTableUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelectedAttendanceGrade",
                table: "StudentMarks");

            migrationBuilder.DropColumn(
                name: "SelectedBehaviorGrade",
                table: "StudentMarks");

            migrationBuilder.DropColumn(
                name: "SelectedEffortGrade",
                table: "StudentMarks");

            migrationBuilder.DropColumn(
                name: "SelectedHomeworkGrade",
                table: "StudentMarks");

            migrationBuilder.DropColumn(
                name: "SelectedParticipationGrade",
                table: "StudentMarks");

            migrationBuilder.DropColumn(
                name: "SelectedRespectGrade",
                table: "StudentMarks");

            migrationBuilder.AlterColumn<int>(
                name: "Semester",
                table: "StudentMarks",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER")
                .Annotation("Relational:ColumnOrder", 1);

            migrationBuilder.AlterColumn<int>(
                name: "PupilID",
                table: "StudentMarks",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER")
                .Annotation("Relational:ColumnOrder", 0);

            migrationBuilder.AddColumn<string>(
                name: "SelectedObservation",
                table: "StudentMarks",
                type: "TEXT",
                maxLength: 255,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 24, 18, 52, 26, 765, DateTimeKind.Utc).AddTicks(7064));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 24, 18, 52, 26, 765, DateTimeKind.Utc).AddTicks(7068));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 24, 18, 52, 26, 765, DateTimeKind.Utc).AddTicks(7070));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelectedObservation",
                table: "StudentMarks");

            migrationBuilder.AlterColumn<int>(
                name: "Semester",
                table: "StudentMarks",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER")
                .OldAnnotation("Relational:ColumnOrder", 1);

            migrationBuilder.AlterColumn<int>(
                name: "PupilID",
                table: "StudentMarks",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER")
                .OldAnnotation("Relational:ColumnOrder", 0);

            migrationBuilder.AddColumn<string>(
                name: "SelectedAttendanceGrade",
                table: "StudentMarks",
                type: "char(1)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelectedBehaviorGrade",
                table: "StudentMarks",
                type: "char(1)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelectedEffortGrade",
                table: "StudentMarks",
                type: "char(1)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelectedHomeworkGrade",
                table: "StudentMarks",
                type: "char(1)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelectedParticipationGrade",
                table: "StudentMarks",
                type: "char(1)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelectedRespectGrade",
                table: "StudentMarks",
                type: "char(1)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 19, 1, 38, 22, 286, DateTimeKind.Utc).AddTicks(6950));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 19, 1, 38, 22, 286, DateTimeKind.Utc).AddTicks(6955));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 19, 1, 38, 22, 286, DateTimeKind.Utc).AddTicks(6956));
        }
    }
}

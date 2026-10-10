using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateResourcesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelectedGrade",
                table: "AccountSettings");

            migrationBuilder.AddColumn<bool>(
                name: "IsBuiltIn",
                table: "LessonResources",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 10, 10, 0, 58, 29, 747, DateTimeKind.Utc).AddTicks(1844));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 10, 10, 0, 58, 29, 747, DateTimeKind.Utc).AddTicks(1848));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 10, 10, 0, 58, 29, 747, DateTimeKind.Utc).AddTicks(1850));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBuiltIn",
                table: "LessonResources");

            migrationBuilder.AddColumn<string>(
                name: "SelectedGrade",
                table: "AccountSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 9, 24, 4, 20, 16, 574, DateTimeKind.Utc).AddTicks(160));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 9, 24, 4, 20, 16, 574, DateTimeKind.Utc).AddTicks(165));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 9, 24, 4, 20, 16, 574, DateTimeKind.Utc).AddTicks(168));
        }
    }
}

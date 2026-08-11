using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class initialDB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 2, 37, 38, 204, DateTimeKind.Utc).AddTicks(9228));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 2, 37, 38, 204, DateTimeKind.Utc).AddTicks(9234));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 2, 37, 38, 204, DateTimeKind.Utc).AddTicks(9235));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 2, 31, 49, 385, DateTimeKind.Utc).AddTicks(695));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 2, 31, 49, 385, DateTimeKind.Utc).AddTicks(701));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 2, 31, 49, 385, DateTimeKind.Utc).AddTicks(703));
        }
    }
}

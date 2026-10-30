using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class LastMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "SchoolBooks",
                columns: new[] { "Id", "DateAdded", "FilePath", "GradeLevel", "IsBundled", "LastPageRead", "Title" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 10, 29, 5, 33, 55, 637, DateTimeKind.Utc).AddTicks(1347), "assets\\books\\3ap.pdf", "3AP", true, 1, "English 3AP Textbook" },
                    { 2, new DateTime(2026, 10, 29, 5, 33, 55, 637, DateTimeKind.Utc).AddTicks(1351), "assets\\books\\4ap.pdf", "4AP", true, 1, "English 4AP Textbook" },
                    { 3, new DateTime(2026, 10, 29, 5, 33, 55, 637, DateTimeKind.Utc).AddTicks(1353), "assets\\books\\5ap.pdf", "5AP", true, 1, "English 5AP Textbook" }
                });
        }
    }
}

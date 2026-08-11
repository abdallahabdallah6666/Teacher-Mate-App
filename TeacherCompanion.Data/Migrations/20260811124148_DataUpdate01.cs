using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class DataUpdate01 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DateAdded", "FilePath" },
                values: new object[] { new DateTime(2026, 8, 11, 12, 41, 48, 103, DateTimeKind.Utc).AddTicks(1954), "assets\\books\\3ap.pdf" });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DateAdded", "FilePath" },
                values: new object[] { new DateTime(2026, 8, 11, 12, 41, 48, 103, DateTimeKind.Utc).AddTicks(1958), "assets\\books\\4ap.pdf" });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "DateAdded", "FilePath" },
                values: new object[] { new DateTime(2026, 8, 11, 12, 41, 48, 103, DateTimeKind.Utc).AddTicks(1960), "assets\\books\\5ap.pdf" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DateAdded", "FilePath" },
                values: new object[] { new DateTime(2026, 8, 11, 2, 37, 38, 204, DateTimeKind.Utc).AddTicks(9228), "assets/books/3ap.pdf" });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "DateAdded", "FilePath" },
                values: new object[] { new DateTime(2026, 8, 11, 2, 37, 38, 204, DateTimeKind.Utc).AddTicks(9234), "assets/books/4ap.pdf" });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "DateAdded", "FilePath" },
                values: new object[] { new DateTime(2026, 8, 11, 2, 37, 38, 204, DateTimeKind.Utc).AddTicks(9235), "assets/books/5ap.pdf" });
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultRecordRoGeneralSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "GeneralSettings",
                columns: new[] { "Id", "ColorStyle", "Language", "MasterAudioVolume", "Resolution", "Theme" },
                values: new object[] { 1, 0, 0, 80, 3, 0 });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 26, 5, 8, 57, 240, DateTimeKind.Utc).AddTicks(5179));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 26, 5, 8, 57, 240, DateTimeKind.Utc).AddTicks(5183));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 26, 5, 8, 57, 240, DateTimeKind.Utc).AddTicks(5185));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "GeneralSettings",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 24, 23, 40, 26, 373, DateTimeKind.Utc).AddTicks(5482));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 24, 23, 40, 26, 373, DateTimeKind.Utc).AddTicks(5485));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 24, 23, 40, 26, 373, DateTimeKind.Utc).AddTicks(5487));
        }
    }
}

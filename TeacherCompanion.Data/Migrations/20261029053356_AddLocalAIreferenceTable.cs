using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLocalAIreferenceTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "guide_fts",
                columns: table => new
                {
                    file_name = table.Column<string>(type: "TEXT", nullable: false),
                    key_tag = table.Column<string>(type: "TEXT", nullable: false),
                    category = table.Column<string>(type: "TEXT", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: false),
                    content = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_guide_fts", x => x.file_name);
                });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 10, 29, 5, 33, 55, 637, DateTimeKind.Utc).AddTicks(1347));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 10, 29, 5, 33, 55, 637, DateTimeKind.Utc).AddTicks(1351));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 10, 29, 5, 33, 55, 637, DateTimeKind.Utc).AddTicks(1353));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "guide_fts");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 10, 25, 2, 4, 8, 715, DateTimeKind.Utc).AddTicks(1846));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 10, 25, 2, 4, 8, 715, DateTimeKind.Utc).AddTicks(1850));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 10, 25, 2, 4, 8, 715, DateTimeKind.Utc).AddTicks(1852));
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class DataUpdate02 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Avatar = table.Column<int>(type: "INTEGER", nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", nullable: false),
                    LastName = table.Column<string>(type: "TEXT", nullable: false),
                    Wilaya = table.Column<string>(type: "TEXT", nullable: false),
                    SelectedGrade = table.Column<string>(type: "TEXT", nullable: false),
                    EncryptedApiToken = table.Column<string>(type: "TEXT", nullable: false),
                    SchoolsJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GeneralSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Language = table.Column<int>(type: "INTEGER", nullable: false),
                    Theme = table.Column<int>(type: "INTEGER", nullable: false),
                    ColorStyle = table.Column<int>(type: "INTEGER", nullable: false),
                    MasterAudioVolume = table.Column<int>(type: "INTEGER", nullable: false),
                    Resolution = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SecuritySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EncryptedPassword = table.Column<string>(type: "TEXT", nullable: false),
                    AutoLockDuration = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecuritySettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StorageSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PdfOutputDirectory = table.Column<string>(type: "TEXT", nullable: false),
                    LocalAiModelsDirectory = table.Column<string>(type: "TEXT", nullable: false),
                    DatabaseBackupDirectory = table.Column<string>(type: "TEXT", nullable: false),
                    AutoBackupFrequency = table.Column<int>(type: "INTEGER", nullable: false),
                    LastBackupDate = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StorageSettings", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 12, 3, 31, 37, 875, DateTimeKind.Utc).AddTicks(821));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 12, 3, 31, 37, 875, DateTimeKind.Utc).AddTicks(825));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 12, 3, 31, 37, 875, DateTimeKind.Utc).AddTicks(826));

            migrationBuilder.CreateIndex(
                name: "IX_VacationPeriods_AcademicYearSettingId",
                table: "VacationPeriods",
                column: "AcademicYearSettingId");

            migrationBuilder.AddForeignKey(
                name: "FK_VacationPeriods_AcademicYearSettings_AcademicYearSettingId",
                table: "VacationPeriods",
                column: "AcademicYearSettingId",
                principalTable: "AcademicYearSettings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_VacationPeriods_AcademicYearSettings_AcademicYearSettingId",
                table: "VacationPeriods");

            migrationBuilder.DropTable(
                name: "AccountSettings");

            migrationBuilder.DropTable(
                name: "GeneralSettings");

            migrationBuilder.DropTable(
                name: "SecuritySettings");

            migrationBuilder.DropTable(
                name: "StorageSettings");

            migrationBuilder.DropIndex(
                name: "IX_VacationPeriods_AcademicYearSettingId",
                table: "VacationPeriods");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 12, 41, 48, 103, DateTimeKind.Utc).AddTicks(1954));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 12, 41, 48, 103, DateTimeKind.Utc).AddTicks(1958));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 11, 12, 41, 48, 103, DateTimeKind.Utc).AddTicks(1960));
        }
    }
}

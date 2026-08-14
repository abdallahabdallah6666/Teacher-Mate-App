using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class DataUpdate04 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LocalAiModelsDirectory",
                table: "StorageSettings");

            migrationBuilder.AddColumn<bool>(
                name: "IsAutoBackupEnabled",
                table: "StorageSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "LastBackupSizeBytes",
                table: "StorageSettings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxBackupRetentionCount",
                table: "StorageSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 13, 23, 49, 53, 399, DateTimeKind.Utc).AddTicks(8360));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 13, 23, 49, 53, 399, DateTimeKind.Utc).AddTicks(8364));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 13, 23, 49, 53, 399, DateTimeKind.Utc).AddTicks(8366));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsAutoBackupEnabled",
                table: "StorageSettings");

            migrationBuilder.DropColumn(
                name: "LastBackupSizeBytes",
                table: "StorageSettings");

            migrationBuilder.DropColumn(
                name: "MaxBackupRetentionCount",
                table: "StorageSettings");

            migrationBuilder.AddColumn<string>(
                name: "LocalAiModelsDirectory",
                table: "StorageSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 13, 3, 44, 4, 992, DateTimeKind.Utc).AddTicks(8020));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 13, 3, 44, 4, 992, DateTimeKind.Utc).AddTicks(8043));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 13, 3, 44, 4, 992, DateTimeKind.Utc).AddTicks(8044));
        }
    }
}

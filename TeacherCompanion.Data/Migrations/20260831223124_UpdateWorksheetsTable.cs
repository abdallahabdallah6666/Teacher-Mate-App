using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateWorksheetsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RawTasksJson",
                table: "Worksheets");

            migrationBuilder.DropColumn(
                name: "ShowDateField",
                table: "Worksheets");

            migrationBuilder.DropColumn(
                name: "ShowMarkField",
                table: "Worksheets");

            migrationBuilder.DropColumn(
                name: "ShowPupilNameField",
                table: "Worksheets");

            migrationBuilder.DropColumn(
                name: "TotalMarkScore",
                table: "Worksheets");

            migrationBuilder.RenameColumn(
                name: "TargetGrade",
                table: "Worksheets",
                newName: "HtmlContent");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 31, 22, 31, 23, 314, DateTimeKind.Utc).AddTicks(9159));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 31, 22, 31, 23, 314, DateTimeKind.Utc).AddTicks(9164));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 31, 22, 31, 23, 314, DateTimeKind.Utc).AddTicks(9166));

            migrationBuilder.CreateIndex(
                name: "IX_Worksheets_SessionModelId",
                table: "Worksheets",
                column: "SessionModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_Worksheets_Sessions_SessionModelId",
                table: "Worksheets",
                column: "SessionModelId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Worksheets_Sessions_SessionModelId",
                table: "Worksheets");

            migrationBuilder.DropIndex(
                name: "IX_Worksheets_SessionModelId",
                table: "Worksheets");

            migrationBuilder.RenameColumn(
                name: "HtmlContent",
                table: "Worksheets",
                newName: "TargetGrade");

            migrationBuilder.AddColumn<string>(
                name: "RawTasksJson",
                table: "Worksheets",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "ShowDateField",
                table: "Worksheets",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ShowMarkField",
                table: "Worksheets",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ShowPupilNameField",
                table: "Worksheets",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TotalMarkScore",
                table: "Worksheets",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 31, 6, 35, 37, 513, DateTimeKind.Utc).AddTicks(4221));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 31, 6, 35, 37, 513, DateTimeKind.Utc).AddTicks(4225));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 31, 6, 35, 37, 513, DateTimeKind.Utc).AddTicks(4227));
        }
    }
}

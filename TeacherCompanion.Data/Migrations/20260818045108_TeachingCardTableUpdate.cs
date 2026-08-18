using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class TeachingCardTableUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnticipatedProblems",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "AssessmentActivities",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "AssessmentInteraction",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "AssessmentTiming",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "CommunicativeCompetency",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "Domains",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "InstallActivities",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "InstallInteraction",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "InstallTiming",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "IntellectualCompetency",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "Materials",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "MethodologicalCompetency",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "PersonalSocialCompetency",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "SessionObjective",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "Solutions",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "SubsidiaryObjective",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "TargetCompetence",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "WarmerActivities",
                table: "TeachingCards");

            migrationBuilder.DropColumn(
                name: "WarmerInteraction",
                table: "TeachingCards");

            migrationBuilder.RenameColumn(
                name: "WarmerTiming",
                table: "TeachingCards",
                newName: "HtmlContent");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 18, 4, 51, 7, 30, DateTimeKind.Utc).AddTicks(8816));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 18, 4, 51, 7, 30, DateTimeKind.Utc).AddTicks(8822));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 18, 4, 51, 7, 30, DateTimeKind.Utc).AddTicks(8823));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "HtmlContent",
                table: "TeachingCards",
                newName: "WarmerTiming");

            migrationBuilder.AddColumn<string>(
                name: "AnticipatedProblems",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AssessmentActivities",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AssessmentInteraction",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AssessmentTiming",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CommunicativeCompetency",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Domains",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InstallActivities",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InstallInteraction",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InstallTiming",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IntellectualCompetency",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Materials",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MethodologicalCompetency",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PersonalSocialCompetency",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SessionObjective",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Solutions",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SubsidiaryObjective",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TargetCompetence",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "WarmerActivities",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "WarmerInteraction",
                table: "TeachingCards",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 17, 4, 4, 52, 929, DateTimeKind.Utc).AddTicks(6445));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 17, 4, 4, 52, 929, DateTimeKind.Utc).AddTicks(6449));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 17, 4, 4, 52, 929, DateTimeKind.Utc).AddTicks(6451));
        }
    }
}

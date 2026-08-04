using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class FixSyllabusRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SectionId",
                table: "Sessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "Sequences",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SequenceId",
                table: "Sections",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SectionId",
                table: "Sessions",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_SequenceId",
                table: "Sections",
                column: "SequenceId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sections_Sequences_SequenceId",
                table: "Sections",
                column: "SequenceId",
                principalTable: "Sequences",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Sessions_Sections_SectionId",
                table: "Sessions",
                column: "SectionId",
                principalTable: "Sections",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sections_Sequences_SequenceId",
                table: "Sections");

            migrationBuilder.DropForeignKey(
                name: "FK_Sessions_Sections_SectionId",
                table: "Sessions");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_SectionId",
                table: "Sessions");

            migrationBuilder.DropIndex(
                name: "IX_Sections_SequenceId",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "Sequences");

            migrationBuilder.DropColumn(
                name: "SequenceId",
                table: "Sections");
        }
    }
}

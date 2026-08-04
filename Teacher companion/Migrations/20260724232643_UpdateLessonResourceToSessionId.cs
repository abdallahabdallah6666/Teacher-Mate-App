using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class UpdateLessonResourceToSessionId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Level",
                table: "LessonResources");

            migrationBuilder.DropColumn(
                name: "Section",
                table: "LessonResources");

            migrationBuilder.DropColumn(
                name: "Sequence",
                table: "LessonResources");

            migrationBuilder.RenameColumn(
                name: "Session",
                table: "LessonResources",
                newName: "SessionModelId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonResources_SessionModelId",
                table: "LessonResources",
                column: "SessionModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_LessonResources_Sessions_SessionModelId",
                table: "LessonResources",
                column: "SessionModelId",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LessonResources_Sessions_SessionModelId",
                table: "LessonResources");

            migrationBuilder.DropIndex(
                name: "IX_LessonResources_SessionModelId",
                table: "LessonResources");

            migrationBuilder.RenameColumn(
                name: "SessionModelId",
                table: "LessonResources",
                newName: "Session");

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "LessonResources",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Section",
                table: "LessonResources",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Sequence",
                table: "LessonResources",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}

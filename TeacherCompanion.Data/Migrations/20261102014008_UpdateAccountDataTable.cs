using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAccountDataTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SchoolsJson",
                table: "AccountSettings",
                newName: "School");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "School",
                table: "AccountSettings",
                newName: "SchoolsJson");
        }
    }
}

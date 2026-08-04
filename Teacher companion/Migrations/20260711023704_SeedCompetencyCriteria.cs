using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class SeedCompetencyCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CompetencyCriteria",
                columns: new[] { "Id", "Category", "DisplayOrder", "Name" },
                values: new object[,]
                {
                    { 1, "Reading", 1, "Accuracy" },
                    { 2, "Reading", 2, "Fluency" },
                    { 3, "Reading", 3, "Intonation" },
                    { 4, "Reading", 4, "Decoding" },
                    { 5, "Oral Interaction", 5, "Spontaneity" },
                    { 6, "Oral Interaction", 6, "Vocabulary Usage" },
                    { 7, "Oral Interaction", 7, "Grammatical Accuracy" },
                    { 8, "Oral Interaction", 8, "Turn-taking" },
                    { 9, "Oral Comprehension", 9, "Listening for Gist" },
                    { 10, "Oral Comprehension", 10, "Identifying Key Details" },
                    { 11, "Oral Comprehension", 11, "Following Instructions" },
                    { 12, "Oral Comprehension", 12, "Inferencing Meaning" },
                    { 13, "Written Expression", 13, "Handwriting/Neatness" },
                    { 14, "Written Expression", 14, "Spelling & Punctuation" },
                    { 15, "Written Expression", 15, "Sentence Structure" },
                    { 16, "Written Expression", 16, "Content Relevance" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "CompetencyCriteria",
                keyColumn: "Id",
                keyValue: 16);
        }
    }
}

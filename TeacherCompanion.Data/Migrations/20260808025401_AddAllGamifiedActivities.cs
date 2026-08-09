using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddAllGamifiedActivities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 2, 2 });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "TaskType", "Title" },
                values: new object[] { "App displays a heavily pixelated vocabulary image that gradually clears over a 20-second countdown with ticking sound effects.", "Collaborative / Group", "The Pixel Reveal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "GradeLevel", "TaskType", "Title" },
                values: new object[] { "App runs a random hidden countdown timer with an escalating ticking sound that ends in an explosion effect.", 4, "Individual", "Time Bomb (Hot Seat)" });

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "Description", "GradeLevel", "TaskType", "Timing", "Title" },
                values: new object[,]
                {
                    { 3, "App spins a digital roulette wheel to select a random category and starting letter for a rapid-fire naming challenge.", 3, "Collaborative / Group", "Warm-up", "The Category Wheel" },
                    { 4, "App plays distinct sound effects through speakers; students race to identify and pronounce the English noun.", 3, "Individual", "Warm-up", "Audio Safari" },
                    { 5, "App displays a target word on screen and automatically deletes letters one by one until pupils spell or shout it out.", 4, "Individual", "Mid-session", "The Vanishing Letter Code" },
                    { 6, "App uses speech synthesis to read a sentence using robotic filters or pitch shifts; students repeat or decode it.", 5, "Individual", "Mid-session", "Voice Mimic (Robot vs Human)" },
                    { 7, "App flashes statements at a fast pace with a game-show beat; teams use physical cards to vote if the app is right or wrong.", 5, "Collaborative / Group", "Mid-session", "Rapid-Fire True / False" },
                    { 8, "App plays a steady drum loop tempo; students must take turns saying vocabulary words perfectly synced to the beat.", 4, "Collaborative / Group", "Warm-up", "The Rhythm Beat Machine" },
                    { 9, "App acts as an automated voice commander, periodically shouting random physical instructions at random intervals.", 3, "Individual", "Warm-up", "Digital Simon Says" },
                    { 10, "App triggers a bonus spin wheel with point multipliers or penalties whenever a team answers a question correctly.", 5, "Collaborative / Group", "Conclusion", "The Multiplier Risk Wheel" },
                    { 11, "App flashes random vocabulary words on screen for just 1 second, testing instant visual recognition reflexes.", 4, "Individual", "Warm-up", "Speed Flash Reflex Test" },
                    { 12, "App plays background music and cuts the track abruptly with a buzzer sound; pupils must freeze instantly.", 3, "Individual", "Conclusion", "Musical Statues (App DJ)" },
                    { 13, "App reveals text clues line by line on screen; students try to guess the secret target word using minimal hints.", 5, "Collaborative / Group", "Mid-session", "The Clue Builder" },
                    { 14, "App takes a target sentence and scrambles the text blocks randomly on screen with an active countdown timer.", 5, "Collaborative / Group", "Mid-session", "Scramble Race" },
                    { 15, "App plays words at triple speed or in reverse audio mode, challenging the class to decode the phonetic sounds.", 4, "Individual", "Mid-session", "Echo Chamber" },
                    { 16, "App lights up sequences of grid blocks or icons with distinct audio tones that students must repeat back.", 3, "Individual", "Warm-up", "The Memory Matrix" },
                    { 17, "App triggers flashing red lights and high-intensity sound effects to host a fast-paced showdown for tied teams.", 5, "Collaborative / Group", "Conclusion", "Sudden Death Tie-Breaker" }
                });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 1, 3 },
                    { 3, 1 },
                    { 4, 2 },
                    { 5, 3 },
                    { 5, 4 },
                    { 6, 1 },
                    { 6, 2 },
                    { 7, 3 },
                    { 8, 1 },
                    { 8, 2 },
                    { 9, 2 },
                    { 10, 1 },
                    { 11, 3 },
                    { 12, 2 },
                    { 13, 1 },
                    { 13, 3 },
                    { 14, 3 },
                    { 14, 4 },
                    { 15, 2 },
                    { 16, 2 },
                    { 17, 1 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 1, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 3, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 4, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 6, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 6, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 7, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 8, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 8, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 9, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 10, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 11, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 12, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 13, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 13, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 14, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 14, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 15, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 16, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 17, 1 });

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "TaskType", "Title" },
                values: new object[] { "Teacher says color or animal words aloud; pupils point to the corresponding flashcard.", "Individual", "Listen and Point Game" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "GradeLevel", "TaskType", "Title" },
                values: new object[] { "In pairs, pupils greet each other and ask 'What's your name?' using puppets.", 3, "Collaborative / Group", "Roleplay: Greetings & Introductions" });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[] { 2, 2 });
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddTeachincardTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TeachingCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionModelId = table.Column<int>(type: "int", nullable: false),
                    CardTitle = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActiveCard = table.Column<bool>(type: "bit", nullable: false),
                    Domains = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TargetCompetence = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SessionObjective = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SubsidiaryObjective = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AnticipatedProblems = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Solutions = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Materials = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IntellectualCompetency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MethodologicalCompetency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CommunicativeCompetency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PersonalSocialCompetency = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WarmerTiming = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WarmerActivities = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WarmerInteraction = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstallTiming = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstallActivities = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstallInteraction = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssessmentTiming = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssessmentActivities = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssessmentInteraction = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeachingCards_Sessions_SessionModelId",
                        column: x => x.SessionModelId,
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeachingCards_SessionModelId",
                table: "TeachingCards",
                column: "SessionModelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeachingCards");
        }
    }
}

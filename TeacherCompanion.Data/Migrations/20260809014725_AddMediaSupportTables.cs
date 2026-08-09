using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class AddMediaSupportTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MediaSupports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FilePath = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    TargetWord = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TargetLetterOrSound = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SectionModelId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaSupports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MediaSupports_Sections_SectionModelId",
                        column: x => x.SectionModelId,
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WordDictionaries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Word = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PhonicSound = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Level = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SectionModelId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordDictionaries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WordDictionaries_Sections_SectionModelId",
                        column: x => x.SectionModelId,
                        principalTable: "Sections",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_MediaSupports_SectionModelId",
                table: "MediaSupports",
                column: "SectionModelId");

            migrationBuilder.CreateIndex(
                name: "IX_WordDictionaries_Level",
                table: "WordDictionaries",
                column: "Level");

            migrationBuilder.CreateIndex(
                name: "IX_WordDictionaries_SectionModelId",
                table: "WordDictionaries",
                column: "SectionModelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MediaSupports");

            migrationBuilder.DropTable(
                name: "WordDictionaries");
        }
    }
}

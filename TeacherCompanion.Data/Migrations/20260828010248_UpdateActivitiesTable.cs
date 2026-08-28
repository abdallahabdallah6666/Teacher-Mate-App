using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TeacherCompanion.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateActivitiesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityCompetencies");

            migrationBuilder.DropTable(
                name: "Competencies");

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

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.RenameColumn(
                name: "ModalType",
                table: "Activities",
                newName: "MaterialsNeeded");

            migrationBuilder.AddColumn<int>(
                name: "Competencies",
                table: "Activities",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "FullExplanation",
                table: "Activities",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsGroupGame",
                table: "Activities",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SvgIcon",
                table: "Activities",
                type: "TEXT",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Competencies", "FullExplanation", "IsGroupGame", "MaterialsNeeded", "SvgIcon", "Title" },
                values: new object[] { 3, "1. Have students close their eyes.\n2. Move to a corner of the classroom and produce a target sound or phonics word.\n3. Ask students to point to where the sound came from and repeat the sound in English.", false, "Audio player, bell, or sound producer.", null, "Where is the Sound?" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Competencies", "Description", "FullExplanation", "GradeLevel", "IsGroupGame", "MaterialsNeeded", "SvgIcon", "Timing", "Title" },
                values: new object[] { 6, "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.", "1. Place flashcards spread out on the board.\n2. Split class into Team A and Team B.\n3. Call out a word or sentence. First player to swat the matching card scores a point.", 4, true, "2 Fly swatters, vocabulary flashcards, magnet pins.", null, "Mid-session", "Fly Swatter Board Race" });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 28, 1, 2, 47, 839, DateTimeKind.Utc).AddTicks(4004));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 28, 1, 2, 47, 839, DateTimeKind.Utc).AddTicks(4009));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 28, 1, 2, 47, 839, DateTimeKind.Utc).AddTicks(4011));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Competencies",
                table: "Activities");

            migrationBuilder.DropColumn(
                name: "FullExplanation",
                table: "Activities");

            migrationBuilder.DropColumn(
                name: "IsGroupGame",
                table: "Activities");

            migrationBuilder.DropColumn(
                name: "SvgIcon",
                table: "Activities");

            migrationBuilder.RenameColumn(
                name: "MaterialsNeeded",
                table: "Activities",
                newName: "ModalType");

            migrationBuilder.CreateTable(
                name: "Competencies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competencies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivityCompetencies",
                columns: table => new
                {
                    ActivityId = table.Column<int>(type: "INTEGER", nullable: false),
                    CompetencyId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityCompetencies", x => new { x.ActivityId, x.CompetencyId });
                    table.ForeignKey(
                        name: "FK_ActivityCompetencies_Activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "Activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActivityCompetencies_Competencies_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "Competencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ModalType", "Title" },
                values: new object[] { "WhereIsTheSoundModal", "أين الصوت؟ (Where is the Sound?)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Teacher says a phonics sound or word at varying pitches/volumes; pupils echo back matching the volume and tone.", 3, "SoundEchoModal", "Warm-up", "صدى الأصوات (Sound Echo)" });

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[,]
                {
                    { 3, "Teacher calls out a phonics sound; pupils quickly write the matching letter on their slate and show it.", 3, "LetterSoundDictationModal", "Individual", "Warm-up", "إملاء صوت الحرف على اللوح (Letter Sound Slate Dictation)" },
                    { 4, "Interactive visual matching game where students link written target words to corresponding images.", 3, "ReadCutMatchModal", "Individual", "Warm-up", "اقرأ، قص، وطابق (Read, Cut, Match)" },
                    { 5, "A vocabulary picture is revealed tile by tile; pupils guess the English word before it fully uncovers.", 4, "GuessHiddenPictureModal", "Individual", "Warm-up", "خمن الصورة المخبأة (Guess the Hidden Picture)" },
                    { 6, "Roll digital or physical letter/word cubes to form target unit vocabulary or simple phrases.", 3, "WordCubesModal", "Individual", "Warm-up", "مكعبات الكلمات (Word Cubes)" },
                    { 7, "Spin the interactive alphabet wheel; pupils name an object or sound starting with the selected letter.", 4, "AlphabetWheelModal", "Individual", "Warm-up", "عجلة الحروف الأبجدية (Alphabet Wheel)" },
                    { 8, "Quick gesture and action routine where pupils respond physically to target action verbs or commands.", 3, "SpeedGestureQuizModal", "Collaborative", "Warm-up", "اختبار السرعة والإيماءات (Speed & Gesture Quiz)" },
                    { 9, "Pupils catch floating or called-out letters to complete a target word before time runs out.", 4, "LetterCatchModal", "Collaborative", "Warm-up", "صيد الحروف (Letter Catch)" },
                    { 10, "Build a vocabulary tree by adding sub-words, phonics patterns, or category items onto branches.", 4, "WordGrowthTreeModal", "Collaborative", "Warm-up", "شجرة نمو الكلمات (Word Growth Tree)" },
                    { 11, "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.", 4, "GuessHiddenPictureModal", "Collaborative", "Mid-session", "صائد الكلمات على السبورة (Fly Swatter / Board Race)" },
                    { 12, "Displays 5 vocabulary cards. Pupils close eyes, teacher removes one card, and pupils identify the missing word.", 3, "GuessHiddenPictureModal", "Individual", "Mid-session", "ما هو الشيء المفقود؟ (What's Missing? - Kim's Game)" },
                    { 13, "Covers a vocabulary image behind a numbered tile grid. Correct student answers unlock tiles to reveal the hidden image.", 3, "GuessHiddenPictureModal", "Collaborative", "Mid-session", "كشف الصورة المخبأة (3x3 Picture Unmask)" },
                    { 14, "Displays digital cards that flip when clicked to reveal picture/text pairs alongside TTS pronunciation.", 3, "ReadCutMatchModal", "Individual", "Mid-session", "بطاقات المفردات تفاعلية (Interactive Visual Flashcards)" },
                    { 15, "A digital card grid where students choose numbers to flip and match audio/images with written words.", 4, "ReadCutMatchModal", "Collaborative", "Mid-session", "شريحة الذاكرة التفاعلية (Digital Memory Match Grid)" },
                    { 16, "A student acts out an action verb (swimming, writing, eating) without speaking while the class guesses in English.", 4, "SpeedGestureQuizModal", "Collaborative", "Mid-session", "مثل وخمن الحركة (Act & Guess - Charades)" },
                    { 17, "Displays scrambled letter badges. Students reorder them using word cubes to spell target vocabulary.", 5, "WordCubesModal", "Individual", "Mid-session", "إعادة ترتيب الحروف (Letter / Word Unscramble)" },
                    { 18, "Displays 4 items (three animals and one school item). Students spot the odd item and explain why in English.", 5, "SpeedGestureQuizModal", "Individual", "Mid-session", "العنصر الدخيل (Odd One Out)" },
                    { 19, "Pupils use a pencil and pencil-case to act out prepositions following teacher commands ('Put pencil ON box').", 3, "SpeedGestureQuizModal", "Individual", "Mid-session", "تطبيق حروف الجر (Preposition Freeze - TPR)" },
                    { 20, "Digital view displaying images and word labels; teacher matches target pairs based on student answers.", 4, "ReadCutMatchModal", "Individual", "Mid-session", "طابق الكلمة بالصورة (Word-Picture Drag & Match)" },
                    { 21, "Teacher reads a short story; students stand up or raise hands whenever they hear a specific target phonics sound.", 4, "WhereIsTheSoundModal", "Individual", "Mid-session", "مكافحة الصوت المستهدف (Phonics Sound Detectives)" },
                    { 22, "Half the class receives picture cards, half receive word cards. They ask questions ('Do you have...?') to find their partner.", 5, "ReadCutMatchModal", "Collaborative", "Mid-session", "ابحث عن الشريك (Find Your Partner - Info Gap)" },
                    { 23, "Teacher says a word or sound; every student writes it on their personal mini slate and raises it simultaneously.", 3, "LetterSoundDictationModal", "Individual", "Conclusion", "إملاء الألواح السريع (Show-Me Slate Drill)" },
                    { 24, "Before leaving, each pupil must state 1 new English word or sound learned during today's lesson.", 3, "WordGrowthTreeModal", "Individual", "Conclusion", "تذكرة الخروج (Exit Ticket - Pass Word)" },
                    { 25, "Students pair up to build short vocabulary branches before presenting summarized answers to the class.", 5, "WordGrowthTreeModal", "Collaborative", "Conclusion", "فكر وناقش ثم شارك (Think-Pair-Share Tree)" },
                    { 26, "Teacher displays 3 short sentences based on the lesson; students spot which sentence contains false vocabulary/grammar.", 5, "SpeedGestureQuizModal", "Individual", "Conclusion", "حقيقتان وكذبة (Two Truths & One Lie)" },
                    { 27, "Quick activity sheet where students match and color objects based on a short written prompt.", 3, "ReadCutMatchModal", "Individual", "Conclusion", "اقرأ ولون (Read & Color Check)" },
                    { 28, "Display simple sentences missing key target letters; students catch missing letters to complete the words.", 4, "LetterCatchModal", "Individual", "Conclusion", "أكمل الفراغ السريع (Fill-in-the-Blank Speed Check)" },
                    { 29, "Music plays while pupils pass a paper snowball; when it stops, the holder echoes back a phonics question to answer.", 4, "SoundEchoModal", "Collaborative", "Conclusion", "كرة الثلج للمراجعة (Snowball Toss Sound Echo)" },
                    { 30, "Rotates flashcard review prompts on screen every 60 seconds with a chime signaling pupils to swap and quiz.", 5, "ReadCutMatchModal", "Collaborative", "Conclusion", "تبادل البطاقات التفاعلي (Digital Quiz-Quiz-Trade)" }
                });

            migrationBuilder.InsertData(
                table: "Competencies",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Oral Production / Interaction" },
                    { 2, "Listening Comprehension" },
                    { 3, "Reading Comprehension" },
                    { 4, "Written Production" }
                });

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 1,
                column: "DateAdded",
                value: new DateTime(2026, 8, 26, 5, 18, 52, 808, DateTimeKind.Utc).AddTicks(7036));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 2,
                column: "DateAdded",
                value: new DateTime(2026, 8, 26, 5, 18, 52, 808, DateTimeKind.Utc).AddTicks(7039));

            migrationBuilder.UpdateData(
                table: "SchoolBooks",
                keyColumn: "Id",
                keyValue: 3,
                column: "DateAdded",
                value: new DateTime(2026, 8, 26, 5, 18, 52, 808, DateTimeKind.Utc).AddTicks(7041));

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 1, 2 },
                    { 2, 1 },
                    { 2, 2 },
                    { 3, 2 },
                    { 3, 4 },
                    { 4, 3 },
                    { 4, 4 },
                    { 5, 1 },
                    { 5, 3 },
                    { 6, 3 },
                    { 6, 4 },
                    { 7, 1 },
                    { 7, 2 },
                    { 8, 1 },
                    { 8, 2 },
                    { 9, 3 },
                    { 9, 4 },
                    { 10, 1 },
                    { 10, 4 },
                    { 11, 2 },
                    { 11, 3 },
                    { 12, 1 },
                    { 12, 3 },
                    { 13, 1 },
                    { 13, 3 },
                    { 14, 2 },
                    { 14, 3 },
                    { 15, 2 },
                    { 15, 3 },
                    { 16, 1 },
                    { 17, 3 },
                    { 17, 4 },
                    { 18, 1 },
                    { 18, 3 },
                    { 19, 2 },
                    { 20, 3 },
                    { 21, 2 },
                    { 22, 1 },
                    { 23, 2 },
                    { 23, 4 },
                    { 24, 1 },
                    { 25, 1 },
                    { 26, 3 },
                    { 27, 3 },
                    { 27, 4 },
                    { 28, 3 },
                    { 28, 4 },
                    { 29, 1 },
                    { 29, 2 },
                    { 30, 1 },
                    { 30, 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityCompetencies_CompetencyId",
                table: "ActivityCompetencies",
                column: "CompetencyId");
        }
    }
}

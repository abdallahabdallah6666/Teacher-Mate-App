using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class updateactivitiestable3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 3, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 4, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 4, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 9, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 10, 2 });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Teacher plays audio or makes a sound from a corner. Pupils listen and identify or point to the origin location.", "WhereIsTheSoundModal", "أين الصوت؟ (Where is the Sound?)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Teacher says a phonics sound or word at varying pitches/volumes; pupils echo back matching the volume and tone.", "SoundEchoModal", "صدى الأصوات (Sound Echo)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Teacher calls out a phonics sound; pupils quickly write the matching letter on their slate and show it.", "LetterSoundDictationModal", "Individual", "إملاء صوت الحرف على اللوح (Letter Sound Slate Dictation)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Interactive visual matching game where students link written target words to corresponding images.", "ReadCutMatchModal", "اقرأ، قص، وطابق (Read, Cut, Match)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "A vocabulary picture is revealed tile by tile; pupils guess the English word before it fully uncovers.", "GuessHiddenPictureModal", "خمن الصورة المخبأة (Guess the Hidden Picture)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Roll digital or physical letter/word cubes to form target unit vocabulary or simple phrases.", "WordCubesModal", "مكعبات الكلمات (Word Cubes)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Spin the interactive alphabet wheel; pupils name an object or sound starting with the selected letter.", "AlphabetWheelModal", "عجلة الحروف الأبجدية (Alphabet Wheel)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Quick gesture and action routine where pupils respond physically to target action verbs or commands.", "SpeedGestureQuizModal", "اختبار السرعة والإيماءات (Speed & Gesture Quiz)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Pupils catch floating or called-out letters to complete a target word before time runs out.", "LetterCatchModal", "صيد الحروف (Letter Catch)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Build a vocabulary tree by adding sub-words, phonics patterns, or category items onto branches.", "WordGrowthTreeModal", "شجرة نمو الكلمات (Word Growth Tree)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11,
                column: "ModalType",
                value: "GuessHiddenPictureModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12,
                column: "ModalType",
                value: "GuessHiddenPictureModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13,
                column: "ModalType",
                value: "GuessHiddenPictureModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "ModalType", "Title" },
                values: new object[] { "ReadCutMatchModal", "بطاقات المفردات تفاعلية (Interactive Visual Flashcards)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "A digital card grid where students choose numbers to flip and match audio/images with written words.", "ReadCutMatchModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16,
                column: "ModalType",
                value: "SpeedGestureQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Displays scrambled letter badges. Students reorder them using word cubes to spell target vocabulary.", "WordCubesModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 18,
                column: "ModalType",
                value: "SpeedGestureQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 19,
                column: "ModalType",
                value: "SpeedGestureQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 20,
                column: "ModalType",
                value: "ReadCutMatchModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 21,
                column: "ModalType",
                value: "WhereIsTheSoundModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 22,
                column: "ModalType",
                value: "ReadCutMatchModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 23,
                column: "ModalType",
                value: "LetterSoundDictationModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 24,
                column: "ModalType",
                value: "WordGrowthTreeModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 25,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Students pair up to build short vocabulary branches before presenting summarized answers to the class.", "WordGrowthTreeModal", "فكر وناقش ثم شارك (Think-Pair-Share Tree)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 26,
                column: "ModalType",
                value: "SpeedGestureQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Quick activity sheet where students match and color objects based on a short written prompt.", "ReadCutMatchModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 28,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Display simple sentences missing key target letters; students catch missing letters to complete the words.", "LetterCatchModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 29,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Music plays while pupils pass a paper snowball; when it stops, the holder echoes back a phonics question to answer.", "SoundEchoModal", "كرة الثلج للمراجعة (Snowball Toss Sound Echo)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 30,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Rotates flashcard review prompts on screen every 60 seconds with a chime signaling pupils to swap and quiz.", "ReadCutMatchModal" });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 3, 4 },
                    { 4, 4 },
                    { 5, 3 },
                    { 6, 3 },
                    { 7, 1 },
                    { 8, 1 },
                    { 9, 3 },
                    { 9, 4 },
                    { 10, 4 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 3, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 4, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 6, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 7, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 8, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 9, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 9, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 10, 4 });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Teacher gives imperatives ('Simon says touch your bag'). Pupils follow commands only when preceded by 'Simon says'.", "ListeningModal", "سيمون يقول (Simon Says - English Rules)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Pass a soft ball while background audio plays. When music stops, the holder answers a prompt ('What is your name?').", "GameTimerModal", "الكرة السحرية (The Magic Ball / Hot Potato)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Quick call-and-response chant using emotion gestures ('How are you today?' -> 'I am happy / tired').", "ListeningModal", "Collaborative", "روتين التحية والمشاعر (Greeting Routine & Feelings Check)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Displays a grid of images from previous units. Clicking an image plays audio pronunciation for whole-class repetition.", "FlashcardModal", "جدار المفردات المصور (Visual Picture Wall Zoom)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Shows a flashcard image on screen for 1 second before hiding it. Pupils raise hands to shout out the target word.", "FlashcardModal", "إظهار وتجميد الصورة (Flash & Freeze)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Teacher displays a target letter on screen. Pupils trace the stroke order in the air using their pointer finger.", "RoleplayModal", "كتابة الحرف في الهواء (Air Writing & Sky Tracing)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Assign 2 target sounds (/b/ vs /p/). When teacher reads a word, pupils clap once for /b/ and twice for /p/.", "ListeningModal", "القفز والتصفيق للصوت (Phonics Hop & Clap)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Quick rhythmic physical routine with music to reset attention and switch classroom focus into English mode.", "GameTimerModal", "استراحة النشاط للدقيقتين (2-Minute Brain Break Dance)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Teacher picks a category ('School Supplies'). Teams have 60 seconds to shout out as many matching English words as possible.", "GameTimerModal", "عد التنازلي للفئات (Categories Countdown)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Teacher whispers a short target phrase ('a green pen') to row leaders; it is passed down to be spoken aloud by the last student.", "ListeningModal", "سلسلة الهمس (Whisper Chain Routine)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11,
                column: "ModalType",
                value: "InteractiveQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12,
                column: "ModalType",
                value: "FlashcardModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13,
                column: "ModalType",
                value: "FlashcardModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "ModalType", "Title" },
                values: new object[] { "FlashcardModal", "بطاقات المفردات ثلاثية الأبعاد (3D Interactive Flashcards)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "A digital 3x4 card grid where students choose numbers to flip and match audio/images with written words.", "InteractiveQuizModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16,
                column: "ModalType",
                value: "RoleplayModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Displays scrambled letter badges (e.g. [ e ] [ p ] [ n ]). Students reorder them to spell target vocabulary ('p-e-n').", "InteractiveQuizModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 18,
                column: "ModalType",
                value: "InteractiveQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 19,
                column: "ModalType",
                value: "RoleplayModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 20,
                column: "ModalType",
                value: "FlashcardModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 21,
                column: "ModalType",
                value: "ListeningModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 22,
                column: "ModalType",
                value: "GroupProjectModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 23,
                column: "ModalType",
                value: "ListeningModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 24,
                column: "ModalType",
                value: "GameTimerModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 25,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "App cycles automatically: 30s Think -> 60s Pair Talk -> Random Student Picker for class summary.", "GroupProjectModal", "فكر وناقش ثم شارك (Think-Pair-Share Timer)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 26,
                column: "ModalType",
                value: "InteractiveQuizModal");

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Quick 2-minute activity sheet where students color or draw an object based on a short written prompt ('Color the bag blue').", "FlashcardModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 28,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Display 3 simple sentences missing key target words ('This is my ______'); students write missing words in notebooks.", "InteractiveQuizModal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 29,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Background audio plays while students pass a paper snowball; when music stops, the holder unrolls a question to answer.", "GameTimerModal", "كرة الثلج للمراجعة (Snowball Toss Review Timer)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 30,
                columns: new[] { "Description", "ModalType" },
                values: new object[] { "Rotates flashcard review prompts on screen every 60 seconds with a chime signaling pupils to swap partners and quiz each other.", "FlashcardModal" });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 3, 1 },
                    { 4, 1 },
                    { 4, 2 },
                    { 5, 2 },
                    { 9, 1 },
                    { 10, 2 }
                });
        }
    }
}

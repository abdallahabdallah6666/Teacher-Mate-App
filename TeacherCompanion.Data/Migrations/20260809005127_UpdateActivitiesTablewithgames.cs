using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class UpdateActivitiesTablewithgames : Migration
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
                keyValues: new object[] { 5, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 4 });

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
                keyValues: new object[] { 12, 2 });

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

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Plays a short native pronunciation of a target letter or simple word. Pupils point left or right to match two physical flashcards on the board.", 4, "ListeningModal", "Individual", "أين الصوت؟ (Where is the Sound?)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Plays phonics sounds or simple 1-syllable words with a soundwave graphic. The whole class repeats the sound aloud in unison.", "ListeningModal", "Collaborative", "Warm-up", "صدى الأصوات (Sound Echo)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Plays a letter sound or basic word twice with a 10-second timer. Pupils write the letter on their slates and raise them at the chime.", 4, "ListeningModal", "Individual", "Mid-session", "إملاء الحروف على اللوحة (Letter Sound Slate Dictation)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Plays a sequence of 4 simple words with brief pauses. Pupils clap their hands once only when hearing the target sound.", 4, "ListeningModal", "Mid-session", "اصطاد الصوت (Catch the Target Sound)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Plays a clear real-world sound effect (animals, objects, nature). Pupils raise hands to name the noun in the target language.", "ListeningModal", "Collaborative", "Warm-up", "خمن صوت الحيوان/الشيء (Animal & Object Sound Guess)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Spins a wheel to select a pupil's name and displays a single picture. The chosen pupil stands and names the object aloud.", 4, "GameTimerModal", "Warm-up", "عجلة الأسماء والتسمية (Spin & Name Wheel)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays a target image behind a seated pupil with a 30-second timer. Classmates make physical gestures while the pupil guesses the word.", 4, "GameTimerModal", "Collaborative", "المقعد الساخن بالصور (Picture Hot Seat)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays a picture for 2 seconds before hiding it. Pupils raise hands to state the single object or color they saw.", "FlashcardModal", "Individual", "ماذا يوجد في الصورة؟ (Flash Picture Naming)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Displays an animated action prompt (jump, sleep) with a countdown. The class performs the gesture while shouting the action verb.", 4, "RoleplayModal", "Collaborative", "Mid-session", "تقليد الحركات والصوت (Action TPR & Speak)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays the primary lesson image alongside a 30-second timer. Selected pupils point to parts of the picture and state their names.", 4, "GameTimerModal", "Individual", "ملخص الصورة الواحدة (1-Picture Lesson Recap)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Covers a vocabulary image behind numbered blocks. Pupils read block numbers aloud for the teacher to remove them and reveal the picture.", "FlashcardModal", "Collaborative", "كشف الصورة المخبأة (3x3 Picture Unmask)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays a large letter that flips 3D into a corresponding picture card. Pupils read the letter sound aloud before reading the word.", 4, "FlashcardModal", "Warm-up", "بطاقة الحرف والصورة (3D Letter & Image Card)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays 3 images and 3 short words. Pupils read a word aloud from their desk and direct the teacher on which picture number to match.", 4, "FlashcardModal", "Collaborative", "ربط الكلمة بالصورة (Word-to-Picture Match)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays a word missing its first letter next to a picture prompt. Pupils write the missing letter on their slates and hold them up.", 4, "FlashcardModal", "Individual", "ابحث عن الحرف الناقص (Find the Missing Letter)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Description", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Automatically slides large letters or sight words across the screen every 3 seconds. The class reads each item in unison.", "GameTimerModal", "Collaborative", "Warm-up", "القراءة السريعة للحروف (Flash Letter Speed Read)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays 3 scrambled letter bubbles alongside a picture. Pupils unscramble and write the 3-letter word on their slates within 60 seconds.", 4, "FlashcardModal", "Mid-session", "إعادة ترتيب الحروف (3-Letter Unscramble)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Plays a stroke-by-stroke letter writing animation. Pupils trace the letter in the air before copying it onto their slates.", 4, "RoleplayModal", "Individual", "Warm-up", "تتبع الحرف في الهواء ثم اللوحة (Air Write & Slate Write)" });

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[,]
                {
                    { 18, "Displays a learned vocabulary image with a 60-second timer. Pupils write the word on their slates from memory.", 4, "FlashcardModal", "Individual", "Mid-session", "كتابة الكلمة البسيطة (Picture-to-Word Slate Writing)" },
                    { 19, "Displays team scoreboards and letter audio prompts. One representative per team writes the letter on the physical blackboard.", 4, "InteractiveQuizModal", "Collaborative", "Mid-session", "سباق كتابة الحرف على السبورة (Board Relay - Letters)" },
                    { 20, "Displays a vocabulary word missing its final vowel or consonant. Pupils write the complete word on their slates and verify with a partner.", 4, "GroupProjectModal", "Individual", "Conclusion", "إتمام الكلمة باللوحة (Complete the Word on Slate)" },
                    { 21, "Renders a 3x3 grid with numbered cells. Tapping a cell reveals a picture; teams state the word orally to claim the mark (X/O).", 4, "InteractiveQuizModal", "Collaborative", "Mid-session", "لعبة إكس أو البسيطة (Simple 3x3 Tic-Tac-Toe)" },
                    { 22, "Shows 4 animated chests. Teams answer a basic picture prompt, and the teacher opens a chest to award bonus team points.", 4, "InteractiveQuizModal", "Collaborative", "Conclusion", "صناديق النقاط المخبأة (Lucky Point Chests)" },
                    { 23, "Displays two 4-step ladders. Correct team responses allow the teacher to move that team's mascot one step up toward the trophy.", 4, "InteractiveQuizModal", "Collaborative", "Conclusion", "سلم النجاح بالنقاط (2-Team Ladder Climber)" },
                    { 24, "Runs a 30-second timer with a picture prompt. Desk neighbors whisper the name, write it on a shared slate, and display it.", 4, "GroupProjectModal", "Collaborative", "Mid-session", "فكر وناقش زميلك (30s Think-Pair-Slate)" },
                    { 25, "Displays a picture with a written word underneath. Pupils raise green cards (YES/Match) or red cards (NO/Mismatch).", 4, "GameTimerModal", "Individual", "Warm-up", "لعبة نعم أم لا (Yes/No Traffic Light)" },
                    { 26, "Displays a picture prompt alongside options A and B. Pupils write A or B in large text on their slates and raise them.", 4, "GameTimerModal", "Individual", "Conclusion", "اختيار الخيار الصحيح (2-Choice Quiz)" },
                    { 27, "Plays upbeat audio while pupils pass a soft ball down rows. When the music stops on screen, the pupil holding the ball names the projected object.", 4, "GroupProjectModal", "Collaborative", "Conclusion", "لعبة التمرير الموقوتة (Pass the Ball Review)" },
                    { 28, "Displays a grid of 6 learned vocabulary images. Clicking an image zooms in with native audio pronunciation for whole-class repetition.", 4, "FlashcardModal", "Individual", "Warm-up", "جدار المفردات المصور (Visual Picture Wall)" }
                });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 2, 2 },
                    { 3, 2 },
                    { 3, 4 },
                    { 5, 1 },
                    { 5, 2 },
                    { 7, 1 },
                    { 9, 1 },
                    { 11, 1 },
                    { 12, 1 },
                    { 12, 3 },
                    { 15, 3 },
                    { 16, 3 },
                    { 16, 4 },
                    { 17, 4 },
                    { 18, 4 },
                    { 19, 2 },
                    { 19, 4 },
                    { 20, 3 },
                    { 20, 4 },
                    { 21, 1 },
                    { 21, 3 },
                    { 22, 1 },
                    { 22, 3 },
                    { 23, 1 },
                    { 23, 3 },
                    { 24, 1 },
                    { 24, 4 },
                    { 25, 2 },
                    { 25, 3 },
                    { 26, 3 },
                    { 26, 4 },
                    { 27, 1 },
                    { 27, 2 },
                    { 28, 1 },
                    { 28, 2 },
                    { 28, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 2, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 3, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 3, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 5, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 7, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 9, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 11, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 12, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 12, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 15, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 16, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 16, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 17, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 18, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 19, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 19, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 20, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 20, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 21, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 21, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 22, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 22, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 23, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 23, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 24, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 24, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 25, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 25, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 26, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 26, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 27, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 27, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 28, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 28, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 28, 3 });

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

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "App displays a heavily pixelated vocabulary image that gradually clears over a 20-second countdown with ticking sound effects.", 3, "Default", "Collaborative / Group", "The Pixel Reveal" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App runs a random hidden countdown timer with an escalating ticking sound that ends in an explosion effect.", "Default", "Individual", "Mid-session", "Time Bomb (Hot Seat)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App spins a digital roulette wheel to select a random category and starting letter for a rapid-fire naming challenge.", 3, "Default", "Collaborative / Group", "Warm-up", "The Category Wheel" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "App plays distinct sound effects through speakers; students race to identify and pronounce the English noun.", 3, "Default", "Warm-up", "Audio Safari" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App displays a target word on screen and automatically deletes letters one by one until pupils spell or shout it out.", "Default", "Individual", "Mid-session", "The Vanishing Letter Code" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "App uses speech synthesis to read a sentence using robotic filters or pitch shifts; students repeat or decode it.", 5, "Default", "Mid-session", "Voice Mimic (Robot vs Human)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "App flashes statements at a fast pace with a game-show beat; teams use physical cards to vote if the app is right or wrong.", 5, "Default", "Collaborative / Group", "Rapid-Fire True / False" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "App plays a steady drum loop tempo; students must take turns saying vocabulary words perfectly synced to the beat.", "Default", "Collaborative / Group", "The Rhythm Beat Machine" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App acts as an automated voice commander, periodically shouting random physical instructions at random intervals.", 3, "Default", "Individual", "Warm-up", "Digital Simon Says" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "App triggers a bonus spin wheel with point multipliers or penalties whenever a team answers a question correctly.", 5, "Default", "Collaborative / Group", "The Multiplier Risk Wheel" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "App flashes random vocabulary words on screen for just 1 second, testing instant visual recognition reflexes.", "Default", "Individual", "Speed Flash Reflex Test" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "App plays background music and cuts the track abruptly with a buzzer sound; pupils must freeze instantly.", 3, "Default", "Conclusion", "Musical Statues (App DJ)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "App reveals text clues line by line on screen; students try to guess the secret target word using minimal hints.", 5, "Default", "Collaborative / Group", "The Clue Builder" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "App takes a target sentence and scrambles the text blocks randomly on screen with an active countdown timer.", 5, "Default", "Collaborative / Group", "Scramble Race" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Description", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App plays words at triple speed or in reverse audio mode, challenging the class to decode the phonetic sounds.", "Default", "Individual", "Mid-session", "Echo Chamber" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "App lights up sequences of grid blocks or icons with distinct audio tones that students must repeat back.", 3, "Default", "Warm-up", "The Memory Matrix" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App triggers flashing red lights and high-intensity sound effects to host a fast-paced showdown for tied teams.", 5, "Default", "Collaborative / Group", "Conclusion", "Sudden Death Tie-Breaker" });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 3, 1 },
                    { 5, 3 },
                    { 5, 4 },
                    { 6, 2 },
                    { 7, 3 },
                    { 12, 2 },
                    { 15, 2 },
                    { 16, 2 },
                    { 17, 1 }
                });
        }
    }
}

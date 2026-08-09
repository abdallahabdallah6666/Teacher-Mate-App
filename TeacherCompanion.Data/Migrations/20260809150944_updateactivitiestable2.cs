using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Teacher_companion.Migrations
{
    /// <inheritdoc />
    public partial class updateactivitiestable2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 1, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 3, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 6, 1 });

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
                keyValues: new object[] { 9, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 11, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 14, 4 });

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
                keyValues: new object[] { 18, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 19, 4 });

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
                columns: new[] { "Description", "GradeLevel", "TaskType", "Timing", "Title" },
                values: new object[] { "Quick call-and-response chant using emotion gestures ('How are you today?' -> 'I am happy / tired').", 3, "Collaborative", "Warm-up", "روتين التحية والمشاعر (Greeting Routine & Feelings Check)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays a grid of images from previous units. Clicking an image plays audio pronunciation for whole-class repetition.", "FlashcardModal", "Warm-up", "جدار المفردات المصور (Visual Picture Wall Zoom)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Shows a flashcard image on screen for 1 second before hiding it. Pupils raise hands to shout out the target word.", "FlashcardModal", "Individual", "إظهار وتجميد الصورة (Flash & Freeze)" });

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
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Assign 2 target sounds (/b/ vs /p/). When teacher reads a word, pupils clap once for /b/ and twice for /p/.", 4, "ListeningModal", "Individual", "Warm-up", "القفز والتصفيق للصوت (Phonics Hop & Clap)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Quick rhythmic physical routine with music to reset attention and switch classroom focus into English mode.", 3, "GameTimerModal", "Collaborative", "استراحة النشاط للدقيقتين (2-Minute Brain Break Dance)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Teacher picks a category ('School Supplies'). Teams have 60 seconds to shout out as many matching English words as possible.", 4, "GameTimerModal", "Warm-up", "عد التنازلي للفئات (Categories Countdown)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Teacher whispers a short target phrase ('a green pen') to row leaders; it is passed down to be spoken aloud by the last student.", 4, "ListeningModal", "Collaborative", "Warm-up", "سلسلة الهمس (Whisper Chain Routine)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Two team representatives race to tap the correct target flashcard on the board called out by the teacher.", 4, "InteractiveQuizModal", "Mid-session", "صائد الكلمات على السبورة (Fly Swatter / Board Race)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "Description", "Timing", "Title" },
                values: new object[] { "Displays 5 vocabulary cards. Pupils close eyes, teacher removes one card, and pupils identify the missing word.", "Mid-session", "ما هو الشيء المفقود؟ (What's Missing? - Kim's Game)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Description", "GradeLevel", "Title" },
                values: new object[] { "Covers a vocabulary image behind a numbered tile grid. Correct student answers unlock tiles to reveal the hidden image.", 3, "كشف الصورة المخبأة (3x3 Picture Unmask)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Description", "GradeLevel", "Title" },
                values: new object[] { "Displays digital cards that flip when clicked to reveal picture/text pairs alongside TTS pronunciation.", 3, "بطاقات المفردات ثلاثية الأبعاد (3D Interactive Flashcards)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "A digital 3x4 card grid where students choose numbers to flip and match audio/images with written words.", 4, "InteractiveQuizModal", "Mid-session", "شريحة الذاكرة التفاعلية (Digital Memory Match Grid)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "A student acts out an action verb (swimming, writing, eating) without speaking while the class guesses in English.", 4, "RoleplayModal", "Collaborative", "مثل وخمن الحركة (Act & Guess - Charades)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays scrambled letter badges (e.g. [ e ] [ p ] [ n ]). Students reorder them to spell target vocabulary ('p-e-n').", 5, "InteractiveQuizModal", "Mid-session", "إعادة ترتيب الحروف (Letter / Word Unscramble)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 18,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Displays 4 items (three animals and one school item). Students spot the odd item and explain why in English.", "InteractiveQuizModal", "العنصر الدخيل (Odd One Out)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 19,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Pupils use a pencil and pencil-case to act out prepositions following teacher commands ('Put pencil ON box').", 3, "RoleplayModal", "Individual", "تطبيق حروف الجر (Preposition Freeze - TPR)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 20,
                columns: new[] { "Description", "ModalType", "Timing", "Title" },
                values: new object[] { "Digital view displaying images and word labels; teacher matches target pairs based on student answers.", "FlashcardModal", "Mid-session", "طابق الكلمة بالصورة (Word-Picture Drag & Match)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 21,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Teacher reads a short story; students stand up or raise hands whenever they hear a specific target phonics sound.", "ListeningModal", "Individual", "مكافحة الصوت المستهدف (Phonics Sound Detectives)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 22,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Half the class receives picture cards, half receive word cards. They ask questions ('Do you have...?') to find their partner.", 5, "GroupProjectModal", "Mid-session", "ابحث عن الشريك (Find Your Partner - Info Gap)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 23,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Teacher says a word or sound; every student writes it on their personal mini slate and raises it simultaneously.", 3, "ListeningModal", "Individual", "إملاء الألواح السريع (Show-Me Slate Drill)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 24,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Before leaving, each pupil must state 1 new English word or sound learned during today's lesson.", 3, "GameTimerModal", "Individual", "Conclusion", "تذكرة الخروج (Exit Ticket - Pass Word)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 25,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "App cycles automatically: 30s Think -> 60s Pair Talk -> Random Student Picker for class summary.", 5, "GroupProjectModal", "Collaborative", "Conclusion", "فكر وناقش ثم شارك (Think-Pair-Share Timer)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 26,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Title" },
                values: new object[] { "Teacher displays 3 short sentences based on the lesson; students spot which sentence contains false vocabulary/grammar.", 5, "InteractiveQuizModal", "حقيقتان وكذبة (Two Truths & One Lie)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Quick 2-minute activity sheet where students color or draw an object based on a short written prompt ('Color the bag blue').", 3, "FlashcardModal", "Individual", "اقرأ ولون (Read & Color Check)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 28,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Display 3 simple sentences missing key target words ('This is my ______'); students write missing words in notebooks.", 4, "InteractiveQuizModal", "Conclusion", "أكمل الفراغ السريع (Fill-in-the-Blank Speed Check)" });

            migrationBuilder.InsertData(
                table: "Activities",
                columns: new[] { "Id", "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[,]
                {
                    { 29, "Background audio plays while students pass a paper snowball; when music stops, the holder unrolls a question to answer.", 4, "GameTimerModal", "Collaborative", "Conclusion", "كرة الثلج للمراجعة (Snowball Toss Review Timer)" },
                    { 30, "Rotates flashcard review prompts on screen every 60 seconds with a chime signaling pupils to swap partners and quiz each other.", 5, "FlashcardModal", "Collaborative", "Conclusion", "تبادل البطاقات التفاعلي (Digital Quiz-Quiz-Trade)" }
                });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 3, 1 },
                    { 4, 1 },
                    { 4, 3 },
                    { 6, 4 },
                    { 7, 2 },
                    { 10, 2 },
                    { 11, 2 },
                    { 14, 2 },
                    { 15, 2 },
                    { 16, 1 },
                    { 17, 3 },
                    { 18, 1 },
                    { 18, 3 },
                    { 21, 2 },
                    { 23, 2 },
                    { 23, 4 },
                    { 25, 1 },
                    { 27, 3 },
                    { 27, 4 },
                    { 28, 4 },
                    { 29, 1 },
                    { 29, 2 },
                    { 30, 1 },
                    { 30, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 1, 1 });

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
                keyValues: new object[] { 4, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 6, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 7, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 10, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 11, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 14, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 15, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 16, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 17, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 18, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 18, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 21, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 23, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 23, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 25, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 27, 3 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 27, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 28, 4 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 29, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 29, 2 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 30, 1 });

            migrationBuilder.DeleteData(
                table: "ActivityCompetencies",
                keyColumns: new[] { "ActivityId", "CompetencyId" },
                keyValues: new object[] { 30, 3 });

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Plays a short native pronunciation of a target letter or simple word. Pupils point left or right to match two physical flashcards on the board.", "MysteryBoxLauncherModal", "أين الصوت؟ (Where is the Sound?)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Plays phonics sounds or simple 1-syllable words with a soundwave graphic. The whole class repeats the sound aloud in unison.", "ListeningModal", "صدى الأصوات (Sound Echo)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Description", "GradeLevel", "TaskType", "Timing", "Title" },
                values: new object[] { "Plays a letter sound or basic word twice with a 10-second timer. Pupils write the letter on their slates and raise them at the chime.", 4, "Individual", "Mid-session", "إملاء الحروف على اللوحة (Letter Sound Slate Dictation)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Description", "ModalType", "Timing", "Title" },
                values: new object[] { "Plays a sequence of 4 simple words with brief pauses. Pupils clap their hands once only when hearing the target sound.", "ListeningModal", "Mid-session", "اصطاد الصوت (Catch the Target Sound)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Plays a clear real-world sound effect (animals, objects, nature). Pupils raise hands to name the noun in the target language.", "ListeningModal", "Collaborative", "خمن صوت الحيوان/الشيء (Animal & Object Sound Guess)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Spins a wheel to select a pupil's name and displays a single picture. The chosen pupil stands and names the object aloud.", "GameTimerModal", "عجلة الأسماء والتسمية (Spin & Name Wheel)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Displays a target image behind a seated pupil with a 30-second timer. Classmates make physical gestures while the pupil guesses the word.", 5, "GameTimerModal", "Collaborative", "Mid-session", "المقعد الساخن بالصور (Picture Hot Seat)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays a picture for 2 seconds before hiding it. Pupils raise hands to state the single object or color they saw.", 4, "FlashcardModal", "Individual", "ماذا يوجد في الصورة؟ (Flash Picture Naming)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays an animated action prompt (jump, sleep) with a countdown. The class performs the gesture while shouting the action verb.", 3, "RoleplayModal", "Mid-session", "تقليد الحركات والصوت (Action TPR & Speak)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Displays the primary lesson image alongside a 30-second timer. Selected pupils point to parts of the picture and state their names.", 5, "GameTimerModal", "Individual", "Conclusion", "ملخص الصورة الواحدة (1-Picture Lesson Recap)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Covers a vocabulary image behind numbered blocks. Pupils read block numbers aloud for the teacher to remove them and reveal the picture.", 3, "FlashcardModal", "Warm-up", "كشف الصورة المخبأة (3x3 Picture Unmask)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "Description", "Timing", "Title" },
                values: new object[] { "Displays a large letter that flips 3D into a corresponding picture card. Pupils read the letter sound aloud before reading the word.", "Warm-up", "بطاقة الحرف والصورة (3D Letter & Image Card)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Description", "GradeLevel", "Title" },
                values: new object[] { "Displays 3 images and 3 short words. Pupils read a word aloud from their desk and direct the teacher on which picture number to match.", 4, "ربط الكلمة بالصورة (Word-to-Picture Match)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Description", "GradeLevel", "Title" },
                values: new object[] { "Displays a word missing its first letter next to a picture prompt. Pupils write the missing letter on their slates and hold them up.", 4, "ابحث عن الحرف الناقص (Find the Missing Letter)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Automatically slides large letters or sight words across the screen every 3 seconds. The class reads each item in unison.", 5, "GameTimerModal", "Warm-up", "القراءة السريعة للحروف (Flash Letter Speed Read)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays 3 scrambled letter bubbles alongside a picture. Pupils unscramble and write the 3-letter word on their slates within 60 seconds.", 5, "FlashcardModal", "Individual", "إعادة ترتيب الحروف (3-Letter Unscramble)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Plays a stroke-by-stroke letter writing animation. Pupils trace the letter in the air before copying it onto their slates.", 3, "RoleplayModal", "Warm-up", "تتبع الحرف في الهواء ثم اللوحة (Air Write & Slate Write)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 18,
                columns: new[] { "Description", "ModalType", "Title" },
                values: new object[] { "Displays a learned vocabulary image with a 60-second timer. Pupils write the word on their slates from memory.", "FlashcardModal", "كتابة الكلمة البسيطة (Picture-to-Word Slate Writing)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 19,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays team scoreboards and letter audio prompts. One representative per team writes the letter on the physical blackboard.", 4, "InteractiveQuizModal", "Collaborative", "سباق كتابة الحرف على السبورة (Board Relay - Letters)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 20,
                columns: new[] { "Description", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays a vocabulary word missing its final vowel or consonant. Pupils write the complete word on their slates and verify with a partner.", "GroupProjectModal", "Conclusion", "إتمام الكلمة باللوحة (Complete the Word on Slate)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 21,
                columns: new[] { "Description", "ModalType", "TaskType", "Title" },
                values: new object[] { "Renders a 3x3 grid with numbered cells. Tapping a cell reveals a picture; teams state the word orally to claim the mark (X/O).", "InteractiveQuizModal", "Collaborative", "لعبة إكس أو البسيطة (Simple 3x3 Tic-Tac-Toe)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 22,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Shows 4 animated chests. Teams answer a basic picture prompt, and the teacher opens a chest to award bonus team points.", 3, "InteractiveQuizModal", "Conclusion", "صناديق النقاط المخبأة (Lucky Point Chests)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 23,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Displays two 4-step ladders. Correct team responses allow the teacher to move that team's mascot one step up toward the trophy.", 4, "InteractiveQuizModal", "Collaborative", "سلم النجاح بالنقاط (2-Team Ladder Climber)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 24,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Runs a 30-second timer with a picture prompt. Desk neighbors whisper the name, write it on a shared slate, and display it.", 5, "GroupProjectModal", "Collaborative", "Mid-session", "فكر وناقش زميلك (30s Think-Pair-Slate)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 25,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Timing", "Title" },
                values: new object[] { "Displays a picture with a written word underneath. Pupils raise green cards (YES/Match) or red cards (NO/Mismatch).", 3, "GameTimerModal", "Individual", "Warm-up", "لعبة نعم أم لا (Yes/No Traffic Light)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 26,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Title" },
                values: new object[] { "Displays a picture prompt alongside options A and B. Pupils write A or B in large text on their slates and raise them.", 3, "GameTimerModal", "اختيار الخيار الصحيح (2-Choice Quiz)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "Description", "GradeLevel", "ModalType", "TaskType", "Title" },
                values: new object[] { "Plays upbeat audio while pupils pass a soft ball down rows. When the music stops on screen, the pupil holding the ball names the projected object.", 4, "GroupProjectModal", "Collaborative", "لعبة التمرير الموقوتة (Pass the Ball Review)" });

            migrationBuilder.UpdateData(
                table: "Activities",
                keyColumn: "Id",
                keyValue: 28,
                columns: new[] { "Description", "GradeLevel", "ModalType", "Timing", "Title" },
                values: new object[] { "Displays a grid of 6 learned vocabulary images. Clicking an image zooms in with native audio pronunciation for whole-class repetition.", 3, "FlashcardModal", "Warm-up", "جدار المفردات المصور (Visual Picture Wall)" });

            migrationBuilder.InsertData(
                table: "ActivityCompetencies",
                columns: new[] { "ActivityId", "CompetencyId" },
                values: new object[,]
                {
                    { 1, 3 },
                    { 3, 4 },
                    { 6, 1 },
                    { 7, 1 },
                    { 8, 1 },
                    { 9, 2 },
                    { 11, 1 },
                    { 14, 4 },
                    { 16, 3 },
                    { 16, 4 },
                    { 18, 4 },
                    { 19, 4 },
                    { 20, 4 },
                    { 21, 1 },
                    { 21, 3 },
                    { 22, 3 },
                    { 23, 1 },
                    { 23, 3 },
                    { 24, 4 },
                    { 25, 2 },
                    { 25, 3 },
                    { 26, 4 },
                    { 27, 1 },
                    { 27, 2 },
                    { 28, 1 },
                    { 28, 2 }
                });
        }
    }
}

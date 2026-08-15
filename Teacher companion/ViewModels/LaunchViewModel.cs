using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class LaunchViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;

        [ObservableProperty]
        private string _fullName = string.Empty;

        [ObservableProperty]
        private string _wilaya = string.Empty;

        [ObservableProperty]
        private Bitmap? _selectedAvatarBitmap;

        // --- Lock Screen State & Inputs ---
        [ObservableProperty]
        private bool _isLocked;

        [ObservableProperty]
        private string? _unlockPasswordInput;

        [ObservableProperty]
        private string _lockErrorMessage = string.Empty;

        public LaunchViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext;

            LoadUserData();
            CheckInitialLockState();
            //GenerateSounds();
        }

        public void GenerateSounds()
        {
            string rootFolder = @"C:\TeacherMate\Assets\Audio\3AP\";

            // Tuple structure: (Subfolder, FileName, TextToSpeak)
            var audioManifest = new List<(string Subfolder, string FileName, string Text)>
    {
        // =========================================================================
        // SEQUENCE 1: Me, My Family and My Friends
        // =========================================================================
        // Section 1: Hello! / My Name is...
        ("Seq1\\Section1\\Session1_Listen_Repeat", "hello.wav", "Hello"),
        ("Seq1\\Section1\\Session1_Listen_Repeat", "hi.wav", "Hi"),
        ("Seq1\\Section1\\Session1_Listen_Repeat", "goodbye.wav", "Goodbye"),
        ("Seq1\\Section1\\Session1_Listen_Repeat", "what_is_your_name.wav", "What is your name?"),
        ("Seq1\\Section1\\Session1_Listen_Repeat", "my_name_is.wav", "My name is"),
        ("Seq1\\Section1\\Session2_Read_Discover", "letter_a.wav", "Letter A"),
        ("Seq1\\Section1\\Session2_Read_Discover", "apple.wav", "Apple"),

        // Section 2: My Family
        ("Seq1\\Section2\\Session1_Listen_Repeat", "father.wav", "Father"),
        ("Seq1\\Section2\\Session1_Listen_Repeat", "mother.wav", "Mother"),
        ("Seq1\\Section2\\Session1_Listen_Repeat", "brother.wav", "Brother"),
        ("Seq1\\Section2\\Session1_Listen_Repeat", "sister.wav", "Sister"),
        ("Seq1\\Section2\\Session1_Listen_Repeat", "grandfather.wav", "Grandfather"),
        ("Seq1\\Section2\\Session1_Listen_Repeat", "grandmother.wav", "Grandmother"),
        ("Seq1\\Section2\\Session4_Play_Roles", "this_is_my_father.wav", "This is my father"),

        // =========================================================================
        // SEQUENCE 2: My School
        // =========================================================================
        // Section 1: In My Classroom
        ("Seq2\\Section1\\Session1_Listen_Repeat", "pen.wav", "Pen"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "pencil.wav", "Pencil"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "book.wav", "Book"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "copybook.wav", "Copybook"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "eraser.wav", "Eraser"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "ruler.wav", "Ruler"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "bag.wav", "Bag"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "desk.wav", "Desk"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "red.wav", "Red"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "blue.wav", "Blue"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "green.wav", "Green"),
        ("Seq2\\Section1\\Session1_Listen_Repeat", "yellow.wav", "Yellow"),
        ("Seq2\\Section1\\Session4_Play_Roles", "stand_up.wav", "Stand up"),
        ("Seq2\\Section1\\Session4_Play_Roles", "sit_down.wav", "Sit down"),

        // Section 2: Numbers & Days
        ("Seq2\\Section2\\Session1_Listen_Repeat", "one.wav", "One"),
        ("Seq2\\Section2\\Session1_Listen_Repeat", "two.wav", "Two"),
        ("Seq2\\Section2\\Session1_Listen_Repeat", "three.wav", "Three"),
        ("Seq2\\Section2\\Session1_Listen_Repeat", "sunday.wav", "Sunday"),
        ("Seq2\\Section2\\Session1_Listen_Repeat", "monday.wav", "Monday"),

        // =========================================================================
        // SEQUENCE 3: My Home
        // =========================================================================
        // Section 1: Rooms of the House
        ("Seq3\\Section1\\Session1_Listen_Repeat", "house.wav", "House"),
        ("Seq3\\Section1\\Session1_Listen_Repeat", "flat.wav", "Flat"),
        ("Seq3\\Section1\\Session1_Listen_Repeat", "bedroom.wav", "Bedroom"),
        ("Seq3\\Section1\\Session1_Listen_Repeat", "kitchen.wav", "Kitchen"),
        ("Seq3\\Section1\\Session1_Listen_Repeat", "living_room.wav", "Living room"),
        ("Seq3\\Section1\\Session1_Listen_Repeat", "bathroom.wav", "Bathroom"),

        // Section 2: Furniture & Location
        ("Seq3\\Section2\\Session1_Listen_Repeat", "bed.wav", "Bed"),
        ("Seq3\\Section2\\Session1_Listen_Repeat", "table.wav", "Table"),
        ("Seq3\\Section2\\Session1_Listen_Repeat", "chair.wav", "Chair"),
        ("Seq3\\Section2\\Session1_Listen_Repeat", "in.wav", "In"),
        ("Seq3\\Section2\\Session1_Listen_Repeat", "on.wav", "On"),
        ("Seq3\\Section2\\Session1_Listen_Repeat", "under.wav", "Under"),

        // =========================================================================
        // SEQUENCE 4: My Playtime
        // =========================================================================
        // Section 1: Toys
        ("Seq4\\Section1\\Session1_Listen_Repeat", "ball.wav", "Ball"),
        ("Seq4\\Section1\\Session1_Listen_Repeat", "doll.wav", "Doll"),
        ("Seq4\\Section1\\Session1_Listen_Repeat", "robot.wav", "Robot"),
        ("Seq4\\Section1\\Session1_Listen_Repeat", "kite.wav", "Kite"),
        ("Seq4\\Section1\\Session1_Listen_Repeat", "car.wav", "Car"),
        ("Seq4\\Section1\\Session1_Listen_Repeat", "bike.wav", "Bike"),

        // Section 2: Describing Toys
        ("Seq4\\Section2\\Session1_Listen_Repeat", "big.wav", "Big"),
        ("Seq4\\Section2\\Session1_Listen_Repeat", "small.wav", "Small"),
        ("Seq4\\Section2\\Session4_Play_Roles", "i_like_my_robot.wav", "I like my robot"),

        // =========================================================================
        // SEQUENCE 5: My Pets
        // =========================================================================
        // Section 1: Domestic Animals
        ("Seq5\\Section1\\Session1_Listen_Repeat", "cat.wav", "Cat"),
        ("Seq5\\Section1\\Session1_Listen_Repeat", "dog.wav", "Dog"),
        ("Seq5\\Section1\\Session1_Listen_Repeat", "bird.wav", "Bird"),
        ("Seq5\\Section1\\Session1_Listen_Repeat", "rabbit.wav", "Rabbit"),
        ("Seq5\\Section1\\Session1_Listen_Repeat", "fish.wav", "Fish"),

        // Section 2: Describing Pets
        ("Seq5\\Section2\\Session1_Listen_Repeat", "tail.wav", "Tail"),
        ("Seq5\\Section2\\Session1_Listen_Repeat", "ears.wav", "Ears"),
        ("Seq5\\Section2\\Session4_Play_Roles", "i_have_a_cat.wav", "I have a cat"),

        // =========================================================================
        // SEQUENCE 6: My Fancy Birthday
        // =========================================================================
        // Section 1: Happy Birthday!
        ("Seq6\\Section1\\Session1_Listen_Repeat", "cake.wav", "Cake"),
        ("Seq6\\Section1\\Session1_Listen_Repeat", "candle.wav", "Candle"),
        ("Seq6\\Section1\\Session1_Listen_Repeat", "present.wav", "Present"),
        ("Seq6\\Section1\\Session4_Play_Roles", "happy_birthday.wav", "Happy Birthday!"),

        // Section 2: Face & Celebrations
        ("Seq6\\Section2\\Session1_Listen_Repeat", "face.wav", "Face"),
        ("Seq6\\Section2\\Session1_Listen_Repeat", "eyes.wav", "Eyes"),
        ("Seq6\\Section2\\Session1_Listen_Repeat", "nose.wav", "Nose"),
        ("Seq6\\Section2\\Session1_Listen_Repeat", "mouth.wav", "Mouth")
    };

            using (SpeechSynthesizer synth = new SpeechSynthesizer())
            {
                synth.SelectVoiceByHints(VoiceGender.Female, VoiceAge.Adult); // Natural teacher voice
                synth.Rate = -2; // Slower speed for young learners

                foreach (var item in audioManifest)
                {
                    // Build directory structure: SeqX\SectionY\SessionZ
                    string folderPath = Path.Combine(rootFolder, item.Subfolder);
                    Directory.CreateDirectory(folderPath);

                    string filePath = Path.Combine(folderPath, item.FileName);

                    synth.SetOutputToWaveFile(filePath);
                    synth.Speak(item.Text);

                    Console.WriteLine($"Generated: {item.Subfolder}\\{item.FileName}");
                }
            }
        }

        private void CheckInitialLockState()
        {
            try
            {
                var security = _dbContext.SecuritySettings.FirstOrDefault();

                if (security == null || string.IsNullOrWhiteSpace(security.PasswordHash) || security.PasswordHash == "3yNMdHO/vuX+NrypSq1nqbkmWr3JOITPCYFWhVQqAbU=:9SV7gsTGjYf4lFgCmOVPSw==")
                {
                    IsLocked = false;
                    return;
                }

                // If already unlocked in this session, don't show prompt again
                if (App.IsAppUnlocked)
                {
                    IsLocked = false;
                }
                else
                {
                    // First start of the launch screen -> Lock it
                    IsLocked = true;
                }
            }
            catch
            {
                IsLocked = false;
            }
        }

        public void LoadUserData()
        {
            var accountService = App.AccountService;
            if (accountService != null)
            {
                FullName = string.IsNullOrWhiteSpace(accountService.FullName) ? "Teacher" : accountService.FullName;
                Wilaya = string.IsNullOrWhiteSpace(accountService.Wilaya) ? "Not Set" : accountService.Wilaya;
                SelectedAvatarBitmap = accountService.SelectedAvatarBitmap;
            }
        }

        [RelayCommand]
        private void UnlockApp()
        {
            LockErrorMessage = string.Empty;

            try
            {
                var security = _dbContext.SecuritySettings.FirstOrDefault();
                if (security == null || string.IsNullOrWhiteSpace(security.PasswordHash))
                {
                    IsLocked = false;
                    App.IsAppUnlocked = true;
                    return;
                }

                bool isValid = VerifyPasswordHash(UnlockPasswordInput ?? string.Empty, security.PasswordHash);

                if (isValid)
                {
                    IsLocked = false;
                    App.IsAppUnlocked = true; // Mark session as unlocked for the rest of the run
                    UnlockPasswordInput = string.Empty;
                }
                else
                {
                    LockErrorMessage = "Incorrect password. Please try again.";
                }
            }
            catch
            {
                LockErrorMessage = "An error occurred during verification.";
            }
        }

        private bool VerifyPasswordHash(string password, string storedHashWithSalt)
        {
            try
            {
                var parts = storedHashWithSalt.Split(':');
                if (parts.Length != 2) return false;

                byte[] hash = Convert.FromBase64String(parts[0]);
                byte[] salt = Convert.FromBase64String(parts[1]);

                byte[] computedHash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(computedHash, hash);
            }
            catch
            {
                return false;
            }
        }

        [RelayCommand]
        private void OpenTeacherDesk()
        {
            if (IsLocked) return;
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenSettingsHub()
        {
            if (IsLocked) return;
            _windowService.OpenWindow<SettingsHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
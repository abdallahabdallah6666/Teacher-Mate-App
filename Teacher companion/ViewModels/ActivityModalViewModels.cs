using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Teacher_companion.ViewModels
{
    // =========================================================================
    // BASE MODAL VIEWMODEL
    // =========================================================================
    public abstract partial class BaseActivityModalViewModel : ViewModelBase
    {
        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _instructions = string.Empty;

        [ObservableProperty]
        private string _themeTag = "General";

        [ObservableProperty]
        private string _targetGrade = "3AP"; // Fallback default

        public event EventHandler? RequestClose;

        public BaseActivityModalViewModel()
        {
            if (App.ClassData?.SelectedGrade != null)
            {
                TargetGrade = App.ClassData.SelectedGrade;
            }
        }

        [RelayCommand]
        protected virtual void CloseModal()
        {
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
    }

    // =========================================================================
    // SPECIFIC GAME VIEWMODELS (ACTIVITIES 01 - 10)
    // =========================================================================

    // Activity 01: Where is the Sound?
    public partial class WhereIsTheSoundModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _leftImagePath = string.Empty;
        [ObservableProperty] private string _rightImagePath = string.Empty;

        public WhereIsTheSoundModalViewModel()
        {
            Title = "أين الصوت؟ (Where is the Sound?)";
            Instructions = "Listen to the sound and identify which image matches audio source.";
        }

        [RelayCommand] public void PlayAudio() { }
        [RelayCommand] public void RevealAnswer() { }
        [RelayCommand] public void NextQuestion() { }
    }

    // Activity 02: Sound Echo
    public partial class SoundEchoModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private bool _isAudioPlaying;
        [ObservableProperty] private string _targetWord = string.Empty;
        [ObservableProperty] private bool _isWordRevealed;

        public SoundEchoModalViewModel()
        {
            Title = "صدى الأصوات (Sound Echo)";
            Instructions = "Listen to the target pronunciation and repeat aloud as a class.";
        }

        [RelayCommand] public void PlayEchoAudio() { }
        [RelayCommand] public void RevealWord() => IsWordRevealed = true;
        [RelayCommand] public void NextSound() => IsWordRevealed = false;
    }

    // Activity 03: Letter Sound Slate Dictation
    public partial class LetterSoundDictationModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private int _timerCountdown = 10;
        [ObservableProperty] private string _correctLetter = "A";
        [ObservableProperty] private bool _isLetterRevealed;

        public LetterSoundDictationModalViewModel()
        {
            Title = "إملاء الحروف على اللوحة (Slate Dictation)";
            Instructions = "Listen to the sound, write the letter on your slate, and reveal when time is up.";
        }

        [RelayCommand] public void PlayDictation() { }
        [RelayCommand] public void StartTimer() { }
        [RelayCommand] public void RevealLetter() => IsLetterRevealed = true;
        [RelayCommand] public void NextDictation() => IsLetterRevealed = false;
    }

    // Activity 04: Read, Cut, Match
    public partial class ReadCutMatchModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _word1 = string.Empty;
        [ObservableProperty] private string _word2 = string.Empty;
        [ObservableProperty] private string _image1Path = string.Empty;
        [ObservableProperty] private string _image2Path = string.Empty;

        public ReadCutMatchModalViewModel()
        {
            Title = "قراءة وقص واقتران (Read, Cut, Match)";
            Instructions = "Match each printed word to its corresponding target picture.";
        }

        [RelayCommand] public void CheckMatches() { }
        [RelayCommand] public void NextPair() { }
    }

    // Activity 05: Guess Hidden Picture
    public partial class GuessHiddenPictureModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _hiddenImagePath = string.Empty;
        [ObservableProperty] private double _tile1Opacity = 1.0;
        [ObservableProperty] private double _tile2Opacity = 1.0;
        [ObservableProperty] private double _tile3Opacity = 1.0;
        [ObservableProperty] private double _tile4Opacity = 1.0;

        public GuessHiddenPictureModalViewModel()
        {
            Title = "تخمين الصورة المخفية (Guess Hidden Picture)";
            Instructions = "Uncover tiles one by one and guess the target vocabulary image.";
        }

        [RelayCommand]
        public void RevealTile(string tileNumber)
        {
            switch (tileNumber)
            {
                case "1": Tile1Opacity = 0.0; break;
                case "2": Tile2Opacity = 0.0; break;
                case "3": Tile3Opacity = 0.0; break;
                case "4": Tile4Opacity = 0.0; break;
            }
        }

        [RelayCommand]
        public void RevealAll()
        {
            Tile1Opacity = Tile2Opacity = Tile3Opacity = Tile4Opacity = 0.0;
        }

        [RelayCommand]
        public void NextImage()
        {
            Tile1Opacity = Tile2Opacity = Tile3Opacity = Tile4Opacity = 1.0;
        }
    }

    // Activity 06: Word Cubes
    public partial class WordCubesModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _targetImagePath = string.Empty;
        [ObservableProperty] private string _cube1Letter = string.Empty;
        [ObservableProperty] private string _cube2Letter = string.Empty;
        [ObservableProperty] private string _cube3Letter = string.Empty;

        public WordCubesModalViewModel()
        {
            Title = "تركيب الكلمات بالمكعبات (Word Cubes)";
            Instructions = "Arrange letter cubes in the correct order to spell the image word.";
        }

        [RelayCommand] public void Shuffle() { }
        [RelayCommand] public void NextWord() { }
    }

    // Activity 07: Alphabet Wheel
    public partial class AlphabetWheelModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _selectedLetter = "A";
        [ObservableProperty] private string _generatedWord = string.Empty;

        public AlphabetWheelModalViewModel()
        {
            Title = "عجلة الحروف والكلمات (Alphabet Wheel)";
            Instructions = "Spin the wheel to select a letter and generate a target vocabulary word.";
        }

        [RelayCommand] public void SpinWheel() { }
    }

    // Activity 08: Speed Gesture Quiz
    public partial class SpeedGestureQuizModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _promptQuestion = string.Empty;
        [ObservableProperty] private int _timerSeconds = 15;

        public SpeedGestureQuizModalViewModel()
        {
            Title = "مسابقة السرعة والإشارة (Speed & Gesture Quiz)";
            Instructions = "Perform the correct physical action or gesture before the countdown reaches zero.";
        }

        [RelayCommand] public void StartTimer() { }
        [RelayCommand] public void NextQuestion() { }
    }

    // Activity 09: Letter Catch
    public partial class LetterCatchModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private double _targetX = 100;
        [ObservableProperty] private double _targetY = 100;
        [ObservableProperty] private string _targetLetter = "B";

        public LetterCatchModalViewModel()
        {
            Title = "صيد الحروف/الكلمات (Letter Catch)";
            Instructions = "Identify and catch the moving target letter or word on stage.";
        }

        [RelayCommand] public void Catch() { }
        [RelayCommand] public void Reset() { }
    }

    // Activity 10: Word Growth Tree
    public partial class WordGrowthTreeModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _rootWord = string.Empty;
        [ObservableProperty] private ObservableCollection<string> _derivedWords = new();

        public WordGrowthTreeModalViewModel()
        {
            Title = "شجرة الكلمات (Word Growth Tree)";
            Instructions = "Build a vocabulary tree by adding words related to the central root topic.";
        }

        [RelayCommand] public void AddWord() { }
        [RelayCommand] public void NextRoot() { }
    }

    // =========================================================================
    // LEGACY & GENERIC MODAL VIEWMODELS
    // =========================================================================

    public partial class ListeningModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _currentTargetWord = string.Empty;
        [ObservableProperty] private string _audioFilePath = string.Empty;
        [ObservableProperty] private string _phonicsSound = string.Empty;
        [ObservableProperty] private ObservableCollection<ListeningOption> _options = new();
        [ObservableProperty] private string _feedbackMessage = "Listen carefully and choose the correct answer!";

        public ListeningModalViewModel()
        {
            Title = "Listening & Phonics Practice";
            Instructions = "Click the play button to listen, then select the matching image or letter sound.";
        }

        [RelayCommand]
        public void PlayAudio()
        {
            FeedbackMessage = "Playing audio...";
        }

        [RelayCommand]
        public void SelectOption(ListeningOption selected)
        {
            foreach (var opt in Options) opt.IsSelected = false;
            selected.IsSelected = true;

            FeedbackMessage = selected.IsCorrect ? " Great Job! That is correct." : " Try again!";
        }
    }

    public partial class ListeningOption : ObservableObject
    {
        [ObservableProperty] private string _label = string.Empty;
        [ObservableProperty] private string _imagePath = string.Empty;
        [ObservableProperty] private bool _isCorrect;
        [ObservableProperty] private bool _isSelected;
    }

    public partial class FlashcardItem : ObservableObject
    {
        [ObservableProperty] private string _word = string.Empty;
        [ObservableProperty] private string _imagePath = string.Empty;
        [ObservableProperty] private string _category = string.Empty;
        [ObservableProperty] private bool _isFlipped;
    }

    public partial class FlashcardModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private ObservableCollection<FlashcardItem> _cards = new();
        [ObservableProperty] private int _currentIndex = -1;
        [ObservableProperty] private FlashcardItem? _currentCard;

        public FlashcardModalViewModel()
        {
            Title = "Flashcard Exploration";
            Instructions = "Click 'Flip Card' to reveal the word, or use arrows to navigate.";
        }

        public void LoadCards(IEnumerable<FlashcardItem> items)
        {
            Cards = new ObservableCollection<FlashcardItem>(items ?? Enumerable.Empty<FlashcardItem>());

            if (Cards.Count > 0)
            {
                CurrentIndex = 0;
                CurrentCard = Cards[0];
            }
            else
            {
                CurrentIndex = -1;
                CurrentCard = null;
            }
        }

        private bool HasCards() => Cards.Count > 0;

        [RelayCommand(CanExecute = nameof(HasCards))]
        public void FlipCard()
        {
            if (CurrentCard != null) CurrentCard.IsFlipped = !CurrentCard.IsFlipped;
        }

        [RelayCommand(CanExecute = nameof(HasCards))]
        public void NextCard()
        {
            if (Cards.Count == 0) return;
            CurrentIndex = (CurrentIndex + 1) % Cards.Count;
            CurrentCard = Cards[CurrentIndex];
            if (CurrentCard != null) CurrentCard.IsFlipped = false;
        }

        [RelayCommand(CanExecute = nameof(HasCards))]
        public void PreviousCard()
        {
            if (Cards.Count == 0) return;
            CurrentIndex = (CurrentIndex - 1 + Cards.Count) % Cards.Count;
            CurrentCard = Cards[CurrentIndex];
            if (CurrentCard != null) CurrentCard.IsFlipped = false;
        }
    }

    public partial class GameTimerModalViewModel : BaseActivityModalViewModel
    {
        private DispatcherTimer? _timer;

        [ObservableProperty] private int _timeRemainingSeconds = 60;
        [ObservableProperty] private string _timerDisplay = "01:00";
        [ObservableProperty] private bool _isRunning;
        [ObservableProperty] private int _team1Score;
        [ObservableProperty] private int _team2Score;

        public GameTimerModalViewModel()
        {
            Title = "Timed Activity Routine";
            Instructions = "Start the timer for quick-fire student responses or physical transitions.";
            UpdateDisplay();
        }

        [RelayCommand]
        public void StartTimer()
        {
            if (IsRunning) return;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };

            _timer.Tick += (s, e) =>
            {
                if (TimeRemainingSeconds > 0)
                {
                    TimeRemainingSeconds--;
                    UpdateDisplay();
                }
                else
                {
                    StopTimer();
                }
            };

            _timer.Start();
            IsRunning = true;
        }

        [RelayCommand]
        public void StopTimer()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer = null;
            }
            IsRunning = false;
        }

        [RelayCommand]
        public void ResetTimer()
        {
            StopTimer();
            TimeRemainingSeconds = 60;
            UpdateDisplay();
        }

        [RelayCommand] public void AddTeam1Point() => Team1Score++;
        [RelayCommand] public void SubtractTeam1Point() => Team1Score = Math.Max(0, Team1Score - 1);
        [RelayCommand] public void AddTeam2Point() => Team2Score++;
        [RelayCommand] public void SubtractTeam2Point() => Team2Score = Math.Max(0, Team2Score - 1);

        private void UpdateDisplay()
        {
            TimeSpan ts = TimeSpan.FromSeconds(TimeRemainingSeconds);
            TimerDisplay = ts.ToString(@"mm\:ss");
        }

        protected override void CloseModal()
        {
            StopTimer();
            base.CloseModal();
        }
    }

    public partial class InteractiveQuizModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _questionPrompt = string.Empty;
        [ObservableProperty] private string _scrambledWord = string.Empty;
        [ObservableProperty] private string _userAnswer = string.Empty;
        [ObservableProperty] private ObservableCollection<QuizOption> _quizOptions = new();
        [ObservableProperty] private string _statusFeedback = string.Empty;

        public InteractiveQuizModalViewModel()
        {
            Title = "Interactive Board Quiz";
            Instructions = "Solve the word unscramble, select the correct answer, or spot the odd one out!";
        }

        [RelayCommand]
        public void CheckUnscramble()
        {
            if (string.Equals(UserAnswer?.Trim(), QuestionPrompt?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                StatusFeedback = " Correct Spelling!";
            }
            else
            {
                StatusFeedback = " Incorrect. Try again!";
            }
        }

        [RelayCommand]
        public void SubmitAnswer(QuizOption option)
        {
            StatusFeedback = option.IsCorrect
                ? $" Correct! {option.Text} is the right answer."
                : $" Incorrect. {option.Text} is not correct.";
        }
    }

    public partial class QuizOption : ObservableObject
    {
        [ObservableProperty] private string _text = string.Empty;
        [ObservableProperty] private string _imagePath = string.Empty;
        [ObservableProperty] private bool _isCorrect;
    }

    public partial class RoleplayModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _currentActionPrompt = string.Empty;
        [ObservableProperty] private string _roleplayContext = string.Empty;
        [ObservableProperty] private ObservableCollection<string> _actionCards = new();
        [ObservableProperty] private int _currentPromptIndex;

        public RoleplayModalViewModel()
        {
            Title = "TPR & Action Roleplay";
            Instructions = "Pick a card and ask a student/group to act out the command or vocabulary word.";
        }

        [RelayCommand]
        public void DrawNextAction()
        {
            if (ActionCards.Count == 0) return;
            CurrentPromptIndex = (CurrentPromptIndex + 1) % ActionCards.Count;
            CurrentActionPrompt = ActionCards[CurrentPromptIndex];
        }
    }

    public partial class GroupProjectModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty] private string _groupTaskDescription = string.Empty;
        [ObservableProperty] private int _groupSize = 2;
        [ObservableProperty] private ObservableCollection<string> _assignedPairs = new();

        public GroupProjectModalViewModel()
        {
            Title = "Collaborative Group Activity";
            Instructions = "Divide the class into pairs or small groups and assign interactive peer tasks.";
        }

        [RelayCommand]
        public void GenerateRandomPairs()
        {
            AssignedPairs.Clear();
            AssignedPairs.Add("Pair 1: Ask 'What is your name?'");
            AssignedPairs.Add("Pair 2: Ask 'How old are you?'");
            AssignedPairs.Add("Pair 3: Ask 'What color is your bag?'");
        }
    }
}
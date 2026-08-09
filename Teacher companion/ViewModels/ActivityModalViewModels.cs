using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Teacher_companion.ViewModels
{
    // =========================================================================
    // BASE MODAL VIEWMODEL
    // =========================================================================
    public abstract partial class BaseActivityModalViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _instructions = string.Empty;

        [ObservableProperty]
        private string _themeTag = "General";

        public event EventHandler? RequestClose;

        [ObservableProperty]
        private string _targetGrade = "3AP"; // Fallback default

        public BaseActivityModalViewModel()
        {
            // Safely pull active global class grade if available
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
    // 1. LISTENING & PHONICS MODAL VIEWMODEL
    //    (For: Simon Says, Greeting Routine, Phonics Hop, Whisper Chain, etc.)
    // =========================================================================
    public partial class ListeningModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty]
        private string _currentTargetWord = string.Empty;

        [ObservableProperty]
        private string _audioFilePath = string.Empty;

        [ObservableProperty]
        private string _phonicsSound = string.Empty; // e.g. "/sh/", "/ch/", "/p/"

        [ObservableProperty]
        private ObservableCollection<ListeningOption> _options = new();

        [ObservableProperty]
        private string _feedbackMessage = "Listen carefully and choose the correct answer!";

        public ListeningModalViewModel()
        {
            Title = "Listening & Phonics Practice";
            Instructions = "Click the play button to listen, then select the matching image or letter sound.";
        }

        [RelayCommand]
        public void PlayAudio()
        {
            // Trigger audio playback service or audio engine using AudioFilePath
            System.Diagnostics.Debug.WriteLine($"[Audio Playback] Playing: {AudioFilePath} or Phonics: {PhonicsSound}");
            FeedbackMessage = "Playing audio...";
        }

        [RelayCommand]
        public void SelectOption(ListeningOption selected)
        {
            foreach (var opt in Options) opt.IsSelected = false;
            selected.IsSelected = true;

            if (selected.IsCorrect)
            {
                FeedbackMessage = " Great Job! That is correct.";
            }
            else
            {
                FeedbackMessage = " Try again!";
            }
        }
    }

    public partial class ListeningOption : ObservableObject
    {
        [ObservableProperty] private string _label = string.Empty;
        [ObservableProperty] private string _imagePath = string.Empty;
        [ObservableProperty] private bool _isCorrect;
        [ObservableProperty] private bool _isSelected;
    }

    // =========================================================================
    // 2. VISUAL & FLASHCARD MODAL VIEWMODEL
    //    (For: Visual Picture Wall, Flash & Freeze, What's Missing?, 3D Flashcards)
    // =========================================================================
    public partial class FlashcardModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty]
        private ObservableCollection<FlashcardItem> _cards = new();

        [ObservableProperty]
        private int _currentIndex;

        [ObservableProperty]
        private FlashcardItem? _currentCard;

        public FlashcardModalViewModel()
        {
            Title = "Flashcard Exploration";
            Instructions = "Click 'Flip' to reveal the word/picture, or use arrows to navigate.";
        }

        public void LoadCards(System.Collections.Generic.IEnumerable<FlashcardItem> items)
        {
            Cards = new ObservableCollection<FlashcardItem>(items);
            if (Cards.Any())
            {
                CurrentIndex = 0;
                CurrentCard = Cards[0];
            }
        }

        [RelayCommand]
        public void FlipCard()
        {
            if (CurrentCard != null)
            {
                CurrentCard.IsFlipped = !CurrentCard.IsFlipped;
            }
        }

        [RelayCommand]
        public void NextCard()
        {
            if (Cards.Count == 0) return;
            if (CurrentCard != null) CurrentCard.IsFlipped = false;
            CurrentIndex = (CurrentIndex + 1) % Cards.Count;
            CurrentCard = Cards[CurrentIndex];
        }

        [RelayCommand]
        public void PreviousCard()
        {
            if (Cards.Count == 0) return;
            if (CurrentCard != null) CurrentCard.IsFlipped = false;
            CurrentIndex = (CurrentIndex - 1 + Cards.Count) % Cards.Count;
            CurrentCard = Cards[CurrentIndex];
        }
    }

    public partial class FlashcardItem : ObservableObject
    {
        [ObservableProperty] private string _word = string.Empty;
        [ObservableProperty] private string _imagePath = string.Empty;
        [ObservableProperty] private string _category = string.Empty;
        [ObservableProperty] private bool _isFlipped;
    }

    // =========================================================================
    // 3. TIMED ROUTINES & COUNTDOWN MODAL VIEWMODEL
    //    (For: Magic Ball, Brain Break, Categories Countdown, Pass the Ball)
    // =========================================================================
    public partial class GameTimerModalViewModel : BaseActivityModalViewModel
    {
        private System.Timers.Timer? _timer;

        [ObservableProperty]
        private int _timeRemainingSeconds = 60;

        [ObservableProperty]
        private string _timerDisplay = "01:00";

        [ObservableProperty]
        private bool _isRunning;

        [ObservableProperty]
        private int _team1Score;

        [ObservableProperty]
        private int _team2Score;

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

            _timer = new System.Timers.Timer(1000);
            _timer.Elapsed += (s, e) =>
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
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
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
    }

    // =========================================================================
    // 4. INTERACTIVE BOARD & QUIZ MODAL VIEWMODEL
    //    (For: Fly Swatter, Letter Unscramble, Odd One Out, Two Truths One Lie)
    // =========================================================================
    public partial class InteractiveQuizModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty]
        private string _questionPrompt = string.Empty;

        [ObservableProperty]
        private string _scrambledWord = string.Empty;

        [ObservableProperty]
        private string _userAnswer = string.Empty;

        [ObservableProperty]
        private ObservableCollection<QuizOption> _quizOptions = new();

        [ObservableProperty]
        private string _statusFeedback = string.Empty;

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
            if (option.IsCorrect)
            {
                StatusFeedback = $" Correct! {option.Text} is the right answer.";
            }
            else
            {
                StatusFeedback = $" Incorrect. {option.Text} is not correct.";
            }
        }
    }

    public partial class QuizOption : ObservableObject
    {
        [ObservableProperty] private string _text = string.Empty;
        [ObservableProperty] private string _imagePath = string.Empty;
        [ObservableProperty] private bool _isCorrect;
    }

    // =========================================================================
    // 5. PHYSICAL & ROLEPLAY TPR MODAL VIEWMODEL
    //    (For: Air Writing, Act & Guess, Preposition Freeze)
    // =========================================================================
    public partial class RoleplayModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty]
        private string _currentActionPrompt = string.Empty;

        [ObservableProperty]
        private string _roleplayContext = string.Empty;

        [ObservableProperty]
        private ObservableCollection<string> _actionCards = new();

        [ObservableProperty]
        private int _currentPromptIndex;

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

    // =========================================================================
    // 6. COLLABORATIVE & GROUP MODAL VIEWMODEL
    //    (For: Find Your Partner, Think-Pair-Share)
    // =========================================================================
    public partial class GroupProjectModalViewModel : BaseActivityModalViewModel
    {
        [ObservableProperty]
        private string _groupTaskDescription = string.Empty;

        [ObservableProperty]
        private int _groupSize = 2; // Default pair work

        [ObservableProperty]
        private ObservableCollection<string> _assignedPairs = new();

        public GroupProjectModalViewModel()
        {
            Title = "Collaborative Group Activity";
            Instructions = "Divide the class into pairs or small groups and assign interactive peer tasks.";
        }

        [RelayCommand]
        public void GenerateRandomPairs()
        {
            // Placeholder logic for quick student/pair generation
            AssignedPairs.Clear();
            AssignedPairs.Add("Pair 1: Ask 'What is your name?'");
            AssignedPairs.Add("Pair 2: Ask 'How old are you?'");
            AssignedPairs.Add("Pair 3: Ask 'What color is your bag?'");
        }
    }
}
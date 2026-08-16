using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class RollCallViewModel : ObservableObject
    {
        private readonly IWindowService _windowService;

        // XAML sidebar binds its ItemsSource directly here
        public ObservableCollection<PupilModel> PupilRoster { get; } = new();

        // Tracks the active student; UI updates automatically on change
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CurrentPupilName))]
        [NotifyPropertyChangedFor(nameof(IsSummaryModalVisible))]
        [NotifyPropertyChangedFor(nameof(AreNavigationControlsEnabled))]
        [NotifyPropertyChangedFor(nameof(AreTabContentsEnabled))]
        private PupilModel? _currentPupil;

        // Main card header display text
        public string CurrentPupilName => CurrentPupil != null
            ? $"{CurrentPupil.FirstName} {CurrentPupil.LastName}"
            : "Roll Call Complete";

        // GLITCH FIX FILTER: Delays the drawing of the overlay until the 3-second delay fully concludes
        private bool _showSummaryPanelTransition = false;

        // Avalonia condition: Controls whether your full-screen locking overlay UserControl is active
        public bool IsSummaryModalVisible => CurrentPupil == null && _showSummaryPanelTransition && PupilRoster.Count > 0;

        // Generator dynamically handles IsFirstRunOfToday property mapping 
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreNavigationControlsEnabled))]
        private bool _isFirstRunOfToday = true;

        // CONDITION 1: First time locks everything. Re-entry lets you use tabs and back buttons while modal is open.
        public bool AreNavigationControlsEnabled => !IsSummaryModalVisible || !IsFirstRunOfToday;

        // CONDITION 2: Active elements inside tabs ( Roster lists, Present/Absent keys ) ALWAYS lock during modal popups.
        public bool AreTabContentsEnabled => !IsSummaryModalVisible;

        // Real-time metrics calculations for your UserControl summary panel
        public int TotalPupilsCount => PupilRoster.Count;
        public int PresentCount => PupilRoster.Count(p => p.AttendanceStatus == "Present");
        public int AbsentCount => PupilRoster.Count(p => p.AttendanceStatus == "Absent");

        // Dynamic LINQ filters feeding your summary UserControl list boxes
        public System.Collections.IEnumerable PresentPupils => PupilRoster.Where(p => p.AttendanceStatus == "Present");
        public System.Collections.IEnumerable AbsentPupils => PupilRoster.Where(p => p.AttendanceStatus == "Absent");

        // UNDO ENGINE STATE METRICS
        private PupilModel? _lastActionPupil;

        [ObservableProperty]
        private bool _isUndoVisible = false;

        private PupilModel? _selectedSummaryPupil;
        public PupilModel? SelectedSummaryPupil
        {
            get => _selectedSummaryPupil;
            set
            {
                if (value == null) return;

                // Dynamic Interception: Flip the attendance string on row tap
                value.AttendanceStatus = value.AttendanceStatus == "Present" ? "Absent" : "Present";

                // Broadcaster: Force Avalonia to re-filter lists and calculate counts immediately
                RefreshSummaryMetrics();

                // Reset selection reference so the same row can be tapped back-to-back safely
                _selectedSummaryPupil = null;
                OnPropertyChanged(nameof(SelectedSummaryPupil));
            }
        }

        public RollCallViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            if (AppState.SelectedClassroomId > 0)
            {
                LoadClassRoster(AppState.SelectedClassroomId);
            }
        }

        /// <summary>
        /// Pulls the class list and cross-references today's database absence states before rendering
        /// </summary>
        public void LoadClassRoster(int classroomId)
        {
            PupilRoster.Clear();
            DateTime today = DateTime.Today;

            // 1. Pull the classroom base list from the database
            var pupils = App.DbContext.Pupils
                .Where(p => p.ClassId == classroomId)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToList();

            // 2. Gather active IDs to pull a fast single-trip query against the absences table
            var pupilIds = pupils.Select(p => p.Id).ToList();

            // 3. Consult database logs for today's date
            var todaysSavedAbsences = App.DbContext.PupilAbsences
                .Where(a => pupilIds.Contains(a.PupilId) && a.AbsenceDate.Date == today)
                .ToList();

            // 4. Map records securely into your NotMapped attendance state keys
            foreach (var pupil in pupils)
            {
                var savedRecord = todaysSavedAbsences.FirstOrDefault(a => a.PupilId == pupil.Id);

                if (savedRecord != null)
                {
                    pupil.AttendanceStatus = savedRecord.IsPresent ? "Present" : "Absent";
                }
                else
                {
                    pupil.AttendanceStatus = "Unmarked";
                }

                PupilRoster.Add(pupil);
            }

            // 5. Intelligent Re-Entry Verification Engine
            bool recordsExistForToday = todaysSavedAbsences.Any();

            if (recordsExistForToday)
            {
                IsFirstRunOfToday = false; // consultation review mode
                CurrentPupil = null;        // Drop student selection to launch summary screen immediately
                _showSummaryPanelTransition = true; // Instantly bypass delay logic for re-entry loads
                RefreshSummaryMetrics();
            }
            else
            {
                IsFirstRunOfToday = true;  // Fresh session run mode
                _showSummaryPanelTransition = false;
                // Queue up the first student who needs to be actioned
                CurrentPupil = PupilRoster.FirstOrDefault(p => p.AttendanceStatus == "Unmarked" || string.IsNullOrEmpty(p.AttendanceStatus))
                               ?? PupilRoster.FirstOrDefault();
            }
        }

        /// <summary>
        /// Bound to the "Present" button in XAML
        /// </summary>
        [RelayCommand]
        private void Agree()
        {
            if (CurrentPupil == null) return;

            // Store row history snapshot before altering its value
            _lastActionPupil = CurrentPupil;
            CurrentPupil.AttendanceStatus = "Present";

            // Launch the snappy 2.5s timer overlay lifecycle
            ShowUndoNotification();
            AdvanceToNextPupil();
        }

        /// <summary>
        /// Bound to the "Absent" button in XAML
        /// </summary>
        [RelayCommand]
        private void DontAgree()
        {
            if (CurrentPupil == null) return;

            // Store row history snapshot before altering its value
            _lastActionPupil = CurrentPupil;
            CurrentPupil.AttendanceStatus = "Absent";

            // Launch the snappy 2.5s timer overlay lifecycle
            ShowUndoNotification();
            AdvanceToNextPupil();
        }

        /// <summary>
        /// Reverts the last recorded tracking action and restores student context state
        /// </summary>
        [RelayCommand]
        private void Undo()
        {
            if (_lastActionPupil == null) return;

            // 1. Reset its status string back to clear
            _lastActionPupil.AttendanceStatus = "Unmarked";

            // 2. Point selection pointer back onto this pupil row item snapshot
            CurrentPupil = _lastActionPupil;

            // 3. Flush properties references and toggle off toast bar view
            _lastActionPupil = null;
            IsUndoVisible = false;
            _showSummaryPanelTransition = false; // Locks the summary view back down if we undid the final row

            // 4. Force synchronization broadcast across components
            RefreshSummaryMetrics();
        }

        /// <summary>
        /// Snappy background timer engine managing the undo panel visibility timeline
        /// </summary>
        private async void ShowUndoNotification()
        {
            IsUndoVisible = true;
            var captureInstance = _lastActionPupil;

            // High speed 2.5s display delay window sequence
            await Task.Delay(2000);

            // Safety check: ensure another click hasn't overwritten history tracking snapshots
            if (_lastActionPupil == captureInstance)
            {
                IsUndoVisible = false;
            }
        }

        /// <summary>
        /// Helper logic to cleanly cycle to the next student or pause with a delay at the end
        /// </summary>
        private async void AdvanceToNextPupil()
        {
            if (CurrentPupil == null || PupilRoster.Count == 0) return;

            int currentIndex = PupilRoster.IndexOf(CurrentPupil);
            int nextIndex = currentIndex + 1;

            if (nextIndex < PupilRoster.Count)
            {
                CurrentPupil = PupilRoster[nextIndex];
            }
            else
            {
                // TWEAK 2: The final student row has been actioned! Clear selection pointer instantly.
                var transitionCheckInstance = _lastActionPupil;
                CurrentPupil = null;
                _showSummaryPanelTransition = false; // Keeps summary panels hidden during the countdown window
                OnPropertyChanged(nameof(IsSummaryModalVisible));

                // Hold execution thread window for exactly 2000 milliseconds (2 seconds) to let them hit the Undo Bar!
                await Task.Delay(2000);

                // Verification: If the user hit undo, history changes, completely canceling the transition!
                if (_lastActionPupil == transitionCheckInstance)
                {
                    IsUndoVisible = false; // Hide the undo toast bar safely
                    _showSummaryPanelTransition = true; // Release lock layout gateway
                    RefreshSummaryMetrics(); // Launch the summary overlay panels cleanly!
                }
            }
        }

        /// <summary>
        /// Helper utility method to update all UI-bound summary items inside Avalonia
        /// </summary>
        private void RefreshSummaryMetrics()
        {
            OnPropertyChanged(nameof(IsSummaryModalVisible));
            OnPropertyChanged(nameof(PresentPupils));
            OnPropertyChanged(nameof(AbsentPupils));
            OnPropertyChanged(nameof(PresentCount));
            OnPropertyChanged(nameof(AbsentCount));
            OnPropertyChanged(nameof(TotalPupilsCount));
            OnPropertyChanged(nameof(AreNavigationControlsEnabled));
            OnPropertyChanged(nameof(AreTabContentsEnabled));
        }

        /// <summary>
        /// Bound to the Submit Button inside your RollCallSummaryView control. Updates PupilAbsences context.
        /// </summary>
        [RelayCommand]
        private void SubmitAttendance()
        {
            if (PupilRoster.Count == 0) return;

            try
            {
                DateTime today = DateTime.Today;
                var pupilIds = PupilRoster.Select(p => p.Id).ToList();

                // 1. Idempotency Check: Find and sweep away any duplicate logs submitted for today
                var existingAbsences = App.DbContext.PupilAbsences
                    .Where(a => pupilIds.Contains(a.PupilId) && a.AbsenceDate.Date == today)
                    .ToList();

                if (existingAbsences.Any())
                {
                    App.DbContext.PupilAbsences.RemoveRange(existingAbsences);
                }

                // 2. Data Transformation: Convert active memory states into physical boolean database definitions
                foreach (var pupil in PupilRoster)
                {
                    var logEntry = new PupilAbsence
                    {
                        PupilId = pupil.Id,
                        AbsenceDate = today,
                        IsPresent = pupil.AttendanceStatus == "Present",
                        LastUpdated = DateTime.UtcNow
                    };

                    App.DbContext.PupilAbsences.Add(logEntry);
                }

                // 3. Commit batch transactions to SQL database engine file
                App.DbContext.SaveChanges();

                // 4. Navigate out cleanly
                GoBack();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Database transactional write failure: {ex.Message}");
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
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
    public partial class RollCallViewModel : ViewModelBase
    {
        #region Fields & Services

        public readonly IWindowService _windowService;
        private bool _showSummaryPanelTransition = false;
        private PupilModel? _lastActionPupil;
        private PupilModel? _selectedSummaryPupil;

        #endregion

        #region Properties & Collections

        public ObservableCollection<PupilModel> PupilRoster { get; } = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CurrentPupilName))]
        [NotifyPropertyChangedFor(nameof(IsSummaryModalVisible))]
        [NotifyPropertyChangedFor(nameof(AreNavigationControlsEnabled))]
        [NotifyPropertyChangedFor(nameof(AreTabContentsEnabled))]
        private PupilModel? _currentPupil;

        public string CurrentPupilName => CurrentPupil != null
            ? $"{CurrentPupil.FirstName} {CurrentPupil.LastName}"
            : "Roll Call Complete";

        public bool IsSummaryModalVisible => CurrentPupil == null && _showSummaryPanelTransition && PupilRoster.Count > 0;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AreNavigationControlsEnabled))]
        private bool _isFirstRunOfToday = true;

        public bool AreNavigationControlsEnabled => !IsSummaryModalVisible || !IsFirstRunOfToday;

        public bool AreTabContentsEnabled => !IsSummaryModalVisible;

        public int TotalPupilsCount => PupilRoster.Count;
        public int PresentCount => PupilRoster.Count(p => p.AttendanceStatus == "Present");
        public int AbsentCount => PupilRoster.Count(p => p.AttendanceStatus == "Absent");

        public System.Collections.IEnumerable PresentPupils => PupilRoster.Where(p => p.AttendanceStatus == "Present");
        public System.Collections.IEnumerable AbsentPupils => PupilRoster.Where(p => p.AttendanceStatus == "Absent");

        [ObservableProperty]
        private bool _isUndoVisible = false;

        public PupilModel? SelectedSummaryPupil
        {
            get => _selectedSummaryPupil;
            set
            {
                if (value == null) return;

                value.AttendanceStatus = value.AttendanceStatus == "Present" ? "Absent" : "Present";
                RefreshSummaryMetrics();

                _selectedSummaryPupil = null;
                OnPropertyChanged(nameof(SelectedSummaryPupil));
            }
        }

        #endregion

        #region Constructor

        public RollCallViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            if (App.ClassData.SelectedClassroomId > 0)
            {
                _ = LoadClassRosterAsync(App.ClassData.SelectedClassroomId);
            }
        }

        #endregion

        #region Data Loading

        public async Task LoadClassRosterAsync(int classroomId)
        {
            PupilRoster.Clear();
            DateTime today = DateTime.Today;

            var (pupils, todaysSavedAbsences) = await RunDbAsync(db =>
            {
                var pList = db.Pupils
                    .Where(p => p.ClassId == classroomId)
                    .OrderBy(p => p.LastName)
                    .ThenBy(p => p.FirstName)
                    .ToList();

                var pIds = pList.Select(p => p.Id).ToList();

                var aList = db.PupilAbsences
                    .Where(a => pIds.Contains(a.PupilId) && a.AbsenceDate.Date == today)
                    .ToList();

                return (pList, aList);
            });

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

            bool recordsExistForToday = todaysSavedAbsences.Any();

            if (recordsExistForToday)
            {
                IsFirstRunOfToday = false;
                CurrentPupil = null;
                _showSummaryPanelTransition = true;
                RefreshSummaryMetrics();
            }
            else
            {
                IsFirstRunOfToday = true;
                _showSummaryPanelTransition = false;
                CurrentPupil = PupilRoster.FirstOrDefault(p => p.AttendanceStatus == "Unmarked" || string.IsNullOrEmpty(p.AttendanceStatus))
                               ?? PupilRoster.FirstOrDefault();
            }
        }

        #endregion

        #region Commands

        [RelayCommand]
        private void Agree()
        {
            if (CurrentPupil == null) return;

            _lastActionPupil = CurrentPupil;
            CurrentPupil.AttendanceStatus = "Present";

            ShowUndoNotification();
            AdvanceToNextPupil();
        }

        [RelayCommand]
        private void DontAgree()
        {
            if (CurrentPupil == null) return;

            _lastActionPupil = CurrentPupil;
            CurrentPupil.AttendanceStatus = "Absent";

            ShowUndoNotification();
            AdvanceToNextPupil();
        }

        [RelayCommand]
        private void Undo()
        {
            if (_lastActionPupil == null) return;

            _lastActionPupil.AttendanceStatus = "Unmarked";
            CurrentPupil = _lastActionPupil;

            _lastActionPupil = null;
            IsUndoVisible = false;
            _showSummaryPanelTransition = false;

            RefreshSummaryMetrics();
        }

        [RelayCommand]
        private async Task SubmitAttendanceAsync()
        {
            if (PupilRoster.Count == 0) return;

            try
            {
                DateTime today = DateTime.Today;
                var pupilIds = PupilRoster.Select(p => p.Id).ToList();

                var rosterSnapshots = PupilRoster.Select(p => new {
                    p.Id,
                    IsPresent = p.AttendanceStatus == "Present"
                }).ToList();

                await RunDbAsync(db =>
                {
                    var existingAbsences = db.PupilAbsences
                        .Where(a => pupilIds.Contains(a.PupilId) && a.AbsenceDate.Date == today)
                        .ToList();

                    if (existingAbsences.Any())
                    {
                        db.PupilAbsences.RemoveRange(existingAbsences);
                    }

                    foreach (var item in rosterSnapshots)
                    {
                        var logEntry = new PupilAbsence
                        {
                            PupilId = item.Id,
                            AbsenceDate = today,
                            IsPresent = item.IsPresent,
                            LastUpdated = DateTime.UtcNow
                        };

                        db.PupilAbsences.Add(logEntry);
                    }

                    db.SaveChanges();
                });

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

        #endregion

        #region Helper Methods

        private async void ShowUndoNotification()
        {
            IsUndoVisible = true;
            var captureInstance = _lastActionPupil;

            // Keeps the static bottom toast visible long enough for easy clicks
            await Task.Delay(3000);

            if (_lastActionPupil == captureInstance)
            {
                IsUndoVisible = false;
            }
        }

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
                var transitionCheckInstance = _lastActionPupil;
                CurrentPupil = null;
                _showSummaryPanelTransition = false;
                OnPropertyChanged(nameof(IsSummaryModalVisible));

                // Aligns with the 3000ms toast display time prior to showing summary
                await Task.Delay(3000);

                if (_lastActionPupil == transitionCheckInstance)
                {
                    IsUndoVisible = false;
                    _showSummaryPanelTransition = true;
                    RefreshSummaryMetrics();
                }
            }
        }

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

        #endregion
    }
}
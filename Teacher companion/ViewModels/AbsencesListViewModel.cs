using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Teacher_companion.Documents;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class AbsencesListViewModel : ViewModelBase
    {
        #region Fields
        private readonly PdfPrinterService _pdfPrinterService;
        private DateTime _currentMonthState = new(DateTime.Now.Year, DateTime.Now.Month, 1);
        private Func<Task>? _pendingConfirmationAction;

        #endregion

        #region Observable Properties - Main Screen

        [ObservableProperty] private string _currentMonthName = string.Empty;
        [ObservableProperty] private DayOfWeek _todayDayOfWeek = DateTime.Now.DayOfWeek;
        [ObservableProperty] private bool _isBusy;

        #endregion

        #region Observable Properties - Dialogs & Overlays

        // Confirmation Dialog
        [ObservableProperty] private bool _isConfirmationDialogVisible;
        [ObservableProperty] private string _confirmationTitle = "Confirm Action";
        [ObservableProperty] private string _confirmationMessage = "Are you sure you want to proceed?";

        // Attendance Stats Overlay
        [ObservableProperty] private bool _isStatsPanelVisible;
        [ObservableProperty] private int _totalAbsencesCount;
        [ObservableProperty] private string _absenceRateText = "0.0%";
        [ObservableProperty] private string _absenceRateColor = "#10B981";
        [ObservableProperty] private string _presenceRateText = "100.0%";
        [ObservableProperty] private string _presenceRateColor = "#10B981";
        [ObservableProperty] private string _activeSessionsSummaryText = string.Empty;

        #endregion

        #region Collections

        public ObservableCollection<TeachingSessionSlot> MonthlySessions { get; } = new();
        public ObservableCollection<PupilAttendanceRow> AttendanceMatrixRows { get; } = new();

        #endregion

        #region Constructor

        public AbsencesListViewModel()
        {
            _pdfPrinterService = new PdfPrinterService();

            // Auto-load on instantiation or UI thread idle if classroom is already selected
            Dispatcher.UIThread.Post(async () => await InitialAutoLoadAsync(), DispatcherPriority.Loaded);
        }

        #endregion

        #region Initialization & Data Loading

        public async Task InitializeAsync()
        {
            await InitialAutoLoadAsync();
        }

        private async Task InitialAutoLoadAsync()
        {
            int selectedClassId = App.ClassData?.SelectedClassroomId ?? 0;
            if (selectedClassId > 0)
            {
                await LoadMonthlyClassSessionsAsync(_currentMonthState, selectedClassId);
            }
        }

        public async Task LoadMonthlyClassSessionsAsync(DateTime monthContext, int targetClassId)
        {
            if (IsBusy || targetClassId <= 0) return;

            try
            {
                IsBusy = true;
                _currentMonthState = new DateTime(monthContext.Year, monthContext.Month, 1);
                CurrentMonthName = _currentMonthState.ToString("MMMM yyyy");

                var monthStart = _currentMonthState.Date;
                var monthEnd = monthStart.AddMonths(1);

                List<PupilModel> pupils = new();
                List<DateTime> calculatedDates = new();
                List<PupilAbsence> allRecords = new();

                await RunDbAsync(async db =>
                {
                    var scheduledDays = await db.ScheduleSlots
                        .AsNoTracking()
                        .Where(s => s.ClassroomId == targetClassId)
                        .Select(s => s.Day)
                        .Distinct()
                        .ToListAsync();

                    if (!scheduledDays.Any())
                    {
                        scheduledDays = new List<DayOfWeek> { DayOfWeek.Sunday, DayOfWeek.Wednesday };
                    }

                    for (var date = monthStart; date < monthEnd; date = date.AddDays(1))
                    {
                        if (scheduledDays.Contains(date.DayOfWeek))
                        {
                            calculatedDates.Add(date);
                        }
                    }

                    pupils = await db.Pupils
                        .AsNoTracking()
                        .Where(p => p.ClassId == targetClassId)
                        .OrderBy(p => p.LastName)
                        .ThenBy(p => p.FirstName)
                        .ToListAsync();

                    var pupilIds = pupils.Select(p => p.Id).ToList();

                    allRecords = await db.PupilAbsences
                        .AsNoTracking()
                        .Where(a => pupilIds.Contains(a.PupilId) && a.AbsenceDate >= monthStart && a.AbsenceDate < monthEnd)
                        .ToListAsync();
                });

                var newSessions = calculatedDates.Select((dt, idx) => new TeachingSessionSlot
                {
                    Date = dt,
                    DayLabel = dt.ToString("ddd").ToUpper(),
                    DateLabel = dt.Day.ToString("D2"),
                    SessionIndex = idx + 1
                }).ToList();

                var newRows = new List<PupilAttendanceRow>();
                foreach (var pupil in pupils)
                {
                    var row = new PupilAttendanceRow { Pupil = pupil };
                    row.InitializeFromSessions(newSessions, allRecords, this);
                    newRows.Add(row);
                }

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    MonthlySessions.Clear();
                    foreach (var s in newSessions) MonthlySessions.Add(s);

                    AttendanceMatrixRows.Clear();
                    foreach (var r in newRows) AttendanceMatrixRows.Add(r);
                });
            }
            finally
            {
                IsBusy = false;
            }
        }

        #endregion

        #region Attendance Calculation & Stats Logic

        [RelayCommand]
        private void CalculateAbsence()
        {
            if (!AttendanceMatrixRows.Any() || !MonthlySessions.Any())
            {
                TotalAbsencesCount = 0;
                AbsenceRateText = "0.0%";
                AbsenceRateColor = "#10B981";
                PresenceRateText = "100.0%";
                PresenceRateColor = "#10B981";
                ActiveSessionsSummaryText = "No active pupils or sessions recorded for this month.";
                IsStatsPanelVisible = true;
                return;
            }

            int totalStudents = AttendanceMatrixRows.Count;
            int totalSessions = MonthlySessions.Count;
            int totalExpectedAttendances = totalStudents * totalSessions;

            int recordedAbsences = 0;

            foreach (var row in AttendanceMatrixRows)
            {
                foreach (var cell in row.DailyCells)
                {
                    if (cell.AbsenceRecord is { IsPresent: false })
                    {
                        recordedAbsences++;
                    }
                }
            }

            double absenceRate = totalExpectedAttendances > 0
                ? (double)recordedAbsences / totalExpectedAttendances * 100.0
                : 0.0;

            double presenceRate = Math.Max(0.0, 100.0 - absenceRate);

            TotalAbsencesCount = recordedAbsences;
            AbsenceRateText = $"{absenceRate:F1}%";
            PresenceRateText = $"{presenceRate:F1}%";

            AbsenceRateColor = absenceRate > 5.0 ? "#F43F5E" : "#10B981";
            PresenceRateColor = presenceRate < 95.0 ? "#F43F5E" : "#10B981";

            ActiveSessionsSummaryText = $"Calculated across {totalStudents} pupil(s) over {totalSessions} session(s) ({totalExpectedAttendances} total opportunities).";

            IsStatsPanelVisible = true;
        }

        [RelayCommand]
        private void CloseStats()
        {
            IsStatsPanelVisible = false;
        }

        #endregion

        #region PDF Export Commands

        [RelayCommand]
        private async Task PrintPdfAsync()
        {
            try
            {
                if (!AttendanceMatrixRows.Any() || !MonthlySessions.Any())
                {
                    return;
                }

                // 1. Map dynamic active sessions from memory
                var activeDays = MonthlySessions.Select(session => new DayInfo
                {
                    DayNumber = session.Date.Day,
                    DayOfWeekLabel = session.Date.ToString("ddd").Substring(0, 1).ToUpper()
                }).ToList();

                // 2. Map pupil rows and attendance matrix statuses
                var studentList = new List<StudentAttendance>();
                int studentIndex = 1;

                foreach (var row in AttendanceMatrixRows)
                {
                    var attendanceDict = new Dictionary<int, string>();
                    int pupilAbsences = 0;

                    foreach (var cell in row.DailyCells)
                    {
                        int dayNum = cell.SessionDate.Day;

                        if (cell.AbsenceRecord == null || cell.AbsenceRecord.IsPresent)
                        {
                            attendanceDict[dayNum] = ""; // Present
                        }
                        else
                        {
                            attendanceDict[dayNum] = "A"; // Absent
                            pupilAbsences++;
                        }
                    }

                    studentList.Add(new StudentAttendance
                    {
                        Id = studentIndex++,
                        StudentName = $"{row.Pupil.LastName} {row.Pupil.FirstName}".Trim(),
                        Gender = row.Pupil.Gender,
                        AttendanceByDay = attendanceDict,
                        TotalAbsences = pupilAbsences
                    });
                }

                // 3. Compute totals and presence/absence percentages
                int totalStudents = AttendanceMatrixRows.Count;
                int totalSessions = MonthlySessions.Count;
                int totalOpportunities = totalStudents * totalSessions;
                int totalAbsences = studentList.Sum(s => s.TotalAbsences);

                double absencePercentage = totalOpportunities > 0
                    ? (double)totalAbsences / totalOpportunities * 100.0
                    : 0.0;
                double presencePercentage = Math.Max(0.0, 100.0 - absencePercentage);

                // 4. Construct PDF document model
                var pdfModel = new AbsenceListPdfModel
                {
                    MonthName = CurrentMonthName,
                    ClassName = App.ClassData?.FullClassroomDisplayLabel ?? "Classe",
                    PresenceRate = $"{presencePercentage:F1}%",
                    AbsenceRate = $"{absencePercentage:F1}%",
                    ActiveDays = activeDays,
                    Students = studentList
                };

                // 5. Generate and open PDF on background thread
                await Task.Run(() =>
                {
                    _pdfPrinterService.GenerateAndOpenAbsenceListPdf(pdfModel);
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PrintPdfAsync] Error generating attendance register PDF: {ex.Message}");
            }
        }

        #endregion

        #region Attendance Toggle & Database Execution

        public void RequestAttendanceToggle(AttendanceCellViewModel cell)
        {
            if (cell?.ParentRow?.Pupil == null) return;

            var pupilName = $"{cell.ParentRow.Pupil.FirstName} {cell.ParentRow.Pupil.LastName}".Trim();
            var formattedDate = cell.SessionDate.ToString("dd MMM yyyy");

            var targetStatus = cell.AbsenceRecord switch
            {
                null => "Absent",
                { IsPresent: false } => "Present",
                { IsPresent: true } => "Absent"
            };

            ShowConfirmation(
                title: "Confirm Attendance Change",
                message: $"Mark {pupilName} as {targetStatus} for {formattedDate}?",
                onConfirm: async () => await ExecuteAttendanceToggleAsync(cell)
            );
        }

        private async Task ExecuteAttendanceToggleAsync(AttendanceCellViewModel cell)
        {
            if (cell?.ParentRow?.Pupil == null) return;

            int pupilId = cell.ParentRow.Pupil.Id;
            DateTime sessionDate = cell.SessionDate.Date;
            PupilAbsence? updatedRecord = null;

            await RunDbAsync(async db =>
            {
                var existingRecord = await db.PupilAbsences.FirstOrDefaultAsync(a =>
                    a.PupilId == pupilId && a.AbsenceDate.Date == sessionDate);

                if (existingRecord == null)
                {
                    existingRecord = new PupilAbsence
                    {
                        PupilId = pupilId,
                        AbsenceDate = sessionDate,
                        IsPresent = false,
                        LastUpdated = DateTime.UtcNow
                    };
                    db.PupilAbsences.Add(existingRecord);
                }
                else
                {
                    existingRecord.IsPresent = !existingRecord.IsPresent;
                    existingRecord.LastUpdated = DateTime.UtcNow;
                }

                await db.SaveChangesAsync();
                updatedRecord = existingRecord;
            });

            await Dispatcher.UIThread.InvokeAsync(() => cell.AbsenceRecord = updatedRecord);
        }

        #endregion

        #region Dialog Actions & Navigation

        public void ShowConfirmation(string title, string message, Func<Task>? onConfirm = null)
        {
            ConfirmationTitle = title;
            ConfirmationMessage = message;
            _pendingConfirmationAction = onConfirm;
            IsConfirmationDialogVisible = true;
        }

        [RelayCommand]
        private void CancelConfirmation()
        {
            IsConfirmationDialogVisible = false;
            _pendingConfirmationAction = null;
        }

        [RelayCommand]
        private async Task ConfirmActionAsync()
        {
            IsConfirmationDialogVisible = false;

            if (_pendingConfirmationAction != null)
            {
                var actionToRun = _pendingConfirmationAction;
                _pendingConfirmationAction = null;
                await actionToRun.Invoke();
            }
        }

        [RelayCommand]
        private async Task MoveMonthBackAsync() =>
            await LoadMonthlyClassSessionsAsync(_currentMonthState.AddMonths(-1), App.ClassData.SelectedClassroomId);

        [RelayCommand]
        private async Task MoveMonthForwardAsync() =>
            await LoadMonthlyClassSessionsAsync(_currentMonthState.AddMonths(1), App.ClassData.SelectedClassroomId);

        [RelayCommand]
        private void GoBack()
        {

        }

        #endregion
    }

    #region Sub-ViewModels & Data Models

    public partial class TeachingSessionSlot : ObservableObject
    {
        [ObservableProperty] private DateTime _date;
        [ObservableProperty] private string _dayLabel = string.Empty;
        [ObservableProperty] private string _dateLabel = string.Empty;
        [ObservableProperty] private int _sessionIndex;
    }

    public partial class PupilAttendanceRow : ObservableObject
    {
        public AbsencesListViewModel? MainViewModel { get; set; }

        [ObservableProperty] private PupilModel _pupil = null!;

        public ObservableCollection<AttendanceCellViewModel> DailyCells { get; } = new();

        public void InitializeFromSessions(List<TeachingSessionSlot> monthlySessions, List<PupilAbsence> allRecords, AbsencesListViewModel mainVm)
        {
            MainViewModel = mainVm;
            DailyCells.Clear();

            foreach (var session in monthlySessions)
            {
                var targetDate = session.Date.Date;
                var record = allRecords.FirstOrDefault(a => a.PupilId == Pupil.Id && a.AbsenceDate.Date == targetDate);

                DailyCells.Add(new AttendanceCellViewModel
                {
                    ParentRow = this,
                    SessionDate = targetDate,
                    IsScheduled = true,
                    AbsenceRecord = record
                });
            }
        }
    }

    public partial class AttendanceCellViewModel : ObservableObject
    {
        public PupilAttendanceRow ParentRow { get; set; } = null!;
        public DateTime SessionDate { get; set; }

        [ObservableProperty] private bool _isScheduled = true;
        [ObservableProperty][NotifyPropertyChangedFor(nameof(StatusColor))] private PupilAbsence? _absenceRecord;

        public string StatusColor => AbsenceRecord switch
        {
            null => "#475569",              // Slate
            { IsPresent: true } => "#10B981",  // Emerald
            { IsPresent: false } => "#F43F5E"  // Rose
        };

        [RelayCommand]
        private void ToggleStatus() => ParentRow?.MainViewModel?.RequestAttendanceToggle(this);
    }

    #endregion
}
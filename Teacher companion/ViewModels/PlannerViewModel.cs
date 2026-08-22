using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.ViewModels
{
    public enum ActiveViewMode
    {
        DailySchedule,
        AnnualDistribution3AP,
        AnnualDistribution4AP,
        AnnualDistribution5AP
    }

    public partial class PlannerViewModel : ViewModelBase
    {
        #region Fields & Dependencies

        private readonly IWindowService _windowService;
        private readonly AppDbContext _context;
        private readonly int SessionNumber = 2;
        #endregion

        #region Properties

        public AnnualDistribution3APViewModel Distribution3AP { get; }
        public AnnualDistribution4APViewModel Distribution4AP { get; }
        public AnnualDistribution5APViewModel Distribution5AP { get; }


        [ObservableProperty]
        private bool _isSidebarOpen;

        [ObservableProperty]
        private bool _isListButtonVisible = true;

        [ObservableProperty]
        private ActiveViewMode _currentView = ActiveViewMode.DailySchedule;

        [ObservableProperty]
        private bool _isWizardOpen = true;

        [ObservableProperty]
        private bool _isSetupWizardVisible;

        public ObservableCollection<PlannerRowViewModel> ClassRows { get; } = new();
        public ObservableCollection<TimetableRowValue> TimetableRows { get; } = new();

        #endregion

        #region Constructor

        public PlannerViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _context = App.DbContext;

            Distribution3AP = new AnnualDistribution3APViewModel(_windowService);
            Distribution4AP = new AnnualDistribution4APViewModel(_windowService);
            Distribution5AP = new AnnualDistribution5APViewModel(_windowService);

            

            LoadClassrooms();
            DetermineWizardVisibility();
        }

        #endregion

        #region Commands

        [RelayCommand]
        private void ToggleSidebar()
        {
            IsSidebarOpen = !IsSidebarOpen;
        }

        [RelayCommand]
        private void SwitchView(ActiveViewMode mode)
        {
            CurrentView = mode;
            IsSidebarOpen = false;
            IsListButtonVisible = true;

            switch (mode)
            {
                case ActiveViewMode.AnnualDistribution3AP:
                    Distribution3AP?.LoadSyllabusFromDb();
                    break;

                case ActiveViewMode.AnnualDistribution4AP:
                    Distribution4AP?.LoadSyllabusFromDb();
                    break;

                case ActiveViewMode.AnnualDistribution5AP:
                    Distribution5AP?.LoadSyllabusFromDb();
                    break;
            }
        }

        [RelayCommand]
        private void RemoveSession(FinalScheduleSlot slot)
        {
            var row = ClassRows.FirstOrDefault(r => r.Classroom.Id == slot.ClassroomId);
            if (row != null)
            {
                row.Slots.Remove(slot);
                row.UpdateTracking();

                RefreshSaveButtonState();
            }
        }

        [RelayCommand(CanExecute = nameof(IsScheduleComplete))]
        private async Task SaveSchedule()
        {
            _context.ChangeTracker.Clear();
            await _context.Database.ExecuteSqlRawAsync("DELETE FROM ScheduleSlots");

            foreach (var row in ClassRows)
            {
                foreach (var slot in row.Slots)
                {
                    slot.Id = 0;
                    slot.Classroom = null!;
                    _context.ScheduleSlots.Add(slot);
                }
            }

            await _context.SaveChangesAsync();
            GenerateWeeklyTimetableMatrix();

            IsWizardOpen = false;
            IsSetupWizardVisible = false;
        }

        [RelayCommand]
        private async Task OpenWizardForModification()
        {
            var savedSlots = await _context.ScheduleSlots.ToListAsync();
            LoadClassrooms();

            foreach (var slot in savedSlots)
            {
                var matchingRow = ClassRows.FirstOrDefault(r => r.Classroom.Id == slot.ClassroomId);
                if (matchingRow != null)
                {
                    matchingRow.Slots.Add(slot);
                    matchingRow.UpdateTracking();
                }
            }

            RefreshSaveButtonState();
            IsWizardOpen = true;
            IsSetupWizardVisible = true;
        }

        [RelayCommand]
        private void CloseWizard()
        {
            bool hasSavedSchedule = _context.ScheduleSlots.Any();

            if (hasSavedSchedule)
            {
                IsWizardOpen = false;
                IsSetupWizardVisible = false;

                LoadClassrooms();
                GenerateWeeklyTimetableMatrix();
            }
            else
            {
                GoBack();
            }
        }

        [RelayCommand]
        private void PrintToPdf()
        {
            using var dbContext = new AppDbContext();

            // 1. Fetch the schedule slots directly from the database
            var scheduleSlots = dbContext.ScheduleSlots
                .Include(s => s.Classroom) // Loads related Classroom data (Grade Name, etc.)
                .ToList();

            if (scheduleSlots == null || !scheduleSlots.Any())
            {
                Debug.WriteLine("[ViewModel] No schedule slots found in the database to print.");
                return;
            }

            // 2. Generate and open the PDF using the retrieved database records
            var pdfService = new PdfPrinterService();

            string? pdfPath = pdfService.GenerateAndOpenPlanningPdf(
                scheduleSlots: scheduleSlots,
                teacher: App.AccountService.FullName ?? string.Empty,
                school: App.AccountService.Schools[0] ?? string.Empty,
                academicYear: "2026/2027" ?? string.Empty,
                title: "Weekly Schedule"
            );

            if (string.IsNullOrEmpty(pdfPath))
            {
                Debug.WriteLine("[ViewModel] Failed to generate or open the schedule PDF.");
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        #endregion

        #region Scheduling & Setup Methods

        private void LoadClassrooms()
        {
            ClassRows.Clear();

            var classrooms = _context.Classrooms
                .OrderBy(c => c.Grade)
                .ThenBy(c => c.Name)
                .ToList();

            foreach (var classroom in classrooms)
            {
                ClassRows.Add(new PlannerRowViewModel(classroom));
            }

            RefreshSaveButtonState();
        }

        private void DetermineWizardVisibility()
        {
            bool hasSavedSchedule = _context.ScheduleSlots.Any();

            IsWizardOpen = !hasSavedSchedule;
            IsSetupWizardVisible = !hasSavedSchedule;

            if (hasSavedSchedule)
            {
                GenerateWeeklyTimetableMatrix();
            }
        }

        public bool IsScheduleComplete()
        {
            if (!ClassRows.Any()) return false;
            return ClassRows.All(row => row.SessionCount == SessionNumber);
        }

        public void RefreshSaveButtonState()
        {
            SaveScheduleCommand.NotifyCanExecuteChanged();
        }

        public bool IsTimeSlotAvailable(DayOfWeek day, TimeSpan startTime, TimeSpan duration)
        {
            var endTime = startTime.Add(duration);

            bool hasConflict = ClassRows.Any(r => r.Slots.Any(slot =>
                slot.Day == day &&
                startTime < slot.EndTime &&
                endTime > slot.StartTime));

            return !hasConflict;
        }

        public bool TryAddSession(PlannerRowViewModel row, DayOfWeek day, TimeSpan startTime)
        {
            if (!row.CanAddSession || row.Slots.Any(s => s.Day == day))
            {
                return false;
            }

            if (!IsTimeSlotAvailable(day, startTime, row.SessionDuration))
            {
                return false;
            }

            var endTime = startTime.Add(row.SessionDuration);

            var newSlot = new FinalScheduleSlot
            {
                ClassroomId = row.Classroom.Id,
                Day = day,
                StartTime = startTime,
                EndTime = endTime
            };

            row.Slots.Add(newSlot);
            row.UpdateTracking();

            RefreshSaveButtonState();
            return true;
        }

        #endregion

        #region Timetable Matrix Calculation

        public void GenerateWeeklyTimetableMatrix()
        {
            TimetableRows.Clear();

            var allSlots = _context.ScheduleSlots
                .Include(s => s.Classroom)
                .ToList();

            var targetDays = new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday };

            foreach (var day in targetDays)
            {
                var row = new TimetableRowValue
                {
                    Day = day,
                    DayName = day.ToString()
                };

                var daySlots = allSlots.Where(s => s.Day == day).ToList();

                foreach (var slot in daySlots)
                {
                    if (slot.Classroom == null) continue;

                    var card = new TimetableCardViewModel
                    {
                        Grade = $"Grade {slot.Classroom.Grade}",
                        ClassName = slot.Classroom.Name,
                        TimeInfo = $"{slot.StartTime:hh\\:mm} - {slot.EndTime:hh\\:mm}",
                        ColorHex = GetColorForGrade(slot.Classroom.Grade)
                    };

                    double durationMins = (slot.EndTime - slot.StartTime).TotalMinutes;
                    double startHour = slot.StartTime.TotalHours;

                    double periodStart = 0;
                    double totalPeriodMins = 90.0;
                    TimetableCellPeriod? targetPeriod = null;

                    if (startHour >= 8.0 && startHour < 9.5)
                    {
                        targetPeriod = row.Period1;
                        periodStart = 8.0 * 60;
                    }
                    else if (startHour >= 9.75 && startHour < 11.25)
                    {
                        targetPeriod = row.Period2;
                        periodStart = 9.75 * 60;
                    }
                    else if (startHour >= 13.0 && startHour < 15.1)
                    {
                        targetPeriod = row.Period3;
                        periodStart = 13.0 * 60;
                        totalPeriodMins = 120.0;
                    }

                    if (targetPeriod != null)
                    {
                        targetPeriod.ClassCard = card;

                        double slotStartMins = slot.StartTime.TotalMinutes - periodStart;
                        if (slotStartMins < 0) slotStartMins = 0;

                        double startRatio = slotStartMins / totalPeriodMins;
                        double durationRatio = durationMins / totalPeriodMins;

                        targetPeriod.StartPercent = (int)Math.Round(startRatio * 100);
                        targetPeriod.DurationPercent = (int)Math.Round(durationRatio * 100);

                        if (targetPeriod.StartPercent < 0) targetPeriod.StartPercent = 0;
                        if (targetPeriod.StartPercent + targetPeriod.DurationPercent > 100)
                        {
                            targetPeriod.DurationPercent = 100 - targetPeriod.StartPercent;
                        }
                    }
                }

                TimetableRows.Add(row);
            }
        }

        private string GetColorForGrade(int grade)
        {
            string[] palette = new[] {
                "#1E3A8A", "#064E3B", "#581C87", "#7C2D12", "#4C1D95", "#881337"
            };

            int index = Math.Abs(grade) % palette.Length;
            return palette[index];
        }

        #endregion
    }

    #region Helper Data Models

    public class TimetableRowValue
    {
        public string DayName { get; set; } = string.Empty;
        public DayOfWeek Day { get; set; }
        public TimetableCellPeriod Period1 { get; set; } = new();
        public TimetableCellPeriod Period2 { get; set; } = new();
        public TimetableCellPeriod Period3 { get; set; } = new();
    }

    public class TimetableCellPeriod
    {
        public TimetableCardViewModel? ClassCard { get; set; }
        public int StartPercent { get; set; } = 0;
        public int DurationPercent { get; set; } = 100;
    }

    public class TimetableCardViewModel
    {
        public string Grade { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string TimeInfo { get; set; } = string.Empty;
        public string ColorHex { get; set; } = "#334155";
    }

    #endregion
}
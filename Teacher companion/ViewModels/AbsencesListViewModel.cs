using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class AbsencesListViewModel : ViewModelBase
    {
        private DateTime _sunDate;
        private DateTime _monDate;
        private DateTime _tueDate;
        private DateTime _wedDate;
        private DateTime _thuDate;
        private DateTime _friDate;
        private DateTime _satDate;

        [ObservableProperty] private string _currentMonthName = "";
        [ObservableProperty] private string _sundayDateLabel = "";
        [ObservableProperty] private string _mondayDateLabel = "";
        [ObservableProperty] private string _tuesdayDateLabel = "";
        [ObservableProperty] private string _wednesdayDateLabel = "";
        [ObservableProperty] private string _thursdayDateLabel = "";
        [ObservableProperty] private string _fridayDateLabel = "";
        [ObservableProperty] private string _saturdayDateLabel = "";

        [ObservableProperty] private bool _isSundayScheduled = true;
        [ObservableProperty] private bool _isMondayScheduled = true;
        [ObservableProperty] private bool _isTuesdayScheduled = true;
        [ObservableProperty] private bool _isWednesdayScheduled = true;
        [ObservableProperty] private bool _isThursdayScheduled = true;

        [ObservableProperty] private DayOfWeek _todayDayOfWeek = DateTime.Now.DayOfWeek;

        [ObservableProperty]
        private bool _isChangePromptVisible = false;

        public ObservableCollection<PupilAttendanceRow> AttendanceMatrixRows { get; set; } = new();

        private PupilAttendanceRow? _pendingRow;
        private string _pendingDay = "";

        public AbsencesListViewModel()
        {
            IsChangePromptVisible = false;

            if (App.ClassData.SelectedClassroomId > 0)
            {
                _ = LoadAttendanceWeekAsync(DateTime.Now, App.ClassData.SelectedClassroomId);
            }
        }

        public async Task LoadAttendanceWeekAsync(DateTime dateContext, int targetClassId)
        {
            int offset = (7 + (dateContext.DayOfWeek - DayOfWeek.Sunday)) % 7;
            _sunDate = dateContext.AddDays(-offset).Date;
            _monDate = _sunDate.AddDays(1);
            _tueDate = _sunDate.AddDays(2);
            _wedDate = _sunDate.AddDays(3);
            _thuDate = _sunDate.AddDays(4);
            _friDate = _sunDate.AddDays(5);
            _satDate = _sunDate.AddDays(6);

            SundayDateLabel = _sunDate.Day.ToString("D2");
            MondayDateLabel = _monDate.Day.ToString("D2");
            TuesdayDateLabel = _tueDate.Day.ToString("D2");
            WednesdayDateLabel = _wedDate.Day.ToString("D2");
            ThursdayDateLabel = _thuDate.Day.ToString("D2");
            FridayDateLabel = _friDate.Day.ToString("D2");
            SaturdayDateLabel = _satDate.Day.ToString("D2");
            CurrentMonthName = _sunDate.ToString("MMMM yyyy");

            // Fetch pupils and records asynchronously on background thread
            var (pupils, allRecords) = await RunDbAsync(db =>
            {
                var pList = db.Pupils
                    .AsNoTracking()
                    .Where(p => p.ClassId == targetClassId)
                    .OrderBy(p => p.LastName)
                    .ToList();

                var pupilIds = pList.Select(p => p.Id).ToList();

                var rList = db.PupilAbsences
                    .AsNoTracking()
                    .Where(a => pupilIds.Contains(a.PupilId) && a.AbsenceDate >= _sunDate && a.AbsenceDate <= _thuDate)
                    .ToList();

                return (pList, rList);
            });

            AttendanceMatrixRows.Clear();

            foreach (var pupil in pupils)
            {
                var row = new PupilAttendanceRow
                {
                    Pupil = pupil,
                    SundayAbsenceRecord = allRecords.FirstOrDefault(a => a.PupilId == pupil.Id && a.AbsenceDate == _sunDate),
                    MondayAbsenceRecord = allRecords.FirstOrDefault(a => a.PupilId == pupil.Id && a.AbsenceDate == _monDate),
                    TuesdayAbsenceRecord = allRecords.FirstOrDefault(a => a.PupilId == pupil.Id && a.AbsenceDate == _tueDate),
                    WednesdayAbsenceRecord = allRecords.FirstOrDefault(a => a.PupilId == pupil.Id && a.AbsenceDate == _wedDate),
                    ThursdayAbsenceRecord = allRecords.FirstOrDefault(a => a.PupilId == pupil.Id && a.AbsenceDate == _thuDate)
                };

                ApplyWizardScheduleFilters(row);
                row.RefreshColors();
                AttendanceMatrixRows.Add(row);
            }
        }

        private void ApplyWizardScheduleFilters(PupilAttendanceRow row)
        {
            if (!IsTuesdayScheduled) { row.IsTuesdayActive = false; row.TuesdayOpacity = 0.25; }
        }

        [RelayCommand] private void PromptSundayChange(PupilAttendanceRow row) => SetPendingState(row, "Sunday");
        [RelayCommand] private void PromptMondayChange(PupilAttendanceRow row) => SetPendingState(row, "Monday");
        [RelayCommand] private void PromptTuesdayChange(PupilAttendanceRow row) => SetPendingState(row, "Tuesday");
        [RelayCommand] private void PromptWednesdayChange(PupilAttendanceRow row) => SetPendingState(row, "Wednesday");
        [RelayCommand] private void PromptThursdayChange(PupilAttendanceRow row) => SetPendingState(row, "Thursday");

        private void SetPendingState(PupilAttendanceRow row, string day)
        {
            _pendingRow = row;
            _pendingDay = day;
            IsChangePromptVisible = true;
        }

        [RelayCommand]
        private async Task ConfirmStateChangeAsync()
        {
            if (_pendingRow != null && !string.IsNullOrEmpty(_pendingDay))
            {
                DateTime selectedDate = _pendingDay switch
                {
                    "Sunday" => _sunDate,
                    "Monday" => _monDate,
                    "Tuesday" => _tueDate,
                    "Wednesday" => _wedDate,
                    "Thursday" => _thuDate,
                    _ => DateTime.MinValue
                };

                if (selectedDate != DateTime.MinValue)
                {
                    int pupilId = _pendingRow.Pupil.Id;
                    var targetRow = _pendingRow;
                    string targetDay = _pendingDay;

                    // Execute database record insertion or toggle on background thread
                    var updatedRecord = await RunDbAsync(db =>
                    {
                        var existingRecord = db.PupilAbsences.FirstOrDefault(a =>
                            a.PupilId == pupilId && a.AbsenceDate == selectedDate);

                        if (existingRecord == null)
                        {
                            var newRecord = new PupilAbsence
                            {
                                PupilId = pupilId,
                                AbsenceDate = selectedDate,
                                IsPresent = true,
                                LastUpdated = DateTime.UtcNow
                            };
                            db.PupilAbsences.Add(newRecord);
                            db.SaveChanges();
                            return newRecord;
                        }

                        existingRecord.IsPresent = !existingRecord.IsPresent;
                        existingRecord.LastUpdated = DateTime.UtcNow;
                        db.SaveChanges();
                        return existingRecord;
                    });

                    AssignRecordToRowField(targetRow, targetDay, updatedRecord);
                    targetRow.RefreshColors();
                }
            }

            IsChangePromptVisible = false;
            _pendingRow = null;
            _pendingDay = "";
        }

        private void AssignRecordToRowField(PupilAttendanceRow row, string day, PupilAbsence record)
        {
            switch (day)
            {
                case "Sunday": row.SundayAbsenceRecord = record; break;
                case "Monday": row.MondayAbsenceRecord = record; break;
                case "Tuesday": row.TuesdayAbsenceRecord = record; break;
                case "Wednesday": row.WednesdayAbsenceRecord = record; break;
                case "Thursday": row.ThursdayAbsenceRecord = record; break;
            }
        }

        [RelayCommand]
        private void CancelStateChange()
        {
            IsChangePromptVisible = false;
            _pendingRow = null;
            _pendingDay = "";
        }
    }
}
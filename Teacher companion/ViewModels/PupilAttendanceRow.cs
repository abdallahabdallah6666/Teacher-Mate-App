using System;
using CommunityToolkit.Mvvm.ComponentModel;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class PupilAttendanceRow : ViewModelBase
    {
        public PupilModel Pupil { get; set; } = null!;

        public PupilAbsence? SundayAbsenceRecord { get; set; }
        public PupilAbsence? MondayAbsenceRecord { get; set; }
        public PupilAbsence? TuesdayAbsenceRecord { get; set; }
        public PupilAbsence? WednesdayAbsenceRecord { get; set; }
        public PupilAbsence? ThursdayAbsenceRecord { get; set; }
        public PupilAbsence? FridayAbsenceRecord { get; set; }
        public PupilAbsence? SaturdayAbsenceRecord { get; set; }

        // COMPUTED PROPERTIES: Used by XAML to toggle interactivity
        public bool HasSundayRecord => SundayAbsenceRecord != null;
        public bool HasMondayRecord => MondayAbsenceRecord != null;
        public bool HasTuesdayRecord => TuesdayAbsenceRecord != null;
        public bool HasWednesdayRecord => WednesdayAbsenceRecord != null;
        public bool HasThursdayRecord => ThursdayAbsenceRecord != null;

        [ObservableProperty] private string _sundayStatusColor = "#475569";
        [ObservableProperty] private string _mondayStatusColor = "#475569";
        [ObservableProperty] private string _tuesdayStatusColor = "#475569";
        [ObservableProperty] private string _wednesdayStatusColor = "#475569";
        [ObservableProperty] private string _thursdayStatusColor = "#475569";
        [ObservableProperty] private string _fridayStatusColor = "#475569";
        [ObservableProperty] private string _saturdayStatusColor = "#475569";

        [ObservableProperty] private bool _isSundayActive = true;
        [ObservableProperty] private bool _isMondayActive = true;
        [ObservableProperty] private bool _isTuesdayActive = true;
        [ObservableProperty] private bool _isWednesdayActive = true;
        [ObservableProperty] private bool _isThursdayActive = true;

        [ObservableProperty] private double _sundayOpacity = 1.0;
        [ObservableProperty] private double _mondayOpacity = 1.0;
        [ObservableProperty] private double _tuesdayOpacity = 1.0;
        [ObservableProperty] private double _wednesdayOpacity = 1.0;
        [ObservableProperty] private double _thursdayOpacity = 1.0;

        public void RefreshColors()
        {
            SundayStatusColor = GetRecordColor(SundayAbsenceRecord, IsSundayActive);
            MondayStatusColor = GetRecordColor(MondayAbsenceRecord, IsMondayActive);
            TuesdayStatusColor = GetRecordColor(TuesdayAbsenceRecord, IsTuesdayActive);
            WednesdayStatusColor = GetRecordColor(WednesdayAbsenceRecord, IsWednesdayActive);
            ThursdayStatusColor = GetRecordColor(ThursdayAbsenceRecord, IsThursdayActive);

            FridayStatusColor = "#475569";
            SaturdayStatusColor = "#475569";

            // Notify UI that HasRecord properties have changed
            OnPropertyChanged(nameof(HasSundayRecord));
            OnPropertyChanged(nameof(HasMondayRecord));
            OnPropertyChanged(nameof(HasTuesdayRecord));
            OnPropertyChanged(nameof(HasWednesdayRecord));
            OnPropertyChanged(nameof(HasThursdayRecord));
        }

        private string GetRecordColor(PupilAbsence? record, bool isDayActive)
        {
            if (!isDayActive) return "#22252A";
            if (record == null) return "#475569";
            return record.IsPresent ? "#10B981" : "#F43F5E";
        }
    }
}
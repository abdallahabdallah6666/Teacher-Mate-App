using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class PlannerRowViewModel : ViewModelBase
    {
        public Classroom Classroom { get; }
        private readonly int SessionNumber = 2;
        private readonly TimeSpan SessionDuration4AP = TimeSpan.FromMinutes(60);
        private readonly TimeSpan SessionDuration3AP = TimeSpan.FromMinutes(60);
        private readonly TimeSpan SessionDuration5AP = TimeSpan.FromMinutes(45);

        public string DisplayName => $"{Classroom.Grade}° Grade {Classroom.Name}";

        // 5th Grade = 45 mins | 3rd & 4th Grade = 60 mins
        
        public TimeSpan SessionDuration => Classroom.Grade == 5
            ? SessionDuration5AP
            : SessionDuration4AP;

        // Tracks active schedule slots assigned to this specific classroom row
        public ObservableCollection<FinalScheduleSlot> Slots { get; } = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanAddSession))]
        [NotifyPropertyChangedFor(nameof(IsSundayVisible))]
        [NotifyPropertyChangedFor(nameof(IsMondayVisible))]
        [NotifyPropertyChangedFor(nameof(IsTuesdayVisible))]
        [NotifyPropertyChangedFor(nameof(IsWednesdayVisible))]
        [NotifyPropertyChangedFor(nameof(IsThursdayVisible))]
        private int _sessionCount;

        // Rule of Two: Disables adding more slots if this class already has 2 sessions
        public bool CanAddSession => SessionCount < SessionNumber;

        // --- DYNAMIC VISIBILITY BINDINGS FOR THE XAML VIEW ---
        // A "+" button should ONLY be visible if the row has less than 2 total sessions AND this day doesn't already have one
        public bool IsSundayVisible => CanAddSession && !HasSlotOnDay(DayOfWeek.Sunday);
        public bool IsMondayVisible => CanAddSession && !HasSlotOnDay(DayOfWeek.Monday);
        public bool IsTuesdayVisible => CanAddSession && !HasSlotOnDay(DayOfWeek.Tuesday);
        public bool IsWednesdayVisible => CanAddSession && !HasSlotOnDay(DayOfWeek.Wednesday);
        public bool IsThursdayVisible => CanAddSession && !HasSlotOnDay(DayOfWeek.Thursday);

        // --- EXPLICIT SLOT PROPERTIES FOR THE REFRESH LAYER ---
        public FinalScheduleSlot? SundaySlot => GetSlotForDay(DayOfWeek.Sunday);
        public FinalScheduleSlot? MondaySlot => GetSlotForDay(DayOfWeek.Monday);
        public FinalScheduleSlot? TuesdaySlot => GetSlotForDay(DayOfWeek.Tuesday);
        public FinalScheduleSlot? WednesdaySlot => GetSlotForDay(DayOfWeek.Wednesday);
        public FinalScheduleSlot? ThursdaySlot => GetSlotForDay(DayOfWeek.Thursday);

        public PlannerRowViewModel(Classroom classroom)
        {
            Classroom = classroom;
            Slots.CollectionChanged += OnSlotsCollectionChanged;
        }

        private void OnSlotsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            UpdateTracking();
        }

        public void UpdateTracking()
        {
            SessionCount = Slots.Count;

            // Force property changes across all day objects so the UI can swap out the layouts immediately
            OnPropertyChanged(nameof(SundaySlot));
            OnPropertyChanged(nameof(MondaySlot));
            OnPropertyChanged(nameof(TuesdaySlot));
            OnPropertyChanged(nameof(WednesdaySlot));
            OnPropertyChanged(nameof(ThursdaySlot));

            OnPropertyChanged(nameof(IsSundayVisible));
            OnPropertyChanged(nameof(IsMondayVisible));
            OnPropertyChanged(nameof(IsTuesdayVisible));
            OnPropertyChanged(nameof(IsWednesdayVisible));
            OnPropertyChanged(nameof(IsThursdayVisible));
        }

        // Helper methods for the UI to quickly look up slots for a specific day
        public FinalScheduleSlot? GetSlotForDay(DayOfWeek day) => Slots.FirstOrDefault(s => s.Day == day);
        public bool HasSlotOnDay(DayOfWeek day) => Slots.Any(s => s.Day == day);
    }
}
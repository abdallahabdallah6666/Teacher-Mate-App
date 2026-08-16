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
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class AnnualDistribution3APViewModel : ViewModelBase
    {
        private int _currentSequenceIndex = 0;
        private List<SequenceViewModel> _allSequences = new();

        [ObservableProperty]
        private SequenceViewModel? _activeSequence;

        [ObservableProperty]
        private bool _canGoPrevious;

        [ObservableProperty]
        private bool _canGoNext;

        public AnnualDistribution3APViewModel()
        {
            // Defer database loading until UI binding completes
            Dispatcher.UIThread.Post(async () =>
            {
                await InitializeSyllabusAsync();
            });
        }

        private async Task InitializeSyllabusAsync()
        {
            await LoadSyllabusMatrixShellAsync();
            await LoadSyllabusFromDbAsync();
            UpdateNavigationButtonStates();
        }

        /// <summary>
        /// Synchronous wrapper method for view routing compatibility
        /// </summary>
        public void LoadSyllabusFromDb()
        {
            _ = LoadSyllabusFromDbAsync();
        }

        private async Task LoadSyllabusMatrixShellAsync()
        {
            try
            {
                var dbSequences = await RunDbAsync(db =>
                {
                    var sequences = db.Sequences
                        .Include(s => s.Sections)
                            .ThenInclude(sec => sec.Sessions)
                        .OrderBy(s => s.SequenceIndex)
                        .ToList();

                    // Seed default 3AP syllabus matrix if empty
                    if (!sequences.Any())
                    {
                        string[] sequenceTitles = {
                            "Welcome to school", "Family and friends", "My toys and games",
                            "At the farm / Animals", "My home / Environment", "Celebrations and holidays"
                        };

                        string[] sessionTypes = {
                            "I listen & repeat", "I read & discover", "I read & write", "I play role"
                        };

                        for (int i = 0; i < 6; i++)
                        {
                            var seq = new SequenceModel { SequenceIndex = i, SequenceTitle = sequenceTitles[i] };
                            foreach (var secName in new[] { "Section 01", "Section 02" })
                            {
                                var section = new SectionModel { SectionTitle = secName };
                                foreach (var type in sessionTypes)
                                {
                                    var session = new SessionModel { SessionTypeName = type, SectionTitle = secName };
                                    section.Sessions.Add(session);
                                }
                                seq.Sections.Add(section);
                            }
                            db.Sequences.Add(seq);
                            sequences.Add(seq);
                        }

                        db.SaveChanges();
                    }

                    return sequences;
                });

                // Map database entities to UI ViewModels
                _allSequences = dbSequences.Select(s => new SequenceViewModel(s)).ToList();

                if (_allSequences.Any())
                {
                    ActiveSequence = _allSequences[0];
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AnnualDistribution3APViewModel] Matrix Shell Load Error: {ex.Message}");
            }
        }

        public async Task LoadSyllabusFromDbAsync()
        {
            try
            {
                ClearAllCellAssignments();

                var grade3Slots = await RunDbAsync(db =>
                {
                    return db.ScheduleSlots
                        .AsNoTracking()
                        .Include(s => s.Classroom)
                        .Where(s => s.Classroom != null && s.Classroom.Grade == 3) // Null-check in query
                        .ToList();
                });

                if (!grade3Slots.Any()) return;

                var classroomGroups = grade3Slots.GroupBy(s => s.ClassroomId);

                foreach (var group in classroomGroups)
                {
                    var orderedWeeklyRoutine = group
                        .OrderBy(s => (int)s.Day)
                        .ThenBy(s => s.StartTime)
                        .ToList();

                    if (!orderedWeeklyRoutine.Any()) continue;

                    int sessionProgressionIndex = 0;

                    foreach (var sequence in _allSequences)
                    {
                        foreach (var section in sequence.Sections)
                        {
                            foreach (var sessionRow in section.Sessions)
                            {
                                var baseSlot = orderedWeeklyRoutine[sessionProgressionIndex % orderedWeeklyRoutine.Count];

                                // Skip slot if Classroom navigation property failed to load
                                if (baseSlot.Classroom == null) continue;

                                PlanningCellCard? targetCard = baseSlot.Day switch
                                {
                                    DayOfWeek.Sunday => sessionRow.SundayCard,
                                    DayOfWeek.Monday => sessionRow.MondayCard,
                                    DayOfWeek.Tuesday => sessionRow.TuesdayCard,
                                    DayOfWeek.Wednesday => sessionRow.WednesdayCard,
                                    DayOfWeek.Thursday => sessionRow.ThursdayCard,
                                    _ => null
                                };

                                if (targetCard != null)
                                {
                                    var assignment = new AssignedClassDetail
                                    {
                                        ClassName = baseSlot.Classroom.Name ?? string.Empty,
                                        Grade = baseSlot.Classroom.Grade,
                                        StartTime = baseSlot.StartTime,
                                        ColorHex = GetDistinctColorForClass(baseSlot.Classroom.Name ?? string.Empty)
                                    };

                                    targetCard.AssignedClasses.Add(assignment);

                                    var sortedList = targetCard.AssignedClasses.OrderBy(c => c.StartTime).ToList();
                                    targetCard.AssignedClasses.Clear();
                                    foreach (var c in sortedList) targetCard.AssignedClasses.Add(c);

                                    targetCard.UpdateDisplayState();
                                }

                                sessionProgressionIndex++;
                            }
                        }
                    }
                }

                if (_allSequences.Count > _currentSequenceIndex)
                {
                    ActiveSequence = _allSequences[_currentSequenceIndex];
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AnnualDistribution3APViewModel] Syllabus Load Error: {ex.Message}");
            }
        }

        private string GetDistinctColorForClass(string className)
        {
            return className.ToUpper() switch
            {
                "A" => "#0284c7",
                "B" => "#059669",
                "C" => "#7c3aed",
                "D" => "#ea580c",
                _ => "#2563eb"
            };
        }

        private void ClearAllCellAssignments()
        {
            foreach (var seq in _allSequences)
            {
                foreach (var sec in seq.Sections)
                {
                    foreach (var s in sec.Sessions)
                    {
                        s.SundayCard.ClearCard();
                        s.MondayCard.ClearCard();
                        s.TuesdayCard.ClearCard();
                        s.WednesdayCard.ClearCard();
                        s.ThursdayCard.ClearCard();
                    }
                }
            }
        }

        [RelayCommand]
        private void GoToPreviousSequence()
        {
            if (_currentSequenceIndex > 0)
            {
                _currentSequenceIndex--;
                ActiveSequence = _allSequences[_currentSequenceIndex];
                UpdateNavigationButtonStates();
            }
        }

        [RelayCommand]
        private void GoToNextSequence()
        {
            if (_currentSequenceIndex < _allSequences.Count - 1)
            {
                _currentSequenceIndex++;
                ActiveSequence = _allSequences[_currentSequenceIndex];
                UpdateNavigationButtonStates();
            }
        }

        [RelayCommand]
        private void ExecuteCellSelection(PlanningCellCard? clickedCell)
        {
            if (clickedCell == null) return;
            // Planning wizard trigger or cell inspection logic
        }

        private void UpdateNavigationButtonStates()
        {
            CanGoPrevious = _currentSequenceIndex > 0;
            CanGoNext = _currentSequenceIndex < _allSequences.Count - 1;
        }
    }

    public class AssignedClassDetail
    {
        public string ClassName { get; set; } = string.Empty;
        public int Grade { get; set; }
        public TimeSpan StartTime { get; set; }
        public string ColorHex { get; set; } = "#0284c7";
        public string PresentationLabel => $"{Grade}AP - {ClassName}";
    }

    public partial class PlanningCellCard : ObservableObject
    {
        [ObservableProperty]
        private bool _isAssigned;

        [ObservableProperty]
        private string _displayLabel = string.Empty;

        [ObservableProperty]
        private bool _isSplit;

        [ObservableProperty]
        private string _splitBottomLabel = string.Empty;

        public ObservableCollection<AssignedClassDetail> AssignedClasses { get; } = new();

        public void ClearCard()
        {
            AssignedClasses.Clear();
            IsAssigned = false;
            IsSplit = false;
            DisplayLabel = string.Empty;
            SplitBottomLabel = string.Empty;
        }

        public void UpdateDisplayState()
        {
            if (AssignedClasses.Count == 0)
            {
                ClearCard();
            }
            else if (AssignedClasses.Count == 1)
            {
                IsAssigned = true;
                IsSplit = false;
                DisplayLabel = AssignedClasses[0].PresentationLabel;
                SplitBottomLabel = string.Empty;
            }
            else
            {
                IsAssigned = true;
                IsSplit = true;
                DisplayLabel = AssignedClasses[0].PresentationLabel;
                SplitBottomLabel = AssignedClasses[1].PresentationLabel;
            }
        }
    }
}
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using TeacherCompanion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class AnnualDistribution4APViewModel : ViewModelBase
    {
        #region Fields & Dependencies

        private readonly IWindowService _windowService;
        private int _currentSequenceIndex = 0;
        private List<AnnualDistribution4APSequenceWrapperViewModel> _allSequences = new();

        #endregion

        #region Observable Properties

        [ObservableProperty]
        private AnnualDistribution4APSequenceWrapperViewModel? _activeSequence;

        [ObservableProperty]
        private bool _canGoPrevious;

        [ObservableProperty]
        private bool _canGoNext;

        #endregion

        #region Constructor & Initialization

        public AnnualDistribution4APViewModel(IWindowService windowService)
        {
            _windowService = windowService;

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

        #endregion

        #region Database Operations & Data Seeding

        private async Task LoadSyllabusMatrixShellAsync()
        {
            try
            {
                var dbSequences = await RunDbAsync(db =>
                {
                    var sequences = db.Sequences
                        .Include(s => s.Sections)
                            .ThenInclude(sec => sec.Sessions)
                        .Where(s => s.Level == "4AP")
                        .OrderBy(s => s.SequenceIndex)
                        .ToList();

                    // Seed default 4AP syllabus matrix if empty
                    if (!sequences.Any())
                    {
                        var sequenceData = new[]
                        {
                            ("Family & friends", "Family", "Friends"),
                            ("School", "Facilities", "Mapping"),
                            ("Fun time & games", "Fun time", "Games"),
                            ("Food & health", "Food", "Health"),
                            ("Animals", "Farm", "Zoo")
                        };

                        string[] sessionTypes = {
                            "I listen & repeat", "I read & discover", "I read & enjoy", "I read & write", "I play roles"
                        };

                        for (int i = 0; i < sequenceData.Length; i++)
                        {
                            var (title, sec1Title, sec2Title) = sequenceData[i];

                            var seq = new SequenceModel
                            {
                                SequenceIndex = i,
                                SequenceTitle = title,
                                Level = "4AP"
                            };

                            foreach (var secTitle in new[] { sec1Title, sec2Title })
                            {
                                var section = new SectionModel { SectionTitle = secTitle };
                                foreach (var type in sessionTypes)
                                {
                                    var session = new SessionModel { SessionTypeName = type, SectionTitle = secTitle };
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

                _allSequences = dbSequences.Select(s => new AnnualDistribution4APSequenceWrapperViewModel(s)).ToList();

                if (_allSequences.Any())
                {
                    ActiveSequence = _allSequences[0];
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AnnualDistribution4APViewModel] Matrix Shell Load Error: {ex.Message}");
            }
        }

        public void LoadSyllabusFromDb()
        {
            _ = LoadSyllabusFromDbAsync();
        }

        public async Task LoadSyllabusFromDbAsync()
        {
            try
            {
                ClearAllCellAssignments();

                var grade4Slots = await RunDbAsync(db =>
                {
                    return db.ScheduleSlots
                        .AsNoTracking()
                        .Include(s => s.Classroom)
                        .Where(s => s.Classroom != null && s.Classroom.Grade == 4)
                        .ToList();
                });

                if (!grade4Slots.Any()) return;

                var classroomGroups = grade4Slots.GroupBy(s => s.ClassroomId);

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
                        foreach (var section in sequence.AllSections)
                        {
                            foreach (var sessionRow in section.AllSessions)
                            {
                                var baseSlot = orderedWeeklyRoutine[sessionProgressionIndex % orderedWeeklyRoutine.Count];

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
                Debug.WriteLine($"[AnnualDistribution4APViewModel] Syllabus Load Error: {ex.Message}");
            }
        }

        #endregion

        #region Commands & Navigation

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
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
        }

        #endregion

        #region Helper Methods

        private void UpdateNavigationButtonStates()
        {
            CanGoPrevious = _currentSequenceIndex > 0;
            CanGoNext = _currentSequenceIndex < _allSequences.Count - 1;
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
                foreach (var sec in seq.AllSections)
                {
                    foreach (var s in sec.AllSessions)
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

        #endregion
    }

    #region Wrapper View Models for Fixed Structural XAML Binding (4AP)

    public partial class AnnualDistribution4APSequenceWrapperViewModel : ObservableObject
    {
        public string SequenceIdText { get; set; } = string.Empty;
        public string SequenceTitle { get; set; } = string.Empty;

        public AnnualDistribution4APSectionWrapperViewModel Section1 { get; }
        public AnnualDistribution4APSectionWrapperViewModel Section2 { get; }

        public IEnumerable<AnnualDistribution4APSectionWrapperViewModel> AllSections
        {
            get
            {
                yield return Section1;
                yield return Section2;
            }
        }

        public AnnualDistribution4APSequenceWrapperViewModel(SequenceModel model)
        {
            SequenceIdText = $"Sequence {model.SequenceIndex + 1:D2}";
            SequenceTitle = model.SequenceTitle;

            var sec1Model = model.Sections.ElementAtOrDefault(0);
            var sec2Model = model.Sections.ElementAtOrDefault(1);

            Section1 = new AnnualDistribution4APSectionWrapperViewModel(sec1Model, "Section 01");
            Section2 = new AnnualDistribution4APSectionWrapperViewModel(sec2Model, "Section 02");
        }
    }

    public partial class AnnualDistribution4APSectionWrapperViewModel : ObservableObject
    {
        public string SectionTitle { get; set; }

        public AnnualDistributionSessionRowViewModel Session1 { get; }
        public AnnualDistributionSessionRowViewModel Session2 { get; }
        public AnnualDistributionSessionRowViewModel Session3 { get; }
        public AnnualDistributionSessionRowViewModel Session4 { get; }
        public AnnualDistributionSessionRowViewModel Session5 { get; }

        public IEnumerable<AnnualDistributionSessionRowViewModel> AllSessions
        {
            get
            {
                yield return Session1;
                yield return Session2;
                yield return Session3;
                yield return Session4;
                yield return Session5;
            }
        }

        public AnnualDistribution4APSectionWrapperViewModel(SectionModel? model, string fallbackTitle)
        {
            SectionTitle = model?.SectionTitle ?? fallbackTitle;

            var sessions = model?.Sessions?.ToList() ?? new List<SessionModel>();

            Session1 = new AnnualDistributionSessionRowViewModel(sessions.ElementAtOrDefault(0), "I listen & repeat");
            Session2 = new AnnualDistributionSessionRowViewModel(sessions.ElementAtOrDefault(1), "I read & discover");
            Session3 = new AnnualDistributionSessionRowViewModel(sessions.ElementAtOrDefault(2), "I read & enjoy");
            Session4 = new AnnualDistributionSessionRowViewModel(sessions.ElementAtOrDefault(3), "I read & write");
            Session5 = new AnnualDistributionSessionRowViewModel(sessions.ElementAtOrDefault(4), "I play roles");
        }
    }

    #endregion
}
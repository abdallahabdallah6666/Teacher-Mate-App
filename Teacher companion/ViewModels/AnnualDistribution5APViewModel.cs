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
using Teacher_companion.Services;
using TeacherCompanion.Models;
using TeacherCompanion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class AnnualDistribution5APViewModel : ViewModelBase
    {
        #region Fields & Dependencies

        private readonly IWindowService _windowService;

        private int _currentSequenceIndex = 0;

        // 0 = Section 1
        // 1 = Section 2
        private int _currentSectionIndex = 0;

        private List<AnnualDistribution5APSequenceWrapperViewModel> _allSequences = new();

        #endregion


        #region Observable Properties

        [ObservableProperty]
        private AnnualDistribution5APSequenceWrapperViewModel? _activeSequence;

        [ObservableProperty]
        private AnnualDistribution5APSectionWrapperViewModel? _activeSection;

        [ObservableProperty]
        private bool _canGoPrevious;

        [ObservableProperty]
        private bool _canGoNext;

        #endregion


        #region Constructor & Initialization

        public AnnualDistribution5APViewModel(IWindowService windowService)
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
                        .Where(s => s.Level == "5AP")
                        .OrderBy(s => s.SequenceIndex)
                        .ToList();

                    // Seed default 5AP syllabus matrix if empty
                    if (!sequences.Any())
                    {
                        var sequenceData = new[]
                        {
                            ("Jobs & occupations and hobbies", "Jobs & occupations", "Hobbies"),
                            ("Hometown amenities & signs and directions", "Hometown amenities", "Signs & directions"),
                            ("Holidays & travelling", "Holidays", "Travelling")
                        };

                        string[] sessionTypes =
                        {
                            "I get ready",
                            "I listen & interact",
                            "I listen & discover",
                            "I read & understand",
                            "I read & discover",
                            "I learn & enjoy",
                            "I learn to write",
                            "I write"
                        };

                        for (int i = 0; i < sequenceData.Length; i++)
                        {
                            var (title, sec1Title, sec2Title) = sequenceData[i];

                            var seq = new SequenceModel
                            {
                                SequenceIndex = i,
                                SequenceTitle = title,
                                Level = "5AP"
                            };

                            foreach (var secTitle in new[] { sec1Title, sec2Title })
                            {
                                var section = new SectionModel
                                {
                                    SectionTitle = secTitle
                                };

                                foreach (var type in sessionTypes)
                                {
                                    var session = new SessionModel
                                    {
                                        SessionTypeName = type,
                                        SectionTitle = secTitle
                                    };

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

                _allSequences = dbSequences
                    .Select(s => new AnnualDistribution5APSequenceWrapperViewModel(s))
                    .ToList();

                if (_allSequences.Any())
                {
                    _currentSequenceIndex = 0;
                    _currentSectionIndex = 0;

                    UpdateActiveSection();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"[AnnualDistribution5APViewModel] Matrix Shell Load Error: {ex.Message}");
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

                var grade5Slots = await RunDbAsync(db =>
                {
                    return db.ScheduleSlots
                        .AsNoTracking()
                        .Include(s => s.Classroom)
                        .Where(s => s.Classroom != null && s.Classroom.Grade == 5)
                        .ToList();
                });

                if (!grade5Slots.Any())
                    return;

                var classroomGroups = grade5Slots.GroupBy(s => s.ClassroomId);

                foreach (var group in classroomGroups)
                {
                    var orderedWeeklyRoutine = group
                        .OrderBy(s => (int)s.Day)
                        .ThenBy(s => s.StartTime)
                        .ToList();

                    if (!orderedWeeklyRoutine.Any())
                        continue;

                    int sessionProgressionIndex = 0;

                    foreach (var sequence in _allSequences)
                    {
                        foreach (var section in sequence.AllSections)
                        {
                            foreach (var sessionRow in section.AllSessions)
                            {
                                var baseSlot =
                                    orderedWeeklyRoutine[
                                        sessionProgressionIndex % orderedWeeklyRoutine.Count
                                    ];

                                if (baseSlot.Classroom == null)
                                    continue;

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
                                        ColorHex = GetDistinctColorForClass(
                                            baseSlot.Classroom.Name ?? string.Empty)
                                    };

                                    targetCard.AssignedClasses.Add(assignment);

                                    var sortedList = targetCard.AssignedClasses
                                        .OrderBy(c => c.StartTime)
                                        .ToList();

                                    targetCard.AssignedClasses.Clear();

                                    foreach (var c in sortedList)
                                        targetCard.AssignedClasses.Add(c);

                                    targetCard.UpdateDisplayState();
                                }

                                sessionProgressionIndex++;
                            }
                        }
                    }
                }

                if (_allSequences.Count > _currentSequenceIndex)
                {
                    UpdateActiveSection();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"[AnnualDistribution5APViewModel] Syllabus Load Error: {ex.Message}");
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
            // Section 02 -> Section 01
            if (_currentSectionIndex > 0)
            {
                _currentSectionIndex--;

                UpdateActiveSection();
                return;
            }

            // Section 01 -> previous sequence's Section 02
            if (_currentSequenceIndex > 0)
            {
                _currentSequenceIndex--;
                _currentSectionIndex = 1;

                UpdateActiveSection();
            }
        }


        [RelayCommand]
        private void GoToNextSequence()
        {
            // Section 01 -> Section 02
            if (_currentSectionIndex < 1)
            {
                _currentSectionIndex++;

                UpdateActiveSection();
                return;
            }

            // Section 02 -> next sequence's Section 01
            if (_currentSequenceIndex < _allSequences.Count - 1)
            {
                _currentSequenceIndex++;
                _currentSectionIndex = 0;

                UpdateActiveSection();
            }
        }


        [RelayCommand]
        private void ExecuteCellSelection(PlanningCellCard? clickedCell)
        {
            if (clickedCell == null)
                return;
        }

        #endregion


        #region Helper Methods

        private void UpdateActiveSection()
        {
            if (_allSequences.Count == 0)
            {
                ActiveSequence = null;
                ActiveSection = null;

                UpdateNavigationButtonStates();
                return;
            }

            ActiveSequence = _allSequences[_currentSequenceIndex];

            ActiveSection = _currentSectionIndex switch
            {
                0 => ActiveSequence.Section1,
                1 => ActiveSequence.Section2,
                _ => ActiveSequence.Section1
            };

            UpdateNavigationButtonStates();
        }


        private void UpdateNavigationButtonStates()
        {
            if (_allSequences.Count == 0)
            {
                CanGoPrevious = false;
                CanGoNext = false;
                return;
            }

            CanGoPrevious =
                _currentSequenceIndex > 0 ||
                _currentSectionIndex > 0;

            CanGoNext =
                _currentSequenceIndex < _allSequences.Count - 1 ||
                _currentSectionIndex < 1;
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


    #region Wrapper View Models for Fixed Structural XAML Binding (5AP)

    public partial class AnnualDistribution5APSequenceWrapperViewModel : ObservableObject
    {
        public string SequenceIdText { get; set; } = string.Empty;

        public string SequenceTitle { get; set; } = string.Empty;

        public AnnualDistribution5APSectionWrapperViewModel Section1 { get; }

        public AnnualDistribution5APSectionWrapperViewModel Section2 { get; }

        public IEnumerable<AnnualDistribution5APSectionWrapperViewModel> AllSections
        {
            get
            {
                yield return Section1;
                yield return Section2;
            }
        }


        public AnnualDistribution5APSequenceWrapperViewModel(SequenceModel model)
        {
            SequenceIdText = $"Sequence {model.SequenceIndex + 1:D2}";
            SequenceTitle = model.SequenceTitle;

            var sec1Model = model.Sections.ElementAtOrDefault(0);
            var sec2Model = model.Sections.ElementAtOrDefault(1);

            Section1 = new AnnualDistribution5APSectionWrapperViewModel(
                sec1Model,
                "Section 01");

            Section2 = new AnnualDistribution5APSectionWrapperViewModel(
                sec2Model,
                "Section 02");
        }
    }


    public partial class AnnualDistribution5APSectionWrapperViewModel : ObservableObject
    {
        public string SectionTitle { get; }


        public AnnualDistributionSessionRowViewModel Session1 { get; }

        public AnnualDistributionSessionRowViewModel Session2 { get; }

        public AnnualDistributionSessionRowViewModel Session3 { get; }

        public AnnualDistributionSessionRowViewModel Session4 { get; }

        public AnnualDistributionSessionRowViewModel Session5 { get; }

        public AnnualDistributionSessionRowViewModel Session6 { get; }

        public AnnualDistributionSessionRowViewModel Session7 { get; }

        public AnnualDistributionSessionRowViewModel Session8 { get; }


        public IEnumerable<AnnualDistributionSessionRowViewModel> AllSessions
        {
            get
            {
                yield return Session1;
                yield return Session2;
                yield return Session3;
                yield return Session4;
                yield return Session5;
                yield return Session6;
                yield return Session7;
                yield return Session8;
            }
        }


        public AnnualDistribution5APSectionWrapperViewModel(
            SectionModel? model,
            string fallbackTitle)
        {
            SectionTitle = model?.SectionTitle ?? fallbackTitle;

            var sessions =
                model?.Sessions?.ToList()
                ?? new List<SessionModel>();

            Session1 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(0),
                "I get ready");

            Session2 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(1),
                "I listen & interact");

            Session3 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(2),
                "I listen & discover");

            Session4 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(3),
                "I read & understand");

            Session5 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(4),
                "I read & discover");

            Session6 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(5),
                "I learn & enjoy");

            Session7 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(6),
                "I learn to write");

            Session8 = new AnnualDistributionSessionRowViewModel(
                sessions.ElementAtOrDefault(7),
                "I write");
        }
    }

    #endregion
}
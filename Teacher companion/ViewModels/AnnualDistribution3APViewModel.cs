using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Teacher_companion.Data;
using Teacher_companion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class AnnualDistribution3APViewModel : ObservableObject
	{
		private readonly AppDbContext _context;
		private int _currentSequenceIndex = 0;
		private List<SequenceModel> _allSequences = new();

		[ObservableProperty]
		private SequenceModel _activeSequence;

		// Button interactive state toggles
		[ObservableProperty]
		private bool _canGoPrevious;

		[ObservableProperty]
		private bool _canGoNext;

		public ICommand PreviousSequenceCommand { get; }
		public ICommand NextSequenceCommand { get; }
		public ICommand OpenPlanningWizardCommand { get; }

		public AnnualDistribution3APViewModel()
		{
			_context = App.DbContext;

			PreviousSequenceCommand = new RelayCommand(GoToPreviousSequence);
			NextSequenceCommand = new RelayCommand(GoToNextSequence);
			OpenPlanningWizardCommand = new RelayCommand<PlanningCellCard>(ExecuteCellSelection);

			LoadSyllabusMatrixShell();
			UpdateNavigationButtonStates();
		}

		private void LoadSyllabusMatrixShell()
		{
			// 1. Try reading the fully established distribution data straight from the database first
			_allSequences = _context.Sequences
				.Include(s => s.Sections)
					.ThenInclude(sec => sec.Sessions)
				.OrderBy(s => s.SequenceIndex)
				.ToList();

			// 2. Cold Start Fallback: If database tables are empty, populate the official tree schema values and save them
			if (!_allSequences.Any())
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
					_context.Sequences.Add(seq);
					_allSequences.Add(seq);
				}

				// Flush data modifications straight to SQL Server database context pipelines
				_context.SaveChanges();
			}

			if (_allSequences.Any())
			{
				ActiveSequence = _allSequences[0];
			}
		}

		public void LoadSyllabusFromDb()
		{
			try
			{
				ClearAllCellAssignments();

				// Reads from ScheduleSlots exclusively filtered for Grade 3 tracks
				var grade3Slots = _context.ScheduleSlots
					.Include(s => s.Classroom)
					.Where(s => s.Classroom.Grade == 3)
					.ToList();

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

								PlanningCellCard targetCard = baseSlot.Day switch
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
										ClassName = baseSlot.Classroom.Name,
										Grade = baseSlot.Classroom.Grade,
										StartTime = baseSlot.StartTime,
										ColorHex = GetDistinctColorForClass(baseSlot.Classroom.Name)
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

				ActiveSequence = _allSequences[_currentSequenceIndex];
			}
			catch (Exception) { }
		}

		private string GetDistinctColorForClass(string className)
		{
			return className.ToUpper() switch
			{
				"A" => "#0284c7", // Sky Blue
				"B" => "#059669", // Emerald Green
				"C" => "#7c3aed", // Purple
				"D" => "#ea580c", // Amber/Orange
				_ => "#2563eb"    // Blue fallback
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
						s.SundayCard.ClearCard(); s.MondayCard.ClearCard(); s.TuesdayCard.ClearCard();
						s.WednesdayCard.ClearCard(); s.ThursdayCard.ClearCard();
					}
				}
			}
		}

		private void GoToPreviousSequence()
		{
			if (_currentSequenceIndex > 0)
			{
				_currentSequenceIndex--;
				ActiveSequence = _allSequences[_currentSequenceIndex];
				UpdateNavigationButtonStates();
			}
		}

		private void GoToNextSequence()
		{
			if (_currentSequenceIndex < _allSequences.Count - 1)
			{
				_currentSequenceIndex++;
				ActiveSequence = _allSequences[_currentSequenceIndex];
				UpdateNavigationButtonStates();
			}
		}

		private void UpdateNavigationButtonStates()
		{
			CanGoPrevious = _currentSequenceIndex > 0;
			CanGoNext = _currentSequenceIndex < _allSequences.Count - 1;
		}

		private void ExecuteCellSelection(PlanningCellCard clickedCell) { }
	}

	// ===================================================
	// DOMAIN CONFIGURATION MODELS SUPPORTING XAML FIELDS
	// ===================================================
	public class AssignedClassDetail
	{
		public string ClassName { get; set; } = string.Empty;
		public int Grade { get; set; }
		public TimeSpan StartTime { get; set; }
		public string ColorHex { get; set; } = "#0284c7";
		public string PresentationLabel => $"{Grade}AP - {ClassName}";
	}

	public class PlanningCellCard : INotifyPropertyChanged
	{
		private bool _isAssigned;
		private string _displayLabel = string.Empty;
		private bool _isSplit;
		private string _splitBottomLabel = string.Empty;

		public ObservableCollection<AssignedClassDetail> AssignedClasses { get; } = new();

		public bool IsAssigned { get => _isAssigned; set { _isAssigned = value; OnPropertyChanged(); } }
		public string DisplayLabel { get => _displayLabel; set { _displayLabel = value; OnPropertyChanged(); } }
		public bool IsSplit { get => _isSplit; set { _isSplit = value; OnPropertyChanged(); } }
		public string SplitBottomLabel { get => _splitBottomLabel; set { _splitBottomLabel = value; OnPropertyChanged(); } }

		public void ClearCard()
		{
			AssignedClasses.Clear(); IsAssigned = false; IsSplit = false; DisplayLabel = string.Empty; SplitBottomLabel = string.Empty;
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

		public event PropertyChangedEventHandler? PropertyChanged;
		protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
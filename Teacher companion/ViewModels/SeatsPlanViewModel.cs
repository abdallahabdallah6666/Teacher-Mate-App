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
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels;

#region Supporting Models

public partial class PupilRosterItem : ObservableObject
{
	public PupilModel Pupil { get; init; }

	[ObservableProperty]
	private bool _isSeated;

	public string FullName => $"{Pupil.FirstName} {Pupil.LastName}";

	public bool IsFemale => Pupil.Gender != null &&
		(Pupil.Gender.ToString().Equals("Female", StringComparison.OrdinalIgnoreCase) ||
		 Pupil.Gender.ToString().Equals("F", StringComparison.OrdinalIgnoreCase) ||
		 Pupil.Gender.ToString().Equals("Fille", StringComparison.OrdinalIgnoreCase));

	public PupilRosterItem(PupilModel pupil)
	{
		Pupil = pupil;
	}
}

public partial class IndividualDeskSlot : ObservableObject
{
	public int DeskId { get; set; }
	public int RowIndex { get; set; }
	public int ColumnIndex { get; set; }
	public int TableSide { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsOccupied), nameof(DisplayName))]
	private PupilRosterItem? _assignedPupil;

	[ObservableProperty]
	private bool _isAlarming;

	[ObservableProperty]
	private bool _isAbsent;

	[ObservableProperty]
	private int _participationCount;

	public bool IsOccupied => AssignedPupil != null;
	public string DisplayName => AssignedPupil?.FullName ?? "Empty";
}

public partial class DeskTableUnit : ObservableObject
{
	public int RowIndex { get; set; }
	public int ColumnIndex { get; set; }

	public IndividualDeskSlot LeftSlot { get; set; }
	public IndividualDeskSlot RightSlot { get; set; }

	public DeskTableUnit(int row, int col)
	{
		RowIndex = row;
		ColumnIndex = col;

		LeftSlot = new IndividualDeskSlot { RowIndex = row, ColumnIndex = col, TableSide = 0 };
		RightSlot = new IndividualDeskSlot { RowIndex = row, ColumnIndex = col, TableSide = 1 };
	}
}

#endregion

public partial class SeatsPlanViewModel : ViewModelBase
{
	#region Constants & Fields

	private const int MAX_ROWS = 5;
	private const int MAX_COLUMNS = 7;

	private readonly IWindowService _windowService;
	private readonly IErrorOverlayService _errorOverlayService;
	private readonly AppDbContext _db;
	private readonly int _classroomId;

	#endregion

	#region Observable Properties

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(GridMaxHeight))]
	private int _rowCount = 3;

	[ObservableProperty] private int _columnCount = 5;
	[ObservableProperty] private string _currentAcademicYear = "2026-2027";

	[ObservableProperty] private PupilRosterItem? _selectedPupilForPlacement;

	#endregion

	#region Public Properties & Collections

	public int GridMaxHeight => RowCount * 116;

	public ObservableCollection<PupilRosterItem> PupilRoster { get; set; } = new();
	public ObservableCollection<DeskTableUnit> ClassroomGrid { get; set; } = new();

	#endregion

	#region Constructor

	public SeatsPlanViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService;
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		_db = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

		_classroomId = App.ClassData?.SelectedClassroomId ?? 0;

		CalculateSystemAcademicYear();
		RebuildClassroomGridMatrix();

		Dispatcher.UIThread.Post(async () => await InitializePlanAsync());
	}

	#endregion

	#region Property Change Handlers

	partial void OnSelectedPupilForPlacementChanged(PupilRosterItem? value)
	{
		if (value == null || value.IsSeated)
		{
			ClearAlarmStates();
			return;
		}

		foreach (var table in ClassroomGrid)
		{
			table.LeftSlot.IsAlarming = !table.LeftSlot.IsOccupied;
			table.RightSlot.IsAlarming = !table.RightSlot.IsOccupied;
		}
	}

	#endregion

	#region Commands

	[RelayCommand]
	public async Task HandleSeatClickAsync(IndividualDeskSlot? targetSeat)
	{
		if (targetSeat == null) return;

		var selectedPupil = SelectedPupilForPlacement;

		if (selectedPupil != null && !selectedPupil.IsSeated)
		{
			if (targetSeat.IsOccupied) return;

			var previousOccupant = targetSeat.AssignedPupil;
			bool previousSeated = selectedPupil.IsSeated;

			targetSeat.AssignedPupil = selectedPupil;
			selectedPupil.IsSeated = true;

			SelectedPupilForPlacement = null;
			ClearAlarmStates();
			SortPupilRoster();

			bool saved = await SaveLayoutToDatabaseAsync();
			if (!saved)
			{
				targetSeat.AssignedPupil = previousOccupant;
				selectedPupil.IsSeated = previousSeated;
				SortPupilRoster();
			}
		}
		else if (targetSeat.IsOccupied && targetSeat.AssignedPupil != null)
		{
			var removedPupil = targetSeat.AssignedPupil;
			bool previousAbsent = targetSeat.IsAbsent;
			int previousParticipation = targetSeat.ParticipationCount;

			removedPupil.IsSeated = false;
			targetSeat.AssignedPupil = null;
			targetSeat.IsAbsent = false;
			targetSeat.ParticipationCount = 0;

			SortPupilRoster();

			bool saved = await SaveLayoutToDatabaseAsync();
			if (!saved)
			{
				removedPupil.IsSeated = true;
				targetSeat.AssignedPupil = removedPupil;
				targetSeat.IsAbsent = previousAbsent;
				targetSeat.ParticipationCount = previousParticipation;
				SortPupilRoster();
			}
		}
	}

	[RelayCommand]
	public void AddRowCommand()
	{
		if (RowCount < MAX_ROWS)
		{
			RowCount++;
			RebuildClassroomGridMatrix();
		}
	}

	[RelayCommand]
	public async Task RemoveRowCommandAsync()
	{
		if (RowCount > 1)
		{
			EvacuateRowIndexTarget(RowCount - 1);
			RowCount--;
			RebuildClassroomGridMatrix();
			await SaveLayoutToDatabaseAsync();
		}
	}

	[RelayCommand]
	public void AddColumnCommand()
	{
		if (ColumnCount < MAX_COLUMNS)
		{
			ColumnCount++;
			RebuildClassroomGridMatrix();
		}
	}

	[RelayCommand]
	public async Task RemoveColumnCommandAsync()
	{
		if (ColumnCount > 1)
		{
			EvacuateColumnIndexTarget(ColumnCount - 1);
			ColumnCount--;
			RebuildClassroomGridMatrix();
			await SaveLayoutToDatabaseAsync();
		}
	}

	[RelayCommand]
	private void GoBack()
	{
		_windowService.OpenWindow<TeacherDeskViewModel>();
		_windowService.CloseCurrentWindow(this);
	}

	#endregion

	#region Private Methods

	private void CalculateSystemAcademicYear()
	{
		int currentYear = DateTime.Now.Year;
		if (DateTime.Now.Month >= 9)
		{
			CurrentAcademicYear = $"{currentYear}-{currentYear + 1}";
		}
		else
		{
			CurrentAcademicYear = $"{currentYear - 1}-{currentYear}";
		}
	}

	private async Task InitializePlanAsync()
	{
		bool rosterLoaded = await LoadInitialRosterDataAsync();
		if (!rosterLoaded)
			return;

		await LoadSavedSeatingAssignmentsAsync();
	}

	private void SortPupilRoster()
	{
		var currentSelected = SelectedPupilForPlacement;

		var sortedPupils = PupilRoster
			.OrderBy(p => p.IsSeated)
			.ThenBy(p => p.Pupil.LastName)
			.ThenBy(p => p.Pupil.FirstName)
			.ToList();

		PupilRoster.Clear();
		foreach (var pupil in sortedPupils)
		{
			PupilRoster.Add(pupil);
		}

		if (currentSelected != null && PupilRoster.Contains(currentSelected))
		{
			SelectedPupilForPlacement = currentSelected;
		}
	}

	private void RebuildClassroomGridMatrix()
	{
		var currentActiveOccupants = ClassroomGrid
			.SelectMany(u => new[] { u.LeftSlot, u.RightSlot })
			.Where(s => s.IsOccupied)
			.ToList();

		ClassroomGrid.Clear();

		for (int c = 0; c < ColumnCount; c++)
		{
			for (int r = 0; r < RowCount; r++)
			{
				var tableUnit = new DeskTableUnit(r, c);

				tableUnit.LeftSlot.DeskId = (c * RowCount + r) * 2 + 1;
				tableUnit.RightSlot.DeskId = (c * RowCount + r) * 2 + 2;

				var matchLeft = currentActiveOccupants.FirstOrDefault(o => o.RowIndex == r && o.ColumnIndex == c && o.TableSide == 0);
				if (matchLeft?.AssignedPupil != null) tableUnit.LeftSlot.AssignedPupil = matchLeft.AssignedPupil;

				var matchRight = currentActiveOccupants.FirstOrDefault(o => o.RowIndex == r && o.ColumnIndex == c && o.TableSide == 1);
				if (matchRight?.AssignedPupil != null) tableUnit.RightSlot.AssignedPupil = matchRight.AssignedPupil;

				ClassroomGrid.Add(tableUnit);
			}
		}
	}

	private void EvacuateRowIndexTarget(int rowIndex)
	{
		var targetTables = ClassroomGrid.Where(u => u.RowIndex == rowIndex);
		foreach (var table in targetTables)
		{
			if (table.LeftSlot.AssignedPupil != null)
			{
				table.LeftSlot.AssignedPupil.IsSeated = false;
				table.LeftSlot.AssignedPupil = null;
			}
			if (table.RightSlot.AssignedPupil != null)
			{
				table.RightSlot.AssignedPupil.IsSeated = false;
				table.RightSlot.AssignedPupil = null;
			}
		}
		SortPupilRoster();
	}

	private void EvacuateColumnIndexTarget(int colIndex)
	{
		var targetTables = ClassroomGrid.Where(u => u.ColumnIndex == colIndex);
		foreach (var table in targetTables)
		{
			if (table.LeftSlot.AssignedPupil != null)
			{
				table.LeftSlot.AssignedPupil.IsSeated = false;
				table.LeftSlot.AssignedPupil = null;
			}
			if (table.RightSlot.AssignedPupil != null)
			{
				table.RightSlot.AssignedPupil.IsSeated = false;
				table.RightSlot.AssignedPupil = null;
			}
		}
		SortPupilRoster();
	}

	private void ClearAlarmStates()
	{
		foreach (var table in ClassroomGrid)
		{
			table.LeftSlot.IsAlarming = false;
			table.RightSlot.IsAlarming = false;
		}
	}

	private async Task<bool> LoadInitialRosterDataAsync()
	{
		try
		{
			List<PupilModel> rawPupils = new();

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					rawPupils = await RunDbAsync(async db =>
						await db.Pupils
							.AsNoTracking()
							.Where(p => p.ClassId == _classroomId)
							.OrderBy(p => p.LastName)
							.ThenBy(p => p.FirstName)
							.ToListAsync());
				},
				userMessage: "Could not load the classroom pupil roster.");

			if (!loaded)
				return false;

			var stagedItems = rawPupils.Select(p => new PupilRosterItem(p)).ToList();

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				PupilRoster.Clear();
				foreach (var item in stagedItems)
				{
					PupilRoster.Add(item);
				}

				SortPupilRoster();

				if (PupilRoster.Any())
					SelectedPupilForPlacement = PupilRoster[0];
			});

			return true;
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Roster context retrieval fault guard activated: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while loading the pupil roster.",
				details: ex.ToString(),
				title: "Roster Load Error");
			return false;
		}
	}

	private async Task LoadSavedSeatingAssignmentsAsync()
	{
		try
		{
			List<ClassroomDesk> dbDesks = new();
			List<SeatingAssignment> savedAssignments = new();
			string academicYear = CurrentAcademicYear;

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					(dbDesks, savedAssignments) = await RunDbAsync(async db =>
					{
						var desks = await db.ClassroomDesks
							.AsNoTracking()
							.Where(d => d.ClassroomId == _classroomId)
							.ToListAsync();

						var deskIds = desks.Select(d => d.DeskId).ToList();
						var assignments = await db.SeatingAssignments
							.AsNoTracking()
							.Where(s => s.AcademicYear == academicYear && deskIds.Contains(s.DeskId))
							.ToListAsync();

						return (desks, assignments);
					});
				},
				userMessage: "Could not recover saved seating assignments.");

			if (!loaded || !dbDesks.Any())
				return;

			int nextRows = Math.Min(MAX_ROWS, dbDesks.Max(d => d.RowIndex) + 1);
			int nextCols = Math.Min(MAX_COLUMNS, dbDesks.Max(d => d.ColumnIndex) + 1);

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				RowCount = nextRows;
				ColumnCount = nextCols;

				RebuildClassroomGridMatrix();

				foreach (var desk in dbDesks)
				{
					var uiTable = ClassroomGrid.FirstOrDefault(t => t.RowIndex == desk.RowIndex && t.ColumnIndex == desk.ColumnIndex);
					if (uiTable != null)
					{
						if (desk.TableSide == 0) uiTable.LeftSlot.DeskId = desk.DeskId;
						else uiTable.RightSlot.DeskId = desk.DeskId;
					}
				}

				foreach (var assignment in savedAssignments)
				{
					var rosterStudent = PupilRoster.FirstOrDefault(r => r.Pupil.Id == assignment.PupilId);
					if (rosterStudent == null) continue;

					foreach (var table in ClassroomGrid)
					{
						if (table.LeftSlot.DeskId == assignment.DeskId)
						{
							table.LeftSlot.AssignedPupil = rosterStudent;
							rosterStudent.IsSeated = true;
							break;
						}
						if (table.RightSlot.DeskId == assignment.DeskId)
						{
							table.RightSlot.AssignedPupil = rosterStudent;
							rosterStudent.IsSeated = true;
							break;
						}
					}
				}

				SortPupilRoster();
			});
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Layout recovery fault guard activated: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while loading the saved seating plan.",
				details: ex.ToString(),
				title: "Seating Load Error");
		}
	}

	private async Task<bool> SaveLayoutToDatabaseAsync()
	{
		try
		{
			string academicYear = CurrentAcademicYear;
			var tableSnapshots = ClassroomGrid.Select(t => new
			{
				Unit = t,
				t.RowIndex,
				t.ColumnIndex,
				LeftPupilId = t.LeftSlot.AssignedPupil?.Pupil.Id,
				RightPupilId = t.RightSlot.AssignedPupil?.Pupil.Id
			}).ToList();

			var deskIdMap = new Dictionary<(int Row, int Col, int Side), int>();

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						var existingDbDesks = await db.ClassroomDesks
							.Where(d => d.ClassroomId == _classroomId)
							.ToListAsync();

						var activeDeskIdsInUi = new HashSet<int>();
						deskIdMap.Clear();

						foreach (var snap in tableSnapshots)
						{
							var dbLeft = existingDbDesks.FirstOrDefault(d =>
								d.RowIndex == snap.RowIndex && d.ColumnIndex == snap.ColumnIndex && d.TableSide == 0);
							if (dbLeft == null)
							{
								dbLeft = new ClassroomDesk
								{
									ClassroomId = _classroomId,
									RowIndex = snap.RowIndex,
									ColumnIndex = snap.ColumnIndex,
									TableSide = 0
								};
								db.ClassroomDesks.Add(dbLeft);
							}

							var dbRight = existingDbDesks.FirstOrDefault(d =>
								d.RowIndex == snap.RowIndex && d.ColumnIndex == snap.ColumnIndex && d.TableSide == 1);
							if (dbRight == null)
							{
								dbRight = new ClassroomDesk
								{
									ClassroomId = _classroomId,
									RowIndex = snap.RowIndex,
									ColumnIndex = snap.ColumnIndex,
									TableSide = 1
								};
								db.ClassroomDesks.Add(dbRight);
							}

							await db.SaveChangesAsync();

							deskIdMap[(snap.RowIndex, snap.ColumnIndex, 0)] = dbLeft.DeskId;
							deskIdMap[(snap.RowIndex, snap.ColumnIndex, 1)] = dbRight.DeskId;
							activeDeskIdsInUi.Add(dbLeft.DeskId);
							activeDeskIdsInUi.Add(dbRight.DeskId);
						}

						var redundantDesks = existingDbDesks
							.Where(d => !activeDeskIdsInUi.Contains(d.DeskId))
							.ToList();
						if (redundantDesks.Any())
						{
							db.ClassroomDesks.RemoveRange(redundantDesks);
						}

						var existingDeskIds = existingDbDesks.Select(d => d.DeskId).Concat(activeDeskIdsInUi).Distinct().ToList();
						var existingAssignments = await db.SeatingAssignments
							.Where(s => s.AcademicYear == academicYear && existingDeskIds.Contains(s.DeskId))
							.ToListAsync();

						var currentAssignments = new List<(int PupilId, int DeskId)>();
						foreach (var snap in tableSnapshots)
						{
							if (snap.LeftPupilId.HasValue)
								currentAssignments.Add((snap.LeftPupilId.Value, deskIdMap[(snap.RowIndex, snap.ColumnIndex, 0)]));
							if (snap.RightPupilId.HasValue)
								currentAssignments.Add((snap.RightPupilId.Value, deskIdMap[(snap.RowIndex, snap.ColumnIndex, 1)]));
						}

						foreach (var assignment in existingAssignments)
						{
							bool stillSeated = currentAssignments.Any(c =>
								c.PupilId == assignment.PupilId && c.DeskId == assignment.DeskId);
							if (!stillSeated)
							{
								db.SeatingAssignments.Remove(assignment);
							}
						}

						foreach (var current in currentAssignments)
						{
							var match = existingAssignments.FirstOrDefault(a => a.PupilId == current.PupilId);
							if (match == null)
							{
								db.SeatingAssignments.Add(new SeatingAssignment
								{
									PupilId = current.PupilId,
									DeskId = current.DeskId,
									AcademicYear = academicYear
								});
							}
							else if (match.DeskId != current.DeskId)
							{
								match.DeskId = current.DeskId;
								db.SeatingAssignments.Update(match);
							}
						}

						await db.SaveChangesAsync();
					});
				},
				userMessage: "Could not save the seating plan changes to the database.");

			if (!saved)
				return false;

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				foreach (var snap in tableSnapshots)
				{
					if (deskIdMap.TryGetValue((snap.RowIndex, snap.ColumnIndex, 0), out int leftId))
						snap.Unit.LeftSlot.DeskId = leftId;
					if (deskIdMap.TryGetValue((snap.RowIndex, snap.ColumnIndex, 1), out int rightId))
						snap.Unit.RightSlot.DeskId = rightId;
				}
			});

			return true;
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Database commit fault safeguard triggered: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while saving the seating plan.",
				details: ex.ToString(),
				title: "Save Failed");
			return false;
		}
	}

	#endregion
}
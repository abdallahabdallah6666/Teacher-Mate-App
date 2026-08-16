using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Services;
using TeacherCompanion.Models;
using Teacher_companion.Data;

namespace Teacher_companion.ViewModels;

// ==========================================
// LIGHTWEIGHT UI ROSTER WRAPPER
// ==========================================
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

// ==========================================
// INDIVIDUAL DESK SLOT PROPERTY MODEL
// ==========================================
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

// ==========================================
// PAIR DESK UNIT ARCHITECTURE CONTAINER
// ==========================================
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

// ==========================================
// MAIN SEATS PLAN INTERACTION MODULE
// ==========================================
public partial class SeatsPlanViewModel : ObservableObject
{
    private readonly IWindowService _windowService;
    private readonly AppDbContext _db;
    private readonly int _classroomId; // Class selection variable field tracker

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GridMaxHeight))]
    private int _rowCount = 3;

    [ObservableProperty] private int _columnCount = 5;
    [ObservableProperty] private string _currentAcademicYear = "2026-2027";

    // Visual Polish: Dynamically sets vertical wrap height bounds based on row count
    public int GridMaxHeight => RowCount * 116;

    public ObservableCollection<PupilRosterItem> PupilRoster { get; set; } = new();
    public ObservableCollection<DeskTableUnit> ClassroomGrid { get; set; } = new();

    [ObservableProperty] private PupilRosterItem? _selectedPupilForPlacement;
    [ObservableProperty] private bool _isActionPanelVisible;
    [ObservableProperty] private IndividualDeskSlot? _selectedSeatContext;

    public SeatsPlanViewModel(IWindowService windowService)
    {
        _windowService = windowService;
        _db = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

        // GLOBAL ROUTING INTEGRATION: Clean state tracking assignment
        _classroomId = App.ClassData?.SelectedClassroomId ?? 0;

        CalculateSystemAcademicYear();
        LoadInitialRosterData();
        RebuildClassroomGridMatrix();
        LoadSavedSeatingAssignments();
    }

    // PERSISTENCE SAFEGUARD: Automatically derives active academic cycle window dynamically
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

    [RelayCommand]
    public void HandleSeatClick(IndividualDeskSlot? targetSeat)
    {
        if (targetSeat == null) return;

        var selectedPupil = SelectedPupilForPlacement;
        if (selectedPupil != null && !selectedPupil.IsSeated)
        {
            if (targetSeat.IsOccupied) return;

            targetSeat.AssignedPupil = selectedPupil;
            selectedPupil.IsSeated = true;

            SelectedPupilForPlacement = null;
            ClearAlarmStates();

            SaveLayoutToDatabase();
        }
        else if (targetSeat.IsOccupied)
        {
            SelectedSeatContext = targetSeat;
            IsActionPanelVisible = true;
        }
    }

    [RelayCommand]
    public void AddParticipationCommand()
    {
        var seatContext = SelectedSeatContext;
        if (seatContext != null)
        {
            seatContext.ParticipationCount++;
        }
    }

    [RelayCommand]
    public void ToggleAbsenceCommand()
    {
        var seatContext = SelectedSeatContext;
        if (seatContext != null)
        {
            seatContext.IsAbsent = !seatContext.IsAbsent;
        }
    }

    [RelayCommand]
    public void FreeSeatCommand()
    {
        var seatContext = SelectedSeatContext;
        if (seatContext?.AssignedPupil != null)
        {
            seatContext.AssignedPupil.IsSeated = false;
            seatContext.AssignedPupil = null;
            seatContext.IsAbsent = false;
            seatContext.ParticipationCount = 0;

            CloseActionPanelCommand();
            SaveLayoutToDatabase();
        }
    }

    [RelayCommand]
    public void CloseActionPanelCommand()
    {
        IsActionPanelVisible = false;
        SelectedSeatContext = null;
    }

    [RelayCommand]
    public void AddRowCommand()
    {
        RowCount++;
        RebuildClassroomGridMatrix();
    }

    [RelayCommand]
    public void RemoveRowCommand()
    {
        if (RowCount > 1)
        {
            EvacuateRowIndexTarget(RowCount - 1);
            RowCount--;
            RebuildClassroomGridMatrix();
        }
    }

    [RelayCommand]
    public void AddColumnCommand()
    {
        ColumnCount++;
        RebuildClassroomGridMatrix();
    }

    [RelayCommand]
    public void RemoveColumnCommand()
    {
        if (ColumnCount > 1)
        {
            EvacuateColumnIndexTarget(ColumnCount - 1);
            ColumnCount--;
            RebuildClassroomGridMatrix();
        }
    }

    // VERTICAL FLOW: Columns process outside rows loop so items sort down vertically first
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
        var targetsated = ClassroomGrid.Where(u => u.RowIndex == rowIndex);
        foreach (var table in targetsated)
        {
            if (table.LeftSlot.AssignedPupil != null) table.LeftSlot.AssignedPupil.IsSeated = false;
            if (table.RightSlot.AssignedPupil != null) table.RightSlot.AssignedPupil.IsSeated = false;
        }
    }

    private void EvacuateColumnIndexTarget(int colIndex)
    {
        var targetsated = ClassroomGrid.Where(u => u.ColumnIndex == colIndex);
        foreach (var table in targetsated)
        {
            if (table.LeftSlot.AssignedPupil != null) table.LeftSlot.AssignedPupil.IsSeated = false;
            if (table.RightSlot.AssignedPupil != null) table.RightSlot.AssignedPupil.IsSeated = false;
        }
    }

    private void ClearAlarmStates()
    {
        foreach (var table in ClassroomGrid)
        {
            table.LeftSlot.IsAlarming = false;
            table.RightSlot.IsAlarming = false;
        }
    }

    private void LoadInitialRosterData()
    {
        PupilRoster.Clear();
        try
        {
            // Routing Query Sync: Fetches pupils assigned to the globally active room index
            var rawPupils = _db.Pupils
                .Where(p => p.ClassId == _classroomId)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToList();

            foreach (var p in rawPupils)
            {
                PupilRoster.Add(new PupilRosterItem(p));
            }
            if (PupilRoster.Any()) SelectedPupilForPlacement = PupilRoster[0];
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Roster context retrieval fault guard activated: {ex.Message}");
        }
    }

    private void LoadSavedSeatingAssignments()
    {
        try
        {
            var dbDesks = _db.ClassroomDesks
                .Where(d => d.ClassroomId == _classroomId)
                .ToList();

            if (!dbDesks.Any()) return;

            RowCount = dbDesks.Max(d => d.RowIndex) + 1;
            ColumnCount = dbDesks.Max(d => d.ColumnIndex) + 1;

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

            var savedAssignments = _db.SeatingAssignments
                .Where(s => s.AcademicYear == CurrentAcademicYear &&
                            _db.ClassroomDesks.Any(d => d.DeskId == s.DeskId && d.ClassroomId == _classroomId))
                .ToList();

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
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Layout recovery fault guard activated: {ex.Message}");
        }
    }

    private void SaveLayoutToDatabase()
    {
        try
        {
            var existingDbDesks = _db.ClassroomDesks
                .Where(d => d.ClassroomId == _classroomId)
                .ToList();

            var activeDeskIdsInUi = new HashSet<int>();

            foreach (var table in ClassroomGrid)
            {
                var dbLeft = existingDbDesks.FirstOrDefault(d => d.RowIndex == table.RowIndex && d.ColumnIndex == table.ColumnIndex && d.TableSide == 0);
                if (dbLeft == null)
                {
                    dbLeft = new ClassroomDesk { ClassroomId = _classroomId, RowIndex = table.RowIndex, ColumnIndex = table.ColumnIndex, TableSide = 0 };
                    _db.ClassroomDesks.Add(dbLeft);
                    _db.SaveChanges();
                }
                table.LeftSlot.DeskId = dbLeft.DeskId;
                activeDeskIdsInUi.Add(dbLeft.DeskId);

                var dbRight = existingDbDesks.FirstOrDefault(d => d.RowIndex == table.RowIndex && d.ColumnIndex == table.ColumnIndex && d.TableSide == 1);
                if (dbRight == null)
                {
                    dbRight = new ClassroomDesk { ClassroomId = _classroomId, RowIndex = table.RowIndex, ColumnIndex = table.ColumnIndex, TableSide = 1 };
                    _db.ClassroomDesks.Add(dbRight);
                    _db.SaveChanges();
                }
                table.RightSlot.DeskId = dbRight.DeskId;
                activeDeskIdsInUi.Add(dbRight.DeskId);
            }

            var redundantDesks = existingDbDesks.Where(d => !activeDeskIdsInUi.Contains(d.DeskId)).ToList();
            if (redundantDesks.Any()) _db.ClassroomDesks.RemoveRange(redundantDesks);

            var existingAssignments = _db.SeatingAssignments
                .Where(s => s.AcademicYear == CurrentAcademicYear &&
                            _db.ClassroomDesks.Any(d => d.DeskId == s.DeskId && d.ClassroomId == _classroomId))
                .ToList();

            var currentUiSlots = ClassroomGrid.SelectMany(t => new[] { t.LeftSlot, t.RightSlot }).Where(s => s.IsOccupied).ToList();

            foreach (var assignment in existingAssignments)
            {
                bool stillSeated = currentUiSlots.Any(s => s.AssignedPupil?.Pupil.Id == assignment.PupilId && s.DeskId == assignment.DeskId);
                if (!stillSeated) _db.SeatingAssignments.Remove(assignment);
            }

            foreach (var slot in currentUiSlots)
            {
                if (slot.AssignedPupil == null) continue;

                int pupilId = slot.AssignedPupil.Pupil.Id;
                var match = existingAssignments.FirstOrDefault(a => a.PupilId == pupilId);
                if (match == null)
                {
                    _db.SeatingAssignments.Add(new SeatingAssignment { PupilId = pupilId, DeskId = slot.DeskId, AcademicYear = CurrentAcademicYear });
                }
                else if (match.DeskId != slot.DeskId)
                {
                    match.DeskId = slot.DeskId;
                    _db.SeatingAssignments.Update(match);
                }
            }

            _db.SaveChanges();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database commit fault safeguard triggered: {ex.Message}");
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _windowService.OpenWindow<TeacherDeskViewModel>();
        _windowService.CloseCurrentWindow(this);
    }
}
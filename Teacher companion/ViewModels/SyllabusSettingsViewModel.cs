using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels;

public partial class SyllabusSettingsViewModel : ViewModelBase
{
    private readonly AppDbContext _dbContext;
    private readonly IWindowService? _windowService;
    private bool _isBusy = false;

    public event Action? RequestClose;

    [ObservableProperty]
    private string _selectedLevel = "3AP";

    public ObservableCollection<string> AvailableLevels { get; } = new() { "3AP", "4AP", "5AP" };

    [ObservableProperty]
    private ObservableCollection<SequenceModel> _sequences = new();

    [ObservableProperty]
    private string _statusMessage = "All changes are automatically saved on exit.";

    [ObservableProperty]
    private int _activeTabIndex = 0;

    // Main Constructor called by WindowService / DI
    public SyllabusSettingsViewModel(IWindowService windowService)
    {
        _windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
        _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");
        _ = LoadLevelDataAsync();
    }

    // Parameterless Constructor used by XAML / Avalonia
    public SyllabusSettingsViewModel()
    {
        _windowService = null;
        _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");
        _ = LoadLevelDataAsync();
    }

    // Tab Swapping
    partial void OnActiveTabIndexChanged(int value)
    {
        SelectedLevel = value switch
        {
            0 => "3AP",
            1 => "4AP",
            2 => "5AP",
            _ => "3AP"
        };

        _ = SwitchTabAndLoadAsync();
    }

    public async Task SwitchTabAndLoadAsync()
    {
        if (_isBusy) return;
        _isBusy = true;

        try
        {
            await SaveChangesAsync();
            await LoadLevelDataAsync();
        }
        finally
        {
            _isBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadLevelDataAsync()
    {
        var db = _dbContext ?? App.DbContext;
        if (db == null) return;

        try
        {
            var list = await db.Set<SequenceModel>()
                .Where(s => s.Level == SelectedLevel)
                .Include(s => s.Sections)
                    .ThenInclude(sec => sec.Sessions)
                .OrderBy(s => s.SequenceIndex)
                .ToListAsync();

            Sequences = new ObservableCollection<SequenceModel>(list);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading data: {ex.Message}";
        }
    }

    // --- Inline Dynamic Add Actions ---

    [RelayCommand]
    private void AddSequence()
    {
        var db = _dbContext ?? App.DbContext;
        var newSeq = new SequenceModel
        {
            Level = SelectedLevel,
            SequenceIndex = Sequences.Count,
            SequenceTitle = $"New Sequence {Sequences.Count + 1}"
        };
        Sequences.Add(newSeq);
        if (db != null) db.Set<SequenceModel>().Add(newSeq);
    }

    [RelayCommand]
    private void AddSection(SequenceModel parentSeq)
    {
        if (parentSeq == null) return;
        var db = _dbContext ?? App.DbContext;

        var newSec = new SectionModel
        {
            Sequence = parentSeq,
            SectionTitle = $"New Section {parentSeq.Sections.Count + 1}"
        };

        if (parentSeq.Id > 0)
        {
            newSec.SequenceModelId = parentSeq.Id;
        }

        parentSeq.Sections.Add(newSec);
        if (db != null) db.Set<SectionModel>().Add(newSec);
    }

    [RelayCommand]
    private void AddSession(SectionModel parentSec)
    {
        if (parentSec == null) return;
        var db = _dbContext ?? App.DbContext;

        var newSess = new SessionModel
        {
            Section = parentSec,
            SessionTypeName = "I listen & repeat",
            SectionTitle = parentSec.SectionTitle
        };

        if (parentSec.Id > 0)
        {
            newSess.SectionModelId = parentSec.Id;
        }

        parentSec.Sessions.Add(newSess);
        if (db != null) db.Set<SessionModel>().Add(newSess);
    }

    // --- Inline Delete Actions ---

    [RelayCommand]
    private void DeleteSequence(SequenceModel seq)
    {
        if (seq == null) return;
        var db = _dbContext ?? App.DbContext;

        Sequences.Remove(seq);
        if (db != null) db.Set<SequenceModel>().Remove(seq);
    }

    [RelayCommand]
    private void DeleteSection(SectionModel sec)
    {
        if (sec == null) return;
        var db = _dbContext ?? App.DbContext;

        sec.Sequence?.Sections.Remove(sec);
        if (db != null) db.Set<SectionModel>().Remove(sec);
    }

    [RelayCommand]
    private void DeleteSession(SessionModel sess)
    {
        if (sess == null) return;
        var db = _dbContext ?? App.DbContext;

        sess.Section?.Sessions.Remove(sess);
        if (db != null) db.Set<SessionModel>().Remove(sess);
    }

    // --- Ghost Save Engine ---

    public async Task SaveChangesAsync()
    {
        var db = _dbContext ?? App.DbContext;
        if (db == null) return;

        try
        {
            db.ChangeTracker.DetectChanges();
            await db.SaveChangesAsync();
            StatusMessage = "Auto-saved changes to database.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Auto-save failed: {ex.Message}";
        }
    }

    // --- Navigation Back ---

    [RelayCommand]
    private async Task GoBack()
    {
        await SaveChangesAsync();

        if (_windowService != null)
        {
            _windowService.OpenWindow<DataManagementSettingsViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        RequestClose?.Invoke();
    }
}
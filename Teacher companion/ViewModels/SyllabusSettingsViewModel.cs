using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels;

public partial class SyllabusSettingsViewModel : ViewModelBase
{
	#region Fields & Events

	private readonly AppDbContext _dbContext;
	private readonly IWindowService? _windowService;
	private readonly IErrorOverlayService _errorOverlayService;
	private readonly SemaphoreSlim _loadLock = new(1, 1);

	public event Action? RequestClose;

	#endregion

	#region Constructors

	public SyllabusSettingsViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		_dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");
		Dispatcher.UIThread.Post(async () => await LoadLevelDataAsync());
	}

	public SyllabusSettingsViewModel(IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = null;
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		_dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");
		Dispatcher.UIThread.Post(async () => await LoadLevelDataAsync());
	}

	#endregion

	#region Observable Properties

	[ObservableProperty]
	private string _selectedLevel = "3AP";

	public ObservableCollection<string> AvailableLevels { get; } = new() { "3AP", "4AP", "5AP" };

	[ObservableProperty]
	private ObservableCollection<SequenceModel> _sequences = new();

	[ObservableProperty]
	private string _statusMessage = "All changes are automatically saved on exit.";

	[ObservableProperty]
	private int _activeTabIndex = 0;

	#endregion

	#region Tab Navigation & Data Loading

	// Prevents property change feedback loop between ActiveTabIndex and SelectedLevel
	partial void OnActiveTabIndexChanged(int value)
	{
		var newLevel = value switch
		{
			0 => "3AP",
			1 => "4AP",
			2 => "5AP",
			_ => "3AP"
		};

		if (_selectedLevel != newLevel)
		{
			_selectedLevel = newLevel;
			OnPropertyChanged(nameof(SelectedLevel));
			_ = SwitchTabAndLoadAsync();
		}
	}

	public async Task SwitchTabAndLoadAsync()
	{
		await _loadLock.WaitAsync();
		try
		{
			await SaveChangesAsync();
			await LoadLevelDataAsync();
		}
		finally
		{
			_loadLock.Release();
		}
	}

	[RelayCommand]
	public async Task LoadLevelDataAsync()
	{
		var db = _dbContext ?? App.DbContext;
		if (db == null) return;

		string levelSnapshot = SelectedLevel;

		try
		{
			List<SequenceModel> list = new();

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					list = await RunDbAsync(async context =>
						await context.Set<SequenceModel>()
							.Where(s => s.Level == levelSnapshot)
							.Include(s => s.Sections)
								.ThenInclude(sec => sec.Sessions)
							.OrderBy(s => s.SequenceIndex)
							.ToListAsync());
				},
				userMessage: $"Could not load syllabus data for {levelSnapshot}.");

			if (!loaded)
				return;

			foreach (var seq in list)
			{
				seq.IsExpanded = true;
				foreach (var sec in seq.Sections)
				{
					sec.IsExpanded = true;
				}
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				Sequences = new ObservableCollection<SequenceModel>(list);
			});
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[SyllabusSettingsViewModel] LoadLevelDataAsync failed: {ex.Message}");
			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				StatusMessage = $"Error loading data: {ex.Message}";
			});
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while loading syllabus data.",
				details: ex.ToString(),
				title: "Syllabus Load Error");
		}
	}

	#endregion

	#region Commands - Add Operations

	[RelayCommand]
	private void AddSequence()
	{
		var db = _dbContext ?? App.DbContext;
		var newSeq = new SequenceModel
		{
			Level = SelectedLevel,
			SequenceIndex = Sequences.Count,
			SequenceTitle = $"New Sequence {Sequences.Count + 1}",
			IsExpanded = true
		};

		Sequences.Add(newSeq);
		if (db != null) db.Set<SequenceModel>().Add(newSeq);
	}

	[RelayCommand]
	private void AddSection(SequenceModel parentSeq)
	{
		if (parentSeq == null) return;

		parentSeq.IsExpanded = true;

		var newSec = new SectionModel
		{
			Sequence = parentSeq,
			SectionTitle = $"New Section {parentSeq.Sections.Count + 1}",
			IsExpanded = true
		};

		if (parentSeq.Id > 0)
		{
			newSec.SequenceModelId = parentSeq.Id;
		}

		// Adding to parentSeq.Sections automatically alerts EF Core tracking
		parentSeq.Sections.Add(newSec);
	}

	[RelayCommand]
	private void AddSession(SectionModel parentSec)
	{
		if (parentSec == null) return;

		parentSec.IsExpanded = true;
		if (parentSec.Sequence != null)
		{
			parentSec.Sequence.IsExpanded = true;
		}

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

		// Adding to parentSec.Sessions automatically alerts EF Core tracking
		parentSec.Sessions.Add(newSess);
	}

	#endregion

	#region Commands - Delete Operations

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

	#endregion

	#region Commands - Expand / Collapse Bulk Actions

	[RelayCommand]
	private void ExpandAll()
	{
		foreach (var seq in Sequences)
		{
			seq.IsExpanded = true;
			foreach (var sec in seq.Sections)
			{
				sec.IsExpanded = true;
			}
		}
	}

	[RelayCommand]
	private void CollapseAll()
	{
		foreach (var seq in Sequences)
		{
			seq.IsExpanded = false;
			foreach (var sec in seq.Sections)
			{
				sec.IsExpanded = false;
			}
		}
	}

	#endregion

	#region Database Persistence & Navigation

	public async Task SaveChangesAsync()
	{
		var db = _dbContext ?? App.DbContext;
		if (db == null) return;

		try
		{
			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					db.ChangeTracker.DetectChanges();
					await db.SaveChangesAsync();
				},
				userMessage: "Could not save syllabus changes to the database.");

			if (!saved)
				return;

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				StatusMessage = "Auto-saved changes to database.";
			});
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[SyllabusSettingsViewModel] SaveChangesAsync failed: {ex.Message}");
			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				StatusMessage = $"Auto-save failed: {ex.Message}";
			});
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while saving syllabus changes.",
				details: ex.ToString(),
				title: "Save Failed");
		}
	}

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

	// Call this from View OnClosing / Window Unloaded event if quitting directly
	public async Task OnViewClosingAsync()
	{
		await SaveChangesAsync();
	}

	#endregion
}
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

	private readonly IWindowService? _windowService;
	private readonly IErrorOverlayService _errorOverlayService;
	private readonly SemaphoreSlim _loadLock = new(1, 1);

	private readonly HashSet<int> _deletedSequenceIds = new();
	private readonly HashSet<int> _deletedSectionIds = new();
	private readonly HashSet<int> _deletedSessionIds = new();

	public event Action? RequestClose;

	#endregion

	#region Constructors

	public SyllabusSettingsViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		Dispatcher.UIThread.Post(async () => await LoadLevelDataAsync());
	}

	public SyllabusSettingsViewModel(IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = null;
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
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
		string levelSnapshot = SelectedLevel;

		try
		{
			List<SequenceModel> list = new();

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					list = await RunDbAsync(async context =>
						await context.Set<SequenceModel>()
							.AsNoTracking()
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
					foreach (var sess in sec.Sessions)
					{
						sess.Section = sec;
					}
				}
			}

			_deletedSequenceIds.Clear();
			_deletedSectionIds.Clear();
			_deletedSessionIds.Clear();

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
		var newSeq = new SequenceModel
		{
			Level = SelectedLevel,
			SequenceIndex = Sequences.Count,
			SequenceTitle = $"New Sequence {Sequences.Count + 1}",
			IsExpanded = true
		};

		Sequences.Add(newSeq);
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

		parentSec.Sessions.Add(newSess);
	}

	#endregion

	#region Commands - Delete Operations

	[RelayCommand]
	private void DeleteSequence(SequenceModel seq)
	{
		if (seq == null) return;

		if (seq.Id > 0)
		{
			_deletedSequenceIds.Add(seq.Id);
		}

		Sequences.Remove(seq);
	}

	[RelayCommand]
	private void DeleteSection(SectionModel sec)
	{
		if (sec == null) return;

		if (sec.Id > 0)
		{
			_deletedSectionIds.Add(sec.Id);
		}

		sec.Sequence?.Sections.Remove(sec);
	}

	[RelayCommand]
	private void DeleteSession(SessionModel sess)
	{
		if (sess == null) return;

		if (sess.Id > 0)
		{
			_deletedSessionIds.Add(sess.Id);
		}

		sess.Section?.Sessions.Remove(sess);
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
		string levelSnapshot = SelectedLevel;
		var sequencesSnapshot = Sequences.ToList();
		var deletedSequenceIds = _deletedSequenceIds.ToList();
		var deletedSectionIds = _deletedSectionIds.ToList();
		var deletedSessionIds = _deletedSessionIds.ToList();

		try
		{
			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async context =>
					{
						var seqSet = context.Set<SequenceModel>();
						var secSet = context.Set<SectionModel>();
						var sessSet = context.Set<SessionModel>();

						if (deletedSessionIds.Count > 0)
						{
							var sessionsToDelete = await sessSet
								.Where(s => deletedSessionIds.Contains(s.Id))
								.ToListAsync();
							if (sessionsToDelete.Count > 0)
								sessSet.RemoveRange(sessionsToDelete);
						}

						if (deletedSectionIds.Count > 0)
						{
							var sectionsToDelete = await secSet
								.Where(s => deletedSectionIds.Contains(s.Id))
								.ToListAsync();
							if (sectionsToDelete.Count > 0)
								secSet.RemoveRange(sectionsToDelete);
						}

						if (deletedSequenceIds.Count > 0)
						{
							var sequencesToDelete = await seqSet
								.Where(s => deletedSequenceIds.Contains(s.Id))
								.ToListAsync();
							if (sequencesToDelete.Count > 0)
								seqSet.RemoveRange(sequencesToDelete);
						}

						var existingSequences = await seqSet
							.Where(s => s.Level == levelSnapshot)
							.Include(s => s.Sections)
								.ThenInclude(sec => sec.Sessions)
							.ToListAsync();

						var existingById = existingSequences.ToDictionary(s => s.Id);

						for (int i = 0; i < sequencesSnapshot.Count; i++)
						{
							var seqSnap = sequencesSnapshot[i];

							if (seqSnap.Id > 0 && existingById.TryGetValue(seqSnap.Id, out var dbSeq))
							{
								dbSeq.Level = seqSnap.Level;
								dbSeq.SequenceIndex = i;
								dbSeq.SequenceTitle = seqSnap.SequenceTitle;
								dbSeq.IsExpanded = seqSnap.IsExpanded;

								SyncSections(dbSeq, seqSnap.Sections.ToList(), secSet, sessSet);
							}
							else
							{
								var newSeq = new SequenceModel
								{
									Level = string.IsNullOrWhiteSpace(seqSnap.Level) ? levelSnapshot : seqSnap.Level,
									SequenceIndex = i,
									SequenceTitle = seqSnap.SequenceTitle,
									IsExpanded = seqSnap.IsExpanded
								};

								foreach (var secSnap in seqSnap.Sections)
								{
									var newSec = new SectionModel
									{
										SectionTitle = secSnap.SectionTitle,
										IsExpanded = secSnap.IsExpanded
									};

									foreach (var sessSnap in secSnap.Sessions)
									{
										newSec.Sessions.Add(new SessionModel
										{
											SessionTypeName = sessSnap.SessionTypeName,
											SectionTitle = secSnap.SectionTitle
										});
									}

									newSeq.Sections.Add(newSec);
								}

								seqSet.Add(newSeq);
							}
						}

						await context.SaveChangesAsync();
					});
				},
				userMessage: "Could not save syllabus changes to the database.");

			if (!saved)
				return;

			_deletedSequenceIds.Clear();
			_deletedSectionIds.Clear();
			_deletedSessionIds.Clear();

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

	private static void SyncSections(
		SequenceModel dbSeq,
		List<SectionModel> snapSections,
		DbSet<SectionModel> secSet,
		DbSet<SessionModel> sessSet)
	{
		var existingSections = dbSeq.Sections.ToDictionary(s => s.Id);

		foreach (var secSnap in snapSections)
		{
			if (secSnap.Id > 0 && existingSections.TryGetValue(secSnap.Id, out var dbSec))
			{
				dbSec.SectionTitle = secSnap.SectionTitle;
				dbSec.IsExpanded = secSnap.IsExpanded;

				var existingSessions = dbSec.Sessions.ToDictionary(s => s.Id);
				foreach (var sessSnap in secSnap.Sessions)
				{
					if (sessSnap.Id > 0 && existingSessions.TryGetValue(sessSnap.Id, out var dbSess))
					{
						dbSess.SessionTypeName = sessSnap.SessionTypeName;
						dbSess.SectionTitle = secSnap.SectionTitle;
					}
					else
					{
						var newSess = new SessionModel
						{
							SessionTypeName = sessSnap.SessionTypeName,
							SectionTitle = secSnap.SectionTitle
						};
						dbSec.Sessions.Add(newSess);
						sessSet.Add(newSess);
					}
				}
			}
			else
			{
				var newSec = new SectionModel
				{
					SectionTitle = secSnap.SectionTitle,
					IsExpanded = secSnap.IsExpanded
				};

				foreach (var sessSnap in secSnap.Sessions)
				{
					newSec.Sessions.Add(new SessionModel
					{
						SessionTypeName = sessSnap.SessionTypeName,
						SectionTitle = secSnap.SectionTitle
					});
				}

				dbSeq.Sections.Add(newSec);
				secSet.Add(newSec);
			}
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
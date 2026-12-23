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

namespace Teacher_companion.ViewModels
{
	public partial class NotesPopupViewModel : ViewModelBase
	{
		private readonly IErrorOverlayService _errorOverlayService;

		[ObservableProperty]
		private bool _isShowingNotesList;

		[ObservableProperty]
		private ObservableCollection<NoteItem> _savedNotesList = new();

		[ObservableProperty]
		private string _currentNoteTitle = string.Empty;

		[ObservableProperty]
		private string _currentNoteContent = string.Empty;

		[ObservableProperty]
		private string _currentNoteDate = string.Empty;

		private NoteItem? _activeNote;
		private bool _isBusy = false; // Guard flag to prevent rapid click glitches

		public NotesPopupViewModel()
			: this(ErrorOverlayService.Instance)
		{
		}

		public NotesPopupViewModel(IErrorOverlayService? errorOverlayService)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
			Dispatcher.UIThread.Post(async () => await InitializeAsync());
		}

		private async Task InitializeAsync()
		{
			if (_isBusy) return;
			_isBusy = true;

			try
			{
				bool loadedList = await LoadNotesCoreAsync();
				if (!loadedList)
					return;

				NoteItem? latestNote = null;
				bool loadedLatest = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						latestNote = await RunDbAsync(async db =>
							await db.Notes.OrderByDescending(n => n.Id).FirstOrDefaultAsync());
					},
					userMessage: "Could not load your latest note from the database.");

				if (!loadedLatest)
					return;

				if (latestNote != null)
				{
					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						_activeNote = latestNote;
						CurrentNoteTitle = latestNote.NoteTitle;
						CurrentNoteContent = latestNote.NoteContent ?? string.Empty;
						CurrentNoteDate = latestNote.CreatedAt.ToString("yyyy-MM-dd HH:mm");
					});
				}
				else
				{
					await CreateNewNoteCoreAsync(savePrevious: false);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[NotesPopupViewModel] InitializeAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading notes.",
					details: ex.ToString(),
					title: "Notes Load Error");
			}
			finally
			{
				_isBusy = false;
			}
		}

		private async Task<bool> LoadNotesCoreAsync()
		{
			List<NoteItem> notes = new();

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					notes = await RunDbAsync(async db =>
						await db.Notes.OrderByDescending(n => n.Id).ToListAsync());
				},
				userMessage: "Could not load saved notes from the database.");

			if (!loaded)
				return false;

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				SavedNotesList = new ObservableCollection<NoteItem>(notes);
			});

			return true;
		}

		partial void OnCurrentNoteTitleChanged(string value)
		{
			if (!_isBusy)
			{
				_ = SaveActiveNoteAsync();
			}
		}

		partial void OnCurrentNoteContentChanged(string value)
		{
			if (!_isBusy)
			{
				_ = SaveActiveNoteAsync();
			}
		}

		[RelayCommand]
		private async Task ToggleNotesListAsync()
		{
			if (_isBusy) return;
			_isBusy = true;

			try
			{
				if (!await SaveActiveNoteCoreAsync())
					return;

				bool nextShowList = !IsShowingNotesList;
				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					IsShowingNotesList = nextShowList;
				});

				await LoadNotesCoreAsync();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[NotesPopupViewModel] ToggleNotesListAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not switch the notes view.",
					details: ex.ToString(),
					title: "Notes Error");
			}
			finally
			{
				_isBusy = false;
			}
		}

		[RelayCommand]
		private async Task CreateNewNoteAsync()
		{
			if (_isBusy) return;
			_isBusy = true;

			try
			{
				await CreateNewNoteCoreAsync(savePrevious: true);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[NotesPopupViewModel] CreateNewNoteAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not create a new note.",
					details: ex.ToString(),
					title: "Notes Error");
			}
			finally
			{
				_isBusy = false;
			}
		}

		private async Task CreateNewNoteCoreAsync(bool savePrevious)
		{
			if (savePrevious && !await SaveActiveNoteCoreAsync())
				return;

			DateTime now = DateTime.Now;
			var newNote = new NoteItem
			{
				NoteTitle = "New Note",
				NoteContent = string.Empty,
				CreatedAt = now
			};

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						db.Notes.Add(newNote);
						await db.SaveChangesAsync();
					});
				},
				userMessage: "Could not create a new note in the database.");

			if (!saved)
				return;

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				_activeNote = newNote;
				CurrentNoteTitle = newNote.NoteTitle;
				CurrentNoteContent = newNote.NoteContent;
				CurrentNoteDate = now.ToString("yyyy-MM-dd HH:mm");
				IsShowingNotesList = false;
			});

			await LoadNotesCoreAsync();
		}

		[RelayCommand]
		private async Task SelectNoteAsync(NoteItem? note)
		{
			if (note == null || _isBusy) return;
			_isBusy = true;

			try
			{
				if (!await SaveActiveNoteCoreAsync())
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					_activeNote = note;
					CurrentNoteTitle = note.NoteTitle;
					CurrentNoteContent = note.NoteContent ?? string.Empty;
					CurrentNoteDate = note.CreatedAt.ToString("yyyy-MM-dd HH:mm");
					IsShowingNotesList = false;
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[NotesPopupViewModel] SelectNoteAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not open the selected note.",
					details: ex.ToString(),
					title: "Notes Error");
			}
			finally
			{
				_isBusy = false;
			}
		}

		[RelayCommand]
		private async Task DeleteNoteAsync(NoteItem? note)
		{
			if (note == null || _isBusy) return;
			_isBusy = true;

			try
			{
				int targetId = note.Id;
				int remainingCount = 0;
				NoteItem? latestRemaining = null;
				NoteItem? replacementNote = null;

				bool deleted = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var existing = await db.Notes.FindAsync(targetId);
							if (existing != null)
							{
								db.Notes.Remove(existing);
								await db.SaveChangesAsync();
							}
						});

						remainingCount = await RunDbAsync(async db => await db.Notes.CountAsync());

						if (remainingCount == 0)
						{
							DateTime now = DateTime.Now;
							replacementNote = new NoteItem
							{
								NoteTitle = "New Note",
								NoteContent = string.Empty,
								CreatedAt = now
							};

							await RunDbAsync(async db =>
							{
								db.Notes.Add(replacementNote);
								await db.SaveChangesAsync();
							});
						}
						else if (_activeNote?.Id == targetId)
						{
							latestRemaining = await RunDbAsync(async db =>
								await db.Notes.OrderByDescending(n => n.Id).FirstOrDefaultAsync());
						}
					},
					userMessage: "Could not delete the note from the database.");

				if (!deleted)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (replacementNote != null)
					{
						_activeNote = replacementNote;
						CurrentNoteTitle = replacementNote.NoteTitle;
						CurrentNoteContent = replacementNote.NoteContent;
						CurrentNoteDate = replacementNote.CreatedAt.ToString("yyyy-MM-dd HH:mm");
						IsShowingNotesList = false;
					}
					else if (_activeNote?.Id == targetId)
					{
						_activeNote = latestRemaining;
						if (latestRemaining != null)
						{
							CurrentNoteTitle = latestRemaining.NoteTitle;
							CurrentNoteContent = latestRemaining.NoteContent ?? string.Empty;
							CurrentNoteDate = latestRemaining.CreatedAt.ToString("yyyy-MM-dd HH:mm");
						}
						IsShowingNotesList = false;
					}
				});

				await LoadNotesCoreAsync();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[NotesPopupViewModel] DeleteNoteAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while deleting the note.",
					details: ex.ToString(),
					title: "Delete Failed");
			}
			finally
			{
				_isBusy = false;
			}
		}

		public async Task SaveActiveNoteAsync()
		{
			if (_activeNote == null || _isBusy)
				return;

			_isBusy = true;
			try
			{
				await SaveActiveNoteCoreAsync();
			}
			finally
			{
				_isBusy = false;
			}
		}

		private async Task<bool> SaveActiveNoteCoreAsync()
		{
			if (_activeNote == null)
				return true;

			int noteId = _activeNote.Id;
			string titleToSave = string.IsNullOrWhiteSpace(CurrentNoteTitle) ? "Untitled" : CurrentNoteTitle;
			string contentToSave = CurrentNoteContent ?? string.Empty;

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						var existing = await db.Notes.FindAsync(noteId);
						if (existing != null)
						{
							existing.NoteTitle = titleToSave;
							existing.NoteContent = contentToSave;
							db.Notes.Update(existing);
							await db.SaveChangesAsync();
						}
					});
				},
				userMessage: "Could not save your note changes to the database.");

			if (!saved)
				return false;

			_activeNote.NoteTitle = titleToSave;
			_activeNote.NoteContent = contentToSave;
			return true;
		}
	}
}
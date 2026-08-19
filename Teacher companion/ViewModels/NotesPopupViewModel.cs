using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class NotesPopupViewModel : ViewModelBase
    {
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
        {
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            await LoadNotesAsync();

            _activeNote = await RunDbAsync(db => db.Notes.OrderByDescending(n => n.Id).FirstOrDefault());

            if (_activeNote != null)
            {
                _isBusy = true;
                CurrentNoteTitle = _activeNote.NoteTitle;
                CurrentNoteContent = _activeNote.NoteContent;
                CurrentNoteDate = _activeNote.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                _isBusy = false;
            }
            else
            {
                await CreateNewNoteAsync();
            }
        }

        private async Task LoadNotesAsync()
        {
            var notes = await RunDbAsync(db => db.Notes.OrderByDescending(n => n.Id).ToList());
            SavedNotesList = new ObservableCollection<NoteItem>(notes);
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
                await SaveActiveNoteAsync();
                IsShowingNotesList = !IsShowingNotesList;
                await LoadNotesAsync();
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
                await SaveActiveNoteAsync();

                // Explicitly clear content and set default title for new note
                CurrentNoteTitle = "New Note";
                CurrentNoteContent = string.Empty;
                CurrentNoteDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

                var newNote = new NoteItem
                {
                    NoteTitle = CurrentNoteTitle,
                    NoteContent = CurrentNoteContent,
                    CreatedAt = DateTime.Now
                };

                await RunDbAsync(db =>
                {
                    db.Notes.Add(newNote);
                    db.SaveChanges();
                });

                _activeNote = newNote;
                await LoadNotesAsync();
            }
            finally
            {
                _isBusy = false;
            }
        }

        [RelayCommand]
        private async Task SelectNoteAsync(NoteItem note)
        {
            if (note == null || _isBusy) return;
            _isBusy = true;

            try
            {
                await SaveActiveNoteAsync();
                _activeNote = note;

                _isBusy = true;
                CurrentNoteTitle = note.NoteTitle;
                CurrentNoteContent = note.NoteContent ?? string.Empty;
                CurrentNoteDate = note.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                _isBusy = false;

                IsShowingNotesList = false;
            }
            finally
            {
                _isBusy = false;
            }
        }

        [RelayCommand]
        private async Task DeleteNoteAsync(NoteItem note)
        {
            if (note == null || _isBusy) return;
            _isBusy = true;

            try
            {
                await RunDbAsync(db =>
                {
                    var existing = db.Notes.Find(note.Id);
                    if (existing != null)
                    {
                        db.Notes.Remove(existing);
                        db.SaveChanges();
                    }
                });

                var remainingCount = await RunDbAsync(db => db.Notes.Count());

                if (remainingCount == 0)
                {
                    // If no notes are left, create a brand new note and return to editor view
                    CurrentNoteTitle = "New Note";
                    CurrentNoteContent = string.Empty;
                    CurrentNoteDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

                    var newNote = new NoteItem
                    {
                        NoteTitle = CurrentNoteTitle,
                        NoteContent = CurrentNoteContent,
                        CreatedAt = DateTime.Now
                    };

                    await RunDbAsync(db =>
                    {
                        db.Notes.Add(newNote);
                        db.SaveChanges();
                    });

                    _activeNote = newNote;
                    IsShowingNotesList = false;
                }
                else
                {
                    if (_activeNote?.Id == note.Id)
                    {
                        _activeNote = null;
                        var latestRemaining = await RunDbAsync(db => db.Notes.OrderByDescending(n => n.Id).FirstOrDefault());
                        if (latestRemaining != null)
                        {
                            _activeNote = latestRemaining;
                            _isBusy = true;
                            CurrentNoteTitle = _activeNote.NoteTitle;
                            CurrentNoteContent = _activeNote.NoteContent ?? string.Empty;
                            CurrentNoteDate = _activeNote.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                            _isBusy = false;
                        }
                        IsShowingNotesList = false;
                    }
                }

                await LoadNotesAsync();
            }
            finally
            {
                _isBusy = false;
            }
        }

        public async Task SaveActiveNoteAsync()
        {
            if (_activeNote != null)
            {
                int noteId = _activeNote.Id;
                string titleToSave = string.IsNullOrWhiteSpace(CurrentNoteTitle) ? "Untitled" : CurrentNoteTitle;
                string contentToSave = CurrentNoteContent ?? string.Empty;

                _activeNote.NoteTitle = titleToSave;
                _activeNote.NoteContent = contentToSave;

                await RunDbAsync(db =>
                {
                    var existing = db.Notes.Find(noteId);
                    if (existing != null)
                    {
                        existing.NoteTitle = titleToSave;
                        existing.NoteContent = contentToSave;
                        db.Notes.Update(existing);
                        db.SaveChanges();
                    }
                });
            }
        }
    }
}
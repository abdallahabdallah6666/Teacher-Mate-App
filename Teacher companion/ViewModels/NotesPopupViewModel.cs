using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Teacher_companion.Data;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class NotesPopupViewModel : ViewModelBase
    {
        private readonly AppDbContext _db;

        [ObservableProperty]
        private string _noteText = string.Empty;

        [ObservableProperty]
        private string _statusText = string.Empty;

        [ObservableProperty]
        private bool _hasUnsavedChanges;

        public NotesPopupViewModel()
        {
            _db = App.DbContext;
            LoadSavedNote();
        }

        partial void OnNoteTextChanged(string value)
        {
            HasUnsavedChanges = true;
            StatusText = "Unsaved changes...";
        }

        private void LoadSavedNote()
        {
            // TODO: Load saved note content from database or local settings
            NoteText = string.Empty;
            HasUnsavedChanges = false;
            StatusText = "Ready";
        }

        [RelayCommand]
        private void SaveNote()
        {
            if (!HasUnsavedChanges) return;

            // TODO: Persist NoteText to App.DbContext

            HasUnsavedChanges = false;
            StatusText = $"Saved at {DateTime.Now:hh:mm tt}";
        }

        [RelayCommand]
        private void ClearNote()
        {
            NoteText = string.Empty;
            SaveNote();
            StatusText = "Cleared";
        }
    }
}
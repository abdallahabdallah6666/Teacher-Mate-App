using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class NotesPopupViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _noteText = string.Empty;

        [ObservableProperty]
        private string _statusText = string.Empty;

        [ObservableProperty]
        private bool _hasUnsavedChanges;

        public NotesPopupViewModel()
        {
            LoadSavedNote();
        }

        partial void OnNoteTextChanged(string value)
        {
            HasUnsavedChanges = true;
            StatusText = "Unsaved changes...";
        }

        private void LoadSavedNote()
        {
            // Load saved note content on initialization
            // Example fallback / initial state:
            NoteText = string.Empty;
            HasUnsavedChanges = false;
            StatusText = "Ready";
        }

        [RelayCommand]
        private void SaveNote()
        {
            if (!HasUnsavedChanges) return;

            // TODO: Persist NoteText to App.DbContext or local settings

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
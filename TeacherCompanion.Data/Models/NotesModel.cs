using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.ComponentModel.DataAnnotations;

namespace TeacherCompanion.Models
{
    public partial class NoteItem : ObservableObject
    {
        [Key]
        [ObservableProperty]
        private int _id;

        [ObservableProperty]
        private string _noteTitle = string.Empty;

        [ObservableProperty]
        private string _noteContent = string.Empty;

        [ObservableProperty]
        private DateTime _createdAt = DateTime.Now;
    }
}
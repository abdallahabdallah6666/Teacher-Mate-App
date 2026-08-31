using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace TeacherCompanion.Models
{
    public enum WorksheetLayoutMode
    {
        Portrait,
        Landscape
    }

    public partial class WorksheetModel : ObservableObject
    {
        [Key]
        public int Id { get; set; }

        // Foreign key linking to Session
        public int SessionModelId { get; set; }

        [ForeignKey(nameof(SessionModelId))]
        public virtual SessionModel? Session { get; set; }

        // Worksheet Identification Metadata
        [ObservableProperty]
        private string _worksheetTitle = "Worksheet Version 1";

        [ObservableProperty]
        private bool _isActiveWorksheet = false;

        [ObservableProperty]
        private WorksheetLayoutMode _layoutMode = WorksheetLayoutMode.Portrait;

        [ObservableProperty]
        private string _htmlContent = string.Empty;
    }
}
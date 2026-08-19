using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DocumentFormat.OpenXml.Office2013.Word;
using System;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Teacher_companion.Services.Pdf;
using TeacherCompanion.Models;
using TeacherCompanion.Models.Exam;

namespace Teacher_companion.ViewModels
{
    public partial class PDFCustomizerViewModel : ViewModelBase
    {
        private readonly AppDbContext _dbContext;
        private readonly PdfPrinterService _pdfService = new();

        [ObservableProperty]
        private string _documentText = string.Empty;

        [ObservableProperty]
        private TeachingCardModel? _activeCard;

        [ObservableProperty]
        private string _teacherName = string.Empty;

        [ObservableProperty]
        private string _schoolName = string.Empty;

        [ObservableProperty]
        private string _gradeLevel = string.Empty;

        [ObservableProperty]
        private string _sequenceTitle = string.Empty;

        [ObservableProperty]
        private string _sectionTitle = string.Empty;

        [ObservableProperty]
        private string _sessionTitle = string.Empty;

        public event EventHandler? RequestClose;

        public PDFCustomizerViewModel()
        {
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");
        }

        public void Initialize(
            TeachingCardModel card,
            string teacherName,
            string schoolName,
            string gradeLevel,
            string sequenceTitle,
            string sectionTitle,
            string sessionTitle)
        {
            ActiveCard = card;
            TeacherName = teacherName;
            SchoolName = schoolName;
            GradeLevel = gradeLevel;
            SequenceTitle = sequenceTitle;
            SectionTitle = sectionTitle;
            SessionTitle = sessionTitle;

            DocumentText = card?.HtmlContent ?? string.Empty;
        }

        [RelayCommand]
        private async Task SaveChangesAsync(string updatedHtmlContent)
        {
            if (ActiveCard == null) return;

            // Update the model with the rich-text editor HTML content
            ActiveCard.HtmlContent = updatedHtmlContent ?? string.Empty;

            // Save updates to database
            _dbContext.Set<TeachingCardModel>().Update(ActiveCard);
            await _dbContext.SaveChangesAsync();

            // Generate cached PDF silently
            _pdfService.GeneratePdfSilent(
                ActiveCard,
                TeacherName,
                SchoolName,
                GradeLevel,
                SequenceTitle,
                SectionTitle,
                SessionTitle
            );

            // Request the view/overlay to close
            RequestClose?.Invoke(this, EventArgs.Empty);
        }

        [RelayCommand]
        private void GoBack()
        {
            // Close view without saving modifications
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
    }
}
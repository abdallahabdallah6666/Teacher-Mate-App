using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using TeacherCompanion.Models;
using Teacher_companion.Services.Pdf;

namespace Teacher_companion;

public partial class PDFCustomizer : UserControl
{
    private string _editorContent = string.Empty;
    private readonly TeachingCardModel _card;
    private readonly string _teacherName;
    private readonly string _schoolName;
    private readonly string _gradeLevel;
    private readonly string _sequenceTitle;
    private readonly string _sectionTitle;
    private readonly string _sessionTitle;

    // Parameterless constructor with default values initialized inside
    public PDFCustomizer()
    {
        InitializeComponent();

        _teacherName = "Teacher Name";
        _schoolName = "Primary School";
        _gradeLevel = "3rd Year Primary";
        _sequenceTitle = "Sequence 1";
        _sectionTitle = "I listen and discover";
        _sessionTitle = "Session 1";

        _card = new TeachingCardModel
        {
            Domains = "Oral / Written",
            TargetCompetence = "Interact orally, interpret oral/written messages, and produce short written texts.",
            SessionObjective = "Be able to name and identify key vocabulary items.",
            SubsidiaryObjective = "Listen, repeat, and recognize target words.",
            AnticipatedProblems = "Pronunciation difficulties with specific sounds.",
            Solutions = "Drill repetition, choral response, and peer practice.",
            Materials = "Flashcards, Audio playback, Board",
            IntellectualCompetency = "Can process visual and auditory information.",
            MethodologicalCompetency = "Can work in pairs and adopt learning strategies.",
            CommunicativeCompetency = "Can use simple language to interact with peers.",
            PersonalSocialCompetency = "Shows self-reliance and active participation.",
            WarmerTiming = "05 min",
            WarmerActivities = "Greeting and quick warm-up chant or routine.",
            WarmerInteraction = "T-L / L-L",
            InstallTiming = "25 min",
            InstallActivities = "Introduce new target vocabulary using flashcards and audio prompts.",
            InstallInteraction = "T-L",
            AssessmentTiming = "15 min",
            AssessmentActivities = "Mini-game or check-up activity to reinforce learning.",
            AssessmentInteraction = "L-L"
        };

        LoadEditor();
    }

    private void LoadEditor()
    {
        string editorPath = Path.Combine(
            AppContext.BaseDirectory,
            "Assets",
            "editor.html");

        if (!File.Exists(editorPath))
            return;

        EditorWebView.Source = new Uri(editorPath);
    }

    private async void EditorWebView_NavigationCompleted(
        object? sender,
        WebViewNavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
            return;

        // Convert the teaching card template to HTML and load it into TinyMCE
        string htmlContent = TeachingCardPdfDocument.ConvertCardToHtml(
            _card,
            _teacherName,
            _schoolName,
            _gradeLevel,
            _sequenceTitle,
            _sectionTitle,
            _sessionTitle);

        await SetEditorContent(htmlContent);
    }

    private void EditorWebView_WebMessageReceived(
        object? sender,
        WebMessageReceivedEventArgs e)
    {
        _editorContent = e.Body;
    }

    private async Task SetEditorContent(string html)
    {
        string json = JsonSerializer.Serialize(html);

        await EditorWebView.InvokeScript(
            $"setContent({json})");
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        // Add your back/cancel navigation logic here
    }

    private async void GeneratePdf_Click(object? sender, RoutedEventArgs e)
    {
        // Pull latest HTML content from the editor
        await EditorWebView.InvokeScript("getContent();");

        string html = _editorContent;

        // Instantiate the TeachingCardPdfDocument ready for PDF export
        var pdfDoc = new TeachingCardPdfDocument(
            _card,
            _teacherName,
            _schoolName,
            _gradeLevel,
            _sequenceTitle,
            _sectionTitle,
            _sessionTitle);

        // TODO: Pass pdfDoc to your QuestPDF rendering pipeline
    }
}
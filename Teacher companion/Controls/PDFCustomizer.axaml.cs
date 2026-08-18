using Avalonia;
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

    // Card and Metadata dynamic fields
    private TeachingCardModel? _card;
    private string _teacherName = "Teacher Name";
    private string _schoolName = "Primary School";
    private string _gradeLevel = "3rd Year Primary";
    private string _sequenceTitle = "Sequence 1";
    private string _sectionTitle = "I listen and discover";
    private string _sessionTitle = "Session 1";

    public PDFCustomizer()
    {
        InitializeComponent();
        LoadEditor();
    }

    /// <summary>
    /// Handles Avalonia property changes to toggles native HWND web view visibility and hit-testing,
    /// preventing the native overlay from capturing touch and mouse input when hidden.
    /// </summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsVisibleProperty)
        {
            bool isVisible = change.GetNewValue<bool>();

            if (EditorWebView != null)
            {
                EditorWebView.IsVisible = isVisible;
                EditorWebView.IsHitTestVisible = isVisible;
            }

            // Sync/refresh content automatically when becoming visible
            if (isVisible)
            {
                _ = RefreshEditorContent();
            }
        }
    }

    /// <summary>
    /// Call this method from your main window/view model to load a real TeachingCardModel and metadata.
    /// </summary>
    public void InitializeData(
        TeachingCardModel card,
        string teacherName,
        string schoolName,
        string gradeLevel,
        string sequenceTitle,
        string sectionTitle,
        string sessionTitle)
    {
        _card = card;
        _teacherName = teacherName;
        _schoolName = schoolName;
        _gradeLevel = gradeLevel;
        _sequenceTitle = sequenceTitle;
        _sectionTitle = sectionTitle;
        _sessionTitle = sessionTitle;

        // If WebView finished loading before data was passed, populate it immediately
        _ = RefreshEditorContent();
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

        await RefreshEditorContent();
    }

    private async Task RefreshEditorContent()
    {
        // Guard against execution when the control or web view is hidden
        if (!IsVisible || EditorWebView == null)
            return;

        // Fallback default card if initialized without parameters
        _card ??= CreateDefaultCard();

        // Convert the teaching card template to HTML using your service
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
        // Null-coalescing check to prevent warnings and null refs
        _editorContent = e.Body ?? string.Empty;
    }

    private async Task SetEditorContent(string html)
    {
        if (!IsVisible || EditorWebView == null)
            return;

        string json = JsonSerializer.Serialize(html);

        await EditorWebView.InvokeScript(
            $"setContent({json})");
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        // Hide overlay container or request back navigation
        if (Parent is ContentControl parentControl)
        {
            parentControl.IsVisible = false;
        }
        else
        {
            IsVisible = false;
        }
    }

    private async void GeneratePdf_Click(object? sender, RoutedEventArgs e)
    {
        if (EditorWebView != null && IsVisible)
        {
            // Pull latest HTML content from the editor
            await EditorWebView.InvokeScript("getContent();");
        }

        string html = _editorContent;

        if (_card != null)
        {
            // Instantiate the TeachingCardPdfDocument ready for PDF export
            var pdfDoc = new TeachingCardPdfDocument(
                _card,
                _teacherName,
                _schoolName,
                _gradeLevel,
                _sequenceTitle,
                _sectionTitle,
                _sessionTitle);

            // TODO: Execute your QuestPDF export pipeline or save logic here
        }

        // Close overlay after save
        Cancel_Click(sender, e);
    }

    private static TeachingCardModel CreateDefaultCard()
    {
        return new TeachingCardModel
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
    }
}
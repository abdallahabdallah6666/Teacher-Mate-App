using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using TeacherCompanion.Models;
using Teacher_companion.ViewModels;

namespace Teacher_companion;

public partial class PDFCustomizer : UserControl
{
    private string _editorContent = string.Empty;

    // Helper property to easily fetch the typed ViewModel context
    private PDFCustomizerViewModel? ViewModel => DataContext as PDFCustomizerViewModel;

    public PDFCustomizer()
    {
        InitializeComponent();
        LoadEditor();
    }

    /// <summary>
    /// Initializes or updates the customizer with the target card and metadata,
    /// instantiating a ViewModel context if one is not already assigned.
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
        if (DataContext is not PDFCustomizerViewModel vm)
        {
            vm = new PDFCustomizerViewModel();
            DataContext = vm;
        }

        vm.Initialize(
            card,
            teacherName,
            schoolName,
            gradeLevel,
            sequenceTitle,
            sectionTitle,
            sessionTitle
        );

        _ = RefreshEditorContent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (ViewModel != null)
        {
            // Subscribe to ViewModel closure requests
            ViewModel.RequestClose += (s, args) => CloseCustomizer();

            // If card/document text is already set, update the editor view
            _ = RefreshEditorContent();
        }
    }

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

            if (isVisible)
            {
                _ = RefreshEditorContent();
            }
        }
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
        if (!IsVisible || EditorWebView == null || ViewModel?.ActiveCard == null)
            return;

        string htmlContent = ViewModel.ActiveCard.HtmlContent ?? string.Empty;

        await SetEditorContent(htmlContent);
    }

    private void EditorWebView_WebMessageReceived(
        object? sender,
        WebMessageReceivedEventArgs e)
    {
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
        if (ViewModel != null)
        {
            ViewModel.GoBackCommand.Execute(null);
        }
        else
        {
            CloseCustomizer();
        }
    }

    // ============================================================
    // SAVE + GENERATE PDF
    // ============================================================

    private async void GeneratePdf_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (EditorWebView != null && IsVisible)
            {
                // Ask TinyMCE for the latest HTML content.
                await EditorWebView.InvokeScript("getContent();");
            }

            // Give WebMessageReceived time to receive the HTML.
            await Task.Delay(50);

            if (ViewModel != null)
            {
                // 1. Save the latest HTML/content to the database.
                await ViewModel.SaveChangesCommand.ExecuteAsync(_editorContent);

                // 2. Generate the PDF directly from the NativeWebView.
                await PrintEditorToPdfAsync();
            }
            else
            {
                CloseCustomizer();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while saving/generating PDF: {ex}");
        }
    }

    // ============================================================
    // NATIVE WEBVIEW → PDF
    // ============================================================

    private async Task PrintEditorToPdfAsync()
    {
        if (EditorWebView == null)
            return;

        // Create the PDF stream from the current WebView page.
        await using var pdfStream =
            await EditorWebView.PrintToPdfStreamAsync();

        // Save location:
        // Documents/Teacher Companion/Teaching Cards
        string documentsFolder =
            Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments);

        string pdfFolder = Path.Combine(
            documentsFolder,
            "Teacher Companion",
            "Teaching Cards");

        Directory.CreateDirectory(pdfFolder);

        // Generate a filename.
        string fileName = "TeachingCard_" +
                          DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                          ".pdf";

        string filePath = Path.Combine(
            pdfFolder,
            fileName);

        // Write the PDF stream to disk.
        await using var fileStream =
            File.Create(filePath);

        await pdfStream.CopyToAsync(fileStream);

        Console.WriteLine($"PDF created successfully: {filePath}");
    }

    private void CloseCustomizer()
    {
        if (Parent is ContentControl parentControl)
        {
            parentControl.IsVisible = false;
        }
        else
        {
            IsVisible = false;
        }
    }
}
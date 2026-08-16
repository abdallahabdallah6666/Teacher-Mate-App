using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace Teacher_companion;

public partial class PDFCustomizer : UserControl
{
    private string _editorContent = string.Empty;

    public PDFCustomizer()
    {
        InitializeComponent();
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

        // TinyMCE is now loaded.
        await Task.CompletedTask;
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
        // Cancel logic
    }

    private void GeneratePdf_Click(object? sender, RoutedEventArgs e)
    {
        string html = _editorContent;

        // Generate PDF using html
    }
}
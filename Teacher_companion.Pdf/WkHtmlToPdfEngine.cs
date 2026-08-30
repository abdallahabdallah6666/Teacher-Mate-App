using System.Diagnostics;

namespace Teacher_companion.Pdf;

public sealed class WkHtmlToPdfEngine
{
    private readonly PdfEngineOptions _options;

    public WkHtmlToPdfEngine(PdfEngineOptions options)
    {
        _options = options;
    }

    public async Task ConvertAsync(
        string htmlFilePath,
        string outputPdfPath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(htmlFilePath))
        {
            throw new FileNotFoundException(
                "HTML file was not found.",
                htmlFilePath);
        }

        string executablePath = GetExecutablePath();

        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException(
                "wkhtmltopdf was not found.",
                executablePath);
        }

        string? outputDirectory =
            Path.GetDirectoryName(outputPdfPath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = Path.GetDirectoryName(executablePath)!,

            UseShellExecute = false,
            CreateNoWindow = true,

            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        startInfo.ArgumentList.Add("--encoding");
        startInfo.ArgumentList.Add(_options.Encoding);

        startInfo.ArgumentList.Add("--page-size");
        startInfo.ArgumentList.Add(_options.PageSize);

        startInfo.ArgumentList.Add("--margin-top");
        startInfo.ArgumentList.Add(_options.MarginTop.ToString());

        startInfo.ArgumentList.Add("--margin-right");
        startInfo.ArgumentList.Add(_options.MarginRight.ToString());

        startInfo.ArgumentList.Add("--margin-bottom");
        startInfo.ArgumentList.Add(_options.MarginBottom.ToString());

        startInfo.ArgumentList.Add("--margin-left");
        startInfo.ArgumentList.Add(_options.MarginLeft.ToString());

        startInfo.ArgumentList.Add(htmlFilePath);
        startInfo.ArgumentList.Add(outputPdfPath);

        using var process = new Process
        {
            StartInfo = startInfo
        };

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to start wkhtmltopdf.\n\n" +
                $"Executable:\n{executablePath}\n\n" +
                $"Working directory:\n{startInfo.WorkingDirectory}\n\n" +
                $"Error:\n{ex.Message}",
                ex);
        }

        Task<string> outputTask =
            process.StandardOutput.ReadToEndAsync();

        Task<string> errorTask =
            process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync(cancellationToken);

        string output = await outputTask;
        string error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"wkhtmltopdf failed.\n\n" +
                $"Exit code: {process.ExitCode}\n\n" +
                $"Output:\n{output}\n\n" +
                $"Error:\n{error}");
        }

        if (!File.Exists(outputPdfPath))
        {
            throw new InvalidOperationException(
                "wkhtmltopdf exited successfully, " +
                "but the PDF was not created.");
        }
    }

    private static string GetExecutablePath()
    {
        if (OperatingSystem.IsWindows())
        {
            string architecture =
                Environment.Is64BitOperatingSystem
                    ? "win-x64"
                    : "win-x86";

            return Path.Combine(
                AppContext.BaseDirectory,
                architecture,
                "wkhtmltopdf.exe");
        }

        if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(
                AppContext.BaseDirectory,
                "osx-x64",
                "wkhtmltopdf");
        }

        throw new PlatformNotSupportedException(
            "Teacher Companion supports Windows and macOS only.");
    }
}
namespace Teacher_companion.Pdf;

public sealed class PdfEngineOptions
{
    public string PageSize { get; set; } = "A4";

    public int MarginTop { get; set; } = 0;

    public int MarginRight { get; set; } = 0;

    public int MarginBottom { get; set; } = 0;

    public int MarginLeft { get; set; } = 0;

    public string Encoding { get; set; } = "utf-8";
}
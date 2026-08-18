using Avalonia.Media.Imaging;
using PDFiumCore;
using QuestPDF.Fluent;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.IO;

namespace Teacher_companion.Services.Pdf;

public static class PdfRasterizerService
{
    private static bool _fpdfInitialized = false;

    private static void EnsureInitialized()
    {
        if (!_fpdfInitialized)
        {
            try
            {
                fpdfview.FPDF_InitLibrary();
                _fpdfInitialized = true;
            }
            catch
            {
                // Already initialized
            }
        }
    }

    /// <summary>
    /// Renders all pages of a QuestPDF document into Avalonia Bitmaps using your exact PDFiumCore + SkiaSharp pattern.
    /// </summary>
    public static List<Bitmap> RenderPdfPages(TeachingCardPdfDocument pdfDoc, double zoomFactor = 1.5)
    {
        EnsureInitialized();
        var pageBitmaps = new List<Bitmap>();
        string? tempPdfPath = null;

        try
        {
            // 1. Generate PDF bytes from QuestPDF document
            byte[] pdfBytes = pdfDoc.GeneratePdf();

            // 2. Write to a temporary file for PDFium to load safely
            tempPdfPath = Path.Combine(Path.GetTempPath(), $"teaching_card_{Guid.NewGuid()}.pdf");
            File.WriteAllBytes(tempPdfPath, pdfBytes);

            // 3. Load document via PDFiumCore
            var pdfDocument = fpdfview.FPDF_LoadDocument(tempPdfPath, null);
            if (pdfDocument == null)
                return pageBitmaps;

            int totalPages = fpdfview.FPDF_GetPageCount(pdfDocument);

            // 4. Loop and render every page
            for (int i = 0; i < totalPages; i++)
            {
                var page = fpdfview.FPDF_LoadPage(pdfDocument, i);
                if (page == null) continue;

                double width = fpdfview.FPDF_GetPageWidth(page);
                double height = fpdfview.FPDF_GetPageHeight(page);

                // Match your zoom and high-DPI scaling factor
                int renderWidth = (int)(width * 2 * zoomFactor);
                int renderHeight = (int)(height * 2 * zoomFactor);

                using var bitmap = new SKBitmap(new SKImageInfo(renderWidth, renderHeight, SKColorType.Bgra8888, SKAlphaType.Premul));

                var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(renderWidth, renderHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);
                if (fpdfBitmap != null)
                {
                    fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, renderWidth, renderHeight, 0xFFFFFFFF);

                    fpdfview.FPDF_RenderPageBitmap(
                        fpdfBitmap,
                        page,
                        0, 0,
                        renderWidth, renderHeight,
                        0,
                        4);

                    fpdfview.FPDFBitmapDestroy(fpdfBitmap);
                }

                fpdfview.FPDF_ClosePage(page);

                // Encode to Avalonia Bitmap stream
                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                using var stream = data.AsStream();

                pageBitmaps.Add(new Bitmap(stream));
            }

            fpdfview.FPDF_CloseDocument(pdfDocument);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to render teaching card PDF preview pages: {ex.Message}");
        }
        finally
        {
            // Clean up temporary file
            if (!string.IsNullOrEmpty(tempPdfPath) && File.Exists(tempPdfPath))
            {
                try { File.Delete(tempPdfPath); } catch { }
            }
        }

        return pageBitmaps;
    }
}
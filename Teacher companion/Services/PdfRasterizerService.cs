using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PDFiumCore;
using System;
using System.Collections.Generic;
using System.IO;

namespace Teacher_companion.Services.Pdf;

public static class PdfRasterizerService
{
    private static bool _fpdfInitialized = false;
    private static readonly object _initLock = new();

    private static void EnsureInitialized()
    {
        if (!_fpdfInitialized)
        {
            lock (_initLock)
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
                        // Already initialized or failure handling
                    }
                }
            }
        }
    }

    /// <summary>
    /// Accepts a generated PDF file path and renders all pages directly into Avalonia Bitmaps.
    /// </summary>
    public static List<Bitmap> RenderPdfFromFile(string pdfFilePath, double zoomFactor = 1.5)
    {
        EnsureInitialized();
        var pageBitmaps = new List<Bitmap>();

        if (string.IsNullOrEmpty(pdfFilePath) || !File.Exists(pdfFilePath))
            return pageBitmaps;

        FpdfDocumentT? pdfDocument = null;

        try
        {
            pdfDocument = fpdfview.FPDF_LoadDocument(pdfFilePath, null);
            if (pdfDocument == null)
                return pageBitmaps;

            int totalPages = fpdfview.FPDF_GetPageCount(pdfDocument);

            for (int i = 0; i < totalPages; i++)
            {
                var page = fpdfview.FPDF_LoadPage(pdfDocument, i);
                if (page == null) continue;

                try
                {
                    double width = fpdfview.FPDF_GetPageWidth(page);
                    double height = fpdfview.FPDF_GetPageHeight(page);

                    int renderWidth = (int)(width * 2 * zoomFactor);
                    int renderHeight = (int)(height * 2 * zoomFactor);

                    // Create Avalonia WriteableBitmap directly
                    var avaloniaBitmap = new WriteableBitmap(
                        new PixelSize(renderWidth, renderHeight),
                        new Vector(96, 96),
                        PixelFormat.Bgra8888,
                        AlphaFormat.Premul);

                    // Lock pixel buffer and render PDFium output straight into Avalonia memory
                    using (var fb = avaloniaBitmap.Lock())
                    {
                        var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(
                            renderWidth,
                            renderHeight,
                            4,
                            fb.Address,
                            fb.RowBytes);

                        if (fpdfBitmap != null)
                        {
                            try
                            {
                                // White background
                                fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, renderWidth, renderHeight, 0xFFFFFFFF);

                                // Render PDF page
                                fpdfview.FPDF_RenderPageBitmap(
                                    fpdfBitmap,
                                    page,
                                    0, 0,
                                    renderWidth, renderHeight,
                                    0,
                                    4); // FPDF_LCD_TEXT flag enabled for crisp text
                            }
                            finally
                            {
                                fpdfview.FPDFBitmapDestroy(fpdfBitmap);
                            }
                        }
                    }

                    pageBitmaps.Add(avaloniaBitmap);
                }
                finally
                {
                    fpdfview.FPDF_ClosePage(page);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PdfRasterizerService] Failed to rasterize PDF preview: {ex.Message}");
        }
        finally
        {
            if (pdfDocument != null)
            {
                try { fpdfview.FPDF_CloseDocument(pdfDocument); } catch { }
            }
        }

        return pageBitmaps;
    }
}
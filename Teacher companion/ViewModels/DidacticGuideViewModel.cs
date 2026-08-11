using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PDFiumCore;
using SkiaSharp;
using System;
using System.IO;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class DidacticGuideViewModel : ObservableObject
    {
        private readonly IWindowService _windowService;
        private FpdfDocumentT? _pdfDocument;
        private byte[]? _pdfBytes;
        private string? _tempPdfPath;

        [ObservableProperty]
        private int _currentPage = 1;

        [ObservableProperty]
        private int _totalPages = 1;

        [ObservableProperty]
        private Bitmap? _currentPageBitmap;

        [ObservableProperty]
        private bool _isLoading = true;

        [ObservableProperty]
        private double _zoomFactor = 1.0;

        public DidacticGuideViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            try
            {
                fpdfview.FPDF_InitLibrary();
            }
            catch
            {
                // Already initialized or platform-handled
            }

            // Get the grade from App.ClassData and map it to the correct file
            string selectedGrade = App.ClassData.SelectedGrade ?? "Grade 3";
            string pdfFileName = GetPdfFilenameForGrade(selectedGrade);

            LoadPdfFromFile(pdfFileName);
        }

        private string GetPdfFilenameForGrade(string grade)
        {
            // Clean/parse the grade string (e.g., "Grade 3", "Grade 4", "Grade 5")
            if (grade.Contains("5"))
            {
                // File for 5th Grade (3rd year primary English guide)
                return "guide_5ap.pdf";
            }
            else
            {
                // File shared for 3rd and 4th Grades (1st & 2nd year primary English guide)
                return "guide_3_4ap.pdf";
            }
        }

        private void LoadPdfFromFile(string fileName)
        {
            IsLoading = true;
            try
            {
                string filePath = Path.Combine(AppContext.BaseDirectory, "Assets", "PDFs", fileName);

                if (File.Exists(filePath))
                {
                    _pdfBytes = File.ReadAllBytes(filePath);

                    _tempPdfPath = Path.Combine(Path.GetTempPath(), $"guide_{Guid.NewGuid()}.pdf");
                    File.WriteAllBytes(_tempPdfPath, _pdfBytes);

                    _pdfDocument = fpdfview.FPDF_LoadDocument(_tempPdfPath, null);
                    if (_pdfDocument != null)
                    {
                        TotalPages = fpdfview.FPDF_GetPageCount(_pdfDocument);
                        RenderPage(CurrentPage);
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"PDF file not found at path: {filePath}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load PDF file: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void RenderPage(int pageNumber)
        {
            if (_pdfDocument == null || pageNumber < 1 || pageNumber > TotalPages) return;

            try
            {
                int pageIndex = pageNumber - 1;
                var page = fpdfview.FPDF_LoadPage(_pdfDocument, pageIndex);
                if (page == null) return;

                double width = fpdfview.FPDF_GetPageWidth(page);
                double height = fpdfview.FPDF_GetPageHeight(page);

                int renderWidth = (int)(width * 2);
                int renderHeight = (int)(height * 2);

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

                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                using var stream = data.AsStream();

                CurrentPageBitmap = new Bitmap(stream);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to render page {pageNumber}: {ex.Message}");
            }
        }

        partial void OnCurrentPageChanged(int value)
        {
            RenderPage(value);
        }

        [RelayCommand]
        private void PreviousPage()
        {
            if (CurrentPage > 1) CurrentPage--;
        }

        [RelayCommand]
        private void NextPage()
        {
            if (CurrentPage < TotalPages) CurrentPage++;
        }

        [RelayCommand]
        private void ZoomIn()
        {
            if (ZoomFactor < 3.0) ZoomFactor += 0.25;
        }

        [RelayCommand]
        private void ZoomOut()
        {
            if (ZoomFactor > 0.5) ZoomFactor -= 0.25;
        }

        [RelayCommand]
        private void ResetZoom()
        {
            ZoomFactor = 1.0;
        }

        [RelayCommand]
        private void ExportPdf()
        {
            if (_pdfBytes == null) return;

            try
            {
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string filePath = Path.Combine(desktopPath, "DidacticGuide.pdf");
                File.WriteAllBytes(filePath, _pdfBytes);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to export PDF: {ex.Message}");
            }
        }

        [RelayCommand]
        private void Print()
        {
            if (_pdfBytes == null) return;

            try
            {
                string tempPath = Path.Combine(Path.GetTempPath(), "DidacticGuide_Print.pdf");
                File.WriteAllBytes(tempPath, _pdfBytes);

                var psi = new System.Diagnostics.ProcessStartInfo(tempPath)
                {
                    UseShellExecute = true,
                    Verb = "print"
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to print PDF: {ex.Message}");
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }
    }
}
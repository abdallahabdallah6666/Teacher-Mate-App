using System;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PDFiumCore;
using SkiaSharp;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class DidacticGuideViewModel : ViewModelBase
    {
        #region Private Fields

        private readonly IWindowService _windowService;
        private FpdfDocumentT? _pdfDocument;
        private byte[]? _pdfBytes;
        private string? _tempPdfPath;

        #endregion

        #region Observable Properties

        private int _currentPage = 1;
        public int CurrentPage
        {
            get => _currentPage;
            set
            {
                int clampedValue = TotalPages > 0 ? Math.Clamp(value, 1, TotalPages) : 1;
                if (SetProperty(ref _currentPage, clampedValue))
                {
                    RenderPage(clampedValue);
                }
            }
        }

        [ObservableProperty]
        private int _totalPages = 1;

        [ObservableProperty]
        private Bitmap? _currentPageBitmap;

        [ObservableProperty]
        private bool _isLoading = true;

        [ObservableProperty]
        private double _zoomFactor = 1.0;

        [ObservableProperty]
        private bool _isPrintDialogOpen;

        #endregion

        #region Constructor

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

            string selectedGrade = App.ClassData.SelectedGrade ?? "Grade 3";
            string pdfFileName = GetPdfFilenameForGrade(selectedGrade);

            LoadPdfFromFile(pdfFileName);
        }

        #endregion

        #region PDF Loading & Rendering Logic

        private string GetPdfFilenameForGrade(string grade)
        {
            if (grade.Contains("5"))
            {
                return "guide_5ap.pdf";
            }
            else
            {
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

                int renderWidth = (int)(width * 2 * ZoomFactor);
                int renderHeight = (int)(height * 2 * ZoomFactor);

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

        partial void OnZoomFactorChanged(double value)
        {
            RenderPage(CurrentPage);
        }

        #endregion

        #region Navigation Commands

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
        private void GoBack()
        {
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        #endregion

        #region Zoom Commands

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

        #endregion

        #region Export & Print Commands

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
        private void OpenPrintDialog()
        {
            IsPrintDialogOpen = true;
        }

        [RelayCommand]
        private void ClosePrintDialog()
        {
            IsPrintDialogOpen = false;
        }

        [RelayCommand]
        private void PrintFullFile()
        {
            IsPrintDialogOpen = false;
            if (_pdfBytes == null) return;

            try
            {
                string tempPath = Path.Combine(Path.GetTempPath(), "DidacticGuide_FullPrint.pdf");
                File.WriteAllBytes(tempPath, _pdfBytes);

                ExecutePrint(tempPath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to print full PDF: {ex.Message}");
            }
        }

        [RelayCommand]
        private void PrintCurrentPage()
        {
            IsPrintDialogOpen = false;
            if (_pdfDocument == null) return;

            try
            {
                int pageIndex = CurrentPage - 1;
                var page = fpdfview.FPDF_LoadPage(_pdfDocument, pageIndex);
                if (page == null) return;

                double width = fpdfview.FPDF_GetPageWidth(page);
                double height = fpdfview.FPDF_GetPageHeight(page);

                // Render at high-resolution (~300 DPI) for crisp printing
                int printWidth = (int)(width * 4.166);
                int printHeight = (int)(height * 4.166);

                using var bitmap = new SKBitmap(new SKImageInfo(printWidth, printHeight, SKColorType.Bgra8888, SKAlphaType.Premul));
                var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(printWidth, printHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);

                if (fpdfBitmap != null)
                {
                    fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, printWidth, printHeight, 0xFFFFFFFF);
                    fpdfview.FPDF_RenderPageBitmap(fpdfBitmap, page, 0, 0, printWidth, printHeight, 0, 4);
                    fpdfview.FPDFBitmapDestroy(fpdfBitmap);
                }

                fpdfview.FPDF_ClosePage(page);

                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);

                string tempImagePath = Path.Combine(Path.GetTempPath(), $"DidacticGuide_Page_{CurrentPage}.png");
                using (var stream = File.Create(tempImagePath))
                {
                    data.SaveTo(stream);
                }

                ExecutePrint(tempImagePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to print current page: {ex.Message}");
            }
        }

        /// <summary>
        /// Handles cross-platform print dispatch for PDF and Image files.
        /// </summary>
        private void ExecutePrint(string filePath)
        {
            if (!File.Exists(filePath)) return;

            try
            {
                if (OperatingSystem.IsWindows())
                {
                    // Windows native print handler (opens system print dialog/spooler)
                    var psi = new System.Diagnostics.ProcessStartInfo(filePath)
                    {
                        UseShellExecute = true,
                        Verb = "print"
                    };
                    System.Diagnostics.Process.Start(psi);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    // macOS CUPS print queue execution
                    var psi = new System.Diagnostics.ProcessStartInfo("lpr", $"\"{filePath}\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    System.Diagnostics.Process.Start(psi);
                }
                else if (OperatingSystem.IsLinux())
                {
                    // Linux CUPS print queue execution
                    var psi = new System.Diagnostics.ProcessStartInfo("lpr", $"\"{filePath}\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    System.Diagnostics.Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to execute print command for platform: {ex.Message}");
            }
        }

        #endregion
    }
}
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PDFiumCore;
using SkiaSharp;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
    public partial class SchoolTextBooksViewModel : ObservableObject, IDisposable
    {
        #region Private Fields

        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;

        private FpdfDocumentT? _pdfDocument;
        private byte[]? _pdfBytes;
        private string? _tempPdfPath;
        private bool _disposed;

        #endregion

        #region Observable Properties

        [ObservableProperty]
        private ObservableCollection<SchoolBookModel> _booksList = new();

        [ObservableProperty]
        private SchoolBookModel? _selectedBook;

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

        [ObservableProperty]
        private bool _isPrintDialogOpen;

        public Action? PageChangedCallback { get; set; }

        #endregion

        #region Constructor

        public SchoolTextBooksViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

            try
            {
                fpdfview.FPDF_InitLibrary();
            }
            catch
            {
                // Already initialized or platform-handled
            }

            LoadBooks();
        }

        #endregion

        #region Book Library & Database Operations

        private void LoadBooks()
        {
            string selectedGrade = App.ClassData?.SelectedGrade ?? string.Empty;

            var allBooks = _dbContext.SchoolBooks.ToList();

            // Filter books to match the active grade level
            var filtered = allBooks.Where(b =>
            {
                if (selectedGrade.Contains("3") && (b.GradeLevel?.Contains("3") == true || b.GradeLevel == "3AP")) return true;
                if (selectedGrade.Contains("4") && (b.GradeLevel?.Contains("4") == true || b.GradeLevel == "4AP")) return true;
                if (selectedGrade.Contains("5") && (b.GradeLevel?.Contains("5") == true || b.GradeLevel == "5AP")) return true;

                // Fallback if grade level is unassigned
                if (string.IsNullOrEmpty(b.GradeLevel)) return true;

                return false;
            }).ToList();

            // Fallback to all books if filter returns empty
            if (!filtered.Any())
            {
                filtered = allBooks;
            }

            BooksList = new ObservableCollection<SchoolBookModel>(filtered);
            if (BooksList.Count > 0)
            {
                SelectedBook = BooksList[0];
            }
            else
            {
                IsLoading = false;
            }
        }

        partial void OnSelectedBookChanged(SchoolBookModel? value)
        {
            if (value != null)
            {
                LoadPdfForBook(value);
            }
        }

        [RelayCommand]
        private async Task ImportBook()
        {
            try
            {
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    Avalonia.Controls.Window? mainWindow = null;

                    if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
                    {
                        mainWindow = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
                    }

                    if (mainWindow?.StorageProvider is not { } storageProvider)
                    {
                        System.Diagnostics.Debug.WriteLine("StorageProvider could not be found.");
                        return;
                    }

                    mainWindow.Activate();

                    var files = await storageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
                    {
                        Title = "Import School Textbook",
                        AllowMultiple = false,
                        FileTypeFilter = new[]
                        {
                            new Avalonia.Platform.Storage.FilePickerFileType("PDF Files")
                            {
                                Patterns = new[] { "*.pdf" }
                            }
                        }
                    });

                    if (files != null && files.Count > 0)
                    {
                        var file = files[0];
                        string sourcePath = file.Path.LocalPath;
                        string fileName = file.Name;
                        string bookTitle = Path.GetFileNameWithoutExtension(fileName);

                        string booksDir = Path.Combine(AppContext.BaseDirectory, "Assets", "ImportedBooks");
                        Directory.CreateDirectory(booksDir);

                        string destPath = Path.Combine(booksDir, fileName);

                        if (!File.Exists(destPath))
                        {
                            File.Copy(sourcePath, destPath, true);
                        }

                        string selectedGrade = App.ClassData?.SelectedGrade ?? "Grade 3";
                        string gradeTag = "3AP";
                        if (selectedGrade.Contains("5"))
                            gradeTag = "5AP";
                        else if (selectedGrade.Contains("4"))
                            gradeTag = "4AP";

                        var newBook = new SchoolBookModel
                        {
                            Title = bookTitle,
                            FilePath = Path.Combine("Assets", "ImportedBooks", fileName),
                            IsBundled = false,
                            GradeLevel = gradeTag
                        };

                        _dbContext.SchoolBooks.Add(newBook);
                        _dbContext.SaveChanges();

                        LoadBooks();
                        SelectedBook = BooksList.FirstOrDefault(b => b.FilePath == newBook.FilePath) ?? BooksList.LastOrDefault();
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to import book: {ex.Message}");
            }
        }

        [RelayCommand]
        private void DeleteBook()
        {
            if (SelectedBook == null) return;

            try
            {
                if (SelectedBook.IsBundled)
                {
                    System.Diagnostics.Debug.WriteLine("Cannot delete bundled default books.");
                    return;
                }

                CloseCurrentPdfDocument();

                _dbContext.SchoolBooks.Remove(SelectedBook);
                _dbContext.SaveChanges();

                if (!string.IsNullOrEmpty(SelectedBook.FilePath))
                {
                    string fullPath = SelectedBook.FilePath;
                    if (!Path.IsPathRooted(fullPath))
                        fullPath = Path.Combine(AppContext.BaseDirectory, fullPath);

                    if (File.Exists(fullPath))
                    {
                        File.Delete(fullPath);
                    }
                }

                LoadBooks();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to delete book: {ex.Message}");
            }
        }

        #endregion

        #region PDF Loading & Rendering Logic

        private void LoadPdfForBook(SchoolBookModel book)
        {
            IsLoading = true;
            try
            {
                CloseCurrentPdfDocument();

                _pdfBytes = null;
                string targetPath = book.FilePath;

                if (!string.IsNullOrEmpty(targetPath))
                {
                    if (!Path.IsPathRooted(targetPath))
                    {
                        targetPath = Path.Combine(AppContext.BaseDirectory, targetPath);
                    }

                    if (File.Exists(targetPath))
                    {
                        _pdfBytes = File.ReadAllBytes(targetPath);
                    }
                }

                System.Diagnostics.Debug.WriteLine($"Loading Book: '{book.Title}' | Resolved Path: '{targetPath}' | Found: {_pdfBytes != null}");

                if (_pdfBytes != null)
                {
                    _tempPdfPath = Path.Combine(Path.GetTempPath(), $"schoolbook_{Guid.NewGuid()}.pdf");
                    File.WriteAllBytes(_tempPdfPath, _pdfBytes);

                    _pdfDocument = fpdfview.FPDF_LoadDocument(_tempPdfPath, null);
                    if (_pdfDocument != null)
                    {
                        TotalPages = fpdfview.FPDF_GetPageCount(_pdfDocument);
                        CurrentPage = 1;
                        RenderPage(CurrentPage);
                    }
                }
                else
                {
                    CurrentPageBitmap = null;
                    TotalPages = 1;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load book PDF: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void CloseCurrentPdfDocument()
        {
            if (_pdfDocument != null)
            {
                try
                {
                    fpdfview.FPDF_CloseDocument(_pdfDocument);
                }
                catch { }
                _pdfDocument = null;
            }

            if (!string.IsNullOrEmpty(_tempPdfPath) && File.Exists(_tempPdfPath))
            {
                try
                {
                    File.Delete(_tempPdfPath);
                }
                catch { }
                _tempPdfPath = null;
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

        partial void OnCurrentPageChanged(int value)
        {
            // Clamp lower bound
            if (value < 1)
            {
                CurrentPage = 1;
                return;
            }

            // Clamp upper bound
            if (value > TotalPages && TotalPages > 0)
            {
                CurrentPage = TotalPages;
                return;
            }

            RenderPage(value);
            PageChangedCallback?.Invoke();
        }

        partial void OnZoomFactorChanged(double value)
        {
            RenderPage(CurrentPage);
        }

        #endregion

        #region Navigation & Zoom Commands

        [RelayCommand]
        private void PreviousPage()
        {
            if (CurrentPage > 1) CurrentPage--;
        }

        [RelayCommand]
        private void NextPage()
        {
            if (CurrentPage < TotalPages) CurrentPage--;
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
        private void GoBack()
        {
            Dispose();
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        #endregion

        #region Export & Print Operations

        [RelayCommand]
        private void ExportPdf()
        {
            if (_pdfBytes == null) return;

            try
            {
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string filePath = Path.Combine(desktopPath, $"{SelectedBook?.Title ?? "SchoolBook"}.pdf");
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
                string tempPath = Path.Combine(Path.GetTempPath(), "SchoolBook_FullPrint.pdf");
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

                // High-resolution (~300 DPI) print rendering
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

                string tempImagePath = Path.Combine(Path.GetTempPath(), $"SchoolBook_Page_{CurrentPage}.png");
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
        /// Cross-platform print launcher for Windows, macOS, and Linux.
        /// </summary>
        private void ExecutePrint(string filePath)
        {
            if (!File.Exists(filePath)) return;

            try
            {
                if (OperatingSystem.IsWindows())
                {
                    var psi = new System.Diagnostics.ProcessStartInfo(filePath)
                    {
                        UseShellExecute = true,
                        Verb = "print"
                    };
                    System.Diagnostics.Process.Start(psi);
                }
                else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
                {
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
                System.Diagnostics.Debug.WriteLine($"Failed to execute print command: {ex.Message}");
            }
        }

        #endregion

        #region Cleanup & Disposal

        public void Dispose()
        {
            if (!_disposed)
            {
                CloseCurrentPdfDocument();
                _disposed = true;
            }
        }

        #endregion
    }
}
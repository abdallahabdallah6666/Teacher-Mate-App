using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using PDFiumCore;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class SchoolTextBooksViewModel : ObservableObject, IDisposable
	{
		#region Private Fields

		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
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

		public SchoolTextBooksViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
			_dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

			try
			{
				fpdfview.FPDF_InitLibrary();
			}
			catch
			{
				// Already initialized or platform-handled
			}

			Dispatcher.UIThread.Post(async () => await LoadBooksAsync());
		}

		#endregion

		#region Book Library & Database Operations

		private async Task LoadBooksAsync(string? preferredFilePath = null)
		{
			await Dispatcher.UIThread.InvokeAsync(() => IsLoading = true);

			try
			{
				string selectedGrade = App.ClassData?.SelectedGrade ?? string.Empty;
				List<SchoolBookModel> allBooks = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						using var db = new AppDbContext();
						allBooks = await db.SchoolBooks
							.AsNoTracking()
							.ToListAsync();
					},
					userMessage: "Could not load school textbooks from the database.");

				if (!loaded)
				{
					await Dispatcher.UIThread.InvokeAsync(() => IsLoading = false);
					return;
				}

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

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					BooksList = new ObservableCollection<SchoolBookModel>(filtered);

					if (BooksList.Count > 0)
					{
						var targetBook = !string.IsNullOrWhiteSpace(preferredFilePath)
							? BooksList.FirstOrDefault(b => b.FilePath == preferredFilePath) ?? BooksList.LastOrDefault()
							: BooksList[0];

						if (ReferenceEquals(SelectedBook, targetBook) && targetBook != null)
						{
							LoadPdfForBook(targetBook);
						}
						else
						{
							SelectedBook = targetBook;
						}
					}
					else
					{
						SelectedBook = null;
						CloseCurrentPdfDocument();
						CurrentPageBitmap = null;
						TotalPages = 1;
						IsLoading = false;
					}
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load books: {ex.Message}");
				await Dispatcher.UIThread.InvokeAsync(() => IsLoading = false);
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading textbooks.",
					details: ex.ToString(),
					title: "Library Load Error");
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
		private async Task ImportBookAsync()
		{
			try
			{
				Window? mainWindow = null;

				if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
				{
					mainWindow = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
				}

				if (mainWindow?.StorageProvider is not { } storageProvider)
				{
					Debug.WriteLine("StorageProvider could not be found.");
					_errorOverlayService.ShowNotice(
						"Could not open the file picker because no active window was found.",
						title: "Import Notice");
					return;
				}

				await Dispatcher.UIThread.InvokeAsync(() => mainWindow.Activate());

				var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
				{
					Title = "Import School Textbook",
					AllowMultiple = false,
					FileTypeFilter = new[]
					{
						new FilePickerFileType("PDF Files")
						{
							Patterns = new[] { "*.pdf" }
						}
					}
				});

				if (files == null || files.Count == 0)
					return;

				var file = files[0];
				string sourcePath = file.Path.LocalPath;
				string fileName = file.Name;
				string bookTitle = Path.GetFileNameWithoutExtension(fileName);

				if (!File.Exists(sourcePath))
				{
					_errorOverlayService.ShowNotice(
						"The selected PDF file could not be found on disk.",
						title: "Import Notice");
					return;
				}

				// --- INTEGRATED PATH SERVICE ---
				// Get the safe internal path for books managed by PathService
				string destPath = App.PathService.GetInternalAssetPath(AssetCategory.Book, fileName);

				string? destDir = Path.GetDirectoryName(destPath);
				if (!string.IsNullOrEmpty(destDir))
				{
					Directory.CreateDirectory(destDir);
				}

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
					FilePath = destPath, // Store the full managed path
					IsBundled = false,
					GradeLevel = gradeTag
				};

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						using var db = new AppDbContext();
						await db.SchoolBooks.AddAsync(newBook);
						await db.SaveChangesAsync();
					},
					userMessage: "Could not save the imported textbook to the database.");

				if (!saved)
					return;

				await LoadBooksAsync(preferredFilePath: newBook.FilePath);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to import book: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not import the selected textbook.",
					details: ex.ToString(),
					title: "Import Failed");
			}
		}

		[RelayCommand]
		private async Task DeleteBookAsync()
		{
			if (SelectedBook == null) return;

			if (SelectedBook.IsBundled)
			{
				Debug.WriteLine("Cannot delete bundled default books.");
				_errorOverlayService.ShowNotice(
					"Bundled default textbooks cannot be deleted.",
					title: "Delete Notice");
				return;
			}

			try
			{
				int bookId = SelectedBook.Id;
				string? bookFilePath = SelectedBook.FilePath;

				await Dispatcher.UIThread.InvokeAsync(CloseCurrentPdfDocument);

				bool deleted = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						using var db = new AppDbContext();
						var entity = await db.SchoolBooks.FirstOrDefaultAsync(b => b.Id == bookId);
						if (entity != null)
						{
							db.SchoolBooks.Remove(entity);
							await db.SaveChangesAsync();
						}
					},
					userMessage: "Could not delete the textbook from the database.");

				if (!deleted)
				{
					if (SelectedBook != null)
					{
						LoadPdfForBook(SelectedBook);
					}
					return;
				}

				if (!string.IsNullOrEmpty(bookFilePath))
				{
					try
					{
						string fullPath = bookFilePath;
						if (!Path.IsPathRooted(fullPath))
							fullPath = Path.Combine(AppContext.BaseDirectory, fullPath);

						if (File.Exists(fullPath))
						{
							File.Delete(fullPath);
						}
					}
					catch (Exception fileEx)
					{
						Debug.WriteLine($"Failed to delete textbook file on disk: {fileEx.Message}");
						_errorOverlayService.ShowNotice(
							"Removed the textbook from the library, but could not delete its file on disk.",
							details: fileEx.Message,
							title: "File Cleanup Notice");
					}
				}

				await LoadBooksAsync();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to delete book: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while deleting the textbook.",
					details: ex.ToString(),
					title: "Delete Failed");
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
					// If it's not a rooted path, check inside AppContext.BaseDirectory or PathService internal directories
					if (!Path.IsPathRooted(targetPath))
					{
						targetPath = Path.Combine(AppContext.BaseDirectory, targetPath);
					}

					// Fallback check if file doesn't exist at legacy base path
					if (!File.Exists(targetPath) && !string.IsNullOrEmpty(book.FilePath))
					{
						string fileName = Path.GetFileName(book.FilePath);
						string managedAssetPath = App.PathService.GetInternalAssetPath(AssetCategory.Book, fileName);
						if (File.Exists(managedAssetPath))
						{
							targetPath = managedAssetPath;
						}
					}

					if (File.Exists(targetPath))
					{
						_pdfBytes = File.ReadAllBytes(targetPath);
					}
				}

				Debug.WriteLine($"Loading Book: '{book.Title}' | Resolved Path: '{targetPath}' | Found: {_pdfBytes != null}");

				if (_pdfBytes != null)
				{
					_tempPdfPath = App.PathService.GetTempFilePath("pdf");
					File.WriteAllBytes(_tempPdfPath, _pdfBytes);

					_pdfDocument = fpdfview.FPDF_LoadDocument(_tempPdfPath, null);
					if (_pdfDocument is not null)
					{
						TotalPages = fpdfview.FPDF_GetPageCount(_pdfDocument);
						CurrentPage = 1;
						RenderPage(CurrentPage);
					}
					else
					{
						CurrentPageBitmap = null;
						TotalPages = 1;
						_errorOverlayService.ShowNotice(
							$"Could not open '{book.Title}' as a PDF document.",
							title: "PDF Load Error");
					}
				}
				else
				{
					CurrentPageBitmap = null;
					TotalPages = 1;
					_errorOverlayService.ShowNotice(
						$"The PDF file for '{book.Title}' could not be found on disk.",
						title: "Missing Textbook File");
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load book PDF: {ex.Message}");
				CurrentPageBitmap = null;
				TotalPages = 1;
				_errorOverlayService.ShowNotice(
					$"Could not load '{book.Title}'.",
					details: ex.ToString(),
					title: "PDF Load Error");
			}
			finally
			{
				IsLoading = false;
			}
		}

		private void CloseCurrentPdfDocument()
		{
			if (_pdfDocument is not null)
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
			if (_pdfDocument is null || pageNumber < 1 || pageNumber > TotalPages) return;

			try
			{
				int pageIndex = pageNumber - 1;
				var page = fpdfview.FPDF_LoadPage(_pdfDocument, pageIndex);
				if (page is null) return;

				double width = fpdfview.FPDF_GetPageWidth(page);
				double height = fpdfview.FPDF_GetPageHeight(page);

				int renderWidth = (int)(width * 2 * ZoomFactor);
				int renderHeight = (int)(height * 2 * ZoomFactor);

				using var bitmap = new SKBitmap(new SKImageInfo(renderWidth, renderHeight, SKColorType.Bgra8888, SKAlphaType.Premul));

				var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(renderWidth, renderHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);
				if (fpdfBitmap is not null)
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
				Debug.WriteLine($"Failed to render page {pageNumber}: {ex.Message}");
				_errorOverlayService.ShowNotice(
					$"Could not render page {pageNumber}.",
					details: ex.ToString(),
					title: "PDF Render Error");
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
			if (_pdfBytes == null)
			{
				_errorOverlayService.ShowNotice(
					"No loaded PDF textbook is available to export.",
					title: "Export Notice");
				return;
			}

			try
			{
				string bookTitle = SelectedBook?.Title ?? "SchoolBook";

				// Use PathService to get user documents export path
				string destinationPath = App.PathService.GetUserExportPath(ExportCategory.Book, bookTitle, "pdf");

				string? targetDir = Path.GetDirectoryName(destinationPath);
				if (!string.IsNullOrEmpty(targetDir))
				{
					Directory.CreateDirectory(targetDir);
				}

				File.WriteAllBytes(destinationPath, _pdfBytes);

				// Open folder location
				if (!string.IsNullOrEmpty(targetDir))
				{
					var psi = new ProcessStartInfo
					{
						FileName = targetDir,
						UseShellExecute = true,
						Verb = "open"
					};
					Process.Start(psi);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to export PDF: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not export the PDF textbook.",
					details: ex.ToString(),
					title: "Export Failed");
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
			if (_pdfBytes == null)
			{
				_errorOverlayService.ShowNotice(
					"No loaded PDF textbook is available to print.",
					title: "Print Notice");
				return;
			}

			try
			{
				string tempPath = App.PathService.GetTempFilePath("pdf");
				File.WriteAllBytes(tempPath, _pdfBytes);

				ExecutePrint(tempPath);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to print full PDF: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not prepare the textbook for printing.",
					details: ex.ToString(),
					title: "Print Error");
			}
		}

		[RelayCommand]
		private void PrintCurrentPage()
		{
			IsPrintDialogOpen = false;
			if (_pdfDocument is null)
			{
				_errorOverlayService.ShowNotice(
					"No loaded PDF document is available to print.",
					title: "Print Notice");
				return;
			}

			try
			{
				int pageIndex = CurrentPage - 1;
				var page = fpdfview.FPDF_LoadPage(_pdfDocument, pageIndex);
				if (page is null) return;

				double width = fpdfview.FPDF_GetPageWidth(page);
				double height = fpdfview.FPDF_GetPageHeight(page);

				// High-resolution (~300 DPI) print rendering
				int printWidth = (int)(width * 4.166);
				int printHeight = (int)(height * 4.166);

				using var bitmap = new SKBitmap(new SKImageInfo(printWidth, printHeight, SKColorType.Bgra8888, SKAlphaType.Premul));
				var fpdfBitmap = fpdfview.FPDFBitmapCreateEx(printWidth, printHeight, 4, bitmap.GetPixels(), bitmap.RowBytes);

				if (fpdfBitmap is not null)
				{
					fpdfview.FPDFBitmapFillRect(fpdfBitmap, 0, 0, printWidth, printHeight, 0xFFFFFFFF);
					fpdfview.FPDF_RenderPageBitmap(fpdfBitmap, page, 0, 0, printWidth, printHeight, 0, 4);
					fpdfview.FPDFBitmapDestroy(fpdfBitmap);
				}

				fpdfview.FPDF_ClosePage(page);

				using var image = SKImage.FromBitmap(bitmap);
				using var data = image.Encode(SKEncodedImageFormat.Png, 100);

				string tempImagePath = App.PathService.GetTempFilePath("png");
				using (var stream = File.Create(tempImagePath))
				{
					data.SaveTo(stream);
				}

				ExecutePrint(tempImagePath);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to print current page: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not render the current page for printing.",
					details: ex.ToString(),
					title: "Print Error");
			}
		}

		/// <summary>
		/// Cross-platform print launcher for Windows, macOS, and Linux.
		/// </summary>
		private void ExecutePrint(string filePath)
		{
			if (!File.Exists(filePath))
			{
				_errorOverlayService.ShowNotice(
					"The generated print file could not be found on disk.",
					title: "Print Notice");
				return;
			}

			try
			{
				if (OperatingSystem.IsWindows())
				{
					var psi = new ProcessStartInfo(filePath)
					{
						UseShellExecute = true,
						Verb = "print"
					};
					Process.Start(psi);
				}
				else if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
				{
					var psi = new ProcessStartInfo("lpr", $"\"{filePath}\"")
					{
						UseShellExecute = false,
						CreateNoWindow = true
					};
					Process.Start(psi);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to execute print command: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not launch the system print command.",
					details: ex.ToString(),
					title: "Print Error");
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
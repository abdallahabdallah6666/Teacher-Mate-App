using System;
using System.Diagnostics;
using System.IO;

namespace Teacher_companion.Services
{
	public enum ExportCategory
	{
		Exam,
		Worksheet,
		TeachingCard,
		Media,
		Report,
		Backup,
		Book // Added Book to ExportCategory
	}

	public enum AssetCategory
	{
		Resource,
		Gallery,
		Book,
		Exam,
		Worksheet,
		TeachingCard
	}

	public interface IPathService
	{
		// --- Internal App Folders (%LocalApplicationData%) ---
		string AppDataDir { get; }
		string DatabaseFilePath { get; }
		string LicenseFilePath { get; }
		string TempDir { get; }
		string ResourcesDir { get; }
		string GalleryDir { get; }
		string BooksDir { get; }
		string AutoBackupDir { get; }
		string TeachingCardsCacheDir { get; }
		string ExamsCacheDir { get; }
		string WorksheetsCacheDir { get; }

		// --- User-Facing Folders (%Documents%) ---
		string UserDocumentsRoot { get; }
		string ExamsExportDir { get; }
		string WorksheetsExportDir { get; }
		string TeachingCardsExportDir { get; }
		string MediaExportDir { get; }
		string ReportsExportDir { get; }
		string ManualBackupsDir { get; }
		string BooksExportDir { get; } // Added Books Export Directory property

		// --- Core Methods ---
		void InitializeStorage();
		string GetTempFilePath(string extension);
		string GetUserExportPath(ExportCategory category, string fileName, string extension);
		string GetInternalAssetPath(AssetCategory category, string originalFileName);

		// --- Caching Methods for Silent Background Exports ---
		string CacheTeachingCard(int id, string title, string extension);
		string CacheExam(int id, string title, string extension);
		string CacheWorksheet(int id, string title, string extension);
	}

	public class PathService : IPathService
	{
		private const string AppName = "TeacherMate";
		private readonly IErrorOverlayService _errorOverlayService;

		public PathService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		public string AppDataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
		public string DatabaseFilePath => Path.Combine(AppDataDir, "Data", "teachermate.db");
		public string LicenseFilePath => Path.Combine(AppDataDir, "Data", "license.dat");
		public string TempDir => Path.Combine(AppDataDir, "Cache", "Temp");
		public string ResourcesDir => Path.Combine(AppDataDir, "Resources");
		public string GalleryDir => Path.Combine(AppDataDir, "Gallery");
		public string BooksDir => Path.Combine(AppDataDir, "Books");
		public string AutoBackupDir => Path.Combine(AppDataDir, "Backups", "Auto");

		// --- Internal Cache Directories ---
		public string TeachingCardsCacheDir => Path.Combine(AppDataDir, "Cache", "TeachingCards");
		public string ExamsCacheDir => Path.Combine(AppDataDir, "Cache", "Exams");
		public string WorksheetsCacheDir => Path.Combine(AppDataDir, "Cache", "Worksheets");

		public string UserDocumentsRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), AppName);
		public string ExamsExportDir => Path.Combine(UserDocumentsRoot, "Exams");
		public string WorksheetsExportDir => Path.Combine(UserDocumentsRoot, "Worksheets");
		public string TeachingCardsExportDir => Path.Combine(UserDocumentsRoot, "TeachingCards");
		public string MediaExportDir => Path.Combine(UserDocumentsRoot, "Media");
		public string ReportsExportDir => Path.Combine(UserDocumentsRoot, "Reports");
		public string ManualBackupsDir => Path.Combine(UserDocumentsRoot, "Backups");
		public string BooksExportDir => Path.Combine(UserDocumentsRoot, "Books"); // Added Books Export Directory mapping

		public void InitializeStorage()
		{
			try
			{
				Directory.CreateDirectory(Path.Combine(AppDataDir, "Data"));
				Directory.CreateDirectory(TempDir);
				Directory.CreateDirectory(ResourcesDir);
				Directory.CreateDirectory(GalleryDir);
				Directory.CreateDirectory(BooksDir);
				Directory.CreateDirectory(AutoBackupDir);

				Directory.CreateDirectory(TeachingCardsCacheDir);
				Directory.CreateDirectory(ExamsCacheDir);
				Directory.CreateDirectory(WorksheetsCacheDir);

				Directory.CreateDirectory(ExamsExportDir);
				Directory.CreateDirectory(WorksheetsExportDir);
				Directory.CreateDirectory(TeachingCardsExportDir);
				Directory.CreateDirectory(MediaExportDir);
				Directory.CreateDirectory(ReportsExportDir);
				Directory.CreateDirectory(ManualBackupsDir);
				Directory.CreateDirectory(BooksExportDir); // Ensured Books export directory creation
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[PathService] InitializeStorage failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not initialize one or more application storage folders.",
					details: ex.ToString(),
					title: "Storage Initialization Error");
				throw;
			}
		}

		public string GetTempFilePath(string extension)
		{
			string cleanExt = extension.TrimStart('.');
			return Path.Combine(TempDir, $"temp_{Guid.NewGuid():N}.{cleanExt}");
		}

		public string GetUserExportPath(ExportCategory category, string fileName, string extension)
		{
			string baseDir = category switch
			{
				ExportCategory.Exam => ExamsExportDir,
				ExportCategory.Worksheet => WorksheetsExportDir,
				ExportCategory.TeachingCard => TeachingCardsExportDir,
				ExportCategory.Media => MediaExportDir,
				ExportCategory.Report => ReportsExportDir,
				ExportCategory.Backup => ManualBackupsDir,
				ExportCategory.Book => BooksExportDir, // Added mapping for Book export category
				_ => UserDocumentsRoot
			};

			string safeName = SanitizeFileName(fileName);
			string cleanExt = extension.TrimStart('.');
			return Path.Combine(baseDir, $"{safeName}.{cleanExt}");
		}

		public string GetInternalAssetPath(AssetCategory category, string originalFileName)
		{
			string baseDir = category switch
			{
				AssetCategory.Resource => ResourcesDir,
				AssetCategory.Gallery => GalleryDir,
				AssetCategory.Book => BooksDir,
				AssetCategory.Exam => ExamsCacheDir,
				AssetCategory.Worksheet => WorksheetsCacheDir,
				AssetCategory.TeachingCard => TeachingCardsCacheDir,
				_ => AppDataDir
			};

			string uniqueName = $"{Guid.NewGuid():N}_{Path.GetFileName(originalFileName)}";
			return Path.Combine(baseDir, uniqueName);
		}

		public string CacheTeachingCard(int id, string title, string extension)
		{
			string safeName = SanitizeFileName(title);
			string cleanExt = extension.TrimStart('.');
			return Path.Combine(TeachingCardsCacheDir, $"TeachingCard_{safeName}_{id}.{cleanExt}");
		}

		public string CacheExam(int id, string title, string extension)
		{
			string safeName = SanitizeFileName(title);
			string cleanExt = extension.TrimStart('.');
			return Path.Combine(ExamsCacheDir, $"Exam_{safeName}_{id}.{cleanExt}");
		}

		public string CacheWorksheet(int id, string title, string extension)
		{
			string safeName = SanitizeFileName(title);
			string cleanExt = extension.TrimStart('.');
			return Path.Combine(WorksheetsCacheDir, $"Worksheet_{safeName}_{id}.{cleanExt}");
		}

		private static string SanitizeFileName(string name)
		{
			foreach (char c in Path.GetInvalidFileNameChars())
			{
				name = name.Replace(c, '_');
			}
			return name;
		}
	}
}
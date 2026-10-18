using System;
using System.IO;
using System.Linq;

namespace Teacher_companion.Services
{
	public enum ExportCategory
	{
		Exam,
		Worksheet,
		TeachingCard,
		Media,
		Report,
		Backup
	}

	public enum AssetCategory
	{
		Resource,
		Gallery,
		Book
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

		// --- User-Facing Folders (%Documents%) ---
		string UserDocumentsRoot { get; }
		string ExamsExportDir { get; }
		string WorksheetsExportDir { get; }
		string TeachingCardsExportDir { get; }
		string MediaExportDir { get; }
		string ReportsExportDir { get; }
		string ManualBackupsDir { get; }

		// --- Core Methods ---
		void InitializeStorage();
		string GetTempFilePath(string extension);
		string GetUserExportPath(ExportCategory category, string fileName, string extension);
		string GetInternalAssetPath(AssetCategory category, string originalFileName);
	}

	public class PathService : IPathService
	{
		private const string AppName = "TeacherMate";

		public string AppDataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
		public string DatabaseFilePath => Path.Combine(AppDataDir, "Data", "teachermate.db");
		public string LicenseFilePath => Path.Combine(AppDataDir, "Data", "license.dat");
		public string TempDir => Path.Combine(AppDataDir, "Cache", "Temp");
		public string ResourcesDir => Path.Combine(AppDataDir, "Resources");
		public string GalleryDir => Path.Combine(AppDataDir, "Gallery");
		public string BooksDir => Path.Combine(AppDataDir, "Books");
		public string AutoBackupDir => Path.Combine(AppDataDir, "Backups", "Auto");

		public string UserDocumentsRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), AppName);
		public string ExamsExportDir => Path.Combine(UserDocumentsRoot, "Exams");
		public string WorksheetsExportDir => Path.Combine(UserDocumentsRoot, "Worksheets");
		public string TeachingCardsExportDir => Path.Combine(UserDocumentsRoot, "TeachingCards");
		public string MediaExportDir => Path.Combine(UserDocumentsRoot, "Media");
		public string ReportsExportDir => Path.Combine(UserDocumentsRoot, "Reports");
		public string ManualBackupsDir => Path.Combine(UserDocumentsRoot, "Backups");

		public void InitializeStorage()
		{
			Directory.CreateDirectory(Path.Combine(AppDataDir, "Data"));
			Directory.CreateDirectory(TempDir);
			Directory.CreateDirectory(ResourcesDir);
			Directory.CreateDirectory(GalleryDir);
			Directory.CreateDirectory(BooksDir);
			Directory.CreateDirectory(AutoBackupDir);

			Directory.CreateDirectory(ExamsExportDir);
			Directory.CreateDirectory(WorksheetsExportDir);
			Directory.CreateDirectory(TeachingCardsExportDir);
			Directory.CreateDirectory(MediaExportDir);
			Directory.CreateDirectory(ReportsExportDir);
			Directory.CreateDirectory(ManualBackupsDir);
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
				_ => AppDataDir
			};

			string uniqueName = $"{Guid.NewGuid():N}_{Path.GetFileName(originalFileName)}";
			return Path.Combine(baseDir, uniqueName);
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
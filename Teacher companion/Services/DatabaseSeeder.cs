using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Models;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public class DatabaseSeeder
	{
		private readonly AppDbContext _context;
		private readonly IPathService _pathService;

		public DatabaseSeeder(AppDbContext context, IPathService pathService)
		{
			_context = context;
			_pathService = pathService;
		}

		/// <summary>
		/// Master seeding runner for all built-in assets (Resources and School Books).
		/// </summary>
		public async Task SeedAllAsync()
		{
			await SeedBuiltInResourcesAsync();
			await SeedBuiltInBooksAsync();
		}

		public async Task SeedBuiltInResourcesAsync()
		{
			// 1. Check if built-in resources are already seeded
			if (await _context.LessonResources.AnyAsync(r => r.IsBuiltIn == true))
			{
				return;
			}

			string sourceDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Resources");
			if (!Directory.Exists(sourceDir)) return;

			using var transaction = await _context.Database.BeginTransactionAsync();

			try
			{
				var allFiles = Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories);

				foreach (var sourceFilePath in allFiles)
				{
					// Get path relative to Assets/Resources (e.g., "3AP/Sequence 1/Section/Session/file.mp3")
					string relativePathFromSource = Path.GetRelativePath(sourceDir, sourceFilePath);
					var pathParts = relativePathFromSource.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

					// Expected minimum depth: Level / Sequence / Section / Session / FileName (5 parts)
					if (pathParts.Length < 5) continue;

					string level = pathParts[0];          // e.g., "3AP"
					string sequenceFolder = pathParts[1]; // e.g., "Sequence 1"
					string sectionTitle = pathParts[2];   // e.g., "Classroom Interactions"
					string sessionTypeName = pathParts[3];// e.g., "Listening Comprehension"
					string fileName = pathParts[4];

					// Extract numerical sequence index from folder name (adjusted for 0-based indexing)
					int sequenceIndex = ExtractSequenceIndex(sequenceFolder) - 1;

					// 2. Query database for the matching SessionModel using the hierarchy
					var targetSession = await _context.Set<SessionModel>()
						.Include(s => s.Section)
							.ThenInclude(sec => sec.Sequence)
						.Where(s => s.Section.Sequence.Level == level &&
									s.Section.Sequence.SequenceIndex == sequenceIndex &&
									s.Section.SectionTitle == sectionTitle &&
									s.SessionTypeName == sessionTypeName)
						.FirstOrDefaultAsync();

					if (targetSession == null) continue;

					string extension = Path.GetExtension(sourceFilePath).ToLowerInvariant();
					ResourceType resourceType = extension switch
					{
						".mp3" or ".wav" or ".m4a" => ResourceType.Audio,
						".png" or ".jpg" or ".jpeg" or ".webp" => ResourceType.Image,
						_ => ResourceType.TeachingCard
					};

					// 3. Copy physical file to internal app storage via PathService[cite: 2]
					string uniqueFileName = $"{Guid.NewGuid():N}_{fileName}";
					string destinationFullPath = Path.Combine(_pathService.ResourcesDir, uniqueFileName);

					Directory.CreateDirectory(_pathService.ResourcesDir);
					File.Copy(sourceFilePath, destinationFullPath, true);

					// Compute relative path for database storage consistency[cite: 2]
					string relativePath = Path.GetRelativePath(_pathService.AppDataDir, destinationFullPath);

					// 4. Create and attach the resource record
					var lessonResource = new LessonResource
					{
						SessionModelId = targetSession.Id,
						Title = Path.GetFileNameWithoutExtension(fileName),
						Type = resourceType,
						ResourcePath = relativePath,
						IsBuiltIn = true
					};

					await _context.LessonResources.AddAsync(lessonResource);
				}

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();
			}
			catch
			{
				await transaction.RollbackAsync();
				throw;
			}
		}

		public async Task SeedBuiltInBooksAsync()
		{
			// 1. Check if bundled books are already seeded using SchoolBookModel and IsBundled
			if (await _context.Set<SchoolBookModel>().AnyAsync(b => b.IsBundled == true))
			{
				return;
			}

			string sourceDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Books");
			if (!Directory.Exists(sourceDir)) return;

			try
			{
				var allFiles = Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories);

				foreach (var sourceFilePath in allFiles)
				{
					// Get path relative to Assets/Books (e.g., "3AP/book.pdf")
					string relativePathFromSource = Path.GetRelativePath(sourceDir, sourceFilePath);
					var pathParts = relativePathFromSource.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

					// Expected minimum depth: GradeLevel / FileName (2 parts: e.g., "3AP" and "book.pdf")
					if (pathParts.Length < 2) continue;

					string gradeLevel = pathParts[0];    // e.g., "3AP", "4AP", "5AP"
					string fileName = pathParts[1];

					// 2. Use PathService to resolve unique internal destination path under BooksDir[cite: 2]
					string destinationFullPath = _pathService.GetInternalAssetPath(AssetCategory.Book, fileName);
					string destinationDir = Path.GetDirectoryName(destinationFullPath);

					if (!string.IsNullOrEmpty(destinationDir) && !Directory.Exists(destinationDir))
					{
						Directory.CreateDirectory(destinationDir);
					}

					// Copy physical book file
					File.Copy(sourceFilePath, destinationFullPath, true);

					// Compute relative path for database storage consistency[cite: 2]
					string relativePath = Path.GetRelativePath(_pathService.AppDataDir, destinationFullPath);

					// 3. Create and attach the school book record using SchoolBookModel
					var bookRecord = new SchoolBookModel
					{
						GradeLevel = gradeLevel,
						Title = Path.GetFileNameWithoutExtension(fileName),
						FilePath = relativePath,
						IsBundled = true,             // Marks it as bundled/official
						LastPageRead = 1,
						DateAdded = DateTime.UtcNow
					};

					await _context.Set<SchoolBookModel>().AddAsync(bookRecord);
				}

				await _context.SaveChangesAsync();
			}
			catch
			{
				throw;
			}
		}

		private int ExtractSequenceIndex(string folderName)
		{
			var match = Regex.Match(folderName, @"\d+");
			return match.Success && int.TryParse(match.Value, out int result) ? result : 1;
		}
	}
}
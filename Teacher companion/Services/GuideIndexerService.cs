using Microsoft.EntityFrameworkCore;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;

public class GuideIndexerService
{
	private readonly IErrorOverlayService _errorOverlayService;
	private readonly string _guideDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "GuideData");

	public GuideIndexerService(IErrorOverlayService? errorOverlayService = null)
	{
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
	}

	public void EnsureFtsTableCreated(AppDbContext context)
	{
		if (context == null) throw new ArgumentNullException(nameof(context));

		try
		{
			// Create the SQLite FTS5 virtual table via raw SQL since EF Core migrations
			// don't natively manage virtual table creation syntax out-of-the-box.
			string createFtsSql = @"
            CREATE VIRTUAL TABLE IF NOT EXISTS guide_fts USING fts5(
                file_name UNINDEXED,
                key_tag,
                category,
                title,
                content,
                tokenize='unicode61'
            );
        ";
			context.Database.ExecuteSqlRaw(createFtsSql);
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[GuideIndexerService] Failed to ensure FTS table: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"Could not initialize the guide search index table.",
				details: ex.ToString(),
				title: "Guide Indexer Error");
			throw;
		}
	}

	public async Task<bool> EnsureFtsTableCreatedWithRetryAsync(AppDbContext context)
	{
		if (context == null) throw new ArgumentNullException(nameof(context));

		return await _errorOverlayService.RunWithBlockingRetryAsync(
			operation: async () =>
			{
				string createFtsSql = @"
            CREATE VIRTUAL TABLE IF NOT EXISTS guide_fts USING fts5(
                file_name UNINDEXED,
                key_tag,
                category,
                title,
                content,
                tokenize='unicode61'
            );
        ";
				await context.Database.ExecuteSqlRawAsync(createFtsSql);
			},
			userMessage: "Could not initialize the guide search index table.");
	}

	public void IngestGuides(AppDbContext context)
	{
		if (context == null) throw new ArgumentNullException(nameof(context));

		try
		{
			EnsureFtsTableCreated(context);

			if (!Directory.Exists(_guideDir))
			{
				Directory.CreateDirectory(_guideDir);
				Debug.WriteLine($"[Warning] Created missing directory at: {_guideDir}");
				return;
			}

			string[] mdFiles = Directory.GetFiles(_guideDir, "*.md");
			Debug.WriteLine($"[Indexer] Found {mdFiles.Length} guide files to process.");

			foreach (var filePath in mdFiles)
			{
				string fileName = Path.GetFileName(filePath);
				string fileContent = File.ReadAllText(filePath);

				string keyTag = ExtractMetadata(fileContent, "Key:");
				string category = ExtractMetadata(fileContent, "Category:");
				string title = ExtractTitle(fileContent);

				// Check if file already exists in FTS table
				var existing = context.GuideDocuments.FirstOrDefault(g => g.FileName == fileName);
				if (existing != null)
				{
					// Update content & metadata if modified
					existing.KeyTag = string.IsNullOrEmpty(keyTag) ? "GENERAL" : keyTag;
					existing.Category = string.IsNullOrEmpty(category) ? "General" : category;
					existing.Title = string.IsNullOrEmpty(title) ? fileName : title;
					existing.Content = fileContent;
				}
				else
				{
					// Insert new guide document
					var newGuide = new GuideDocument
					{
						FileName = fileName,
						KeyTag = string.IsNullOrEmpty(keyTag) ? "GENERAL" : keyTag,
						Category = string.IsNullOrEmpty(category) ? "General" : category,
						Title = string.IsNullOrEmpty(title) ? fileName : title,
						Content = fileContent
					};
					context.GuideDocuments.Add(newGuide);
				}
			}

			context.SaveChanges();
			Debug.WriteLine("[Indexer] All Markdown guides successfully indexed into SQLite FTS5 via EF Core.");
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[GuideIndexerService] IngestGuides failed: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"Could not index Markdown guide files into the database.",
				details: ex.ToString(),
				title: "Guide Indexer Error");
		}
	}

	public async Task<bool> IngestGuidesWithRetryAsync(AppDbContext context)
	{
		if (context == null) throw new ArgumentNullException(nameof(context));

		return await _errorOverlayService.RunWithBlockingRetryAsync(
			operation: async () =>
			{
				string createFtsSql = @"
            CREATE VIRTUAL TABLE IF NOT EXISTS guide_fts USING fts5(
                file_name UNINDEXED,
                key_tag,
                category,
                title,
                content,
                tokenize='unicode61'
            );
        ";
				await context.Database.ExecuteSqlRawAsync(createFtsSql);

				if (!Directory.Exists(_guideDir))
				{
					Directory.CreateDirectory(_guideDir);
					Debug.WriteLine($"[Warning] Created missing directory at: {_guideDir}");
					return;
				}

				string[] mdFiles = Directory.GetFiles(_guideDir, "*.md");
				Debug.WriteLine($"[Indexer] Found {mdFiles.Length} guide files to process.");

				foreach (var filePath in mdFiles)
				{
					string fileName = Path.GetFileName(filePath);
					string fileContent = await File.ReadAllTextAsync(filePath);

					string keyTag = ExtractMetadata(fileContent, "Key:");
					string category = ExtractMetadata(fileContent, "Category:");
					string title = ExtractTitle(fileContent);

					var existing = await context.GuideDocuments.FirstOrDefaultAsync(g => g.FileName == fileName);
					if (existing != null)
					{
						existing.KeyTag = string.IsNullOrEmpty(keyTag) ? "GENERAL" : keyTag;
						existing.Category = string.IsNullOrEmpty(category) ? "General" : category;
						existing.Title = string.IsNullOrEmpty(title) ? fileName : title;
						existing.Content = fileContent;
					}
					else
					{
						var newGuide = new GuideDocument
						{
							FileName = fileName,
							KeyTag = string.IsNullOrEmpty(keyTag) ? "GENERAL" : keyTag,
							Category = string.IsNullOrEmpty(category) ? "General" : category,
							Title = string.IsNullOrEmpty(title) ? fileName : title,
							Content = fileContent
						};
						context.GuideDocuments.Add(newGuide);
					}
				}

				await context.SaveChangesAsync();
				Debug.WriteLine("[Indexer] All Markdown guides successfully indexed into SQLite FTS5 via EF Core.");
			},
			userMessage: "Could not index Markdown guide files into the database.");
	}

	private string ExtractMetadata(string content, string prefix)
	{
		using var reader = new StringReader(content);
		string? line;
		while ((line = reader.ReadLine()) != null)
		{
			if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				return line.Substring(prefix.Length).Trim();
			}
		}
		return string.Empty;
	}

	private string ExtractTitle(string content)
	{
		using var reader = new StringReader(content);
		string? line;
		while ((line = reader.ReadLine()) != null)
		{
			if (line.StartsWith("# "))
			{
				return line.Substring(2).Trim();
			}
		}
		return string.Empty;
	}
}
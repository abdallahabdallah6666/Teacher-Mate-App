using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using Teacher_companion.Data;

public class GuideIndexerService
{
	private readonly string _guideDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "GuideData");

	public void EnsureFtsTableCreated(AppDbContext context)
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

	public void IngestGuides(AppDbContext context)
	{
		EnsureFtsTableCreated(context);

		if (!Directory.Exists(_guideDir))
		{
			Directory.CreateDirectory(_guideDir);
			Console.WriteLine($"[Warning] Created missing directory at: {_guideDir}");
			return;
		}

		string[] mdFiles = Directory.GetFiles(_guideDir, "*.md");
		Console.WriteLine($"[Indexer] Found {mdFiles.Length} guide files to process.");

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
		Console.WriteLine("[Indexer] All Markdown guides successfully indexed into SQLite FTS5 via EF Core.");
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
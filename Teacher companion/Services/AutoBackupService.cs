using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public class AutoBackupService
	{
		/// <summary>
		/// Checks settings and triggers an automatic backup if the frequency schedule is due.
		/// </summary>
		public async Task CheckAndRunAutoBackupAsync()
		{
			try
			{
				// Fresh, short-lived DbContext scope for this execution
				await using var dbContext = new AppDbContext();

				var settings = await dbContext.StorageSettings.FirstOrDefaultAsync();

				// Skip if settings don't exist or auto-backup is disabled
				if (settings == null || !settings.IsAutoBackupEnabled || settings.AutoBackupFrequency == BackupFrequency.Disabled)
				{
					return;
				}

				// Check if backup schedule is due
				if (IsBackupDue(settings))
				{
					await ExecuteAutoBackupAsync(dbContext, settings);
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[AutoBackupService] Error checking/executing auto-backup: {ex.Message}");
			}
		}

		private bool IsBackupDue(StorageSettingsModel settings)
		{
			if (!settings.LastBackupDate.HasValue)
				return true; // Never backed up before

			var elapsed = DateTime.Now - settings.LastBackupDate.Value;

			return settings.AutoBackupFrequency switch
			{
				BackupFrequency.Daily => elapsed.TotalDays >= 1,
				BackupFrequency.Weekly => elapsed.TotalDays >= 7,
				BackupFrequency.Monthly => elapsed.TotalDays >= 30,
				_ => false
			};
		}

		private async Task ExecuteAutoBackupAsync(AppDbContext dbContext, StorageSettingsModel settings)
		{
			// 1. Determine backup directory/path using centralized App.PathService
			string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
			string baseFileName = $"TeacherMate_AutoBackup_{timestamp}";

			string backupFilePath = string.IsNullOrWhiteSpace(settings.DatabaseBackupDirectory)
				? App.PathService.GetUserExportPath(ExportCategory.Backup, baseFileName, "db")
				: Path.Combine(settings.DatabaseBackupDirectory, $"{baseFileName}.db");

			string? backupDir = Path.GetDirectoryName(backupFilePath);
			if (!string.IsNullOrEmpty(backupDir))
			{
				Directory.CreateDirectory(backupDir);
			}

			// 2. Perform hot SQLite backup using the context's connection
			if (dbContext.Database.GetDbConnection() is SqliteConnection sourceConn)
			{
				bool wasOpen = sourceConn.State == System.Data.ConnectionState.Open;
				if (!wasOpen) await sourceConn.OpenAsync();

				using (var destConn = new SqliteConnection($"Data Source={backupFilePath}"))
				{
					await destConn.OpenAsync();
					sourceConn.BackupDatabase(destConn);
				}

				if (!wasOpen) await sourceConn.CloseAsync();
			}

			// 3. Update metadata in DB
			var fileInfo = new FileInfo(backupFilePath);
			settings.LastBackupDate = DateTime.Now;
			settings.LastBackupSizeBytes = fileInfo.Length;
			await dbContext.SaveChangesAsync();

			// 4. Cleanup older backups exceeding retention count
			if (!string.IsNullOrEmpty(backupDir))
			{
				CleanupOldBackups(backupDir, settings.MaxBackupRetentionCount);
			}
		}

		private void CleanupOldBackups(string backupDirectory, int maxRetentionCount)
		{
			if (maxRetentionCount <= 0) return;

			var dir = new DirectoryInfo(backupDirectory);
			if (!dir.Exists) return;

			// Retrieve all .db files sorted by newest first
			var backupFiles = dir.GetFiles("TeacherMate_*.db")
								 .OrderByDescending(f => f.CreationTime)
								 .ToList();

			// Delete files exceeding retention limit
			if (backupFiles.Count > maxRetentionCount)
			{
				var filesToDelete = backupFiles.Skip(maxRetentionCount);
				foreach (var file in filesToDelete)
				{
					try
					{
						file.Delete();
					}
					catch (Exception ex)
					{
						System.Diagnostics.Debug.WriteLine($"Failed to delete old backup file '{file.Name}': {ex.Message}");
					}
				}
			}
		}
	}
}
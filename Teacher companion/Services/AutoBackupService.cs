using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public class AutoBackupService
	{
		private readonly IErrorOverlayService _errorOverlayService;

		public AutoBackupService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		/// <summary>
		/// Checks settings and triggers an automatic backup if the frequency schedule is due.
		/// </summary>
		public async Task CheckAndRunAutoBackupAsync()
		{
			try
			{
				StorageSettingsModel? settings = null;

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await using var dbContext = new AppDbContext();
						settings = await dbContext.StorageSettings
							.AsNoTracking()
							.FirstOrDefaultAsync();
					},
					userMessage: "Could not check automatic backup settings.");

				if (!loaded || settings == null)
					return;

				// Skip if auto-backup is disabled
				if (!settings.IsAutoBackupEnabled || settings.AutoBackupFrequency == BackupFrequency.Disabled)
					return;

				// Check if backup schedule is due
				if (IsBackupDue(settings))
				{
					await ExecuteAutoBackupAsync(settings);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[AutoBackupService] Error checking/executing auto-backup: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while checking or running the automatic backup.",
					details: ex.ToString(),
					title: "Auto-Backup Error");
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

		private async Task ExecuteAutoBackupAsync(StorageSettingsModel settings)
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

			bool backedUp = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await using var dbContext = new AppDbContext();

					// 2. Perform hot SQLite backup using the context's connection
					if (dbContext.Database.GetDbConnection() is SqliteConnection sourceConn)
					{
						bool wasOpen = sourceConn.State == ConnectionState.Open;
						if (!wasOpen) await sourceConn.OpenAsync();

						try
						{
							using var destConn = new SqliteConnection($"Data Source={backupFilePath}");
							await destConn.OpenAsync();
							sourceConn.BackupDatabase(destConn);
						}
						finally
						{
							if (!wasOpen) await sourceConn.CloseAsync();
						}
					}

					// 3. Update metadata in DB
					var fileInfo = new FileInfo(backupFilePath);
					var trackedSettings = await dbContext.StorageSettings.FirstOrDefaultAsync();
					if (trackedSettings != null)
					{
						trackedSettings.LastBackupDate = DateTime.Now;
						trackedSettings.LastBackupSizeBytes = fileInfo.Length;
						await dbContext.SaveChangesAsync();
					}
				},
				userMessage: "Could not complete the automatic SQLite database backup.");

			if (!backedUp)
				return;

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
						Debug.WriteLine($"Failed to delete old backup file '{file.Name}': {ex.Message}");
						_errorOverlayService.ShowNotice(
							$"Could not remove old backup file '{file.Name}'.",
							details: ex.ToString(),
							title: "Backup Cleanup Notice");
					}
				}
			}
		}
	}
}
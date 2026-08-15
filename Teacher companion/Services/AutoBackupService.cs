using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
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
            // 1. Ensure backup directory exists
            string backupDir = string.IsNullOrWhiteSpace(settings.DatabaseBackupDirectory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TeacherCompanion", "Backups")
                : settings.DatabaseBackupDirectory;

            Directory.CreateDirectory(backupDir);

            // 2. Generate backup file path with timestamp
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backupFilePath = Path.Combine(backupDir, $"TeacherCompanion_AutoBackup_{timestamp}.db");

            // 3. Perform hot SQLite backup using the context's connection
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

            // 4. Update metadata in DB
            var fileInfo = new FileInfo(backupFilePath);
            settings.LastBackupDate = DateTime.Now;
            settings.LastBackupSizeBytes = fileInfo.Length;
            await dbContext.SaveChangesAsync();

            // 5. Cleanup older backups exceeding retention count
            CleanupOldBackups(backupDir, settings.MaxBackupRetentionCount);
        }

        private void CleanupOldBackups(string backupDirectory, int maxRetentionCount)
        {
            if (maxRetentionCount <= 0) return;

            var dir = new DirectoryInfo(backupDirectory);
            if (!dir.Exists) return;

            // Retrieve all .db files sorted by newest first
            var backupFiles = dir.GetFiles("TeacherCompanion_*.db")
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
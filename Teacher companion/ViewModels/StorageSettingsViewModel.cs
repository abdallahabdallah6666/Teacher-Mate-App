using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class StorageSettingsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        #region Observable Properties

        [ObservableProperty]
        private string _pdfOutputDirectory = string.Empty;

        [ObservableProperty]
        private string _databaseBackupDirectory = string.Empty;

        [ObservableProperty]
        private int _selectedBackupFrequencyIndex;

        [ObservableProperty]
        private string _lastBackupStatusText = "No backups created yet";

        #endregion

        public StorageSettingsViewModel(IWindowService windowService)
        {
            _windowService = windowService;

            // Load saved settings from database
            _ = LoadSettingsAsync();
        }

        #region Load & Save Database Logic

        private async Task LoadSettingsAsync()
        {
            try
            {
                var dbContext = App.DbContext;
                if (dbContext == null) return;

                var settings = await dbContext.StorageSettings.FirstOrDefaultAsync();

                if (settings == null)
                {
                    // If no settings record exists yet, create default entry
                    settings = new StorageSettingsModel();
                    dbContext.StorageSettings.Add(settings);
                    await dbContext.SaveChangesAsync();
                }

                // Populate ViewModel fields from DB record
                PdfOutputDirectory = settings.PdfOutputDirectory;
                DatabaseBackupDirectory = settings.DatabaseBackupDirectory;
                SelectedBackupFrequencyIndex = (int)settings.AutoBackupFrequency;

                // Format last backup status display
                if (settings.LastBackupDate.HasValue)
                {
                    double sizeMb = (settings.LastBackupSizeBytes ?? 0) / (1024.0 * 1024.0);
                    LastBackupStatusText = $"Last backup created on {settings.LastBackupDate.Value:MMM dd, yyyy} ({sizeMb:F1} MB)";
                }
                else
                {
                    LastBackupStatusText = "No backups created yet";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load storage settings: {ex.Message}");
            }
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                var dbContext = App.DbContext;
                if (dbContext == null) return;

                var settings = await dbContext.StorageSettings.FirstOrDefaultAsync();

                if (settings == null)
                {
                    settings = new StorageSettingsModel();
                    dbContext.StorageSettings.Add(settings);
                }

                // Update settings entity
                settings.PdfOutputDirectory = PdfOutputDirectory;
                settings.DatabaseBackupDirectory = DatabaseBackupDirectory;
                settings.AutoBackupFrequency = (BackupFrequency)SelectedBackupFrequencyIndex;
                settings.IsAutoBackupEnabled = (BackupFrequency)SelectedBackupFrequencyIndex != BackupFrequency.Disabled;

                await dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save storage settings: {ex.Message}");
            }
        }

        #endregion

        #region Directory Commands

        [RelayCommand]
        private async Task BrowsePdfOutputDirectoryAsync()
        {
            var folder = await SelectFolderAsync("Select PDF Export Directory");
            if (!string.IsNullOrWhiteSpace(folder))
            {
                PdfOutputDirectory = folder;
            }
        }

        [RelayCommand]
        private async Task BrowseDatabaseBackupDirectoryAsync()
        {
            var folder = await SelectFolderAsync("Select Database Backup Directory");
            if (!string.IsNullOrWhiteSpace(folder))
            {
                DatabaseBackupDirectory = folder;
            }
        }

        #endregion

        #region Backup & Restore Commands

        [RelayCommand]
        private async Task CreateBackupAsync()
        {
            try
            {
                var dbContext = App.DbContext;
                if (dbContext == null) return;

                // 1. Ensure target directory exists
                string backupDir = string.IsNullOrWhiteSpace(DatabaseBackupDirectory)
                    ? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TeacherCompanion", "Backups")
                    : DatabaseBackupDirectory;

                System.IO.Directory.CreateDirectory(backupDir);

                // 2. Generate backup file path with timestamp
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupFilePath = System.IO.Path.Combine(backupDir, $"TeacherCompanion_Backup_{timestamp}.db");

                // 3. Execute SQLite Online Backup (Safe hot backup without file lock issues)
                if (dbContext.Database.GetDbConnection() is Microsoft.Data.Sqlite.SqliteConnection sourceConn)
                {
                    bool wasOpen = sourceConn.State == System.Data.ConnectionState.Open;
                    if (!wasOpen) await sourceConn.OpenAsync();

                    using (var destConn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={backupFilePath}"))
                    {
                        await destConn.OpenAsync();
                        sourceConn.BackupDatabase(destConn);
                    }

                    if (!wasOpen) await sourceConn.CloseAsync();
                }

                // 4. Update Database settings record with backup metadata
                var fileInfo = new System.IO.FileInfo(backupFilePath);
                var settings = await dbContext.StorageSettings.FirstOrDefaultAsync();

                if (settings != null)
                {
                    settings.LastBackupDate = DateTime.Now;
                    settings.LastBackupSizeBytes = fileInfo.Length;
                    await dbContext.SaveChangesAsync();
                }

                // 5. Update UI status
                double sizeMb = fileInfo.Length / (1024.0 * 1024.0);
                LastBackupStatusText = $"Last backup created on {DateTime.Now:MMM dd, yyyy HH:mm} ({sizeMb:F1} MB)";
            }
            catch (Exception ex)
            {
                LastBackupStatusText = "Backup failed!";
                System.Diagnostics.Debug.WriteLine($"Error creating backup: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task RestoreBackupAsync()
        {
            try
            {
                var topLevel = GetTopLevel();
                if (topLevel?.StorageProvider == null) return;

                // 1. Pick backup .db file
                var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Select Backup File to Restore",
                    AllowMultiple = false,
                    FileTypeFilter = new[]
                    {
                new FilePickerFileType("SQLite Database (*.db)")
                {
                    Patterns = new[] { "*.db" }
                }
            }
                });

                if (files.Count == 0) return;

                string selectedBackupPath = files[0].Path.LocalPath;
                var dbContext = App.DbContext;
                if (dbContext == null) return;

                // 2. Perform reverse SQLite online backup (overwrites active DB cleanly)
                if (dbContext.Database.GetDbConnection() is Microsoft.Data.Sqlite.SqliteConnection targetConn)
                {
                    bool wasOpen = targetConn.State == System.Data.ConnectionState.Open;
                    if (!wasOpen) await targetConn.OpenAsync();

                    using (var sourceConn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={selectedBackupPath}"))
                    {
                        await sourceConn.OpenAsync();
                        // Copy backup contents directly into active DB connection
                        sourceConn.BackupDatabase(targetConn);
                    }

                    if (!wasOpen) await targetConn.CloseAsync();
                }

                // 3. Reload ViewModel values from the restored database
                await LoadSettingsAsync();
                LastBackupStatusText = "Database successfully restored!";
            }
            catch (Exception ex)
            {
                LastBackupStatusText = "Restore failed!";
                System.Diagnostics.Debug.WriteLine($"Error restoring backup: {ex.Message}");
            }
        }

        #endregion

        #region Helper Methods

        private async Task<string?> SelectFolderAsync(string title)
        {
            var topLevel = GetTopLevel();
            if (topLevel?.StorageProvider == null)
            {
                return null;
            }

            var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = false
            });

            if (folders.Count > 0)
            {
                return folders[0].Path.LocalPath;
            }

            return null;
        }

        private TopLevel? GetTopLevel()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                return desktop.Windows.FirstOrDefault(w => w.IsActive)
                       ?? desktop.Windows.LastOrDefault()
                       ?? desktop.MainWindow;
            }

            return null;
        }

        #endregion

        #region Back Navigation Command

        [RelayCommand]
        private async Task GoBackToSettingsHubAsync()
        {
            // Save settings to database before exiting window
            await SaveSettingsAsync();

            _windowService.OpenWindow<SettingsHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        #endregion
    }
}
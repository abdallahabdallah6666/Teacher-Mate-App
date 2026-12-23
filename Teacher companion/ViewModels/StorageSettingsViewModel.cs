using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels;

public partial class StorageSettingsViewModel : ViewModelBase
{
	private readonly IWindowService _windowService;
	private readonly IErrorOverlayService _errorOverlayService;
	private bool _isLoadingSettings;

	#region Observable Properties

	[ObservableProperty]
	private string _mainExportDirectory = string.Empty;

	[ObservableProperty]
	private int _selectedBackupFrequencyIndex;

	[ObservableProperty]
	private string _lastBackupStatusText = "No backups created yet";

	#endregion

	public StorageSettingsViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;

		Dispatcher.UIThread.Post(async () => await LoadSettingsAsync());
	}

	#region Load & Save Database Logic

	private async Task LoadSettingsAsync()
	{
		_isLoadingSettings = true;

		try
		{
			StorageSettingsModel? settings = null;

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					settings = await RunDbAsync(async db =>
					{
						var existing = await db.StorageSettings
							.AsNoTracking()
							.FirstOrDefaultAsync();

						if (existing != null)
							return existing;

						var created = new StorageSettingsModel();
						db.StorageSettings.Add(created);
						await db.SaveChangesAsync();
						return created;
					});
				},
				userMessage: "Could not load storage settings from the database.");

			if (!loaded || settings == null)
				return;

			string exportDir = string.IsNullOrWhiteSpace(settings.PdfOutputDirectory)
				? App.PathService.UserDocumentsRoot
				: settings.PdfOutputDirectory;

			int frequencyIndex = (int)settings.AutoBackupFrequency;

			string statusText = settings.LastBackupDate.HasValue
				? $"Last backup created on {settings.LastBackupDate.Value:MMM dd, yyyy} ({(settings.LastBackupSizeBytes ?? 0) / (1024.0 * 1024.0):F1} MB)"
				: "No backups created yet";

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				MainExportDirectory = exportDir;
				SelectedBackupFrequencyIndex = frequencyIndex;
				LastBackupStatusText = statusText;
			});
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Failed to load storage settings: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while loading storage settings.",
				details: ex.ToString(),
				title: "Storage Load Error");
		}
		finally
		{
			_isLoadingSettings = false;
		}
	}

	private async Task<bool> SaveSettingsAsync()
	{
		try
		{
			string exportDir = MainExportDirectory;
			var frequency = (BackupFrequency)SelectedBackupFrequencyIndex;
			bool autoBackupEnabled = frequency != BackupFrequency.Disabled;

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						var settings = await db.StorageSettings.FirstOrDefaultAsync();
						if (settings == null)
						{
							settings = new StorageSettingsModel();
							db.StorageSettings.Add(settings);
						}

						settings.PdfOutputDirectory = exportDir;
						settings.DatabaseBackupDirectory = exportDir; // Unified under main folder
						settings.AutoBackupFrequency = frequency;
						settings.IsAutoBackupEnabled = autoBackupEnabled;

						await db.SaveChangesAsync();
					});
				},
				userMessage: "Could not save storage settings to the database.");

			return saved;
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Failed to save storage settings: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while saving storage settings.",
				details: ex.ToString(),
				title: "Storage Save Error");
			return false;
		}
	}

	#endregion

	#region Auto-Save Property Change Handlers

	partial void OnMainExportDirectoryChanged(string value)
	{
		if (_isLoadingSettings) return;
		_ = SaveSettingsAsync();
	}

	partial void OnSelectedBackupFrequencyIndexChanged(int value)
	{
		if (_isLoadingSettings) return;
		_ = SaveSettingsAsync();
	}

	#endregion

	#region Directory Commands

	[RelayCommand]
	private async Task BrowseMainExportDirectoryAsync()
	{
		var folder = await SelectFolderAsync("Select Main Export Directory");
		if (!string.IsNullOrWhiteSpace(folder))
		{
			MainExportDirectory = folder;
		}
	}

	#endregion

	#region Backup & Restore Commands

	[RelayCommand]
	private async Task CreateBackupAsync()
	{
		try
		{
			string backupDir = string.IsNullOrWhiteSpace(MainExportDirectory)
				? Path.Combine(App.PathService.UserDocumentsRoot, "Backups")
				: Path.Combine(MainExportDirectory, "Backups");

			Directory.CreateDirectory(backupDir);

			string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
			string backupFilePath = Path.Combine(backupDir, $"TeacherMate_Backup_{timestamp}.db");

			bool backedUp = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						if (db.Database.GetDbConnection() is not SqliteConnection sourceConn)
							throw new InvalidOperationException("Database connection is not a SQLite connection.");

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

						var info = new FileInfo(backupFilePath);
						var settings = await db.StorageSettings.FirstOrDefaultAsync();
						if (settings != null)
						{
							settings.LastBackupDate = DateTime.Now;
							settings.LastBackupSizeBytes = info.Length;
							await db.SaveChangesAsync();
						}
					});
				},
				userMessage: "Could not create the SQLite database backup.");

			if (!backedUp)
				return;

			var fileInfo = new FileInfo(backupFilePath);
			double sizeMb = fileInfo.Length / (1024.0 * 1024.0);

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				LastBackupStatusText = $"Last backup created on {DateTime.Now:MMM dd, yyyy HH:mm} ({sizeMb:F1} MB)";
			});
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Error creating backup: {ex.Message}");
			await Dispatcher.UIThread.InvokeAsync(() => LastBackupStatusText = "Backup failed!");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while creating the backup.",
				details: ex.ToString(),
				title: "Backup Failed");
		}
	}

	[RelayCommand]
	private async Task RestoreBackupAsync()
	{
		try
		{
			var topLevel = GetTopLevel();
			if (topLevel?.StorageProvider == null)
			{
				_errorOverlayService.ShowNotice(
					"Could not open the backup picker because no active window was found.",
					title: "Restore Notice");
				return;
			}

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

			if (files.Count == 0)
				return;

			string selectedBackupPath = files[0].Path.LocalPath;
			if (!File.Exists(selectedBackupPath))
			{
				_errorOverlayService.ShowNotice(
					"The selected backup file could not be found on disk.",
					title: "Restore Notice");
				return;
			}

			bool restored = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						if (db.Database.GetDbConnection() is not SqliteConnection targetConn)
							throw new InvalidOperationException("Database connection is not a SQLite connection.");

						bool wasOpen = targetConn.State == ConnectionState.Open;
						if (!wasOpen) await targetConn.OpenAsync();

						try
						{
							using var sourceConn = new SqliteConnection($"Data Source={selectedBackupPath}");
							await sourceConn.OpenAsync();
							sourceConn.BackupDatabase(targetConn);
						}
						finally
						{
							if (!wasOpen) await targetConn.CloseAsync();
						}
					});
				},
				userMessage: "Could not restore the selected database backup.");

			if (!restored)
				return;

			await LoadSettingsAsync();
			await Dispatcher.UIThread.InvokeAsync(() => LastBackupStatusText = "Database successfully restored!");
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Error restoring backup: {ex.Message}");
			await Dispatcher.UIThread.InvokeAsync(() => LastBackupStatusText = "Restore failed!");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while restoring the backup.",
				details: ex.ToString(),
				title: "Restore Failed");
		}
	}

	#endregion

	#region Helper Methods

	private async Task<string?> SelectFolderAsync(string title)
	{
		var topLevel = GetTopLevel();
		if (topLevel?.StorageProvider == null)
		{
			_errorOverlayService.ShowNotice(
				"Could not open the folder picker because no active window was found.",
				title: "Folder Picker Notice");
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
		await SaveSettingsAsync();
		_windowService.OpenWindow<SettingsHubViewModel>();
		_windowService.CloseCurrentWindow(this);
	}

	#endregion
}
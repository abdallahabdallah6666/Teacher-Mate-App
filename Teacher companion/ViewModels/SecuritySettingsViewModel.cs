using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels;

public partial class SecuritySettingsViewModel : ViewModelBase
{
	private readonly IWindowService _windowService;
	private readonly IErrorOverlayService _errorOverlayService;
	private readonly AppDbContext _dbContext;
	private bool _isLoadingSettings;

	[ObservableProperty]
	private int _selectedAutoLockIndex = 1; // Default to 5 Minutes

	// --- Password Panel State & Inputs ---
	[ObservableProperty]
	private bool _isPasswordPanelOpen;

	[ObservableProperty]
	private bool _hasExistingPassword; // Set to true if a password was previously configured

	[ObservableProperty]
	private string _passwordButtonText = "Add Password";

	[ObservableProperty]
	private string _passwordPanelTitle = "Configure Password";

	[ObservableProperty]
	private string _passwordPanelSubtitle = "Enter your new master credentials below.";

	[ObservableProperty]
	private string? _currentPasswordInput;

	[ObservableProperty]
	private string? _newPasswordInput;

	[ObservableProperty]
	private string? _confirmPasswordInput;

	[ObservableProperty]
	private string _passwordErrorMessage = string.Empty;

	// --- Wipe Warning Panel State & Inputs ---
	[ObservableProperty]
	private bool _isWipeWarningOpen;

	[ObservableProperty]
	private string? _wipeConfirmationInput;

	public SecuritySettingsViewModel(
		IWindowService windowService,
		IErrorOverlayService? errorOverlayService = null)
	{
		_windowService = windowService;
		_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		_dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

		Dispatcher.UIThread.Post(async () => await LoadSecuritySettingsAsync());
	}

	private async Task LoadSecuritySettingsAsync()
	{
		_isLoadingSettings = true;

		try
		{
			SecuritySettingsModel? security = null;

			bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					security = await RunDbAsync(async db =>
						await db.SecuritySettings.AsNoTracking().FirstOrDefaultAsync());
				},
				userMessage: "Could not load security settings from the database.");

			if (!loaded)
				return;

			bool hasPassword = security != null && !string.IsNullOrWhiteSpace(security.PasswordHash);
			int autoLockIndex = security?.AutoLockDuration switch
			{
				AutoLockDuration.Minutes_1 => 0,
				AutoLockDuration.Minutes_5 => 1,
				AutoLockDuration.Minutes_15 => 2,
				AutoLockDuration.Hour_1 => 3,
				AutoLockDuration.Never => 4,
				_ => 1
			};

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				if (hasPassword)
				{
					HasExistingPassword = true;
					PasswordButtonText = "Change Password";
					PasswordPanelTitle = "Change Master Password";
					PasswordPanelSubtitle = "Enter your current password and choose a new one.";
				}
				else
				{
					HasExistingPassword = false;
					PasswordButtonText = "Add Password";
					PasswordPanelTitle = "Configure Password";
					PasswordPanelSubtitle = "Enter your new master credentials below.";
				}

				SelectedAutoLockIndex = autoLockIndex;
			});
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[SecuritySettingsViewModel] Load error: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while loading security settings.",
				details: ex.ToString(),
				title: "Security Load Error");
		}
		finally
		{
			_isLoadingSettings = false;
		}
	}

	// Automatically saves the auto-lock duration whenever the ComboBox selection changes
	partial void OnSelectedAutoLockIndexChanged(int value)
	{
		if (_isLoadingSettings) return;
		_ = SaveAutoLockDurationAsync(value);
	}

	private async Task SaveAutoLockDurationAsync(int index)
	{
		try
		{
			var selectedDuration = MapAutoLockDuration(index);

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						var security = await db.SecuritySettings.FirstOrDefaultAsync();
						if (security == null)
						{
							security = new SecuritySettingsModel
							{
								PasswordHash = string.Empty,
								AutoLockDuration = selectedDuration
							};
							db.SecuritySettings.Add(security);
						}
						else
						{
							security.AutoLockDuration = selectedDuration;
						}

						await db.SaveChangesAsync();
					});
				},
				userMessage: "Could not save the auto-lock duration setting.");

			if (!saved)
				return;

			await Dispatcher.UIThread.InvokeAsync(() => App.AutoLockService?.Start());
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[SecuritySettingsViewModel] Auto-lock save error: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while saving the auto-lock setting.",
				details: ex.ToString(),
				title: "Security Save Error");
		}
	}

	// --- Password Panel Actions ---
	[RelayCommand]
	private void OpenPasswordPanel()
	{
		CurrentPasswordInput = string.Empty;
		NewPasswordInput = string.Empty;
		ConfirmPasswordInput = string.Empty;
		PasswordErrorMessage = string.Empty;
		IsPasswordPanelOpen = true;
	}

	[RelayCommand]
	private void ClosePasswordPanel()
	{
		CurrentPasswordInput = null;
		NewPasswordInput = null;
		ConfirmPasswordInput = null;
		PasswordErrorMessage = string.Empty;
		IsPasswordPanelOpen = false;
	}

	[RelayCommand]
	private async Task SavePasswordAsync()
	{
		PasswordErrorMessage = string.Empty;

		// 1. Validation checks
		if (HasExistingPassword && string.IsNullOrWhiteSpace(CurrentPasswordInput))
		{
			PasswordErrorMessage = "Please enter your current password.";
			return;
		}

		// Check if the user is trying to REMOVE the password (existing password present, but new password left empty)
		bool isRemovingPassword = HasExistingPassword && string.IsNullOrWhiteSpace(NewPasswordInput);

		if (!isRemovingPassword)
		{
			if (string.IsNullOrWhiteSpace(NewPasswordInput) || NewPasswordInput.Length < 4)
			{
				PasswordErrorMessage = "New password must be at least 4 characters long.";
				return;
			}

			if (NewPasswordInput != ConfirmPasswordInput)
			{
				PasswordErrorMessage = "New passwords do not match.";
				return;
			}
		}

		try
		{
			string? currentPasswordSnapshot = CurrentPasswordInput;
			string? newPasswordSnapshot = NewPasswordInput;
			bool hasExistingSnapshot = HasExistingPassword;
			var selectedDuration = MapAutoLockDuration(SelectedAutoLockIndex);

			bool passwordMismatch = false;
			string? newHash = isRemovingPassword ? string.Empty : HashPassword(newPasswordSnapshot!);

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					passwordMismatch = false;

					await RunDbAsync(async db =>
					{
						var security = await db.SecuritySettings.FirstOrDefaultAsync();

						if (hasExistingSnapshot && security != null)
						{
							if (!VerifyPasswordHash(currentPasswordSnapshot!, security.PasswordHash))
							{
								passwordMismatch = true;
								return;
							}
						}

						if (isRemovingPassword)
						{
							if (security != null)
							{
								security.PasswordHash = string.Empty;
								security.AutoLockDuration = selectedDuration;
							}
						}
						else if (security == null)
						{
							security = new SecuritySettingsModel
							{
								PasswordHash = newHash,
								AutoLockDuration = selectedDuration
							};
							db.SecuritySettings.Add(security);
						}
						else
						{
							security.PasswordHash = newHash;
							security.AutoLockDuration = selectedDuration;
						}

						await db.SaveChangesAsync();
					});
				},
				userMessage: "Could not save your security credentials to the database.");

			if (!saved)
				return;

			if (passwordMismatch)
			{
				PasswordErrorMessage = "Incorrect current password.";
				return;
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				CurrentPasswordInput = null;
				NewPasswordInput = null;
				ConfirmPasswordInput = null;
				IsPasswordPanelOpen = false;
				App.AutoLockService?.Start();
				App.IsAppUnlocked = true;
			});

			await LoadSecuritySettingsAsync();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"[SecuritySettingsViewModel] SavePasswordAsync failed: {ex.Message}");
			PasswordErrorMessage = "An error occurred while saving credentials.";
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while saving security credentials.",
				details: ex.ToString(),
				title: "Credential Save Failed");
		}
	}

	// --- Manual Lock Action ---
	[RelayCommand]
	private void LockApp()
	{
		App.IsAppUnlocked = false; // Force lock on return
		_windowService.OpenWindow<LaunchViewModel>();
		_windowService.CloseCurrentWindow(this);
	}

	// --- Wipe Data Panel Actions ---
	[RelayCommand]
	private void OpenWipeWarning()
	{
		WipeConfirmationInput = string.Empty;
		IsWipeWarningOpen = true;
	}

	[RelayCommand]
	private void CloseWipeWarning()
	{
		WipeConfirmationInput = null;
		IsWipeWarningOpen = false;
	}

	[RelayCommand]
	private async Task ExecuteWipeDataAsync()
	{
		if (WipeConfirmationInput != "WIPE")
			return;

		try
		{
			bool wiped = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						await db.Database.EnsureDeletedAsync();
						await db.Database.EnsureCreatedAsync();

						var pathService = new PathService();
						pathService.InitializeStorage();

						var seeder = new DatabaseSeeder(db, pathService);
						await seeder.SeedAllAsync();
					});
				},
				userMessage: "Could not complete the database wipe and reset.");

			if (!wiped)
				return;

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				WipeConfirmationInput = null;
				IsWipeWarningOpen = false;
			});

			await LoadSecuritySettingsAsync();
			Debug.WriteLine("Data wipe and hard reset completed successfully.");
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Data wipe failed: {ex.Message}");
			_errorOverlayService.ShowNotice(
				"An unexpected error occurred while wiping application data.",
				details: ex.ToString(),
				title: "Data Wipe Failed");
		}
	}

	// --- Back Navigation Command ---
	[RelayCommand]
	private void GoBackToSettingsHub()
	{
		_windowService.OpenWindow<SettingsHubViewModel>();
		_windowService.CloseCurrentWindow(this);
	}

	private static AutoLockDuration MapAutoLockDuration(int index) => index switch
	{
		0 => AutoLockDuration.Minutes_1,
		1 => AutoLockDuration.Minutes_5,
		2 => AutoLockDuration.Minutes_15,
		3 => AutoLockDuration.Hour_1,
		4 => AutoLockDuration.Never,
		_ => AutoLockDuration.Minutes_5
	};

	// --- Cryptographic Helper Methods (PBKDF2) ---
	private string HashPassword(string password)
	{
		byte[] salt = RandomNumberGenerator.GetBytes(16);
		byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
		return $"{Convert.ToBase64String(hash)}:{Convert.ToBase64String(salt)}";
	}

	private bool VerifyPasswordHash(string password, string storedHashWithSalt)
	{
		try
		{
			var parts = storedHashWithSalt.Split(':');
			if (parts.Length != 2) return false;

			byte[] hash = Convert.FromBase64String(parts[0]);
			byte[] salt = Convert.FromBase64String(parts[1]);

			byte[] computedHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
			return CryptographicOperations.FixedTimeEquals(computedHash, hash);
		}
		catch
		{
			return false;
		}
	}
}
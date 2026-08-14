using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Linq;
using System.Security.Cryptography;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class SecuritySettingsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;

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

        public SecuritySettingsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext;

            LoadSecuritySettings();
        }

        private void LoadSecuritySettings()
        {
            try
            {
                var security = _dbContext.SecuritySettings.FirstOrDefault();
                if (security != null)
                {
                    if (!string.IsNullOrWhiteSpace(security.PasswordHash))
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

                    // Map Enum back to ComboBox index
                    _selectedAutoLockIndex = security.AutoLockDuration switch
                    {
                        AutoLockDuration.Minutes_1 => 0,
                        AutoLockDuration.Minutes_5 => 1,
                        AutoLockDuration.Minutes_15 => 2,
                        AutoLockDuration.Hour_1 => 3,
                        AutoLockDuration.Never => 4,
                        _ => 1
                    };
                    OnPropertyChanged(nameof(SelectedAutoLockIndex));
                }
                else
                {
                    HasExistingPassword = false;
                    PasswordButtonText = "Add Password";
                    PasswordPanelTitle = "Configure Password";
                    PasswordPanelSubtitle = "Enter your new master credentials below.";
                }
            }
            catch
            {
                HasExistingPassword = false;
            }
        }

        // Automatically saves the auto-lock duration whenever the ComboBox selection changes
        partial void OnSelectedAutoLockIndexChanged(int value)
        {
            try
            {
                var selectedDuration = value switch
                {
                    0 => AutoLockDuration.Minutes_1,
                    1 => AutoLockDuration.Minutes_5,
                    2 => AutoLockDuration.Minutes_15,
                    3 => AutoLockDuration.Hour_1,
                    4 => AutoLockDuration.Never,
                    _ => AutoLockDuration.Minutes_5
                };

                var security = _dbContext.SecuritySettings.FirstOrDefault();
                if (security == null)
                {
                    security = new SecuritySettingsModel
                    {
                        PasswordHash = string.Empty,
                        AutoLockDuration = selectedDuration
                    };
                    _dbContext.SecuritySettings.Add(security);
                }
                else
                {
                    security.AutoLockDuration = selectedDuration;
                    _dbContext.SecuritySettings.Update(security);
                }

                _dbContext.SaveChanges();
                App.AutoLockService.Start();
            }
            catch
            {
                // Suppress silent background save errors if DB is locked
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
            IsPasswordPanelOpen = false;
        }

        [RelayCommand]
        private void SavePassword()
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
                var security = _dbContext.SecuritySettings.FirstOrDefault();

                // 2. Verify current password if one already exists
                if (HasExistingPassword && security != null)
                {
                    if (!VerifyPasswordHash(CurrentPasswordInput!, security.PasswordHash))
                    {
                        PasswordErrorMessage = "Incorrect current password.";
                        return;
                    }
                }

                // 3. Map ComboBox index to AutoLockDuration Enum
                var selectedDuration = SelectedAutoLockIndex switch
                {
                    0 => AutoLockDuration.Minutes_1,
                    1 => AutoLockDuration.Minutes_5,
                    2 => AutoLockDuration.Minutes_15,
                    3 => AutoLockDuration.Hour_1,
                    4 => AutoLockDuration.Never,
                    _ => AutoLockDuration.Minutes_5
                };

                if (isRemovingPassword)
                {
                    // 4a. Clear/Remove the password hash
                    if (security != null)
                    {
                        security.PasswordHash = string.Empty;
                        security.AutoLockDuration = selectedDuration;
                        _dbContext.SecuritySettings.Update(security);
                    }
                }
                else
                {
                    // 4b. Hash new password
                    string newHash = HashPassword(NewPasswordInput!);

                    // 5. Save or Update in Database
                    if (security == null)
                    {
                        security = new SecuritySettingsModel
                        {
                            PasswordHash = newHash,
                            AutoLockDuration = selectedDuration
                        };
                        _dbContext.SecuritySettings.Add(security);
                    }
                    else
                    {
                        security.PasswordHash = newHash;
                        security.AutoLockDuration = selectedDuration;
                        _dbContext.SecuritySettings.Update(security);
                    }
                }

                _dbContext.SaveChanges();

                // Refresh state
                LoadSecuritySettings();
                IsPasswordPanelOpen = false;
                App.AutoLockService.Start();
                App.IsAppUnlocked = true;
            }
            catch
            {
                PasswordErrorMessage = "An error occurred while saving credentials.";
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
            IsWipeWarningOpen = false;
        }

        [RelayCommand]
        private void ExecuteWipeData()
        {
            if (WipeConfirmationInput == "WIPE")
            {
                try
                {
                    // Clear security settings / password if requested during wipe
                    var security = _dbContext.SecuritySettings.FirstOrDefault();
                    if (security != null)
                    {
                        _dbContext.SecuritySettings.Remove(security);
                        _dbContext.SaveChanges();
                    }

                    IsWipeWarningOpen = false;
                    LoadSecuritySettings();
                }
                catch
                {
                    // Handle exception if needed
                }
            }
        }

        // --- Back Navigation Command ---
        [RelayCommand]
        private void GoBackToSettingsHub()
        {
            _windowService.OpenWindow<SettingsHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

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
}
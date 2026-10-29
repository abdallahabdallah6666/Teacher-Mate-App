using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class LaunchViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;
        private readonly AppDbContext _dbContext;

        [ObservableProperty]
        private string _fullName = string.Empty;

        [ObservableProperty]
        private string _wilaya = string.Empty;

        [ObservableProperty]
        private Bitmap? _selectedAvatarBitmap;

        [ObservableProperty]
        private bool _isUpdated;

        // --- Lock Screen State & Inputs ---
        [ObservableProperty]
        private bool _isLocked;

        [ObservableProperty]
        private string? _unlockPasswordInput;

        [ObservableProperty]
        private string _lockErrorMessage = string.Empty;

        public LaunchViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext;

            if (App.IsUpdateAvailable)
            {
                _isUpdated = true;
            }
            
            LoadUserData();
            CheckInitialLockState();
        }

        private void CheckInitialLockState()
        {
            try
            {
                var security = _dbContext.SecuritySettings.FirstOrDefault();

                if (security == null || string.IsNullOrWhiteSpace(security.PasswordHash) || security.PasswordHash == "3yNMdHO/vuX+NrypSq1nqbkmWr3JOITPCYFWhVQqAbU=:9SV7gsTGjYf4lFgCmOVPSw==")
                {
                    IsLocked = false;
                    return;
                }

                // If already unlocked in this session, don't show prompt again
                if (App.IsAppUnlocked)
                {
                    IsLocked = false;
                }
                else
                {
                    // First start of the launch screen -> Lock it
                    IsLocked = true;
                }
            }
            catch
            {
                IsLocked = false;
            }
        }

        public void LoadUserData()
        {
            var accountService = App.AccountService;
            if (accountService != null)
            {
                FullName = string.IsNullOrWhiteSpace(accountService.FullName) ? "Teacher" : accountService.FullName;
                Wilaya = string.IsNullOrWhiteSpace(accountService.Wilaya) ? "Not Set" : accountService.Wilaya;
                SelectedAvatarBitmap = accountService.SelectedAvatarBitmap;
            }
        }

        [RelayCommand]
        private void UnlockApp()
        {
            LockErrorMessage = string.Empty;

            try
            {
                var security = _dbContext.SecuritySettings.FirstOrDefault();
                if (security == null || string.IsNullOrWhiteSpace(security.PasswordHash))
                {
                    IsLocked = false;
                    App.IsAppUnlocked = true;
                    return;
                }

                bool isValid = VerifyPasswordHash(UnlockPasswordInput ?? string.Empty, security.PasswordHash);

                if (isValid)
                {
                    IsLocked = false;
                    App.IsAppUnlocked = true; // Mark session as unlocked for the rest of the run
                    UnlockPasswordInput = string.Empty;
                }
                else
                {
                    LockErrorMessage = "Incorrect password. Please try again.";
                }
            }
            catch
            {
                LockErrorMessage = "An error occurred during verification.";
            }
        }

        private bool VerifyPasswordHash(string password, string storedHashWithSalt)
        {
            try
            {
                var parts = storedHashWithSalt.Split(':');
                if (parts.Length != 2) return false;

                byte[] hash = Convert.FromBase64String(parts[0]);
                byte[] salt = Convert.FromBase64String(parts[1]);

                byte[] computedHash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(computedHash, hash);
            }
            catch
            {
                return false;
            }
        }

        [RelayCommand]
        private void OpenTeacherDesk()
        {
            if (IsLocked) return;
            _windowService.OpenWindow<TeacherDeskViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenSettingsHub()
        {
            if (IsLocked) return;
            _windowService.OpenWindow<SettingsHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void OpenExtraHub()
        {
            if (IsLocked) return;
            _windowService.OpenWindow<ExtraHubViewModel>();
            _windowService.CloseCurrentWindow(this);
        }

        [RelayCommand]
        private void CancelUpdateNotice()
        {
            IsUpdated = false;
        }

		[RelayCommand]
		private void OpenWebsite()
		{
			try
			{
				string url = "https://teachermate.ai.studio/"; // Replace with your desired URL

				Process.Start(new ProcessStartInfo
				{
					FileName = url,
					UseShellExecute = true // Required on .NET Core / .NET 6+ to open the system browser
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to open website: {ex.Message}");
			}
		}
	}
}
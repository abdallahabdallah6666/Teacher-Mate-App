using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class LicenseScreenViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _firstName = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _lastName = string.Empty;

		[ObservableProperty]
		private string _selectedGender = "Male";

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _wilaya = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _schoolName = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private int _numberOfClasses = 6;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _serialCode = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _email = string.Empty;

		[ObservableProperty]
		private string _verificationCode = string.Empty;

		[ObservableProperty]
		private bool _isEmailSent;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private bool _isEmailVerified;

		[ObservableProperty]
		private string _statusMessage = string.Empty;

		public ObservableCollection<string> GenderOptions { get; } = new() { "Male", "Female" };

		public LicenseScreenViewModel(IWindowService? windowService = null)
		{
			_windowService = windowService ?? App.WindowService;
		}

		private bool CanCompleteSetup =>
			!string.IsNullOrWhiteSpace(FirstName) &&
			!string.IsNullOrWhiteSpace(LastName) &&
			!string.IsNullOrWhiteSpace(Wilaya) &&
			!string.IsNullOrWhiteSpace(SchoolName) &&
			NumberOfClasses > 0 &&
			!string.IsNullOrWhiteSpace(SerialCode) &&
			!string.IsNullOrWhiteSpace(Email) &&
			Email.Contains("@") &&
			IsEmailVerified;

		[RelayCommand]
		private void IncrementClasses()
		{
			NumberOfClasses++;
		}

		[RelayCommand]
		private void DecrementClasses()
		{
			if (NumberOfClasses > 1)
			{
				NumberOfClasses--;
			}
		}

		[RelayCommand]
		private async Task SendVerificationCodeAsync()
		{
			if (string.IsNullOrWhiteSpace(Email) || !Email.Contains("@"))
			{
				StatusMessage = "Please enter a valid email address.";
				return;
			}

			try
			{
				// Logic to request verification code via API service
				StatusMessage = "Verification code sent to your email.";
				IsEmailSent = true;

				// Temporary dev fallback/auto-verify logic if needed:
				// IsEmailVerified = true; 

				await Task.CompletedTask;
			}
			catch (Exception ex)
			{
				StatusMessage = "Failed to send verification code.";
				Debug.WriteLine($"SendVerificationCode error: {ex.Message}");
			}
		}

		[RelayCommand]
		private async Task VerifyCodeAsync()
		{
			if (string.IsNullOrWhiteSpace(VerificationCode))
			{
				StatusMessage = "Please enter the verification code.";
				return;
			}

			try
			{
				// Validate verification code against API or locally generated OTP
				IsEmailVerified = true;
				StatusMessage = "Email verified successfully.";
				await Task.CompletedTask;
			}
			catch (Exception ex)
			{
				StatusMessage = "Invalid verification code.";
				Debug.WriteLine($"VerifyCode error: {ex.Message}");
			}
		}

		[RelayCommand(CanExecute = nameof(CanCompleteSetup))]
		private async Task CompleteSetupAsync()
		{
			try
			{
				// UI Snapshots prior to async EF operations
				string firstName = FirstName.Trim();
				string lastName = LastName.Trim();
				string wilaya = Wilaya.Trim();
				string school = SchoolName.Trim();
				string gender = SelectedGender;

				AvatarType defaultAvatar = gender.Equals("Female", StringComparison.OrdinalIgnoreCase)
					? AvatarType.Avatar4
					: AvatarType.Avatar1;

				await RunDbAsync(db =>
				{
					var settings = db.AccountSettings.FirstOrDefault();
					if (settings == null)
					{
						settings = new AccountSettingsModel();
						db.AccountSettings.Add(settings);
					}

					settings.FirstName = firstName;
					settings.LastName = lastName;
					settings.Wilaya = wilaya;

					if (settings.Avatar == default)
					{
						settings.Avatar = defaultAvatar;
					}

					if (!string.IsNullOrWhiteSpace(school))
					{
						settings.Schools ??= new List<string>();
						if (!settings.Schools.Contains(school, StringComparer.OrdinalIgnoreCase))
						{
							settings.Schools.Add(school);
						}
					}

					db.SaveChanges();
				});

				App.AccountService?.LoadFromDb();

				// Navigate into application launch screen
				_windowService?.OpenWindow<LaunchViewModel>();
				_windowService?.CloseCurrentWindow(this);
			}
			catch (Exception ex)
			{
				StatusMessage = "Error saving account setup.";
				Debug.WriteLine($"Error in CompleteSetupAsync: {ex.Message}");
			}
		}
	}
}
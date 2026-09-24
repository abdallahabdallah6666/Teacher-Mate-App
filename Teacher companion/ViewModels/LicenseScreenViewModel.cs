using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LicenseSeat;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class LicenseScreenViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private string? _generatedOtp;
		private DateTime? _otpExpiryTime;

		// --- SMTP CONFIGURATION ---
		private const string SmtpHost = "smtp.gmail.com";
		private const int SmtpPort = 587;
		private const string SenderEmail = "teachermatehelp@gmail.com";
		private const string SenderPassword = "hicl yeie vooq jwxn";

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
		private int _numberOfClasses = 7;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _serialCode = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _email = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _verificationCode = string.Empty;

		[ObservableProperty]
		private bool _isEmailSent;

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
			!string.IsNullOrWhiteSpace(VerificationCode) &&
			VerificationCode.Trim().Length == 6 &&
			VerificationCode.Trim().All(char.IsDigit);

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
				StatusMessage = "Sending verification code...";

				_generatedOtp = Random.Shared.Next(100000, 999999).ToString();
				_otpExpiryTime = DateTime.UtcNow.AddMinutes(10);

				using (var message = new MailMessage())
				{
					message.From = new MailAddress(SenderEmail, "Teacher Mate");
					message.To.Add(new MailAddress(Email.Trim()));
					message.Subject = "Your Verification Code";
					message.Body = $"Your verification code is: {_generatedOtp}\n\nThis code expires in 10 minutes.";

					using (var smtp = new SmtpClient(SmtpHost, SmtpPort))
					{
						smtp.Credentials = new NetworkCredential(SenderEmail, SenderPassword);
						smtp.EnableSsl = true;
						await smtp.SendMailAsync(message);
					}
				}

				StatusMessage = $"Verification code sent to {Email}.";
				IsEmailSent = true;
			}
			catch (Exception ex)
			{
				StatusMessage = "Failed to send email. Please check your internet connection.";
				Debug.WriteLine($"SendVerificationCode error: {ex.Message}");
			}
		}

		[RelayCommand(CanExecute = nameof(CanCompleteSetup))]
		private async Task CompleteSetupAsync()
		{
			try
			{
				// Validate OTP first
				if (_generatedOtp == null || VerificationCode.Trim() != _generatedOtp)
				{
					StatusMessage = "Invalid verification code. Please try again.";
					return;
				}

				if (_otpExpiryTime.HasValue && DateTime.UtcNow > _otpExpiryTime.Value)
				{
					StatusMessage = "Verification code has expired. Please request a new one.";
					return;
				}

				StatusMessage = "Activating license key...";

				string cleanKey = SerialCode.Trim();

				// 1. Activate serial code with LicenseSeat static client
				var seat = await LicenseSeat.LicenseSeat.Activate(cleanKey);
				if (seat == null)
				{
					StatusMessage = "License key activation failed. Please try again.";
					return;
				}

				// 2. Local Account Setup DB Persist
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
					settings.LicenseKey = cleanKey; // Persist license key to DB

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

				_windowService?.OpenWindow<LaunchViewModel>();
				_windowService?.CloseCurrentWindow(this);
			}
			catch (LicenseSeatException ex)
			{
				StatusMessage = $"License activation error: {ex.Message}";
				Debug.WriteLine($"LicenseSeat error: {ex.Message}");
			}
			catch (Exception ex)
			{
				StatusMessage = "Error saving account setup.";
				Debug.WriteLine($"Error in CompleteSetupAsync: {ex.Message}");
			}
		}
	}
}
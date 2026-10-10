using Avalonia.Media;
using Avalonia.Threading;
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
	public enum MessageType
	{
		Info,
		Success,
		Error
	}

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
		[NotifyCanExecuteChangedFor(nameof(SendVerificationCodeCommand))]
		private string _email = string.Empty;

		[ObservableProperty]
		[NotifyCanExecuteChangedFor(nameof(CompleteSetupCommand))]
		private string _verificationCode = string.Empty;

		[ObservableProperty]
		private bool _isEmailSent;

		[ObservableProperty]
		private bool _isBusy;

		[ObservableProperty]
		private string _statusMessage = string.Empty;

		[ObservableProperty]
		private bool _hasStatusMessage;

		[ObservableProperty]
		private IBrush _statusBannerBackground = new SolidColorBrush(Color.Parse("#0F172A"));

		[ObservableProperty]
		private IBrush _statusBannerForeground = new SolidColorBrush(Color.Parse("#38BDF8"));

		public ObservableCollection<string> GenderOptions { get; } = new() { "Male", "Female" };

		public LicenseScreenViewModel(IWindowService? windowService = null)
		{
			_windowService = windowService ?? App.WindowService;
		}

		private bool CanSendCode =>
			!IsBusy &&
			!string.IsNullOrWhiteSpace(Email) &&
			Email.Contains("@");

		private bool CanCompleteSetup =>
			!IsBusy &&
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

		[RelayCommand(CanExecute = nameof(CanSendCode))]
		private async Task SendVerificationCodeAsync()
		{
			if (string.IsNullOrWhiteSpace(Email) || !Email.Contains("@"))
			{
				SetStatus("Please enter a valid email address.", MessageType.Error);
				return;
			}

			IsBusy = true;
			SetStatus("Sending verification code...", MessageType.Info);

			try
			{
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

				IsEmailSent = true;
				SetStatus($"Verification code sent to {Email}.", MessageType.Success);
			}
			catch (Exception ex)
			{
				SetStatus("Failed to send email. Please check your internet connection.", MessageType.Error);
				Debug.WriteLine($"SendVerificationCode error: {ex.Message}");
			}
			finally
			{
				IsBusy = false;
				NotifyCommandStates();
			}
		}

		[RelayCommand(CanExecute = nameof(CanCompleteSetup))]
		private async Task CompleteSetupAsync()
		{
			IsBusy = true;
			NotifyCommandStates();

			try
			{
				// Validate OTP first
				if (_generatedOtp == null || VerificationCode.Trim() != _generatedOtp)
				{
					SetStatus("Invalid verification code. Please try again.", MessageType.Error);
					return;
				}

				if (_otpExpiryTime.HasValue && DateTime.UtcNow > _otpExpiryTime.Value)
				{
					SetStatus("Verification code has expired. Please request a new one.", MessageType.Error);
					return;
				}

				SetStatus("Activating license key...", MessageType.Info);

				string cleanKey = SerialCode.Trim();

				// 1. Activate serial code with LicenseSeat static client (Exact original code)
				var seat = await LicenseSeat.LicenseSeat.Activate(cleanKey);
				if (seat == null)
				{
					SetStatus("License key activation failed. Please try again.", MessageType.Error);
					return;
				}

				SetStatus("Saving profile data...", MessageType.Info);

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

				SetStatus("Account setup successful! Launching...", MessageType.Success);
				await Task.Delay(500);

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					_windowService?.OpenWindow<LaunchViewModel>();
					_windowService?.CloseCurrentWindow(this);
				});
			}
			catch (LicenseSeatException ex)
			{
				SetStatus($"License activation error: {ex.Message}", MessageType.Error);
				Debug.WriteLine($"LicenseSeat error: {ex.Message}");
			}
			catch (Exception ex)
			{
				SetStatus("Error saving account setup.", MessageType.Error);
				Debug.WriteLine($"Error in CompleteSetupAsync: {ex.Message}");
			}
			finally
			{
				IsBusy = false;
				NotifyCommandStates();
			}
		}

		private void SetStatus(string message, MessageType type)
		{
			Dispatcher.UIThread.Post(() =>
			{
				StatusMessage = message;
				HasStatusMessage = !string.IsNullOrWhiteSpace(message);

				switch (type)
				{
					case MessageType.Error:
						StatusBannerBackground = new SolidColorBrush(Color.Parse("#450A0A"));
						StatusBannerForeground = new SolidColorBrush(Color.Parse("#FCA5A5"));
						break;
					case MessageType.Success:
						StatusBannerBackground = new SolidColorBrush(Color.Parse("#064E3B"));
						StatusBannerForeground = new SolidColorBrush(Color.Parse("#6EE7B7"));
						break;
					default:
						StatusBannerBackground = new SolidColorBrush(Color.Parse("#0F172A"));
						StatusBannerForeground = new SolidColorBrush(Color.Parse("#38BDF8"));
						break;
				}
			});
		}

		private void NotifyCommandStates()
		{
			Dispatcher.UIThread.Post(() =>
			{
				SendVerificationCodeCommand.NotifyCanExecuteChanged();
				CompleteSetupCommand.NotifyCanExecuteChanged();
			});
		}
	}
}
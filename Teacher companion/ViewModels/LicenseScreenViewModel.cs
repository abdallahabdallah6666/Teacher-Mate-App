using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LicenseSeat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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

	#region Offline License File Storage Models & Helper
	public class LocalLicenseData
	{
		public string LicenseKey { get; set; } = string.Empty;
		public DateTime? ExpiresAt { get; set; }
		public DateTime LastVerifiedAt { get; set; }
		public string HardwareId { get; set; } = string.Empty;
		public string UserEmail { get; set; } = string.Empty;
		public string FirstName { get; set; } = string.Empty;
		public string LastName { get; set; } = string.Empty;
		public string Wilaya { get; set; } = string.Empty;
		public string SchoolName { get; set; } = string.Empty;
		public int NumberOfClasses { get; set; }
		public string Gender { get; set; } = string.Empty;
	}

	public static class LicenseStorageService
	{
		private const string KeychainService = "com.teachermate.desktop-license";
		private static string FilePath => App.PathService.LicenseFilePath;

		public static void SaveLicense(
			string key,
			DateTime? expiresAt,
			string email,
			string firstName,
			string lastName,
			string wilaya,
			string schoolName,
			int numberOfClasses,
			string gender)
		{
			try
			{
				var data = new LocalLicenseData
				{
					LicenseKey = key,
					ExpiresAt = expiresAt,
					LastVerifiedAt = DateTime.UtcNow,
					HardwareId = GetHardwareIdentifier(),
					UserEmail = email,
					FirstName = firstName,
					LastName = lastName,
					Wilaya = wilaya,
					SchoolName = schoolName,
					NumberOfClasses = numberOfClasses,
					Gender = gender
				};

				string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = false });
				byte[] plainBytes = Encoding.UTF8.GetBytes(json);

				if (OperatingSystem.IsWindows())
				{
					string? folderPath = Path.GetDirectoryName(FilePath);
					if (!string.IsNullOrEmpty(folderPath) && !Directory.Exists(folderPath))
					{
						Directory.CreateDirectory(folderPath);
					}

					// Encrypt using Windows DPAPI (tied to current Windows user & machine)
					byte[] protectedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
					string tempPath = FilePath + ".tmp";
					File.WriteAllBytes(tempPath, protectedBytes);
					File.Move(tempPath, FilePath, true);
					return;
				}

				if (OperatingSystem.IsMacOS())
				{
					RunMacKeychain("add-generic-password", "-U", "-s", KeychainService,
						"-a", Environment.UserName, "-w", Convert.ToBase64String(plainBytes));
					return;
				}

				throw new PlatformNotSupportedException("Secure license storage is supported only on Windows and macOS.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to save secure local license data: {ex.Message}");
			}
		}

		public static LocalLicenseData? LoadLicense()
		{
			try
			{
				byte[] plainBytes;

				if (OperatingSystem.IsWindows())
				{
					if (!File.Exists(FilePath))
						return null;

					byte[] encryptedBytes = File.ReadAllBytes(FilePath);
					plainBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
				}
				else if (OperatingSystem.IsMacOS())
				{
					string stored = RunMacKeychain("find-generic-password", "-s", KeychainService,
						"-a", Environment.UserName, "-w");
					if (string.IsNullOrWhiteSpace(stored))
						return null;

					plainBytes = Convert.FromBase64String(stored.Trim());
				}
				else
				{
					return null;
				}

				string json = Encoding.UTF8.GetString(plainBytes);
				return JsonSerializer.Deserialize<LocalLicenseData>(json);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to read or decrypt secure local license data: {ex.Message}");
				return null;
			}
		}

		public static void ClearLicense()
		{
			if (OperatingSystem.IsWindows())
			{
				if (File.Exists(FilePath))
				{
					File.Delete(FilePath);
				}
				return;
			}

			if (OperatingSystem.IsMacOS())
			{
				try
				{
					RunMacKeychain("delete-generic-password", "-s", KeychainService, "-a", Environment.UserName);
				}
				catch (InvalidOperationException)
				{
					// No Keychain item found is equivalent to an already-cleared license.
				}
				return;
			}
		}

		private static string RunMacKeychain(params string[] arguments)
		{
			var startInfo = new ProcessStartInfo
			{
				FileName = "/usr/bin/security",
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true
			};
			foreach (string argument in arguments) startInfo.ArgumentList.Add(argument);

			using var process = Process.Start(startInfo)
				?? throw new InvalidOperationException("Could not access the macOS Keychain.");
			string output = process.StandardOutput.ReadToEnd();
			string error = process.StandardError.ReadToEnd();
			if (!process.WaitForExit(10000))
			{
				process.Kill(true);
				throw new TimeoutException("Timed out while accessing the macOS Keychain.");
			}
			if (process.ExitCode != 0)
				throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? "macOS Keychain operation failed." : error.Trim());
			return output.Trim();
		}

		public static (bool IsValid, string Reason) ValidateOfflineLicense()
		{
			var license = LoadLicense();
			if (license == null || string.IsNullOrWhiteSpace(license.LicenseKey))
			{
				return (false, "No valid local license file found.");
			}

			// 1. Hardware binding verification
			if (license.HardwareId != GetHardwareIdentifier())
			{
				return (false, "License file is bound to a different machine.");
			}

			// 2. Anti-clock rollback verification
			if (DateTime.UtcNow < license.LastVerifiedAt)
			{
				return (false, "System clock discrepancy detected. Please correct your system time.");
			}

			// 3. Expiration date verification
			if (license.ExpiresAt.HasValue && DateTime.UtcNow > license.ExpiresAt.Value)
			{
				return (false, $"License expired on {license.ExpiresAt.Value.ToShortDateString()}.");
			}

			return (true, "License is valid offline.");
		}

		public static string GetHardwareIdentifier()
		{
			string rawData = $"{Environment.MachineName}-{Environment.ProcessorCount}-{Environment.UserName}";
			using var sha256 = SHA256.Create();
			byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
			return Convert.ToBase64String(hashBytes);
		}
	}
	#endregion

	public partial class LicenseScreenViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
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
		private int _numberOfClasses = 6;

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

		public LicenseScreenViewModel(
			IWindowService? windowService = null,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService ?? App.WindowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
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
				_errorOverlayService.ShowNotice(
					"Could not send the verification email. Please check your internet connection.",
					details: ex.ToString(),
					title: "Verification Email Failed");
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

				// Clean input by removing dashes and spaces, and converting to uppercase
				string rawKey = new string(SerialCode.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();
				string cleanKey = rawKey.Length > 0
					? string.Join("-", Enumerable.Range(0, (int)Math.Ceiling(rawKey.Length / 5.0)).Select(i => rawKey.Substring(i * 5, Math.Min(5, rawKey.Length - i * 5))))
					: string.Empty;

				if (string.IsNullOrWhiteSpace(cleanKey))
				{
					SetStatus("Please enter a valid serial code.", MessageType.Error);
					return;
				}

				// 1. Activate serial code with LicenseSeat static client using the cleaned key
				var seat = await LicenseSeat.LicenseSeat.Activate(cleanKey);
				if (seat == null)
				{
					SetStatus("License key activation failed. Please try again.", MessageType.Error);
					_errorOverlayService.ShowNotice(
						"License key activation returned no seat. Please verify your serial code and try again.",
						title: "Activation Failed");
					return;
				}

				// Convert DateTimeOffset to UTC DateTime
				DateTime? expiresAt = seat.ExpiresAt?.UtcDateTime;

				SetStatus("Saving secure local license...", MessageType.Info);

				// 2. Encrypt & save license data to local store (DPAPI on Windows, Keychain on macOS)
				LicenseStorageService.SaveLicense(
					cleanKey,
					expiresAt,
					Email.Trim(),
					FirstName.Trim(),
					LastName.Trim(),
					Wilaya.Trim(),
					SchoolName.Trim(),
					NumberOfClasses,
					SelectedGender
				);

				bool saved = await SaveAccountSettingsAsync();
				if (!saved)
					return;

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
				_errorOverlayService.ShowNotice(
					$"License activation failed: {ex.Message}",
					details: ex.ToString(),
					title: "License Activation Error");
			}
			catch (Exception ex)
			{
				SetStatus("Error saving account setup.", MessageType.Error);
				Debug.WriteLine($"Error in CompleteSetupAsync: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while completing setup.",
					details: ex.ToString(),
					title: "Setup Error");
			}
			finally
			{
				IsBusy = false;
				NotifyCommandStates();
			}
		}

		private async Task<bool> SaveAccountSettingsAsync()
		{
			try
			{
				IsBusy = true;
				SetStatus("Saving account settings...", MessageType.Info);

				// Snapshot UI properties on the UI thread before background DB execution
				string firstName = FirstName.Trim();
				string lastName = LastName.Trim();
				string wilaya = Wilaya.Trim();
				string school = SchoolName.Trim();

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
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
							settings.School = school;

							db.SaveChanges();
						});
					},
					userMessage: "Could not save account settings to the database.");

				if (!saved)
				{
					SetStatus("Account settings were not saved.", MessageType.Error);
					return false;
				}

				SetStatus("Account settings saved successfully!", MessageType.Success);
				return true;
			}
			catch (Exception ex)
			{
				SetStatus("Error saving account settings.", MessageType.Error);
				Debug.WriteLine($"Error saving account settings: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while saving account settings.",
					details: ex.ToString(),
					title: "Account Save Error");
				return false;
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
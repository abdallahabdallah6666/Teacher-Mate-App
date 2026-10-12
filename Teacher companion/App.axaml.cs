using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;
using TeacherCompanion.Models;
using LicenseSeat;

namespace Teacher_companion
{
	public partial class App : Application
	{
		#region Fields and Properties

		public static bool IsAppUnlocked { get; set; } = false;
		public static bool IsUpdateAvailable { get; set; } = false;
		public static AccountDataService AccountService { get; private set; } = null!;
		public static IWizardService WizardService { get; private set; } = null!;
		public static AppDbContext DbContext { get; private set; } = null!;
		public static IAutoLockService AutoLockService { get; private set; } = null!;
		public static GradeClassData ClassData { get; private set; } = null!;
		public static TimerService timerService { get; private set; } = null!;
		public static NotificationService NotificationService { get; private set; } = null!;
		public static IWindowService WindowService { get; private set; } = null!;
		public static ISettingsService SettingsService { get; private set; } = null!;
		public static ISettingsApplierService SettingsApplierService { get; private set; } = null!;

		#endregion

		#region Initialization

		public override void Initialize()
		{
			AvaloniaXamlLoader.Load(this);

			QuestPDF.Settings.License = LicenseType.Community;
		}

		private void OnAutoLockTriggered()
		{
			Dispatcher.UIThread.InvokeAsync(() =>
			{
				IsAppUnlocked = false;

				if (WindowService != null)
				{
					WindowService.OpenWindow<LaunchViewModel>();
				}
			});
		}

		public override void OnFrameworkInitializationCompleted()
		{
			LicenseSeat.LicenseSeat.Configure("pk_live_L6GVWQ2PKsVciA6kTLyDqnUFbu1Zh1aVw", "teacher-mate", options =>
			{
				options.AutoValidateInterval = TimeSpan.FromHours(1);
			});

			DbContext = new AppDbContext();

			try
			{
				DbContext.Database.EnsureCreated();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Database initialization failed: {ex.Message}");
			}

			SettingsService = new SettingsService(DbContext);
			SettingsApplierService = new SettingsApplierService();

			GeneralSettingsModel? initialSettings = null;
			try
			{
				initialSettings = SettingsService.GetSettingsAsync().GetAwaiter().GetResult();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load initial settings from DB: {ex.Message}");
			}

			if (initialSettings != null)
			{
				SettingsApplierService.ApplyTheme(initialSettings.Theme);
				SettingsApplierService.ApplyColorStyle(initialSettings.ColorStyle);
				SettingsApplierService.ApplyAudioVolume(initialSettings.MasterAudioVolume);
			}

			AutoLockService = new AutoLockService();
			AutoLockService.AutoLockTriggered += OnAutoLockTriggered;
			AutoLockService.Start();

			_ = RunAutoBackupAsync();

			AccountService = new AccountDataService();
			AccountService.LoadFromDb();

			NotificationService = new NotificationService();
			_ = InitializeNotificationServiceAsync();

			timerService = new TimerService(NotificationService);
			WizardService = new WizardService();
			ClassData = new GradeClassData();

			if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				WindowService = new WindowService();

				_ = InitializeInitialWindowAsync(desktop, initialSettings);

				desktop.Exit += (sender, args) =>
				{
					try
					{
						LicenseSeat.LicenseSeat.Shutdown();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"LicenseSeat shutdown failed: {ex.Message}");
					}

					try
					{
						NotificationService?.Dispose();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"NotificationService disposal failed: {ex.Message}");
					}

					try
					{
						DbContext?.Dispose();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"DbContext disposal failed: {ex.Message}");
					}
				};
			}

			_ = CheckForUpdatesAtStartupAsync();

			_ = RunPreHeatingAsync();

			base.OnFrameworkInitializationCompleted();
		}

		#endregion

		#region Services and Startup Routing

		private async Task InitializeInitialWindowAsync(IClassicDesktopStyleApplicationLifetime desktop, GeneralSettingsModel? initialSettings)
		{
			bool isLicensed = false;

			try
			{
				var (isValidOffline, reason) = LicenseStorageService.ValidateOfflineLicense();

				if (isValidOffline)
				{
					isLicensed = true;

					var localLicense = LicenseStorageService.LoadLicense();
					if (localLicense != null && !string.IsNullOrWhiteSpace(localLicense.LicenseKey))
					{
						_ = Task.Run(async () =>
						{
							try
							{
								var freshSeat = await LicenseSeat.LicenseSeat.Activate(localLicense.LicenseKey);
								if (freshSeat != null)
								{
									DateTime? freshExpiry = freshSeat.ExpiresAt?.UtcDateTime;
									LicenseStorageService.SaveLicense(
										localLicense.LicenseKey,
										freshExpiry,
										localLicense.UserEmail,
										localLicense.FirstName,
										localLicense.LastName,
										localLicense.Wilaya,
										localLicense.SchoolName,
										localLicense.NumberOfClasses,
										localLicense.Gender
									);
								}
							}
							catch
							{
							}
						});
					}
				}
				else
				{
					Debug.WriteLine($"Local license check failed: {reason}");
					isLicensed = false;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"License initialization error: {ex.Message}");
				isLicensed = false;
			}

			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				if (isLicensed)
				{
					WindowService.OpenWindow<LaunchViewModel>();
				}
				else
				{
					WindowService.OpenWindow<LicenseScreenViewModel>();
				}

				if (initialSettings != null && desktop.MainWindow != null)
				{
					SettingsApplierService.ApplyAll(initialSettings, desktop.MainWindow);
				}
			});
		}

		private static async Task InitializeNotificationServiceAsync()
		{
			try
			{
				await NotificationService.InitializeAsync();
				Debug.WriteLine("NotificationService initialized successfully.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"NotificationService initialization failed: {ex.Message}");
			}
		}

		private static async Task RunAutoBackupAsync()
		{
			try
			{
				var autoBackupService = new AutoBackupService();
				await autoBackupService.CheckAndRunAutoBackupAsync();
				Debug.WriteLine("Auto-backup check completed.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Auto-backup failed safely: {ex.Message}");
			}
		}

		private static async Task CheckForUpdatesAtStartupAsync()
		{
			try
			{
				Debug.WriteLine("Starting startup update check...");
				using var updateService = new UpdateService();

				var (isAvailable, info) = await updateService.CheckForUpdatesAsync();

				if (isAvailable && info != null)
				{
					Debug.WriteLine($"Startup update available: {info.LatestVersion}");
					IsUpdateAvailable = true;
				}
				else
				{
					Debug.WriteLine("Startup update check: no update available.");
					IsUpdateAvailable = false;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Startup update check failed safely: {ex.Message}");
			}
		}

		private static async Task RunPreHeatingAsync()
		{
			await Task.Yield();

			try
			{
				LibVLCSharp.Shared.Core.Initialize();
				using var dummyVlc = new LibVLCSharp.Shared.LibVLC();
				Debug.WriteLine("LibVLC pre-heating complete.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"LibVLC pre-heating ignored: {ex.Message}");
			}
		}

		#endregion
	}
}
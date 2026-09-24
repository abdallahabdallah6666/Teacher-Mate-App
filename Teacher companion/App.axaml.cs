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

		// ==================================================================
		// APPLICATION INITIALIZATION
		// ==================================================================

		public override void OnFrameworkInitializationCompleted()
		{
			// Initialize LicenseSeat statically
			LicenseSeat.LicenseSeat.Configure("pk_live_L6GVWQ2PKsVciA6kTLyDqnUFbu1Zh1aVw", "teacher-mate", options =>
			{
				options.AutoValidateInterval = TimeSpan.FromHours(1);
			});

			// ==============================================================
			// 1. DATABASE
			// ==============================================================

			DbContext = new AppDbContext();

			try
			{
				DbContext.Database.EnsureCreated();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Database initialization failed: {ex.Message}");
			}

			// ==============================================================
			// 2. SETTINGS SERVICES INITIALIZATION
			// ==============================================================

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

			// Apply global non-window settings (Theme, ColorStyle, Language, Volume) immediately
			if (initialSettings != null)
			{
				SettingsApplierService.ApplyTheme(initialSettings.Theme);
				SettingsApplierService.ApplyColorStyle(initialSettings.ColorStyle);
				SettingsApplierService.ApplyAudioVolume(initialSettings.MasterAudioVolume);
			}

			// ==============================================================
			// 3. AUTO LOCK
			// ==============================================================

			AutoLockService = new AutoLockService();
			AutoLockService.AutoLockTriggered += OnAutoLockTriggered;
			AutoLockService.Start();

			// ==============================================================
			// 4. AUTO BACKUP
			// ==============================================================

			_ = RunAutoBackupAsync();

			// ==============================================================
			// 5. DOMAIN SERVICES
			// ==============================================================

			AccountService = new AccountDataService();
			AccountService.LoadFromDb();

			NotificationService = new NotificationService();
			_ = InitializeNotificationServiceAsync();

			timerService = new TimerService(NotificationService);
			WizardService = new WizardService();
			ClassData = new GradeClassData();

			// ==============================================================
			// 6. WINDOW SERVICE & ROUTING BASED ON EXISTING LICENSE
			// ==============================================================

			if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				WindowService = new WindowService();

				// Check existing license status online / offline before opening initial window
				_ = InitializeInitialWindowAsync(desktop, initialSettings);

				// ----------------------------------------------------------
				// Application exit cleanup
				// ----------------------------------------------------------

				desktop.Exit += (sender, args) =>
				{
					try
					{
						// Clean up LicenseSeat sessions on exit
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

			// ==============================================================
			// 7. ONE-TIME STARTUP UPDATE CHECK
			// ==============================================================

			_ = CheckForUpdatesAtStartupAsync();

			// ==============================================================
			// 8. OTHER PRE-HEATING TASKS
			// ==============================================================

			_ = RunPreHeatingAsync();

			// ==============================================================
			// FINISH AVALONIA INITIALIZATION
			// ==============================================================

			base.OnFrameworkInitializationCompleted();
		}

		// ==================================================================
		// STARTUP ROUTING (STRICT LICENSE CHECK ON LAUNCH)
		// ==================================================================

		private async Task InitializeInitialWindowAsync(
			IClassicDesktopStyleApplicationLifetime desktop,
			GeneralSettingsModel? initialSettings)
		{
			bool isLicensed = false;

			try
			{
				// 1. Retrieve the saved license key from SQLite DB / AccountService
				var storedKey = AccountService?.LicenseKey;

				if (!string.IsNullOrWhiteSpace(storedKey))
				{
					// Validate online using the saved license key
					var validationResult = await LicenseSeat.LicenseSeat.Validate(storedKey);

					if (validationResult != null && validationResult.Valid)
					{
						isLicensed = true;
					}
					else
					{
						// Key is explicitly revoked, expired, or invalid on the server
						isLicensed = false;
					}
				}
				else
				{
					// No saved key found locally -> Fallback to cached session or status
					var currentLicense = LicenseSeat.LicenseSeat.GetCurrentLicense();
					if (currentLicense != null)
					{
						isLicensed = true;
					}
					else
					{
						var status = LicenseSeat.LicenseSeat.GetStatus();
						if (status != null && status.IsValid)
						{
							isLicensed = true;
						}
					}
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Online license validation failed: {ex.Message}. Falling back to cached token.");

				// 2. Offline fallback: Network failed, verify offline token cache
				try
				{
					var currentLicense = LicenseSeat.LicenseSeat.GetCurrentLicense();
					if (currentLicense != null)
					{
						isLicensed = true;
					}
					else
					{
						var status = LicenseSeat.LicenseSeat.GetStatus();
						if (status != null && status.IsValid)
						{
							isLicensed = true;
						}
					}
				}
				catch (Exception fallbackEx)
				{
					Debug.WriteLine($"Offline license validation failed: {fallbackEx.Message}");
					isLicensed = false;
				}
			}

			// Dispatch window creation back to Avalonia's UI Thread
			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				if (isLicensed)
				{
					WindowService.OpenWindow<LaunchViewModel>();
				}
				else
				{
					// Revoked, expired, or unactivated -> Redirect to activation view
					WindowService.OpenWindow<LicenseScreenViewModel>();
				}

				// Apply window-dependent settings to the active MainWindow
				if (initialSettings != null && desktop.MainWindow != null)
				{
					SettingsApplierService.ApplyAll(initialSettings, desktop.MainWindow);
				}
			});
		}

		// ==================================================================
		// NOTIFICATION INITIALIZATION
		// ==================================================================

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

		// ==================================================================
		// AUTO BACKUP
		// ==================================================================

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

		// ==================================================================
		// ONE-TIME STARTUP UPDATE CHECK
		// ==================================================================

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

		// ==================================================================
		// PRE-HEATING
		// ==================================================================

		private static async Task RunPreHeatingAsync()
		{
			await Task.Yield();

			// LibVLC pre-heating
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
	}
}
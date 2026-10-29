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
		public static IPathService PathService { get; private set; } = null!;
		public static LibVLCSharp.Shared.LibVLC? SharedLibVLC { get; private set; }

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

			// Run the markdown guide indexer service
			var indexer = new GuideIndexerService();
			indexer.IngestGuides(DbContext);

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

			PathService = new PathService();
			PathService.InitializeStorage();

			try
			{
				if (DbContext != null && PathService != null)
				{
					var seeder = new DatabaseSeeder(DbContext, PathService);
					_ = seeder.SeedAllAsync(); // Seeds both resources and school books on first run
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Startup seeding failed: {ex.Message}");
			}

			if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				WindowService = new WindowService();

				_ = InitializeInitialWindowAsync(desktop, initialSettings);

				desktop.Exit += (sender, args) =>
				{
					try
					{
						SharedLibVLC?.Dispose();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"LibVLC disposal failed: {ex.Message}");
					}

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

		private async Task InitializeInitialWindowAsync(
			IClassicDesktopStyleApplicationLifetime desktop,
			GeneralSettingsModel? initialSettings)
		{
			bool isLicensed = false;

			try
			{
				var localLicense = LicenseStorageService.LoadLicense();

				// Case 1: File doesn't exist -> Show licensing screen
				if (localLicense == null || string.IsNullOrWhiteSpace(localLicense.LicenseKey))
				{
					isLicensed = false;
				}
				else
				{
					// Case 2: File exists -> Verify online with Validate and enforce device binding
					try
					{
						var validationResult = await LicenseSeat.LicenseSeat.Validate(localLicense.LicenseKey);

						bool IsLicenseBound = validationResult?.License?.ActiveSeats == 1;

						if (validationResult != null && validationResult.Valid && IsLicenseBound)
						{
							// Server confirmed the key is valid AND it's bound to this exact device!
							isLicensed = true;
						}
						else
						{
							// Server rejected the key OR someone copied license.dat to a different machine
							Debug.WriteLine("Server validation failed or hardware fingerprint mismatch. Clearing local license.");
							ClearInvalidLocalLicense();
							isLicensed = false;
						}
					}
					catch (Exception networkEx)
					{
						// Offline Fallback: If offline, validate locally (which also verifies hardware ID & expiry)
						Debug.WriteLine($"No internet connection ({networkEx.Message}). Checking local offline validity.");
						var (isValidOffline, _) = LicenseStorageService.ValidateOfflineLicense();
						isLicensed = isValidOffline;
					}
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"License check error: {ex.Message}");
				isLicensed = false;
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
					WindowService.OpenWindow<LicenseScreenViewModel>();
				}

				if (initialSettings != null && desktop.MainWindow != null)
				{
					SettingsApplierService.ApplyAll(initialSettings, desktop.MainWindow);
				}
			});
		}

		private void ClearInvalidLocalLicense()
		{
			try
			{
				if (File.Exists(PathService.LicenseFilePath))
				{
					File.Delete(PathService.LicenseFilePath);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to delete license file: {ex.Message}");
			}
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
				SharedLibVLC = new LibVLCSharp.Shared.LibVLC();
				Debug.WriteLine("LibVLC pre-heating complete and shared instance created.");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"LibVLC pre-heating ignored: {ex.Message}");
			}
		}

		#endregion
	}
}
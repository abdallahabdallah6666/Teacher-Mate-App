using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using LicenseSeat;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Controls;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;
using TeacherCompanion.Models;

namespace Teacher_companion
{
	public partial class App : Application
	{
		#region Fields and Properties

		public static bool IsAppUnlocked { get; set; } = false;
		public static bool IsUpdateAvailable { get; set; } = false;
		public static AccountDataService AccountService { get; private set; } = null!;
		public static IWizardService WizardService { get; private set; } = null!;
		public static IDbContextFactory<AppDbContext> DbContextFactory { get; private set; } = null!;
		public static IAutoLockService AutoLockService { get; private set; } = null!;
		public static GradeClassData ClassData { get; private set; } = null!;
		public static TimerService timerService { get; private set; } = null!;
		public static NotificationService NotificationService { get; private set; } = null!;
		public static IWindowService WindowService { get; private set; } = null!;
		public static ISettingsService SettingsService { get; private set; } = null!;
		public static ISettingsApplierService SettingsApplierService { get; private set; } = null!;
		public static IPathService PathService { get; private set; } = null!;
		public static LibVLCSharp.Shared.LibVLC? SharedLibVLC { get; private set; }
		public static IErrorOverlayService ErrorOverlay => ErrorOverlayService.Instance;

		private static int _webViewPrewarmStarted = 0;

		#endregion

		#region Database Factory

		public static AppDbContext CreateDbContext()
		{
			if (DbContextFactory != null)
				return DbContextFactory.CreateDbContext();

			return new AppDbContext();
		}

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
			RegisterGlobalCrashHandlers();

			LicenseSeat.LicenseSeat.Configure("pk_live_L6GVWQ2PKsVciA6kTLyDqnUFbu1Zh1aVw", "teacher-mate", options =>
			{
				options.AutoValidateInterval = TimeSpan.FromHours(1);
			});

			if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				// 1. Immediately show the SplashScreenView as the initial startup window
				var splashScreen = new SplashScreenView();
				desktop.MainWindow = splashScreen;
				splashScreen.Show();

				// 2. Perform heavy initialization asynchronously to keep the UI smooth and responsive
				_ = Task.Run(async () =>
				{
					// Core Database & Path Setup
					var dbReady = await ErrorOverlay.RunWithBlockingRetryAsync(async () =>
					{
						await using var db = CreateDbContext();
						await db.Database.EnsureCreatedAsync();
					}, "Unable to initialize the Teacher Mate database.");

					if (!dbReady)
					{
						await ShutdownFromStartupAsync(desktop, splashScreen);
						return;
					}

					var pathsReady = await ErrorOverlay.RunWithBlockingRetryAsync(() =>
					{
						PathService = new PathService(ErrorOverlay);
						PathService.InitializeStorage();
						return Task.CompletedTask;
					}, "Unable to prepare local storage folders.");

					if (!pathsReady)
					{
						await ShutdownFromStartupAsync(desktop, splashScreen);
						return;
					}

					SettingsService = new SettingsService(() => CreateDbContext(), ErrorOverlay);
					SettingsApplierService = new SettingsApplierService(ErrorOverlay);

					GeneralSettingsModel? initialSettings = null;
					var settingsLoaded = await ErrorOverlay.RunWithBlockingRetryAsync(async () =>
					{
						initialSettings = await SettingsService.GetSettingsAsync();
					}, "Unable to load application settings from the database.");

					if (!settingsLoaded)
					{
						await ShutdownFromStartupAsync(desktop, splashScreen);
						return;
					}

					if (initialSettings != null)
					{
						await Dispatcher.UIThread.InvokeAsync(() =>
						{
							SettingsApplierService.ApplyTheme(initialSettings.Theme);
							SettingsApplierService.ApplyColorStyle(initialSettings.ColorStyle);
							SettingsApplierService.ApplyAudioVolume(initialSettings.MasterAudioVolume);
						});
					}

					WindowService = new WindowService(errorOverlayService: ErrorOverlay);

					// Load AccountService before license check so offline-license hydration
					// only fills missing fields and never races with LoadFromDb().
					try
					{
						AccountService = new AccountDataService();
						AccountService.LoadFromDb();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"Account service load failed: {ex.Message}");
						ErrorOverlay.ShowNotice("Account profile could not be loaded.", ex.ToString());
					}

					// Evaluate license validation state behind the splash screen
					bool isLicensed = await CheckLicenseStatusAsync();

					if (isLicensed)
					{
						await HydrateAccountFromOfflineLicenseAsync();
					}

					// Background Non-Mandatory Services
					_ = Task.Run(() =>
					{
						try
						{
							using var db = CreateDbContext();
							var indexer = new GuideIndexerService();
							indexer.IngestGuides(db);
						}
						catch (Exception ex)
						{
							Debug.WriteLine($"Guide indexing failed: {ex.Message}");
							ErrorOverlay.ShowNotice("Guide indexing could not finish.", ex.ToString());
						}
					});

					NotificationService = new NotificationService(ErrorOverlay);
					await InitializeNotificationServiceAsync();

					timerService = new TimerService(NotificationService, ErrorOverlay);
					WizardService = new WizardService(ErrorOverlay);
					ClassData = new GradeClassData();

					AutoLockService = new AutoLockService();
					AutoLockService.AutoLockTriggered += OnAutoLockTriggered;
					AutoLockService.Start();

					_ = RunAutoBackupAsync();
					_ = CheckForUpdatesAtStartupAsync();
					_ = RunPreHeatingAsync();

					// 3. Switch from SplashScreen to the actual target Window on the UI thread
					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						if (isLicensed)
						{
							WindowService.OpenWindow<LaunchViewModel>();

							_ = Task.Run(async () =>
							{
								try
								{
									if (PathService != null)
									{
										await using var db = CreateDbContext();
										var seeder = new DatabaseSeeder(db, PathService);
										await seeder.SeedAllAsync();
										Debug.WriteLine("Authenticated startup seeding completed successfully.");
									}
								}
								catch (Exception ex)
								{
									Debug.WriteLine($"Startup seeding failed: {ex.Message}");
									ErrorOverlay.ShowNotice("Default starter data could not be seeded.", ex.ToString());
								}
							});
						}
						else
						{
							WindowService.OpenWindow<LicenseScreenViewModel>();
						}

						if (initialSettings != null && desktop.MainWindow != null)
						{
							SettingsApplierService.ApplyAll(initialSettings, desktop.MainWindow);
						}

						// Close the splash window safely after the new window is active
						splashScreen.Close();
					});
				});

				desktop.Exit += (sender, args) =>
				{
					try
					{
						SharedLibVLC?.Dispose();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"LibVLC disposal failed: {ex.Message}");
						ErrorOverlay.ShowNotice("Media engine cleanup encountered an error.", ex.ToString(), "Shutdown Notice");
					}

					try
					{
						LicenseSeat.LicenseSeat.Shutdown();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"LicenseSeat shutdown failed: {ex.Message}");
						ErrorOverlay.ShowNotice("License service shutdown encountered an error.", ex.ToString(), "Shutdown Notice");
					}

					try
					{
						NotificationService?.Dispose();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"NotificationService disposal failed: {ex.Message}");
						ErrorOverlay.ShowNotice("Notification service cleanup encountered an error.", ex.ToString(), "Shutdown Notice");
					}
				};
			}

			base.OnFrameworkInitializationCompleted();
		}

		#endregion

		#region Error Handling & Shutdown

		private static void RegisterGlobalCrashHandlers()
		{
			AppDomain.CurrentDomain.UnhandledException += (_, e) =>
			{
				var ex = e.ExceptionObject as Exception;
				Debug.WriteLine($"Unhandled AppDomain exception: {ex}");
				ErrorOverlay.ShowNotice(
					"An unexpected background error occurred.",
					ex?.ToString() ?? e.ExceptionObject?.ToString());
			};

			TaskScheduler.UnobservedTaskException += (_, e) =>
			{
				Debug.WriteLine($"Unobserved task exception: {e.Exception}");
				ErrorOverlay.ShowNotice(
					"A background task failed without being awaited.",
					e.Exception.ToString());
				e.SetObserved();
			};
		}

		private static async Task ShutdownFromStartupAsync(
			IClassicDesktopStyleApplicationLifetime desktop,
			SplashScreenView splashScreen)
		{
			await Dispatcher.UIThread.InvokeAsync(() =>
			{
				splashScreen.Close();
				desktop.Shutdown(1);
			});
		}

		#endregion

		#region Services and Startup Routing

		private static async Task HydrateAccountFromOfflineLicenseAsync()
		{
			try
			{
				if (AccountService == null || PathService == null)
					return;

				LocalLicenseData? license = LicenseStorageService.LoadLicense();
				if (license == null)
					return;

				bool hasAnyLicenseInfo =
					!string.IsNullOrWhiteSpace(license.FirstName) ||
					!string.IsNullOrWhiteSpace(license.LastName) ||
					!string.IsNullOrWhiteSpace(license.UserEmail) ||
					!string.IsNullOrWhiteSpace(license.Wilaya) ||
					!string.IsNullOrWhiteSpace(license.SchoolName) ||
					!string.IsNullOrWhiteSpace(license.Gender) ||
					license.NumberOfClasses > 0;

				if (!hasAnyLicenseInfo)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					// Adjust property names if AccountDataService exposes different setters
					if (string.IsNullOrWhiteSpace(AccountService.FirstName) && !string.IsNullOrWhiteSpace(license.FirstName))
						AccountService.FirstName = license.FirstName.Trim();

					if (string.IsNullOrWhiteSpace(AccountService.LastName) && !string.IsNullOrWhiteSpace(license.LastName))
						AccountService.LastName = license.LastName.Trim();

					if (string.IsNullOrWhiteSpace(AccountService.Wilaya) && !string.IsNullOrWhiteSpace(license.Wilaya))
						AccountService.Wilaya = license.Wilaya.Trim();

					if (AccountService.Schools.Count == 0 && !string.IsNullOrWhiteSpace(license.SchoolName))
						AccountService.Schools.Add(license.SchoolName.Trim());
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Offline license account hydration failed: {ex.Message}");
				ErrorOverlay.ShowNotice("Could not load teacher info from the offline license.", ex.ToString());
			}
		}

		private async Task<bool> CheckLicenseStatusAsync()
		{
			try
			{
				var localLicense = LicenseStorageService.LoadLicense();

				if (localLicense == null || string.IsNullOrWhiteSpace(localLicense.LicenseKey))
				{
					return false;
				}

				try
				{
					var validationResult = await LicenseSeat.LicenseSeat.Validate(localLicense.LicenseKey);
					bool isLicenseBound = validationResult?.License?.ActiveSeats == 1;

					if (validationResult != null && validationResult.Valid && isLicenseBound)
					{
						return true;
					}
					else
					{
						Debug.WriteLine("Server validation failed or hardware fingerprint mismatch. Clearing local license.");
						ClearInvalidLocalLicense();
						return false;
					}
				}
				catch (Exception networkEx)
				{
					Debug.WriteLine($"No internet connection or server unreachable ({networkEx.Message}). Checking local offline validity.");
					var (isValidOffline, _) = LicenseStorageService.ValidateOfflineLicense();
					return isValidOffline;
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"License check error: {ex.Message}");
				ErrorOverlay.ShowNotice("License validation encountered an error.", ex.ToString());
				return false;
			}
		}

		private void ClearInvalidLocalLicense()
		{
			try
			{
				LicenseStorageService.ClearLicense();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to clear local license: {ex.Message}");
				ErrorOverlay.ShowNotice("Could not clear an invalid local license file.", ex.ToString());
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
				ErrorOverlay.ShowNotice("Notifications could not be initialized.", ex.ToString());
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
				ErrorOverlay.ShowNotice("Automatic backup could not run.", ex.ToString());
			}
		}

		private static async Task CheckForUpdatesAtStartupAsync()
		{
			try
			{
				Debug.WriteLine("Starting startup update check...");
				using var updateService = new UpdateService(ErrorOverlay);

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
				ErrorOverlay.ShowNotice("Update check failed.", ex.ToString());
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
				ErrorOverlay.ShowNotice("Media player warm-up failed; audio/video will initialize on demand.", ex.ToString());
			}

			await PrewarmWebViewRuntimeAsync();
		}

		private static async Task PrewarmWebViewRuntimeAsync()
		{
			if (Interlocked.Exchange(ref _webViewPrewarmStarted, 1) != 0)
				return;

			try
			{
				string userDataFolder = Path.Combine(
					Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
					"TeacherCompanion",
					"WebView2");

				Directory.CreateDirectory(userDataFolder);

				// Plug in your Avalonia WebView wrapper's environment/runtime warm-up here
				// (e.g., CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder))
				// so every view sharing the runtime skips cold discovery.
				await Task.CompletedTask;

				Debug.WriteLine($"WebView runtime folder prepared at: {userDataFolder}");
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"WebView runtime pre-heating skipped: {ex.Message}");
			}
		}

		#endregion
	}
}
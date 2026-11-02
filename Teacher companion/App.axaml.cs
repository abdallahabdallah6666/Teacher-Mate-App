using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using DocumentFormat.OpenXml.Bibliography;
using LicenseSeat;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.IO;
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
					DbContext = new AppDbContext();
					try
					{
						DbContext.Database.EnsureCreated();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"Database initialization failed: {ex.Message}");
					}

					PathService = new PathService();
					PathService.InitializeStorage();

					SettingsService = new SettingsService(DbContext);
					SettingsApplierService = new SettingsApplierService();

					GeneralSettingsModel? initialSettings = null;
					try
					{
						initialSettings = await SettingsService.GetSettingsAsync();
					}
					catch (Exception ex)
					{
						Debug.WriteLine($"Failed to load initial settings from DB: {ex.Message}");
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

					WindowService = new WindowService();

					// Evaluate license validation state behind the splash screen
					bool isLicensed = await CheckLicenseStatusAsync();

					// Background Non-Mandatory Services
					_ = Task.Run(() =>
					{
						try
						{
							var indexer = new GuideIndexerService();
							indexer.IngestGuides(DbContext);
						}
						catch (Exception ex)
						{
							Debug.WriteLine($"Guide indexing failed: {ex.Message}");
						}

						try
						{
							AccountService = new AccountDataService();
							AccountService.LoadFromDb();
						}
						catch (Exception ex)
						{
							Debug.WriteLine($"Account service load failed: {ex.Message}");
						}
					});

					NotificationService = new NotificationService();
					await InitializeNotificationServiceAsync();

					timerService = new TimerService(NotificationService);
					WizardService = new WizardService();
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
									if (DbContext != null && PathService != null)
									{
										var seeder = new DatabaseSeeder(DbContext, PathService);
										await seeder.SeedAllAsync();
										Debug.WriteLine("Authenticated startup seeding completed successfully.");
									}
								}
								catch (Exception ex)
								{
									Debug.WriteLine($"Startup seeding failed: {ex.Message}");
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

			base.OnFrameworkInitializationCompleted();
		}

		#endregion

		#region Services and Startup Routing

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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;
using TeacherCompanion.Models;
using TeacherCompanion.Services;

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
        public static IActivityDataService ActivityDataService { get; private set; } = null!;
        public static IWindowService WindowService { get; private set; } = null!;
        public static ISettingsService SettingsService { get; private set; } = null!;
        public static ISettingsApplierService SettingsApplierService { get; private set; } = null!;

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);

            QuestPDF.Settings.License = LicenseType.Community;
        }

        // ==================================================================
        // AUTO LOCK
        // ==================================================================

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
                SettingsApplierService.ApplyLanguage(initialSettings.Language);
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
            ActivityDataService = new ActivityDataService();

            // ==============================================================
            // 6. WINDOW SERVICE & WINDOW-DEPENDENT SETTINGS
            // ==============================================================

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                WindowService = new WindowService();
                WindowService.OpenWindow<LaunchViewModel>();

                // Apply complete settings (including resolution & FlowDirection) to the active window
                if (initialSettings != null)
                {
                    SettingsApplierService.ApplyAll(initialSettings, desktop.MainWindow);
                }

                // ----------------------------------------------------------
                // Application exit cleanup
                // ----------------------------------------------------------

                desktop.Exit += (sender, args) =>
                {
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

            // Database pre-heating
            try
            {
                using var tempContext = new AppDbContext();
                if (tempContext.Database.CanConnect())
                {
                    _ = tempContext.Classrooms.Any();
                    _ = tempContext.MediaSupports.FirstOrDefault();
                    _ = tempContext.WordDictionaries.FirstOrDefault();
                }
                Debug.WriteLine("Database pre-heating complete.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Database pre-heating ignored: {ex.Message}");
            }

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

            // Local AI pre-heating
            try
            {
                string modelPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Assets",
                    "Models",
                    "qwen.gguf");

                LocalQwenAiService.Instance.InitializeModel(modelPath);
                Debug.WriteLine("Local Qwen AI pre-heating complete.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Local AI pre-heating ignored: {ex.Message}");
            }
        }
    }
}
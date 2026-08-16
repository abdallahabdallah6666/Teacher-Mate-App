using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using Teacher_companion.ViewModels;
using TeacherCompanion.Services;

namespace Teacher_companion
{
    public partial class App : Application
    {
        public static bool IsAppUnlocked { get; set; } = false;
        public static AccountDataService AccountService { get; private set; } = null!;
        public static IWizardService WizardService { get; private set; } = null!;
        public static AppDbContext DbContext { get; private set; } = null!;
        public static IAutoLockService AutoLockService { get; private set; } = null!;
        public static GradeClassData ClassData { get; private set; } = null!;
        public static TimerService timerService { get; private set; } = null!;
        public static NotificationService NotificationService { get; private set; } = null!;
        public static IActivityDataService ActivityDataService { get; private set; } = null!;
        public static IWindowService WindowService { get; private set; } = null!;

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
            QuestPDF.Settings.License = LicenseType.Community;
        }

        private void OnAutoLockTriggered()
        {
            Dispatcher.UIThread.InvokeAsync(() =>
            {
                // 1. Invalidate session
                IsAppUnlocked = false;

                // 2. Force navigate back to LaunchWindow which will boot up locked
                if (WindowService != null)
                {
                    WindowService.OpenWindow<ViewModels.LaunchViewModel>();
                }
            });
        }

        public override async void OnFrameworkInitializationCompleted()
        {
            // 1. Initialize DbContext instance FIRST
            DbContext = new AppDbContext();

            // 2. First-Run Guard: Ensure Database file, tables, and seed data exist
            try
            {
                DbContext.Database.EnsureCreated();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Database initialization/creation failed: {ex.Message}");
            }

            // 3. Initialize & Start AutoLockService (Safe now that DbContext is instantiated and created)
            AutoLockService = new AutoLockService();
            AutoLockService.AutoLockTriggered += OnAutoLockTriggered;
            AutoLockService.Start();

            // 4. Trigger Auto-Backup in background (now safe because DbContext is ready)
            _ = Task.Run(async () =>
            {
                var autoBackupService = new AutoBackupService();
                await autoBackupService.CheckAndRunAutoBackupAsync();
            });

            // 5. Initialize Domain Services
            AccountService = new AccountDataService();
            AccountService.LoadFromDb();

            // Initialize notification & timer services
            NotificationService = new NotificationService();
            await NotificationService.InitializeAsync();

            timerService = new TimerService(NotificationService);

            // Initialize database dependent application state
            WizardService = new WizardService();
            ClassData = new GradeClassData();
            ActivityDataService = new ActivityDataService();

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                WindowService = new WindowService();
                WindowService.OpenWindow<LaunchViewModel>();

                // Dispose NotificationService when the application exits
                desktop.Exit += (sender, args) =>
                {
                    NotificationService?.Dispose();
                };
            }

            // ====================================================================
            // SILENT BACKGROUND PRE-HEATING (Fire-and-forget using _ = Task.Run)
            // ====================================================================
            _ = Task.Run(() =>
            {
                // A. Database Pre-Heating (Using a short-lived thread-safe context instance)
                try
                {
                    using var tempContext = new AppDbContext();
                    if (tempContext.Database.CanConnect())
                    {
                        _ = tempContext.Classrooms.Any();
                        _ = tempContext.MediaSupports.FirstOrDefault();
                        _ = tempContext.WordDictionaries.FirstOrDefault();
                    }
                    Debug.WriteLine("Database pre-heating complete. Cold start eliminated safely.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Database pre-heating ignored safely: {ex.Message}");
                }

                // B. LibVLC Media Engine Pre-Heating
                try
                {
                    LibVLCSharp.Shared.Core.Initialize();
                    using var dummyVlc = new LibVLCSharp.Shared.LibVLC();
                    Debug.WriteLine("LibVLC pre-heating complete. Audio engine warm and ready.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"LibVLC pre-heating ignored safely: {ex.Message}");
                }

                // C. Local Qwen AI Model Pre-Heating
                try
                {
                    string modelPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Models", "qwen.gguf");
                    LocalQwenAiService.Instance.InitializeModel(modelPath);
                    Debug.WriteLine("Local Qwen AI pre-heating complete. Model resident in memory.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Local AI pre-heating ignored safely: {ex.Message}");
                }
            });

            base.OnFrameworkInitializationCompleted();
        }
    }
}
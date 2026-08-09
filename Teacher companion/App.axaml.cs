using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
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
        // 1. Declare the static properties
        public static IWizardService WizardService { get; private set; } = null!;
        public static AppDbContext DbContext { get; private set; } = null!;
        public static GradeClassData ClassData { get; private set; } = null!;

        // ADD THIS: Static access to your Activity Data Service
        public static IActivityDataService ActivityDataService { get; private set; } = null!;

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public override void OnFrameworkInitializationCompleted()
        {
            // 2. Initialize core app state before opening any windows
            DbContext = new AppDbContext();
            WizardService = new WizardService();
            ClassData = new GradeClassData(); // Instantiated exactly once here

            // ADD THIS: Instantiate ActivityDataService passing global DbContext
            ActivityDataService = new ActivityDataService(DbContext);

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                IWindowService windowService = new WindowService();
                windowService.OpenWindow<LaunchViewModel>();
            }

            // ====================================================================
            // SILENT BACKGROUND PRE-HEATING (EF Core + LibVLC + Local Qwen AI)
            // ====================================================================
            Task.Run(() =>
            {
                // A. Database Pre-Heating (Eliminates EF Core cold-start query lag)
                try
                {
                    if (DbContext.Database.CanConnect())
                    {
                        _ = DbContext.Classrooms.Any();
                        // Pre-heat new tables too
                        _ = DbContext.MediaSupports.FirstOrDefault();
                        _ = DbContext.WordDictionaries.FirstOrDefault();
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
                    // Load native C++ LibVLC binaries silently in background
                    LibVLCSharp.Shared.Core.Initialize();

                    // Warm up drivers & audio output devices in memory
                    using var dummyVlc = new LibVLCSharp.Shared.LibVLC();
                    Debug.WriteLine("LibVLC pre-heating complete. Audio engine warm and ready.");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"LibVLC pre-heating ignored safely: {ex.Message}");
                }

                // C. Local Qwen AI Model Pre-Heating (Eliminates LLM load lag on first prompt)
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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Styling;
using Microsoft.EntityFrameworkCore;
using System;
using System.Globalization;
using System.Threading.Tasks;
using Teacher_companion.Data;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
    // ==================================================================
    // SETTINGS DATA SERVICE INTERFACE
    // ==================================================================
    public interface ISettingsService
    {
        Task<GeneralSettingsModel> GetSettingsAsync();
        Task SaveSettingsAsync(GeneralSettingsModel settings);
    }

    // ==================================================================
    // SETTINGS DATA SERVICE IMPLEMENTATION
    // ==================================================================
    public class SettingsService : ISettingsService
    {
        private readonly AppDbContext _dbContext;

        public SettingsService(AppDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public async Task<GeneralSettingsModel> GetSettingsAsync()
        {
            try
            {
                var settings = await _dbContext.GeneralSettings.FirstOrDefaultAsync();

                if (settings == null)
                {
                    settings = new GeneralSettingsModel();
                    _dbContext.GeneralSettings.Add(settings);
                    await _dbContext.SaveChangesAsync();
                }

                return settings;
            }
            catch (Exception)
            {
                return new GeneralSettingsModel();
            }
        }

        public async Task SaveSettingsAsync(GeneralSettingsModel settings)
        {
            if (settings == null) return;

            try
            {
                var existing = await _dbContext.GeneralSettings.FirstOrDefaultAsync();

                if (existing == null)
                {
                    await _dbContext.GeneralSettings.AddAsync(settings);
                }
                else
                {
                    existing.Language = settings.Language;
                    existing.Theme = settings.Theme;
                    existing.ColorStyle = settings.ColorStyle;
                    existing.MasterAudioVolume = settings.MasterAudioVolume;
                    existing.Resolution = settings.Resolution;

                    _dbContext.GeneralSettings.Update(existing);
                }

                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save general settings: {ex.Message}");
            }
        }
    }

    // ==================================================================
    // SETTINGS APPLIER SERVICE INTERFACE
    // ==================================================================
    public interface ISettingsApplierService
    {
        void ApplyAll(GeneralSettingsModel settings, Window? mainWindow = null);
        void ApplyLanguage(AppLanguage language);
        void ApplyTheme(AppTheme theme);
        void ApplyColorStyle(ColorStyle style);
        void ApplyAudioVolume(int volume);
        void ApplyResolution(AppResolution resolution, Window? mainWindow = null);
    }

    // ==================================================================
    // SETTINGS APPLIER SERVICE IMPLEMENTATION
    // ==================================================================
    public class SettingsApplierService : ISettingsApplierService
    {
        public void ApplyAll(GeneralSettingsModel settings, Window? mainWindow = null)
        {
            ApplyTheme(settings.Theme);
            ApplyColorStyle(settings.ColorStyle);
            ApplyResolution(settings.Resolution, mainWindow);
            ApplyAudioVolume(settings.MasterAudioVolume);
            ApplyLanguage(settings.Language);
        }

        public void ApplyTheme(AppTheme theme)
        {
            if (Application.Current == null) return;

            Application.Current.RequestedThemeVariant = theme switch
            {
                AppTheme.Light => ThemeVariant.Light,
                AppTheme.Dark => ThemeVariant.Dark,
                AppTheme.System => ThemeVariant.Default,
                _ => ThemeVariant.Default
            };
        }

        public void ApplyColorStyle(ColorStyle style)
        {
            if (Application.Current == null) return;

            string hexColor = style switch
            {
                ColorStyle.Blue => "#2196F3",
                ColorStyle.Teal => "#009688",
                ColorStyle.Emerald => "#2ECC71",
                ColorStyle.Amber => "#FFC107",
                ColorStyle.Violet => "#9C27B0",
                _ => "#2196F3"
            };

            if (Color.TryParse(hexColor, out var color))
            {
                Application.Current.Resources["SystemAccentColor"] = color;
                Application.Current.Resources["SystemControlHighlightAccentBrush"] = new SolidColorBrush(color);
            }
        }

        public void ApplyResolution(AppResolution resolution, Window? mainWindow = null)
        {
            var targetWindow = mainWindow ?? GetActiveMainWindow();
            if (targetWindow == null) return;

            if (resolution == AppResolution.Fullscreen)
            {
                targetWindow.WindowState = WindowState.FullScreen;
                return;
            }

            targetWindow.WindowState = WindowState.Normal;
            (targetWindow.Width, targetWindow.Height) = resolution switch
            {
                AppResolution.Res_1280x720 => (1280, 720),
                AppResolution.Res_1366x768 => (1366, 768),
                AppResolution.Res_1600x900 => (1600, 900),
                AppResolution.Res_1920x1080 => (1920, 1080),
                _ => (1920, 1080)
            };

            targetWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        public void ApplyAudioVolume(int volume)
        {
            float normalizedVolume = Math.Clamp(volume, 0, 100) / 100f;
            // Pass normalizedVolume to your LibVLCSharp / audio engine instance here
        }

        public void ApplyLanguage(AppLanguage language)
        {
            string cultureCode = language switch
            {
                AppLanguage.French => "fr-FR",
                AppLanguage.Arabic => "ar-DZ",
                _ => "en-US"
            };

            var culture = new CultureInfo(cultureCode);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            if (Application.Current != null)
            {
                var targetWindow = GetActiveMainWindow();
                if (targetWindow != null)
                {
                    targetWindow.FlowDirection = language == AppLanguage.Arabic
                        ? FlowDirection.RightToLeft
                        : FlowDirection.LeftToRight;
                }
            }
        }

        private Window? GetActiveMainWindow()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                return desktop.MainWindow;
            }
            return null;
        }
    }
}
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Styling;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
        void ApplyTheme(AppTheme theme);
        void ApplyColorStyle(ColorStyle style);
        void ApplyAudioVolume(int volume);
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
            ApplyAudioVolume(settings.MasterAudioVolume);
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
            ApplyColorStyle(ColorStyle.Blue);
        }

        public void ApplyColorStyle(ColorStyle style)
        {
            var appResources = Application.Current?.Resources;
            if (appResources == null) return;

            bool isDark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

            var paletteBrushes = style switch
            {
                ColorStyle.Teal => new Dictionary<string, string>
                {
                    ["AccentBrush"] = isDark ? "#00D2FF" : "#0D9488",
                    ["AccentHoverBrush"] = "#14B8A6",
                    ["AccentSelectedBrush"] = "#0F766E",
                    ["AccentLightBrush"] = isDark ? "#1F2937" : "#5EEAD4",
                    ["AccentDarkBrush"] = "#115E59",
                    ["AccentTextBrush"] = "#FFFFFF",
                    ["InfoBrush"] = isDark ? "#00D2FF" : "#0D9488",
                    ["CardBorderBrush"] = isDark ? "#1F2937" : "#2DD4BF",
                    ["BorderBrush"] = isDark ? "#334155" : "#0F766E",
                    ["ControlBorderBrush"] = isDark ? "#374151" : "#14B8A6"
                },
                ColorStyle.Emerald => new Dictionary<string, string>
                {
                    ["AccentBrush"] = "#059669",
                    ["AccentHoverBrush"] = "#10B981",
                    ["AccentSelectedBrush"] = "#047857",
                    ["AccentLightBrush"] = isDark ? "#1F2937" : "#6EE7B7",
                    ["AccentDarkBrush"] = "#065F46",
                    ["AccentTextBrush"] = "#FFFFFF",
                    ["InfoBrush"] = "#059669",
                    ["CardBorderBrush"] = isDark ? "#1F2937" : "#34D399",
                    ["BorderBrush"] = isDark ? "#334155" : "#047857",
                    ["ControlBorderBrush"] = isDark ? "#374151" : "#10B981"
                },
                ColorStyle.Amber => new Dictionary<string, string>
                {
                    ["AccentBrush"] = "#D97706",
                    ["AccentHoverBrush"] = "#F59E0B",
                    ["AccentSelectedBrush"] = "#B45309",
                    ["AccentLightBrush"] = isDark ? "#1F2937" : "#FCD34D",
                    ["AccentDarkBrush"] = "#92400E",
                    ["AccentTextBrush"] = "#FFFFFF",
                    ["InfoBrush"] = "#D97706",
                    ["CardBorderBrush"] = isDark ? "#1F2937" : "#FBBF24",
                    ["BorderBrush"] = isDark ? "#334155" : "#B45309",
                    ["ControlBorderBrush"] = isDark ? "#374151" : "#F59E0B"
                },
                ColorStyle.Violet => new Dictionary<string, string>
                {
                    ["AccentBrush"] = "#7C3AED",
                    ["AccentHoverBrush"] = "#8B5CF6",
                    ["AccentSelectedBrush"] = "#6D28D9",
                    ["AccentLightBrush"] = isDark ? "#1F2937" : "#C4B5FD",
                    ["AccentDarkBrush"] = "#5B21B6",
                    ["AccentTextBrush"] = "#FFFFFF",
                    ["InfoBrush"] = "#7C3AED",
                    ["CardBorderBrush"] = isDark ? "#1F2937" : "#A78BFA",
                    ["BorderBrush"] = isDark ? "#334155" : "#6D28D9",
                    ["ControlBorderBrush"] = isDark ? "#374151" : "#8B5CF6"
                },
                _ => new Dictionary<string, string> // Default Blue
                {
                    ["AccentBrush"] = isDark ? "#00D2FF" : "#0284C7",
                    ["AccentHoverBrush"] = "#38BDF8",
                    ["AccentSelectedBrush"] = "#2563EB",
                    ["AccentLightBrush"] = isDark ? "#334155" : "#94A3B8",
                    ["AccentDarkBrush"] = isDark ? "#1F2937" : "#64748B",
                    ["AccentTextBrush"] = "#FFFFFF",
                    ["InfoBrush"] = isDark ? "#00D2FF" : "#0284C7",
                    ["CardBorderBrush"] = isDark ? "#1F2937" : "#94A3B8",
                    ["BorderBrush"] = isDark ? "#334155" : "#CBD5E1",
                    ["ControlBorderBrush"] = isDark ? "#374151" : "#CBD5E1"
                }
            };

            foreach (var kvp in paletteBrushes)
            {
                if (Color.TryParse(kvp.Value, out var brushColor))
                {
                    appResources[kvp.Key] = new SolidColorBrush(brushColor);
                }
            }

            if (Color.TryParse(paletteBrushes["AccentBrush"], out var accentColor))
            {
                appResources["SystemAccentColor"] = accentColor;
                appResources["SystemControlHighlightAccentBrush"] = new SolidColorBrush(accentColor);
            }
        }

        private Window? GetActiveOrTopWindow()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                foreach (var window in desktop.Windows)
                {
                    if (window.IsActive)
                    {
                        return window;
                    }
                }

                return desktop.Windows.LastOrDefault() ?? desktop.MainWindow;
            }
            return null;
        }

        public void ApplyAudioVolume(int volume)
        {
            float normalizedVolume = Math.Clamp(volume, 0, 100) / 100f;
            // Pass normalizedVolume to your LibVLCSharp / audio engine instance here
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
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using System;
using System.Linq;
using Teacher_companion.Data;
using Teacher_companion.ViewModels;
using Teacher_companion.Views;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
    public interface IAutoLockService
    {
        void Start();
        void Stop();
        void ResetActivity();
        event Action? AutoLockTriggered;
    }

    public class AutoLockService : IAutoLockService
    {
        private readonly DispatcherTimer _timer;
        private DateTime _lastActivityTime;
        private TimeSpan _autoLockDuration = TimeSpan.FromMinutes(5);
        private bool _isEnabled;

        public event Action? AutoLockTriggered;

        public AutoLockService()
        {
            _lastActivityTime = DateTime.Now;
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5) // Check every 5 seconds
            };
            _timer.Tick += OnTimerTick;
        }

        public void Start()
        {
            LoadDuration();
            _lastActivityTime = DateTime.Now;
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
            _isEnabled = false;
        }

        public void ResetActivity()
        {
            _lastActivityTime = DateTime.Now;
        }

        private void LoadDuration()
        {
            try
            {
                // Fresh short-lived context for reading lock duration
                using var dbContext = new AppDbContext();
                var security = dbContext.SecuritySettings.FirstOrDefault();

                if (security == null || string.IsNullOrWhiteSpace(security.PasswordHash) || security.AutoLockDuration == AutoLockDuration.Never)
                {
                    _isEnabled = false;
                    return;
                }

                _isEnabled = true;
                _autoLockDuration = security.AutoLockDuration switch
                {
                    AutoLockDuration.Minutes_1 => TimeSpan.FromMinutes(1),
                    AutoLockDuration.Minutes_5 => TimeSpan.FromMinutes(5),
                    AutoLockDuration.Minutes_15 => TimeSpan.FromMinutes(15),
                    AutoLockDuration.Hour_1 => TimeSpan.FromHours(1),
                    _ => TimeSpan.FromMinutes(5)
                };
            }
            catch
            {
                _isEnabled = false;
            }
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            if (!_isEnabled) return;

            if (DateTime.Now - _lastActivityTime > _autoLockDuration)
            {
                _timer.Stop();
                _isEnabled = false;

                AutoLockTriggered?.Invoke();

                // Force lock state and switch to Launch Window safely on the UI thread
                Dispatcher.UIThread.Invoke(() =>
                {
                    App.IsAppUnlocked = false;

                    if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                    {
                        // 1. Open the Login/Launch Window FIRST so the app stays alive
                        var windowService = new WindowService();
                        var launchWindow = new LaunchWindow();
                        launchWindow.DataContext = new LaunchViewModel(windowService);
                        desktop.MainWindow = launchWindow;
                        launchWindow.Show();

                        // 2. Now safely close all the other older workspace windows
                        var windowsToClose = desktop.Windows.Where(w => w != launchWindow).ToList();
                        foreach (var window in windowsToClose)
                        {
                            window.Close();
                        }
                    }
                });
            }
        }
    }
}
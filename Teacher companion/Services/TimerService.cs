using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Teacher_companion.Services
{
    #region Models

    public partial class AlarmItem : ObservableObject
    {
        [ObservableProperty] private string _name = string.Empty;
        [ObservableProperty] private TimeSpan _time;
        [ObservableProperty] private bool _isEnabled = true;

        public string FormattedTime => DateTime.Today.Add(Time).ToString("hh:mm tt");

        partial void OnTimeChanged(TimeSpan value) => OnPropertyChanged(nameof(FormattedTime));
    }

    #endregion

    public partial class TimerService : ObservableObject
    {
        #region Fields & Constructor

        private readonly DispatcherTimer _clockTimer;
        private readonly DispatcherTimer _stopwatchUiTimer;
        private readonly Stopwatch _stopwatch = new();
        private readonly NotificationService? _notificationService;

        private DateTime? _timerEndTime;
        private int _lastTriggeredMinute = -1;
        private readonly HashSet<AlarmItem> _triggeredAlarmsThisMinute = new();

        private static readonly string AlarmsFilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "alarms.json");

        public TimerService(NotificationService? notificationService = null)
        {
            _notificationService = notificationService;

            // Clock & Countdown Timer Dispatcher (1-second tick interval)
            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += OnClockTick;
            _clockTimer.Start();

            // High-Frequency Stopwatch UI Dispatcher (~30 FPS refresh rate)
            _stopwatchUiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _stopwatchUiTimer.Tick += OnStopwatchUiTick;

            LoadAlarms();
        }

        #endregion

        #region Timer Tab

        [ObservableProperty] private TimeSpan _timerRemaining = TimeSpan.FromMinutes(1);
        [ObservableProperty] private bool _isTimerRunning;
        [ObservableProperty] private string _formattedTimer = "01:00";

        partial void OnIsTimerRunningChanged(bool value)
        {
            if (value)
            {
                _timerEndTime = DateTime.UtcNow.Add(TimerRemaining);
            }
            else
            {
                _timerEndTime = null;
            }
        }

        private void OnClockTick(object? sender, EventArgs e)
        {
            UpdateCountdownTimer();
            CheckAlarms();
        }

        private void UpdateCountdownTimer()
        {
            if (!IsTimerRunning || _timerEndTime == null) return;

            var remaining = _timerEndTime.Value - DateTime.UtcNow;

            if (remaining <= TimeSpan.Zero)
            {
                TimerRemaining = TimeSpan.Zero;
                FormattedTimer = FormatTimeSpan(TimeSpan.Zero);
                IsTimerRunning = false;

                _ = _notificationService?.SendNotificationAsync("Timer Finished", "Time's up!");
            }
            else
            {
                TimerRemaining = remaining;
                FormattedTimer = FormatTimeSpan(remaining);
            }
        }

        [RelayCommand]
        public void ToggleTimer()
        {
            if (TimerRemaining <= TimeSpan.Zero) return;
            IsTimerRunning = !IsTimerRunning;
        }

        [RelayCommand]
        public void AdjustTimer(object? deltaSecondsParam)
        {
            if (IsTimerRunning) return;

            int deltaSeconds = 10;
            if (deltaSecondsParam is int intVal) deltaSeconds = intVal;
            else if (deltaSecondsParam is string strVal && int.TryParse(strVal, out int parsed)) deltaSeconds = parsed;

            double newTotalSeconds = Math.Clamp(TimerRemaining.TotalSeconds + deltaSeconds, 1, 10800); // Max 3 hours

            TimerRemaining = TimeSpan.FromSeconds(newTotalSeconds);
            FormattedTimer = FormatTimeSpan(TimerRemaining);
        }

        [RelayCommand]
        public void ResetTimer(object? minutesParam)
        {
            int minutes = 3;
            if (minutesParam is int intVal) minutes = intVal;
            else if (minutesParam is string strVal && int.TryParse(strVal, out int parsed)) minutes = parsed;

            IsTimerRunning = false;
            TimerRemaining = TimeSpan.FromMinutes(Math.Max(1, minutes));
            FormattedTimer = FormatTimeSpan(TimerRemaining);
        }

        private static string FormatTimeSpan(TimeSpan ts)
        {
            return ts.TotalHours >= 1 ? ts.ToString(@"hh\:mm\:ss") : ts.ToString(@"mm\:ss");
        }

        #endregion

        #region Stopwatch Tab

        [ObservableProperty] private TimeSpan _stopwatchElapsed = TimeSpan.Zero;
        [ObservableProperty] private bool _isStopwatchRunning;
        [ObservableProperty] private string _formattedStopwatch = "00:00.0";
        [ObservableProperty] private ObservableCollection<string> _laps = new();

        private void OnStopwatchUiTick(object? sender, EventArgs e)
        {
            StopwatchElapsed = _stopwatch.Elapsed;
            FormattedStopwatch = StopwatchElapsed.ToString(@"mm\:ss\.f");
        }

        [RelayCommand]
        public void ToggleStopwatch()
        {
            if (_stopwatch.IsRunning)
            {
                _stopwatch.Stop();
                _stopwatchUiTimer.Stop();
                IsStopwatchRunning = false;
            }
            else
            {
                _stopwatch.Start();
                _stopwatchUiTimer.Start();
                IsStopwatchRunning = true;
            }
        }

        [RelayCommand]
        public void RecordLap()
        {
            if (_stopwatch.Elapsed > TimeSpan.Zero)
            {
                Laps.Insert(0, $"Lap {Laps.Count + 1} — {FormattedStopwatch}");
            }
        }

        [RelayCommand]
        public void ResetStopwatch()
        {
            _stopwatch.Reset();
            _stopwatchUiTimer.Stop();
            IsStopwatchRunning = false;
            StopwatchElapsed = TimeSpan.Zero;
            FormattedStopwatch = "00:00.0";
            Laps.Clear();
        }

        #endregion

        #region Alarms Tab

        [ObservableProperty] private ObservableCollection<AlarmItem> _alarms = new();
        [ObservableProperty] private string _newAlarmName = string.Empty;
        [ObservableProperty] private TimeSpan _newAlarmTime = DateTime.Now.TimeOfDay;
        [ObservableProperty] private bool _isAddingAlarm;

        private void CheckAlarms()
        {
            var now = DateTime.Now;
            int currentMinute = (int)now.TimeOfDay.TotalMinutes;

            if (_lastTriggeredMinute != currentMinute)
            {
                _lastTriggeredMinute = currentMinute;
                _triggeredAlarmsThisMinute.Clear();
            }

            foreach (var alarm in Alarms)
            {
                if (alarm.IsEnabled &&
                    alarm.Time.Hours == now.Hour &&
                    alarm.Time.Minutes == now.Minute &&
                    !_triggeredAlarmsThisMinute.Contains(alarm))
                {
                    _triggeredAlarmsThisMinute.Add(alarm);
                    _ = _notificationService?.SendNotificationAsync("Alarm", $"Alarm: {alarm.Name}");
                }
            }
        }

        private void LoadAlarms()
        {
            try
            {
                if (File.Exists(AlarmsFilePath))
                {
                    string json = File.ReadAllText(AlarmsFilePath);
                    var loadedAlarms = JsonSerializer.Deserialize<List<AlarmItem>>(json);
                    if (loadedAlarms != null)
                    {
                        Alarms.Clear();
                        foreach (var alarm in loadedAlarms)
                        {
                            RegisterAlarmEvents(alarm);
                            Alarms.Add(alarm);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[TimerService] Failed to load alarms: {ex.Message}");
            }
        }

        public void SaveAlarms()
        {
            try
            {
                string json = JsonSerializer.Serialize(Alarms);
                File.WriteAllText(AlarmsFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[TimerService] Failed to save alarms: {ex.Message}");
            }
        }

        private void RegisterAlarmEvents(AlarmItem alarm)
        {
            alarm.PropertyChanged -= OnAlarmPropertyChanged;
            alarm.PropertyChanged += OnAlarmPropertyChanged;
        }

        private void OnAlarmPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            SaveAlarms();
        }

        [RelayCommand]
        public void OpenAddAlarmForm()
        {
            NewAlarmName = string.Empty;
            NewAlarmTime = DateTime.Now.TimeOfDay;
            IsAddingAlarm = true;
        }

        [RelayCommand]
        public void CancelAddAlarm()
        {
            IsAddingAlarm = false;
        }

        [RelayCommand]
        public void AddAlarm()
        {
            if (Alarms.Count >= 10) return;

            string name = string.IsNullOrWhiteSpace(NewAlarmName) ? "Alarm" : NewAlarmName.Trim();

            var alarm = new AlarmItem
            {
                Name = name,
                Time = NewAlarmTime,
                IsEnabled = true
            };

            RegisterAlarmEvents(alarm);
            Alarms.Add(alarm);
            SaveAlarms();

            NewAlarmName = string.Empty;
            IsAddingAlarm = false;
        }

        [RelayCommand]
        public void RemoveAlarm(AlarmItem alarm)
        {
            alarm.PropertyChanged -= OnAlarmPropertyChanged;
            Alarms.Remove(alarm);
            SaveAlarms();
        }

        #endregion
    }
}
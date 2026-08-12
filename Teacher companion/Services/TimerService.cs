using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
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
    }

    #endregion

    public partial class TimerService : ObservableObject
    {
        #region Fields & Constructor

        private readonly DispatcherTimer _clockTimer;
        private readonly DispatcherTimer _stopwatchTimer;
        private readonly NotificationService? _notificationService;
        private int _lastAlarmTriggeredMinute = -1;

        public TimerService(NotificationService? notificationService = null)
        {
            _notificationService = notificationService;

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (s, e) =>
            {
                if (IsTimerRunning)
                {
                    if (TimerRemaining.TotalSeconds > 0)
                    {
                        TimerRemaining = TimerRemaining.Subtract(TimeSpan.FromSeconds(1));
                        FormattedTimer = TimerRemaining.ToString(@"mm\:ss");

                        // Trigger sound when reaching 00:00
                        if (TimerRemaining.TotalSeconds == 0)
                        {
                            IsTimerRunning = false;
                            _ = _notificationService?.SendNotificationAsync("Timer Finished", "Time's up!");
                        }
                    }
                    else
                    {
                        IsTimerRunning = false;
                    }
                }

                CheckAlarms();
            };
            _clockTimer.Start();

            _stopwatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _stopwatchTimer.Tick += (s, e) =>
            {
                StopwatchElapsed = StopwatchElapsed.Add(TimeSpan.FromMilliseconds(100));
                FormattedStopwatch = StopwatchElapsed.ToString(@"mm\:ss\.f");
            };

            LoadAlarms();
        }

        #endregion

        #region Timer Tab

        [ObservableProperty] private TimeSpan _timerRemaining = TimeSpan.FromMinutes(1);
        [ObservableProperty] private bool _isTimerRunning;
        [ObservableProperty] private string _formattedTimer = "01:00";

        [RelayCommand]
        public void ToggleTimer()
        {
            IsTimerRunning = !IsTimerRunning;
        }

        [RelayCommand]
        public void AdjustTimer(object? deltaSecondsParam)
        {
            if (IsTimerRunning) return;

            int deltaSeconds = 10;
            if (deltaSecondsParam is int intVal) deltaSeconds = intVal;
            else if (deltaSecondsParam is string strVal && int.TryParse(strVal, out int parsed)) deltaSeconds = parsed;

            double newTotalSeconds = Math.Clamp(TimerRemaining.TotalSeconds + deltaSeconds, 1, 10800);

            TimerRemaining = TimeSpan.FromSeconds(newTotalSeconds);
            FormattedTimer = TimerRemaining.ToString(@"mm\:ss");
        }

        [RelayCommand]
        public void ResetTimer(object? minutesParam)
        {
            int minutes = 3;

            if (minutesParam is int intVal) minutes = intVal;
            else if (minutesParam is string strVal && int.TryParse(strVal, out int parsed)) minutes = parsed;

            IsTimerRunning = false;
            TimerRemaining = TimeSpan.FromMinutes(Math.Max(1, minutes));
            FormattedTimer = TimerRemaining.ToString(@"mm\:ss");
        }

        #endregion

        #region Stopwatch Tab

        [ObservableProperty] private TimeSpan _stopwatchElapsed = TimeSpan.Zero;
        [ObservableProperty] private bool _isStopwatchRunning;
        [ObservableProperty] private string _formattedStopwatch = "00:00.0";
        [ObservableProperty] private ObservableCollection<string> _laps = new();

        [RelayCommand]
        public void ToggleStopwatch()
        {
            if (IsStopwatchRunning) { _stopwatchTimer.Stop(); IsStopwatchRunning = false; }
            else { _stopwatchTimer.Start(); IsStopwatchRunning = true; }
        }

        [RelayCommand]
        public void RecordLap()
        {
            if (StopwatchElapsed > TimeSpan.Zero)
            {
                Laps.Insert(0, $"Lap {Laps.Count + 1} — {FormattedStopwatch}");
            }
        }

        [RelayCommand]
        public void ResetStopwatch()
        {
            _stopwatchTimer.Stop();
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

        private static readonly string AlarmsFilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "alarms.json");

        private void CheckAlarms()
        {
            var now = DateTime.Now.TimeOfDay;
            int currentMinute = (int)now.TotalMinutes;

            if (_lastAlarmTriggeredMinute == currentMinute) return;

            foreach (var alarm in Alarms)
            {
                if (alarm.IsEnabled &&
                    alarm.Time.Hours == now.Hours &&
                    alarm.Time.Minutes == now.Minutes)
                {
                    _lastAlarmTriggeredMinute = currentMinute;
                    _ = _notificationService?.SendNotificationAsync("Alarm", $"Alarm: {alarm.Name}");
                    break;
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
                        Alarms = new ObservableCollection<AlarmItem>(loadedAlarms);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to load alarms: {ex.Message}");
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
                Debug.WriteLine($"Failed to save alarms: {ex.Message}");
            }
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

            Alarms.Add(new AlarmItem
            {
                Name = name,
                Time = NewAlarmTime,
                IsEnabled = true
            });

            SaveAlarms();

            NewAlarmName = string.Empty;
            IsAddingAlarm = false;
        }

        [RelayCommand]
        public void RemoveAlarm(AlarmItem alarm)
        {
            Alarms.Remove(alarm);
            SaveAlarms();
        }

        #endregion
    }
}
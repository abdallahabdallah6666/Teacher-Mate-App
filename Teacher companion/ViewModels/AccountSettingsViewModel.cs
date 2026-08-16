using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
    public partial class AccountSettingsViewModel : ViewModelBase
    {
        private readonly IWindowService _windowService;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SelectedAvatarPath))]
        [NotifyPropertyChangedFor(nameof(SelectedAvatarBitmap))]
        private AvatarType _selectedAvatar = AvatarType.Avatar4;

        [ObservableProperty]
        private bool _isAvatarFlyoutOpen;

        [ObservableProperty]
        private string _firstName = string.Empty;

        [ObservableProperty]
        private string _lastName = string.Empty;

        [ObservableProperty]
        private string _wilaya = string.Empty;

        [ObservableProperty]
        private string _newSchoolName = string.Empty;

        /// <summary>
        /// Relative path to the asset folder.
        /// </summary>
        public string SelectedAvatarPath => SelectedAvatar switch
        {
            AvatarType.Avatar1 => "Assets/Avatars/male_1.png",
            AvatarType.Avatar2 => "Assets/Avatars/male_2.png",
            AvatarType.Avatar3 => "Assets/Avatars/male_3.png",
            AvatarType.Avatar4 => "Assets/Avatars/female_1.png",
            AvatarType.Avatar5 => "Assets/Avatars/female_2.png",
            AvatarType.Avatar6 => "Assets/Avatars/female_3.png",
            _ => "Assets/Avatars/female_1.png"
        };

        /// <summary>
        /// Loads the image bitmap dynamically from Embedded Resources or output disk.
        /// </summary>
        public Bitmap? SelectedAvatarBitmap
        {
            get
            {
                try
                {
                    string relativePath = SelectedAvatarPath.TrimStart('/');

                    // 1. Try resolving automatically via executing assembly name
                    string? assemblyName = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name;
                    var resourceUri = new Uri($"avares://{assemblyName}/{relativePath}");

                    if (AssetLoader.Exists(resourceUri))
                    {
                        using var stream = AssetLoader.Open(resourceUri);
                        return new Bitmap(stream);
                    }

                    // 2. Fallback: Try physical disk path from BaseDirectory
                    string fullDiskPath = System.IO.Path.Combine(AppContext.BaseDirectory, relativePath);
                    if (System.IO.File.Exists(fullDiskPath))
                    {
                        return new Bitmap(fullDiskPath);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error loading avatar bitmap: {ex.Message}");
                }

                return null;
            }
        }

        public ObservableCollection<string> Schools { get; } = new();

        public AccountSettingsViewModel(IWindowService? windowService = null)
        {
            _windowService = windowService ?? App.WindowService;
            _ = LoadAccountSettingsAsync();
        }

        private async Task LoadAccountSettingsAsync()
        {
            try
            {
                var settingsData = await RunDbAsync(db =>
                {
                    var settings = db.AccountSettings.AsNoTracking().FirstOrDefault();
                    if (settings == null) return null;

                    return new
                    {
                        FirstName = settings.FirstName ?? string.Empty,
                        LastName = settings.LastName ?? string.Empty,
                        Wilaya = settings.Wilaya ?? string.Empty,
                        Avatar = settings.Avatar,
                        Schools = settings.Schools?.Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? new List<string>()
                    };
                });

                if (settingsData != null)
                {
                    FirstName = settingsData.FirstName;
                    LastName = settingsData.LastName;
                    Wilaya = settingsData.Wilaya;
                    SelectedAvatar = settingsData.Avatar;

                    Schools.Clear();
                    foreach (var school in settingsData.Schools)
                    {
                        Schools.Add(school);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading account settings: {ex.Message}");
            }
        }

        [RelayCommand]
        private void SelectAvatar(AvatarType avatar)
        {
            SelectedAvatar = avatar;
            IsAvatarFlyoutOpen = false;
        }

        [RelayCommand]
        private void AddSchool()
        {
            if (!string.IsNullOrWhiteSpace(NewSchoolName))
            {
                var trimmed = NewSchoolName.Trim();
                if (!Schools.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    Schools.Add(trimmed);
                }
                NewSchoolName = string.Empty;
            }
        }

        [RelayCommand]
        private void RemoveSchool(string? schoolName)
        {
            if (!string.IsNullOrWhiteSpace(schoolName) && Schools.Contains(schoolName))
            {
                Schools.Remove(schoolName);
            }
        }

        [RelayCommand]
        private async Task SaveAccountSettingsAsync()
        {
            try
            {
                // Snapshot UI properties on the UI thread before background DB execution
                string firstName = FirstName.Trim();
                string lastName = LastName.Trim();
                string wilaya = Wilaya.Trim();
                AvatarType avatar = SelectedAvatar;
                List<string> schoolList = Schools.ToList();

                await RunDbAsync(db =>
                {
                    var settings = db.AccountSettings.FirstOrDefault();
                    if (settings == null)
                    {
                        settings = new AccountSettingsModel();
                        db.AccountSettings.Add(settings);
                    }

                    settings.FirstName = firstName;
                    settings.LastName = lastName;
                    settings.Wilaya = wilaya;
                    settings.Avatar = avatar;
                    settings.Schools = schoolList;

                    db.SaveChanges();
                });

                App.AccountService?.LoadFromDb();
                GoBackToSettingsHub();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving account settings: {ex.Message}");
            }
        }

        [RelayCommand]
        private void GoBackToSettingsHub()
        {
            _windowService?.OpenWindow<SettingsHubViewModel>();
            _windowService?.CloseCurrentWindow(this);
        }
    }
}
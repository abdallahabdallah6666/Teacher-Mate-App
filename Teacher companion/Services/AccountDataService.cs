using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
    public partial class AccountDataService : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(FullName))]
        private string _firstName = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(FullName))]
        private string _lastName = string.Empty;

        [ObservableProperty]
        private string _wilaya = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SelectedAvatarPath))]
        [NotifyPropertyChangedFor(nameof(SelectedAvatarBitmap))]
        private AvatarType _selectedAvatar = AvatarType.Avatar4;

        public string FullName => $"{FirstName} {LastName}".Trim();

        public ObservableCollection<string> Schools { get; } = new();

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

        public Bitmap? SelectedAvatarBitmap
        {
            get
            {
                try
                {
                    string relativePath = SelectedAvatarPath.TrimStart('/');
                    string? assemblyName = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name;
                    var resourceUri = new Uri($"avares://{assemblyName}/{relativePath}");

                    if (AssetLoader.Exists(resourceUri))
                    {
                        using var stream = AssetLoader.Open(resourceUri);
                        return new Bitmap(stream);
                    }

                    string fullDiskPath = Path.Combine(AppContext.BaseDirectory, relativePath);
                    if (File.Exists(fullDiskPath))
                    {
                        return new Bitmap(fullDiskPath);
                    }
                }
                catch
                {
                    // Fallback to null if image loading fails
                }

                return null;
            }
        }

        /// <summary>
        /// Reads the account record from the database and loads values into memory fields.
        /// Call this once on application startup.
        /// </summary>
        public void LoadFromDb()
        {
            try
            {
                var db = App.DbContext;
                if (db == null) return;

                var settings = db.AccountSettings.FirstOrDefault();
                if (settings == null) return;

                // Transfer database values directly into in-memory properties
                FirstName = settings.FirstName ?? string.Empty;
                LastName = settings.LastName ?? string.Empty;
                Wilaya = settings.Wilaya ?? string.Empty;
                SelectedAvatar = settings.Avatar;

                Schools.Clear();
                if (settings.Schools != null)
                {
                    foreach (var school in settings.Schools)
                    {
                        if (!string.IsNullOrWhiteSpace(school))
                        {
                            Schools.Add(school.Trim());
                        }
                    }
                }
            }
            catch
            {
                // Fields remain initialized to their safe default values if DB access fails
            }
        }
    }
}
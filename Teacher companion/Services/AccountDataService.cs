using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using Teacher_companion.Data;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public partial class AccountDataService : ObservableObject
	{
		private readonly IErrorOverlayService _errorOverlay = ErrorOverlayService.Instance;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(FullName))]
		private string _firstName = string.Empty;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(FullName))]
		private string _lastName = string.Empty;

		[ObservableProperty]
		private string _wilaya = string.Empty;

		[ObservableProperty]
		private string _licenseKey = string.Empty;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SelectedAvatarPath))]
		private AvatarType _selectedAvatar = AvatarType.Avatar4;

		private Bitmap? _selectedAvatarBitmap;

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

		public Bitmap? SelectedAvatarBitmap => _selectedAvatarBitmap ??= LoadAvatarBitmap();

		partial void OnSelectedAvatarChanged(AvatarType value)
		{
			_selectedAvatarBitmap?.Dispose();
			_selectedAvatarBitmap = LoadAvatarBitmap();
			OnPropertyChanged(nameof(SelectedAvatarBitmap));
		}

		private Bitmap? LoadAvatarBitmap()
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
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load avatar bitmap: {ex.Message}");
				_errorOverlay.ShowNotice(
					"Could not load the profile avatar image.",
					ex.ToString(),
					"Avatar Notice");
			}

			return null;
		}

		/// <summary>
		/// Reads the account record from the database using a fresh short-lived DbContext.
		/// </summary>
		public void LoadFromDb()
		{
			try
			{
				// Fresh short-lived instance prevents ObjectDisposedException
				using var db = new AppDbContext();

				var settings = db.AccountSettings.FirstOrDefault();
				if (settings == null) return;

				FirstName = settings.FirstName ?? string.Empty;
				LastName = settings.LastName ?? string.Empty;
				Wilaya = settings.Wilaya ?? string.Empty;
				LicenseKey = settings.LicenseKey ?? string.Empty;
				SelectedAvatar = settings.Avatar;

				Schools.Clear();
				if (!string.IsNullOrWhiteSpace(settings.School))
				{
					Schools.Add(settings.School.Trim());
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load account settings from DB: {ex.Message}");
				_errorOverlay.ShowNotice(
					"Could not refresh account details from the database.",
					ex.ToString(),
					"Account Notice");
			}
		}
	}
}
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Teacher_companion.Data;
using TeacherCompanion.Models;

namespace Teacher_companion.Services
{
	public partial class AccountDataService : ObservableObject
	{
		private readonly IErrorOverlayService _errorOverlayService;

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

		public AccountDataService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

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
			var previousBitmap = _selectedAvatarBitmap;
			_selectedAvatarBitmap = LoadAvatarBitmap();
			previousBitmap?.Dispose();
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
				_errorOverlayService.ShowNotice(
					"Could not load the profile avatar image.",
					details: ex.ToString(),
					title: "Avatar Notice");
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

				string firstName = settings.FirstName ?? string.Empty;
				string lastName = settings.LastName ?? string.Empty;
				string wilaya = settings.Wilaya ?? string.Empty;
				string licenseKey = settings.LicenseKey ?? string.Empty;
				AvatarType avatar = settings.Avatar;
				string? school = string.IsNullOrWhiteSpace(settings.School) ? null : settings.School.Trim();

				void Apply()
				{
					FirstName = firstName;
					LastName = lastName;
					Wilaya = wilaya;
					LicenseKey = licenseKey;
					SelectedAvatar = avatar;

					Schools.Clear();
					if (school != null)
					{
						Schools.Add(school);
					}
				}

				if (Dispatcher.UIThread.CheckAccess())
				{
					Apply();
				}
				else
				{
					Dispatcher.UIThread.Post(Apply);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Failed to load account settings from DB: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not refresh account details from the database.",
					details: ex.ToString(),
					title: "Account Notice");
			}
		}
	}
}
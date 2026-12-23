using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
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
		private readonly IErrorOverlayService _errorOverlay;
		private AvatarType? _lastFailedAvatar;

		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(SelectedAvatarPath))]
		[NotifyPropertyChangedFor(nameof(SelectedAvatarBitmap))]
		private AvatarType _selectedAvatar = AvatarType.Avatar4;

		partial void OnSelectedAvatarChanged(AvatarType value)
		{
			if (_lastFailedAvatar != value)
			{
				_lastFailedAvatar = null;
			}
		}

		[ObservableProperty]
		private bool _isAvatarFlyoutOpen;

		[ObservableProperty]
		private string _firstName = string.Empty;

		[ObservableProperty]
		private string _lastName = string.Empty;

		[ObservableProperty]
		private string _wilaya = string.Empty;

		[ObservableProperty]
		private string _school = string.Empty;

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
					if (_lastFailedAvatar != SelectedAvatar)
					{
						_lastFailedAvatar = SelectedAvatar;
						_errorOverlay.ShowNotice(
							"Could not load the selected avatar image.",
							ex.ToString(),
							"Avatar Notice");
					}
				}

				return null;
			}
		}

		public AccountSettingsViewModel(
			IWindowService? windowService = null,
			IErrorOverlayService? errorOverlay = null)
		{
			_windowService = windowService ?? App.WindowService;
			_errorOverlay = errorOverlay ?? ErrorOverlayService.Instance;
			_ = LoadAccountSettingsAsync();
		}

		private async Task LoadAccountSettingsAsync()
		{
			string? firstName = null;
			string? lastName = null;
			string? wilaya = null;
			AvatarType? avatar = null;
			string? school = null;

			bool loaded = await _errorOverlay.RunWithBlockingRetryAsync(async () =>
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
						School = settings.School ?? string.Empty
					};
				});

				if (settingsData != null)
				{
					firstName = settingsData.FirstName;
					lastName = settingsData.LastName;
					wilaya = settingsData.Wilaya;
					avatar = settingsData.Avatar;
					school = settingsData.School;
				}
			}, "Could not load your account settings from the database.");

			if (!loaded)
				return;

			if (firstName != null)
			{
				FirstName = firstName;
				LastName = lastName ?? string.Empty;
				Wilaya = wilaya ?? string.Empty;
				SelectedAvatar = avatar ?? AvatarType.Avatar4;
				School = school ?? string.Empty;
			}
		}

		[RelayCommand]
		private void SelectAvatar(AvatarType avatar)
		{
			SelectedAvatar = avatar;
			IsAvatarFlyoutOpen = false;
		}

		[RelayCommand]
		private async Task SaveAccountSettingsAsync()
		{
			// Snapshot UI properties on the UI thread before background DB execution
			string firstName = FirstName.Trim();
			string lastName = LastName.Trim();
			string wilaya = Wilaya.Trim();
			AvatarType avatar = SelectedAvatar;
			string school = School.Trim();

			var saved = await _errorOverlay.RunWithBlockingRetryAsync(async () =>
			{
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
					settings.School = school;

					db.SaveChanges();
				});
			}, "Could not save your account settings to the database.");

			if (!saved)
				return;

			try
			{
				App.AccountService?.LoadFromDb();
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"Error refreshing account service: {ex.Message}");
				_errorOverlay.ShowNotice(
					"Settings were saved, but the header profile could not be refreshed immediately.",
					ex.ToString(),
					"Account Refresh Notice");
			}

			GoBackToSettingsHub();
		}

		[RelayCommand]
		private void GoBackToSettingsHub()
		{
			_windowService?.OpenWindow<SettingsHubViewModel>();
			_windowService?.CloseCurrentWindow(this);
		}
	}
}
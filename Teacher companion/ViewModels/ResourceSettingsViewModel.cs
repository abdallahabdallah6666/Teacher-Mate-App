using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using NetCoreAudio;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Data;
using Teacher_companion.Services;
using TeacherCompanion.Models;

namespace Teacher_companion.ViewModels
{
	public partial class CurriculumTreeNode : ObservableObject
	{
		[ObservableProperty] private string _name = string.Empty;
		[ObservableProperty] private int _sessionId; // Links to database Session ID
		public ObservableCollection<CurriculumTreeNode> Children { get; } = new();
	}

	public partial class ResourceSettingsViewModel : ViewModelBase
	{
		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
		private readonly AppDbContext _dbContext;
		private readonly Player _audioPlayer = new();

		private int _selectedSessionId = -1;

		[ObservableProperty]
		private int _activeTabIndex = 0; // 0: 3AP, 1: 4AP, 2: 5AP

		[ObservableProperty]
		private CurriculumTreeNode? _selectedCurriculumNode;

		[ObservableProperty]
		private ObservableCollection<CurriculumTreeNode> _curriculumNodes = new();

		[ObservableProperty]
		private ObservableCollection<LessonResource> _pictureResources = new();

		[ObservableProperty]
		private ObservableCollection<LessonResource> _audioResources = new();

		[ObservableProperty]
		private string _statusMessage = "Select a session from the curriculum tree to manage its assets.";

		[ObservableProperty]
		private bool _isPlayingAudio = false;

		[ObservableProperty]
		private string? _currentlyPlayingPath;

		public ResourceSettingsViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
			_dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

			// Handle playback completion automatically across platforms
			_audioPlayer.PlaybackFinished += (sender, e) =>
			{
				Dispatcher.UIThread.Post(() =>
				{
					IsPlayingAudio = false;
					CurrentlyPlayingPath = null;
					StatusMessage = "Playback finished.";
				});
			};

			Dispatcher.UIThread.Post(async () => await LoadCurriculumTreeAsync());
		}

		// Watch tab changes: Stop audio, reset session selection, clear media trays, and reload tree
		partial void OnActiveTabIndexChanged(int value)
		{
			_ = StopAudioIfPlayingAsync();

			// Reset selected session state and clear media trays
			_selectedSessionId = -1;
			SelectedCurriculumNode = null;
			PictureResources.Clear();
			AudioResources.Clear();

			_ = LoadCurriculumTreeAsync();
		}

		// Automatically triggers whenever the user selects a node in the TreeView
		partial void OnSelectedCurriculumNodeChanged(CurriculumTreeNode? value)
		{
			_ = StopAudioIfPlayingAsync();
			if (value != null && value.SessionId > 0)
			{
				_ = OnSessionSelectedAsync(value.SessionId);
			}
		}

		[RelayCommand]
		public async Task LoadCurriculumTreeAsync()
		{
			string selectedLevel = ActiveTabIndex switch
			{
				0 => "3AP",
				1 => "4AP",
				2 => "5AP",
				_ => "3AP"
			};

			try
			{
				List<SequenceModel> sequences = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						sequences = await RunDbAsync(async db =>
							await db.Set<SequenceModel>()
								.AsNoTracking()
								.Where(s => s.Level == selectedLevel)
								.Include(s => s.Sections)
									.ThenInclude(sec => sec.Sessions)
								.OrderBy(s => s.SequenceIndex)
								.ToListAsync());
					},
					userMessage: $"Could not load the {selectedLevel} curriculum tree.");

				if (!loaded)
					return;

				var builtNodes = new List<CurriculumTreeNode>();
				foreach (var seq in sequences)
				{
					var seqNode = new CurriculumTreeNode { Name = seq.SequenceTitle ?? "Unnamed Sequence" };

					foreach (var sec in seq.Sections)
					{
						var secNode = new CurriculumTreeNode { Name = sec.SectionTitle ?? "Unnamed Section" };

						foreach (var sess in sec.Sessions)
						{
							var sessNode = new CurriculumTreeNode
							{
								Name = sess.SessionTypeName ?? "Unnamed Session",
								SessionId = sess.Id
							};
							secNode.Children.Add(sessNode);
						}
						seqNode.Children.Add(secNode);
					}
					builtNodes.Add(seqNode);
				}

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					CurriculumNodes.Clear();
					foreach (var node in builtNodes)
					{
						CurriculumNodes.Add(node);
					}
					StatusMessage = $"Loaded curriculum for {selectedLevel}. Select a lesson session.";
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[ResourceSettingsViewModel] LoadCurriculumTreeAsync failed: {ex.Message}");
				StatusMessage = $"Error loading tree: {ex.Message}";
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading the curriculum tree.",
					details: ex.ToString(),
					title: "Curriculum Load Error");
			}
		}

		[RelayCommand]
		public async Task OnSessionSelectedAsync(int sessionId)
		{
			_selectedSessionId = sessionId;
			if (_selectedSessionId <= 0) return;

			try
			{
				List<LessonResource> allResources = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						allResources = await RunDbAsync(async db =>
							await db.LessonResources
								.AsNoTracking()
								.Where(r => r.SessionModelId == _selectedSessionId)
								.ToListAsync());
					},
					userMessage: "Could not load session resources from the database.");

				if (!loaded)
					return;

				var pictures = allResources
					.Where(r => r.Type == ResourceType.Image || r.Type == ResourceType.TeachingCard || r.Type == ResourceType.Worksheet)
					.ToList();

				var audios = allResources
					.Where(r => r.Type == ResourceType.Audio)
					.ToList();

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					PictureResources = new ObservableCollection<LessonResource>(pictures);
					AudioResources = new ObservableCollection<LessonResource>(audios);
					StatusMessage = $"Loaded assets for Session ID {_selectedSessionId}.";
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[ResourceSettingsViewModel] OnSessionSelectedAsync failed: {ex.Message}");
				StatusMessage = $"Error loading session resources: {ex.Message}";
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading session resources.",
					details: ex.ToString(),
					title: "Resources Load Error");
			}
		}

		[RelayCommand]
		public async Task UploadPictureAsync()
		{
			if (_selectedSessionId <= 0)
			{
				StatusMessage = "Please select a specific lesson session from the tree on the left first!";
				_errorOverlayService.ShowNotice(
					"Please select a lesson session from the curriculum tree before uploading a picture.",
					title: "Upload Notice");
				return;
			}

			var storageProvider = GetStorageProvider();
			if (storageProvider == null)
			{
				StatusMessage = "Error: Could not access window storage provider.";
				_errorOverlayService.ShowNotice(
					"Could not open the file picker because no active window was found.",
					title: "Upload Notice");
				return;
			}

			var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Select Picture / Teaching Card",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
					new FilePickerFileType("Image Files")
					{
						Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp" }
					}
				}
			});

			if (files.Count > 0)
			{
				var file = files[0];
				string path = file.Path.LocalPath;

				await SaveAndLinkResourceAsync(path, ResourceType.Image);
			}
		}

		[RelayCommand]
		public async Task UploadAudioAsync()
		{
			if (_selectedSessionId <= 0)
			{
				StatusMessage = "Please select a specific lesson session from the tree on the left first!";
				_errorOverlayService.ShowNotice(
					"Please select a lesson session from the curriculum tree before uploading audio.",
					title: "Upload Notice");
				return;
			}

			var storageProvider = GetStorageProvider();
			if (storageProvider == null)
			{
				StatusMessage = "Error: Could not access window storage provider.";
				_errorOverlayService.ShowNotice(
					"Could not open the file picker because no active window was found.",
					title: "Upload Notice");
				return;
			}

			var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Select Audio Track (.mp3, .wav)",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
					new FilePickerFileType("Audio Files")
					{
						Patterns = new[] { "*.mp3", "*.wav", "*.m4a" }
					}
				}
			});

			if (files.Count > 0)
			{
				var file = files[0];
				string path = file.Path.LocalPath;

				await SaveAndLinkResourceAsync(path, ResourceType.Audio);
			}
		}

		// INTERNAL CROSS-PLATFORM PLAYBACK COMMAND (Windows, macOS, Linux)
		[RelayCommand]
		public async Task PlayAudioAsync(LessonResource? resource)
		{
			if (resource == null || string.IsNullOrWhiteSpace(resource.FullPath) || !File.Exists(resource.FullPath))
			{
				StatusMessage = "Audio file not found on disk.";
				_errorOverlayService.ShowNotice(
					"The selected audio file could not be found on disk.",
					title: "Audio Playback Notice");
				return;
			}

			try
			{
				// Toggle stop if clicking the track currently playing
				if (IsPlayingAudio && CurrentlyPlayingPath == resource.FullPath)
				{
					await _audioPlayer.Stop();
					IsPlayingAudio = false;
					CurrentlyPlayingPath = null;
					StatusMessage = "Audio stopped.";
					return;
				}

				if (_audioPlayer.Playing)
				{
					await _audioPlayer.Stop();
				}

				await _audioPlayer.Play(resource.FullPath);
				IsPlayingAudio = true;
				CurrentlyPlayingPath = resource.FullPath;
				StatusMessage = $"▶ Playing internally: {resource.Title}";
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[ResourceSettingsViewModel] PlayAudioAsync failed: {ex.Message}");
				StatusMessage = $"Audio Error: {ex.Message}";
				IsPlayingAudio = false;
				CurrentlyPlayingPath = null;
				_errorOverlayService.ShowNotice(
					"Could not play the selected audio track.",
					details: ex.ToString(),
					title: "Audio Error");
			}
		}

		private async Task StopAudioIfPlayingAsync()
		{
			try
			{
				if (_audioPlayer.Playing)
				{
					await _audioPlayer.Stop();
					IsPlayingAudio = false;
					CurrentlyPlayingPath = null;
					// Brief pause to allow NetCoreAudio native player process to release disk handles
					await Task.Delay(100);
				}
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[ResourceSettingsViewModel] StopAudioIfPlayingAsync failed: {ex.Message}");
			}
		}

		private IStorageProvider? GetStorageProvider()
		{
			if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				var currentWindow = desktop.Windows.FirstOrDefault(w => w.IsActive)
									?? desktop.MainWindow
									?? desktop.Windows.LastOrDefault();

				return currentWindow?.StorageProvider;
			}
			return null;
		}

		private async Task SaveAndLinkResourceAsync(string sourceFilePath, ResourceType type)
		{
			try
			{
				if (!File.Exists(sourceFilePath))
				{
					StatusMessage = "Source file does not exist.";
					_errorOverlayService.ShowNotice(
						"The selected source file could not be found on disk.",
						title: "Upload Notice");
					return;
				}

				// Resolve unique full path using centralized App.PathService
				string destinationFullPath = App.PathService.GetInternalAssetPath(
					AssetCategory.Resource,
					Path.GetFileName(sourceFilePath)
				);

				string? destinationDir = Path.GetDirectoryName(destinationFullPath);
				if (!string.IsNullOrEmpty(destinationDir) && !Directory.Exists(destinationDir))
				{
					Directory.CreateDirectory(destinationDir);
				}

				File.Copy(sourceFilePath, destinationFullPath, true);

				// Compute relative path from AppDataDir for database storage consistency
				string relativePath = Path.GetRelativePath(App.PathService.AppDataDir, destinationFullPath);

				var newResource = new LessonResource
				{
					SessionModelId = _selectedSessionId,
					Title = Path.GetFileNameWithoutExtension(sourceFilePath),
					Type = type,
					ResourcePath = relativePath,
					IsBuiltIn = false // Explicitly marked as user-imported
				};

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							await db.LessonResources.AddAsync(newResource);
							await db.SaveChangesAsync();
						});
					},
					userMessage: "Could not link the uploaded resource in the database.");

				if (!saved)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (type == ResourceType.Audio)
						AudioResources.Add(newResource);
					else
						PictureResources.Add(newResource);

					StatusMessage = "Resource uploaded and linked successfully!";
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[ResourceSettingsViewModel] SaveAndLinkResourceAsync failed: {ex.Message}");
				StatusMessage = $"Upload failed: {ex.Message}";
				_errorOverlayService.ShowNotice(
					"Could not upload and link the resource.",
					details: ex.ToString(),
					title: "Upload Failed");
			}
		}

		[RelayCommand]
		public async Task DeleteResourceAsync(LessonResource? resource)
		{
			if (resource == null) return;

			// Block built-in bundled resources from deletion
			if (resource.IsBuiltIn == true)
			{
				StatusMessage = "Built-in system resources cannot be deleted.";
				_errorOverlayService.ShowNotice(
					"Built-in system resources cannot be deleted.",
					title: "Delete Notice");
				return;
			}

			try
			{
				await StopAudioIfPlayingAsync();

				int resourceId = resource.Id;

				bool deleted = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var entity = await db.LessonResources
								.FirstOrDefaultAsync(r => r.Id == resourceId);
							if (entity != null)
							{
								db.LessonResources.Remove(entity);
								await db.SaveChangesAsync();
							}
						});
					},
					userMessage: "Could not delete the resource from the database.");

				if (!deleted)
					return;

				try
				{
					if (!string.IsNullOrWhiteSpace(resource.FullPath) && File.Exists(resource.FullPath))
					{
						File.Delete(resource.FullPath);
					}
				}
				catch (Exception fileEx)
				{
					Debug.WriteLine($"[ResourceSettingsViewModel] File cleanup warning: {fileEx.Message}");
					_errorOverlayService.ShowNotice(
						"Removed the resource from the database, but could not delete the file on disk.",
						details: fileEx.Message,
						title: "File Cleanup Notice");
				}

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					PictureResources.Remove(resource);
					AudioResources.Remove(resource);
					StatusMessage = "Resource deleted.";
				});
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[ResourceSettingsViewModel] DeleteResourceAsync failed: {ex.Message}");
				StatusMessage = $"Delete failed: {ex.Message}";
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while deleting the resource.",
					details: ex.ToString(),
					title: "Delete Failed");
			}
		}

		// --- Back Navigation Command ---
		[RelayCommand]
		private void GoBackToSettingsHub()
		{
			_ = StopAudioIfPlayingAsync();
			_windowService.OpenWindow<DataManagementSettingsViewModel>();
			_windowService.CloseCurrentWindow(this);
		}
	}
}
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Teacher_companion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class GalleryViewModel : ViewModelBase, IDisposable
	{
		#region Constants

		private const string AscendingPathData = "M12,20L7,15H11V4H13V15H17L12,20Z";
		private const string DescendingPathData = "M12,4L17,9H13V20H11V9H7L12,4Z";
		private const int InitialChunkSize = 48;
		private const int StreamChunkSize = 48;

		private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
		{
			".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif",
			".mp4", ".mkv", ".avi", ".mov", ".webm",
			".mp3", ".wav", ".ogg", ".m4a", ".flac", ".pdf"
		};

		private static readonly StringComparer PathComparer = StringComparer.OrdinalIgnoreCase;

		#endregion

		#region Fields

		private readonly IWindowService _windowService;
		private readonly IErrorOverlayService _errorOverlayService;
		private readonly List<MediaItem> _allMediaItems = new();
		private readonly SemaphoreSlim _syncGate = new(1, 1);
		private readonly SemaphoreSlim _thumbnailGate = new(2, 2);
		private readonly CancellationTokenSource _lifetimeCts = new();
		private readonly object _watcherLock = new();
		private readonly object _thumbnailRequestLock = new();
		private readonly HashSet<int> _requestedThumbnailIds = new();
		private readonly List<FileSystemWatcher> _watchers = new();
		private CancellationTokenSource? _watcherDebounceCts;
		private CancellationTokenSource? _streamCts;
		private MediaItem? _editingItem;
		private bool _isUpdatingSelection;
		private bool _isDisposed;
		private bool _hasStartedLoad;

		#endregion

		#region Observable Properties

		[ObservableProperty] private bool _isLoading;
		[ObservableProperty] private double _loadingProgress;
		[ObservableProperty] private string _loadingStatusText = "Preparing gallery...";

		[ObservableProperty] private ObservableCollection<MediaItem> _mediaItems = new();
		[ObservableProperty] private MediaItem? _selectedMediaItem;
		[ObservableProperty] private bool _isAllSelected;
		[ObservableProperty] private string _selectionCounterText = "0 selected";
		[ObservableProperty] private string _searchQuery = string.Empty;
		[ObservableProperty] private bool _isEmpty;
		[ObservableProperty] private string _filteredItemCountText = "0 Items";

		[ObservableProperty] private string _selectedFavoriteFilter = "All";
		[ObservableProperty] private string _selectedGrade = "All";
		[ObservableProperty] private string _selectedMediaType = "All";
		[ObservableProperty] private string _selectedContentType = "All";

		[ObservableProperty] private string _selectedSortOption = "Name";
		[ObservableProperty] private bool _isAscending = true;

		[ObservableProperty] private bool _isImportModalOpen;
		[ObservableProperty] private string _importFilePath = string.Empty;
		[ObservableProperty] private string _importTitle = string.Empty;
		[ObservableProperty] private string _importSelectedGrade = "Grade 3";
		[ObservableProperty] private string _importSelectedContentType = "Worksheet";
		[ObservableProperty] private string _importErrorMessage = string.Empty;

		[ObservableProperty] private bool _isEditModalOpen;
		[ObservableProperty] private string _editTitle = string.Empty;
		[ObservableProperty] private string _editSelectedGrade = "Grade 3";
		[ObservableProperty] private string _editSelectedContentType = "Worksheet";

		[ObservableProperty] private bool _isPreviewModalOpen;
		[ObservableProperty] private MediaPreviewViewModel? _previewViewModel;

		#endregion

		#region Public Properties

		public List<string> FavoriteFilterList { get; } = new() { "All", "Favorites Only", "Non-Favorites" };
		public List<string> GradesList { get; } = new() { "All", "Grade 3", "Grade 4", "Grade 5" };
		public List<string> MediaTypesList { get; } = new() { "All", "Image", "Video", "Document", "Audio" };
		public List<string> ContentTypesList { get; } = new()
		{
			"All", "Teaching Card", "Worksheet", "Exam", "Flashcard",
			"Resource", "Guide", "Didactics", "Administrative", "Other"
		};
		public List<string> SortOptionsList { get; } = new() { "Name", "Date", "Media Type", "Content Type" };

		public string SortDirectionIconData => IsAscending ? AscendingPathData : DescendingPathData;

		#endregion

		#region Constructor / Lifecycle

		public GalleryViewModel(
			IWindowService windowService,
			IErrorOverlayService? errorOverlayService = null)
		{
			_windowService = windowService;
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		public async Task BeginPostRenderLoadAsync()
		{
			if (_isDisposed || _hasStartedLoad)
				return;

			_hasStartedLoad = true;
			IsLoading = true;
			LoadingProgress = 10;
			LoadingStatusText = "Loading saved library...";

			await YieldForPaintAsync();

			try
			{
				await LoadMediaItemsFromDatabaseAsync();
				if (_isDisposed)
					return;

				LoadingProgress = 45;
				LoadingStatusText = "Watching media folders...";
				await YieldForPaintAsync();

				await Task.Run(CreateFileWatchers, _lifetimeCts.Token).ConfigureAwait(false);
				if (_isDisposed)
					return;

				LoadingProgress = 70;
				LoadingStatusText = "Syncing files from disk...";
				await YieldForPaintAsync();

				await ScanAndSyncAllAppFoldersAsync();
				if (_isDisposed)
					return;

				LoadingProgress = 100;
				LoadingStatusText = "Ready";
				_ = RunPeriodicSyncAsync();
			}
			catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
			{
				// Normal during disposal.
			}
			finally
			{
				IsLoading = false;
			}
		}

		private static Task YieldForPaintAsync() =>
			Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background).GetTask();

		public void Dispose()
		{
			if (_isDisposed)
				return;

			_isDisposed = true;
			_lifetimeCts.Cancel();
			CancelActiveStream();

			lock (_watcherLock)
			{
				foreach (var watcher in _watchers)
				{
					try
					{
						watcher.EnableRaisingEvents = false;
						watcher.Dispose();
					}
					catch { }
				}

				_watchers.Clear();
				_watcherDebounceCts?.Cancel();
				_watcherDebounceCts?.Dispose();
				_watcherDebounceCts = null;
			}

			foreach (var item in _allMediaItems)
				DisposeThumbnail(item);

			PreviewViewModel?.Dispose();
			_lifetimeCts.Dispose();
		}

		#endregion

		#region Property Changed Handlers

		partial void OnSearchQueryChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedFavoriteFilterChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedGradeChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedMediaTypeChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedContentTypeChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedSortOptionChanged(string value) => ApplyFilterAndSort();

		partial void OnIsAscendingChanged(bool value)
		{
			OnPropertyChanged(nameof(SortDirectionIconData));
			ApplyFilterAndSort();
		}

		partial void OnIsAllSelectedChanged(bool value)
		{
			if (_isUpdatingSelection)
				return;

			foreach (var item in MediaItems)
				item.IsSelected = value;

			UpdateSelectionCounter();
		}

		#endregion

		#region Card Interaction / Selection

		[RelayCommand]
		private void SelectMediaItem(MediaItem? item)
		{
			if (item == null)
				return;

			SelectedMediaItem = item;
			PreviewViewModel = new MediaPreviewViewModel(item);
			IsPreviewModalOpen = true;
		}

		[RelayCommand]
		private void ClosePreviewModal()
		{
			IsPreviewModalOpen = false;

			Dispatcher.UIThread.Post(() =>
			{
				PreviewViewModel?.Dispose();
				PreviewViewModel = null;
			}, DispatcherPriority.Background);
		}

		[RelayCommand]
		private async Task ToggleFavoriteAsync(MediaItem? item)
		{
			if (item == null || _isDisposed)
				return;

			bool newValue = !item.IsFavorite;

			bool updated = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						var entity = await db.MediaItems
							.FirstOrDefaultAsync(x => x.Id == item.Id, _lifetimeCts.Token)
							.ConfigureAwait(false);
						if (entity == null)
							return;

						entity.IsFavorite = newValue;
						await db.SaveChangesAsync(_lifetimeCts.Token).ConfigureAwait(false);
					}).ConfigureAwait(false);
				},
				userMessage: $"Could not update favorite status for '{item.Title}'.",
				cancellationToken: _lifetimeCts.Token);

			if (!updated || _isDisposed)
				return;

			item.IsFavorite = newValue;
			ApplyFilterAndSort();
		}

		[RelayCommand]
		private async Task DeleteMediaAsync(MediaItem? item)
		{
			if (item == null || _isDisposed)
				return;

			await _syncGate.WaitAsync(_lifetimeCts.Token);
			try
			{
				bool deleted = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var entity = await db.MediaItems
								.FirstOrDefaultAsync(x => x.Id == item.Id, _lifetimeCts.Token)
								.ConfigureAwait(false);
							if (entity != null)
							{
								db.MediaItems.Remove(entity);
								await db.SaveChangesAsync(_lifetimeCts.Token).ConfigureAwait(false);
							}
						}).ConfigureAwait(false);
					},
					userMessage: $"Could not delete '{item.Title}' from the gallery database.",
					cancellationToken: _lifetimeCts.Token);

				if (!deleted || _isDisposed)
					return;

				await Task.Run(() => TryDeletePhysicalFile(item), _lifetimeCts.Token);
				RemoveItemFromMemory(item);
			}
			finally
			{
				if (!_isDisposed)
					_syncGate.Release();
			}
		}

		[RelayCommand]
		private async Task DeleteSelectionAsync()
		{
			var itemsToDelete = MediaItems.Where(x => x.IsSelected).ToList();
			if (itemsToDelete.Count == 0 || _isDisposed)
				return;

			await _syncGate.WaitAsync(_lifetimeCts.Token);
			try
			{
				var ids = itemsToDelete.Select(x => x.Id).ToHashSet();

				bool deleted = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							var entities = await db.MediaItems
								.Where(x => ids.Contains(x.Id))
								.ToListAsync(_lifetimeCts.Token)
								.ConfigureAwait(false);
							db.MediaItems.RemoveRange(entities);
							await db.SaveChangesAsync(_lifetimeCts.Token).ConfigureAwait(false);
						}).ConfigureAwait(false);
					},
					userMessage: $"Could not delete {itemsToDelete.Count} selected item(s) from the database.",
					cancellationToken: _lifetimeCts.Token);

				if (!deleted || _isDisposed)
					return;

				await Task.Run(() =>
				{
					foreach (var item in itemsToDelete)
						TryDeletePhysicalFile(item);
				}, _lifetimeCts.Token);

				foreach (var item in itemsToDelete)
					RemoveItemFromMemory(item);
			}
			finally
			{
				if (!_isDisposed)
					_syncGate.Release();
			}
		}

		private void RemoveItemFromMemory(MediaItem item)
		{
			UnhookItem(item);
			DisposeThumbnail(item);
			lock (_thumbnailRequestLock)
				_requestedThumbnailIds.Remove(item.Id);
			_allMediaItems.Remove(item);
			ApplyFilterAndSort();
		}

		public void NotifyItemSelectionChanged() => UpdateSelectionCounter();

		private void UpdateSelectionCounter()
		{
			_isUpdatingSelection = true;
			try
			{
				int selectedCount = MediaItems.Count(x => x.IsSelected);
				int totalCount = MediaItems.Count;

				SelectionCounterText = $"{selectedCount} selected";
				IsAllSelected = totalCount > 0 && selectedCount == totalCount;
			}
			finally
			{
				_isUpdatingSelection = false;
			}
		}

		[RelayCommand]
		private void ToggleSortDirection() => IsAscending = !IsAscending;

		[RelayCommand]
		private void ResetFilters()
		{
			SearchQuery = string.Empty;
			SelectedFavoriteFilter = "All";
			SelectedGrade = "All";
			SelectedMediaType = "All";
			SelectedContentType = "All";
			SelectedSortOption = "Name";
			IsAscending = true;
		}

		[RelayCommand]
		private void GoBack()
		{
			_lifetimeCts.Cancel();
			CancelActiveStream();

			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);

			Dispatcher.UIThread.Post(Dispose, DispatcherPriority.Background);
		}

		#endregion

		#region Import Modal

		[RelayCommand]
		private void OpenImportModal()
		{
			ImportFilePath = string.Empty;
			ImportTitle = string.Empty;
			ImportErrorMessage = string.Empty;
			ImportSelectedGrade = GradesList.FirstOrDefault(x => x != "All") ?? "Grade 3";
			ImportSelectedContentType = ContentTypesList.FirstOrDefault(x => x != "All") ?? "Worksheet";
			IsImportModalOpen = true;
		}

		[RelayCommand]
		private void CloseImportModal()
		{
			IsImportModalOpen = false;
			ImportErrorMessage = string.Empty;
		}

		[RelayCommand]
		private async Task BrowseImportFileAsync()
		{
			IStorageProvider? storageProvider = null;

			if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
			{
				var activeWindow = desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
				storageProvider = activeWindow?.StorageProvider;
			}

			if (storageProvider == null)
			{
				Debug.WriteLine("[GalleryViewModel] No active StorageProvider.");
				_errorOverlayService.ShowNotice(
					"Could not open the file picker because no active window was found.",
					title: "Import Notice");
				return;
			}

			var fileResults = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
			{
				Title = "Select Media File",
				AllowMultiple = false,
				FileTypeFilter = new[]
				{
					new FilePickerFileType("All Media Files")
					{
						Patterns = new[]
						{
							"*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp", "*.gif",
							"*.mp4", "*.mkv", "*.avi", "*.mov", "*.webm",
							"*.mp3", "*.wav", "*.ogg", "*.m4a", "*.flac", "*.pdf"
						}
					},
					FilePickerFileTypes.ImageAll,
					new FilePickerFileType("Audio Files")
					{
						Patterns = new[] { "*.mp3", "*.wav", "*.ogg", "*.m4a", "*.flac" }
					},
					new FilePickerFileType("Video Files")
					{
						Patterns = new[] { "*.mp4", "*.mkv", "*.avi", "*.mov", "*.webm" }
					},
					FilePickerFileTypes.Pdf,
					FilePickerFileTypes.All
				}
			});

			var selectedFile = fileResults.FirstOrDefault();
			if (selectedFile == null)
				return;

			ImportFilePath = selectedFile.Path.LocalPath;
			ImportErrorMessage = string.Empty;

			if (string.IsNullOrWhiteSpace(ImportTitle))
				ImportTitle = Path.GetFileNameWithoutExtension(ImportFilePath);
		}

		[RelayCommand]
		private async Task ConfirmImportAsync()
		{
			if (string.IsNullOrWhiteSpace(ImportFilePath))
			{
				ImportErrorMessage = "Please select a file to import.";
				return;
			}

			if (!File.Exists(ImportFilePath))
			{
				ImportErrorMessage = "The specified file path does not exist.";
				return;
			}

			string extension = Path.GetExtension(ImportFilePath);
			if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
			{
				ImportErrorMessage = $"Invalid extension ('{extension}'). Allowed formats: {string.Join(", ", AllowedExtensions)}";
				return;
			}

			if (string.IsNullOrWhiteSpace(ImportTitle))
				ImportTitle = Path.GetFileNameWithoutExtension(ImportFilePath);

			ImportErrorMessage = string.Empty;

			await _syncGate.WaitAsync(_lifetimeCts.Token);
			try
			{
				string originalFileName = Path.GetFileName(ImportFilePath);
				string destinationPath = App.PathService.GetInternalAssetPath(AssetCategory.Gallery, originalFileName);

				if (File.Exists(destinationPath))
				{
					ImportErrorMessage = "A file with this name already exists in the Gallery. Rename the source file and try again.";
					return;
				}

				MediaItem newItem = await Task.Run(() =>
				{
					Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
					File.Copy(ImportFilePath, destinationPath, overwrite: false);

					var info = new FileInfo(destinationPath);
					return new MediaItem
					{
						Title = ImportTitle.Trim(),
						FileName = Path.GetFileName(destinationPath),
						FilePath = destinationPath,
						IsImported = true,
						MediaType = DetermineMediaTypeFromPath(destinationPath),
						ContentType = ParseContentType(ImportSelectedContentType),
						Grade = ImportSelectedGrade,
						FileSizeBytes = info.Length,
						CreatedDate = DateTime.Now
					};
				}, _lifetimeCts.Token);

				bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						await RunDbAsync(async db =>
						{
							await db.MediaItems.AddAsync(newItem, _lifetimeCts.Token).ConfigureAwait(false);
							await db.SaveChangesAsync(_lifetimeCts.Token).ConfigureAwait(false);
						}).ConfigureAwait(false);
					},
					userMessage: $"Could not save imported media '{newItem.Title}' to the database.",
					cancellationToken: _lifetimeCts.Token);

				if (!saved || _isDisposed)
					return;

				HookItem(newItem);
				_allMediaItems.Add(newItem);
				ApplyFilterAndSort();
				IsImportModalOpen = false;
			}
			catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
			{
				// Normal during disposal.
			}
			catch (Exception ex)
			{
				ImportErrorMessage = $"Failed to import file: {ex.Message}";
				_errorOverlayService.ShowNotice(
					"Could not import the selected media file.",
					details: ex.ToString(),
					title: "Import Failed");
			}
			finally
			{
				if (!_isDisposed)
					_syncGate.Release();
			}
		}

		#endregion

		#region Edit Modal

		[RelayCommand]
		private void EditMedia(MediaItem? item)
		{
			if (item == null)
				return;

			_editingItem = item;
			EditTitle = item.Title;
			EditSelectedGrade = item.Grade;
			EditSelectedContentType = item.ContentTypeDisplay;
			IsEditModalOpen = true;
		}

		[RelayCommand]
		private void CloseEditModal()
		{
			IsEditModalOpen = false;
			_editingItem = null;
		}

		[RelayCommand]
		private async Task ConfirmEditAsync()
		{
			if (_editingItem == null || string.IsNullOrWhiteSpace(EditTitle) || _isDisposed)
				return;

			var item = _editingItem;
			string title = EditTitle.Trim();
			string grade = EditSelectedGrade;
			ContentType contentType = ParseContentType(EditSelectedContentType);

			bool saved = await _errorOverlayService.RunWithBlockingRetryAsync(
				operation: async () =>
				{
					await RunDbAsync(async db =>
					{
						var entity = await db.MediaItems
							.FirstOrDefaultAsync(x => x.Id == item.Id, _lifetimeCts.Token)
							.ConfigureAwait(false);
						if (entity == null)
							return;

						entity.Title = title;
						entity.Grade = grade;
						entity.ContentType = contentType;
						await db.SaveChangesAsync(_lifetimeCts.Token).ConfigureAwait(false);
					}).ConfigureAwait(false);
				},
				userMessage: $"Could not save changes for '{title}'.",
				cancellationToken: _lifetimeCts.Token);

			if (!saved || _isDisposed)
				return;

			item.Title = title;
			item.Grade = grade;
			item.ContentType = contentType;

			ApplyFilterAndSort();
			IsEditModalOpen = false;
			_editingItem = null;
		}

		#endregion

		#region Database Loading

		private async Task LoadMediaItemsFromDatabaseAsync()
		{
			try
			{
				List<MediaItem> items = new();

				bool loaded = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						items = await RunDbAsync(db =>
							db.MediaItems.AsNoTracking().ToListAsync(_lifetimeCts.Token)).ConfigureAwait(false);
					},
					userMessage: "Could not load gallery media items from the database.",
					cancellationToken: _lifetimeCts.Token);

				if (!loaded || _isDisposed)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (_isDisposed)
						return;

					foreach (var oldItem in _allMediaItems)
					{
						UnhookItem(oldItem);
						DisposeThumbnail(oldItem);
					}

					_allMediaItems.Clear();

					lock (_thumbnailRequestLock)
						_requestedThumbnailIds.Clear();

					foreach (var item in items)
					{
						HookItem(item);
						_allMediaItems.Add(item);
					}
				});

				ApplyFilterAndSort();
			}
			catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
			{
				// Normal during disposal.
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[GalleryViewModel] Database load failed: {ex}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while loading the gallery.",
					details: ex.ToString(),
					title: "Gallery Load Failed");
			}
		}

		#endregion

		#region Disk Reconciliation

		private sealed class FolderMapping
		{
			public string Path { get; init; } = string.Empty;
			public ContentType ContentType { get; init; }
		}

		private sealed class FolderScanResult
		{
			public FolderMapping Mapping { get; init; } = new();
			public bool IsComplete { get; set; }
			public HashSet<string> AllDiskPaths { get; } = new(PathComparer);
			public List<string> SupportedFiles { get; } = new();
		}

		private sealed class SyncResult
		{
			public List<MediaItem> Added { get; } = new();
			public HashSet<string> RemovedPaths { get; } = new(PathComparer);
		}

		private List<FolderMapping> GetManagedFolders()
		{
			return new List<FolderMapping>
			{
				new() { Path = App.PathService.TeachingCardsCacheDir, ContentType = ContentType.TeachingCard },
				new() { Path = App.PathService.ExamsCacheDir, ContentType = ContentType.Exam },
				new() { Path = App.PathService.WorksheetsCacheDir, ContentType = ContentType.Worksheet },
				new() { Path = App.PathService.ResourcesDir, ContentType = ContentType.Resource },
				new() { Path = App.PathService.GalleryDir, ContentType = ContentType.Other }
			}
			.Where(x => !string.IsNullOrWhiteSpace(x.Path))
			.GroupBy(x => SafeGetFullPath(x.Path) ?? x.Path, PathComparer)
			.Select(x => x.First())
			.ToList();
		}

		[RelayCommand]
		private async Task ScanAndSyncAllAppFoldersAsync()
		{
			if (_isDisposed)
				return;

			await _syncGate.WaitAsync(_lifetimeCts.Token);
			try
			{
				var mappings = GetManagedFolders();
				var scans = await Task.Run(() => mappings.Select(ScanFolder).ToList(), _lifetimeCts.Token).ConfigureAwait(true);

				SyncResult result = new();

				bool synced = await _errorOverlayService.RunWithBlockingRetryAsync(
					operation: async () =>
					{
						result = await RunDbAsync(async db =>
						{
							var trackedItems = await db.MediaItems.ToListAsync(_lifetimeCts.Token).ConfigureAwait(false);
							var knownPaths = new HashSet<string>(PathComparer);

							foreach (var item in trackedItems)
							{
								string? normalized = SafeGetFullPath(item.FilePath);
								if (normalized != null)
									knownPaths.Add(normalized);
							}

							var syncResult = new SyncResult();

							foreach (var scan in scans)
							{
								foreach (var filePath in scan.SupportedFiles)
								{
									string? normalized = SafeGetFullPath(filePath);
									if (normalized == null || !knownPaths.Add(normalized))
										continue;

									var info = new FileInfo(filePath);
									long size = 0;
									DateTime created = DateTime.Now;

									try { size = info.Length; } catch { }
									try { created = info.CreationTime; } catch { }

									var newItem = new MediaItem
									{
										Title = Path.GetFileNameWithoutExtension(filePath),
										FileName = Path.GetFileName(filePath),
										FilePath = normalized,
										IsImported = true,
										MediaType = DetermineMediaTypeFromPath(filePath),
										ContentType = scan.Mapping.ContentType,
										Grade = "All",
										FileSizeBytes = size,
										CreatedDate = created
									};

									await db.MediaItems.AddAsync(newItem, _lifetimeCts.Token).ConfigureAwait(false);
									syncResult.Added.Add(newItem);
								}
							}

							foreach (var item in trackedItems)
							{
								string? itemPath = SafeGetFullPath(item.FilePath);
								if (itemPath == null)
									continue;

								var owningScan = scans
									.Where(scan => IsPathInsideDirectory(itemPath, scan.Mapping.Path))
									.OrderByDescending(scan => SafeGetFullPath(scan.Mapping.Path)?.Length ?? 0)
									.FirstOrDefault();

								if (owningScan == null || !owningScan.IsComplete)
									continue;

								if (!owningScan.AllDiskPaths.Contains(itemPath))
								{
									db.MediaItems.Remove(item);
									syncResult.RemovedPaths.Add(itemPath);
								}
							}

							if (syncResult.Added.Count > 0 || syncResult.RemovedPaths.Count > 0)
								await db.SaveChangesAsync(_lifetimeCts.Token).ConfigureAwait(false);

							return syncResult;
						}).ConfigureAwait(false);
					},
					userMessage: "Could not reconcile gallery media folders with the database.",
					cancellationToken: _lifetimeCts.Token);

				if (!synced || _isDisposed)
					return;

				bool changed = false;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (_isDisposed)
						return;

					if (result.RemovedPaths.Count > 0)
					{
						var removed = _allMediaItems
							.Where(x =>
							{
								string? path = SafeGetFullPath(x.FilePath);
								return path != null && result.RemovedPaths.Contains(path);
							})
							.ToList();

						foreach (var item in removed)
						{
							UnhookItem(item);
							DisposeThumbnail(item);
							lock (_thumbnailRequestLock)
								_requestedThumbnailIds.Remove(item.Id);
							_allMediaItems.Remove(item);
							changed = true;
						}
					}

					foreach (var item in result.Added)
					{
						bool alreadyInMemory = _allMediaItems.Any(x =>
							PathComparer.Equals(SafeGetFullPath(x.FilePath), SafeGetFullPath(item.FilePath)));

						if (!alreadyInMemory)
						{
							HookItem(item);
							_allMediaItems.Add(item);
							changed = true;
						}
					}
				});

				if (changed)
					ApplyFilterAndSort();
			}
			catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
			{
				// Normal during disposal.
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[GalleryViewModel] Reconciliation failed: {ex}");
				_errorOverlayService.ShowNotice(
					"An unexpected error occurred while syncing gallery folders.",
					details: ex.ToString(),
					title: "Folder Sync Failed");
			}
			finally
			{
				if (!_isDisposed)
					_syncGate.Release();
			}
		}

		private static FolderScanResult ScanFolder(FolderMapping mapping)
		{
			var result = new FolderScanResult { Mapping = mapping, IsComplete = false };
			string? root = SafeGetFullPath(mapping.Path);

			if (root == null || !Directory.Exists(root))
				return result;

			try
			{
				var options = new EnumerationOptions
				{
					RecurseSubdirectories = true,
					IgnoreInaccessible = false,
					ReturnSpecialDirectories = false,
					AttributesToSkip = FileAttributes.ReparsePoint
				};

				foreach (string file in Directory.EnumerateFiles(root, "*", options))
				{
					string? normalized = SafeGetFullPath(file);
					if (normalized == null)
						continue;

					result.AllDiskPaths.Add(normalized);

					if (AllowedExtensions.Contains(Path.GetExtension(normalized)))
						result.SupportedFiles.Add(normalized);
				}

				result.IsComplete = true;
			}
			catch (Exception ex)
			{
				result.IsComplete = false;
				Debug.WriteLine(
					$"[GalleryViewModel] Could not completely scan '{root}': {ex.Message}");
			}

			return result;
		}

		private static string? SafeGetFullPath(string? path)
		{
			if (string.IsNullOrWhiteSpace(path))
				return null;

			try { return Path.GetFullPath(path); }
			catch { return null; }
		}

		private static bool IsPathInsideDirectory(string filePath, string directoryPath)
		{
			string? root = SafeGetFullPath(directoryPath);
			string? file = SafeGetFullPath(filePath);

			if (root == null || file == null)
				return false;

			try
			{
				string relative = Path.GetRelativePath(root, file);
				return !Path.IsPathRooted(relative)
					&& relative != "."
					&& relative != ".."
					&& !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
					&& !relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal);
			}
			catch
			{
				return false;
			}
		}

		#endregion

		#region File Watchers / Periodic Reconciliation

		private void CreateFileWatchers()
		{
			foreach (var folder in GetManagedFolders())
			{
				string? root = SafeGetFullPath(folder.Path);
				if (root == null || !Directory.Exists(root))
					continue;

				try
				{
					var watcher = new FileSystemWatcher(root)
					{
						IncludeSubdirectories = true,
						NotifyFilter = NotifyFilters.FileName
							| NotifyFilters.DirectoryName
							| NotifyFilters.LastWrite
							| NotifyFilters.Size,
						EnableRaisingEvents = false
					};

					watcher.Created += OnWatchedFileChanged;
					watcher.Changed += OnWatchedFileChanged;
					watcher.Deleted += OnWatchedFileChanged;
					watcher.Renamed += OnWatchedFileRenamed;
					watcher.Error += OnWatcherError;
					watcher.EnableRaisingEvents = true;

					lock (_watcherLock)
						_watchers.Add(watcher);
				}
				catch (Exception ex)
				{
					Debug.WriteLine(
						$"[GalleryViewModel] Could not watch '{root}': {ex.Message}");
				}
			}
		}

		private void OnWatchedFileChanged(object sender, FileSystemEventArgs e) => ScheduleWatcherSync();
		private void OnWatchedFileRenamed(object sender, RenamedEventArgs e) => ScheduleWatcherSync();
		private void OnWatcherError(object sender, ErrorEventArgs e) => ScheduleWatcherSync();

		private void ScheduleWatcherSync()
		{
			if (_isDisposed)
				return;

			lock (_watcherLock)
			{
				_watcherDebounceCts?.Cancel();
				_watcherDebounceCts?.Dispose();
				_watcherDebounceCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
				var token = _watcherDebounceCts.Token;

				_ = Task.Run(async () =>
				{
					try
					{
						await Task.Delay(750, token).ConfigureAwait(false);
						if (!token.IsCancellationRequested)
							await ScanAndSyncAllAppFoldersAsync().ConfigureAwait(false);
					}
					catch (OperationCanceledException) { }
				}, token);
			}
		}

		private async Task RunPeriodicSyncAsync()
		{
			using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));

			try
			{
				while (await timer.WaitForNextTickAsync(_lifetimeCts.Token).ConfigureAwait(false))
					await ScanAndSyncAllAppFoldersAsync().ConfigureAwait(false);
			}
			catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
			{
				// Normal during disposal.
			}
		}

		#endregion

		#region Thumbnails

		public void RequestThumbnailsForVisibleRange(IEnumerable<MediaItem> visibleItems)
		{
			if (_isDisposed)
				return;

			foreach (var item in visibleItems)
			{
				if (item.MediaType != MediaType.Image || item.Thumbnail != null)
					continue;

				lock (_thumbnailRequestLock)
				{
					if (!_requestedThumbnailIds.Add(item.Id))
						continue;
				}

				_ = LoadThumbnailWithCleanupAsync(item);
			}
		}

		private async Task LoadThumbnailWithCleanupAsync(MediaItem item)
		{
			try
			{
				await LoadThumbnailAsync(item);
			}
			finally
			{
				if (item.Thumbnail == null)
				{
					lock (_thumbnailRequestLock)
						_requestedThumbnailIds.Remove(item.Id);
				}
			}
		}

		[RelayCommand]
		private async Task LoadThumbnailAsync(MediaItem? item)
		{
			if (item == null || item.MediaType != MediaType.Image || item.Thumbnail != null)
				return;

			await _thumbnailGate.WaitAsync(_lifetimeCts.Token);
			try
			{
				if (item.Thumbnail != null || _isDisposed)
					return;

				string? path = SafeGetFullPath(item.FilePath);
				if (path == null || !File.Exists(path))
					return;

				Bitmap? bitmap = null;

				try
				{
					bitmap = await Task.Run(() =>
					{
						if (!File.Exists(path))
							return null;

						using var stream = File.OpenRead(path);
						return Bitmap.DecodeToWidth(stream, 260);
					}, _lifetimeCts.Token);
				}
				catch (Exception ex)
				{
					Debug.WriteLine(
						$"[GalleryViewModel] Thumbnail load failed for '{item.FilePath}': {ex.Message}");
				}

				if (bitmap == null)
					return;

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (_isDisposed)
					{
						bitmap.Dispose();
						return;
					}

					if (item.Thumbnail == null)
						item.Thumbnail = bitmap;
					else
						bitmap.Dispose();
				});
			}
			catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
			{
				// Normal during disposal.
			}
			finally
			{
				if (!_isDisposed)
					_thumbnailGate.Release();
			}
		}

		private static void DisposeThumbnail(MediaItem item)
		{
			try
			{
				item.Thumbnail?.Dispose();
				item.Thumbnail = null;
			}
			catch { }
		}

		#endregion

		#region Item Events / Filtering

		private void HookItem(MediaItem item)
		{
			item.PropertyChanged -= MediaItem_PropertyChanged;
			item.PropertyChanged += MediaItem_PropertyChanged;
		}

		private void UnhookItem(MediaItem item)
		{
			item.PropertyChanged -= MediaItem_PropertyChanged;
		}

		private void MediaItem_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(MediaItem.IsSelected))
				UpdateSelectionCounter();
		}

		private void CancelActiveStream()
		{
			try
			{
				_streamCts?.Cancel();
				_streamCts?.Dispose();
			}
			catch { }
			finally
			{
				_streamCts = null;
			}
		}

		private void ApplyFilterAndSort()
		{
			if (_isDisposed)
				return;

			CancelActiveStream();

			string search = SearchQuery;
			string favFilter = SelectedFavoriteFilter;
			string grade = SelectedGrade;
			string mediaType = SelectedMediaType;
			string contentType = SelectedContentType;
			string sortOption = SelectedSortOption;
			bool ascending = IsAscending;

			var snapshot = _allMediaItems.ToList();
			var cts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token);
			_streamCts = cts;

			_ = StreamFilteredItemsAsync(
				snapshot, search, favFilter, grade, mediaType, contentType, sortOption, ascending, cts.Token);
		}

		private async Task StreamFilteredItemsAsync(
			List<MediaItem> snapshot,
			string searchQuery,
			string favoriteFilter,
			string grade,
			string mediaType,
			string contentType,
			string sortOption,
			bool ascending,
			CancellationToken token)
		{
			try
			{
				List<MediaItem> filtered = await Task.Run(() =>
				{
					token.ThrowIfCancellationRequested();
					IEnumerable<MediaItem> query = snapshot;

					if (!string.IsNullOrWhiteSpace(searchQuery))
						query = query.Where(x => x.Title.Contains(searchQuery, StringComparison.OrdinalIgnoreCase));

					if (favoriteFilter == "Favorites Only")
						query = query.Where(x => x.IsFavorite);
					else if (favoriteFilter == "Non-Favorites")
						query = query.Where(x => !x.IsFavorite);

					if (grade != "All")
						query = query.Where(x => string.Equals(x.Grade, grade, StringComparison.OrdinalIgnoreCase));

					if (mediaType != "All")
						query = query.Where(x => string.Equals(x.MediaType.ToString(), mediaType, StringComparison.OrdinalIgnoreCase));

					if (contentType != "All")
						query = query.Where(x => string.Equals(x.ContentTypeDisplay, contentType, StringComparison.OrdinalIgnoreCase));

					query = sortOption switch
					{
						"Date" => ascending ? query.OrderBy(x => x.CreatedDate) : query.OrderByDescending(x => x.CreatedDate),
						"Media Type" => ascending ? query.OrderBy(x => x.MediaType) : query.OrderByDescending(x => x.MediaType),
						"Content Type" => ascending ? query.OrderBy(x => x.ContentTypeDisplay) : query.OrderByDescending(x => x.ContentTypeDisplay),
						_ => ascending ? query.OrderBy(x => x.Title) : query.OrderByDescending(x => x.Title)
					};

					return query.ToList();
				}, token).ConfigureAwait(true);

				if (token.IsCancellationRequested || _isDisposed)
					return;

				var initialSlice = filtered.Take(InitialChunkSize).ToList();
				var collection = new ObservableCollection<MediaItem>(initialSlice);

				await Dispatcher.UIThread.InvokeAsync(() =>
				{
					if (token.IsCancellationRequested || _isDisposed)
						return;

					MediaItems = collection;
					IsEmpty = filtered.Count == 0;
					FilteredItemCountText = $"{filtered.Count} Item{(filtered.Count == 1 ? "" : "s")}";
					UpdateSelectionCounter();
				});

				for (int i = InitialChunkSize; i < filtered.Count; i += StreamChunkSize)
				{
					if (token.IsCancellationRequested || _isDisposed)
						return;

					await YieldForPaintAsync().ConfigureAwait(true);
					if (token.IsCancellationRequested || _isDisposed)
						return;

					var batch = filtered.Skip(i).Take(StreamChunkSize).ToList();
					await Dispatcher.UIThread.InvokeAsync(() =>
					{
						if (token.IsCancellationRequested || _isDisposed || !ReferenceEquals(MediaItems, collection))
							return;

						foreach (var item in batch)
							collection.Add(item);

						UpdateSelectionCounter();
					});
				}
			}
			catch (OperationCanceledException)
			{
				// Superseded by a newer filter/sort or disposal.
			}
		}

		#endregion

		#region File Deletion / Helpers

		private void TryDeletePhysicalFile(MediaItem item)
		{
			if (!item.IsImported)
				return;

			string? path = SafeGetFullPath(item.FilePath);
			if (path == null || !IsInsideAnyManagedFolder(path))
				return;

			try
			{
				if (File.Exists(path))
					File.Delete(path);
			}
			catch (Exception ex)
			{
				Debug.WriteLine(
					$"[GalleryViewModel] Could not delete physical file '{path}': {ex.Message}");
				_errorOverlayService.ShowNotice(
					$"Removed '{item.Title}' from the gallery, but could not delete the file on disk.",
					details: ex.Message,
					title: "File Cleanup Notice");
			}
		}

		private bool IsInsideAnyManagedFolder(string filePath)
		{
			return GetManagedFolders().Any(folder => IsPathInsideDirectory(filePath, folder.Path));
		}

		private static MediaType DetermineMediaTypeFromPath(string path)
		{
			string extension = Path.GetExtension(path).ToLowerInvariant();

			return extension switch
			{
				".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp" or ".gif" => MediaType.Image,
				".mp4" or ".mkv" or ".avi" or ".mov" or ".webm" => MediaType.Video,
				".mp3" or ".wav" or ".ogg" or ".m4a" or ".flac" => MediaType.Audio,
				".pdf" => MediaType.Document,
				_ => MediaType.Unknown
			};
		}

		private static ContentType ParseContentType(string displayValue)
		{
			return displayValue switch
			{
				"TeachingCard" or "Teaching Card" => ContentType.TeachingCard,
				"Worksheet" => ContentType.Worksheet,
				"Exam" => ContentType.Exam,
				"Flashcard" => ContentType.Flashcard,
				"Resource" => ContentType.Resource,
				"Guide" => ContentType.Guide,
				"Didactics" => ContentType.Didactics,
				"Administrative" => ContentType.Administrative,
				_ => ContentType.Other
			};
		}

		#endregion
	}
}
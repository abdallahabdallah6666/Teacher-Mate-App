using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DocumentFormat.OpenXml.InkML;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Teacher_companion.Models;
using Teacher_companion.Services;

namespace Teacher_companion.ViewModels
{
	public partial class GalleryViewModel : ViewModelBase
	{
		#region Constants & Static Fields

		private const string AscendingPathData = "M12,20L7,15H11V4H13V15H17L12,20Z";
		private const string DescendingPathData = "M12,4L17,9H13V20H11V9H7L12,4Z";

		private static readonly string[] AllowedExtensions = new[]
		{
			".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif",
			".mp4", ".mkv", ".avi", ".mov", ".webm",
			".mp3", ".wav", ".ogg", ".m4a", ".flac",
			".pdf"
		};

		#endregion

		#region Fields

		private readonly IWindowService _windowService;
		private readonly List<MediaItem> _allMediaItems = new();
		private MediaItem? _editingItem;
		private bool _isUpdatingSelection;

		#endregion

		#region Observable Properties

		// --- MEDIA COLLECTION PROPERTIES ---
		[ObservableProperty]
		private ObservableCollection<MediaItem> _mediaItems = new();

		[ObservableProperty]
		private MediaItem? _selectedMediaItem;

		// --- SELECTION PROPERTIES ---
		[ObservableProperty]
		private bool _isAllSelected;

		[ObservableProperty]
		private string _selectionCounterText = "0 selected";

		// --- SEARCH & STATE PROPERTIES ---
		[ObservableProperty]
		private string _searchQuery = string.Empty;

		[ObservableProperty]
		private bool _isEmpty;

		[ObservableProperty]
		private string _filteredItemCountText = "0 Items";

		// --- SELECTED FILTER STATES ---
		[ObservableProperty]
		private string _selectedFavoriteFilter = "All";

		[ObservableProperty]
		private string _selectedGrade = "All";

		[ObservableProperty]
		private string _selectedMediaType = "All";

		[ObservableProperty]
		private string _selectedContentType = "All";

		// --- SELECTED SORT STATES ---
		[ObservableProperty]
		private string _selectedSortOption = "Name";

		[ObservableProperty]
		private bool _isAscending = true;

		// --- IMPORT MODAL PROPERTIES ---
		[ObservableProperty]
		private bool _isImportModalOpen;

		[ObservableProperty]
		private string _importFilePath = string.Empty;

		[ObservableProperty]
		private string _importTitle = string.Empty;

		[ObservableProperty]
		private string _importSelectedGrade = "Grade 3";

		[ObservableProperty]
		private string _importSelectedContentType = "Worksheet";

		[ObservableProperty]
		private string _importErrorMessage = string.Empty;

		// --- EDIT MODAL PROPERTIES ---
		[ObservableProperty]
		private bool _isEditModalOpen;

		[ObservableProperty]
		private string _editTitle = string.Empty;

		[ObservableProperty]
		private string _editSelectedGrade = "Grade 3";

		[ObservableProperty]
		private string _editSelectedContentType = "Worksheet";

		// --- PREVIEW MODAL PROPERTIES ---
		[ObservableProperty]
		private bool _isPreviewModalOpen;

		[ObservableProperty]
		private MediaPreviewViewModel? _previewViewModel;

		#endregion

		#region Public Properties

		// --- FILTER OPTIONS LISTS ---
		public List<string> FavoriteFilterList { get; } = new() { "All", "Favorites Only", "Non-Favorites" };
		public List<string> GradesList { get; } = new() { "All", "Grade 3", "Grade 4", "Grade 5" };
		public List<string> MediaTypesList { get; } = new() { "All", "Image", "Video", "Document", "Audio" };
		public List<string> ContentTypesList { get; } = new()
		{
			"All", "Teaching Card", "Worksheet", "Exam", "Flashcard",
			"Resource", "Guide", "Didactics", "Administrative", "Other"
		};

		// --- SORT OPTIONS LIST ---
		public List<string> SortOptionsList { get; } = new() { "Name", "Date", "Media Type", "Content Type" };

		public string SortDirectionIconData => IsAscending ? AscendingPathData : DescendingPathData;

		#endregion

		#region Constructor

		public GalleryViewModel(IWindowService windowService)
		{
			_windowService = windowService;

			// Load media items asynchronously from DB on initialization
			_ = LoadMediaItemsFromDatabaseAsync();

			// Automatically scan disk folders and sync with DB on startups
			_ = ScanAndSyncAllAppFoldersAsync();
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
			if (_isUpdatingSelection) return;

			foreach (var item in MediaItems)
			{
				item.IsSelected = value;
			}
			UpdateSelectionCounter();
		}

		#endregion

		#region Commands - Card Interaction & Multi-Selection

		[RelayCommand]
		private void SelectMediaItem(MediaItem? item)
		{
			if (item == null) return;
			SelectedMediaItem = item;

			// Hook into the unified MediaPreviewViewModel and open preview modal
			PreviewViewModel = new MediaPreviewViewModel(item);
			IsPreviewModalOpen = true;
		}

		[RelayCommand]
		private void ClosePreviewModal()
		{
			// 1. Hide the modal first so Avalonia unloads the VideoView control 
			// and detaches its native hooks from the media player.
			IsPreviewModalOpen = false;

			// 2. Dispose the media player safely on the background priority 
			// after the UI control has completely unloaded.
			Dispatcher.UIThread.Post(() =>
			{
				PreviewViewModel?.Dispose();
				PreviewViewModel = null;
			}, DispatcherPriority.Background);
		}

		[RelayCommand]
		private async Task ToggleFavoriteAsync(MediaItem? item)
		{
			if (item == null) return;

			item.IsFavorite = !item.IsFavorite;

			await RunDbAsync(async db =>
			{
				db.MediaItems.Update(item);
				await db.SaveChangesAsync();
			});

			ApplyFilterAndSort();
		}

		[RelayCommand]
		private async Task DeleteMediaAsync(MediaItem? item)
		{
			if (item == null) return;

			TryDeletePhysicalFile(item);
			UnhookItem(item);

			await RunDbAsync(async db =>
			{
				db.MediaItems.Remove(item);
				await db.SaveChangesAsync();
			});

			_allMediaItems.Remove(item);
			ApplyFilterAndSort();
		}

		[RelayCommand]
		private async Task DeleteSelectionAsync()
		{
			var itemsToDelete = MediaItems.Where(x => x.IsSelected).ToList();
			if (!itemsToDelete.Any()) return;

			foreach (var item in itemsToDelete)
			{
				TryDeletePhysicalFile(item);
				UnhookItem(item);
			}

			await RunDbAsync(async db =>
			{
				db.MediaItems.RemoveRange(itemsToDelete);
				await db.SaveChangesAsync();
			});

			foreach (var item in itemsToDelete)
			{
				_allMediaItems.Remove(item);
			}

			ApplyFilterAndSort();
		}

		public void NotifyItemSelectionChanged()
		{
			UpdateSelectionCounter();
		}

		private void UpdateSelectionCounter()
		{
			_isUpdatingSelection = true;
			int selectedCount = MediaItems.Count(x => x.IsSelected);
			int totalCount = MediaItems.Count;

			SelectionCounterText = $"{selectedCount} selected";

			if (totalCount > 0 && selectedCount == totalCount)
			{
				IsAllSelected = true;
			}
			else if (selectedCount == 0)
			{
				IsAllSelected = false;
			}
			_isUpdatingSelection = false;
		}

		[RelayCommand]
		private void ToggleSortDirection()
		{
			IsAscending = !IsAscending;
		}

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
			_windowService.OpenWindow<TeacherDeskViewModel>();
			_windowService.CloseCurrentWindow(this);
		}

		#endregion

		#region Commands - Import Modal Control

		[RelayCommand]
		private void OpenImportModal()
		{
			ImportFilePath = string.Empty;
			ImportTitle = string.Empty;
			ImportErrorMessage = string.Empty;
			ImportSelectedGrade = GradesList.FirstOrDefault(g => g != "All") ?? "Grade 3";
			ImportSelectedContentType = ContentTypesList.FirstOrDefault(c => c != "All") ?? "Worksheet";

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
				System.Diagnostics.Debug.WriteLine("[GalleryViewModel] Unable to locate valid StorageProvider.");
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
						Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp", "*.gif", "*.mp4", "*.mkv", "*.avi", "*.mov", "*.mp3", "*.wav", "*.ogg", "*.pdf" }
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
			if (selectedFile == null) return;

			ImportFilePath = selectedFile.Path.LocalPath;
			ImportErrorMessage = string.Empty;

			if (string.IsNullOrWhiteSpace(ImportTitle))
			{
				ImportTitle = Path.GetFileNameWithoutExtension(ImportFilePath);
			}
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

			string extension = Path.GetExtension(ImportFilePath).ToLowerInvariant();
			if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
			{
				ImportErrorMessage = $"Invalid extension ('{extension}'). Allowed formats: {string.Join(", ", AllowedExtensions)}";
				return;
			}

			ImportErrorMessage = string.Empty;

			if (string.IsNullOrWhiteSpace(ImportTitle))
			{
				ImportTitle = Path.GetFileNameWithoutExtension(ImportFilePath);
			}

			try
			{
				string originalFileName = Path.GetFileName(ImportFilePath);
				string destinationPath = App.PathService.GetInternalAssetPath(AssetCategory.Gallery, originalFileName);

				File.Copy(ImportFilePath, destinationPath, overwrite: true);

				string savedFileName = Path.GetFileName(destinationPath);
				long fileSizeBytes = new FileInfo(destinationPath).Length;
				MediaType mediaType = DetermineMediaTypeFromPath(destinationPath);

				var newItem = new MediaItem
				{
					Title = ImportTitle.Trim(),
					FileName = savedFileName,
					FilePath = destinationPath,
					IsImported = true,
					MediaType = mediaType,
					ContentType = ParseContentType(ImportSelectedContentType),
					Grade = ImportSelectedGrade,
					FileSizeBytes = fileSizeBytes,
					CreatedDate = DateTime.Now
				};

				// Load thumbnail immediately if it's an image
				if (newItem.MediaType == MediaType.Image && File.Exists(destinationPath))
				{
					newItem.Thumbnail = new Bitmap(destinationPath);
				}

				HookItem(newItem);

				await RunDbAsync(async db =>
				{
					await db.MediaItems.AddAsync(newItem);
					await db.SaveChangesAsync();
				});

				_allMediaItems.Add(newItem);
				ApplyFilterAndSort();

				IsImportModalOpen = false;
			}
			catch (Exception ex)
			{
				ImportErrorMessage = $"Failed to import file: {ex.Message}";
			}
		}

		#endregion

		#region Commands - Edit Modal Control

		[RelayCommand]
		private void EditMedia(MediaItem? item)
		{
			if (item == null) return;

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
			if (_editingItem == null || string.IsNullOrWhiteSpace(EditTitle))
				return;

			_editingItem.Title = EditTitle;
			_editingItem.Grade = EditSelectedGrade;
			_editingItem.ContentType = ParseContentType(EditSelectedContentType);

			await RunDbAsync(async db =>
			{
				db.MediaItems.Update(_editingItem);
				await db.SaveChangesAsync();
			});

			ApplyFilterAndSort();

			IsEditModalOpen = false;
			_editingItem = null;
		}

		#endregion

		#region Private Methods

		[RelayCommand]
		private async Task ScanAndSyncAllAppFoldersAsync()
		{
			try
			{
				// Yield immediately so window opening has zero latency
				await Task.Yield();

				// Define a mapping of directory paths to their respective ContentTypes
				var folderMappings = new Dictionary<string, ContentType>
				{
					{ App.PathService.TeachingCardsCacheDir, ContentType.TeachingCard },
					{ App.PathService.ExamsCacheDir, ContentType.Exam },
					{ App.PathService.WorksheetsCacheDir, ContentType.Worksheet },
					{ App.PathService.ResourcesDir, ContentType.Resource },
					{ App.PathService.GalleryDir, ContentType.Other }
				};

				await RunDbAsync(async db =>
				{
					// Get all existing file paths currently tracked in the database
					var existingPaths = await db.MediaItems
						.Select(m => m.FilePath)
						.ToListAsync();

					bool changesMade = false;

					foreach (var mapping in folderMappings)
					{
						string targetDir = mapping.Key;
						ContentType defaultContentType = mapping.Value;

						if (Directory.Exists(targetDir))
						{
							// Get all matching files inside this specific directory
							var diskFiles = Directory.GetFiles(targetDir, "*.*", SearchOption.AllDirectories)
								.Where(file => AllowedExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
								.ToList();

							foreach (var filePath in diskFiles)
							{
								// If the file path isn't registered in the database yet, index it!
								if (!existingPaths.Contains(filePath, StringComparer.OrdinalIgnoreCase))
								{
									string fileName = Path.GetFileName(filePath);
									string title = Path.GetFileNameWithoutExtension(fileName);
									long fileSizeBytes = new FileInfo(filePath).Length;
									MediaType mediaType = DetermineMediaTypeFromPath(filePath);

									var newItem = new MediaItem
									{
										Title = title,
										FileName = fileName,
										FilePath = filePath, // Save the actual internal disk path directly
										IsImported = true,
										MediaType = mediaType,
										ContentType = defaultContentType, // Automatically assign category based on folder!
										Grade = "All",
										FileSizeBytes = fileSizeBytes,
										CreatedDate = File.GetCreationTime(filePath)
									};

									await db.MediaItems.AddAsync(newItem);

									// Track it locally in our list so duplicates aren't added in the same loop execution
									existingPaths.Add(filePath);
									changesMade = true;
								}
							}
						}
					}

					if (changesMade)
					{
						await db.SaveChangesAsync();
					}
				});

				// Reload the refreshed item list into memory
				await LoadMediaItemsFromDatabaseAsync();
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[GalleryViewModel] Multi-folder Scan & Sync failed: {ex.Message}");
			}
		}

		private async Task LoadMediaItemsFromDatabaseAsync()
		{
			try
			{
				// Yield immediately so window opening has zero latency
				await Task.Yield();

				var items = await RunDbAsync(async db =>
				{
					return await db.MediaItems.AsNoTracking().ToListAsync();
				});

				foreach (var oldItem in _allMediaItems) UnhookItem(oldItem);
				_allMediaItems.Clear();

				foreach (var item in items)
				{
					HookItem(item);
					_allMediaItems.Add(item);
				}

				PopulateThumbnails(); // <-- Loads image bitmaps into memory for card thumbnails
				ApplyFilterAndSort();
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[GalleryViewModel] Error loading media items: {ex.Message}");
			}
		}

		private void PopulateThumbnails()
		{
			foreach (var item in _allMediaItems)
			{
				if (item.MediaType == MediaType.Image)
				{
					try
					{
						string path = !string.IsNullOrWhiteSpace(item.FilePath) && File.Exists(item.FilePath)
							? item.FilePath
							: Path.Combine(App.PathService.GalleryDir, item.FileName);

						if (File.Exists(path))
						{
							item.Thumbnail = new Bitmap(path);
						}
					}
					catch (Exception ex)
					{
						System.Diagnostics.Debug.WriteLine($"[GalleryViewModel] Failed to load thumbnail for {item.Title}: {ex.Message}");
					}
				}
			}
		}

		private void HookItem(MediaItem item)
		{
			item.PropertyChanged += MediaItem_PropertyChanged;
		}

		private void UnhookItem(MediaItem item)
		{
			item.PropertyChanged -= MediaItem_PropertyChanged;
		}

		private void MediaItem_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(MediaItem.IsSelected))
			{
				UpdateSelectionCounter();
			}
		}

		private void ApplyFilterAndSort()
		{
			IEnumerable<MediaItem> query = _allMediaItems;

			// 1. Text Search Filter
			if (!string.IsNullOrWhiteSpace(SearchQuery))
			{
				query = query.Where(x => x.Title.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase));
			}

			// 2. Favorite Filter
			if (SelectedFavoriteFilter == "Favorites Only")
			{
				query = query.Where(x => x.IsFavorite);
			}
			else if (SelectedFavoriteFilter == "Non-Favorites")
			{
				query = query.Where(x => !x.IsFavorite);
			}

			// 3. Grade Filter
			if (SelectedGrade != "All")
			{
				query = query.Where(x => x.Grade.Equals(SelectedGrade, StringComparison.OrdinalIgnoreCase));
			}

			// 4. Media Type Filter
			if (SelectedMediaType != "All")
			{
				query = query.Where(x => x.MediaType.ToString().Equals(SelectedMediaType, StringComparison.OrdinalIgnoreCase));
			}

			// 5. Content Type Filter
			if (SelectedContentType != "All")
			{
				query = query.Where(x => x.ContentTypeDisplay.Equals(SelectedContentType, StringComparison.OrdinalIgnoreCase));
			}

			// 6. Sorting
			query = SelectedSortOption switch
			{
				"Date" => IsAscending ? query.OrderBy(x => x.CreatedDate) : query.OrderByDescending(x => x.CreatedDate),
				"Media Type" => IsAscending ? query.OrderBy(x => x.MediaType) : query.OrderByDescending(x => x.MediaType),
				"Content Type" => IsAscending ? query.OrderBy(x => x.ContentTypeDisplay) : query.OrderByDescending(x => x.ContentTypeDisplay),
				_ => IsAscending ? query.OrderBy(x => x.Title) : query.OrderByDescending(x => x.Title)
			};

			MediaItems = new ObservableCollection<MediaItem>(query.ToList());
			IsEmpty = !MediaItems.Any();
			FilteredItemCountText = $"{MediaItems.Count} Item{(MediaItems.Count == 1 ? "" : "s")}";
			UpdateSelectionCounter();
		}

		private void TryDeletePhysicalFile(MediaItem item)
		{
			try
			{
				if (item.IsImported && !string.IsNullOrWhiteSpace(item.FileName))
				{
					string fullPath = !string.IsNullOrWhiteSpace(item.FilePath) && File.Exists(item.FilePath)
						? item.FilePath
						: Path.Combine(App.PathService.GalleryDir, item.FileName);

					if (File.Exists(fullPath))
					{
						File.Delete(fullPath);
					}
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[GalleryViewModel] Failed to delete physical file: {ex.Message}");
			}
		}

		private static MediaType DetermineMediaTypeFromPath(string path)
		{
			string ext = Path.GetExtension(path).ToLowerInvariant();

			return ext switch
			{
				".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp" or ".gif" => MediaType.Image,
				".mp4" or ".mkv" or ".avi" or ".mov" or ".webm" => MediaType.Video,
				".mp3" or ".wav" or ".ogg" or ".m4a" or ".flac" => MediaType.Audio,
				_ => MediaType.Document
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
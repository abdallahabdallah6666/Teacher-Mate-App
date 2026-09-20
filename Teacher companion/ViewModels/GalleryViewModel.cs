using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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

		#endregion

		#region Observable Properties

		// --- ITEM PREVIEW MODAL PROPERTIES ---
		[ObservableProperty]
		private bool _isModalVisible;

		[ObservableProperty]
		private string _selectedHtmlContent = string.Empty;

		[ObservableProperty]
		private string _selectedItemTitle = string.Empty;

		[ObservableProperty]
		private string _selectedItemFilePath = string.Empty;

		[ObservableProperty]
		private bool _isSelectedItemFavorite;

		// --- MEDIA COLLECTION PROPERTIES ---
		[ObservableProperty]
		private ObservableCollection<MediaItem> _mediaItems = new();

		[ObservableProperty]
		private MediaItem? _selectedMediaItem;

		// --- SEARCH & STATE PROPERTIES ---
		[ObservableProperty]
		private string _searchQuery = string.Empty;

		[ObservableProperty]
		private bool _isEmpty;

		[ObservableProperty]
		private string _filteredItemCountText = "0 Items";

		// --- SELECTED FILTER STATES ---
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

		#endregion

		#region Public Properties

		// --- FILTER OPTIONS LISTS ---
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
		}

		#endregion

		#region Property Changed Handlers

		partial void OnSearchQueryChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedGradeChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedMediaTypeChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedContentTypeChanged(string value) => ApplyFilterAndSort();
		partial void OnSelectedSortOptionChanged(string value) => ApplyFilterAndSort();
		partial void OnIsAscendingChanged(bool value)
		{
			OnPropertyChanged(nameof(SortDirectionIconData));
			ApplyFilterAndSort();
		}

		#endregion

		#region Commands - Card Click & Preview Modal Control

		[RelayCommand]
		private void SelectMediaItem(MediaItem? item)
		{
			if (item == null) return;

			SelectedMediaItem = item;
			SelectedItemTitle = item.Title;
			SelectedItemFilePath = item.FilePath;
			IsSelectedItemFavorite = item.IsFavorite;

			// Construct content preview HTML for NativeWebView
			SelectedHtmlContent = BuildHtmlPreviewPayload(item);

			// Show preview modal
			IsModalVisible = true;
		}

		[RelayCommand]
		private void CloseModal()
		{
			IsModalVisible = false;
			SelectedHtmlContent = string.Empty;
			SelectedItemTitle = string.Empty;
			SelectedItemFilePath = string.Empty;
			SelectedMediaItem = null;
		}

		[RelayCommand]
		private async Task ToggleFavoriteForSelectedAsync()
		{
			if (SelectedMediaItem == null) return;

			SelectedMediaItem.IsFavorite = !SelectedMediaItem.IsFavorite;
			IsSelectedItemFavorite = SelectedMediaItem.IsFavorite;

			await RunDbAsync(async db =>
			{
				db.MediaItems.Update(SelectedMediaItem);
				await db.SaveChangesAsync();
			});
		}

		[RelayCommand]
		private async Task DeleteSelectedItemAsync()
		{
			if (SelectedMediaItem == null) return;

			var itemToDelete = SelectedMediaItem;

			// Close modal first
			CloseModal();

			// Remove from DB
			await RunDbAsync(async db =>
			{
				db.MediaItems.Remove(itemToDelete);
				await db.SaveChangesAsync();
			});

			// Remove from in-memory collection
			_allMediaItems.Remove(itemToDelete);

			ApplyFilterAndSort();
		}

		[RelayCommand]
		private void ExportSelectedItem()
		{
			if (SelectedMediaItem == null) return;
			// File export logic for the currently opened modal item
		}

		#endregion

		#region Commands - Navigation & State Operations

		[RelayCommand]
		private void ToggleSortDirection()
		{
			IsAscending = !IsAscending;
		}

		[RelayCommand]
		private void ResetFilters()
		{
			SearchQuery = string.Empty;
			SelectedGrade = "All";
			SelectedMediaType = "All";
			SelectedContentType = "All";
			SelectedSortOption = "Name";
			IsAscending = true;
		}

		[RelayCommand]
		private async Task ToggleFavoriteAsync(MediaItem? item)
		{
			if (item == null) return;

			item.IsFavorite = !item.IsFavorite;

			if (SelectedMediaItem == item)
			{
				IsSelectedItemFavorite = item.IsFavorite;
			}

			await RunDbAsync(async db =>
			{
				db.MediaItems.Update(item);
				await db.SaveChangesAsync();
			});
		}

		[RelayCommand]
		private async Task DeleteMediaAsync(MediaItem? item)
		{
			if (item == null) return;

			await RunDbAsync(async db =>
			{
				db.MediaItems.Remove(item);
				await db.SaveChangesAsync();
			});

			_allMediaItems.Remove(item);

			if (SelectedMediaItem == item)
			{
				CloseModal();
			}

			ApplyFilterAndSort();
		}

		[RelayCommand]
		private void ExportMedia(MediaItem? item)
		{
			// Single file export logic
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
						Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp", "*.gif", "*.mp4", "*.mkv", "*.avi", "*.mov", "*.mp3", "*.wav", "*.ogg", "*.pdf", "*.docx", "*.xlsx" }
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

			long fileSizeBytes = new FileInfo(ImportFilePath).Length;
			MediaType mediaType = DetermineMediaTypeFromPath(ImportFilePath);

			var newItem = new MediaItem
			{
				Title = ImportTitle.Trim(),
				FilePath = ImportFilePath,
				MediaType = mediaType,
				ContentType = ParseContentType(ImportSelectedContentType),
				Grade = ImportSelectedGrade,
				FileSizeBytes = fileSizeBytes,
				CreatedDate = DateTime.Now
			};

			await RunDbAsync(async db =>
			{
				await db.MediaItems.AddAsync(newItem);
				await db.SaveChangesAsync();
			});

			_allMediaItems.Add(newItem);
			ApplyFilterAndSort();

			IsImportModalOpen = false;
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

		private async Task LoadMediaItemsFromDatabaseAsync()
		{
			try
			{
				var items = await RunDbAsync(async db =>
				{
					return await db.MediaItems.AsNoTracking().ToListAsync();
				});

				_allMediaItems.Clear();
				_allMediaItems.AddRange(items);

				ApplyFilterAndSort();
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"[GalleryViewModel] Error loading media items: {ex.Message}");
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

			// 2. Grade Filter
			if (SelectedGrade != "All")
			{
				query = query.Where(x => x.Grade.Equals(SelectedGrade, StringComparison.OrdinalIgnoreCase));
			}

			// 3. Media Type Filter
			if (SelectedMediaType != "All")
			{
				query = query.Where(x => x.MediaType.ToString().Equals(SelectedMediaType, StringComparison.OrdinalIgnoreCase));
			}

			// 4. Content Type Filter
			if (SelectedContentType != "All")
			{
				query = query.Where(x => x.ContentTypeDisplay.Equals(SelectedContentType, StringComparison.OrdinalIgnoreCase));
			}

			// 5. Sorting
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
		}

		private static string BuildHtmlPreviewPayload(MediaItem item)
		{
			if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
			{
				return "<html><body style='display:flex;justify-content:center;align-items:center;height:100vh;font-family:sans-serif;'><h3>File not found or missing path.</h3></body></html>";
			}

			string fileUri = new Uri(item.FilePath).AbsoluteUri;

			return item.MediaType switch
			{
				MediaType.Image => $@"
					<html><body style='margin:0;background:#111;display:flex;justify-content:center;align-items:center;height:100vh;'>
						<img src='{fileUri}' style='max-width:100%;max-height:100%;object-fit:contain;' />
					</body></html>",

				MediaType.Video => $@"
					<html><body style='margin:0;background:#000;display:flex;justify-content:center;align-items:center;height:100vh;'>
						<video controls autoplay style='max-width:100%;max-height:100%;'>
							<source src='{fileUri}' />
						</video>
					</body></html>",

				MediaType.Audio => $@"
					<html><body style='margin:0;background:#f5f5f5;display:flex;flex-direction:column;justify-content:center;align-items:center;height:100vh;font-family:sans-serif;'>
						<h2>{item.Title}</h2>
						<audio controls style='width:80%;'>
							<source src='{fileUri}' />
						</audio>
					</body></html>",

				_ => $@"
					<html><body style='margin:0;height:100vh;'>
						<iframe src='{fileUri}' style='width:100%;height:100%;border:none;'></iframe>
					</body></html>"
			};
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
				"Teaching Card" => ContentType.TeachingCard,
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
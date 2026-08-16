using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using NetCoreAudio;
using Teacher_companion.Data;
using TeacherCompanion.Models;
using Teacher_companion.Services;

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

        public ResourceSettingsViewModel(IWindowService windowService)
        {
            _windowService = windowService;
            _dbContext = App.DbContext ?? throw new InvalidOperationException("App.DbContext is uninitialized.");

            // Handle playback completion automatically across platforms
            _audioPlayer.PlaybackFinished += (sender, e) =>
            {
                IsPlayingAudio = false;
                CurrentlyPlayingPath = null;
                StatusMessage = "Playback finished.";
            };

            _ = LoadCurriculumTreeAsync();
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
            CurriculumNodes.Clear();
            string selectedLevel = ActiveTabIndex switch
            {
                0 => "3AP",
                1 => "4AP",
                2 => "5AP",
                _ => "3AP"
            };

            try
            {
                var sequences = await _dbContext.Set<SequenceModel>()
                    .AsNoTracking()
                    .Where(s => s.Level == selectedLevel)
                    .Include(s => s.Sections)
                        .ThenInclude(sec => sec.Sessions)
                    .OrderBy(s => s.SequenceIndex)
                    .ToListAsync();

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
                    CurriculumNodes.Add(seqNode);
                }
                StatusMessage = $"Loaded curriculum for {selectedLevel}. Select a lesson session.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading tree: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task OnSessionSelectedAsync(int sessionId)
        {
            _selectedSessionId = sessionId;
            if (_selectedSessionId <= 0) return;

            try
            {
                var allResources = await _dbContext.LessonResources
                    .AsNoTracking()
                    .Where(r => r.SessionModelId == _selectedSessionId)
                    .ToListAsync();

                // Split into Pictures vs Audios based on enum type
                PictureResources = new ObservableCollection<LessonResource>(
                    allResources.Where(r => r.Type == ResourceType.Image || r.Type == ResourceType.TeachingCard || r.Type == ResourceType.Worksheet)
                );

                AudioResources = new ObservableCollection<LessonResource>(
                    allResources.Where(r => r.Type == ResourceType.Audio)
                );

                StatusMessage = $"Loaded assets for Session ID {_selectedSessionId}.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error loading session resources: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task UploadPictureAsync()
        {
            if (_selectedSessionId <= 0)
            {
                StatusMessage = "Please select a specific lesson session from the tree on the left first!";
                return;
            }

            var storageProvider = GetStorageProvider();
            if (storageProvider == null)
            {
                StatusMessage = "Error: Could not access window storage provider.";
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

                // Validation: Check Image Resolution (At least 800x800px)
                try
                {
                    using var bitmap = new Bitmap(path);
                    if (bitmap.PixelSize.Width < 800 || bitmap.PixelSize.Height < 800)
                    {
                        StatusMessage = $"Validation Failed: Image resolution must be at least 800x800px. (Current: {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height})";
                        return;
                    }
                }
                catch
                {
                    StatusMessage = "Invalid image file format or corrupted file.";
                    return;
                }

                await SaveAndLinkResourceAsync(path, ResourceType.Image);
            }
        }

        [RelayCommand]
        public async Task UploadAudioAsync()
        {
            if (_selectedSessionId <= 0)
            {
                StatusMessage = "Please select a specific lesson session from the tree on the left first!";
                return;
            }

            var storageProvider = GetStorageProvider();
            if (storageProvider == null)
            {
                StatusMessage = "Error: Could not access window storage provider.";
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

                // Validation: Check audio file size limit (Rough ceiling check <= 50MB)
                bool isValidDuration = CheckAudioFileSizeUnderLimit(path);
                if (!isValidDuration)
                {
                    StatusMessage = "Validation Failed: Audio track is too large or exceeds the 50MB size limit.";
                    return;
                }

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
                StatusMessage = $"Audio Error: {ex.Message}";
                IsPlayingAudio = false;
                CurrentlyPlayingPath = null;
            }
        }

        private async Task StopAudioIfPlayingAsync()
        {
            if (_audioPlayer.Playing)
            {
                await _audioPlayer.Stop();
                IsPlayingAudio = false;
                CurrentlyPlayingPath = null;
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

        private bool CheckAudioFileSizeUnderLimit(string filePath)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                return fileInfo.Length <= 50 * 1024 * 1024; // Max ~50MB limit
            }
            catch
            {
                return false;
            }
        }

        private async Task SaveAndLinkResourceAsync(string sourceFilePath, ResourceType type)
        {
            try
            {
                string targetDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "LessonResources");
                if (!Directory.Exists(targetDirectory)) Directory.CreateDirectory(targetDirectory);

                string fileName = $"{Guid.NewGuid()}_{Path.GetFileName(sourceFilePath)}";
                string destinationFullPath = Path.Combine(targetDirectory, fileName);
                string relativePath = Path.Combine("Assets", "LessonResources", fileName);

                if (File.Exists(sourceFilePath))
                {
                    File.Copy(sourceFilePath, destinationFullPath, true);
                }

                var newResource = new LessonResource
                {
                    SessionModelId = _selectedSessionId,
                    Title = Path.GetFileNameWithoutExtension(sourceFilePath),
                    Type = type,
                    ResourcePath = relativePath
                };

                _dbContext.LessonResources.Add(newResource);
                await _dbContext.SaveChangesAsync();

                if (type == ResourceType.Audio)
                    AudioResources.Add(newResource);
                else
                    PictureResources.Add(newResource);

                StatusMessage = "Resource uploaded, validated, and linked successfully!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Upload failed: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task DeleteResourceAsync(LessonResource? resource)
        {
            if (resource == null) return;

            try
            {
                await StopAudioIfPlayingAsync();

                if (File.Exists(resource.FullPath))
                {
                    File.Delete(resource.FullPath);
                }

                _dbContext.LessonResources.Remove(resource);
                await _dbContext.SaveChangesAsync();

                PictureResources.Remove(resource);
                AudioResources.Remove(resource);
                StatusMessage = "Resource deleted.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Delete failed: {ex.Message}";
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
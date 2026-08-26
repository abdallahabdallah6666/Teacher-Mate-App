using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
    public class UpdateInfo
    {
        [JsonPropertyName("latest_version")]
        public string LatestVersion { get; set; } = "1.0.0.0";

        [JsonPropertyName("release_date")]
        public string ReleaseDate { get; set; } = string.Empty;

        [JsonPropertyName("release_notes")]
        public string ReleaseNotes { get; set; } = string.Empty;

        [JsonPropertyName("download_url")]
        public string DownloadUrl { get; set; } = string.Empty;

        [JsonPropertyName("is_mandatory")]
        public bool IsMandatory { get; set; }
    }

    public class UpdateService : IDisposable
    {
        private const string GistRawUrl =
            "https://gist.githubusercontent.com/abdallahabdallah6666/641b408b9a8fa112403cfbf94062d178/raw/version.json";

        private readonly HttpClient _httpClient;
        private bool _disposed;

        public UpdateService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(5)
            };

            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "TeacherMate-DesktopApp/1.0");

            _httpClient.DefaultRequestHeaders.CacheControl =
                new System.Net.Http.Headers.CacheControlHeaderValue
                {
                    NoCache = true,
                    NoStore = true,
                    MustRevalidate = true
                };

            _httpClient.DefaultRequestHeaders.Pragma.ParseAdd(
                "no-cache");
        }

        public async Task<(bool IsUpdateAvailable, UpdateInfo? Info)>
            CheckForUpdatesAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(UpdateService));

            try
            {
                // Unique query parameter prevents stale CDN/cache responses.
                string url =
                    $"{GistRawUrl}?nocache={Guid.NewGuid():N}";

                var updateInfo =
                    await _httpClient.GetFromJsonAsync<UpdateInfo>(url);

                if (updateInfo == null ||
                    string.IsNullOrWhiteSpace(updateInfo.LatestVersion))
                {
                    return (false, null);
                }

                var currentVersion =
                    Assembly.GetExecutingAssembly()
                        .GetName()
                        .Version
                    ?? new Version(1, 0, 0, 0);

                if (!Version.TryParse(
                        updateInfo.LatestVersion.Trim(),
                        out var latestVersion))
                {
                    return (false, null);
                }

                if (latestVersion > currentVersion)
                {
                    return (true, updateInfo);
                }

                return (false, null);
            }
            catch (HttpRequestException)
            {
                return (false, null);
            }
            catch (TaskCanceledException)
            {
                return (false, null);
            }
            catch (Exception)
            {
                return (false, null);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _httpClient.Dispose();
        }
    }
}
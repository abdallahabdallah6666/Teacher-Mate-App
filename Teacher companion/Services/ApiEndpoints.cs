using System;
using System.IO;
using System.Text.Json;

namespace Teacher_companion.Services
{
    public static class ApiEndpoints
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        static ApiEndpoints()
        {
            ApiBaseUrl = Environment.GetEnvironmentVariable("TEACHER_MATE_API_BASE_URL")?.Trim().TrimEnd('/')
                ?? LoadBaseUrlFromSettings();
        }

        public static string ApiBaseUrl { get; }

        private static string LoadBaseUrlFromSettings()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
                if (!File.Exists(path)) return string.Empty;
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                return document.RootElement.TryGetProperty("TeacherMateApiBaseUrl", out var value)
                    ? (value.GetString() ?? string.Empty).Trim().TrimEnd('/')
                    : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public static Uri BuildApiUri(string route)
        {
            if (string.IsNullOrWhiteSpace(ApiBaseUrl) ||
                !Uri.TryCreate(ApiBaseUrl, UriKind.Absolute, out var baseUri) ||
                baseUri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    "Teacher Mate server URL is not configured. Set TeacherMateApiBaseUrl in appsettings.json or TEACHER_MATE_API_BASE_URL to your deployed HTTPS website URL.");
            }

            return new Uri(baseUri, route.TrimStart('/'));
        }
    }
}
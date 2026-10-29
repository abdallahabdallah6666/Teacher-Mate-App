using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
    internal class GeminiService
    {
        private readonly HttpClient _httpClient;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public GeminiService(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        public GeminiService() : this(new HttpClient())
        {
        }

        public async Task<string> GenerateContentAsync(
            string prompt,
            string? systemInstructionText = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException("Prompt cannot be empty.", nameof(prompt));

            var license = Teacher_companion.ViewModels.LicenseStorageService.LoadLicense();
            if (license == null || string.IsNullOrWhiteSpace(license.LicenseKey))
                throw new InvalidOperationException("A locally activated Teacher Mate license is required for online AI generation.");

            var payload = new
            {
                prompt,
                systemInstruction = systemInstructionText,
                licenseKey = license.LicenseKey
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                ApiEndpoints.BuildApiUri("/api/desktop/gemini/generate"))
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(payload, JsonOptions),
                    Encoding.UTF8,
                    "application/json")
            };

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            string responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string message = "Teacher Mate AI request failed.";
                try
                {
                    using var errorDocument = JsonDocument.Parse(responseContent);
                    if (errorDocument.RootElement.TryGetProperty("error", out var error))
                        message = error.GetString() ?? message;
                }
                catch { }

                throw new HttpRequestException(message, null, response.StatusCode);
            }

            using var document = JsonDocument.Parse(responseContent);
            return document.RootElement.TryGetProperty("text", out var textElement)
                ? textElement.GetString() ?? string.Empty
                : string.Empty;
        }
    }
}
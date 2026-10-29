using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
    public static class TeacherMateApiClient
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        public static async Task SendVerificationCodeAsync(string email, CancellationToken cancellationToken = default)
        {
            await PostAsync("/api/desktop/verification/send", new { email }, cancellationToken);
        }

        public static async Task VerifyVerificationCodeAsync(string email, string code, CancellationToken cancellationToken = default)
        {
            await PostAsync("/api/desktop/verification/verify", new { email, code }, cancellationToken);
        }

        private static async Task PostAsync(string route, object payload, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, ApiEndpoints.BuildApiUri(route))
            {
                Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
            };
            using var response = await Http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (response.IsSuccessStatusCode) return;

            string message = "Teacher Mate server request failed.";
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.TryGetProperty("error", out var error))
                    message = error.GetString() ?? message;
            }
            catch { }
            throw new HttpRequestException(message, null, response.StatusCode);
        }
    }
}

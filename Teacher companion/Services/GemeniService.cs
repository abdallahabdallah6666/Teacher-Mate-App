using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
	internal class GeminiService
	{
		private readonly HttpClient _httpClient;
		private const string ModelName = "gemini-3.1-flash-lite";
		private const string BaseEndpoint = "https://generativelanguage.googleapis.com/v1beta/models";

		// Standard JSON Serializer Options
		private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
		};

		public GeminiService(HttpClient httpClient)
		{
			_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
		}

		public GeminiService() : this(new HttpClient())
		{
		}

		/// <summary>
		/// Sends a prompt to Gemini with an optional system instruction.
		/// </summary>
		public async Task<string> GenerateContentAsync(
			string prompt,
			string apiKey,
			string? systemInstructionText = null,
			CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(prompt))
				throw new ArgumentException("Prompt cannot be empty.", nameof(prompt));

			if (string.IsNullOrWhiteSpace(apiKey))
				throw new ArgumentException("API key is required.", nameof(apiKey));

			string requestUrl = $"{BaseEndpoint}/{ModelName}:generateContent";

			// Build JSON payload
			var requestPayload = new GeminiRequest
			{
				Contents = new List<Content>
				{
					new Content
					{
						Parts = new List<Part>
						{
							new Part { Text = prompt }
						}
					}
				}
			};

			if (!string.IsNullOrWhiteSpace(systemInstructionText))
			{
				requestPayload.SystemInstruction = new SystemInstruction
				{
					Parts = new List<Part>
					{
						new Part { Text = systemInstructionText }
					}
				};
			}

			string jsonBody = JsonSerializer.Serialize(requestPayload, JsonOptions);

			using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
			{
				Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
			};

			// Add auth key
			request.Headers.Add("x-goog-api-key", apiKey);

			HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
			string responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				throw new HttpRequestException($"Gemini API Error [{response.StatusCode}]: {responseContent}");
			}

			// Parse response payload
			var result = JsonSerializer.Deserialize<GeminiResponse>(responseContent, JsonOptions);

			string? generatedText = result?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;

			return generatedText ?? string.Empty;
		}

		#region DTOs (Data Transfer Objects)

		public class GeminiRequest
		{
			[JsonPropertyName("contents")]
			public List<Content> Contents { get; set; } = new();

			[JsonPropertyName("systemInstruction")]
			public SystemInstruction? SystemInstruction { get; set; }
		}

		public class SystemInstruction
		{
			[JsonPropertyName("parts")]
			public List<Part> Parts { get; set; } = new();
		}

		public class Content
		{
			[JsonPropertyName("parts")]
			public List<Part> Parts { get; set; } = new();
		}

		public class Part
		{
			[JsonPropertyName("text")]
			public string Text { get; set; } = string.Empty;
		}

		public class GeminiResponse
		{
			[JsonPropertyName("candidates")]
			public List<Candidate>? Candidates { get; set; }
		}

		public class Candidate
		{
			[JsonPropertyName("content")]
			public Content? Content { get; set; }
		}

		#endregion
	}
}
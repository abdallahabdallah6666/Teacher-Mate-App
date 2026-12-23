using System;
using System.Collections.Generic;
using System.Diagnostics;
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
		private readonly IErrorOverlayService _errorOverlayService;

		// Standard JSON Serializer Options
		private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
		};

		public GeminiService(
			HttpClient httpClient,
			IErrorOverlayService? errorOverlayService = null)
		{
			_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
		}

		public GeminiService(IErrorOverlayService? errorOverlayService = null)
			: this(new HttpClient(), errorOverlayService)
		{
		}

		/// <summary>
		/// Sends a prompt to Gemini with an optional system instruction using settings from ApiEndpoints.
		/// </summary>
		public async Task<string> GenerateContentAsync(
			string prompt,
			string? systemInstructionText = null,
			CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(prompt))
			{
				var ex = new ArgumentException("Prompt cannot be empty.", nameof(prompt));
				_errorOverlayService.ShowNotice(
					"Please enter a prompt before generating content.",
					details: ex.ToString(),
					title: "Gemini Notice");
				throw ex;
			}

			// Fetch dynamic values directly from ApiEndpoints
			string requestUrl = ApiEndpoints.GeminiGenerateEndpoint;
			string apiKey = ApiEndpoints.GeminiApiKey;

			if (string.IsNullOrWhiteSpace(apiKey))
			{
				var ex = new InvalidOperationException("Gemini API key is not configured in ApiEndpoints.");
				_errorOverlayService.ShowNotice(
					"Gemini API key is not configured.",
					details: ex.ToString(),
					title: "Gemini Configuration Error");
				throw ex;
			}

			try
			{
				var requestPayload = new GeminiRequest
				{
					Contents = new List<Content>
					{
						new Content
						{
							Parts = new List<Part> { new Part { Text = prompt } }
						}
					}
				};

				if (!string.IsNullOrWhiteSpace(systemInstructionText))
				{
					requestPayload.SystemInstruction = new SystemInstruction
					{
						Parts = new List<Part> { new Part { Text = systemInstructionText } }
					};
				}

				string jsonBody = JsonSerializer.Serialize(requestPayload, JsonOptions);

				using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl)
				{
					Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
				};

				// Add API key safely to avoid header parsing exceptions
				request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey.Trim());

				HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
				string responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

				if (!response.IsSuccessStatusCode)
				{
					var httpEx = new HttpRequestException($"Gemini API Error [{response.StatusCode}]: {responseContent}");
					Debug.WriteLine($"[GeminiService] {httpEx.Message}");
					_errorOverlayService.ShowNotice(
						$"Gemini request failed ({(int)response.StatusCode} {response.ReasonPhrase}).",
						details: responseContent,
						title: "Gemini API Error");
					throw httpEx;
				}

				var result = JsonSerializer.Deserialize<GeminiResponse>(responseContent, JsonOptions);
				return result?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text ?? string.Empty;
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex) when (ex is not ArgumentException and not InvalidOperationException and not HttpRequestException)
			{
				Debug.WriteLine($"[GeminiService] GenerateContentAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not process the response from Gemini.",
					details: ex.ToString(),
					title: "Gemini Error");
				throw;
			}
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
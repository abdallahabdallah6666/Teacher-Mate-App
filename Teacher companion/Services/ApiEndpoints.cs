using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Teacher_companion.Services
{
	public static class ApiEndpoints
	{
		private const string DefaultApiKey = "AQ.Ab8RN6LBHpU2aMYWrtBmGBNpkxDTi7Q3rPmZJoxwEfSn5xJRRw";

		// Updated to the correct production Flash model string
		private const string ModelName = "gemini-3.5-flash-lite";

		static ApiEndpoints()
		{
			LoadConfiguration();
		}

		// Base URL if using your own proxy backend (Vercel / Render)
		public static string BaseUrl { get; private set; } = "https://api.yourdomain.com";

		// Dedicated Gemini API key
		public static string GeminiApiKey { get; private set; } = string.Empty;

		public static string? LastConfigurationWarning { get; private set; }

		// Direct official Google Gemini API endpoint URL
		public static string GeminiGenerateEndpoint =>
			$"https://generativelanguage.googleapis.com/v1beta/models/{ModelName}:generateContent";

		// Optional Vercel/Render proxy endpoint route
		public static string GeminiProxyRoute => $"{BaseUrl}/v1/gemini/process";

		public static void ReloadConfiguration(IErrorOverlayService? errorOverlayService = null)
		{
			LoadConfiguration(errorOverlayService ?? ErrorOverlayService.Instance);
		}

		private static void LoadConfiguration(IErrorOverlayService? errorOverlayService = null)
		{
			LastConfigurationWarning = null;

			// 1. Try reading from environment variable "GEMINI_API_KEY"
			GeminiApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;

			// 2. Try reading from local appsettings.json if environment variable is not set
			if (string.IsNullOrWhiteSpace(GeminiApiKey))
			{
				string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
				if (File.Exists(configPath))
				{
					try
					{
						string jsonText = File.ReadAllText(configPath);
						using var doc = JsonDocument.Parse(jsonText);
						if (doc.RootElement.TryGetProperty("GeminiApiKey", out var keyElement))
						{
							GeminiApiKey = keyElement.GetString() ?? string.Empty;
						}
					}
					catch (Exception ex)
					{
						LastConfigurationWarning = ex.Message;
						Debug.WriteLine($"[ApiEndpoints] Failed to load appsettings.json: {ex.Message}");
						(errorOverlayService ?? ErrorOverlayService.Instance).ShowNotice(
							"Could not read Gemini API configuration from appsettings.json; using fallback.",
							details: ex.ToString(),
							title: "Configuration Notice");
					}
				}
			}

			// 3. Fall back to hardcoded development key if nothing else is configured
			if (string.IsNullOrWhiteSpace(GeminiApiKey))
			{
				GeminiApiKey = DefaultApiKey;
			}
		}
	}
}
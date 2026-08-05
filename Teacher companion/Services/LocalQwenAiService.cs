using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Sampling;     // Requis pour DefaultSamplingPipeline
using LLama.Transformers; // Requis pour PromptTemplateTransformer

namespace Teacher_companion.Services
{
	public class LocalQwenAiService
	{
		// Singleton Instance
		private static LocalQwenAiService? _instance;
		private static readonly object _lock = new();

		private LLamaWeights? _model;
		private LLamaContext? _context;
		private ChatSession? _session;
		private bool _isInitialized = false;

		private const string SystemPrompt = "You are an expert Algerian primary school English curriculum assistant.";

		// Private constructor for Singleton pattern
		private LocalQwenAiService() { }

		public static LocalQwenAiService Instance
		{
			get
			{
				lock (_lock)
				{
					_instance ??= new LocalQwenAiService();
				}
				return _instance;
			}
		}

		public void InitializeModel(string modelPath)
		{
			if (_isInitialized) return;

			if (!File.Exists(modelPath))
			{
				// Fallback check looking in standard app directory
				var projectDir = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", ".."));
				modelPath = Path.Combine(projectDir, "Assets", "Models", "qwen.gguf");
			}

			if (File.Exists(modelPath))
			{
				// Optimisations strictes pour PC à 4Go de RAM
				var parameters = new ModelParams(modelPath)
				{
					ContextSize = 768,       // 📉 CRITICAL: Cut this down to 768 or 1024. Your prompt + generation is very short!
					GpuLayerCount = 0,
					UseMemoryLock = false,   // 📉 Change to false! Memory locking can cause OS micro-freezes on 4GB RAM machines
					FlashAttention = false,

					// 📉 THREAD LIMITER: Force the model to use only 2 threads (or max 1 thread if single core).
					// llama.cpp defaults to using all cores, which makes the laptop fan go crazy and freezes the OS.
					Threads = Math.Min(2, Environment.ProcessorCount)
				};

				_model = LLamaWeights.LoadFromFile(parameters);
				_context = _model.CreateContext(parameters);

				// Initialisation de l'exécuteur interactif standard
				var executor = new InteractiveExecutor(_context);

				// On attache l'historique de chat à la session
				_session = new ChatSession(executor);

				// Correction : Utilisation du transformateur de template natif de LLamaSharp
				// 'withAssistant: true' indique au moteur de formater le prompt pour attendre la réponse de l'IA
				_session.WithHistoryTransform(new PromptTemplateTransformer(_model, withAssistant: true));

				// Initialisation du prompt système algérien
				_session.History.AddMessage(AuthorRole.System, SystemPrompt);

				_isInitialized = true;
			}
		}

		/// <summary>
		/// Génère le contenu en envoyant les jetons de texte en temps réel à l'interface Avalonia.
		/// </summary>
		public async IAsyncEnumerable<string> GenerateContentStreamAsync(string prompt)
		{
			if (!_isInitialized || _session == null)
			{
				InitializeModel(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Models", "qwen.gguf"));

				if (!_isInitialized || _session == null)
				{
					yield return "AI Error: Model file not found or failed to initialize.";
					yield break;
				}
			}

			// Configuration moderne de l'échantillonnage (Sampling)
			var inferenceParams = new InferenceParams()
			{
				MaxTokens = 400, // Limite plus courte pour un traitement rapide sur petits processeurs
				AntiPrompts = new[] { "<|im_end|>", "<|im_start|>" },

				SamplingPipeline = new DefaultSamplingPipeline()
				{
					Temperature = 0.7f,
					TopK = 40,
					TopP = 0.9f
				}
			};

			var userMessage = new ChatHistory.Message(AuthorRole.User, prompt);

			// Redonne immédiatement la main au thread principal d'Avalonia pour éviter tout gel visuel
			await Task.Yield();

			// Streaming des tokens mot par mot
			await foreach (var text in _session.ChatAsync(userMessage, inferenceParams))
			{
				yield return text;
			}
		}

		/// <summary>
		/// Réinitialise l'historique et libère agressivement la mémoire pour le PC de 4 Go.
		/// </summary>
		public void ResetSession()
		{
			if (_session == null) return;

			_session.History.Messages.Clear();
			_session.History.AddMessage(AuthorRole.System, SystemPrompt);

			// Nettoyage forcé de la RAM pour éviter la saturation du système de l'enseignant
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}
	}
}

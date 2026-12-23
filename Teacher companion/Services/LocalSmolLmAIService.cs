using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Teacher_companion.Services
{
	public sealed class LocalSmolLmAIService : IDisposable, IAsyncDisposable
	{
		private static LocalSmolLmAIService? _instance;
		private static readonly object _lock = new();

		public static LocalSmolLmAIService Instance
		{
			get
			{
				lock (_lock)
				{
					_instance ??= new LocalSmolLmAIService();
					return _instance;
				}
			}
		}

		private readonly IErrorOverlayService _errorOverlayService;

		private LocalSmolLmAIService(IErrorOverlayService? errorOverlayService = null)
		{
			_errorOverlayService = errorOverlayService ?? ErrorOverlayService.Instance;
			_activeModelPath = GetDefaultModelPath();
		}

		private LLamaWeights? _model;
		private LLamaContext? _context;
		private InteractiveExecutor? _executor;
		private ChatSession? _session;
		private ModelParams? _modelParams;

		private bool _isInitialized;
		private string _activeModelPath;

		private readonly SemaphoreSlim _generationSemaphore = new(1, 1);

		private const string DevelopmentModelPath = @"C:\TeacherCompanion\Models\smollm2-360m-instruct-q4_0.gguf";
		private const string ModelFileName = "smollm2-360m-instruct-q4_0.gguf";
		private const int ContextSize = 4096;

		public async Task InitializeModelAsync(string? modelPath = null, CancellationToken cancellationToken = default)
		{
			if (_isInitialized) return;

			await _generationSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

			try
			{
				if (_isInitialized) return;

				_activeModelPath = modelPath ?? GetDefaultModelPath();

				if (!File.Exists(_activeModelPath))
				{
					var missingEx = new FileNotFoundException(
						"SmolLM2 model file was not found.\n\n" +
						$"Checked Location:\n{_activeModelPath}");

					Debug.WriteLine($"[LocalSmolLmAIService] {missingEx.Message}");
					_errorOverlayService.ShowNotice(
						"Local SmolLM2 model file was not found.",
						details: missingEx.ToString(),
						title: "Local AI Notice");
					throw missingEx;
				}

				_modelParams = new ModelParams(_activeModelPath)
				{
					ContextSize = ContextSize,
					GpuLayerCount = 0, // 100% CPU execution
					UseMemoryLock = false,
					FlashAttention = false,
					Threads = Math.Min(2, Math.Max(1, Environment.ProcessorCount))
				};

				await Task.Run(() =>
				{
					_model = LLamaWeights.LoadFromFile(_modelParams);
					InitializeSessionInternal();
				}, cancellationToken).ConfigureAwait(false);

				_isInitialized = true;
			}
			catch (OperationCanceledException)
			{
				CleanupUnmanagedResources();
				throw;
			}
			catch (Exception ex)
			{
				CleanupUnmanagedResources();
				Debug.WriteLine($"[LocalSmolLmAIService] InitializeModelAsync failed: {ex.Message}");
				if (ex is not FileNotFoundException)
				{
					_errorOverlayService.ShowNotice(
						"Could not initialize the local SmolLM2 AI model.",
						details: ex.ToString(),
						title: "Local AI Error");
				}
				throw;
			}
			finally
			{
				_generationSemaphore.Release();
			}
		}

		private void InitializeSessionInternal(string? initialSystemPrompt = null)
		{
			if (_model == null || _modelParams == null) return;

			_session = null;
			_executor = null;
			_context?.Dispose();

			_context = _model.CreateContext(_modelParams);
			_executor = new InteractiveExecutor(_context);
			_session = new ChatSession(_executor);

			_session.WithHistoryTransform(new PromptTemplateTransformer(_model, withAssistant: true));

			string defaultSystemPrompt =
				string.IsNullOrWhiteSpace(initialSystemPrompt)
					? "You are the offline AI Assistant for 'Teacher Mate'. Answer questions strictly using the provided manual context."
					: initialSystemPrompt;

			_session.History.AddMessage(AuthorRole.System, defaultSystemPrompt);
		}

		public void ResetSession(string? systemPrompt = null)
		{
			try
			{
				InitializeSessionInternal(systemPrompt);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[LocalSmolLmAIService] ResetSession failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not reset the local AI session.",
					details: ex.ToString(),
					title: "Local AI Notice");
			}
		}

		public async IAsyncEnumerable<string> GenerateContentStreamAsync(
			string prompt,
			string? systemPromptOverride = null,
			[EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(prompt)) yield break;

			if (!_isInitialized)
			{
				bool initOk = true;
				try
				{
					await InitializeModelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch
				{
					initOk = false;
				}

				if (!initOk)
				{
					yield return "AI Error: Local model failed to initialize.";
					yield break;
				}
			}

			if (_model == null)
			{
				_errorOverlayService.ShowNotice(
					"Local SmolLM2 model is not loaded.",
					title: "Local AI Notice");
				yield return "AI Error: Local model failed to initialize.";
				yield break;
			}

			await _generationSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

			string? streamErrorMessage = null;
			List<string>? chunks = null;

			try
			{
				// Always perform a fresh reset for every message turn (Stateless Execution)
				// This completely prevents NoKvSlot exceptions and context accumulation issues.
				InitializeSessionInternal(systemPromptOverride);

				var inferenceParams = new InferenceParams
				{
					MaxTokens = 300,
					AntiPrompts = new[] { "<|im_end|>", "<|im_start|>", "<|endoftext|>", "\nUser:", "\nAssistant:" },
					SamplingPipeline = new DefaultSamplingPipeline
					{
						Temperature = 0.2f,
						TopK = 40,
						TopP = 0.9f,
						RepeatPenalty = 1.15f
					}
				};

				var userMessage = new ChatHistory.Message(AuthorRole.User, prompt.Trim());
				var buffer = new StringBuilder();
				bool initialPrefixStripped = false;
				chunks = new List<string>();

				await foreach (var text in _session!.ChatAsync(userMessage, inferenceParams, cancellationToken).ConfigureAwait(false))
				{
					if (string.IsNullOrEmpty(text)) continue;

					if (!initialPrefixStripped)
					{
						buffer.Append(text);
						string currentBuffered = buffer.ToString().TrimStart('\r', '\n', ' ');

						if (currentBuffered.StartsWith("assistant", StringComparison.OrdinalIgnoreCase))
						{
							int colonIdx = currentBuffered.IndexOf(':');
							if (colonIdx != -1)
							{
								string cleaned = currentBuffered.Substring(colonIdx + 1).TrimStart();
								initialPrefixStripped = true;
								if (!string.IsNullOrEmpty(cleaned)) chunks.Add(cleaned);
							}
							continue;
						}

						initialPrefixStripped = true;
						chunks.Add(currentBuffered);
						buffer.Clear();
						continue;
					}

					chunks.Add(text);
				}
			}
			catch (OperationCanceledException)
			{
				_generationSemaphore.Release();
				throw;
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[LocalSmolLmAIService] GenerateContentStreamAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Local AI generation stopped due to an error.",
					details: ex.ToString(),
					title: "Local AI Error");
				streamErrorMessage = "AI Error: Could not generate a response.";
			}
			finally
			{
				if (_generationSemaphore.CurrentCount == 0)
				{
					_generationSemaphore.Release();
				}
			}

			if (chunks != null)
			{
				foreach (var chunk in chunks)
				{
					yield return chunk;
				}
			}

			if (streamErrorMessage != null)
			{
				yield return streamErrorMessage;
			}
		}

		public async Task<string> GenerateContentAsync(
			string prompt,
			string? systemPromptOverride = null,
			CancellationToken cancellationToken = default)
		{
			var result = new StringBuilder();
			await foreach (var text in GenerateContentStreamAsync(prompt, systemPromptOverride, cancellationToken).ConfigureAwait(false))
			{
				result.Append(text);
			}
			return result.ToString().Trim();
		}

		public async Task UnloadModelAsync()
		{
			await _generationSemaphore.WaitAsync().ConfigureAwait(false);
			try
			{
				CleanupUnmanagedResources();
			}
			finally
			{
				_generationSemaphore.Release();
			}

			GC.Collect();
			GC.WaitForPendingFinalizers();
		}

		private void CleanupUnmanagedResources()
		{
			_session = null;
			_executor = null;
			_context?.Dispose();
			_context = null;
			_model?.Dispose();
			_model = null;
			_modelParams = null;
			_isInitialized = false;
		}

		public async ValueTask DisposeAsync()
		{
			try
			{
				await UnloadModelAsync().ConfigureAwait(false);
			}
			catch (Exception ex)
			{
				Debug.WriteLine($"[LocalSmolLmAIService] DisposeAsync failed: {ex.Message}");
				_errorOverlayService.ShowNotice(
					"Could not cleanly release local AI resources.",
					details: ex.ToString(),
					title: "Local AI Notice");
			}
			finally
			{
				_generationSemaphore.Dispose();
				GC.SuppressFinalize(this);
			}
		}

		public void Dispose()
		{
			Task.Run(async () => await DisposeAsync().ConfigureAwait(false)).GetAwaiter().GetResult();
		}

		private static string GetDefaultModelPath()
		{
			string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", ModelFileName);
			if (File.Exists(localPath))
				return localPath;

			if (File.Exists(DevelopmentModelPath))
				return DevelopmentModelPath;

			return localPath;
		}
	}
}
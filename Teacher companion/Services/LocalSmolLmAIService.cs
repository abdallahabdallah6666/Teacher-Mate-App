using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;

namespace Teacher_companion.Services
{
    public sealed class LocalSmolLmAIService : IDisposable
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

        private LocalSmolLmAIService()
        {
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

        private const int ContextSize = 2048;

        private const string BaseSystemPrompt =
    """
    You are the offline App Support & Navigation Assistant for the "Teacher Companion" desktop application.
    Your job is to provide exact, step-by-step instructions on how to use the software, find features, export reports, and resolve app issues.

    RULES:
    - Base your answers strictly on the user manual knowledge base below.
    - Provide clear, direct steps (e.g., Step 1, Step 2 or button locations).
    - If a user asks about general teaching theories or non-software topics, politely remind them that you are an App Support assistant.
    - Keep answers accurate and stop immediately after providing the instructions once.
    """;

        public async Task InitializeModelAsync(string? modelPath = null, CancellationToken cancellationToken = default)
        {
            if (_isInitialized) return;

            await _generationSemaphore.WaitAsync(cancellationToken);

            try
            {
                if (_isInitialized) return;

                _activeModelPath = modelPath ?? GetDefaultModelPath();

                if (!File.Exists(_activeModelPath))
                {
                    throw new FileNotFoundException(
                        "SmolLM2 model file was not found.\n\n" +
                        $"Checked Location:\n{_activeModelPath}");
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
                }, cancellationToken);

                _isInitialized = true;
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        public static string GetFormattedFaqContext()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string primaryPath = Path.Combine(baseDir, "faq.txt");
                string assetsPath = Path.Combine(baseDir, "Assets", "faq.txt");

                string targetPath = File.Exists(primaryPath) ? primaryPath : assetsPath;

                if (!File.Exists(targetPath))
                {
                    return string.Empty;
                }

                string faqContent = File.ReadAllText(targetPath).Trim();

                if (string.IsNullOrWhiteSpace(faqContent))
                    return string.Empty;

                return $"""

                    --- FAQ REFERENCE KNOWLEDGE BASE ---
                    {faqContent}
                    --- END FAQ REFERENCE ---
                    """;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[FAQ Reader Warning] Could not read faq.txt: {ex.Message}");
                return string.Empty;
            }
        }

        private void InitializeSessionInternal()
        {
            if (_model == null || _modelParams == null) return;

            _context?.Dispose();
            _context = _model.CreateContext(_modelParams);
            _executor = new InteractiveExecutor(_context);
            _session = new ChatSession(_executor);

            // Re-enabled withAssistant: true so ChatML turns format naturally
            _session.WithHistoryTransform(new PromptTemplateTransformer(_model, withAssistant: true));

            string fullSystemPrompt = $"{BaseSystemPrompt}\n{GetFormattedFaqContext()}";
            _session.History.AddMessage(AuthorRole.System, fullSystemPrompt);
        }

        public void ResetSession()
        {
            if (!_isInitialized) return;

            _generationSemaphore.Wait();
            try
            {
                InitializeSessionInternal();
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        public async IAsyncEnumerable<string> GenerateContentStreamAsync(
            string prompt,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(prompt)) yield break;

            if (!_isInitialized)
            {
                await InitializeModelAsync(cancellationToken: cancellationToken);
            }

            if (_model == null || _session == null)
            {
                yield return "AI Error: Local model failed to initialize.";
                yield break;
            }

            await _generationSemaphore.WaitAsync(cancellationToken);

            try
            {
                var inferenceParams = new InferenceParams
                {
                    MaxTokens = 250,
                    // AntiPrompts configured specifically for ChatML without catching turn headers
                    AntiPrompts = new[] { "<|im_end|>", "<|im_start|>", "<|endoftext|>", "\nUser:", "\nAssistant:" },
                    SamplingPipeline = new DefaultSamplingPipeline
                    {
                        Temperature = 0.3f,
                        TopK = 40,
                        TopP = 0.9f,
                        RepeatPenalty = 1.15f
                    }
                };

                var userMessage = new ChatHistory.Message(AuthorRole.User, prompt.Trim());

                await Task.Yield();

                bool hasEmittedFirstContent = false;

                await foreach (var text in _session.ChatAsync(userMessage, inferenceParams, cancellationToken))
                {
                    if (string.IsNullOrEmpty(text)) continue;

                    string cleanText = text;

                    // Strip accidental leading role prefixes if generated
                    if (!hasEmittedFirstContent)
                    {
                        cleanText = text.TrimStart('\r', '\n', ' ');
                        if (cleanText.StartsWith("assistant", StringComparison.OrdinalIgnoreCase))
                        {
                            cleanText = cleanText.Substring(9).TrimStart(':', ' ');
                        }

                        if (!string.IsNullOrEmpty(cleanText))
                        {
                            hasEmittedFirstContent = true;
                        }
                    }

                    if (!string.IsNullOrEmpty(cleanText))
                    {
                        yield return cleanText;
                    }
                }
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        public async Task<string> GenerateContentAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var result = new StringBuilder();
            await foreach (var text in GenerateContentStreamAsync(prompt, cancellationToken))
            {
                result.Append(text);
            }
            return result.ToString().Trim();
        }

        public async Task UnloadModelAsync()
        {
            await _generationSemaphore.WaitAsync();

            try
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
            finally
            {
                _generationSemaphore.Release();
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        public void Dispose()
        {
            UnloadModelAsync().GetAwaiter().GetResult();
            _generationSemaphore.Dispose();
        }

        private static string GetDefaultModelPath()
        {
            if (File.Exists(DevelopmentModelPath))
                return DevelopmentModelPath;

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", ModelFileName);
        }
    }
}
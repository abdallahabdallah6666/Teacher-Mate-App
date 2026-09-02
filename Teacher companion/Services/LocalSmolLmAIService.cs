using System;
using System.Collections.Concurrent;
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
    public enum SystemRole
    {
        AppSupport,
        LessonPlanner,
        WorksheetGenerator,
        GeneralAssistant
    }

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
            InitializePrompts();
        }

        private LLamaWeights? _model;
        private LLamaContext? _context;
        private InteractiveExecutor? _executor;
        private ChatSession? _session;
        private ModelParams? _modelParams;

        private bool _isInitialized;
        private string _activeModelPath;
        private SystemRole _currentRole = SystemRole.AppSupport;

        private readonly SemaphoreSlim _generationSemaphore = new(1, 1);
        private readonly ConcurrentDictionary<SystemRole, string> _systemPrompts = new();

        private const string DevelopmentModelPath = @"C:\TeacherCompanion\Models\smollm2-360m-instruct-q4_0.gguf";
        private const string ModelFileName = "smollm2-360m-instruct-q4_0.gguf";
        private const int ContextSize = 2048;

        #region Prompt Initialization & Management

        private void InitializePrompts()
        {
            _systemPrompts[SystemRole.AppSupport] = """
                You are the offline App Support & Navigation Assistant for the "Teacher Companion" desktop application.
                Your job is to provide exact, step-by-step instructions on how to use the software, find features, export reports, and resolve app issues.
                RULES:
                - Base your answers strictly on the user manual knowledge base.
                - Provide clear, direct steps.
                - Remind users politely if they ask about non-software topics.
                """;

            _systemPrompts[SystemRole.LessonPlanner] = """
                You are an expert Primary School Curriculum Specialist and Pedagogical Assistant.
                Your job is to assist teachers in structuring concise, effective lesson plans, objectives, and warm-up activities.
                RULES:
                - Focus on age-appropriate primary education strategies.
                - Keep formats structured with clear headings or bullet points.
                """;

            _systemPrompts[SystemRole.WorksheetGenerator] = """
                You are an Educational Material Designer.
                Your task is to create clear exercise formats, fill-in-the-blank items, matching questions, or short quizzes for classroom practice.
                RULES:
                - Output ready-to-use classroom materials.
                - Keep language clear and suitable for elementary students.
                """;

            _systemPrompts[SystemRole.GeneralAssistant] = """
                You are a helpful, polite AI assistant integrated into Teacher Companion.
                Provide clear, concise answers to general educational inquiries and everyday teacher tasks.
                """;
        }

        public void RegisterOrUpdatePrompt(SystemRole role, string promptTemplate)
        {
            _systemPrompts[role] = promptTemplate;
        }

        #endregion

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
                    InitializeSessionInternal(_currentRole);
                }, cancellationToken).ConfigureAwait(false);

                _isInitialized = true;
            }
            catch
            {
                // Robust failure cleanup to prevent leaking unmanaged handles on error
                CleanupUnmanagedResources();
                throw;
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        private void InitializeSessionInternal(SystemRole role)
        {
            if (_model == null || _modelParams == null) return;

            _session = null;
            _executor = null;
            _context?.Dispose();

            _context = _model.CreateContext(_modelParams);
            _executor = new InteractiveExecutor(_context);
            _session = new ChatSession(_executor);

            _session.WithHistoryTransform(new PromptTemplateTransformer(_model, withAssistant: true));

            string systemPrompt = _systemPrompts.TryGetValue(role, out var prompt)
                ? prompt
                : _systemPrompts[SystemRole.AppSupport];

            if (role == SystemRole.AppSupport)
            {
                systemPrompt += $"\n{GetFormattedFaqContext()}";
            }

            _session.History.AddMessage(AuthorRole.System, systemPrompt);
            _currentRole = role;
        }

        public void ResetSession(SystemRole? role = null)
        {
            if (!_isInitialized) return;

            _generationSemaphore.Wait();
            try
            {
                InitializeSessionInternal(role ?? _currentRole);
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        public async IAsyncEnumerable<string> GenerateContentStreamAsync(
            string prompt,
            SystemRole role = SystemRole.AppSupport,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(prompt)) yield break;

            if (!_isInitialized)
            {
                await InitializeModelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (_model == null || _session == null)
            {
                yield return "AI Error: Local model failed to initialize.";
                yield break;
            }

            await _generationSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                // Switch session role context if dynamic role changes
                if (_currentRole != role)
                {
                    InitializeSessionInternal(role);
                }

                var inferenceParams = new InferenceParams
                {
                    MaxTokens = 250,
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
                var buffer = new StringBuilder();
                bool initialPrefixStripped = false;

                await foreach (var text in _session.ChatAsync(userMessage, inferenceParams, cancellationToken).ConfigureAwait(false))
                {
                    if (string.IsNullOrEmpty(text)) continue;

                    // Multi-chunk prefix cleanup to handle split single-token deliveries (e.g., 'assist' + 'ant:')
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
                                if (!string.IsNullOrEmpty(cleaned)) yield return cleaned;
                            }
                            // Wait for full header token string if colon hasn't arrived
                            continue;
                        }

                        // Emits accumulated buffer once non-header text is verified
                        initialPrefixStripped = true;
                        yield return currentBuffered;
                        buffer.Clear();
                        continue;
                    }

                    yield return text;
                }
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        public async Task<string> GenerateContentAsync(
            string prompt,
            SystemRole role = SystemRole.AppSupport,
            CancellationToken cancellationToken = default)
        {
            var result = new StringBuilder();
            await foreach (var text in GenerateContentStreamAsync(prompt, role, cancellationToken).ConfigureAwait(false))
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

        public void Dispose()
        {
            // Non-blocking off-thread execution avoids Avalonia UI thread deadlocks
            Task.Run(async () => await UnloadModelAsync().ConfigureAwait(false)).GetAwaiter().GetResult();
            _generationSemaphore.Dispose();
        }

        public static string GetFormattedFaqContext()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string primaryPath = Path.Combine(baseDir, "faq.txt");
                string assetsPath = Path.Combine(baseDir, "Assets", "faq.txt");
                string targetPath = File.Exists(primaryPath) ? primaryPath : assetsPath;

                if (!File.Exists(targetPath)) return string.Empty;

                string faqContent = File.ReadAllText(targetPath).Trim();
                if (string.IsNullOrWhiteSpace(faqContent)) return string.Empty;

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

        private static string GetDefaultModelPath()
        {
            if (File.Exists(DevelopmentModelPath))
                return DevelopmentModelPath;

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", ModelFileName);
        }
    }
}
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
    public sealed class LocalQwenAiService : IDisposable
    {
        // ============================================================
        // Singleton
        // ============================================================

        private static LocalQwenAiService? _instance;
        private static readonly object _lock = new();

        public static LocalQwenAiService Instance
        {
            get
            {
                lock (_lock)
                {
                    _instance ??= new LocalQwenAiService();
                    return _instance;
                }
            }
        }

        private LocalQwenAiService()
        {
            _activeModelPath = GetDefaultModelPath();
        }

        // ============================================================
        // Core State & Configuration
        // ============================================================

        private LLamaWeights? _model;
        private LLamaContext? _context;
        private InteractiveExecutor? _executor;
        private ModelParams? _modelParams;

        private bool _isInitialized;
        private string _activeModelPath;

        private readonly SemaphoreSlim _generationSemaphore = new(1, 1);

        private const string DevelopmentModelPath = @"C:\TeacherCompanion\Models\qwen3-0.6b-q4_k_m.gguf";
        private const string ModelFileName = "qwen3-0.6b-q4_k_m.gguf";
        private const int ContextSize = 768;

        private const string SystemPrompt =
            """
            You are an English teaching assistant for Algerian primary school teachers.

            Generate short, clear and age-appropriate English learning materials.

            Always follow the teacher's requested:
            - level
            - topic
            - vocabulary
            - grammar
            - activity type
            - word limit
            - output format

            Use simple, natural English suitable for young learners.

            Do not add explanations unless requested.
            Do not invent curriculum information that was not provided.
            Follow the requested format exactly.
            """;

        // ============================================================
        // Initialization
        // ============================================================

        public async Task InitializeModelAsync(string? modelPath = null, CancellationToken cancellationToken = default)
        {
            if (_isInitialized)
                return;

            await _generationSemaphore.WaitAsync(cancellationToken);

            try
            {
                if (_isInitialized)
                    return;

                _activeModelPath = modelPath ?? GetDefaultModelPath();

                if (!File.Exists(_activeModelPath))
                {
                    throw new FileNotFoundException(
                        "Qwen3 model file was not found.\n\n" +
                        $"Checked Location:\n{_activeModelPath}\n\n" +
                        "Ensure the model file exists before invoking AI features.");
                }

                _modelParams = new ModelParams(_activeModelPath)
                {
                    ContextSize = ContextSize,
                    GpuLayerCount = 0, // CPU execution
                    UseMemoryLock = false,
                    FlashAttention = false,
                    Threads = Math.Min(2, Math.Max(1, Environment.ProcessorCount))
                };

                // Offload native memory allocations off the UI thread
                await Task.Run(() =>
                {
                    _model = LLamaWeights.LoadFromFile(_modelParams);
                    _context = _model.CreateContext(_modelParams);
                    _executor = new InteractiveExecutor(_context);
                }, cancellationToken);

                _isInitialized = true;
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        public void InitializeModel(string? modelPath = null)
        {
            InitializeModelAsync(modelPath).GetAwaiter().GetResult();
        }

        // ============================================================
        // Streaming Content Generation
        // ============================================================

        public async IAsyncEnumerable<string> GenerateContentStreamAsync(
            string prompt,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                yield break;

            if (!_isInitialized)
            {
                await InitializeModelAsync(cancellationToken: cancellationToken);
            }

            if (_model == null || _modelParams == null)
            {
                yield return "AI Error: Local model failed to initialize properly.";
                yield break;
            }

            await _generationSemaphore.WaitAsync(cancellationToken);

            try
            {
                // Recreate context and executor for a completely fresh context window (<1ms execution)
                _context?.Dispose();
                _context = _model.CreateContext(_modelParams);
                _executor = new InteractiveExecutor(_context);

                var inferenceParams = new InferenceParams
                {
                    MaxTokens = 160,
                    AntiPrompts = new[] { "<|im_end|>", "<|endoftext|>" },
                    SamplingPipeline = new DefaultSamplingPipeline
                    {
                        Temperature = 0.6f,
                        TopK = 20,
                        TopP = 0.9f
                    }
                };

                var session = new ChatSession(_executor);
                session.WithHistoryTransform(new PromptTemplateTransformer(_model, withAssistant: true));

                session.History.AddMessage(AuthorRole.System, SystemPrompt);

                var userPrompt = prompt.Trim() + "\n/no_think";
                var userMessage = new ChatHistory.Message(AuthorRole.User, userPrompt);

                // Yield briefly to keep Avalonia UI responsive
                await Task.Yield();

                // State machine buffers for stripping <think>...</think> and leading empty lines
                var tagBuffer = new StringBuilder();
                bool isInsideThinkBlock = false;
                bool hasEmittedFirstContent = false;

                await foreach (var text in session.ChatAsync(userMessage, inferenceParams, cancellationToken))
                {
                    if (string.IsNullOrEmpty(text))
                        continue;

                    tagBuffer.Append(text);

                    // Check if entering a <think> block
                    if (!isInsideThinkBlock)
                    {
                        string currentBuffer = tagBuffer.ToString();
                        int startIdx = currentBuffer.IndexOf("<think>", StringComparison.OrdinalIgnoreCase);

                        if (startIdx != -1)
                        {
                            isInsideThinkBlock = true;

                            // Process pre-think text if any
                            string preThinkText = currentBuffer.Substring(0, startIdx);
                            if (!string.IsNullOrEmpty(preThinkText))
                            {
                                string cleanText = ProcessLeadingWhitespace(preThinkText, ref hasEmittedFirstContent);
                                if (!string.IsNullOrEmpty(cleanText))
                                {
                                    yield return cleanText;
                                }
                            }

                            // Keep only the think tag section in buffer to find </think>
                            tagBuffer.Clear();
                            tagBuffer.Append(currentBuffer.Substring(startIdx));
                        }
                        else if (!"<think>".StartsWith(currentBuffer, StringComparison.OrdinalIgnoreCase))
                        {
                            // If buffer doesn't look like a partial "<think>" tag, yield it safely
                            string cleanText = ProcessLeadingWhitespace(currentBuffer, ref hasEmittedFirstContent);
                            if (!string.IsNullOrEmpty(cleanText))
                            {
                                yield return cleanText;
                            }
                            tagBuffer.Clear();
                        }
                    }

                    // Check if exiting a <think> block
                    if (isInsideThinkBlock)
                    {
                        string currentBuffer = tagBuffer.ToString();
                        int endIdx = currentBuffer.IndexOf("</think>", StringComparison.OrdinalIgnoreCase);

                        if (endIdx != -1)
                        {
                            isInsideThinkBlock = false;

                            // Extract post-think content
                            string postThinkText = currentBuffer.Substring(endIdx + "</think>".Length);
                            tagBuffer.Clear();

                            if (!string.IsNullOrEmpty(postThinkText))
                            {
                                string cleanText = ProcessLeadingWhitespace(postThinkText, ref hasEmittedFirstContent);
                                if (!string.IsNullOrEmpty(cleanText))
                                {
                                    yield return cleanText;
                                }
                            }
                        }
                    }
                }

                // If stream finishes while outside a think block and buffer has left-over text
                if (!isInsideThinkBlock && tagBuffer.Length > 0)
                {
                    string cleanText = ProcessLeadingWhitespace(tagBuffer.ToString(), ref hasEmittedFirstContent);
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

        /// <summary>
        /// Helper to trim leading newlines/whitespace on the first streamed token.
        /// </summary>
        private static string ProcessLeadingWhitespace(string input, ref bool hasEmittedFirstContent)
        {
            if (hasEmittedFirstContent)
            {
                return input;
            }

            string trimmed = input.TrimStart('\r', '\n');

            if (!string.IsNullOrEmpty(trimmed))
            {
                hasEmittedFirstContent = true;
                return trimmed;
            }

            return string.Empty;
        }

        // ============================================================
        // Non-Streaming Generation
        // ============================================================

        public async Task<string> GenerateContentAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var result = new StringBuilder();

            await foreach (var text in GenerateContentStreamAsync(prompt, cancellationToken))
            {
                result.Append(text);
            }

            return result.ToString().Trim();
        }

        // ============================================================
        // Resource Unloading & Reset
        // ============================================================

        public async Task UnloadModelAsync()
        {
            await _generationSemaphore.WaitAsync();

            try
            {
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
            GC.Collect();
        }

        public void UnloadModel()
        {
            UnloadModelAsync().GetAwaiter().GetResult();
        }

        public void ResetSession()
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, blocking: false, compacting: false);
        }

        // ============================================================
        // Utilities
        // ============================================================

        public bool IsInitialized => _isInitialized;

        public bool ModelExists(string? customPath = null)
        {
            var path = customPath ?? _activeModelPath;
            return File.Exists(path);
        }

        public string GetModelPath() => _activeModelPath;

        private static string GetDefaultModelPath()
        {
            if (File.Exists(DevelopmentModelPath))
                return DevelopmentModelPath;

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", ModelFileName);
        }

        public void Dispose()
        {
            UnloadModel();
            _generationSemaphore.Dispose();
        }
    }
}
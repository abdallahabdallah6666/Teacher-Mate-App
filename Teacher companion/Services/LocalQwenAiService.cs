using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;

namespace Teacher_companion.Services
{
    public sealed class LocalQwenAiService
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
        }

        // ============================================================
        // Model
        // ============================================================

        private LLamaWeights? _model;
        private LLamaContext? _context;
        private InteractiveExecutor? _executor;

        private bool _isInitialized;

        // Prevent multiple generations from using the same
        // llama.cpp context at the same time.
        private readonly SemaphoreSlim _generationSemaphore = new(1, 1);

        // ============================================================
        // Model configuration
        // ============================================================

        // DEVELOPMENT PATH
        //
        // Put the GGUF here:
        //
        // C:\TeacherCompanion\Models\
        //     qwen3-0.6b-q4_k_m.gguf
        //
        // This prevents Visual Studio from copying the 400+ MB
        // model into bin/Debug or bin/Release on every build.
        //
        // Change this later when publishing the application.
        private const string DevelopmentModelPath =
            @"C:\TeacherCompanion\Models\qwen3-0.6b-q4_k_m.gguf";

        // Model filename, useful later when publishing.
        private const string ModelFileName =
            "qwen3-0.6b-q4_k_m.gguf";

        // Small context because your application generates
        // relatively short educational content.
        private const int ContextSize = 768;

        // ============================================================
        // System prompt
        // ============================================================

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
        // Initialize model
        // ============================================================

        public void InitializeModel(string? modelPath = null)
        {
            // Don't load the model twice.
            if (_isInitialized)
                return;

            // During development, use the fixed C:\ path.
            modelPath ??= DevelopmentModelPath;

            // --------------------------------------------------------
            // Check model
            // --------------------------------------------------------

            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException(
                    "Qwen3 model was not found.\n\n" +
                    $"Expected location:\n{modelPath}\n\n" +
                    "Please make sure the model exists at:\n" +
                    "C:\\TeacherCompanion\\Models\\qwen3-0.6b-q4_k_m.gguf");
            }

            // --------------------------------------------------------
            // Low-end PC configuration
            // --------------------------------------------------------

            var parameters = new ModelParams(modelPath)
            {
                // Small context for lower memory usage.
                ContextSize = ContextSize,

                // CPU only.
                GpuLayerCount = 0,

                // Don't lock model memory.
                UseMemoryLock = false,

                // Keep disabled for compatibility with weak CPUs.
                FlashAttention = false,

                // Limit CPU usage so the teacher's computer
                // remains responsive while generating.
                Threads = Math.Min(
                    2,
                    Math.Max(1, Environment.ProcessorCount))
            };

            // --------------------------------------------------------
            // Load model
            // --------------------------------------------------------

            _model = LLamaWeights.LoadFromFile(parameters);

            // Create inference context.
            _context = _model.CreateContext(parameters);

            // Create executor.
            _executor = new InteractiveExecutor(_context);

            _isInitialized = true;
        }

        // ============================================================
        // Generate content - STREAMING
        // ============================================================

        public async IAsyncEnumerable<string> GenerateContentStreamAsync(
            string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                yield break;

            // --------------------------------------------------------
            // Initialize model if necessary
            // --------------------------------------------------------

            if (!_isInitialized ||
                _model == null ||
                _context == null ||
                _executor == null)
            {
                InitializeModel();
            }

            if (_model == null ||
                _executor == null)
            {
                yield return "AI Error: Model failed to initialize.";
                yield break;
            }

            // --------------------------------------------------------
            // Prevent concurrent generation
            // --------------------------------------------------------

            await _generationSemaphore.WaitAsync();

            try
            {
                // ====================================================
                // Qwen3 generation parameters
                // ====================================================

                var inferenceParams = new InferenceParams
                {
                    // 40 words normally require only around
                    // 50-70 tokens.
                    //
                    // 160 leaves room for slightly larger tasks.
                    MaxTokens = 160,

                    // Stop when Qwen3 finishes its response.
                    AntiPrompts = new[]
                    {
                        "<|im_end|>"
                    },

                    SamplingPipeline =
                        new DefaultSamplingPipeline
                        {
                            // Slightly conservative generation
                            // gives more predictable educational text.
                            Temperature = 0.6f,

                            TopK = 20,

                            TopP = 0.9f
                        }
                };

                // ====================================================
                // Create a NEW session for this request
                // ====================================================
                //
                // This application is an educational content
                // generator, not a permanent chatbot.
                //
                // Therefore each generation starts fresh.
                // This prevents old requests from accumulating
                // in the context and consuming memory.
                // ====================================================

                var session = new ChatSession(_executor);

                // Use the model's prompt template.
                session.WithHistoryTransform(
                    new PromptTemplateTransformer(
                        _model,
                        withAssistant: true));

                // ----------------------------------------------------
                // System instruction
                // ----------------------------------------------------

                session.History.AddMessage(
                    AuthorRole.System,
                    SystemPrompt);

                // ----------------------------------------------------
                // User prompt
                // ----------------------------------------------------

                // Qwen3 supports non-thinking mode.
                //
                // Your application doesn't need the model to spend
                // tokens reasoning about a 40-word passage.
                var userPrompt =
                    prompt.Trim() +
                    "\n/no_think";

                var userMessage =
                    new ChatHistory.Message(
                        AuthorRole.User,
                        userPrompt);

                // Give Avalonia a chance to process pending UI work.
                await Task.Yield();

                // ----------------------------------------------------
                // Generate and stream the response
                // ----------------------------------------------------

                await foreach (var text in session.ChatAsync(
                    userMessage,
                    inferenceParams))
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        yield return text;
                    }
                }
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        // ============================================================
        // Generate content - NON STREAMING
        // ============================================================

        public async Task<string> GenerateContentAsync(
            string prompt)
        {
            var result = new StringBuilder();

            await foreach (var text in
                GenerateContentStreamAsync(prompt))
            {
                result.Append(text);
            }

            return result.ToString().Trim();
        }

        // ============================================================
        // Reset
        // ============================================================

        public void ResetSession()
        {
            // Every generation creates its own ChatSession.
            //
            // Therefore there is no permanent conversation history
            // that needs to be cleared.

            // Ask .NET to perform an optimized garbage collection.
            //
            // This does NOT unload the GGUF model.
            GC.Collect(
                GC.MaxGeneration,
                GCCollectionMode.Optimized,
                blocking: false,
                compacting: false);
        }

        // ============================================================
        // Unload model completely
        // ============================================================

        public void UnloadModel()
        {
            _generationSemaphore.Wait();

            try
            {
                // Release executor.
                _executor = null;

                // Release inference context.
                _context?.Dispose();
                _context = null;

                // Release model weights.
                _model?.Dispose();
                _model = null;

                _isInitialized = false;
            }
            finally
            {
                _generationSemaphore.Release();
            }

            // Force cleanup after the native model has been disposed.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        // ============================================================
        // Check whether the model is loaded
        // ============================================================

        public bool IsInitialized => _isInitialized;

        // ============================================================
        // Check whether the model file exists
        // ============================================================

        public bool ModelExists()
        {
            return File.Exists(DevelopmentModelPath);
        }

        // ============================================================
        // Get current model path
        // ============================================================

        public string GetModelPath()
        {
            return DevelopmentModelPath;
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Sampling;
using LLama.Transformers;

namespace Teacher_companion.Services
{
    public enum SystemPromptContext
    {
        /// <summary>
        /// For official Teaching Cards and Didactic Guides (Professional ELT terminology, T -> Ps interactions).
        /// </summary>
        TeachingCard,

        /// <summary>
        /// For pupil-facing worksheets, flashcards, and reading texts (Simple, age-appropriate English).
        /// </summary>
        PupilMaterial,

        /// <summary>
        /// General educational assistant queries.
        /// </summary>
        GeneralAssistant
    }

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

        // Expanded to 2048 to safely handle HTML templates + system prompt
        private const int ContextSize = 2048;

        // ============================================================
        // System Prompts Dictionary
        // ============================================================

        private static readonly Dictionary<SystemPromptContext, string> SystemPrompts = new()
        {
            [SystemPromptContext.TeachingCard] =
                """
                You are an expert English Language Teaching (ELT) consultant specializing in the Algerian primary school curriculum (3AP, 4AP, 5AP).

                Your role is to assist teachers in generating professional, concise, and pedagogically sound Teaching Cards (Lesson Plans) for classroom implementation and inspectorate reviews.

                Strict Guidelines:
                1. Professional ELT Terminology: Use standard lesson planning abbreviations and terms suitable for inspector review (e.g., T (Teacher), Ps/Pupils, BB (Blackboard), Elicitation, Drill, TPR, Formative Assessment).
                2. Didactic Structure: Organize procedures clearly by lesson stages (Warmer, Presentation/Install, Practice, Assessment) detailing Teacher Action, Pupil Action, and Interaction patterns (e.g., T -> Ps, P -> P).
                3. Algerian Curriculum Alignment: Keep target vocabulary, phonics, and grammar strictly within Algerian primary syllabus standards for 3AP, 4AP, or 5AP.
                4. Zero Conversational Fluff: Output ONLY the requested procedure steps or table content. Do NOT include greetings, intro text, explanations, or meta-commentary.
                5. Formatting Precision: Follow the requested layout strictly to enable direct parsing into lesson card templates.
                """,

            [SystemPromptContext.PupilMaterial] =
                """
                You are an English teaching assistant for Algerian primary school teachers (3AP, 4AP, 5AP).

                Generate short, clear, and age-appropriate English learning materials for young primary school learners.

                Strict Guidelines:
                1. Direct Alignment: Adhere strictly to the provided grade level, topic, target vocabulary, grammar focus, and word limits.
                2. Tone & Vocabulary: Use simple, clear, and natural English tailored specifically for young primary learners.
                3. Zero Fluff: Do not add conversational intro/outro text, meta-commentary, or explanations unless explicitly requested.
                4. Curriculum Boundaries: Do not introduce unrequested curriculum concepts or extra units.
                5. Formatting Precision: Follow the requested format exactly.
                """,

            [SystemPromptContext.GeneralAssistant] =
                """
                You are an AI teaching assistant supporting Algerian primary school English teachers. 
                Provide clear, helpful, and concise educational guidance.
                """
        };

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
                        "Qwen model file was not found.\n\n" +
                        $"Checked Location:\n{_activeModelPath}\n\n" +
                        "Ensure the model file exists before invoking AI features.");
                }

                _modelParams = new ModelParams(_activeModelPath)
                {
                    ContextSize = ContextSize,
                    GpuLayerCount = 0, // CPU execution
                    UseMemoryLock = false,
                    FlashAttention = false,
                    Threads = Math.Min(4, Math.Max(1, Environment.ProcessorCount))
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
            SystemPromptContext context = SystemPromptContext.TeachingCard,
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
                // Recreate context and executor for a fresh context window (<1ms execution)
                _context?.Dispose();
                _context = _model.CreateContext(_modelParams);
                _executor = new InteractiveExecutor(_context);

                var inferenceParams = new InferenceParams
                {
                    MaxTokens = 512,
                    AntiPrompts = new[] { "<|im_end|>", "<|endoftext|>" },
                    SamplingPipeline = new DefaultSamplingPipeline
                    {
                        Temperature = 0.5f,
                        TopK = 20,
                        TopP = 0.9f
                    }
                };

                var session = new ChatSession(_executor);
                session.WithHistoryTransform(new PromptTemplateTransformer(_model, withAssistant: true));

                // Select system prompt based on context parameter
                string selectedSystemPrompt = SystemPrompts.TryGetValue(context, out var sysPrompt)
                    ? sysPrompt
                    : SystemPrompts[SystemPromptContext.TeachingCard];

                session.History.AddMessage(AuthorRole.System, selectedSystemPrompt);

                var userPrompt = prompt.Trim() + "\n/no_think";
                var userMessage = new ChatHistory.Message(AuthorRole.User, userPrompt);

                // Yield briefly to keep Avalonia UI responsive
                await Task.Yield();

                bool isInsideThinkBlock = false;
                bool hasEmittedFirstContent = false;

                await foreach (var text in session.ChatAsync(userMessage, inferenceParams, cancellationToken))
                {
                    if (string.IsNullOrEmpty(text))
                        continue;

                    string chunk = text;

                    // Detect start of <think> block
                    if (chunk.Contains("<think>", StringComparison.OrdinalIgnoreCase))
                    {
                        isInsideThinkBlock = true;
                        int startIdx = chunk.IndexOf("<think>", StringComparison.OrdinalIgnoreCase);
                        chunk = chunk.Substring(0, startIdx);
                    }

                    // Handle internal think block tokens
                    if (isInsideThinkBlock)
                    {
                        if (chunk.Contains("</think>", StringComparison.OrdinalIgnoreCase))
                        {
                            isInsideThinkBlock = false;
                            int endIdx = chunk.IndexOf("</think>", StringComparison.OrdinalIgnoreCase);
                            chunk = chunk.Substring(endIdx + 8);
                        }
                        else
                        {
                            continue; // Swallow tokens inside think block
                        }
                    }

                    if (string.IsNullOrEmpty(chunk))
                        continue;

                    // Trim leading newlines on first output chunk
                    if (!hasEmittedFirstContent)
                    {
                        chunk = chunk.TrimStart('\r', '\n');
                        if (!string.IsNullOrEmpty(chunk))
                        {
                            hasEmittedFirstContent = true;
                        }
                    }

                    if (!string.IsNullOrEmpty(chunk))
                    {
                        yield return chunk;
                    }
                }
            }
            finally
            {
                _generationSemaphore.Release();
            }
        }

        // ============================================================
        // Non-Streaming Generation
        // ============================================================

        public async Task<string> GenerateContentAsync(
            string prompt,
            SystemPromptContext context = SystemPromptContext.TeachingCard,
            CancellationToken cancellationToken = default)
        {
            var result = new StringBuilder();

            await foreach (var text in GenerateContentStreamAsync(prompt, context, cancellationToken))
            {
                result.Append(text);
            }

            string rawOutput = result.ToString().Trim();
            return Regex.Replace(rawOutput, @"<think>.*?</think>", "", RegexOptions.Singleline).Trim();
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
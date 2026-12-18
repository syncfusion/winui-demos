using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// View model for the Context, Telemetry and Model Selector sample. Replies come from a script, so the sample works
    /// without an AI service. Each reply fills <see cref="ContextUsage"/> and <see cref="ResponseMetrics"/> the way a
    /// real service would report them.
    /// </summary>
    internal sealed class ContextModelsViewModel : SampleChatBase
    {
        private const string FallbackText =
            "This sample answers a fixed set of questions offline: \"What is a context window?\", " +
            "\"Why would I switch models?\" and \"What do the response details show?\". Send any text " +
            "to see the token counts and metrics update. In your app, fill `ContextUsage` and `TextMessage.Metrics` " +
            "from the usage numbers your AI service returns.";

        // Simulated service latency per model, so the Response details popup shows different timings.
        private static readonly Dictionary<string, int> LatencyMs = new Dictionary<string, int>
        {
            ["fast-mini"] = 400,
            ["balanced"] = 900,
            ["deep-reasoning"] = 1800,
        };

        private readonly ScriptedResponder responder;
        private IReadOnlyList<DiagnosticsRow> diagnostics = Array.Empty<DiagnosticsRow>();

        public ContextModelsViewModel()
        {
            Models = new ObservableCollection<ModelSelectorItem>
            {
                new ModelSelectorItem
                {
                    Id = "fast-mini", DisplayName = "Fast Mini", Description = "Quick answers, small context window.",
                    ContextWindowSize = 32000,
                },
                new ModelSelectorItem
                {
                    Id = "balanced", DisplayName = "Balanced", Description = "Good quality at moderate speed.",
                    ContextWindowSize = 128000,
                },
                new ModelSelectorItem
                {
                    Id = "deep-reasoning", DisplayName = "Deep Reasoning", Description = "Slower, thinks before answering.",
                    ContextWindowSize = 200000, IsReasoningSupported = true,
                },
                new ModelSelectorItem
                {
                    Id = "legacy", DisplayName = "Legacy", IsAvailable = false,
                    UnavailableReason = "Retired. Choose another model.",
                },
            };

            SelectedModel = Models[1];
            ContextUsage = new ContextUsage
            {
                ModelName = SelectedModel.DisplayName,
                ContextWindowSize = SelectedModel.ContextWindowSize,
            };

            responder = new ScriptedResponder(new Dictionary<string, string>
            {
                ["What is a context window?"] =
                    "The **context window** is the number of tokens a model can read in one request. It holds your prompt, " +
                    "the earlier messages and the reply.\n\n" +
                    "- When usage nears the limit, the indicator turns to a warning, then to a critical state.\n" +
                    "- A larger window keeps more history but costs more per request.\n\n" +
                    "Try **Add 10,000 tokens** to watch the indicator change.",
                ["Why would I switch models?"] =
                    "Models trade speed, depth and window size:\n\n" +
                    "- **Fast Mini** answers in about 0.4 s and has a 32k window.\n" +
                    "- **Balanced** is the default with a 128k window.\n" +
                    "- **Deep Reasoning** is slowest and supports reasoning.\n\n" +
                    "The switch applies to the next request only. Open the selector in the composer footer to try it.",
                ["What do the response details show?"] =
                    "Select the **Response details** chip under a reply. It lists the duration, the time to first token, " +
                    "the output speed, the token counts and the model that answered. Your app sets these values on " +
                    "`TextMessage.Metrics`.",
            }, FallbackText);

            Log = new ObservableCollection<SampleLogEntry>();
            RefreshDiagnostics(null);
        }

        public ObservableCollection<ModelSelectorItem> Models { get; }

        public ContextUsage ContextUsage { get; }

        public ObservableCollection<SampleLogEntry> Log { get; }

        private ModelSelectorItem selectedModel;

        public ModelSelectorItem SelectedModel
        {
            get => selectedModel;
            set => Set(ref selectedModel, value);
        }

        public IReadOnlyList<DiagnosticsRow> Diagnostics
        {
            get => diagnostics;
            private set => Set(ref diagnostics, value);
        }

        public double UsagePercent => ContextUsage.ContextWindowSize <= 0
            ? 0
            : Math.Min(100, (ContextUsage.InputTokens + ContextUsage.OutputTokens) * 100 / ContextUsage.ContextWindowSize);

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        public void AddUsage(double tokens)
        {
            ContextUsage.InputTokens += tokens;
            ContextUsage.IsEstimated = true;
            AddLog($"Added {tokens:N0} tokens. Usage is now {UsagePercent:0}% of the window.");
            RefreshDiagnostics(null);
        }

        public void ResetUsage()
        {
            ContextUsage.Reset();
            AddLog("Usage reset to zero.");
            RefreshDiagnostics(null);
        }

        public async Task SendAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return;
            }

            var model = SelectedModel;
            int latency = LatencyMs.TryGetValue(model?.Id ?? string.Empty, out var ms) ? ms : 600;

            ShowTypingIndicator = true;
            string text;
            try
            {
                text = await responder.RespondAsync(prompt, TimeSpan.FromMilliseconds(latency));
            }
            finally
            {
                ShowTypingIndicator = false;
            }

            long inputTokens = ScriptedResponder.EstimateTokens(prompt) + 40;
            long outputTokens = ScriptedResponder.EstimateTokens(text);
            long cached = (long)(inputTokens * 0.3);
            double generating = Math.Max(0.1, latency * 0.7 / 1000d);

            var metrics = new ResponseMetrics
            {
                Duration = TimeSpan.FromMilliseconds(latency),
                TimeToFirstToken = TimeSpan.FromMilliseconds(latency * 0.3),
                OutputTokensPerSecond = Math.Round(outputTokens / generating, 1),
                InputTokens = inputTokens,
                CachedInputTokens = cached,
                OutputTokens = outputTokens,
                ReasoningTokens = model != null && model.IsReasoningSupported ? outputTokens / 2 : (long?)null,
                IsUsageEstimated = true,
                ModelId = model?.DisplayName,
                CompletedAt = DateTimeOffset.Now,
            };

            ContextUsage.InputTokens += inputTokens;
            ContextUsage.CachedInputTokens += cached;
            ContextUsage.OutputTokens += outputTokens;
            ContextUsage.IsEstimated = true;

            Chats.Add(new TextMessage
            {
                Author = Bot,
                DateTime = DateTime.Now,
                Text = text,
                ModelId = model?.Id,
                Metrics = metrics,
            });

            AddLog($"Reply from {model?.DisplayName}: {inputTokens} in, {outputTokens} out, {latency} ms.");
            RefreshDiagnostics(metrics);
        }

        private void RefreshDiagnostics(ResponseMetrics last)
        {
            var rows = new List<DiagnosticsRow>
            {
                new DiagnosticsRow("Model", SelectedModel?.DisplayName ?? "None"),
                new DiagnosticsRow("Context window", $"{ContextUsage.ContextWindowSize:N0} tokens"),
                new DiagnosticsRow("Input tokens", $"{ContextUsage.InputTokens:N0}"),
                new DiagnosticsRow("Output tokens", $"{ContextUsage.OutputTokens:N0}"),
                new DiagnosticsRow("Window used", $"{UsagePercent:0.#}%"),
                new DiagnosticsRow("Estimated", ContextUsage.IsEstimated ? "Yes" : "No"),
            };

            if (last != null)
            {
                rows.Add(new DiagnosticsRow("Last duration", $"{last.Duration?.TotalMilliseconds:0} ms"));
                rows.Add(new DiagnosticsRow("First token", $"{last.TimeToFirstToken?.TotalMilliseconds:0} ms"));
                rows.Add(new DiagnosticsRow("Speed", $"{last.OutputTokensPerSecond} tokens/s"));
            }

            Diagnostics = rows;
        }

        public void RefreshAfterModelChange()
        {
            RefreshDiagnostics(null);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// Offline reply source for the feature samples. It never calls a network service and never asks for
    /// credentials. A prompt that matches a scripted question gets its scripted answer, and any other prompt gets
    /// the fallback text. The scripted questions double as the suggestions.
    /// </summary>
    internal sealed class ScriptedResponder
    {
        private readonly Dictionary<string, string> script;
        private readonly string fallback;

        public ScriptedResponder(Dictionary<string, string> script, string fallback)
        {
            this.script = script ?? throw new ArgumentNullException(nameof(script));
            this.fallback = fallback ?? throw new ArgumentNullException(nameof(fallback));
        }

        public IReadOnlyList<string> Suggestions => script.Keys.ToList();

        public async Task<string> RespondAsync(string prompt, TimeSpan delay)
        {
            await Task.Delay(delay);
            return script.TryGetValue(prompt ?? string.Empty, out var answer) ? answer : fallback;
        }

        /// <summary>Estimates a token count from the text length. Real services report exact counts.</summary>
        public static long EstimateTokens(string text)
        {
            return string.IsNullOrEmpty(text) ? 0 : Math.Max(1, text.Length / 4);
        }
    }
}

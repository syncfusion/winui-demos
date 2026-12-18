using Syncfusion.DemosCommon.WinUI;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>One built-in prompt: the reasoning steps the assistant shows first, then the answer.</summary>
    internal sealed class ReasoningScript
    {
        public ReasoningScript(string[] steps, string answer)
        {
            Steps = steps;
            Answer = answer;
        }

        public string[] Steps { get; }

        public string Answer { get; }
    }

    /// <summary>
    /// View model for the Reasoning sample. Each reply shows a reasoning summary ("Thinking...") that collapses when the
    /// answer starts. With a valid AI connection the reasoning and the answer come from the service. Without one, the
    /// suggested prompts play built-in reasoning and answers, and any other prompt gets <see cref="Fallback"/>.
    /// </summary>
    internal sealed class ReasoningViewModel : SampleChatBase
    {
        private const string Fallback =
            "For real-time prompt processing, connect the AIAssistView component to your preferred AI service, " +
            "such as OpenAI or Azure Cognitive Services. " +
            "Ensure you obtain the necessary API credentials to authenticate and enable seamless integration.";

        private const string FallbackReasoning =
            "- No AI service is connected, so I have no model to think with.\n" +
            "- This prompt has no built-in answer either.\n" +
            "- I will point you to the setup step instead.\n";

        private static readonly Dictionary<string, ReasoningScript> Scripts = new Dictionary<string, ReasoningScript>(StringComparer.OrdinalIgnoreCase)
        {
            ["A bat and a ball cost $1.10 together. The bat costs $1.00 more than the ball. How much is the ball?"] = new ReasoningScript(
                new[]
                {
                    "- The quick answer is 10 cents, but I should check it before I trust it.\n",
                    "- Let the ball cost x. Then the bat costs x + 1.00.\n",
                    "- Together they cost 2x + 1.00 = 1.10, so 2x = 0.10 and x = 0.05.\n",
                    "- Check 10 cents: the bat would be 1.10, the total 1.20. That is wrong.\n",
                    "- Check 5 cents: the bat is 1.05, the total is 1.10, and the difference is 1.00. That is right.\n",
                },
                "The ball costs **$0.05**.\n\n" +
                "Let the ball cost $x$. The bat costs $x + 1.00$, so:\n\n" +
                "$$\n2x + 1.00 = 1.10 \\quad\\Rightarrow\\quad x = 0.05\n$$\n\n" +
                "The common answer of 10 cents fails the check: the bat would cost $1.10 and the total would be $1.20."),

            ["Is 221 a prime number?"] = new ReasoningScript(
                new[]
                {
                    "- A number is prime only if no prime up to its square root divides it.\n",
                    "- The square root of 221 is a little under 15, so I test 2, 3, 5, 7, 11 and 13.\n",
                    "- 221 is odd, its digits sum to 5 (not a multiple of 3), and it does not end in 0 or 5.\n",
                    "- 7 x 31 = 217, so 7 does not divide it. 11 x 20 = 220, so 11 does not divide it.\n",
                    "- 13 x 17 = 221. A divisor exists, so 221 is not prime.\n",
                },
                "**No, 221 is not prime.** It equals $13 \\times 17$.\n\n" +
                "It looks prime because it is odd and not divisible by 3, 5, 7 or 11. Testing every prime up to $\\sqrt{221} \\approx 14.9$ finds 13 as a divisor."),

            ["Should a small team start with a monolith or microservices?"] = new ReasoningScript(
                new[]
                {
                    "- The question depends on team size, how well the domain is understood, and how fast the product changes.\n",
                    "- Microservices add network calls, deployment pipelines and monitoring for every service.\n",
                    "- A small team pays that cost with time it could spend on features.\n",
                    "- A well-structured monolith with clear module boundaries can be split later, once the boundaries have proven stable.\n",
                    "- I will recommend a modular monolith and name the signs that it is time to split.\n",
                },
                "Start with a **modular monolith**.\n\n" +
                "- **One deployment**: fewer moving parts, simpler debugging and local development.\n" +
                "- **Clear module boundaries**: keep modules independent, so a module can become a service later.\n" +
                "- **Split when it hurts**: independent scaling needs, separate teams blocking each other, or very different release cycles.\n\n" +
                "Microservices solve organisation and scaling problems. A small team usually does not have them yet."),

            ["Plan how to find why a database query is slow"] = new ReasoningScript(
                new[]
                {
                    "- I should measure before I change anything.\n",
                    "- First I need the real execution plan, not only the query text.\n",
                    "- Typical causes are a missing index, a scan on a large table, an N+1 pattern, or stale statistics.\n",
                    "- Each fix should be tested on its own, so I know which one helped.\n",
                    "- I will give the steps in the order I would run them.\n",
                },
                "Follow these steps in order:\n\n" +
                "1. **Measure**: record the query time and run counts under real load.\n" +
                "2. **Read the plan**: use `EXPLAIN ANALYZE` and look for sequential scans and large row estimates that do not match reality.\n" +
                "3. **Check indexes**: add one on the filter or join columns, then compare the plan again.\n" +
                "4. **Check the caller**: look for the same query running once per row (N+1) and replace it with a join or a batch.\n" +
                "5. **Refresh statistics** and re-measure. Keep the change only if the numbers improve."),
        };

        private CancellationTokenSource cancellation;

        public ReasoningViewModel()
        {
            PromptSuggestions = new ObservableCollection<string>(Scripts.Keys);
        }

        /// <summary>Gets the prompt suggestions displayed when the conversation is empty.</summary>
        public ObservableCollection<string> PromptSuggestions { get; }

        public void StopCurrent()
        {
            cancellation?.Cancel();
        }

        /// <summary>
        /// Adds a reply to the conversation and fills it through the control, so the control runs the whole reasoning UI.
        /// When <paramref name="replaceIndex"/> is not negative, the reply at that position is replaced (Regenerate).
        /// </summary>
        public async Task ReplyAsync(SfAIAssistView chat, string prompt, ReasoningEffort effort, int replaceIndex = -1)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return;
            }

            // A new request replaces the one that is still running.
            cancellation?.Cancel();
            var cts = cancellation = new CancellationTokenSource();

            var response = new TextMessage { Author = Bot, DateTime = DateTime.Now, IsStreamingEnabled = true };
            bool regenerating = replaceIndex >= 0;
            if (regenerating)
            {
                // On from before the old reply goes until the new one is done, like the other samples.
                ShowTypingIndicator = true;
            }

            if (replaceIndex >= 0 && replaceIndex < Chats.Count)
            {
                // Remove and insert instead of replacing in place: the control then lists the new reply as another version.
                Chats.RemoveAt(replaceIndex);
                Chats.Insert(replaceIndex, response);
            }
            else
            {
                Chats.Add(response);
            }

            try
            {
                var useService = AISettings.IsCredentialValid;
                // The answer is requested while the reasoning streams, so it is ready when the reasoning ends.
                Task<string> answerTask = useService ? AskAnswerAsync(prompt, cts.Token) : Task.FromResult(OfflineScript(prompt).Answer);

                await chat.StreamResponseAsync(response, GetChunksAsync(prompt, effort, useService, response, answerTask, cts.Token), cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Stopped by the user or replaced by a newer request: the text stays as it was.
            }
            catch (Exception ex)
            {
                // A failed call must not leave the chat empty: answer from the built-in content instead.
                response.Text = "**The AI call failed (" + ex.GetType().Name + ").**\n\n" + OfflineScript(prompt).Answer;
            }
            finally
            {
                if (ReferenceEquals(cancellation, cts))
                {
                    cancellation = null;
                    ShowTypingIndicator = false;
                }

                cts.Dispose();
            }
        }

        private async IAsyncEnumerable<AIResponseChunk> GetChunksAsync(
            string prompt, ReasoningEffort effort, bool useService, TextMessage response, Task<string> answerTask,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            // Reasoning is only streamed while the control shows it. The control ignores reasoning chunks otherwise.
            if (useService)
            {
                await foreach (var text in StreamServiceReasoningAsync(prompt, effort, ct))
                {
                    if (!Chats.Contains(response))
                    {
                        yield break;
                    }

                    yield return new AIResponseChunk(AIResponseChunkKind.Reasoning, text);
                }
            }
            else
            {
                foreach (var step in OfflineSteps(prompt, effort))
                {
                    foreach (var word in SplitWords(step))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (!Chats.Contains(response))
                        {
                            yield break;
                        }

                        yield return new AIResponseChunk(AIResponseChunkKind.Reasoning, word);
                        await Task.Delay(35, ct);
                    }
                }
            }

            var answer = await answerTask;
            if (ct.IsCancellationRequested || !Chats.Contains(response))
            {
                yield break;
            }

            yield return new AIResponseChunk(AIResponseChunkKind.Text, answer);
        }

        private static ReasoningScript OfflineScript(string prompt)
        {
            return Scripts.TryGetValue((prompt ?? string.Empty).Trim(), out var script)
                ? script
                : new ReasoningScript(new[] { FallbackReasoning }, Fallback);
        }

        // Low effort shows the first two steps, medium four, high all of them.
        private static IEnumerable<string> OfflineSteps(string prompt, ReasoningEffort effort)
        {
            var steps = OfflineScript(prompt).Steps;
            int count = effort == ReasoningEffort.Low ? 2 : effort == ReasoningEffort.Medium ? 4 : steps.Length;
            return steps.Take(count);
        }

        // Keeps the spaces and line breaks, so the pieces join back into the same text.
        private static IEnumerable<string> SplitWords(string text)
        {
            var piece = new StringBuilder();
            foreach (char c in text)
            {
                piece.Append(c);
                if (c == ' ' || c == '\n')
                {
                    yield return piece.ToString();
                    piece.Clear();
                }
            }

            if (piece.Length > 0)
            {
                yield return piece.ToString();
            }
        }

        private static async IAsyncEnumerable<string> StreamServiceReasoningAsync(
            string prompt, ReasoningEffort effort, [EnumeratorCancellation] CancellationToken ct)
        {
            string depth = effort == ReasoningEffort.Low ? "in one or two short bullet points"
                : effort == ReasoningEffort.High ? "in detail, in five to eight bullet points covering the options considered"
                : "in three to four bullet points";
            string request = "Do not answer the request below. Only write a brief, first-person summary of how you would approach it, "
                + depth + ", in markdown. Do not include the final answer, a diagram or follow-up questions.\n\nRequest:\n" + prompt;

            var messages = new List<Microsoft.Extensions.AI.ChatMessage>
            {
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, request),
            };

            await foreach (var update in AISettings.ClientAI.CompleteStreamingAsync(messages, cancellationToken: ct))
            {
                if (!string.IsNullOrEmpty(update.Text))
                {
                    yield return update.Text;
                }
            }
        }

        private static async Task<string> AskAnswerAsync(string prompt, CancellationToken ct)
        {
            var messages = new List<Microsoft.Extensions.AI.ChatMessage>
            {
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.System,
                    "You are an AI assistant that helps people find information. Answer in GitHub-flavoured markdown. " +
                    "Give only the final answer, without a section about how you approached it and without follow-up questions."),
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, prompt),
            };

            var completion = await AISettings.ClientAI.CompleteAsync(messages, cancellationToken: ct);
            return completion.ToString();
        }
    }
}

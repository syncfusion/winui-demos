using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// View model for the Properties sample. The saved conversations come from <see cref="ConversationHistoryViewModel"/>.
    /// Replies are scripted, so every option of the page works without an AI service.
    /// </summary>
    internal sealed class PropertiesViewModel : SampleChatBase
    {
        private const string OptionsPrompt = "Which options can I turn on or off?";
        private const string RecursionPrompt = "Explain recursion with an example";

        private const string Fallback =
            "This sample answers two prompts offline: \"" + OptionsPrompt + "\" and \"" + RecursionPrompt + "\". " +
            "Use the options on the right to change how the chat looks and behaves, then send a prompt to see the effect.";

        private static readonly string[] Phrases = { OptionsPrompt, RecursionPrompt };

        private static readonly string[] FollowUps =
        {
            "Show me the recursion example again",
            "What is the difference between recursion and a loop?",
            "Which options change how a reply looks?",
        };

        private readonly Dictionary<string, string> answers = new Dictionary<string, string>
        {
            [OptionsPrompt] =
                "Each checkbox on the right changes one property of the chat:\n\n" +
                "- **Layout:** the conversation history panel, its header, the composer position and the scroll button.\n" +
                "- **Reply:** the reasoning summary, tool call cards, response details and follow-up questions.\n" +
                "- **Input:** speech to text, voice mode, attachments, message editing and the model selector.\n\n" +
                "Some options act on the next reply. Send another prompt to see them. " +
                "The chat is built on [WinUI](https://learn.microsoft.com/windows/apps/winui/).",
            [RecursionPrompt] =
                "**Recursion** is a function that calls itself on a smaller problem until it reaches a case it can answer directly.\n\n" +
                "```csharp\n" +
                "static int Factorial(int n)\n" +
                "{\n" +
                "    if (n <= 1) return 1;          // base case\n" +
                "    return n * Factorial(n - 1);   // smaller problem\n" +
                "}\n" +
                "```\n\n" +
                "`Factorial(4)` calls `Factorial(3)`, then `Factorial(2)`, then `Factorial(1)`, and multiplies the results on the way back: 4 x 3 x 2 x 1 = 24. " +
                "More background is in [Recursion (computer science)](https://en.wikipedia.org/wiki/Recursion_(computer_science)).",
        };

        private ObservableCollection<AssistConversationItem> conversations;
        private ModelSelectorItem selectedModel;
        private int phraseIndex;

        public PropertiesViewModel()
        {
            PromptSuggestions = answers.Keys.ToList();
            Models = new ObservableCollection<ModelSelectorItem>
            {
                new ModelSelectorItem { Id = "fast-mini", DisplayName = "Fast Mini", Description = "Quick answers.", ContextWindowSize = 32000 },
                new ModelSelectorItem { Id = "balanced", DisplayName = "Balanced", Description = "Good quality at moderate speed.", ContextWindowSize = 128000 },
                new ModelSelectorItem { Id = "deep", DisplayName = "Deep Reasoning", Description = "Thinks before answering.", ContextWindowSize = 200000, IsReasoningSupported = true },
            };
            selectedModel = Models[1];
            ContextUsage = new ContextUsage { ModelName = selectedModel.DisplayName, ContextWindowSize = selectedModel.ContextWindowSize };

            Recognizer = new SimulatedRecognizer { PhraseSource = NextPhrase };
            Synthesizer = new SimulatedSynthesizer();
        }

        /// <summary>The prompts shown as chips while the conversation is empty.</summary>
        public IReadOnlyList<string> PromptSuggestions { get; }

        public ObservableCollection<ModelSelectorItem> Models { get; }

        public ModelSelectorItem SelectedModel
        {
            get => selectedModel;
            set => Set(ref selectedModel, value);
        }

        public ContextUsage ContextUsage { get; }

        public SimulatedRecognizer Recognizer { get; }

        public SimulatedSynthesizer Synthesizer { get; }

        /// <summary>When true, a reply is revealed a few characters at a time.</summary>
        public bool UseStreaming { get; set; } = true;

        /// <summary>When true, the three follow-up questions appear after a reply.</summary>
        public bool ShowFollowUps { get; private set; } = true;

        public bool IsStopped { get; set; }

        public Author BotAuthor => Bot;

        /// <summary>
        /// The saved conversations of the history panel. They are taken from <see cref="ConversationHistoryViewModel"/> and
        /// converted to plain text messages. They are built on first use because the avatar template is set by XAML after the constructor.
        /// </summary>
        public ObservableCollection<AssistConversationItem> Conversations => conversations ??= BuildConversations();

        /// <summary>Shows or hides the assistant avatar by setting the template of the author the replies share.</summary>
        public void SetAvatar(bool visible)
        {
            Bot.ContentTemplate = visible ? AIIcon : null;
        }

        public void SetFollowUps(bool visible)
        {
            ShowFollowUps = visible;
            if (!visible)
            {
                Suggestion.Clear();
            }
        }

        public void ShowFollowUpQuestions()
        {
            Suggestion.Clear();
            if (ShowFollowUps)
            {
                foreach (var question in FollowUps)
                {
                    Suggestion.Add(question);
                }
            }
        }

        public string AnswerFor(string prompt)
        {
            return answers.TryGetValue((prompt ?? string.Empty).Trim(), out var answer) ? answer : Fallback;
        }

        /// <summary>The reasoning text is revealed in pieces, so the summary visibly grows.</summary>
        public IEnumerable<string> ReasoningFor(string prompt)
        {
            yield return "The user asked: \"" + prompt + "\". ";
            yield return "I check the built-in answers for a match. ";
            yield return answers.ContainsKey((prompt ?? string.Empty).Trim())
                ? "There is a match, so I use that answer. "
                : "There is no match, so I explain what this sample can answer. ";
            yield return "Then I write the reply.";
        }

        /// <summary>Adds the tokens of one reply to the context usage and returns the details shown under the reply.</summary>
        public ResponseMetrics Report(string prompt, string text)
        {
            long input = ScriptedResponder.EstimateTokens(prompt) + 40;
            long output = ScriptedResponder.EstimateTokens(text);
            ContextUsage.InputTokens += input;
            ContextUsage.OutputTokens += output;
            ContextUsage.IsEstimated = true;

            return new ResponseMetrics
            {
                Duration = TimeSpan.FromMilliseconds(900),
                TimeToFirstToken = TimeSpan.FromMilliseconds(270),
                OutputTokensPerSecond = Math.Round(output / 0.63, 1),
                InputTokens = input,
                OutputTokens = output,
                IsUsageEstimated = true,
                ModelId = SelectedModel?.DisplayName,
                CompletedAt = DateTimeOffset.Now,
            };
        }

        private string NextPhrase()
        {
            return Phrases[phraseIndex++ % Phrases.Length];
        }

        private ObservableCollection<AssistConversationItem> BuildConversations()
        {
            var source = new ConversationHistoryViewModel();
            var list = new ObservableCollection<AssistConversationItem>();
            foreach (var saved in source.Conversations)
            {
                var items = new ObservableCollection<object>();
                foreach (var item in saved.AssistItems)
                {
                    switch (item)
                    {
                        case AIMessage reply:
                            items.Add(new TextMessage { Author = Bot, DateTime = reply.DateTime, Text = reply.Solution ?? reply.Text });
                            break;
                        case TextMessage question:
                            items.Add(new TextMessage { Author = CurrentUser, DateTime = question.DateTime, Text = question.Text });
                            break;
                    }
                }

                list.Add(new AssistConversationItem { Title = saved.Title, DateTime = saved.DateTime, AssistItems = items });
            }

            return list;
        }
    }
}

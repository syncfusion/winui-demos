using Newtonsoft.Json;
using Syncfusion.DemosCommon.WinUI;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// View model for the Math and Diagrams sample. The markdown viewer inside the chat draws LaTeX math and mermaid diagrams.
    /// With a valid AI connection the service answers under <see cref="SystemRules"/>. Without one, the suggested prompts
    /// get built-in answers that contain equations and diagrams, and any other prompt gets <see cref="Fallback"/>.
    /// </summary>
    internal sealed class MathDiagramsViewModel : SampleChatBase
    {
        // The reply is plain markdown followed by this marker and the follow-up questions. It is not JSON, because LaTeX
        // backslashes (\pm, \frac, \times) are invalid or silently changed escapes inside a JSON string.
        private const string SuggestionsMarker = "@@SUGGESTIONS@@";

        private static readonly string SystemRules =
            "You are an AI assistant that helps people find information.\n" +
            "Reply with GitHub-flavoured markdown only. Do not wrap the reply in JSON or in a code fence. The reply is rendered by a markdown viewer.\n" +
            "Rules:\n" +
            "1. Write GitHub-flavoured markdown.\n" +
            "2. For any diagram, flowchart, sequence diagram, class diagram, state diagram, ER diagram or gantt chart, " +
            "use a fenced code block with the language `mermaid`, for example:\n" +
            "```mermaid\nflowchart TD\n    A[Start] --> B{Condition?}\n    B -->|Yes| C[Operation 1]\n    B -->|No| D[End]\n```\n" +
            "Never use flowchart.js syntax (st=>start:), never use image links for diagrams, and never describe a diagram in plain text.\n" +
            "3. For math use LaTeX: $...$ for inline and $$...$$ on its own lines for display equations.\n" +
            "4. Use fenced code blocks with a language name for code.\n" +
            "5. Write each LaTeX command with a single backslash. Use a separate $$ block per equation line instead of \\\\ line breaks.\n" +
            "6. Do NOT put follow-up questions or a \"Possible questions\" section in the answer. " +
            "After the answer write the marker " + SuggestionsMarker + " on its own line, then exactly 3 short follow-up questions, one per line, without numbering or bullets.";


        private const string Fallback =
            "For real-time prompt processing, connect the AIAssistView component to your preferred AI service, " +
            "such as OpenAI or Azure Cognitive Services. " +
            "Ensure you obtain the necessary API credentials to authenticate and enable seamless integration.";

        // Markdown escapes some characters, so the built-in equations avoid a backslash before a comma, a brace or a second backslash.
        private const string QuadraticAnswer = """
        The solutions of $ax^2 + bx + c = 0$ are given by the **quadratic formula**:

        $$
        x = \frac{-b \pm \sqrt{b^2 - 4ac}}{2a}
        $$

        The part under the root, $b^2 - 4ac$, is the **discriminant**. It tells you how many solutions exist:

        - If it is positive, there are two real solutions.
        - If it is zero, there is one repeated solution.
        - If it is negative, there are two complex solutions.

        For $x^2 - 5x + 6 = 0$ we have $a = 1$, $b = -5$ and $c = 6$. The discriminant is $25 - 24 = 1$, so the solutions are $x = 3$ and $x = 2$.
        """;

        private const string NormalAnswer = """
        The **normal distribution** has the density function:

        $$
        f(x) = \frac{1}{\sigma\sqrt{2\pi}} e^{-\frac{(x-\mu)^2}{2\sigma^2}}
        $$

        Here $\mu$ is the mean and $\sigma$ is the standard deviation. The total area under the curve is one. This follows from the **Gaussian integral**:

        $$
        \int_{-\infty}^{\infty} e^{-x^2} dx = \sqrt{\pi}
        $$

        About 68% of the values lie within $\mu \pm \sigma$, and about 95% lie within $\mu \pm 2\sigma$.
        """;

        private const string EulerAnswer = """
        **Euler's identity** links five basic constants in one line:

        $$
        e^{i\pi} + 1 = 0
        $$

        A second classic result is the sum of the first $n$ whole numbers:

        $$
        \sum_{k=1}^{n} k = \frac{n(n+1)}{2}
        $$

        For $n = 100$ the sum is $\frac{100 \cdot 101}{2} = 5050$.
        """;

        private const string FlowchartAnswer = """
        This flowchart shows a **login process** with a limit on failed attempts:

        ```mermaid
        flowchart TD
            A[User opens the app] --> B[Enter email and password]
            B --> C{Credentials valid?}
            C -->|Yes| D[Open the dashboard]
            C -->|No| E{Attempts left?}
            E -->|Yes| B
            E -->|No| F[Lock the account]
        ```

        - Diamonds are decisions, rectangles are steps.
        - The loop from the second decision back to the form lets the user try again.
        """;

        private const string SequenceAnswer = """
        This sequence diagram follows an **API request** from the user to the database and back:

        ```mermaid
        sequenceDiagram
            participant U as User
            participant A as App
            participant S as API server
            participant D as Database
            U->>A: Select Refresh
            A->>S: GET /orders
            S->>D: Query orders
            D-->>S: Rows
            S-->>A: 200 OK with JSON
            A-->>U: Show the order list
        ```

        Solid arrows are calls and dashed arrows are replies.
        """;

        private const string ClassAnswer = """
        This class diagram models a small **online shop**:

        ```mermaid
        classDiagram
            class Customer {
                +String name
                +String email
                +placeOrder() Order
            }
            class Order {
                +int id
                +Date date
                +total() decimal
            }
            class OrderLine {
                +int quantity
                +decimal price
            }
            Customer "1" --> "*" Order : places
            Order "1" *-- "*" OrderLine : contains
        ```

        A customer places many orders, and each order owns its lines.
        """;

        private const string GanttAnswer = """
        This **gantt chart** plans a website project in three phases:

        ```mermaid
        gantt
            title Website project
            dateFormat YYYY-MM-DD
            section Design
            Wireframes      :done,   des1, 2025-01-06, 7d
            Visual design   :active, des2, after des1, 10d
            section Build
            Front end       :        dev1, after des2, 14d
            Back end        :        dev2, after des2, 14d
            section Launch
            Testing         :        qa1, after dev1, 7d
            Release         :milestone, rel, after qa1, 0d
        ```

        Front end and back end start together once the visual design is done.
        """;

        private readonly Dictionary<string, string> offlineContent = new Dictionary<string, string>
        {
            ["Show the quadratic formula"] = QuadraticAnswer,
            ["Explain the normal distribution"] = NormalAnswer,
            //["Show Euler's identity and a sum formula"] = EulerAnswer,
            ["Draw a flowchart of a login process"] = FlowchartAnswer,
            ["Show a sequence diagram of an API request"] = SequenceAnswer,
            //["Show a class diagram for an online shop"] = ClassAnswer,
            ["Plan a website project with a gantt chart"] = GanttAnswer,
        };

        private bool isStopped;
        private string replySource = string.Empty;

        /// <summary>
        /// Gets the prompt suggestions displayed when the conversation is empty.
        /// </summary>
        public ObservableCollection<string> PromptSuggestions { get; } = new ObservableCollection<string>();

        public MathDiagramsViewModel()
        {
            Log = new ObservableCollection<SampleLogEntry>();
            OfflinePrompts = new ObservableCollection<string>(offlineContent.Keys);
            PromptSuggestions = OfflinePrompts;

            // The prompt list is off while a reply is being produced, so a second prompt cannot start before the first ends.
            PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ShowTypingIndicator))
                {
                    RaisePropertyChanged(nameof(IsPromptPickerEnabled));
                }
            };
        }

        public ObservableCollection<SampleLogEntry> Log { get; }

        /// <summary>The prompts that have a built-in answer. They fill the prompt list shown when no AI service is connected.</summary>
        public ObservableCollection<string> OfflinePrompts { get; }

        /// <summary>The prompt list works only without an AI service. With one, the model answers any prompt.</summary>
        public bool IsPromptPickerEnabled => !AISettings.IsCredentialValid && !ShowTypingIndicator;

        public string PromptPickerHint => AISettings.IsCredentialValid
            ? "Off while an AI service is connected. Type any prompt, or use the follow-up questions the service suggests."
            : "Select a prompt to send it. Each one has a built-in answer.";

        /// <summary>Raises the properties that depend on the AI connection. Call it when the page opens.</summary>
        public void RefreshConnection()
        {
            RaisePropertyChanged(nameof(ConnectionText));
            RaisePropertyChanged(nameof(IsPromptPickerEnabled));
            RaisePropertyChanged(nameof(PromptPickerHint));
        }

        /// <summary>Says where the last reply came from. It is empty until the first reply.</summary>
        public string ReplySource
        {
            get => replySource;
            private set => Set(ref replySource, value);
        }

        public string ConnectionText => AISettings.IsCredentialValid
            ? "An AI service is connected. Replies follow the system rules, so they contain math and diagrams."
            : "No AI service is connected. The prompts in the list have built-in answers. Other prompts get the fallback text.";

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        public void StopCurrent()
        {
            isStopped = true;
        }

        public async Task ReplyAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return;
            }

            isStopped = false;
            ShowTypingIndicator = true;
            string text = null;
            IList<string> followUps = null;
            string source;

            try
            {
                if (AISettings.IsCredentialValid)
                {
                    try
                    {
                        (text, followUps) = await AskServiceAsync(prompt);
                        source = "AI service";
                    }
                    catch (Exception ex)
                    {
                        // A failed call must not leave the chat empty: answer from the built-in content instead.
                        AddLog("The AI call failed (" + ex.GetType().Name + "). Using the built-in answer.");
                        source = "built-in (the AI call failed)";
                    }
                }
                else
                {
                    await Task.Delay(900);
                    source = "built-in";
                }
            }
            finally
            {
                ShowTypingIndicator = false;
            }

            if (isStopped)
            {
                isStopped = false;
                AddLog("Reply discarded because you stopped it.");
                return;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                text = OfflineAnswer(prompt, out bool known);
                source += known ? ", suggested prompt" : ", fallback text";
            }

            ReplySource = source;
            Chats.Add(new TextMessage { Author = Bot, DateTime = DateTime.Now, Text = text });
            AddLog($"Reply from {source}.");

            // Chips in the chat are only the follow-up questions of an AI service. Offline prompts live in the list instead.
            ReplaceSuggestions(followUps ?? Array.Empty<string>());

            RefreshConnection();
        }

        /// <summary>Replaces a reply when the user selects Regenerate.</summary>
        public async Task RegenerateAsync(TextMessage reply)
        {
            int index = Chats.IndexOf(reply);
            if (index <= 0 || Chats[index - 1] is not TextMessage question)
            {
                return;
            }

            ShowTypingIndicator = true;
            try
            {
                string text = null;
                if (AISettings.IsCredentialValid)
                {
                    try
                    {
                        (text, _) = await AskServiceAsync(question.Text);
                    }
                    catch (Exception ex)
                    {
                        AddLog("The AI call failed (" + ex.GetType().Name + "). Using the built-in answer.");
                    }
                }
                else
                {
                    await Task.Delay(900);
                }

                text = string.IsNullOrWhiteSpace(text) ? OfflineAnswer(question.Text, out _) : text;
                index = Chats.IndexOf(reply);
                if (index >= 0)
                {
                    Chats.RemoveAt(index);
                    Chats.Insert(index, new TextMessage { Author = reply.Author, DateTime = reply.DateTime, Text = text });
                }
            }
            finally
            {
                ShowTypingIndicator = false;
            }
        }

        private string OfflineAnswer(string prompt, out bool known)
        {
            known = offlineContent.TryGetValue(prompt.Trim(), out var answer);
            return known ? answer : Fallback;
        }

        private async Task<(string Text, IList<string> Suggestions)> AskServiceAsync(string prompt)
        {
            var messages = new List<Microsoft.Extensions.AI.ChatMessage>
            {
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.System, SystemRules),
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, prompt),
            };

            var completion = await AISettings.ClientAI.CompleteAsync(messages);
            string reply = StripOuterFence(completion.ToString());
            int marker = reply.IndexOf(SuggestionsMarker, StringComparison.Ordinal);
            if (marker < 0)
            {
                return (reply, null);
            }

            var questions = reply.Substring(marker + SuggestionsMarker.Length)
                .Split('\n')
                .Select(q => q.Trim().TrimStart('-', '*', ' ').Trim())
                .Where(q => q.Length > 0)
                .Take(3)
                .ToList();
            return (reply.Substring(0, marker).Trim(), questions);


        }

        /// <summary>
        /// Removes a code fence around the whole reply, which some models add despite the rules. Only the outer fence goes:
        /// the mermaid fences inside "AIResponse" must stay, so a plain replace of the fence text would break every diagram.
        /// </summary>
        private static string StripOuterFence(string text)
        {
            text = (text ?? string.Empty).Trim();
            if (!text.StartsWith("```", StringComparison.Ordinal))
            {
                return text;
            }

            int firstLineEnd = text.IndexOf('\n');
            text = firstLineEnd < 0 ? string.Empty : text.Substring(firstLineEnd + 1);
            text = text.TrimEnd();
            return text.EndsWith("```", StringComparison.Ordinal) ? text.Substring(0, text.Length - 3).Trim() : text;
        }

        private void ReplaceSuggestions(IEnumerable<string> items)
        {
            Suggestion.Clear();
            foreach (var item in items.Where(i => !string.IsNullOrWhiteSpace(i)))
            {
                Suggestion.Add(item);
            }
        }
    }
}

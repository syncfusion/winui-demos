using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// View model for the Primitive Controls sample. Each primitive control of the chat library works on its own, without an
    /// <see cref="SfAIAssistView"/>. This class holds the data that the controls on the page show. Nothing here calls an AI service.
    /// </summary>
    internal sealed class PrimitivesViewModel : INotifyPropertyChanged
    {
        private const double WindowSize = 128000;

        private ModelSelectorItem selectorModel;
        private AssistConversationItem selectedConversation;
        private bool promptBusy;

        public PrimitivesViewModel()
        {
            Log = new ObservableCollection<SampleLogEntry>();

            Models = new ObservableCollection<ModelSelectorItem>
            {
                new ModelSelectorItem { Id = "Claude Haiku", DisplayName = "Claude Haiku", Description = "Quick answers, small context window.", ContextWindowSize = 32000 },
                new ModelSelectorItem { Id = "Claude Sonnet", DisplayName = "Claude Sonnet", Description = "Good quality at moderate speed.", ContextWindowSize = 128000 },
                new ModelSelectorItem
                {
                    Id = "deep-reasoning", DisplayName = "Deep Reasoning", Description = "Slower, thinks before answering.",
                    ContextWindowSize = 200000, IsReasoningSupported = true,
                },
                new ModelSelectorItem { Id = "Gpt-4o-mini", DisplayName = "Gpt-4o-mini", IsAvailable = false, UnavailableReason = "Retired. Choose another model." },
            };
            selectorModel = Models[1];

            IndicatorUsage = new ContextUsage { ModelName = "Balanced", ContextWindowSize = WindowSize, InputTokens = 38400, CachedInputTokens = 9600, OutputTokens = 6400 };

            // The saved conversations of the Conversation History sample. The manager shows them as they are.
            Conversations = new ConversationHistoryViewModel().Conversations;
            selectedConversation = Conversations.FirstOrDefault();

            AffectedItems = new[] { "invoices/2025-Q1.xlsx", "invoices/2025-Q2.xlsx", "invoices/archive/ (12 files)" };
            AllowedActions = new List<string> { "signIn" };
            CitationMarkdown =
                "Returns are accepted within 30 days. Keep the receipt for 30 days, see the [Receipt guide](https://help.contoso.com/receipts), " +
                "note the [Restocking fees](https://help.contoso.com/fees) and read about [Return shipping](https://fabrikam.com/shipping).";
            CitationSources = new List<CitationItem>
            {
                new CitationItem { Index = 3, Title = "Receipt guide", SiteName = "Contoso Help", Url = "https://help.contoso.com/receipts", Quote = "Keep the receipt for 30 days." },
                new CitationItem { Index = 4, Title = "Restocking fees", SiteName = "Contoso Help", Url = "https://help.contoso.com/fees", Quote = "A restocking fee applies after 14 days." },
                new CitationItem { Index = 5, Title = "Return shipping", SiteName = "Fabrikam", Url = "https://fabrikam.com/shipping", Quote = "Return shipping is free for members." },
            };
            Trace = BuildTrace();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public ObservableCollection<SampleLogEntry> Log { get; }

        public ObservableCollection<ModelSelectorItem> Models { get; }

        public ContextUsage IndicatorUsage { get; }

        public ObservableCollection<AssistConversationItem> Conversations { get; }

        public IReadOnlyList<string> AffectedItems { get; }

        public IList<string> AllowedActions { get; }

        public string CitationMarkdown { get; }

        public IList<CitationItem> CitationSources { get; }

        public AssistAgentTrace Trace { get; }

        private TextMessage activityMessage;
        private bool activityRunning;
        private CancellationTokenSource activityCts;

        /// <summary>The response whose agent activity the AgentActivityView and the AgentPlanDock show. It is replaced for each run.</summary>
        public TextMessage ActivityMessage
        {
            get => activityMessage;
            private set => Set(ref activityMessage, value);
        }

        public bool ActivityRunning
        {
            get => activityRunning;
            private set => Set(ref activityRunning, value);
        }

        public ModelSelectorItem SelectorModel
        {
            get => selectorModel;
            set => Set(ref selectorModel, value);
        }

        public bool PromptBusy
        {
            get => promptBusy;
            set => Set(ref promptBusy, value);
        }

        public AssistConversationItem SelectedConversation
        {
            get => selectedConversation;
            set
            {
                Set(ref selectedConversation, value);
                RaisePropertyChanged(nameof(SelectedConversationTitle));
                RaisePropertyChanged(nameof(SelectedConversationPreview));
            }
        }

        public string SelectedConversationTitle => selectedConversation?.Title ?? "No conversation selected";

        public string SelectedConversationPreview
        {
            get
            {
                var reply = selectedConversation?.AssistItems?.OfType<AIMessage>().FirstOrDefault();
                return reply?.Solution ?? reply?.Text ?? "Select a conversation in the list.";
            }
        }

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        /// <summary>Stops the run in progress. Everything still open ends as stopped or cancelled.</summary>
        public void StopActivity()
        {
            if (activityCts == null)
            {
                return;
            }

            activityCts.Cancel();
            if (activityMessage != null && activityMessage.Status == MessageStatus.Streaming)
            {
                // A stopped response cancels streaming reasoning, pending steps and calls that have not finished.
                activityMessage.Status = MessageStatus.Stopped;
            }
        }

        public void ClearActivity()
        {
            StopActivity();
            ActivityMessage = null;
            AddLog("Agent activity cleared.");
        }

        /// <summary>Plays one scripted run into <see cref="ActivityMessage"/>. The controls draw it and follow every change.</summary>
        public async Task RunActivityAsync(string kind)
        {
            StopActivity();
            var cts = new CancellationTokenSource();
            activityCts = cts;
            var token = cts.Token;

            var message = new TextMessage
            {
                Author = new Author { Name = "Assistant" },
                DateTime = DateTime.Now,
                Text = string.Empty,
                Status = MessageStatus.Streaming,
            };
            ActivityMessage = message;
            ActivityRunning = true;
            AddLog($"Run started: {kind}.");

            try
            {
                switch (kind)
                {
                    case "approval":
                        await ApprovalRunAsync(message, token);
                        break;
                    case "failure":
                        await FailureRunAsync(message, token);
                        break;
                    default:
                        await ResearchRunAsync(message, token);
                        break;
                }

                message.StatusText = null;
                message.Status = MessageStatus.Complete;
                AddLog("Run finished.");
            }
            catch (OperationCanceledException)
            {
                if (message.Status != MessageStatus.Stopped)
                {
                    message.Status = MessageStatus.Stopped;
                }

                AddLog("Run stopped. Open items were cancelled.");
            }
            finally
            {
                if (ReferenceEquals(activityCts, cts))
                {
                    activityCts = null;
                    ActivityRunning = false;
                }

                cts.Dispose();
            }
        }

        private async Task ResearchRunAsync(TextMessage message, CancellationToken token)
        {
            await ThinkAsync(message, token,
                "The user wants to know how solar panels work. ",
                "I should find a reliable source first, ",
                "then read it and write a short summary.");

            message.PlanTitle = "Research solar panels";
            var search = AddStep(message, "search", "Search for sources");
            var read = AddStep(message, "read", "Read the best source");
            var write = AddStep(message, "write", "Write the summary");

            message.StatusText = "Searching the web";
            search.Status = StepStatus.Running;
            await RunToolAsync(message, "web", "web_search", "Search the web", "Research tools", ToolSideEffect.ReadOnly,
                "{\n  \"query\": \"how solar panels work\"\n}", "12 results. Best match: energy.gov.", 1300, token);
            search.Status = StepStatus.Succeeded;
            search.Detail = "12 sources found";

            message.StatusText = "Reading energy.gov";
            read.Status = StepStatus.Running;
            await RunToolAsync(message, "page", "fetch_page", "Read page", "Research tools", ToolSideEffect.ReadOnly,
                "{\n  \"url\": \"https://www.energy.gov/solar\"\n}", "Page read. 2,310 words.", 1200, token);
            read.Status = StepStatus.Succeeded;
            read.Detail = "2,310 words read";

            message.StatusText = "Writing the summary";
            write.Status = StepStatus.Running;
            await Task.Delay(900, token);
            write.Status = StepStatus.Succeeded;
        }

        private async Task ApprovalRunAsync(TextMessage message, CancellationToken token)
        {
            await ThinkAsync(message, token, "The user wants a hotel booked. Booking changes data, so I need approval first.");

            message.PlanTitle = "Book a hotel";
            var find = AddStep(message, "find", "Find a hotel");
            var book = AddStep(message, "book", "Book the hotel");

            message.StatusText = "Searching hotels";
            find.Status = StepStatus.Running;
            await RunToolAsync(message, "search", "search_hotels", "Search hotels", "Travel API", ToolSideEffect.ReadOnly,
                "{\n  \"city\": \"Paris\",\n  \"nights\": 2\n}", "12 hotels found. Best: Hotel Lumiere.", 1200, token);
            find.Status = StepStatus.Succeeded;

            book.Status = StepStatus.Running;
            var call = new ToolCallActivity
            {
                Id = "hotel",
                ToolName = "book_hotel",
                DisplayName = "Book hotel",
                Origin = "Travel API",
                SideEffect = ToolSideEffect.Write,
                Arguments = "{\n  \"hotel\": \"Hotel Lumiere\",\n  \"nights\": 2\n}",
                ApprovalReason = "Booking creates a reservation that can charge your card.",
            };
            message.AgentActivities.Add(call);

            // The tool card answers on its own. The host only watches the status to learn the answer.
            var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            PropertyChangedEventHandler watch = (s, e) =>
            {
                if (e.PropertyName == nameof(ToolCallActivity.Status) && call.Status != ToolCallStatus.AwaitingApproval && call.Status != ToolCallStatus.Pending)
                {
                    answer.TrySetResult(call.Status == ToolCallStatus.Running);
                }
            };
            call.PropertyChanged += watch;
            try
            {
                call.Status = ToolCallStatus.AwaitingApproval;
                message.StatusText = "Waiting for your approval";
                AddLog("Book hotel waits for your answer.");
                bool approved = await answer.Task.WaitAsync(token);
                message.StatusText = approved ? "Booking the hotel" : null;
                if (approved)
                {
                    await Task.Delay(1400, token);
                    call.Result = "Reservation HL-48213 confirmed for 2 nights.";
                    call.Status = ToolCallStatus.Succeeded;
                    book.Status = StepStatus.Succeeded;
                    book.Detail = "HL-48213";
                    AddLog("Approved. The host ran the tool.");
                }
                else
                {
                    book.Status = StepStatus.Skipped;
                    book.Detail = "You denied the request";
                    AddLog("Denied. Nothing ran.");
                }
            }
            finally
            {
                call.PropertyChanged -= watch;
            }
        }

        private async Task FailureRunAsync(TextMessage message, CancellationToken token)
        {
            await ThinkAsync(message, token, "I will connect, run the migration, then report. If a step fails, the later steps must not run.");

            message.PlanTitle = "Migrate the database";
            var connect = AddStep(message, "connect", "Connect to the database");
            var migrate = AddStep(message, "migrate", "Run the migration");
            var report = AddStep(message, "report", "Send the report");

            message.StatusText = "Connecting";
            connect.Status = StepStatus.Running;
            await RunToolAsync(message, "connect", "db_connect", "Connect to database", "Database tools", ToolSideEffect.ReadOnly,
                "{\n  \"host\": \"db-prod-1\"\n}", "Connected to db-prod-1.", 900, token);
            connect.Status = StepStatus.Succeeded;

            message.StatusText = "Running the migration";
            migrate.Status = StepStatus.Running;
            await RunToolAsync(message, "migrate", "run_migration", "Run migration", "Database tools", ToolSideEffect.Write,
                "{\n  \"script\": \"0042_add_email.sql\"\n}", null, 1500, token,
                fail: true, error: "The migration stopped: the column \"email\" already exists.");
            migrate.Status = StepStatus.Failed;
            migrate.Detail = "Column already exists";
            report.Status = StepStatus.Skipped;
            report.Detail = "Skipped because the migration failed";
        }

        private static async Task ThinkAsync(TextMessage message, CancellationToken token, params string[] chunks)
        {
            message.StatusText = "Thinking";
            var thought = new ReasoningActivity { State = ReasoningActivityState.Streaming, IsExpanded = true };
            message.AgentActivities.Add(thought);
            foreach (var chunk in chunks)
            {
                thought.Text += chunk;
                await Task.Delay(550, token);
            }

            // Leaving the Streaming state fixes the duration, so the header reads "Thought for Ns".
            thought.State = ReasoningActivityState.Complete;
            thought.IsExpanded = false;
        }

        private static StepActivity AddStep(TextMessage message, string id, string label)
        {
            var step = new StepActivity { Id = id, Label = label, Status = StepStatus.Pending };
            message.AgentActivities.Add(step);
            return step;
        }

        private static async Task RunToolAsync(
            TextMessage message, string id, string name, string display, string origin, ToolSideEffect effect,
            string arguments, string result, int milliseconds, CancellationToken token,
            bool fail = false, string error = null)
        {
            var call = new ToolCallActivity
            {
                Id = id, ToolName = name, DisplayName = display, Origin = origin, SideEffect = effect, Arguments = arguments,
            };
            message.AgentActivities.Add(call);
            call.Status = ToolCallStatus.Running;
            await Task.Delay(milliseconds, token);
            if (fail)
            {
                call.ErrorMessage = error;
                call.Status = ToolCallStatus.Failed;
            }
            else
            {
                call.Result = result;
                call.Status = ToolCallStatus.Succeeded;
            }
        }

        /// <summary>Sets the fill of the indicator as a share of the context window.</summary>
        public void SetIndicatorPercent(double percent)
        {
            IndicatorUsage.CachedInputTokens = 0;
            IndicatorUsage.OutputTokens = Math.Round(WindowSize * percent / 100d * 0.15);
            IndicatorUsage.InputTokens = Math.Round(WindowSize * percent / 100d * 0.85);
        }

        /// <summary>A run of an agent: a plan, a research sub-agent with three steps, an approval that waits, a failed call and the answer.</summary>
        private static AssistAgentTrace BuildTrace()
        {
            return new AssistAgentTrace
            {
                RunId = "run-4821",
                Title = "Book a hotel in Paris",
                Status = AssistTraceStatus.Succeeded,
                StartedAt = DateTimeOffset.Now.AddMinutes(-2),
                Elapsed = TimeSpan.FromSeconds(6.4),
                InputTokens = 4210,
                OutputTokens = 960,
                Cost = 0.0184m,
                IsCostEstimated = true,
                CurrencyCode = "USD",
                Spans = new List<AssistTraceSpan>
                {
                    new AssistTraceSpan
                    {
                        Id = "run", Kind = AssistTraceSpanKind.Agent, Name = "Travel agent", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(6.4),
                    },
                    new AssistTraceSpan
                    {
                        Id = "plan", ParentId = "run", Kind = AssistTraceSpanKind.ModelCall, Name = "Plan the trip",
                        Model = "balanced", Provider = "Sample", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.Zero, Duration = TimeSpan.FromSeconds(1.1), InputTokens = 820, OutputTokens = 140, Cost = 0.0021m,
                        InputPreview = "Book a hotel in Paris for two nights.", OutputPreview = "1. Find hotels. 2. Ask for approval. 3. Book.",
                    },
                    new AssistTraceSpan
                    {
                        Id = "research", ParentId = "run", Kind = AssistTraceSpanKind.SubAgent, Name = "Research agent", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.FromSeconds(1.1), Duration = TimeSpan.FromSeconds(3.3),
                    },
                    new AssistTraceSpan
                    {
                        Id = "search", ParentId = "research", Kind = AssistTraceSpanKind.ToolCall, Name = "search_hotels", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.FromSeconds(1.2), Duration = TimeSpan.FromSeconds(1.4),
                        InputPreview = "{ \"city\": \"Paris\", \"nights\": 2 }", OutputPreview = "12 hotels found.",
                    },
                    new AssistTraceSpan
                    {
                        Id = "read", ParentId = "research", Kind = AssistTraceSpanKind.Retrieval, Name = "Read reviews", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.FromSeconds(2.7), Duration = TimeSpan.FromSeconds(0.9), OutputPreview = "48 reviews read.",
                    },
                    new AssistTraceSpan
                    {
                        Id = "summarize", ParentId = "research", Kind = AssistTraceSpanKind.ModelCall, Name = "Summarize options",
                        Model = "fast-mini", Provider = "Sample", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.FromSeconds(3.6), Duration = TimeSpan.FromSeconds(0.8), InputTokens = 2100, OutputTokens = 410, Cost = 0.0048m,
                    },
                    new AssistTraceSpan
                    {
                        Id = "approve", ParentId = "run", Kind = AssistTraceSpanKind.ApprovalWait, Name = "Approve book_hotel", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.FromSeconds(4.4), Duration = TimeSpan.FromSeconds(0.9),
                    },
                    new AssistTraceSpan
                    {
                        Id = "book", ParentId = "run", Kind = AssistTraceSpanKind.ToolCall, Name = "book_hotel", Status = AssistTraceStatus.Failed,
                        Start = TimeSpan.FromSeconds(5.3), Duration = TimeSpan.FromSeconds(0.6), ErrorCategory = "Timeout",
                        InputPreview = "{ \"hotel\": \"Hotel Lumiere\", \"nights\": 2 }", ErrorPreview = "The booking service did not respond.",
                    },
                    new AssistTraceSpan
                    {
                        Id = "answer", ParentId = "run", Kind = AssistTraceSpanKind.ModelCall, Name = "Write the answer",
                        Model = "balanced", Provider = "Sample", Status = AssistTraceStatus.Succeeded,
                        Start = TimeSpan.FromSeconds(5.9), Duration = TimeSpan.FromSeconds(0.5), InputTokens = 1290, OutputTokens = 410, Cost = 0.0115m,
                    },
                },
            };
        }

        private void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (!EqualityComparer<T>.Default.Equals(field, value))
            {
                field = value;
                RaisePropertyChanged(name);
            }
        }

        private void RaisePropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

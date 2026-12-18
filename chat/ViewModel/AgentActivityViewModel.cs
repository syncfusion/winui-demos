using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Syncfusion.DemosCommon.WinUI;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>A prompt that makes the assistant show a run of activity: reasoning, plan steps, tool calls, actions and checkpoints.</summary>
    public sealed class AgentScenario
    {
        /// <summary>The button text.</summary>
        public string Title { get; set; }

        /// <summary>One line that says what the scenario shows.</summary>
        public string Description { get; set; }

        /// <summary>The prompt the sample sends for this scenario.</summary>
        public string Prompt { get; set; }

        internal Func<TextMessage, CancellationToken, Task> Run { get; set; }
    }

    /// <summary>
    /// Lets read-only calls run without asking. The agent mode gate of the control runs first, so a mode that does not
    /// allow a tool still denies it. Calls that change data keep asking.
    /// </summary>
    internal sealed class ReadOnlyAllowedPolicy : IToolPermissionPolicy
    {
        public ToolPermission Evaluate(ToolCallActivity call, AssistAgentMode mode)
        {
            return call.SideEffect == ToolSideEffect.ReadOnly ? ToolPermission.Allow : ToolPermission.Ask;
        }
    }

    /// <summary>
    /// View model for the Agent Activity sample. It fills <see cref="TextMessage.AgentActivities"/>, the plan and the status line
    /// of a response while a scripted run goes on, and waits when the control asks the user to decide. No AI service is used.
    /// </summary>
    internal sealed class AgentActivityViewModel : SampleChatBase
    {
        private const string FallbackText =
            "No AI service is connected, so only the built-in scenarios run. Connect one to plan the run for any prompt. " +
            "Pick an agent in the composer footer (Agent, Ask, Plan or Researcher), then type or select one of these prompts: " +
            "You can also type one of these prompts: " +
            "\"Research how solar panels work.\", \"Prepare the release checklist.\", \"Migrate the customer database.\" " +
            "or \"Open the sales report for me.\"";

        private readonly Dictionary<object, TaskCompletionSource<bool>> waiting = new Dictionary<object, TaskCompletionSource<bool>>();
        private CancellationTokenSource cancellation;
        private int insertAt = -1;
        private TextMessage activeResponse;
        private bool isRunning;
        private string phaseText = "Idle";
        private string lastReason;
        private AgentActionCause lastCause;
        private AssistAgentMode selectedMode;
        private IReadOnlyList<DiagnosticsRow> lastRun = new List<DiagnosticsRow> { new DiagnosticsRow("No run yet", "-") };

        /// <summary>
        /// Gets the prompt suggestions displayed when the conversation is empty.
        /// </summary>
        public ObservableCollection<string> PromptSuggestions { get; } = new ObservableCollection<string>();

        public AgentActivityViewModel()
        {
            Log = new ObservableCollection<SampleLogEntry>();

            // Agent, Ask and Plan are the built-in modes. The Researcher is a custom agent that may use two tools only.
            AgentModes = new ObservableCollection<AssistAgentMode>(AssistAgentMode.CreateBuiltInModes());
            AgentModes.Add(new AssistAgentMode
            {
                Id = "researcher",
                DisplayName = "Researcher",
                Description = "Searches the web and reads pages. It may use web_search and fetch_page only.",
                IconGlyph = "\uE721",
                IsBuiltIn = false,
                Instructions = "Search the web and summarise what you find.",
                AllowedTools = new[] { "web_search", "fetch_page" },
            });
            selectedMode = AgentModes[0];

            Scenarios = new ObservableCollection<AgentScenario>
            {
                new AgentScenario
                {
                    Title = "Research with reasoning and steps",
                    Description = "Reasoning streams, three plan steps run in order, and a search tool runs inside a step.",
                    Prompt = "Research how solar panels work.",
                    Run = ResearchAsync,
                },
                new AgentScenario
                {
                    Title = "Plan that needs approval",
                    Description = "The plan card asks you to approve, edit or reject before any step starts.",
                    Prompt = "Prepare the release checklist.",
                    Run = PlanApprovalAsync,
                },
                new AgentScenario
                {
                    Title = "A step fails",
                    Description = "A tool fails inside a step. The step shows Failed and the next step is skipped.",
                    Prompt = "Migrate the customer database.",
                    Run = FailingStepAsync,
                },
                new AgentScenario
                {
                    Title = "Action and checkpoints",
                    Description = "The agent asks to open a page in the app, and marks checkpoints you can restore.",
                    Prompt = "Open the sales report for me.",
                    Run = ActionAndCheckpointAsync,
                },
            };

            foreach (var scenario in Scenarios)
            {
                PromptSuggestions.Add(scenario.Prompt);
            }
        }

        public ObservableCollection<AgentScenario> Scenarios { get; }

        public ObservableCollection<AssistAgentMode> AgentModes { get; }

        public AssistAgentMode SelectedMode
        {
            get => selectedMode;
            set => Set(ref selectedMode, value);
        }

        public ObservableCollection<SampleLogEntry> Log { get; }

        public bool IsRunning
        {
            get => isRunning;
            private set => Set(ref isRunning, value);
        }

        public string PhaseText
        {
            get => phaseText;
            private set => Set(ref phaseText, value);
        }

        public IReadOnlyList<DiagnosticsRow> LastRun
        {
            get => lastRun;
            private set => Set(ref lastRun, value);
        }

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        /// <summary>Called before and after the selected agent changes. A change during a run is refused.</summary>
        public void OnAgentStateChanged(AgentStateChangedEventArgs e)
        {
            if (e.Phase == AgentStatePhase.Changing)
            {
                if (IsRunning)
                {
                    e.Cancel = true;
                    AddLog($"Switch to {e.NewMode?.DisplayName} refused: a run is in progress.");
                }

                return;
            }

            AddLog($"Agent changed to {e.NewMode?.DisplayName} ({e.Cause}). Kind: {e.NewMode?.Kind}.");
        }

        public void OnOrchestrationStateChanged(OrchestrationStateChangedEventArgs e)
        {
            PhaseText = e.NewPhase + (e.PendingCount > 0 ? $" ({e.PendingCount} waiting)" : string.Empty);
            AddLog($"Run phase: {e.OldPhase} to {e.NewPhase}, {e.PendingCount} waiting.");
        }

        public void OnExecutionCompleted(ExecutionCompletedEventArgs e)
        {
            var steps = e.Message.AgentActivities.OfType<StepActivity>().ToList();
            LastRun = new List<DiagnosticsRow>
            {
                new DiagnosticsRow("Agent", e.Mode?.DisplayName ?? "None"),
                new DiagnosticsRow("Outcome", e.Outcome.ToString()),
                new DiagnosticsRow("Duration", $"{e.Duration.TotalSeconds:0.0} s"),
                new DiagnosticsRow("Tool calls", e.ToolCalls.ToString()),
                new DiagnosticsRow("Steps done", $"{steps.Count(s => s.Status == StepStatus.Succeeded)} of {steps.Count}"),
                new DiagnosticsRow("Steps failed", steps.Count(s => s.Status == StepStatus.Failed).ToString()),
                new DiagnosticsRow("Steps skipped or cancelled", steps.Count(s => s.Status == StepStatus.Skipped || s.Status == StepStatus.Cancelled).ToString()),
            };
            AddLog($"Run ended: {e.Outcome} after {e.Duration.TotalSeconds:0.0} s, {e.ToolCalls} tool call(s).");
        }

        public void OnActionRequested(ActionRequestedEventArgs e)
        {
            AddLog($"Waiting for you: {e.Kind}{(e.ActivityId != null ? " (" + e.ActivityId + ")" : string.Empty)}.");
        }

        public void OnToolExecutionChanged(ToolExecutionChangedEventArgs e)
        {
            string blocked = e.NewStatus == ToolCallStatus.Denied && e.PolicyReason != null
                ? $" (blocked by the agent: {e.PolicyReason})"
                : string.Empty;
            AddLog($"{e.Tool.DisplayName}: {e.OldStatus} to {e.NewStatus}{blocked}.");
        }

        /// <summary>Called when the user answers a plan or an action, or asks to restore a checkpoint. It wakes the run that waits.</summary>
        public void OnActionResolved(ActionResolvedEventArgs e)
        {
            string answer = e.Kind == AgentActionKind.CheckpointRestore ? "restore" : e.Approved ? "approved" : "rejected";
            string edited = e.EditedSteps != null ? " (steps edited)" : string.Empty;
            string reason = string.IsNullOrEmpty(e.Reason) ? string.Empty : $" Reason: {e.Reason}";
            AddLog($"{e.Kind}: {answer}{edited}, by {e.Cause}.{reason}");

            if (e.Kind == AgentActionKind.CheckpointRestore && e.Activity is CheckpointActivity checkpoint)
            {
                _ = RestoreCheckpointAsync(checkpoint);
                return;
            }

            lastReason = e.Reason;
            lastCause = e.Cause;
            object key = e.Kind == AgentActionKind.PlanApproval ? e.Message : e.Activity;
            if (key != null && waiting.TryGetValue(key, out var pending))
            {
                pending.TrySetResult(e.Approved);
            }
        }

        public void StopCurrent()
        {
            cancellation?.Cancel();
            if (activeResponse != null)
            {
                // Stopping a response cancels streaming reasoning, pending steps, open tool calls, actions and a proposed plan.
                activeResponse.Status = MessageStatus.Stopped;
                AddLog("Run stopped. Everything still open is cancelled.");
            }
        }

        /// <summary>Runs the built-in or AI answer of the reply's question again, in the place of the old reply.</summary>
        public async Task RegenerateAsync(object reply)
        {
            int index = Chats.IndexOf(reply);
            if (IsRunning || index < 1 || Chats[index - 1] is not TextMessage question)
            {
                return;
            }

            // The indicator is on from before the old reply goes until the new one is in place, like the other samples.
            ShowTypingIndicator = true;
            try
            {
                Chats.RemoveAt(index);
                insertAt = index;
                await ReplyAsync(question.Text);
            }
            finally
            {
                insertAt = -1;
                ShowTypingIndicator = false;
            }
        }

        public async Task ReplyAsync(string prompt)
        {
            if (AISettings.IsCredentialValid)
            {
                // The service plans the run for any prompt. The tools stay simulated.
                await RunAsync(new AgentScenario { Prompt = prompt, Run = (response, token) => RunPlannedAsync(prompt, response, token) });
                return;
            }

            var scenario = Scenarios.FirstOrDefault(s => string.Equals(s.Prompt, prompt, StringComparison.OrdinalIgnoreCase));
            if (scenario != null)
            {
                await RunAsync(scenario);
                return;
            }

            ShowTypingIndicator = true;
            try
            {
                await Task.Delay(500);
            }
            finally
            {
                ShowTypingIndicator = false;
            }

            var fallback = new TextMessage { Author = Bot, DateTime = DateTime.Now, Text = FallbackText };
            if (insertAt >= 0 && insertAt <= Chats.Count)
            {
                Chats.Insert(insertAt, fallback);
            }
            else
            {
                Chats.Add(fallback);
            }
        }

        /// <summary>The control that shows the reply. Streaming the run through it keeps the send button in step with the run.</summary>
        public SfAIAssistView Chat { get; set; }

        /// <summary>Runs the work as the reply stream of the control, so the send button shows Stop until it ends.</summary>
        private async Task RunAsStreamAsync(TextMessage response, Func<Task> work, CancellationToken token)
        {
            if (Chat == null)
            {
                await work();
                return;
            }

            await Chat.StreamResponseAsync(response, WorkChunks(work), token);
        }

        private static async IAsyncEnumerable<AIResponseChunk> WorkChunks(Func<Task> work)
        {
            await work();
            yield break;
        }

        public async Task RunAsync(AgentScenario scenario)
        {
            IsRunning = true;
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;

            var response = new TextMessage
            {
                Author = Bot,
                DateTime = DateTime.Now,
                Text = string.Empty,
                Status = MessageStatus.Streaming,
                IsStreamingEnabled = true,
            };
            activeResponse = response;
            if (insertAt >= 0 && insertAt <= Chats.Count)
            {
                Chats.Insert(insertAt, response);
            }
            else
            {
                Chats.Add(response);
            }

            try
            {
                await RunAsStreamAsync(response, () => scenario.Run(response, token), token);
                response.Status = MessageStatus.Complete;
            }
            catch (OperationCanceledException)
            {
                if (response.Status != MessageStatus.Stopped)
                {
                    response.Status = MessageStatus.Stopped;
                }
            }
            finally
            {
                response.StatusText = null;
                activeResponse = null;
                cancellation.Dispose();
                cancellation = null;
                IsRunning = false;
            }
        }

        private const string PlanRules =
            "You plan the activity of an assistant demo. The tools are simulated, so invent plausible results.\n" +
            "Reply with one JSON object and nothing else (no code fence):\n" +
            "{\"Reasoning\": \"2 or 3 sentences about how you will approach the request\", \"PlanTitle\": \"Short title\", " +
            "\"Steps\": [{\"Label\": \"Short imperative step\", \"Detail\": \"One-line outcome of the step\", " +
            "\"ToolName\": \"snake_case_read_only_tool or null\", \"DisplayName\": \"Tool title or null\", \"Origin\": \"Tool source or null\", " +
            "\"Arguments\": {\"key\": \"value\"}, \"Result\": \"One-line tool result or null\"}], " +
            "\"Answer\": \"Short markdown answer that summarises the outcome\"}\n" +
            "Rules: 3 to 5 steps. Give at most two steps a tool. Tools must be read-only lookups (for example web_search, fetch_page, list_files). " +
            "Do not use JSON escapes other than \\n and \\\".";

        private sealed class AgentPlanDto
        {
            public string Reasoning { get; set; }

            public string PlanTitle { get; set; }

            public List<AgentStepDto> Steps { get; set; }

            public string Answer { get; set; }
        }

        private sealed class AgentStepDto
        {
            public string Label { get; set; }

            public string Detail { get; set; }

            public string ToolName { get; set; }

            public string DisplayName { get; set; }

            public string Origin { get; set; }

            public JToken Arguments { get; set; }

            public string Result { get; set; }
        }

        /// <summary>Raises the properties that depend on the AI connection. Call it when the page opens.</summary>
        public void RefreshConnection()
        {
            AddLog(AISettings.IsCredentialValid
                ? "An AI service is connected. It plans the run for any prompt. The tools are still simulated."
                : "No AI service is connected. The suggested prompts run built-in scenarios.");
        }

        private async Task RunPlannedAsync(string prompt, TextMessage response, CancellationToken token)
        {
            response.StatusText = "Thinking";
            AgentPlanDto plan = null;
            try
            {
                var messages = new List<Microsoft.Extensions.AI.ChatMessage>
                {
                    new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.System, PlanRules),
                    new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, prompt),
                };
                var completion = await AISettings.ClientAI.CompleteAsync(messages, cancellationToken: token);
                plan = JsonConvert.DeserializeObject<AgentPlanDto>(StripOuterFence(completion.ToString()));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                AddLog("The AI call failed (" + ex.GetType().Name + "). Using the built-in content.");
            }

            var steps = plan?.Steps?.Where(s => !string.IsNullOrWhiteSpace(s?.Label)).Take(6).ToList();
            if (steps == null || steps.Count == 0)
            {
                // A failed call must not leave the chat empty: run the matching built-in scenario, or say what is missing.
                var builtIn = Scenarios.FirstOrDefault(s => string.Equals(s.Prompt, prompt, StringComparison.OrdinalIgnoreCase));
                if (builtIn != null)
                {
                    await builtIn.Run(response, token);
                    return;
                }

                response.StatusText = null;
                await StreamTextAsync(response, "The AI service did not return a usable plan, and this prompt has no built-in scenario. Try again.", token);
                return;
            }

            AddLog("Run planned by the AI service.");
            if (!string.IsNullOrWhiteSpace(plan.Reasoning))
            {
                var thought = new ReasoningActivity { State = ReasoningActivityState.Streaming, IsExpanded = true };
                response.AgentActivities.Add(thought);
                await StreamReasoningAsync(thought, plan.Reasoning, token);
                thought.State = ReasoningActivityState.Complete;
                thought.IsExpanded = false;
            }

            response.PlanTitle = string.IsNullOrWhiteSpace(plan.PlanTitle) ? prompt : plan.PlanTitle;
            for (int i = 0; i < steps.Count; i++)
            {
                AddStep(response, "s" + i, steps[i].Label.Trim());
            }

            if (!await ConfirmPlanAsync(response, token))
            {
                return;
            }

            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                response.UpdateStep("s" + i, StepStatus.Running);
                response.StatusText = step.Label;
                if (!string.IsNullOrWhiteSpace(step.ToolName))
                {
                    string arguments = step.Arguments == null || step.Arguments.Type == JTokenType.Null ? "{ }" : step.Arguments.ToString(Formatting.Indented);
                    if (!await RunToolAsync(response, "t" + i, step.ToolName.Trim(), string.IsNullOrWhiteSpace(step.DisplayName) ? step.ToolName.Trim() : step.DisplayName.Trim(),
                        string.IsNullOrWhiteSpace(step.Origin) ? "Tools" : step.Origin.Trim(), arguments, step.Result, 1200, token))
                    {
                        await FinishDeniedAsync(response, step.ToolName.Trim(), token);
                        return;
                    }
                }
                else
                {
                    await Task.Delay(1000, token);
                }

                response.UpdateStep("s" + i, StepStatus.Succeeded, string.IsNullOrWhiteSpace(step.Detail) ? null : step.Detail.Trim());
            }

            response.StatusText = "Writing the answer";
            await StreamTextAsync(response, string.IsNullOrWhiteSpace(plan.Answer) ? "Done." : plan.Answer, token);
        }

        // Removes a code fence around the whole reply, which some models add despite the rules.
        private static string StripOuterFence(string text)
        {
            text = (text ?? string.Empty).Trim();
            if (!text.StartsWith("```", StringComparison.Ordinal))
            {
                return text;
            }

            int firstLineEnd = text.IndexOf('\n');
            text = firstLineEnd < 0 ? string.Empty : text.Substring(firstLineEnd + 1).TrimEnd();
            return text.EndsWith("```", StringComparison.Ordinal) ? text.Substring(0, text.Length - 3).Trim() : text;
        }

        private async Task ResearchAsync(TextMessage response, CancellationToken token)
        {
            response.StatusText = "Thinking";
            var thought = new ReasoningActivity { State = ReasoningActivityState.Streaming, IsExpanded = true };
            response.AgentActivities.Add(thought);
            await StreamReasoningAsync(
                thought,
                "The user wants to know how solar panels work. I should find a reliable source first, read it, " +
                "and then write a short summary in plain words. Three steps are enough.",
                token);
            thought.State = ReasoningActivityState.Complete;
            thought.IsExpanded = false;

            response.PlanTitle = "Research report";
            AddStep(response, "search", "Search for sources");
            AddStep(response, "read", "Read the best result");
            AddStep(response, "write", "Write the summary");

            if (!await ConfirmPlanAsync(response, token))
            {
                return;
            }

            response.UpdateStep("search", StepStatus.Running);
            response.StatusText = "Searching the web";
            if (!await RunToolAsync(response, "web", "web_search", "Search the web", "Research tools",
                "{\n  \"query\": \"how solar panels work\"\n}", "12 results. Best match: energy.gov, Solar Photovoltaic Technology Basics.", 1500, token))
            {
                await FinishDeniedAsync(response, "web_search", token);
                return;
            }

            response.UpdateStep("search", StepStatus.Succeeded, "12 sources found");

            response.UpdateStep("read", StepStatus.Running);
            response.StatusText = "Reading energy.gov";
            if (!await RunToolAsync(response, "page", "fetch_page", "Read page", "Research tools",
                "{\n  \"url\": \"https://www.energy.gov/solar\"\n}", "Page read. 2,310 words.", 1300, token))
            {
                await FinishDeniedAsync(response, "fetch_page", token);
                return;
            }

            response.UpdateStep("read", StepStatus.Succeeded, "2,310 words read");

            response.UpdateStep("write", StepStatus.Running, "Writing");
            response.StatusText = "Writing the summary";
            await StreamTextAsync(
                response,
                "A solar panel is a set of **photovoltaic cells**. When sunlight hits a cell, it knocks electrons loose inside the silicon. " +
                "The cell's electric field pushes those electrons in one direction, and that flow is **direct current**. " +
                "An inverter then turns it into the alternating current that your home uses.",
                token);
            response.UpdateStep("write", StepStatus.Succeeded);
        }

        private async Task PlanApprovalAsync(TextMessage response, CancellationToken token)
        {
            response.StatusText = "Planning";
            var thought = new ReasoningActivity { State = ReasoningActivityState.Streaming, IsExpanded = true };
            response.AgentActivities.Add(thought);
            await StreamReasoningAsync(
                thought,
                "A release touches the repository, so I should show the plan first and let the user decide before I change anything.",
                token);
            thought.State = ReasoningActivityState.Complete;
            thought.IsExpanded = false;

            response.PlanTitle = "Release checklist";
            AddStep(response, "branch", "Create the release branch");
            AddStep(response, "version", "Update the version number");
            AddStep(response, "tests", "Run the test suite");
            AddStep(response, "notes", "Draft the release notes");

            // Register the wait before the plan is proposed, so an immediate answer is not missed.
            var wait = BeginWait(response, token);
            response.PlanState = PlanState.Proposed;
            response.StatusText = "Waiting for your approval of the plan";
            bool approved = await EndWaitAsync(response, wait);
            response.StatusText = null;

            var steps = response.AgentActivities.OfType<StepActivity>().ToList();
            if (!approved)
            {
                foreach (var step in steps)
                {
                    response.UpdateStep(step.Id, StepStatus.Skipped, "Not started because the plan was rejected");
                }

                string why = string.IsNullOrWhiteSpace(lastReason) ? string.Empty : $" You said: \"{lastReason}\".";
                await StreamTextAsync(response, "I did not start. You rejected the plan." + why + " Tell me what to change and I will propose a new one.", token);
                return;
            }

            string[] details = { "Branch release/2.4 created", "Version set to 2.4.0", "184 tests passed", "Notes drafted from 23 commits" };
            for (int i = 0; i < steps.Count; i++)
            {
                response.StatusText = steps[i].Label;
                response.UpdateStep(steps[i].Id, StepStatus.Running);
                await Task.Delay(1100, token);
                response.UpdateStep(steps[i].Id, StepStatus.Succeeded, i < details.Length ? details[i] : null);
            }

            await StreamTextAsync(response, "The release checklist is done. The branch is ready, the tests pass and the **release notes** are drafted.", token);
        }

        private async Task FailingStepAsync(TextMessage response, CancellationToken token)
        {
            response.StatusText = "Planning the migration";
            response.PlanTitle = "Database migration";
            AddStep(response, "connect", "Connect to the database");
            AddStep(response, "migrate", "Run the migration");
            AddStep(response, "verify", "Verify the data");

            if (!await ConfirmPlanAsync(response, token))
            {
                return;
            }

            response.UpdateStep("connect", StepStatus.Running);
            response.StatusText = "Connecting";
            if (!await RunToolAsync(response, "connect", "db_connect", "Connect to database", "Database tools",
                "{\n  \"host\": \"db-prod-1\"\n}", "Connected to db-prod-1.", 900, token))
            {
                await FinishDeniedAsync(response, "db_connect", token);
                return;
            }

            response.UpdateStep("connect", StepStatus.Succeeded, "Connected");

            response.UpdateStep("migrate", StepStatus.Running);
            response.StatusText = "Running the migration";
            if (!await RunToolAsync(response, "migrate", "run_migration", "Run migration", "Database tools",
                "{\n  \"script\": \"0042_add_email.sql\"\n}", null, 1500, token,
                fail: true, errorMessage: "The migration stopped: the column \"email\" already exists."))
            {
                await FinishDeniedAsync(response, "run_migration", token);
                return;
            }

            response.UpdateStep("migrate", StepStatus.Failed, "Column \"email\" already exists");
            response.UpdateStep("verify", StepStatus.Skipped, "Skipped because the migration failed");

            await StreamTextAsync(
                response,
                "The migration did **not** finish. Step 2 failed because the column `email` already exists, so I skipped the verification. " +
                "No data was changed. Remove the duplicate column or edit the script, then ask me to run it again.",
                token);
        }

        private async Task ActionAndCheckpointAsync(TextMessage response, CancellationToken token)
        {
            response.StatusText = "Preparing the report";
            response.PlanTitle = "Show the sales report";
            AddStep(response, "prepare", "Prepare the report");
            AddStep(response, "open", "Open the report page");

            if (!await ConfirmPlanAsync(response, token))
            {
                return;
            }

            response.AgentActivities.Add(new CheckpointActivity { Id = "before", Name = "Before changes" });
            response.UpdateStep("prepare", StepStatus.Running);
            await Task.Delay(1200, token);
            response.UpdateStep("prepare", StepStatus.Succeeded, "Report prepared");

            response.UpdateStep("open", StepStatus.Running);
            var action = new ActionActivity
            {
                Id = "open_page",
                Title = "open_page",
                Description = "Open the sales report in the app.",
                Target = "app://reports/sales",
            };
            var wait = BeginWait(action, token);
            response.AgentActivities.Add(action);
            response.StatusText = "Waiting for you to allow the action";
            bool allowed = await EndWaitAsync(action, wait);
            response.StatusText = null;

            if (!allowed)
            {
                bool byAgent = lastCause == AgentActionCause.Policy;
                response.UpdateStep("open", StepStatus.Skipped, byAgent ? "Not allowed by the agent" : "You denied the action");
                await StreamTextAsync(
                    response,
                    byAgent
                        ? $"I prepared the report but did not open it. The **{selectedMode?.DisplayName}** agent does not allow actions in the app. Switch to **Agent** to let me open it."
                        : "I prepared the report but did not open it, because you denied the action.",
                    token);
                return;
            }

            // The control only relays the answer. The app performs the action; this sample only logs it.
            AddLog("The app would now open app://reports/sales.");
            response.UpdateStep("open", StepStatus.Succeeded, "Page opened");
            response.AgentActivities.Add(new CheckpointActivity { Id = "after", Name = "After opening the report" });
            await StreamTextAsync(
                response,
                "I opened the **sales report**. I also saved two checkpoints. Select **Restore** on one of them to go back to that point.",
                token);
        }

        private async Task RestoreCheckpointAsync(CheckpointActivity checkpoint)
        {
            try
            {
                // The control sets Restoring. The app does the work, then reports Restored.
                await Task.Delay(1200);
                checkpoint.State = CheckpointState.Restored;
                AddLog($"Checkpoint \"{checkpoint.Name}\" restored.");
            }
            catch (Exception ex)
            {
                checkpoint.State = CheckpointState.Available;
                AddLog("Restore failed: " + ex.Message);
            }
        }

        private static void AddStep(TextMessage response, string id, string label)
        {
            response.AgentActivities.Add(new StepActivity { Id = id, Label = label, Status = StepStatus.Pending });
        }

        /// <summary>
        /// Runs a scripted tool. The call always passes through AwaitingApproval, so the selected agent's rules and the permission
        /// policy decide: the control answers at once for a tool the agent allows, and denies a tool it does not allow.
        /// </summary>
        /// <returns>True when the tool ran. False when the agent denied it.</returns>
        private static async Task<bool> RunToolAsync(
            TextMessage response, string id, string toolName, string displayName, string origin,
            string arguments, string result, int milliseconds, CancellationToken token,
            bool fail = false, string errorMessage = null)
        {
            var call = new ToolCallActivity
            {
                Id = id,
                ToolName = toolName,
                DisplayName = displayName,
                Origin = origin,
                SideEffect = ToolSideEffect.ReadOnly,
                Arguments = arguments,
            };
            response.AgentActivities.Add(call);
            call.Status = ToolCallStatus.AwaitingApproval;
            if (call.Status != ToolCallStatus.Running)
            {
                return false;
            }

            await Task.Delay(milliseconds, token);
            if (call.Status != ToolCallStatus.Running)
            {
                return true;
            }

            if (fail)
            {
                call.ErrorMessage = errorMessage;
                call.Status = ToolCallStatus.Failed;
            }
            else
            {
                call.Result = result;
                call.Status = ToolCallStatus.Succeeded;
            }

            return true;
        }

        // Plan mode shows the plan for approval before any step starts. Other modes start at once.
        private async Task<bool> ConfirmPlanAsync(TextMessage response, CancellationToken token)
        {
            if (selectedMode?.Kind != AgentModeKind.Plan)
            {
                return true;
            }

            var wait = BeginWait(response, token);
            response.PlanState = PlanState.Proposed;
            response.StatusText = "Plan mode: waiting for your approval of the plan";
            bool approved = await EndWaitAsync(response, wait);
            response.StatusText = null;
            if (approved)
            {
                return true;
            }

            foreach (var step in response.AgentActivities.OfType<StepActivity>().ToList())
            {
                response.UpdateStep(step.Id, StepStatus.Skipped, "Not started because the plan was rejected");
            }

            string why = string.IsNullOrWhiteSpace(lastReason) ? string.Empty : $" You said: \"{lastReason}\".";
            await StreamTextAsync(response, "I did not start. You rejected the plan." + why, token);
            return false;
        }

        // A tool was denied because the selected agent does not allow it: skip what is left and say why.
        private async Task FinishDeniedAsync(TextMessage response, string toolName, CancellationToken token)
        {
            foreach (var step in response.AgentActivities.OfType<StepActivity>()
                         .Where(s => s.Status == StepStatus.Running || s.Status == StepStatus.Pending).ToList())
            {
                response.UpdateStep(step.Id, StepStatus.Skipped, "Not allowed by the agent");
            }

            string agent = selectedMode?.DisplayName ?? "selected";
            string reason = selectedMode?.Kind == AgentModeKind.Ask
                ? "Ask only answers questions and never uses tools."
                : $"It may use only: {string.Join(", ", selectedMode?.AllowedTools ?? Array.Empty<string>())}.";
            await StreamTextAsync(
                response,
                $"I could not finish. The **{agent}** agent does not allow the `{toolName}` tool. {reason} Switch to **Agent** and ask again.",
                token);
        }

        private static async Task StreamReasoningAsync(ReasoningActivity thought, string text, CancellationToken token)
        {
            foreach (var chunk in Chunks(text))
            {
                thought.Text += chunk;
                await Task.Delay(70, token);
            }
        }

        private static async Task StreamTextAsync(TextMessage response, string text, CancellationToken token)
        {
            foreach (var chunk in Chunks(text))
            {
                response.Text += chunk;
                await Task.Delay(45, token);
            }
        }

        // Splits text into small pieces that keep their trailing spaces, so streaming looks like a model writing.
        private static IEnumerable<string> Chunks(string text)
        {
            var words = text.Split(' ');
            for (int i = 0; i < words.Length; i += 3)
            {
                yield return string.Join(" ", words.Skip(i).Take(3)) + (i + 3 < words.Length ? " " : string.Empty);
            }
        }

        private TaskCompletionSource<bool> BeginWait(object key, CancellationToken token)
        {
            var wait = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            waiting[key] = wait;
            token.Register(() => wait.TrySetCanceled());
            return wait;
        }

        private async Task<bool> EndWaitAsync(object key, TaskCompletionSource<bool> wait)
        {
            try
            {
                return await wait.Task;
            }
            finally
            {
                waiting.Remove(key);
            }
        }
    }
}

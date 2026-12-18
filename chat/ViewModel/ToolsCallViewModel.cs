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
    /// <summary>One scripted tool the sample runs. The control only shows the call, so the sample plays the part of the tool runner.</summary>
    internal sealed class ToolSpec
    {
        public string Id { get; set; }

        public string ToolName { get; set; }

        public string DisplayName { get; set; }

        public string Description { get; set; }

        public string Origin { get; set; }

        public ToolSideEffect SideEffect { get; set; }

        public string Arguments { get; set; }

        public bool NeedsApproval { get; set; }

        public string ApprovalReason { get; set; }

        public int RunMilliseconds { get; set; } = 1000;

        public bool Fails { get; set; }

        public string Result { get; set; }

        public string ErrorMessage { get; set; }
    }

    /// <summary>A prompt that makes the assistant call tools. Tools in one stage run together; stages run one after another.</summary>
    public sealed class ToolScenario
    {
        /// <summary>The button text.</summary>
        public string Title { get; set; }

        /// <summary>One line that says what the scenario shows.</summary>
        public string Description { get; set; }

        /// <summary>The prompt the sample sends for this scenario.</summary>
        public string Prompt { get; set; }

        internal IReadOnlyList<IReadOnlyList<ToolSpec>> Stages { get; set; }

        internal string CompleteText { get; set; }

        internal string DeniedText { get; set; }

        internal string FailedText { get; set; }
    }

    /// <summary>
    /// View model for the Tools Call sample. It adds <see cref="ToolCallActivity"/> items to a response, waits for the
    /// user's answer when a call needs approval, then plays the tool and reports the outcome. No AI service is used.
    /// </summary>
    internal sealed class ToolsCallViewModel : SampleChatBase
    {
        private const string FallbackText =
            "No AI service is connected, so only the built-in scenarios run. Connect one to plan tool calls for any prompt. " +
            "You can type or select one of these prompts: " +
            "\"Plan a weekend trip to Paris for me.\", \"Delete the old build folder to free up space.\", " +
            "\"Check the weather, events and restaurants for Saturday.\", \"Set up the new project workspace.\", " +
            "\"Send the weekly sales report to my team.\" or \"Book a table for two on Friday and add it to my calendar.\"";

        private readonly Dictionary<ToolCallActivity, TaskCompletionSource<bool>> waiting =
            new Dictionary<ToolCallActivity, TaskCompletionSource<bool>>();

        private CancellationTokenSource cancellation;
        private int insertAt = -1;
        private CancellationTokenSource planCancellation;
        private TextMessage activeResponse;

        private const string PlanRules =
            "You plan tool calls for an assistant demo. The tools are simulated, so invent plausible ones for the request.\n" +
            "Reply with one JSON object and nothing else (no code fence):\n" +
            "{\"Stages\": [[{\"ToolName\": \"snake_case_name\", \"DisplayName\": \"Short title\", \"Description\": \"One sentence\", " +
            "\"Origin\": \"Source name\", \"SideEffect\": \"ReadOnly|Write|Destructive\", \"Arguments\": {\"key\": \"value\"}, " +
            "\"ApprovalReason\": \"Why the user must approve (only for Write or Destructive)\", \"Result\": \"One-line outcome\", " +
            "\"Fails\": false, \"ErrorMessage\": null}]], " +
            "\"CompleteText\": \"Markdown summary when everything succeeded\", " +
            "\"DeniedText\": \"Markdown summary when the user denied a call\", " +
            "\"FailedText\": \"Markdown summary when a call failed\"}\n" +
            "Rules: 1 to 3 stages, 1 to 3 tools per stage. Tools in one stage run together. " +
            "Put read-only lookups first and Write or Destructive calls in later stages. " +
            "Use at most one failing tool, and only when the request suggests it.";
        private bool isRunning;

        /// <summary>
        /// Gets the prompt suggestions displayed when the conversation is empty.
        /// </summary>
        public ObservableCollection<string> PromptSuggestions { get; } = new ObservableCollection<string>();

        public ToolsCallViewModel()
        {
            Log = new ObservableCollection<SampleLogEntry>();
            Scenarios = new ObservableCollection<ToolScenario>
            {
                new ToolScenario
                {
                    Title = "Plan a trip (read, then write)",
                    Description = "A read-only search runs by itself. The hotel booking waits for your approval.",
                    Prompt = "Plan a weekend trip to Paris for me.",
                    Stages = new[]
                    {
                        new[]
                        {
                            new ToolSpec
                            {
                                Id = "flights", ToolName = "search_flights", DisplayName = "Search flights",
                                Description = "Finds flights between two airports.", Origin = "Travel API",
                                SideEffect = ToolSideEffect.ReadOnly, RunMilliseconds = 1400,
                                Arguments = "{\n  \"from\": \"JFK\",\n  \"to\": \"CDG\",\n  \"date\": \"2025-06-13\"\n}",
                                Result = "3 flights found. Best: AF007, 7 h 20 min, $642.",
                            },
                        },
                        new[]
                        {
                            new ToolSpec
                            {
                                Id = "hotel", ToolName = "book_hotel", DisplayName = "Book hotel",
                                Description = "Reserves a hotel room.", Origin = "Travel API",
                                SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 1600,
                                ApprovalReason = "Booking creates a reservation that can charge your card.",
                                Arguments = "{\n  \"hotel\": \"Hotel Lumiere\",\n  \"nights\": 2,\n  \"guests\": 1\n}",
                                Result = "Reservation HL-48213 confirmed for 2 nights.",
                            },
                        },
                    },
                    CompleteText = "I found a flight (**AF007**, $642) and booked **Hotel Lumiere** for 2 nights. Your confirmation number is **HL-48213**.",
                    DeniedText = "I found a flight (**AF007**, $642). I did not book the hotel because you denied the request. Tell me if you want a different hotel.",
                    FailedText = "I found a flight (**AF007**, $642), but the hotel booking failed. Ask me to try again.",
                },
                new ToolScenario
                {
                    Title = "Clean up files (destructive)",
                    Description = "A destructive call always waits for you. \"Always allow\" and \"Allow all\" are not offered for it.",
                    Prompt = "Delete the old build folder to free up space.",
                    Stages = new[]
                    {
                        new[]
                        {
                            new ToolSpec
                            {
                                Id = "list", ToolName = "list_files", DisplayName = "List files",
                                Description = "Lists the files in a folder.", Origin = "File tools",
                                SideEffect = ToolSideEffect.ReadOnly, RunMilliseconds = 900,
                                Arguments = "{\n  \"path\": \"build/\"\n}",
                                Result = "build/ holds 1,893 files (412 MB).",
                            },
                        },
                        new[]
                        {
                            new ToolSpec
                            {
                                Id = "delete", ToolName = "delete_folder", DisplayName = "Delete folder",
                                Description = "Deletes a folder and everything in it.", Origin = "File tools",
                                SideEffect = ToolSideEffect.Destructive, NeedsApproval = true, RunMilliseconds = 1200,
                                ApprovalReason = "This permanently deletes the folder. It cannot be undone.",
                                Arguments = "{\n  \"path\": \"build/\",\n  \"recursive\": true\n}",
                                Result = "Deleted 1,893 files. 412 MB freed.",
                            },
                        },
                    },
                    CompleteText = "Done. I deleted the **build** folder and freed **412 MB**.",
                    DeniedText = "I left the **build** folder as it is (1,893 files, 412 MB), because you denied the deletion.",
                    FailedText = "The folder could not be deleted. Nothing was changed.",
                },
                new ToolScenario
                {
                    Title = "Parallel lookups, one fails",
                    Description = "Three read-only calls run together. One of them fails and shows its error.",
                    Prompt = "Check the weather, events and restaurants for Saturday.",
                    Stages = new[]
                    {
                        new[]
                        {
                            new ToolSpec
                            {
                                Id = "weather", ToolName = "get_weather", DisplayName = "Get weather",
                                Description = "Returns the forecast for a day.", Origin = "City guide",
                                SideEffect = ToolSideEffect.ReadOnly, RunMilliseconds = 900,
                                Arguments = "{\n  \"city\": \"Paris\",\n  \"day\": \"Saturday\"\n}",
                                Result = "Sunny, 24 C, light wind.",
                            },
                            new ToolSpec
                            {
                                Id = "events", ToolName = "find_events", DisplayName = "Find events",
                                Description = "Lists events in a city.", Origin = "City guide",
                                SideEffect = ToolSideEffect.ReadOnly, RunMilliseconds = 1500, Fails = true,
                                Arguments = "{\n  \"city\": \"Paris\",\n  \"day\": \"Saturday\"\n}",
                                ErrorMessage = "The events service did not respond.",
                            },
                            new ToolSpec
                            {
                                Id = "food", ToolName = "find_restaurants", DisplayName = "Find restaurants",
                                Description = "Lists restaurants that are open.", Origin = "City guide",
                                SideEffect = ToolSideEffect.ReadOnly, RunMilliseconds = 1200,
                                Arguments = "{\n  \"city\": \"Paris\",\n  \"open_late\": true\n}",
                                Result = "5 places open late near the hotel.",
                            },
                        },
                    },
                    CompleteText = "Saturday looks good.",
                    DeniedText = "Saturday looks good.",
                    FailedText = "Saturday is **sunny, 24 C**, and **5 restaurants** stay open late near the hotel. The events lookup failed, so I cannot list events. Ask me to try again.",
                },
                new ToolScenario
                {
                    Title = "Several approvals at once",
                    Description = "Three write calls wait together, so the control shows Allow all and Deny all.",
                    Prompt = "Set up the new project workspace.",
                    Stages = new[]
                    {
                        new[]
                        {
                            new ToolSpec
                            {
                                Id = "repo", ToolName = "create_repository", DisplayName = "Create repository",
                                Description = "Creates a source repository.", Origin = "Dev tools",
                                SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 1000,
                                ApprovalReason = "This creates a new repository in your organization.",
                                Arguments = "{\n  \"name\": \"atlas-app\",\n  \"private\": true\n}",
                                Result = "Repository atlas-app created.",
                            },
                            new ToolSpec
                            {
                                Id = "channel", ToolName = "create_channel", DisplayName = "Create chat channel",
                                Description = "Creates a team chat channel.", Origin = "Chat tools",
                                SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 800,
                                ApprovalReason = "This creates a channel that your team can see.",
                                Arguments = "{\n  \"name\": \"atlas-app\"\n}",
                                Result = "Channel #atlas-app created.",
                            },
                            new ToolSpec
                            {
                                Id = "invite", ToolName = "invite_team", DisplayName = "Invite team",
                                Description = "Sends invitations by email.", Origin = "Chat tools",
                                SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 1100,
                                ApprovalReason = "This sends email to 4 people.",
                                Arguments = "{\n  \"group\": \"atlas-team\",\n  \"count\": 4\n}",
                                Result = "4 invitations sent.",
                            },
                        },
                    },
                    CompleteText = "The workspace is ready: repository **atlas-app**, channel **#atlas-app**, and 4 invitations sent.",
                    DeniedText = "I set up only the parts you approved. Anything you denied was skipped.",
                    FailedText = "Part of the setup failed. Ask me to try again.",
                },
            };

            Scenarios.Add(new ToolScenario
            {
                Title = "Send the weekly report",
                Description = "A read-only lookup builds the report. Sending the email waits for your approval.",
                Prompt = "Send the weekly sales report to my team.",
                Stages = new[]
                {
                    new[]
                    {
                        new ToolSpec
                        {
                            Id = "sales", ToolName = "get_sales_summary", DisplayName = "Get sales summary",
                            Description = "Reads the sales totals for a week.", Origin = "Sales database",
                            SideEffect = ToolSideEffect.ReadOnly, RunMilliseconds = 1200,
                            Arguments = "{\n  \"week\": \"2025-W24\"\n}",
                            Result = "Revenue $184,200 (+6.1%). 412 orders.",
                        },
                    },
                    new[]
                    {
                        new ToolSpec
                        {
                            Id = "email", ToolName = "send_email", DisplayName = "Send email",
                            Description = "Sends an email to a group.", Origin = "Mail",
                            SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 1100,
                            ApprovalReason = "This sends an email to 12 people. It cannot be recalled.",
                            Arguments = "{\n  \"to\": \"sales-team@contoso.com\",\n  \"subject\": \"Weekly sales report\"\n}",
                            Result = "Email sent to 12 recipients.",
                        },
                    },
                },
                CompleteText = "I read the sales numbers (**$184,200**, up 6.1%, 412 orders) and sent the report to **12 people**.",
                DeniedText = "I built the report (**$184,200**, 412 orders) but did not send it, because you denied the email.",
                FailedText = "I built the report, but the email could not be sent. Ask me to try again.",
            });

            Scenarios.Add(new ToolScenario
            {
                Title = "Book a table and add it to the calendar",
                Description = "Two write calls run one after the other. Each one asks for approval.",
                Prompt = "Book a table for two on Friday and add it to my calendar.",
                Stages = new[]
                {
                    new[]
                    {
                        new ToolSpec
                        {
                            Id = "table", ToolName = "book_table", DisplayName = "Book table",
                            Description = "Reserves a table at a restaurant.", Origin = "Dining API",
                            SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 1300,
                            ApprovalReason = "This creates a reservation under your name.",
                            Arguments = "{\n  \"restaurant\": \"Chez Marie\",\n  \"guests\": 2,\n  \"time\": \"Friday 19:30\"\n}",
                            Result = "Table for 2 confirmed at Chez Marie, Friday 19:30.",
                        },
                    },
                    new[]
                    {
                        new ToolSpec
                        {
                            Id = "event", ToolName = "create_event", DisplayName = "Create calendar event",
                            Description = "Adds an event to your calendar.", Origin = "Calendar",
                            SideEffect = ToolSideEffect.Write, NeedsApproval = true, RunMilliseconds = 900,
                            ApprovalReason = "This adds an event to your calendar.",
                            Arguments = "{\n  \"title\": \"Dinner at Chez Marie\",\n  \"start\": \"Friday 19:30\"\n}",
                            Result = "Event added for Friday 19:30.",
                        },
                    },
                },
                CompleteText = "Your table for two at **Chez Marie** is booked for **Friday 19:30**, and the dinner is on your calendar.",
                DeniedText = "I only did what you approved. Anything you denied was skipped.",
                FailedText = "Part of the booking failed. Ask me to try again.",
            });

            foreach (var scenario in Scenarios)
            {
                PromptSuggestions.Add(scenario.Prompt);
            }

        }

        public ObservableCollection<ToolScenario> Scenarios { get; }

        public ObservableCollection<SampleLogEntry> Log { get; }

        public bool IsRunning
        {
            get => isRunning;
            private set => Set(ref isRunning, value);
        }

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        /// <summary>Called for every tool state change. It also wakes a run that waits for the user's answer.</summary>
        public void OnToolExecutionChanged(ToolExecutionChangedEventArgs e)
        {
            string note = e.NewStatus == ToolCallStatus.Running && e.Decision == ToolApprovalDecision.Approved
                ? $" (approved, {e.Cause})"
                : e.NewStatus == ToolCallStatus.Denied && !string.IsNullOrEmpty(e.Reason) ? $" (reason: {e.Reason})" : string.Empty;
            if (e.EditedArguments != null)
            {
                note += " (arguments edited)";
            }

            if (e.AlwaysAllow)
            {
                note += " (always allow)";
            }

            AddLog($"{e.Tool.DisplayName}: {e.OldStatus} to {e.NewStatus}{note}.");

            if (waiting.TryGetValue(e.Tool, out var pending))
            {
                switch (e.NewStatus)
                {
                    case ToolCallStatus.Running:
                        pending.TrySetResult(true);
                        break;
                    case ToolCallStatus.Denied:
                    case ToolCallStatus.Cancelled:
                    case ToolCallStatus.Failed:
                    case ToolCallStatus.Interrupted:
                        pending.TrySetResult(false);
                        break;
                }
            }
        }

        public void StopCurrent()
        {
            planCancellation?.Cancel();
            cancellation?.Cancel();
            if (activeResponse != null)
            {
                // Stopping a response marks every unfinished tool call as cancelled.
                activeResponse.Status = MessageStatus.Stopped;
                AddLog("Run stopped. Unfinished tool calls are cancelled.");
            }
        }

        /// <summary>Says where the tool calls come from. It follows the AI connection.</summary>
        public string ConnectionText => AISettings.IsCredentialValid
            ? "An AI service is connected. It plans the tool calls for any prompt. The tools themselves are still simulated."
            : "No AI service is connected. The suggested prompts run built-in tool scenarios. Other prompts get the fallback text.";

        /// <summary>Raises the properties that depend on the AI connection. Call it when the page opens.</summary>
        public void RefreshConnection()
        {
            RaisePropertyChanged(nameof(ConnectionText));
            AddLog(ConnectionText);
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
                ToolScenario planned = null;
                var planToken = planCancellation = new CancellationTokenSource();
                ShowTypingIndicator = true;
                try
                {
                    planned = await AskPlanAsync(prompt, planToken.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // A failed call must not leave the chat empty: run the built-in content instead.
                    AddLog("The AI call failed (" + ex.GetType().Name + "). Using the built-in content.");
                }
                finally
                {
                    ShowTypingIndicator = insertAt >= 0;
                    if (ReferenceEquals(planCancellation, planToken))
                    {
                        planCancellation = null;
                    }

                    planToken.Dispose();
                }

                if (planned != null)
                {
                    AddLog("Tool calls planned by the AI service.");
                    await RunAsync(planned);
                    return;
                }
            }

            await ReplyBuiltInAsync(prompt);
        }

        private async Task ReplyBuiltInAsync(string prompt)
        {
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

        public async Task RunAsync(ToolScenario scenario)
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
                StatusText = "Working on it",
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
                await RunAsStreamAsync(response, async () =>
                {
                    foreach (var stage in scenario.Stages)
                    {
                        response.StatusText = "Running " + string.Join(", ", stage.Select(s => s.DisplayName));
                        await Task.WhenAll(stage.Select(spec => RunToolAsync(spec, response, token)));
                    }
                }, token);

                var calls = response.AgentActivities.OfType<ToolCallActivity>().ToList();
                string text = calls.Any(c => c.Status == ToolCallStatus.Denied) ? scenario.DeniedText
                    : calls.Any(c => c.Status == ToolCallStatus.Failed) ? scenario.FailedText
                    : scenario.CompleteText;
                response.Text = text;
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

        private sealed class PlanDto
        {
            public List<List<ToolDto>> Stages { get; set; }

            public string CompleteText { get; set; }

            public string DeniedText { get; set; }

            public string FailedText { get; set; }
        }

        private sealed class ToolDto
        {
            public string ToolName { get; set; }

            public string DisplayName { get; set; }

            public string Description { get; set; }

            public string Origin { get; set; }

            public string SideEffect { get; set; }

            public JToken Arguments { get; set; }

            public string ApprovalReason { get; set; }

            public string Result { get; set; }

            public bool Fails { get; set; }

            public string ErrorMessage { get; set; }
        }

        /// <summary>Asks the AI service which tools the prompt needs. Returns null when the reply has no usable plan.</summary>
        private static async Task<ToolScenario> AskPlanAsync(string prompt, CancellationToken token)
        {
            var messages = new List<Microsoft.Extensions.AI.ChatMessage>
            {
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.System, PlanRules),
                new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.User, prompt),
            };

            var completion = await AISettings.ClientAI.CompleteAsync(messages, cancellationToken: token);
            var plan = JsonConvert.DeserializeObject<PlanDto>(StripOuterFence(completion.ToString()));
            return BuildScenario(prompt, plan);
        }

        private static ToolScenario BuildScenario(string prompt, PlanDto plan)
        {
            if (plan?.Stages == null)
            {
                return null;
            }

            var stages = new List<IReadOnlyList<ToolSpec>>();
            int stageNumber = 0;
            foreach (var stage in plan.Stages.Where(s => s != null && s.Count > 0).Take(3))
            {
                stageNumber++;
                var specs = new List<ToolSpec>();
                foreach (var tool in stage.Where(t => t != null && !string.IsNullOrWhiteSpace(t.ToolName)).Take(3))
                {
                    // An unknown side effect is treated as a write, so the user is asked before it runs.
                    if (!Enum.TryParse(tool.SideEffect, true, out ToolSideEffect effect))
                    {
                        effect = ToolSideEffect.Write;
                    }

                    specs.Add(new ToolSpec
                    {
                        Id = $"s{stageNumber}_{specs.Count}",
                        ToolName = tool.ToolName.Trim(),
                        DisplayName = string.IsNullOrWhiteSpace(tool.DisplayName) ? tool.ToolName.Trim() : tool.DisplayName.Trim(),
                        Description = tool.Description,
                        Origin = tool.Origin,
                        SideEffect = effect,
                        Arguments = tool.Arguments == null || tool.Arguments.Type == JTokenType.Null
                            ? "{ }"
                            : tool.Arguments.Type == JTokenType.String ? tool.Arguments.ToString() : tool.Arguments.ToString(Formatting.Indented),
                        NeedsApproval = effect != ToolSideEffect.ReadOnly,
                        ApprovalReason = tool.ApprovalReason,
                        RunMilliseconds = 900 + (specs.Count * 250),
                        Fails = tool.Fails,
                        Result = tool.Result,
                        ErrorMessage = string.IsNullOrWhiteSpace(tool.ErrorMessage) ? "The tool call failed." : tool.ErrorMessage,
                    });
                }

                if (specs.Count > 0)
                {
                    stages.Add(specs);
                }
            }

            if (stages.Count == 0)
            {
                return null;
            }

            return new ToolScenario
            {
                Title = prompt,
                Prompt = prompt,
                Stages = stages,
                CompleteText = string.IsNullOrWhiteSpace(plan.CompleteText) ? "Done." : plan.CompleteText,
                DeniedText = string.IsNullOrWhiteSpace(plan.DeniedText) ? "I skipped the calls you denied." : plan.DeniedText,
                FailedText = string.IsNullOrWhiteSpace(plan.FailedText) ? "A tool call failed. Ask me to try again." : plan.FailedText,
            };
        }

        /// <summary>Removes a code fence around the whole reply, which some models add despite the rules.</summary>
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

        private async Task RunToolAsync(ToolSpec spec, TextMessage response, CancellationToken token)
        {
            var call = new ToolCallActivity
            {
                Id = spec.Id,
                ToolName = spec.ToolName,
                DisplayName = spec.DisplayName,
                Description = spec.Description,
                Origin = spec.Origin,
                SideEffect = spec.SideEffect,
                Arguments = spec.Arguments,
                ApprovalReason = spec.ApprovalReason,
            };
            response.AgentActivities.Add(call);

            if (spec.NeedsApproval)
            {
                var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                waiting[call] = answer;
                bool approved;
                try
                {
                    // The control may answer at once (bypass mode, or a tool the user allowed always).
                    call.Status = ToolCallStatus.AwaitingApproval;
                    using (token.Register(() => answer.TrySetCanceled()))
                    {
                        approved = await answer.Task;
                    }
                }
                finally
                {
                    waiting.Remove(call);
                }

                if (!approved)
                {
                    return;
                }
            }
            else
            {
                call.Status = ToolCallStatus.Running;
            }

            await Task.Delay(spec.RunMilliseconds, token);
            if (call.Status != ToolCallStatus.Running)
            {
                return;
            }

            if (spec.Fails)
            {
                call.ErrorMessage = spec.ErrorMessage;
                call.Status = ToolCallStatus.Failed;
            }
            else
            {
                call.Result = spec.Result;
                call.Status = ToolCallStatus.Succeeded;
            }
        }
    }
}

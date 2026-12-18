using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>One failure the Error Showcase can simulate, with the recovery the user is offered.</summary>
    public sealed class ErrorScenario
    {
        /// <summary>The button text.</summary>
        public string Title { get; set; }

        /// <summary>One line that says what the scenario simulates.</summary>
        public string Description { get; set; }

        /// <summary>The prompt the sample sends for this scenario.</summary>
        public string Prompt { get; set; }

        /// <summary>The error code reported to the control.</summary>
        public AssistErrorCode Code { get; set; }

        /// <summary>The HTTP status the service would return, if any.</summary>
        public int? StatusCode { get; set; }

        /// <summary>The text of the service. It is shown only when the "Show server error text" switch is on.</summary>
        public string ServerMessage { get; set; }

        /// <summary>Whether Retry is offered.</summary>
        public bool IsRetryable { get; set; } = true;

        /// <summary>How many retries fail before one succeeds. 0 means a retry never succeeds.</summary>
        public int RetriesToRecover { get; set; }

        /// <summary>Text received before the failure. Continue picks up from here.</summary>
        public string PartialText { get; set; }

        /// <summary>Whether the Continue button is offered.</summary>
        public bool CanContinue { get; set; }

        /// <summary>The text appended when Continue succeeds.</summary>
        public string ContinuationText { get; set; }

        /// <summary>The reply shown when a retry succeeds.</summary>
        public string RecoveredText { get; set; }

        /// <summary>The limit that was reached, for the response length error.</summary>
        public long? Limit { get; set; }

        /// <summary>How long the request ran, for the timeout error.</summary>
        public TimeSpan? Elapsed { get; set; }

        /// <summary>What the user, or the developer, should do about this error.</summary>
        public string Guidance { get; set; }

        /// <summary>Builds a new error. Each failure needs its own instance because the control raises an error only once.</summary>
        public AssistError CreateError()
        {
            return new AssistError
            {
                Code = Code,
                Message = ServerMessage,
                IsRetryable = IsRetryable,
                StatusCode = StatusCode,
                Limit = Limit,
                Elapsed = Elapsed,
            };
        }
    }

    /// <summary>
    /// View model for the Error Showcase sample. It defines the failure scenarios and keeps track of which scenario
    /// produced which response, so that Retry and Continue can finish the story. Nothing here calls an AI service.
    /// </summary>
    internal sealed class ErrorShowcaseViewModel : SampleChatBase
    {
        private const string NoSelection = "Select a scenario to see what the control shows and what to do about it.";

        private readonly ScriptedResponder responder;
        private readonly Dictionary<TextMessage, ErrorScenario> runs = new Dictionary<TextMessage, ErrorScenario>();
        private readonly Dictionary<TextMessage, int> retries = new Dictionary<TextMessage, int>();
        private string selectedTitle = "No scenario selected";
        private string selectedDetails = string.Empty;
        private string selectedGuidance = NoSelection;

        /// <summary>
        /// Gets the prompt suggestions displayed when the conversation is empty.
        /// </summary>
        public ObservableCollection<string> PromptSuggestions { get; } = new ObservableCollection<string>();

        public ErrorShowcaseViewModel()
        {
            Scenarios = new ObservableCollection<ErrorScenario>
            {
                new ErrorScenario
                {
                    Title = "Network connection lost",
                    Description = "The connection drops while the reply is being received.",
                    Prompt = "Summarize my open tasks.",
                    Code = AssistErrorCode.ConnectionLost,
                    RetriesToRecover = 1,
                    RecoveredText = "You have **three** open tasks: the budget review, the release notes and the onboarding checklist.",
                    Guidance = "Check the network connection, then select Retry. A dropped connection is temporary, so Retry succeeds here on the first try.",
                },
                new ErrorScenario
                {
                    Title = "Request timed out",
                    Description = "The service did not answer within the time limit.",
                    Prompt = "Draft a status update for the team.",
                    Code = AssistErrorCode.Timeout,
                    Elapsed = TimeSpan.FromSeconds(30),
                    RetriesToRecover = 1,
                    RecoveredText = "**Status update:** the migration is on track. Testing starts Monday and the release is planned for Friday.",
                    Guidance = "Retry once. If timeouts repeat, shorten the prompt or raise the timeout in your service client. The control can also raise this error itself when you set ResponseTimeout.",
                },
                //new ErrorScenario
                //{
                //    Title = "Service unavailable (503)",
                //    Description = "The model is overloaded. Two retries fail before the third works.",
                //    Prompt = "List the steps to publish the app.",
                //    Code = AssistErrorCode.ServiceUnavailable,
                //    StatusCode = 503,
                //    ServerMessage = "Upstream model overloaded. Request id 8f2a-41c7.",
                //    RetriesToRecover = 2,
                //    RecoveredText = "1. Build the release.\n2. Run the tests.\n3. Sign the package.\n4. Upload it to the store.",
                //    Guidance = "Wait a moment and select Retry. Back off between attempts in your own client code. Turn on \"Show server error text\" to compare the generic message with the service text.",
                //},
                new ErrorScenario
                {
                    Title = "Too many requests (429)",
                    Description = "The service refuses the request because the rate limit was reached.",
                    Prompt = "Translate the release notes into German.",
                    Code = AssistErrorCode.RateLimited,
                    StatusCode = 429,
                    ServerMessage = "Rate limit exceeded. Try again in 20 seconds.",
                    RetriesToRecover = 1,
                    RecoveredText = "Here are the release notes in German. The sample returns a short placeholder instead of a real translation.",
                    Guidance = "Wait for the period the service gives you, then select Retry. Do not retry in a tight loop, which keeps the limit active.",
                },
                new ErrorScenario
                {
                    Title = "Session expired (401)",
                    Description = "The sign-in is no longer valid. Retry is not offered.",
                    Prompt = "Show my account balance.",
                    Code = AssistErrorCode.Unauthorized,
                    StatusCode = 401,
                    ServerMessage = "Token expired.",
                    IsRetryable = false,
                    Guidance = "Retrying cannot fix this. Ask the user to sign in again, then send the prompt again. Handle it in ErrorOccurred by starting your sign-in flow.",
                },
                //new ErrorScenario
                //{
                //    Title = "Invalid request (400)",
                //    Description = "The service rejects the request. Retry is not offered.",
                //    Prompt = "Analyze this attached file.",
                //    Code = AssistErrorCode.Validation,
                //    StatusCode = 400,
                //    ServerMessage = "Unsupported content type: application/x-unknown.",
                //    IsRetryable = false,
                //    Guidance = "The same request fails every time, so Retry is hidden. Change the request, for example remove the attachment or shorten the prompt, then send it again.",
                //},
                //new ErrorScenario
                //{
                //    Title = "Reply interrupted",
                //    Description = "The stream stops halfway. The text so far is kept and Continue is offered.",
                //    Prompt = "Explain how dependency injection works.",
                //    Code = AssistErrorCode.Interrupted,
                //    PartialText = "Dependency injection passes the objects a class needs into it instead of letting the class create them. This gives you",
                //    CanContinue = true,
                //    ContinuationText = " code that is easier to test, because a test can pass in a fake, and easier to change, because the class does not know which concrete type it receives.",
                //    RetriesToRecover = 1,
                //    RecoveredText = "Dependency injection passes the objects a class needs into it instead of letting the class create them.",
                //    Guidance = "Select Continue to resume from the text already received, or Retry to start the reply again. Continue keeps the partial text, so no tokens are wasted.",
                //},
                //new ErrorScenario
                //{
                //    Title = "Reply hit the length limit",
                //    Description = "The reply was cut at the token limit and is marked incomplete.",
                //    Prompt = "Write a long guide to unit testing.",
                //    Code = AssistErrorCode.ResponseLengthLimit,
                //    Limit = 512,
                //    PartialText = "## Unit testing guide\n\n1. Test one behavior per test.\n2. Name tests after the behavior.\n3. Keep tests independent of each other.\n4. Prefer real objects to mocks where",
                //    CanContinue = true,
                //    ContinuationText = " they are cheap to build.\n5. Run the tests on every change.",
                //    Guidance = "This is not a failure of the service. Select Continue to get the rest, or raise the maximum output tokens in your request.",
                //},
                new ErrorScenario
                {
                    Title = "Unknown error",
                    Description = "The service returns an error that has no known code.",
                    Prompt = "What is the weather today?",
                    Code = AssistErrorCode.Unknown,
                    ServerMessage = "Internal error 0x80070057 in module planner.",
                    RetriesToRecover = 1,
                    RecoveredText = "The sample has no weather data, but the retry worked.",
                    Guidance = "The control shows a generic message so internal details are not exposed. Log the exception from ErrorOccurred. Turn on \"Show server error text\" only for audiences that may see service text.",
                },
            };

            foreach (var scenario in Scenarios)
            {
                PromptSuggestions.Add(scenario.Prompt);
            }

            responder = new ScriptedResponder(new Dictionary<string, string>
            {
                ["What can go wrong when I call an AI service?"] =
                    "Four things happen most often:\n\n" +
                    "- **The network drops** or the request times out. Retry usually works.\n" +
                    "- **The service is busy** (503) or limits you (429). Wait, then retry.\n" +
                    "- **The request is wrong** (400) or the sign-in expired (401). Retry cannot help. Fix the cause.\n" +
                    "- **The reply is cut short.** Continue picks up where it stopped.\n\n" +
                    "Use the scenario buttons to see each one.",
            }, "This is a normal reply. Use the scenario buttons on the right to see how failures look and how the user recovers.");

            Log = new ObservableCollection<SampleLogEntry>();
        }

        public ObservableCollection<ErrorScenario> Scenarios { get; }

        public ObservableCollection<SampleLogEntry> Log { get; }

        public string SelectedTitle
        {
            get => selectedTitle;
            private set => Set(ref selectedTitle, value);
        }

        public string SelectedDetails
        {
            get => selectedDetails;
            private set => Set(ref selectedDetails, value);
        }

        public string SelectedGuidance
        {
            get => selectedGuidance;
            private set => Set(ref selectedGuidance, value);
        }

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        /// <summary>Adds the user prompt and an empty pending reply for a scenario. The caller reports the failure.</summary>
        public TextMessage StartScenario(ErrorScenario scenario)
        {
            SelectedTitle = scenario.Title;
            SelectedDetails = $"Code: {scenario.Code}"
                + (scenario.StatusCode.HasValue ? $", HTTP {scenario.StatusCode}" : string.Empty)
                + $". Retry offered: {(scenario.IsRetryable ? "yes" : "no")}."
                + (scenario.CanContinue ? " Continue offered: yes." : string.Empty);
            SelectedGuidance = scenario.Guidance;

            Chats.Add(new TextMessage { Author = CurrentUser, DateTime = DateTime.Now, Text = scenario.Prompt });
            var reply = new TextMessage { Author = Bot, DateTime = DateTime.Now, Status = MessageStatus.Pending };
            Chats.Add(reply);
            runs[reply] = scenario;
            retries[reply] = 0;
            return reply;
        }

        public bool IsScenarioReply(TextMessage message) => message != null && runs.ContainsKey(message);

        /// <summary>Fills the partial text and returns the error to report. Call it for every failure of a reply.</summary>
        public AssistError PrepareFailure(TextMessage message)
        {
            var scenario = runs[message];
            message.Text = scenario.PartialText ?? string.Empty;
            message.CanContinue = scenario.CanContinue;
            return scenario.CreateError();
        }

        /// <summary>
        /// Decides the outcome of a retry. Returns null when the retry succeeded, after it has set the reply text.
        /// Otherwise returns the error to report.
        /// </summary>
        public AssistError ResolveRetry(TextMessage message)
        {
            var scenario = runs[message];
            int attempt = ++retries[message];
            if (scenario.RetriesToRecover > 0 && attempt >= scenario.RetriesToRecover)
            {
                message.Text = scenario.RecoveredText ?? "The retry succeeded.";
                return null;
            }

            AddLog($"Retry {attempt} of \"{scenario.Title}\" failed again. {scenario.RetriesToRecover - attempt} more needed.");
            return PrepareFailure(message);
        }

        public string ContinuationFor(TextMessage message) => runs[message].ContinuationText ?? string.Empty;

        /// <summary>Answers a typed prompt with a normal, successful reply.</summary>
        public async Task ReplyAsync(string prompt)
        {
            ShowTypingIndicator = true;
            string text;
            try
            {
                text = await responder.RespondAsync(prompt, TimeSpan.FromMilliseconds(800));
            }
            finally
            {
                ShowTypingIndicator = false;
            }

            Chats.Add(new TextMessage { Author = Bot, DateTime = DateTime.Now, Text = text });
        }
    }
}

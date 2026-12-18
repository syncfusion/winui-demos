using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// View model of the Generative UI sample. It owns the conversation, answers a request with a ready-made
    /// block (or the AI service for other prompts) and handles the actions the blocks raise.
    /// </summary>
    public class GenerativeUIViewModel
    {
        private const string V = "\"version\":\"1.0\"";
        private const string Catalog = "https://a2ui.org/specification/v1_0/catalogs/basic/catalog.json";
        private static int surfaceCounter;
        private readonly Dictionary<IA2UIMessage, string> titles = new();

        public Author CurrentUser { get; } = new Author { Name = "You" };

        public Author Assistant { get; } = new Author { Name = "Assistant" };

        public ObservableCollection<object> Messages { get; } = new ObservableCollection<object>();

        public IEnumerable<string> Prompts => SamplePrompts.Prompts;

        /// <summary>
        /// Sets the line recorded in the thread when a block button is pressed.
        /// </summary>
        internal void OnActionInvoking(UiActionInvokingEventArgs e)
        {
            string title = e.Message != null && this.titles.TryGetValue(e.Message, out string t) ? t : "view";
            e.SubmissionSummary = "Submitted the " + title;
            e.SendsToAgent = true;
        }

        /// <summary>
        /// The block is already read-only here; the assistant acknowledges the submission.
        /// </summary>
        internal async Task OnActionInvokedAsync()
        {
            await Task.Delay(600);
            this.AddText("Thanks, I received your submission and reviewed the values you sent.");
        }

        /// <summary>
        /// Adds the user's request and the assistant's answer to the conversation.
        /// </summary>
        internal async Task AnswerAsync(ITextMessage request)
        {
            if (!this.Messages.Contains(request))
                this.Messages.Add(request);
            await this.RespondAsync(request.Text, -1);
        }

        /// <summary>
        /// Builds the answer of the reply's request again and puts it where the old reply was.
        /// </summary>
        internal async Task RegenerateAsync(object reply)
        {
            int index = this.Messages.IndexOf(reply);
            if (index < 1 || this.Messages[index - 1] is not ITextMessage request)
            {
                return;
            }

            this.Messages.RemoveAt(index);
            await this.RespondAsync(request.Text, index);
        }

        private void Place(object message, int index)
        {
            if (index >= 0 && index <= this.Messages.Count)
            {
                this.Messages.Insert(index, message);
            }
            else
            {
                this.Messages.Add(message);
            }
        }

        private async Task RespondAsync(string prompt, int index)
        {
            if (SamplePrompts.TryGet(prompt, out SamplePrompts.Block sample))
            {
                await Task.Delay(1200);
                string data = sample.Data == null ? string.Empty
                    : ",{" + V + ",\"updateDataModel\":{\"surfaceId\":\"__S__\",\"path\":\"/\",\"value\":" + sample.Data + "}}";
                string surface = "surface-" + (++surfaceCounter);
                var block = new AssistUIMessage { Author = this.Assistant, Text = SamplePrompts.OfflineProse, DateTime = DateTime.Now };
                block.AppendA2UIBatch(
                    ("[{" + V + ",\"createSurface\":{\"surfaceId\":\"__S__\",\"catalogId\":\"" + Catalog + "\"}},"
                    + "{" + V + ",\"updateComponents\":{\"surfaceId\":\"__S__\",\"components\":[" + sample.Components + "]}}" + data + "]")
                    .Replace("__S__", surface));
                this.titles[block] = sample.Title;
                this.Place(block, index);
                return;
            }

            await Task.Delay(1200);
            this.AddText("Try one of the suggestions to see a generated view, for example: " + SamplePrompts.Prompts[3] + ".", index);
        }

        private void AddText(string text, int index = -1) =>
            this.Place(new TextMessage { Author = this.Assistant, Text = text, DateTime = DateTime.Now }, index);
    }

    /// <summary>
    /// Prompt suggestions and the ready-made blocks that answer them (same four scenarios as the MAUI sample).
    /// Anything else is sent to the AI service.
    /// </summary>
    internal static class SamplePrompts
    {
        internal const string OfflineProse = "Here is the requested view.";

        internal static readonly string[] Prompts =
        {
            "Create a data form for Employee Leave Request",
            "Create a Scrum Dashboard with velocity, capacity, risks and team tasks",
            "Create a Customer Feedback Survey form",
            "Create a Project Status Report",
        };

        internal sealed record Block(string Title, string Fallback, string Components, string Data);

        internal static bool TryGet(string prompt, out Block block)
        {
            block = null;
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return false;
            }

            string t = prompt.ToLowerInvariant();
            if (t.Contains("leave")) { block = Leave; }
            else if (t.Contains("scrum") || t.Contains("sprint") || t.Contains("velocity")) { block = Sprint; }
            else if (t.Contains("feedback") || t.Contains("survey")) { block = Survey; }
            else if (t.Contains("project") || t.Contains("status")) { block = Status; }
            return block != null;
        }

        private static string Stat(string id, string label, string value) =>
            "{\"id\":\"" + id + "\",\"component\":\"Row\",\"justify\":\"spaceBetween\",\"children\":[\"" + id + "_l\",\"" + id + "_v\"]},"
            + "{\"id\":\"" + id + "_l\",\"component\":\"Text\",\"text\":\"" + label + "\"},"
            + "{\"id\":\"" + id + "_v\",\"component\":\"Text\",\"text\":\"**" + value + "**\"}";

        private static string Btn(string id, string label, string action) =>
            "{\"id\":\"" + id + "\",\"component\":\"Button\",\"variant\":\"primary\",\"child\":\"" + id + "_t\",\"action\":{\"event\":{\"name\":\"" + action + "\"}}},"
            + "{\"id\":\"" + id + "_t\",\"component\":\"Text\",\"text\":\"" + label + "\"}";

        private static string Field(string id, string label) =>
            "{\"id\":\"" + id + "\",\"component\":\"SyncfusionTextField\",\"label\":\"" + label + "\"}";

        private static string Combo(string id, string label, params string[] items)
        {
            string opts = string.Join(",", System.Linq.Enumerable.Select(items, i => "{\"value\":\"" + i + "\",\"text\":\"" + i + "\"}"));
            return "{\"id\":\"" + id + "\",\"component\":\"SyncfusionComboBox\",\"label\":\"" + label + "\",\"options\":[" + opts + "]}";
        }

        private static string Rating(string id, string label, int value) =>
            "{\"id\":\"" + id + "\",\"component\":\"SyncfusionRating\",\"label\":\"" + label + "\",\"itemCount\":5,\"value\":" + value + "}";

        private static string H(string id, string text) => "{\"id\":\"" + id + "\",\"component\":\"Text\",\"variant\":\"h3\",\"text\":\"" + text + "\"}";

        private static string T(string id, string text) => "{\"id\":\"" + id + "\",\"component\":\"Text\",\"text\":\"" + text + "\"}";

        private static string Col(params string[] ids) =>
            "{\"id\":\"root\",\"component\":\"Column\",\"children\":[" + string.Join(",", System.Linq.Enumerable.Select(ids, i => "\"" + i + "\"")) + "]}";

        private static readonly Block Leave = new Block("Employee leave request",
            "Employee leave request form: name, leave type, duration, start date and reason, with a submit request button.",
            Col("title", "intro", "name", "type", "duration", "start", "reason", "rule", "submit") + ","
            + H("title", "Employee leave request") + ","
            + T("intro", "Fill in the details below and submit the request to your manager.") + ","
            + Field("name", "Employee name") + "," + Field("type", "Leave type") + ","
            + Combo("duration", "Duration", "1 day", "3 days", "5 days", "10 days") + ","
            + Field("start", "Start date") + "," + Field("reason", "Reason") + ","
            + "{\"id\":\"rule\",\"component\":\"Divider\"}," + Btn("submit", "Submit request", "submit"),
            "{\"name\":\"\",\"type\":\"\",\"start\":\"\",\"reason\":\"\"}");

        private static readonly Block Sprint = new Block("Sprint dashboard",
            "Sprint 24.3 dashboard: velocity 34 points, capacity used 88 percent, 2 open risks and 18 team tasks.",
            Col("title", "velocity", "capacity", "risks", "tasks", "confidence", "rule", "refresh") + ","
            + H("title", "Sprint 24.3 dashboard") + ","
            + Stat("velocity", "Sprint velocity", "34 points") + "," + Stat("capacity", "Capacity used", "88%") + ","
            + Stat("risks", "Open risks", "2") + "," + Stat("tasks", "Team tasks", "18") + ","
            + Rating("confidence", "Confidence in the sprint goal", 4) + ","
            + "{\"id\":\"rule\",\"component\":\"Divider\"}," + Btn("refresh", "Refresh dashboard", "refresh"),
            null);

        private static readonly Block Survey = new Block("Customer feedback survey",
            "Customer feedback survey: an overall experience rating and two open questions.",
            Col("title", "intro", "score", "good", "improve", "rule", "send") + ","
            + H("title", "Customer feedback survey") + ","
            + T("intro", "Your answers help the team improve the next release.") + ","
            + Rating("score", "Overall experience", 3) + "," + Field("good", "What did we do well?") + ","
            + Field("improve", "What can we improve?") + ","
            + "{\"id\":\"rule\",\"component\":\"Divider\"}," + Btn("send", "Send feedback", "submit"),
            "{\"good\":\"\",\"improve\":\"\"}");

        private static readonly Block Status = new Block("Project status report",
            "Project Atlas status report: 72 percent complete, on schedule, 91 percent of the budget used.",
            Col("title", "summary", "progress", "schedule", "budget", "update", "log") + ","
            + H("title", "Project Atlas status") + ","
            + T("summary", "Three of four milestones are closed. The last milestone is in review.") + ","
            + Stat("progress", "Complete", "72%") + "," + Stat("schedule", "Schedule", "On track") + ","
            + Stat("budget", "Budget", "91% used") + ","
            + Combo("update", "New status", "On track", "At risk", "Delayed") + ","
            + Btn("log", "Log status update", "submit"),
            null);
    }

    /// <summary>
    /// Registers Syncfusion controls as generative UI components. A payload can then use them by name,
    /// for example {"component":"SyncfusionDataGrid", ...}. Props keep the shape the sample AI prompt describes.
    /// </summary>
    internal static class SyncfusionComponents
    {
        private static GenerativeUIPropSchema Any() => new GenerativeUIPropSchema { Type = "any" };

        private static GenerativeUIComponentDefinition Def(Func<GenerativeUIRenderContext, FrameworkElement> render, params string[] props)
        {
            var definition = new GenerativeUIComponentDefinition { Render = render };
            foreach (string p in props)
            {
                definition.Props[p] = Any();
            }

            return definition;
        }

        internal static void Register(SfAIAssistView chat)
        {
            chat.RegisterA2UIComponent("SyncfusionRating", Def(Rating, "label", "itemCount", "value", "precision"));
            chat.RegisterA2UIComponent("SyncfusionTextField", Def(TextField, "label", "placeholder"));
            chat.RegisterA2UIComponent("SyncfusionComboBox", Def(ComboBox, "label", "placeholder", "options", "value"));
        }

        private static FrameworkElement TextField(GenerativeUIRenderContext c)
        {
            var box = new TextBox
            {
                PlaceholderText = Str(c, "placeholder", string.Empty),
                MinWidth = 200,
                IsReadOnly = false,
                IsEnabled = true,
                IsTabStop = true,
                AllowFocusOnInteraction = true,
            };

            // Claim focus on press and stop the surrounding message list from handling the keys typed into the box.
            box.AddHandler(UIElement.PointerPressedEvent,
                new Microsoft.UI.Xaml.Input.PointerEventHandler((s, e) => box.Focus(FocusState.Pointer)), true);
            box.PreviewKeyDown += (s, e) => e.Handled = false;
            return WithLabel(c, box);
        }

        // ----- prop helpers -----

        private static string Str(GenerativeUIRenderContext c, string key, string fallback = null) =>
            c.Props.TryGetValue(key, out JsonNode n) && n is JsonValue v && v.TryGetValue(out string s) ? s : fallback;

        private static double Num(GenerativeUIRenderContext c, string key, double fallback) =>
            c.Props.TryGetValue(key, out JsonNode n) && n is JsonValue v && v.TryGetValue(out double d) ? d : fallback;

        private static JsonArray Arr(GenerativeUIRenderContext c, string key) =>
            c.Props.TryGetValue(key, out JsonNode n) ? n as JsonArray : null;

        private static string Text(JsonNode n) => n is JsonValue v ? (v.TryGetValue(out string s) ? s : v.ToString()) : n?.ToJsonString();

        private static StackPanel WithLabel(GenerativeUIRenderContext c, FrameworkElement control)
        {
            var panel = new StackPanel { Spacing = 4 };
            if (Str(c, "label") is string label)
            {
                panel.Children.Add(new TextBlock { Text = label, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            }

            panel.Children.Add(control);
            return panel;
        }

        private static FrameworkElement Rating(GenerativeUIRenderContext c)
        {
            return WithLabel(c, new Syncfusion.UI.Xaml.Editors.SfRating
            {
                ItemsCount = (int)Num(c, "itemCount", 5),
                Value = Num(c, "value", 0),
                ItemSize = 28,
            });
        }

        private sealed class Option
        {
            public Option(string value, string text)
            {
                this.Value = value;
                this.Text = text;
            }

            public string Value { get; }

            public string Text { get; }
        }

        private static FrameworkElement ComboBox(GenerativeUIRenderContext c)
        {
            var options = new List<Option>();
            foreach (JsonNode o in Arr(c, "options") ?? new JsonArray())
            {
                string value = o is JsonObject obj ? Text(obj["value"]) : Text(o);
                string text = o is JsonObject obj2 ? Text(obj2["text"]) ?? value : value;
                options.Add(new Option(value, text));
            }

            var combo = new Syncfusion.UI.Xaml.Editors.SfComboBox
            {
                ItemsSource = options,
                DisplayMemberPath = "Text",
                TextMemberPath = "Text",
                PlaceholderText = Str(c, "placeholder", "Select a value"),
                MinWidth = 200,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            return WithLabel(c, combo);
        }
    }

    /// <summary>
    /// Shows generative UI messages through <see cref="SfAIAssistView.A2UiTemplate"/>. Every other message
    /// is passed to the selector the chat already had, so normal text messages look as before.
    /// </summary>
    internal sealed class A2UiTemplateSelector : DataTemplateSelector
    {
        private readonly SfAIAssistView chat;
        private readonly DataTemplateSelector inner;

        public A2UiTemplateSelector(SfAIAssistView chat, DataTemplateSelector inner)
        {
            this.chat = chat;
            this.inner = inner;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        {
            if (item is IA2UIMessage && this.chat.EnableGenerativeUI && this.chat.A2UITemplate != null)
            {
                return this.chat.A2UITemplate;
            }

            return this.inner?.SelectTemplate(item, container);
        }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is IA2UIMessage && this.chat.EnableGenerativeUI && this.chat.A2UITemplate != null)
            {
                return this.chat.A2UITemplate;
            }

            return this.inner?.SelectTemplate(item);
        }
    }
}

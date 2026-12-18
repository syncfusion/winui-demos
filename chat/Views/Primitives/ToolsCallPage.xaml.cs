using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the ToolsCallView sample. The control is used on its own, outside a chat. It shows the calls and relays
    /// the answer; this page plays the tool runner. No AI service or real tool is used.
    /// </summary>
    public sealed partial class ToolsCallPage : Page
    {
        public ToolsCallPage()
        {
            this.InitializeComponent();
            ToolCalls.Add(new ToolCallActivity
            {
                Id = "weather",
                ToolName = "get_weather",
                DisplayName = "Get weather",
                Description = "Returns the forecast for a day.",
                Origin = "City guide",
                SideEffect = ToolSideEffect.ReadOnly,
                Arguments = "{\n  \"city\": \"Paris\",\n  \"day\": \"Saturday\"\n}",
                Status = ToolCallStatus.Running,
            });
            ToolCalls[0].Result = "Sunny, 24 C, light wind.";
            ToolCalls[0].Status = ToolCallStatus.Succeeded;
            ToolCalls.Add(new ToolCallActivity
            {
                Id = "query",
                ToolName = "database_query",
                DisplayName = "Run database query",
                Description = "Runs a read query on the analytics database.",
                Origin = "Analytics database",
                SideEffect = ToolSideEffect.Write,
                Arguments = "{\n  \"database\": \"analytics\",\n  \"query\": \"SELECT id, name, email FROM users WHERE active = true LIMIT 3\"\n}",
                ApprovalReason = "This tool runs a query on the production database.",
                Status = ToolCallStatus.AwaitingApproval,
            });
        }

        public ObservableCollection<ToolCallActivity> ToolCalls { get; } = new ObservableCollection<ToolCallActivity>();

        private async void ReadOnly_Click(object sender, RoutedEventArgs e)
        {
            var call = new ToolCallActivity
            {
                Id = Guid.NewGuid().ToString("N"),
                ToolName = "get_weather",
                DisplayName = "Get weather",
                Description = "Returns the forecast for a day.",
                Origin = "City guide",
                SideEffect = ToolSideEffect.ReadOnly,
                Arguments = "{\n  \"city\": \"Paris\",\n  \"day\": \"Saturday\"\n}",
            };
            ToolCalls.Add(call);
            call.Status = ToolCallStatus.Pending;
            call.Status = ToolCallStatus.Running;
            statusText.Text = "Running Get weather.";

            await Task.Delay(1200);
            call.Result = "Sunny, 24 C, light wind.";
            call.Status = ToolCallStatus.Succeeded;
            statusText.Text = "Get weather finished.";
        }

        private void Write_Click(object sender, RoutedEventArgs e)
        {
            var call = new ToolCallActivity
            {
                Id = Guid.NewGuid().ToString("N"),
                ToolName = "database_query",
                DisplayName = "Run database query",
                Description = "Runs a read query on the analytics database.",
                Origin = "Analytics database",
                SideEffect = ToolSideEffect.Write,
                Arguments = "{\n  \"database\": \"analytics\",\n  \"query\": \"SELECT id, name, email FROM users WHERE active = true LIMIT 3\"\n}",
                ApprovalReason = "This tool runs a query on the production database.",
            };
            ToolCalls.Add(call);
            call.Status = ToolCallStatus.Pending;
            call.Status = ToolCallStatus.AwaitingApproval;
            statusText.Text = "Waiting for your answer on the approval card.";
        }

        private async void ToolsView_ToolApprovalResolved(object sender, ToolApprovalResolvedEventArgs e)
        {
            var call = e.ToolCall;
            if (e.Decision != ToolApprovalDecision.Approved)
            {
                statusText.Text = $"{call.DisplayName} was not run.";
                return;
            }

            statusText.Text = $"Running {call.DisplayName}.";
            await Task.Delay(1500);
            call.Result = "3 rows returned.";
            call.Status = ToolCallStatus.Succeeded;
            statusText.Text = $"{call.DisplayName} finished.";
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ToolCalls.Clear();
            statusText.Text = "Calls cleared.";
        }
    }
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Agent Activity sample. The control shows the reasoning, plan, tool calls, actions and
    /// checkpoints and relays the user's answers. This page forwards the events to <see cref="AgentActivityViewModel"/>.
    /// </summary>
    public sealed partial class AgentActivityView : Page
    {
        public AgentActivityView()
        {
            this.InitializeComponent();
            ViewModel.Chat = chat;

            // Read-only tools run without asking. The selected agent's rules are checked first, so a tool the agent
            // does not allow is still denied.
            chat.ToolPermissionPolicy = new ReadOnlyAllowedPolicy();
            this.Loaded += (s, e) => ViewModel.RefreshConnection();
        }

        private AgentActivityViewModel ViewModel => (AgentActivityViewModel)this.DataContext;

        private async void Scenario_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: AgentScenario scenario })
            {
                return;
            }

            if (ViewModel.IsRunning)
            {
                ViewModel.AddLog("A run is in progress. Wait for it to finish, or stop it.");
                return;
            }

            ViewModel.Chats.Add(new TextMessage { Text = scenario.Prompt, DateTime = DateTime.Now, Author = chat.CurrentUser });
            await RunSafelyAsync(() => ViewModel.RunAsync(scenario));
        }

        private async void Chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            if (e.InputMessage is not ITextMessage message || string.IsNullOrWhiteSpace(message.Text))
            {
                return;
            }

            ViewModel.Chats.Add(new TextMessage { Text = message.Text, DateTime = DateTime.Now, Author = chat.CurrentUser });
            await RunSafelyAsync(() => ViewModel.ReplyAsync(message.Text));
        }

        private async Task RunSafelyAsync(Func<Task> run)
        {
            try
            {
                await run();
            }
            catch (Exception ex)
            {
                ViewModel.AddLog("Run failed: " + ex.Message);
            }
        }

        private void Chat_AgentStateChanged(object sender, AgentStateChangedEventArgs e)
        {
            ViewModel.OnAgentStateChanged(e);
        }

        private void EnforceRules_Toggled(object sender, RoutedEventArgs e)
        {
            chat.EnforceModePolicy = ((ToggleSwitch)sender).IsOn;
            ViewModel.AddLog(chat.EnforceModePolicy
                ? "Agent rules are on. Ask and Researcher limit what the agent may do."
                : "Agent rules are off. Every agent may use every tool.");
        }

        private void Chat_ActionRequested(object sender, ActionRequestedEventArgs e)
        {
            ViewModel.OnActionRequested(e);
        }

        private void Chat_ActionResolved(object sender, ActionResolvedEventArgs e)
        {
            ViewModel.OnActionResolved(e);
        }

        private void Chat_ToolExecutionChanged(object sender, ToolExecutionChangedEventArgs e)
        {
            ViewModel.OnToolExecutionChanged(e);
        }

        private void Chat_OrchestrationStateChanged(object sender, OrchestrationStateChangedEventArgs e)
        {
            ViewModel.OnOrchestrationStateChanged(e);
        }

        private void Chat_ExecutionCompleted(object sender, ExecutionCompletedEventArgs e)
        {
            ViewModel.OnExecutionCompleted(e);
        }

        private async void Chat_ResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            if (e.Item.ItemType == ToolBarItemType.Regenerate && e.ChatItem?.DataContext != null)
            {
                await RunSafelyAsync(() => ViewModel.RegenerateAsync(e.ChatItem.DataContext));
            }
        }

        private void Chat_StopResponding(object sender, EventArgs e)
        {
            ViewModel.StopCurrent();
        }

        private void DisplayMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (chat == null || ((ComboBox)sender).SelectedItem is not ComboBoxItem item)
            {
                return;
            }

            chat.AgentActivityDisplayMode = Enum.Parse<AgentActivityDisplayMode>((string)item.Tag);
            ViewModel.AddLog($"Activity display: {chat.AgentActivityDisplayMode}.");
        }
    }
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Tools Call sample. The control shows the tool calls and relays the user's answer. This page
    /// plays the tool runner through <see cref="ToolsCallViewModel"/>.
    /// </summary>
    public sealed partial class ToolsCallView : Page
    {
        public ToolsCallView()
        {
            this.InitializeComponent();
            ViewModel.Chat = chat;
            this.Loaded += (s, e) => ViewModel.RefreshConnection();
        }

        private ToolsCallViewModel ViewModel => (ToolsCallViewModel)this.DataContext;

        private async void Scenario_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: ToolScenario scenario })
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

        private async System.Threading.Tasks.Task RunSafelyAsync(Func<System.Threading.Tasks.Task> run)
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

        private void Chat_ToolExecutionChanged(object sender, ToolExecutionChangedEventArgs e)
        {
            ViewModel.OnToolExecutionChanged(e);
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

        private void PermissionMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (chat == null || ((ComboBox)sender).SelectedItem is not ComboBoxItem item)
            {
                return;
            }

            chat.ToolPermissionMode = Enum.Parse<ToolPermissionMode>((string)item.Tag);
            ViewModel.AddLog($"Permission mode: {chat.ToolPermissionMode}.");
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

        private void EditArguments_Toggled(object sender, RoutedEventArgs e)
        {
            if (chat != null)
            {
                chat.AllowToolArgumentEditing = ((ToggleSwitch)sender).IsOn;
            }
        }
    }
}

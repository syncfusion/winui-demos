using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Error Showcase sample. It reports simulated failures to the control and finishes
    /// Retry and Continue when the control asks for them through <see cref="SfAIAssistView.ErrorActionRequested"/>.
    /// </summary>
    public sealed partial class ErrorShowcase : Page
    {
        private static readonly TimeSpan ServiceDelay = TimeSpan.FromMilliseconds(800);

        public ErrorShowcase()
        {
            this.InitializeComponent();
        }

        private ErrorShowcaseViewModel ViewModel => (ErrorShowcaseViewModel)this.DataContext;

        private async void Scenario_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: ErrorScenario scenario })
            {
                return;
            }

            var reply = ViewModel.StartScenario(scenario);
            await Task.Delay(ServiceDelay);
            chat.ReportError(reply, ViewModel.PrepareFailure(reply));
        }

        // A prompt typed in the composer, or a queued prompt that the control releases after reconnecting.
        // A released prompt is already in the conversation, so it is not added a second time.
        private async void Chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            if (e.InputMessage is not TextMessage message || string.IsNullOrWhiteSpace(message.Text))
            {
                return;
            }

            if (!ViewModel.Chats.Contains(message))
            {
                ViewModel.Chats.Add(new TextMessage { Text = message.Text, DateTime = DateTime.Now, Author = chat.CurrentUser });
            }

            await ViewModel.ReplyAsync(message.Text);
        }

        private async void Chat_ErrorActionRequested(object sender, ErrorActionRequestedEventArgs e)
        {
            ViewModel.AddLog($"Action requested: {e.Action}.");
            var message = e.Message;
            if (!ViewModel.IsScenarioReply(message))
            {
                return;
            }

            if (e.Action == AssistErrorAction.Retry)
            {
                await Task.Delay(ServiceDelay);
                var error = ViewModel.ResolveRetry(message);
                if (error == null)
                {
                    message.Status = MessageStatus.Complete;
                    ViewModel.AddLog("Retry succeeded.");
                }
                else
                {
                    chat.ReportError(message, error);
                }
            }
            else if (e.Action == AssistErrorAction.Continue)
            {
                await Task.Delay(ServiceDelay);
                message.Text = e.ContinueFrom + ViewModel.ContinuationFor(message);
                message.Status = MessageStatus.Complete;
                ViewModel.AddLog("Continue succeeded. The reply is complete.");
            }
        }

        private void Chat_ErrorOccurred(object sender, ErrorOccurredEventArgs e)
        {
            string status = e.Error.StatusCode.HasValue ? $" (HTTP {e.Error.StatusCode})" : string.Empty;
            ViewModel.AddLog($"Error raised: {e.Code}{status}.");
        }

        private void ShowServerText_Toggled(object sender, RoutedEventArgs e)
        {
            chat.ShowServerErrorMessages = ((ToggleSwitch)sender).IsOn;
        }

        private void Offline_Toggled(object sender, RoutedEventArgs e)
        {
            chat.IsOffline = ((ToggleSwitch)sender).IsOn;
            ViewModel.AddLog(chat.IsOffline
                ? "App is offline. Type a prompt to see it wait in the queue."
                : "App is back online. Choose Send now or Discard in the notice above the composer.");
        }

        private void TokenWarning_Click(object sender, RoutedEventArgs e)
        {
            chat.ConversationTokenLimit = 1000;
            chat.ConversationTokensUsed = 850;
            ViewModel.AddLog("Conversation used 850 of 1,000 tokens. The warning shows above the composer.");
        }

        private void TokenExceeded_Click(object sender, RoutedEventArgs e)
        {
            chat.ConversationTokenLimit = 1000;
            chat.ConversationTokensUsed = 1000;
            ViewModel.AddLog("Conversation used 1,000 of 1,000 tokens. Sending is blocked until you start a new chat.");
        }

        private void TokenReset_Click(object sender, RoutedEventArgs e)
        {
            chat.ConversationTokensUsed = 0;
            chat.ConversationTokenLimit = 0;
            ViewModel.AddLog("Token limit turned off.");
        }
    }
}

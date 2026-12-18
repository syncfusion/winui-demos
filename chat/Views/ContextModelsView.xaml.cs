using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Context, Telemetry and Model Selector sample. It forwards control events to the
    /// <see cref="ContextModelsViewModel"/>.
    /// </summary>
    public sealed partial class ContextModelsView : Page
    {
        public ContextModelsView()
        {
            this.InitializeComponent();
        }

        private ContextModelsViewModel ViewModel => (ContextModelsViewModel)this.DataContext;

        private async void Chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            if (e.InputMessage is not ITextMessage message || string.IsNullOrWhiteSpace(message.Text))
            {
                return;
            }

            ViewModel.Chats.Add(new TextMessage { Text = message.Text, DateTime = DateTime.Now, Author = chat.CurrentUser });
            try
            {
                await ViewModel.SendAsync(message.Text);
            }
            catch (Exception ex)
            {
                ViewModel.AddLog("Reply failed: " + ex.Message);
            }
        }

        // The model is read when a prompt is sent, so a change while a reply is being produced is refused.
        private void Chat_ModelChanging(object sender, ModelChangingEventArgs e)
        {
            if (ViewModel.ShowTypingIndicator)
            {
                e.Cancel = true;
                ViewModel.AddLog("Model change to " + e.NewModel?.DisplayName + " refused: a reply is in progress.");
            }
        }

        private void Chat_ModelChanged(object sender, ModelChangedEventArgs e)
        {
            ViewModel.AddLog($"Model changed to {e.NewModel?.DisplayName} ({e.Cause}). Window is now {e.NewModel?.ContextWindowSize:N0} tokens.");
            ViewModel.RefreshAfterModelChange();
        }

        private void Chat_ResponseDetailsOpened(object sender, ResponseDetailsOpenedEventArgs e)
        {
            ViewModel.AddLog($"Response details opened for {e.Metrics.ModelId}.");
        }

        private void AddUsage_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.AddUsage(10000);
        }

        private void ResetUsage_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.ResetUsage();
        }
    }
}

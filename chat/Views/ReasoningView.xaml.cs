using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Reasoning sample. The control shows the reasoning summary itself, so this page only sends
    /// the prompts to <see cref="ReasoningViewModel"/>.
    /// </summary>
    public sealed partial class ReasoningView : Page
    {
        public ReasoningView()
        {
            this.InitializeComponent();
        }

        private ReasoningViewModel ViewModel => (ReasoningViewModel)this.DataContext;

        // A new prompt always stops the previous answer, so it cannot land under this one.
        private async void Chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            if (e.InputMessage is not ITextMessage message || string.IsNullOrWhiteSpace(message.Text))
            {
                return;
            }

            // An edited prompt is already in the list; a typed prompt or a suggestion click is not.
            if (e.InputMessage is not TextMessage prompt || !ViewModel.Chats.Contains(prompt))
            {
                ViewModel.Chats.Add(e.InputMessage as TextMessage ?? new TextMessage { Text = message.Text, DateTime = DateTime.Now, Author = chat.CurrentUser });
            }

            await ViewModel.ReplyAsync(chat, message.Text, e.ReasoningEffort);
        }

        private void Chat_StopResponding(object sender, EventArgs e)
        {
            ViewModel.StopCurrent();
        }

        private async void Chat_ResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            if (e.Item.ItemType != ToolBarItemType.Regenerate || e.ChatItem?.DataContext is not TextMessage reply)
            {
                return;
            }

            int index = ViewModel.Chats.IndexOf(reply);
            if (index < 1 || ViewModel.Chats[index - 1] is not TextMessage question)
            {
                return;
            }

            await ViewModel.ReplyAsync(chat, question.Text, chat.ReasoningEffort, index);
        }
    }
}

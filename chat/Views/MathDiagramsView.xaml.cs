using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Math and Diagrams sample. The markdown viewer in the chat draws the equations and diagrams,
    /// so this page only sends the prompts to <see cref="MathDiagramsViewModel"/>.
    /// </summary>
    public sealed partial class MathDiagramsView : Page
    {
        public MathDiagramsView()
        {
            this.InitializeComponent();
            this.Loaded += (s, e) => ViewModel.RefreshConnection();
        }

        private MathDiagramsViewModel ViewModel => (MathDiagramsViewModel)this.DataContext;

        // The control builds the user message for a suggestion chip only when a SuggestionSelected handler exists.
        // The chips carry the follow-up questions of an AI service. A chip then raises PromptRequest, so one
        // PromptRequest handler serves typing and chips.
        private void Chat_SuggestionSelected(object sender, SuggestionClickedEventArgs e)
        {
        }

        private async void Chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            if (e.InputMessage is not ITextMessage message || string.IsNullOrWhiteSpace(message.Text))
            {
                return;
            }

            await SendAsync(message.Text);
        }

        // Without an AI service, a prompt chosen in the list is sent like a typed prompt.
        private async void PromptPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (promptPicker.SelectedItem is not string prompt)
            {
                return;
            }

            // Clear the selection first, so the same prompt can be chosen again and a second event does not send it twice.
            promptPicker.SelectedIndex = -1;
            if (!ViewModel.IsPromptPickerEnabled)
            {
                return;
            }

            await SendAsync(prompt);
        }

        private async System.Threading.Tasks.Task SendAsync(string prompt)
        {
            ViewModel.Chats.Add(new TextMessage { Text = prompt, DateTime = DateTime.Now, Author = chat.CurrentUser });
            try
            {
                await ViewModel.ReplyAsync(prompt);
            }
            catch (Exception ex)
            {
                ViewModel.AddLog("Reply failed: " + ex.Message);
            }
        }

        private void Chat_StopResponding(object sender, EventArgs e)
        {
            ViewModel.StopCurrent();
        }

        private async void Chat_ResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            if (e.Item.ItemType != ToolBarItemType.Regenerate || e.ChatItem.DataContext is not TextMessage reply)
            {
                return;
            }

            try
            {
                await ViewModel.RegenerateAsync(reply);
            }
            catch (Exception ex)
            {
                ViewModel.AddLog("Regenerate failed: " + ex.Message);
            }
        }
    }
}

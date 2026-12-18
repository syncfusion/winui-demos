using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Properties sample. Most options are bound straight to a property of the chat in XAML.
    /// This file handles the options that need host code, and plays the scripted reply.
    /// </summary>
    public sealed partial class PropertiesView : Page
    {
        public PropertiesView()
        {
            this.InitializeComponent();

            // A simulated microphone and voice, so speech to text, read aloud and voice mode work without hardware.
            chat.SpeechRecognizer = ViewModel.Recognizer;
            chat.SpeechSynthesizer = ViewModel.Synthesizer;
        }

        private PropertiesViewModel ViewModel => (PropertiesViewModel)this.DataContext;

        // The control builds the user message for a follow-up chip only when a SuggestionSelected handler exists.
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

            ViewModel.Chats.Add(new TextMessage { Text = message.Text, DateTime = DateTime.Now, Author = chat.CurrentUser });
            await ReplyAsync(message.Text, -1);
        }

        private void Chat_StopResponding(object sender, EventArgs e)
        {
            ViewModel.IsStopped = true;
        }

        private async void Chat_ResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            if (e.Item.ItemType != ToolBarItemType.Regenerate || e.ChatItem.DataContext is not TextMessage reply)
            {
                return;
            }

            int index = ViewModel.Chats.IndexOf(reply);
            if (index > 0 && ViewModel.Chats[index - 1] is TextMessage question)
            {
                await ReplyAsync(question.Text, index);
            }
        }

        private async Task ReplyAsync(string prompt, int replaceIndex)
        {
            try
            {
                ViewModel.IsStopped = false;
                ViewModel.ShowTypingIndicator = true;
                await Task.Delay(700);
                if (ViewModel.IsStopped)
                {
                    ViewModel.ShowTypingIndicator = false;
                    return;
                }

                string text = ViewModel.AnswerFor(prompt);
                var reply = new TextMessage
                {
                    Author = ViewModel.BotAuthor,
                    DateTime = DateTime.Now,
                    Text = text,
                    ModelId = ViewModel.SelectedModel?.Id,
                    Metrics = ViewModel.Report(prompt, text),
                    IsStreamingEnabled = ViewModel.UseStreaming,
                };
                AddToolCall(reply, prompt);

                // Reasoning starts before the reply is added, so the reply stays hidden until the summary is complete.
                chat.StartReasoning(reply);
                ViewModel.ShowTypingIndicator = false;
                if (replaceIndex >= 0 && replaceIndex < ViewModel.Chats.Count)
                {
                    ViewModel.Chats[replaceIndex] = reply;
                }
                else
                {
                    ViewModel.Chats.Add(reply);
                }

                if (chat.ShowReasoning)
                {
                    foreach (var piece in ViewModel.ReasoningFor(prompt))
                    {
                        chat.AppendReasoning(reply, piece);
                        await Task.Delay(350);
                    }

                    chat.CompleteReasoning(reply);
                }

                ViewModel.ShowFollowUpQuestions();
            }
            catch (Exception ex)
            {
                ViewModel.ShowTypingIndicator = false;
                System.Diagnostics.Debug.WriteLine("Reply failed: " + ex.Message);
            }
        }

        // A read-only tool call that has already finished. The "Tool call cards" option shows or hides these cards.
        private static void AddToolCall(TextMessage reply, string prompt)
        {
            var call = new ToolCallActivity
            {
                Id = "search",
                ToolName = "search_docs",
                DisplayName = "Search documents",
                Origin = "Knowledge base",
                SideEffect = ToolSideEffect.ReadOnly,
                Arguments = JsonSerializer.Serialize(new { query = prompt }),
            };
            reply.AgentActivities.Add(call);
            call.Status = ToolCallStatus.Running;
            call.Result = "3 documents found.";
            call.Status = ToolCallStatus.Succeeded;
        }

        // The options that are not a plain property binding.
        private void Option_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not CheckBox box || box.Tag is not string name)
            {
                return;
            }

            bool on = box.IsChecked == true;
            switch (name)
            {
                case "Header":
                    chat.NavigationHeader = on ? "Assistant" : string.Empty;
                    break;
                case "Avatar":
                    ViewModel.SetAvatar(on);
                    break;
                case "Tools":
                    chat.AgentActivityDisplayMode = on ? AgentActivityDisplayMode.Show : AgentActivityDisplayMode.Hide;
                    break;
                case "FollowUps":
                    ViewModel.SetFollowUps(on);
                    break;
                case "Streaming":
                    ViewModel.UseStreaming = on;
                    break;
                case "Feedback":
                    ApplyResponseToolbar(on);
                    break;
            }
        }

        // Like and Dislike are items of the response toolbar. The toolbar is rebuilt with or without them, for the next replies.
        private void ApplyResponseToolbar(bool withFeedback)
        {
            var items = new ObservableCollection<ResponseToolbarItem>();
            void Add(ToolBarItemType type, string tooltip)
            {
                items.Add(new ResponseToolbarItem { ItemType = type, Tooltip = tooltip, IsEnabled = true, Visible = true });
            }

            Add(ToolBarItemType.Copy, "Copy");
            if (withFeedback)
            {
                Add(ToolBarItemType.Like, "Like");
                Add(ToolBarItemType.Dislike, "Dislike");
            }

            Add(ToolBarItemType.Regenerate, "Regenerate");
            Add(ToolBarItemType.ReadAloud, "Read aloud");
            chat.ResponseToolbarItems = items;
        }
    }
}

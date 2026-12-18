using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind of the Generative UI sample. It switches generative UI on and forwards the chat events
    /// to <see cref="GenerativeUIViewModel"/>.
    /// </summary>
    public sealed partial class GenerativeUI : Page
    {
        public GenerativeUI()
        {
            this.InitializeComponent();
            this.Chat.UseGenerativeUI();
            SyncfusionComponents.Register(this.Chat);

            // The chat does not pick A2UiTemplate by itself, so route IA2UiMessage items to it here.
            this.Chat.Loaded += (s, e) =>
            {
                if (this.Chat.ViewTemplateSelector is not A2UiTemplateSelector)
                {
                    this.Chat.ViewTemplateSelector = new A2UiTemplateSelector(this.Chat, this.Chat.ViewTemplateSelector);
                }
            };

            this.Chat.EmptyView = new TextBlock
            {
                Text = "Ask for a view and the AI builds it",
                FontSize = 28,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
            };

            this.Chat.UiActionInvoking += (s, e) => this.ViewModel.OnActionInvoking(e);
            this.Chat.UiActionInvoked += async (s, e) =>
            {
                await this.ViewModel.OnActionInvokedAsync();
            };
            this.Chat.PromptRequest += this.OnPromptRequest;
            this.Chat.ResponseToolbarItemClicked += this.OnResponseToolbarItemClicked;
        }

        private async void OnResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            if (e.Item.ItemType != ToolBarItemType.Regenerate || e.ChatItem?.DataContext == null)
            {
                return;
            }

            this.Chat.ShowTypingIndicator = true;
            try
            {
                await this.ViewModel.RegenerateAsync(e.ChatItem.DataContext);
            }
            finally
            {
                this.Chat.ShowTypingIndicator = false;
            }
        }

        private GenerativeUIViewModel ViewModel => (GenerativeUIViewModel)this.DataContext;

        private async void OnPromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            if (e.InputMessage is not ITextMessage input || string.IsNullOrWhiteSpace(input.Text))
            {
                return;
            }

            this.Chat.ShowTypingIndicator = true;
            try
            {
                await this.ViewModel.AnswerAsync(input);
            }
            finally
            {
                this.Chat.ShowTypingIndicator = false;
            }
        }
    }
}

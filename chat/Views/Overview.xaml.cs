using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Syncfusion.UI.Xaml.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Collections.Generic;
using static System.Net.Mime.MediaTypeNames;
using Syncfusion.UI.Xaml.Chat;
using System.Threading.Tasks;
using Syncfusion.DemosCommon.WinUI;
using Windows.ApplicationModel.DataTransfer;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class Overview : Page
    {
        public Overview()
        {
            this.InitializeComponent();
            var msgs = this.DataContext as OverviewViewModel;
            msgs.InitAI();
        }

        // The control builds the user message for a suggestion only when a SuggestionSelected handler exists.
        // The suggestion then raises PromptRequest, so one PromptRequest handler serves typing, suggestions and edits.
        private void chat_SuggestionSelected(object sender, SuggestionClickedEventArgs e)
        {
        }

        private async void chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            var msgs = chat.DataContext as OverviewViewModel;
            await msgs.SendUserMessageAsync(e.InputMessage as ITextMessage);
        }

        private void chat_StopResponding(object sender, EventArgs e)
        {
            var msgs = chat.DataContext as OverviewViewModel;
            msgs.isStopResponding = true;
        }

        private void chat_ResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            var msgs = chat.DataContext as OverviewViewModel;
            msgs.ResponseToolbarItemClicked(e);
            if (e.Item.ItemType == ToolBarItemType.Copy)
            {
                oneNote.Text = oneNote.Text + "\n\n" + (e.ChatItem.DataContext as ITextMessage).Text;
            }
        }
    }
}
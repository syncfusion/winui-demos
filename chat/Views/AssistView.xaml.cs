using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Win32;
using Syncfusion.DemosCommon.WinUI;
using Syncfusion.UI.Xaml.Chat;
using Syncfusion.UI.Xaml.Editors;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Networking.NetworkOperators;
using Windows.Storage;
using Windows.Storage.Pickers;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class AssistView : Page
    {
        public AssistView()
        {
            this.InitializeComponent();
            var msgs = this.DataContext as AIAssistViewModel;
            msgs.InitAI();
        }

        // The control builds the user message for a suggestion only when a SuggestionSelected handler exists.
        // The suggestion then raises PromptRequest, so one PromptRequest handler serves typing, suggestions and edits.
        private void Chat_SuggestionSelected(object sender, SuggestionClickedEventArgs e)
        {
        }

        private async void chat_PromptRequest(object sender, PromptRequestEventArgs e)
        {
            e.Handled = true;
            var msgs = chat.DataContext as AIAssistViewModel;
            await msgs.SendUserMessageAsync(e.InputMessage as ITextMessage);
        }

        private void chat_StopResponding(object sender, EventArgs e)
        {
            var msgs = chat.DataContext as AIAssistViewModel;
            msgs.isStopResponding = true;
        }

        private void chat_ResponseToolbarItemClicked(object sender, ResponseToolbarItemClickedEventArgs e)
        {
            var msgs = chat.DataContext as AIAssistViewModel;
            msgs.ResponseToolbarItemClicked(e);
        }
    }
}

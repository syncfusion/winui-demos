using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the ConversationManager sample.</summary>
    public sealed partial class ConversationManagerPage : Page
    {
        public ConversationManagerPage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void Conversations_ConversationChanged(object sender, ConversationManagerChangedEventArgs e)
        {
        }

        private void Conversations_ConversationUpdated(object sender, ConversationManagerUpdatedEventArgs e)
        {
            string old = e.OldTitle != null ? $" (was \"{e.OldTitle}\")" : string.Empty;
        }

        private void Conversations_ConversationDeleted(object sender, ConversationManagerDeletedEventArgs e)
        {
        }

        private void Conversations_NewConversationRequested(object sender, EventArgs e)
        {
        }
    }
}

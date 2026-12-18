using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the PromptInputView sample. The control is used on its own, without an <see cref="SfAIAssistView"/>.</summary>
    public sealed partial class PromptInputPage : Page
    {
        private CancellationTokenSource promptCancel = new CancellationTokenSource();

        public PromptInputPage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private async void PromptInput_PromptSubmitted(object sender, PromptInputViewSubmittedEventArgs e)
        {
            //promptReply.Text = "Thinking...";
            ViewModel.PromptBusy = true;

            // The box is busy while a reply is produced, so the send button turns into a stop button.
            try
            {
                await Task.Delay(1800, promptCancel.Token);
            }
            catch (TaskCanceledException)
            {
                //promptReply.Text = "Stopped.";
            }
            finally
            {
                ViewModel.PromptBusy = false;
                promptCancel = new CancellationTokenSource();
            }
        }

        private void PromptInput_StopRequested(object sender, EventArgs e)
        {
            promptCancel.Cancel();
        }

        private void PromptInput_AttachRequested(object sender, EventArgs e)
        {
            // A real app opens a file picker here. The sample stages a made-up file so no disk access is needed.
            int next = promptInput.Attachments.Count + 1;
            promptInput.Attachments.Add(new PromptInputViewAttachment($"C:\\Reports\\Quarterly-{next}.pdf") { Description = $"{240 + next * 18} KB" });
        }
    }
}

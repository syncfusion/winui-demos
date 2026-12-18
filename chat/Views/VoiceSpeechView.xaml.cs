using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>
    /// Code-behind for the Voice and Speech sample. A simulated microphone and voice are assigned to the control, so dictation,
    /// read aloud and voice mode all work without hardware. The page forwards the speech events to <see cref="VoiceSpeechViewModel"/>.
    /// </summary>
    public sealed partial class VoiceSpeechView : Page
    {
        public VoiceSpeechView()
        {
            this.InitializeComponent();

            // Replace these two lines with your own adapters, or remove them to use the Windows speech engines.
            chat.SpeechRecognizer = ViewModel.Recognizer;
            chat.SpeechSynthesizer = ViewModel.Synthesizer;
        }

        private VoiceSpeechViewModel ViewModel => (VoiceSpeechViewModel)this.DataContext;

        // Dictated text goes to the composer. Voice mode sends the spoken request here too, so one handler serves both.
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
                await ViewModel.ReplyAsync(message.Text);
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

        private void Chat_SpeechInputStarted(object sender, SpeechInputStartedEventArgs e)
        {
            ViewModel.OnInputStarted(e);
        }

        private void Chat_SpeechInputEnded(object sender, SpeechInputEndedEventArgs e)
        {
            ViewModel.OnInputEnded(e);
        }

        private void Chat_SpeechError(object sender, SpeechErrorEventArgs e)
        {
            ViewModel.OnSpeechError(e);
        }

        private void Chat_SpeechOutputStarted(object sender, SpeechOutputStartedEventArgs e)
        {
            ViewModel.OnOutputStarted(e);
        }

        private void Chat_SpeechOutputEnded(object sender, SpeechOutputEndedEventArgs e)
        {
            ViewModel.OnOutputEnded(e);
        }

        private void Chat_SpeechCapabilityChanged(object sender, SpeechCapabilityChangedEventArgs e)
        {
            ViewModel.OnCapabilityChanged(e);
        }

        private void Chat_VoiceModeEntered(object sender, EventArgs e)
        {
            ViewModel.AddLog("Voice mode opened.");
        }

        private void Chat_VoiceModeExited(object sender, VoiceModeExitedEventArgs e)
        {
            ViewModel.OnVoiceModeExited(e);
        }

        private void Chat_VoiceStateChanged(object sender, VoiceStateChangedEventArgs e)
        {
            ViewModel.OnVoiceStateChanged(e);
        }

        private void EnterVoiceMode_Click(object sender, RoutedEventArgs e)
        {
            chat.EnterVoiceMode();
            if (!chat.IsVoiceModeActive)
            {
                ViewModel.AddLog("Voice mode did not open. It needs a recognizer and a synthesizer.");
            }
        }

        private void ExitVoiceMode_Click(object sender, RoutedEventArgs e)
        {
            chat.ExitVoiceMode();
        }

        private void InputMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (chat == null || ((ComboBox)sender).SelectedItem is not ComboBoxItem item)
            {
                return;
            }

            chat.SpeechInputMode = Enum.Parse<SpeechInputMode>((string)item.Tag);
            ViewModel.AddLog($"Input mode: {chat.SpeechInputMode}.");
        }

        private void AutoSubmit_Toggled(object sender, RoutedEventArgs e)
        {
            if (chat != null)
            {
                chat.AutoSubmitAfterDictation = ((ToggleSwitch)sender).IsOn;
            }
        }
    }
}

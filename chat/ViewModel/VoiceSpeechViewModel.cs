using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>
    /// View model for the Voice and Speech sample. A simulated microphone and voice stand in for the real engines, so every
    /// state of dictation and voice mode can be shown without hardware. Replies come from a script, so no AI service is needed.
    /// </summary>
    internal sealed class VoiceSpeechViewModel : SampleChatBase
    {
        private const string FallbackText =
            "I answer three questions offline. Say or type: \"What can voice mode do?\", \"How are microphone errors shown?\" " +
            "or \"Can I use my own speech engine?\". The simulated microphone says them in this order.";

        // The simulated microphone says these in turn, so each dictation and each voice mode turn has a scripted answer.
        private static readonly string[] Phrases =
        {
            "What can voice mode do?",
            "How are microphone errors shown?",
            "Can I use my own speech engine?",
        };

        private readonly ScriptedResponder responder;
        private readonly SimulatedRecognizer recognizer = new SimulatedRecognizer();
        private readonly SimulatedSynthesizer synthesizer = new SimulatedSynthesizer();
        private CancellationTokenSource cancellation;
        private int phraseIndex;
        private int outcomeIndex;
        private bool inputFailed;
        private string inputState = "Idle";
        private string inputDetail = "Select the microphone, or open voice mode.";
        private string outputState = "Idle";
        private string voiceState = "Off";
        private IReadOnlyList<DiagnosticsRow> status = Array.Empty<DiagnosticsRow>();

        public VoiceSpeechViewModel()
        {
            Log = new ObservableCollection<SampleLogEntry>();

            responder = new ScriptedResponder(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [Phrases[0]] =
                    "Voice mode is a hands-free conversation. It **listens**, sends your request when you pause, waits for the reply, " +
                    "**reads it aloud** and then listens again. You can interrupt the reply at any time.",
                [Phrases[1]] =
                    "A failed dictation shows its message in the listening bar with a **Retry** button, and the bar closes by itself after " +
                    "about eight seconds. Use the **Next listening result** list to try each failure.",
                [Phrases[2]] =
                    "Yes. Implement `ISpeechRecognizerAdapter` and `ISpeechSynthesizerAdapter` and assign them to `SpeechRecognizer` and " +
                    "`SpeechSynthesizer`. This sample does that with a simulated microphone and voice, so it works without hardware.",
            }, FallbackText);

            recognizer.PhraseSource = NextPhrase;
            recognizer.Processing += (s, e) => SetInput("Processing", "Capture stopped. The recognizer works on the final text.");
            recognizer.FailureUsed += (s, e) =>
            {
                if (OutcomeIndex != 0)
                {
                    OutcomeIndex = 0;
                    AddLog("The next listening session will succeed, so Retry works.");
                }
            };

            RefreshStatus();
        }

        public ISpeechRecognizerAdapter Recognizer => recognizer;

        public ISpeechSynthesizerAdapter Synthesizer => synthesizer;

        public ObservableCollection<SampleLogEntry> Log { get; }

        public string InputState
        {
            get => inputState;
            private set => Set(ref inputState, value);
        }

        public string InputDetail
        {
            get => inputDetail;
            private set => Set(ref inputDetail, value);
        }

        public IReadOnlyList<DiagnosticsRow> Status
        {
            get => status;
            private set => Set(ref status, value);
        }

        /// <summary>The position in the "Next listening result" list. It matches <see cref="SimulatedMicOutcome"/>.</summary>
        public int OutcomeIndex
        {
            get => outcomeIndex;
            set
            {
                if (value < 0)
                {
                    return;
                }

                Set(ref outcomeIndex, value);
                recognizer.Outcome = (SimulatedMicOutcome)outcomeIndex;
            }
        }

        public void AddLog(string text)
        {
            Log.Insert(0, new SampleLogEntry(text));
        }

        public void StopCurrent()
        {
            cancellation?.Cancel();
        }

        public void OnInputStarted(SpeechInputStartedEventArgs e)
        {
            inputFailed = false;
            SetInput("Listening", $"Mode: {e.Mode}. Language: {e.Language}.");
            AddLog($"Listening started ({e.Mode}).");
        }

        public void OnInputEnded(SpeechInputEndedEventArgs e)
        {
            AddLog($"Listening ended: {e.Reason} after {e.Duration.TotalSeconds:0.0} s.");
            if (inputFailed)
            {
                // The failure stays visible: it is the reason the session ended.
                return;
            }

            if (e.Reason == SpeechInputEndReason.Cancelled)
            {
                SetInput("Cancelled", "The transcript was discarded.");
            }
            else if (!string.IsNullOrEmpty(e.FinalText))
            {
                SetInput("Success", "Heard: \"" + e.FinalText + "\"");
            }
            else
            {
                SetInput("Idle", "Nothing was heard.");
            }
        }

        public void OnSpeechError(SpeechErrorEventArgs e)
        {
            inputFailed = true;
            string retry = e.IsRecoverable ? " You can try again." : string.Empty;
            SetInput("Failed", $"{e.Category}: {e.Message}{retry}");
            AddLog($"Speech error: {e.Category}.");
        }

        public void OnOutputStarted(SpeechOutputStartedEventArgs e)
        {
            outputState = "Speaking";
            RefreshStatus();
            AddLog("Reading the reply aloud.");
        }

        public void OnOutputEnded(SpeechOutputEndedEventArgs e)
        {
            outputState = "Idle";
            RefreshStatus();
            AddLog($"Reading ended: {e.Reason}.");
        }

        public void OnVoiceStateChanged(VoiceStateChangedEventArgs e)
        {
            voiceState = e.NewState.ToString();
            RefreshStatus();
            AddLog($"Voice mode: {e.OldState} to {e.NewState} ({e.Change}).");
        }

        public void OnVoiceModeExited(VoiceModeExitedEventArgs e)
        {
            AddLog($"Voice mode closed: {e.Reason}.");
            if (e.Reason == VoiceSessionChange.Failed)
            {
                AddLog("Voice mode cannot recover from this failure. Choose Success and open it again.");
            }
        }

        public void OnCapabilityChanged(SpeechCapabilityChangedEventArgs e)
        {
            AddLog($"Speech available: input {e.IsInputAvailable}, output {e.IsOutputAvailable}.");
        }

        public async Task ReplyAsync(string prompt)
        {
            cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            ShowTypingIndicator = true;
            try
            {
                string text = await responder.RespondAsync(prompt, TimeSpan.FromMilliseconds(1200));
                token.ThrowIfCancellationRequested();
                Chats.Add(new TextMessage { Author = Bot, DateTime = DateTime.Now, Text = text });
            }
            catch (OperationCanceledException)
            {
                AddLog("The request was stopped before the reply arrived.");
            }
            finally
            {
                ShowTypingIndicator = false;
                cancellation.Dispose();
                cancellation = null;
            }
        }

        private string NextPhrase()
        {
            return Phrases[phraseIndex++ % Phrases.Length];
        }

        private void SetInput(string state, string detail)
        {
            InputState = state;
            InputDetail = detail;
        }

        private void RefreshStatus()
        {
            Status = new List<DiagnosticsRow>
            {
                new DiagnosticsRow("Read aloud", outputState),
                new DiagnosticsRow("Voice mode", voiceState),
            };
        }
    }
}

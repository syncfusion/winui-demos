using Syncfusion.UI.Xaml.Chat;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>What the simulated microphone does in its next listening session.</summary>
    public enum SimulatedMicOutcome
    {
        /// <summary>It hears a phrase word by word.</summary>
        Success,

        /// <summary>It hears nothing until the silence timeout.</summary>
        NoSpeech,

        /// <summary>There is no microphone.</summary>
        MicrophoneUnavailable,

        /// <summary>Microphone access is denied.</summary>
        PermissionDenied,

        /// <summary>A network recognizer cannot be reached.</summary>
        NetworkFailed,

        /// <summary>The language is not supported.</summary>
        LanguageUnsupported,

        /// <summary>The recognizer fails for an unknown reason.</summary>
        RecognizerError,
    }

    /// <summary>
    /// A speech recognizer that needs no microphone. It "hears" a phrase word by word with a moving audio level, or fails with
    /// the outcome that was chosen. It also shows how a custom <see cref="ISpeechRecognizerAdapter"/> is written.
    /// </summary>
    public sealed class SimulatedRecognizer : ISpeechRecognizerAdapter
    {
        private static readonly TimeSpan ProcessingTime = TimeSpan.FromMilliseconds(700);

        /// <inheritdoc/>
        public string AdapterId => "sample-simulated-recognizer";

        /// <inheritdoc/>
        public bool IsAvailable => true;

        /// <summary>Gets or sets what the next session does.</summary>
        public SimulatedMicOutcome Outcome { get; set; }

        /// <summary>Gets or sets the source of the phrase that the microphone hears.</summary>
        public Func<string> PhraseSource { get; set; } = () => "Hello";

        /// <summary>Occurs when capture has stopped and the recognizer works on the final text.</summary>
        public event EventHandler Processing;

        /// <summary>Occurs when a failure outcome was used, so the sample can go back to Success.</summary>
        public event EventHandler FailureUsed;

        /// <inheritdoc/>
        public async Task<RecognitionResult> RecognizeAsync(RecognitionRequest request, CancellationToken cancellationToken)
        {
            var outcome = Outcome;
            var random = new Random();

            if (outcome != SimulatedMicOutcome.Success && outcome != SimulatedMicOutcome.NoSpeech)
            {
                await Task.Delay(600);
                FailureUsed?.Invoke(this, EventArgs.Empty);
                return Failure(request, outcome);
            }

            var heard = new List<string>();
            try
            {
                if (outcome == SimulatedMicOutcome.NoSpeech)
                {
                    // The microphone is open but quiet. The control ends the session at the silence timeout.
                    while (true)
                    {
                        request.AudioLevelCallback?.Report(0.02 + random.NextDouble() * 0.05);
                        await Task.Delay(100, cancellationToken);
                    }
                }

                foreach (var word in PhraseSource().Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    for (int i = 0; i < 3; i++)
                    {
                        request.AudioLevelCallback?.Report(0.25 + random.NextDouble() * 0.75);
                        await Task.Delay(110, cancellationToken);
                    }

                    heard.Add(word);
                    request.InterimResultCallback?.Report(new RecognitionResult
                    {
                        InterimText = string.Join(" ", heard),
                        Language = request.Language,
                    });
                }

                // The phrase is finished. The microphone stays open until the user stops it or the control ends it after a pause.
                while (true)
                {
                    request.AudioLevelCallback?.Report(0.03 + random.NextDouble() * 0.05);
                    await Task.Delay(100, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Stopped by the user or by the silence timeout: hand back what was heard.
            }

            // The control waits about a second for the final text, so this stays shorter than that.
            Processing?.Invoke(this, EventArgs.Empty);
            await Task.Delay(ProcessingTime);

            var text = string.Join(" ", heard);
            if (text.Length == 0)
            {
                FailureUsed?.Invoke(this, EventArgs.Empty);
            }

            return new RecognitionResult
            {
                FinalText = text,
                IsFinal = true,
                Language = request.Language,
                Error = text.Length == 0 ? new RecognitionError { Category = SpeechErrorCategory.NoSpeech } : null,
            };
        }

        private static RecognitionResult Failure(RecognitionRequest request, SimulatedMicOutcome outcome)
        {
            var error = new RecognitionError();
            switch (outcome)
            {
                case SimulatedMicOutcome.MicrophoneUnavailable:
                    error.Category = SpeechErrorCategory.AudioCaptureFailed;
                    break;
                case SimulatedMicOutcome.PermissionDenied:
                    error.Category = SpeechErrorCategory.PermissionDenied;
                    break;
                case SimulatedMicOutcome.NetworkFailed:
                    error.Category = SpeechErrorCategory.NetworkFailed;
                    break;
                case SimulatedMicOutcome.LanguageUnsupported:
                    error.Category = SpeechErrorCategory.LanguageUnsupported;
                    error.UnsupportedLanguage = request.Language;
                    break;
                default:
                    error.Category = SpeechErrorCategory.Unknown;
                    error.Message = "The simulated recognizer failed.";
                    break;
            }

            return new RecognitionResult { IsFinal = true, Language = request.Language, Error = error };
        }
    }

    /// <summary>
    /// A speech synthesizer that needs no voice. It "speaks" by waiting a moment per word and reports the word it has reached,
    /// so the voice mode caption follows it.
    /// </summary>
    public sealed class SimulatedSynthesizer : ISpeechSynthesizerAdapter
    {
        /// <inheritdoc/>
        public string AdapterId => "sample-simulated-synthesizer";

        /// <inheritdoc/>
        public bool IsAvailable => true;

        /// <inheritdoc/>
        public async Task<SynthesisResult> SynthesizeAsync(SynthesisRequest request, CancellationToken cancellationToken)
        {
            try
            {
                foreach (Match word in Regex.Matches(request.Text ?? string.Empty, @"\S+"))
                {
                    request.ProgressCallback?.Report(new SpeechProgress
                    {
                        CharacterPosition = word.Index,
                        CharacterCount = word.Length,
                        Text = word.Value,
                    });
                    await Task.Delay(60 + word.Length * 40, cancellationToken);
                }

                return new SynthesisResult { Completed = true };
            }
            catch (OperationCanceledException)
            {
                return new SynthesisResult { Completed = false };
            }
        }

        /// <inheritdoc/>
        public IEnumerable<VoiceInfo> GetAvailableVoices(string language)
        {
            return new[] { new VoiceInfo { Id = "sample-voice", Name = "Sample voice", Language = language ?? "en-US" } };
        }
    }
}

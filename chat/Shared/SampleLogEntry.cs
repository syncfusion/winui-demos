using System;

namespace Syncfusion.ChatDemos.WinUI
{
    /// <summary>One line of a sample's event log, shown next to the chat so readers can see which control event fired.</summary>
    public sealed class SampleLogEntry
    {
        public SampleLogEntry(string text)
        {
            Time = DateTime.Now;
            Text = text;
        }

        public DateTime Time { get; }

        public string Text { get; }

        public string Display => $"{Time:HH:mm:ss}  {Text}";
    }

    /// <summary>A label and value pair for a diagnostics list.</summary>
    public sealed class DiagnosticsRow
    {
        public DiagnosticsRow(string label, string value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }

        public string Value { get; }
    }
}

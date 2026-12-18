using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the AgentTrace sample.</summary>
    public sealed partial class AgentTracePage : Page
    {
        public AgentTracePage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void Trace_Opening(object sender, AgentTraceOpeningEventArgs e)
        {
        }

        private void Trace_Opened(object sender, AgentTraceEventArgs e)
        {
        }

        private void Trace_SpanToggled(object sender, AgentTraceSpanEventArgs e)
        {
        }

        private void Trace_SpanDetailsOpened(object sender, AgentTraceSpanEventArgs e)
        {
        }

        private void Trace_Closed(object sender, AgentTraceClosedEventArgs e)
        {
        }

        private void OpenTrace_Click(object sender, RoutedEventArgs e)
        {
            // Open works only while the trace is shown and the control is loaded.
            traceView.ShowAgentTrace = true;
            if (!traceView.Open())
            {
            }
        }

        private void CloseTrace_Click(object sender, RoutedEventArgs e)
        {
            traceView.Close();
        }

        private void TraceOption_Changed(object sender, RoutedEventArgs e)
        {
            if (traceView == null)
            {
                return;
            }

            traceView.ShowAgentTraceContent = optTraceContent.IsChecked == true;
            traceView.ShowSlowestSpanMarker = optSlowest.IsChecked == true;
        }
    }
}

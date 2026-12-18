using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the CitationViewer sample.</summary>
    public sealed partial class CitationViewerPage : Page
    {
        public CitationViewerPage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void CitationSource_Changed(object sender, RoutedEventArgs e)
        {
            if (citations == null)
            {
                return;
            }

            // A list of sources wins over text. Clearing it makes the viewer read the links from the text again.
            citations.Sources = optExplicitSources.IsChecked == true ? ViewModel.CitationSources : null;
        }
    }
}

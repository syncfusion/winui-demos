using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the ModelSelector sample.</summary>
    public sealed partial class ModelSelectorPage : Page
    {
        private bool allowModelChange = true;

        public ModelSelectorPage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void AllowModelChange_Changed(object sender, RoutedEventArgs e)
        {
            allowModelChange = ((CheckBox)sender).IsChecked == true;
        }

        private void ModelSelector_ModelChanging(object sender, ModelSelectorChangingEventArgs e)
        {
            // ModelChanging can keep the current model, for example while a reply is running.
            e.Cancel = !allowModelChange;
        }

        private void ModelSelector_ModelChanged(object sender, ModelSelectorChangedEventArgs e)
        {
        }
    }
}

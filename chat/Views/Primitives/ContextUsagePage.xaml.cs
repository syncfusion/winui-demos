using Microsoft.UI.Xaml.Controls;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the ContextUsageIndicator sample.</summary>
    public sealed partial class ContextUsagePage : Page
    {
        public ContextUsagePage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void UsageSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (ViewModel != null)
            {
                ViewModel.SetIndicatorPercent(e.NewValue);
            }
        }
    }
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;
using System.Threading.Tasks;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the AgentPlanDock sample.</summary>
    public sealed partial class AgentPlanDockPage : Page
    {
        public AgentPlanDockPage()
        {
            this.InitializeComponent();
            this.Unloaded += (s, e) => ViewModel.StopActivity();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private async void ActivityResearch_Click(object sender, RoutedEventArgs e) => await RunActivityAsync("research");

        private async void ActivityFailure_Click(object sender, RoutedEventArgs e) => await RunActivityAsync("failure");

        private async Task RunActivityAsync(string kind)
        {
            try
            {
                await ViewModel.RunActivityAsync(kind);
            }
            catch (Exception ex)
            {
            }
        }

        private void ActivityStop_Click(object sender, RoutedEventArgs e) => ViewModel.StopActivity();

        private void ActivityClear_Click(object sender, RoutedEventArgs e) => ViewModel.ClearActivity();

        private void PlanMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (planDock == null || ((ComboBox)sender).SelectedItem is not ComboBoxItem item)
            {
                return;
            }

            planDock.DisplayMode = Enum.Parse<AgentActivityDisplayMode>((string)item.Tag);
        }
    }
}

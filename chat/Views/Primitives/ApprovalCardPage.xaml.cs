using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.Chat;
using System;

namespace Syncfusion.ChatDemos.WinUI.Views
{
    /// <summary>Code-behind for the ApprovalCard sample.</summary>
    public sealed partial class ApprovalCardPage : Page
    {
        public ApprovalCardPage()
        {
            this.InitializeComponent();
        }

        private PrimitivesViewModel ViewModel => (PrimitivesViewModel)this.DataContext;

        private void Approval_Approved(object sender, EventArgs e)
        {
            approvalResult.Text = "Approved. The host would now run the action.";
        }

        private void Approval_Rejected(object sender, EventArgs e)
        {
            approvalResult.Text = "Rejected. Nothing was changed.";
        }

        private void Approval_EditRequested(object sender, EventArgs e)
        {
            approvalResult.Text = "Edit requested. The host shows its own editor.";
        }

        private void ApprovalRisk_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (approval == null || ((ComboBox)sender).SelectedItem is not ComboBoxItem item)
            {
                return;
            }

            approval.Risk = Enum.Parse<ApprovalRisk>((string)item.Tag);
            approvalResult.Text = "Select Approve, Edit or Reject.";
        }
    }
}

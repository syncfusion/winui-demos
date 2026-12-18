namespace Syncfusion.KanbanDemos.WinUI
{
    using System;
    using Microsoft.UI.Xaml.Controls;

    /// <summary>
    /// Demonstrates layout virtualization in the Kanban control.
    /// </summary>
    public sealed partial class Virtualization : Page, IDisposable
    {
        #region Properties

        /// <summary>
        /// Gets or sets the instance of <see cref="VirtualizationViewModel"/> that serves as the data context for this page.
        /// </summary>
        public VirtualizationViewModel ViewModel { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Virtualization"/> class.
        /// </summary>
        public Virtualization()
        {
            this.InitializeComponent();
            this.ViewModel = this.DataContext as VirtualizationViewModel;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Releases the resources used by the page.
        /// </summary>
        public void Dispose()
        {
            this.ViewModel?.Dispose();
            this.ViewModel = null;
        }

        #endregion
    }
}

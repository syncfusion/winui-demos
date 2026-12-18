namespace Syncfusion.KanbanDemos.WinUI
{
    using System;
    using System.Collections.Generic;
    using Microsoft.UI.Xaml;
    using Microsoft.UI.Xaml.Controls;
    using Syncfusion.UI.Xaml.Kanban;

    /// <summary>
    /// Demonstrates searching and filtering cards in the Kanban control.
    /// </summary>
    public sealed partial class SearchAndFilterCards : Page, IDisposable
    {
        #region Properties

        /// <summary>
        /// Gets or sets the instance of <see cref="SearchAndFilterViewModel"/> that serves as the data context for this page.
        /// </summary>
        public SearchAndFilterViewModel ViewModel { get; set; }

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SearchAndFilterCards"/> class.
        /// </summary>
        public SearchAndFilterCards()
        {
            this.InitializeComponent();
            this.ViewModel = this.DataContext as SearchAndFilterViewModel;
            this.kanban.SearchFields = new List<string> { "Title", "Description", "Tags" };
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

        /// <summary>
        /// Rebuilds the Kanban filter criteria when the priority or status selection changes.
        /// </summary>
        /// <param name="sender">The object.</param>
        /// <param name="e">The selection changed event args.</param>
        private void OnFilterSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.kanban == null || this.PriorityComboBox == null || this.StatusComboBox == null)
            {
                return;
            }

            this.kanban.ClearFilters();
            this.AddFilter("IndicatorColorKey", this.PriorityComboBox);
            this.AddFilter("Category", this.StatusComboBox);
        }

        /// <summary>
        /// Adds a filter criterion for the selected value of the given combo box, ignoring "None".
        /// </summary>
        /// <param name="field">The card field to filter.</param>
        /// <param name="comboBox">The combo box holding the selected value.</param>
        private void AddFilter(string field, ComboBox comboBox)
        {
            var item = comboBox.SelectedItem as ComboBoxItem;
            string value = item?.Content as string;
            if (!string.IsNullOrEmpty(value) && value != "None")
            {
                this.kanban.Filters.Add(new KanbanFilterCriteria { Field = field, Value = value, Match = KanbanFilterMatch.Equals });
            }
        }

        /// <summary>
        /// Updates the Kanban search text as the user types.
        /// </summary>
        /// <param name="sender">The object.</param>
        /// <param name="e">The text changed event args.</param>
        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            this.kanban.SearchText = this.SearchTextBox.Text;
        }

        /// <summary>
        /// Clears all filters and the search text.
        /// </summary>
        /// <param name="sender">The object.</param>
        /// <param name="e">The routed event args.</param>
        private void OnResetButtonClicked(object sender, RoutedEventArgs e)
        {
            this.PriorityComboBox.SelectedIndex = 0;
            this.StatusComboBox.SelectedIndex = 0;
            this.SearchTextBox.Text = string.Empty;
            this.kanban.ClearFilters();
            this.kanban.ClearSearch();
        }

        #endregion
    }
}

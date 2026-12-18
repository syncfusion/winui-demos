using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Syncfusion.UI.Xaml.DataGrid;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;
using System.Reflection;
using Syncfusion.UI.Xaml.Grids;

namespace DataGrid
{
    /// <summary>
    /// Represents the class that helps to Search the Text in the DataGrid.
    /// </summary>
    [TemplatePart(Name = "PART_FindNextButton", Type = typeof(Button))]
    [TemplatePart(Name = "PART_FindPreviousButton", Type = typeof(Button))]
    [TemplatePart(Name = "PART_CloseButton", Type = typeof(Button))]
    [TemplatePart(Name = "PART_ApplyFilteringCheckBox", Type = typeof(CheckBox))]
    [TemplatePart(Name = "PART_ComboBox", Type = typeof(ComboBox))]
    [TemplatePart(Name = "PART_SearchTypeComboBox", Type = typeof(ComboBox))]
    [TemplatePart(Name = "PART_ClearButton", Type = typeof(Button))]
    [TemplatePart(Name = "PART_SearchTextBox", Type = typeof(TextBox))]
    [TemplatePart(Name = "PART_CaseSensitiveSearchCheckBox", Type = typeof(CheckBox))]
    [TemplatePart(Name = "PART_SarchControlRootBorder", Type = typeof(Border))]
    public class SearchControl : Control,IDisposable
    {
        #region Fields
        internal Button findNextButton;
        internal Button findPreviousButton;
        internal Button closeButton;
        internal TextBox searchTextBox;
        internal CheckBox applyFilterCheckBox;
        internal CheckBox caseSensitiveSearchCheckBox;
        internal ComboBox comboBox;
        internal ComboBox searchTypeComboBox;
        internal Border searchControlBorder;
        internal Button clearButton;
        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the DataGrid for the corresponding search operation.
        /// </summary>
        public SfDataGrid DataGrid
        {
            get { return (SfDataGrid)GetValue(DataGridProperty); }
            set { SetValue(DataGridProperty, value); }
        }
        public static readonly DependencyProperty DataGridProperty =
            DependencyProperty.Register("DataGrid", typeof(SfDataGrid), typeof(SearchControl), new PropertyMetadata(null));

        #endregion

        #region Ctor

        public SearchControl()
        {
            this.DefaultStyleKey = typeof(SearchControl);
        }

        public SearchControl(SfDataGrid datagrid)
        {
            DataGrid = datagrid;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Gets the DetailsViewDefinition index of the given DataGrid.
        /// </summary>
        /// <param name="dataGrid">The SfDataGrid</param>
        /// <param name="actualRowIdx"></param>
        /// <returns>Returns the DetailsView Index</returns>
        private int GetDetailsViewDefinitionIndex(SfDataGrid dataGrid, int actualRowIdx)
        {
            var counter0 = 0;
            for (int i = actualRowIdx; i > 0; i--)
            {
                if (!dataGrid.IsInDetailsViewIndex(i))
                {
                    break;
                }
                counter0++;
            }
            return counter0;
        }

        /// <summary>
        /// Used to decide whether open or close the Search Control.
        /// </summary>
        /// <param name="visible">Used to set whether we need to set visible for SearchCotrol or not.</param>
        internal void UpdateSearchControlVisiblity(bool visible)
        {
            this.ApplyTemplate();
            if (visible)
            {
                this.Visibility = Visibility.Visible;
                this.searchTextBox.Focus(FocusState.Programmatic);
                
                if (this.DataGrid.SelectedDetailsViewGrid != null)
                {
                    var detailsViewIndex = this.DataGrid.GetGridDetailsViewRowIndex(this.DataGrid.SelectedDetailsViewGrid as DetailsViewDataGrid);
                    comboBox.SelectedIndex = this.GetDetailsViewDefinitionIndex(this.DataGrid, detailsViewIndex - 1) + 1;
                }
                else
                    comboBox.SelectedIndex = 0;
            }
            else
            {
                this.Visibility = Visibility.Collapsed;
                this.searchTextBox.Text = "";
                this.DataGrid.SearchHelper.ClearSearch();
                this.DataGrid.Focus(FocusState.Programmatic);
            }
        }

        /// <summary>
        /// Builds the visual tree for the SearchControl when a template is applied.
        /// </summary>
        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            findNextButton = this.GetTemplateChild("PART_FindNextButton") as Button;
            findPreviousButton = this.GetTemplateChild("PART_FindPreviousButton") as Button;
            closeButton = this.GetTemplateChild("PART_CloseButton") as Button;
            clearButton = this.GetTemplateChild("PART_ClearButton") as Button;
            applyFilterCheckBox = this.GetTemplateChild("PART_ApplyFilteringCheckBox") as CheckBox;
            comboBox = this.GetTemplateChild("PART_ComboBox") as ComboBox;
            searchTypeComboBox = this.GetTemplateChild("PART_SearchTypeComboBox") as ComboBox;
            searchTextBox = this.GetTemplateChild("PART_SearchTextBox") as TextBox;
            searchControlBorder = this.GetTemplateChild("PART_SarchControlRootBorder") as Border;
            caseSensitiveSearchCheckBox = this.GetTemplateChild("PART_CaseSensitiveSearchCheckBox") as CheckBox;
            this.searchTextBox.Focus(FocusState.Programmatic);
            this.WireEvents();
        }

        #endregion

        #region Events

        /// <summary>
        /// Used to wire the events for searchcontrol.
        /// </summary>
        private void WireEvents()
        {
            findNextButton.Click += OnFindNextButtonClick;
            findPreviousButton.Click += OnFindPreviousButtonClick;
            closeButton.Click += OnCloseButtonClick;
            clearButton.Click += OnClearButtonClick;
            searchTextBox.TextChanged += OnTextChanged;
            applyFilterCheckBox.Click += OnApplyFilterCheckBoxClick;
            caseSensitiveSearchCheckBox.Click += OnCaseSensitiveSearchCheckBoxClick;
            comboBox.SelectionChanged += OnComboBoxSelectionChanged;
            searchTypeComboBox.SelectionChanged += OnSearchTypeComboBoxSelectionChanged;
            searchControlBorder.PreviewKeyDown += OnPreviewKeyDown;
        }

        /// <summary>Event handler that handle click event for clear the search.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnClearButtonClick(object sender, RoutedEventArgs e)
        {
            this.searchTextBox.Text = "";
            var item = this.comboBox.SelectedItem;
            if (item != null)
                this.GetDataGrid(item.ToString()).SearchHelper.ClearSearch();
        }

        /// <summary>Invoked when the <see cref="UIElement.PreviewKeyDown"/> attached event raised in SearchControl. </summary>
        /// <param name="e">The <see cref="KeyEventArgs"/> that contains the event data. </param>
        private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if ((e.Key == VirtualKey.F) && (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down)))
                UpdateSearchControlVisiblity(true);
            else if (e.Key == VirtualKey.Escape)
                UpdateSearchControlVisiblity(false);
        }

        /// <summary>Event handler to handle CaseSensitive search check box click.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnCaseSensitiveSearchCheckBoxClick(object sender, RoutedEventArgs e)
        {
            var item = this.comboBox.SelectedItem;
            if (item == null)
                return;
            var grid = this.GetDataGrid(item.ToString());
            grid.SearchHelper.AllowCaseSensitiveSearch = (bool)this.caseSensitiveSearchCheckBox.IsChecked;
        }

        /// <summary>
        /// Handles changes to the allow searching option.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        internal void OnAllowSearchingCheckBoxClick(object sender, RoutedEventArgs e)
        {
            if(this.comboBox != null)
            {
                var item = this.comboBox.SelectedItem;
                if (item == null)
                    return;
                var grid = this.GetDataGrid(item.ToString());
                DataGrid.SearchHelper.AllowSearching = (bool)(sender as CheckBox).IsChecked;
                if (DataGrid.DetailsViewDefinition.Count > 0 && DataGrid.DetailsViewDefinition[0] is GridViewDefinition definition)
                    definition.DataGrid.SearchHelper.AllowSearching = (bool)(sender as CheckBox).IsChecked;
                grid.SearchHelper.ClearSearch();
                grid.SearchHelper.Search(searchTextBox.Text);
            }
        }

        /// <summary>
        /// Handles the column search checkbox click and updates search settings for the selected data grid.
        /// </summary>
        /// <param name="sender">The control that raised the event.</param>
        /// <param name="e">The event data associated with the click.</param>
        internal void OnColumnSearchCheckBoxClick(object sender, RoutedEventArgs e)
        {
            if (comboBox?.SelectedItem is null)
                return;

            var grid = GetDataGrid(comboBox.SelectedItem.ToString());
            var allowSearching = (sender as CheckBox)?.IsChecked ?? false;

            UpdateColumnSearching(DataGrid, allowSearching);

            if (DataGrid.DetailsViewDefinition.Count > 0 && DataGrid.DetailsViewDefinition[0] is GridViewDefinition definition)
                UpdateColumnSearching(definition.DataGrid, allowSearching);

            grid.SearchHelper.ClearSearch();
            grid.SearchHelper.AllowFiltering = applyFilterCheckBox?.IsChecked ?? false;
            grid.SearchHelper.AllowCaseSensitiveSearch = caseSensitiveSearchCheckBox?.IsChecked ?? false;
            grid.SearchHelper.Search(searchTextBox.Text);
        }

        /// <summary>
        /// Updates column searching for the CustomerID column in the specified data grid.
        /// </summary>
        /// <param name="dataGrid">The data grid whose CustomerID column searching setting is updated.</param>
        /// <param name="allowSearching">A value indicating whether searching is allowed for the CustomerID column.</param>
        private static void UpdateColumnSearching(SfDataGrid dataGrid, bool allowSearching)
        {
            var column = dataGrid?.Columns?.FirstOrDefault(c => c.MappingName == "CustomerID");

            if (column != null)
                column.AllowSearching = allowSearching;
        }

        /// <summary>Event handler that handle the text value is changed event for SearchTextBox.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            var item = this.comboBox.SelectedItem;
            if (item == null)
                return;
            var grid = this.GetDataGrid(item.ToString());
            grid.SearchHelper.Search(searchTextBox.Text);
        }


        /// <summary>Event handler that handle click event for FindNext button.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnFindNextButtonClick(object sender, RoutedEventArgs e)
        {
            var item = this.comboBox.SelectedItem;
            if (item == null)
                return;
            var grid = this.GetDataGrid(item.ToString());
            grid.SearchHelper.FindNext(searchTextBox.Text);
        }


        /// <summary>Event handler that handle click event for FindPrevious button.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnFindPreviousButtonClick(object sender, RoutedEventArgs e)
        {
            var item = this.comboBox.SelectedItem;
            if (item == null)
                return;
            var grid = this.GetDataGrid(item.ToString());
            grid.SearchHelper.FindPrevious(searchTextBox.Text);
        }

        /// <summary>Event handler that handle click event for Close button.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            this.searchTextBox.Text = "";
            var item = this.comboBox.SelectedItem;
            if (item != null)
                this.GetDataGrid(item.ToString()).SearchHelper.ClearSearch();
            this.Visibility = Visibility.Collapsed;
            this.DataGrid.Focus(FocusState.Programmatic);
        }


        /// <summary>Event handler to handle ApplyFilter check box click.</summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnApplyFilterCheckBoxClick(object sender, RoutedEventArgs e)
        {
            var item = this.comboBox.SelectedItem;
            if (item == null)
                return;
            var grid = this.GetDataGrid(item.ToString());
            grid.SearchHelper.AllowFiltering = (bool)this.applyFilterCheckBox.IsChecked;
        }


        /// <summary>Event handler to handle selection changes in DataGrid combo box. </summary>
        /// <param name="sender">The sender is a source of the event object.</param>
        /// <param name="e">The <see cref="RoutedEventArgs"/> contains the event data.</param>
        private void OnComboBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if(e.AddedItems.Count == 0 || e.RemovedItems.Count == 0)
                return;
            var oldItem = e.RemovedItems[0];
            var newItem = e.AddedItems[0];
            if (oldItem == null || newItem == null)
                return;
            var oldGrid = this.GetDataGrid(oldItem.ToString());
            var newGrid = this.GetDataGrid(newItem.ToString());
            var searchTypeSelectedItem = this.searchTypeComboBox.SelectedItem;
            if (searchTypeSelectedItem != null)
                newGrid.SearchHelper.SearchType = GetSearchType(searchTypeSelectedItem.ToString());
            oldGrid.SearchHelper.ClearSearch();
            newGrid.SearchHelper.AllowFiltering = (bool)this.applyFilterCheckBox.IsChecked;
            newGrid.SearchHelper.AllowCaseSensitiveSearch = (bool)this.caseSensitiveSearchCheckBox.IsChecked;
            newGrid.SearchHelper.Search(searchTextBox.Text);
        }

        private void OnSearchTypeComboBoxSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count == 0 || e.RemovedItems.Count == 0)
                return;
            var newItem = this.searchTypeComboBox.SelectedItem;
            var item = this.comboBox.SelectedItem;
            if (item == null || newItem == null)
                return;
            var grid = GetDataGrid(item.ToString());
            grid.SearchHelper.ClearSearch();
            grid.SearchHelper.AllowFiltering = (bool)this.applyFilterCheckBox.IsChecked;
            grid.SearchHelper.AllowCaseSensitiveSearch = (bool)this.caseSensitiveSearchCheckBox.IsChecked;
            grid.SearchHelper.SearchType = GetSearchType(newItem.ToString());
            grid.SearchHelper.Search(searchTextBox.Text);
        }

        /// <summary>Method to return the DataGrid which Selected in the ComboBox.</summary>
        /// <param name="item">The item denotes the levels of DataGrid.</param>
        /// <returns>Returns which datagrid is selected in the combobox.</returns>
        private SfDataGrid GetDataGrid(string item)
        {
            switch (item)
            {
                case "First-Level Grid":
                    return (this.DataGrid.DetailsViewDefinition[0] as GridViewDefinition).DataGrid;
                default:
                    return this.DataGrid;
            }
        }

        private SearchType GetSearchType(string item)
        {
            switch (item)
            {
                case "StartsWith":
                    return SearchType.StartsWith;
                case "EndsWith":
                    return SearchType.EndsWith;
                default:
                    return SearchType.Contains;
            }
        }
        #endregion

        /// <summary>
        /// Used to unwire the wired events.
        /// </summary>
        private void UnWireEvents()
        {
            if (findNextButton != null)
                findNextButton.Click -= OnFindNextButtonClick;

            if (findPreviousButton != null)
                findPreviousButton.Click -= OnFindPreviousButtonClick;

            if (closeButton != null)
                closeButton.Click -= OnCloseButtonClick;

            if (searchTextBox != null)
                searchTextBox.TextChanged -= OnTextChanged;

            if (applyFilterCheckBox != null)
                applyFilterCheckBox.Click -= OnApplyFilterCheckBoxClick;

            if (comboBox != null)
                comboBox.SelectionChanged -= OnComboBoxSelectionChanged;

            if (searchTypeComboBox != null)
                searchTypeComboBox.SelectionChanged -= OnSearchTypeComboBoxSelectionChanged;

            if (searchControlBorder != null)
                searchControlBorder.PreviewKeyDown -= OnPreviewKeyDown;

            if (clearButton != null)
                clearButton.Click -= OnClearButtonClick;

            if (caseSensitiveSearchCheckBox != null)
                caseSensitiveSearchCheckBox.Click -= OnCaseSensitiveSearchCheckBoxClick;
        }

        /// <summary>
        /// Used to dispose the all unmanaged resources.
        /// </summary>
        public void Dispose()
        {
            this.UnWireEvents();
            this.DataGrid = null;
            this.findNextButton = null;
            this.findPreviousButton = null;
            this.closeButton = null;
            this.comboBox = null;
            this.searchTextBox = null;
            this.applyFilterCheckBox = null;
            this.caseSensitiveSearchCheckBox = null;
            this.clearButton = null;
            this.searchTypeComboBox = null;
        }
    }
    public static class SearchControlResource
    {
        public static ResourceDictionary Resource
        {
            get
            {
                string assemblyName = Assembly.GetEntryAssembly().GetName().Name;

                if (assemblyName.Equals("Syncfusion.SampleBrowser.WinUI"))
                {
                    return new ResourceDictionary { Source = new Uri("ms-appx:///DataGrid/Views/Resources/Search.xaml", UriKind.RelativeOrAbsolute) };
                }
                else
                {
                    return new ResourceDictionary { Source = new Uri("ms-appx:///Views/Resources/Search.xaml", UriKind.RelativeOrAbsolute) };
                }
            }
        }
    }
}

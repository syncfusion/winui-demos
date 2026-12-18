using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Syncfusion.UI.Xaml.DataGrid;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.System;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace DataGrid
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class SearchPanel : Page, IDisposable
    {
        public SearchPanel()
        {
            Resources.MergedDictionaries.Add(SearchControlResource.Resource);
            this.InitializeComponent();
            this.Loaded += OnPageLoaded;
            sfDataGrid.SearchHelper.AllowSearching = true;
            (this.sfDataGrid.DetailsViewDefinition[0] as GridViewDefinition).DataGrid.SearchHelper.AllowSearching = true;
            sfDataGrid.Columns["CustomerID"].AllowSearching = (bool)columnSearchCheckBox.IsChecked;
            (this.sfDataGrid.DetailsViewDefinition[0] as GridViewDefinition).DataGrid.Columns["CustomerID"].AllowSearching = (bool)columnSearchCheckBox.IsChecked;
        }

        /// <summary>Ctrl+F is handled at page level so it works regardless of which control has focus.</summary>
        private void OnSearchAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            searchControl.UpdateSearchControlVisiblity(true);
            args.Handled = true;
        }

        /// <summary>Closes the search panel when Escape is pressed while focus is in the grid.</summary>
        private void sfDataGrid_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Escape && searchControl.Visibility == Visibility.Visible)
            {
                searchControl.UpdateSearchControlVisiblity(false);
                e.Handled = true;
            }
        }

        private void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            // Loaded can fire before the window is active, so retry once the dispatcher is idle.
            if (!TrySetInitialFocus())
                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () => TrySetInitialFocus());
        }

        /// <summary>Puts focus on the grid (a real focus target with its own visuals) so Ctrl+F is routed through this page.</summary>
        private bool TrySetInitialFocus()
        {
            if (XamlRoot == null)
                return false;
            if (FocusManager.GetFocusedElement(XamlRoot) is DependencyObject focused && IsInsidePage(focused))
                return true;
            return sfDataGrid.Focus(FocusState.Programmatic);
        }

        /// <summary>True when the element is this page or one of its visual descendants.</summary>
        private bool IsInsidePage(DependencyObject element)
        {
            for (var current = element; current != null; current = VisualTreeHelper.GetParent(current))
            {
                if (ReferenceEquals(current, this))
                    return true;
            }
            return false;
        }

        private void OnShowSearchPanel(object sender, RoutedEventArgs e)
        {
            searchControl.UpdateSearchControlVisiblity(true);
        }

        private void OnAllowSearchingCheckBox(object sender, RoutedEventArgs e)
        {
            if(searchControl.Visibility == Visibility.Visible)
                searchControl.OnAllowSearchingCheckBoxClick(sender, e);
            else
            {
                sfDataGrid.SearchHelper.AllowSearching = (bool)allowSearchingCheckBox.IsChecked;
                (this.sfDataGrid.DetailsViewDefinition[0] as GridViewDefinition).DataGrid.SearchHelper.AllowSearching = (bool)allowSearchingCheckBox.IsChecked;
            }
        }

        private void OnColumnSearchCheckBox(object sender, RoutedEventArgs e)
        {
            if (searchControl.Visibility == Visibility.Visible)
                searchControl.OnColumnSearchCheckBoxClick(sender, e);
            else
            {
                sfDataGrid.Columns["CustomerID"].AllowSearching = (bool)columnSearchCheckBox.IsChecked;
                (this.sfDataGrid.DetailsViewDefinition[0] as GridViewDefinition).DataGrid.Columns["CustomerID"].AllowSearching = (bool)columnSearchCheckBox.IsChecked;
            }
        }

        /// <summary>
        /// Used to dispose the all unmanaged resources.
        /// </summary>
        public void Dispose()
        {
            this.Loaded -= OnPageLoaded;
            this.sfDataGrid.KeyDown -= sfDataGrid_KeyDown;
            this.KeyboardAccelerators.Clear();
            this.Resources.Clear();
            this.allowSearchingCheckBox.Click -= OnAllowSearchingCheckBox;
            this.columnSearchCheckBox.Click -= OnColumnSearchCheckBox;
            this.searchPanelButton.Click -= OnShowSearchPanel;
            if (this.sfDataGrid != null)
            {
                this.sfDataGrid.Dispose();
            }
            if(this.searchControl != null)
            {
                this.searchControl.Dispose();
                this.searchControl = null;
            }
            if(this.allowSearchingCheckBox != null)
                this.allowSearchingCheckBox = null;
            if(this.columnSearchCheckBox != null)
                this.columnSearchCheckBox = null;
            if(this.searchPanelButton != null)
                this.searchPanelButton = null;
        }
    }
}

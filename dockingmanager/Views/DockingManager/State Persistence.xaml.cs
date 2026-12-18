using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Syncfusion.DockingManagerDemos.WinUI.Views.DockingManager
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class State_Persistence : Page
    {
        private readonly string layoutPath =
    Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DockLayout.xml");
        public State_Persistence()
        {
            InitializeComponent();
        }
#pragma warning disable
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            using (FileStream stream = File.Create(layoutPath))
            {
                dockingManager.SaveLayout(stream);
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            if (!File.Exists(layoutPath))
            {
                return;
            }

            using (FileStream stream = File.OpenRead(layoutPath))
            {
                dockingManager.LoadLayout(stream);
            }
        }
#pragma warning restore
    }
}

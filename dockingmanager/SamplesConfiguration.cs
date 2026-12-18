#region Copyright Syncfusion® Inc. 2001-2026.
// Copyright Syncfusion® Inc. 2001-2026. All rights reserved.
// Use of this code is subject to the terms of our license.
// A copy of the current license can be obtained at any time by e-mailing
// licensing@syncfusion.com. Any infringement will be prosecuted under
// applicable laws.
#endregion
using Syncfusion.DemosCommon.WinUI;
using System;
using System.Collections.Generic;

namespace Syncfusion.DockingManagerDemos.WinUI
{
    public class SamplesConfiguration
    {
        public SamplesConfiguration()
        {
            DemoInfo dockingManagerGettingStartedDemo = new DemoInfo()
            {
                Name = "Getting Started",
                Category = "DockingManager",
                Description = "This sample showcases the DockingManager control with basic functionalities.",
                DemoView = typeof(Views.DockingManager.GettingStartedView),
            };

            DemoInfo dockingManagerDockHintsRestrictionDemo = new DemoInfo()
            {
                Name = "DockHints Restriction",
                Category = "DockingManager",
                Description = "This sample showcases how to restrict the specific DockAbility of child window when it is moved to the client area in the DockingManager.",
                DemoView = typeof(Views.DockingManager.DockHints_Restriction),
                DemoType = DemoTypes.New
            };

            DemoInfo TabbedWindowDemo = new DemoInfo()
            {
                Name = "Tabbed Windows",
                Category = "DockingManager",
                Description = "This sample showcases how to organize multiple dock windows in a tabbed interface.",
                DemoView = typeof(Views.DockingManager.Tabbed_Windows),
                DemoType = DemoTypes.New
            };

            DemoInfo DocumentDemo = new DemoInfo()
            {
                Name = "Document Interface",
                Category = "DockingManager",
                Description = "This sample showcases document-style window management using the DockingManager control.",
                DemoView = typeof(Views.DockingManager.Document_Interface),
                DemoType = DemoTypes.New
            };

            DemoInfo AutoHiddenDemo = new DemoInfo()
            {
                Name = "AutoHide Windows",
                Category = "DockingManager",
                Description = "This sample showcases the auto-hide functionality for dockable windows in DockingManager.",
                DemoView = typeof(Views.DockingManager.AutoHidden_Windows),
                DemoType = DemoTypes.New
            };

            DemoInfo LocalizationDemo = new DemoInfo()
            {
                Name = "Localization",
                Category = "DockingManager",
                Description = "This sample showcases how to localize DockingManager UI elements and resources.",
                DemoView = typeof(Views.DockingManager.Localization),
                DemoType = DemoTypes.New
            };

            DemoInfo StatePersistenceDemo = new DemoInfo()
            {
                Name = "State Persistence",
                Category = "DockingManager",
                Description = "This sample showcases how to save and restore DockingManager layout state.",
                DemoView = typeof(Views.DockingManager.State_Persistence),
                DemoType = DemoTypes.New
            };
            var dockingManager = new ControlInfo()
            {
                Control = DemoControl.SfDockingManager,
                ControlCategory = ControlCategory.Layout,
                ControlBadge = ControlBadge.Updated,
                Description = "The WinUI DockingManager control provides an interface to create Visual Studio-like dockable windows in your applications.",
                Glyph = "\uE72b",
                ImageSource = "DockingManager.png",
            };
            dockingManager.Demos.Add(dockingManagerGettingStartedDemo);
            dockingManager.Demos.Add(dockingManagerDockHintsRestrictionDemo);
            dockingManager.Demos.Add(TabbedWindowDemo);
            dockingManager.Demos.Add(DocumentDemo);
            dockingManager.Demos.Add(AutoHiddenDemo);
            dockingManager.Demos.Add(LocalizationDemo);
            dockingManager.Demos.Add(StatePersistenceDemo);

            var controlInfos = new List<ControlInfo>()
            {
                dockingManager,
            };
            DemoHelper.ControlInfos.AddRange(controlInfos);
        }
    }
}
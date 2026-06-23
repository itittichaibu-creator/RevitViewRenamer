using System;
using System.Reflection;
using Autodesk.Revit.UI;

namespace RevitViewRenamer_R24
{
    public class App : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            string tabName = "MTC Tools";
            string panelName = "Tools";

            // Create a custom ribbon tab
            try
            {
                application.CreateRibbonTab(tabName);
            }
            catch (Exception)
            {
                // Tab might already exist if other plugins use the same tab name
            }

            // Create or get the ribbon panel
            RibbonPanel? panel = null;
            var panels = application.GetRibbonPanels(tabName);
            foreach (var p in panels)
            {
                if (p.Name == panelName)
                {
                    panel = p;
                    break;
                }
            }

            if (panel == null)
            {
                panel = application.CreateRibbonPanel(tabName, panelName);
            }

            // Get dll assembly path
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // Create push button for the command
            PushButtonData buttonData = new PushButtonData(
                "cmdViewRenamer",
                "View\nRenamer",
                assemblyPath,
                "RevitViewRenamer_R24.Command");

            buttonData.ToolTip = "Rename views in the project.";

            // Add button to the panel
            panel.AddItem(buttonData);

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}

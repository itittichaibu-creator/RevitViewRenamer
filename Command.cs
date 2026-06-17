using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitViewRenamer_R24.UI;

namespace RevitViewRenamer_R24
{
    [Transaction(TransactionMode.Manual)]
    public class Command : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Document doc = uidoc.Document;

            // Show the WPF Window
            var window = new RenamerWindow(doc);
            
            // Set the owner to Revit's main window handle for proper behavior
            var process = System.Diagnostics.Process.GetCurrentProcess();
            new System.Windows.Interop.WindowInteropHelper(window).Owner = process.MainWindowHandle;

            window.ShowDialog();

            return Result.Succeeded;
        }
    }
}

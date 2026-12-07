using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace PluginsManager
{
    [Transaction(TransactionMode.Manual)]
    public class PluginManager : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Logger.Clear();
            Logger.Info("main", "Открытие встроенной панели Plugins Manager");
            UIApplication uiApp = commandData.Application;

            App.Coordinator.EnsureInitialized(uiApp);
            if (DockablePane.PaneExists(App.MainPaneId))
            {
                DockablePane pane = uiApp.GetDockablePane(App.MainPaneId);
                pane.Show();
            }

            IsDebugWindow.Show();
            return Result.Succeeded;
        }
    }

    [Transaction(TransactionMode.Manual)]
    public class OpenFavoritesCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            App.Coordinator.EnsureInitialized(uiApp);

            if (DockablePane.PaneExists(App.FavoritesPaneId))
            {
                DockablePane pane = uiApp.GetDockablePane(App.FavoritesPaneId);
                if (pane.IsShown())
                {
                    pane.Hide();
                }
                else
                {
                    pane.Show();
                }
            }

            return Result.Succeeded;
        }
    }
}

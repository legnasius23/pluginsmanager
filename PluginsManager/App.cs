using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace PluginsManager
{
    internal class App : IExternalApplication
    {
        private static AddInId addinId = new AddInId(new Guid(Const.AppProperties.Guid));

        public static readonly DockablePaneId MainPaneId =
            new DockablePaneId(new Guid("7E2A5C4D-9B10-4D3E-A1F2-88C4B9E10234"));

        public static readonly DockablePaneId FavoritesPaneId =
            new DockablePaneId(new Guid("9D4B1F6A-2E8C-4A77-9C3B-12F5E8D40911"));

        public static PaneCoordinator Coordinator { get; private set; }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }

        public Result OnStartup(UIControlledApplication application)
        {
            Coordinator = new PaneCoordinator();
            application.RegisterDockablePane(MainPaneId, "Plugins Manager", Coordinator.MainPane);
            application.RegisterDockablePane(FavoritesPaneId, "Избранные плагины", Coordinator.FavoritesPane);
            Coordinator.TryInitializeOnStartup();

            RibbonPanel panel = application.CreateRibbonPanel(Const.AppProperties.PanelName);
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            var btnDataPluginManager = new PushButtonData(
                Const.AppProperties.ButtonNamePluginsManager,
                Const.AppProperties.ButtonNamePluginsManager,
                assemblyPath,
                Const.AppProperties.AssemblyNamePluginsManager);
            var btnFamilyCatalog = panel.AddItem(btnDataPluginManager) as PushButton;
            btnFamilyCatalog.LargeImage = GetImageFromResources(Const.AppProperties.LargeImagePluginsManager);
            btnFamilyCatalog.Image = GetImageFromResources(Const.AppProperties.SmallImagePluginsManager);

            var btnDataFavorites = new PushButtonData(
                Const.AppProperties.ButtonNameFavorites,
                Const.AppProperties.ButtonNameFavorites,
                assemblyPath,
                Const.AppProperties.AssemblyNameFavorites);
            var btnFavorites = panel.AddItem(btnDataFavorites) as PushButton;
            btnFavorites.LargeImage = GetImageFromResources(Const.AppProperties.LargeImagePluginsManager);
            btnFavorites.Image = GetImageFromResources(Const.AppProperties.SmallImagePluginsManager);

            var btnDataAllCommandsInFolder = new PushButtonData(
                Const.AppProperties.ButtonNameCommandinFolder,
                Const.AppProperties.ButtonNameCommandinFolder,
                assemblyPath,
                Const.AppProperties.AssemblyNameCommandinFolder);
            var btnAllCommandsInFolder = panel.AddItem(btnDataAllCommandsInFolder) as PushButton;
            btnAllCommandsInFolder.LargeImage = GetImageFromResources(Const.AppProperties.LargeImageCommandinFolder);
            btnAllCommandsInFolder.Image = GetImageFromResources(Const.AppProperties.SmallImageCommandinFolder);

            return Result.Succeeded;
        }

        public BitmapImage GetImageFromResources(string resourceName)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using (Stream stream = assembly.GetManifestResourceStream($"{resourceName}"))
            {
                if (stream is null)
                {
                    throw new ArgumentException($"Ресурс '{resourceName}' не найден.");
                }

                var bitmap = new BitmapImage();

                bitmap.BeginInit();
                bitmap.StreamSource = stream;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                return bitmap;
            }
        }
    }
}

using Autodesk.Revit.UI;
using System;
using System.Windows.Controls;

namespace PluginsManager.UI
{
    public partial class FavoritesPaneView : UserControl, IDockablePaneProvider
    {
        public event EventHandler<CommandViewItem> RunCommandRequested;

        public FavoritesPaneView()
        {
            InitializeComponent();
        }

        public void SetupDockablePane(DockablePaneProviderData data)
        {
            data.FrameworkElement = this;
            data.InitialState = new DockablePaneState
            {
                DockPosition = DockPosition.Top,
                MinimumWidth = 200,
                MinimumHeight = 44
            };
        }

        private void FavoriteCommandButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Button button = sender as Button;
            CommandViewItem item = button?.CommandParameter as CommandViewItem;
            if (item == null) return;

            RunCommandRequested?.Invoke(this, item);
        }
    }
}

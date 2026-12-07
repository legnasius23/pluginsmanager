using Autodesk.Revit.UI;
using System;
using System.Windows;
using System.Windows.Controls;

namespace PluginsManager.UI
{
    public partial class MainPaneView : UserControl, IDockablePaneProvider
    {
        public event EventHandler<CommandViewItem> RunCommandRequested;
        public event EventHandler<CommandViewItem> ToggleFavoriteRequested;

        public MainPaneView()
        {
            InitializeComponent();
            BtnDiagnostics.Click += (s, e) =>
            {
                DiagnosticsPanel.Visibility = DiagnosticsPanel.Visibility == Visibility.Visible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            };
        }

        public void SetupDockablePane(DockablePaneProviderData data)
        {
            data.FrameworkElement = this;
            data.InitialState = new DockablePaneState
            {
                DockPosition = DockPosition.Right,
                MinimumWidth = 280
            };
        }

        private void RunCommandButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            CommandViewItem item = button?.CommandParameter as CommandViewItem;
            if (item == null) return;

            RunCommandRequested?.Invoke(this, item);
        }

        private void ToggleFavoriteButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            CommandViewItem item = button?.CommandParameter as CommandViewItem;
            if (item == null) return;

            ToggleFavoriteRequested?.Invoke(this, item);
        }
    }
}

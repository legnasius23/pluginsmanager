using System;
using System.Windows;
using System.Windows.Controls;

namespace PluginsManager.UI
{
    public partial class MainWindow : Window
    {
        public event EventHandler<CommandViewItem> RunCommandRequested;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void RunCommandButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            CommandViewItem item = button?.CommandParameter as CommandViewItem;
            if (item == null) return;

            RunCommandRequested?.Invoke(this, item);
        }
    }
}

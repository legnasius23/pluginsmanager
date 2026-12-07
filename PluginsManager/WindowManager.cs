using Autodesk.Revit.UI;
using PluginsManager.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using static PluginsManager.Const;

namespace PluginsManager
{
    public class WindowManager
    {
        public ExternalEvent External_event { get; set; }
        public MainWindow Window { get; set; }
        public CommandManager Command_manager { get; set; }
        public UIApplication UiApp { get; set; }

        private readonly Dictionary<string, List<CommandViewItem>> _tabItemsCache =
            new Dictionary<string, List<CommandViewItem>>();

        public WindowManager(CommandManager command_manager, UIApplication uiApp)
        {
            Command_manager = command_manager;
            UiApp = uiApp;
            External_event = Command_manager.ExternalEvent;

            MainWindow window = new MainWindow();
            Window = window;

            window.BtnSelectFolder.Click += (s, e) => ChangeFolder();
            window.BtnRefresh.Click += (s, e) => Refrash();
            window.CategoriesTabControl.SelectionChanged += (s, e) => UpdateCommandList();
            window.SearchTextBox.TextChanged += (s, e) => UpdateCommandList();
            window.CommandsListBox.SelectionChanged += CommandsListBox_SelectionChanged;
            window.RunCommandRequested += Window_RunCommandRequested;

            CreateTabs();
            window.ShowDialog();
        }

        private void ChangeFolder()
        {
            Logger.Separator();
            Logger.Info("ChangeFolder", $"Изменение пути к корневой папке...");
            var dialogResult = UserConfig.SetPathToUserConfigFileDialog();
            if (dialogResult)
            {
                UserConfig.GetUserSettings();
                CommandConfig.CreateConfigFile();
                CommandConfig.GetDllSettings();
                Dllmanager.CopyDll();
                Command_manager.Refresh(PathManager.tempDllDir);
                CreateTabs();
            }
        }

        private void Refrash()
        {
            Logger.Separator();
            Logger.Info("ChangeFolder", $"Обновление...");
            TempFiles.CopyToTemp(PathManager.sourceDir);
            CommandConfig.GetDllSettings();
            Dllmanager.CopyDll();
            Command_manager.Refresh(PathManager.tempDllDir);
            CreateTabs();
        }

        private void Window_RunCommandRequested(object sender, CommandViewItem item)
        {
            if (item == null) return;
            item.RunState = "Running";
            GlobComandName.Name = item.Code;
            External_event.Raise();
            Window.Close();
        }

        private void CommandsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CommandViewItem selected = Window.CommandsListBox.SelectedItem as CommandViewItem;
            if (selected == null)
            {
                Window.SelectedCommandTitle.Text = "Информация";
                Window.SelectedCommandDescription.Text = "Выберите команду из списка, чтобы увидеть её описание.";
                return;
            }

            Window.SelectedCommandTitle.Text = selected.Name;
            Window.SelectedCommandDescription.Text = string.IsNullOrWhiteSpace(selected.Description)
                ? "Описание отсутствует."
                : selected.Description;
        }

        public void CreateTabs()
        {
            Logger.Info("CreateTabs", $"Отрисовка вкладок...");
            Window.CategoriesTabControl.Items.Clear();
            _tabItemsCache.Clear();

            if (Command_manager.CommandsDictionary != null)
            {
                bool isManager = string.Equals(
                    UserConfig.post,
                    UserConfigFile.ManagerPost,
                    StringComparison.InvariantCultureIgnoreCase);

                foreach (var tab in Command_manager.CommandsDictionary)
                {
                    Logger.Info("CreateTabs", $"Вкладка {tab}");
                    if (isManager)
                    {
                        Logger.Info("CreateTabs", $"Роль пользователя {UserConfig.post}, добавляем вкладки с '#'");
                        if (!UserConfig.exceptionTabs.Contains(tab.Key))
                        {
                            AddTab(tab.Key, tab.Value);
                        }
                    }
                    else
                    {
                        if (!UserConfig.exceptionTabs.Contains(tab.Key) & !tab.Key.Contains('#'))
                        {
                            AddTab(tab.Key, tab.Value);
                        }
                    }
                }
            }

            if (Window.CategoriesTabControl.Items.Count > 0)
            {
                Window.CategoriesTabControl.SelectedIndex = 0;
            }
            UpdateCommandList();
        }

        private void AddTab(string tabName, List<Command> commands)
        {
            _tabItemsCache[tabName] = commands.Select(cmd => new CommandViewItem(cmd)).ToList();
            Window.CategoriesTabControl.Items.Add(new TabItem { Header = tabName });
        }

        private void UpdateCommandList()
        {
            TabItem selectedTab = Window.CategoriesTabControl.SelectedItem as TabItem;
            string tabName = selectedTab?.Header as string;
            if (string.IsNullOrEmpty(tabName) || !_tabItemsCache.TryGetValue(tabName, out List<CommandViewItem> items))
            {
                Window.CommandsListBox.ItemsSource = null;
                return;
            }

            string query = Window.SearchTextBox.Text?.Trim();
            if (string.IsNullOrEmpty(query))
            {
                Window.CommandsListBox.ItemsSource = items;
            }
            else
            {
                Window.CommandsListBox.ItemsSource = items
                    .Where(item => !string.IsNullOrEmpty(item.Name) &&
                                   item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
            }

            Window.SelectedCommandTitle.Text = "Информация";
            Window.SelectedCommandDescription.Text = "Выберите команду из списка, чтобы увидеть её описание.";
        }
    }
}

using Autodesk.Revit.UI;
using PluginsManager.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using static PluginsManager.Const;

namespace PluginsManager
{
    /// <summary>
    /// Координатор встроенных панелей Revit (основной диспетчер и компактное избранное).
    /// </summary>
    public class PaneCoordinator
    {
        private const string FavoritesTabName = "★ Избранное";

        public MainPaneView MainPane { get; }
        public FavoritesPaneView FavoritesPane { get; }
        public CommandManager CommandManager { get; private set; }

        private readonly Dictionary<string, List<CommandViewItem>> _tabItemsCache =
            new Dictionary<string, List<CommandViewItem>>();
        private readonly List<CommandViewItem> _allItems = new List<CommandViewItem>();
        private bool _initialized;

        public PaneCoordinator()
        {
            MainPane = new MainPaneView();
            FavoritesPane = new FavoritesPaneView();

            MainPane.BtnSelectFolder.Click += (s, e) => ChangeFolder();
            MainPane.BtnRefresh.Click += (s, e) => RefreshAll();
            MainPane.BtnCompactMode.Click += (s, e) => SwitchToCompactFavorites();
            MainPane.CategoriesTabControl.SelectionChanged += (s, e) => UpdateCommandList();
            MainPane.SearchTextBox.TextChanged += (s, e) => UpdateCommandList();
            MainPane.CommandsListBox.SelectionChanged += CommandsListBox_SelectionChanged;
            MainPane.RunCommandRequested += OnRunCommandRequested;
            MainPane.ToggleFavoriteRequested += OnToggleFavoriteRequested;

            FavoritesPane.BtnRefresh.Click += (s, e) => RefreshAll();
            FavoritesPane.BtnExpandMain.Click += (s, e) => SwitchToMainPane();
            FavoritesPane.BtnOpenMainFromEmpty.Click += (s, e) => SwitchToMainPane();
            FavoritesPane.RunCommandRequested += OnRunCommandRequested;
        }

        public void TryInitializeOnStartup()
        {
            if (_initialized) return;

            try
            {
                PathManager.Init();
                UserConfig.Init();
                TempFiles.Init();
                FavoritesConfig.Load();

                if (UserConfig.TryLoadExistingSettings())
                {
                    CommandConfig.GetDllSettings();
                    Dllmanager.LoadDllListFromXml();
                    CommandManager = new CommandManager(null, PathManager.tempDllDir);
                    _initialized = true;
                    RebuildViews();
                }
                else
                {
                    CommandManager = new CommandManager(null, PathManager.tempDllDir);
                    _initialized = true;
                    ShowEmptyFolderPrompt();
                }
            }
            catch (Exception ex)
            {
                Logger.Warning("PaneCoordinator", $"Отложенная инициализация: {ex.Message}");
            }
        }

        public void EnsureInitialized(UIApplication uiApp)
        {
            if (CommandManager != null && CommandManager.UiApp == null && uiApp != null)
            {
                CommandManager.UiApp = uiApp;
            }

            if (_initialized) return;

            PathManager.Init();
            UserConfig.Init();
            TempFiles.Init();
            FavoritesConfig.Load();

            if (UserConfig.TryLoadExistingSettings())
            {
                CommandConfig.GetDllSettings();
                Dllmanager.LoadDllListFromXml();
            }

            CommandManager = new CommandManager(uiApp, PathManager.tempDllDir);
            _initialized = true;
            RebuildViews();
        }

        private void ChangeFolder()
        {
            Logger.Separator();
            Logger.Info("ChangeFolder", "Изменение пути к корневой папке...");
            if (UserConfig.SetPathToUserConfigFileDialog())
            {
                UserConfig.TryLoadExistingSettings();
                CommandConfig.CreateConfigFile();
                CommandConfig.GetDllSettings();
                Dllmanager.CopyDll();
                EnsureCommandManager();
                CommandManager.Refresh(PathManager.tempDllDir);
                RebuildViews();
            }
        }

        private void RefreshAll()
        {
            Logger.Separator();
            Logger.Info("RefreshAll", "Обновление...");
            if (string.IsNullOrWhiteSpace(PathManager.sourceDir) || !System.IO.Directory.Exists(PathManager.sourceDir))
            {
                ChangeFolder();
                return;
            }

            TempFiles.CopyToTemp(PathManager.sourceDir);
            CommandConfig.GetDllSettings();
            Dllmanager.CopyDll();
            EnsureCommandManager();
            CommandManager.Refresh(PathManager.tempDllDir);
            RebuildViews();
        }

        private void EnsureCommandManager()
        {
            if (CommandManager == null)
            {
                CommandManager = new CommandManager(null, PathManager.tempDllDir);
            }
        }

        private void OnRunCommandRequested(object sender, CommandViewItem item)
        {
            if (item == null || CommandManager?.ExternalEvent == null) return;

            item.RunState = "Running";
            GlobComandName.Name = item.Code;
            var dispatcher = MainPane.Dispatcher;

            CommandManager.EventHandler.PendingCommandCompleted = () =>
            {
                dispatcher.BeginInvoke(new Action(() =>
                {
                    item.RunState = "Idle";
                }));
            };

            CommandManager.ExternalEvent.Raise();
        }

        private void OnToggleFavoriteRequested(object sender, CommandViewItem item)
        {
            if (item == null) return;

            bool isNowFavorite = FavoritesConfig.Toggle(item.Code);
            foreach (CommandViewItem cached in _allItems)
            {
                if (string.Equals(cached.Code, item.Code, StringComparison.OrdinalIgnoreCase))
                {
                    cached.IsFavorite = isNowFavorite;
                }
            }

            RefreshFavoritesViews();
        }

        private void SwitchToCompactFavorites()
        {
            QueuePaneSwitch(app =>
            {
                if (DockablePane.PaneExists(App.MainPaneId))
                {
                    app.GetDockablePane(App.MainPaneId).Hide();
                }
                if (DockablePane.PaneExists(App.FavoritesPaneId))
                {
                    app.GetDockablePane(App.FavoritesPaneId).Show();
                }
            });
        }

        private void SwitchToMainPane()
        {
            QueuePaneSwitch(app =>
            {
                if (DockablePane.PaneExists(App.FavoritesPaneId))
                {
                    app.GetDockablePane(App.FavoritesPaneId).Hide();
                }
                if (DockablePane.PaneExists(App.MainPaneId))
                {
                    app.GetDockablePane(App.MainPaneId).Show();
                }
            });
        }

        private void QueuePaneSwitch(Action<UIApplication> action)
        {
            if (CommandManager?.ExternalEvent == null || CommandManager.EventHandler == null) return;
            CommandManager.EventHandler.PendingUiAction = action;
            CommandManager.ExternalEvent.Raise();
        }

        private void CommandsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CommandViewItem selected = MainPane.CommandsListBox.SelectedItem as CommandViewItem;
            if (selected == null)
            {
                MainPane.SelectedCommandTitle.Text = "Информация";
                MainPane.SelectedCommandDescription.Text = "Выберите команду из списка, чтобы увидеть её описание.";
                return;
            }

            MainPane.SelectedCommandTitle.Text = selected.Name;
            MainPane.SelectedCommandDescription.Text = string.IsNullOrWhiteSpace(selected.Description)
                ? "Описание отсутствует."
                : selected.Description;
        }

        private void ShowEmptyFolderPrompt()
        {
            MainPane.CategoriesTabControl.Items.Clear();
            MainPane.CommandsListBox.ItemsSource = null;
            MainPane.EmptyStateText.Text = "Выберите папку с плагинами (кнопка «Папка»)";
            MainPane.EmptyStateText.Visibility = Visibility.Visible;
            FavoritesPane.FavoritesItemsControl.ItemsSource = null;
            FavoritesPane.EmptyFavoritesPanel.Visibility = Visibility.Visible;
        }

        public void RebuildViews()
        {
            string previousTab = (MainPane.CategoriesTabControl.SelectedItem as TabItem)?.Header as string;

            MainPane.CategoriesTabControl.Items.Clear();
            _tabItemsCache.Clear();
            _allItems.Clear();

            if (CommandManager?.CommandsDictionary != null)
            {
                bool isManager = string.Equals(
                    UserConfig.post,
                    UserConfigFile.ManagerPost,
                    StringComparison.InvariantCultureIgnoreCase);

                foreach (var tab in CommandManager.CommandsDictionary)
                {
                    if (!isManager && tab.Key.Contains("#"))
                    {
                        continue;
                    }
                    if (UserConfig.exceptionTabs.Contains(tab.Key))
                    {
                        continue;
                    }

                    List<CommandViewItem> viewItems = tab.Value
                        .Select(cmd => new CommandViewItem(
                            cmd,
                            tab.Key,
                            FavoritesConfig.IsFavorite(cmd.CmdCode),
                            CommandManager.IsRestartRequired(cmd)))
                        .ToList();

                    _allItems.AddRange(viewItems);
                    _tabItemsCache[tab.Key] = viewItems;
                }
            }

            // Вкладка Избранное всегда первая
            List<CommandViewItem> favoriteItems = _allItems.Where(x => x.IsFavorite).ToList();
            _tabItemsCache[FavoritesTabName] = favoriteItems;
            MainPane.CategoriesTabControl.Items.Add(new TabItem { Header = FavoritesTabName });

            foreach (string tabKey in _tabItemsCache.Keys.Where(k => k != FavoritesTabName))
            {
                MainPane.CategoriesTabControl.Items.Add(new TabItem { Header = tabKey });
            }

            if (MainPane.CategoriesTabControl.Items.Count > 0)
            {
                int restoreIndex = 0;
                if (!string.IsNullOrEmpty(previousTab))
                {
                    for (int i = 0; i < MainPane.CategoriesTabControl.Items.Count; i++)
                    {
                        if (string.Equals((MainPane.CategoriesTabControl.Items[i] as TabItem)?.Header as string, previousTab, StringComparison.Ordinal))
                        {
                            restoreIndex = i;
                            break;
                        }
                    }
                }
                else if (favoriteItems.Count == 0 && MainPane.CategoriesTabControl.Items.Count > 1)
                {
                    restoreIndex = 1;
                }

                MainPane.CategoriesTabControl.SelectedIndex = restoreIndex;
            }

            UpdateDiagnostics();
            UpdateCommandList();
            RefreshFavoritesViews();
        }

        private void RefreshFavoritesViews()
        {
            List<CommandViewItem> favoriteItems = _allItems.Where(x => x.IsFavorite).ToList();
            _tabItemsCache[FavoritesTabName] = favoriteItems;

            FavoritesPane.FavoritesItemsControl.ItemsSource = favoriteItems;
            FavoritesPane.EmptyFavoritesPanel.Visibility = favoriteItems.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            string activeTab = (MainPane.CategoriesTabControl.SelectedItem as TabItem)?.Header as string;
            if (string.Equals(activeTab, FavoritesTabName, StringComparison.Ordinal))
            {
                UpdateCommandList();
            }
        }

        private void UpdateDiagnostics()
        {
            if (CommandManager != null && CommandManager.LoadErrors.Count > 0)
            {
                MainPane.DiagnosticsBadgeText.Text = $"⚠ Ошибки ({CommandManager.LoadErrors.Count})";
                MainPane.DiagnosticsText.Text = string.Join("\n", CommandManager.LoadErrors);
                MainPane.BtnDiagnostics.Visibility = Visibility.Visible;
            }
            else
            {
                MainPane.BtnDiagnostics.Visibility = Visibility.Collapsed;
                MainPane.DiagnosticsPanel.Visibility = Visibility.Collapsed;
                MainPane.DiagnosticsText.Text = string.Empty;
            }
        }

        private void UpdateCommandList()
        {
            if (string.IsNullOrWhiteSpace(PathManager.sourceDir) || !System.IO.Directory.Exists(PathManager.sourceDir))
            {
                ShowEmptyFolderPrompt();
                return;
            }

            TabItem selectedTab = MainPane.CategoriesTabControl.SelectedItem as TabItem;
            string tabName = selectedTab?.Header as string;
            if (string.IsNullOrEmpty(tabName) || !_tabItemsCache.TryGetValue(tabName, out List<CommandViewItem> items))
            {
                MainPane.CommandsListBox.ItemsSource = null;
                MainPane.EmptyStateText.Text = "Нет доступных команд";
                MainPane.EmptyStateText.Visibility = Visibility.Visible;
                return;
            }

            string query = MainPane.SearchTextBox.Text?.Trim();
            List<CommandViewItem> filtered;
            if (string.IsNullOrEmpty(query))
            {
                filtered = items;
            }
            else
            {
                filtered = items.Where(item =>
                    (!string.IsNullOrEmpty(item.Name) && item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (!string.IsNullOrEmpty(item.Description) && item.Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
            }

            MainPane.CommandsListBox.ItemsSource = filtered;
            if (filtered.Count == 0)
            {
                MainPane.EmptyStateText.Text = tabName == FavoritesTabName && string.IsNullOrEmpty(query)
                    ? "Добавьте команды в избранное нажатием на ☆"
                    : "Ничего не найдено";
                MainPane.EmptyStateText.Visibility = Visibility.Visible;
            }
            else
            {
                MainPane.EmptyStateText.Visibility = Visibility.Collapsed;
            }

            MainPane.SelectedCommandTitle.Text = "Информация";
            MainPane.SelectedCommandDescription.Text = "Выберите команду из списка, чтобы увидеть её описание.";
        }
    }
}

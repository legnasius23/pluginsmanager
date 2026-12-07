using Autodesk.Revit.UI;
using System;

namespace PluginsManager
{
    public class Handler : IExternalEventHandler
    {
        private readonly CommandManager _command_manager;

        public Action<UIApplication> PendingUiAction { get; set; }
        public Action PendingCommandCompleted { get; set; }

        public Handler(CommandManager command_manager)
        {
            _command_manager = command_manager;
        }

        public void Execute(UIApplication app)
        {
            if (_command_manager.UiApp == null && app != null)
            {
                _command_manager.UiApp = app;
            }

            Action<UIApplication> uiAction = PendingUiAction;
            PendingUiAction = null;

            string commandCode = GlobComandName.Name;
            Action onCompleted = PendingCommandCompleted;
            PendingCommandCompleted = null;

            try
            {
                if (uiAction != null)
                {
                    uiAction(app);
                }

                if (!string.IsNullOrWhiteSpace(commandCode))
                {
                    GlobComandName.Name = string.Empty;
                    _command_manager.RunCommand(commandCode);
                }
            }
            catch (Exception ex)
            {
                TaskDialog td = new TaskDialog("Ошибка");
                td.MainContent = $"{ex.Message}\n\n[Подробности]\n{ex.GetBaseException()}";
                td.Show();
            }
            finally
            {
                onCompleted?.Invoke();
            }
        }

        public string GetName()
        {
            return "PluginsManager External Event Handler";
        }
    }
}

using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PluginsManager.UI
{
    public class CommandViewItem : INotifyPropertyChanged
    {
        private string _runState = "Idle";
        private bool _isFavorite;
        private bool _needsRestart;

        public string Code { get; }
        public string Name { get; }
        public string Description { get; }
        public string TabName { get; }
        public ImageSource Icon { get; }

        public string RunState
        {
            get { return _runState; }
            set
            {
                if (_runState == value) return;
                _runState = value;
                OnPropertyChanged(nameof(RunState));
            }
        }

        public bool IsFavorite
        {
            get { return _isFavorite; }
            set
            {
                if (_isFavorite == value) return;
                _isFavorite = value;
                OnPropertyChanged(nameof(IsFavorite));
                OnPropertyChanged(nameof(FavoriteGlyph));
                OnPropertyChanged(nameof(FavoriteTooltip));
            }
        }

        public string FavoriteGlyph => _isFavorite ? "★" : "☆";
        public string FavoriteTooltip => _isFavorite ? "Убрать из избранного" : "Добавить в избранное";

        public bool NeedsRestart
        {
            get { return _needsRestart; }
            set
            {
                if (_needsRestart == value) return;
                _needsRestart = value;
                OnPropertyChanged(nameof(NeedsRestart));
                OnPropertyChanged(nameof(RestartBadgeVisibility));
            }
        }

        public Visibility RestartBadgeVisibility => _needsRestart ? Visibility.Visible : Visibility.Collapsed;

        public event PropertyChangedEventHandler PropertyChanged;

        public CommandViewItem(Command command, string tabName = "", bool isFavorite = false, bool needsRestart = false)
        {
            Code = command.CmdCode;
            Name = command.CmdName;
            Description = command.CmdDescription;
            TabName = tabName;
            Icon = ConvertDrawingImage(command.CmdImage);
            _isFavorite = isFavorite;
            _needsRestart = needsRestart;
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static ImageSource ConvertDrawingImage(Image image)
        {
            if (image == null) return null;

            using (MemoryStream ms = new MemoryStream())
            {
                image.Save(ms, ImageFormat.Png);
                ms.Position = 0;

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = ms;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }
    }
}

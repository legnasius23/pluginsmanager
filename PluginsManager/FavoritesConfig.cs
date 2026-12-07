using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace PluginsManager
{
    /// <summary>
    /// Хранилище списка избранных команд с атомарной записью на диск.
    /// </summary>
    public static class FavoritesConfig
    {
        private static readonly HashSet<string> _favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static bool _loaded;

        private static string FilePath => Path.Combine(PathManager.userFolderFile, "favorites.xml");

        public static void Load()
        {
            _favorites.Clear();
            _loaded = true;

            try
            {
                if (string.IsNullOrWhiteSpace(PathManager.userFolderFile) || !File.Exists(FilePath))
                {
                    return;
                }

                XDocument doc = XDocument.Load(FilePath);
                if (doc.Root == null) return;

                foreach (XElement el in doc.Root.Elements("Command"))
                {
                    string code = el.Value;
                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        _favorites.Add(code.Trim());
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning("FavoritesConfig", $"Не удалось загрузить избранное: {ex.Message}");
            }
        }

        public static bool IsFavorite(string cmdCode)
        {
            if (!_loaded) Load();
            return !string.IsNullOrWhiteSpace(cmdCode) && _favorites.Contains(cmdCode);
        }

        public static IReadOnlyCollection<string> GetAll()
        {
            if (!_loaded) Load();
            return _favorites.ToList();
        }

        public static bool Toggle(string cmdCode)
        {
            if (string.IsNullOrWhiteSpace(cmdCode)) return false;
            if (!_loaded) Load();

            bool added;
            if (_favorites.Contains(cmdCode))
            {
                _favorites.Remove(cmdCode);
                added = false;
            }
            else
            {
                _favorites.Add(cmdCode);
                added = true;
            }

            Save();
            return added;
        }

        public static void Save()
        {
            if (string.IsNullOrWhiteSpace(PathManager.userFolderFile)) return;

            XDocument doc = new XDocument(
                new XElement("Favorites",
                    _favorites.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                              .Select(code => new XElement("Command", code))
                )
            );

            SaveXmlAtomically(FilePath, doc);
        }

        public static void SaveXmlAtomically(string targetPath, XDocument doc)
        {
            string fullPath = Path.GetFullPath(targetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string tempPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            string backupPath = fullPath + ".bak";

            try
            {
                doc.Save(tempPath);
                if (File.Exists(fullPath))
                {
                    File.Replace(tempPath, fullPath, backupPath, true);
                }
                else
                {
                    File.Move(tempPath, fullPath);
                }
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }
        }
    }
}

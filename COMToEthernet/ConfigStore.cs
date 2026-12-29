using System.Text;
using System.Xml.Linq;

namespace COMToEthernet
{
    public static class ConfigStore
    {
        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "COMToEthernet", "App.config");
        private static readonly string BackupPath = ConfigPath + ".bak";
        private static readonly string DefaultPath = Path.Combine(AppContext.BaseDirectory, "COMToEthernet.dll.config");

        // Falls back to the backup, then to the config shipped with the app, when App.config is missing, empty or corrupt
        public static Dictionary<string, string> Load()
        {
            var settings = Read(ConfigPath);
            if (settings != null)
            {
                if (!AreEqual(settings, Read(BackupPath)))
                    TryWrite(BackupPath, settings);
                return settings;
            }

            string source = BackupPath;
            settings = Read(BackupPath);
            if (settings == null)
            {
                source = DefaultPath;
                settings = Read(DefaultPath);
            }
            if (settings == null)
            {
                Logger.Log("No usable configuration file found.");
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            Logger.Log($"App.config is missing or corrupt, restoring it from {source}.");
            TryWrite(ConfigPath, settings);
            return settings;
        }

        // App.config and its backup are replaced one after the other, so at least one of them is always intact
        public static void Save(Dictionary<string, string> settings)
        {
            if (AreEqual(settings, Read(ConfigPath)))
                return;

            Write(ConfigPath, settings);
            TryWrite(BackupPath, settings);
        }

        private static Dictionary<string, string>? Read(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return null;

                var settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var add in XDocument.Load(path).Descendants("appSettings").Elements("add"))
                {
                    string? key = add.Attribute("key")?.Value;
                    if (key != null)
                        settings[key] = add.Attribute("value")?.Value ?? string.Empty;
                }
                return settings.Count > 0 ? settings : null;
            }
            catch (Exception ex)
            {
                Logger.Log($"Cannot read {path}: {ex.Message}");
                return null;
            }
        }

        private static void Write(string path, Dictionary<string, string> settings)
        {
            var doc = new XDocument(
                new XElement("configuration",
                    new XElement("appSettings",
                        settings.Select(s => new XElement("add", new XAttribute("key", s.Key), new XAttribute("value", s.Value))))));

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string tempPath = path + ".tmp";
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true))
                {
                    doc.Save(writer);
                }
                // Force the data onto the disk before the rename, otherwise a power loss can leave an empty file behind
                stream.Flush(true);
            }
            // Keep the creation date: Windows Installer only leaves App.config alone during an upgrade
            // when the file was modified after it was created
            if (File.Exists(path))
                File.SetCreationTimeUtc(tempPath, File.GetCreationTimeUtc(path));
            File.Move(tempPath, path, true);
        }

        private static void TryWrite(string path, Dictionary<string, string> settings)
        {
            try
            {
                Write(path, settings);
            }
            catch (Exception ex)
            {
                Logger.Log($"Cannot write {path}: {ex.Message}");
            }
        }

        private static bool AreEqual(Dictionary<string, string> a, Dictionary<string, string>? b)
        {
            return b != null && a.Count == b.Count
                && a.All(s => b.TryGetValue(s.Key, out string? value) && value == s.Value);
        }
    }
}

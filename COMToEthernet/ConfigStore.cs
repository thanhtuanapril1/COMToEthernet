using System.Text;

namespace COMToEthernet
{
    public static class ConfigStore
    {
        private static readonly string ConfigDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "COMToEthernet");
        private static readonly string ConfigPath = Path.Combine(ConfigDirectory, "appsettings.json");
        private static readonly string BackupPath = ConfigPath + ".bak";

        // Falls back to the backup, then to the defaults in AppSettings.
        // warning is set when settings may have been lost
        public static AppSettings Load(out string? warning)
        {
            warning = null;
            bool isFirstStart = !File.Exists(ConfigPath) && !File.Exists(BackupPath);

            var settings = Read(ConfigPath);
            if (settings != null)
            {
                if (settings.ToJson() != Read(BackupPath)?.ToJson())
                    TryWrite(BackupPath, settings);
                return settings;
            }

            // Keep the unreadable file, it may contain changes made by hand
            try
            {
                if (File.Exists(ConfigPath)) File.Copy(ConfigPath, ConfigPath + ".invalid", true);
            }
            catch (Exception ex)
            {
                Logger.Log($"Cannot copy {ConfigPath}: {ex.Message}");
            }

            string source = "the backup";
            settings = Read(BackupPath);
            if (settings == null)
            {
                source = "the defaults";
                // The user has to enter the real port, COM99 only shows what the name looks like
                settings = new AppSettings { Channels = { new ChannelSettings { COMPort = "COM99" } } };
            }

            Logger.Log($"Created appsettings.json from {source}.");
            if (!isFirstStart)
                warning = $"appsettings.json was missing or invalid. Settings were restored from {source}, please check them.";
            TryWrite(ConfigPath, settings);
            TryWrite(BackupPath, settings);
            return settings;
        }

        // The file and its backup are replaced one after the other, so at least one of them is always intact
        public static void Save(AppSettings settings)
        {
            Write(ConfigPath, settings);
            TryWrite(BackupPath, settings);
        }

        private static AppSettings? Read(string path)
        {
            try
            {
                return File.Exists(path) ? AppSettings.FromFile(File.ReadAllText(path)) : null;
            }
            catch (Exception ex)
            {
                Logger.Log($"Cannot read {path}: {ex.Message}");
                return null;
            }
        }

        private static void Write(string path, AppSettings settings)
        {
            Directory.CreateDirectory(ConfigDirectory);
            string tempPath = path + ".tmp";
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(Encoding.UTF8.GetBytes(settings.ToJson()));
                // Force the data onto the disk before the rename, otherwise a power loss can leave an empty file behind
                stream.Flush(true);
            }
            File.Move(tempPath, path, true);
        }

        private static void TryWrite(string path, AppSettings settings)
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
    }
}

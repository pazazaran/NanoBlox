using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using NanoBlox.Models;

namespace NanoBlox.Core
{
    public sealed class ProtocolBackupEntry
    {
        public bool Exists { get; set; }
        public string Command { get; set; }
        public string VersionHint { get; set; }
        public string UrlProtocol { get; set; }

        public ProtocolBackupEntry()
        {
            Command = string.Empty;
            VersionHint = string.Empty;
            UrlProtocol = string.Empty;
        }
    }

    public sealed class ProtocolBackup
    {
        public ProtocolBackupEntry RobloxPlayer { get; set; }
        public ProtocolBackupEntry Roblox { get; set; }

        public ProtocolBackup()
        {
            RobloxPlayer = new ProtocolBackupEntry();
            Roblox = new ProtocolBackupEntry();
        }
    }

    public sealed class ProtocolStatus
    {
        public string CurrentHandler { get; set; }
        public string Command { get; set; }
        public bool HasBackup { get; set; }

        public ProtocolStatus()
        {
            CurrentHandler = "Unregistered";
            Command = string.Empty;
        }
    }

    public static class ProtocolRegistrar
    {
        public const string DefaultClassesSubKey = @"Software\Classes";

        public static string DefaultBackupPath
        {
            get { return Path.Combine(ConfigStore.DefaultConfigDir, "protocol_backup.json"); }
        }

        public static ProtocolStatus GetStatus()
        {
            return GetStatus(DefaultClassesSubKey, DefaultBackupPath);
        }

        public static ProtocolStatus GetStatus(string classesBaseSubKey, string backupFilePath)
        {
            ProtocolStatus status = new ProtocolStatus();
            status.HasBackup = !string.IsNullOrEmpty(backupFilePath) && File.Exists(backupFilePath);

            ProtocolBackupEntry entry = ReadSchemeEntry(classesBaseSubKey, "roblox-player");
            status.Command = entry.Command;

            if (!entry.Exists || string.IsNullOrEmpty(entry.Command))
            {
                status.CurrentHandler = "Unregistered";
            }
            else if (entry.Command.IndexOf("NanoBlox", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                status.CurrentHandler = "NanoBlox";
            }
            else if (entry.Command.IndexOf("Bloxstrap", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                status.CurrentHandler = "Bloxstrap";
            }
            else if (entry.Command.IndexOf("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     entry.Command.IndexOf("RobloxPlayerLauncher", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                status.CurrentHandler = "Roblox (Official)";
            }
            else
            {
                status.CurrentHandler = "Custom";
            }

            return status;
        }

        public static void Register(string nanoBloxExePath)
        {
            Register(nanoBloxExePath, DefaultClassesSubKey, DefaultBackupPath, RobloxLocator.FindPrimaryInstallation());
        }

        public static void Register(
            string nanoBloxExePath,
            string classesBaseSubKey,
            string backupFilePath,
            RobloxInstallation activeInstall)
        {
            if (string.IsNullOrEmpty(nanoBloxExePath))
            {
                throw new ArgumentNullException("nanoBloxExePath");
            }

            ProtocolBackupEntry currentPlayer = ReadSchemeEntry(classesBaseSubKey, "roblox-player");
            ProtocolBackupEntry currentRoblox = ReadSchemeEntry(classesBaseSubKey, "roblox");

            bool alreadyNanoBlox = currentPlayer.Command.IndexOf("NanoBlox", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!alreadyNanoBlox && !string.IsNullOrEmpty(backupFilePath) && !File.Exists(backupFilePath))
            {
                ProtocolBackup backup = new ProtocolBackup();
                backup.RobloxPlayer = currentPlayer;
                backup.Roblox = currentRoblox;
                SaveBackup(backup, backupFilePath);
            }

            string versionHint = activeInstall != null ? activeInstall.VersionName : string.Empty;
            string launchCommand = string.Format("\"{0}\" --launch \"%1\"", nanoBloxExePath);

            WriteSchemeCommand(classesBaseSubKey, "roblox-player", "URL: Roblox Protocol", launchCommand, versionHint);
            WriteSchemeCommand(classesBaseSubKey, "roblox", "URL: Roblox Protocol", launchCommand, versionHint);
        }

        public static string RestorePrevious()
        {
            return RestorePrevious(DefaultClassesSubKey, DefaultBackupPath, RobloxLocator.FindPrimaryInstallation());
        }

        public static string RestorePrevious(
            string classesBaseSubKey,
            string backupFilePath,
            RobloxInstallation fallbackInstall)
        {
            if (!string.IsNullOrEmpty(backupFilePath) && File.Exists(backupFilePath))
            {
                ProtocolBackup backup = LoadBackup(backupFilePath);
                if (backup != null)
                {
                    RestoreSchemeEntry(classesBaseSubKey, "roblox-player", backup.RobloxPlayer);
                    RestoreSchemeEntry(classesBaseSubKey, "roblox", backup.Roblox);
                    try
                    {
                        File.Delete(backupFilePath);
                    }
                    catch
                    {
                    }
                    return "Restored previous protocol handler from backup.";
                }
            }

            if (fallbackInstall != null && !string.IsNullOrEmpty(fallbackInstall.PlayerExePath))
            {
                string officialCmd = string.Format("\"{0}\" \"%1\"", fallbackInstall.PlayerExePath);
                WriteSchemeCommand(classesBaseSubKey, "roblox-player", "URL: Roblox Protocol", officialCmd, fallbackInstall.VersionName);
                WriteSchemeCommand(classesBaseSubKey, "roblox", "URL: Roblox Protocol", officialCmd, fallbackInstall.VersionName);
                return "Restored official RobloxPlayerBeta.exe protocol handler.";
            }

            return "No backup or fallback Roblox installation found to restore.";
        }

        public static ProtocolBackupEntry ReadSchemeEntry(string classesBaseSubKey, string scheme)
        {
            ProtocolBackupEntry entry = new ProtocolBackupEntry();
            string schemeKeyPath = classesBaseSubKey + @"\" + scheme;
            string cmdKeyPath = schemeKeyPath + @"\shell\open\command";

            using (RegistryKey schemeKey = Registry.CurrentUser.OpenSubKey(schemeKeyPath))
            {
                if (schemeKey != null)
                {
                    object urlProto = schemeKey.GetValue("URL Protocol");
                    if (urlProto != null)
                    {
                        entry.UrlProtocol = urlProto.ToString();
                    }
                }
            }

            using (RegistryKey cmdKey = Registry.CurrentUser.OpenSubKey(cmdKeyPath))
            {
                if (cmdKey != null)
                {
                    entry.Exists = true;
                    object cmdVal = cmdKey.GetValue(null);
                    if (cmdVal != null)
                    {
                        entry.Command = cmdVal.ToString();
                    }
                    object verVal = cmdKey.GetValue("version");
                    if (verVal != null)
                    {
                        entry.VersionHint = verVal.ToString();
                    }
                }
            }

            return entry;
        }

        private static void WriteSchemeCommand(
            string classesBaseSubKey,
            string scheme,
            string description,
            string command,
            string versionHint)
        {
            string schemeKeyPath = classesBaseSubKey + @"\" + scheme;
            string cmdKeyPath = schemeKeyPath + @"\shell\open\command";

            using (RegistryKey schemeKey = Registry.CurrentUser.CreateSubKey(schemeKeyPath))
            {
                if (schemeKey != null)
                {
                    schemeKey.SetValue(null, description, RegistryValueKind.String);
                    schemeKey.SetValue("URL Protocol", string.Empty, RegistryValueKind.String);
                }
            }

            using (RegistryKey cmdKey = Registry.CurrentUser.CreateSubKey(cmdKeyPath))
            {
                if (cmdKey != null)
                {
                    cmdKey.SetValue(null, command, RegistryValueKind.String);
                    if (!string.IsNullOrEmpty(versionHint))
                    {
                        cmdKey.SetValue("version", versionHint, RegistryValueKind.String);
                    }
                }
            }
        }

        private static void RestoreSchemeEntry(string classesBaseSubKey, string scheme, ProtocolBackupEntry entry)
        {
            string schemeKeyPath = classesBaseSubKey + @"\" + scheme;
            if (entry == null || !entry.Exists || string.IsNullOrEmpty(entry.Command))
            {
                try
                {
                    Registry.CurrentUser.DeleteSubKeyTree(schemeKeyPath, false);
                }
                catch
                {
                }
                return;
            }

            WriteSchemeCommand(classesBaseSubKey, scheme, "URL: Roblox Protocol", entry.Command, entry.VersionHint);
        }

        public static void SaveBackup(ProtocolBackup backup, string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string raw = serializer.Serialize(backup);
            string pretty = JsonPrettyPrinter.Format(raw);
            File.WriteAllText(path, pretty, new UTF8Encoding(false));
        }

        public static ProtocolBackup LoadBackup(string path)
        {
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                return serializer.Deserialize<ProtocolBackup>(json);
            }
            catch
            {
                return null;
            }
        }
    }
}

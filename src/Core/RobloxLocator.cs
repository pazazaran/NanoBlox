using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace NanoBlox.Core
{
    public sealed class RobloxInstallation
    {
        public string VersionName { get; set; }
        public string VersionDir { get; set; }
        public string PlayerExePath { get; set; }
        public string InstallerExePath { get; set; }
        public string Source { get; set; }
        public DateTime LastWriteTimeUtc { get; set; }

        public RobloxInstallation()
        {
            VersionName = string.Empty;
            VersionDir = string.Empty;
            PlayerExePath = string.Empty;
            InstallerExePath = string.Empty;
            Source = "Roblox";
        }
    }

    public sealed class RemoteVersionInfo
    {
        public bool Success { get; set; }
        public string ClientVersionUpload { get; set; }
        public string Version { get; set; }
        public string ErrorMessage { get; set; }

        public RemoteVersionInfo()
        {
            ClientVersionUpload = string.Empty;
            Version = string.Empty;
            ErrorMessage = string.Empty;
        }
    }

    public static class RobloxLocator
    {
        public static string DefaultRobloxRoot
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Roblox");
            }
        }

        public static string DefaultRobloxVersionsRoot
        {
            get { return Path.Combine(DefaultRobloxRoot, "Versions"); }
        }

        public static string DefaultBloxstrapVersionsRoot
        {
            get
            {
                return Path.Combine(
                    Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "Bloxstrap"),
                    "Versions");
            }
        }

        public static List<RobloxInstallation> FindInstallations()
        {
            return FindInstallations(DefaultRobloxVersionsRoot, DefaultBloxstrapVersionsRoot);
        }

        public static List<RobloxInstallation> FindInstallations(string robloxVersionsRoot, string bloxstrapVersionsRoot)
        {
            List<RobloxInstallation> results = new List<RobloxInstallation>();
            ScanRoot(robloxVersionsRoot, "Roblox", results);
            ScanRoot(bloxstrapVersionsRoot, "Bloxstrap", results);

            results.Sort(delegate(RobloxInstallation a, RobloxInstallation b)
            {
                int cmp = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                if (cmp != 0) return cmp;
                // Prefer official Roblox directory over Bloxstrap copy if timestamps match
                if (a.Source == b.Source) return string.CompareOrdinal(a.VersionName, b.VersionName);
                return string.Equals(a.Source, "Roblox", StringComparison.Ordinal) ? -1 : 1;
            });

            return results;
        }

        public static RobloxInstallation FindPrimaryInstallation()
        {
            return FindPrimaryInstallation(DefaultRobloxVersionsRoot, DefaultBloxstrapVersionsRoot);
        }

        public static RobloxInstallation FindPrimaryInstallation(string robloxVersionsRoot, string bloxstrapVersionsRoot)
        {
            List<RobloxInstallation> all = FindInstallations(robloxVersionsRoot, bloxstrapVersionsRoot);
            if (all.Count == 0)
            {
                return null;
            }

            // Check registry hint for active version name if available
            string regVersion = ReadRegistryVersionHint();
            if (!string.IsNullOrEmpty(regVersion))
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (string.Equals(all[i].Source, "Roblox", StringComparison.Ordinal) &&
                        string.Equals(all[i].VersionName, regVersion, StringComparison.OrdinalIgnoreCase))
                    {
                        return all[i];
                    }
                }
            }

            // Otherwise prefer newest official Roblox installation, falling back to first entry
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Source, "Roblox", StringComparison.Ordinal))
                {
                    return all[i];
                }
            }

            return all[0];
        }

        private static void ScanRoot(string versionsRoot, string source, List<RobloxInstallation> results)
        {
            if (string.IsNullOrEmpty(versionsRoot) || !Directory.Exists(versionsRoot))
            {
                return;
            }

            string[] dirs;
            try
            {
                dirs = Directory.GetDirectories(versionsRoot);
            }
            catch
            {
                return;
            }

            for (int i = 0; i < dirs.Length; i++)
            {
                string dir = dirs[i];
                string playerExe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                if (!File.Exists(playerExe))
                {
                    continue;
                }

                string installerExe = Path.Combine(dir, "RobloxPlayerInstaller.exe");
                RobloxInstallation item = new RobloxInstallation();
                item.VersionName = Path.GetFileName(dir);
                item.VersionDir = dir;
                item.PlayerExePath = playerExe;
                item.InstallerExePath = File.Exists(installerExe) ? installerExe : string.Empty;
                item.Source = source;
                try
                {
                    item.LastWriteTimeUtc = File.GetLastWriteTimeUtc(playerExe);
                }
                catch
                {
                    item.LastWriteTimeUtc = DateTime.MinValue;
                }
                results.Add(item);
            }
        }

        private static string ReadRegistryVersionHint()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-player\shell\open\command"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("version");
                        if (val != null)
                        {
                            return val.ToString();
                        }
                    }
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        public static RemoteVersionInfo CheckLatestVersion(int timeoutMs)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            string[] endpoints = new string[]
            {
                "https://clientsettingscdn.roblox.com/v2/client-version/WindowsPlayer",
                "https://clientsettings.roblox.com/v2/client-version/WindowsPlayer"
            };

            string lastError = "Unknown error";
            for (int i = 0; i < endpoints.Length; i++)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(endpoints[i]);
                    req.Method = "GET";
                    req.Timeout = timeoutMs;
                    req.ReadWriteTimeout = timeoutMs;
                    req.UserAgent = "NanoBlox/1.0";

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream stream = resp.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string body = reader.ReadToEnd();
                        JavaScriptSerializer serializer = new JavaScriptSerializer();
                        Dictionary<string, object> parsed = serializer.Deserialize<Dictionary<string, object>>(body);
                        RemoteVersionInfo info = new RemoteVersionInfo();
                        if (parsed != null)
                        {
                            object uploadObj;
                            if (parsed.TryGetValue("clientVersionUpload", out uploadObj) && uploadObj != null)
                            {
                                info.ClientVersionUpload = uploadObj.ToString();
                            }
                            object verObj;
                            if (parsed.TryGetValue("version", out verObj) && verObj != null)
                            {
                                info.Version = verObj.ToString();
                            }
                        }

                        if (!string.IsNullOrEmpty(info.ClientVersionUpload))
                        {
                            info.Success = true;
                            return info;
                        }
                        lastError = "Empty clientVersionUpload returned by Roblox API.";
                    }
                }
                catch (Exception ex)
                {
                    lastError = ex.Message;
                }
            }

            RemoteVersionInfo failed = new RemoteVersionInfo();
            failed.Success = false;
            failed.ErrorMessage = lastError;
            return failed;
        }

        public static bool RunOfficialUpdater(RobloxInstallation current, out string message)
        {
            try
            {
                string installerPath = (current != null && !string.IsNullOrEmpty(current.InstallerExePath) && File.Exists(current.InstallerExePath))
                    ? current.InstallerExePath
                    : string.Empty;

                if (string.IsNullOrEmpty(installerPath))
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                    string appDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "NanoBlox");
                    if (!Directory.Exists(appDir))
                    {
                        Directory.CreateDirectory(appDir);
                    }
                    installerPath = Path.Combine(appDir, "RobloxPlayerLauncher.exe");
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "NanoBlox/1.0");
                        wc.DownloadFile("https://setup.rbxcdn.com/RobloxPlayerLauncher.exe", installerPath);
                    }
                }

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = installerPath;
                psi.UseShellExecute = true;

                using (Process proc = Process.Start(psi))
                {
                    if (proc != null)
                    {
                        proc.WaitForExit();
                    }
                }

                message = "Official Roblox updater completed.";
                return true;
            }
            catch (Exception ex)
            {
                message = "Updater failed: " + ex.Message;
                return false;
            }
        }
    }
}

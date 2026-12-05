using System;
using System.Collections.Generic;
using System.IO;

namespace NanoBlox.Core
{
    public sealed class BloatCategory
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string Description { get; set; }
        public int ItemCount { get; set; }
        public long TotalBytes { get; set; }
        public bool DefaultChecked { get; set; }
        public List<string> Paths { get; set; }

        public BloatCategory()
        {
            Id = string.Empty;
            Label = string.Empty;
            Description = string.Empty;
            DefaultChecked = true;
            Paths = new List<string>();
        }
    }

    public sealed class CleanResult
    {
        public long BytesFreed { get; set; }
        public int ItemsDeleted { get; set; }
        public int SkippedLockedCount { get; set; }
    }

    public static class BloatCleaner
    {
        public static List<BloatCategory> Scan(string activeVersionName)
        {
            return Scan(
                RobloxLocator.DefaultRobloxRoot,
                Path.GetTempPath(),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                activeVersionName);
        }

        public static List<BloatCategory> Scan(string robloxRoot, string tempRoot, string activeVersionName)
        {
            return Scan(robloxRoot, tempRoot, string.Empty, activeVersionName);
        }

        public static List<BloatCategory> Scan(
            string robloxRoot,
            string tempRoot,
            string localAppDataRoot,
            string activeVersionName)
        {
            List<BloatCategory> categories = new List<BloatCategory>();

            categories.Add(ScanStalePlayerVersions(
                Path.Combine(robloxRoot, "Versions"),
                activeVersionName));

            categories.Add(ScanFolderContents(
                "downloads",
                "Installer Downloads Cache",
                "Cached Roblox installer packages in Downloads",
                Path.Combine(robloxRoot, "Downloads")));

            categories.Add(ScanFolderContents(
                "logs",
                "Roblox Client & Crash Logs",
                "Old diagnostic logs in Roblox\\logs",
                Path.Combine(robloxRoot, "logs")));

            categories.Add(ScanFolderContents(
                "ota-backups",
                "OTA Patch Backups",
                "Previous patch rollback files in OTAPatchBackups",
                Path.Combine(robloxRoot, "OTAPatchBackups")));

            categories.Add(ScanFolderContents(
                "tmp-captures",
                "Temp Capture Storage",
                "Temporary screenshot/video buffers in tmp-capture-storage",
                Path.Combine(robloxRoot, "tmp-capture-storage")));

            categories.Add(ScanFolderContents(
                "win-temp",
                "Windows Temp Roblox Cache",
                "Temporary Roblox files in %TEMP%\\Roblox",
                Path.Combine(tempRoot, "Roblox")));

            if (!string.IsNullOrEmpty(localAppDataRoot))
            {
                string dxCacheDir = Path.Combine(Path.Combine(localAppDataRoot, "NVIDIA"), "DXCache");
                BloatCategory dxCat = ScanFolderContents(
                    "nvidia-dxcache",
                    "NVIDIA DirectX Shader Cache (DXCache)",
                    "Cached D3D shaders; safe to clear when near NVIDIA's 1024 MB cap",
                    dxCacheDir);
                dxCat.DefaultChecked = (dxCat.TotalBytes >= 900L * 1024L * 1024L);
                categories.Add(dxCat);
            }

            return categories;
        }

        private static BloatCategory ScanStalePlayerVersions(string versionsDir, string activeVersionName)
        {
            BloatCategory cat = new BloatCategory();
            cat.Id = "stale-versions";
            cat.Label = "Stale Player Versions";
            cat.Description = "Old player-only version-* folders (active player & all Studio folders excluded)";

            if (string.IsNullOrEmpty(versionsDir) || !Directory.Exists(versionsDir))
            {
                return cat;
            }

            if (string.IsNullOrEmpty(activeVersionName))
            {
                return cat;
            }

            string[] dirs;
            try
            {
                dirs = Directory.GetDirectories(versionsDir);
            }
            catch
            {
                return cat;
            }

            for (int i = 0; i < dirs.Length; i++)
            {
                string dir = dirs[i];
                string name = Path.GetFileName(dir);

                if (string.Equals(name, activeVersionName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (IsStudioDirectory(dir))
                {
                    continue;
                }

                long dirBytes = MeasureDirectoryBytes(dir);
                cat.Paths.Add(dir);
                cat.ItemCount++;
                cat.TotalBytes += dirBytes;
            }

            return cat;
        }

        public static bool IsStudioDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return false;
            }

            if (File.Exists(Path.Combine(dir, "RobloxStudioBeta.exe")) ||
                File.Exists(Path.Combine(dir, "RobloxStudioInstaller.exe")) ||
                File.Exists(Path.Combine(dir, "RobloxStudioLauncherBeta.exe")))
            {
                return true;
            }

            return false;
        }

        private static BloatCategory ScanFolderContents(string id, string label, string description, string folderPath)
        {
            BloatCategory cat = new BloatCategory();
            cat.Id = id;
            cat.Label = label;
            cat.Description = description;

            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                return cat;
            }

            try
            {
                string[] files = Directory.GetFiles(folderPath);
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        cat.Paths.Add(files[i]);
                        cat.ItemCount++;
                        cat.TotalBytes += fi.Length;
                    }
                    catch
                    {
                    }
                }

                string[] subDirs = Directory.GetDirectories(folderPath);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    cat.Paths.Add(subDirs[i]);
                    cat.ItemCount++;
                    cat.TotalBytes += MeasureDirectoryBytes(subDirs[i]);
                }
            }
            catch
            {
            }

            return cat;
        }

        public static CleanResult Clean(IEnumerable<BloatCategory> selectedCategories)
        {
            CleanResult result = new CleanResult();
            if (selectedCategories == null)
            {
                return result;
            }

            foreach (BloatCategory cat in selectedCategories)
            {
                if (cat == null || cat.Paths == null)
                {
                    continue;
                }

                for (int i = 0; i < cat.Paths.Count; i++)
                {
                    string target = cat.Paths[i];
                    if (File.Exists(target))
                    {
                        DeleteFileSafe(target, result);
                    }
                    else if (Directory.Exists(target))
                    {
                        DeleteDirectorySafe(target, result);
                    }
                }
            }

            return result;
        }

        private static void DeleteFileSafe(string filePath, CleanResult result)
        {
            try
            {
                FileInfo fi = new FileInfo(filePath);
                long len = fi.Length;
                if ((fi.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                {
                    fi.Attributes = FileAttributes.Normal;
                }
                fi.Delete();
                result.BytesFreed += len;
                result.ItemsDeleted++;
            }
            catch
            {
                result.SkippedLockedCount++;
            }
        }

        private static void DeleteDirectorySafe(string dirPath, CleanResult result)
        {
            try
            {
                string[] files = Directory.GetFiles(dirPath);
                for (int i = 0; i < files.Length; i++)
                {
                    DeleteFileSafe(files[i], result);
                }

                string[] subDirs = Directory.GetDirectories(dirPath);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    DeleteDirectorySafe(subDirs[i], result);
                }

                Directory.Delete(dirPath, false);
                result.ItemsDeleted++;
            }
            catch
            {
                result.SkippedLockedCount++;
            }
        }

        private static long MeasureDirectoryBytes(string dirPath)
        {
            long sum = 0;
            try
            {
                string[] files = Directory.GetFiles(dirPath, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        sum += new FileInfo(files[i]).Length;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return sum;
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 1024L) return string.Format("{0} B", bytes);
            double kb = bytes / 1024.0;
            if (kb < 1024.0) return string.Format("{0:F1} KB", kb);
            double mb = kb / 1024.0;
            if (mb < 1024.0) return string.Format("{0:F1} MB", mb);
            double gb = mb / 1024.0;
            return string.Format("{0:F2} GB", gb);
        }
    }
}

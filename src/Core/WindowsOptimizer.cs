using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using NanoBlox.Models;

namespace NanoBlox.Core
{
    public sealed class GamingRegValueBackup
    {
        public bool Exists { get; set; }
        public int Value { get; set; }
    }

    public sealed class WindowsGamingBackup
    {
        public GamingRegValueBackup AutoGameModeEnabled { get; set; }
        public GamingRegValueBackup AllowAutoGameMode { get; set; }
        public GamingRegValueBackup GameDvrEnabled { get; set; }
        public GamingRegValueBackup GameDvrFseBehaviorMode { get; set; }
        public GamingRegValueBackup GameDvrHonorUserFseBehaviorMode { get; set; }
        public GamingRegValueBackup GameDvrDxgiHonorFse { get; set; }
        public GamingRegValueBackup AppCaptureEnabled { get; set; }
        public GamingRegValueBackup EnableTransparency { get; set; }
        public bool HasTransparencyBackup { get; set; }

        public WindowsGamingBackup()
        {
            AutoGameModeEnabled = new GamingRegValueBackup();
            AllowAutoGameMode = new GamingRegValueBackup();
            GameDvrEnabled = new GamingRegValueBackup();
            GameDvrFseBehaviorMode = new GamingRegValueBackup();
            GameDvrHonorUserFseBehaviorMode = new GamingRegValueBackup();
            GameDvrDxgiHonorFse = new GamingRegValueBackup();
            AppCaptureEnabled = new GamingRegValueBackup();
            EnableTransparency = new GamingRegValueBackup();
        }
    }

    public sealed class ThrottledProcessRecord
    {
        public int Pid { get; set; }
        public string Name { get; set; }
        public ProcessPriorityClass OriginalPriority { get; set; }
        public bool MemoryPriorityLowered { get; set; }
        public bool IoPriorityLowered { get; set; }

        public ThrottledProcessRecord()
        {
            Name = string.Empty;
            OriginalPriority = ProcessPriorityClass.Normal;
        }
    }

    public static class WindowsOptimizer
    {
        public const string DefaultGpuPreferencesSubKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
        public const string DefaultAppCompatLayersSubKey = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
        public const string DefaultGameBarSubKey = @"Software\Microsoft\GameBar";
        public const string DefaultGameConfigStoreSubKey = @"System\GameConfigStore";
        public const string DefaultGameDvrSubKey = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";
        public const string DefaultPersonalizeSubKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        private const int ProcessMemoryPriority = 0;
        private const uint MemoryPriorityVeryLow = 1;
        private const uint MemoryPriorityNormal = 5;
        private const int ProcessIoPriority = 33;
        private const int IoPriorityVeryLow = 0;
        private const int IoPriorityNormal = 2;

        private const int ProcessPowerThrottling = 4;
        private const uint ProcessPowerThrottlingCurrentVersion = 1;
        private const uint ProcessPowerThrottlingExecutionSpeed = 0x1;
        private const uint ProcessPowerThrottlingIgnoreTimerResolution = 0x4;

        public static string DefaultGamingBackupPath
        {
            get { return Path.Combine(ConfigStore.DefaultConfigDir, "windows_gaming_backup.json"); }
        }

        private static readonly HashSet<string> ProtectedTrimProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RobloxPlayerBeta",
            "NanoBlox",
            "NanoBlox.Tests",
            "System",
            "Idle",
            "csrss",
            "smss",
            "wininit",
            "services",
            "lsass",
            "dwm",
            "audiodg",
            "explorer",
            "svchost",
            "Memory Compression",
            "Registry"
        };

        private static readonly HashSet<string> BackgroundThrottleTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RobloxCrashHandler",
            "Discord",
            "Spotify",
            "Medal",
            "MedalEncoder",
            "steamwebhelper",
            "msedgewebview2",
            "SearchApp",
            "SearchHost",
            "OneDrive",
            "Widgets",
            "WidgetService",
            "PhoneExperienceHost",
            "GameBar",
            "GameBarFTServer",
            "Teams",
            "ms-teams"
        };

        private static readonly HashSet<string> BrowserThrottleTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "firefox",
            "chrome",
            "msedge",
            "brave",
            "opera"
        };

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_POWER_THROTTLING_STATE
        {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_PRIORITY_INFORMATION
        {
            public uint MemoryPriority;
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessInformation(
            IntPtr hProcess,
            int ProcessInformationClass,
            ref PROCESS_POWER_THROTTLING_STATE ProcessInformation,
            int ProcessInformationSize);

        [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "SetProcessInformation")]
        private static extern bool SetProcessMemoryInformation(
            IntPtr hProcess,
            int ProcessInformationClass,
            ref MEMORY_PRIORITY_INFORMATION ProcessInformation,
            int ProcessInformationSize);

        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int NtSetInformationProcess(
            IntPtr processHandle,
            int processInformationClass,
            ref int processInformation,
            int processInformationLength);

        [DllImport("winmm.dll", ExactSpelling = true)]
        private static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll", ExactSpelling = true)]
        private static extern uint timeEndPeriod(uint uPeriod);

        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int NtQueryTimerResolution(
            out uint MinimumResolution,
            out uint MaximumResolution,
            out uint CurrentResolution);

        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int NtSetTimerResolution(
            uint DesiredResolution,
            bool SetResolution,
            out uint CurrentResolution);

        [DllImport("powrprof.dll", SetLastError = true)]
        private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("powrprof.dll", SetLastError = true)]
        private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);

        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        public static bool IsProtectedFromTrim(string processName)
        {
            if (string.IsNullOrEmpty(processName))
            {
                return true;
            }
            return ProtectedTrimProcesses.Contains(processName);
        }

        public static bool IsBackgroundThrottleTarget(string processName, bool throttleBrowsers)
        {
            if (string.IsNullOrEmpty(processName))
            {
                return false;
            }
            if (BackgroundThrottleTargets.Contains(processName))
            {
                return true;
            }
            if (throttleBrowsers && BrowserThrottleTargets.Contains(processName))
            {
                return true;
            }
            return false;
        }

        public static void ApplyRegistryPreferences(string playerExePath, NanoConfig config)
        {
            ApplyRegistryPreferences(
                playerExePath,
                config,
                DefaultGpuPreferencesSubKey,
                DefaultAppCompatLayersSubKey);
        }

        public static void ApplyRegistryPreferences(
            string playerExePath,
            NanoConfig config,
            string gpuSubKey,
            string appCompatSubKey)
        {
            if (string.IsNullOrEmpty(playerExePath) || config == null)
            {
                return;
            }

            ApplyGpuPreference(playerExePath, config.ForceHighPerfGpu, gpuSubKey);
            ApplyAppCompatLayers(
                playerExePath,
                config.DisableFullscreenOptimizations,
                config.DisableDpiScalingCompat,
                appCompatSubKey);
        }

        public static void ApplyGpuPreference(string exePath, bool enableHighPerf, string gpuSubKey)
        {
            if (string.IsNullOrEmpty(exePath) || string.IsNullOrEmpty(gpuSubKey))
            {
                return;
            }

            if (enableHighPerf)
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(gpuSubKey))
                {
                    if (key != null)
                    {
                        key.SetValue(exePath, "GpuPreference=2;", RegistryValueKind.String);
                    }
                }
            }
            else
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(gpuSubKey, true))
                {
                    if (key != null)
                    {
                        key.DeleteValue(exePath, false);
                    }
                }
            }
        }

        public static void ApplyAppCompatLayers(string exePath, bool disableFso, bool highDpiAware, string appCompatSubKey)
        {
            if (string.IsNullOrEmpty(exePath) || string.IsNullOrEmpty(appCompatSubKey))
            {
                return;
            }

            string value = BuildAppCompatValue(disableFso, highDpiAware);
            if (!string.IsNullOrEmpty(value))
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(appCompatSubKey))
                {
                    if (key != null)
                    {
                        key.SetValue(exePath, value, RegistryValueKind.String);
                    }
                }
            }
            else
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(appCompatSubKey, true))
                {
                    if (key != null)
                    {
                        key.DeleteValue(exePath, false);
                    }
                }
            }
        }

        public static string BuildAppCompatValue(bool disableFso, bool highDpiAware)
        {
            if (disableFso && highDpiAware)
            {
                return "~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE";
            }
            if (disableFso)
            {
                return "~ DISABLEDXMAXIMIZEDWINDOWEDMODE";
            }
            if (highDpiAware)
            {
                return "~ HIGHDPIAWARE";
            }
            return string.Empty;
        }

        public static bool ApplyWindowsGamingTweaks(bool enable)
        {
            return ApplyWindowsGamingTweaks(enable, false);
        }

        public static bool ApplyWindowsGamingTweaks(bool enableGameModeDvr, bool disableTransparency)
        {
            return ApplyWindowsGamingTweaks(
                enableGameModeDvr,
                disableTransparency,
                DefaultGamingBackupPath,
                DefaultGameBarSubKey,
                DefaultGameConfigStoreSubKey,
                DefaultGameDvrSubKey,
                DefaultPersonalizeSubKey);
        }

        public static bool ApplyWindowsGamingTweaks(
            bool enable,
            string backupPath,
            string gameBarSubKey,
            string gameConfigStoreSubKey,
            string gameDvrSubKey)
        {
            return ApplyWindowsGamingTweaks(
                enable,
                false,
                backupPath,
                gameBarSubKey,
                gameConfigStoreSubKey,
                gameDvrSubKey,
                DefaultPersonalizeSubKey);
        }

        public static bool ApplyWindowsGamingTweaks(
            bool enableGameModeDvr,
            bool disableTransparency,
            string backupPath,
            string gameBarSubKey,
            string gameConfigStoreSubKey,
            string gameDvrSubKey,
            string personalizeSubKey)
        {
            if (!enableGameModeDvr && !disableTransparency)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(backupPath))
            {
                if (!File.Exists(backupPath))
                {
                    WindowsGamingBackup backup = new WindowsGamingBackup();
                    backup.AutoGameModeEnabled = ReadDwordBackup(gameBarSubKey, "AutoGameModeEnabled");
                    backup.AllowAutoGameMode = ReadDwordBackup(gameBarSubKey, "AllowAutoGameMode");
                    backup.GameDvrEnabled = ReadDwordBackup(gameConfigStoreSubKey, "GameDVR_Enabled");
                    backup.GameDvrFseBehaviorMode = ReadDwordBackup(gameConfigStoreSubKey, "GameDVR_FSEBehaviorMode");
                    backup.GameDvrHonorUserFseBehaviorMode = ReadDwordBackup(gameConfigStoreSubKey, "GameDVR_HonorUserFSEBehaviorMode");
                    backup.GameDvrDxgiHonorFse = ReadDwordBackup(gameConfigStoreSubKey, "GameDVR_DXGIHonorFSEWindowsCompatible");
                    backup.AppCaptureEnabled = ReadDwordBackup(gameDvrSubKey, "AppCaptureEnabled");
                    backup.EnableTransparency = ReadDwordBackup(personalizeSubKey, "EnableTransparency");
                    backup.HasTransparencyBackup = true;
                    WriteGamingBackup(backupPath, backup);
                }
                else if (disableTransparency)
                {
                    try
                    {
                        string existingJson = File.ReadAllText(backupPath, Encoding.UTF8);
                        JavaScriptSerializer ser = new JavaScriptSerializer();
                        WindowsGamingBackup existing = ser.Deserialize<WindowsGamingBackup>(existingJson);
                        if (existing != null && !existing.HasTransparencyBackup)
                        {
                            existing.EnableTransparency = ReadDwordBackup(personalizeSubKey, "EnableTransparency");
                            existing.HasTransparencyBackup = true;
                            WriteGamingBackup(backupPath, existing);
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (enableGameModeDvr)
            {
                SetDwordValue(gameBarSubKey, "AutoGameModeEnabled", 1);
                SetDwordValue(gameBarSubKey, "AllowAutoGameMode", 1);
                SetDwordValue(gameConfigStoreSubKey, "GameDVR_Enabled", 0);
                SetDwordValue(gameConfigStoreSubKey, "GameDVR_FSEBehaviorMode", 2);
                SetDwordValue(gameConfigStoreSubKey, "GameDVR_HonorUserFSEBehaviorMode", 1);
                SetDwordValue(gameConfigStoreSubKey, "GameDVR_DXGIHonorFSEWindowsCompatible", 1);
                SetDwordValue(gameDvrSubKey, "AppCaptureEnabled", 0);
            }

            if (disableTransparency)
            {
                SetDwordValue(personalizeSubKey, "EnableTransparency", 0);
            }

            return true;
        }

        private static void WriteGamingBackup(string backupPath, WindowsGamingBackup backup)
        {
            string dir = Path.GetDirectoryName(backupPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            JavaScriptSerializer ser = new JavaScriptSerializer();
            string pretty = JsonPrettyPrinter.Format(ser.Serialize(backup));
            File.WriteAllText(backupPath, pretty, new UTF8Encoding(false));
        }

        public static string RestoreWindowsGamingTweaks()
        {
            return RestoreWindowsGamingTweaks(
                DefaultGamingBackupPath,
                DefaultGameBarSubKey,
                DefaultGameConfigStoreSubKey,
                DefaultGameDvrSubKey,
                DefaultPersonalizeSubKey);
        }

        public static string RestoreWindowsGamingTweaks(
            string backupPath,
            string gameBarSubKey,
            string gameConfigStoreSubKey,
            string gameDvrSubKey)
        {
            return RestoreWindowsGamingTweaks(
                backupPath,
                gameBarSubKey,
                gameConfigStoreSubKey,
                gameDvrSubKey,
                DefaultPersonalizeSubKey);
        }

        public static string RestoreWindowsGamingTweaks(
            string backupPath,
            string gameBarSubKey,
            string gameConfigStoreSubKey,
            string gameDvrSubKey,
            string personalizeSubKey)
        {
            if (string.IsNullOrEmpty(backupPath) || !File.Exists(backupPath))
            {
                return "No Windows gaming settings backup found.";
            }

            try
            {
                string json = File.ReadAllText(backupPath, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                WindowsGamingBackup backup = ser.Deserialize<WindowsGamingBackup>(json);
                if (backup == null)
                {
                    return "Invalid Windows gaming settings backup.";
                }

                RestoreDwordBackup(gameBarSubKey, "AutoGameModeEnabled", backup.AutoGameModeEnabled);
                RestoreDwordBackup(gameBarSubKey, "AllowAutoGameMode", backup.AllowAutoGameMode);
                RestoreDwordBackup(gameConfigStoreSubKey, "GameDVR_Enabled", backup.GameDvrEnabled);
                RestoreDwordBackup(gameConfigStoreSubKey, "GameDVR_FSEBehaviorMode", backup.GameDvrFseBehaviorMode);
                RestoreDwordBackup(gameConfigStoreSubKey, "GameDVR_HonorUserFSEBehaviorMode", backup.GameDvrHonorUserFseBehaviorMode);
                RestoreDwordBackup(gameConfigStoreSubKey, "GameDVR_DXGIHonorFSEWindowsCompatible", backup.GameDvrDxgiHonorFse);
                RestoreDwordBackup(gameDvrSubKey, "AppCaptureEnabled", backup.AppCaptureEnabled);
                if (backup.HasTransparencyBackup && !string.IsNullOrEmpty(personalizeSubKey))
                {
                    RestoreDwordBackup(personalizeSubKey, "EnableTransparency", backup.EnableTransparency);
                }

                File.Delete(backupPath);
                return "Restored original Windows Game Mode, GameDVR, and Transparency settings.";
            }
            catch (Exception ex)
            {
                return "Failed to restore Windows gaming settings: " + ex.Message;
            }
        }

        private static GamingRegValueBackup ReadDwordBackup(string subKey, string valueName)
        {
            GamingRegValueBackup entry = new GamingRegValueBackup();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(valueName);
                        if (val != null)
                        {
                            entry.Exists = true;
                            entry.Value = Convert.ToInt32(val);
                        }
                    }
                }
            }
            catch
            {
            }
            return entry;
        }

        private static void SetDwordValue(string subKey, string valueName, int value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey))
            {
                if (key != null)
                {
                    key.SetValue(valueName, value, RegistryValueKind.DWord);
                }
            }
        }

        private static void RestoreDwordBackup(string subKey, string valueName, GamingRegValueBackup backup)
        {
            if (backup == null || !backup.Exists)
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey, true))
                {
                    if (key != null)
                    {
                        key.DeleteValue(valueName, false);
                    }
                }
                return;
            }

            SetDwordValue(subKey, valueName, backup.Value);
        }

        public static bool SwitchToHighPerfPowerPlan(out Guid previousScheme)
        {
            previousScheme = Guid.Empty;
            IntPtr ptr = IntPtr.Zero;
            try
            {
                uint res = PowerGetActiveScheme(IntPtr.Zero, out ptr);
                if (res != 0 || ptr == IntPtr.Zero)
                {
                    return false;
                }

                previousScheme = (Guid)Marshal.PtrToStructure(ptr, typeof(Guid));
            }
            catch
            {
                return false;
            }
            finally
            {
                if (ptr != IntPtr.Zero)
                {
                    try { LocalFree(ptr); } catch { }
                }
            }

            if (previousScheme == HardwareProfiler.UltimatePerfPlanGuid ||
                previousScheme == HardwareProfiler.HighPerformancePlanGuid)
            {
                previousScheme = Guid.Empty;
                return false;
            }

            try
            {
                Guid ult = HardwareProfiler.UltimatePerfPlanGuid;
                if (PowerSetActiveScheme(IntPtr.Zero, ref ult) == 0)
                {
                    return true;
                }

                Guid high = HardwareProfiler.HighPerformancePlanGuid;
                if (PowerSetActiveScheme(IntPtr.Zero, ref high) == 0)
                {
                    return true;
                }
            }
            catch
            {
            }

            previousScheme = Guid.Empty;
            return false;
        }

        public static void RestorePowerPlan(Guid previousScheme)
        {
            if (previousScheme == Guid.Empty)
            {
                return;
            }

            try
            {
                Guid target = previousScheme;
                PowerSetActiveScheme(IntPtr.Zero, ref target);
            }
            catch
            {
            }
        }

        public static void AcquireTimerResolution(bool subMs, out uint requested100ns)
        {
            requested100ns = 0;

            try
            {
                PROCESS_POWER_THROTTLING_STATE state = new PROCESS_POWER_THROTTLING_STATE();
                state.Version = ProcessPowerThrottlingCurrentVersion;
                state.ControlMask = ProcessPowerThrottlingIgnoreTimerResolution;
                state.StateMask = 0;
                int size = Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE));
                SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, ref state, size);
            }
            catch
            {
            }

            try
            {
                timeBeginPeriod(1);
            }
            catch
            {
            }

            if (!subMs)
            {
                return;
            }

            try
            {
                uint minRes;
                uint maxRes;
                uint curRes;
                if (NtQueryTimerResolution(out minRes, out maxRes, out curRes) == 0 && maxRes > 0)
                {
                    uint target = Math.Max(maxRes, 5000u);
                    uint updatedCur;
                    if (NtSetTimerResolution(target, true, out updatedCur) == 0)
                    {
                        requested100ns = target;
                    }
                }
            }
            catch
            {
            }
        }

        public static void ReleaseTimerResolution(uint requested100ns)
        {
            if (requested100ns > 0)
            {
                try
                {
                    uint cur;
                    NtSetTimerResolution(requested100ns, false, out cur);
                }
                catch
                {
                }
            }

            try
            {
                timeEndPeriod(1);
            }
            catch
            {
            }
        }

        public static void TrimBackgroundWorkingSets(out int processesTrimmed, out long estimatedBytesReclaimed)
        {
            processesTrimmed = 0;
            estimatedBytesReclaimed = 0;
            int currentPid = Process.GetCurrentProcess().Id;

            Process[] all = Process.GetProcesses();
            for (int i = 0; i < all.Length; i++)
            {
                Process proc = all[i];
                try
                {
                    if (proc.Id == currentPid || IsProtectedFromTrim(proc.ProcessName) || proc.HasExited)
                    {
                        continue;
                    }

                    long before = proc.WorkingSet64;
                    if (EmptyWorkingSet(proc.Handle))
                    {
                        proc.Refresh();
                        long after = proc.WorkingSet64;
                        processesTrimmed++;
                        if (before > after)
                        {
                            estimatedBytesReclaimed += (before - after);
                        }
                    }
                }
                catch
                {
                }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }
        }

        public static List<ThrottledProcessRecord> ThrottleBackgroundProcesses(NanoConfig config)
        {
            List<ThrottledProcessRecord> records = new List<ThrottledProcessRecord>();
            if (config == null)
            {
                return records;
            }

            bool throttleBrowsers = config.ThrottleBrowsersDuringGame;
            int currentPid = Process.GetCurrentProcess().Id;
            Process[] all = Process.GetProcesses();

            for (int i = 0; i < all.Length; i++)
            {
                Process proc = all[i];
                try
                {
                    if (proc.Id == currentPid || proc.HasExited)
                    {
                        continue;
                    }

                    string name = proc.ProcessName;
                    if (!IsBackgroundThrottleTarget(name, throttleBrowsers))
                    {
                        continue;
                    }

                    ProcessPriorityClass original = proc.PriorityClass;
                    ProcessPriorityClass desired = string.Equals(name, "RobloxCrashHandler", StringComparison.OrdinalIgnoreCase)
                        ? ProcessPriorityClass.Idle
                        : ProcessPriorityClass.BelowNormal;

                    ThrottledProcessRecord rec = new ThrottledProcessRecord();
                    rec.Pid = proc.Id;
                    rec.Name = name;
                    rec.OriginalPriority = original;

                    if (original != desired)
                    {
                        proc.PriorityClass = desired;
                    }
                    SetEcoQos(proc.Handle, true);
                    if (config.EnableMemoryAndIoPriority)
                    {
                        rec.MemoryPriorityLowered = SetMemoryPriority(proc.Handle, MemoryPriorityVeryLow);
                        rec.IoPriorityLowered = SetIoPriority(proc.Handle, IoPriorityVeryLow);
                    }
                    records.Add(rec);
                }
                catch
                {
                }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }

            return records;
        }

        public static void RestoreThrottledProcesses(List<ThrottledProcessRecord> records)
        {
            if (records == null || records.Count == 0)
            {
                return;
            }

            for (int i = 0; i < records.Count; i++)
            {
                ThrottledProcessRecord rec = records[i];
                try
                {
                    using (Process proc = Process.GetProcessById(rec.Pid))
                    {
                        if (!proc.HasExited &&
                            string.Equals(proc.ProcessName, rec.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            proc.PriorityClass = rec.OriginalPriority;
                            SetEcoQos(proc.Handle, false);
                            if (rec.MemoryPriorityLowered)
                            {
                                SetMemoryPriority(proc.Handle, MemoryPriorityNormal);
                            }
                            if (rec.IoPriorityLowered)
                            {
                                SetIoPriority(proc.Handle, IoPriorityNormal);
                            }
                        }
                    }
                }
                catch
                {
                }
            }
        }

        public static void DemoteCrashHandlers()
        {
            Process[] handlers = Process.GetProcessesByName("RobloxCrashHandler");
            for (int i = 0; i < handlers.Length; i++)
            {
                try
                {
                    using (Process h = handlers[i])
                    {
                        if (!h.HasExited)
                        {
                            h.PriorityClass = ProcessPriorityClass.Idle;
                            SetEcoQos(h.Handle, true);
                            SetMemoryPriority(h.Handle, MemoryPriorityVeryLow);
                            SetIoPriority(h.Handle, IoPriorityVeryLow);
                        }
                    }
                }
                catch
                {
                }
            }
        }

        public static void TuneProcess(Process proc, NanoConfig config)
        {
            if (proc == null || config == null)
            {
                return;
            }

            try
            {
                if (proc.HasExited)
                {
                    return;
                }

                if (string.Equals(config.ProcessPriority, "High", StringComparison.OrdinalIgnoreCase))
                {
                    proc.PriorityClass = ProcessPriorityClass.High;
                }
                else if (string.Equals(config.ProcessPriority, "AboveNormal", StringComparison.OrdinalIgnoreCase))
                {
                    proc.PriorityClass = ProcessPriorityClass.AboveNormal;
                }
                else
                {
                    proc.PriorityClass = ProcessPriorityClass.Normal;
                }
            }
            catch
            {
            }

            try
            {
                if (!proc.HasExited)
                {
                    proc.PriorityBoostEnabled = true;
                }
            }
            catch
            {
            }

            if (config.DisableEcoQos)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        SetEcoQos(proc.Handle, false);
                    }
                }
                catch
                {
                }
            }

            if (config.EnableMemoryAndIoPriority)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        SetMemoryPriority(proc.Handle, MemoryPriorityNormal);
                    }
                }
                catch
                {
                }
            }

            if (string.Equals(config.AffinityMode, "SkipCore0", StringComparison.OrdinalIgnoreCase) &&
                Environment.ProcessorCount >= 4)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        int bitCount = Math.Min(Environment.ProcessorCount, 63);
                        long mask = (1L << bitCount) - 2L;
                        proc.ProcessorAffinity = new IntPtr(mask);
                    }
                }
                catch
                {
                }
            }
        }

        public static bool DisableEcoQos(IntPtr processHandle)
        {
            return SetEcoQos(processHandle, false);
        }

        public static bool SetEcoQos(IntPtr processHandle, bool enable)
        {
            if (processHandle == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                PROCESS_POWER_THROTTLING_STATE state = new PROCESS_POWER_THROTTLING_STATE();
                state.Version = ProcessPowerThrottlingCurrentVersion;
                state.ControlMask = ProcessPowerThrottlingExecutionSpeed;
                state.StateMask = enable ? ProcessPowerThrottlingExecutionSpeed : 0u;

                int size = Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE));
                return SetProcessInformation(processHandle, ProcessPowerThrottling, ref state, size);
            }
            catch
            {
                return false;
            }
        }

        public static bool SetMemoryPriority(IntPtr processHandle, uint memoryPriority)
        {
            if (processHandle == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                MEMORY_PRIORITY_INFORMATION info = new MEMORY_PRIORITY_INFORMATION();
                info.MemoryPriority = memoryPriority;
                int size = Marshal.SizeOf(typeof(MEMORY_PRIORITY_INFORMATION));
                return SetProcessMemoryInformation(processHandle, ProcessMemoryPriority, ref info, size);
            }
            catch
            {
                return false;
            }
        }

        public static bool SetIoPriority(IntPtr processHandle, int ioPriority)
        {
            if (processHandle == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                int prio = ioPriority;
                return NtSetInformationProcess(processHandle, ProcessIoPriority, ref prio, sizeof(int)) == 0;
            }
            catch
            {
                return false;
            }
        }

        public static void TuneAllActiveRobloxProcesses(NanoConfig config, out int tunedCount)
        {
            tunedCount = 0;
            Process[] active = Process.GetProcessesByName("RobloxPlayerBeta");
            for (int i = 0; i < active.Length; i++)
            {
                try
                {
                    using (Process p = active[i])
                    {
                        if (!p.HasExited)
                        {
                            TuneProcess(p, config);
                            tunedCount++;
                        }
                    }
                }
                catch
                {
                }
            }
        }

        public static void RunSessionOptimizer(int initialPid, NanoConfig config)
        {
            if (config == null)
            {
                return;
            }

            Guid previousPowerPlan = Guid.Empty;
            uint requestedTimer100ns = 0;
            bool timerAcquired = false;
            List<ThrottledProcessRecord> throttled = null;
            WifiSessionGuard wifiGuard = null;

            bool createdMutex = false;
            Mutex sessionMutex = null;
            try
            {
                sessionMutex = new Mutex(true, @"Local\NanoBloxSessionWatcher", out createdMutex);
                if (!createdMutex)
                {
                    // Another NanoBlox watcher already holds power/timer/throttle state
                    return;
                }

                if (config.EnableWifiLowLatencyMode)
                {
                    wifiGuard = WifiSessionGuard.Acquire();
                }

                if (config.SwitchHighPerfPowerPlan)
                {
                    SwitchToHighPerfPowerPlan(out previousPowerPlan);
                }

                if (config.EnableTimerResolutionWatcher || config.EnableSubMsTimerResolution)
                {
                    AcquireTimerResolution(config.EnableSubMsTimerResolution, out requestedTimer100ns);
                    timerAcquired = true;
                }

                if (config.EnableBackgroundRamTrim)
                {
                    int trimmed;
                    long reclaimed;
                    TrimBackgroundWorkingSets(out trimmed, out reclaimed);
                }

                if (config.EnableBackgroundCpuThrottle)
                {
                    throttled = ThrottleBackgroundProcesses(config);
                }

                // Multi-stage re-tuning for delayed splash -> game process handoffs
                int[] stageDelaysMs = new int[] { 2500, 4500, 8000 };
                for (int s = 0; s < stageDelaysMs.Length; s++)
                {
                    if (!WaitForInitialOrAnyRobloxDelay(initialPid, stageDelaysMs[s]))
                    {
                        break;
                    }

                    int dummyCount;
                    TuneAllActiveRobloxProcesses(config, out dummyCount);
                    if (config.EnableBackgroundCpuThrottle)
                    {
                        DemoteCrashHandlers();
                    }
                }

                // Block at 0.00% CPU until initial PID and all active RobloxPlayerBeta processes exit
                MonitorRobloxSessionUntilExit(initialPid, config);
            }
            finally
            {
                if (wifiGuard != null)
                {
                    try { wifiGuard.Dispose(); } catch { }
                }
                if (throttled != null)
                {
                    RestoreThrottledProcesses(throttled);
                }
                if (timerAcquired)
                {
                    ReleaseTimerResolution(requestedTimer100ns);
                }
                if (previousPowerPlan != Guid.Empty)
                {
                    RestorePowerPlan(previousPowerPlan);
                }
                if (sessionMutex != null)
                {
                    if (createdMutex)
                    {
                        try { sessionMutex.ReleaseMutex(); } catch { }
                    }
                    try { sessionMutex.Dispose(); } catch { }
                }
            }
        }

        private static bool WaitForInitialOrAnyRobloxDelay(int initialPid, int delayMs)
        {
            if (initialPid > 0)
            {
                try
                {
                    using (Process p = Process.GetProcessById(initialPid))
                    {
                        if (!p.HasExited)
                        {
                            // Returns true if exited early, false if still running after delayMs
                            bool exitedEarly = p.WaitForExit(delayMs);
                            if (!exitedEarly)
                            {
                                return true;
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            Process[] active = Process.GetProcessesByName("RobloxPlayerBeta");
            bool anyAlive = false;
            try
            {
                for (int i = 0; i < active.Length; i++)
                {
                    try
                    {
                        if (!active[i].HasExited)
                        {
                            anyAlive = true;
                            break;
                        }
                    }
                    catch
                    {
                    }
                }
            }
            finally
            {
                for (int i = 0; i < active.Length; i++)
                {
                    try { active[i].Dispose(); } catch { }
                }
            }

            if (!anyAlive)
            {
                return false;
            }

            Thread.Sleep(Math.Min(delayMs, 2000));
            return true;
        }

        private static void MonitorRobloxSessionUntilExit(int initialPid, NanoConfig config)
        {
            if (config == null || !config.EnableContinuousRamGuard)
            {
                WaitUntilRobloxExits(initialPid);
                return;
            }

            int thresholdMb = config.RamGuardThresholdMb >= 256 ? config.RamGuardThresholdMb : 1300;
            while (true)
            {
                Process watchTarget = FindLiveRobloxWatchTarget(initialPid);
                if (watchTarget == null)
                {
                    break;
                }

                bool exited = false;
                try
                {
                    using (watchTarget)
                    {
                        exited = watchTarget.WaitForExit(60000);
                    }
                }
                catch
                {
                    exited = true;
                }

                if (!exited)
                {
                    long availMb = HardwareProfiler.CaptureAvailableRamMb();
                    if (availMb > 0 && availMb < thresholdMb)
                    {
                        int trimmed;
                        long reclaimed;
                        TrimBackgroundWorkingSets(out trimmed, out reclaimed);
                        if (config.EnableBackgroundCpuThrottle)
                        {
                            DemoteCrashHandlers();
                        }
                    }
                }
            }
        }

        private static Process FindLiveRobloxWatchTarget(int initialPid)
        {
            if (initialPid > 0)
            {
                try
                {
                    Process initial = Process.GetProcessById(initialPid);
                    if (!initial.HasExited)
                    {
                        return initial;
                    }
                    initial.Dispose();
                }
                catch
                {
                }
            }

            Process[] active = Process.GetProcessesByName("RobloxPlayerBeta");
            Process found = null;
            for (int i = 0; i < active.Length; i++)
            {
                if (found == null)
                {
                    try
                    {
                        if (!active[i].HasExited)
                        {
                            found = active[i];
                            continue;
                        }
                    }
                    catch
                    {
                    }
                }
                try { active[i].Dispose(); } catch { }
            }
            return found;
        }

        private static void WaitUntilRobloxExits(int initialPid)
        {
            if (initialPid > 0)
            {
                try
                {
                    using (Process proc = Process.GetProcessById(initialPid))
                    {
                        if (!proc.HasExited)
                        {
                            proc.WaitForExit();
                        }
                    }
                }
                catch
                {
                }
            }

            while (true)
            {
                Process[] active = Process.GetProcessesByName("RobloxPlayerBeta");
                if (active.Length == 0)
                {
                    break;
                }

                bool waitedAny = false;
                for (int i = 0; i < active.Length; i++)
                {
                    try
                    {
                        using (Process p = active[i])
                        {
                            if (!p.HasExited)
                            {
                                waitedAny = true;
                                p.WaitForExit();
                            }
                        }
                    }
                    catch
                    {
                    }
                }

                if (!waitedAny)
                {
                    break;
                }
            }
        }

        public static bool BoostRunningRoblox(NanoConfig config, bool attachWatcher, out string summary)
        {
            int tunedCount;
            TuneAllActiveRobloxProcesses(config, out tunedCount);
            if (tunedCount == 0)
            {
                summary = "No running RobloxPlayerBeta.exe process found.";
                return false;
            }

            if (config.EnableBackgroundCpuThrottle)
            {
                DemoteCrashHandlers();
            }

            int trimmedProcs = 0;
            long reclaimedBytes = 0;
            if (config.EnableBackgroundRamTrim)
            {
                TrimBackgroundWorkingSets(out trimmedProcs, out reclaimedBytes);
            }

            double reclaimedMb = reclaimedBytes / (1024.0 * 1024.0);
            summary = string.Format(
                "Boosted {0} Roblox process(es) | Trimmed {1} background apps (~{2:F1} MB RAM freed).",
                tunedCount,
                trimmedProcs,
                reclaimedMb);

            if (attachWatcher)
            {
                Process[] active = Process.GetProcessesByName("RobloxPlayerBeta");
                int firstPid = 0;
                if (active.Length > 0)
                {
                    firstPid = active[0].Id;
                }
                for (int i = 0; i < active.Length; i++)
                {
                    try { active[i].Dispose(); } catch { }
                }
                if (firstPid > 0)
                {
                    RunSessionOptimizer(firstPid, config);
                }
            }

            return true;
        }
    }
}

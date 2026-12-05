using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NanoBlox.Core
{
    public sealed class HardwareSnapshot
    {
        public string CpuName { get; set; }
        public int LogicalProcessors { get; set; }
        public long TotalRamMb { get; set; }
        public long AvailableRamMb { get; set; }
        public int MemoryLoadPercent { get; set; }
        public int DisplayWidth { get; set; }
        public int DisplayHeight { get; set; }
        public int RefreshRateHz { get; set; }
        public Guid ActivePowerPlanGuid { get; set; }
        public string ActivePowerPlanName { get; set; }
        public bool GameModeEnabled { get; set; }
        public bool GameDvrEnabled { get; set; }
        public long NvidiaDxCacheMb { get; set; }
        public string ConnectedWifiAdapter { get; set; }

        public HardwareSnapshot()
        {
            CpuName = "Unknown CPU";
            ActivePowerPlanName = "Unknown";
            ConnectedWifiAdapter = string.Empty;
        }
    }

    public static class HardwareProfiler
    {
        public static readonly Guid HighPerformancePlanGuid = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
        public static readonly Guid BalancedPlanGuid = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
        public static readonly Guid PowerSaverPlanGuid = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");
        public static readonly Guid UltimatePerfPlanGuid = new Guid("e9a42b02-d5df-448d-aa00-03f14749eb61");

        private const int ENUM_CURRENT_SETTINGS = -1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DEVMODE
        {
            private const int CCHDEVICENAME = 32;
            private const int CCHFORMNAME = 32;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHDEVICENAME)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHFORMNAME)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("powrprof.dll", SetLastError = true)]
        private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LocalFree(IntPtr hMem);

        public static HardwareSnapshot Capture()
        {
            HardwareSnapshot snap = new HardwareSnapshot();
            snap.LogicalProcessors = Environment.ProcessorCount;
            snap.CpuName = ReadCpuName();

            ReadMemory(snap);
            ReadDisplay(snap);
            ReadPowerScheme(snap);
            ReadGamingRegistry(snap);
            snap.NvidiaDxCacheMb = ReadNvidiaDxCacheMb();
            snap.ConnectedWifiAdapter = WifiOptimizer.DetectConnectedWifiName();
            return snap;
        }

        public static long CaptureAvailableRamMb()
        {
            try
            {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref mem))
                {
                    return (long)(mem.ullAvailPhys / (1024UL * 1024UL));
                }
            }
            catch
            {
            }
            return -1;
        }

        private static string ReadCpuName()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("ProcessorNameString");
                        if (val != null)
                        {
                            string s = val.ToString().Trim();
                            if (!string.IsNullOrEmpty(s))
                            {
                                return s;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            return "CPU";
        }

        private static void ReadMemory(HardwareSnapshot snap)
        {
            try
            {
                MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
                mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref mem))
                {
                    snap.TotalRamMb = (long)(mem.ullTotalPhys / (1024UL * 1024UL));
                    snap.AvailableRamMb = (long)(mem.ullAvailPhys / (1024UL * 1024UL));
                    snap.MemoryLoadPercent = (int)mem.dwMemoryLoad;
                }
            }
            catch
            {
            }
        }

        private static void ReadDisplay(HardwareSnapshot snap)
        {
            try
            {
                DEVMODE dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
                {
                    snap.DisplayWidth = dm.dmPelsWidth;
                    snap.DisplayHeight = dm.dmPelsHeight;
                    snap.RefreshRateHz = dm.dmDisplayFrequency;
                }
            }
            catch
            {
            }

            if (snap.DisplayWidth <= 0) snap.DisplayWidth = 1920;
            if (snap.DisplayHeight <= 0) snap.DisplayHeight = 1080;
            if (snap.RefreshRateHz <= 0) snap.RefreshRateHz = 60;
        }

        private static void ReadPowerScheme(HardwareSnapshot snap)
        {
            IntPtr ptr = IntPtr.Zero;
            try
            {
                uint res = PowerGetActiveScheme(IntPtr.Zero, out ptr);
                if (res == 0 && ptr != IntPtr.Zero)
                {
                    Guid guid = (Guid)Marshal.PtrToStructure(ptr, typeof(Guid));
                    snap.ActivePowerPlanGuid = guid;
                    snap.ActivePowerPlanName = GetPowerPlanFriendlyName(guid);
                }
            }
            catch
            {
            }
            finally
            {
                if (ptr != IntPtr.Zero)
                {
                    try { LocalFree(ptr); } catch { }
                }
            }
        }

        public static string GetPowerPlanFriendlyName(Guid guid)
        {
            if (guid == HighPerformancePlanGuid) return "High performance";
            if (guid == BalancedPlanGuid) return "Balanced";
            if (guid == PowerSaverPlanGuid) return "Power saver";
            if (guid == UltimatePerfPlanGuid) return "Ultimate Performance";
            if (guid == Guid.Empty) return "Unknown";
            return "Custom";
        }

        private static void ReadGamingRegistry(HardwareSnapshot snap)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar"))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("AutoGameModeEnabled");
                        snap.GameModeEnabled = (v != null && Convert.ToInt32(v) == 1);
                    }
                }
            }
            catch
            {
            }

            snap.GameDvrEnabled = true;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore"))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("GameDVR_Enabled");
                        if (v != null)
                        {
                            snap.GameDvrEnabled = (Convert.ToInt32(v) != 0);
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private static long ReadNvidiaDxCacheMb()
        {
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string dxCache = Path.Combine(Path.Combine(localApp, "NVIDIA"), "DXCache");
                if (!Directory.Exists(dxCache))
                {
                    return 0;
                }

                long bytes = 0;
                string[] files = Directory.GetFiles(dxCache, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    try { bytes += new FileInfo(files[i]).Length; } catch { }
                }
                return bytes / (1024L * 1024L);
            }
            catch
            {
                return 0;
            }
        }

        public static List<string> BuildRecommendations(HardwareSnapshot snap)
        {
            List<string> recs = new List<string>();
            if (snap == null)
            {
                return recs;
            }

            if (snap.NvidiaDxCacheMb >= 900)
            {
                recs.Add(string.Format(
                    "NVIDIA DXCache is {0} MB (near 1 GB cap): Clear in System & Bloat + raise NVCP cache to 10 GB.",
                    snap.NvidiaDxCacheMb));
            }

            if (!string.IsNullOrEmpty(snap.ConnectedWifiAdapter))
            {
                recs.Add("Wi-Fi active: Keep Wi-Fi Low-Latency Mode ON to stop 60s background scan spikes.");
            }

            if (snap.TotalRamMb > 0 && (snap.TotalRamMb <= 8500 || snap.AvailableRamMb <= 2048))
            {
                recs.Add(string.Format(
                    "{0:F1} GB RAM ({1:F1} GB free): Enable RAM Trim, Continuous RAM Guard & CPU Throttling.",
                    snap.TotalRamMb / 1024.0,
                    snap.AvailableRamMb / 1024.0));
            }

            if (snap.LogicalProcessors > 0 && snap.LogicalProcessors <= 4)
            {
                recs.Add(string.Format(
                    "{0} CPU threads: Demote CrashHandler/background apps & use 0.5ms timer.",
                    snap.LogicalProcessors));
            }

            if (string.Equals(snap.ActivePowerPlanName, "Balanced", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(snap.ActivePowerPlanName, "Power saver", StringComparison.OrdinalIgnoreCase))
            {
                recs.Add(string.Format(
                    "Power Plan is {0}: Auto-switch to High performance during gameplay.",
                    snap.ActivePowerPlanName));
            }

            if (!snap.GameModeEnabled || snap.GameDvrEnabled)
            {
                recs.Add(string.Format(
                    "GameMode={0}, GameDVR={1}: Apply Windows Gaming Tuning.",
                    snap.GameModeEnabled ? "ON" : "OFF",
                    snap.GameDvrEnabled ? "ON" : "OFF"));
            }

            if (recs.Count == 0)
            {
                recs.Add("System looks well-tuned. Competitive or HardwareAuto profile ready.");
            }

            return recs;
        }
    }
}

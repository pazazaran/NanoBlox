using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using NanoBlox.Core;

namespace NanoBlox.Models
{
    public enum PerformanceProfile
    {
        MaxFps,
        Competitive,
        Balanced,
        HardwareAuto,
        Custom
    }

    public enum GraphicsApiMode
    {
        Auto,
        D3D11,
        Vulkan,
        OpenGL
    }

    public enum ProcessPriorityMode
    {
        Normal,
        AboveNormal,
        High
    }

    public enum AffinityMode
    {
        AllCores,
        SkipCore0
    }

    public sealed class NanoConfig
    {
        public string Profile { get; set; }
        public string PreferredRegion { get; set; }

        // Official Roblox Allowlisted FastFlags
        public string GraphicsApi { get; set; }
        public bool TextureQualityOverrideEnabled { get; set; }
        public int TextureQualityOverride { get; set; }
        public int ForceMsaaSamples { get; set; }
        public bool EnableCsgLodOverride { get; set; }
        public int CsgLodDistance { get; set; }
        public int CsgLodL12 { get; set; }
        public int CsgLodL23 { get; set; }
        public int CsgLodL34 { get; set; }
        public int FrmQualityLevelOverride { get; set; }
        public bool DisableGrass { get; set; }
        public bool PauseVoxelizer { get; set; }
        public bool GraySky { get; set; }
        public bool AltEnterFullscreen { get; set; }
        public bool DisableDpiScale { get; set; }

        // GlobalBasicSettings_13.xml sync
        public bool SyncGlobalBasicSettings { get; set; }
        public bool LaunchFullscreen { get; set; }
        public int FramerateCap { get; set; }
        public int SavedQualityLevel { get; set; }
        public bool ReducedMotion { get; set; }
        public bool DisableVr { get; set; }
        public bool DisableMicroProfiler { get; set; }

        // Windows OS & Process optimization
        public bool ForceHighPerfGpu { get; set; }
        public bool DisableFullscreenOptimizations { get; set; }
        public bool DisableDpiScalingCompat { get; set; }
        public bool EnableGameModeAndDisableDvr { get; set; }
        public bool DisableWindowsTransparency { get; set; }
        public string ProcessPriority { get; set; }
        public bool DisableEcoQos { get; set; }
        public string AffinityMode { get; set; }
        public bool EnableMemoryAndIoPriority { get; set; }
        public bool EnableTimerResolutionWatcher { get; set; }
        public bool EnableSubMsTimerResolution { get; set; }
        public bool SwitchHighPerfPowerPlan { get; set; }
        public bool EnableBackgroundRamTrim { get; set; }
        public bool EnableContinuousRamGuard { get; set; }
        public int RamGuardThresholdMb { get; set; }
        public bool EnableBackgroundCpuThrottle { get; set; }
        public bool EnableWifiLowLatencyMode { get; set; }
        public bool ThrottleBrowsersDuringGame { get; set; }
        public bool CheckUpdatesOnLaunch { get; set; }
        public bool SyncBloxstrapVersionIfPresent { get; set; }

        public NanoConfig()
        {
            ApplyCompetitiveDefaults(this);
        }

        public static NanoConfig CreatePreset(string name)
        {
            NanoConfig cfg = new NanoConfig();

            if (string.Equals(name, "MaxFps", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Max FPS", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Profile = "MaxFps";
                cfg.PreferredRegion = "NA";
                cfg.GraphicsApi = "D3D11";
                cfg.TextureQualityOverrideEnabled = true;
                cfg.TextureQualityOverride = 0;
                cfg.ForceMsaaSamples = 0;
                cfg.EnableCsgLodOverride = true;
                cfg.CsgLodDistance = 0;
                cfg.CsgLodL12 = 0;
                cfg.CsgLodL23 = 0;
                cfg.CsgLodL34 = 0;
                cfg.FrmQualityLevelOverride = 1;
                cfg.DisableGrass = true;
                cfg.PauseVoxelizer = true;
                cfg.GraySky = true;
                cfg.AltEnterFullscreen = true;
                cfg.DisableDpiScale = true;
                cfg.SyncGlobalBasicSettings = true;
                cfg.LaunchFullscreen = true;
                cfg.FramerateCap = 240;
                cfg.SavedQualityLevel = 1;
                cfg.ReducedMotion = true;
                cfg.DisableVr = true;
                cfg.DisableMicroProfiler = true;
                cfg.ForceHighPerfGpu = true;
                cfg.DisableFullscreenOptimizations = true;
                cfg.DisableDpiScalingCompat = true;
                cfg.EnableGameModeAndDisableDvr = true;
                cfg.DisableWindowsTransparency = true;
                cfg.ProcessPriority = "High";
                cfg.DisableEcoQos = true;
                cfg.AffinityMode = "AllCores";
                cfg.EnableMemoryAndIoPriority = true;
                cfg.EnableTimerResolutionWatcher = true;
                cfg.EnableSubMsTimerResolution = true;
                cfg.SwitchHighPerfPowerPlan = true;
                cfg.EnableBackgroundRamTrim = true;
                cfg.EnableContinuousRamGuard = true;
                cfg.RamGuardThresholdMb = 1300;
                cfg.EnableBackgroundCpuThrottle = true;
                cfg.EnableWifiLowLatencyMode = true;
                cfg.ThrottleBrowsersDuringGame = false;
                cfg.CheckUpdatesOnLaunch = false;
                cfg.SyncBloxstrapVersionIfPresent = true;
                return cfg;
            }

            if (string.Equals(name, "Balanced", StringComparison.OrdinalIgnoreCase))
            {
                cfg.Profile = "Balanced";
                cfg.PreferredRegion = "NA";
                cfg.GraphicsApi = "Auto";
                cfg.TextureQualityOverrideEnabled = false;
                cfg.TextureQualityOverride = 2;
                cfg.ForceMsaaSamples = 0;
                cfg.EnableCsgLodOverride = false;
                cfg.CsgLodDistance = 200;
                cfg.CsgLodL12 = 400;
                cfg.CsgLodL23 = 600;
                cfg.CsgLodL34 = 800;
                cfg.FrmQualityLevelOverride = 0;
                cfg.DisableGrass = false;
                cfg.PauseVoxelizer = false;
                cfg.GraySky = false;
                cfg.AltEnterFullscreen = true;
                cfg.DisableDpiScale = true;
                cfg.SyncGlobalBasicSettings = true;
                cfg.LaunchFullscreen = false;
                cfg.FramerateCap = 144;
                cfg.SavedQualityLevel = 0;
                cfg.ReducedMotion = false;
                cfg.DisableVr = true;
                cfg.DisableMicroProfiler = true;
                cfg.ForceHighPerfGpu = true;
                cfg.DisableFullscreenOptimizations = false;
                cfg.DisableDpiScalingCompat = true;
                cfg.EnableGameModeAndDisableDvr = false;
                cfg.DisableWindowsTransparency = false;
                cfg.ProcessPriority = "AboveNormal";
                cfg.DisableEcoQos = true;
                cfg.AffinityMode = "AllCores";
                cfg.EnableMemoryAndIoPriority = false;
                cfg.EnableTimerResolutionWatcher = false;
                cfg.EnableSubMsTimerResolution = false;
                cfg.SwitchHighPerfPowerPlan = false;
                cfg.EnableBackgroundRamTrim = false;
                cfg.EnableContinuousRamGuard = false;
                cfg.RamGuardThresholdMb = 1300;
                cfg.EnableBackgroundCpuThrottle = false;
                cfg.EnableWifiLowLatencyMode = false;
                cfg.ThrottleBrowsersDuringGame = false;
                cfg.CheckUpdatesOnLaunch = false;
                cfg.SyncBloxstrapVersionIfPresent = true;
                return cfg;
            }

            ApplyCompetitiveDefaults(cfg);
            return cfg;
        }

        public static NanoConfig CreateHardwareTunedPreset(HardwareSnapshot hw)
        {
            bool constrainedHardware = (hw != null && (hw.LogicalProcessors <= 4 || hw.TotalRamMb <= 8500));
            NanoConfig cfg = CreatePreset(constrainedHardware ? "MaxFps" : "Competitive");
            cfg.Profile = "HardwareAuto";

            if (hw != null)
            {
                if (hw.RefreshRateHz >= 144)
                {
                    cfg.FramerateCap = 240;
                }
                else if (hw.RefreshRateHz >= 120)
                {
                    cfg.FramerateCap = 240;
                }
                else if (hw.RefreshRateHz >= 95)
                {
                    cfg.FramerateCap = 200;
                }
                else
                {
                    cfg.FramerateCap = 120;
                }

                if (hw.TotalRamMb <= 12288 || hw.LogicalProcessors <= 6)
                {
                    cfg.EnableBackgroundRamTrim = true;
                    cfg.EnableContinuousRamGuard = true;
                    cfg.RamGuardThresholdMb = 1300;
                    cfg.EnableBackgroundCpuThrottle = true;
                    cfg.EnableMemoryAndIoPriority = true;
                    cfg.SwitchHighPerfPowerPlan = true;
                    cfg.EnableSubMsTimerResolution = true;
                    cfg.EnableGameModeAndDisableDvr = true;
                    cfg.EnableTimerResolutionWatcher = true;
                }
                else
                {
                    cfg.EnableContinuousRamGuard = false;
                    cfg.EnableMemoryAndIoPriority = false;
                }

                cfg.DisableWindowsTransparency = (hw.TotalRamMb <= 8500);
                cfg.EnableWifiLowLatencyMode = !string.IsNullOrEmpty(hw.ConnectedWifiAdapter);
            }

            return cfg;
        }

        private static void ApplyCompetitiveDefaults(NanoConfig cfg)
        {
            cfg.Profile = "Competitive";
            cfg.PreferredRegion = "NA";
            cfg.GraphicsApi = "D3D11";
            cfg.TextureQualityOverrideEnabled = true;
            cfg.TextureQualityOverride = 0;
            cfg.ForceMsaaSamples = 0;
            cfg.EnableCsgLodOverride = true;
            cfg.CsgLodDistance = 0;
            cfg.CsgLodL12 = 50;
            cfg.CsgLodL23 = 100;
            cfg.CsgLodL34 = 150;
            cfg.FrmQualityLevelOverride = 1;
            cfg.DisableGrass = true;
            cfg.PauseVoxelizer = false;
            cfg.GraySky = false;
            cfg.AltEnterFullscreen = true;
            cfg.DisableDpiScale = true;
            cfg.SyncGlobalBasicSettings = true;
            cfg.LaunchFullscreen = true;
            cfg.FramerateCap = 240;
            cfg.SavedQualityLevel = 1;
            cfg.ReducedMotion = true;
            cfg.DisableVr = true;
            cfg.DisableMicroProfiler = true;
            cfg.ForceHighPerfGpu = true;
            cfg.DisableFullscreenOptimizations = true;
            cfg.DisableDpiScalingCompat = true;
            cfg.EnableGameModeAndDisableDvr = true;
            cfg.DisableWindowsTransparency = false;
            cfg.ProcessPriority = "High";
            cfg.DisableEcoQos = true;
            cfg.AffinityMode = "AllCores";
            cfg.EnableMemoryAndIoPriority = true;
            cfg.EnableTimerResolutionWatcher = true;
            cfg.EnableSubMsTimerResolution = true;
            cfg.SwitchHighPerfPowerPlan = true;
            cfg.EnableBackgroundRamTrim = true;
            cfg.EnableContinuousRamGuard = true;
            cfg.RamGuardThresholdMb = 1300;
            cfg.EnableBackgroundCpuThrottle = true;
            cfg.EnableWifiLowLatencyMode = true;
            cfg.ThrottleBrowsersDuringGame = false;
            cfg.CheckUpdatesOnLaunch = false;
            cfg.SyncBloxstrapVersionIfPresent = true;
        }

        public NanoConfig Clone()
        {
            NanoConfig copy = new NanoConfig();
            copy.Profile = Profile;
            copy.PreferredRegion = PreferredRegion;
            copy.GraphicsApi = GraphicsApi;
            copy.TextureQualityOverrideEnabled = TextureQualityOverrideEnabled;
            copy.TextureQualityOverride = TextureQualityOverride;
            copy.ForceMsaaSamples = ForceMsaaSamples;
            copy.EnableCsgLodOverride = EnableCsgLodOverride;
            copy.CsgLodDistance = CsgLodDistance;
            copy.CsgLodL12 = CsgLodL12;
            copy.CsgLodL23 = CsgLodL23;
            copy.CsgLodL34 = CsgLodL34;
            copy.FrmQualityLevelOverride = FrmQualityLevelOverride;
            copy.DisableGrass = DisableGrass;
            copy.PauseVoxelizer = PauseVoxelizer;
            copy.GraySky = GraySky;
            copy.AltEnterFullscreen = AltEnterFullscreen;
            copy.DisableDpiScale = DisableDpiScale;
            copy.SyncGlobalBasicSettings = SyncGlobalBasicSettings;
            copy.LaunchFullscreen = LaunchFullscreen;
            copy.FramerateCap = FramerateCap;
            copy.SavedQualityLevel = SavedQualityLevel;
            copy.ReducedMotion = ReducedMotion;
            copy.DisableVr = DisableVr;
            copy.DisableMicroProfiler = DisableMicroProfiler;
            copy.ForceHighPerfGpu = ForceHighPerfGpu;
            copy.DisableFullscreenOptimizations = DisableFullscreenOptimizations;
            copy.DisableDpiScalingCompat = DisableDpiScalingCompat;
            copy.EnableGameModeAndDisableDvr = EnableGameModeAndDisableDvr;
            copy.DisableWindowsTransparency = DisableWindowsTransparency;
            copy.ProcessPriority = ProcessPriority;
            copy.DisableEcoQos = DisableEcoQos;
            copy.AffinityMode = AffinityMode;
            copy.EnableMemoryAndIoPriority = EnableMemoryAndIoPriority;
            copy.EnableTimerResolutionWatcher = EnableTimerResolutionWatcher;
            copy.EnableSubMsTimerResolution = EnableSubMsTimerResolution;
            copy.SwitchHighPerfPowerPlan = SwitchHighPerfPowerPlan;
            copy.EnableBackgroundRamTrim = EnableBackgroundRamTrim;
            copy.EnableContinuousRamGuard = EnableContinuousRamGuard;
            copy.RamGuardThresholdMb = RamGuardThresholdMb;
            copy.EnableBackgroundCpuThrottle = EnableBackgroundCpuThrottle;
            copy.EnableWifiLowLatencyMode = EnableWifiLowLatencyMode;
            copy.ThrottleBrowsersDuringGame = ThrottleBrowsersDuringGame;
            copy.CheckUpdatesOnLaunch = CheckUpdatesOnLaunch;
            copy.SyncBloxstrapVersionIfPresent = SyncBloxstrapVersionIfPresent;
            return copy;
        }
    }

    public static class JsonPrettyPrinter
    {
        public static string Format(string rawJson)
        {
            if (string.IsNullOrEmpty(rawJson))
            {
                return "{}";
            }

            StringBuilder sb = new StringBuilder(rawJson.Length * 2);
            int indent = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < rawJson.Length; i++)
            {
                char ch = rawJson[i];

                if (inString)
                {
                    sb.Append(ch);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (ch == '\\')
                    {
                        escaped = true;
                    }
                    else if (ch == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (char.IsWhiteSpace(ch))
                {
                    continue;
                }

                if (ch == '"')
                {
                    inString = true;
                    sb.Append(ch);
                }
                else if (ch == '{' || ch == '[')
                {
                    sb.Append(ch);
                    char nextNonSpace = PeekNextNonWhitespace(rawJson, i + 1);
                    if ((ch == '{' && nextNonSpace == '}') || (ch == '[' && nextNonSpace == ']'))
                    {
                        i = SkipWhitespaceIndex(rawJson, i + 1);
                        sb.Append(rawJson[i]);
                    }
                    else
                    {
                        indent++;
                        sb.Append(Environment.NewLine);
                        AppendIndent(sb, indent);
                    }
                }
                else if (ch == '}' || ch == ']')
                {
                    indent = Math.Max(0, indent - 1);
                    sb.Append(Environment.NewLine);
                    AppendIndent(sb, indent);
                    sb.Append(ch);
                }
                else if (ch == ',')
                {
                    sb.Append(',');
                    sb.Append(Environment.NewLine);
                    AppendIndent(sb, indent);
                }
                else if (ch == ':')
                {
                    sb.Append(": ");
                }
                else
                {
                    sb.Append(ch);
                }
            }

            return sb.ToString();
        }

        private static char PeekNextNonWhitespace(string s, int start)
        {
            for (int i = start; i < s.Length; i++)
            {
                if (!char.IsWhiteSpace(s[i]))
                {
                    return s[i];
                }
            }
            return '\0';
        }

        private static int SkipWhitespaceIndex(string s, int start)
        {
            for (int i = start; i < s.Length; i++)
            {
                if (!char.IsWhiteSpace(s[i]))
                {
                    return i;
                }
            }
            return s.Length - 1;
        }

        private static void AppendIndent(StringBuilder sb, int indent)
        {
            for (int i = 0; i < indent; i++)
            {
                sb.Append("  ");
            }
        }
    }

    public static class ConfigStore
    {
        public static string DefaultConfigDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "NanoBlox");
            }
        }

        public static string DefaultConfigPath
        {
            get { return Path.Combine(DefaultConfigDir, "config.json"); }
        }

        public static NanoConfig Load()
        {
            return Load(DefaultConfigPath);
        }

        public static NanoConfig Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return new NanoConfig();
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrEmpty(json))
                {
                    return new NanoConfig();
                }

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                NanoConfig loaded = serializer.Deserialize<NanoConfig>(json);
                if (loaded == null)
                {
                    return new NanoConfig();
                }

                Sanitize(loaded);
                return loaded;
            }
            catch
            {
                return new NanoConfig();
            }
        }

        public static void Save(NanoConfig config)
        {
            Save(config, DefaultConfigPath);
        }

        public static void Save(NanoConfig config, string path)
        {
            if (config == null)
            {
                throw new ArgumentNullException("config");
            }

            Sanitize(config);
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string raw = serializer.Serialize(config);
            string pretty = JsonPrettyPrinter.Format(raw);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, pretty, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        private static void Sanitize(NanoConfig cfg)
        {
            if (string.IsNullOrEmpty(cfg.Profile) ||
                (!string.Equals(cfg.Profile, "MaxFps", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(cfg.Profile, "Competitive", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(cfg.Profile, "Balanced", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(cfg.Profile, "HardwareAuto", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(cfg.Profile, "Custom", StringComparison.OrdinalIgnoreCase)))
            {
                cfg.Profile = "Competitive";
            }
            if (string.IsNullOrEmpty(cfg.PreferredRegion)) cfg.PreferredRegion = "NA";
            if (string.IsNullOrEmpty(cfg.GraphicsApi)) cfg.GraphicsApi = "D3D11";
            if (string.IsNullOrEmpty(cfg.ProcessPriority)) cfg.ProcessPriority = "High";
            if (string.IsNullOrEmpty(cfg.AffinityMode)) cfg.AffinityMode = "AllCores";
            if (cfg.TextureQualityOverride < 0) cfg.TextureQualityOverride = 0;
            if (cfg.TextureQualityOverride > 3) cfg.TextureQualityOverride = 3;
            if (cfg.FrmQualityLevelOverride < 0) cfg.FrmQualityLevelOverride = 0;
            if (cfg.FrmQualityLevelOverride > 21) cfg.FrmQualityLevelOverride = 21;
            if (cfg.SavedQualityLevel < 0) cfg.SavedQualityLevel = 0;
            if (cfg.SavedQualityLevel > 10) cfg.SavedQualityLevel = 10;
            if (cfg.FramerateCap < 0) cfg.FramerateCap = 0;
            if (cfg.RamGuardThresholdMb < 256) cfg.RamGuardThresholdMb = 1300;
        }
    }
}

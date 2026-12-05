using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using NanoBlox.Models;

namespace NanoBlox.Core
{
    public sealed class ApplySummary
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public RobloxInstallation ActiveInstall { get; set; }
        public int FlagCount { get; set; }
        public List<string> FlagPathsWritten { get; set; }
        public bool XmlSynced { get; set; }
        public bool OsPrefsApplied { get; set; }
        public bool GamingTweaksApplied { get; set; }

        public ApplySummary()
        {
            Message = string.Empty;
            FlagPathsWritten = new List<string>();
        }
    }

    public static class LaunchEngine
    {
        public static ApplySummary ApplyOptimizations(NanoConfig config)
        {
            ApplySummary summary = new ApplySummary();
            if (config == null)
            {
                summary.Success = false;
                summary.Message = "Configuration is null.";
                return summary;
            }

            RobloxInstallation primary = RobloxLocator.FindPrimaryInstallation();
            if (primary == null || !File.Exists(primary.PlayerExePath))
            {
                summary.Success = false;
                summary.Message = "No RobloxPlayerBeta.exe installation found in LocalAppData\\Roblox\\Versions or Bloxstrap\\Versions.";
                return summary;
            }

            summary.ActiveInstall = primary;
            SortedDictionary<string, object> flags = FastFlagAllowlist.BuildFlagDictionary(config);
            summary.FlagCount = flags.Count;

            string primaryFlagPath = FastFlagAllowlist.WriteClientAppSettings(primary.VersionDir, config);
            summary.FlagPathsWritten.Add(primaryFlagPath);

            if (config.SyncBloxstrapVersionIfPresent)
            {
                List<RobloxInstallation> all = RobloxLocator.FindInstallations();
                for (int i = 0; i < all.Count; i++)
                {
                    RobloxInstallation inst = all[i];
                    if (string.Equals(inst.Source, "Bloxstrap", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(inst.VersionDir, primary.VersionDir, StringComparison.OrdinalIgnoreCase))
                    {
                        string extraPath = FastFlagAllowlist.WriteClientAppSettings(inst.VersionDir, config);
                        summary.FlagPathsWritten.Add(extraPath);
                        break;
                    }
                }
            }

            summary.XmlSynced = GlobalSettingsSync.Sync(config);

            WindowsOptimizer.ApplyRegistryPreferences(primary.PlayerExePath, config);
            summary.OsPrefsApplied = true;
            summary.GamingTweaksApplied = WindowsOptimizer.ApplyWindowsGamingTweaks(
                config.EnableGameModeAndDisableDvr,
                config.DisableWindowsTransparency);

            summary.Success = true;
            summary.Message = string.Format(
                "Applied {0} allowlisted FastFlags ({1}), XML sync={2}, GameMode/DVR={3} to {4}.",
                summary.FlagCount,
                config.Profile,
                summary.XmlSynced ? "Yes" : "Skipped",
                summary.GamingTweaksApplied ? "Tuned" : "Unchanged",
                primary.VersionName);

            return summary;
        }

        public static string BuildPlayerArguments(string launchTarget, bool isAppMode)
        {
            if (isAppMode || string.IsNullOrEmpty(launchTarget) || string.IsNullOrEmpty(launchTarget.Trim()))
            {
                return "--app";
            }

            string trimmed = launchTarget.Trim().Trim('"');
            if (IsDigitsOnly(trimmed))
            {
                return string.Format("\"roblox://experiences/start?placeId={0}\"", trimmed);
            }

            return string.Format("\"{0}\"", trimmed);
        }

        public static bool IsDigitsOnly(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] < '0' || value[i] > '9')
                {
                    return false;
                }
            }
            return true;
        }

        public static bool RequiresSessionWatcher(NanoConfig config)
        {
            if (config == null) return false;
            return config.EnableTimerResolutionWatcher ||
                   config.EnableSubMsTimerResolution ||
                   config.SwitchHighPerfPowerPlan ||
                   config.EnableBackgroundCpuThrottle ||
                   config.EnableMemoryAndIoPriority ||
                   config.EnableWifiLowLatencyMode ||
                   config.EnableContinuousRamGuard;
        }

        public static bool Launch(NanoConfig config, string launchTarget, bool isAppMode, out string statusMessage)
        {
            ApplySummary summary = ApplyOptimizations(config);
            if (!summary.Success || summary.ActiveInstall == null)
            {
                statusMessage = summary.Message;
                return false;
            }

            if (config.CheckUpdatesOnLaunch)
            {
                RemoteVersionInfo latest = RobloxLocator.CheckLatestVersion(2000);
                if (latest.Success &&
                    !string.Equals(latest.ClientVersionUpload, summary.ActiveInstall.VersionName, StringComparison.OrdinalIgnoreCase))
                {
                    string updateMsg;
                    RobloxLocator.RunOfficialUpdater(summary.ActiveInstall, out updateMsg);
                    summary = ApplyOptimizations(config);
                    if (!summary.Success || summary.ActiveInstall == null)
                    {
                        statusMessage = summary.Message;
                        return false;
                    }
                }
            }

            string args = BuildPlayerArguments(launchTarget, isAppMode);
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = summary.ActiveInstall.PlayerExePath;
            psi.Arguments = args;
            psi.WorkingDirectory = summary.ActiveInstall.VersionDir;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Normal;

            try
            {
                Process proc = Process.Start(psi);
                if (proc == null)
                {
                    statusMessage = "Failed to start RobloxPlayerBeta.exe.";
                    return false;
                }

                WindowsOptimizer.TuneProcess(proc, config);

                if (RequiresSessionWatcher(config))
                {
                    statusMessage = string.Format(
                        "Launched {0} with session optimizer (PID {1}).",
                        summary.ActiveInstall.VersionName,
                        proc.Id);
                    WindowsOptimizer.RunSessionOptimizer(proc.Id, config);
                }
                else
                {
                    if (config.EnableBackgroundRamTrim)
                    {
                        int trimmed;
                        long reclaimed;
                        WindowsOptimizer.TrimBackgroundWorkingSets(out trimmed, out reclaimed);
                    }
                    Thread.Sleep(1500);
                    WindowsOptimizer.TuneProcess(proc, config);
                    statusMessage = string.Format(
                        "Launched {0} (PID {1}) and exited (0 MB overhead).",
                        summary.ActiveInstall.VersionName,
                        proc.Id);
                    proc.Dispose();
                }

                return true;
            }
            catch (Exception ex)
            {
                statusMessage = "Launch failed: " + ex.Message;
                return false;
            }
        }

        public static bool BoostRunning(NanoConfig config, bool attachWatcher, out string statusMessage)
        {
            ApplySummary summary = ApplyOptimizations(config);
            if (!summary.Success)
            {
                statusMessage = summary.Message;
                return false;
            }

            string boostMsg;
            bool ok = WindowsOptimizer.BoostRunningRoblox(config, attachWatcher, out boostMsg);
            statusMessage = ok ? boostMsg : summary.Message + " " + boostMsg;
            return ok;
        }

        public static bool LaunchBestServer(NanoConfig config, string placeId, bool preferActiveLobby, out string statusMessage)
        {
            string targetPlace = placeId != null ? placeId.Trim() : string.Empty;
            if (string.IsNullOrEmpty(targetPlace))
            {
                statusMessage = "Place ID is required.";
                return false;
            }
            string launchStatus;
            bool ok = Launch(config, targetPlace, false, out launchStatus);
            statusMessage = ok
                ? string.Format("Launched Place {0} via nearest regional matchmaker. {1}", targetPlace, launchStatus)
                : launchStatus;
            return ok;
        }

        public static bool LaunchSpecificServer(NanoConfig config, string placeId, string jobId, out string statusMessage)
        {
            string targetPlace = placeId != null ? placeId.Trim() : string.Empty;
            if (string.IsNullOrEmpty(targetPlace))
            {
                statusMessage = "Place ID is required.";
                return false;
            }
            string uri = ServerSniper.BuildDirectServerUri(targetPlace, jobId);
            return Launch(config, uri, false, out statusMessage);
        }
    }
}

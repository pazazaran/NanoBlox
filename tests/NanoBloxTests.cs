using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml.Linq;
using Microsoft.Win32;
using NanoBlox;
using NanoBlox.Core;
using NanoBlox.Models;

namespace NanoBlox.Tests
{
    internal static class Assert
    {
        public static void IsTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception("Assertion failed (IsTrue): " + message);
            }
        }

        public static void IsFalse(bool condition, string message)
        {
            if (condition)
            {
                throw new Exception("Assertion failed (IsFalse): " + message);
            }
        }

        public static void AreEqual(object expected, object actual, string message)
        {
            if (!object.Equals(expected, actual))
            {
                throw new Exception(string.Format(
                    "Assertion failed (AreEqual): {0} | Expected: '{1}', Actual: '{2}'",
                    message,
                    expected == null ? "null" : expected.ToString(),
                    actual == null ? "null" : actual.ToString()));
            }
        }
    }

    internal static class NanoBloxTests
    {
        public static int Main(string[] args)
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "NanoBloxTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            string testRegRoot = @"Software\NanoBloxUnitTest_" + Guid.NewGuid().ToString("N");

            int passed = 0;
            try
            {
                RunTest("ConfigStore_RoundTrip_And_Presets", delegate { TestConfigRoundTripAndPresets(tempRoot); }, ref passed);
                RunTest("MaxFpsPreset_And_Allowlist", delegate { TestMaxFpsPresetAndAllowlist(); }, ref passed);
                RunTest("FastFlagAllowlist_Strictness_And_JsonWrite", delegate { TestFastFlagAllowlist(tempRoot); }, ref passed);
                RunTest("GlobalSettingsSync_Update_And_RestoreBackup", delegate { TestGlobalSettingsSync(tempRoot); }, ref passed);
                RunTest("GlobalSettingsSync_SyncsFullscreen", delegate { TestGlobalSettingsFullscreen(tempRoot); }, ref passed);
                RunTest("RobloxLocator_FindNewestPlayer_IgnoreStudio", delegate { TestRobloxLocator(tempRoot); }, ref passed);
                RunTest("BloatCleaner_ProtectsActiveAndStudio_CleansOld", delegate { TestBloatCleaner(tempRoot); }, ref passed);
                RunTest("BloatCleaner_IncludesNvidiaDxCache_WithSafeDefaultChecked", delegate { TestBloatCleanerNvidiaDxCache(tempRoot); }, ref passed);
                RunTest("ProtocolRegistrar_And_WindowsOptimizer_Isolated", delegate { TestProtocolAndOsRegistry(tempRoot, testRegRoot); }, ref passed);
                RunTest("WindowsOptimizer_GamingTweaks_BackupAndRestore_Isolated", delegate { TestGamingTweaksBackupRestore(tempRoot, testRegRoot); }, ref passed);
                RunTest("WindowsOptimizer_Transparency_BackupAndRestore_Isolated", delegate { TestTransparencyBackupRestore(tempRoot, testRegRoot); }, ref passed);
                RunTest("WindowsOptimizer_ProtectedProcessGuard", delegate { TestProtectedProcessGuards(); }, ref passed);
                RunTest("HardwareProfiler_DetectsSpecs_And_AutoTunes", delegate { TestHardwareProfilerAndAutoTune(); }, ref passed);
                RunTest("ServerUtility_PickBestServer_And_LogParser", delegate { TestServerUtilityAndLogParser(tempRoot); }, ref passed);
                RunTest("ServerUtility_RegionMatcher_AllRegions", delegate { TestRegionMatcher(); }, ref passed);
                RunTest("ServerUtility_PickHealthyServer_SkipsExcludedAndLowFps", delegate { TestPickHealthyServer(); }, ref passed);
                RunTest("CliRouting_And_LaunchArgsBuilder", delegate { TestCliAndArgsBuilder(); }, ref passed);
                RunTest("CliRouting_BoostFlags", delegate { TestCliBoostFlags(); }, ref passed);
                RunTest("CliRouting_ServerAndHelpFlags", delegate { TestCliServerAndHelpFlags(); }, ref passed);

                Console.WriteLine();
                Console.WriteLine(string.Format("ALL TESTS PASSED ({0}/19)", passed));
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("TEST SUITE FAILED: " + ex.ToString());
                return 1;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempRoot))
                    {
                        Directory.Delete(tempRoot, true);
                    }
                }
                catch
                {
                }
                try
                {
                    Registry.CurrentUser.DeleteSubKeyTree(testRegRoot, false);
                }
                catch
                {
                }
            }
        }

        private static void RunTest(string name, Action action, ref int passed)
        {
            action();
            passed++;
            Console.WriteLine("[PASS] " + name);
        }

        private static void TestConfigRoundTripAndPresets(string tempRoot)
        {
            string cfgPath = Path.Combine(tempRoot, "config.json");
            NanoConfig maxFps = NanoConfig.CreatePreset("MaxFps");
            Assert.AreEqual("MaxFps", maxFps.Profile, "MaxFps profile name");
            Assert.AreEqual(0, maxFps.TextureQualityOverride, "MaxFps texture quality");
            Assert.IsTrue(maxFps.PauseVoxelizer, "MaxFps pause voxelizer");
            Assert.IsTrue(maxFps.GraySky, "MaxFps gray sky");
            Assert.IsTrue(maxFps.EnableSubMsTimerResolution, "MaxFps 0.5ms timer");
            Assert.IsTrue(maxFps.SwitchHighPerfPowerPlan, "MaxFps power plan switch");

            NanoConfig balanced = NanoConfig.CreatePreset("Balanced");
            Assert.AreEqual("Balanced", balanced.Profile, "Balanced profile name");
            Assert.AreEqual("Auto", balanced.GraphicsApi, "Balanced GraphicsApi");
            Assert.AreEqual(144, balanced.FramerateCap, "Balanced FramerateCap");
            Assert.IsFalse(balanced.EnableTimerResolutionWatcher, "Balanced watcher off");
            Assert.IsFalse(balanced.EnableBackgroundRamTrim, "Balanced RAM trim off");

            NanoConfig comp = NanoConfig.CreatePreset("Competitive");
            comp.FramerateCap = 360;
            comp.GraySky = true;
            comp.ThrottleBrowsersDuringGame = true;
            ConfigStore.Save(comp, cfgPath);

            Assert.IsTrue(File.Exists(cfgPath), "Config file saved");
            NanoConfig loaded = ConfigStore.Load(cfgPath);
            Assert.AreEqual("Competitive", loaded.Profile, "Loaded profile");
            Assert.AreEqual(360, loaded.FramerateCap, "Loaded FramerateCap");
            Assert.IsTrue(loaded.GraySky, "Loaded GraySky");
            Assert.IsTrue(loaded.DisableEcoQos, "Loaded DisableEcoQos");
            Assert.IsTrue(loaded.ThrottleBrowsersDuringGame, "Loaded ThrottleBrowsersDuringGame");
        }

        private static void TestFastFlagAllowlist(string tempRoot)
        {
            string[] presets = new string[] { "MaxFps", "Competitive", "Balanced" };
            for (int i = 0; i < presets.Length; i++)
            {
                NanoConfig cfg = NanoConfig.CreatePreset(presets[i]);
                SortedDictionary<string, object> dict = FastFlagAllowlist.BuildFlagDictionary(cfg);
                foreach (string key in dict.Keys)
                {
                    Assert.IsTrue(
                        FastFlagAllowlist.AllowedFlags.Contains(key),
                        string.Format("Flag {0} in preset {1} must be allowlisted", key, presets[i]));
                }
            }

            string[] apis = new string[] { "Auto", "D3D11", "Vulkan", "OpenGL" };
            for (int i = 0; i < apis.Length; i++)
            {
                NanoConfig cfg = NanoConfig.CreatePreset("Competitive");
                cfg.GraphicsApi = apis[i];
                SortedDictionary<string, object> flags = FastFlagAllowlist.BuildFlagDictionary(cfg);
                int apiFlags = 0;
                if (flags.ContainsKey("FFlagDebugGraphicsPreferD3D11")) apiFlags++;
                if (flags.ContainsKey("FFlagDebugGraphicsPreferVulkan")) apiFlags++;
                if (flags.ContainsKey("FFlagDebugGraphicsPreferOpenGL")) apiFlags++;

                int expectedCount = string.Equals(apis[i], "Auto", StringComparison.Ordinal) ? 0 : 1;
                Assert.AreEqual(expectedCount, apiFlags, "Graphics API mutual exclusion for " + apis[i]);
            }

            string versionDir = Path.Combine(tempRoot, "FakeVersion");
            Directory.CreateDirectory(versionDir);
            NanoConfig compCfg = NanoConfig.CreatePreset("Competitive");
            string writtenPath = FastFlagAllowlist.WriteClientAppSettings(versionDir, compCfg);
            Assert.IsTrue(File.Exists(writtenPath), "ClientAppSettings.json created");

            string jsonText = File.ReadAllText(writtenPath, Encoding.UTF8);
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> parsed = ser.Deserialize<Dictionary<string, object>>(jsonText);
            Assert.IsTrue(parsed.ContainsKey("FFlagDebugGraphicsPreferD3D11"), "D3D11 flag present in JSON");
            Assert.AreEqual(0, Convert.ToInt32(parsed["FIntFRMMaxGrassDistance"]), "Grass distance 0 in Competitive");
        }

        private static void TestGlobalSettingsSync(string tempRoot)
        {
            string xmlPath = Path.Combine(tempRoot, "GlobalBasicSettings_13.xml");
            string sampleXml =
                "<roblox version=\"4\">\r\n" +
                "\t<External>null</External>\r\n" +
                "\t<Item class=\"UserGameSettings\" referent=\"RBX123\">\r\n" +
                "\t\t<Properties>\r\n" +
                "\t\t\t<int name=\"FramerateCap\">60</int>\r\n" +
                "\t\t\t<bool name=\"Fullscreen\">false</bool>\r\n" +
                "\t\t\t<int name=\"GraphicsQualityLevel\">5</int>\r\n" +
                "\t\t\t<float name=\"MasterVolume\">0.75</float>\r\n" +
                "\t\t\t<float name=\"MouseSensitivity\">0.25</float>\r\n" +
                "\t\t\t<string name=\"CompletedTutorials\">tut1,tut2</string>\r\n" +
                "\t\t\t<bool name=\"ReducedMotion\">false</bool>\r\n" +
                "\t\t\t<token name=\"SavedQualityLevel\">5</token>\r\n" +
                "\t\t\t<bool name=\"VREnabled\">true</bool>\r\n" +
                "\t\t</Properties>\r\n" +
                "\t</Item>\r\n" +
                "</roblox>";
            File.WriteAllText(xmlPath, sampleXml, new UTF8Encoding(false));

            NanoConfig cfg = NanoConfig.CreatePreset("Competitive");
            cfg.FramerateCap = 240;
            cfg.SavedQualityLevel = 1;
            cfg.ReducedMotion = true;
            cfg.DisableVr = true;

            bool ok = GlobalSettingsSync.Sync(xmlPath, cfg);
            Assert.IsTrue(ok, "GlobalSettingsSync.Sync returned true");
            Assert.IsTrue(File.Exists(xmlPath + ".nanoblox.bak"), "Backup file created");

            XDocument doc = XDocument.Load(xmlPath);
            XElement props = doc.Root.Element("Item").Element("Properties");
            Assert.AreEqual("240", GetPropValue(props, "FramerateCap"), "FramerateCap updated to 240");
            Assert.AreEqual("1", GetPropValue(props, "SavedQualityLevel"), "SavedQualityLevel updated to 1");
            Assert.AreEqual("1", GetPropValue(props, "GraphicsQualityLevel"), "GraphicsQualityLevel updated to 1");
            Assert.AreEqual("true", GetPropValue(props, "ReducedMotion"), "ReducedMotion updated to true");
            Assert.AreEqual("false", GetPropValue(props, "VREnabled"), "VREnabled set to false");
            Assert.AreEqual("0.25", GetPropValue(props, "MouseSensitivity"), "MouseSensitivity untouched");
            Assert.AreEqual("0.75", GetPropValue(props, "MasterVolume"), "MasterVolume untouched");
            Assert.AreEqual("tut1,tut2", GetPropValue(props, "CompletedTutorials"), "CompletedTutorials untouched");

            bool restored = GlobalSettingsSync.RestoreBackup(xmlPath);
            Assert.IsTrue(restored, "RestoreBackup returned true");
            XDocument docRestored = XDocument.Load(xmlPath);
            XElement propsRestored = docRestored.Root.Element("Item").Element("Properties");
            Assert.AreEqual("60", GetPropValue(propsRestored, "FramerateCap"), "FramerateCap restored to 60");
        }

        private static void TestGlobalSettingsFullscreen(string tempRoot)
        {
            string xmlPath = Path.Combine(tempRoot, "GlobalBasicSettings_FS.xml");
            string sampleXml =
                "<roblox version=\"4\">\r\n" +
                "\t<Item class=\"UserGameSettings\" referent=\"RBX999\">\r\n" +
                "\t\t<Properties>\r\n" +
                "\t\t\t<bool name=\"Fullscreen\">false</bool>\r\n" +
                "\t\t\t<bool name=\"ReducedMotion\">false</bool>\r\n" +
                "\t\t</Properties>\r\n" +
                "\t</Item>\r\n" +
                "</roblox>";
            File.WriteAllText(xmlPath, sampleXml, new UTF8Encoding(false));

            NanoConfig cfg = NanoConfig.CreatePreset("Competitive");
            cfg.LaunchFullscreen = true;
            GlobalSettingsSync.Sync(xmlPath, cfg);

            XDocument doc1 = XDocument.Load(xmlPath);
            XElement props1 = doc1.Root.Element("Item").Element("Properties");
            Assert.AreEqual("true", GetPropValue(props1, "Fullscreen"), "Fullscreen synced to true");

            cfg.LaunchFullscreen = false;
            GlobalSettingsSync.Sync(xmlPath, cfg);
            XDocument doc2 = XDocument.Load(xmlPath);
            XElement props2 = doc2.Root.Element("Item").Element("Properties");
            Assert.AreEqual("false", GetPropValue(props2, "Fullscreen"), "Fullscreen synced to false");

            GlobalSettingsSync.RestoreBackup(xmlPath);
            XDocument doc3 = XDocument.Load(xmlPath);
            XElement props3 = doc3.Root.Element("Item").Element("Properties");
            Assert.AreEqual("false", GetPropValue(props3, "Fullscreen"), "Fullscreen restored from backup");
        }

        private static string GetPropValue(XElement props, string name)
        {
            foreach (XElement child in props.Elements())
            {
                XAttribute attr = child.Attribute("name");
                if (attr != null && attr.Value == name)
                {
                    return child.Value;
                }
            }
            return null;
        }

        private static void TestRobloxLocator(string tempRoot)
        {
            string robloxVersions = Path.Combine(tempRoot, "Roblox", "Versions");
            string bloxVersions = Path.Combine(tempRoot, "Bloxstrap", "Versions");

            string oldDir = Path.Combine(robloxVersions, "version-old1111111111111");
            string newDir = Path.Combine(robloxVersions, "version-new2222222222222");
            string studioDir = Path.Combine(robloxVersions, "version-stu3333333333333");
            string bloxDir = Path.Combine(bloxVersions, "version-new2222222222222");

            Directory.CreateDirectory(oldDir);
            Directory.CreateDirectory(newDir);
            Directory.CreateDirectory(studioDir);
            Directory.CreateDirectory(bloxDir);

            string oldExe = Path.Combine(oldDir, "RobloxPlayerBeta.exe");
            string newExe = Path.Combine(newDir, "RobloxPlayerBeta.exe");
            string studioExe = Path.Combine(studioDir, "RobloxStudioBeta.exe");
            string bloxExe = Path.Combine(bloxDir, "RobloxPlayerBeta.exe");

            File.WriteAllText(oldExe, "old");
            File.WriteAllText(newExe, "new");
            File.WriteAllText(studioExe, "studio");
            File.WriteAllText(bloxExe, "blox");

            File.SetLastWriteTimeUtc(oldExe, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(newExe, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(bloxExe, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

            List<RobloxInstallation> list = RobloxLocator.FindInstallations(robloxVersions, bloxVersions);
            Assert.AreEqual(3, list.Count, "3 player installations found (Studio ignored)");
            Assert.AreEqual("version-new2222222222222", list[0].VersionName, "Newest version first");
            Assert.AreEqual("Roblox", list[0].Source, "Official Roblox source prioritized over Bloxstrap on tie");

            RobloxInstallation primary = RobloxLocator.FindPrimaryInstallation(robloxVersions, bloxVersions);
            Assert.IsTrue(primary != null, "Primary installation found");
            Assert.AreEqual(newExe, primary.PlayerExePath, "Primary points to newest RobloxPlayerBeta.exe");
        }

        private static void TestBloatCleaner(string tempRoot)
        {
            string rbxRoot = Path.Combine(tempRoot, "CleanerRoblox");
            string tmpRoot = Path.Combine(tempRoot, "CleanerTemp");
            string versionsDir = Path.Combine(rbxRoot, "Versions");

            string activeDir = Path.Combine(versionsDir, "version-active");
            string old1Dir = Path.Combine(versionsDir, "version-old1");
            string old2Dir = Path.Combine(versionsDir, "version-old2");
            string studioDir = Path.Combine(versionsDir, "version-studio");

            Directory.CreateDirectory(activeDir);
            Directory.CreateDirectory(old1Dir);
            Directory.CreateDirectory(old2Dir);
            Directory.CreateDirectory(studioDir);

            File.WriteAllBytes(Path.Combine(activeDir, "RobloxPlayerBeta.exe"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(old1Dir, "RobloxPlayerBeta.exe"), new byte[2048]);
            File.WriteAllBytes(Path.Combine(old2Dir, "RobloxPlayerBeta.exe"), new byte[4096]);
            File.WriteAllBytes(Path.Combine(studioDir, "RobloxStudioBeta.exe"), new byte[8192]);

            string logsDir = Path.Combine(rbxRoot, "logs");
            string dlDir = Path.Combine(rbxRoot, "Downloads");
            string winTempRbx = Path.Combine(tmpRoot, "Roblox");
            Directory.CreateDirectory(logsDir);
            Directory.CreateDirectory(dlDir);
            Directory.CreateDirectory(winTempRbx);
            File.WriteAllBytes(Path.Combine(logsDir, "crash.log"), new byte[512]);
            File.WriteAllBytes(Path.Combine(dlDir, "pkg.zip"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(winTempRbx, "cache.tmp"), new byte[256]);

            List<BloatCategory> scanned = BloatCleaner.Scan(rbxRoot, tmpRoot, "version-active");
            BloatCategory staleCat = null;
            for (int i = 0; i < scanned.Count; i++)
            {
                if (scanned[i].Id == "stale-versions")
                {
                    staleCat = scanned[i];
                    break;
                }
            }

            Assert.IsTrue(staleCat != null, "stale-versions category present");
            Assert.AreEqual(2, staleCat.ItemCount, "Only 2 old player versions flagged");
            Assert.AreEqual(6144L, staleCat.TotalBytes, "Old player version byte total exact");
            Assert.IsFalse(staleCat.Paths.Contains(activeDir), "Active version must NOT be in bloat paths");
            Assert.IsFalse(staleCat.Paths.Contains(studioDir), "Studio version must NOT be in bloat paths");

            CleanResult cleanRes = BloatCleaner.Clean(scanned);
            Assert.IsTrue(cleanRes.BytesFreed >= 7936L, "Cleaned expected bytes");
            Assert.IsTrue(Directory.Exists(activeDir), "Active player dir preserved after Clean");
            Assert.IsTrue(File.Exists(Path.Combine(activeDir, "RobloxPlayerBeta.exe")), "Active exe preserved");
            Assert.IsTrue(Directory.Exists(studioDir), "Studio dir preserved after Clean");
            Assert.IsTrue(File.Exists(Path.Combine(studioDir, "RobloxStudioBeta.exe")), "Studio exe preserved");
            Assert.IsFalse(Directory.Exists(old1Dir), "Old player dir 1 removed");
            Assert.IsFalse(Directory.Exists(old2Dir), "Old player dir 2 removed");
        }

        private static void TestProtocolAndOsRegistry(string tempRoot, string testRegRoot)
        {
            string classesSubKey = testRegRoot + @"\Classes";
            string backupPath = Path.Combine(tempRoot, "protocol_backup.json");

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(classesSubKey + @"\roblox-player\shell\open\command"))
            {
                k.SetValue(null, "\"C:\\Fake\\Bloxstrap.exe\" -player \"%1\"", RegistryValueKind.String);
                k.SetValue("version", "version-test123", RegistryValueKind.String);
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(classesSubKey + @"\roblox\shell\open\command"))
            {
                k.SetValue(null, "\"C:\\Fake\\Bloxstrap.exe\" -player \"%1\"", RegistryValueKind.String);
            }

            ProtocolStatus before = ProtocolRegistrar.GetStatus(classesSubKey, backupPath);
            Assert.AreEqual("Bloxstrap", before.CurrentHandler, "Detected Bloxstrap handler");
            Assert.IsFalse(before.HasBackup, "No backup before register");

            RobloxInstallation fakeInstall = new RobloxInstallation();
            fakeInstall.VersionName = "version-test123";
            fakeInstall.PlayerExePath = @"C:\Fake\RobloxPlayerBeta.exe";

            ProtocolRegistrar.Register(@"C:\Fake\NanoBlox.exe", classesSubKey, backupPath, fakeInstall);
            ProtocolStatus during = ProtocolRegistrar.GetStatus(classesSubKey, backupPath);
            Assert.AreEqual("NanoBlox", during.CurrentHandler, "Handler switched to NanoBlox");
            Assert.IsTrue(during.HasBackup, "Backup JSON created");

            string restoreMsg = ProtocolRegistrar.RestorePrevious(classesSubKey, backupPath, fakeInstall);
            Assert.IsTrue(restoreMsg.IndexOf("Restored", StringComparison.OrdinalIgnoreCase) >= 0, "Restore message ok");
            ProtocolStatus after = ProtocolRegistrar.GetStatus(classesSubKey, backupPath);
            Assert.AreEqual("Bloxstrap", after.CurrentHandler, "Bloxstrap restored cleanly");
            Assert.IsFalse(after.HasBackup, "Backup cleaned up after restore");

            string gpuSubKey = testRegRoot + @"\DirectX\UserGpuPreferences";
            string compatSubKey = testRegRoot + @"\AppCompatFlags\Layers";
            NanoConfig cfg = NanoConfig.CreatePreset("Competitive");

            WindowsOptimizer.ApplyRegistryPreferences(fakeInstall.PlayerExePath, cfg, gpuSubKey, compatSubKey);
            using (RegistryKey gpuKey = Registry.CurrentUser.OpenSubKey(gpuSubKey))
            {
                Assert.AreEqual("GpuPreference=2;", gpuKey.GetValue(fakeInstall.PlayerExePath).ToString(), "High-Perf GPU reg set");
            }
            using (RegistryKey compatKey = Registry.CurrentUser.OpenSubKey(compatSubKey))
            {
                Assert.AreEqual(
                    "~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE",
                    compatKey.GetValue(fakeInstall.PlayerExePath).ToString(),
                    "AppCompat FSO+HighDPI reg set");
            }

            cfg.ForceHighPerfGpu = false;
            cfg.DisableFullscreenOptimizations = false;
            cfg.DisableDpiScalingCompat = false;
            WindowsOptimizer.ApplyRegistryPreferences(fakeInstall.PlayerExePath, cfg, gpuSubKey, compatSubKey);
            using (RegistryKey gpuKey = Registry.CurrentUser.OpenSubKey(gpuSubKey))
            {
                Assert.AreEqual(null, gpuKey.GetValue(fakeInstall.PlayerExePath), "GPU pref removed when unchecked");
            }
            using (RegistryKey compatKey = Registry.CurrentUser.OpenSubKey(compatSubKey))
            {
                Assert.AreEqual(null, compatKey.GetValue(fakeInstall.PlayerExePath), "Compat layer removed when unchecked");
            }
        }

        private static void TestGamingTweaksBackupRestore(string tempRoot, string testRegRoot)
        {
            string gameBarKey = testRegRoot + @"\GameBar";
            string gameConfigKey = testRegRoot + @"\GameConfigStore";
            string gameDvrKey = testRegRoot + @"\GameDVR";
            string backupPath = Path.Combine(tempRoot, "windows_gaming_backup.json");

            // Seed realistic defaults matching user PC
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(gameBarKey))
            {
                k.SetValue("AutoGameModeEnabled", 0, RegistryValueKind.DWord);
                k.SetValue("AllowAutoGameMode", 0, RegistryValueKind.DWord);
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(gameConfigKey))
            {
                k.SetValue("GameDVR_Enabled", 1, RegistryValueKind.DWord);
                k.SetValue("GameDVR_FSEBehaviorMode", 0, RegistryValueKind.DWord);
                k.SetValue("GameDVR_HonorUserFSEBehaviorMode", 0, RegistryValueKind.DWord);
                k.SetValue("GameDVR_DXGIHonorFSEWindowsCompatible", 0, RegistryValueKind.DWord);
            }

            bool applied = WindowsOptimizer.ApplyWindowsGamingTweaks(true, backupPath, gameBarKey, gameConfigKey, gameDvrKey);
            Assert.IsTrue(applied, "ApplyWindowsGamingTweaks returned true");
            Assert.IsTrue(File.Exists(backupPath), "Gaming backup JSON created");

            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameBarKey))
            {
                Assert.AreEqual(1, Convert.ToInt32(k.GetValue("AutoGameModeEnabled")), "GameMode enabled");
            }
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameConfigKey))
            {
                Assert.AreEqual(0, Convert.ToInt32(k.GetValue("GameDVR_Enabled")), "GameDVR disabled");
                Assert.AreEqual(2, Convert.ToInt32(k.GetValue("GameDVR_FSEBehaviorMode")), "FSEBehaviorMode set to 2");
                Assert.AreEqual(1, Convert.ToInt32(k.GetValue("GameDVR_DXGIHonorFSEWindowsCompatible")), "DXGIHonorFSE set to 1");
            }
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameDvrKey))
            {
                Assert.AreEqual(0, Convert.ToInt32(k.GetValue("AppCaptureEnabled")), "AppCapture disabled");
            }

            string restoreMsg = WindowsOptimizer.RestoreWindowsGamingTweaks(backupPath, gameBarKey, gameConfigKey, gameDvrKey);
            Assert.IsTrue(restoreMsg.IndexOf("Restored", StringComparison.OrdinalIgnoreCase) >= 0, "Gaming restore succeeded");
            Assert.IsFalse(File.Exists(backupPath), "Gaming backup JSON removed after restore");

            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameBarKey))
            {
                Assert.AreEqual(0, Convert.ToInt32(k.GetValue("AutoGameModeEnabled")), "GameMode restored to 0");
            }
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameConfigKey))
            {
                Assert.AreEqual(1, Convert.ToInt32(k.GetValue("GameDVR_Enabled")), "GameDVR restored to 1");
                Assert.AreEqual(0, Convert.ToInt32(k.GetValue("GameDVR_FSEBehaviorMode")), "FSEBehaviorMode restored to 0");
            }
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(gameDvrKey))
            {
                Assert.AreEqual(null, k.GetValue("AppCaptureEnabled"), "AppCapture deleted since absent before");
            }
        }

        private static void TestProtectedProcessGuards()
        {
            Assert.IsTrue(WindowsOptimizer.IsProtectedFromTrim("RobloxPlayerBeta"), "RobloxPlayerBeta protected from trim");
            Assert.IsTrue(WindowsOptimizer.IsProtectedFromTrim("dwm"), "dwm protected from trim");
            Assert.IsTrue(WindowsOptimizer.IsProtectedFromTrim("NanoBlox"), "NanoBlox protected from trim");
            Assert.IsFalse(WindowsOptimizer.IsProtectedFromTrim("Discord"), "Discord allowed for RAM trim");

            Assert.IsTrue(WindowsOptimizer.IsBackgroundThrottleTarget("RobloxCrashHandler", false), "CrashHandler always targeted");
            Assert.IsTrue(WindowsOptimizer.IsBackgroundThrottleTarget("Discord", false), "Discord targeted");
            Assert.IsFalse(WindowsOptimizer.IsBackgroundThrottleTarget("firefox", false), "Firefox NOT targeted unless browser throttle enabled");
            Assert.IsTrue(WindowsOptimizer.IsBackgroundThrottleTarget("firefox", true), "Firefox targeted when browser throttle enabled");
            Assert.IsFalse(WindowsOptimizer.IsBackgroundThrottleTarget("RobloxPlayerBeta", true), "RobloxPlayerBeta never throttled");
        }

        private static void TestHardwareProfilerAndAutoTune()
        {
            HardwareSnapshot live = HardwareProfiler.Capture();
            Assert.IsTrue(live.LogicalProcessors > 0, "Detected CPU threads > 0");
            Assert.IsTrue(live.TotalRamMb > 0, "Detected RAM > 0");
            Assert.IsTrue(live.RefreshRateHz > 0, "Detected refresh rate > 0");

            HardwareSnapshot mock = new HardwareSnapshot();
            mock.CpuName = "Quad-Core Test CPU";
            mock.LogicalProcessors = 4;
            mock.TotalRamMb = 6144;
            mock.AvailableRamMb = 1100;
            mock.RefreshRateHz = 95;
            mock.ActivePowerPlanName = "Balanced";
            mock.GameModeEnabled = false;
            mock.GameDvrEnabled = true;

            List<string> recs = HardwareProfiler.BuildRecommendations(mock);
            Assert.IsTrue(recs.Count >= 3, "Recommendations generated for constrained PC");

            NanoConfig autoCfg = NanoConfig.CreateHardwareTunedPreset(mock);
            Assert.AreEqual("HardwareAuto", autoCfg.Profile, "HardwareAuto profile name");
            Assert.AreEqual(200, autoCfg.FramerateCap, "95 Hz display selects 200 FPS cap");
            Assert.IsTrue(autoCfg.EnableBackgroundRamTrim, "Auto-tune enables RAM trim on constrained RAM");
            Assert.IsTrue(autoCfg.EnableBackgroundCpuThrottle, "Auto-tune enables CPU throttle on 4-core CPU");
            Assert.IsTrue(autoCfg.SwitchHighPerfPowerPlan, "Auto-tune enables HighPerf power plan");
            Assert.IsTrue(autoCfg.EnableSubMsTimerResolution, "Auto-tune enables 0.5ms timer");
            Assert.IsTrue(autoCfg.LaunchFullscreen, "Auto-tune enables true fullscreen");
        }

        private static void TestCliAndArgsBuilder()
        {
            CliCommand gui = Program.ParseArgs(new string[0]);
            Assert.AreEqual("gui", gui.Action, "No args routes to GUI");

            CliCommand app = Program.ParseArgs(new string[] { "--app" });
            Assert.AreEqual("app", app.Action, "--app routes to app");

            CliCommand play = Program.ParseArgs(new string[] { "--play", "123456789" });
            Assert.AreEqual("play", play.Action, "--play routes to play");
            Assert.AreEqual("123456789", play.Target, "--play captures placeId");

            string rawUri = "roblox-player:1+launchmode:play+gameinfo:TICKET";
            CliCommand uriCmd = Program.ParseArgs(new string[] { rawUri });
            Assert.AreEqual("launch", uriCmd.Action, "Raw roblox-player: routes to launch");
            Assert.AreEqual(rawUri, uriCmd.Target, "Raw URI preserved");

            CliCommand launchFlag = Program.ParseArgs(new string[] { "--launch", "roblox://experiences/start?placeId=123" });
            Assert.AreEqual("launch", launchFlag.Action, "--launch routes to launch");
            Assert.AreEqual("roblox://experiences/start?placeId=123", launchFlag.Target, "--launch target captured");

            Assert.AreEqual("--app", LaunchEngine.BuildPlayerArguments(null, true), "App args");
            Assert.AreEqual("\"roblox://experiences/start?placeId=123456789\"", LaunchEngine.BuildPlayerArguments("123456789", false), "Numeric placeId args");
            Assert.AreEqual("\"roblox-player:1+launchmode:play\"", LaunchEngine.BuildPlayerArguments("roblox-player:1+launchmode:play", false), "Raw URI args");
        }

        private static void TestCliBoostFlags()
        {
            CliCommand boost = Program.ParseArgs(new string[] { "--boost" });
            Assert.AreEqual("boost", boost.Action, "--boost routes to boost");

            CliCommand boostOnce = Program.ParseArgs(new string[] { "--boost-once" });
            Assert.AreEqual("boost-once", boostOnce.Action, "--boost-once routes to boost-once");
        }

        private static void TestMaxFpsPresetAndAllowlist()
        {
            NanoConfig maxFps = NanoConfig.CreatePreset("MaxFps");
            Assert.AreEqual("MaxFps", maxFps.Profile, "MaxFps profile name");
            Assert.AreEqual("NA", maxFps.PreferredRegion, "MaxFps preferred region NA");
            Assert.IsTrue(maxFps.EnableWifiLowLatencyMode, "MaxFps enables Wi-Fi low latency");
            Assert.IsTrue(maxFps.EnableContinuousRamGuard, "MaxFps enables continuous RAM guard");
            Assert.AreEqual(1300, maxFps.RamGuardThresholdMb, "MaxFps RAM guard threshold 1300 MB");
            Assert.IsTrue(maxFps.PauseVoxelizer, "MaxFps pauses voxelizer");
            Assert.AreEqual(1, maxFps.FrmQualityLevelOverride, "MaxFps FRM quality 1");
            Assert.AreEqual(240, maxFps.FramerateCap, "MaxFps 240 FPS cap");
            Assert.IsTrue(maxFps.LaunchFullscreen, "MaxFps true fullscreen");
            Assert.IsTrue(maxFps.GraySky, "MaxFps enables flat gray sky");
            Assert.IsTrue(maxFps.EnableMemoryAndIoPriority, "MaxFps enables Memory/IO priority");
            Assert.IsTrue(maxFps.DisableWindowsTransparency, "MaxFps disables Windows transparency");

            SortedDictionary<string, object> dict = FastFlagAllowlist.BuildFlagDictionary(maxFps);
            Assert.IsTrue(dict.ContainsKey("FFlagDebugSkyGray"), "MaxFps emits FFlagDebugSkyGray");
            foreach (string key in dict.Keys)
            {
                Assert.IsTrue(
                    FastFlagAllowlist.AllowedFlags.Contains(key),
                    string.Format("MaxFps flag {0} must be on allowlist", key));
            }
        }

        private static void TestServerUtilityAndLogParser(string tempRoot)
        {
            List<GameServerEntry> servers = new List<GameServerEntry>();
            GameServerEntry full = new GameServerEntry();
            full.Id = "full-1"; full.Playing = 16; full.MaxPlayers = 16; full.Ping = 10; full.Fps = 60.0;
            GameServerEntry laggy = new GameServerEntry();
            laggy.Id = "laggy-1"; laggy.Playing = 8; laggy.MaxPlayers = 16; laggy.Ping = 12; laggy.Fps = 32.5;
            GameServerEntry far = new GameServerEntry();
            far.Id = "far-1"; far.Playing = 10; far.MaxPlayers = 16; far.Ping = 115; far.Fps = 59.9;
            GameServerEntry best = new GameServerEntry();
            best.Id = "good-server-1"; best.Playing = 7; best.MaxPlayers = 16; best.Ping = 17; best.Fps = 59.99;

            servers.Add(full);
            servers.Add(laggy);
            servers.Add(far);
            servers.Add(best);

            GameServerEntry picked = ServerSniper.PickBestServer(servers, 3, 56.0);
            Assert.IsTrue(picked != null, "Picked best server");
            Assert.AreEqual("good-server-1", picked.Id, "Selected lowest-ping healthy non-full server");
            Assert.AreEqual(
                "roblox://experiences/start?placeId=123456789&gameInstanceId=good-server-1",
                ServerSniper.BuildDirectServerUri("123456789", picked.Id),
                "Direct URI matches");

            string logsDir = Path.Combine(tempRoot, "FakeLogs");
            Directory.CreateDirectory(logsDir);
            string crashLog = Path.Combine(logsDir, "0.749_20260115T180000Z_Player_AAA_CrashHandler_last.log");
            string playerLog = Path.Combine(logsDir, "0.749_20260115T165323Z_Player_BBB_last.log");

            File.WriteAllText(crashLog, "CrashHandler dummy log\r\n");
            File.WriteAllText(playerLog,
                "2026-01-15T16:53:29.655Z,6.655,2ebc,6 [FLog::Output] ! Joining game '00000000-0000-0000-0000-000000000001' place 123456789 at 10.0.0.1\r\n" +
                "2026-01-15T16:53:29.664Z,6.664,3360,7 [FLog::Network] UDMUX Address = 203.0.113.42, Port = 62928 | RCC Server Address = 10.0.0.1, Port = 62928\r\n");
            File.SetLastWriteTimeUtc(playerLog, new DateTime(2026, 1, 15, 16, 53, 30, DateTimeKind.Utc));
            File.SetLastWriteTimeUtc(crashLog, new DateTime(2026, 1, 15, 18, 0, 0, DateTimeKind.Utc));

            ActiveServerInfo parsed = ServerSniper.ParseLatestRobloxLog(logsDir);
            Assert.IsTrue(parsed.Found, "Parsed player log even when CrashHandler log is newer");
            Assert.AreEqual("00000000-0000-0000-0000-000000000001", parsed.JobId, "JobId parsed");
            Assert.AreEqual("123456789", parsed.PlaceId, "PlaceId parsed");
            Assert.AreEqual("203.0.113.42", parsed.ServerIp, "UDMUX IP parsed");
            Assert.AreEqual("62928", parsed.ServerPort, "UDMUX Port parsed");
        }

        private static void TestBloatCleanerNvidiaDxCache(string tempRoot)
        {
            string rbxRoot = Path.Combine(tempRoot, "DxRbx");
            string tmpRoot = Path.Combine(tempRoot, "DxTmp");
            string localRoot = Path.Combine(tempRoot, "DxLocal");
            string dxDir = Path.Combine(Path.Combine(localRoot, "NVIDIA"), "DXCache");
            Directory.CreateDirectory(dxDir);
            File.WriteAllBytes(Path.Combine(dxDir, "shader0.bin"), new byte[4096]);

            List<BloatCategory> scanned = BloatCleaner.Scan(rbxRoot, tmpRoot, localRoot, "version-active");
            BloatCategory dxCat = null;
            for (int i = 0; i < scanned.Count; i++)
            {
                if (scanned[i].Id == "nvidia-dxcache")
                {
                    dxCat = scanned[i];
                    break;
                }
            }

            Assert.IsTrue(dxCat != null, "nvidia-dxcache category present");
            Assert.AreEqual(4096L, dxCat.TotalBytes, "DXCache bytes measured");
            Assert.IsFalse(dxCat.DefaultChecked, "Small DXCache not auto-checked below 900 MB");

            CleanResult res = BloatCleaner.Clean(new BloatCategory[] { dxCat });
            Assert.AreEqual(4096L, res.BytesFreed, "Explicitly cleaning DXCache frees bytes");
        }

        private static void TestCliServerAndHelpFlags()
        {
            CliCommand srv = Program.ParseArgs(new string[] { "--server", "123456789", "job-abc" });
            Assert.AreEqual("launch", srv.Action, "--server routes to launch");
            Assert.AreEqual("roblox://experiences/start?placeId=123456789&gameInstanceId=job-abc", srv.Target, "--server builds direct URI");

            CliCommand srvPlaceOnly = Program.ParseArgs(new string[] { "--server", "999888" });
            Assert.AreEqual("launch", srvPlaceOnly.Action, "--server with placeId only routes to launch");
            Assert.AreEqual("999888", srvPlaceOnly.Target, "--server captures place ID");

            CliCommand helpCmd = Program.ParseArgs(new string[] { "--help" });
            Assert.AreEqual("help", helpCmd.Action, "--help routes to help");

            CliCommand verCmd = Program.ParseArgs(new string[] { "--version" });
            Assert.AreEqual("version", verCmd.Action, "--version routes to version");
        }

        private static void TestRegionMatcher()
        {
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("US", "NA"), "US matches NA");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("CA", "NA"), "CA matches NA");
            Assert.IsFalse(ServerSniper.MatchesPreferredRegion("BR", "NA"), "BR must NOT match NA");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("BR", "SA"), "BR matches SA");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("DE", "EU"), "DE matches EU");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("GB", "EU"), "GB matches EU");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("SG", "APAC"), "SG matches APAC");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("JP", "APAC"), "JP matches APAC");
            Assert.IsTrue(ServerSniper.MatchesPreferredRegion("BR", "Any"), "Any matches any region");
            Assert.IsFalse(ServerSniper.MatchesPreferredRegion("", "NA"), "Empty country fails specific region");
        }

        private static void TestPickHealthyServer()
        {
            List<GameServerEntry> servers = new List<GameServerEntry>();
            GameServerEntry skipped = new GameServerEntry();
            skipped.Id = "excluded-job"; skipped.Playing = 8; skipped.MaxPlayers = 16; skipped.Ping = 12; skipped.Fps = 60.0;
            GameServerEntry lowFps = new GameServerEntry();
            lowFps.Id = "low-fps-job"; lowFps.Playing = 8; lowFps.MaxPlayers = 16; lowFps.Ping = 15; lowFps.Fps = 40.0;
            GameServerEntry full = new GameServerEntry();
            full.Id = "full-job"; full.Playing = 16; full.MaxPlayers = 16; full.Ping = 20; full.Fps = 60.0;
            GameServerEntry healthy = new GameServerEntry();
            healthy.Id = "healthy-job"; healthy.Playing = 8; healthy.MaxPlayers = 16; healthy.Ping = 55; healthy.Fps = 59.95;

            servers.Add(skipped);
            servers.Add(lowFps);
            servers.Add(full);
            servers.Add(healthy);

            HashSet<string> excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "excluded-job" };
            GameServerEntry picked = ServerSniper.PickHealthyServer(servers, 3, 56.0, excluded);
            Assert.IsTrue(picked != null, "Picked healthy server");
            Assert.AreEqual("healthy-job", picked.Id, "Skipped excluded, full, and low-FPS servers");
        }

        private static void TestTransparencyBackupRestore(string tempRoot, string testRegRoot)
        {
            string gameBarKey = testRegRoot + @"\TransGameBar";
            string gameConfigKey = testRegRoot + @"\TransGameConfigStore";
            string gameDvrKey = testRegRoot + @"\TransGameDVR";
            string personalizeKey = testRegRoot + @"\TransPersonalize";
            string backupPath = Path.Combine(tempRoot, "trans_gaming_backup.json");

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(personalizeKey))
            {
                k.SetValue("EnableTransparency", 1, RegistryValueKind.DWord);
            }

            bool applied = WindowsOptimizer.ApplyWindowsGamingTweaks(
                false,
                true,
                backupPath,
                gameBarKey,
                gameConfigKey,
                gameDvrKey,
                personalizeKey);
            Assert.IsTrue(applied, "Transparency tweak applied");

            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(personalizeKey))
            {
                Assert.AreEqual(0, Convert.ToInt32(k.GetValue("EnableTransparency")), "EnableTransparency set to 0");
            }

            string msg = WindowsOptimizer.RestoreWindowsGamingTweaks(
                backupPath,
                gameBarKey,
                gameConfigKey,
                gameDvrKey,
                personalizeKey);
            Assert.IsTrue(msg.IndexOf("Restored", StringComparison.OrdinalIgnoreCase) >= 0, "Restore succeeded");

            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(personalizeKey))
            {
                Assert.AreEqual(1, Convert.ToInt32(k.GetValue("EnableTransparency")), "EnableTransparency restored to 1");
            }
        }
    }
}

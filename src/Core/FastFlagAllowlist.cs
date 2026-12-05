using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using NanoBlox.Models;

namespace NanoBlox.Core
{
    public static class FastFlagAllowlist
    {
        public static readonly HashSet<string> AllowedFlags = new HashSet<string>(StringComparer.Ordinal)
        {
            // Geometry / CSG LOD
            "DFIntCSGLevelOfDetailSwitchingDistance",
            "DFIntCSGLevelOfDetailSwitchingDistanceL12",
            "DFIntCSGLevelOfDetailSwitchingDistanceL23",
            "DFIntCSGLevelOfDetailSwitchingDistanceL34",

            // Rendering & Graphics
            "FFlagHandleAltEnterFullscreenManually",
            "DFFlagTextureQualityOverrideEnabled",
            "DFIntTextureQualityOverride",
            "FIntDebugForceMSAASamples",
            "DFFlagDisableDPIScale",
            "FFlagDebugGraphicsPreferD3D11",
            "FFlagDebugGraphicsPreferVulkan",
            "FFlagDebugGraphicsPreferOpenGL",
            "FFlagDebugSkyGray",
            "DFFlagDebugPauseVoxelizer",
            "DFIntDebugFRMQualityLevelOverride",
            "FIntFRMMaxGrassDistance",
            "FIntFRMMinGrassDistance",

            // UI / Reduced Grass Motion
            "FIntGrassMovementReducedMotionFactor"
        };

        public static SortedDictionary<string, object> BuildFlagDictionary(NanoConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException("config");
            }

            SortedDictionary<string, object> flags = new SortedDictionary<string, object>(StringComparer.Ordinal);

            // Graphics API preference (mutually exclusive)
            if (string.Equals(config.GraphicsApi, "D3D11", StringComparison.OrdinalIgnoreCase))
            {
                flags["FFlagDebugGraphicsPreferD3D11"] = true;
            }
            else if (string.Equals(config.GraphicsApi, "Vulkan", StringComparison.OrdinalIgnoreCase))
            {
                flags["FFlagDebugGraphicsPreferVulkan"] = true;
            }
            else if (string.Equals(config.GraphicsApi, "OpenGL", StringComparison.OrdinalIgnoreCase))
            {
                flags["FFlagDebugGraphicsPreferOpenGL"] = true;
            }

            // Texture Quality Override
            if (config.TextureQualityOverrideEnabled)
            {
                flags["DFFlagTextureQualityOverrideEnabled"] = true;
                flags["DFIntTextureQualityOverride"] = Clamp(config.TextureQualityOverride, 0, 3);
            }

            // MSAA
            if (config.ForceMsaaSamples >= 0)
            {
                flags["FIntDebugForceMSAASamples"] = Clamp(config.ForceMsaaSamples, 0, 8);
            }

            // CSG Level of Detail
            if (config.EnableCsgLodOverride)
            {
                flags["DFIntCSGLevelOfDetailSwitchingDistance"] = Math.Max(0, config.CsgLodDistance);
                flags["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = Math.Max(0, config.CsgLodL12);
                flags["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = Math.Max(0, config.CsgLodL23);
                flags["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = Math.Max(0, config.CsgLodL34);
            }

            // FRM Quality Level Override
            if (config.FrmQualityLevelOverride > 0)
            {
                flags["DFIntDebugFRMQualityLevelOverride"] = Clamp(config.FrmQualityLevelOverride, 1, 21);
            }

            // Grass Distance & Reduced Motion
            if (config.DisableGrass)
            {
                flags["FIntFRMMinGrassDistance"] = 0;
                flags["FIntFRMMaxGrassDistance"] = 0;
                flags["FIntGrassMovementReducedMotionFactor"] = 0;
            }

            // Pause Voxelizer
            if (config.PauseVoxelizer)
            {
                flags["DFFlagDebugPauseVoxelizer"] = true;
            }

            // Gray Sky
            if (config.GraySky)
            {
                flags["FFlagDebugSkyGray"] = true;
            }

            // Alt+Enter Fullscreen
            if (config.AltEnterFullscreen)
            {
                flags["FFlagHandleAltEnterFullscreenManually"] = true;
            }

            // Disable DPI Scale
            if (config.DisableDpiScale)
            {
                flags["DFFlagDisableDPIScale"] = true;
            }

            // Enforce strict official allowlist invariant
            foreach (string key in flags.Keys)
            {
                if (!AllowedFlags.Contains(key))
                {
                    throw new InvalidOperationException(string.Format("Flag '{0}' is not on the official Roblox allowlist.", key));
                }
            }

            return flags;
        }

        public static string RenderJson(NanoConfig config)
        {
            SortedDictionary<string, object> dict = BuildFlagDictionary(config);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string raw = serializer.Serialize(dict);
            return JsonPrettyPrinter.Format(raw);
        }

        public static string WriteClientAppSettings(string versionDirectory, NanoConfig config)
        {
            if (string.IsNullOrEmpty(versionDirectory))
            {
                throw new ArgumentNullException("versionDirectory");
            }
            if (!Directory.Exists(versionDirectory))
            {
                throw new DirectoryNotFoundException(string.Format("Version directory not found: {0}", versionDirectory));
            }

            string settingsDir = Path.Combine(versionDirectory, "ClientSettings");
            if (!Directory.Exists(settingsDir))
            {
                Directory.CreateDirectory(settingsDir);
            }

            string targetPath = Path.Combine(settingsDir, "ClientAppSettings.json");
            string tmpPath = targetPath + ".tmp";
            string json = RenderJson(config);

            File.WriteAllText(tmpPath, json, new UTF8Encoding(false));
            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }
            File.Move(tmpPath, targetPath);
            return targetPath;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}

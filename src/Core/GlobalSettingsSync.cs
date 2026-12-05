using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using NanoBlox.Models;

namespace NanoBlox.Core
{
    public static class GlobalSettingsSync
    {
        public static string DefaultXmlPath
        {
            get { return Path.Combine(RobloxLocator.DefaultRobloxRoot, "GlobalBasicSettings_13.xml"); }
        }

        public static bool Sync(NanoConfig config)
        {
            return Sync(DefaultXmlPath, config);
        }

        public static bool Sync(string xmlPath, NanoConfig config)
        {
            if (config == null || !config.SyncGlobalBasicSettings)
            {
                return false;
            }
            if (string.IsNullOrEmpty(xmlPath) || !File.Exists(xmlPath))
            {
                return false;
            }

            string backupPath = xmlPath + ".nanoblox.bak";
            if (!File.Exists(backupPath))
            {
                File.Copy(xmlPath, backupPath, false);
            }

            XDocument doc = XDocument.Load(xmlPath, LoadOptions.PreserveWhitespace);
            if (doc.Root == null)
            {
                return false;
            }

            XElement userSettings = null;
            foreach (XElement item in doc.Root.Elements("Item"))
            {
                XAttribute classAttr = item.Attribute("class");
                if (classAttr != null && string.Equals(classAttr.Value, "UserGameSettings", StringComparison.Ordinal))
                {
                    userSettings = item;
                    break;
                }
            }

            if (userSettings == null)
            {
                return false;
            }

            XElement props = userSettings.Element("Properties");
            if (props == null)
            {
                return false;
            }

            if (config.FramerateCap > 0)
            {
                SetProperty(props, "int", "FramerateCap", config.FramerateCap.ToString());
            }

            if (config.SavedQualityLevel > 0)
            {
                SetProperty(props, "token", "SavedQualityLevel", config.SavedQualityLevel.ToString());
                SetProperty(props, "int", "GraphicsQualityLevel", config.SavedQualityLevel.ToString());
                SetProperty(props, "token", "GraphicsOptimizationMode", "1");
            }

            SetProperty(props, "bool", "Fullscreen", config.LaunchFullscreen ? "true" : "false");
            SetProperty(props, "bool", "ReducedMotion", config.ReducedMotion ? "true" : "false");

            if (config.DisableVr)
            {
                SetProperty(props, "bool", "VREnabled", "false");
            }

            if (config.DisableMicroProfiler)
            {
                SetProperty(props, "bool", "MicroProfilerWebServerEnabled", "false");
            }

            string tmpPath = xmlPath + ".tmp";
            XmlWriterSettings writerSettings = new XmlWriterSettings();
            writerSettings.OmitXmlDeclaration = true;
            writerSettings.Encoding = new UTF8Encoding(false);
            writerSettings.Indent = false;

            using (XmlWriter writer = XmlWriter.Create(tmpPath, writerSettings))
            {
                doc.Save(writer);
            }

            if (File.Exists(xmlPath))
            {
                File.Delete(xmlPath);
            }
            File.Move(tmpPath, xmlPath);
            return true;
        }

        public static bool RestoreBackup(string xmlPath)
        {
            if (string.IsNullOrEmpty(xmlPath))
            {
                return false;
            }

            string backupPath = xmlPath + ".nanoblox.bak";
            if (!File.Exists(backupPath))
            {
                return false;
            }

            string tmpPath = xmlPath + ".restore.tmp";
            File.Copy(backupPath, tmpPath, true);
            if (File.Exists(xmlPath))
            {
                File.Delete(xmlPath);
            }
            File.Move(tmpPath, xmlPath);
            return true;
        }

        private static void SetProperty(XElement props, string tagName, string propName, string value)
        {
            foreach (XElement child in props.Elements(tagName))
            {
                XAttribute nameAttr = child.Attribute("name");
                if (nameAttr != null && string.Equals(nameAttr.Value, propName, StringComparison.Ordinal))
                {
                    child.Value = value;
                    return;
                }
            }

            // Also scan any element with matching name attribute regardless of tag just in case
            foreach (XElement child in props.Elements())
            {
                XAttribute nameAttr = child.Attribute("name");
                if (nameAttr != null && string.Equals(nameAttr.Value, propName, StringComparison.Ordinal))
                {
                    child.Value = value;
                    return;
                }
            }

            XElement created = new XElement(tagName, new XAttribute("name", propName), value);
            props.Add(new XText("\t\t\t"), created, new XText(Environment.NewLine));
        }
    }
}

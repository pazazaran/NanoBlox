using System;
using System.IO;
using System.Reflection;
using System.Text;
using NanoBlox.Core;
using NanoBlox.Models;

#if !NANOBLOX_TESTS
using System.Windows.Forms;
using NanoBlox.UI;
#endif

namespace NanoBlox
{
    public sealed class CliCommand
    {
        public string Action { get; set; }
        public string Target { get; set; }

        public CliCommand()
        {
            Action = "gui";
            Target = string.Empty;
        }
    }

    public static class Program
    {
        public static CliCommand ParseArgs(string[] args)
        {
            CliCommand cmd = new CliCommand();
            if (args == null || args.Length == 0)
            {
                cmd.Action = "gui";
                return cmd;
            }

            string first = args[0] != null ? args[0].Trim() : string.Empty;
            if (string.IsNullOrEmpty(first))
            {
                cmd.Action = "gui";
                return cmd;
            }

            if (first.StartsWith("roblox-player:", StringComparison.OrdinalIgnoreCase) ||
                first.StartsWith("roblox:", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "launch";
                cmd.Target = first;
                return cmd;
            }

            if (string.Equals(first, "--help", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(first, "-h", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(first, "/?", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "help";
                return cmd;
            }

            if (string.Equals(first, "--version", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(first, "-v", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "version";
                return cmd;
            }

            if (string.Equals(first, "--apply", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "apply";
                return cmd;
            }

            if (string.Equals(first, "--app", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "app";
                return cmd;
            }

            if (string.Equals(first, "--server", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "launch";
                string pId = args.Length > 1 && args[1] != null ? args[1].Trim() : string.Empty;
                string jId = args.Length > 2 && args[2] != null ? args[2].Trim() : string.Empty;
                cmd.Target = string.IsNullOrEmpty(pId)
                    ? string.Empty
                    : (string.IsNullOrEmpty(jId) ? pId : ServerSniper.BuildDirectServerUri(pId, jId));
                return cmd;
            }

            if (string.Equals(first, "--boost", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "boost";
                return cmd;
            }

            if (string.Equals(first, "--boost-once", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "boost-once";
                return cmd;
            }

            if (string.Equals(first, "--register", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "register";
                return cmd;
            }

            if (string.Equals(first, "--unregister", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(first, "--restore", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "unregister";
                return cmd;
            }

            if (string.Equals(first, "--play", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "play";
                cmd.Target = args.Length > 1 && args[1] != null ? args[1].Trim() : string.Empty;
                return cmd;
            }

            if (string.Equals(first, "--launch", StringComparison.OrdinalIgnoreCase))
            {
                cmd.Action = "launch";
                cmd.Target = args.Length > 1 && args[1] != null ? args[1].Trim() : string.Empty;
                return cmd;
            }

            cmd.Action = "gui";
            return cmd;
        }

        private static void WriteHeadlessLog(string message)
        {
            try
            {
                string dir = ConfigStore.DefaultConfigDir;
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                string line = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}{2}", DateTime.Now, message, Environment.NewLine);
                File.AppendAllText(Path.Combine(dir, "last_launch.log"), line, Encoding.UTF8);
            }
            catch
            {
            }
        }

#if !NANOBLOX_TESTS
        [STAThread]
        public static int Main(string[] args)
        {
            CliCommand cmd = ParseArgs(args);

            if (string.Equals(cmd.Action, "gui", StringComparison.Ordinal))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
                return 0;
            }

            if (string.Equals(cmd.Action, "help", StringComparison.Ordinal))
            {
                MessageBox.Show(
                    "NanoBlox CLI Usage:\n\n" +
                    "  NanoBlox.exe                       Open settings dashboard\n" +
                    "  NanoBlox.exe --app                 Launch Roblox App (--app)\n" +
                    "  NanoBlox.exe --play <placeId>      Launch Place ID via regional matchmaker\n" +
                    "  NanoBlox.exe --server <pid> <jid>  Join specific server instance\n" +
                    "  NanoBlox.exe --launch <uri>        Headless protocol launch\n" +
                    "  NanoBlox.exe --boost               Boost live Roblox + attach session watcher\n" +
                    "  NanoBlox.exe --boost-once          One-shot boost live Roblox + RAM trim\n" +
                    "  NanoBlox.exe --apply               Sync FastFlags, XML, & OS prefs\n" +
                    "  NanoBlox.exe --register            Register protocol handler (with backup)\n" +
                    "  NanoBlox.exe --unregister          Restore previous protocol handler",
                    "NanoBlox Help",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return 0;
            }

            if (string.Equals(cmd.Action, "version", StringComparison.Ordinal))
            {
                MessageBox.Show("NanoBlox v1.0.0", "NanoBlox", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            if (string.Equals(cmd.Action, "register", StringComparison.Ordinal))
            {
                ProtocolRegistrar.Register(Assembly.GetExecutingAssembly().Location);
                WriteHeadlessLog("Registered NanoBlox protocol handler.");
                return 0;
            }

            if (string.Equals(cmd.Action, "unregister", StringComparison.Ordinal))
            {
                string msg = ProtocolRegistrar.RestorePrevious();
                WriteHeadlessLog(msg);
                return 0;
            }

            NanoConfig config = ConfigStore.Load();

            if (string.Equals(cmd.Action, "apply", StringComparison.Ordinal))
            {
                ApplySummary summary = LaunchEngine.ApplyOptimizations(config);
                WriteHeadlessLog(summary.Message);
                return summary.Success ? 0 : 1;
            }

            if (string.Equals(cmd.Action, "boost", StringComparison.Ordinal) ||
                string.Equals(cmd.Action, "boost-once", StringComparison.Ordinal))
            {
                bool attach = string.Equals(cmd.Action, "boost", StringComparison.Ordinal) &&
                              LaunchEngine.RequiresSessionWatcher(config);
                string boostStatus;
                bool ok = LaunchEngine.BoostRunning(config, attach, out boostStatus);
                WriteHeadlessLog(boostStatus);
                return ok ? 0 : 1;
            }

            bool isApp = string.Equals(cmd.Action, "app", StringComparison.Ordinal);
            string status;
            bool launched = LaunchEngine.Launch(config, cmd.Target, isApp, out status);
            WriteHeadlessLog(status);
            if (!launched)
            {
                MessageBox.Show(status, "NanoBlox Launch Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            return 0;
        }
#endif
    }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

namespace AO2Launcher
{
    static class L { public static string Code = "en"; public static void Set(string value) { Code = value; } }
    static class ProblemReport
    {
        public static void Open(IWin32Window owner, string exe, string game, string version, bool afterCrash, string trace, string code, string launcherDir)
        {
            File.AppendAllText(Environment.GetEnvironmentVariable("OP_TEST_MARK"), "prompt|" + (trace ?? "") + "|" + (code ?? "") + "|" + L.Code + "\n");
        }
    }
    static class Test
    {
        // File.Exists can become true while the watcher still holds the file.
        static string WaitForPrompt(string marker)
        {
            for (int i = 0; i < 100; ++i)
            {
                try
                {
                    string prompt = File.ReadAllText(marker);
                    if (prompt.EndsWith("\n")) return prompt;
                }
                catch (IOException) { }
                Thread.Sleep(50);
            }
            throw new TimeoutException("Watcher did not finish writing the prompt");
        }

        [STAThread] static int Main(string[] args)
        {
            if (args.Length > 0 && args[0].StartsWith("--crash-watch=")) { CrashMonitor.Watch(args[0].Substring(14)); return 0; }
            if (args.Length > 0 && args[0] == "--instant") { Environment.Exit(unchecked((int)0xC0000005)); }
            if (args.Length > 0 && args[0] == "--ordinary-error") { Thread.Sleep(1000); return 1; }
            if (args.Length > 0 && args[0] == "--launcher-close")
            {
                var game = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--crash") { UseShellExecute = false, CreateNoWindow = true });
                CrashMonitor.Track(game, Application.ExecutablePath, "v1", "en");
                return 0;
            }
            if (args.Length > 0 && args[0] == "--normal") { Thread.Sleep(1000); return 0; }
            if (args.Length > 0 && args[0] == "--crash") { Thread.Sleep(1000); Environment.Exit(unchecked((int)0xC0000005)); }
            string root = Environment.GetEnvironmentVariable("OP_TEST_ROOT");
            string marker = Environment.GetEnvironmentVariable("OP_TEST_MARK");
            var normal = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--normal") { UseShellExecute = false, CreateNoWindow = true });
            CrashMonitor.Track(normal, Application.ExecutablePath, "v1", "en"); normal.WaitForExit();
            Thread.Sleep(1500); if (File.Exists(marker)) throw new Exception("normal exit triggered a report");
            var ordinary = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--ordinary-error") { UseShellExecute = false, CreateNoWindow = true });
            CrashMonitor.Track(ordinary, Application.ExecutablePath, "v1", "en"); ordinary.WaitForExit();
            Thread.Sleep(1500); if (File.Exists(marker)) throw new Exception("ordinary error exit triggered a crash report");
            var crash = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--crash") { UseShellExecute = false, CreateNoWindow = true });
            CrashMonitor.Track(crash, Application.ExecutablePath, "v1", "fr"); crash.WaitForExit();
            if (!WaitForPrompt(marker).Contains("0xC0000005|fr")) throw new Exception("crash or selected language not detected");
            File.Delete(marker);
            var instant = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--instant") { UseShellExecute = false, CreateNoWindow = true });
            instant.WaitForExit();
            CrashMonitor.Track(instant, Application.ExecutablePath, "v1", "en");
            if (!WaitForPrompt(marker).Contains("0xC0000005")) throw new Exception("immediate crash not detected");
            File.Delete(marker);
            var launcher = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--launcher-close") { UseShellExecute = false, CreateNoWindow = true });
            launcher.WaitForExit();
            if (!WaitForPrompt(marker).Contains("0xC0000005")) throw new Exception("crash after launcher exit was missed");
            File.Delete(marker);
            string trace = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "crash_20261203_120000_pid999999.txt");
            try {
                File.WriteAllText(trace, "synthetic crash");
                CrashMonitor.Recover(Application.ExecutablePath, "v1", "en");
                if (!File.Exists(marker) || !File.ReadAllText(marker).Contains(trace)) throw new Exception("direct crash was not recovered");
                CrashMonitor.Recover(Application.ExecutablePath, "v1", "en");
                if (File.ReadAllLines(marker).Length != 1) throw new Exception("duplicate prompt");
            } finally { File.Delete(trace); }
            File.Delete(marker);
            string abandonedTrace = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "crash_20261203_120001_pid999998.txt");
            try {
                File.WriteAllText(abandonedTrace, "synthetic crash");
                var run = new CrashMonitor.Run { Id = Guid.NewGuid().ToString("N"), Pid = 999998,
                    Started = DateTime.UtcNow.AddSeconds(-5).Ticks, Exe = Application.ExecutablePath, Version = "v1", Language = "en" };
                string pending = Path.Combine(root, "pending"); Directory.CreateDirectory(pending);
                string record = Path.Combine(pending, run.Id + ".json");
                File.WriteAllText(record, new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(run));
                CrashMonitor.Recover(Application.ExecutablePath, "v1", "en");
                if (!File.Exists(marker) || !File.ReadAllText(marker).Contains(abandonedTrace) || File.Exists(record))
                    throw new Exception("abandoned watcher was not recovered");
                CrashMonitor.Recover(Application.ExecutablePath, "v1", "en");
                if (File.ReadAllLines(marker).Length != 1) throw new Exception("recovered watcher prompted twice");
            } finally { File.Delete(abandonedTrace); }
            Console.WriteLine("normal and ordinary exits, crashes, closed launcher, abandoned and direct recovery, and deduplication passed"); return 0;
        }
    }
}

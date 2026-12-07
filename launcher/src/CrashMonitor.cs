using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AO2Launcher
{
    // An independent launcher copy waits for the exact game process. Records survive a reboot
    // or a killed watcher, and per-incident mutexes prevent two prompts for the same crash.
    static class CrashMonitor
    {
        const string GameId = "aot1";
        static string Root { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenPortroid", "CrashReports", GameId); } }
        static string Pending { get { return Path.Combine(Root, "pending"); } }
        static string Seen { get { return Path.Combine(Root, "seen"); } }
        static readonly Regex TraceName = new Regex(@"^crash_\d{8}_\d{6}_pid(\d+)\.txt$", RegexOptions.IgnoreCase);
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public sealed class Run
        {
            public string Id { get; set; }
            public int Pid { get; set; }
            public long Started { get; set; }
            public string Exe { get; set; }
            public string Version { get; set; }
            public string Language { get; set; }
            public string LauncherDir { get; set; }
            public string Incident { get; set; }
            public string Trace { get; set; }
            public string Code { get; set; }
        }

        static string Record(string id) { return Path.Combine(Pending, id + ".json"); }
        static bool ValidId(string id) { return id != null && Regex.IsMatch(id, @"\A[0-9a-f]{32}\z"); }
        static void Save(Run run)
        {
            Directory.CreateDirectory(Pending);
            string path = Record(run.Id), tmp = path + ".tmp";
            File.WriteAllText(tmp, Json.Serialize(run), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }
        static Run Load(string id)
        {
            if (!ValidId(id)) return null;
            try
            {
                var run = Json.Deserialize<Run>(File.ReadAllText(Record(id), Encoding.UTF8));
                return run != null && run.Id == id && run.Pid > 0 && run.Started > 0 && Path.IsPathRooted(run.Exe ?? "") ? run : null;
            }
            catch (Exception) { return null; }
        }
        static string Hash(string value)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value.ToUpperInvariant()))).Replace("-", "").ToLowerInvariant();
        }
        static bool IsExceptionExit(int code)
        {
            uint value = unchecked((uint)code);
            // Do not call Ctrl+C/console shutdown or ordinary non-zero exits a crash.
            return ((value & 0xF0000000u) == 0xC0000000u && value != 0xC000013Au)
                || value == 0x40000015u || value == 0xE0A02CA5u;
        }
        static Process MatchingProcess(Run run)
        {
            try
            {
                Process p = Process.GetProcessById(run.Pid);
                if (Math.Abs(p.StartTime.ToUniversalTime().Ticks - run.Started) > TimeSpan.TicksPerSecond)
                {
                    p.Dispose(); return null;
                }
                return p;
            }
            catch (Exception) { return null; }
        }
        static string FindTrace(Run run)
        {
            try
            {
                string dir = Path.GetDirectoryName(run.Exe);
                return Directory.GetFiles(dir, "crash_*_pid" + run.Pid.ToString(CultureInfo.InvariantCulture) + ".txt")
                    .Where(p => TraceName.IsMatch(Path.GetFileName(p)) && File.GetLastWriteTimeUtc(p).Ticks >= run.Started - 2 * TimeSpan.TicksPerSecond)
                    .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            }
            catch (Exception) { return null; }
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetProcessTimes(IntPtr process, out long creation, out long exit, out long kernel, out long user);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr handle);

        // Keep a native process handle open across termination. Process.GetProcessById
        // cannot reliably return ExitCode on .NET Framework for a process it did not start.
        static int? WaitForGame(Run run)
        {
            IntPtr handle = OpenProcess(0x100000u | 0x1000u, false, run.Pid); // SYNCHRONIZE | QUERY_LIMITED_INFORMATION
            if (handle == IntPtr.Zero) return null;
            try
            {
                long created, exited, kernel, user;
                if (!GetProcessTimes(handle, out created, out exited, out kernel, out user)) return null;
                long started = DateTime.FromFileTimeUtc(created).Ticks;
                if (Math.Abs(started - run.Started) > TimeSpan.TicksPerSecond) return null;
                if (WaitForSingleObject(handle, 0xFFFFFFFFu) != 0) return null;
                uint code;
                return GetExitCodeProcess(handle, out code) ? unchecked((int)code) : (int?)null;
            }
            finally { CloseHandle(handle); }
        }

        static bool ProcessRunning(int pid)
        {
            try { using (Process p = Process.GetProcessById(pid)) return !p.HasExited; }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return true; }
        }
        static void TryDelete(string path) { try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

        public static void Track(Process process, string exe, string version, string language)
        {
            Run run = null;
            try
            {
                run = new Run { Id = Guid.NewGuid().ToString("N"), Pid = process.Id,
                    Started = process.StartTime.ToUniversalTime().Ticks, Exe = Path.GetFullPath(exe),
                    Version = version ?? "", Language = language ?? "auto", LauncherDir = AppDomain.CurrentDomain.BaseDirectory };
                // Record before spawning the watcher so a failed start can be recovered later.
                Save(run);
                // The original launcher owns this Process and can read an early exit
                // even if the helper has not opened a process handle yet.
                if (process.HasExited)
                {
                    int exitCode = process.ExitCode;
                    run.Trace = FindTrace(run);
                    if (run.Trace == null && !IsExceptionExit(exitCode)) { TryDelete(Record(run.Id)); return; }
                    run.Code = "0x" + unchecked((uint)exitCode).ToString("X8");
                    run.Incident = run.Trace != null ? Hash(Path.GetFullPath(run.Trace)) : "run_" + run.Id;
                    Save(run);
                }
                string dir = Path.Combine(Path.GetTempPath(), "AO2CrashWatcher");
                Directory.CreateDirectory(dir);
                foreach (string old in Directory.GetFiles(dir, "watch_*.exe")) { try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
                string copy = Path.Combine(dir, "watch_" + run.Id + ".exe");
                File.Copy(Application.ExecutablePath, copy, false);
                Process.Start(new ProcessStartInfo(copy, "--crash-watch=" + run.Id) { UseShellExecute = false, CreateNoWindow = true });
            }
            catch (Exception)
            {
                // If the helper could not start, observe in this launcher while it is
                // open; the record still permits recovery after the launcher exits.
                if (run != null)
                {
                    try
                    {
                        var thread = new Thread(() => Watch(run.Id)) { IsBackground = true };
                        thread.SetApartmentState(ApartmentState.STA);
                        thread.Start();
                    }
                    catch (Exception) { }
                }
            }
        }

        public static void Watch(string id)
        {
            if (!ValidId(id)) return;
            using (var mutex = new Mutex(false, "Local\\OpenPortroidCrashRun_" + id))
            {
                bool held = false;
                try
                {
                    try { held = mutex.WaitOne(0); } catch (AbandonedMutexException) { held = true; }
                    if (!held) return;
                    Run run = Load(id); if (run == null) return;
                    if (!string.IsNullOrEmpty(run.Incident))
                    {
                        L.Set(run.Language);
                        Application.EnableVisualStyles();
                        Offer(run); TryDelete(Record(id)); return;
                    }
                    int? code = WaitForGame(run);
                    string trace = FindTrace(run);
                    if (!code.HasValue && trace == null) return; // Cannot observe it; retain for recovery.
                    if (trace == null && !IsExceptionExit(code.Value)) { TryDelete(Record(id)); return; }
                    run.Trace = trace;
                    run.Code = code.HasValue ? "0x" + unchecked((uint)code.Value).ToString("X8") : "";
                    run.Incident = trace != null ? Hash(Path.GetFullPath(trace)) : "run_" + id;
                    Save(run);
                    L.Set(run.Language);
                    Application.EnableVisualStyles();
                    Offer(run);
                    TryDelete(Record(id));
                }
                catch (Exception) { }
                finally { if (held) mutex.ReleaseMutex(); }
            }
        }

        static void Offer(Run run)
        {
            if (string.IsNullOrEmpty(run.Incident)) return;
            using (var mutex = new Mutex(false, "Local\\OpenPortroidCrashIncident_" + run.Incident))
            {
                bool held = false;
                try
                {
                    try { held = mutex.WaitOne(0); } catch (AbandonedMutexException) { held = true; }
                    if (!held) return;
                    Directory.CreateDirectory(Seen);
                    string mark = Path.Combine(Seen, run.Incident + ".seen");
                    if (File.Exists(mark)) return;
                    ProblemReport.Open(null, run.Exe, GameId, run.Version, true, run.Trace, run.Code, run.LauncherDir);
                    File.WriteAllText(mark, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
                }
                finally { if (held) mutex.ReleaseMutex(); }
            }
        }

        // Normal launcher startup: recover abandoned watchers, then new PID-stamped crash files
        // from direct game launches. A live watcher or live game is left alone.
        public static void Recover(string exe, string version, string language)
        {
            try
            {
                Directory.CreateDirectory(Pending);
                foreach (string path in Directory.GetFiles(Pending, "*.json"))
                {
                    string id = Path.GetFileNameWithoutExtension(path);
                    if (!ValidId(id)) continue;
                    using (var mutex = new Mutex(false, "Local\\OpenPortroidCrashRun_" + id))
                    {
                        bool held = false;
                        try
                        {
                            try { held = mutex.WaitOne(0); } catch (AbandonedMutexException) { held = true; }
                            if (!held) continue;
                            Run run = Load(id); if (run == null) continue;
                            using (Process p = MatchingProcess(run))
                            {
                                if (p != null && !p.HasExited) continue;
                                if (p == null && ProcessRunning(run.Pid)) continue;
                            }
                            if (string.IsNullOrEmpty(run.Incident))
                            {
                                run.Trace = FindTrace(run);
                                if (run.Trace == null) { TryDelete(path); continue; }
                                run.Incident = Hash(Path.GetFullPath(run.Trace));
                                Save(run);
                            }
                            Offer(run); TryDelete(path);
                        }
                        finally { if (held) mutex.ReleaseMutex(); }
                    }
                }
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) return;
                string dir = Path.GetDirectoryName(Path.GetFullPath(exe));
                foreach (string trace in Directory.GetFiles(dir, "crash_*_pid*.txt").OrderByDescending(File.GetLastWriteTimeUtc))
                {
                    var match = TraceName.Match(Path.GetFileName(trace)); int pid;
                    if (!match.Success || !int.TryParse(match.Groups[1].Value, out pid) || ProcessRunning(pid)) continue;
                    if (File.GetLastWriteTimeUtc(trace) < DateTime.UtcNow.AddDays(-90)) continue;
                    // This file can predate an update, so the current installed version
                    // is not reliable for a direct launch.
                    Offer(new Run { Exe = exe, Version = "", Language = language, Trace = trace, Incident = Hash(Path.GetFullPath(trace)) });
                }
                if (Directory.Exists(Seen)) foreach (string mark in Directory.GetFiles(Seen, "*.seen"))
                    if (File.GetLastWriteTimeUtc(mark) < DateTime.UtcNow.AddDays(-90)) TryDelete(mark);
            }
            catch (Exception) { }
        }
    }
}

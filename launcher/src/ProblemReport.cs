using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AO2Launcher
{
    // One user-initiated report. Never sends settings or files outside the log folders.
    static class ProblemReport
    {
        sealed class ReportTooLargeException : Exception { }
        const int MaxRaw = 18 * 1024 * 1024;
        const int MaxFile = 2 * 1024 * 1024;
        static readonly Regex Secrets = new Regex(@"(?i)((?:--?)?(?:ao2_openportroid_key|op_key|x-ao2-key|password|token|authorization)(?:[ \t]*[:=][ \t]*|[ \t]+))([^\r\n]+)", RegexOptions.Compiled);

        public static void Open(IWin32Window owner, string exe, string game, string version, bool afterCrash = false, string crashTrace = null, string exitCode = null, string launcherDir = null)
        {
            using (var form = new Form { Text = L.T(afterCrash ? "The game closed unexpectedly" : "Report a problem"), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ClientSize = new Size(600, 495) })
            {
                var kinds = new[] { "other", "crash", "hang", "network", "graphics", "audio", "install" };
                var categoryLabel = new Label { Left = 18, Top = 18, Width = 150, Text = L.T("Problem type:") };
                var category = new ComboBox { Left = 180, Top = 14, Width = 402, DropDownStyle = ComboBoxStyle.DropDownList };
                category.Items.AddRange(new object[] { L.T("Other problem"), L.T("Crash"), L.T("Freeze"), L.T("Network"), L.T("Graphics"), L.T("Audio"), L.T("Installation") });
                category.SelectedIndex = afterCrash ? 1 : 0;
                var info = new Label { Left = 18, Top = 54, Width = 564, Height = 50, Text = L.T("Describe what happened (optional). Recent game and launcher logs will be collected automatically.") };
                var text = new TextBox { Left = 18, Top = 106, Width = 564, Height = 105, Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 5000 };
                var dumps = new CheckBox { Left = 18, Top = 220, Width = 564, Text = L.T(afterCrash ? "Include this crash dump, if available" : "Include the latest crash or freeze dump, if available"), AutoSize = false, Height = 40, Checked = true };
                var notice = new Label { Left = 18, Top = 270, Width = 564, Height = 105, Text = L.T("Logs and dumps may contain personal information. Dumps can contain fragments of memory. Review your message and send only if you agree. Active reports are kept for 90 days; backups may be retained longer.") };
                var status = new Label { Left = 18, Top = 385, Width = 564, Height = 35, AutoEllipsis = true };
                var send = new Button { Left = 274, Top = 440, Width = 150, Height = 35, Text = L.T("Send report") };
                var cancel = new Button { Left = 432, Top = 440, Width = 150, Height = 35, Text = L.T("Close report"), DialogResult = DialogResult.Cancel };
                form.Controls.AddRange(new Control[] { categoryLabel, category, info, text, dumps, notice, status, send, cancel });
                form.CancelButton = cancel;
                string id = Guid.NewGuid().ToString("N");
                Prepared prepared = null;
                bool sending = false;
                form.FormClosing += (sender, args) => { if (sending) args.Cancel = true; };
                send.Click += async (sender, args) =>
                {
                    sending = true;
                    send.Enabled = false; text.Enabled = false; dumps.Enabled = false; category.Enabled = false; cancel.Enabled = false;
                    status.Text = L.T("Collecting logs and sending…");
                    try
                    {
                        string dir = exe == null ? AppDomain.CurrentDomain.BaseDirectory : Path.GetDirectoryName(exe);
                        string msg = text.Text; bool includeDumps = dumps.Checked; string kind = kinds[category.SelectedIndex];
                        if (prepared == null) prepared = await Task.Run(() => Prepare(dir, game, version, msg, includeDumps, id, kind, afterCrash, crashTrace, exitCode, launcherDir));
                        var result = await Task.Run(() => Transmit(prepared, id));
                        status.Text = L.F("Report sent: {0}", id);
                        MessageBox.Show(form, L.F("Report sent. ID: {0}", id) + (result > 0 ? "\n" + L.F("Some large or unreadable files were skipped or shortened: {0}", result) : ""), "OpenPortroid", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        sending = false;
                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        sending = false;
                        status.Text = L.T(ex is ReportTooLargeException
                            ? "The collected diagnostics exceed the upload limit. Try without the dump."
                            : "Could not send. Check your connection and try again.");
                        MessageBox.Show(form, status.Text, "OpenPortroid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        // Keep the exact payload and ID for a safe retry after a lost response.
                        send.Enabled = true; cancel.Enabled = true;
                        if (prepared == null) { text.Enabled = true; dumps.Enabled = true; category.Enabled = true; }
                    }
                };
                form.ShowDialog(owner);
            }
        }

        static IEnumerable<string> LogFiles(string dir)
        {
            var paths = new List<string>();
            if (!Directory.Exists(dir)) return paths;
            try { paths.AddRange(Directory.GetFiles(dir, "*.log")); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            var pending = new Stack<string>();
            string root = Path.Combine(dir, "logs");
            if (Directory.Exists(root)) pending.Push(root);
            while (pending.Count > 0 && paths.Count < 2000)
            {
                string path = pending.Pop();
                try
                {
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) continue;
                    paths.AddRange(Directory.GetFiles(path, "*.log"));
                    foreach (string child in Directory.GetDirectories(path)) pending.Push(child);
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            return paths;
        }

        sealed class Prepared { public byte[] Body; public int Skipped; }

        static Prepared Prepare(string dir, string game, string version, string message, bool includeDumps, string id, string kind, bool afterCrash, string crashTrace, string exitCode, string launcherDir)
        {
            var files = new List<string>(LogFiles(dir));
            // The launcher may be installed separately from the game.
            files.AddRange(LogFiles(string.IsNullOrEmpty(launcherDir) ? AppDomain.CurrentDomain.BaseDirectory : launcherDir));
            string fallback = Path.Combine(Path.GetTempPath(), "ArmyOfTwo", "launcher.log");
            if (File.Exists(fallback)) files.Add(fallback);
            // Give the selected diagnostics room before spending the budget on recent logs.
            var incidentFiles = new List<string>();
            if (afterCrash && !string.IsNullOrEmpty(crashTrace) && File.Exists(crashTrace))
            {
                incidentFiles.Add(crashTrace);
                string dump = Path.ChangeExtension(crashTrace, ".dmp");
                if (includeDumps && File.Exists(dump)) incidentFiles.Add(dump);
            }
            if (!afterCrash && includeDumps && Directory.Exists(dir))
            {
                try
                {
                    var patterns = kind == "hang"
                        ? new[] { "hang_*.dmp", "crash_*.txt", "crash_*.dmp" }
                        : new[] { "crash_*.txt", "crash_*.dmp", "hang_*.dmp" };
                    foreach (string pattern in patterns)
                        incidentFiles.AddRange(Directory.GetFiles(dir, pattern).OrderByDescending(File.GetLastWriteTimeUtc).Take(1));
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            int used = 0, skipped = 0, index = 0;
            byte[] zip;
            using (var buffer = new MemoryStream())
            {
                using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
                {
                    foreach (string path in incidentFiles.Concat(files.OrderByDescending(File.GetLastWriteTimeUtc)).Distinct())
                    {
                        try
                        {
                            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) { skipped++; continue; }
                            bool dump = path.EndsWith(".dmp", StringComparison.OrdinalIgnoreCase);
                            using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                            {
                                long available = input.Length;
                                int limit = dump ? MaxRaw - used : Math.Min(MaxFile, MaxRaw - used);
                                if (limit <= 0 || (dump && available > limit)) { skipped++; continue; }
                                int count = (int)Math.Min(available, limit);
                                if (available > count) { input.Seek(-count, SeekOrigin.End); skipped++; }
                                var bytes = new byte[count]; int read = 0, n;
                                while (read < count && (n = input.Read(bytes, read, count - read)) > 0) read += n;
                                used += read;
                                if (!dump)
                                {
                                    string content = Encoding.UTF8.GetString(bytes, 0, read);
                                    content = Secrets.Replace(content, "$1[REDACTED]");
                                    bytes = Encoding.UTF8.GetBytes(content); read = bytes.Length;
                                }
                                string name = (++index).ToString("D4") + "_" + Path.GetFileName(path);
                                using (var output = archive.CreateEntry(name, CompressionLevel.Optimal).Open()) output.Write(bytes, 0, read);
                            }
                        }
                        catch (IOException) { skipped++; } catch (UnauthorizedAccessException) { skipped++; }
                    }
                }
                zip = buffer.ToArray();
            }
            if (zip.Length > 20 * 1024 * 1024) throw new ReportTooLargeException();
            var attachments = new object[] { new { name = "diagnostics.zip", data = Convert.ToBase64String(zip) } };
            var data = new { id = id, game = game, category = kind, message = message, version = version,
                             metadata = new { os = Environment.OSVersion.ToString(), launcher_version = Updates.Current, skipped_files = skipped, crash_exit_code = afterCrash ? (exitCode ?? "") : "" }, attachments = attachments };
            var serializer = new JavaScriptSerializer { MaxJsonLength = 30 * 1024 * 1024 };
            byte[] body = Encoding.UTF8.GetBytes(serializer.Serialize(data));
            return new Prepared { Body = body, Skipped = skipped };
        }

        static int Transmit(Prepared prepared, string id)
        {
            byte[] body = prepared.Body;
            var serializer = new JavaScriptSerializer { MaxJsonLength = 30 * 1024 * 1024 };
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create("https://openportroid.com/api/reports/v1");
            req.Method = "POST"; req.ContentType = "application/json"; req.Timeout = 60000; req.ReadWriteTimeout = 60000; req.ContentLength = body.Length;
            using (Stream stream = req.GetRequestStream()) stream.Write(body, 0, body.Length);
            using (var response = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                var result = serializer.Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
                if (!result.ContainsKey("id") || Convert.ToString(result["id"]) != id) throw new IOException("Invalid server response.");
            }
            return prepared.Skipped;
        }
    }
}

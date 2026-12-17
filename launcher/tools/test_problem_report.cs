using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace AO2Launcher
{
    static class L {
        public static string Code { get { return "en"; } }
        public static string T(string value) { return value; }
        public static string F(string value, params object[] args) { return string.Format(value, args); }
    }
    static class Updates { public static string Current = "test"; }
    static class ReportTest
    {
        static string[] Prepare(string dir, string trace, bool includeDump, bool afterCrash = true, string kind = "crash")
        {
            var method = typeof(ProblemReport).GetMethod("Prepare", BindingFlags.NonPublic | BindingFlags.Static);
            object prepared = method.Invoke(null, new object[] { dir, "aot1", "v1", "test", includeDump,
                Guid.NewGuid().ToString("N"), kind, afterCrash, trace, "0xC0000005", dir });
            byte[] body = (byte[])prepared.GetType().GetField("Body").GetValue(prepared);
            var serializer = new JavaScriptSerializer { MaxJsonLength = 30 * 1024 * 1024 };
            var data = serializer.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(body));
            var attachments = (ArrayList)data["attachments"];
            var file = (Dictionary<string, object>)attachments[0];
            using (var zip = new ZipArchive(new MemoryStream(Convert.FromBase64String((string)file["data"])), ZipArchiveMode.Read))
            {
                var result = new List<string>();
                foreach (var entry in zip.Entries)
                {
                    using (var reader = new StreamReader(entry.Open()))
                        result.Add(entry.FullName + "|" + reader.ReadToEnd());
                }
                return result.ToArray();
            }
        }
        static int Main()
        {
            string root = Environment.GetEnvironmentVariable("OP_TEST_ROOT");
            Directory.CreateDirectory(Path.Combine(root, "logs"));
            File.WriteAllText(Path.Combine(root, "logs", "game.log"), "op_key=supersecret\nhello\n");
            string selected = Path.Combine(root, "crash_20261203_120000_pid42.txt");
            string old = Path.Combine(root, "crash_20261203_120001_pid43.txt");
            File.WriteAllText(selected, "selected crash"); File.WriteAllText(Path.ChangeExtension(selected, ".dmp"), "selected dump");
            File.WriteAllText(old, "other crash"); File.WriteAllText(Path.ChangeExtension(old, ".dmp"), "other dump");
            string[] included = Prepare(root, selected, true);
            if (!included.Any(s => s.Contains("selected crash")) || !included.Any(s => s.Contains("selected dump")) ||
                included.Any(s => s.Contains("other crash") || s.Contains("other dump"))) throw new Exception("wrong crash files");
            if (!included.Any(s => s.Contains("[REDACTED]")) || included.Any(s => s.Contains("supersecret"))) throw new Exception("log redaction failed");
            string[] excluded = Prepare(root, selected, false);
            if (!excluded.Any(s => s.Contains("selected crash")) || excluded.Any(s => s.Contains("selected dump"))) throw new Exception("dump choice ignored");
            string[] missing = Prepare(root, null, true);
            if (missing.Any(s => s.Contains("selected crash") || s.Contains("other crash") || s.Contains("dump"))) throw new Exception("stale crash files included");
            string hang = Path.Combine(root, "hang_20261203_120000.dmp");
            try
            {
                File.WriteAllText(hang, "freeze dump");
                DateTime recent = DateTime.UtcNow;
                foreach (string path in new[] { selected, Path.ChangeExtension(selected, ".dmp"), hang })
                    File.SetLastWriteTimeUtc(path, recent.AddHours(-1));
                for (int i = 0; i < 10; ++i)
                {
                    string log = Path.Combine(root, "logs", "recent-" + i + ".log");
                    using (var stream = File.Create(log)) stream.SetLength(2 * 1024 * 1024);
                    File.SetLastWriteTimeUtc(log, recent);
                }
                string[] fullCrash = Prepare(root, selected, true);
                if (!fullCrash.Any(s => s.Contains("selected crash")) || !fullCrash.Any(s => s.Contains("selected dump")))
                    throw new Exception("recent logs displaced the selected crash");
                string[] fullHang = Prepare(root, null, true, false, "hang");
                if (!fullHang.First().Contains("freeze dump"))
                    throw new Exception("freeze dump lost priority in a freeze report");
                if (Prepare(root, null, false, false, "hang").Any(s => s.Contains("freeze dump")))
                    throw new Exception("freeze dump included without consent");
            }
            finally { File.Delete(hang); }
            Console.WriteLine("selected crash, dump consent, missing dump, redaction and diagnostic priority passed"); return 0;
        }
    }
}

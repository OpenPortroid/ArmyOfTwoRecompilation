using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AO2Launcher
{
    // Update check: the latest release on GitHub against the version of this
    // package. Version is bumped with every release (the tag is "v" + Version).
    static class Updates
    {
        public const string Version = "1.6.2";
        // The version compared with the latest release: Version, or --pretend-version=<ver> (debug: test an update).
        public static string Current = Version;
        public const string Repo = "OpenPortroid/ArmyOfTwoRecompilation";
        public static readonly string ReleasesPage = "https://github.com/" + Repo + "/releases/latest";
        public static readonly string ProjectPage = "https://github.com/" + Repo;

        // Debug: --latest=<tag> takes this as the latest release instead of asking GitHub.
        public static string Override;

        public sealed class Release
        {
            public string Version;  // "1.1" (the tag without the leading v)
            public string Url;      // the .zip asset, else the release page
            public string Date;     // "2026-10-21" (when published); "" when unknown
            public string Body;     // the release description (markdown); "" when none
            public string Avx1Url;  // the avx1-version.aot asset (the game for CPUs without AVX2), null when none
            public string SumsUrl;  // the SHA256SUMS.txt asset, null when none
        }

        // The release asset with the SHA-256 of the others (aot\tools\make_release.ps1), as sha256sum writes it.
        public const string SumsAsset = "SHA256SUMS.txt";

        // The last version released without SHA256SUMS.txt: older ones can still be installed from the release
        // list, a newer one without the file is refused.
        const string LastVersionWithoutSums = "1.4.3";

        static string SumsOf(string releaseJson)
        {
            Match m = Regex.Match(releaseJson, "\"browser_download_url\"\\s*:\\s*\"([^\"]+/" + Regex.Escape(SumsAsset) + ")\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        // The release asset with the game built for CPUs without AVX2 (x86-64-v2): a zip with armyoftworecomp.exe.
        // Not a .zip by name: every launcher takes a release's first .zip for the package.
        public const string Avx1Asset = "avx1-version.aot";

        static string Avx1Of(string releaseJson)
        {
            Match m = Regex.Match(releaseJson, "\"browser_download_url\"\\s*:\\s*\"([^\"]+/" + Regex.Escape(Avx1Asset) + ")\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        // Debug: --releases-file=<json> takes this file (GitHub's answer for the release list) instead of asking
        // GitHub; its download URLs may be file:///C:/... paths.
        public static string ReleasesFile;

        // The newest release with an avx1-version.aot, or null: the list is newest first.
        public static Release NewestWithAvx1(System.Collections.Generic.List<Release> list)
        {
            return list == null ? null : list.Find(r => r.Avx1Url != null);
        }

        // The newest release with a .zip package, or null.
        public static Release NewestWithZip(System.Collections.Generic.List<Release> list)
        {
            return list == null ? null : list.Find(r => r.Url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }

        // Every release on GitHub, newest first, or null when it could not be reached. Blocks: call off the UI thread.
        public static System.Collections.Generic.List<Release> All()
        {
            if (Override != null)
            {
                var one = new System.Collections.Generic.List<Release>();
                one.Add(new Release { Version = Override.TrimStart('v', 'V'), Url = ReleasesPage, Date = "", Body = NotesFor(Current) ?? "" });
                if (Override.TrimStart('v', 'V') != Current)
                {
                    one.Add(new Release { Version = Current, Url = ReleasesPage, Date = "", Body = NotesFor(Current) ?? "" });
                }
                return one;
            }
            try
            {
                string json;
                if (ReleasesFile != null)
                {
                    json = File.ReadAllText(ReleasesFile, Encoding.UTF8);
                }
                else
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Repo + "/releases?per_page=50");
                    req.UserAgent = "ArmyOfTwoLauncher/" + Current;
                    req.Accept = "application/vnd.github+json";
                    req.Timeout = 8000;
                    req.ReadWriteTimeout = 8000;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var rd = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        json = rd.ReadToEnd();
                    }
                }
                // A release's own fields (tag, date, assets, body) follow its "tag_name"; the next release's
                // header fields come after this body, which no key of ours reads.
                var list = new System.Collections.Generic.List<Release>();
                string[] parts = Regex.Split(json, "\"tag_name\"\\s*:\\s*\"");
                for (int i = 1; i < parts.Length; i++)
                {
                    string p = parts[i];
                    string tag = p.Substring(0, Math.Max(0, p.IndexOf('"')));
                    // Drafts and pre-releases (the dev builds) are never offered.
                    if (tag.Length == 0 || Regex.IsMatch(p, "\"(draft|prerelease)\"\\s*:\\s*true"))
                    {
                        continue;
                    }
                    Match zip = Regex.Match(p, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
                    Match date = Regex.Match(p, "\"published_at\"\\s*:\\s*\"(\\d{4}-\\d{2}-\\d{2})");
                    list.Add(new Release
                    {
                        Version = tag.TrimStart('v', 'V'),
                        Url = zip.Success ? zip.Groups[1].Value : "https://github.com/" + Repo + "/releases/tag/" + tag,
                        Date = date.Success ? date.Groups[1].Value : "",
                        Body = JsonString(p, "body") ?? "",
                        Avx1Url = Avx1Of(p),
                        SumsUrl = SumsOf(p),
                    });
                }
                return list;
            }
            catch
            {
                return null;
            }
        }

        // The latest release, or null when GitHub could not be reached. Blocks: call off the UI thread.
        public static Release Latest()
        {
            if (Override != null)
            {
                return new Release { Version = Override.TrimStart('v', 'V'), Url = ReleasesPage };
            }
            if (ReleasesFile != null)
            {
                var list = All();
                return list == null || list.Count == 0 ? null : list[0];
            }
            try
            {
                // .NET Framework 4.x does not offer TLS 1.2 by default, GitHub needs it.
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Repo + "/releases/latest");
                req.UserAgent = "ArmyOfTwoLauncher/" + Current;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 6000;
                string json;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var rd = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    json = rd.ReadToEnd();
                }
                Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                if (!tag.Success)
                {
                    return null;
                }
                Match zip = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.zip)\"");
                return new Release
                {
                    Version = tag.Groups[1].Value.TrimStart('v', 'V'),
                    Url = zip.Success ? zip.Groups[1].Value : "https://github.com/" + Repo + "/releases/tag/" + tag.Groups[1].Value,
                    Avx1Url = Avx1Of(json),
                    SumsUrl = SumsOf(json),
                };
            }
            catch
            {
                return null;
            }
        }

        // Debug: --notes-file=<file> takes this file as the release notes instead of asking GitHub.
        public static string NotesFile;

        // The notes of the release with this version (its description on GitHub, markdown), "" when it has
        // none, null when GitHub could not be reached. Blocks: call off the UI thread.
        public static string NotesFor(string version)
        {
            if (NotesFile != null)
            {
                try
                {
                    return File.ReadAllText(NotesFile, Encoding.UTF8);
                }
                catch
                {
                    return null;
                }
            }
            if (ReleasesFile != null)
            {
                var list = All();
                Release r = list == null ? null : list.Find(x => x.Version == version);
                return r == null ? "" : r.Body;
            }
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Repo + "/releases/tags/v" + version);
                req.UserAgent = "ArmyOfTwoLauncher/" + Current;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 6000;
                string json;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var rd = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    json = rd.ReadToEnd();
                }
                return JsonString(json, "body") ?? "";
            }
            catch (WebException ex)
            {
                var resp = ex.Response as HttpWebResponse;
                return resp != null && resp.StatusCode == HttpStatusCode.NotFound ? "" : null; // no such release: no notes
            }
            catch
            {
                return null;
            }
        }

        // The string value of the first "key": "..." in a JSON text, unescaped; null when it is absent or null.
        static string JsonString(string json, string key)
        {
            Match m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"");
            if (!m.Success)
            {
                return null;
            }
            var sb = new StringBuilder();
            for (int i = m.Index + m.Length; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '"')
                {
                    return sb.ToString();
                }
                if (c != '\\' || i + 1 >= json.Length)
                {
                    sb.Append(c);
                    continue;
                }
                c = json[++i];
                switch (c)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': break;
                    case 't': sb.Append(' '); break;
                    case 'u':
                        int code;
                        if (i + 4 < json.Length && int.TryParse(json.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber,
                            System.Globalization.CultureInfo.InvariantCulture, out code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                        break;
                    default: sb.Append(c); break; // \" \ \/
                }
            }
            return null;
        }

        // Whether version a is newer than b ("1.10" > "1.9"); tags that are not numbers count as newer when they differ.
        public static bool Newer(string a, string b)
        {
            Version va, vb;
            if (System.Version.TryParse(Pad(a), out va) && System.Version.TryParse(Pad(b), out vb))
            {
                return va > vb;
            }
            return !string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static string Pad(string v)
        {
            return v.IndexOf('.') < 0 ? v + ".0" : v;
        }

        // ------------------------------------------------------------------
        // Self-update: the release archive is downloaded to update.tmp next to the launcher, unpacked
        // there, checked, and only then copied over the package. The running launcher cannot be
        // overwritten but can be renamed: it becomes ArmyOfTwoLauncher.exe.old, removed on the next start.
        //
        // The archive's SHA-256 is checked against the release's SHA256SUMS.txt. That catches a damaged or
        // swapped download, not a release replaced by someone with access to the repository.
        //
        // Replacing the files is all or nothing. While the marker exists, the old files wait in the backup folder
        // and created.txt lists the files that are new. A failure puts the old package back; after a crash or a
        // power cut the next start of the launcher does (RecoverInterrupted). The launcher is copied last and
        // the marker goes right after it, so a launcher of the new version always has a complete package.

        public static string Dir
        {
            get { return Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath); }
        }

        static string TempDir
        {
            get { return Path.Combine(Dir, "update.tmp"); }
        }

        static string OldExe
        {
            get { return Path.Combine(Dir, "ArmyOfTwoLauncher.exe.old"); }
        }

        static string Marker
        {
            get { return Path.Combine(TempDir, "installing"); }
        }

        static string BackupDir
        {
            get { return Path.Combine(TempDir, "backup"); }
        }

        static string CreatedList
        {
            get { return Path.Combine(TempDir, "created.txt"); }
        }

        // The package can update itself: the release has an archive and the launcher sits next to the game
        // (a release layout, not a launcher started from elsewhere).
        public static bool CanSelfUpdate(Release r)
        {
            return r != null && r.Url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(Path.Combine(Dir, "armyoftworecomp.exe"));
        }

        public static bool LeftOver
        {
            get { return File.Exists(OldExe) || Directory.Exists(TempDir); }
        }

        // Leftovers of the previous update.
        public static void CleanUp()
        {
            try
            {
                if (File.Exists(OldExe))
                {
                    File.Delete(OldExe);
                }
            }
            catch
            {
            }
            try
            {
                // With the marker the folder holds the only copy of the old files.
                if (Directory.Exists(TempDir) && !File.Exists(Marker))
                {
                    Directory.Delete(TempDir, true);
                }
            }
            catch
            {
            }
        }

        // Puts the old package back if an update was cut off: call before anything else at the launcher's start.
        public static void RecoverInterrupted()
        {
            try
            {
                if (!File.Exists(Marker) || InstallerRunning())
                {
                    return;
                }
                Log.Write("an update was interrupted: restoring the previous version");
                RestoreBackup();
                Log.Write("the previous version is restored");
            }
            catch (Exception ex)
            {
                Log.Error("restoring the previous version", ex);
            }
        }

        // The marker holds the process id of the launcher that is installing: a second launcher started
        // meanwhile must not undo its work.
        static bool InstallerRunning()
        {
            int pid;
            System.Diagnostics.Process self = System.Diagnostics.Process.GetCurrentProcess();
            if (!int.TryParse(File.ReadAllText(Marker).Trim(), out pid) || pid == self.Id)
            {
                return false;
            }
            try
            {
                // By name too: after a crash another program may have got the same id.
                using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(pid))
                {
                    return string.Equals(p.ProcessName, self.ProcessName, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException)
            {
                return false; // no such process
            }
        }

        // Removes the update's new files and moves the old ones back. Every file is tried; the marker stays when
        // one could not be restored, so the next start tries again.
        static void RestoreBackup()
        {
            string dir = Dir;
            Exception failed = null;
            if (File.Exists(CreatedList))
            {
                foreach (string rel in File.ReadAllLines(CreatedList))
                {
                    try
                    {
                        if (rel.Length > 0 && File.Exists(Path.Combine(dir, rel)))
                        {
                            File.Delete(Path.Combine(dir, rel));
                        }
                    }
                    catch (Exception ex)
                    {
                        failed = ex;
                    }
                }
            }
            if (Directory.Exists(BackupDir))
            {
                string backupFull = Path.GetFullPath(BackupDir) + Path.DirectorySeparatorChar;
                foreach (string bk in Directory.GetFiles(BackupDir, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        string dst = Path.Combine(dir, Path.GetFullPath(bk).Substring(backupFull.Length));
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        if (File.Exists(dst))
                        {
                            File.Delete(dst);
                        }
                        File.Move(bk, dst);
                    }
                    catch (Exception ex)
                    {
                        failed = ex;
                    }
                }
            }
            if (failed != null)
            {
                throw new IOException("could not restore the previous version: " + failed.Message, failed);
            }
            File.Delete(Marker);
            CleanUp();
        }

        // Downloads the release archive and checks it; progress(done, total bytes; total -1 when unknown).
        // Returns the file.
        public static string Download(Release r, Action<long, long> progress, Func<bool> cancel)
        {
            return DownloadChecked(r, r.Url, "update.zip", progress, cancel);
        }

        // Downloads the release's avx1-version.aot and checks it; progress as in Download. Returns the file.
        public static string DownloadAvx1(Release r, Action<long, long> progress, Func<bool> cancel)
        {
            return DownloadChecked(r, r.Avx1Url, Avx1Asset, progress, cancel);
        }

        static string DownloadChecked(Release r, string url, string name, Action<long, long> progress, Func<bool> cancel)
        {
            // Before the download: a release that cannot be checked is refused at once.
            string expected = ExpectedHash(r, url);
            string file = DownloadFile(url, name, progress, cancel);
            if (expected != null)
            {
                string actual = Sha256(file);
                if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(file);
                    throw new IOException("the download is damaged or was changed (SHA-256 " + actual + ", expected " + expected + ")");
                }
            }
            return file;
        }

        // The SHA-256 the release's SHA256SUMS.txt gives for this asset; null for an old release without the file.
        static string ExpectedHash(Release r, string url)
        {
            if (r.SumsUrl == null)
            {
                if (Newer(r.Version, LastVersionWithoutSums))
                {
                    throw new IOException("release v" + r.Version + " has no " + SumsAsset + ": it cannot be checked");
                }
                Log.Write("release v{0} is older than {1}: not checked", r.Version, SumsAsset);
                return null;
            }
            string asset = Uri.UnescapeDataString(url.Substring(url.LastIndexOf('/') + 1));
            string sums = DownloadFile(r.SumsUrl, SumsAsset, (done, total) => { }, () => false);
            string expected = FindHash(File.ReadAllLines(sums), asset);
            File.Delete(sums);
            if (expected == null)
            {
                throw new IOException(SumsAsset + " of release v" + r.Version + " has no " + asset);
            }
            return expected;
        }

        // "<hash> <name>" or "<hash> *<name>", as sha256sum writes them.
        static string FindHash(string[] lines, string asset)
        {
            foreach (string line in lines)
            {
                Match m = Regex.Match(line, "^([0-9a-fA-F]{64})\\s+\\*?(.+?)\\s*$");
                if (m.Success && string.Equals(m.Groups[2].Value, asset, StringComparison.OrdinalIgnoreCase))
                {
                    return m.Groups[1].Value;
                }
            }
            return null;
        }

        static string Sha256(string file)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (FileStream st = File.OpenRead(file))
            {
                return BitConverter.ToString(sha.ComputeHash(st)).Replace("-", "").ToLowerInvariant();
            }
        }

        static string DownloadFile(string url, string name, Action<long, long> progress, Func<bool> cancel)
        {
            Directory.CreateDirectory(TempDir);
            string file = Path.Combine(TempDir, name);
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            WebRequest req = WebRequest.Create(url); // file:// too (--releases-file)
            req.Timeout = 15000;
            var http = req as HttpWebRequest;
            if (http != null)
            {
                http.UserAgent = "ArmyOfTwoLauncher/" + Current;
                http.ReadWriteTimeout = 30000;
            }
            using (WebResponse resp = req.GetResponse())
            using (Stream src = resp.GetResponseStream())
            using (var dst = new FileStream(file, FileMode.Create, FileAccess.Write))
            {
                long total = resp.ContentLength, done = 0;
                var buf = new byte[1 << 16];
                int n;
                progress(0, total);
                while ((n = src.Read(buf, 0, buf.Length)) > 0)
                {
                    if (cancel())
                    {
                        throw new OperationCanceledException();
                    }
                    dst.Write(buf, 0, n);
                    done += n;
                    progress(done, total);
                }
                if (total > 0 && done != total)
                {
                    throw new IOException("the download was cut short");
                }
            }
            return file;
        }

        static bool IsLauncher(string rel)
        {
            return string.Equals(rel, "ArmyOfTwoLauncher.exe", StringComparison.OrdinalIgnoreCase);
        }

        // Unpacks the archive and copies it over the package; progress(0..1). The user's settings\*.toml
        // (key bindings, edited options) are kept; everything else is replaced. On a failure the package stays as
        // it was and the exception's message says so.
        public static void Install(string zipFile, Action<double> progress)
        {
            string dir = Dir;
            string stage = Path.Combine(TempDir, "new");
            if (Directory.Exists(stage))
            {
                Directory.Delete(stage, true);
            }
            string stageFull = Path.GetFullPath(stage) + Path.DirectorySeparatorChar;

            var files = new System.Collections.Generic.List<string>(); // relative paths
            long total = 0, done = 0;
            using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(zipFile))
            {
                // The archive holds one folder (ArmyOfTwo\...): its contents are the package.
                string root = null;
                foreach (var e in zip.Entries)
                {
                    string name = e.FullName.Replace('\\', '/');
                    int slash = name.IndexOf('/');
                    string first = slash < 0 ? "" : name.Substring(0, slash + 1);
                    root = root == null ? first : root == first ? root : "";
                    total += e.Length;
                }
                root = root ?? "";
                total = Math.Max(1, total) * 2; // unpacking, then copying
                foreach (var e in zip.Entries)
                {
                    string rel = e.FullName.Replace('\\', '/').Substring(root.Length);
                    if (rel.Length == 0 || rel.EndsWith("/"))
                    {
                        continue;
                    }
                    string dst = Path.GetFullPath(Path.Combine(stage, rel.Replace('/', Path.DirectorySeparatorChar)));
                    if (!dst.StartsWith(stageFull, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new IOException("bad path in the archive: " + e.FullName);
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    using (Stream s = e.Open())
                    using (var f = new FileStream(dst, FileMode.Create, FileAccess.Write))
                    {
                        s.CopyTo(f);
                    }
                    files.Add(dst.Substring(stageFull.Length));
                    done += e.Length;
                    progress((double)done / total);
                }
            }
            string exeName = Path.GetFileName(System.Windows.Forms.Application.ExecutablePath);
            if (!File.Exists(Path.Combine(stage, "armyoftworecomp.exe")) || !File.Exists(Path.Combine(stage, "ArmyOfTwoLauncher.exe")))
            {
                throw new IOException("the archive is not a release of the port");
            }
            if (Installer.IsUsa(dir) && !File.Exists(Path.Combine(stage, Game.UsaExeName)))
            {
                throw new IOException(L.T("This package does not include the USA executable."));
            }

            // The launcher last: see the comment at the top of this part.
            files.Sort((a, b) => IsLauncher(a).CompareTo(IsLauncher(b)));
            Directory.CreateDirectory(BackupDir);
            File.WriteAllText(Marker, System.Diagnostics.Process.GetCurrentProcess().Id.ToString());
            try
            {
                foreach (string rel in files)
                {
                    string src = Path.Combine(stage, rel);
                    string dst = Path.Combine(dir, rel);
                    long len = new FileInfo(src).Length;
                    bool userSettings = rel.StartsWith("settings" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                        rel.EndsWith(".toml", StringComparison.OrdinalIgnoreCase);
                    if (!(userSettings && File.Exists(dst)))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        if (IsLauncher(rel) && string.Equals(rel, exeName, StringComparison.OrdinalIgnoreCase))
                        {
                            if (File.Exists(OldExe))
                            {
                                File.Delete(OldExe);
                            }
                            File.Move(dst, OldExe);
                            try
                            {
                                File.Copy(src, dst, true);
                            }
                            catch
                            {
                                // Never leave the package without its launcher.
                                if (File.Exists(dst))
                                {
                                    File.Delete(dst);
                                }
                                File.Move(OldExe, dst);
                                throw;
                            }
                        }
                        else
                        {
                            if (File.Exists(dst))
                            {
                                string bk = Path.Combine(BackupDir, rel);
                                Directory.CreateDirectory(Path.GetDirectoryName(bk));
                                File.Move(dst, bk);
                            }
                            else
                            {
                                File.AppendAllText(CreatedList, rel + "\r\n");
                            }
                            File.Copy(src, dst, true);
                        }
                    }
                    done += len;
                    progress((double)done / total);
                }
                File.Delete(Marker);
            }
            catch (Exception ex)
            {
                Log.Error("installing the update", ex);
                RestoreBackup();
                throw new IOException("the previous version is restored: " + ex.Message, ex);
            }
            progress(1);
            // The archive and the unpacked copy are not needed any more (the running launcher's .old stays
            // until the next start).
            CleanUp();
        }

        // Unpacks the installed disc's executable from avx1-version.aot and records its release version.
        public static void InstallAvx1(string aotFile, string version, string dir)
        {
            bool usa = Installer.IsUsa(dir);
            string inputName = usa ? Game.UsaExeName : Game.ExeName;
            string exe = Path.Combine(dir, usa ? Game.UsaCompatExeName : Game.CompatExeName);
            string tmp = exe + ".tmp";
            using (System.IO.Compression.ZipArchive zip = System.IO.Compression.ZipFile.OpenRead(aotFile))
            {
                System.IO.Compression.ZipArchiveEntry entry = null;
                foreach (var e in zip.Entries)
                {
                    if (string.Equals(e.Name, inputName, StringComparison.OrdinalIgnoreCase))
                    {
                        entry = e;
                    }
                }
                if (entry == null)
                {
                    throw new IOException(Avx1Asset + " holds no " + inputName);
                }
                using (Stream s = entry.Open())
                using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                {
                    s.CopyTo(f);
                }
            }
            if (File.Exists(exe))
            {
                File.Delete(exe);
            }
            File.Move(tmp, exe);
            File.WriteAllText(Path.Combine(dir, usa ? Game.UsaCompatVersionName : Game.CompatVersionName), version);
            try
            {
                File.Delete(aotFile);
            }
            catch
            {
            }
        }
    }
}

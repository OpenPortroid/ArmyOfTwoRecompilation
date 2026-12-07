using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace AO2Launcher
{
    sealed class InstallException : Exception
    {
        public InstallException(string message) : base(message)
        {
        }
    }

    // Something the user picked: a disc image, a content package or a folder
    // with the extracted game.
    sealed class InstallSource
    {
        public string Path;
        public string Kind;      // game, tu, dlc
        public bool Folder;
        public uint Title;
        public string Name = "";
        public long Bytes;

        public string Caption
        {
            get
            {
                string n = Name.Length > 0 ? Name : System.IO.Path.GetFileName(Path.TrimEnd('\\', '/'));
                return n + " · " + Installer.Size(Bytes);
            }
        }
    }

    // Puts the user's own copy of the game where the game looks for it:
    // <game folder>\assets (disc files + default.xexp of Title Update 2) and
    // <game folder>\dlc\<package> (downloadable content).
    // Images and packages are read by ao2_install.exe (next to the game).
    static class Installer
    {
        public const string ToolName = "ao2_install.exe";
        enum Edition { Unknown, Europe, Usa }
        const string EuropeXex = "ca5c53e21b93ca2a3391fe0b1a190ee954ac6d66";
        const string EuropeXexp = "a1347695439c0f14dda26dc9bf33eb1ead2b78e0";
        const string UsaXex = "0228895185eb2f1750c4b729f6cb73c36e82816a";
        const string UsaXexp = "6835aeb44196ea2d5b4a85115f3431fbb13c9ecc";
        static readonly uint[] DlcTitles = { 0x454107F8, 0x4541084C };
        const string SkipDir = "$SystemUpdate";

        public static string Size(long bytes)
        {
            return bytes >= 1L << 30 ? (bytes / (double)(1L << 30)).ToString("0.0", CultureInfo.InvariantCulture) + L.T(" GB")
                : (bytes / (double)(1L << 20)).ToString("0", CultureInfo.InvariantCulture) + L.T(" MB");
        }

        // Where the game keeps settings\, localization\ and assets\, as the game itself
        // finds it (utils::RepoRoot): the folder of the executable in a release, the
        // repository (aot\) for a build in out\build\<preset>.
        public static string DataRoot(string gameDir)
        {
            try
            {
                var dir = new DirectoryInfo(gameDir);
                for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    if (Directory.Exists(Path.Combine(dir.FullName, "settings")) ||
                        (File.Exists(Path.Combine(dir.FullName, "armyoftworecomp_manifest.toml")) &&
                         File.Exists(Path.Combine(dir.FullName, "default_functions.toml"))))
                    {
                        return dir.FullName;
                    }
                }
            }
            catch
            {
            }
            return gameDir;
        }

        // A folder of the user's for the game files (the install_dir setting): assets\ and dlc\ go there and
        // the game gets them by --game_data_root and --marketplace_content_root. Null: the game's folder.
        public static string CustomRoot;

        public static string AssetsDir(string gameDir)
        {
            return Path.Combine(string.IsNullOrEmpty(CustomRoot) ? DataRoot(gameDir) : CustomRoot, "assets");
        }

        static string Sha1(string file)
        {
            using (var sha = SHA1.Create())
            using (var st = File.OpenRead(file))
            {
                return string.Concat(sha.ComputeHash(st).Select(b => b.ToString("x2")));
            }
        }

        static Edition DiscEdition(string file)
        {
            try
            {
                switch (Sha1(file))
                {
                    case EuropeXex: return Edition.Europe;
                    case UsaXex: return Edition.Usa;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return Edition.Unknown;
        }

        static bool MatchesUpdate(string file, Edition edition)
        {
            if (edition == Edition.Unknown) return false;
            try
            {
                return Sha1(file) == (edition == Edition.Usa ? UsaXexp : EuropeXexp);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static bool IsUsa(string gameDir)
        {
            return gameDir != null && DiscEdition(Path.Combine(AssetsDir(gameDir), "default.xex")) == Edition.Usa;
        }

        public static string TitleId(string gameDir)
        {
            return IsUsa(gameDir) ? "454107F8" : "4541084C";
        }

        public static bool GameInstalled(string gameDir)
        {
            string editionLabel;
            return GameInstalled(gameDir, out editionLabel);
        }

        public static bool GameInstalled(string gameDir, out string editionLabel)
        {
            editionLabel = null;
            if (gameDir == null) return false;
            string assets = AssetsDir(gameDir);
            if (!Directory.Exists(Path.Combine(assets, "AO2Game", "CookedXenon"))) return false;
            Edition edition = DiscEdition(Path.Combine(assets, "default.xex"));
            if (edition == Edition.Unknown || (edition == Edition.Usa && !File.Exists(Path.Combine(gameDir, Game.UsaExeName)))) return false;
            editionLabel = edition == Edition.Usa ? "USA" : "EU";
            return true;
        }

        public static bool UpdateInstalled(string gameDir)
        {
            string assets = AssetsDir(gameDir);
            return MatchesUpdate(Path.Combine(assets, "default.xexp"), DiscEdition(Path.Combine(assets, "default.xex")));
        }

        // Where the game reads downloadable content (aot\src\dlc_folder.cpp).
        public static string DlcRoot(string gameDir)
        {
            return Path.Combine(string.IsNullOrEmpty(CustomRoot) ? DataRoot(gameDir) : CustomRoot, "dlc");
        }

        // Where earlier versions put it, in the main profile's user data folder.
        static string OldDlcRoot()
        {
            return Path.Combine(Profiles.MainRoot, "0000000000000000", "4541084C", "00000002");
        }

        public static int InstalledDlcCount(string gameDir)
        {
            try
            {
                if (gameDir == null)
                {
                    return 0;
                }
                string root = DlcRoot(gameDir);
                return Directory.Exists(root)
                    ? Directory.GetDirectories(root).Count(d => !d.EndsWith(".tmp") && Directory.EnumerateFileSystemEntries(d).Any())
                    : 0;
            }
            catch
            {
                return 0;
            }
        }

        // ao2_install cpu: whether the main game build (x86-64-v3) runs on this CPU, from CPUID; null when the
        // tool could not tell (missing, failed).
        public static bool? CpuRunsMainBuild(string gameDir)
        {
            try
            {
                bool? v3 = null;
                string error = RunTool(gameDir, "cpu", line =>
                {
                    if (line.StartsWith("X86_64_V3="))
                    {
                        v3 = line.Substring(10) == "1";
                    }
                }, null);
                return error == null ? v3 : null;
            }
            catch
            {
                return null;
            }
        }

        static string Tool(string gameDir)
        {
            string tool = Path.Combine(gameDir, ToolName);
            if (!File.Exists(tool))
            {
                throw new InstallException(L.F("{0} is missing from the game folder", ToolName));
            }
            return tool;
        }

        // Runs the tool; every output line goes to onLine. Returns the error text or null.
        static string RunTool(string gameDir, string args, Action<string> onLine, Func<bool> cancelled)
        {
            string tool = Tool(gameDir);
            var psi = new ProcessStartInfo(tool, args)
            {
                WorkingDirectory = gameDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            Log.Write("run: {0} {1} (in {2})", tool, args, gameDir);
            string error = null;
            int lastBucket = -1;
            var stderr = new StringBuilder();
            try
            {
                using (Process p = Process.Start(psi))
                {
                    // Read the error stream too: a crash of the tool says why there.
                    p.ErrorDataReceived += (s, e) =>
                    {
                        if (e.Data != null)
                        {
                            lock (stderr)
                            {
                                stderr.AppendLine(e.Data);
                            }
                        }
                    };
                    p.BeginErrorReadLine();
                    string line;
                    while ((line = p.StandardOutput.ReadLine()) != null)
                    {
                        if (cancelled != null && cancelled())
                        {
                            Log.Write("cancelled by the user, killing {0}", ToolName);
                            try
                            {
                                p.Kill();
                            }
                            catch
                            {
                            }
                            throw new OperationCanceledException();
                        }
                        if (line.StartsWith("PROGRESS "))
                        {
                            // Every tenth of the work, not every update.
                            string[] pr = line.Split(' ');
                            long done, all;
                            if (pr.Length >= 3 && long.TryParse(pr[1], out done) && long.TryParse(pr[2], out all) && all > 0)
                            {
                                int bucket = (int)(done * 10 / all);
                                if (bucket != lastBucket)
                                {
                                    lastBucket = bucket;
                                    Log.Write("tool: {0}", line);
                                }
                            }
                        }
                        else
                        {
                            Log.Write("tool: {0}", line);
                        }
                        if (line.StartsWith("ERROR "))
                        {
                            error = line.Substring(6);
                        }
                        else if (onLine != null)
                        {
                            onLine(line);
                        }
                    }
                    p.WaitForExit();
                    lock (stderr)
                    {
                        if (stderr.Length > 0)
                        {
                            Log.Write("tool stderr:\r\n{0}", stderr.ToString().TrimEnd());
                        }
                    }
                    Log.Write("tool exit code {0}{1}", p.ExitCode, error != null ? ", error: " + error : "");
                    if (p.ExitCode == unchecked((int)0xC000001D) && error == null)
                    {
                        // STATUS_ILLEGAL_INSTRUCTION: the tool and the game need SSE4.2 (x86-64-v2).
                        error = L.T("the processor is too old: SSE4.2 is required (1st-gen Intel Core i / AMD FX or newer)");
                    }
                    else if (p.ExitCode != 0 && error == null)
                    {
                        error = "ao2_install: exit code " + p.ExitCode;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // The tool could not even start (antivirus, a missing runtime, a locked file).
                Log.Error("running " + ToolName, ex);
                throw;
            }
            return error;
        }

        static string ErrorText(string toolError)
        {
            switch (toolError)
            {
                case "not a disc image or a content package": return L.T("not an Xbox 360 disc image or a TU / DLC package");
                case "damaged disc image": return L.T("the disc image is damaged");
                case "damaged content package": return L.T("the package is damaged");
                case "not a file": return L.T("file not found");
            }
            return toolError;
        }

        // What is this file or folder? Throws InstallException with a text for the user.
        public static InstallSource Probe(string gameDir, string path)
        {
            if (Directory.Exists(path) || string.Equals(Path.GetFileName(path), "default.xex", StringComparison.OrdinalIgnoreCase))
            {
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                if (!File.Exists(Path.Combine(dir, "default.xex")) || !Directory.Exists(Path.Combine(dir, "AO2Game")))
                {
                    throw new InstallException(L.T("This folder does not contain an extracted game (default.xex and AO2Game)"));
                }
                long bytes = 0;
                foreach (string f in GameFiles(dir))
                {
                    bytes += new FileInfo(f).Length;
                }
                return new InstallSource { Path = dir, Kind = "game", Folder = true, Bytes = bytes };
            }

            var info = new Dictionary<string, string>();
            string error = RunTool(gameDir, "probe " + Game.Quote(path), line =>
            {
                int eq = line.IndexOf('=');
                if (eq > 0)
                {
                    info[line.Substring(0, eq)] = line.Substring(eq + 1);
                }
            }, null);
            if (error != null)
            {
                Log.Write("probe {0}: failed: {1}", path, error);
                throw new InstallException(Path.GetFileName(path) + ": " + ErrorText(error));
            }
            var src = new InstallSource { Path = path };
            string v;
            src.Kind = info.TryGetValue("KIND", out v) ? v : "unknown";
            src.Name = info.TryGetValue("NAME", out v) ? v.Trim() : "";
            if (info.TryGetValue("TITLE", out v))
            {
                uint.TryParse(v, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out src.Title);
            }
            if (info.TryGetValue("BYTES", out v))
            {
                long.TryParse(v, out src.Bytes);
            }
            Log.Write("probe {0}: kind {1}, title {2:X8}, name '{3}', {4} bytes", path, src.Kind, src.Title, src.Name, src.Bytes);
            if (src.Kind == "unknown")
            {
                throw new InstallException(L.F("{0}: no game on this disc (default.xex)", Path.GetFileName(path)));
            }
            if (src.Kind == "dlc" && !DlcTitles.Contains(src.Title))
            {
                throw new InstallException(L.F("{0}: this package belongs to another game ({1})", Path.GetFileName(path), src.Title.ToString("X8")));
            }
            return src;
        }

        static IEnumerable<string> GameFiles(string dir)
        {
            foreach (string f in Directory.GetFiles(dir))
            {
                yield return f;
            }
            foreach (string d in Directory.GetDirectories(dir))
            {
                if (string.Equals(Path.GetFileName(d), SkipDir, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                foreach (string f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
                {
                    yield return f;
                }
            }
        }

        // For the log: what a file that failed its check really is.

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetDiskFreeSpaceEx(string directory, out ulong freeToCaller, out ulong total, out ulong free);

        // Free space for the folder itself, not for the root of its drive: under Wine / Proton (the Steam Deck) Z:\
        // is the Linux root, whose free space its drive reports, while the folder may be on /home or an SD card.
        public static long FreeSpace(string dir)
        {
            string d = Path.GetFullPath(dir);
            while (d != null && !Directory.Exists(d))
            {
                d = Path.GetDirectoryName(d);
            }
            ulong caller, total, free;
            if (d != null && GetDiskFreeSpaceEx(d.EndsWith("\\") ? d : d + "\\", out caller, out total, out free))
            {
                return (long)caller;
            }
            return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace;
        }

        static void CheckSpace(string dir, long need)
        {
            try
            {
                long freeBytes = FreeSpace(dir);
                Log.Write("space in {0}: {1} free, {2} needed (+64 MB reserve)", dir, freeBytes, need);
                if (freeBytes < need + (64L << 20))
                {
                    throw new InstallException(L.F("Not enough space in {0}: {1} needed, {2} free",
                        dir, Size(need), Size(freeBytes)));
                }
            }
            catch (InstallException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Network path etc.: the copy itself will tell.
                Log.Write("space check skipped for {0}: {1}", dir, ex.Message);
            }
        }

        static void DeleteDir(string dir)
        {
            try
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
            catch (Exception ex)
            {
                Log.Write("could not delete {0}: {1}", dir, ex.Message);
            }
        }

        static void Extract(string gameDir, string source, string dest, string options, Action<long> progress, Func<bool> cancelled)
        {
            string error = RunTool(gameDir, "extract " + Game.Quote(source) + " " + Game.Quote(dest) + options, line =>
            {
                if (line.StartsWith("PROGRESS "))
                {
                    string[] p = line.Split(' ');
                    long done;
                    if (p.Length >= 2 && long.TryParse(p[1], out done))
                    {
                        progress(done);
                    }
                }
            }, cancelled);
            if (error != null)
            {
                throw new InstallException(ErrorText(error));
            }
        }

        static void CopyFolder(string from, string to, Action<long> progress, Func<bool> cancelled)
        {
            long done = 0;
            var buffer = new byte[4 << 20];
            foreach (string f in GameFiles(from))
            {
                string dest = Path.Combine(to, f.Substring(from.TrimEnd('\\', '/').Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                using (var src = File.OpenRead(f))
                using (var dst = File.Create(dest))
                {
                    int n;
                    while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (cancelled())
                        {
                            throw new OperationCanceledException();
                        }
                        dst.Write(buffer, 0, n);
                        done += n;
                        progress(done);
                    }
                }
            }
        }

        // The whole installation; `report` gets the step's name and the overall progress 0..1.
        // Throws InstallException (text for the user) or OperationCanceledException.
        public static void Run(string gameDir, InstallSource game, InstallSource update, IList<InstallSource> dlc,
            Action<string, double> report, Func<bool> cancelled)
        {
            string assets = AssetsDir(gameDir);
            string temp = assets + ".tmp";
            string updateTemp = assets + ".update.tmp";
            long total = (game != null ? game.Bytes : 0) + (update != null ? update.Bytes : 0) + dlc.Sum(d => d.Bytes);
            long before = 0;
            Func<string, Action<long>> step = name => done => report(name, total > 0 ? Math.Min(1.0, (before + done) / (double)total) : 0);
            Log.Write("install started: game folder {0}, assets {1}, temp {2}", gameDir, assets, temp);
            Log.Write("  game: {0}", game == null ? "-" : game.Path + (game.Folder ? " (folder)" : "") + ", " + game.Bytes + " bytes");
            Log.Write("  update: {0}", update == null ? "-" : update.Path + ", " + update.Bytes + " bytes");
            foreach (InstallSource d in dlc)
            {
                Log.Write("  dlc: {0}, {1} bytes", d.Path, d.Bytes);
            }
            FileStream installLock = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(assets));
                installLock = new FileStream(assets + ".install.lock", FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose);
                Edition installed = DiscEdition(Path.Combine(assets, "default.xex"));
                Edition edition = installed;
                if (game != null)
                {
                    DeleteDir(temp);
                    Directory.CreateDirectory(temp);
                    report(L.T("Checking the game version"), 0);
                    if (!game.Folder)
                    {
                        Extract(gameDir, game.Path, temp, " --only=default.xex", d => { }, cancelled);
                    }
                    edition = DiscEdition(Path.Combine(game.Folder ? game.Path : temp, "default.xex"));
                }
                if (edition == Edition.Unknown)
                {
                    throw new InstallException(L.T("Choose an Xbox 360 disc from Europe or the USA."));
                }
                if (edition == Edition.Usa && !File.Exists(Path.Combine(gameDir, Game.UsaExeName)))
                {
                    throw new InstallException(L.T("This package does not include the USA executable."));
                }

                string xexp = Path.Combine(assets, "default.xexp");
                long updateBytes = 0;
                if (update != null)
                {
                    DeleteDir(updateTemp);
                    Directory.CreateDirectory(updateTemp);
                    Extract(gameDir, update.Path, updateTemp, " --only=default.xexp", done =>
                    {
                        updateBytes = done;
                        step("Title Update 2")(done);
                    }, cancelled);
                    xexp = Path.Combine(updateTemp, "default.xexp");
                }
                if (!MatchesUpdate(xexp, edition))
                {
                    throw new InstallException(edition == Edition.Usa
                        ? L.T("Choose the USA Title Update 2 (TU_12K21VO_…).")
                        : L.T("This is the wrong update: Title Update 2 of the European release is required (TU_12K222C_…)"));
                }
                before += updateBytes;

                if (game != null)
                {
                    CheckSpace(Path.GetDirectoryName(assets), game.Bytes);
                    if (game.Folder)
                    {
                        CopyFolder(game.Path, temp, step(L.T("Copying the game files")), cancelled);
                    }
                    else
                    {
                        Extract(gameDir, game.Path, temp, " " + Game.Quote("--skip=" + SkipDir), step(L.T("Extracting the game")), cancelled);
                    }
                    File.Copy(xexp, Path.Combine(temp, "default.xexp"), true);
                    if (!Directory.Exists(Path.Combine(temp, "AO2Game", "CookedXenon")) ||
                        DiscEdition(Path.Combine(temp, "default.xex")) != edition ||
                        !MatchesUpdate(Path.Combine(temp, "default.xexp"), edition))
                    {
                        throw new InstallException(L.T("The game files are not installed: choose a game image"));
                    }
                    if (cancelled()) throw new OperationCanceledException();
                    ReplaceAssets(temp, assets);
                    before += game.Bytes;
                }
                else if (update != null)
                {
                    if (cancelled()) throw new OperationCanceledException();
                    string target = Path.Combine(assets, "default.xexp");
                    if (File.Exists(target)) File.Replace(xexp, target, null);
                    else File.Move(xexp, target);
                }

                foreach (InstallSource d in dlc)
                {
                    Log.Write("step: dlc {0}", d.Path);
                    string dest = Path.Combine(DlcRoot(gameDir), Path.GetFileName(d.Path));
                    string part = dest + ".tmp";
                    Directory.CreateDirectory(DlcRoot(gameDir));
                    CheckSpace(DlcRoot(gameDir), d.Bytes);
                    DeleteDir(part);
                    try
                    {
                        Extract(gameDir, d.Path, part, "", step("DLC: " + (d.Name.Length > 0 ? d.Name : Path.GetFileName(d.Path))), cancelled);
                        DeleteDir(dest);
                        Directory.Move(part, dest);
                    }
                    finally
                    {
                        DeleteDir(part);
                    }
                    before += d.Bytes;
                }

                if (!GameInstalled(gameDir))
                {
                    Log.Write("final check: game not installed (CookedXenon {0})",
                        Directory.Exists(Path.Combine(assets, "AO2Game", "CookedXenon")) ? "present" : "missing");
                    throw new InstallException(L.T("The game files are not installed: choose a game image"));
                }
                if (!UpdateInstalled(gameDir))
                {
                    Log.Write("final check: Title Update 2 not installed");
                    throw new InstallException(L.T("Title Update 2 is not installed: choose the update file"));
                }
                Log.Write("install finished: OK");
            }
            catch (IOException ex)
            {
                Log.Error("install", ex);
                throw new InstallException(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                Log.Error("install (access denied)", ex);
                throw new InstallException(ex.Message);
            }
            finally
            {
                if (installLock != null)
                {
                    using (installLock)
                    {
                        DeleteDir(temp);
                        DeleteDir(updateTemp);
                    }
                }
            }
        }

        static void ReplaceAssets(string staged, string assets)
        {
            if (!Directory.Exists(assets))
            {
                Directory.Move(staged, assets);
                return;
            }
            foreach (string name in ShippedAssets)
            {
                string existing = Path.Combine(assets, name);
                string target = Path.Combine(staged, name);
                if (File.Exists(existing) && !File.Exists(target)) File.Copy(existing, target);
            }
            string backup = assets + ".previous-" + Guid.NewGuid().ToString("N");
            Directory.Move(assets, backup);
            try
            {
                Directory.Move(staged, assets);
            }
            catch
            {
                Directory.Move(backup, assets);
                throw;
            }
            DeleteDir(backup);
        }

        // Whether there are packages at the old place to move into the game folder.
        public static bool OldDlcLeft()
        {
            try
            {
                string old = OldDlcRoot();
                return Directory.Exists(old) && Directory.GetDirectories(old).Any(d => !d.EndsWith(".tmp"));
            }
            catch
            {
                return false;
            }
        }

        // Moves the packages from the old place into <game folder>\dlc and removes the profiles' links
        // to the old place. A package in dlc\ is always whole (moved there by a rename): one already
        // there wins and the old copy is deleted (an empty folder of its name is no package and is
        // replaced). The game does the same when it starts
        // (dlc_folder.cpp); the mutex keeps the two from moving at once.
        // Returns how many were moved; throws InstallException if one could not be.
        public static int MoveOldDlc(string gameDir)
        {
            int moved = 0;
            string failed = null;
            using (var mutex = new Mutex(false, "AO2_DlcMove"))
            {
                try
                {
                    mutex.WaitOne();
                }
                catch (AbandonedMutexException)
                {
                }
                try
                {
                    string old = OldDlcRoot(), root = DlcRoot(gameDir);
                    if (Directory.Exists(old))
                    {
                        foreach (string from in Directory.GetDirectories(old))
                        {
                            string to = Path.Combine(root, Path.GetFileName(from));
                            if (from.EndsWith(".tmp"))
                            {
                                continue;
                            }
                            try
                            {
                                if (Directory.Exists(to) && Directory.EnumerateFileSystemEntries(to).Any())
                                {
                                    DeleteEntry(from); // installed again, or a move cut short after the rename
                                }
                                else
                                {
                                    // An empty folder (or a file) of that name is no package: the old copy takes its place.
                                    if (Directory.Exists(to) || File.Exists(to))
                                    {
                                        DeleteEntry(to);
                                    }
                                    Directory.CreateDirectory(root);
                                    MovePackage(from, to);
                                }
                                moved++;
                            }
                            catch (Exception ex)
                            {
                                Log.Error("moving the old DLC " + from + " to " + to, ex);
                                failed = Path.GetFileName(from) + ": " + ex.Message;
                            }
                        }
                        RemoveEmpty(old, Profiles.MainRoot);
                    }
                    Profiles.RemoveDlcLinks();
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
            if (failed != null)
            {
                throw new InstallException(failed);
            }
            return moved;
        }

        // Renames on the same drive; else copies to <to>.tmp, renames that and deletes the old one.
        static void MovePackage(string from, string to)
        {
            // Directory.Move refuses different drive letters itself; a folder mounted from another
            // volume fails in Windows with ERROR_NOT_SAME_DEVICE.
            if (string.Equals(Path.GetPathRoot(Path.GetFullPath(from)), Path.GetPathRoot(Path.GetFullPath(to)),
                    StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Directory.Move(from, to);
                    return;
                }
                catch (IOException ex)
                {
                    if ((ex.HResult & 0xFFFF) != 17)
                    {
                        throw;
                    }
                }
            }
            string part = to + ".tmp";
            DeleteDir(part);
            try
            {
                long bytes = new DirectoryInfo(from).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
                CheckSpace(Path.GetDirectoryName(to), bytes);
                foreach (string f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
                {
                    string dest = Path.Combine(part, f.Substring(from.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    File.Copy(f, dest);
                }
                Directory.Move(part, to);
            }
            finally
            {
                DeleteDir(part);
            }
            DeleteEntry(from);
        }

        // Removes dir and its parents up to (not including) stop while they are empty.
        static void RemoveEmpty(string dir, string stop)
        {
            try
            {
                while (dir != null && !string.Equals(dir.TrimEnd('\\'), stop.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) &&
                       Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                {
                    Directory.Delete(dir, false);
                    dir = Path.GetDirectoryName(dir);
                }
            }
            catch
            {
            }
        }

        // What the release itself puts in assets\ (not the user's game files).
        static readonly string[] ShippedAssets = { "README.md", "icon.png" };

        static IEnumerable<string> InstalledEntries(string gameDir)
        {
            string assets = AssetsDir(gameDir);
            if (!Directory.Exists(assets))
            {
                return new string[0];
            }
            return Directory.GetFileSystemEntries(assets)
                .Where(e => !ShippedAssets.Contains(Path.GetFileName(e), StringComparer.OrdinalIgnoreCase));
        }

        // Whether assets\ has anything installed (the game, the update, or a broken installation).
        public static bool AnythingInstalled(string gameDir)
        {
            try
            {
                return gameDir != null && InstalledEntries(gameDir).Any();
            }
            catch
            {
                return false;
            }
        }

        public static long InstalledBytes(string gameDir)
        {
            long bytes = 0;
            try
            {
                foreach (string e in InstalledEntries(gameDir))
                {
                    if (File.Exists(e))
                    {
                        bytes += new FileInfo(e).Length;
                    }
                    else if ((File.GetAttributes(e) & FileAttributes.ReparsePoint) == 0)
                    {
                        bytes += new DirectoryInfo(e).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
                    }
                }
            }
            catch
            {
            }
            return bytes;
        }

        // Deletes the installed game: everything in assets\ but the release's own files. A linked folder
        // (a junction to the files elsewhere) is unlinked, not emptied.
        public static void Uninstall(string gameDir)
        {
            Log.Write("uninstall: {0}", AssetsDir(gameDir));
            foreach (string e in InstalledEntries(gameDir).ToList())
            {
                try
                {
                    DeleteEntry(e);
                }
                catch (Exception ex)
                {
                    Log.Error("uninstall: deleting " + e, ex);
                    throw;
                }
            }
            DeleteDir(AssetsDir(gameDir) + ".tmp");
        }

        static void DeleteEntry(string path)
        {
            FileAttributes a = File.GetAttributes(path);
            if ((a & FileAttributes.Directory) == 0)
            {
                File.SetAttributes(path, FileAttributes.Normal); // files from a disc can be read-only
                File.Delete(path);
                return;
            }
            if ((a & FileAttributes.ReparsePoint) == 0)
            {
                foreach (string e in Directory.GetFileSystemEntries(path))
                {
                    DeleteEntry(e);
                }
            }
            Directory.Delete(path, false);
        }

        // "Army of Two.lnk" on the desktop, pointing at the launcher.
        public static bool CreateDesktopShortcut()
        {
            try
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Army of Two.lnk");
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type st = sc.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { exe });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(exe) });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { exe + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Army of Two" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                return File.Exists(lnk);
            }
            catch
            {
                return false;
            }
        }
    }
}

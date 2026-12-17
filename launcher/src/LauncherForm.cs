using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AO2Launcher
{
    enum RowKind
    {
        Choice,
        Slider,
        Text,
        Button,
        Info,
        Bind, // a key binding (or with Pad, a gamepad button's)
        Achievement, // one of the game's achievements (Achievements.cs): nothing to change
    }

    sealed class Row
    {
        public RowKind Kind;
        public string Label;
        public string Desc;
        public string Key;
        // Choice
        public string[] Values;
        public string[] Names;
        public Func<int, string> Name; // instead of Names (text that is not a fixed string)
        public Func<int, string> DropName; // in the open list, instead of Name
        // Slider
        public double Min, Max, Step;
        public Func<double, string> Format;
        // Text
        public int MaxLen = 200;
        public Func<string> Placeholder;
        public TextBox Box;
        // Button
        public Func<string> ButtonText;
        public Action Click;
        // Info
        public Func<string> Text;
        // Info: a progress bar under the text, 0..1, with a counter at the right (null: none)
        public Func<float> Frac;
        public Func<string> Count;
        // Bind: a gamepad button (Values: the physical controls) instead of keys
        public bool Pad;
        // Choice: Enter or a click opens the list of all the choices
        public bool Drop;
        // Choice: a question before this value is set (null: none)
        public Func<string, Confirm> ConfirmOn;
        // Choice: after the value changed
        public Action Changed;
        // Achievement
        public Achievements.Entry Ach;

        public Func<bool> Visible = () => true;
        public Func<bool> Enabled = () => true;

        // Layout (logical pixels), set by LauncherForm.LayoutRows.
        public float Y, H;

        public string Caption
        {
            get { return L.T(Label); }
        }

        // The name of choice i, translated.
        public string ChoiceName(int i)
        {
            return Name != null ? Name(i) : L.T(Names[i]);
        }

        public bool Selectable
        {
            get { return Kind != RowKind.Info; }
        }
    }

    sealed class Hot
    {
        public RectangleF R;
        public string Id;
        public Action Click;
        public Action<float> Drag;
        public int Row = -1;
    }

    enum UiScreen
    {
        Main,
        Settings,
        Install,
    }

    sealed partial class LauncherForm : Form
    {
        // Logical canvas; everything is drawn in these units and scaled by DPI.
        const float W = 1200, H = 660;
        // Settings screen: the sections at the left; a card with the rows, then the description at the right.
        const float SideX = 16, SideW = 212, PanelTop = 48, PanelBottom = 604;
        const float ColX = 256, ColW = 620, RowsTop = 102, RowsBottom = 594;
        const float AsideX = 904, AsideW = 280;
        const float RowH = 40;
        const float ValueW = 200;
        const float InfoCountW = 110, InfoBarH = 14; // an Info row's counter and bar (Row.Count, Row.Frac)

        // Light text on the cover's deep navy (Skin.cs); the accent is its paper grey.
        static readonly Color Amber = Color.FromArgb(224, 220, 212);
        static readonly Color TextLight = Color.FromArgb(206, 212, 222);
        static readonly Color TextDim = Color.FromArgb(176, 188, 204);
        static readonly Color TextOff = Color.FromArgb(112, 124, 142);
        static readonly Color TextBoxBack = Color.FromArgb(9, 18, 34);

        readonly Settings S = new Settings();
        readonly Gamepad pad = new Gamepad();
        readonly Timer timer = new Timer();

        float scale = 1;
        Bitmap bgMainSrc, bgDimSrc, logo;
        Bitmap bgMain, bgDim;
        FontFamily famCond, famReg;
        Font fLabel, fValue, fDesc, fSmall, fHint, fPlay, fInstall, fBtn, fTab;
        Font fTitle, fTitleSub, fBack, fSection, fLcd, fTiny, fHead, fHero, fNav;
        bool padConnected;

        string[] tabNames = { "GRAPHICS", "CONTROLS", "KEYBOARD", "GAMEPAD", "SPLIT-SCREEN", "NETWORK", "ADVANCED", "PROFILES", "ACHIEVEMENTS" };
        const int ProfilesTab = 7;
        const int AchievementsTab = 8;
        List<Row>[] tabs;
        UiScreen screen = UiScreen.Main;
        int mainSel; // 0 = play, 1 = settings, 2 = exit
        int tab;
        int sel;
        bool searching;
        string searchLabel = "LOOKING FOR A HOST…"; // the Play button while searching
        bool snapshotting;

        readonly List<Hot> hots = new List<Hot>();
        Hot hover, dragging;
        string pressed; // the hot region under a held mouse button, drawn pressed
        bool focusHidden; // the mouse is off the items (or out of the window): the current item is not drawn lit
        Point lastMouse = new Point(-1, -1);
        public bool padInput; // the controller was used last: hints show its buttons, not keys
        string toast;
        bool toastBad;
        DateTime toastUntil;
        string gameExe;
        Updates.Release latest; // the latest release on GitHub; null until known (or offline)
        List<Updates.Release> releases; // GitHub's release list, newest first; null until known (or offline)
        Updates.Release updTarget; // the release the update window installs: the latest, or one picked in the release list
        bool updatePrompt;      // the "update available" window is open
        int promptSel;          // in it: 0 = download, 1 = later

        public LauncherForm()
        {
            Text = "Army of Two Launcher";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(14, 15, 17);

            using (var g = CreateGraphics())
            {
                scale = g.DpiX / 96f;
            }
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            scale = Math.Min(scale, Math.Min(wa.Width * 0.96f / W, wa.Height * 0.96f / H));
            ClientSize = new Size((int)Math.Round(W * scale), (int)Math.Round(H * scale));
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);

            L.Set(S["language"]);
            LoadResources();
            BuildRows();
            tab = Math.Max(0, Math.Min(tabs.Length - 1, S.Int("tab")));
            sel = FirstSelectable();
            // Without AVX2 only the AVX1 build runs: its setting reads on and cannot be changed.
            if (!Game.HasAvx2())
            {
                S["avx1"] = "1";
            }
            Installer.CustomRoot = S["install_dir"];
            gameExe = Game.Find(S);
            // The launcher always opens on the main screen; without the game files its button reads
            // INSTALL and leads to the installation.
            InitInstall();
            // Saves and achievements that earlier game versions put in a misspelt folder (Profiles.cs).
            if (!Game.IsRunning())
            {
                Profiles.RecoverMisspelt();
            }
            RefreshProfiles();
            // Back from the game: its saves may have changed, and its Graphics and Controls pages may
            // have changed settings in our file.
            Activated += (s, e) =>
            {
                S.Reload();
                RefreshProfiles();
                // The rows were made again (the achievements): without a layout they have no place yet
                // and stay unseen until the wheel lays them out.
                if (ClientSize.Width > 0 && WindowState != FormWindowState.Minimized)
                {
                    LayoutRows(false);
                }
                Invalidate();
            };

            pad.Pressed += OnPad;
            pad.RawPressed += OnPadRaw;
            timer.Interval = 16;
            timer.Tick += (s, e) =>
            {
                pad.Poll(Form.ActiveForm == this);
                TickCapture();
                if (pad.Connected != padConnected || installing || UpdateBusy)
                {
                    // Installing: the progress bar's stripes move.
                    padConnected = pad.Connected;
                    if (!padConnected)
                    {
                        padInput = false;
                    }
                    Invalidate();
                }
                if (toast != null && DateTime.UtcNow > toastUntil)
                {
                    toast = null;
                    Invalidate();
                }
            };
            timer.Start();
            LayoutRows();
            // Built before the window shows, so it never opens blank.
            if (bgMainSrc != null) bgMain = MainBackdrop(bgMainSrc);
            if (bgDimSrc != null) bgDim = DimBackdrop(bgDimSrc);
            // After an update the previous launcher may still be exiting: retry for a few seconds.
            Updates.CleanUp();
            if (Updates.LeftOver)
            {
                var clean = new System.Threading.Thread(() =>
                {
                    for (int i = 0; i < 20 && Updates.LeftOver; i++)
                    {
                        System.Threading.Thread.Sleep(500);
                        Updates.CleanUp();
                    }
                });
                clean.IsBackground = true;
                clean.Start();
            }
            MoveOldDlc();
            // Once the window exists: the answer comes back through BeginInvoke, which fails before that (a fast
            // answer, --releases-file, was lost).
            Shown += (s, e) => CheckForUpdate();
            CheckNotes();
        }

        // Earlier versions kept the DLC in Documents: it moves into the game folder (dlc\) off the UI
        // thread, usually at the first start after the update. A game started meanwhile waits for it
        // (dlc_folder.cpp).
        void MoveOldDlc()
        {
            // A running game has the packages open: they move at the next start (the game's or the launcher's).
            if (gameExe == null || !Installer.OldDlcLeft() || Game.IsRunning())
            {
                return;
            }
            string dir = Path.GetDirectoryName(gameExe);
            ShowToast(L.T("Moving the DLC to the game folder..."), false);
            var th = new System.Threading.Thread(() =>
            {
                string text;
                bool bad = false;
                try
                {
                    int n = Installer.MoveOldDlc(dir);
                    text = n > 0 ? L.F("DLC moved to the game folder: {0}", Installer.DlcRoot(dir)) : null;
                }
                catch (Exception ex)
                {
                    text = L.F("Could not move the DLC to the game folder: {0}", ex.Message);
                    bad = true;
                }
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (text != null)
                        {
                            ShowToast(text, bad);
                        }
                        else
                        {
                            toast = null;
                        }
                        RefreshInstalled();
                        Invalidate();
                    }));
                }
                catch (InvalidOperationException)
                {
                    // The form was closed meanwhile.
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        // Asks GitHub for the releases off the UI thread. A newer one opens the update window, but only one with
        // the AVX1 build (avx1-version.aot): co-op partners on either build then stay on versions both can run.
        // In AVX1 mode without the AVX1 build of this version, the window offers it instead.
        void CheckForUpdate()
        {
            if (Updates.Override != null)
            {
                OnReleases(new List<Updates.Release> { Updates.Latest() });
                return;
            }
            var th = new System.Threading.Thread(() =>
            {
                List<Updates.Release> list = Updates.All();
                try
                {
                    BeginInvoke(new Action(() => OnReleases(list)));
                }
                catch (InvalidOperationException)
                {
                    // The form was closed meanwhile.
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        void OnReleases(List<Updates.Release> list)
        {
            if (IsDisposed || Disposing || list == null || list.Count == 0)
            {
                return;
            }
            releases = list;
            PickLatest();
            if (UpdateAvailable)
            {
                updTarget = latest;
                updState = UpdState.Ask;
                updatePrompt = true;
                promptSel = 0;
            }
            else if (Avx1Missing)
            {
                OfferAvx1(list);
            }
            Invalidate();
        }

        // The release to update to: the newest with a .zip package; in AVX1 mode the newest with the AVX1 build.
        // --latest=<tag> (debug) is taken as it is.
        void PickLatest()
        {
            if (releases == null || releases.Count == 0)
            {
                return;
            }
            latest = Updates.Override != null ? releases[0] :
                Game.Avx1Mode(S) ? Updates.NewestWithAvx1(releases) : Updates.NewestWithZip(releases);
        }

        // ------------------------------------------------------------------
        // The AVX1 build: the game for CPUs without AVX2, in the release as avx1-version.aot, unpacked next to
        // the main build (Updates.InstallAvx1). Game.Avx1Mode: the CPU has no AVX2 or the "avx1" setting is on.

        // AVX1 mode without the AVX1 build of this version next to the game. Asked also before the game files
        // are installed: the first start of a fresh package offers it at once.
        bool Avx1Missing
        {
            get { return Game.Avx1Mode(S) && gameExe != null && !Game.Avx1Ready(gameExe); }
        }

        // The update window installs only the AVX1 build of the version this package is.
        bool Avx1Only
        {
            get { return updTarget != null && updTarget.Version == Updates.Current && updTarget.Avx1Url != null; }
        }

        // Whether release r can be installed from the release list (AVX1 mode: only one with the AVX1 build).
        bool CanDownload(Updates.Release r)
        {
            return r.Version != Updates.Current && (r.Avx1Url != null || !Game.Avx1Mode(S));
        }

        // Loads the release list off the UI thread, then OfferAvx1(list).
        void OfferAvx1()
        {
            var th = new System.Threading.Thread(() =>
            {
                List<Updates.Release> list = Updates.All();
                UiDo(() =>
                {
                    if (list == null)
                    {
                        ShowToast(L.T("Could not load the release list"), true);
                        return;
                    }
                    OfferAvx1(list);
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        // The update window for the newest release with the AVX1 build: only that build when it is this version.
        void OfferAvx1(List<Updates.Release> list)
        {
            Updates.Release r = Updates.NewestWithAvx1(list);
            if (r == null)
            {
                ShowToast(L.T("No version has the AVX1 build yet"), true);
                if (Game.HasAvx2() && S.Bool("avx1"))
                {
                    // Nothing to switch to: the setting goes back, the main build keeps running.
                    S["avx1"] = "0";
                    S.Save();
                    PickLatest();
                    Invalidate();
                }
                return;
            }
            if (r.Version == Updates.Current && gameExe != null && Game.Avx1Ready(gameExe))
            {
                ShowToast(L.T("The AVX1 build of this version is installed"), false);
                return;
            }
            updTarget = r;
            updState = UpdState.Ask;
            updatePrompt = true;
            promptSel = 0;
            Invalidate();
        }

        bool UpdateAvailable
        {
            get { return latest != null && Updates.Newer(latest.Version, Updates.Current); }
        }

        // The update window is shown over the main screen only, and not while the game is being installed.
        bool PromptShown
        {
            get { return updatePrompt && screen == UiScreen.Main && !installing; }
        }

        // The update window's state: the question, the download, the installation, or an error.
        public enum UpdState { Ask, Downloading, Installing, Failed }
        UpdState updState;
        long updDone, updTotal;   // download: bytes so far, archive size (-1: unknown)
        double updProgress;       // installation: 0..1
        string updError;
        volatile bool cancelUpdate;
        bool restarting;

        // ------------------------------------------------------------------
        // "What's new": the notes of the release this package is, shown once after an update (the version is
        // kept in seen_version), and again by a click on the version under PLAY.
        bool notesOpen;
        string notesText;      // the release description (markdown); null until loaded
        int notesScroll;       // in lines
        int notesLines;        // wrapped lines in the last frame
        int notesFit;          // lines that fit
        bool notesLoading;

        sealed class NoteRow
        {
            public int Kind;      // -1 empty line, 0 text, 1 heading, 2 bullet
            public string Text;
            public bool Cont;     // a wrapped continuation (no bullet dot)
        }

        bool NotesShown
        {
            get { return notesOpen && notesText != null && screen == UiScreen.Main && !installing && !PromptShown; }
        }

        // After an update (the version differs from the one last seen): fetches the notes off the UI thread.
        // A fresh install, offline or a release without a description just marks the version as seen / waits.
        void CheckNotes()
        {
            if (S["seen_version"] == Updates.Version)
            {
                return;
            }
            if (S["seen_version"] == "" && !Installed)
            {
                MarkSeen();
                return;
            }
            LoadNotes(true);
        }

        void MarkSeen()
        {
            S["seen_version"] = Updates.Version;
            S.Save();
        }

        void LoadNotes(bool auto)
        {
            if (notesLoading)
            {
                return;
            }
            if (notesText != null)
            {
                OpenNotes();
                return;
            }
            notesLoading = true;
            var th = new System.Threading.Thread(() =>
            {
                string notes = Updates.NotesFor(Updates.Current);
                UiDo(() =>
                {
                    notesLoading = false;
                    if (notes == null)
                    {
                        if (!auto)
                        {
                            ShowToast(L.T("Could not load the release notes"), true);
                        }
                        return; // offline: asked again on the next start
                    }
                    notes = notes.Trim();
                    if (notes.Length == 0)
                    {
                        if (auto)
                        {
                            MarkSeen();
                        }
                        else
                        {
                            ShowToast(L.T("This release has no notes"), true);
                        }
                        return;
                    }
                    notesText = notes;
                    OpenNotes();
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        void OpenNotes()
        {
            notesOpen = true;
            notesScroll = 0;
            if (S["seen_version"] != Updates.Version)
            {
                MarkSeen();
            }
            Invalidate();
        }

        void CloseNotes()
        {
            notesOpen = false;
            Invalidate();
        }

        void ScrollNotes(int lines)
        {
            notesScroll = Math.Max(0, Math.Min(Math.Max(0, notesLines - notesFit), notesScroll + lines));
            Invalidate();
        }

        // Keys of the notes window; false for a key it does not use.
        bool NotesKey(Keys key)
        {
            switch (key)
            {
                case Keys.Enter:
                case Keys.Space:
                case Keys.Escape:
                    CloseNotes();
                    return true;
                case Keys.Up: ScrollNotes(-2); return true;
                case Keys.Down: ScrollNotes(2); return true;
                case Keys.PageUp: ScrollNotes(-notesFit + 1); return true;
                case Keys.PageDown: ScrollNotes(notesFit - 1); return true;
                case Keys.Home: ScrollNotes(-100000); return true;
                case Keys.End: ScrollNotes(100000); return true;
            }
            return true; // modal
        }

        // The markdown of a release description as plain lines: kind 1 heading, 2 bullet, 0 text.
        static List<KeyValuePair<int, string>> NoteLines(string md)
        {
            var list = new List<KeyValuePair<int, string>>();
            foreach (string raw in md.Replace("\r", "").Split('\n'))
            {
                string t = raw.TrimEnd();
                int kind = 0;
                if (t.TrimStart().StartsWith("#"))
                {
                    kind = 1;
                    t = t.TrimStart().TrimStart('#').Trim();
                }
                else if (t.TrimStart().StartsWith("- ") || t.TrimStart().StartsWith("* "))
                {
                    kind = 2;
                    t = t.TrimStart().Substring(2);
                }
                t = System.Text.RegularExpressions.Regex.Replace(t, @"\[([^\]]*)\]\([^)]*\)", "$1");
                t = t.Replace("**", "").Replace("__", "").Replace("`", "");
                list.Add(new KeyValuePair<int, string>(kind, t.Trim()));
            }
            return list;
        }

        void DrawNotes(Graphics g)
        {
            DrawNotesBox(g, L.T("WHAT'S NEW") + "  ·  v" + Updates.Version, notesText, null);
        }

        // The notes window; with a release from the list it has BACK and DOWNLOAD instead of CLOSE.
        void DrawNotesBox(Graphics g, string title, string text, Updates.Release pick)
        {
            Fill(g, Color.FromArgb(170, InkDeep), new RectangleF(0, 0, W, H));
            var box = new RectangleF((W - 640) / 2, 70, 640, 520);
            Panel(g, box, true);
            Caps(g, title, fTitle, PaperHi, new RectangleF(box.X, box.Y + 22, box.Width, 22), 2.4f);
            Line(g, Hairline, box.X + 30, box.Y + 58.5f, box.Right - 30, box.Y + 58.5f);

            var body = new RectangleF(box.X + 36, box.Y + 74, box.Width - 72, box.Height - 74 - 84);
            float lh = fLabel.GetHeight(g) + 4;
            notesFit = Math.Max(1, (int)(body.Height / lh));
            var wrapped = new List<NoteRow>();
            foreach (var l in NoteLines(text))
            {
                if (l.Value.Length == 0)
                {
                    if (wrapped.Count > 0 && wrapped[wrapped.Count - 1].Kind >= 0)
                    {
                        wrapped.Add(new NoteRow { Kind = -1 }); // one gap, none at the start
                    }
                    continue;
                }
                float indent = l.Key == 2 ? 18 : 0;
                Font f = l.Key == 1 ? fLabel : fSmall;
                string line = "";
                bool cont = false;
                foreach (string word in l.Value.Split(' '))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && g.MeasureString(next, f).Width > body.Width - indent)
                    {
                        wrapped.Add(new NoteRow { Kind = l.Key, Text = line, Cont = cont });
                        cont = true;
                        line = word;
                    }
                    else
                    {
                        line = next;
                    }
                }
                wrapped.Add(new NoteRow { Kind = l.Key, Text = line, Cont = cont });
            }
            notesLines = wrapped.Count;
            notesScroll = Math.Max(0, Math.Min(Math.Max(0, notesLines - notesFit), notesScroll));

            var oldClip = g.Clip;
            g.SetClip(body);
            for (int i = 0; i < wrapped.Count; i++)
            {
                int row = i - notesScroll;
                NoteRow nr = wrapped[i];
                if (row < 0 || row >= notesFit || nr.Kind < 0)
                {
                    continue;
                }
                float y = body.Y + row * lh;
                if (nr.Kind == 2)
                {
                    if (!nr.Cont)
                    {
                        Fill(g, Paper, new RectangleF(body.X + 3, y + lh / 2 - 3, 4, 4));
                    }
                    DrawText(g, nr.Text, fSmall, TextLight, new RectangleF(body.X + 18, y, body.Width - 18, lh + 2), new StringFormat());
                }
                else
                {
                    DrawText(g, nr.Text, nr.Kind == 1 ? fLabel : fSmall, nr.Kind == 1 ? PaperHi : TextLight,
                        new RectangleF(body.X, y, body.Width, lh + 2), new StringFormat());
                }
            }
            g.Clip = oldClip;
            if (notesLines > notesFit)
            {
                float th = Math.Max(24, body.Height * notesFit / notesLines);
                float ty = body.Y + (body.Height - th) * notesScroll / Math.Max(1, notesLines - notesFit);
                DrawGrabBar(g, new RectangleF(box.Right - 22, body.Y, 3, body.Height), ty, th, 20, 90,
                    f =>
                    {
                        notesScroll = Math.Max(0, Math.Min(notesLines - notesFit, (int)Math.Round(f * (notesLines - notesFit))));
                    });
            }

            if (pick == null)
            {
                var close = new RectangleF(box.X + (box.Width - 180) / 2, box.Bottom - 64, 180, 42);
                FlatButton(g, close, L.T("CLOSE"), fBtn, true, true, false);
                AddHot(close, "notes_close", CloseNotes);
                return;
            }
            bool installed = !CanDownload(pick);
            float bw = 180, gap = 20;
            float bx = installed ? box.X + (box.Width - bw) / 2 : box.X + (box.Width - 2 * bw - gap) / 2;
            var back = new RectangleF(bx, box.Bottom - 64, bw, 42);
            bool onBtn = IsHover("rel_back") || IsHover("rel_dl");
            FlatButton(g, back, L.T("BACK"), fBtn, installed, IsHover("rel_back") || (!onBtn && (installed || relBtn == 0)), false);
            AddHot(back, "rel_back", RelBack);
            if (!installed)
            {
                var dl = new RectangleF(back.Right + gap, back.Y, bw, 42);
                FlatButton(g, dl, L.T("DOWNLOAD"), fBtn, true, IsHover("rel_dl") || (!onBtn && relBtn == 1), false);
                AddHot(dl, "rel_dl", () => RelDownload(pick));
            }
        }

        // ------------------------------------------------------------------
        // Releases: the version, bottom right, opens the list of every release on GitHub. A row opens that
        // release's notes with DOWNLOAD, which installs it through the update window (an older one too: back).
        bool relOpen, relLoading;
        List<Updates.Release> rels;  // newest first; null until loaded
        int relPick = -1;            // the release whose notes are open; -1: the list
        int relSel, relTop;          // the list: the highlighted row, the first visible one
        int relBtn = 1;              // the notes: 0 = BACK, 1 = DOWNLOAD
        const float RelRowH = 46;
        const int RelFit = 7;        // rows that fit the list

        bool RelShown
        {
            get { return relOpen && rels != null && screen == UiScreen.Main && !installing && !PromptShown && !NotesShown; }
        }

        void OpenReleases()
        {
            if (relLoading)
            {
                return;
            }
            relLoading = true;
            var th = new System.Threading.Thread(() =>
            {
                List<Updates.Release> list = Updates.All();
                UiDo(() =>
                {
                    relLoading = false;
                    if (list == null || list.Count == 0)
                    {
                        ShowToast(L.T("Could not load the release list"), true);
                        return;
                    }
                    rels = list;
                    relPick = -1;
                    relSel = Math.Max(0, rels.FindIndex(r => r.Version == Updates.Current));
                    relTop = Math.Max(0, Math.Min(rels.Count - RelFit, relSel - RelFit / 2));
                    relOpen = true;
                    Invalidate();
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        void CloseReleases()
        {
            relOpen = false;
            relPick = -1;
            Invalidate();
        }

        void RelPick(int i)
        {
            relSel = i;
            relPick = i;
            notesScroll = 0;
            relBtn = CanDownload(rels[i]) ? 1 : 0;
            Invalidate();
        }

        void RelBack()
        {
            relPick = -1;
            Invalidate();
        }

        void RelDownload(Updates.Release r)
        {
            updTarget = r;
            updState = UpdState.Ask;
            updatePrompt = true;
            promptSel = 0;
            Invalidate();
        }

        void RelMove(int d)
        {
            relSel = Math.Max(0, Math.Min(rels.Count - 1, relSel + d));
            RelScroll(0);
        }

        // Scrolls the list by rows, keeping the highlighted row in view.
        void RelScroll(int d)
        {
            relTop = Math.Max(0, Math.Min(Math.Max(0, rels.Count - RelFit), relTop + d));
            relSel = Math.Max(relTop, Math.Min(relTop + RelFit - 1, relSel));
            Invalidate();
        }

        // Activates the notes window's highlighted button.
        void RelButton()
        {
            if (relBtn == 0 || !CanDownload(rels[relPick]))
            {
                RelBack();
            }
            else
            {
                RelDownload(rels[relPick]);
            }
        }

        bool RelKey(Keys key)
        {
            if (relPick < 0)
            {
                switch (key)
                {
                    case Keys.Up: RelMove(-1); break;
                    case Keys.Down: RelMove(1); break;
                    case Keys.PageUp: RelMove(-RelFit); break;
                    case Keys.PageDown: RelMove(RelFit); break;
                    case Keys.Home: RelMove(-100000); break;
                    case Keys.End: RelMove(100000); break;
                    case Keys.Enter:
                    case Keys.Space:
                    case Keys.Right:
                        RelPick(relSel);
                        break;
                    case Keys.Escape: CloseReleases(); break;
                }
                return true; // modal
            }
            switch (key)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Tab:
                case Keys.Shift | Keys.Tab:
                    if (CanDownload(rels[relPick]))
                    {
                        relBtn = 1 - relBtn;
                        Invalidate();
                    }
                    break;
                case Keys.Enter:
                case Keys.Space:
                    RelButton();
                    break;
                case Keys.Escape: RelBack(); break;
                case Keys.Up: ScrollNotes(-2); break;
                case Keys.Down: ScrollNotes(2); break;
                case Keys.PageUp: ScrollNotes(-notesFit + 1); break;
                case Keys.PageDown: ScrollNotes(notesFit - 1); break;
                case Keys.Home: ScrollNotes(-100000); break;
                case Keys.End: ScrollNotes(100000); break;
            }
            return true;
        }

        void RelPad(int b)
        {
            if (relPick < 0)
            {
                switch (b)
                {
                    case Gamepad.DpadUp: RelMove(-1); break;
                    case Gamepad.DpadDown: RelMove(1); break;
                    case Gamepad.A:
                    case Gamepad.DpadRight:
                        RelPick(relSel);
                        break;
                    case Gamepad.B:
                    case Gamepad.Start:
                        CloseReleases();
                        break;
                }
                return;
            }
            switch (b)
            {
                case Gamepad.DpadLeft:
                case Gamepad.DpadRight:
                    if (CanDownload(rels[relPick]))
                    {
                        relBtn = 1 - relBtn;
                        Invalidate();
                    }
                    break;
                case Gamepad.DpadUp: ScrollNotes(-2); break;
                case Gamepad.DpadDown: ScrollNotes(2); break;
                case Gamepad.A:
                case Gamepad.Start:
                    RelButton();
                    break;
                case Gamepad.B:
                    RelBack();
                    break;
            }
        }

        void DrawReleases(Graphics g)
        {
            if (relPick >= 0)
            {
                Updates.Release pick = rels[relPick];
                string text = pick.Body.Trim().Length == 0 ? L.T("This release has no notes") : pick.Body;
                DrawNotesBox(g, L.T("PATCH NOTES") + "  ·  v" + pick.Version, text, pick);
                return;
            }
            Fill(g, Color.FromArgb(170, InkDeep), new RectangleF(0, 0, W, H));
            var box = new RectangleF((W - 640) / 2, 70, 640, 520);
            Panel(g, box, true);
            Caps(g, L.T("VERSIONS"), fTitle, PaperHi, new RectangleF(box.X, box.Y + 22, box.Width, 22), 2.4f);
            Line(g, Hairline, box.X + 30, box.Y + 58.5f, box.Right - 30, box.Y + 58.5f);

            var body = new RectangleF(box.X + 36, box.Y + 74, box.Width - 72, RelFit * RelRowH);
            relTop = Math.Max(0, Math.Min(Math.Max(0, rels.Count - RelFit), relTop));
            for (int k = 0; k < RelFit && relTop + k < rels.Count; k++)
            {
                int i = relTop + k;
                Updates.Release r = rels[i];
                var row = new RectangleF(body.X, body.Y + k * RelRowH, body.Width - 14, RelRowH - 4);
                bool hv = IsHover("rel" + i);
                if (hv || (i == relSel && !focusHidden))
                {
                    Fill(g, Color.FromArgb(hv ? 26 : 16, 255, 255, 255), row);
                }
                // AVX1 mode: a release without the AVX1 build can't be installed, its row is dark.
                bool locked = Game.Avx1Mode(S) && r.Avx1Url == null;
                DrawText(g, "v" + r.Version, fLabel, locked ? TextDim : PaperHi, new RectangleF(row.X + 16, row.Y, 90, row.Height),
                    new StringFormat { LineAlignment = StringAlignment.Center });
                var tags = new List<string>();
                if (i == 0)
                {
                    tags.Add(L.T("latest"));
                }
                if (r.Version == Updates.Current)
                {
                    tags.Add(L.T("installed"));
                }
                DrawText(g, string.Join("  ·  ", tags), fTiny, locked ? TextDim : Paper, new RectangleF(row.X + 110, row.Y, 250, row.Height),
                    new StringFormat { LineAlignment = StringAlignment.Center });
                if (r.Avx1Url != null && Game.Avx1Mode(S))
                {
                    // AVX1 mode: the release has the build for CPUs without AVX2 (avx1-version.aot).
                    Pill(g, "AVX1", row.Right - 160, row.Y + row.Height / 2, Paper);
                }
                DrawText(g, r.Date, fSmall, TextDim, new RectangleF(row.Right - 150, row.Y, 110, row.Height),
                    new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center });
                float cx = row.Right - 22, cy = row.Y + row.Height / 2;
                Color arrow = hv ? PaperHi : TextDim;
                Line(g, arrow, cx, cy - 6, cx + 6, cy, 1.6f);
                Line(g, arrow, cx + 6, cy, cx, cy + 6, 1.6f);
                AddHot(row, "rel" + i, () => RelPick(i));
            }
            if (rels.Count > RelFit)
            {
                float th = Math.Max(24, body.Height * RelFit / rels.Count);
                float ty = body.Y + (body.Height - th) * relTop / Math.Max(1, rels.Count - RelFit);
                DrawGrabBar(g, new RectangleF(box.Right - 22, body.Y, 3, body.Height), ty, th, 20, 90,
                    f =>
                    {
                        relTop = Math.Max(0, Math.Min(rels.Count - RelFit, (int)Math.Round(f * (rels.Count - RelFit))));
                    });
            }

            var close = new RectangleF(box.X + (box.Width - 180) / 2, box.Bottom - 64, 180, 42);
            FlatButton(g, close, L.T("CLOSE"), fBtn, true, true, false);
            AddHot(close, "rel_close", CloseReleases);
        }

        bool UpdateBusy
        {
            get { return updatePrompt && (updState == UpdState.Downloading || updState == UpdState.Installing); }
        }

        // UPDATE: download and install in place; without a release layout (the launcher is not next to the
        // game) or an archive in the release, the browser opens the download instead. In AVX1 mode the AVX1
        // build (avx1-version.aot) comes after the package, or alone for this very version.
        void StartUpdate()
        {
            bool avx1Only = Avx1Only;
            // The AVX1 build too: in AVX1 mode, and always when it is all the window offers.
            bool avx1 = updTarget.Avx1Url != null && (avx1Only || Game.Avx1Mode(S));
            // Next to the game the launcher starts (the launcher's own folder in a release layout).
            string gameDir = gameExe != null ? Path.GetDirectoryName(gameExe) : Updates.Dir;
            if (!avx1Only && !Updates.CanSelfUpdate(updTarget))
            {
                updatePrompt = false;
                try
                {
                    System.Diagnostics.Process.Start(updTarget.Url);
                }
                catch (Exception ex)
                {
                    ShowToast(L.F("Could not open the browser: {0}", ex.Message), true);
                }
                Invalidate();
                return;
            }
            if (Game.IsRunning())
            {
                updState = UpdState.Failed;
                updError = L.T("Close the game first.");
                Invalidate();
                return;
            }
            updState = UpdState.Downloading;
            updDone = 0;
            updTotal = -1;
            updProgress = 0;
            updError = null;
            cancelUpdate = false;
            Updates.Release r = updTarget;
            var th = new System.Threading.Thread(() =>
            {
                string error = null;
                bool cancelled = false;
                try
                {
                    Action<long, long> progress = (done, total) =>
                    {
                        System.Threading.Interlocked.Exchange(ref updDone, done);
                        System.Threading.Interlocked.Exchange(ref updTotal, total);
                    };
                    bool packageDone = false;
                    if (!avx1Only)
                    {
                        string zip = Updates.Download(r, progress, () => cancelUpdate);
                        UiDo(() => updState = UpdState.Installing);
                        Updates.Install(zip, p => updProgress = p);
                        packageDone = true;
                    }
                    if (avx1)
                    {
                        try
                        {
                            UiDo(() => updState = UpdState.Downloading);
                            string aot = Updates.DownloadAvx1(r, progress, () => cancelUpdate);
                            UiDo(() => updState = UpdState.Installing);
                            Updates.InstallAvx1(aot, r.Version, gameDir);
                        }
                        catch (Exception ex)
                        {
                            if (!packageDone)
                            {
                                throw;
                            }
                            // The new package is in place (cancelled or failed after it): the new launcher takes
                            // over all the same and offers the AVX1 build again at start.
                            Log.Write("AVX1 build not installed with the update: {0}", ex.Message);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                UiDo(() => FinishUpdate(error, cancelled, avx1Only));
            });
            th.IsBackground = true;
            th.Start();
        }

        void UiDo(Action a)
        {
            try
            {
                BeginInvoke(a);
            }
            catch (InvalidOperationException)
            {
                // The form was closed meanwhile.
            }
        }

        void FinishUpdate(string error, bool cancelled, bool avx1Only)
        {
            if (cancelled)
            {
                Updates.CleanUp();
                updState = UpdState.Ask;
                updatePrompt = false;
                ShowToast(L.T("Update cancelled"), true);
                return;
            }
            if (error != null)
            {
                updState = UpdState.Failed;
                updError = error;
                promptSel = 0;
                Invalidate();
                return;
            }
            if (avx1Only)
            {
                // Nothing else changed: no restart.
                updState = UpdState.Ask;
                updatePrompt = false;
                ShowToast(L.T("The AVX1 build is installed"), false);
                Invalidate();
                return;
            }
            // The new launcher takes over; it removes the old one and update.tmp when it starts.
            restarting = true;
            try
            {
                string restartArgs = string.Join(" ", Program.PretendArgs.Select(a =>
                    "\"" + (a.StartsWith("--pretend-version=") ? "--pretend-version=" + updTarget.Version : a) + "\""));
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, restartArgs)
                {
                    WorkingDirectory = Updates.Dir,
                    UseShellExecute = false,
                });
            }
            catch (Exception ex)
            {
                ShowToast(L.F("Updated to {0}. Start the launcher again: {1}", "v" + updTarget.Version, ex.Message), true);
                updatePrompt = false;
                return;
            }
            Close();
        }

        void ClosePrompt()
        {
            if (UpdateBusy)
            {
                if (updState == UpdState.Downloading)
                {
                    cancelUpdate = true; // the download thread stops and closes the window
                }
                return;
            }
            updatePrompt = false;
            updState = UpdState.Ask;
            Invalidate();
        }

        void PromptActivate()
        {
            if (UpdateBusy)
            {
                ClosePrompt(); // the only button while downloading: CANCEL
            }
            else if (promptSel == 0)
            {
                StartUpdate();
            }
            else
            {
                PromptSecond();
            }
        }

        // The window offers the AVX1 build by itself on a CPU without AVX2: nothing to play without it, so its
        // second button is EXIT, not LATER.
        bool PromptExits
        {
            get { return updState == UpdState.Ask && Avx1Only && !Game.HasAvx2(); }
        }

        // The second button (and Escape, B): LATER, or EXIT (PromptExits).
        void PromptSecond()
        {
            if (PromptExits)
            {
                Close();
                return;
            }
            ClosePrompt();
        }

        // Debug (--snapshot with --notes-file): the "what's new" window.
        public void SnapshotNotes()
        {
            notesText = Updates.NotesFor(Updates.Current) ?? "";
            notesOpen = true;
            updatePrompt = false;
        }

        // Debug (--snapshot with --versions): the release list, or the notes of one of its rows.
        public void SnapshotReleases(int pick)
        {
            rels = Updates.All();
            updatePrompt = false;
            relOpen = rels != null;
            if (relOpen && pick >= 0 && pick < rels.Count)
            {
                RelPick(pick);
            }
        }

        // Debug (--snapshot --avx1-offer with --releases-file): what turning the AVX1 version on offers.
        public void SnapshotAvx1()
        {
            OfferAvx1(Updates.All());
        }

        // Debug (--snapshot with --latest): the update window in a given state.
        public void SnapshotUpdate(UpdState st, double p)
        {
            if (!updatePrompt)
            {
                return;
            }
            updState = st;
            updTotal = 34 << 20;
            updDone = (long)(updTotal * p);
            updProgress = p;
            updError = st == UpdState.Failed ? "The remote server returned an error: (404) Not Found." : null;
        }

        public bool SnapshotDrop; // --drop: the current row's list open

        public void Snapshot(string path, int t, int s, UiScreen scr, string ask = null)
        {
            IntPtr h = Handle;
            if (Updates.Override != null)
            {
                CheckForUpdate(); // the window is never shown here
            }
            snapshotting = true;
            tab = Math.Max(0, Math.Min(tabs.Length - 1, t));
            screen = scr;
            sel = s;
            instSel = s;
            LayoutRows();
            if (ask != null)
            {
                SnapshotAsk(ask);
            }
            if (SnapshotDrop && SelectedRow() != null && SelectedRow().Drop)
            {
                OpenDrop(SelectedRow());
            }
            using (var bmp = new Bitmap(ClientSize.Width, ClientSize.Height))
            {
                DrawToBitmap(bmp, new Rectangle(Point.Empty, ClientSize));
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        // Average time of one full repaint of each screen, in ms (debug: --bench=<file>).
        public void Bench(string path)
        {
            IntPtr h = Handle;
            snapshotting = true;
            var lines = new List<string>();
            using (var bmp = new Bitmap(ClientSize.Width, ClientSize.Height))
            {
                foreach (UiScreen scr in new[] { UiScreen.Main, UiScreen.Settings, UiScreen.Install })
                {
                    screen = scr;
                    tab = 0;
                    LayoutRows();
                    var clip = new Rectangle(Point.Empty, ClientSize);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        OnPaint(new PaintEventArgs(g, clip)); // warm-up: backdrops, caches
                    }
                    const int n = 40;
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < n; i++)
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            OnPaint(new PaintEventArgs(g, clip));
                        }
                    }
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.00} ms", scr, sw.Elapsed.TotalMilliseconds / n));
                }
            }
            File.WriteAllLines(path, lines);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x20000;      // WS_MINIMIZEBOX: minimize/restore from the taskbar
                return cp;
            }
        }

        const int GWL_STYLE = -16;
        const int WS_CAPTION = 0xC00000;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

        // Only a window with a caption gets the system's minimize and restore animations and its shadow.
        // It takes no room (WM_NCCALCSIZE, BindPages.cs). Not in CreateParams: from there WinForms would add
        // the caption's size to the window at every restore.
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SetWindowLong(Handle, GWL_STYLE, GetWindowLong(Handle, GWL_STYLE) | WS_CAPTION);
            // SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x1 | 0x2 | 0x4 | 0x10 | 0x20);
        }

        // The window is borderless and drawn by hand: its edges resize it (dragged here, not by the
        // system), keeping the canvas proportions.
        const int EdgeL = 1, EdgeR = 2, EdgeT = 4, EdgeB = 8, EdgeGrip = 6;
        int rsEdge;
        Point rsMouse;
        Rectangle rsBounds;

        int EdgeAt(Point p)
        {
            int e = 0;
            if (p.X < EdgeGrip) e |= EdgeL;
            else if (p.X >= ClientSize.Width - EdgeGrip) e |= EdgeR;
            if (p.Y < EdgeGrip) e |= EdgeT;
            else if (p.Y >= ClientSize.Height - EdgeGrip) e |= EdgeB;
            return e;
        }

        static Cursor EdgeCursor(int e)
        {
            if (e == (EdgeL | EdgeT) || e == (EdgeR | EdgeB)) return Cursors.SizeNWSE;
            if (e == (EdgeR | EdgeT) || e == (EdgeL | EdgeB)) return Cursors.SizeNESW;
            return (e & (EdgeL | EdgeR)) != 0 ? Cursors.SizeWE : Cursors.SizeNS;
        }

        void BeginResize(int edge)
        {
            // Dragging repaints only a stretched picture of the current frame.
            try
            {
                frozen = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
                using (Graphics fg = Graphics.FromImage(frozen))
                {
                    OnPaint(new PaintEventArgs(fg, new Rectangle(Point.Empty, ClientSize)));
                }
            }
            catch
            {
                frozen = null;
            }
            rsEdge = edge;
            rsMouse = Cursor.Position;
            rsBounds = Bounds;
            sizing = true;
            Capture = true;
        }

        void DoResize()
        {
            int dx = Cursor.Position.X - rsMouse.X, dy = Cursor.Position.Y - rsMouse.Y;
            int w;
            if ((rsEdge & EdgeL) != 0) w = rsBounds.Width - dx;
            else if ((rsEdge & EdgeR) != 0) w = rsBounds.Width + dx;
            else
            {
                int h0 = (rsEdge & EdgeT) != 0 ? rsBounds.Height - dy : rsBounds.Height + dy;
                w = (int)Math.Round(h0 * W / H);
            }
            Rectangle wa = Screen.FromRectangle(rsBounds).WorkingArea;
            w = Math.Max((int)(W * 0.5f), Math.Min(w, Math.Min(wa.Width, (int)(wa.Height * W / H))));
            int h = (int)Math.Round(w * H / W);
            int x = (rsEdge & EdgeL) != 0 ? rsBounds.Right - w : rsBounds.X;
            int y = (rsEdge & EdgeT) != 0 ? rsBounds.Bottom - h : rsBounds.Y;
            if (x != Left || y != Top || w != Width || h != Height)
            {
                Bounds = new Rectangle(x, y, w, h);
                Update(); // paint now: the stretched picture is cheap
            }
        }

        void EndResize()
        {
            rsEdge = 0;
            Capture = false;
            sizing = false;
            if (frozen != null)
            {
                frozen.Dispose();
                frozen = null;
            }
            RebuildScaled();
            DropBackdrops();
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnShown(EventArgs e)
        {
            try
            {
                int round = 2; // DWMWA_WINDOW_CORNER_PREFERENCE = DWMWCP_ROUND; Windows 10 just says no
                DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));
            }
            catch
            {
            }
            base.OnShown(e);
            ActiveControl = null;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!restarting && updatePrompt && updState == UpdState.Installing)
            {
                // Files are being replaced: closing now would leave a half-updated package.
                e.Cancel = true;
                return;
            }
            cancelInstall = true;
            cancelUpdate = true;
            S["tab"] = tab.ToString(CultureInfo.InvariantCulture);
            S.Save();
            base.OnFormClosing(e);
        }

        // ------------------------------------------------------------------
        // Resources

        static Bitmap Res(string name)
        {
            Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("AO2Launcher." + name);
            return st == null ? null : new Bitmap(st);
        }

        static FontFamily Family(params string[] names)
        {
            foreach (string n in names)
            {
                try
                {
                    return new FontFamily(n);
                }
                catch (ArgumentException)
                {
                }
            }
            return FontFamily.GenericSansSerif;
        }

        void LoadResources()
        {
            bgMainSrc = Res("bg.jpg");
            bgDimSrc = Res("bg_dim.jpg");
            logo = Res("logo.png");
            Stream ico = Assembly.GetExecutingAssembly().GetManifestResourceStream("AO2Launcher.app.ico");
            if (ico != null)
            {
                Icon = new Icon(ico);
            }

            // Plain Segoe UI; captions in letter-spaced semibold capitals, echoing the logo.
            famCaps = Family("Segoe UI Semibold", "Segoe UI", "Arial");
            famCond = famCaps;
            famReg = Family("Segoe UI", "Arial");
            famLcd = famReg;
            fLabel = new Font(famReg, 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            fValue = new Font(famCaps, 14f, FontStyle.Regular, GraphicsUnit.Pixel);
            fHead = new Font(famCaps, 23f, FontStyle.Regular, GraphicsUnit.Pixel);
            fHero = new Font(famCaps, 28f, FontStyle.Regular, GraphicsUnit.Pixel);
            fNav = new Font(famCaps, 14.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            fDesc = new Font(famReg, 14f, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font(famReg, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            fHint = new Font(famReg, 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            fPlay = new Font(famCaps, 25f, FontStyle.Regular, GraphicsUnit.Pixel);
            fInstall = new Font(famCaps, 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            fBtn = new Font(famCaps, 14f, FontStyle.Regular, GraphicsUnit.Pixel);
            fTab = new Font(famCaps, 14f, FontStyle.Regular, GraphicsUnit.Pixel);
            fTitle = new Font(famCaps, 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            fTitleSub = new Font(famReg, 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            fBack = new Font(famCaps, 11f, FontStyle.Regular, GraphicsUnit.Pixel);
            fSection = new Font(famCaps, 11f, FontStyle.Regular, GraphicsUnit.Pixel);
            fLcd = new Font(famReg, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
            fTiny = new Font(famReg, 12f, FontStyle.Regular, GraphicsUnit.Pixel);
            LoadSkin();
        }

        // ------------------------------------------------------------------
        // Rows

        static Row Toggle(string label, string key, string desc, string off = "OFF", string on = "ON")
        {
            return new Row { Kind = RowKind.Choice, Label = label, Key = key, Desc = desc, Values = new[] { "0", "1" }, Names = new[] { off, on } };
        }

        void BuildRows()
        {
            // Graphics
            var sizes = new List<string> { "1280x720", "1366x768", "1600x900", "1920x1080", "2560x1440", "3840x2160" };
            int maxW = Screen.AllScreens.Max(sc => sc.Bounds.Width);
            int maxH = Screen.AllScreens.Max(sc => sc.Bounds.Height);
            sizes = sizes.Where(sz =>
            {
                int w, h;
                Game.ParseSize(sz, out w, out h);
                return w <= maxW && h <= maxH;
            }).ToList();
            if (sizes.Count == 0)
            {
                sizes.Add("1280x720");
            }
            if (!sizes.Contains(S["window_size"]))
            {
                S["window_size"] = sizes.Contains("1920x1080") ? "1920x1080" : sizes[sizes.Count - 1];
            }

            var monValues = new List<string> { "0" };
            Screen[] screens = Screen.AllScreens;
            if (screens.Length > 1)
            {
                for (int i = 0; i < screens.Length; i++)
                {
                    monValues.Add((i + 1).ToString(CultureInfo.InvariantCulture));
                }
            }
            Func<int, string> monName = i => i == 0 ? L.T("PRIMARY")
                : string.Format("{0}: {1}×{2}{3}", i, screens[i - 1].Bounds.Width, screens[i - 1].Bounds.Height,
                    screens[i - 1].Primary ? L.T(" (primary)") : "");
            if (!monValues.Contains(S["monitor"]))
            {
                S["monitor"] = "0";
            }

            // The video devices: automatic (the game's pick, the fastest) or one of DXGI's list.
            List<VideoAdapters.Info> gpus = VideoAdapters.List();
            var gpuValues = new List<string> { "auto" };
            gpuValues.AddRange(gpus.Select(x => x.Name));
            if (!gpuValues.Contains(S["gpu"]))
            {
                S["gpu"] = "auto";
            }
            // On the button the name is shortened to fit ("GeForce RTX 4060"); the open list has the whole name.
            Func<int, string> gpuName = i => i == 0 ? L.T("AUTO (FASTEST)")
                : System.Text.RegularExpressions.Regex.Replace(gpus[i - 1].Name, @"\(TM\)|\(R\)|^NVIDIA\s+|\s+(Laptop GPU|Graphics)$", "").Trim();
            Func<int, string> gpuDropName = i => i == 0 ? L.T("AUTO (FASTEST)")
                : gpus[i - 1].Name + "   —   " + (gpus[i - 1].Vram >= 1073741824L
                    ? L.F("{0} GB", (gpus[i - 1].Vram / 1073741824.0).ToString("0.#", CultureInfo.InvariantCulture))
                    : L.F("{0} MB", (gpus[i - 1].Vram / 1048576).ToString(CultureInfo.InvariantCulture)));

            var graphics = new List<Row>
            {
                new Row
                {
                    Kind = RowKind.Choice, Label = "Language", Key = "language",
                    Values = new[] { "auto", "en", "ru", "pt", "fr", "de", "es", "it" },
                    Names = new[] { "AUTO", "ENGLISH", "РУССКИЙ", "PORTUGUÊS (BR)", "FRANÇAIS", "DEUTSCH", "ESPAÑOL", "ITALIANO" },
                    Desc = "Language of the game (text and voices) and of this launcher. Auto follows the language of Windows. " +
                           "Russian and Brazilian Portuguese are text only, with English voices. In co-op both players need the " +
                           "same voices: English, Russian and Portuguese play together, the other languages only with the same language.",
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Display mode", Key = "fullscreen",
                    Values = new[] { "1", "0" }, Names = new[] { "FULLSCREEN", "WINDOWED" },
                    Desc = "Fullscreen is a borderless window covering the monitor; the desktop mode is not switched. " +
                           "A 16:9 picture is letterboxed with black bars."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Window size", Key = "window_size",
                    Values = sizes.ToArray(), Names = sizes.Select(sz => sz.Replace("x", "×")).ToArray(),
                    Enabled = () => !S.Bool("fullscreen"),
                    Desc = "Window size in screen pixels (windowed mode only). " +
                           "The game shrinks a window that does not fit the monitor's work area."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Monitor", Key = "monitor",
                    Values = monValues.ToArray(), Name = monName,
                    Enabled = () => monValues.Count > 1,
                    Desc = "The monitor the game opens on."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Video device", Key = "gpu", Drop = true,
                    Values = gpuValues.ToArray(), Name = gpuName, DropName = gpuDropName,
                    Enabled = () => gpuValues.Count > 2,
                    Desc = "The video device the game renders on. Auto takes the fastest one: the graphics card, not the one " +
                           "built into the processor. Pick the built-in one to save power on a laptop, or a card by hand when " +
                           "the game picks the wrong one. Applies from the next start of the game."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Aspect ratio", Key = "aspect_ratio",
                    Values = new[] { "auto", "5:4", "4:3", "3:2", "16:10", "16:9", "2:1", "21:9", "32:9" },
                    Names = new[] { "AUTO", "5:4", "4:3", "3:2", "16:10", "16:9", "2:1", "21:9", "32:9" },
                    Desc = "Shape of the picture. Auto follows the window (the monitor in fullscreen), " +
                           "with no black bars. 16:9 is what the console had."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Render resolution", Key = "render_scale",
                    Values = new[] { "1", "1.25", "1.5", "2", "2.5", "3", "4" },
                    Names = new[] { "1280×720  (1×)", "1600×900  (1.25×)", "1920×1080  (1.5×)", "2560×1440  (2×)",
                                    "3200×1800  (2.5×)", "3840×2160  (3×)", "5120×2880  (4×)" },
                    Desc = "Internal resolution the game is rendered at (the console original is 720p). " +
                           "1.5× is exactly Full HD, pixel for pixel on a 1920×1080 monitor; 2× is sharper and smoother but heavier. " +
                           "Use 1× on a weak graphics card; 3× and 4× are for powerful ones."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "FPS limit", Key = "fps",
                    Values = new[] { "30", "60", "75", "90", "120", "144", "165", "240" },
                    Names = new[] { "30", "60", "75", "90", "120", "144", "165", "240" },
                    Desc = "Maximum frame rate; the speed of the game itself does not depend on it. " +
                           "60 is the most tested option; above ~150 FPS the processor is usually the limit."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "FPS counter", Key = "fps_overlay",
                    Values = new[] { "0", "1", "2" }, Names = new[] { "OFF", "FPS", "DETAILED" },
                    Desc = "Frame rate in the corner of the screen. Detailed adds frame time, graphics card load and temperature, " +
                           "processor load, video and system memory. F2 switches it in the game."
                },
                Toggle("Vertical sync", "vsync",
                    "Frames wait for the monitor's refresh: no tearing, but the frame rate stays at or below the refresh rate " +
                    "and the input lag grows a little."),
                Toggle("Anisotropic filtering", "aniso", "Sharper textures at oblique angles (16×). Almost no performance cost.",
                    "OFF", "16×"),
                new Row
                {
                    Kind = RowKind.Choice, Label = "Anti-aliasing", Key = "aa",
                    Values = new[] { "off", "fxaa", "smaa" }, Names = new[] { "OFF", "FXAA", "SMAA" },
                    Desc = "Smooths jagged edges. FXAA is the fastest and slightly soft; SMAA is sharper. " +
                           "On top of the render resolution."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Ambient occlusion", Key = "ao",
                    Values = new[] { "off", "ssao", "hbao", "gtao" }, Names = new[] { "OFF", "SSAO", "HBAO", "GTAO" },
                    Desc = "Soft contact shadows in corners and where objects meet. SSAO is the lightest, HBAO is more defined, " +
                           "GTAO is the most accurate and the heaviest."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Motion blur", Key = "motion_blur",
                    Values = new[] { "0", "1", "2" }, Names = new[] { "OFF", "LOW", "HIGH" },
                    Desc = "Blur from camera movement that looks the same at any frame rate. Your character, close to the camera, stays sharp."
                },
                Toggle("Depth of field", "dof",
                    "Objects far behind the point you aim at go out of focus; the focus follows the crosshair."),
                new Row
                {
                    Kind = RowKind.Choice, Label = "Shadow resolution", Key = "shadow_res",
                    Values = new[] { "0", "1024", "2048", "4096" }, Names = new[] { "AUTO", "1024", "2048", "4096" },
                    Desc = "Sharpness of shadow edges. Auto follows the render resolution (the console had 768). " +
                           "4096 needs about 150 MB more video memory."
                },
                new Row
                {
                    Kind = RowKind.Slider, Label = "Field of view", Key = "fov", Min = 40, Max = 130, Step = 1,
                    Format = v => v.ToString("0", CultureInfo.InvariantCulture) + "°",
                    Desc = "Field of view on foot. The game's default is 70°."
                },
                new Row
                {
                    Kind = RowKind.Slider, Label = "Aiming zoom", Key = "fov_aim", Min = 0, Max = 1, Step = 0.05,
                    Format = v => v.ToString("0.00", CultureInfo.InvariantCulture),
                    Desc = "How much aiming zooms in: 1 is the game's default, 0 is no zoom. Does not affect the sniper scope."
                },
                new Row
                {
                    Kind = RowKind.Slider, Label = "Camera shake", Key = "camera_shake", Min = 0, Max = 1, Step = 0.05,
                    Format = v => v.ToString("0.00", CultureInfo.InvariantCulture),
                    Desc = "Camera shake strength: 1 is the game's default, 0 turns it off. Bullet spread is unchanged."
                },
            };

            // Controls
            Func<double, string> times = v => v.ToString("0.00", CultureInfo.InvariantCulture);
            var controls = new List<Row>
            {
                Toggle("Mouse aiming", "mouse_aim",
                    "The mouse turns the camera directly, as in PC shooters. When off, the mouse emulates the gamepad's right stick."),
                new Row
                {
                    Kind = RowKind.Slider, Label = "Mouse sensitivity", Key = "mouse_sens", Min = 0.25, Max = 8, Step = 0.25,
                    Format = times, Enabled = () => S.Bool("mouse_aim"),
                    Desc = "How fast the mouse turns the camera. 1.0 is 0.022° per mouse count (as in Source/Quake); the default is 2.0."
                },
                new Row
                {
                    Kind = RowKind.Slider, Label = "Sensitivity when aiming", Key = "mouse_zoom", Min = 0.25, Max = 2, Step = 0.05,
                    Format = times, Enabled = () => S.Bool("mouse_aim"),
                    Desc = "Sensitivity multiplier while aiming (right button, scopes). Zoom is already compensated, so 1.0 feels the same as hip fire."
                },
                Toggle("Invert Y axis", "invert_y", "Moving the mouse up looks down (applied on top of the game's own invert option)."),
                Toggle("Aim assist", "aim_assist",
                    "While aiming, the camera starts on the nearest target and shots are pulled onto targets near the crosshair. " +
                    "In co-op each player keeps their own setting."),
                Toggle("Toggle aim", "toggle_aim",
                    "One press of aim (right mouse button, LT) starts aiming, the next press ends it, instead of holding the button. " +
                    "On foot, on turrets and at a vehicle's gun; not at the wheel."),
                new Row
                {
                    Kind = RowKind.Slider, Label = "Mouse in vehicles and turrets", Key = "stick_sens", Min = 0.25, Max = 3, Step = 0.05,
                    Format = times,
                    Desc = "Where the camera cannot be turned directly (turrets, vehicles, menus) the mouse acts as the right stick; this is its sensitivity."
                },
                new Row
                {
                    Kind = RowKind.Info,
                    Text = () => L.T("Keys and mouse buttons: the Keyboard tab. Gamepad buttons and sticks: the Gamepad tab. " +
                                     "Two players on one PC: the Split-Screen tab.")
                },
            };

            // Network
            var online = new List<Row>
            {
                new Row
                {
                    Kind = RowKind.Choice, Label = "Name online", Key = "name_source",
                    Values = new[] { "steam", "own" }, Names = new[] { "STEAM", "OWN" },
                    Desc = "STEAM: in the game and online you go by your Steam name. OWN: by the Player name below. " +
                           "Without Steam running the Player name is used either way."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "Network", Key = "net_mode",
                    Values = new[] { "steam", "openportroid", "lan" }, Names = new[] { "LAN + STEAM", "OPENPORTROID", "LAN" },
                    Desc = "LAN + Steam: the local network or a VPN (Radmin VPN, ZeroTier...), and Steam friends and lobbies " +
                           "while Steam runs. OpenPortroid: play co-op online through the OpenPortroid server " +
                           "(openportroid.com), no VPN, Steam or open ports. LAN: the local network or a VPN only. " +
                           "Both players need the same choice."
                },
                new Row
                {
                    Kind = RowKind.Text, Label = "Player name", Key = "gamertag", MaxLen = 15,
                    Placeholder = () => Nicks.FallbackName(S),
                    Desc = "The name your partner sees (up to 15 characters). Leave empty for a generated name. On the OpenPortroid " +
                           "server only Latin letters, digits, _ and -, and it is yours alone: the first to take it keeps it " +
                           "(it is freed after 180 days unused), and friends find you by it."
                },
                new Row
                {
                    Kind = RowKind.Info,
                    Visible = () => S["net_mode"] == "openportroid",
                    Text = NickStateText
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Player key", ButtonText = () => "COPY",
                    Visible = () => S["net_mode"] == "openportroid",
                    Click = () =>
                    {
                        try
                        {
                            Clipboard.SetText(Nicks.Key(S));
                            ShowToast(L.T("Key copied. Keep it secret: it owns your name"), false);
                        }
                        catch
                        {
                            ShowToast(L.T("Could not copy the key"), true);
                        }
                    },
                    Desc = "The key is your account on the OpenPortroid server, without a password: whoever has it owns your name. " +
                           "Copy it to move your name to another PC or to keep it safe. Do not give it to anyone."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Load a key", ButtonText = () => "PASTE",
                    Visible = () => S["net_mode"] == "openportroid",
                    Click = () =>
                    {
                        string k = "";
                        try
                        {
                            k = (Clipboard.GetText() ?? "").Trim().ToLowerInvariant();
                        }
                        catch
                        {
                        }
                        if (!Nicks.ValidKey(k))
                        {
                            ShowToast(L.T("The clipboard has no key (32 characters 0-9, a-f)"), true);
                            return;
                        }
                        if (k == Nicks.Key(S))
                        {
                            ShowToast(L.T("This key is already in use"), false);
                            return;
                        }
                        S["op_key"] = k;
                        S.Save();
                        Nicks.Recheck();
                        Invalidate();
                        ShowToast(L.T("Key loaded: your name is now the one claimed with it"), false);
                    },
                    Desc = "Takes a key copied on another PC from the clipboard: your name comes with it. " +
                           "The current key is replaced - copy it first if its name matters."
                },
                new Row
                {
                    Kind = RowKind.Text, Label = "Host IP", Key = "host_ip", MaxLen = 64,
                    Visible = () => S["net_mode"] != "openportroid",
                    Placeholder = () => L.T("auto"),
                    Desc = "Leave empty: the host is found automatically on the local network or Radmin VPN. " +
                           "Enter an address only if the host is not found, for example over the internet."
                },
                new Row
                {
                    Kind = RowKind.Slider, Label = "Input delay margin", Key = "input_margin", Min = 0, Max = 100, Step = 4,
                    Format = v => ((int)v).ToString(CultureInfo.InvariantCulture) + L.T(" ms"),
                    Desc = "Added to the network delay. 0 is the minimum. If the game stutters waiting for the partner on an unstable " +
                           "connection, set 16-50. Must be the same for both players."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Windows Firewall", ButtonText = () => "ALLOW",
                    Click = Firewall,
                    Desc = "Allow incoming connections to the game on every network type (Windows treats Radmin as public). " +
                           "Needs administrator rights: Windows will ask to confirm. Done once on both PCs."
                },
                Toggle("Co-op log", "coop_debug",
                    "Writes logs/net/coop_debug.log to the game folder to help investigate desyncs. Costs a little performance."),
                new Row
                {
                    Kind = RowKind.Info,
                    Visible = () => S["net_mode"] != "openportroid",
                    Text = () => L.T("The role is chosen automatically: on Play the launcher looks for a host on the local network. If one is " +
                                     "found you join it, otherwise you become the host. The second player presses Play a few seconds after " +
                                     "the first player's game has started. Then both, in the game: Campaign Mode → Search Co-op Game.")
                },
            };

            // Extras
            var extras = new List<Row>
            {
                Toggle("God mode (cheat)", "god_mode", "The player takes no damage. Has no effect in online co-op."),
                new Row
                {
                    Kind = RowKind.Choice, Label = "Unlock All (cheat)", Key = "unlock_all",
                    Values = new[] { "0", "1" }, Names = new[] { "OFF", "ON" },
                    ConfirmOn = v => v != "1" ? null : new Confirm
                    {
                        Title = "UNLOCK ALL",
                        Text = L.T("The game will unlock the Professional difficulty and " +
                                   "give 9,999,999 money in the current profile. This is saved in the profile and stays after " +
                                   "the cheat is turned off. Turn it on?"),
                        Ok = "TURN ON",
                    },
                    Desc = "Unlocks every difficulty and gives 9,999,999 money " +
                           "(kept at the maximum while on). Saved in the current profile. Has no effect in online co-op."
                },
                Toggle("Close the launcher", "close_on_launch", "Close this window once the game has started.", "NO", "YES"),
                new Row
                {
                    Kind = RowKind.Text, Label = "Extra arguments", Key = "extra_args", MaxLen = 1000,
                    Placeholder = () => "--flag=value ...",
                    Desc = "Extra command-line arguments appended to the game's launch (for advanced users)."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Report a problem", ButtonText = () => "REPORT",
                    Click = () => ProblemReport.Open(this, gameExe, "aot1", Updates.Current),
                    Desc = "Send a problem report with recent logs and optional crash dumps."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Game folder", ButtonText = () => "OPEN",
                    Click = () =>
                    {
                        if (gameExe != null)
                        {
                            Game.OpenFolder(Path.GetDirectoryName(gameExe));
                        }
                        else
                        {
                            ShowToast(L.T("Game not found"), true);
                        }
                    },
                    Desc = "Open the game folder in Explorer (logs, settings, shader cache)."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Saves", ButtonText = () => "OPEN",
                    Click = () =>
                    {
                        string dir = Profiles.Root(S["profile"]);
                        if (Directory.Exists(dir))
                        {
                            Game.OpenFolder(dir);
                        }
                        else
                        {
                            ShowToast(L.F("No saves yet: {0}", dir), true);
                        }
                    },
                    Desc = "Opens the current profile's save folder (for the main profile: Documents\\armyoftworecomp_tu2)."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Game files and DLC", ButtonText = () => "INSTALL",
                    Click = () => SetScreen(UiScreen.Install),
                    Desc = "Install the game from your own disc image and Title Update 2, or add downloadable content (DLC)."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Uninstall the game", ButtonText = () => "UNINSTALL",
                    Click = Uninstall, Enabled = () => anyInstalled,
                    Desc = "Delete the installed game files (the assets folder). Saves are kept unless you choose otherwise."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Desktop shortcut", ButtonText = () => "CREATE",
                    Click = () =>
                    {
                        bool ok = Installer.CreateDesktopShortcut();
                        ShowToast(L.T(ok ? "Shortcut created on the desktop" : "Could not create the shortcut"), !ok);
                    },
                    Desc = "Create an \"Army of Two\" shortcut on the desktop that starts this launcher."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Game path", ButtonText = () => "CHANGE",
                    Click = () => BrowseGame(),
                    Desc = "Locate armyoftworecomp.exe manually if the launcher is not in the game folder."
                },
                new Row
                {
                    Kind = RowKind.Button, Label = "Launcher settings", ButtonText = () => "RESET",
                    Click = () =>
                    {
                        S.Reset();
                        S.Save();
                        LanguageChanged();
                        foreach (Row r in AllRows().Where(r => r.Box != null))
                        {
                            r.Box.Text = S[r.Key];
                        }
                        LayoutRows();
                        ShowToast(L.T("Settings reset to defaults"), false);
                    },
                    Desc = "Return every launcher setting to its default. Game files are not changed."
                },
                new Row
                {
                    Kind = RowKind.Choice, Label = "AVX1 version", Key = "avx1",
                    Values = new[] { "0", "1" },
                    Name = i => L.T(i == 1 || !Game.HasAvx2() ? "ON" : "OFF"),
                    Enabled = () => Game.HasAvx2(),
                    Changed = () =>
                    {
                        PickLatest();
                        if (S.Bool("avx1"))
                        {
                            OfferAvx1();
                        }
                    },
                    Desc = "A build of the game for processors without AVX2 (about 25 MB to download), slightly slower. " +
                           "Always on if your processor lacks AVX2. Turn it on to play co-op with someone whose processor lacks AVX2: " +
                           "both players need the same version and the same build."
                },
            };

            tabs = new[] { graphics, controls, KeyboardRows(), PadRows(), SplitRows(), online, extras, ProfileRows(), AchievementRows() };

            foreach (Row r in AllRows().Where(r => r.Kind == RowKind.Text))
            {
                Row row = r;
                var tb = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    BackColor = TextBoxBack,
                    ForeColor = TextLight,
                    Font = new Font(famReg, 15f * scale, FontStyle.Regular, GraphicsUnit.Pixel),
                    MaxLength = row.MaxLen,
                    Text = S[row.Key],
                    Visible = false,
                };
                tb.TextChanged += (s, e) => { S[row.Key] = tb.Text; };
                tb.Leave += (s, e) =>
                {
                    S.Save();
                    Invalidate();
                };
                tb.GotFocus += (s, e) =>
                {
                    int i = VisibleRows().IndexOf(row);
                    if (i >= 0)
                    {
                        sel = i;
                    }
                    Invalidate();
                };
                tb.HandleCreated += (s, e) => SetCueBanner(row);
                row.Box = tb;
                Controls.Add(tb);
            }
        }

        // The grey hint text of an empty text box.
        void SetCueBanner(Row row)
        {
            if (row.Placeholder != null && row.Box != null && row.Box.IsHandleCreated)
            {
                SendMessage(row.Box.Handle, 0x1501 /* EM_SETCUEBANNER */, (IntPtr)1, row.Placeholder());
            }
        }

        // The launcher's text follows the language setting at once.
        void LanguageChanged()
        {
            L.Set(S["language"]);
            RefreshAchievements();
            foreach (Row r in AllRows().Where(r => r.Box != null))
            {
                SetCueBanner(r);
            }
        }

        static string Shorten(string s, int n)
        {
            return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        }

        IEnumerable<Row> AllRows()
        {
            return tabs.SelectMany(t => t);
        }

        List<Row> VisibleRows()
        {
            return tabs[tab].Where(r => r.Visible()).ToList();
        }

        int FirstSelectable()
        {
            List<Row> rows = VisibleRows();
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Selectable && rows[i].Enabled())
                {
                    return i;
                }
            }
            return 0;
        }

        Rectangle ToDevice(RectangleF r)
        {
            return Rectangle.Round(new RectangleF(r.X * scale, r.Y * scale, r.Width * scale, r.Height * scale));
        }

        float ValueX
        {
            get { return ColX + ColW - 18 - ValueW; }
        }

        // Row positions for the current tab and the text boxes over them. A tab longer than the panel
        // scrolls; followSel keeps the current row in view.
        void LayoutRows(bool followSel = true)
        {
            List<Row> rows = VisibleRows();
            if (sel >= rows.Count || !rows[sel].Selectable)
            {
                sel = FirstSelectable();
            }
            float content = 0, selTop = 0, selH = 0;
            using (Graphics g = CreateGraphics())
            {
                g.ScaleTransform(scale, scale);
                for (int i = 0; i < rows.Count; i++)
                {
                    Row r = rows[i];
                    if (r.Kind == RowKind.Info)
                    {
                        SizeF sz = g.MeasureString(r.Text(), fSmall, (int)(ColW - 36 - (r.Count != null ? InfoCountW : 0)));
                        r.H = sz.Height + 16 + (r.Frac != null ? InfoBarH : 0);
                    }
                    else
                    {
                        r.H = RowH;
                    }
                    if (i == sel)
                    {
                        selTop = content;
                        selH = r.H;
                    }
                    content += r.H;
                }
            }
            // A last info row that does not fit is cut rather than scrolled to.
            if (rows.Count > 0 && rows[rows.Count - 1].Kind == RowKind.Info && content - rows[rows.Count - 1].H <= RowsView)
            {
                Row last = rows[rows.Count - 1];
                last.H = Math.Max(0, Math.Min(last.H, RowsView - (content - last.H)));
                content = Math.Min(content, RowsView);
            }
            // Scrolled by whole rows, so the top row is never cut.
            Func<float, float> rowsUp = v => (float)Math.Ceiling(v / RowH - 0.01) * RowH;
            maxScroll = Math.Max(0, rowsUp(content - RowsView));
            if (followSel && selH > 0)
            {
                if (selTop < scroll)
                {
                    scroll = selTop;
                }
                else if (selTop + selH > scroll + RowsView)
                {
                    scroll = rowsUp(selTop + selH - RowsView);
                }
            }
            scroll = Math.Max(0, Math.Min(maxScroll, scroll));
            float y = RowsTop - scroll;
            foreach (Row r in rows)
            {
                r.Y = y;
                y += r.H;
            }
            var visible = new HashSet<Row>(rows.Where(RowShown));
            foreach (Row r in AllRows().Where(r => r.Box != null))
            {
                // Real controls are drawn over everything: hidden under a question or an open list.
                bool show = screen == UiScreen.Settings && visible.Contains(r) && confirm == null && dropRow == null;
                if (!r.Box.Focused && r.Box.Text != S[r.Key])
                {
                    // Two pages show the player's name.
                    r.Box.Text = S[r.Key];
                }
                if (show)
                {
                    float boxH = 22;
                    r.Box.Bounds = ToDevice(new RectangleF(ValueX + 6, r.Y + (RowH - boxH) / 2 + 1, ValueW - 12, boxH));
                    r.Box.Enabled = r.Enabled();
                }
                if (r.Box.Visible != show)
                {
                    if (!show && r.Box.Focused)
                    {
                        ActiveControl = null;
                    }
                    r.Box.Visible = show;
                }
            }
            Invalidate();
        }

        // ------------------------------------------------------------------
        // Actions

        void SetScreen(UiScreen s)
        {
            ActiveControl = null;
            FinishCapture(null);
            dropRow = null;
            scroll = 0;
            screen = s;
            hover = null;
            if (s == UiScreen.Settings)
            {
                sel = FirstSelectable();
            }
            else if (s == UiScreen.Install)
            {
                RefreshInstalled();
                instError = null;
                instSel = !gameOk && srcGame == null ? 0 : !updateOk && srcUpdate == null ? 1 : 2;
            }
            else
            {
                mainSel = 0;
            }
            LayoutRows();
        }

        void SetTab(int t)
        {
            t = (t + tabs.Length) % tabs.Length;
            if (t == tab)
            {
                return;
            }
            ActiveControl = null;
            FinishCapture(null);
            dropRow = null;
            tab = t;
            sel = FirstSelectable();
            scroll = 0;
            LayoutRows();
        }

        void MoveSel(int dir)
        {
            List<Row> rows = VisibleRows();
            int i = sel;
            for (int n = 0; n < rows.Count; n++)
            {
                i = (i + dir + rows.Count) % rows.Count;
                if (rows[i].Selectable && rows[i].Enabled())
                {
                    sel = i;
                    break;
                }
            }
            ActiveControl = null;
            FinishCapture(null);
            LayoutRows();
        }

        void Change(Row r, int dir)
        {
            if (r == null || !r.Enabled())
            {
                return;
            }
            switch (r.Kind)
            {
                case RowKind.Choice:
                {
                    if (r.Drop && dir == 0)
                    {
                        OpenDrop(r);
                        return;
                    }
                    int i = Array.IndexOf(r.Values, S[r.Key]);
                    i = i < 0 ? 0 : (i + (dir == 0 ? 1 : dir) + r.Values.Length) % r.Values.Length;
                    if (!SetChoice(r, r.Values[i]))
                    {
                        return;
                    }
                    break;
                }
                case RowKind.Slider:
                {
                    if (dir == 0)
                    {
                        return;
                    }
                    SetSlider(r, S.Double(r.Key) + dir * r.Step);
                    break;
                }
                case RowKind.Button:
                    if (dir == 0)
                    {
                        r.Click();
                    }
                    return;
                case RowKind.Text:
                    if (dir == 0 && r.Box != null)
                    {
                        r.Box.Focus();
                        r.Box.SelectAll();
                    }
                    return;
                case RowKind.Bind:
                    if (capturing == r)
                    {
                        FinishCapture(null);
                        return;
                    }
                    if (dir == 0 || (!r.Pad && dir > 0))
                    {
                        StartCapture(r, dir > 0);
                        return;
                    }
                    if (!r.Pad)
                    {
                        return;
                    }
                    int k = Array.IndexOf(r.Values, S[r.Key]);
                    k = k < 0 ? 0 : (k + dir + r.Values.Length) % r.Values.Length;
                    S[r.Key] = r.Values[k];
                    break;
                default:
                    return;
            }
            S.Save();
            LayoutRows();
        }

        void SetSlider(Row r, double v)
        {
            v = Math.Round(v / r.Step) * r.Step;
            v = Math.Max(r.Min, Math.Min(r.Max, v));
            S[r.Key] = v.ToString("0.###", CultureInfo.InvariantCulture);
            Invalidate();
        }

        void ShowToast(string text, bool bad)
        {
            toast = text;
            toastBad = bad;
            toastUntil = DateTime.UtcNow.AddSeconds(bad ? 6 : 3.5);
            Invalidate();
        }

        bool BrowseGame()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = L.T("Where is armyoftworecomp.exe?");
                dlg.Filter = "Army of Two (armyoftworecomp.exe)|armyoftworecomp.exe|" + L.T("Programs") + " (*.exe)|*.exe";
                if (gameExe != null)
                {
                    dlg.InitialDirectory = Path.GetDirectoryName(gameExe);
                }
                if (dlg.ShowDialog(this) != DialogResult.OK)
                {
                    return false;
                }
                gameExe = dlg.FileName;
                S["game_path"] = gameExe;
                S.Save();
                RefreshInstalled();
                Invalidate();
                return true;
            }
        }

        void Firewall()
        {
            if (gameExe == null)
            {
                ShowToast(L.T("Set the game path first"), true);
                return;
            }
            if (Game.AllowThroughFirewall(gameExe))
            {
                ShowToast(L.T("Done: incoming connections to the game are allowed"), false);
            }
            else
            {
                ShowToast(L.T("Failed: the administrator prompt must be confirmed"), true);
            }
        }

        // The player name's state on the OpenPortroid server, under the name on the Network page.
        string NickStateText()
        {
            string name = Nicks.Name(S);
            string st = Nicks.State(name, Nicks.Key(S), () =>
            {
                try
                {
                    BeginInvoke((Action)Invalidate);
                }
                catch (InvalidOperationException)
                {
                }
            });
            switch (st)
            {
                case "yours":
                    return L.F("The name {0} is yours.", name);
                case "free":
                    return L.F("The name {0} is free: it becomes yours when you press Play.", name);
                case "taken":
                    return L.F("The name {0} is taken by another player: choose another.", name);
                case "invalid":
                    return L.T("Only Latin letters, digits, _ and - (up to 15).");
                case "checking":
                    return L.F("Checking the name {0}…", name);
                default:
                    return L.T("The OpenPortroid server does not answer: the name could not be checked.");
            }
        }

        // Play: look for a host on the network (off the UI thread), then start
        // the game as a partner if one answered, otherwise as the host. On the
        // OpenPortroid server: claim the player's name, then start.
        void Play()
        {
            if (searching)
            {
                return;
            }
            if (gameExe == null || !File.Exists(gameExe))
            {
                gameExe = Game.Find(S);
                if (gameExe == null && !BrowseGame())
                {
                    return;
                }
            }
            RefreshInstalled();
            if (!Installed)
            {
                SetScreen(UiScreen.Install);
                return;
            }
            if (Game.IsRunning())
            {
                ShowToast(L.T("The game is already running"), true);
                return;
            }
            if (Avx1Missing)
            {
                OfferAvx1();
                return;
            }
            if (S["net_mode"] == "openportroid")
            {
                // Both games are the server's clients, nobody to look for. The name is claimed first (a name
                // another player owns would show as a guest's in the lobby).
                string name = Nicks.Name(S), key = Nicks.Key(S);
                bool automaticName = Nicks.ConfiguredName(S).Length == 0;
                searching = true;
                searchLabel = "CHECKING THE NAME…";
                Invalidate();
                var ct = new System.Threading.Thread(() =>
                {
                    string r = Nicks.Ask("claim", name, key);
                    for (int attempt = 1; automaticName && r == "taken" && attempt < 3; ++attempt)
                    {
                        name = Nicks.GenerateName();
                        r = Nicks.Ask("claim", name, key);
                    }
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            Nicks.Recheck();
                            if (r == "taken" || r == "invalid")
                            {
                                searching = false;
                                ShowToast(r == "taken" ? L.F("The name {0} is taken: choose another in Settings → Network", name)
                                                       : L.T("Only Latin letters, digits, _ and - (up to 15)."), true);
                                Invalidate();
                                return;
                            }
                            // Claimed, or the server is not answering (the game tries it anyway).
                            if (automaticName)
                            {
                                S["generated_gamertag"] = name;
                            }
                            StartGame(null);
                        }));
                    }
                    catch (InvalidOperationException)
                    {
                        // The form was closed meanwhile.
                    }
                });
                ct.IsBackground = true;
                ct.Start();
                return;
            }
            searching = true;
            searchLabel = "LOOKING FOR A HOST…";
            Invalidate();
            string manual = S["host_ip"].Trim();
            var th = new System.Threading.Thread(() =>
            {
                string host = null;
                try
                {
                    host = Discovery.FindHost(manual, 1200);
                }
                catch
                {
                }
                try
                {
                    BeginInvoke(new Action(() => StartGame(host)));
                }
                catch (InvalidOperationException)
                {
                    // The form was closed meanwhile.
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        void StartGame(string host)
        {
            if (IsDisposed || Disposing)
            {
                return;
            }
            searching = false;
            S["tab"] = tab.ToString(CultureInfo.InvariantCulture);
            S.Save();
            try
            {
                System.Diagnostics.Process game = Game.Start(gameExe, S, host);
                if (game != null)
                {
                    CrashMonitor.Track(game, gameExe, Updates.Current, S["language"]);
                    Playtime.Track(game.Id, S["profile"]);
                }
            }
            catch (Exception ex)
            {
                ShowToast(L.F("Could not start the game: {0}", ex.Message), true);
                return;
            }
            ShowToast(host != null ? L.F("Host found: {0} - joining", host) : L.T("No host found - hosting a game"), false);
            if (S.Bool("close_on_launch"))
            {
                Close();
            }
        }

        // ------------------------------------------------------------------
        // Input

        void ActivateMain(int i)
        {
            if (i == 0)
            {
                Play();
            }
            else if (i == 1)
            {
                SetScreen(UiScreen.Settings);
            }
            else if (i == 2)
            {
                Close();
            }
        }

        // The main screen's items: PLAY, SETTINGS, EXIT.
        void MainMove(int dir)
        {
            mainSel = (mainSel + dir + 3) % 3;
            Invalidate();
        }

        void UsePad(bool pad)
        {
            if (padInput != pad)
            {
                padInput = pad;
                Invalidate();
            }
        }

        void OnPad(int b)
        {
            UsePad(true);
            if (confirm != null)
            {
                ConfirmPad(b);
                return;
            }
            if (NotesShown)
            {
                switch (b)
                {
                    case Gamepad.DpadUp: ScrollNotes(-2); break;
                    case Gamepad.DpadDown: ScrollNotes(2); break;
                    case Gamepad.A:
                    case Gamepad.B:
                    case Gamepad.Start:
                        CloseNotes();
                        break;
                }
                return;
            }
            if (RelShown)
            {
                RelPad(b);
                return;
            }
            if (PromptShown)
            {
                switch (b)
                {
                    case Gamepad.DpadLeft:
                    case Gamepad.DpadRight:
                        promptSel = 1 - promptSel;
                        Invalidate();
                        break;
                    case Gamepad.A:
                    case Gamepad.Start:
                        PromptActivate();
                        break;
                    case Gamepad.B:
                        PromptSecond();
                        break;
                }
                return;
            }
            if (capturing != null)
            {
                return; // OnPadRaw
            }
            if (screen == UiScreen.Settings && dropRow != null)
            {
                DropPad(b);
                return;
            }
            if (RevealFocus(b == Gamepad.A || b == Gamepad.Start))
            {
                return;
            }
            if (screen == UiScreen.Main)
            {
                switch (b)
                {
                    case Gamepad.DpadUp:
                    case Gamepad.DpadLeft:
                        MainMove(-1);
                        break;
                    case Gamepad.DpadDown:
                    case Gamepad.DpadRight:
                        MainMove(1);
                        break;
                    case Gamepad.A:
                    case Gamepad.Start:
                        ActivateMain(mainSel);
                        break;
                    case Gamepad.B:
                        Close();
                        break;
                }
                return;
            }
            if (screen == UiScreen.Install)
            {
                InstallPad(b);
                return;
            }
            Row cur = SelectedRow();
            switch (b)
            {
                case Gamepad.DpadUp: MoveSel(-1); break;
                case Gamepad.DpadDown: MoveSel(1); break;
                case Gamepad.DpadLeft: Change(cur, -1); break;
                case Gamepad.DpadRight: Change(cur, 1); break;
                case Gamepad.LB: SetTab(tab - 1); break;
                case Gamepad.RB: SetTab(tab + 1); break;
                case Gamepad.B: SetScreen(UiScreen.Main); break;
                case Gamepad.A: Change(cur, 0); break;
            }
        }

        Row SelectedRow()
        {
            List<Row> rows = VisibleRows();
            return sel >= 0 && sel < rows.Count ? rows[sel] : null;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            UsePad(false);
            if (confirm != null)
            {
                return ConfirmKey(keyData);
            }
            if (NotesShown)
            {
                return NotesKey(keyData);
            }
            if (RelShown)
            {
                return RelKey(keyData);
            }
            if (PromptShown)
            {
                switch (keyData)
                {
                    case Keys.Left:
                    case Keys.Right:
                    case Keys.Tab:
                    case Keys.Shift | Keys.Tab:
                        promptSel = 1 - promptSel;
                        Invalidate();
                        return true;
                    case Keys.Enter:
                    case Keys.Space:
                        PromptActivate();
                        return true;
                    case Keys.Escape:
                        PromptSecond();
                        return true;
                }
                return true;
            }
            if (screen == UiScreen.Settings && capturing != null)
            {
                return CaptureKey(ref msg, keyData);
            }
            if (screen == UiScreen.Settings && dropRow != null)
            {
                return DropKey(keyData);
            }
            if (!(ActiveControl is TextBox) && RevealFocus(keyData == Keys.Enter || keyData == Keys.Space))
            {
                return true;
            }
            if (screen == UiScreen.Main)
            {
                switch (keyData)
                {
                    case Keys.Up:
                    case Keys.Left:
                    case Keys.Shift | Keys.Tab:
                        MainMove(-1);
                        return true;
                    case Keys.Down:
                    case Keys.Right:
                    case Keys.Tab:
                        MainMove(1);
                        return true;
                    case Keys.Enter:
                    case Keys.Space:
                        ActivateMain(mainSel);
                        return true;
                    case Keys.Escape:
                        Close();
                        return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }
            if (screen == UiScreen.Install)
            {
                return InstallKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
            }
            if (ActiveControl is TextBox)
            {
                // Everything not listed here (letters, Q/E, Space, Backspace...)
                // belongs to the text box.
                switch (keyData)
                {
                    case Keys.Up: MoveSel(-1); return true;
                    case Keys.Down: MoveSel(1); return true;
                    case Keys.Tab: MoveSel(1); return true;
                    case Keys.Shift | Keys.Tab: MoveSel(-1); return true;
                    case Keys.Escape:
                    case Keys.Enter:
                        ActiveControl = null;
                        Invalidate();
                        return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }
            Row cur = SelectedRow();
            switch (keyData)
            {
                case Keys.Up: MoveSel(-1); return true;
                case Keys.Down: MoveSel(1); return true;
                case Keys.Left: Change(cur, -1); return true;
                case Keys.Right: Change(cur, 1); return true;
                case Keys.Space:
                case Keys.Enter:
                    Change(cur, 0);
                    return true;
                case Keys.Delete:
                case Keys.Back:
                    if (cur != null && cur.Kind == RowKind.Bind && !cur.Pad && cur.Enabled())
                    {
                        ClearBind(cur);
                    }
                    return true;
                case Keys.Escape: SetScreen(UiScreen.Main); return true;
                case Keys.Tab:
                case Keys.PageDown:
                case Keys.E:
                    SetTab(tab + 1);
                    return true;
                case Keys.Shift | Keys.Tab:
                case Keys.PageUp:
                case Keys.Q:
                    SetTab(tab - 1);
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        PointF Logical(Point p)
        {
            return new PointF(p.X / scale, p.Y / scale);
        }

        Hot HitTest(PointF p)
        {
            for (int i = hots.Count - 1; i >= 0; i--)
            {
                if (hots[i].R.Contains(p))
                {
                    return hots[i];
                }
            }
            return null;
        }

        // A hot region with a row index was entered/pressed.
        void SelectFromHot(Hot h)
        {
            if (h == null || h.Row < 0)
            {
                return;
            }
            if (screen == UiScreen.Main)
            {
                mainSel = h.Row;
            }
            else if (screen == UiScreen.Install)
            {
                instSel = h.Row;
            }
            else
            {
                sel = h.Row;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (rsEdge != 0)
            {
                DoResize();
                return;
            }
            if (dragging == null && EdgeAt(e.Location) != 0)
            {
                Cursor = EdgeCursor(EdgeAt(e.Location));
                return;
            }
            PointF p = Logical(e.Location);
            if (sbDragging)
            {
                SbMove(p);
                return;
            }
            if (dragging != null)
            {
                dragging.Drag(p.X);
                return;
            }
            Hot h = HitTest(p);
            string old = hover == null ? null : hover.Id;
            hover = h;
            Cursor = SbHit(p) || (h != null && (h.Click != null || h.Drag != null)) ? Cursors.Hand : Cursors.Default;
            // Windows also sends mouse moves without a move (after a repaint, a window shown): only a
            // real move hands the highlight to the mouse, so keyboard focus is not lost to them.
            bool moved = e.Location != lastMouse;
            lastMouse = e.Location;
            if (moved && !(ActiveControl is TextBox))
            {
                // With the mouse, only the item under the pointer is lit: over an item it becomes the
                // current one, off the items nothing is lit.
                if (h != null && h.Row >= 0)
                {
                    int cur = screen == UiScreen.Main ? mainSel : screen == UiScreen.Install ? instSel : sel;
                    if (h.Row != cur || focusHidden)
                    {
                        SelectFromHot(h);
                        focusHidden = false;
                        Invalidate();
                    }
                }
                else if (!focusHidden)
                {
                    focusHidden = true;
                    Invalidate();
                }
            }
            if ((h == null ? null : h.Id) != old)
            {
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = null;
            // The pointer left the window (not just moved onto a text box): nothing stays lit, unless
            // a text box is being edited.
            if (!ClientRectangle.Contains(PointToClient(Cursor.Position)) && !(ActiveControl is TextBox))
            {
                focusHidden = true;
            }
            Invalidate();
        }

        // Whether item i of a list whose current item is cur is drawn lit.
        bool Lit(int cur, int i)
        {
            return !focusHidden && cur == i;
        }

        // With the highlight hidden, the first key or button shows it; an activation only shows it (so
        // nothing invisible is pressed), a move goes on from it.
        bool RevealFocus(bool activation)
        {
            if (!focusHidden)
            {
                return false;
            }
            focusHidden = false;
            Invalidate();
            return activation;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && EdgeAt(e.Location) != 0)
            {
                BeginResize(EdgeAt(e.Location));
                return;
            }
            UsePad(false);
            if (screen == UiScreen.Settings && CaptureMouse(e.Button))
            {
                return;
            }
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            PointF p = Logical(e.Location);
            if (SbDown(p))
            {
                ActiveControl = null;
                return;
            }
            Hot h = HitTest(p);
            SelectFromHot(h);
            if (h != null && h.Row >= 0)
            {
                focusHidden = false;
            }
            if (h != null && h.Drag != null)
            {
                ActiveControl = null;
                dragging = h;
                h.Drag(p.X);
                return;
            }
            if (h != null && h.Click != null)
            {
                if (!(screen == UiScreen.Settings && SelectedRow() != null && SelectedRow().Kind == RowKind.Text && h.Row == sel))
                {
                    ActiveControl = null;
                }
                pressed = h.Id;
                h.Click();
                Invalidate();
                return;
            }
            ActiveControl = null;
            Invalidate();
            // Empty space drags the window.
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /* WM_NCLBUTTONDOWN */, (IntPtr)2 /* HTCAPTION */, IntPtr.Zero);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (rsEdge != 0)
            {
                EndResize();
                return;
            }
            if (sbDragging)
            {
                sbDragging = false;
                Invalidate();
            }
            if (pressed != null)
            {
                pressed = null;
                Invalidate();
            }
            if (dragging != null)
            {
                dragging = null;
                S.Save();
                LayoutRows();
            }
        }

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        // ------------------------------------------------------------------
        // Painting

        Hot AddHot(RectangleF r, string id, Action click, int row = -1)
        {
            var h = new Hot { R = r, Id = id, Click = click, Row = row };
            hots.Add(h);
            return h;
        }

        bool IsHover(string id)
        {
            return hover != null && hover.Id == id;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
            {
                wasMinimized = true;
                // Minimizing shrinks the window to nothing: keep the scale and the backdrops, or
                // restoring would show an unpainted square until they are rebuilt.
                return;
            }
            if (wasMinimized)
            {
                // Restored: paint the whole frame at once, before the window is shown again.
                wasMinimized = false;
                Invalidate();
                Update();
            }
            if (ClientSize.Width > 0 && tabs != null)
            {
                scale = ClientSize.Width / W;
                LayoutRows(false);
                if (!sizing)
                {
                    RebuildScaled();
                }
            }
            if (sizing)
            {
                // Dragging: the old backdrops are just stretched (see OnPaint); real ones come at the end.
                Invalidate();
                return;
            }
            DropBackdrops();
        }

        bool wasMinimized;
        bool sizing;
        Bitmap frozen; // the frame as it was when dragging began

        void RebuildScaled()
        {
            foreach (Row r in AllRows().Where(r => r.Box != null))
            {
                Font old = r.Box.Font;
                Font next = new Font(famReg, 15f * scale, FontStyle.Regular, GraphicsUnit.Pixel);
                r.Box.Font = next;
                // WinForms retains the current font when the replacement compares equal.
                if (ReferenceEquals(r.Box.Font, old))
                    next.Dispose();
                else
                    old.Dispose();
            }
        }

        void DropBackdrops()
        {
            if (bgMain != null)
            {
                bgMain.Dispose();
                bgMain = null;
            }
            if (bgDim != null)
            {
                bgDim.Dispose();
                bgDim = null;
            }
            Invalidate();
        }

        // Main screen: the art sits in a wide band between the title bar and the bottom bar.
        // The art's axis (the flag's strip, the two soldiers) is right of the pictures' middle (bg.jpg, bg_dim.jpg).
        const float ArtShift = 6, DimArtShift = 8;
        const float ArtBottom = 488; // the top of the main screen's controls

        // Draws src into dest (device pixels) cropped to cover it, centred.
        // shiftX: how far right of the picture's middle (source pixels) the middle of dest is taken from;
        // where the picture ends too soon it is zoomed in a little rather than repeated.
        static void DrawCover(Graphics g, Bitmap src, RectangleF dest, float shiftX = 0)
        {
            float sa = (float)src.Width / src.Height, da = dest.Width / dest.Height;
            RectangleF s = sa > da
                ? new RectangleF((src.Width - src.Height * da) / 2, 0, src.Height * da, src.Height)
                : new RectangleF(0, (src.Height - src.Width / da) / 2, src.Width, src.Width / da);
            if (shiftX != 0)
            {
                float cx = src.Width / 2f + shiftX, cy = s.Y + s.Height / 2;
                float halfW = Math.Min(s.Width / 2, Math.Min(cx, src.Width - cx)), halfH = halfW / da;
                s = new RectangleF(cx - halfW, cy - halfH, halfW * 2, halfH * 2);
            }
            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, Rectangle.Round(dest), s.X, s.Y, s.Width, s.Height, GraphicsUnit.Pixel, ia);
            }
        }

        // Backdrops are built once per window size in the screen's pixel format (premultiplied alpha
        // blits fastest), with everything that never changes already on them.
        Bitmap NewBackdrop()
        {
            return new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        }

        // The art over the whole window, shaded at the top and the bottom, and the logo,
        // so nothing of that is painted per frame.
        Bitmap MainBackdrop(Bitmap src)
        {
            Bitmap bmp = NewBackdrop();
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                bg.Clear(InkDeep);
                DrawCover(bg, src, new RectangleF(0, 0, bmp.Width, bmp.Height), ArtShift);
                float top = 120 * scale, bottom = H * scale * 0.56f;
                using (var d = new LinearGradientBrush(new RectangleF(0, 0, bmp.Width, top + 1), Color.FromArgb(160, InkDeep), Color.FromArgb(0, InkDeep), LinearGradientMode.Vertical))
                {
                    bg.FillRectangle(d, 0, 0, bmp.Width, top);
                }
                using (var d = new LinearGradientBrush(new RectangleF(0, bmp.Height - bottom - 1, bmp.Width, bottom + 1), Color.FromArgb(0, InkDeep), Color.FromArgb(232, InkDeep), LinearGradientMode.Vertical))
                {
                    bg.FillRectangle(d, 0, bmp.Height - bottom, bmp.Width, bottom);
                }
                bg.ScaleTransform(scale, scale);
                if (logo != null)
                {
                    float lw = 460, lh = lw * logo.Height / logo.Width;
                    bg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    bg.DrawImage(logo, new RectangleF((W - lw) / 2, 56 + (ArtBottom - 56 - lh) / 2, lw, lh));
                }
            }
            return bmp;
        }

        static readonly RectangleF DockR = new RectangleF(24, ArtBottom, W - 48, 148);

        // Settings and install: the art blurred under a deep ink wash.
        Bitmap DimBackdrop(Bitmap src)
        {
            Bitmap bmp = NewBackdrop();
            using (Graphics bg = Graphics.FromImage(bmp))
            {
                DrawCover(bg, src, new RectangleF(0, 0, bmp.Width, bmp.Height), DimArtShift);
                using (var wash = new SolidBrush(Color.FromArgb(176, InkDeep)))
                {
                    bg.FillRectangle(wash, 0, 0, bmp.Width, bmp.Height);
                }
                // Darker under the sections, which have no panel of their own.
                float side = (ColX - 16) * scale;
                using (var d = new LinearGradientBrush(new RectangleF(0, 0, side + 1, bmp.Height), Color.FromArgb(120, InkDeep), Color.FromArgb(0, InkDeep), LinearGradientMode.Horizontal))
                {
                    bg.FillRectangle(d, 0, 0, side, bmp.Height);
                }
            }
            return bmp;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (WindowState == FormWindowState.Minimized || ClientSize.Width < 100)
            {
                return;
            }
            if (sizing && frozen != null)
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(frozen, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 0, 0, frozen.Width, frozen.Height, GraphicsUnit.Pixel);
                return;
            }
            hots.Clear();
            sbSet = null;

            if (ClientSize.Width > 0 && !sizing)
            {
                if (bgMain == null && bgMainSrc != null)
                {
                    bgMain = MainBackdrop(bgMainSrc);
                }
                if (bgDim == null && bgDimSrc != null)
                {
                    bgDim = DimBackdrop(bgDimSrc);
                }
            }
            Bitmap bg = screen == UiScreen.Main ? bgMain : bgDim;
            g.CompositingMode = CompositingMode.SourceCopy;
            if (bg != null)
            {
                if (bg.Width == ClientSize.Width && bg.Height == ClientSize.Height)
                {
                    g.DrawImageUnscaled(bg, 0, 0);
                }
                else
                {
                    g.InterpolationMode = InterpolationMode.Low;
                    g.DrawImage(bg, 0, 0, ClientSize.Width, ClientSize.Height);
                }
            }
            g.CompositingMode = CompositingMode.SourceOver;

            g.ScaleTransform(scale, scale);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            if (screen == UiScreen.Main)
            {
                DrawMain(g);
                if (PromptShown)
                {
                    hots.Clear();
                    sbSet = null;
                    DrawPrompt(g);
                }
                else if (NotesShown)
                {
                    hots.Clear();
                    DrawNotes(g);
                }
                else if (RelShown)
                {
                    hots.Clear();
                    DrawReleases(g);
                }
                DrawTitleBar(g, "Launcher", false, false);
            }
            else if (screen == UiScreen.Install)
            {
                DrawInstall(g);
                DrawTitleBar(g, "Installation", true, !installing);
            }
            else
            {
                DrawSettings(g);
                DrawTitleBar(g, "Settings", true, true);
            }
            if (confirm != null)
            {
                hots.Clear();
                DrawConfirm(g);
            }
            DrawToast(g);
            DrawFrame(g);
        }

        static StringFormat CenterFmt()
        {
            return new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
            };
        }

        void DrawMain(Graphics g)
        {
            bool install = gameExe != null && !Installed;
            float colY = DockR.Y + 18;

            // In the middle: Play, Settings, Exit.

            if (gameExe == null)
            {
                var help = new RectangleF(DockR.X, colY + 116, DockR.Width, 24);
                bool hv = IsHover("path");
                DrawText(g, L.T("Game not found — click to locate armyoftworecomp.exe"), fDesc, hv ? PaperHi : Crimson, help, CenterFmt());
                AddHot(help, "path", () => BrowseGame());
            }

            float btnX = (W - 244) / 2;
            var play = new RectangleF(btnX, colY, 244, 66);
            var set = new RectangleF(btnX, colY + 72, 118, 40);
            var exit = new RectangleF(btnX + 126, colY + 72, 118, 40);
            FlatButton(g, set, L.T("SETTINGS"), fBtn, false, Lit(mainSel, 1) || IsHover("settings"), false);
            FlatButton(g, exit, L.T("EXIT"), fBtn, false, Lit(mainSel, 2) || IsHover("exit"), false);
            FlatButton(g, play, L.T(searching ? searchLabel : install ? "INSTALL" : "PLAY"), searching || install ? fInstall : fPlay, true,
                !searching && (Lit(mainSel, 0) || IsHover("play")), searching);
            AddHot(set, "settings", () => SetScreen(UiScreen.Settings), 1);
            AddHot(exit, "exit", Close, 2);
            AddHot(play, "play", Play, 0);

            float linkY = set.Y + set.Height / 2;
            float linkX = LinkChip(g, W - 24, linkY, "GitHub", GitHubMarkPath, 16, Updates.ProjectPage);
            LinkChip(g, linkX - 8, linkY, "Discord", DiscordMarkPath, 24, DiscordInvite);
            DrawStatsChips(g, linkY);

            // Top right, up to the window's buttons: the version (click: every release with its patch notes).
            string pn = "v" + Updates.Current;
            if (gameEdition != null)
            {
                pn += " · " + gameEdition;
            }
            if (UpdateAvailable)
            {
                pn = L.F("{0} · update available: {1}", pn, "v" + latest.Version);
            }
            else if (latest != null)
            {
                pn = L.F("{0} · up-to-date", pn);
            }
            Chip(g, pn, W - 104, 22, UpdateAvailable ? Accent : PaperHi, "version", OpenReleases);
            Chip(g, L.T("REPORT A PROBLEM"), W - 104, 50, PaperHi, "report",
                 () => ProblemReport.Open(this, gameExe, "aot1", Updates.Current));
        }

        // The update window: over the art, the rest of the main screen dimmed and not clickable.
        void DrawPrompt(Graphics g)
        {
            Fill(g, Color.FromArgb(170, InkDeep), new RectangleF(0, 0, W, H));
            bool avx1Only = Avx1Only;
            // Offered by itself, without AVX2: the title says why. The window widens to its title.
            bool noAvx2 = avx1Only && !Game.HasAvx2();
            string noAvx2Title = L.T("YOUR PROCESSOR DOES NOT SUPPORT AVX2 INSTRUCTIONS");
            float bw0 = noAvx2 ? Math.Min(W - 80, Math.Max(520, CapsWidth(g, noAvx2Title, fTitle, 2.4f) + 80)) : 520;
            var box = new RectangleF((W - bw0) / 2, 196, bw0, 210);
            Panel(g, box, true);
            var text = new StringFormat { Alignment = StringAlignment.Center };
            var line1 = new RectangleF(box.X + 30, box.Y + 62, box.Width - 60, 42);
            var line2 = new RectangleF(box.X + 30, box.Y + 98, box.Width - 60, 36);
            string ver = "v" + updTarget.Version;
            bool older = !Updates.Newer(updTarget.Version, Updates.Current) && updTarget.Version != Updates.Current;

            if (updState == UpdState.Downloading || updState == UpdState.Installing)
            {
                Caps(g, avx1Only ? L.T("AVX1 BUILD") : L.F("UPDATING TO {0}", ver), fTitle, PaperHi,
                    new RectangleF(box.X, box.Y + 22, box.Width, 22), 2.4f);
                bool dl = updState == UpdState.Downloading;
                float t;
                string status;
                if (dl)
                {
                    long total = System.Threading.Interlocked.Read(ref updTotal), done = System.Threading.Interlocked.Read(ref updDone);
                    t = total > 0 ? (float)done / total : 0;
                    status = total > 0
                        ? L.F("Downloading: {0:0.0} of {1:0.0} MB", done / 1048576.0, total / 1048576.0)
                        : L.F("Downloading: {0:0.0} MB", done / 1048576.0);
                }
                else
                {
                    t = (float)updProgress;
                    status = L.F("Installing: {0:0}%", updProgress * 100);
                }
                DrawText(g, status, fLabel, TextLight, line1, text);
                Progress(g, new RectangleF(box.X + 40, box.Y + 104, box.Width - 80, 4), t);
                DrawText(g, L.T(dl && !avx1Only ? "The launcher restarts automatically once the update is installed." : "Do not close the launcher."),
                    fSmall, TextDim, new RectangleF(box.X + 30, box.Y + 118, box.Width - 60, 22), text);
                if (dl)
                {
                    var cancel = new RectangleF(box.X + (box.Width - 180) / 2, box.Bottom - 60, 180, 38);
                    FlatButton(g, cancel, L.T(cancelUpdate ? "CANCELLING…" : "CANCEL"), fBtn, false, !cancelUpdate, cancelUpdate);
                    AddHot(cancel, "upd_cancel", ClosePrompt);
                }
                return;
            }

            bool failed = updState == UpdState.Failed;
            Caps(g, failed ? L.T("UPDATE FAILED") : noAvx2 ? noAvx2Title
                    : L.T(avx1Only ? "AVX1 BUILD" : older ? "INSTALL AN OLDER VERSION" : "UPDATE AVAILABLE"),
                fTitle, failed ? Crimson : PaperHi,
                new RectangleF(box.X, box.Y + 22, box.Width, 22), 2.4f);
            if (failed)
            {
                DrawText(g, updError, fLabel, TextLight, line1, text);
                DrawText(g, L.T("Try again, or download the archive from GitHub and extract it over this folder."), fSmall, TextDim, line2, text);
            }
            else if (noAvx2)
            {
                DrawText(g, L.F("Download the build with AVX1 support for {0}?", ver), fLabel, TextLight, line1, text);
                DrawText(g, L.T("On this processor the game only runs in its AVX1 build. About 25 MB."), fSmall, TextDim, line2, text);
            }
            else if (avx1Only)
            {
                DrawText(g, L.F("Download the build with AVX1 support for {0}?", ver), fLabel, TextLight, line1, text);
                DrawText(g, L.T("For processors without AVX2, and for co-op with a player whose processor lacks it. About 25 MB."), fSmall, TextDim, line2, text);
            }
            else
            {
                DrawText(g, older ? L.F("Go back to {0}? You have {1}.", ver, "v" + Updates.Current)
                    : L.F("Version {0} is out, you have {1}. Update now?", ver, "v" + Updates.Current), fLabel, TextLight, line1, text);
                DrawText(g, older && Game.Avx1Mode(S)
                    ? L.F("{0} is the newest version with the AVX1 build.", ver)
                    : L.T("The launcher downloads and installs it automatically. Your game files, settings and saves are kept."),
                    fSmall, TextDim, line2, text);
            }

            var go = new RectangleF(box.X + box.Width / 2 - 10 - 180, box.Bottom - 66, 180, 42);
            var later = new RectangleF(box.X + box.Width / 2 + 10, box.Bottom - 66, 180, 42);
            bool onButton = IsHover("upd_go") || IsHover("upd_later");
            FlatButton(g, go, L.T(failed ? "RETRY" : older || avx1Only ? "DOWNLOAD" : "UPDATE"), fBtn, true, IsHover("upd_go") || (!onButton && promptSel == 0), false);
            FlatButton(g, later, L.T(PromptExits ? "EXIT" : "LATER"), fBtn, false, IsHover("upd_later") || (!onButton && promptSel == 1), false);
            AddHot(go, "upd_go", StartUpdate);
            AddHot(later, "upd_later", PromptSecond);
        }

        void DrawSettings(Graphics g)
        {
            // Left: the sections, on the backdrop.
            float ty = PanelTop + 6;
            for (int i = 0; i < tabNames.Length; i++)
            {
                var r = new RectangleF(SideX, ty, SideW - 4, 40);
                bool on = i == tab;
                bool hv = IsHover("tab" + i);
                if (on)
                {
                    FillRound(g, Color.FromArgb(30, 255, 255, 255), r, 10);
                    FillRound(g, Accent, new RectangleF(r.X + 6, r.Y + 11, 3, r.Height - 22), 1.5f);
                }
                else if (hv)
                {
                    FillRound(g, Color.FromArgb(16, 255, 255, 255), r, 10);
                }
                var nf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                DrawText(g, Sentence(L.T(tabNames[i])), fNav, on ? PaperHi : TextDim, new RectangleF(r.X + 18, r.Y, r.Width - 24, r.Height), nf);
                int t = i;
                AddHot(r, "tab" + i, () => SetTab(t));
                ty += 44;
            }

            // The card: the rows, a hairline, the description.
            var card = new RectangleF(ColX - 16, PanelTop, AsideX + AsideW - (ColX - 16), PanelBottom - PanelTop);
            FillRound(g, Color.FromArgb(214, InkPanel), card, 18);
            OutlineRound(g, Hairline, card, 18);
            Line(g, Hairline, AsideX - 12, card.Y + 18, AsideX - 12, card.Bottom - 18);
            SectionHeader(g, L.T(tabNames[tab]), ColX + 18, PanelTop + 12, ColW - 16);

            List<Row> rows = VisibleRows();
            for (int i = 0; i < rows.Count; i++)
            {
                if (RowShown(rows[i]) && rows[i].H > 0 && rows[i].Kind != RowKind.Info)
                {
                    float ly = rows[i].Y + rows[i].H;
                    Line(g, Color.FromArgb(14, 255, 255, 255), ColX + 16, ly, ColX + ColW - 16, ly);
                }
            }
            for (int i = 0; i < rows.Count; i++)
            {
                if (RowShown(rows[i]) && rows[i].H > 0)
                {
                    DrawRow(g, rows[i], i);
                }
            }
            DrawScrollBar(g);

            // Right: what the current row does.
            var aside = new RectangleF(AsideX - 2, PanelTop, AsideW, PanelBottom - PanelTop);
            Row cur = SelectedRow();
            if (cur != null && !focusHidden)
            {
                var tf = new StringFormat();
                SizeF ts = g.MeasureString(cur.Caption, fNav, (int)(aside.Width - 40), tf);
                DrawText(g, cur.Caption, fNav, PaperHi, new RectangleF(aside.X + 20, aside.Y + 20, aside.Width - 40, ts.Height + 2), tf);
                if (cur.Desc != null)
                {
                    float dy = aside.Y + 20 + ts.Height + 8;
                    DrawText(g, L.T(cur.Desc), fDesc, Paper, new RectangleF(aside.X + 20, dy, aside.Width - 40, aside.Bottom - dy - 12), StringFormat.GenericDefault);
                }
            }
            DrawHints(g);
            DrawDrop(g);
        }

        static bool IsSwitch(Row r)
        {
            return r.Values != null && r.Values.Length == 2 && r.Values[0] == "0" && r.Values[1] == "1" &&
                   r.Names != null && r.Names[0] == "OFF" && r.Names[1] == "ON";
        }

        void DrawRow(Graphics g, Row r, int index)
        {
            var rr = new RectangleF(ColX, r.Y, ColW, r.H);
            if (r.Kind == RowKind.Info)
            {
                float countW = r.Count != null ? InfoCountW : 0;
                DrawText(g, r.Text(), fSmall, TextDim, new RectangleF(ColX + 16, r.Y + 8, ColW - 32 - countW, r.H - 8), StringFormat.GenericDefault);
                if (r.Count != null)
                {
                    var cfmt = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.NoWrap };
                    DrawText(g, r.Count(), fSmall, TextLight, new RectangleF(ColX + ColW - 16 - countW, r.Y + 8, countW, r.H - 8), cfmt);
                }
                if (r.Frac != null)
                {
                    float f = Math.Max(0, Math.Min(1, r.Frac()));
                    var bar = new RectangleF(ColX + 16, r.Y + r.H - InfoBarH + 2, ColW - 32, 6);
                    Fill(g, Color.FromArgb(40, 255, 255, 255), bar);
                    if (f > 0)
                    {
                        Fill(g, f >= 1 ? Good : Paper, new RectangleF(bar.X, bar.Y, bar.Width * f, bar.Height));
                    }
                }
                return;
            }
            bool enabled = r.Enabled();
            bool selected = Lit(sel, index) || (r.Box != null && r.Box.Focused);
            if (selected)
            {
                SelectionBar(g, rr);
            }
            if (r.Kind == RowKind.Achievement)
            {
                DrawAchievementRow(g, r, rr, selected, "row" + tab + "_" + index, index);
                return;
            }
            Color labelColor = !enabled ? TextOff : selected ? PaperHi : TextLight;
            var lfmt = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            DrawText(g, r.Caption, fLabel, labelColor, new RectangleF(ColX + 16, r.Y, ValueX - ColX - 20, r.H), lfmt);

            float vx = ValueX;
            var vr = new RectangleF(vx, r.Y, ValueW, r.H);
            string id = "row" + tab + "_" + index;
            Color valColor = !enabled ? TextOff : selected ? PaperHi : Color.FromArgb(214, 218, 226);

            switch (r.Kind)
            {
                case RowKind.Choice:
                {
                    int i = Array.IndexOf(r.Values, S[r.Key]);
                    string text = Sentence(i >= 0 ? r.ChoiceName(i) : S[r.Key]);
                    AddHot(rr, id, () => Change(r, r.Drop ? 0 : 1), index);
                    if (IsSwitch(r))
                    {
                        DrawSwitch(g, vr.Right, r.Y + r.H / 2, i == 1, enabled);
                        break;
                    }
                    if (enabled)
                    {
                        FillRound(g, Color.FromArgb(selected ? 26 : 14, 255, 255, 255), new RectangleF(vx - 8, r.Y + 5, ValueW + 16, r.H - 10), 8);
                    }
                    DrawText(g, text, fValue, valColor, new RectangleF(vx + 16, r.Y, ValueW - 32, r.H), CenterFmt());
                    if (r.Drop && enabled)
                    {
                        // A list: ▾ where the right chevron would be (←→ still step through it).
                        var drop = new RectangleF(vx + ValueW - 18, r.Y, 24, r.H);
                        DrawText(g, "▾", fValue, selected || IsHover(id) ? PaperHi : Color.FromArgb(150, Paper), drop, CenterFmt());
                    }
                    else if (enabled)
                    {
                        var left = new RectangleF(vx - 6, r.Y, 24, r.H);
                        var right = new RectangleF(vx + ValueW - 18, r.Y, 24, r.H);
                        Color dim = selected ? Color.FromArgb(190, Paper) : Color.FromArgb(90, Paper);
                        Chevron(g, left.X + left.Width / 2, r.Y + r.H / 2, -1, IsHover(id + "<") ? PaperHi : dim);
                        Chevron(g, right.X + right.Width / 2, r.Y + r.H / 2, 1, IsHover(id + ">") ? PaperHi : dim);
                        AddHot(left, id + "<", () => Change(r, -1), index);
                        AddHot(right, id + ">", () => Change(r, 1), index);
                    }
                    break;
                }
                case RowKind.Slider:
                {
                    double v = S.Double(r.Key);
                    var track = new RectangleF(vx + 6, r.Y + r.H / 2 - 3, ValueW - 74, 6);
                    float t = (float)((v - r.Min) / (r.Max - r.Min));
                    t = Math.Max(0, Math.Min(1, t));
                    FillRound(g, Color.FromArgb(52, 255, 255, 255), track, 3);
                    Color knob = !enabled ? TextOff : PaperHi;
                    if (t > 0)
                    {
                        FillRound(g, !enabled ? TextOff : Accent, new RectangleF(track.X, track.Y, Math.Max(6, track.Width * t), track.Height), 3);
                    }
                    using (var b = new SolidBrush(knob))
                    {
                        float kr = selected ? 8f : 7f;
                        g.FillEllipse(b, track.X + track.Width * t - kr, track.Y + 3 - kr, kr * 2, kr * 2);
                    }
                    var fmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
                    DrawText(g, r.Format(v), fValue, valColor, new RectangleF(track.Right + 8, r.Y, vr.Right - track.Right - 8, r.H), fmt);
                    AddHot(rr, id, null, index);
                    if (enabled)
                    {
                        var drag = new RectangleF(track.X - 8, r.Y, track.Width + 16, r.H);
                        Hot h = AddHot(drag, id + "~", null, index);
                        h.Drag = px =>
                        {
                            double f = Math.Max(0, Math.Min(1, (px - track.X) / track.Width));
                            SetSlider(r, r.Min + f * (r.Max - r.Min));
                        };
                    }
                    break;
                }
                case RowKind.Text:
                {
                    var box = new RectangleF(vx, r.Y + 5, ValueW, r.H - 10);
                    FillRound(g, TextBoxBack, box, 8);
                    bool focused = r.Box != null && r.Box.Focused;
                    OutlineRound(g, focused ? Accent : selected ? Color.FromArgb(120, Accent) : Color.FromArgb(44, 255, 255, 255), box, 8);
                    if (snapshotting)
                    {
                        // DrawToBitmap leaves the real text boxes out: paint the text.
                        string t = S[r.Key];
                        bool empty = t.Length == 0;
                        if (empty && r.Placeholder != null)
                        {
                            t = r.Placeholder();
                        }
                        DrawText(g, t, fSmall, empty ? TextOff : TextLight, new RectangleF(box.X + 6, box.Y, box.Width - 12, box.Height),
                            new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
                    }
                    AddHot(rr, id, () => Change(r, 0), index);
                    break;
                }
                case RowKind.Bind:
                    DrawBind(g, r, index, id, selected || capturing == r, valColor);
                    break;
                case RowKind.Button:
                {
                    var br = new RectangleF(vx, r.Y + 5, ValueW, r.H - 10);
                    FlatButton(g, br, L.T(r.ButtonText()), fTab, false, IsHover(id + "!") || selected, !enabled);
                    AddHot(rr, id, null, index);
                    AddHot(br, id + "!", () => Change(r, 0), index);
                    break;
                }
            }
        }

        void DrawButtonGlyph(Graphics g, float x, float cy, string letter, Color color)
        {
            var r = new RectangleF(x, cy - 10, 20, 20);
            using (var b = new SolidBrush(PaperHi))
            {
                g.FillEllipse(b, r);
            }
            DrawText(g, letter, fBack, InkDeep, new RectangleF(r.X, r.Y + 0.5f, r.Width, r.Height), CenterFmt());
        }

        void DrawBumper(Graphics g, float x, float cy, string text)
        {
            var r = new RectangleF(x, cy - 10, 28, 20);
            FillRound(g, Color.FromArgb(30, 255, 255, 255), r, 6);
            OutlineRound(g, Hairline, r, 6);
            Caps(g, text, fBack, Paper, r, 0.6f);
        }

        // A keyboard key: a hairline keycap sized to its caption. Returns its width.
        float KeyCapWidth(Graphics g, string text)
        {
            return Math.Max(20, CapsWidth(g, text, fBack, 0.6f) + 14);
        }

        void DrawKeyCap(Graphics g, float x, float cy, string text)
        {
            var r = new RectangleF(x, cy - 10, KeyCapWidth(g, text), 20);
            FillRound(g, Color.FromArgb(30, 255, 255, 255), r, 6);
            OutlineRound(g, Hairline, r, 6);
            Caps(g, text, fBack, Paper, r, 0.6f);
        }

        // Hint line at the bottom, like the game's "(A) Select (B) Back": keyboard keys, or the
        // controller's buttons while the controller was the last thing used.
        void DrawHints(Graphics g)
        {
            float cy = 630;
            var fmt = new StringFormat { LineAlignment = StringAlignment.Center };
            Color tc = Color.FromArgb(150, 162, 180);
            bool pad = padInput;
            string[][] keys = pad
                ? new[] { new[] { "LB", "RB" }, new[] { "A" }, new[] { "B" } }
                : new[] { new[] { "Q", "E" }, new[] { "ENTER" }, new[] { "ESC" } };
            string[] labels = { L.T("Tabs"), L.T("Select"), L.T("Back") };
            Action[] acts = { null, () => Change(SelectedRow(), 0), () => SetScreen(UiScreen.Main) };
            const float gap = 6, labelGap = 8, groupGap = 30;

            // Widths first, to centre the line under the column.
            var widths = new float[keys.Length];
            float total = 0;
            for (int i = 0; i < keys.Length; i++)
            {
                float w = 0;
                foreach (string k in keys[i])
                {
                    w += (pad ? (k.Length == 1 ? 18 : 28) : KeyCapWidth(g, k)) + gap;
                }
                w += labelGap - gap + g.MeasureString(labels[i], fHint).Width;
                widths[i] = w;
                total += w + (i > 0 ? groupGap : 0);
            }
            float x = 28;
            for (int i = 0; i < keys.Length; i++)
            {
                float x0 = x;
                foreach (string k in keys[i])
                {
                    if (!pad)
                    {
                        DrawKeyCap(g, x, cy, k);
                        x += KeyCapWidth(g, k) + gap;
                    }
                    else if (k.Length == 1)
                    {
                        DrawButtonGlyph(g, x, cy, k, k == "A" ? Color.FromArgb(76, 150, 60) : Color.FromArgb(190, 56, 50));
                        x += 18 + gap;
                    }
                    else
                    {
                        DrawBumper(g, x, cy, k);
                        x += 28 + gap;
                    }
                }
                x += labelGap - gap;
                DrawText(g, labels[i], fHint, tc, new RectangleF(x, cy - 10, 80, 20), fmt);
                if (acts[i] != null)
                {
                    AddHot(new RectangleF(x0 - 2, cy - 14, widths[i] + 4, 28), "hint" + i, acts[i]);
                }
                x = x0 + widths[i] + groupGap;
            }
            float dw = g.MeasureString(L.T(padConnected ? "Controller connected" : "No controller"), fTiny).Width;
            Dot(g, W - 40 - dw, cy, padConnected, L.T(padConnected ? "Controller connected" : "No controller"));
        }

        void DrawToast(Graphics g)
        {
            if (toast == null)
            {
                return;
            }
            SizeF sz = g.MeasureString(toast, fLabel);
            float w = Math.Min(W - 40, sz.Width + 40);
            float y = screen == UiScreen.Main ? ArtBottom - 46 : 556;
            var tr = new RectangleF((W - w) / 2, y, w, 32);
            FillRound(g, Color.FromArgb(245, InkDeep), tr, 16);
            OutlineRound(g, toastBad ? Crimson : Color.FromArgb(120, Accent), tr, 16);
            DrawText(g, toast, fLabel, toastBad ? Crimson : PaperHi, tr, CenterFmt());
        }
    }

    static class Program
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        // Debug options passed on to the launcher an update restarts (LauncherForm.FinishUpdate).
        public static string[] PretendArgs = new string[0];

        [STAThread]
        static void Main()
        {
            string crashWatch = Environment.GetCommandLineArgs().Where(a => a.StartsWith("--crash-watch=")).Select(a => a.Substring(14)).FirstOrDefault();
            if (crashWatch != null) { CrashMonitor.Watch(crashWatch); return; }
            // The play time tracker (Playtime.Track): no window, nothing else.
            string trackPid = null, trackProfile = "", trackStore = null;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a.StartsWith("--track="))
                {
                    trackPid = a.Substring(8);
                }
                else if (a.StartsWith("--track-profile="))
                {
                    trackProfile = a.Substring(16);
                }
                else if (a.StartsWith("--track-store="))
                {
                    trackStore = a.Substring(14);
                }
            }
            int pid;
            if (trackPid != null && int.TryParse(trackPid, out pid))
            {
                Playtime.RunTracker(pid, trackProfile, trackStore);
                return;
            }
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Whatever goes wrong without a handler of its own ends up in the log.
            Application.ThreadException += (s, e) => Log.Error("unhandled exception in the window", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                Log.Error("unhandled exception (fatal: " + e.IsTerminating + ")", e.ExceptionObject as Exception);
            Updates.RecoverInterrupted();
            // Debug: --snapshot=<png> [--screen=main|settings] [--tab=N] [--sel=N] renders the window to a file without
            // showing it; --dump-args=<file> [--host=<ip>] writes the game command line; --probe=<file> runs the
            // host search and writes the found IP (or "none").
            string[] args = Environment.GetCommandLineArgs();
            Func<string, string> opt = name => args.Where(a => a.StartsWith("--" + name + "=")).Select(a => a.Substring(name.Length + 3)).FirstOrDefault();
            // --pretend-version=<ver>: this package's version as if it were <ver>, to see the update window.
            if (opt("pretend-version") != null)
            {
                Updates.Current = opt("pretend-version").TrimStart('v', 'V');
            }
            // --pretend-no-avx2: act as on a CPU without AVX2 (the compat game build).
            Game.PretendNoAvx2 = args.Contains("--pretend-no-avx2");
            // --pretend-old-windows: Windows reports no AVX2 support at all (before 10 2004): CPUID via ao2_install.
            Game.PretendOldWindows = args.Contains("--pretend-old-windows");
            // --cpu-check=<log>: write whether this CPU runs the main game build ("avx2" or "no avx2").
            string cpuCheck = opt("cpu-check");
            if (cpuCheck != null)
            {
                File.WriteAllText(cpuCheck, Game.HasAvx2() ? "avx2" : "no avx2");
                return;
            }
            // --releases-file=<json>: the release list from this file instead of GitHub (debug: the AVX1 build).
            Updates.ReleasesFile = opt("releases-file");
            // The launcher an update restarts keeps these (pretending, it then pretends to be the new version).
            PretendArgs = args.Where(a => a == "--pretend-no-avx2" || a == "--pretend-old-windows" ||
                a.StartsWith("--releases-file=") || a.StartsWith("--pretend-version=")).ToArray();
            string snap = opt("snapshot");
            string dump = opt("dump-args");
            string probe = opt("probe");
            if (dump != null)
            {
                File.WriteAllText(dump, Game.CommandLine(new Settings(), opt("host")));
                return;
            }
            // --check-update=<file>: asks GitHub for the latest release, writes "<version> <url>" (or "none").
            string check = opt("check-update");
            if (check != null)
            {
                Updates.Release r = Updates.Latest();
                File.WriteAllText(check, r == null ? "none" : r.Version + " " + r.Url +
                    (Updates.Newer(r.Version, Updates.Current) ? " newer" : " current"));
                return;
            }
            // --self-update=<log>: downloads and installs the latest release over this package without the
            // window (debug: the update path end to end), logging the steps.
            string selfUpdate = opt("self-update");
            if (selfUpdate != null)
            {
                Action<string> log = s => File.AppendAllText(selfUpdate, s + "\r\n");
                try
                {
                    Updates.Release r = Updates.Latest();
                    log("latest: " + (r == null ? "none" : r.Version + " " + r.Url) + ", current " + Updates.Current);
                    if (r == null || !Updates.Newer(r.Version, Updates.Current) || !Updates.CanSelfUpdate(r))
                    {
                        log("nothing to do");
                        return;
                    }
                    int lastPct = -1;
                    string zip = Updates.Download(r, (done, total) =>
                    {
                        int pct = total > 0 ? (int)(done * 10 / total) * 10 : -1;
                        if (pct != lastPct)
                        {
                            lastPct = pct;
                            log("download " + pct + "% (" + done + " of " + total + ")");
                        }
                    }, () => false);
                    lastPct = -1;
                    Updates.Install(zip, p =>
                    {
                        int pct = (int)(p * 10) * 10;
                        if (pct != lastPct)
                        {
                            lastPct = pct;
                            log("install " + pct + "%");
                        }
                    });
                    log("OK");
                }
                catch (Exception ex)
                {
                    log("ERROR " + ex);
                }
                return;
            }
            if (probe != null)
            {
                string found = Discovery.FindHost(new Settings()["host_ip"].Trim(), 1200);
                File.WriteAllText(probe, found ?? "none");
                return;
            }
            // --install=<log> --src=<path>[;<path>...]: install from these sources without the window
            // (DLC goes to the game folder's dlc\).
            string install = opt("install");
            if (install != null)
            {
                string result = "OK";
                try
                {
                    string dir = Path.GetDirectoryName(Game.Find(new Settings()));
                    InstallSource game = null, update = null;
                    var dlc = new List<InstallSource>();
                    foreach (string path in (opt("src") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        InstallSource src = Installer.Probe(dir, path);
                        File.AppendAllText(install, src.Kind + ": " + src.Caption + "\r\n");
                        if (src.Kind == "game") game = src;
                        else if (src.Kind == "tu") update = src;
                        else dlc.Add(src);
                    }
                    string last = null;
                    Installer.Run(dir, game, update, dlc, (name, p) =>
                    {
                        if (name != last)
                        {
                            File.AppendAllText(install, name + "\r\n");
                            last = name;
                        }
                    }, () => false);
                }
                catch (Exception ex)
                {
                    result = "ERROR " + ex.Message;
                }
                File.AppendAllText(install, result + "\r\n");
                return;
            }
            Updates.Override = opt("latest"); // --latest=<tag>: the latest release, without asking GitHub
            Updates.NotesFile = opt("notes-file"); // --notes-file=<md>: the release notes from a file (with --snapshot: shown)
            var form = new LauncherForm();
            if (opt("bench") != null)
            {
                form.Bench(opt("bench"));
                return;
            }
            if (snap != null)
            {
                form.padInput = opt("hints") == "pad"; // --hints=pad: the controller's buttons in the hints
                form.SnapshotDrop = args.Contains("--drop");
                int t = 0, sl = 0;
                int.TryParse(opt("tab"), out t);
                int.TryParse(opt("sel"), out sl);
                if (args.Contains("--avx1-offer"))
                {
                    form.SnapshotAvx1();
                }
                // --update-ui=downloading|installing|failed[:<0..1>] (with --latest): the update window in that state.
                string ui = opt("update-ui");
                if (ui != null)
                {
                    string[] parts = ui.Split(':');
                    double p = 0.4;
                    if (parts.Length > 1)
                    {
                        double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out p);
                    }
                    form.SnapshotUpdate(parts[0] == "installing" ? LauncherForm.UpdState.Installing
                        : parts[0] == "failed" ? LauncherForm.UpdState.Failed : LauncherForm.UpdState.Downloading, p);
                }
                if (opt("versions") != null)
                {
                    // --versions=list|<row> (with --latest, --notes-file): the release list, or that row's notes.
                    int row;
                    form.SnapshotReleases(int.TryParse(opt("versions"), out row) ? row : -1);
                }
                else if (Updates.NotesFile != null)
                {
                    form.SnapshotNotes();
                }
                UiScreen scr = opt("screen") == "settings" ? UiScreen.Settings : opt("screen") == "install" ? UiScreen.Install : UiScreen.Main;
                form.Snapshot(snap, t, sl, scr, opt("ask"));
                return;
            }
            var recoverySettings = new Settings();
            CrashMonitor.Recover(Game.Find(recoverySettings), Updates.Current, recoverySettings["language"]);
            Application.Run(form);
        }
    }
}

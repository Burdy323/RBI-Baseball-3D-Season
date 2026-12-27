using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>One page of the program. Pages stack; the top one gets the input.</summary>
    abstract class Screen
    {
        protected App A; protected Input In { get { return A.In; } } protected Nav Nav { get { return A.In.Nav; } }
        public bool Overlay;                               // draws on top of the page below it
        public virtual void Enter(App a) { A = a; }
        public virtual void Resume() { }
        public virtual void Leave() { }
        /// <summary>Called once a picture for every page that is open, also for those under others, and with away = true while the window is minimised. A live game keeps its connection here.</summary>
        public virtual void Always(bool away) { }
        /// <summary>The page holds something of the season in its hands (a question, a man picked up): a shared season is not renewed below it.</summary>
        public virtual bool Keeps { get { return false; } }
        /// <summary>Handle input (only when active) and draw the interface.</summary>
        public abstract void Frame(Canvas c, bool active);
        /// <summary>Full-resolution picture behind the interface. Returns false to use the default backdrop.</summary>
        public virtual bool Scene(int w, int h) { return false; }

        protected void Header(Canvas c, string title, string right)
        {
            c.Rect(0, 0, 640, 22, Ink.Deep); c.Rect(0, 22, 640, 1, Ink.Gold); c.Text(title, 10, 7, Ink.Gold); if (right != null) c.TextR(right, 630, 7, Ink.Text);
        }
        protected void Footer(Canvas c, params string[] hints)
        {
            c.Rect(0, 346, 640, 14, Ink.Deep); float x = 10; for (int i = 0; i + 1 < hints.Length; i += 2) { string k = In.Hint(hints[i]); if (k == "") k = hints[i]; c.Rect(x - 2, 348, k.Length * 8 + 4, 10, Ink.Line); c.Text(k, x, 349, Ink.Text); x += k.Length * 8 + 6; c.Text(hints[i + 1], x, 349, Ink.Dim); x += hints[i + 1].Length * 8 + 14; }
        }
        protected int Move(int sel, int count, bool wrap) { if (count <= 0) return 0; int d = (Nav.Down ? 1 : 0) - (Nav.Up ? 1 : 0); if (In.Wheel != 0 && !wrap) d -= Math.Sign(In.Wheel) * 3; if (d == 0) return Math.Min(sel, count - 1); A.Snd.Move(); int n = sel + d; if (wrap) return (n + count) % count; return Math.Max(0, Math.Min(count - 1, n)); }
        protected int Side(int sel, int count) { int d = (Nav.Right ? 1 : 0) - (Nav.Left ? 1 : 0); if (d == 0 || count <= 0) return sel; A.Snd.Move(); return (sel + d + count) % count; }
        protected int Page(int sel, int count) { int d = (Nav.PageDown ? 1 : 0) - (Nav.PageUp ? 1 : 0); if (d == 0 || count <= 0) return sel; A.Snd.Move(); return (sel + d + count) % count; }
        /// <summary>A row of tabs switched with page keys or the mouse.</summary>
        protected int Tabs(Canvas c, bool active, float x, float y, int cur, params string[] names)
        {
            if (active) cur = Page(cur, names.Length);
            for (int i = 0; i < names.Length; i++) { float w = names[i].Length * 8 + 14; bool on = i == cur; c.Rect(x, y, w, 14, on ? Ink.Gold : Ink.Bar); c.Text(names[i], x + 7, y + 3, on ? 0xFF101010 : Ink.Dim); if (active && c.Clicked(x, y, w, 14)) { cur = i; A.Snd.Move(); } x += w + 3; } return cur;
        }
        protected bool Back() { if (Nav.Back || In.RightClick) { A.Snd.Back(); return true; } return false; }
        /// <summary>A player in this uniform, put together from the cartridge's own tiles (the pitcher, 13 x 24). k: size of a pixel.</summary>
        protected void Dress(Canvas c, Team t, int shirt, float x, float y, float k)
        {
            if (man == null) man = SpriteTap.Compose(A.Chr, new Piece[] { Tile(0x6780, 0, 23), Tile(0x67A0, -8, 23), Tile(0x6790, 0, 15), Tile(0x67B0, -8, 15), Tile(0x67C0, 0, 7), Tile(0x67E0, -8, 7) }); Picture p = man;
            uint[] ink = { 0, Ink.Rgb(Ppu.Rgb[t.Trim]), Ink.Rgb(Ppu.Rgb[Uniform.Skin]), Ink.Rgb(Ppu.Rgb[shirt]) };
            for (int row = 0; row < p.Height; row++) for (int a = 0; a < p.Width; ) { int v = p.Pix[row * p.Width + a], b = a + 1; while (b < p.Width && p.Pix[row * p.Width + b] == v) b++; if (v != 0) c.Rect(x + a * k, y + row * k, (b - a) * k, k, ink[v - 1 & 3]); a = b; }
        }
        static Picture man; static Piece Tile(int chr, int dx, int dy) { Piece q = new Piece(); q.Chr = chr; q.DX = dx; q.DY = dy; q.FlipX = true; return q; }
        /// <summary>A strip in the two uniform colours.</summary>
        protected void Stripe(Canvas c, Team t, float x, float y, float w, float h) { c.Rect(x, y, w, h, Ink.Rgb(t.Rgb1)); c.Rect(x, y + h, w, 2, Ink.Rgb(t.Rgb2)); }
        protected void TeamChip(Canvas c, Team t, float x, float y) { c.Rect(x, y, 5, 8, Ink.Rgb(t.Rgb1)); c.Rect(x + 5, y, 3, 8, Ink.Rgb(t.Rgb2)); }
    }

    sealed class Window : Form
    {
        readonly App app; public Window(App a) { app = a; SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true); }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ClassStyle |= 0x23; return p; } }     // own device context
        protected override void OnPaint(PaintEventArgs e) { }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { return false; }
        protected override bool IsInputKey(Keys k) { return true; }
        protected override bool ProcessDialogKey(Keys k) { return false; }
        protected override void WndProc(ref Message m)
        {
            int msg = m.Msg; if (msg == 0x100 || msg == 0x104 || msg == 0x101 || msg == 0x105)
            {
                int vk = (int)m.WParam.ToInt64() & 255; bool down = msg == 0x100 || msg == 0x104, repeat = (m.LParam.ToInt64() & 0x40000000) != 0;
                if (down && (msg == 0x104 && vk == 0x0D || vk == 0x7A)) { if (!repeat) app.ToggleFull(); return; }
                if (vk != 0x73) { if (!(down && repeat)) app.In.Keys[vk] = down; if (msg == 0x104 || msg == 0x105) { if (vk == 0x12) return; } else return; }
            }
            if (msg == 0x102) { if (app.Typed.Length < 200) app.Typed.Append((char)(m.WParam.ToInt64() & 0xFFFF)); return; }       // text for the pages where something is typed
            if (msg == 0x219) app.In.DevicesChanged(); if (msg == 0x112 && ((int)m.WParam.ToInt64() & 0xFFF0) == 0xF100) return;      // no Alt menu
            base.WndProc(ref m);
        }
    }

    sealed partial class App
    {
        public Online Net; public Updater Up; bool again; public readonly System.Text.StringBuilder Typed = new System.Text.StringBuilder();
        public Window Win; public Input In; public Audio Snd; public Settings Cfg; public Canvas Ui; public byte[] Rom, Prg, Chr; public string Root, RomPath; public Season Season; public Diorama Dio; public Park Park; Kit3 kit; Vista vista; bool noModern;
        /// <summary>The modern 3D style is chosen and this graphics card can do it.</summary>
        public bool ModernStyle { get { return !noModern && Cfg.Int("style3d", 0) == 0; } }
        /// <summary>The graphics card refused the modern style: go on with the 8-bit one until the program is started again.</summary>
        public void NoModern(Exception e) { noModern = true; Note("MODERN 3D IS NOT POSSIBLE ON THIS GRAPHICS CARD"); try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.txt"), DateTime.Now + "\r\n" + e); } catch (IOException) { } catch (UnauthorizedAccessException) { } } public Kit3 Kit { get { if (kit == null) kit = new Kit3(this); return kit; } }
        readonly List<Screen> stack = new List<Screen>(); IntPtr dc, rc; bool quit; Rectangle normal; public bool Full; public int NesTex; readonly int[] nesPix = new int[256 * 240]; public double Dt = 1 / 60.0, Raw, Time; public readonly Ease Ease = new Ease(); public int FrameNo; Gl.Target shot;
        public const string Retro = "The information used here was obtained free of charge from and is copyrighted by Retrosheet. Interested parties may contact Retrosheet at 20 Sunset Rd., Newark, DE 19711.";

        // -------- pages
        public void Push(Screen s) { s.Enter(this); stack.Add(s); In.Settle(); }
        public void Pop() { Screen s = Top; stack.RemoveAt(stack.Count - 1); s.Leave(); In.Settle(); if (stack.Count > 0) Top.Resume(); }
        public void Swap(Screen s) { Screen o = Top; stack.RemoveAt(stack.Count - 1); o.Leave(); Push(s); }
        /// <summary>Goes to the season page. The title screen clears the open season when it comes to the front, so it is set after that.</summary>
        public void OpenSeason(Season s) { Home(); Season = s; Push(new HubScreen()); }
        public void Home() { while (stack.Count > 1) { Screen s = Top; stack.RemoveAt(stack.Count - 1); s.Leave(); } In.Settle(); Top.Resume(); }
        public Screen Top { get { return stack[stack.Count - 1]; } }
        /// <summary>All open pages from the title page up (only to look at).</summary>
        public List<Screen> Pages { get { return stack; } }
        /// <summary>Closes the pages above this one.</summary>
        public void Down(Screen to) { if (!stack.Contains(to) || Top == to) return; while (Top != to) { Screen s = Top; stack.RemoveAt(stack.Count - 1); s.Leave(); } In.Settle(); Top.Resume(); }
        public void Quit() { quit = true; }
        /// <summary>Closes the program and starts it again: a fetched update is put in place on the way.</summary>
        public void Restart() { again = true; quit = true; }
        /// <summary>What goes on whatever page is in front, also while the window is minimised.</summary>
        void Always(bool away) { Net.Poll(); Up.Hold = Net.Live != null; for (int i = stack.Count - 1; i >= 0; i--) if (i < stack.Count) { Screen s = stack[i]; try { s.Always(away); } catch (Exception e) { if (!Net.Survive(e, s)) throw; } } }
        /// <summary>We are somewhere in MULTIPLAYER or in a shared season.</summary>
        bool Shared { get { return Net.InUse || stack.Count > 1 && stack[1] is OnlineScreen; } }
#if TEST
        /// <summary>The page with this name fails once ("Page 3": three times in a row); also "Poll" and "Count".</summary>
        public static string Boom = "";
        void Bang(Screen s) { string[] p = Boom.Split(' '); if (s != Top || s.GetType().Name != p[0]) return; int n = p.Length < 2 ? 1 : int.Parse(p[1]); Boom = n > 1 ? p[0] + " " + (n - 1) : ""; throw new InvalidOperationException("test"); }
#else
        void Bang(Screen s) { }
#endif
        /// <summary>The league of a year, or the teams of the custom cartridge that has this number; null: that cartridge is not on this PC.</summary>
        public League OpenLeague(int year) { if (year != 1986 && year != 1987) return Custom != null && Custom.Id == year && Custom.Problem == "" ? Custom.Open() : null; return League.Load(Path.Combine(Path.Combine(Root, "data"), year + ".txt"), Prg); }
        
#if TEST
        public string SaveDir { get { return Environment.GetEnvironmentVariable("RBI_SAVES"); } }
#else
        public string SaveDir { get { return Path.Combine(Root, "saves"); } }
#endif
        public bool SaveSeason()
        {
            if (Season != null && Season.Shared != null) return Net.Save();
            if (Season == null || closing && Season.Replaced) return false;
            try { Directory.CreateDirectory(SaveDir); if (Season.FileName == null) { string b = Season.Lg.Year + "-" + Season.Lg.Teams[Season.UserTeam].Abbr; int k = 1; string p; do { p = Path.Combine(SaveDir, b + (k > 1 ? "-" + k : "") + ".rbi"); k++; } while (File.Exists(p)); Season.FileName = p; } Season.Save(Season.FileName); Cfg.Set("last", Path.GetFileName(Season.FileName)); Cfg.Save(); return true; }
            catch (IOException e) { Note("COULD NOT SAVE: " + e.Message); } catch (UnauthorizedAccessException e) { Note("COULD NOT SAVE: " + e.Message); } return false;
        }
        public Season LoadSeason(string path) { return Season.Load(path, OpenLeague); }
        public void Note(string s) { In.Toast = s.ToUpperInvariant(); In.ToastUntil = In.Now + (Shared ? Math.Max(3.5, s.Length * .11) : 3.5); }

        public void ToggleFull() { SetFull(!Full); Cfg.Set("fullscreen", Full); Cfg.Save(); }
        public void SetFull(bool f)
        {
            if (f == Full) return; Full = f; if (f) { normal = Win.Bounds; Win.FormBorderStyle = FormBorderStyle.None; Win.Bounds = System.Windows.Forms.Screen.FromControl(Win).Bounds; Win.TopMost = false; } else { Win.FormBorderStyle = FormBorderStyle.Sizable; Win.Bounds = normal; }
        }

        /// <summary>Upload the console picture.</summary>
        public void NesPicture(Ppu p) { byte[] f = p.Frame; for (int i = 0; i < f.Length; i++) nesPix[i] = Ppu.Rgb[f[i]] | unchecked((int)0xFF000000); Gl.Update(NesTex, 256, 240, nesPix); }

        /// <summary>The custom cartridge that was chosen (CustomScreen), null: none.</summary>
        public Custom Custom { get { if (!sought) { sought = true; PlayerIndex.Path = Path.Combine(Path.Combine(Root, "data"), "players.dat"); string f = Cfg.Get("customrom", ""); if (f != "" && f.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && File.Exists(Path.Combine(CustomDir, f))) try { custom = Custom.Read(Path.Combine(CustomDir, f), Known); } catch (Exception) { } } return custom; } set { custom = value; sought = true; Cfg.Set("customrom", value == null ? "" : Path.GetFileName(value.File)); Cfg.Save(); } } Custom custom; bool sought;
        public string CustomDir { get { return Path.Combine(Root, "custom roms"); } } public League[] Known { get { PlayerIndex.Path = Path.Combine(Path.Combine(Root, "data"), "players.dat"); return new League[] { OpenLeague(1986), OpenLeague(1987) }; } }
        /// <summary>The next choice of SEASON on the pages for exhibitions: 1986, 1987, and the custom cartridge's teams if there is one.</summary>
        public int NextYear(int key, int d) { List<int> l = new List<int>(new int[] { 1986, 1987 }); if (Custom != null && Custom.Problem == "") l.Add(Custom.Id); int i = l.IndexOf(key); return l[((i < 0 ? 0 : i) + d + l.Count) % l.Count]; }
        public string YearName(int key) { return key == 1986 || key == 1987 ? key.ToString() : Custom != null && Custom.Id == key ? "ROM: " + Canvas.Cut(Custom.Name.ToUpperInvariant(), 18) : "A CUSTOM ROM"; }
        static string FindRom(string root)
        {
            foreach (string f in Directory.GetFiles(root, "*.nes")) { try { byte[] b = File.ReadAllBytes(f); if (IsRbi(b) && RbiSeason.Nes.Ns7.Crc(new RbiSeason.Nes.Cart(b).Prg) == 0x42607A97) return f; } catch (IOException) { } catch (InvalidDataException) { } }      // the untouched cartridge first, in case a changed one lies beside it
            foreach (string f in Directory.GetFiles(root, "*.nes")) { try { byte[] b = File.ReadAllBytes(f); if (IsRbi(b)) return f; } catch (IOException) { } } return null;
        }
        static bool IsRbi(byte[] b)
        {   // recognise the game by its roster table: Pettis leads off for California
            if (b.Length < 16 + 65536 + 32768 || b[0] != 'N' || b[1] != 'E' || b[4] != 4) return false; byte[] name = { 0x19, 0x2C, 0x3B, 0x3B, 0x30, 0x3A }; for (int i = 0; i < 6; i++) if (b[16 + 1 + i] != name[i]) return false; return true;
        }

        /// <summary>The folder with "data" in it: this one or one above it; null: there is none.</summary>
        static string Home(string dir) { while (dir != null && !Directory.Exists(Path.Combine(dir, "data"))) { DirectoryInfo d = new DirectoryInfo(dir).Parent; dir = d == null ? null : d.FullName; } return dir; }
        void Open(string[] args)
        {
#if TEST
            Root = Environment.GetEnvironmentVariable("RBI_ROOT");
#else
            Root = AppDomain.CurrentDomain.BaseDirectory;
#endif
            Root = Home(Root);
            if (Root == null) throw new FileNotFoundException("The data folder is missing. Keep RBI Season.exe in the same folder as \"data\".");
            RomPath = FindRom(Root); if (RomPath == null) throw new FileNotFoundException("Put your R.B.I. Baseball (USA) .nes file in:\n" + Root); Rom = File.ReadAllBytes(RomPath); Prg = new byte[65536]; Buffer.BlockCopy(Rom, 16, Prg, 0, 65536); Chr = new byte[32768]; Buffer.BlockCopy(Rom, 16 + 65536, Chr, 0, 32768);
            
#if TEST
            Cfg = new Settings(Path.Combine(SaveDir, "settings.ini"));
#else
            Cfg = new Settings(Path.Combine(Root, "settings.ini"));
#endif
            In = new Input(Cfg); Net = new Online(this);
#if TEST
            Up = new Updater(Root, Environment.GetEnvironmentVariable("RBI_UPDATE") ?? "", "");
#else
            Up = new Updater(Root, Net.Relay, Net.Key);
#endif
            Up.Look();
            Win = new Window(this); Win.Text = "R.B.I. Baseball Season"; Win.StartPosition = FormStartPosition.CenterScreen; Win.ClientSize = new Size(1280, 720); Rectangle area = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; if (area.Width >= 2300 && area.Height >= 1240) Win.ClientSize = new Size(1920, 1080); Win.MinimumSize = new Size(660, 400); Win.BackColor = Color.Black; Win.KeyPreview = true;
            try { Win.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
            Win.FormClosing += delegate(object o, FormClosingEventArgs e) { quit = true; if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true; }; Win.Deactivate += delegate { Array.Clear(In.Keys, 0, 256); };
            Win.MouseMove += delegate(object o, MouseEventArgs e) { Point(e); In.MouseMoved = true; }; Win.MouseDown += delegate(object o, MouseEventArgs e) { Point(e); if (e.Button == MouseButtons.Left) In.Click = true; if (e.Button == MouseButtons.Right) In.RightClick = true; }; Win.MouseWheel += delegate(object o, MouseEventArgs e) { In.Wheel += e.Delta / 120; };
            Win.CreateControl(); IntPtr hw = Win.Handle; dc = Native.GetDC(hw); Native.PixelFormatDescriptor pf = new Native.PixelFormatDescriptor(); pf.Size = 40; pf.Version = 1; pf.Flags = 0x25; pf.ColorBits = 32; pf.Depth = 24; int fmt = Native.ChoosePixelFormat(dc, ref pf); if (fmt == 0 || !Native.SetPixelFormat(dc, fmt, ref pf)) throw new NotSupportedException("Could not set up the display.");
            rc = Native.wglCreateContext(dc); if (rc == IntPtr.Zero || !Native.wglMakeCurrent(dc, rc)) throw new NotSupportedException("Could not start OpenGL."); Gl.Load();
            Ui = new Canvas(Chr, In); NesTex = Gl.Texture(256, 240, nesPix, true, false, false); Snd = new Audio(); Snd.Volume = Cfg.Int("volume", 70) / 100f; Dio = new Diorama(this); Park = new Park(Rom);
            if (Cfg.Bool("view3d", false)) Snd.Prepare(Cfg.Int("music", 2));      // the band is ready long before the first game
        }
        void Point(MouseEventArgs e) { float[] b = Canvas.Fit(Math.Max(1, Win.ClientSize.Width), Math.Max(1, Win.ClientSize.Height), Canvas.W, Canvas.H); In.MouseX = (int)((e.X - b[0]) / b[2] * Canvas.W); In.MouseY = (int)((e.Y - b[1]) / b[3] * Canvas.H); }

        public void BindOut(int w, int h) { if (shot != null) shot.Bind(); else Gl.BindScreen(w, h); }

        /// <summary>Has the machine code and the tables of these classes made now instead of at their first use.</summary>
        static void Ready(params Type[] all)
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (Type t in all)
            {
                System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(t.TypeHandle);
                foreach (System.Reflection.MemberInfo q in t.GetMembers(f)) { System.Reflection.MethodBase m = q as System.Reflection.MethodBase; if (m != null && !m.IsAbstract && !m.ContainsGenericParameters) try { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch (Exception) { } }
            }
        }
        bool warm;
        /// <summary>Before a game: makes the modern view's shaders and models and draws one small picture with them (the game covers it at once), so that the first change to 3D does not stop the play.</summary>
        public void Warm() { if (warm || !ModernStyle || vista != null) return; warm = true; try { vista = new Vista(); vista.Draw(this, 320, 180, 1); Ready(typeof(Modern), typeof(Moves), typeof(Poses), typeof(Rig), typeof(Body), typeof(Fx), typeof(Hud), typeof(GameState), typeof(Sight), typeof(Defence), typeof(Scout), typeof(Flight), typeof(Overlay), typeof(Pen), typeof(Roll), typeof(Jersey), typeof(Lettering)); } catch (Exception e) { vista = null; kit = null; if (Cfg.Bool("view3d", false)) NoModern(e); } }

        void Step(int w, int h)
        {
            FrameNo++; Time += Dt; In.Poll(); Always(false); int from = stack.Count - 1; while (from > 0 && stack[from].Overlay) from--;
            Screen active = Top; for (int i = from; i < stack.Count; i++) { Screen s = stack[i]; try { Bang(s); s.Frame(Ui, s == active && s == Top); } catch (Exception e) { if (!Net.Survive(e, s)) throw; break; } if (Top != active) break; }
            if (In.Now < In.ToastUntil) { string t = Canvas.Cut(In.Toast, 76); float tw = t.Length * 8 + 16, ty = Shared && !(Top is PlayScreen) ? 4 : 28; Ui.Rect(320 - tw / 2, ty, tw, 15, Ink.Deep); Ui.Box(320 - tw / 2, ty, tw, 15, Ink.Gold); Ui.TextC(t, 320, ty + 4, Ink.Text); }       // on the pages of multiplayer in the title bar: below it are tabs and the first line
            int f2 = stack.Count - 1; while (f2 > 0 && stack[f2].Overlay) f2--; if (!stack[f2].Scene(w, h)) { bool done = false; if (Cfg.Bool("view3d", false) && ModernStyle) try { if (vista == null) vista = new Vista(); vista.Draw(this, w, h, .42f); done = true; } catch (Exception e) { NoModern(e); } if (!done) Park.Backdrop(this, w, h); }
            Ui.Flush(); BindOut(w, h); Ui.Composite(w, h); In.EndFrame(); Typed.Length = 0;
#if TEST
            if (FrameNo % 4 == 0) glFinish(); Paced();       // nothing is shown here, so nothing else makes the test program wait for the graphics card
#endif
        }

        public void Run(string[] args)
        {
            Open(args); Push(new TitleScreen()); if (RunTests(args)) { Close(); return; }
            if (Array.IndexOf(args, "updated") >= 0) Note("THIS IS NOW VERSION " + Release.Number);
            Win.Show(); Win.Activate(); SetFull(Cfg.Bool("fullscreen", false)); Gl.SwapInterval(1); Stopwatch sw = Stopwatch.StartNew(); double last = 0;
            while (!quit)
            {
                Application.DoEvents(); if (quit) break; int w = Win.ClientSize.Width, h = Win.ClientSize.Height; if (w < 16 || h < 16 || Win.WindowState == FormWindowState.Minimized) { Thread.Sleep(30); Time += sw.Elapsed.TotalSeconds - last; last = sw.Elapsed.TotalSeconds; Always(true); continue; }
                double now = sw.Elapsed.TotalSeconds; Raw = now - last; Dt = Math.Min(.1, Raw); if (Dt < .002) { Thread.Sleep(2); continue; } last = now;
                Step(w, h); Native.SwapBuffers(dc);
            }
            Close();
        }
        bool closing;                                      // the window is being closed: a season file that somebody else has written since is left alone
        void Close() { closing = true; Win.Hide(); Net.Rescue(); while (stack.Count > 0) { Screen s = Top; stack.RemoveAt(stack.Count - 1); s.Leave(); } Net.Dispose(); Cfg.Save(); Snd.Dispose(); Native.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero); Native.wglDeleteContext(rc); Win.Dispose(); }

#if !TEST
        public readonly bool ForceFast = false; bool RunTests(string[] a) { return false; }
#endif

        [STAThread]
        static int Main(string[] args)
        {
            Native.SetProcessDPIAware(); Native.timeBeginPeriod(1); Application.EnableVisualStyles();
#if TEST
            new App().Run(args); return 0;
#else
            if (Updater.Install(Home(AppDomain.CurrentDomain.BaseDirectory), args)) return 0;
            App app = new App(); try { app.Run(args); if (app.again) Process.Start(new ProcessStartInfo(Application.ExecutablePath, "after:" + Process.GetCurrentProcess().Id) { UseShellExecute = false }).Dispose(); return 0; }
            catch (Exception e)
            {
                if (app.Net != null) app.Net.Rescue();
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.txt"), DateTime.Now + "\r\n" + e); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                MessageBox.Show(e is FileNotFoundException || e is NotSupportedException ? e.Message : "Something went wrong and the game has to close.\nDetails were written to error.txt.\n\n" + e.Message, "R.B.I. Baseball Season", MessageBoxButtons.OK, MessageBoxIcon.Error); if (app.Up != null) { app.Up.Hold = false; app.Up.Wait(60000); } return 1;
            }
#endif
        }
    }
}

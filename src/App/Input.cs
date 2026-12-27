using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>Everything a button can be bound to.</summary>
    enum Act { Up, Down, Left, Right, A, B, Start, Select, Fast, View, Menu }

    /// <summary>A keyboard half or a controller, with its own bindings (two per action).</summary>
    abstract class Device
    {
        public const int Acts = 11; public string Key, Name; public bool Connected; public int Player; int home; public readonly int[,] Bind = new int[Acts, 2];
        public abstract int[,] Defaults(); public abstract bool Down(int code); public abstract string CodeName(int code);
        /// <summary>A code that is down now and was not down in the snapshot, or -1.</summary>
        public abstract int Newly(HashSet<int> before); public abstract HashSet<int> Snapshot();
        public bool Held(Act a) { int i = (int)a; return (Bind[i, 0] >= 0 && Down(Bind[i, 0])) || (Bind[i, 1] >= 0 && Down(Bind[i, 1])); }
        public string BindText(Act a) { int i = (int)a; string s = Bind[i, 0] >= 0 ? CodeName(Bind[i, 0]) : ""; if (Bind[i, 1] >= 0) s += (s == "" ? "" : " / ") + CodeName(Bind[i, 1]); return s == "" ? "-" : s; }
        public void Reset() { int[,] d = Defaults(); for (int i = 0; i < Acts; i++) { Bind[i, 0] = d[i, 0]; Bind[i, 1] = d[i, 1]; } Player = home; }
        /// <summary>Bind a code to an action. It leaves any other action that was using it.</summary>
        public void Assign(Act a, int code)
        {
            for (int i = 0; i < Acts; i++) for (int k = 0; k < 2; k++) if (Bind[i, k] == code) Bind[i, k] = -1;
            int n = (int)a; if (Bind[n, 0] >= 0) Bind[n, 1] = Bind[n, 0]; Bind[n, 0] = code;
        }
        /// <summary>Takes a code away from whatever uses it. True if something did.</summary>
        public bool Drop(int code) { bool r = false; for (int i = 0; i < Acts; i++) for (int k = 0; k < 2; k++) if (Bind[i, k] == code) { Bind[i, k] = -1; r = true; } return r; }
        public int Drain;       // buttons (bits, Act) still held since a menu was open: the game does not see them until they are let go
        public bool Free(Act a) { bool h = Held(a); int bit = 1 << (int)a; if (!h) Drain &= ~bit; return h && (Drain & bit) == 0; }
        public void Clear(Act a) { Bind[(int)a, 0] = Bind[(int)a, 1] = -1; }
        public void Load(Settings s, int player)
        {
            home = player; Reset(); Player = s.Int("player." + Key, player); string[] f = s.Get("bind." + Key, "").Split(','); if (f.Length != Acts * 2) return;
            for (int i = 0; i < Acts * 2; i++) { int v; if (int.TryParse(f[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) Bind[i / 2, i % 2] = v; }
        }
        public void Save(Settings s) { StringBuilder b = new StringBuilder(); for (int i = 0; i < Acts * 2; i++) b.Append(i > 0 ? "," : "").Append(Bind[i / 2, i % 2].ToString(CultureInfo.InvariantCulture)); s.Set("bind." + Key, b.ToString()); s.Set("player." + Key, Player); }
    }

    sealed class KeyboardHalf : Device
    {
        readonly bool[] keys; readonly bool second;
        public KeyboardHalf(bool[] k, bool second) { keys = k; this.second = second; Key = second ? "KEYBOARD2" : "KEYBOARD1"; Name = second ? "KEYBOARD (PLAYER 2)" : "KEYBOARD"; Connected = true; }
        static int K(Keys k) { return (int)k; }
        public override int[,] Defaults()
        {
            return second ? new int[,] { { K(Keys.W), -1 }, { K(Keys.S), -1 }, { K(Keys.A), -1 }, { K(Keys.D), -1 }, { K(Keys.H), -1 }, { K(Keys.G), -1 }, { K(Keys.D1), -1 }, { K(Keys.D2), -1 }, { -1, -1 }, { -1, -1 }, { -1, -1 } }
                : new int[,] { { K(Keys.Up), -1 }, { K(Keys.Down), -1 }, { K(Keys.Left), -1 }, { K(Keys.Right), -1 }, { K(Keys.X), K(Keys.Space) }, { K(Keys.Z), -1 }, { K(Keys.Enter), -1 }, { K(Keys.Back), -1 }, { K(Keys.Tab), -1 }, { K(Keys.V), -1 }, { K(Keys.Escape), -1 } };
        }
        public override bool Down(int c) { return c >= 0 && c < 256 && keys[c]; }
        public override HashSet<int> Snapshot() { HashSet<int> h = new HashSet<int>(); for (int i = 0; i < 256; i++) if (keys[i]) h.Add(i); return h; }
        public override int Newly(HashSet<int> b) { for (int i = 7; i < 256; i++) if (keys[i] && !b.Contains(i) && i != 27) return i; return -1; }
        public override string CodeName(int c)
        {
            Keys k = (Keys)c; if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString(); if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "NUM " + (k - Keys.NumPad0);
            switch (k) { case Keys.Back: return "BACKSPACE"; case Keys.Return: return "ENTER"; case Keys.Escape: return "ESC"; case Keys.ShiftKey: return "SHIFT"; case Keys.ControlKey: return "CTRL"; case Keys.Menu: return "ALT"; case Keys.Prior: return "PG UP"; case Keys.Next: return "PG DN"; case Keys.Oemcomma: return "COMMA"; case Keys.OemPeriod: return "PERIOD"; case Keys.OemMinus: return "MINUS"; case Keys.Oemplus: return "EQUALS"; }
            return k.ToString().ToUpperInvariant().Replace("OEM", "KEY ");
        }
    }

    /// <summary>Xbox-style pads (and anything that emulates one).</summary>
    sealed class XPad : Device
    {
        static Native.XInputGetStateFn get; static bool tried; readonly int slot; int bits, wait; bool both;
        static readonly string[] Names = { "PAD UP", "PAD DOWN", "PAD LEFT", "PAD RIGHT", "MENU", "VIEW", "STICK CLICK", "R-STICK CLICK", "LB", "RB", "", "", "A", "B", "X", "Y", "LT", "RT", "STICK UP", "STICK DOWN", "STICK LEFT", "STICK RIGHT", "R-STICK UP", "R-STICK DOWN", "R-STICK LEFT", "R-STICK RIGHT" };
        static readonly string[] NesNames = { "UP", "DOWN", "LEFT", "RIGHT", "START", "START + SELECT", "", "", "SELECT", "", "", "", "A", "B" };
        public XPad(int slot) { this.slot = slot; Key = "XINPUT" + (slot + 1); Name = "XBOX CONTROLLER " + (slot + 1); }
        /// <summary>0 not known yet, 1 Xbox, 2 NES. Many NES pads and adapters tell Windows that they are an Xbox 360 pad, so nobody can see the difference: the player is asked once.</summary>
        public int Kind { get; private set; } bool Nes { get { return Kind == 2; } }
        /// <summary>An NES pad has its own name and its own bindings, kept apart from those of an Xbox pad in the same place.</summary>
        public void Be(int kind, Settings s, int player) { Kind = kind; Key = (Nes ? "NESPAD" : "XINPUT") + (slot + 1); Name = (Nes ? "NES CONTROLLER " : "XBOX CONTROLLER ") + (slot + 1); Load(s, player); }
        public int Slot { get { return slot; } }
        /// <summary>An NES pad's A arrives as Xbox B and its B as Xbox A (they sit in the same places), Select as VIEW. Here A is A and B is B again, Select is LB (page up in the menus), and Start and Select together are the game menu.</summary>
        int FromNes(int b)
        {
            int r = b & 15; if ((b & 1 << 13) != 0) r |= 1 << 12; if ((b & 1 << 12) != 0) r |= 1 << 13; bool st = (b & 16) != 0, se = (b & 32) != 0; if (st && se) both = true; else if (!st && !se) both = false;
            if (st && se) r |= 32; else if (!both) { if (st) r |= 16; if (se) r |= 1 << 8; } return r;       // after the menu was called, letting go of one of the two first does nothing
        }
        static bool Ready()
        {
            if (!tried) { tried = true; foreach (string n in new string[] { "xinput1_4.dll", "xinput1_3.dll", "xinput9_1_0.dll" }) { IntPtr m = Native.LoadLibrary(n); if (m == IntPtr.Zero) continue; IntPtr p = Native.GetProcAddress(m, "XInputGetState"); if (p == IntPtr.Zero) continue; get = (Native.XInputGetStateFn)Marshal.GetDelegateForFunctionPointer(p, typeof(Native.XInputGetStateFn)); break; } }
            return get != null;
        }
        public void Hurry() { wait = 0; }
        /// <summary>The buttons for the menus: up down left right, select, back, X, Y, page up, page down. On pads with the Nintendo layout the button marked A arrives as Xbox B (and X as Y); whoever has put the game's A there and its B on Xbox A has such a pad, and then the menus use the same buttons.</summary>
        public int[] MenuCodes { get { return Has(Act.A, 13) && !Has(Act.A, 12) && Has(Act.B, 12) ? new int[] { 0, 1, 2, 3, 13, 12, 15, 14, 8, 9 } : new int[] { 0, 1, 2, 3, 12, 13, 14, 15, 8, 9 }; } }
        bool Has(Act a, int code) { return Bind[(int)a, 0] == code || Bind[(int)a, 1] == code; }
        public bool Poll()
        {   // empty slots are slow to query, so only look at them every couple of seconds
            if (!Connected && wait-- > 0) return false; Native.XState s; if (!Ready() || get(slot, out s) != 0) { bool was = Connected; Connected = false; bits = 0; wait = 110 + slot * 17; return was; }
            int b = Nes ? FromNes(s.Buttons) : s.Buttons; if (s.LT > 60) b |= 1 << 16; if (s.RT > 60) b |= 1 << 17; b |= Stick(s.LX, s.LY, 18) | Stick(s.RX, s.RY, 22); bits = b; bool fresh = !Connected; Connected = true; return fresh;
        }
        static int Stick(int x, int y, int at) { double r = Math.Sqrt((double)x * x + (double)y * y); if (r < 13000) return 0; int b = 0; if (y > r * .42) b |= 1 << at; if (y < -r * .42) b |= 2 << at; if (x < -r * .42) b |= 4 << at; if (x > r * .42) b |= 8 << at; return b; }
        public override int[,] Defaults() { if (Nes) return new int[,] { { 0, -1 }, { 1, -1 }, { 2, -1 }, { 3, -1 }, { 12, -1 }, { 13, -1 }, { 4, -1 }, { 8, -1 }, { -1, -1 }, { -1, -1 }, { 5, -1 } }; return new int[,] { { 0, 18 }, { 1, 19 }, { 2, 20 }, { 3, 21 }, { 12, -1 }, { 14, 13 }, { 4, -1 }, { 8, -1 }, { 17, -1 }, { 15, -1 }, { 5, -1 } }; }
        public override bool Down(int c) { return Connected && c >= 0 && c < 26 && (bits >> c & 1) != 0; }
        public override HashSet<int> Snapshot() { HashSet<int> h = new HashSet<int>(); for (int i = 0; i < 26; i++) if (Down(i)) h.Add(i); return h; }
        public override int Newly(HashSet<int> b) { for (int i = 0; i < 26; i++) if (Down(i) && !b.Contains(i)) return i; return -1; }
        public override string CodeName(int c) { string[] n = Nes && c < NesNames.Length ? NesNames : Names; return c >= 0 && c < n.Length ? n[c] : "?"; }
    }

    /// <summary>Any other game controller Windows knows about: PlayStation, Switch, USB retro pads, arcade sticks.</summary>
    sealed class Joystick : Device
    {
        public readonly int Id; readonly Native.JoyCaps caps; readonly bool sony; readonly double[] rest = new double[6], pos = new double[6]; int buttons, pov = -1, wait, warm;
        public Joystick(int id, Native.JoyCaps c, string key, string name) { Id = id; caps = c; Key = key; Name = name; sony = c.Mid == 0x054C; }
        public void Hurry() { wait = 0; }
        public bool Poll()
        {
            if (!Connected && wait-- > 0) return false; Native.JoyInfoEx j = new Native.JoyInfoEx(); j.Size = (uint)Marshal.SizeOf(typeof(Native.JoyInfoEx)); j.Flags = 0xFF;
            if (Native.joyGetPosEx((uint)Id, ref j) != 0) { bool was = Connected; Connected = false; buttons = 0; pov = -1; warm = 0; wait = 120; return was; } return Feed(j);
        }
        /// <summary>Take one reading from the driver. Returns true when the controller has just appeared.</summary>
        public bool Feed(Native.JoyInfoEx j)
        {
            buttons = (int)j.Buttons; pov = j.Pov > 36000 ? -1 : (int)j.Pov; uint[] v = { j.X, j.Y, j.Z, j.R, j.U, j.V }, lo = { caps.Xmin, caps.Ymin, caps.Zmin, caps.Rmin, caps.Umin, caps.Vmin }, hi = { caps.Xmax, caps.Ymax, caps.Zmax, caps.Rmax, caps.Umax, caps.Vmax };
            for (int i = 0; i < 6; i++) { double r = (double)hi[i] - lo[i]; pos[i] = r <= 0 || !HasAxis(i) ? 0 : (v[i] - (double)lo[i]) / r * 2 - 1; if (warm < 6) rest[i] = Math.Abs(pos[i]) < .4 ? 0 : pos[i]; }     // triggers rest at one end
            warm++; bool fresh = !Connected; Connected = true; return fresh;
        }
        bool HasAxis(int i) { return i < 2 || (caps.Caps & (1u << (i - 2))) != 0; }
        public override int[,] Defaults() { return new int[,] { { 200, 102 }, { 202, 103 }, { 203, 100 }, { 201, 101 }, { 1, -1 }, { 0, 2 }, { 9, -1 }, { 4, -1 }, { 7, -1 }, { 3, -1 }, { 8, -1 } }; }
        public override bool Down(int c)
        {
            if (!Connected || c < 0) return false; if (c < 32) return (buttons >> c & 1) != 0;
            if (c >= 100 && c < 112) { int a = (c - 100) / 2; double d = pos[a] - rest[a]; return (c & 1) != 0 ? d > .5 : d < -.5; }
            if (c >= 200 && c < 204 && pov >= 0) { int d = Math.Abs(pov - (c - 200) * 9000); if (d > 18000) d = 36000 - d; return d <= 4500; } return false;
        }
        public override HashSet<int> Snapshot() { HashSet<int> h = new HashSet<int>(); foreach (int c in Codes()) if (Down(c)) h.Add(c); return h; }
        public override int Newly(HashSet<int> b) { foreach (int c in Codes()) if (Down(c) && !b.Contains(c)) return c; return -1; }
        static IEnumerable<int> Codes() { for (int i = 200; i < 204; i++) yield return i; for (int i = 0; i < 32; i++) yield return i; for (int i = 100; i < 112; i++) yield return i; }
        public override string CodeName(int c)
        {
            string[] ps = { "SQUARE", "CROSS", "CIRCLE", "TRIANGLE", "L1", "R1", "L2", "R2", "SHARE", "OPTIONS", "L3", "R3", "PS", "TOUCHPAD" }, ax = { "X", "Y", "Z", "R", "U", "V" }, pv = { "UP", "RIGHT", "DOWN", "LEFT" };
            if (c >= 32 && c < 100 || c >= 112 && c < 200) return "?"; if (c < 32) return sony && c < ps.Length ? ps[c] : "BUTTON " + (c + 1); if (c >= 200) return "PAD " + pv[(c - 200) & 3]; int a = (c - 100) / 2; if (a == 0) return (c & 1) != 0 ? "STICK RIGHT" : "STICK LEFT"; if (a == 1) return (c & 1) != 0 ? "STICK DOWN" : "STICK UP"; return "AXIS " + ax[a] + ((c & 1) != 0 ? "+" : "-");
        }
    }

    /// <summary>Menu commands for this frame, whichever device they came from.</summary>
    struct Nav { public bool Up, Down, Left, Right, Ok, Back, Alt, Alt2, PageUp, PageDown, Any; }

    sealed class Input
    {
        public readonly bool[] Keys = new bool[256]; readonly bool[] old = new bool[256]; public readonly KeyboardHalf Key1, Key2; public readonly XPad[] Pads = new XPad[4]; public readonly List<Joystick> Joys = new List<Joystick>();
        public Nav Nav; public bool PadLast; readonly Settings cfg; readonly Stopwatch clock = Stopwatch.StartNew(); readonly double[] next = new double[4]; readonly bool[] navOld = new bool[12]; readonly bool[,] actOld = new bool[2, Device.Acts]; public readonly bool[] ActHit = new bool[Device.Acts];
        // mouse, in canvas pixels
        public int MouseX = -1, MouseY = -1, Wheel; public bool Click, RightClick, MouseMoved; public string Toast; public double ToastUntil; int scan; bool first = true;
        public Pad Script1, Script2; public Nav ScriptNav; public bool Scripted;            // used by the test driver

        public Input(Settings s) { cfg = s; Key1 = new KeyboardHalf(Keys, false); Key2 = new KeyboardHalf(Keys, true); Key1.Load(s, 0); Key2.Load(s, 1); for (int i = 0; i < 4; i++) { Pads[i] = new XPad(i); Pads[i].Be(s.Int("padkind" + (i + 1), 0), s, i == 1 ? 1 : 0); } FindJoysticks(); }
        public double Now { get { return clock.Elapsed.TotalSeconds; } }
        public List<Device> All() { List<Device> l = new List<Device>(); l.Add(Key1); l.Add(Key2); foreach (XPad p in Pads) if (p.Connected) l.Add(p); foreach (Joystick j in Joys) if (j.Connected) l.Add(j); return l; }
        public bool AnyPad { get { foreach (XPad p in Pads) if (p.Connected) return true; foreach (Joystick j in Joys) if (j.Connected) return true; return false; } }
        /// <summary>Windows said the set of devices changed.</summary>
        public void DevicesChanged() { scan = 20; }

        void FindJoysticks()
        {
            HashSet<string> xinput = XInputIds(); Native.joyConfigChanged(0); List<Joystick> keep = new List<Joystick>(); Dictionary<string, int> dup = new Dictionary<string, int>();
            uint n = Native.joyGetNumDevs(); if (n > 16) n = 16;
            for (int id = 0; id < n; id++)
            {
                Native.JoyInfoEx probe = new Native.JoyInfoEx(); probe.Size = (uint)Marshal.SizeOf(typeof(Native.JoyInfoEx)); probe.Flags = 0xFF; if (Native.joyGetPosEx((uint)id, ref probe) != 0) continue;
                Native.JoyCaps c; if (Native.joyGetDevCapsW((IntPtr)id, out c, Marshal.SizeOf(typeof(Native.JoyCaps))) != 0) continue; string vp = c.Mid.ToString("X4") + ":" + c.Pid.ToString("X4"); if (xinput.Contains(vp)) continue;
                int k; dup.TryGetValue(vp, out k); dup[vp] = k + 1; string key = "JOY:" + vp + (k > 0 ? "#" + (k + 1) : ""); Joystick j = Joys.Find(delegate(Joystick o) { return o.Id == id && o.Key == key; });
                if (j == null) { j = new Joystick(id, c, key, OemName(c)); int player = 0; foreach (XPad p in Pads) if (p.Connected) player = 1; if (keep.Count > 0) player = 1; j.Load(cfg, player); } keep.Add(j);
            }
            foreach (Joystick j in Joys) if (!keep.Contains(j) && j.Connected) Say(j.Name + " DISCONNECTED"); Joys.Clear(); Joys.AddRange(keep);
        }
        static HashSet<string> XInputIds()
        {   // XInput pads carry "IG_" in their device path
            HashSet<string> r = new HashSet<string>(); uint n = 0, sz = (uint)Marshal.SizeOf(typeof(Native.RawDevice)); Native.GetRawInputDeviceList(null, ref n, sz); if (n == 0) return r; Native.RawDevice[] l = new Native.RawDevice[n]; uint got = Native.GetRawInputDeviceList(l, ref n, sz); if (got == uint.MaxValue) return r;
            for (int i = 0; i < got; i++) { if (l[i].Type != 2) continue; StringBuilder sb = new StringBuilder(512); uint len = 512; Native.GetRawInputDeviceInfoW(l[i].Handle, 0x20000007, sb, ref len); string p = sb.ToString().ToUpperInvariant(); int v = p.IndexOf("VID_"), d = p.IndexOf("PID_"); if (p.Contains("IG_") && v >= 0 && d >= 0 && p.Length >= Math.Max(v, d) + 8) r.Add(p.Substring(v + 4, 4) + ":" + p.Substring(d + 4, 4)); }
            return r;
        }
        static string OemName(Native.JoyCaps c)
        {
            if (c.Mid == 0x054C) { if (c.Pid == 0x0CE6 || c.Pid == 0x0DF2) return "PLAYSTATION 5 CONTROLLER"; if (c.Pid == 0x05C4 || c.Pid == 0x09CC || c.Pid == 0x0BA0) return "PLAYSTATION 4 CONTROLLER"; } if (c.Mid == 0x057E && c.Pid == 0x2009) return "SWITCH PRO CONTROLLER";
            string sub = "System\\CurrentControlSet\\Control\\MediaProperties\\PrivateProperties\\Joystick\\OEM\\VID_" + c.Mid.ToString("X4") + "&PID_" + c.Pid.ToString("X4");
            foreach (RegistryKey root in new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine }) try { using (RegistryKey k = root.OpenSubKey(sub)) { string s = k == null ? null : k.GetValue("OEMName") as string; if (!string.IsNullOrEmpty(s)) return (s.Length > 34 ? s.Substring(0, 34) : s).ToUpperInvariant(); } } catch (System.Security.SecurityException) { } catch (UnauthorizedAccessException) { }
            return "GAME CONTROLLER " + c.Mid.ToString("X4") + ":" + c.Pid.ToString("X4");
        }
        /// <summary>The player has said what kind of controller this is (1 Xbox, 2 NES).</summary>
        public void SetKind(XPad p, int kind) { if (p.Connected) p.Save(cfg); cfg.Set("padkind" + (p.Slot + 1), kind); p.Be(kind, cfg, p.Slot == 1 ? 1 : 0); cfg.Save(); Settle(); }
        void Say(string s) { Toast = s; ToastUntil = Now + 3.5; }
        public void SaveBindings() { Key1.Save(cfg); Key2.Save(cfg); foreach (XPad p in Pads) if (p.Connected) p.Save(cfg); foreach (Joystick j in Joys) j.Save(cfg); cfg.Save(); }

        public void Poll()
        {
            if (scan > 0 && --scan == 0) { FindJoysticks(); foreach (XPad p in Pads) p.Hurry(); }
            foreach (XPad p in Pads) if (p.Poll() && !first) Say(p.Name + (p.Connected ? " CONNECTED" : " DISCONNECTED")); foreach (Joystick j in Joys) if (j.Poll() && !first) Say(j.Name + (j.Connected ? " CONNECTED" : " DISCONNECTED")); first = false;

            bool[] n = new bool[12]; bool k = false, pad = false;   // up down left right ok back alt alt2 pgup pgdn
            n[0] = Keys[38]; n[1] = Keys[40]; n[2] = Keys[37]; n[3] = Keys[39]; n[4] = Keys[13] || Keys[32]; n[5] = Keys[27] || Keys[8]; n[6] = Keys[9]; n[7] = Keys[45] || Keys[82]; n[8] = Keys[33] || Keys[81]; n[9] = Keys[34] || Keys[69]; for (int i = 0; i < 10; i++) k |= n[i];
            foreach (XPad p in Pads) if (p.Connected) { int[] c = p.MenuCodes; for (int i = 0; i < 10; i++) if (p.Down(c[i]) || (i < 4 && p.Down(18 + i)) || (i == 4 && p.Down(4))) { n[i] = true; pad = true; } }
            foreach (Joystick j in Joys) if (j.Connected) { Act[] c = { Act.Up, Act.Down, Act.Left, Act.Right, Act.A, Act.B, Act.View, Act.Menu, Act.Select, Act.Fast }; for (int i = 0; i < 10; i++) if (j.Held(c[i]) || (i == 4 && j.Held(Act.Start))) { n[i] = true; pad = true; } }
            if (pad) PadLast = true; else if (k) PadLast = false;
            bool[] hit = new bool[12]; double now = Now;
            for (int i = 0; i < 10; i++) { hit[i] = n[i] && !navOld[i]; if (i < 4) { if (hit[i]) next[i] = now + .32; else if (n[i] && now >= next[i]) { hit[i] = true; next[i] = now + .055; } } navOld[i] = n[i]; }
            Nav.Up = hit[0]; Nav.Down = hit[1]; Nav.Left = hit[2]; Nav.Right = hit[3]; Nav.Ok = hit[4]; Nav.Back = hit[5]; Nav.Alt = hit[6]; Nav.Alt2 = hit[7]; Nav.PageUp = hit[8]; Nav.PageDown = hit[9]; Nav.Any = false; foreach (bool b in hit) Nav.Any |= b;
            if (Scripted) { Nav = ScriptNav; ScriptNav = new Nav(); }
            for (int a = 0; a < Device.Acts; a++) { bool d = a == (int)Act.Menu && Keys[27];       /* Esc always opens the menu: nothing else can be put on it */ foreach (Device v in All()) d |= v.Held((Act)a); ActHit[a] = d && !actOld[0, a]; actOld[0, a] = d; }
        }
        public void EndFrame() { Click = RightClick = MouseMoved = false; Wheel = 0; }
        /// <summary>Swallow whatever is held so a button used in a menu does not leak into the game.</summary>
        public void Settle() { for (int i = 0; i < 12; i++) navOld[i] = true; for (int a = 0; a < Device.Acts; a++) { actOld[0, a] = true; ActHit[a] = false; } Nav = new Nav(); foreach (Device d in All()) { d.Drain = 0; for (int i = 0; i < 8; i++) if (d.Held((Act)i)) d.Drain |= 1 << i; } }

        public bool Held(Act a) { foreach (Device d in All()) if (d.Held(a)) return true; return false; }
        /// <summary>The console pad for a player. With one human playing, every device controls them.</summary>
        public Pad PadFor(int player, bool shared)
        {
            Pad p = player == 0 ? Script1 : Script2; if (shared) p |= player == 0 ? Script2 : Script1;
            foreach (Device d in All())
            {
                if (d.Player != player && !(shared && d.Player >= 0 && d != Key2)) continue;
                if (d.Free(Act.A)) p |= Pad.A; if (d.Free(Act.B)) p |= Pad.B; if (d.Free(Act.Start)) p |= Pad.Start; if (d.Free(Act.Select)) p |= Pad.Select;
                if (d.Free(Act.Up)) p |= Pad.Up; if (d.Free(Act.Down)) p |= Pad.Down; if (d.Free(Act.Left)) p |= Pad.Left; if (d.Free(Act.Right)) p |= Pad.Right;
            }
            if ((p & (Pad.Up | Pad.Down)) == (Pad.Up | Pad.Down)) p &= ~(Pad.Up | Pad.Down); if ((p & (Pad.Left | Pad.Right)) == (Pad.Left | Pad.Right)) p &= ~(Pad.Left | Pad.Right); return p;
        }
        public string Hint(string what)
        {
            if (what == "ok") return PadLast ? "A" : "ENTER"; if (what == "back") return PadLast ? "B" : "ESC"; if (what == "alt") return PadLast ? "X" : "TAB"; if (what == "alt2") return PadLast ? "Y" : "R"; if (what == "page") return PadLast ? "LB/RB" : "PGUP/PGDN"; return "";
        }
    }
}

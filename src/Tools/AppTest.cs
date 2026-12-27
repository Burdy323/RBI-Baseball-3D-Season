using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>Test build only: drives the real screens from a script, off-screen, and saves pictures.</summary>
    sealed partial class App
    {
        string TestDir = ""; public static string TestRow;
        public bool ForceFast; int tw = 1280, th = 720;
        bool RunTests(string[] a)
        {
            if (a.Length == 0) return false; string dir = TestDir = a[0]; Cfg.TestMode(); In.Scripted = true; shot = new Gl.Target(tw, th, 1, true, false); Snd.Volume = 0; Dt = 1 / 60.0;
            for (int k = 1; k < a.Length; k++)
            {
                string[] p = a[k].Split(':'); string v = p.Length > 1 ? p[1] : ""; int n = 1; switch (p[0])
                {
                    case "u": In.ScriptNav.Up = true; break; case "d": n = v == "" ? 1 : int.Parse(v); for (int i = 1; i < n; i++) { In.ScriptNav.Down = true; Step(tw, th); } n = 1; In.ScriptNav.Down = true; break; case "l": In.ScriptNav.Left = true; break; case "r": n = v == "" ? 1 : int.Parse(v); for (int i = 1; i < n; i++) { In.ScriptNav.Right = true; Step(tw, th); } n = 1; In.ScriptNav.Right = true; break;
                    case "ok": In.ScriptNav.Ok = true; In.ScriptNav.Any = true; break; case "back": In.ScriptNav.Back = true; break; case "alt": In.ScriptNav.Alt = true; break; case "alt2": In.ScriptNav.Alt2 = true; break; case "pd": In.ScriptNav.PageDown = true; break; case "pu": In.ScriptNav.PageUp = true; break;
                    case "f": n = int.Parse(v); break; case "fast": ForceFast = v == "1"; continue; case "set": Cfg.Set(v, p[2]); continue; case "p1": In.Script1 = (Pad)int.Parse(v); continue; case "p2": In.Script2 = (Pad)int.Parse(v); continue; case "key": In.Keys[int.Parse(v)] = p[2] == "1"; continue; case "mouse": In.MouseX = int.Parse(v); In.MouseY = int.Parse(p[2]); In.MouseMoved = true; break; case "click": In.MouseX = int.Parse(v); In.MouseY = int.Parse(p[2]); In.MouseMoved = true; In.Click = true; break;
                    case "ram": { string t = "ram"; byte[] r = ((PlayScreen)Top).TestRam; foreach (string q in v.Split(',')) t += " " + q + "=" + r[int.Parse(q, NumberStyles.HexNumber)].ToString("X2"); Console.WriteLine(t); continue; }
                    case "monkey": Monkey(int.Parse(v), double.Parse(p[2], CultureInfo.InvariantCulture)); continue;
                    case "lab": Lab(v, p.Length > 2 ? p[2] : "", dir); continue;
                    case "bare": PlayScreen.Bare = v == "1"; continue;
                    case "same": SameTest(int.Parse(v), dir, false); continue; case "sameall": SameTest(int.Parse(v), dir, true); continue;
                    case "pads": PadTest(); continue; case "bind": { foreach (Device q in In.All()) if (q.Key == v) Console.WriteLine(q.Key + " player " + (q.Player + 1) + " " + p[2] + " = " + q.BindText((Act)Enum.Parse(typeof(Act), p[2]))); continue; }
                    case "until": { PlayScreen ps = Top as PlayScreen; int st = int.Parse(v, NumberStyles.HexNumber), lim = 60000; if (p.Length > 2) lim = 6000; while (lim-- > 0 && (ps = Top as PlayScreen) != null && ps.TestState != st) { if (p.Length > 2) In.Script1 = lim % 40 < 5 ? (Pad)int.Parse(p[2]) : Pad.None; Step(tw, th); } if (p.Length > 2) In.Script1 = Pad.None; continue; }
                    case "shot": Step(tw, th); Shoot(Path.Combine(dir, v + ".png")); continue; case "time": { System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); int c = int.Parse(v); for (int i = 0; i < c; i++) { Step(tw, th); if (i % 8 == 7) glFinish(); } glFinish(); Console.WriteLine("frame time " + (sw.Elapsed.TotalMilliseconds / c).ToString("0.00") + " ms on " + Top.GetType().Name); continue; }
                    case "size": tw = int.Parse(v); th = int.Parse(p[2]); shot.Dispose(); shot = new Gl.Target(tw, th, 1, true, false); continue; case "fig": foreach (Figure g in ((PlayScreen)Top).TestTap.Shown) if (g.Kind.ToString() == v && g.Pieces.Length > 0) { StringBuilder o = new StringBuilder(v + " " + g.Pic.Width + "x" + g.Pic.Height + ":"); foreach (Piece q in g.Pieces) o.Append(" " + q.Chr.ToString("X") + (q.FlipX ? "x" : "") + "," + q.DX + "," + q.DY + "," + q.Pal); Console.WriteLine(o); } continue;
                    case "wait": { double end = In.Now + double.Parse(v, CultureInfo.InvariantCulture); while (In.Now < end) { Step(tw, th); System.Threading.Thread.Sleep(12); } continue; }
                    case "go": { int lim = 30; string want = v; In.ScriptNav.Up = false; while (lim-- > 0 && TestRow != null && !TestRow.StartsWith(want)) { In.ScriptNav.Down = true; Step(tw, th); } Console.WriteLine("row " + TestRow); continue; }
                    case "deep": { PlayScreen ps; int y = int.Parse(v), lim = 40000; while (lim-- > 0 && (ps = Top as PlayScreen) != null && !(ps.TestState == 0x0A && FieldMap.CamY(ps.TestRam) >= y)) Step(tw, th); continue; }
                    case "ram8": { PlayScreen ps; int ad = int.Parse(v, NumberStyles.HexNumber), want = int.Parse(p[2], NumberStyles.HexNumber), lim = 60000; while (lim-- > 0 && (ps = Top as PlayScreen) != null && ps.TestRam[ad] != want) Step(tw, th); Console.WriteLine("ram " + v + "=" + p[2] + ", steps left " + lim); continue; }
                    case "over": { PlayScreen ps; int lim = 14000; while (lim-- > 0 && (ps = Top as PlayScreen) != null && ps.TestRam[0x8E] == 0) Step(tw, th); Console.WriteLine("game decided, steps left " + lim); continue; }
                    case "say": Console.WriteLine(v + ": " + Top.GetType().Name + (Season != null ? " day " + Season.Today + " rec " + Season.Rec[Season.UserTeam].W + "-" + Season.Rec[Season.UserTeam].L + " post " + Season.Post.Count + " over " + Season.SeasonOver : "") + " toast " + In.Toast + " glerr " + Gl.glGetError()); continue;
                    default: throw new ArgumentException(a[k]);
                }
                for (int i = 0; i < n; i++) Step(tw, th);
            }
            return true;
        }
        /// <summary>Random commands and clicks on whatever page is open, for so many seconds.</summary>
        void Monkey(int seed, double seconds)
        {
            string lastPage = ""; int stuck = 0; Random r = new Random(seed); double end = In.Now + seconds; int steps = 0; Dictionary<string, int> seen = new Dictionary<string, int>(); List<string> last = new List<string>();
            while (In.Now < end)
            {
                string t = Top.GetType().Name; int n; seen.TryGetValue(t, out n); seen[t] = n + 1; int k = r.Next(100); string what = "-";
                if (Top is PlayScreen) { if (r.Next(12) == 0) { In.ScriptNav.Back = true; what = "back"; } else { In.Script1 = (Pad)(1 << r.Next(8)); what = "pad"; } }
                else if (k < 22) { In.ScriptNav.Down = true; what = "d"; } else if (k < 34) { In.ScriptNav.Up = true; what = "u"; } else if (k < 42) { In.ScriptNav.Left = true; what = "l"; } else if (k < 52) { In.ScriptNav.Right = true; what = "r"; }
                else if (k < 72) { In.ScriptNav.Ok = In.ScriptNav.Any = true; what = "ok"; } else if (k < 78) { In.ScriptNav.Back = true; what = "back"; } else if (k < 82) { In.ScriptNav.Alt = true; what = "alt"; } else if (k < 86) { In.ScriptNav.Alt2 = true; what = "alt2"; }
                else if (k < 88) { In.ScriptNav.PageUp = true; what = "pu"; } else if (k < 90) { In.ScriptNav.PageDown = true; what = "pd"; } else if (k < 92) { int vk = 65 + r.Next(26); In.Keys[vk] = !In.Keys[vk]; what = "key" + vk; }
                else { In.MouseX = r.Next(640); In.MouseY = r.Next(360); In.MouseMoved = true; if (r.Next(3) > 0) In.Click = true; In.Wheel = r.Next(3) - 1; what = "click " + (int)In.MouseX + "," + (int)In.MouseY; }
                if (t == lastPage) stuck++; else { stuck = 0; lastPage = t; } In.Keys[27] = Top is ControlsScreen && stuck % 40 == 39; if (stuck > 400 && !(Top is PlayScreen)) In.ScriptNav.Back = true;
                last.Add(t + ":" + what); if (last.Count > 25) last.RemoveAt(0); steps++;
                try { Step(tw, th); } catch (Exception e) { Console.WriteLine("CRASH seed " + seed + " step " + steps + " " + e.ToString().Substring(0, Math.Min(700, e.ToString().Length)) + "\n  " + string.Join(" | ", last)); return; }
                if (stack.Count == 0) { Push(new TitleScreen()); }
            }
            StringBuilder b = new StringBuilder("monkey " + seed + ": " + steps + " steps, gl " + Gl.glGetError() + ";"); foreach (KeyValuePair<string, int> q in seen) b.Append(" " + q.Key.Replace("Screen", "") + " " + q.Value); Console.WriteLine(b);
        }
        static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); }
        static string DownNow(Joystick j) { string s = ""; foreach (int c in j.Snapshot()) s += (s == "" ? "" : ",") + j.CodeName(c); return s; }
        void PadTest()
        {
            Native.JoyCaps c = new Native.JoyCaps(); c.Mid = 0x054C; c.Pid = 0x09CC; c.Xmax = c.Ymax = c.Zmax = c.Rmax = c.Umax = c.Vmax = 65535; c.Caps = 0x1F; Joystick j = new Joystick(3, c, "JOY:TEST", "TEST PAD"); j.Load(Cfg, 0);
            Native.JoyInfoEx r = new Native.JoyInfoEx(); r.X = r.Y = r.Z = r.R = 32767; r.U = r.V = 0; r.Pov = 65535; bool appeared = j.Feed(r); for (int i = 0; i < 10; i++) j.Feed(r); Check(appeared && j.Connected, "controller appears"); Check(DownNow(j) == "", "nothing held at rest, triggers resting at one end: '" + DownNow(j) + "'");
            r.Pov = 0; j.Feed(r); Check(j.Held(Act.Up) && !j.Held(Act.Right), "d-pad up"); r.Pov = 4500; j.Feed(r); Check(j.Held(Act.Up) && j.Held(Act.Right), "d-pad diagonal"); r.Pov = 27000; j.Feed(r); Check(j.Held(Act.Left) && !j.Held(Act.Up), "d-pad left"); r.Pov = 65535;
            r.X = 65535; j.Feed(r); Check(j.Held(Act.Right), "stick right"); r.X = 32767; r.Y = 0; j.Feed(r); Check(j.Held(Act.Up), "stick up"); r.Y = 32767; r.Buttons = 2; j.Feed(r); Check(j.Held(Act.A) && DownNow(j) == "CROSS", "cross = A"); r.Buttons = 0;
            HashSet<int> before = j.Snapshot(); r.U = 65535; j.Feed(r); int code = j.Newly(before); Check(code >= 0, "trigger press captured as " + (code < 0 ? "-" : j.CodeName(code))); j.Assign(Act.A, code); r.U = 0; j.Feed(r); Check(!j.Held(Act.A), "released"); r.U = 65535; j.Feed(r); Check(j.Held(Act.A), "trigger now throws"); r.U = 0;
            j.Assign(Act.B, 1); r.Buttons = 2; j.Feed(r); Check(j.Held(Act.B) && !j.Held(Act.A), "cross moved from A to B, not on both"); j.Player = 1; j.Save(Cfg); Cfg.Save(); Joystick k = new Joystick(3, c, "JOY:TEST", "TEST PAD"); Settings again = new Settings(Cfg.Where); k.Load(again, 0); Check(k.BindText(Act.A) == j.BindText(Act.A) && k.BindText(Act.B) == j.BindText(Act.B) && k.Player == 1, "bindings come back from the settings file: A = " + k.BindText(Act.A)); k.Reset(); Check(k.BindText(Act.A) == "CROSS", "reset to defaults"); j.Clear(Act.View); Check(j.BindText(Act.View) == "-", "clear");
            XPad x = null; foreach (XPad q in In.Pads) if (q.Connected) x = q; Console.WriteLine(x == null ? "no xinput pad right now" : "real pad: " + x.Name + ", held now: " + x.Snapshot().Count); foreach (Device d in In.All()) Console.WriteLine("device: " + d.Name + " [" + d.Key + "] player " + (d.Player + 1));
        }
        /// <summary>With light, depth and smoothing switched off, the 3D view must be the console's own picture, pixel for pixel.</summary>
        void SameTest(int frames, string dir, bool noLimit)
        {
            ((PlayScreen)Top).TestNoLimit = noLimit;             int ow = tw, oh = th; tw = 256; th = 224; shot.Dispose(); shot = new Gl.Target(tw, th, 1, true, false); Diorama.Plain = PlayScreen.Bare = true; Cfg.Set("square", true); Cfg.Set("view3d", true); int bad = 0, worst = 0, seen = 0; long px = 0; Dictionary<string, int> where = new Dictionary<string, int>(); int[] p = new int[tw * th];
            for (int f = 0; f < frames; f++)
            {
                Step(tw, th); PlayScreen ps = Top as PlayScreen; if (ps == null) break; seen++; shot.Bind(); GCHandle g = GCHandle.Alloc(p, GCHandleType.Pinned); Gl.glReadPixels(0, 0, tw, th, Gl.BGRA, Gl.UBYTE, g.AddrOfPinnedObject()); g.Free(); byte[] want = ps.TestPicture; int n = 0;
                for (int y = 0; y < th; y++) for (int x = 0; x < tw; x++) { int a = p[(th - 1 - y) * tw + x] & 0xFFFFFF, b = Ppu.Rgb[want[(y + 8) * 256 + x]] & 0xFFFFFF; if (a != b) n++; }
                if (n == 0) continue; bad++; px += n; string k = ps.TestState.ToString("X2") + "/" + ps.TestScene; int c; where.TryGetValue(k, out c); where[k] = c + 1; if (n > worst) { worst = n; Shoot(Path.Combine(dir, "same_3d.png")); int[] q = new int[tw * th]; for (int i = 0; i < q.Length; i++) q[i] = Ppu.Rgb[want[i + 8 * 256]] | unchecked((int)0xFF000000); g = GCHandle.Alloc(q, GCHandleType.Pinned); using (Bitmap b = new Bitmap(tw, th, tw * 4, PixelFormat.Format32bppRgb, g.AddrOfPinnedObject())) b.Save(Path.Combine(dir, "same_2d.png"), ImageFormat.Png); g.Free(); }
            }
            string s = ""; foreach (KeyValuePair<string, int> k in where) s += " " + k.Key + ":" + k.Value; Console.WriteLine((noLimit ? "same, no sprite limit: " : "same: ") + seen + " frames, " + bad + " differ, worst " + worst + " pixels, all " + px + " |" + s); Diorama.Plain = PlayScreen.Bare = false; tw = ow; th = oh; shot.Dispose(); shot = new Gl.Target(tw, th, 1, true, false);
        }
        [DllImport("opengl32.dll")] static extern void glFinish();
        void Shoot(string f)
        {
            shot.Bind(); int[] px = new int[tw * th]; GCHandle g = GCHandle.Alloc(px, GCHandleType.Pinned); Gl.glReadPixels(0, 0, tw, th, Gl.BGRA, Gl.UBYTE, g.AddrOfPinnedObject()); for (int i = 0; i < px.Length; i++) px[i] |= unchecked((int)0xFF000000);
            using (Bitmap b = new Bitmap(tw, th, tw * 4, PixelFormat.Format32bppRgb, g.AddrOfPinnedObject())) { b.RotateFlip(RotateFlipType.RotateNoneFlipY); b.Save(f, ImageFormat.Png); } g.Free();
        }
    }
}

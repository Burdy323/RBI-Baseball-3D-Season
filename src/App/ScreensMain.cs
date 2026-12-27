using System;
using System.Collections.Generic;
using System.IO;
using RbiSeason.Game;
using RbiSeason.Net;

namespace RbiSeason.App
{
    static class Fmt
    {
        public static string Avg(double v) { if (v >= .9995) return "1.000"; return "." + ((int)Math.Round(v * 1000)).ToString("000"); }
        public static string Avg2(double v) { if (v < .9995) return Avg(v); return v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture); }
        public static string Era(double v) { return v >= 99.9 ? "99.9" : v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); }
        public static string Pct(Record r) { return r.G == 0 ? ".000" : Avg(r.Pct); }
        public static string Gb(double g) { if (g < 0) return "+" + Gb(-g); return g == 0 ? "-" : (g % 1 == 0 ? ((int)g).ToString() : ((int)g > 0 ? ((int)g).ToString() : "") + ".5"); }
        public static string Pad(string s, int n) { return s.Length >= n ? s.Substring(0, n) : s.PadRight(n); }
        /// <summary>Full name if it fits, else with the first name shortened.</summary>
        public static string Name(Player p, int n) { return Pad(p.Name.Length <= n ? p.Name : p.ShortName, n); }
        public static string Date(DateTime d) { return d.ToString("ddd MMM d", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant(); }
    }

    /// <summary>Small yes/no or choose-one box on top of the current page.</summary>
    sealed class Ask : Screen
    {
        readonly string title; readonly string[] text, options; readonly Action<int> done; int sel;
        public bool Either;     // the back button takes the marked answer too: nobody knows yet which button of this controller is A
        public Ask(string title, string body, string[] options, Action<int> done) { this.title = title; text = body.Split('\n'); this.options = options; this.done = done; Overlay = true; }
        public override bool Keeps { get { return true; } }
        public override void Frame(Canvas c, bool active)
        {
            int w = title.Length; foreach (string s in text) w = Math.Max(w, s.Length); foreach (string s in options) w = Math.Max(w, s.Length); float pw = Math.Max(200, w * 8 + 28), ph = 26 + text.Length * 11 + options.Length * 13 + 6, x = (float)Math.Floor(320 - pw / 2), y = (float)Math.Floor(180 - ph / 2);
            c.Rect(0, 0, 640, 360, 0xA0000000); c.Rect(x, y, pw, ph, Ink.Deep); c.Box(x, y, pw, ph, Ink.Gold); c.Text(title, x + 10, y + 8, Ink.Gold); float yy = y + 22; foreach (string s in text) { c.Text(s, x + 10, yy, Ink.Text); yy += 11; } yy += 4;
            if (active) sel = Move(sel, options.Length, true); int hit = -1; for (int i = 0; i < options.Length; i++) { if (c.Row(i, ref sel, x + 6, yy, pw - 12, 13) && active) hit = i; c.Text(options[i], x + 14, yy + 3, Ink.Text); yy += 13; }
            if (!active) return; if (Nav.Ok || Either && Nav.Back) hit = sel; else if (Back()) { A.Pop(); done(-1); return; } if (hit >= 0) { A.Snd.Ok(); A.Pop(); done(hit); }
        }
    }

    sealed class TitleScreen : Screen
    {
        int sel; string last, which = ""; bool shared, told; readonly List<string> items = new List<string>();
        public override void Enter(App a) { base.Enter(a); Resume(); }
        /// <summary>What the publisher wrote about the release, in lines that fit into the box.</summary>
        static string News(ReleaseList r)
        {
            List<string> l = new List<string>(); foreach (string n in r.Notes) { string line = ""; foreach (string w in n.Split(' ')) { if (line.Length + w.Length > 65 && line != "") { l.Add(line); line = ""; } line += (line == "" ? "" : " ") + Canvas.Cut(w, 65); } l.Add(line); }
            if (l.Count > 12) { l.RemoveRange(12, l.Count - 12); l.Add("..."); } return l.Count == 0 ? "" : string.Join("\n", l.ToArray()) + "\n\n";
        }
        public override void Resume()
        {
            A.Net.CloseAll(); A.Up.Look(); items.Clear(); last = null; string n = A.Cfg.Get("last", ""); shared = n.StartsWith("online:") && Wire.Good(n.Substring(7)); if (shared) { last = A.Net.FileOf(n.Substring(7)); if (!File.Exists(last)) last = null; } else if (n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) n = ""; if (!shared && n != "" && File.Exists(Path.Combine(A.SaveDir, n))) last = Path.Combine(A.SaveDir, n); which = shared && last != null ? Online.Label(last) : ""; if (last != null) items.Add("CONTINUE SEASON"); items.Add("NEW SEASON"); if (LoadScreen.Files(A).Count > 0) items.Add("LOAD SEASON"); items.AddRange(new string[] { "EXHIBITION GAME", "MULTIPLAYER", "ORIGINAL CARTRIDGE", "CUSTOM ROM", "CONTROLS", "SETTINGS", "ABOUT", "QUIT" }); sel = Math.Min(sel, items.Count - 1); A.Season = null; A.Snd.Source = null;
        }
        public override void Frame(Canvas c, bool active)
        {
            c.Grad(0, 0, 640, 130, 0xB0060A20, 0x00060A20); c.Shadow("R.B.I. BASEBALL", 40, 38, Ink.Text, 4); c.Rect(40, 74, 480, 3, Ink.Red); c.Shadow("SEASON EDITION", 40, 84, Ink.Gold, 2); c.Shadow("162 GAMES  26 TEAMS  1986 / 1987", 42, 106, Ink.Text, 1);
            float y = 140; c.Rect(36, y - 6, 200, items.Count * 16 + 12, 0xC8080E26); if (active) sel = Move(sel, items.Count, true); int hit = -1;
            for (int i = 0; i < items.Count; i++, y += 16) { if (c.Row(i, ref sel, 40, y, 192, 15) && active) hit = i; c.Text(items[i], 52, y + 4, i == sel ? Ink.White : Ink.Text); } if (which != "") { c.Rect(240, 139, which.Length * 8 + 14, 15, 0xC8080E26); c.Text(which, 247, 144, Ink.Gold); }
            Footer(c, "ok", "SELECT", "F11", "FULL SCREEN"); Updater u = A.Up; ReleaseList r = u.Found; string ver = u.State == Updater.Is.Fetching && r != null ? "FETCHING VERSION " + r.Number + ", " + u.Percent + "%" : u.State == Updater.Is.Ready ? "VERSION " + r.Number + " WILL BE INSTALLED AT THE NEXT START" : "VERSION " + Release.Number; c.TextR(ver, 630, 349, u.State == Updater.Is.Nothing ? Ink.Dim : Ink.Gold); if (!active) return;
            if (u.State == Updater.Is.Ready && !told) { told = true; A.Push(new Ask("A NEW VERSION IS HERE: " + r.Number, News(r) + "The program closes and opens again. Your seasons and settings stay.", new string[] { "INSTALL IT NOW", "LATER, AT THE NEXT START" }, delegate(int k) { if (k == 0) A.Restart(); })); return; }
            foreach (XPad p in In.Pads) if (p.Connected && p.Kind == 0) { XPad q = p; A.Push(new Ask("WHICH KIND OF CONTROLLER IS THIS?", "Windows says: Xbox controller. Many NES controllers say that too.\nChoose with up and down, then press A or B.\nYou can change this later under CONTROLS.", new string[] { "AN XBOX CONTROLLER, OR ONE LIKE IT", "AN NES CONTROLLER" }, delegate(int k) { In.SetKind(q, k == 1 ? 2 : 1); }) { Either = true }); return; }
            if (Nav.Ok) hit = sel; if (hit < 0) return; A.Snd.Ok();
            switch (items[hit])
            {
                case "CONTINUE SEASON": if (shared) A.Net.OpenLeague(last); else LoadScreen.Open(A, last); break; case "MULTIPLAYER": A.Push(new OnlineScreen()); break; case "NEW SEASON": A.Push(new NewSeasonScreen()); break; case "LOAD SEASON": A.Push(new LoadScreen()); break; case "EXHIBITION GAME": A.Push(new ExhibitionScreen()); break;
                case "ORIGINAL CARTRIDGE": A.Push(new OriginalScreen()); break; case "CUSTOM ROM": A.Push(new CustomScreen()); break; case "CONTROLS": A.Push(new ControlsScreen()); break; case "SETTINGS": A.Push(new SettingsScreen()); break; case "ABOUT": A.Push(new AboutScreen()); break; case "QUIT": A.Quit(); break;
            }
        }
    }

    sealed class AboutScreen : Screen
    {
        static readonly string[] T = { "The games you play run on the original cartridge program, read from", "your own .nes file when the app starts. Nothing from the cartridge is", "stored in this app, and the .nes file is never changed.", "", "Season, simulation, menus and the 3D view are new.", "",
            "PLAYER STATISTICS", "Lahman Baseball Database, Sean Lahman and SABR (CC BY-SA 3.0).", "", "SCHEDULES", "The information used here was obtained free of charge from and is", "copyrighted by Retrosheet. Interested parties may contact Retrosheet", "at 20 Sunset Rd., Newark, DE 19711." };
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "ABOUT", null); c.Panel(20, 40, 600, 220); float y = 54; foreach (string s in T) { bool head = s.Length > 0 && s == s.ToUpperInvariant(); c.Text(s, 34, y, head ? Ink.Gold : Ink.Text); y += 14; } Footer(c, "back", "BACK"); if (active && (Back() || Nav.Ok)) A.Pop();
        }
    }

    sealed class LoadScreen : Screen
    {
        public sealed class Slot { public string Path, Team; public int Year, Day; public DateTime When; }
        readonly List<Slot> slots = new List<Slot>(); int sel, top;
        public static List<string> Files(App a) { List<string> r = new List<string>(); if (Directory.Exists(a.SaveDir)) r.AddRange(Directory.GetFiles(a.SaveDir, "*.rbi")); return r; }
        public override void Enter(App a)
        {
            base.Enter(a); slots.Clear(); Dictionary<int, League> lg = new Dictionary<int, League>();
            foreach (string f in Files(a)) { int y, t, d; if (!Season.Peek(f, out y, out t, out d) || y < 1986 || y > 1987 || t < 0 || t > 25) { slots.Add(new Slot { Path = f, Team = "FILE CANNOT BE READ", When = File.GetLastWriteTime(f) }); continue; } League l; if (!lg.TryGetValue(y, out l)) lg[y] = l = a.OpenLeague(y); slots.Add(new Slot { Path = f, Year = y, Day = d, Team = l.Teams[t].FullName, When = File.GetLastWriteTime(f) }); } slots.Sort(delegate(Slot x, Slot y) { return y.When.CompareTo(x.When); });
        }
        public static void Open(App a, string path)
        {
            Season s; try { s = a.LoadSeason(path); }
            catch (InvalidDataException e) { a.Note(e.Message); return; } catch (EndOfStreamException) { a.Note("THIS SAVE FILE IS DAMAGED."); return; } catch (IOException e) { a.Note("COULD NOT OPEN THE SAVE: " + e.Message); return; } catch (UnauthorizedAccessException) { a.Note("WINDOWS DOES NOT ALLOW OPENING THIS FILE."); return; } catch (Exception) { a.Note("THIS SAVE FILE IS DAMAGED."); return; }
            a.Cfg.Set("last", Path.GetFileName(path)); a.OpenSeason(s);
        }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "LOAD SEASON", null); c.Panel(20, 34, 600, 300); if (slots.Count == 0) c.TextC("NO SAVED SEASONS", 320, 170, Ink.Dim); if (active) sel = Move(sel, slots.Count, false); top = Math.Max(Math.Min(top, sel), sel - 11); int hit = -1;
            for (int i = top; i < slots.Count && i < top + 12; i++) { float y = 40 + (i - top) * 24; Slot s = slots[i]; if (c.Row(i, ref sel, 26, y, 588, 23) && active) hit = i; c.Text((s.Year > 0 ? s.Year + "  " : "") + s.Team.ToUpperInvariant(), 36, y + 3, s.Year > 0 ? Ink.Text : Ink.Red); c.Text(Path.GetFileNameWithoutExtension(s.Path) + (s.Year > 0 ? "   DAY " + (s.Day + 1) : ""), 36, y + 13, Ink.Dim); c.TextR("SAVED " + s.When.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), 604, y + 8, Ink.Dim); }
            Footer(c, "ok", "LOAD", "alt2", "DELETE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (slots.Count == 0) return; if (Nav.Ok) hit = sel;
            if (hit >= 0) { A.Snd.Ok(); Open(A, slots[hit].Path); return; }
            if (Nav.Alt2) { Slot s = slots[sel]; A.Push(new Ask("DELETE THIS SEASON?", (s.Year > 0 ? s.Year + " " + s.Team.ToUpperInvariant() : Path.GetFileName(s.Path)) + "\nThis cannot be undone.", new string[] { "KEEP IT", "DELETE" }, delegate(int r) { if (r != 1) return; try { File.Delete(s.Path); slots.Remove(s); } catch (IOException e) { A.Note(e.Message); } catch (UnauthorizedAccessException) { A.Note("WINDOWS DOES NOT ALLOW DELETING THIS FILE."); } })); }
        }
    }

    sealed class NewSeasonScreen : Screen
    {
        int year, sel, col; League lg; readonly List<int>[] cols = new List<int>[4];
        public override void Enter(App a) { base.Enter(a); year = a.Cfg.Int("year", 1987) == 1986 ? 1986 : 1987; Load(); }
        void Load() { lg = A.OpenLeague(year); string[] k = { "ALE", "ALW", "NLE", "NLW" }; for (int i = 0; i < 4; i++) { cols[i] = new List<int>(); foreach (Team t in lg.Teams) if (t.League + t.Div == k[i]) cols[i].Add(t.Index); } }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "NEW SEASON", "CHOOSE YOUR TEAM"); int y2 = 1987 - Tabs(c, active, 10, 28, 1987 - year, "1987 SEASON", "1986 SEASON"); if (y2 != year) { year = y2; A.Cfg.Set("year", year); Load(); }
            string[] names = { "AL EAST", "AL WEST", "NL EAST", "NL WEST" }; if (active) { col = Side(col, 4); sel = Move(sel, cols[col].Count, true); } sel = Math.Min(sel, cols[col].Count - 1); int hit = -1;
            for (int k = 0; k < 4; k++)
            {
                float x = 10 + k * 156; c.Panel(x, 48, 152, 114, names[k]); for (int i = 0; i < cols[k].Count; i++) { Team t = lg.Teams[cols[k][i]]; float y = 63 + i * 14; if (In.MouseMoved && c.Over(x + 2, y, 148, 14)) { col = k; sel = i; } int s = col == k ? sel : -1; if (c.Row(i, ref s, x + 2, y, 148, 14) && active) hit = i; TeamChip(c, t, x + 7, y + 3); c.Text(t.Nick.ToUpperInvariant(), x + 20, y + 3, Ink.Text); }
            }
            Team m = lg.Teams[cols[col][sel]]; c.Panel(10, 168, 620, 172); Stripe(c, m, 11, 169, 618, 4); c.Rect(578, 180, 42, 54, Ink.Grass); Dress(c, m, m.Shirt, 586, 183, 2); c.Text(m.FullName.ToUpperInvariant(), 20, 182, Ink.Text, 2);
            c.Text(m.Park.ToUpperInvariant() + (m.Turf ? "   ARTIFICIAL TURF" : "   GRASS"), 20, 203, Ink.Dim); c.Text("REAL " + year + " RECORD " + m.RealW + "-" + m.RealL, 20, 216, Ink.Gold);
            List<Player> h = new List<Player>(), p = new List<Player>(); foreach (Player q in m.Roster) (q.IsPitcher ? p : h).Add(q); h.Sort(delegate(Player a, Player b) { return (Ratings.Overall(b) * Math.Min(1.0, b.RealBat.PA / 400.0)).CompareTo(Ratings.Overall(a) * Math.Min(1.0, a.RealBat.PA / 400.0)); }); p.Sort(delegate(Player a, Player b) { return (Ratings.Overall(b) * Math.Min(1.0, b.RealPit.Outs / 400.0)).CompareTo(Ratings.Overall(a) * Math.Min(1.0, a.RealPit.Outs / 400.0)); });
            c.Text("TOP HITTERS", 20, 236, Ink.Gold); c.Text("TOP PITCHERS", 330, 236, Ink.Gold); for (int i = 0; i < 7 && i < h.Count; i++) { BatLine b = h[i].RealBat; c.Text(Fmt.Pad(h[i].PosText, 3) + Fmt.Pad(h[i].Name, 17) + Fmt.Avg(b.Avg) + b.HR.ToString().PadLeft(3) + " HR", 20, 249 + i * 12, Ink.Text); }
            for (int i = 0; i < 7 && i < p.Count; i++) { PitLine b = p[i].RealPit; c.Text(Fmt.Pad(p[i].PosText, 3) + Fmt.Pad(p[i].Name, 17) + (b.W + "-" + b.L).PadLeft(5) + " " + Fmt.Era(b.Era) + (b.SV > 5 ? " " + b.SV + "SV" : ""), 330, 249 + i * 12, Ink.Text); }
            Footer(c, "ok", "MANAGE THIS TEAM", "page", "CHANGE YEAR", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel;
            if (hit >= 0)
            {
                A.Snd.Ok(); Team t = lg.Teams[cols[col][hit]]; A.Push(new Ask("MANAGE THE " + t.Nick.ToUpperInvariant() + "?", "A full 162-game " + year + " season.", new string[] { "START THE SEASON", "GO BACK" }, delegate(int r)
                {
                    if (r != 0) return; Season s = new Season(A.OpenLeague(year), t.Index); s.MercyRule = A.Cfg.Bool("mercy", true); s.LiveStats = A.Cfg.Bool("livestats", true); s.Difficulty = A.Cfg.Int("difficulty", 1) & 3; A.Season = s; A.SaveSeason(); A.OpenSeason(s);
                }));
            }
        }
    }

    sealed class SettingsScreen : Screen
    {
        int sel; readonly CartGame game; readonly Season season;
        public SettingsScreen() { }
        /// <summary>Opened from inside a game: changes count at once.</summary>
        public SettingsScreen(CartGame g, Season s) { game = g; season = s; }
        public override void Leave() { A.Cfg.Save(); }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "SETTINGS", null); Season s = A.Season; string[] n = { "SOUND VOLUME", "SOUNDTRACK (3D VIEWS)", "CROWD NOISE (3D VIEWS)", "FULL SCREEN", "START GAMES IN", "PICTURE SHAPE", "SCANLINES (CLASSIC VIEW)", "3D STYLE", "3D BATTING CAMERA (MODERN)", "3D ANTI-ALIASING", "3D AMBIENT OCCLUSION", "3D EDGES (8-BIT)", "COMPUTER SKILL", "10-RUN MERCY RULE (AS ON THE CARTRIDGE)", "SHOW SEASON STATS AT BAT", "CONTROLS..." };
            int vol = A.Cfg.Int("volume", 70), dif = s != null ? s.Difficulty : A.Cfg.Int("difficulty", 1) & 3; bool mercy = s != null ? s.MercyRule : A.Cfg.Bool("mercy", true), live = s != null ? s.LiveStats : A.Cfg.Bool("livestats", true);
            int music = Math.Max(0, Math.Min(2, A.Cfg.Int("music", 2))), crowd = A.Cfg.Int("crowd", 70); string[] v = { vol + "%", Soundtracks[music], crowd <= 0 ? "OFF" : crowd + "%", A.Full ? "ON" : "OFF", A.Cfg.Bool("view3d", false) ? "3D VIEW" : "CLASSIC VIEW", PlayScreen.Shapes[PlayScreen.Shape(A.Cfg)], A.Cfg.Bool("scanlines", false) ? "ON" : "OFF", A.ModernStyle ? "MODERN" : A.Cfg.Int("style3d", 0) == 0 ? "MODERN (NOT POSSIBLE HERE)" : "8-BIT", A.Cfg.Int("batcam", 0) == 0 ? "WIDE" : "NES ZOOM", Diorama.AaNames[A.Cfg.Int("aa", 2) & 3], Diorama.AoNames[A.Cfg.Int("ao", 2) & 3], A.Cfg.Bool("smooth3d", false) ? "SMOOTHED" : "8-BIT PIXELS", CartGame.DiffName[dif], mercy ? "ON" : "OFF", live ? "ON" : "REAL-LIFE STATS", "" };
            bool league = s != null && s.Shared != null; n = Before(n, "COMPUTER PLAYS LIKE"); v = Before(v, Minds[(league ? s.Shared.Smart : A.Cfg.Bool("brain", true)) ? 0 : 1]); if (Jersey.Option) { n = Before(n, "JERSEY NAMES"); v = Before(v, Jersey.Always(A.Cfg) ? "ALL CLUBS" : "AS IN 1986"); }
            float step = Math.Min(18, (float)Math.Floor(288.0 / n.Length)); c.Panel(60, 34, 520, n.Length * step + 14); if (active) sel = Move(sel, n.Length, true); int hit = -1; for (int i = 0; i < n.Length; i++) { float y = 41 + i * step; if (c.Row(i, ref sel, 64, y, 512, step - 1) && active) hit = i; c.Text(n[i], 76, y + (step < 18 ? 4 : 5), Ink.Text); bool rule = league && i >= 12 && i <= 15; if (v[i] != "") c.TextR(rule ? "LEAGUE: " + v[i] : i == sel ? Canvas.ArrowL + " " + v[i] + " " + Canvas.Arrow : v[i], 564, y + (step < 18 ? 4 : 5), rule ? Ink.Dim : Ink.Gold); }
            Footer(c, "ok", "CHANGE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } int d = (Nav.Right || Nav.Ok || hit >= 0 ? 1 : 0) - (Nav.Left ? 1 : 0); if (d == 0) return; if (league && sel >= 12 && sel <= 15) { A.Snd.Bad(); A.Note(s.Shared.Me == 0 ? "RULE OF THE LEAGUE: SEE MANAGERS, THE LEAGUE" : "THE LEAGUE'S RULES DECIDE THIS"); return; } A.Snd.Move();
            switch (sel)
            {
                case 0: vol = Nav.Ok || hit >= 0 ? (vol >= 100 ? 0 : vol + 10) : Math.Max(0, Math.Min(100, vol + d * 10)); A.Cfg.Set("volume", vol); A.Snd.Volume = vol / 100f; break; case 1: A.Cfg.Set("music", (music + d + 3) % 3); break; case 2: A.Cfg.Set("crowd", Nav.Ok || hit >= 0 ? (crowd >= 100 ? 0 : crowd + 10) : Math.Max(0, Math.Min(100, crowd + d * 10))); break;
                case 3: A.ToggleFull(); break; case 4: Flip("view3d", false); A.Ease.Reset(); break; case 5: A.Cfg.Set("shape", (PlayScreen.Shape(A.Cfg) + d + 3) % 3); break; case 6: Flip("scanlines", false); break;
                case 7: A.Cfg.Set("style3d", 1 - (A.Cfg.Int("style3d", 0) & 1)); break; case 8: A.Cfg.Set("batcam", 1 - (A.Cfg.Int("batcam", 0) & 1)); break;
                case 9: A.Cfg.Set("aa", (A.Cfg.Int("aa", 2) + d + 4) % 4); A.Ease.Reset(); break; case 10: A.Cfg.Set("ao", (A.Cfg.Int("ao", 2) + d + 4) % 4); A.Ease.Reset(); break; case 11: Flip("smooth3d", false); break; case 12: dif = (dif + d + 4) % 4; A.Cfg.Set("difficulty", dif); if (s != null) s.Difficulty = dif; break;
                case 13: A.Cfg.Set("mercy", !mercy); if (s != null) s.MercyRule = !mercy; break; case 14: A.Cfg.Set("livestats", !live); if (s != null) s.LiveStats = !live; break; case 15: Flip("brain", true); break; case 16: if (Jersey.Option) A.Cfg.Set("jerseynames", Jersey.Always(A.Cfg) ? 0 : 1); else A.Push(new ControlsScreen()); break; case 17: A.Push(new ControlsScreen()); break;
            }
            if (game != null && sel >= 12 && sel <= 15) { game.Set.Difficulty = s != null ? s.Difficulty : A.Cfg.Int("difficulty", 1) & 3; game.Smart(A.Cfg.Bool("brain", true)); game.Mercy(s != null ? s.MercyRule : A.Cfg.Bool("mercy", true)); if (season != null) season.Numbers(game.Set); }
        }
        void Flip(string k, bool d) { A.Cfg.Set(k, !A.Cfg.Bool(k, d)); } /// <summary>Who plays the computer's sides: the computer manager (Game/Brain.cs), or the cartridge's own program.</summary>
        public static readonly string[] Minds = { "A SMART MANAGER", "THE CARTRIDGE" }; static readonly string[] Soundtracks = { "CLASSIC", "BALLPARK ORGAN", "BROADCAST BAND" };
        static string[] Before(string[] a, string s) { List<string> l = new List<string>(a); l.Insert(a.Length - 1, s); return l.ToArray(); }      // one more line above the last one
    }

    /// <summary>Shows every connected controller, lets each button be rebound, and lights actions up while they are held.</summary>
    sealed class ControlsScreen : Screen
    {
        int dev, sel, grabRow; bool grabbing; Device grab; double until; HashSet<int> before; string msg; double msgUntil; int lastCount = -1;
        static readonly string[] What = { "UP", "DOWN", "LEFT", "RIGHT", "A  SWING / PITCH / THROW", "B  RUN / PICK OFF", "START  TIME OUT", "SELECT", "FAST FORWARD (HOLD)", "SWITCH CLASSIC / 3D", "GAME MENU" };
        public override void Leave() { A.In.SaveBindings(); }
        public override void Frame(Canvas c, bool active)
        {
            List<Device> all = In.All(); int pads = all.Count - 2; if (lastCount < 0 && pads > 0) dev = 2; if (lastCount >= 0 && all.Count > lastCount) dev = all.Count - 1; lastCount = all.Count; dev = Math.Min(dev, all.Count - 1); Device d = all[dev]; if (grabbing && d != grab) { grabbing = false; In.Settle(); }
            Header(c, "CONTROLS", pads == 0 ? "NO CONTROLLER FOUND" : pads == 1 ? "1 CONTROLLER CONNECTED" : pads + " CONTROLLERS CONNECTED");
            c.Panel(10, 30, 200, 192, "DEVICES"); for (int i = 0; i < all.Count; i++) { float y = 46 + i * 22; if (i == dev) c.Rect(12, y, 196, 21, Ink.Line); c.Text(Canvas.Cut(all[i].Name, 23), 18, y + 3, i == dev ? Ink.White : Ink.Text); c.Text(all[i].Player < 0 ? "OFF" : "PLAYER " + (all[i].Player + 1), 18, y + 12, Ink.Gold); if (active && !grabbing && c.Clicked(12, y, 196, 21)) { dev = i; A.Snd.Move(); } }
            if (pads == 0) { c.Text("Plug one in and it will", 18, 150, Ink.Dim); c.Text("show up here. Xbox,", 18, 161, Ink.Dim); c.Text("PlayStation, Switch and", 18, 172, Ink.Dim); c.Text("USB pads all work.", 18, 183, Ink.Dim); }
            c.Panel(10, 228, 200, 110, "TEST"); HashSet<int> down = d.Snapshot(); c.Text(down.Count == 0 ? "Press any button." : "PRESSED:", 18, 246, Ink.Dim); int row = 0; foreach (int k in down) { if (row < 7) c.Text(Canvas.Cut(d.CodeName(k), 23), 18, 258 + row * 11, Ink.Green); row++; }
            c.Panel(216, 30, 414, 308, d.Name); XPad xp = d as XPad; int n = Device.Acts + (xp != null ? 3 : 2); if (active && !grabbing) sel = Move(sel, n, true); int hit = -1;
            int cur = grabbing ? grabRow : sel;       // the mouse must not move the row while a button is being caught
            for (int i = 0; i < Device.Acts; i++)
            {
                float y = 47 + i * 20; if (c.Row(i, ref cur, 218, y, 410, 19) && active && !grabbing) hit = i; bool held = d.Held((Act)i); if (held) c.Rect(620, y + 5, 6, 9, Ink.Green); c.Text(What[i], 228, y + 6, held ? Ink.Green : Ink.Text);
                bool g = grabbing && i == grabRow; c.TextR(g ? "PRESS A BUTTON... " + (int)Math.Ceiling(until - In.Now) : Canvas.Cut(d.BindText((Act)i), 24), 612, y + 6, g ? Ink.Gold : i == cur ? Ink.White : Ink.Dim);
            }
            float y2 = 47 + Device.Acts * 20 + 4; if (c.Row(Device.Acts, ref cur, 218, y2, 410, 19) && active && !grabbing) hit = Device.Acts; c.Text("THIS DEVICE CONTROLS", 228, y2 + 6, Ink.Text); c.TextR(d.Player < 0 ? "NOBODY (OFF)" : "PLAYER " + (d.Player + 1), 612, y2 + 6, Ink.Gold); if (c.Row(Device.Acts + 1, ref cur, 218, y2 + 20, 410, 19) && active && !grabbing) hit = Device.Acts + 1; c.Text("RESET THIS DEVICE TO DEFAULTS", 228, y2 + 26, Ink.Text); if (xp != null) { if (c.Row(Device.Acts + 2, ref cur, 218, y2 + 40, 410, 19) && active && !grabbing) hit = Device.Acts + 2; c.Text("KIND OF CONTROLLER", 228, y2 + 46, Ink.Text); c.TextR(xp.Kind == 2 ? "NES" : "XBOX", 612, y2 + 46, Ink.Gold); } if (!grabbing) sel = cur;
            if (In.Now < msgUntil) c.TextC(msg, 423, 334, Ink.Gold);
            if (grabbing) Footer(c, "ESC", d == In.Key1 && grabRow == (int)Act.Menu ? "USE ESC" : "CANCEL"); else Footer(c, "ok", "REBIND", "alt2", "CLEAR", "page", "DEVICE", "back", "SAVE AND GO BACK"); if (!active) return;
            if (grabbing)
            {
                before.IntersectWith(down); bool esc = d == In.Key1 && grabRow == (int)Act.Menu;       // Esc cancels, except where it is the button being set
                int code = esc && In.Keys[27] && !before.Contains(27) ? 27 : d.Newly(before); if (In.Keys[27] && !esc || In.Now > until) { grabbing = false; A.Snd.Back(); In.Settle(); return; }
                if (code >= 0)
                {
                    d.Assign((Act)grabRow, code); d.Save(A.Cfg); Device o = d == In.Key1 ? In.Key2 : d == In.Key2 ? (Device)In.Key1 : null; if (o != null && o.Drop(code)) { o.Save(A.Cfg); msg = "TAKEN FROM " + o.Name; msgUntil = In.Now + 3; }
                    grabbing = false; A.Snd.Ok(); In.Settle(); } return;
            }
            dev = Page(dev, all.Count); if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel;
            if (Nav.Alt2 && sel < Device.Acts) { d.Clear((Act)sel); d.Save(A.Cfg); A.Snd.Back(); }
            int turn = sel == Device.Acts ? (Nav.Right ? 1 : 0) - (Nav.Left ? 1 : 0) : 0; if (hit == Device.Acts) turn = 1; if (turn != 0) { d.Player = (d.Player + 1 + turn + 3) % 3 - 1; d.Save(A.Cfg); A.Snd.Move(); }
            if (xp != null && (hit == Device.Acts + 2 || sel == Device.Acts + 2 && (Nav.Left || Nav.Right))) { In.SetKind(xp, xp.Kind == 2 ? 1 : 2); A.Snd.Ok(); return; }
            if (hit == Device.Acts + 1) { d.Reset(); d.Save(A.Cfg); Device o = d == In.Key1 ? In.Key2 : d == In.Key2 ? (Device)In.Key1 : null; if (o != null) { foreach (int k in d.Bind) if (k >= 0) o.Drop(k); o.Save(A.Cfg); } A.Snd.Ok(); msg = "DEFAULTS RESTORED"; msgUntil = In.Now + 2; } if (hit >= 0 && hit < Device.Acts) { A.Snd.Ok(); grabbing = true; grabRow = hit; grab = d; until = In.Now + 6; before = d.Snapshot(); }
        }
    }
}

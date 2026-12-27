using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>The two teams on the pages before a game: line-up or bench and bullpen, with the numbers of the real year, of this season, or the ratings. Also the board that is shown while the console says TIME.</summary>
    sealed class Squad
    {
        public bool Bench; int numbers;       // 0 real year, 1 this season, 2 ratings
        static readonly string[] Bat = { "CON", "POW", "SPD" }, Arm = { "VEL", "BRK", "STA" };
        public static string[] Labels(Player p) { return p.IsPitcher ? Arm : Bat; }
        public static string[] Marks(Player p) { return p.IsPitcher ? new string[] { Ratings.Velocity(p) + "", Ratings.Break(p) + "", Ratings.Stamina(p) + "" } : new string[] { Ratings.Contact(p) + "", Ratings.Power(p) + "", Ratings.SpeedNo(p) + "" }; }
        static string Three(string[] v) { return v[0].PadLeft(3) + v[1].PadLeft(4) + v[2].PadLeft(4); }

        int Next(bool exhibition) { int n = (numbers + 1) % 3; return n == 1 && exhibition ? 2 : n; }
        static string Name(Season s, int n) { return n == 0 ? s.Lg.From + " STATS" : n == 1 ? "SEASON STATS" : "RATINGS"; }
        public string NextNumbers(Season s, bool exhibition) { return Name(s, Next(exhibition)); }
        public void Keys(Nav nav, App a, Season s, bool exhibition, CartSetup cs)
        {
            if (nav.Alt) { numbers = Next(exhibition); a.Snd.Move(); } if (nav.Alt2) { Bench = !Bench; a.Snd.Move(); } if (nav.PageDown || nav.PageUp) { a.Snd.Ok(); a.Push(new RosterScreen(s, exhibition, cs.Team[nav.PageUp ? 0 : 1], cs.Team)); }
        }
        string Hitter(Season s, Player p) { if (numbers == 2) return Three(Marks(p)); BatLine b = numbers == 0 ? p.RealBat : s.Bat[p.Index]; return Fmt.Avg(b.Avg) + b.HR.ToString().PadLeft(3); }
        string Pitcher(Season s, Player p) { if (numbers == 2) return Three(Marks(p)); PitLine q = numbers == 0 ? p.RealPit : s.Pit[p.Index]; return q.W + "-" + q.L + (q.SV > 0 ? " " + q.SV + "SV" : "") + " " + Fmt.Era(q.Era); }

        /// <summary>Ten lines and a heading of one team, 120 high, in a panel from 344 to 632.</summary>
        public void Draw(Canvas c, Season s, bool exhibition, CartSetup cs, int t, float y)
        {
            if (exhibition && numbers == 1) numbers = 0; Lineup l = cs.Nine[t]; Player sp = s.P(cs.Starter[t]); string of = numbers == 0 ? s.Lg.From + " " : numbers == 1 ? "SEASON " : ""; string bat = numbers == 2 ? "CON POW SPD" : of + "AVG HR", arm = numbers == 2 ? "VEL BRK STA" : of + "W-L SV ERA";
            c.Text(Bench ? "BENCH" : "LINEUP", 352, y, Ink.Blue); c.TextR(bat, 626, y, Ink.Blue); y += 11;
            if (!Bench)
            {
                for (int i = 0; i < 9; i++, y += 10.6f) { bool pit = l.At[i] == Pos.P; Player p = pit ? sp : s.P(l.Who[i]); c.Text((i + 1).ToString(), 352, y, Ink.Gold); c.Text(League.PosName(l.At[i]), 366, y, Ink.Dim); c.Text(Fmt.Pad(p.Name.Trim(), 20), 390, y, Ink.Text); if (!pit) c.TextR(Hitter(s, p), 626, y, numbers == 2 ? Ink.Text : Ink.Dim); }
                if (numbers == 2) { string[] a = Marks(sp); c.Text(sp.Throws + "HP " + Canvas.Cut(sp.ShortName, 12), 352, y + 1, Ink.Gold); c.TextR("VEL " + a[0] + " BRK " + a[1] + " STA " + a[2], 626, y + 1, Ink.Gold); } else Line(c, s, sp, y + 1, Ink.Gold); return;
            }
            foreach (int w in cs.Bench[t]) if (w >= 0) { Player p = s.P(w); c.Text(p.Bats.ToString(), 352, y, Ink.Gold); c.Text(League.PosName(p.Primary), 366, y, Ink.Dim); c.Text(Fmt.Pad(p.Name.Trim(), 20), 390, y, Ink.Text); c.TextR(Hitter(s, p), 626, y, numbers == 2 ? Ink.Text : Ink.Dim); y += 10.6f; }
            y += 5; c.Text("STARTER, BULLPEN", 352, y, Ink.Blue); c.TextR(arm, 626, y, Ink.Blue); y += 11; Line(c, s, sp, y, Ink.Gold); foreach (int w in cs.Pen[t]) if (w >= 0) { y += 10.6f; Line(c, s, s.P(w), y, Ink.Text); }
        }
        void Line(Canvas c, Season s, Player p, float y, uint ink) { c.Text(p.Throws + "HP " + Canvas.Cut(p.Name.Trim(), 17), 352, y, ink); c.TextR(Pitcher(s, p), 626, y, ink == Ink.Gold ? Ink.Gold : numbers == 2 ? Ink.Text : Ink.Dim); }

        // ------------------------------------------------------------------ the board during TIME

        /// <summary>Box score, who is at bat and on the bases, both teams with today's and their usual numbers and the ratings.</summary>
        public static void Board(Canvas c, CartGame g)
        {
            CartSetup u = g.Set; League lg = u.Lg; BoxScore b = g.Box; Team[] t = { lg.Teams[u.Team[0]], lg.Teams[u.Team[1]] }; int bat = g.Half; c.Rect(0, 0, 640, 360, 0xD8040818); BoxScreen.Head(c, b, t, 8);
            string on = ""; for (int i = 0; i < 3; i++) if (g.BaseWho[i] >= 0) on += (on == "" ? "" : ", ") + (i == 0 ? "1ST " : i == 1 ? "2ND " : "3RD ") + lg.Players[g.BaseWho[i]].Last; string line = (bat == 0 ? "TOP " : "BOTTOM ") + Math.Max(1, g.Inning) + "   " + g.Outs + " OUT   COUNT " + g.Balls + "-" + g.Strikes + "   " + (on == "" ? "NOBODY ON" : "ON BASE: " + on); c.Rect(8, 57, 624, 13, Ink.Bar); c.Text(Canvas.Cut(line, 76), 16, 60, Ink.Gold);
            for (int s = 0; s < 2; s++)
            {
                float x = 8 + s * 314; c.Panel(x, 71, 310, 272, Canvas.Cut(t[s].Nick.ToUpperInvariant(), 12)); List<Player> bench = new List<Player>(), pen = new List<Player>(); for (int i = 0; i < 16; i++) { int w = g.PlayerAt(s, i); if (w < 0) continue; bool used = false; if (i > 11) foreach (PitEntry e in b.Pit[s]) used |= e.Player == w; else foreach (BatEntry e in b.Bat[s]) used |= e.Player == w; if (!used) (i > 11 ? pen : bench).Add(lg.Players[w]); }
                int lines = b.Bat[s].Count + b.Pit[s].Count + bench.Count + pen.Count + 2; float step = Math.Min(12.4f, 252f / Math.Max(1, lines)), y = 88; Heads(c, x, 75, "H-AB", "AVG", "HR", Bat); int last = -1;
                foreach (BatEntry e in b.Bat[s])
                {
                    Player p = lg.Players[e.Player]; bool now = s == bat && g.CurBatter[s] == e.Player, sub = e.Order == last; last = e.Order; if (now) c.Rect(x + 1, y - 2, 308, step, Ink.Sel); c.Text(sub ? " " : (e.Order + 1).ToString(), x + 5, y, Ink.Gold); c.Text(sub ? "PH" : League.PosName(e.At), x + 17, y, Ink.Dim); if (p.IsPitcher) { c.Text(Canvas.Cut(p.Last, 11), x + 37, y, now ? Ink.White : Ink.Text); c.TextR(e.Line.H + "-" + e.Line.AB, x + 151, y, Ink.Text); y += step; continue; }
                    Man(c, x, y, p, e.Line.H + "-" + e.Line.AB, u, e.Line, null, now ? Ink.White : Ink.Text); y += step;
                }
                c.Rect(x + 1, y - 2, 308, step, Ink.Bar); Heads(c, x, y, "IP PIT", "ERA", "SO", Arm); c.Text("PITCHING", x + 5, y, Ink.Gold); y += step; foreach (PitEntry e in b.Pit[s]) { Player p = lg.Players[e.Player]; bool now = g.CurPitcher[s] == e.Player; if (now && s != bat) c.Rect(x + 1, y - 2, 308, step, Ink.Sel); c.Text(p.Throws.ToString(), x + 5, y, Ink.Gold); Man(c, x, y, p, e.Line.IpText + " " + e.Pitches, u, null, e.Line, now ? Ink.White : Ink.Text); y += step; }
                c.Rect(x + 1, y - 2, 308, step, Ink.Bar); c.Text("STILL TO COME IN", x + 5, y, Ink.Gold); y += step; foreach (Player p in pen) { c.Text(p.Throws + "HP", x + 5, y, Ink.Dim); Man(c, x, y, p, "", u, null, null, Ink.Dim); y += step; } foreach (Player p in bench) { c.Text(League.PosName(p.Primary), x + 17, y, Ink.Dim); Man(c, x, y, p, "", u, null, null, Ink.Dim); y += step; }
            }
        }
        static void Heads(Canvas c, float x, float y, string a, string b, string d, string[] r) { c.TextR(a, x + 151, y, Ink.Dim); c.TextR(b, x + 188, y, Ink.Dim); c.TextR(d, x + 215, y, Ink.Dim); for (int i = 0; i < 3; i++) c.TextR(r[i], x + 246 + i * 29, y, Ink.Dim); }
        static void Man(Canvas c, float x, float y, Player p, string today, CartSetup u, BatLine bat, PitLine arm, uint ink)
        {
            c.Text(Canvas.Cut(p.Last, p.IsPitcher && today != "" ? 8 : 10), x + 37, y, ink); if (today != "") c.TextR(today, x + 151, y, ink == Ink.White ? Ink.White : Ink.Text); string a, b; if (p.IsPitcher) { PitLine l = new PitLine(); if (u.SeasonPit == null) l = p.RealPit; else { l.Add(u.SeasonPit(p.Index)); if (arm != null) l.Add(arm); } a = Fmt.Era(l.Era); b = l.SO.ToString(); } else { BatLine l = new BatLine(); if (u.SeasonBat == null) l = p.RealBat; else { l.Add(u.SeasonBat(p.Index)); if (bat != null) l.Add(bat); } a = Fmt.Avg(l.Avg); b = l.HR.ToString(); }
            c.TextR(a, x + 188, y, ink); c.TextR(b, x + 215, y, ink); string[] m = Marks(p); for (int i = 0; i < 3; i++) c.TextR(m[i], x + 246 + i * 29, y, ink == Ink.Dim ? Ink.Dim : Ink.Gold);
        }
    }

    /// <summary>The same board from the game menu.</summary>
    sealed class BoardScreen : Screen
    {
        readonly CartGame game; public BoardScreen(CartGame g) { game = g; Overlay = true; }
        public override void Frame(Canvas c, bool active) { Squad.Board(c, game); Footer(c, "back", "BACK TO THE GAME"); if (active && (Back() || Nav.Ok || In.Click)) A.Pop(); }
    }

    /// <summary>Everybody on a club with his numbers and all his ratings.</summary>
    sealed class RosterScreen : Screen
    {
        readonly Season s; readonly bool exhibition; readonly int[] clubs; int team, sel, top; bool arms, season;
        public RosterScreen(Season s, bool exhibition, int team, int[] clubs) { this.s = s; this.exhibition = exhibition; this.team = team; this.clubs = clubs; season = !exhibition; }
        static readonly float[] Bats = { 262, 298, 324, 354, 382, 414, 478, 518, 558, 614 }, Arms = { 252, 298, 324, 372, 402, 434, 478, 518, 558, 614 };
        public override void Frame(Canvas c, bool active)
        {
            Team t = s.Lg.Teams[team]; if (active) { if (Nav.PageDown || Nav.PageUp) { team = clubs[0] == team ? clubs[1] : clubs[0]; sel = 0; t = s.Lg.Teams[team]; A.Snd.Move(); } if (Nav.Alt) { arms = !arms; sel = 0; A.Snd.Move(); } if (Nav.Alt2 && !exhibition) { season = !season; A.Snd.Move(); } }
            float[] X = arms ? Arms : Bats; Header(c, t.FullName.ToUpperInvariant(), arms ? "PITCHERS" : "HITTERS"); Stripe(c, t, 0, 23, 640, 3); List<Player> l = new List<Player>(); foreach (Player p in t.Roster) if (p.IsPitcher == arms) l.Add(p); if (s.Lg.Custom == null) l.Sort(delegate(Player a, Player b) { int q = arms ? b.RealPit.Outs - a.RealPit.Outs : b.RealBat.PA - a.RealBat.PA; return q != 0 ? q : a.Index - b.Index; });
            c.Panel(8, 32, 624, 308); c.Rect(9, 33, 622, 13, Ink.Bar); c.Text(season ? "THIS SEASON" : s.Lg.From + (s.Lg.Custom != null ? "" : " STATS"), 14, 36, Ink.Gold); string[] h = arms ? new string[] { "W-L", "ERA", "SV", "IP", "BB", "SO", "VEL", "BRK", "STA", "OVR" } : new string[] { "AB", "AVG", "HR", "RBI", "SB", "SO", "CON", "POW", "SPD", "OVR" }; for (int i = 0; i < 10; i++) c.TextR(h[i], X[i], 36, i > 5 ? Ink.Gold : Ink.Dim);
            if (active) sel = Move(sel, l.Count, false); int vis = 23, hit = -1; top = Math.Max(0, Math.Min(Math.Max(Math.Min(top, sel), sel - vis + 1), Math.Max(0, l.Count - vis)));
            for (int i = top; i < l.Count && i < top + vis; i++)
            {
                float y = 48 + (i - top) * 12.5f; if (c.Row(i, ref sel, 10, y, 620, 12) && active) hit = i; Player p = l[i]; c.Text(p.PosText, 14, y + 2, Ink.Dim); c.Text((arms ? p.Throws : p.Bats).ToString(), 36, y + 2, Ink.Dim); c.Text(Canvas.Cut(p.Name.Trim(), 20), 50, y + 2, Ink.Text); string[] m = Squad.Marks(p); BatLine b = season ? s.Bat[p.Index] : p.RealBat; PitLine q = season ? s.Pit[p.Index] : p.RealPit; string[] v = arms ? new string[] { q.W + "-" + q.L, Fmt.Era(q.Era), q.SV + "", q.IpText, q.BB + "", q.SO + "", m[0], m[1], m[2], Ratings.Overall(p) + "" } : new string[] { b.AB + "", Fmt.Avg(b.Avg), b.HR + "", b.RBI + "", b.SB + "", b.SO + "", m[0], m[1], m[2], Ratings.Overall(p) + "" };
                if (p.MadeUp) for (int k = 0; k < 6; k++) if (k != 1 && !(k == 2 && !arms)) v[k] = "-"; for (int k = 0; k < 10; k++) c.TextR(v[k], X[k], y + 2, k > 5 ? Ink.White : Ink.Text);
            }
            if (exhibition) Footer(c, "page", "OTHER TEAM", "alt", arms ? "HITTERS" : "PITCHERS", "ok", "CARD", "back", "BACK"); else Footer(c, "page", "OTHER TEAM", "alt", arms ? "HITTERS" : "PITCHERS", "alt2", season ? s.Lg.From + " STATS" : "THIS SEASON", "ok", "CARD", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel; if (hit >= 0 && hit < l.Count) { A.Snd.Ok(); A.Push(new CardScreen(l[hit].Index, exhibition ? s : null)); }
        }
    }

    /// <summary>Chooses another R.B.I. Baseball cartridge with teams of its own and shows what is on it.</summary>
    sealed class CustomScreen : Screen
    {
        int sel; readonly List<string> files = new List<string>(); string trouble = "";
        public override void Enter(App a) { base.Enter(a); try { Directory.CreateDirectory(a.CustomDir); } catch (IOException) { } catch (UnauthorizedAccessException) { } List(); }
        void List() { files.Clear(); try { foreach (string f in Directory.GetFiles(A.CustomDir, "*.nes")) files.Add(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } files.Sort(StringComparer.OrdinalIgnoreCase); }
        void Choose(string f) { trouble = ""; try { A.Custom = Custom.Read(f, A.Known); sel = 0; A.Snd.Ok(); } catch (InvalidDataException e) { trouble = e.Message; } catch (IOException e) { trouble = e.Message; } catch (UnauthorizedAccessException e) { trouble = e.Message; } if (trouble != "") A.Snd.Bad(); }
        void Browse()
        {
            if (In.Scripted) return; string f; using (OpenFileDialog d = new OpenFileDialog()) { d.Filter = "NES cartridges (*.nes)|*.nes"; d.Title = "Choose an R.B.I. Baseball ROM"; if (d.ShowDialog(Form.ActiveForm) != DialogResult.OK) return; f = d.FileName; } In.Settle();
            try { string to = Path.Combine(A.CustomDir, Path.GetFileName(f)); if (!string.Equals(Path.GetFullPath(f), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) { Custom.Read(f, A.Known, true); File.Copy(f, to, true); string n = Path.ChangeExtension(f, ".txt"), m = Path.ChangeExtension(to, ".txt"); if (File.Exists(n) && !File.Exists(m)) File.Copy(n, m); } List(); Choose(to); } catch (InvalidDataException e) { trouble = e.Message; A.Snd.Bad(); } catch (IOException e) { trouble = e.Message; A.Snd.Bad(); } catch (UnauthorizedAccessException e) { trouble = e.Message; A.Snd.Bad(); }
        }
        public override void Frame(Canvas c, bool active)
        {
            Custom u = A.Custom; Header(c, "CUSTOM ROM", u == null ? "NONE CHOSEN" : Canvas.Cut(u.Name, 40)); List<string> rows = new List<string>(); if (u != null) { if (u.Problem == "") rows.Add("EXHIBITION WITH ITS TEAMS"); rows.Add("PLAY THE ROM AS IT IS"); } rows.Add("LOOK FOR A .NES FILE..."); if (u != null) rows.Add("DO NOT USE IT ANY MORE"); int own = rows.Count; foreach (string f in files) rows.Add(Path.GetFileName(f));
            if (active) sel = Move(sel, rows.Count, true); sel = Math.Min(sel, rows.Count - 1); int hit = -1, top = Math.Max(0, sel - 17); c.Panel(8, 30, 300, 310); for (int i = top; i < rows.Count && i < top + 18; i++) { float y = 36 + (i - top) * 16 + (i >= own ? 8 : 0); if (c.Row(i, ref sel, 10, y, 296, 15) && active) hit = i; c.Text(Canvas.Cut(rows[i], 35), 18, y + 4, i < own ? Ink.Gold : u != null && Path.GetFileName(u.File) == rows[i] ? Ink.White : Ink.Text); }
            c.Panel(314, 30, 318, 310, u == null ? "HOW IT WORKS" : "TEAMS"); if (trouble != "") Pages.Say(c, trouble, 322, 300, 38, Ink.Red);
            if (u == null) Pages.Say(c, "Choose an R.B.I. Baseball ROM with teams of its own. It is copied into the folder \"custom roms\" and shown here.\n\nYou can play it as it is, or take its teams into an exhibition, also online: then SEASON on the team page has your ROM as a third choice. Both players need the same file.\n\nYour original cartridge stays the base for seasons.", 322, 52, 38, Ink.Text);
            else if (u.Problem != "") Pages.Say(c, u.Problem + "\n\nIt can only be played as it is.", 322, 52, 38, Ink.Text);
            else { League lg = Teams(u); for (int i = 0; i < 10; i++) { Team t = lg.Teams[i]; float y = 50 + i * 17; TeamChip(c, t, 322, y); c.Text(t.Abbr, 336, y, Ink.Dim); c.Text(t.FullName.ToUpperInvariant(), 364, y, Ink.Text); } Pages.Say(c, "Wrong names? Change them in the text file beside the ROM (same name, .txt) in the folder \"custom roms\", then choose the ROM again.", 322, 232, 38, Ink.Dim); }
            Footer(c, "ok", "CHOOSE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel; if (hit < 0) return; if (hit >= own) { Choose(files[hit - own]); return; } A.Snd.Ok();
            switch (rows[hit]) { case "EXHIBITION WITH ITS TEAMS": A.Push(new ExhibitionScreen(true)); break; case "PLAY THE ROM AS IT IS": A.Push(new OriginalScreen(u)); break; case "LOOK FOR A .NES FILE...": Browse(); break; default: A.Custom = null; sel = 0; break; }
        }
        League open; League Teams(Custom u) { if (open == null || open.Custom != u) open = u.Open(); return open; }
    }
}

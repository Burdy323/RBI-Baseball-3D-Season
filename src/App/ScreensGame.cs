using System;
using System.Collections.Generic;
using System.Diagnostics;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>Everything to settle before the first pitch: who plays, who starts, who dresses, which view.</summary>
    sealed class PregameScreen : Screen
    {
        Matchup m; readonly Season given; Season s; CartSetup cs; int sel, mode, mine; readonly Squad squad = new Squad(); bool pickedPen, pickedBench; readonly List<string> rows = new List<string>();
        static readonly string[] Modes = { "1 PLAYER", "2 PLAYERS", "WATCH (COMPUTER PLAYS BOTH)" };
        public PregameScreen(Matchup mu) { m = mu; } public PregameScreen(Matchup mu, Season exhibition) { m = mu; given = exhibition; }
        bool Exhibition { get { return given != null; } } bool Shared { get { return s.Shared != null; } }
        /// <summary>A shared season was renewed below this page: go on with the new one. False: this game is not to be played against the computer any more.</summary>
        bool Renewed() { if (A.Net.League == null || A.Season == null) return false; if (round != A.Net.Round || s != A.Season) { Matchup n = A.Net.Again(m); if (n == null) return false; m = n; s = A.Season; if (!s.Shared.Mine(m)) return false; round = A.Net.Round; Build(); } return s.Shared.Mine(m); } int round;
        public override void Enter(App a) { base.Enter(a); s = given ?? a.Season; mode = Math.Max(0, a.Cfg.Int("players", 0)) % 3; if (Shared && mode == 1) mode = 0; mine = m.Home == s.UserTeam ? 1 : 0; round = a.Net.Round; Build(); }
        public override void Resume() { if (!Shared || s == A.Season) Build(); }
        /// <summary>Sets up the game afresh but keeps what was already chosen on this page, as long as it is still possible.</summary>
        void Build()
        {
            CartSetup old = cs; cs = Shared ? s.Shared.Dress(m) : s.Dress(m); if (old != null)
            {
                if (Exhibition && cs.Starter[mine] != old.Starter[mine]) { int at = Array.IndexOf(cs.Pen[mine], old.Starter[mine]); cs.Starter[mine] = old.Starter[mine]; if (at >= 0) Cycle(cs.Pen[mine], at, Arms(false), 1); }
                if (pickedPen) Keep(old.Pen[mine], cs.Pen[mine], Arms(false)); if (pickedBench) Keep(old.Bench[mine], cs.Bench[mine], Hitters());
            }
            if (!Exhibition) s.SetProbable(cs.Team[1 - mine], m.Day, cs.Starter[1 - mine]);
        }
        static void Keep(int[] was, int[] now, List<int> pool) { for (int i = 0; i < was.Length && i < now.Length; i++) { int w = was[i]; if (now[i] == w || !pool.Contains(w)) continue; int at = Array.IndexOf(now, w); if (at >= 0) now[at] = now[i]; now[i] = w; } }
        Lineup Mine { get { return cs.Nine[mine]; } }
        List<int> Hitters() { List<int> r = new List<int>(); foreach (Player p in s.Lg.Teams[s.UserTeam].Roster) if (!p.IsPitcher && !Mine.Has(p.Index)) r.Add(p.Index); return r; }
        List<int> Arms(bool starter) { List<int> r = new List<int>(); foreach (Player p in s.Lg.Teams[s.UserTeam].Roster) if (p.IsPitcher && (starter || p.Index != cs.Starter[mine])) r.Add(p.Index); return r; }
        /// <summary>Next unused man for a bench or bullpen seat.</summary>
        static void Cycle(int[] seats, int i, List<int> pool, int d) { int k = pool.IndexOf(seats[i]); for (int n = 0; n < pool.Count; n++) { k = (k + d + pool.Count) % pool.Count; if (Array.IndexOf(seats, pool[k]) < 0) { seats[i] = pool[k]; return; } } }
        public override void Frame(Canvas c, bool active)
        {
            if (Shared && !Renewed()) { if (active) { A.Pop(); A.Note("THIS GAME CANNOT BE PLAYED AGAINST THE COMPUTER ANY MORE"); } return; }
            Team aw = s.Lg.Teams[m.Away], ho = s.Lg.Teams[m.Home]; Header(c, aw.Nick.ToUpperInvariant() + " AT " + ho.Nick.ToUpperInvariant(), m.Series != null ? m.Series.Name + " GAME " + (m.Series.Games.Count + 1) : Exhibition ? "EXHIBITION" : Fmt.Date(s.TodayDate)); bool v3 = A.Cfg.Bool("view3d", false); int dif = Exhibition ? A.Cfg.Int("difficulty", 1) & 3 : s.Difficulty;
            rows.Clear(); rows.Add("PLAY BALL"); rows.Add("PLAYERS|" + Modes[mode]); rows.Add("VIEW|" + (v3 ? "3D" : "CLASSIC")); rows.Add("BALLPARK|" + (Setting == Sites.Auto ? "AUTO: " : "") + (Where != null ? Where.Name.ToUpperInvariant() : "ORIGINAL PARK")); rows.Add("TIME OF DAY|" + (Hours.Indoors(Where) ? "INDOORS" : !Hours.Lights(Where) ? "DAY (NO LIGHTS YET)" : Hours.Setting(A.Cfg) == "AUTO" ? "AUTO: " + (Night ? "NIGHT" : "DAY") : Hours.Setting(A.Cfg))); rows.Add("COMPUTER|" + CartGame.DiffName[dif]); rows.Add("COMPUTER PLAYS LIKE|" + SettingsScreen.Minds[Smart ? 0 : 1]); rows.Add("STARTER|" + s.P(cs.Starter[mine]).Name + (s.Tired(cs.Starter[mine], s.Today) || s.LastPitched[cs.Starter[mine]] >= s.Today - 2 && s.LastPitched[cs.Starter[mine]] >= 0 && s.Rec[s.UserTeam].G > 0 ? " (TIRED)" : ""));
            for (int i = 0; i < cs.Pen[mine].Length; i++) rows.Add("RELIEVER " + (i + 1) + "|" + s.P(cs.Pen[mine][i]).Name); for (int i = 0; i < cs.Bench[mine].Length; i++) rows.Add("PINCH HITTER " + (i + 1) + "|" + s.P(cs.Bench[mine][i]).Name); rows.Add("CHANGE THE LINEUP...");
            float step = rows.Count > 14 ? 14.5f : rows.Count > 12 ? 15.5f : 17; c.Panel(8, 30, 330, rows.Count * step + 12); if (active) sel = Move(sel, rows.Count, true); int hit = -1; for (int i = 0; i < rows.Count; i++) { float y = 36 + i * step; if (c.Row(i, ref sel, 10, y, 326, step - 1) && active) hit = i; string[] p = rows[i].Split('|'); c.Text(p[0], 18, y + 5, i == 0 ? Ink.Gold : Ink.Text); if (p.Length > 1) c.TextR(i == sel ? Canvas.ArrowL + p[1] + Canvas.Arrow : p[1], 330, y + 5, i == sel ? Ink.White : Ink.Dim); }
            float low = Math.Max(262, 30 + rows.Count * step + 16); c.Panel(8, low, 330, 338 - low); c.Text("The cartridge dresses four pinch hitters", 14, low + 7, Ink.Dim); c.Text("(three with the DH) and three relievers.", 14, low + 18, Ink.Dim); c.Text(m.DH ? "Designated hitter: YES" : "Designated hitter: NO", 14, low + 33, Ink.Text); c.Text(Where != null ? Where.Name : ho.Park, 14, low + 44, Ink.Dim); if (active) squad.Keys(Nav, A, s, Exhibition, cs);
            for (int t = 0; t < 2; t++)
            {
                float y = 30 + t * 156; Team tm = s.Lg.Teams[cs.Team[t]]; c.Panel(344, y, 288, 152, tm.FullName.ToUpperInvariant()); Stripe(c, tm, 345, y + 14, 286, 2); squad.Draw(c, s, Exhibition, cs, t, y + 20);
            }
            Footer(c, "ok", "CHOOSE", "alt", squad.NextNumbers(s, Exhibition), "alt2", squad.Bench ? "LINEUPS" : "BENCH", "page", "ROSTERS", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } int d = (Nav.Right || (Nav.Ok || hit >= 0) && sel > 0 ? 1 : 0) - (Nav.Left ? 1 : 0); bool go = (Nav.Ok || hit >= 0) && sel == 0;
            if (go) { A.Snd.Ok(); Start(dif); return; } if (d == 0) return; A.Snd.Move(); string k = rows[sel].Split('|')[0];
            if (k == "PLAYERS") { mode = Shared ? 2 - mode : (mode + d + 3) % 3; A.Cfg.Set("players", mode); } else if (k == "VIEW") A.Cfg.Set("view3d", !v3); else if (k == "BALLPARK") A.Cfg.Set("ballpark", Sites.Next(Setting, d)); else if (k == "TIME OF DAY") { if (Hours.Lights(Where)) A.Cfg.Set("hour", Hours.Next(Hours.Setting(A.Cfg), d)); else A.Note(Hours.Indoors(Where) ? "THIS PARK HAS A CLOSED ROOF" : "WRIGLEY FIELD HAD NO LIGHTS BEFORE 1988"); } else if (k.StartsWith("COMPUTER") && Shared) A.Note("THE LEAGUE'S RULES DECIDE THIS"); else if (k == "COMPUTER") { dif = (dif + d + 4) % 4; A.Cfg.Set("difficulty", dif); if (!Exhibition) s.Difficulty = dif; } else if (k == "COMPUTER PLAYS LIKE") A.Cfg.Set("brain", !Smart);
            else if (k == "STARTER") { int[] one = { cs.Starter[mine] }; Cycle(one, 0, Arms(true), d); if (Exhibition) { cs.Starter[mine] = one[0]; int at = Array.IndexOf(cs.Pen[mine], one[0]); if (at >= 0) Cycle(cs.Pen[mine], at, Arms(false), 1); } else { s.TodaysStarter = one[0]; Build(); } }
            else if (k.StartsWith("RELIEVER")) { pickedPen = true; Cycle(cs.Pen[mine], k[9] - '1', Arms(false), d); } else if (k.StartsWith("PINCH")) { pickedBench = true; Cycle(cs.Bench[mine], k[13] - '1', Hitters(), d); } else if (k.StartsWith("CHANGE")) { int tab = (m.DH ? 0 : 2) + (s.P(cs.Starter[1 - mine]).Throws == 'L' ? 1 : 0); if (Exhibition) A.Push(new LineupScreen(tab, s, null)); else A.Push(new LineupScreen(tab)); }
        }
        /// <summary>Which of the two computer players it is: in a league its rules say so, as they do for the skill.</summary>
        bool Smart { get { return Shared ? s.Shared.Smart : A.Cfg.Bool("brain", true); } }
        /// <summary>Where to play: AUTO every game in the home club's park, a club's code always in that park, ORIGINAL always in the cartridge's.</summary>
        string Setting { get { return A.Cfg.Get("ballpark", Sites.Auto); } }
        Grounds Where { get { return Sites.Choose(Setting, s.Lg.Teams[m.Home].Code); } }
        readonly int pick = Environment.TickCount & 0xFFFF; bool Night { get { return Hours.Night(A.Cfg, Where, Exhibition ? null : s, m, pick); } }
        void Start(int dif)
        {
            cs.Park = Where; cs.Night = Night; cs.Difficulty = dif; cs.Smart = Smart; cs.Control[mine] = mode == 2 ? -1 : 0; cs.Control[1 - mine] = mode == 1 ? 1 : -1; if (Exhibition) cs.Mercy = A.Cfg.Bool("mercy", true); cs.Season = !Exhibition;
            A.Cfg.Save(); A.Swap(new GameScreen(new CartGame(A.Rom, cs), m, s, Exhibition));
        }
    }

    sealed class ExhibitionScreen : Screen
    {
        int year, away, home, sel; bool dh; League lg; readonly bool rom; public ExhibitionScreen() { } public ExhibitionScreen(bool custom) { rom = custom; }
        public override void Enter(App a) { base.Enter(a); year = rom && a.Custom != null ? a.Custom.Id : a.Cfg.Int("year", 1987) == 1986 ? 1986 : 1987; Clubs("SLN", "MIN"); dh = lg.Teams[home].League == "AL"; }
        void Clubs(string w, string h) { lg = A.OpenLeague(year); Team x = lg.Find(w), y = lg.Find(h); away = x != null ? x.Index : 0; home = y != null ? y.Index : 1; if (home == away) home = away == 0 ? 1 : 0; }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "EXHIBITION GAME", null); string[] n = { "SEASON", "YOUR TEAM (HOME)", "VISITORS", "DESIGNATED HITTER", "NEXT" }, v = { A.YearName(year), lg.Teams[home].FullName.ToUpperInvariant(), lg.Teams[away].FullName.ToUpperInvariant(), dh ? "YES" : "NO", "" };
            c.Panel(90, 60, 460, 126); if (active) sel = Move(sel, 5, true); int hit = -1; for (int i = 0; i < 5; i++) { float y = 68 + i * 22; if (c.Row(i, ref sel, 94, y, 452, 21) && active) hit = i; c.Text(n[i], 106, y + 7, i == 4 ? Ink.Gold : Ink.Text); if (v[i] != "") c.TextR(i == sel ? Canvas.ArrowL + " " + v[i] + " " + Canvas.Arrow : v[i], 534, y + 7, Ink.Gold); }
            int[] shirts = Uniform.Shirts(lg.Teams[away], lg.Teams[home]); for (int t = 0; t < 2; t++) { Team tm = lg.Teams[t == 0 ? away : home]; float x = 90 + t * 235; c.Panel(x, 200, 225, 90); Stripe(c, tm, x + 1, 201, 223, 6); c.Rect(x + 176, 216, 42, 54, Ink.Grass); Dress(c, tm, shirts[t], x + 184, 219, 2); c.Text(tm.City.ToUpperInvariant(), x + 12, 222, Ink.Dim); c.Text(tm.Nick.ToUpperInvariant(), x + 12, 236, Ink.Text, 2); if (lg.Custom == null) c.Text("REAL " + year + ": " + tm.RealW + "-" + tm.RealL, x + 12, 262, Ink.Gold); }
            Footer(c, "ok", "CHANGE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } int d = (Nav.Right || Nav.Ok || hit >= 0 ? 1 : 0) - (Nav.Left ? 1 : 0); if (d == 0) return; if (sel == 4) { if (Nav.Left || Nav.Right) return; A.Snd.Ok(); Next(); return; } A.Snd.Move();
            if (sel == 0) { string h = lg.Teams[home].Code, w = lg.Teams[away].Code; year = A.NextYear(year, d); Clubs(w, h); } else if (sel == 1) { do home = (home + d + lg.Teams.Count) % lg.Teams.Count; while (home == away); dh = lg.Teams[home].League == "AL"; } else if (sel == 2) { do away = (away + d + lg.Teams.Count) % lg.Teams.Count; while (home == away); } else dh = !dh;
        }
        void Next() { Season s = new Season(lg, home); s.LiveStats = false; Matchup m = new Matchup(); m.Away = away; m.Home = home; m.DH = dh; A.Push(new PregameScreen(m, s)); }
    }

    /// <summary>Common running of a console picture: pace, sound, classic or 3D view.</summary>
    abstract class PlayScreen : Screen
    {
        protected Machine M; protected View3D V; Modern modern; protected bool three; public static bool Bare; double due, usual; protected bool fast; protected double hintUntil;
        protected void Begin(Machine m) { M = m; three = A.Cfg.Bool("view3d", false); V = new View3D(A, m); if (m.Park != null) V.Park = Sites.Picture(m, A.Park.Map, Game); modern = null; A.Warm(); m.Apu.SetRate(48000); A.Snd.Source = m.Apu; A.Snd.Join(A.Pa); A.Snd.Join(A.Fans); hintUntil = In.Now + 7; }
        public override void Resume() { A.Snd.Source = M.Apu; M.Apu.Tail = M.Apu.Head; due = 0; }
        public override void Leave() { A.Snd.Source = null; A.Fans.Forget(); }
        /// <summary>The stands are heard in both 3D views, never in the classic one. next: the console has made a picture; otherwise the game is over and the last one stands still. When nobody calls this, in menus, they fall silent by themselves.</summary>
        void Stands(bool next) { if (!three || deaf) { A.Fans.Forget(); return; } A.Fans.Volume = Math.Max(0, Math.Min(100, A.Cfg.Int("crowd", 70))) / 100f; try { A.Fans.Load(A.Root); if (next) A.Fans.Frame(M, V, Game, House, !fast); else A.Fans.After(A.Dt); } catch (Exception) { deaf = true; } } bool deaf; protected virtual double House { get { return 1; } }
        public int TestState { get { return M.Ram[0x22]; } } public byte[] TestRam { get { return M.Ram; } } public byte[] TestPicture { get { return M.Ppu.Frame; } } public bool TestNoLimit { set { M.Ppu.NoLimit = value; } } public SpriteTap TestTap { get { return V.Tap; } } public string TestScene { get { return V.Scene.ToString(); } }
        protected abstract void Tick();
        protected abstract void Menu();
        protected virtual CartGame Game { get { return null; } }
        protected void Restart() { modern = null; }
        protected virtual bool Running { get { return true; } }
        /// <summary>A live game with another player: no fast forward, and a frame can only be made when the other side's pad is there. Next: makes one if possible. Quiet: it has stood still for so long that the stands and the announcer fall silent.</summary>
        protected virtual bool Live { get { return false; } } protected virtual bool Next() { return true; } protected virtual bool Quiet { get { return false; } }
        /// <summary>The announcer, after the stands: he is heard in both 3D views and follows the option CROWD NOISE. When nobody calls this he falls silent by himself.</summary>
        void Speaker(bool next) { if (mute) return; try { A.Pa.Stands = A.Fans; if (!three) { A.Pa.Rest(); return; } A.Snd.Join(A.Pa); A.Pa.Volume = Math.Max(0, Math.Min(100, A.Cfg.Int("crowd", 70))) / 100f; if (next) A.Pa.Frame(M, V, Game, House, !fast, A.Root); else A.Pa.After(A.Dt); } catch (Exception) { mute = true; A.Fans.Hold = false; A.Fans.Speaker = 0; } } bool mute;
        /// <summary>Too few pictures for some time: lighter graphics, and when nothing else helps the classic view.</summary>
        void Slow()
        {
            if (!A.Ease.Picture(Math.Max(A.Dt, A.Raw), three, A.Cfg.Bool("ease", true))) return; if (A.Ease.Classic) { three = false; hintUntil = In.Now + 7; A.Note("THIS PC IS TOO SLOW FOR 3D: CLASSIC VIEW"); } else A.Note("THIS PC IS SLOW: LIGHTER GRAPHICS");
        }
        protected void Step(bool active)
        {
            if (active && In.ActHit[(int)Act.View]) { three = !three; A.Cfg.Set("view3d", three); if (three) A.Ease.Wanted(); }
            if (active && Running) Slow();
            A.Snd.Music(M, three ? Math.Max(0, Math.Min(2, A.Cfg.Int("music", 2))) : 0);      // the classic view always has the cartridge's own soundtrack
            if (active && (In.ActHit[(int)Act.Menu] || In.Scripted && Nav.Back)) { A.Snd.Back(); A.Snd.Source = null; Menu(); return; }
            if (active && !Running) Speaker(false);
            if (active && !Running) Stands(false); if (!active || !Running) return; fast = !Live && (In.Held(Act.Fast) || A.ForceFast); M.Mute = fast; due += (Live ? Math.Max(A.Dt, Math.Min(.5, A.Raw)) : A.Dt) * Machine.Fps; int n = Pace.Frames(ref due, ref usual, A.Dt); n = Math.Min(n, Live ? 30 : 6);       // a slow PC makes several frames for one picture, so that it does not hold up the other player
            long limit = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 5; if (fast) n = Math.Max(n, 1) * 8;
            for (int i = 0; i < n && Running && (i < 4 || Stopwatch.GetTimestamp() < limit); i++) { M.Ppu.NoDraw = fast && i < n - 1; V.Before(false); if (!Live) Tick(); else if (!Next()) break; V.After(); if (modern != null) try { modern.After(); } catch (Exception e) { modern = null; A.NoModern(e); } Stands(true); } M.Ppu.NoDraw = false;
            if (!Quiet) Speaker(true);
            // Nudge the sample rate so the sound buffer stays about 45 ms deep without clicks.
            if (!fast) { double err = Live ? (M.Apu.Available - 3200) / 733.0 : (M.Apu.Available - 2200) / 2200.0; M.Apu.SetRate(48000 * (1 - Math.Max(-1, Math.Min(1, err)) * (Live ? .011 : .006))); }       // a live game leaves out a frame now and then: it keeps more in store and steers harder
        }
        public override bool Scene(int w, int h)
        {
            if (three && !Diorama.Plain && A.ModernStyle) try { if (modern == null) { modern = new Modern(A, M, V, Game); modern.After(); } modern.Draw(w, h); return true; } catch (Exception e) { modern = null; A.NoModern(e); }
            int shape = Shape(A.Cfg); double ar = shape == 1 ? 256 / 224.0 : shape == 2 && !three ? 16 / 9.0 : 4 / 3.0; float[] b = Canvas.Fit(w, h, 224 * ar, 224); if (three) { V.Draw(b, w, h); return true; }
            A.BindOut(w, h); Gl.glDisable(Gl.DEPTH_TEST); Gl.glDisable(Gl.BLEND); Gl.glClearColor(0, 0, 0, 1); Gl.glClear(Gl.COLOR); A.NesPicture(M.Ppu); bool lines = A.Cfg.Bool("scanlines", false); A.Ui.Crop(A.NesTex, b[0], b[1], b[2], b[3], w, h, 256, 240, 0, 8 / 240f, 1, 232 / 240f, lines ? .35f : 0); return true;
        }
        /// <summary>The shape of the console's picture: 0 as on a television, 1 square dots, 2 stretched over a wide screen (the classic view only).</summary>
        public static int Shape(Settings s) { return Math.Max(0, Math.Min(2, s.Int("shape", s.Bool("square", false) ? 1 : 0))); } public static readonly string[] Shapes = { "4:3 TV", "SQUARE PIXELS", "16:9 STRETCHED (CLASSIC VIEW)" };
        int pausedFor;
        /// <summary>The ratings of the two men under their numbers. The modern view writes them on its name plates (Hud); here they stand on the free line at the foot of the cartridge's own panels.</summary>
        void Marks(Canvas c)
        {
            CartGame g = Game; if (three && A.ModernStyle || g == null || M.Ppu.NoDraw) return; V.Bat.Update(); if (V.Bat.Now != BatView.Scene.Batting) return; bool away = V.Bat.AwayBats; int side = away ? 0 : 1, b = away ? 1 : 24, p = away ? 24 : 1; byte[] v = M.Ppu.Vram;
            int shape = Shape(A.Cfg); float w = 360 * (shape == 1 ? 256 / 224f : shape == 2 && !three ? 16 / 9f : 4 / 3f), x = 320 - w / 2, one = w / 32; if (v[24 * 32 + b] > 0x42 && v[24 * 32 + b] < 0x4C && v[26 * 32 + b + 3] < 10) Mark(c, g, g.CurBatter[side], x + b * one, one); if (v[24 * 32 + p] == 0x42 && v[26 * 32 + p + 3] < 10) Mark(c, g, g.CurPitcher[1 - side], x + p * one, one);
        }
        void Mark(Canvas c, CartGame g, int who, float x, float one)
        {
            if (who < 0) return; Player q = g.Set.Lg.Players[who]; string[] l = Squad.Labels(q), n = Squad.Marks(q); float wide = one * 7.6f, k = Math.Min(1, wide / 126); for (int i = 0; i < 3; i++) { float at = x + i * wide / 3; c.Text(l[i], at, 350, 0xFFB8B8C8, k); c.Text(n[i], at + 24 * k, 350, 0xFFFFFFFF, k); }
        }
        /// <summary>While the console says TIME: the box score, who is at bat, both teams and everybody's numbers.</summary>
        void Time(Canvas c, bool active)
        {
            CartGame g = Game; if (g == null || g.Finished || !g.Paused || !active) { pausedFor = 0; return; } if (++pausedFor < 12) return; hintUntil = 0; string a = "", s = ""; Device d = In.Key1; foreach (Device x in In.All()) if (In.PadLast && x != In.Key1 && x != In.Key2) { d = x; break; } a = d.BindText(Act.A); s = d.BindText(Act.Start); Squad.Board(c, g); Footer(c, s, "CONTINUE", a, "CHANGE PITCHER OR HITTER", d.BindText(Act.Menu), "MENU");
        }
        protected void Hud(Canvas c, bool active)
        {
            if (Bare) return; Marks(c); Time(c, active);
            if (fast) { float fy = three && A.ModernStyle ? (In.Now < hintUntil && !A.ForceFast ? 326 : 343) : 6; c.Rect(286, fy, 68, 14, 0xC0000000); c.TextC("FAST " + Canvas.Arrow + Canvas.Arrow, 320, fy + 3, Ink.Gold); }
            if (In.Now < hintUntil && !A.ForceFast) { Device d = In.Key1; foreach (Device x in In.All()) if (In.PadLast && x != In.Key1 && x != In.Key2) { d = x; break; } string t = d.BindText(Act.View) + ": CLASSIC/3D   " + (Live ? "" : d.BindText(Act.Fast) + ": FAST   ") + d.BindText(Act.Menu) + ": MENU"; float w = t.Length * 8 + 12, y = three && A.ModernStyle ? 343 : 8; c.Rect(320 - w / 2, y, w, 14, 0xD0000000); c.TextC(t, 320, y + 3, Ink.Text); }
        }
    }

    sealed class GameScreen : PlayScreen
    {
        readonly CartGame game; readonly Matchup m; readonly Season s; readonly bool exhibition; double endAt = -1, house; bool counted;
        public GameScreen(CartGame g, Matchup mu, Season se, bool ex) { game = g; m = mu; s = se; exhibition = ex; house = ex ? 1 : CrowdSound.House(mu, se); }
        public override void Enter(App a) { base.Enter(a); Begin(game.M); }
        /// <summary>The window is closed while the final score is still shown: the game counts all the same.</summary>
        public override void Leave() { base.Leave(); if (counted || exhibition || !game.Finished || game.Trouble != null) return; counted = true; Count(game.Box); }
        /// <summary>The finished game goes into the season.</summary>
        void Count(BoxScore b) { if (s.Shared != null) { A.Net.Count(m, b, 0); return; } s.Apply(m, b); HubScreen.AfterUserGame(A); }
        bool Shared { get { return game.Set.Control[0] < 1 && game.Set.Control[1] < 1; } }
        protected override bool Running { get { return !game.Finished; } }
        protected override CartGame Game { get { return game; } } protected override double House { get { return house; } }
        protected override void Tick() { game.Frame(In.PadFor(0, Shared), Shared ? Pad.None : In.PadFor(1, false)); }
        public override void Frame(Canvas c, bool active)
        {
            Step(active); Hud(c, active); if (!game.Finished) return; if (endAt < 0) { endAt = In.Now + (A.ForceFast ? 0 : 1.2); }
            if (game.Trouble != null) { if (active) { A.Pop(); A.Note(game.Trouble); } return; }
            BoxScore b = game.Box; float y = three && A.ModernStyle ? 274 : 184;       /* modern view: below the stadium scoreboard, which shows the score itself */ c.Rect(170, y, 300, 62, Ink.Deep | 0xFF000000); c.Box(170, y, 300, 62, Ink.Gold); c.TextC("FINAL", 320, y + 8, Ink.Gold); for (int i = 0; i < 2; i++) { Team t = s.Lg.Teams[b.TeamOf(i)]; TeamChip(c, t, 186, y + 24 + i * 15); c.Text(t.FullName.ToUpperInvariant(), 200, y + 24 + i * 15, Ink.Text); c.TextR(b.Runs[i].ToString(), 456, y + 24 + i * 15, b.WinnerSide == i ? Ink.Gold : Ink.Text); }
            if (active && In.Now > endAt && (Nav.Any || In.Click || A.ForceFast)) Done();
        }
        void Done()
        {
            A.Snd.Source = null; A.Snd.Ok(); BoxScore b = game.Box; if (exhibition) { b.Final = true; A.Swap(new BoxScreen(b, s.Lg, game)); return; } counted = true; Count(b); BoxScreen x = new BoxScreen(new List<BoxScore>(new BoxScore[] { b }), 0); if (A.Top == this) A.Swap(x); else A.Push(x);       // somebody else may have taken my club meanwhile: then this page is gone already
        }
        protected override void Menu()
        {
            List<string> o = new List<string>(new string[] { "BACK TO THE GAME", three ? "SWITCH TO THE CLASSIC VIEW" : "SWITCH TO THE 3D VIEW", "BOX SCORE AND LINEUPS", "SIMULATE THE REST", "CONTROLS", "SETTINGS", "LEAVE THE GAME" });
            A.Push(new Ask("GAME MENU", game.Inning < 1 ? "Before the first pitch" : (game.Half == 0 ? "Top" : "Bottom") + " of inning " + game.Inning + ", " + game.Outs + " out", o.ToArray(), delegate(int r)
            {
                if (r == 1) { three = !three; A.Cfg.Set("view3d", three); } else if (r == 2) A.Push(new BoardScreen(game)); else if (r == 3) SimRest(); else if (r == 4) A.Push(new ControlsScreen()); else if (r == 5) A.Push(new SettingsScreen(game, exhibition ? null : s));
                else if (r == 6) A.Push(new Ask("LEAVE THE GAME?", exhibition ? "The game will not be finished." : "This game will not count. You can play it again\nfrom the season page.", new string[] { "KEEP PLAYING", "LEAVE" }, delegate(int q) { if (q == 1) { counted = true; A.Pop(); } }));
            }));
        }
        /// <summary>Run the cartridge silently to the next pitch, then let the simulator finish from that exact spot.</summary>
        void SimRest()
        {
            byte[] ram = game.M.Ram; byte c0 = ram[0xC5], c1 = ram[0xC6]; ram[0xC5] = ram[0xC6] = 0x80;       // the computer finishes a ball in play for both sides
            game.M.Mute = true; game.M.Ppu.NoDraw = true; for (int i = 0; i < 4000 && !game.Quiet && !game.Finished; i++) game.Frame(Pad.None, Pad.None); if (game.Finished) return; if (!game.Quiet) { A.Note("TRY AGAIN BETWEEN PITCHES"); ram[0xC5] = c0; ram[0xC6] = c1; game.M.Mute = game.M.Ppu.NoDraw = false; return; }
            SimGame.Resume(s, m, game.Box, game.ToHandoff()); game.Finished = true; endAt = In.Now; if (active2()) Done();
        }
        bool active2() { return A.Top == this; }
    }

    /// <summary>The cartridge exactly as it shipped.</summary>
    sealed class OriginalScreen : PlayScreen
    {
        /// <summary>null: the original. Otherwise another cartridge, which runs as it is.</summary>
        readonly Custom rom; public OriginalScreen() { } public OriginalScreen(Custom u) { rom = u; } byte[] File { get { return rom != null ? rom.Rom : A.Rom; } }
        public override void Enter(App a) { base.Enter(a); Custom.Running = rom; Begin(new Machine(new Cart(File))); } public override void Leave() { base.Leave(); Custom.Running = null; }
        protected override void Tick() { M.Pad1 = In.PadFor(0, false); M.Pad2 = In.PadFor(1, false); M.RunFrame(); }
        public override void Frame(Canvas c, bool active) { Step(active); Hud(c, active); if (M.Jammed && active) { A.Pop(); A.Note("THE CARTRIDGE PROGRAM STOPPED"); } }
        protected override void Menu()
        {
            A.Push(new Ask("GAME MENU", rom != null ? rom.Name : "Original cartridge, no season.", new string[] { "BACK TO THE GAME", three ? "SWITCH TO THE CLASSIC VIEW" : "SWITCH TO THE 3D VIEW", "RESET THE CONSOLE", "CONTROLS", "SETTINGS", "QUIT TO THE TITLE" }, delegate(int r)
            { if (r == 1) { three = !three; A.Cfg.Set("view3d", three); } else if (r == 2) { M = new Machine(new Cart(File)); V = new View3D(A, M); Restart(); A.Snd.Source = M.Apu; } else if (r == 3) A.Push(new ControlsScreen()); else if (r == 4) A.Push(new SettingsScreen()); else if (r == 5) A.Pop(); }));
        }
    }
}

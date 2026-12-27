using System;
using System.Collections.Generic;
using System.Text;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// What the game says at this moment, for the score display and the stadium's scoreboard. Read from the console after every frame; works for season games,
    /// exhibitions and the untouched cartridge. What the console's picture spells out is taken from its tiles, so words and numbers change in the same frame as on
    /// the television; between those pictures, and for the field view that shows no numbers, the cartridge's own counters are used.
    /// </summary>
    sealed class GameState
    {
        public string[] Club = { "", "" };               // short names, visitors first (three letters in our games, the cartridge's two otherwise)
        public string[] ClubName = { "", "" };           // full names, upper case
        public int[] Rgb1 = new int[2], Rgb2 = new int[2];       // the uniform's two colours as shown on the field (cap and trim; shirt)
        public int[][] Line = { new int[0], new int[0] }; public int[] Runs = new int[2], Hits = new int[2], Errors = new int[2];       // Line: runs by inning, any number of innings; -1 = did not bat
        public int Inning, Half, Balls, Strikes, Outs;   // Half: 0 top (visitors bat), 1 bottom
        public bool[] On = new bool[3];                  // runners on first, second, third
        public string Batter = "", BatterAvg = "", BatterHr = "", Pitcher = "", PitcherEra = ""; public int BatterNo, BatterPos;       // BatterNo: place in the order 1-9; BatterPos: Pos, -1 when not known
        public string Speed = "";                        // pitch speed while the console shows it
        public string Call = "";                         // STRIKE, BALL, OUT, WALK, TIME, BEANBALL, FOUL, SAFE, HOMERUN or a score such as 2-1 while the console shows it
        public string MenuTitle = ""; public string[] Menu = new string[0]; public int MenuAt = -1, MenuSide; public string[] MenuNote = new string[0];       // the cartridge's change list while it is open (HITTER or RELIEF); MenuAt -1: no cursor; MenuSide 0 left, 1 right
        public bool GameOver; public string Clock = "";  // GameOver: the scoreboard says so. Clock: playing time on the scoreboard, h:mm
        public BatView.Scene Scene;                      // what the console shows: Dark, Batting, Board (between innings), Field, Other (its own title and menus)
        public bool HomeRun; public float Cheer;         // Cheer 0..1: excitement of the crowd, rises with hits, runs and home runs and dies away
        bool rush;                                              // a home run inside the park: the cartridge says so only at its end, so the stands go wild at once
        bool BallHigh() { foreach (Figure f in v.Tap.Shown) if (f.Kind == SpriteKind.Ball && f.Field && f.H > 6) return true; return false; }
        public float Party; public int PartyClub, PartyFor;      // Party 0..1: the stands celebrate a home run, from the moment the ball is gone until the scene ends, then calmer for ten seconds; PartyClub: who hit it (0 visitors, 1 home); PartyFor: frames since then

        public int Frame;                                // console frames read so far: the clock for everything that moves with the game
        public BatView.Scene Lit = BatView.Scene.Other; public int DarkFor;      // the last scene that was not dark, and for how many frames it has been dark since
        public readonly string[] Nick = { "", "" };      // MARINERS; the city for the untouched cartridge
        public bool Finished { get { return game != null && game.Finished; } }      // our own result box stands on the screen
        public bool BigDiamond;                          // field view: the cartridge shows its base diamond, which it does while the ball is far from the infield
        /// <summary>CON POW SPD and VEL BRK STA with their numbers, null: not one of our games.</summary>
        public string[] BatterMarks, PitcherMarks;
        public string BatterFirst = "", PitcherFirst = "";       // first names in our games, otherwise empty
        public string MenuTail(int i) { return i >= 0 && i < tail.Length ? tail[i] : ""; }      // season numbers beside the hand in our games
        public readonly int[] Way = new int[4];          // field view: runners between the bases, from home, first, second, third: 0 nobody, 1 in the first half, 2 in the second
        public readonly int[][] Total = { new int[9], new int[9] };      // AB H 2B 3B HR SO BB SB E, as in the table under the cartridge's scoreboard
        public bool Demo { get { return m != null && m.Ram[0x21] == 7; } }

        readonly Machine m; readonly CartGame game; readonly View3D v; readonly byte[] ram, vram, letters = new byte[8]; readonly StringBuilder text = new StringBuilder(16); string[] tail = new string[0];

        /// <summary>A stretch of tiles that becomes a new string only when a tile changes.</summary>
        struct Cell { public ulong Key; public string Text; }
        Cell name, avg, hr, pname, era, mph, call, clock, title; Picture word; readonly Cell[] rows = new Cell[8]; string dotted = ""; int menuKey, batWho = -2, pitWho = -2, clubKey = -1, overFor;

        static readonly string[] Two = { "CA", "BO", "DT", "MN", "HO", "NY", "SL", "SF", "AM", "NA" }, City = { "CALIFORNIA", "BOSTON", "DETROIT", "MINNESOTA", "HOUSTON", "NEW YORK", "ST. LOUIS", "SAN FRANCISCO", "AMERICAN", "NATIONAL" };
        const int Uniforms = 0x9EA8;                     // three colours for each club: cap and trim, skin, shirt and trousers

        /// <summary>game: null for the untouched cartridge and its demo.</summary>
        public GameState(Machine machine, View3D view, CartGame g)
        {
            m = machine; v = view; game = g; BatterPos = -1; if (m == null) { Rgb1[0] = 0x1230B0; Rgb2[0] = 0xB0B0B0; Rgb1[1] = 0x101010; Rgb2[1] = 0xF0A000; return; }
            ram = m.Ram; vram = m.Ppu.Vram; Clubs(); for (int t = 0; t < 2; t++) { runsWere[t] = ram[0x118 + t]; hitsWere[t] = ram[0x661 + t * 16]; strikeouts[t] = ram[0x665 + t * 16]; }
        }

        /// <summary>After every console frame, also during fast-forward: some hundred byte comparisons, new strings only when something changed.</summary>
        public void Read()
        {
            Frame++; if (m == null) return; v.Bat.Update(); Scene = v.Bat.Now; if (Scene == BatView.Scene.Dark) DarkFor++; else { DarkFor = 0; Lit = Scene; }
            BigDiamond = false; Clubs(); Counters(); if (Scene == BatView.Scene.Batting) Batting(); else { Speed = ""; Close(); if (Scene == BatView.Scene.Board) Board(); else if (Scene == BatView.Scene.Field) Field(); else Call = ""; } Paint(); Crowd();
        }

        // ------------------------------------------------------------------ who plays

        void Clubs()
        {
            int k = game != null ? 256 : (ram[0x116] & 15) << 4 | ram[0x117] & 15; if (k == clubKey) return; clubKey = k;
            for (int t = 0; t < 2; t++)
            {
                int slot = ram[0x116 + t] & 15; if (game != null) { Team q = game.Set.Lg.Teams[game.Set.Team[t]]; Club[t] = q.Abbr; ClubName[t] = q.FullName.ToUpperInvariant(); Nick[t] = q.Nick.ToUpperInvariant(); slot = t; } else if (Custom.Running != null && Custom.Running.Problem == "" && slot < 10) { string[] q = Custom.Running.Club[slot]; Club[t] = q[2]; ClubName[t] = (q[0] + " " + q[1]).ToUpperInvariant(); Nick[t] = q[1].ToUpperInvariant(); } else { Club[t] = slot < 10 ? Two[slot] : ""; ClubName[t] = Nick[t] = slot < 10 ? City[slot] : ""; }
                if (slot < 10) { Rgb1[t] = Ppu.Rgb[m.Cart.Prg[Uniforms + slot * 3] & 63]; Rgb2[t] = Ppu.Rgb[m.Cart.Prg[Uniforms + slot * 3 + 2] & 63]; }
            }
        }

        int look1 = -1, steady;
        /// <summary>The colours the two teams wear on the field: palette 0 dresses the side at bat, palette 1 the other. Taken over when they stood still for some frames, so that a dark or half-loaded palette is never seen here.</summary>
        void Paint()
        {
            if (Scene != BatView.Scene.Batting && Scene != BatView.Scene.Field || !v.Tap.Visible) { steady = 0; return; } byte[] c = v.Tap.Colours; int k = c[1] | c[3] << 6 | c[5] << 12 | c[7] << 18 | (Scene == BatView.Scene.Batting ? v.Bat.AwayBats ? 0 : 1 : ram[0x8E] != 0 ? Half : ram[0x115] != 0 ? 1 : 0) << 24;
            if (k != look1) { look1 = k; steady = 0; return; } if (++steady != 6 || c[2] != Uniform.Skin || c[6] != Uniform.Skin || c[1] == c[3] && c[5] == c[7]) return;
            int bat = k >> 24; Rgb1[bat] = Ppu.Rgb[c[1] & 63]; Rgb2[bat] = Ppu.Rgb[c[3] & 63]; Rgb1[1 - bat] = Ppu.Rgb[c[5] & 63]; Rgb2[1 - bat] = Ppu.Rgb[c[7] & 63];
        }

        // ------------------------------------------------------------------ the cartridge's counters

        readonly int[] runsWere = new int[2], before = new int[2]; int halfWas = -1; readonly List<int>[] mine = { new List<int>(), new List<int>() };

        void Counters()
        {
            bool over = ram[0x8E] != 0; for (int t = 0; t < 2; t++) { int o = 0x660 + t * 16; for (int i = 0; i < 9; i++) Total[t][i] = ram[o + i]; Runs[t] = ram[0x118 + t]; Hits[t] = ram[o + 1]; Errors[t] = ram[o + 8]; }
            if (Inning == 0 || !over && (Scene == BatView.Scene.Board || ram[0x22] > 3)) { Inning = ram[0x114]; Half = ram[0x115] != 0 ? 1 : 0; }         // when the game is decided the cartridge still counts on to a half-inning that is never played
            Balls = Math.Min(3, (int)ram[0x11D]); Strikes = Math.Min(2, (int)ram[0x11C]); Outs = Math.Min(3, (int)ram[0x11E]);
            for (int i = 0; i < 3; i++) On[i] = ram[0xB3 + i] != 0; for (int i = 0; i < 4; i++) Way[i] = 0;
            if (!over) { GameOver = false; overFor = 0; } HomeRun = Scene == BatView.Scene.Field && ram[0x8F] != 0;
            if (game == null) ByInning(over); else for (int t = 0; t < 2; t++) { List<int> l = game.Box.Line[t]; int n = l.Count; if (over && t == 1 && n < 9 && game.Box.Line[0].Count == 9 && Scene == BatView.Scene.Board) n = 9; Line[t] = Trim(Line[t], n); for (int i = 0; i < n; i++) Line[t][i] = i < l.Count ? l[i] : -1; }
        }

        /// <summary>Runs by inning of the untouched cartridge, kept from its running score. Its own list ($014B for the visitors, $015B for the home side) holds one digit for each inning and starts again after the tenth.</summary>
        void ByInning(bool over)
        {
            int inning = ram[0x114], half = ram[0x115] != 0 ? 1 : 0, now = inning * 2 + half; if (inning == 0 || Scene == BatView.Scene.Other) { if (inning == 0 && mine[0].Count + mine[1].Count > 0) { mine[0].Clear(); mine[1].Clear(); } halfWas = -1; Line[0] = Trim(Line[0], 0); Line[1] = Trim(Line[1], 0); return; }
            if (now < halfWas || halfWas < 0 && !over)
            {   // a new game, or we begin to listen in the middle of one
                for (int t = 0; t < 2; t++) { mine[t].Clear(); int sum = 0, n = t == 0 ? inning - 1 + half : inning - 1; for (int i = 0; i < n; i++) { int d = i < 10 ? ram[0x14E + t * 14 + i] : 0; if (d > 9) d = 0; mine[t].Add(d); sum += d; } before[t] = sum; }
                halfWas = now;
            }
            if (!over) halfWas = now; int s = halfWas & 1, n2 = halfWas >> 1; if (halfWas >= 2 && (mine[s].Count >= n2 || !over && ram[0x22] >= 6)) { while (mine[s].Count < n2) { before[s] = 0; foreach (int q in mine[s]) before[s] += q; mine[s].Add(0); } mine[s][n2 - 1] = Math.Max(0, ram[0x118 + s] - before[s]); }
            if (over && Scene == BatView.Scene.Board && mine[0].Count == 9 && mine[1].Count == 8) mine[1].Add(-1);      // the cartridge writes an X only in the ninth
            for (int t = 0; t < 2; t++) { Line[t] = Trim(Line[t], mine[t].Count); for (int i = 0; i < mine[t].Count; i++) Line[t][i] = mine[t][i]; }
        }
        static int[] Trim(int[] a, int n) { return a.Length == n ? a : new int[n]; }

        // ------------------------------------------------------------------ the batting picture

        int T(int row, int col) { return vram[row * 32 + col]; }
        static char Letter(int t) { return t < 10 ? (char)('0' + t) : t < 36 ? (char)('A' + t - 10) : t == 0x25 ? '.' : t >= 0x28 && t < 0x42 ? (char)('A' + t - 0x28) : ' '; }
        /// <summary>The upper-case text on n tiles (8 at most) of the name table; true when it is not the same as before.</summary>
        bool Spell(ref Cell c, int at, int n)
        {
            ulong k = 1; for (int i = 0; i < n; i++) k = k << 7 | (uint)(vram[at + i] >= 0x80 ? 0x7F : vram[at + i]); if (c.Text != null && c.Key == k) return false;
            text.Length = 0; for (int i = 0; i < n; i++) text.Append(Letter(vram[at + i])); c.Key = k; c.Text = text.ToString().Trim(); return true;
        }

        void Batting()
        {
            bool away = v.Bat.AwayBats; int a = away ? 0 : 24, b = away ? 1 : 24, p = away ? 24 : 1; Half = away ? 0 : 1;
            if (v.Bat.Score.Shown && T(14, a + 5) < 10) { Inning = T(14, a + 4) < 10 ? T(14, a + 4) * 10 + T(14, a + 5) : T(14, a + 5); for (int t = 0; t < 2; t++) if (T(15 + t, a + 5) < 10) Runs[t] = Number(15 + t, a + 4); }
            if (v.Bat.Count.Shown && T(18, a + 5) < 10) { Balls = T(18, a + 5); Strikes = T(19, a + 5); Outs = T(20, a + 5); }
            int side = away ? 0 : 1, tag = T(24, b); if (tag > 0x42 && tag < 0x4C) { BatterNo = tag - 0x42; bool ch = Spell(ref name, 24 * 32 + b + 1, 6); int w = game == null ? -1 : game.CurBatter[side]; if (ch || w != batWho) { batWho = w; int who = Who(w, side, false, name.Text, 24 * 32 + b + 1, ref Batter, ref BatterFirst); BatterMarks = Marks(who); BatterPos = who < 0 ? -1 : At(side, who); } }
            if (T(26, b + 3) < 10) { if (Spell(ref avg, 26 * 32 + b + 3, 3)) dotted = "." + avg.Text; BatterAvg = dotted; Spell(ref hr, 27 * 32 + b + 3, 2); BatterHr = hr.Text; } else if (T(26, b + 3) >= 0x80) BatterAvg = BatterHr = "";
            if (T(24, p) == 0x42) { bool ch = Spell(ref pname, 24 * 32 + p + 1, 6); int w = game == null ? -1 : game.CurPitcher[1 - side]; if (ch || w != pitWho) { pitWho = w; PitcherMarks = Marks(Who(w, 1 - side, true, pname.Text, 24 * 32 + p + 1, ref Pitcher, ref PitcherFirst)); } if (T(26, p + 3) < 10) { Spell(ref era, 26 * 32 + p + 3, 4); PitcherEra = era.Text; } }
            if (v.Bat.Speed.Shown) { Spell(ref mph, 12 * 32 + 14, 3); Speed = mph.Text; } else Speed = ""; if (v.Bat.Call.Shown) { Spell(ref call, 14 * 32 + 12, 8); Call = call.Text; } else Call = "";
            if (v.Bat.Hitters.Shown) Open(v.Bat.Hitters, side); else if (v.Bat.Relief.Shown) Open(v.Bat.Relief, 1 - side); else Close();
        }
        string[] Marks(int who) { if (who < 0 || game == null) return null; Player q = game.Set.Lg.Players[who]; string[] a = Squad.Labels(q), b = Squad.Marks(q); return new string[] { a[0], a[1], a[2], b[0], b[1], b[2] }; }
        int Number(int row, int col) { int t = T(row, col); return (t < 10 ? t * 10 : 0) + T(row, col + 1); }

        /// <summary>The man behind a six-letter name: his real name when the tiles are those of his card, otherwise the letters as they stand. now: the man the game's record keeper has at work, tried first (he follows a frame after the tiles).</summary>
        int Who(int now, int side, bool arms, string shown, int at, ref string last, ref string first)
        {
            Player q = now >= 0 && Card(game.Set.Lg.Players[now], at) ? game.Set.Lg.Players[now] : Find(side, arms, at) ?? Find(side, !arms, at); if (q == null) { last = shown; first = ""; return -1; } last = q.Last.ToUpperInvariant(); first = q.First.ToUpperInvariant(); return q.Index;
        }
        bool Card(Player q, int at) { for (int i = 0; i < 6; i++) if (q.Card[1 + i] != vram[at + i]) return false; return true; }
        int At(int side, int who) { foreach (BatEntry e in game.Box.Bat[side]) if (e.Player == who) return (int)e.At; return -1; }

        // ------------------------------------------------------------------ the change lists

        void Close() { if (Menu.Length > 0) { Menu = none; MenuNote = none; tail = none; } MenuTitle = ""; MenuAt = -1; menuKey = 0; } static readonly string[] none = new string[0];

        /// <summary>A list is 11 tiles wide with its title in the frame; every second row holds the cursor, a name of six letters and the hand (L or R). side: whose men they are.</summary>
        void Open(BatView.Layer l, int side)
        {
            int c = l.X / 8, n = Math.Min(8, (l.H / 8 - 2) / 2), key = n + 1; Spell(ref title, 10 * 32 + c + 1, 8); MenuTitle = title.Text; MenuSide = c < 16 ? 0 : 1; MenuAt = -1; bool ch = menuKey != key; menuKey = key;
            for (int i = 0; i < n; i++) { int at = (12 + i * 2) * 32 + c + 1; if (vram[at] == 0x6C) MenuAt = i; if (Spell(ref rows[i], at + 1, 8)) ch = true; } if (!ch) return;
            Menu = new string[n]; MenuNote = new string[n]; tail = new string[n];
            for (int i = 0; i < n; i++)
            {
                int at = (12 + i * 2) * 32 + c + 2; string s = rows[i].Text; Menu[i] = s; MenuNote[i] = tail[i] = ""; if (vram[at + 6] != 0x24 || vram[at + 7] != 0x15 && vram[at + 7] != 0x1B) continue; MenuNote[i] = vram[at + 7] == 0x15 ? "L" : "R"; Menu[i] = s.Substring(0, s.Length - 1).Trim();
                Player q = Find(side, title.Text == "RELIEF", at); if (q == null) continue; Menu[i] = q.Last.ToUpperInvariant();
                if (q.IsPitcher) { PitLine y = game.Set.SeasonPit != null ? game.Set.SeasonPit(q.Index) : q.RealPit; double e = y.Era; tail[i] = "ERA " + (y.Outs == 0 ? "-" : e < 9.995 ? e.ToString("0.00", Inv) : Math.Min(99.9, e).ToString("0.0", Inv)); } else { BatLine y = game.Set.SeasonBat != null ? game.Set.SeasonBat(q.Index) : q.RealBat; tail[i] = (y.AB == 0 ? ".000" : Math.Min(.999, y.H / (double)y.AB).ToString(".000", Inv)) + "  " + y.HR + " HR"; }
            }
        }
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        /// <summary>The dressed man whose card has these six letters.</summary>
        Player Find(int side, bool arms, int at)
        {
            if (game == null) return null; CartSetup s = game.Set; League lg = s.Lg; int n = arms ? 1 + s.Pen[side].Length : s.Bench[side].Length + 9; for (int k = 0; k < n; k++)
            {
                int w = arms ? k == 0 ? s.Starter[side] : s.Pen[side][k - 1] : k < s.Bench[side].Length ? s.Bench[side][k] : s.Nine[side].Who[k - s.Bench[side].Length]; if (w >= 0 && Card(lg.Players[w], at)) return lg.Players[w];
            }
            return null;
        }

        // ------------------------------------------------------------------ the other pictures

        /// <summary>Field view: words are sprites whose tiles are the letters themselves, a score has two spaces around its dash; the counters of the little diamond say where the runners are.</summary>
        void Field()
        {
            for (int i = 0; i < 3; i++) On[i] = ram[0x122 + i] != 0; for (int i = 0; i < 4; i++) { int d = ram[0x17F + i]; Way[i] = d == 0 ? 0 : d < 0x80 ? 1 : 2; }
            Figure f = null; if (v.Tap.Visible) foreach (Figure q in v.Tap.Shown) if (q.Kind == SpriteKind.Word) f = q; else if (q.Kind == SpriteKind.Diamond) { BigDiamond = true; Runners(q.Pic.Pieces); } if (f == null) { Call = ""; word = null; return; } if (f.Pic == word) return;
            word = f.Pic; text.Length = 0; foreach (Piece q in f.Pic.Pieces) if (q.Tile != 0x24) text.Append(q.Tile == 0x25 ? '-' : Letter(q.Tile)); Call = text.ToString();
        }

        static readonly byte[] Bare = { 162, 162, 164, 166, 166, 168, 162, 162, 170, 166, 166, 160 };
        /// <summary>While the diamond is on the screen its own twelve tiles are the measure (they follow the counters by a frame): two for each way, then the base; any other tile than the bare line or bag is a runner.</summary>
        void Runners(Piece[] p) { if (p.Length != 12) return; for (int i = 0; i < 4; i++) { if (i < 3) On[i] = p[i * 3 + 2].Tile != Bare[i * 3 + 2]; Way[i] = p[i * 3].Tile != Bare[i * 3] ? 1 : p[i * 3 + 1].Tile != Bare[i * 3 + 1] ? 2 : 0; } }

        /// <summary>The scoreboard between innings lies in the second name table: clock in row 28, line score in rows 0 to 2, the lower screen in rows 4 to 7.</summary>
        void Board()
        {
            Call = ""; word = null; Balls = Strikes = Outs = 0; On[0] = On[1] = On[2] = false; if (Batter != "" || Pitcher != "") { Batter = BatterFirst = BatterAvg = BatterHr = Pitcher = PitcherFirst = PitcherEra = ""; BatterNo = 0; BatterPos = -1; name = pname = era = new Cell(); }      // nobody is at work between innings
            int o = 1024 + 28 * 32 + 14; ulong k = 0; for (int i = 0; i < 4; i++) k = k << 8 | vram[o + i]; if (k != clock.Key) { clock.Key = k; text.Length = 0; for (int i = 0; i < 4; i++) { int t = vram[o + i]; if (t == 0x2B) text.Append(':'); else if (t >= 0x20 && t < 0x2A) text.Append((char)('0' + t - 0x20)); } Clock = text.ToString(); }
            if (ram[0x8E] == 0) return; bool said = false; for (int y = 5; y < 8 && !said; y++) for (int x = 12; x < 20; x++) if (vram[1024 + y * 32 + x] != 0x1E) { said = true; break; } if (said) GameOver = true; overFor++;
        }

        // ------------------------------------------------------------------ the crowd

        readonly int[] hitsWere = new int[2], strikeouts = new int[2], long2 = new int[2], long3 = new int[2]; bool homer; int outsWere; double cheer;
        /// <summary>Half of the noise is gone after about two and a half seconds of play. Everything the home side does well counts more. A high ball that flies far out lifts people from their seats before anybody knows what will become of it.</summary>
        void Crowd()
        {
            cheer *= .9955; for (int t = 0; t < 2; t++)
            {
                double k = t == 1 ? 1 : .55; int r = ram[0x118 + t], h = ram[0x661 + t * 16], d = ram[0x662 + t * 16], p = ram[0x663 + t * 16], s = ram[0x665 + t * 16];
                if (r > runsWere[t]) Up(.55 * k); if (h > hitsWere[t]) Up(.3 * k); if (d > long2[t]) Up(.2 * k); if (p > long3[t]) Up(.3 * k); if (s > strikeouts[t] && t == 0) Up(.35); runsWere[t] = r; hitsWere[t] = h; long2[t] = d; long3[t] = p; strikeouts[t] = s;
            }
            if (HomeRun && !homer) { Up(Half == 1 ? 1 : .6); PartyFor = 0; PartyClub = Half; rush = !BallHigh(); } homer = HomeRun; if (HomeRun) Party = Math.Min(1, Party + (rush ? 1 / 28f : 1 / 80f)); else Party = Math.Max(0, Party - 1 / 640f); PartyFor++; int o = ram[0x11E]; if (o > outsWere && Half == 0 && Scene == BatView.Scene.Field) Up(.16); outsWere = o; if (Scene == BatView.Scene.Field && v.Tap.Visible) foreach (Figure f in v.Tap.Shown) if (f.Kind == SpriteKind.Ball && f.Field) cheer = Math.Max(cheer, Math.Max(0, Math.Min(1, (f.Y - 300) / 70)) * Math.Max(0, Math.Min(1, f.H / 40)) * (Half == 1 ? .55 : .40)); if (GameOver && overFor < 240) cheer = Math.Max(cheer, Runs[1] > Runs[0] ? 1 : .35); Cheer += (float)((cheer - Cheer) * .07);
        }
        void Up(double by) { cheer = Math.Min(1, cheer + by); }
    }
}

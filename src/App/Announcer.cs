using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    sealed partial class App { /// <summary>The voice from the loudspeakers in the 3D views.</summary>
        public readonly Announcer Pa = new Announcer((uint)Environment.TickCount | 1); }

    /// <summary>
    /// The man at the microphone of the ballpark. He calls every man who comes to bat, every time, and every relief pitcher; in the breaks he says how many have come, what the lights of a parked car are doing.
    /// Three threads share the work. The game thread (Frame, After) follows the console and decides what he says; it only ever has one line in mind and throws it away when its moment has passed. A thread of its own (Work) fetches
    /// the pieces from the file and sends them through the horns; the sound thread (Add) plays what lies ready, with the echo of the other loudspeakers and of the bowl, and takes no memory.
    /// He never begins while a ball flies, falls silent when one is hit, and what the pitcher leaves him no time for he leaves out.
    /// </summary>
    sealed class Announcer : ISoundPart
    {
        const int Rate = 48000; const double Fps = Machine.Fps;
        /// <summary>0..1, the setting CROWD NOISE. 0: he has the day off.</summary>
        public volatile float Volume = .7f;
        /// <summary>His loudness: with the option at 70 % his words stand about 6 dB over band and stands. The option moves him half as far as the crowd, or the band would cover him at 30 %.</summary>
        const float Loud = .95f;
        /// <summary>The people he speaks to: they step back for him, and no hawker begins while he speaks or is about to. May stay empty.</summary>
        public CrowdSound Stands;

        // ------------------------------------------------------------------ a line

        public enum Kind { Welcome, Batter, Pitcher, House, Attendance, Stretch, Final, Goodbye }
        /// <summary>Pieces, the silence after each, and which ones may be left out when time is short (the highest Drop first).</summary>
        public sealed class Line
        {
            const int Max = 12; public readonly string[] Name = new string[Max]; public readonly float[] Gap = new float[Max]; public readonly int[] Drop = new int[Max], Begin = new int[Max], End = new int[Max]; public readonly bool[] Gone = new bool[Max];
            public int Count, Man = -1, Who = -1, Side = 1; public Kind What; public double From, Until;       // Man: the piece that is somebody's name, Who: his number in the league; From, Until: when it may begin, in console frames; Last: not to be tried once more
            public bool Last, Late; public int Place = -1; public volatile int State; public volatile bool Told;                        // Place: where its sound lies; State: 0 wanted, 1 ready, -1 impossible; Told: the name has been heard
            public Line Add(string name, double gap, int drop) { if (Count < Max) { Name[Count] = name; Gap[Count] = (float)gap; Drop[Count++] = drop; } return this; }
            public override string ToString() { string s = What.ToString(); for (int i = 0; i < Count; i++) s += (i == 0 ? ": " : " + ") + (Gone[i] ? "(" + Name[i] + ")" : Name[i]); return s; }
        }

        // ------------------------------------------------------------------ the game thread: what is going on

        Machine heard; CartGame game; Random rnd; readonly uint seed; int games; double clock, seats; int frames, st, half, up, expect, attendAt, attendance, held; readonly int[] pit = new int[2], houseAt = new int[2]; bool first, over, relief; Line next, last, bye, hitter, lost; int again = -1, againSide, outs, balls, strikes; readonly int[] gone = { -1, -1 }; int phase; double phaseAt, halfAt;
        readonly HashSet<int> came = new HashSet<int>(), told = new HashSet<int>(); readonly Dictionary<int, string>[] worn = new Dictionary<int, string>[2]; readonly List<int> house = new List<int>(); int stretch, thanks;
        /// <summary>For tests: hears what he begins, ends and breaks off.</summary>
        public Action<string, Line> Log;
        public Announcer(uint start) { seed = start; }
        public bool Ready { get { return ready; } }

        /// <summary>After the console's frames of every picture while a game is shown in 3D. loud: false during fast-forward: then he only keeps up with the game.</summary>
        public void Frame(Machine m, View3D v, CartGame g, double house, bool loud, string root)
        {
            if (thread == null) { if (Volume <= 0) return; Start(root); } if (broken) return; if (Away) next = null; Beat();       // a menu was open: what he had in mind is old
            if (heard != m) New(m, g, house); if (m.Ram[0x21] < 0x10) { Drop(); first = true; held = 0; return; }        // the cartridge's own title and menus
            if (first && !ready && held++ < 180) { clock++; return; }        // the very first game: his thread still opens the file, and the scoreboard stands for nine seconds
            int f = g != null ? g.Frames : frames + 1, n = f - frames; frames = f; clock += Math.Max(0, n); Follow(m.Ram, v, loud && Volume > 0 && (first || n < 40)); Pump(st < 8 || st > 10 || outs == 3 || st == 8 && (hitter != null || next != null && next.Late)); Ask(next != null || hitter != null || lost != null);
        }
        /// <summary>The game is over and its last picture stands still: he says the score and good night.</summary>
        public void After(double seconds) { if (heard == null || broken) return; if (Away || !over) next = bye = null; Beat(); clock += seconds * Fps; Pump(true); Ask(next != null || bye != null); }
        /// <summary>The classic view: nothing is to be heard, and what happens there he does not make up for later.</summary>
        public void Rest() { if (heard == null) return; Drop(); first = true; }
        void Ask(bool hush) { CrowdSound c = Stands; if (c != null) c.Hold = hush; }

        void New(Machine m, CartGame g, double many)
        {
            Drop(); heard = m; game = g; seats = many; rnd = new Random((int)(seed * 7919 + games++ * 104729 & 0x7FFFFFFF)); came.Clear(); told.Clear(); first = true; held = 0; over = false; last = bye = hitter = lost = null; outs = 0; again = -1; expect = -1; frames = g != null ? g.Frames : 0; worn[0] = worn[1] = null;
            // One number of visitors and one or two calls of the house, each in a break of its own; the stretch has the middle of the seventh.
            attendAt = new int[] { 11, 12, 13, 14, 16 }[rnd.Next(5)]; houseAt[0] = 5 + rnd.Next(6); while (houseAt[0] == attendAt) houseAt[0]--; houseAt[1] = rnd.Next(2) == 0 ? 99 : 16 + rnd.Next(3); if (houseAt[1] == attendAt) houseAt[1]++; attendance = g != null ? People() : 0;
        }

        /// <summary>Looks at the console's memory: who is up, who pitches, which inning, does the ball fly. fresh: he follows the game live and may speak about what is new.</summary>
        void Follow(byte[] r, View3D v, bool fresh)
        {
            int was = st, now = r[0x114] * 2 + (r[0x115] != 0 ? 1 : 0); st = r[0x22]; if (st == 10 && was != 10) Cut(); if (!fresh) Drop(); calls = st >= 11 && st <= 13; balls = r[0x11C]; strikes = r[0x11D]; Clock(r);
            if (first)
            {   // the game begins, or he comes in the middle of it (from the classic view)
                first = false; half = now; halfAt = clock + 5.2 * Fps; relief = false; gone[0] = gone[1] = -1; over = r[0x8E] != 0; up = -1; if (game != null) { for (int t = 0; t < 2; t++) { pit[t] = game.CurPitcher[t]; if (worn[t] == null) worn[t] = Shirts(t); } if (now > 2 || game.CurBatter[0] >= 0) { up = game.CurBatter[now & 1]; if (game.Box.Bat[0].Count > 0) for (int t = 0; t < 2; t++) foreach (BatEntry e in game.Box.Bat[t]) if (e.Line.AB + e.Line.BB + e.Line.HBP > 0) { came.Add(e.Player); told.Add(e.Player); } } }
                outs = r[0x11E]; if (now <= 2 && up < 0 && !over && st < 6 && last == null && fresh) Welcome(); return;
            }
            if (last != null && last.Told && last.Who >= 0) told.Add(last.Who);
            if (r[0x8E] != 0) { if (!over && st != 10) { over = true; next = hitter = lost = null; again = -1; if (fresh) Final(); } half = now; return; } if (over) return;
            int o = r[0x11E]; if (o != outs) { outs = o; if (o == 3) { hitter = lost = null; if (fresh && now == half) Third(now + 1 >> 1, now + 1 & 1, was == 10 || st == 10); } }
            if (now != half) { half = now; halfAt = clock; hitter = lost = null; if (againSide == (now & 1)) again = -1; gone[0] = gone[1] = -1; expect = -1; if (game != null) up = game.CurBatter[now & 1]; if (fresh) Between(now >> 1, now & 1); else if (game != null) came.Add(Next(now & 1)); return; }
            if (game == null) return; int side = now & 1, field = 1 - side;
            // A relief pitcher. The cartridge's computer always takes the next man of its list and ours has made up his mind, so he can be announced while the umpire still holds up his hands.
            bool asks = st == 0x11 && v != null && v.Bat.Relief.Shown; if (asks && !relief && game.Set.Control[field] < 0 && fresh) { int q = game.Set.Smart ? game.NextArm(field) : After(field, pit[field]); if (q >= 0) { gone[field] = pit[field]; pit[field] = q; Pitcher(field, q, 30); } } relief = asks;
            for (int t = 0; t < 2; t++) if (game.CurPitcher[t] == pit[t]) gone[t] = -1; else if (game.CurPitcher[t] >= 0 && game.CurPitcher[t] != gone[t] && !(relief && t == field)) { bool newcomer = pit[t] >= 0; if (!newcomer || st < 0x10) { pit[t] = game.CurPitcher[t]; if (newcomer && fresh) Pitcher(t, pit[t], 0); } }
            int who = game.CurBatter[side]; if (who != up && who >= 0) { up = who; bool known = who == expect; expect = -1; if (hitter != null && hitter.Who != who) hitter = null; if (lost != null && lost.Who != who) lost = null; if (!known && fresh) Batter(side, who, false); else came.Add(who); }
        }

        /// <summary>How long a ball cannot be hit yet, in seconds: from the times the cartridge takes for its boards, its walks to the plate and a pitch. Whatever he cannot finish before that he does not begin.</summary>
        void Clock(byte[] r)
        {
            int p = st >= 1 && st <= 4 ? 1 : st == 6 || st == 7 ? 2 : st >= 11 && st <= 14 && outs < 3 ? 3 : st >= 0x12 || r[0x8E] != 0 ? 4 : st >= 0x10 ? 5 : outs == 3 && st < 15 ? 9 : st == 8 ? 6 : st == 9 || st == 10 ? 7 : 8; if (p != phase) { phase = p; phaseAt = clock; } double s = (clock - phaseAt) / Fps, plate = 2.5;
            margin = (float)(p == 1 ? Math.Max(plate, 6 - (clock - halfAt) / Fps) : p == 2 ? Math.Max(Swing, plate - s) : p == 3 ? plate + Math.Max(0, 1 - s) : p == 4 ? 99 : p == 5 ? .8 + Swing + (game != null && game.Set.Control[1 - half & 1] < 0 ? Math.Max(0, (game.Set.Smart ? 1.6 : 2.6) - s) : 0) : p == 6 ? Math.Max(0, Swing - s) : p == 7 ? 0 : p == 9 ? Board + plate : plate);
        }
        const double Board = 3.4;        // the scoreboard between two halves of an inning
        const double Swing = 1.45;       // from the pitcher's hand to the bat: 1.6 s in the middle, seldom under 1.3

        // ------------------------------------------------------------------ what he says

        string Club(int side) { return game.Set.Lg.Teams[game.Set.Team[side]].Code; }
        bool Chance(double p) { return rnd.NextDouble() < p; }
        Line Say(Kind what, int side, double from, double until) { Line l = new Line(); l.What = what; l.Side = side; l.From = clock + from; l.Until = clock + until; return l; }
        void Want(Line l) { if (!ready || pack == null) return; for (int i = 0; i < l.Count; i++) if (!pack.Has(l.Name[i])) return; next = l; wanted = l; wake.Set(); }
        void Named(Line l, int who) { l.Man = l.Count; l.Who = who; l.Add("N:" + game.Set.Lg.Players[who].Name, 0, 0); }
        void Number(Line l, int side, int who, double gap, int drop) { string n; if (worn[side] != null && worn[side].TryGetValue(who, out n)) l.Add("NO:" + n, gap, drop); }

        void Welcome()
        {
            Grounds g = heard.Park as Grounds; string park = "W:" + (g != null ? g.Code : ""); if (pack != null && !pack.Has(park)) park = "W:"; Line l = Say(Kind.Welcome, 1, 30, 200).Add(park, .30, 0); if (game != null) l.Add("G:", .10, 0).Add("GV:" + Club(0), .12, 0).Add("GH:" + Club(1), 0, 0); Want(l);
        }

        /// <summary>The next half begins: its first batter is called while the scoreboard stands. After something longer he waits for his turn.</summary>
        void Between(int inning, int side) { if (game != null) { expect = Next(side); if (expect >= 0) Batter(side, expect, true); } }

        /// <summary>The third out, the ball is dead: the stands stretch their legs, and there is time for something longer. But the first batter of the next half has to be called as well, so what leaves no time for his name waits for another break.</summary>
        void Third(int inning, int side, bool play)
        {
            if (game == null || Math.Abs(game.Box.Runs[0] - game.Box.Runs[1]) >= 10) return; int k = inning * 2 + side, first = Next(side); double time = (play ? 1.6 : .5) + Board + 2.4 - .3; if (first >= 0) { string n = "N:" + game.Set.Lg.Players[first].Name; if (pack != null && pack.Has(n)) time -= Seconds(n); } Line l;
            if (inning == 7 && side == 1) { l = Say(Kind.Stretch, 1, 6, 100); l.Add("ST:" + (1 + (stretch = 1 - stretch)), 0, 0); Want(l); return; }
            if (k >= attendAt && k <= 17 && attendance > 0)
            {
                l = Say(Kind.Attendance, 1, 6, 100); l.Add("ATT:A", .08, 0); Count(l, attendance); if (Long(l) > Math.Min(5.6, time) || Chance(.3)) l.Name[0] = Chance(.5) ? "ATT:C" : "ATT:D"; if (Long(l) <= time || k >= 16) { string thank = Chance(.5) ? "ATT:T" : "ATT:U"; if (pack != null && Long(l) + .4 + Seconds(thank) <= time) l.Add(thank, 0, 1); attendance = 0; Want(l); return; }
            }
            if (houseAt[0] <= k || houseAt[1] <= k) { int which = houseAt[0] <= k ? 0 : 1; if (k > 18) { houseAt[which] = 99; return; } int h = House(time); if (h > 0) { houseAt[which] = 99; l = Say(Kind.House, 1, 6, 100); l.Add("H1:" + h, 0, 0); Want(l); } }
        }
        const int Houses = 12;
        /// <summary>A call of the house that he has not made for a long time, this evening or before, and that fits; 0: none does.</summary>
        int House(double time) { int n, tries = 0; do { if (tries++ > 60) return 0; n = 1 + rnd.Next(Houses); } while (house.Contains(n) || pack == null || Seconds("H1:" + n) > time); house.Add(n); if (house.Count > Houses - 4) house.RemoveAt(0); return n; }
        float Long(Line l) { float s = 0; if (pack != null) for (int i = 0; i < l.Count; i++) s += pack.Samples(l.Name[i]) / (float)Recordings.Rate + (i + 1 < l.Count ? l.Gap[i] : 0); return s; }
        /// <summary>31,412: thirty one thousand, four hundred, and twelve.</summary>
        void Count(Line l, int n)
        {
            int k = n / 1000, h = n / 100 % 10, e = n % 100; if (k > 0) l.Add("K:" + k, .05, 0); if (h > 0) l.Add((e > 0 ? "H:" : "HF:") + h, e > 0 ? .02 : .40, 0); if (e > 0) l.Add("A:" + e, .40, 0);
        }

        float Seconds(string piece) { return pack.Samples(piece) / (float)Recordings.Rate; }
        /// <summary>What has to be heard of a line at the least, in seconds.</summary>
        double Least(Line l) { double s = .03; for (int i = 0; i < l.Count; i++) if (l.Drop[i] == 0) s += Seconds(l.Name[i]) + (i + 1 < l.Count ? l.Gap[i] : 0); return s; }

        /// <summary>
        /// Every man, every time he comes to bat. The first time with club, number and position as far as there is time (whoever leads off an inning gets all of it, in the middle of an inning mostly one of the three fits before the bat), later with his number.
        /// What has to wait, because he is still speaking or the pitcher changes, is said before the next pitch that leaves time for it.
        /// </summary>
        void Batter(int side, int who, bool lead)
        {
            Line l = Card(side, who, lead); came.Add(who); if (Talking || next != null && next.What != Kind.Batter) { hitter = l; if (Log != null) Log("waits", l); return; } Want(l); if (next != l && Log != null) Log("no such piece", l);
        }
        Line Card(int side, int who, bool lead)
        {
            bool bench = !came.Contains(who) && Array.IndexOf(game.Set.Bench[side], who) >= 0, known = told.Contains(who); double before = side == 1 ? .17 : .13; Line l = Say(Kind.Batter, side, lead ? 50 : 0, lead ? 170 : 45); if (bench) { l.Until = clock + 150; l.Add("B:" + Club(side), .10, 3); Number(l, side, who, .12, 2); l.Add("POS:PH", before, 0); Named(l, who); return l; }
            string pos = known ? null : Place(side, who); if (known) { if (lead && Chance(.5)) l.Add("B:" + Club(side), .10, 2); Number(l, side, who, before, 1); } else { int less = rnd.Next(2); l.Add("B:" + Club(side), .10, 3); Number(l, side, who, pos != null ? .12 : before, 1 + less); if (pos != null) l.Add(pos, before, 2 - less); } Named(l, who); return l;
        }
        /// <summary>He is silent, and somebody has not been called yet: the man at bat first, then a relief pitcher whose name was cut off.</summary>
        void Waiting()
        {
            if (game == null || !ready || pack == null || next != null || Talking || st == 5 || st > 8 && st < 14 || st >= 15 || st == 14 && (balls > 3 || strikes > 2 || outs > 2)) return; int side = half & 1;       // nor when his turn is over
            if (lost != null) { if (!lost.Told && lost.Who == game.CurBatter[side] && hitter == null) hitter = Again(lost); lost = null; }
            if (hitter != null) { if (hitter.Who != up && hitter.Who != expect) hitter = null; else if (Least(hitter) <= margin || phase == 2 && clock - phaseAt > 1.2 * Fps) {       // the pitcher holds the ball: no use in waiting for a longer pause
                    Line l = hitter; hitter = null; l.Late = true; l.From = clock; l.Until = clock + 20; Want(l); } return; }
            if (again < 0 || st < 6 || st == 8 || !told.Contains(up)) return; if (again != game.CurPitcher[againSide] || againSide == side) { again = -1; return; } Line p = Say(Kind.Pitcher, againSide, 0, 20).Add("P:", .10, 0); Number(p, againSide, again, .14, 1); Named(p, again); if (Least(p) > margin) return; p.Last = tries++ > 0; again = -1; Want(p);
        }
        int tries;
        /// <summary>Where he plays, for his first time at bat.</summary>
        string Place(int side, int who) { Lineup n = game.Set.Nine[side]; for (int i = 0; i < 9; i++) if (n.Who[i] == who && n.At[i] != Pos.P) return "POS:" + (int)n.At[i]; return who == game.CurPitcher[side] || who == game.Set.Starter[side] ? "POS:0" : null; }

        void Pitcher(int side, int who, double from)
        {
            if (next != null && next.What == Kind.Batter && (next.Who == up || next.Who == expect)) hitter = Again(next); again = -1; tries = 0; bool both = hitter != null && (hitter.Who == up || hitter.Who == expect); if (both) from = 0;       // the hitter waits for his name as well: be brief
            Line l = Say(Kind.Pitcher, side, from, from + 270).Add(both ? "P:" : "P:" + Club(side), .10, 0); if (!both) Number(l, side, who, .14, 1); Named(l, who); Want(l);
        }

        void Final()
        {
            if (game == null) return; int a = game.Box.Runs[0], b = game.Box.Runs[1], w = b > a ? 1 : 0; Line l = Say(Kind.Final, 1, w == 1 ? 110 : 70, 900); if (w == 1) l.Add("WIN:" + Club(1), .40, 0); l.Add(w == 1 ? "FS:2" : "FS:1", .14, 0).Add("T:" + Club(w), .05, 0).Add("S:" + game.Box.Runs[w], .20, 0).Add("T:" + Club(1 - w), .05, 0).Add("SF:" + game.Box.Runs[1 - w], 0, 0); bye = Say(Kind.Goodbye, 1, 0, 0).Add("BYE:" + (1 + (thanks = 1 - thanks)), 0, 0);
            if (pack != null && !pack.Has("S:" + game.Box.Runs[w])) { l = bye; bye = null; l.From = clock + 110; l.Until = clock + 900; } Want(l);       // without the ten-run rule there can be more runs than he has numbers for
        }

        // ------------------------------------------------------------------ who is who, how many have come

        /// <summary>The next batter of this side, read from the order the console keeps.</summary>
        int Next(int side)
        {   // when somebody goes back to an earlier relief pitcher, the cartridge has two men for the ninth place; the one who pitches comes to bat
            try { SimGame.Handoff h = game.ToHandoff(); int w = h.Nine[side].Who[h.Slot[side]], p = game.CurPitcher[side]; return !game.Set.DH && p >= 0 && w != p && (w == game.Set.Starter[side] || Array.IndexOf(game.Set.Pen[side], w) >= 0) ? p : w; } catch (Exception) { return -1; }
        }
        int After(int side, int pitcher) { bool found = pitcher == game.Set.Starter[side]; foreach (int p in game.Set.Pen[side]) { if (p < 0) continue; if (found) return p; found = p == pitcher; } return -1; }

        /// <summary>The numbers on the backs of the sixteen men dressed for the game, as Jersey.cs paints them: when two of a club wore the same one during the year, the one who played less has another.</summary>
        Dictionary<int, string> Shirts(int side)
        {
            if (numbers == null) return null; CartSetup s = game.Set; League lg = s.Lg; Team c = lg.Teams[s.Team[side]]; Dictionary<int, string> no = numbers.Club(lg.Year, c), r = new Dictionary<int, string>(); Player[] p = new Player[16]; int b = 8; for (int i = 0; i < 8; i++) p[i] = Man(s.Nine[side].Who[i]); if (s.DH) p[b++] = Man(s.Nine[side].Who[8]); foreach (int q in s.Bench[side]) if (b < 12 && q >= 0) p[b++] = Man(q); b = 12; p[b++] = Man(s.Starter[side]); foreach (int q in s.Pen[side]) if (b < 16 && q >= 0) p[b++] = Man(q);
            HashSet<string> taken = Numbers.Gone(c.Code, no.Values); string[] n = new string[16]; string v; for (int i = 0; i < 16; i++) if (p[i] != null) n[i] = no.TryGetValue(p[i].Index, out v) ? v : Numbers.Free(p[i].Id, p[i].IsPitcher, taken);
            for (int i = 0; i < 16; i++) for (int k = i + 1; k < 16; k++) { if (n[i] == null || n[k] == null || n[i] != n[k]) continue; int less = Much(p[i]) < Much(p[k]) ? i : k; n[less] = Numbers.Free(p[less].Id, less > 11, taken); taken.Add(n[less]); }
            for (int i = 0; i < 16; i++) if (p[i] != null) r[p[i].Index] = n[i]; return r;
        }
        Player Man(int i) { return i < 0 ? null : game.Set.Lg.Players[i]; }
        static int Much(Player p) { return p.IsPitcher ? p.RealPit.G * 3 : p.RealBat.G; }

        // Mean attendance of a home date in 1986 and 1987 (season's total over home games, Lahman's data) and about how many the park held.
        static readonly string[] Codes = { "ATL", "BAL", "BOS", "CAL", "CHA", "CHN", "CIN", "CLE", "DET", "HOU", "KCA", "LAN", "MIL", "MIN", "MON", "NYA", "NYN", "OAK", "PHI", "PIT", "SDN", "SEA", "SFN", "SLN", "TEX", "TOR" };
        static readonly int[] In86 = { 17126, 24977, 26514, 32389, 17584, 23239, 20894, 18170, 23450, 21411, 28652, 37324, 15813, 15499, 14112, 28350, 34168, 15839, 24167, 12357, 22293, 12549, 18873, 30518, 20889, 30315 }, In87 = { 15030, 22386, 27894, 33288, 14914, 25439, 26978, 13307, 25455, 23579, 29537, 34536, 23571, 25703, 22844, 29971, 37458, 20727, 25927, 14336, 17951, 14003, 23669, 37927, 21766, 34302 };
        static readonly int[] Holds = { 52007, 53371, 33583, 59900, 43931, 37242, 52392, 59900, 52806, 47690, 40625, 56000, 53192, 55244, 58838, 57545, 55601, 50219, 59900, 54490, 58433, 59438, 58000, 50222, 43508, 43737 };
        static readonly float[] Rings = { 1.7f, 1.4f, 1.2f, 1.7f, 1.5f, 1.2f, 1.8f, 1.8f, 1.6f, 3.4f, 1.3f, 1.4f, 1.4f, 3.6f, 2.0f, 1.7f, 1.6f, 1.7f, 1.9f, 1.8f, 1.6f, 3.9f, 1.6f, 1.8f, 1.3f, 1.3f };       // seconds, as the stands ring in CrowdSound
        int People()
        {
            int c = Array.IndexOf(Codes, Club(1)); if (c < 0) return 0; Grounds g = heard.Park as Grounds; int p = g != null ? Array.IndexOf(Codes, g.Code) : c; int holds = Holds[p < 0 ? c : p], n = (int)((game.Set.Lg.Year == 1986 ? In86 : In87)[c] * seats * (.84 + .32 * rnd.NextDouble())); if (n > holds) n = holds - rnd.Next(300); n = Math.Max(1200, n); return n % 1000 == 0 ? n + 1 + rnd.Next(99) : n;
        }

        // ------------------------------------------------------------------ from the game to the sound

        volatile Line wanted, go, playing; volatile int cuts; volatile bool calls; volatile float margin = 99; volatile int beats; int beatAt; volatile int heardAt; public bool Talking { get { return go != null || playing != null; } } public float Back { get { return room < .0005f ? 0 : room; } }
        void Beat() { beats++; beatAt = heardAt; } bool Away { get { return heardAt - beatAt > Rate * 4 / 10; } }
        void Pump(bool may)
        {
            if (next == null && may) Waiting(); Line l = next; if (Talking) return;
            if (bye != null && last != null && last.What == Kind.Final && l == null) { bye.From = clock + 60; bye.Until = clock + 900; l = bye; bye = null; Want(l); return; }
            if (l == null) return; if (l.State < 0 || clock > l.Until) { if (Log != null) Log(l.State < 0 ? "impossible" : "too late", l); next = null; if (l.What == Kind.Batter && l.State >= 0 && (l.Who == up || l.Who == expect)) hitter = Again(l); return; } if (l.State != 1 || clock < l.From || !may) return;
            next = null; last = l; if (Log != null) Log("says", l); go = l;
        }
        /// <summary>Not another word: the ball is hit, or somebody more important has come. First the waiting line goes, then the sound thread hears of it: the other way round it could still begin one.</summary>
        void Cut()
        {
            Line l = last; bool on = Talking; next = null; go = null; cuts++; if (!on) return; if (Log != null) Log("breaks off", l); if (l != null && l.What == Kind.Pitcher && !l.Told && !l.Last) { again = l.Who; againSide = l.Side; } if (l != null && l.What == Kind.Batter && !l.Told) lost = l;
        }
        Line Again(Line l) { bool bench = false; for (int i = 0; i < l.Count; i++) bench |= l.Name[i] == "POS:PH"; if (bench) came.Remove(l.Who); Line n = Card(l.Side, l.Who, false); came.Add(l.Who); return n; }
        void Drop() { next = null; if (Talking) Cut(); hitter = lost = null; again = -1; calls = false; Ask(false); }

#if TEST
        public bool TestMaking { get { Line l = next; return l != null && l.State == 0; } } public float TestRoom { get { return room; } } public bool TestBroken { get { return broken; } }
        public void TestSay(Machine m, Kind what, int side, params object[] nameAndGap) { heard = m; Beat(); Line l = Say(what, side, 0, 600); for (int i = 0; i < nameAndGap.Length; i += 2) l.Add((string)nameAndGap[i], Convert.ToDouble(nameAndGap[i + 1]), 0); Want(l); if (next == null) Console.WriteLine("NO SUCH PIECE in " + l); }
        public void TestPump() { Beat(); Pump(true); } public void TestCut() { Cut(); } public void TestStart(string root) { Start(root); while (!ready && !broken) Thread.Sleep(5); }
#endif

        // ------------------------------------------------------------------ his own thread: pieces out of the file, through the horns

        volatile bool ready, broken; Recordings pack; Numbers numbers; Thread thread; readonly AutoResetEvent wake = new AutoResetEvent(false); readonly short[][] tape = new short[2][];
        const int Longest = (int)(10.5 * Rate);
        /// <summary>Once: opens the file aside. Without it, or with a damaged one, nobody speaks and nothing else changes.</summary>
        void Start(string root)
        {
            string data = Path.Combine(root, "data"), voice = Path.Combine(data, "announcer.dat"), shirts = Path.Combine(data, "numbers.txt");
#if TEST
            if (Log == null && Environment.GetEnvironmentVariable("RBI_PALOG") != null) Log = delegate(string w, Line l) { Console.WriteLine("PA frame {0} {1} {2}", frames, w, l); };
            voice = Environment.GetEnvironmentVariable("RBI_ANNOUNCER") ?? voice; shirts = Environment.GetEnvironmentVariable("RBI_NUMBERS") ?? shirts;
#endif
            thread = new Thread(delegate() { Work(voice, shirts); }); thread.IsBackground = true; thread.Priority = ThreadPriority.BelowNormal; thread.Name = "announcer"; thread.Start();
        }
        void Work(string voice, string shirts)
        {
            try
            {
                pack = Recordings.Open(voice); if (pack == null) { broken = true; return; } if (File.Exists(shirts)) numbers = new Numbers(shirts); tape[0] = new short[Longest]; tape[1] = new short[Longest]; Horns(); Warm(); ready = true; for (; ; ) { wake.WaitOne(); Line l = wanted; if (l == null || l.State != 0) continue; bool ok; try { ok = Fetch(l); } catch (IOException) { ok = false; } catch (UnauthorizedAccessException) { ok = false; } l.State = ok ? 1 : -1; }
            }
            catch (Exception) { ready = false; broken = true; }
        }
        readonly float[] low = new float[Recordings.Rate * 11];
        bool Fetch(Line l)
        {
            Line a = go, b = playing; int place = a != null && a.Place == 0 || b != null && b.Place == 0 ? 1 : 0, at = 0; short[] t = tape[place]; double k = l.Side == 1 ? Spirit : 1 / Spirit; float g = Drive * (l.Side == 1 ? 1.06f : .94f), strong = l.Side == 1 ? .86f : .75f; using (FileStream f = pack.Begin()) for (int i = 0; i < l.Count; i++) { int n = pack.Read(f, l.Name[i], low); if (n == 0) return false; int end = Through(low, n, t, at, k, g, strong); if (end < 0) return false; l.Begin[i] = at; l.End[i] = at = end; }
            l.Place = place; return true;
        }
        /// <summary>For his own club he speaks a little higher, quicker and louder than for the visitors.</summary>
        const double Spirit = 1.012;
        /// <summary>How hard the horns are driven: the pieces lie in the file at such a level that this makes them clip as little as in the sample the owner chose.</summary>
        const float Drive = 2.25f;

        struct Pass
        {
            double b0, b1, b2, a1, a2, x1, x2, y1, y2;
            public static Pass Peak(double f, double q, double db) { double A = Math.Pow(10, db / 40), w = 2 * Math.PI * f / Rate, al = Math.Sin(w) / (2 * q), a0 = 1 + al / A; Pass z = new Pass(); z.b0 = (1 + al * A) / a0; z.b1 = z.a1 = -2 * Math.Cos(w) / a0; z.b2 = (1 - al * A) / a0; z.a2 = (1 - al / A) / a0; return z; }
            public static Pass High(double f, double q) { double w = 2 * Math.PI * f / Rate, c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al; Pass z = new Pass(); z.b0 = z.b2 = (1 + c) / 2 / a0; z.b1 = -(1 + c) / a0; z.a1 = -2 * c / a0; z.a2 = (1 - al) / a0; return z; }
            public static Pass Low(double f, double q) { double w = 2 * Math.PI * f / Rate, c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al; Pass z = new Pass(); z.b0 = z.b2 = (1 - c) / 2 / a0; z.b1 = (1 - c) / a0; z.a1 = -2 * c / a0; z.a2 = (1 - al) / a0; return z; }
            public float Run(float x) { double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2 + 1e-18; x2 = x1; x1 = x; y2 = y1; y1 = y; return (float)y; }
            public void Clear() { x1 = x2 = y1 = y2 = 0; }
        }
        // horns: no lows, no highs, a nasal hump, a little overdrive
        readonly Pass[] horn = { Pass.High(230, .8), Pass.High(230, .7), Pass.Peak(1100, .9, 5), Pass.Peak(2300, 1.4, 4), Pass.Low(5200, .7), Pass.Low(6500, .7) };
        const int Phases = 128, Taps = 16; readonly float[] kernel = new float[(Phases + 1) * Taps];
        void Horns() { for (int p = 0; p <= Phases; p++) for (int i = 0; i < Taps; i++) { double x = i - (Taps / 2 - 1) - p / (double)Phases, w = Math.Abs(x) >= Taps / 2 ? 0 : .5 + .5 * Math.Cos(Math.PI * x / (Taps / 2)), c = .94; kernel[p * Taps + i] = (float)((x == 0 ? c : Math.Sin(Math.PI * x * c) / (Math.PI * x)) * w); } }
        /// <summary>From 12 to 48 kHz (speed k) and through the horns; gives the place behind the piece, -1 when the tape is full.</summary>
        int Through(float[] x, int n, short[] t, int at, double k, float drive, float strong)
        {
            double step = k * Recordings.Rate / Rate; int many = (int)(n / step); if (at + many > t.Length) return -1; for (int i = 0; i < horn.Length; i++) horn[i].Clear(); for (int o = 0; o < many; o++)
            {
                double p = o * step; int a = (int)p; double q = (p - a) * Phases; int ph = (int)q; float u = (float)(q - ph), s = 0; int c = ph * Taps; for (int i = 0; i < Taps; i++) { int j = a + i - (Taps / 2 - 1); if (j < 0 || j >= n) continue; float w = kernel[c + i]; w += (kernel[c + Taps + i] - w) * u; s += x[j] * w; }
                for (int i = 0; i < horn.Length; i++) s = horn[i].Run(s); t[at + o] = (short)(Math.Tanh(s * drive) * strong * 32767);
            }
            return at + many;
        }

        // ------------------------------------------------------------------ the sound thread

        // Loudspeakers at different distances: the same words come several times, later ones duller and softer. Then the bowl throws them back.
        static readonly double[] LateBy = { .000, .031, .083, .165, .290, .460 }, Strong = { .90, .38, .30, .24, .17, .09 }, Pan = { 0, -.6, .6, -.4, .7, -.7 }; const int Horned = 6, Past = 32768, Ways = 8, WayLong = 8192; static readonly int[] Way = { 2503, 2903, 3307, 3793, 4289, 4793, 5399, 6007 };
        readonly float[] past = new float[Past], ways = new float[Ways * WayLong], damp = new float[Ways], turn = new float[Ways], back = new float[Ways], hornL = new float[Horned], hornR = new float[Horned]; readonly int[] late = new int[Horned]; readonly Pass[] air = new Pass[Horned]; int pastAt; float wet = .38f;
        int piece, at, rest, ringing, cutSeen, beatSeen, since = 1 << 20; bool fading; float gate = 1, level = -1, room, hush; const float Room = .48f;       // room: how far the band and the stands step back while he speaks

        /// <summary>Which park, before a line begins: how long it rings. Under a roof three times as long, so less of it is let in, else the words would drown.</summary>
        void Tune(Machine m)
        {
            Grounds g = m == null ? null : m.Park as Grounds; int k = g == null ? -1 : Array.IndexOf(Codes, g.Code); float ring = k < 0 ? 1.5f : Rings[k]; wet = ring > 3 ? .25f : .38f; ringLong = ring; for (int i = 0; i < Ways; i++) turn[i] = (float)Math.Pow(10, -3.0 * Way[i] / Rate / ring);
        }
        float ringLong = 1.5f; Machine tuned;
        void Silence() { Array.Clear(past, 0, Past); Array.Clear(ways, 0, ways.Length); Array.Clear(damp, 0, Ways); for (int i = 0; i < Horned; i++) air[i].Clear(); ringing = 0; }
        /// <summary>Everything once, so that the sound thread finds all code compiled.</summary>
        void Warm()
        {
            for (int k = 0; k < Horned; k++) { air[k] = Pass.Low(4200 / (1 + LateBy[k] * 2.6), .7); late[k] = (int)(LateBy[k] * Rate); double a = (Pan[k] + 1) * Math.PI / 4; hornL[k] = (float)(Math.Cos(a) * Strong[k]); hornR[k] = (float)(Math.Sin(a) * Strong[k]); }
            Line l = new Line(); foreach (string n in pack.Names) { if (pack.Samples(n) > Recordings.Rate) continue; l.Add(n, .01, l.Count); if (l.Count == 3) break; } Tune(null); if (!Fetch(l)) { margin = 99; return; } float[] b = new float[960]; playing = l; margin = 1; Enter(); for (int i = 0; i < 400; i++) Speak(b, 480); fading = true; for (int i = 0; i < 30; i++) Speak(b, 480); playing = null; Silence(); gate = 1; fading = false; margin = 99; room = hush = 0;
        }

        public void Add(float[] lr, int frames)
        {
            if (!ready) return; int b = beats; if (b != beatSeen) { beatSeen = b; since = 0; } else if (since < 1 << 20) since += frames; heardAt += frames; if (cuts != cutSeen) { cutSeen = cuts; if (playing != null || ringing > 0) fading = true; }
            bool there = since < Rate * 3 / 20 && Volume > 0; if (!there && (playing != null || ringing > 0)) fading = true; if (playing == null && ringing <= 0 && !fading)
            {
                Line g = go; if (g == null || !there) { if (g != null) go = null; if (room < .0005f) return; } else { playing = g; go = null; Machine m = heard; if (m != tuned) { tuned = m; Tune(m); } Enter(); }
            }
            else if (playing == null && !fading && there) { Line g = go; if (g != null) { playing = g; go = null; Enter(); } }       // the echo of the last line still hangs in the air
            Speak(lr, frames);
        }
        void Enter() { ringing = 0; gate = 1; Go(playing, 0, 0); }

        /// <summary>Piece k or the first one after it that is to be said; false: that was all. What does not fit before a bat can meet the ball is left out, but never the name.</summary>
        bool Go(Line l, int k, float pause)
        {
            double left = margin - pause; for (; ; ) { double need = 0; int worst = -1; for (int i = k; i < l.Count; i++) { if (l.Gone[i]) continue; need += (l.End[i] - l.Begin[i]) / (double)Rate + (i + 1 < l.Count ? l.Gap[i] : 0); if (l.Drop[i] > 0 && (worst < 0 || l.Drop[i] > l.Drop[worst])) worst = i; } if (worst < 0 || need <= left) break; l.Gone[worst] = true; }
            while (k < l.Count && l.Gone[k]) k++; if (k >= l.Count) return false; rest = (int)(pause * Rate); piece = k; at = l.Begin[k]; return true;
        }

        void Speak(float[] lr, int frames)
        {
            float vol = (float)Math.Sqrt(Volume * .7f); if (level < 0) level = vol; float quiet = calls ? .45f : 0; Line l = playing; short[] t = l != null ? tape[l.Place] : null; int end = l != null ? l.End[piece] : 0;
            for (int i = 0; i < frames; i++)
            {
                float d = 0; if (l != null)
                {
                    if (rest > 0) rest--; else if (at < end) d = t[at++] * (1f / 32768); if (rest == 0 && at >= end) { if (piece == l.Man) l.Told = true; if (Go(l, piece + 1, l.Gap[piece])) end = l.End[piece]; else { l = null; playing = null; ringing = (int)((ringLong * 1.05f + .5f) * Rate); } }
                }
                else if (ringing > 0) ringing--;
                past[pastAt] = d; float a = 0, b = 0, sum = 0; for (int k = 0; k < Horned; k++) { float s = air[k].Run(past[(pastAt - late[k]) & (Past - 1)]); a += s * hornL[k]; b += s * hornR[k]; } pastAt = (pastAt + 1) & (Past - 1); int w = pastAt & (WayLong - 1);
                for (int k = 0; k < Ways; k++) { float v = ways[k * WayLong + ((w - Way[k]) & (WayLong - 1))]; damp[k] += (v - damp[k]) * .35f; back[k] = damp[k] * turn[k]; sum += back[k]; } sum *= -.25f; for (int k = 0; k < Ways; k++) ways[k * WayLong + w] = back[k] + sum + ((k & 1) == 0 ? a : b) * .3f + 1e-9f;
                float x = a + (back[0] - back[2] + back[4] - back[6]) * wet, y = b + (back[1] - back[3] + back[5] - back[7]) * wet;
                if (fading) { gate -= 1f / (.24f * Rate); if (gate <= 0) { gate = 1; fading = false; if (l != null && l.Man == piece && at > l.Begin[piece] + (l.End[piece] - l.Begin[piece]) * .7) l.Told = true; l = null; playing = null; Silence(); x = y = 0; } }
                level += (vol - level) * .0004f; hush += (quiet - hush) * .0012f; room += ((l != null ? Room : 0) - room) * (l != null ? .0004f : .00006f); float g = (fading ? gate * gate * (3 - 2 * gate) : 1) * level * Loud * (1 - hush), make = 1 - room; lr[2 * i] = lr[2 * i] * make + x * g; lr[2 * i + 1] = lr[2 * i + 1] * make + y * g;
            }
            CrowdSound c = Stands; if (c != null) c.Speaker = l != null ? 1 : 0;
        }
    }
}

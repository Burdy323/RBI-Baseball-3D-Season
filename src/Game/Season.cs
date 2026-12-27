using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace RbiSeason.Game
{
    /// <summary>Nine batters in order plus the starting pitcher.</summary>
    public sealed class Lineup
    {
        public readonly int[] Who = new int[9];
        public readonly Pos[] At = new Pos[9];
        public Lineup Clone() { Lineup l = new Lineup(); Array.Copy(Who, l.Who, 9); Array.Copy(At, l.At, 9); return l; }
        public bool Has(int p) { return Array.IndexOf(Who, p) >= 0; }
        public void Save(BinaryWriter w) { for (int i = 0; i < 9; i++) { w.Write((short)Who[i]); w.Write((byte)At[i]); } }
        public static Lineup Load(BinaryReader r) { Lineup l = new Lineup(); for (int i = 0; i < 9; i++) { l.Who[i] = r.ReadInt16(); l.At[i] = (Pos)r.ReadByte(); } return l; }
    }

    /// <summary>What a manager controls: four lineups, a rotation and bullpen roles.</summary>
    public sealed class ClubPlan
    {
        /// <summary>[0] vs RHP with DH, [1] vs LHP with DH, [2] vs RHP no DH, [3] vs LHP no DH. Pitcher slots hold -1.</summary>
        public readonly Lineup[] Lineups = new Lineup[4];
        public readonly int[] Rotation = { -1, -1, -1, -1, -1 };
        public readonly int[] Bullpen = { -1, -1, -1, -1, -1, -1 };      // closer, setup, setup, middle, middle, long
        public int NextTurn;
        public ClubPlan Clone() { ClubPlan p = new ClubPlan(); for (int i = 0; i < 4; i++) p.Lineups[i] = Lineups[i] == null ? null : Lineups[i].Clone(); Array.Copy(Rotation, p.Rotation, 5); Array.Copy(Bullpen, p.Bullpen, 6); p.NextTurn = NextTurn; return p; }
        public static readonly string[] PenRoles = { "CLOSER", "SETUP", "SETUP", "MIDDLE", "MIDDLE", "LONG" };
        public void Save(BinaryWriter w) { foreach (Lineup l in Lineups) l.Save(w); foreach (int v in Rotation) w.Write((short)v); foreach (int v in Bullpen) w.Write((short)v); w.Write((byte)NextTurn); }
        public static ClubPlan Load(BinaryReader r) { ClubPlan p = new ClubPlan(); for (int i = 0; i < 4; i++) p.Lineups[i] = Lineup.Load(r); for (int i = 0; i < 5; i++) p.Rotation[i] = r.ReadInt16(); for (int i = 0; i < 6; i++) p.Bullpen[i] = r.ReadInt16(); p.NextTurn = r.ReadByte(); return p; }
    }

    public sealed class Record
    {
        public int W, L, RS, RA, HW, HL, DW, DL, Streak; public readonly List<bool> Last = new List<bool>();
        public int G { get { return W + L; } }
        public double Pct { get { return G == 0 ? 0 : (double)W / G; } }
        public string L10 { get { int w = 0, n = Math.Min(10, Last.Count); for (int i = Last.Count - n; i < Last.Count; i++) if (Last[i]) w++; return w + "-" + (n - w); } }
        public string StreakText { get { return Streak == 0 ? "-" : (Streak > 0 ? "W" : "L") + Math.Abs(Streak); } }
    }

    /// <summary>A best-of-n postseason series (best of 7 in 1986 and 1987).</summary>
    public sealed class Series
    {
        public string Name; public int High, Low;        // High hosts games 1, 2, 6 and 7
        public int HighW, LowW, StartDay, Need = 4;
        public readonly List<BoxScore> Games = new List<BoxScore>();
        public bool Done { get { return HighW == Need || LowW == Need; } }
        public int Winner { get { return HighW == Need ? High : LowW == Need ? Low : -1; } }
        public int HomeOfGame(int n) { return Need == 1 ? High : (n < 2 || n > 4) ? High : Low; }
        public int DayOfGame(int n) { return StartDay + n + (n >= 2 ? 1 : 0) + (n >= 5 ? 1 : 0); }
        public void Save(BinaryWriter w) { w.Write(Name); w.Write((byte)High); w.Write((byte)Low); w.Write((byte)HighW); w.Write((byte)LowW); w.Write((short)StartDay); w.Write((byte)Need); w.Write((byte)Games.Count); foreach (BoxScore b in Games) b.Save(w); }
        public static Series Load(BinaryReader r) { Series s = new Series(); s.Name = r.ReadString(); s.High = r.ReadByte(); s.Low = r.ReadByte(); s.HighW = r.ReadByte(); s.LowW = r.ReadByte(); s.StartDay = r.ReadInt16(); s.Need = r.ReadByte(); int n = r.ReadByte(); while (n-- > 0) s.Games.Add(BoxScore.Load(r)); return s; }
    }

    /// <summary>A game waiting to be played: regular season or postseason.</summary>
    public sealed class Matchup
    {
        public int Away, Home, Day, SchedIndex = -1; public Series Series; public bool DH;
        /// <summary>Shared seasons only: the number of the game in the log (GameKey.Code), -1 not set.</summary>
        public int Code = -1;
        public string Title(League lg) { return lg.Teams[Away].Abbr + " AT " + lg.Teams[Home].Abbr; }
    }

    public sealed class Season
    {
        public readonly League Lg;
        public int UserTeam, Today;                  // Today: days since opening day
        public readonly DateTime Opening;
        public readonly BatLine[] Bat; public readonly PitLine[] Pit;            // regular season totals
        public readonly BatLine[] PostBat; public readonly PitLine[] PostPit;    // postseason totals
        public readonly Record[] Rec = new Record[26];
        public readonly BoxScore[] Results;
        public readonly ClubPlan[] Plan = new ClubPlan[26];
        public readonly int[] LastStart, LastPitched, Fatigue;
        public readonly List<Series> Post = new List<Series>();
        public readonly List<string> News = new List<string>();
        public int LastRegularDay;
        public string FileName;
        public bool MercyRule = true, LiveStats = true; public int Difficulty = 1;
        public int TodaysStarter = -1;               // user's one-day override
        public Random Rng = TestSeed != 0 ? new Random(TestSeed) : new Random(); public static int TestSeed;
        public readonly int[] DayOf;                 // calendar day for each scheduled game

        /// <summary>The season several players share, of which this is one player's picture; null in single player. Then Pending, UserGame, Apply, Simulate, FinishDay, Dress, Trade and Save go through it.</summary>
        public SharedLeague Shared;
        /// <summary>Clubs with a manager in a shared season, null in single player.</summary>
        public bool[] Men;
        /// <summary>Does somebody look after this club's lineups, rotation and bullpen himself?</summary>
        public bool Managed(int team) { return Men == null ? team == UserTeam : team >= 0 && Men[team]; }
        /// <summary>Only arithmetic that gives the same bits on every PC, and no ties left to chance: for everything that several PCs work out for themselves.</summary>
        public readonly bool Exact;

        public Season(League lg, int userTeam) : this(lg, userTeam, null) { }
        /// <param name="ready">Default plans of all clubs (see Standard); null: single player, which makes them itself.</param>
        internal Season(League lg, int userTeam, ClubPlan[] ready)
        {
            Exact = ready != null; Lg = lg; UserTeam = userTeam; int n = lg.Players.Count;
            Bat = new BatLine[n]; Pit = new PitLine[n]; PostBat = new BatLine[n]; PostPit = new PitLine[n]; LastStart = new int[n]; LastPitched = new int[n]; Fatigue = new int[n];
            for (int i = 0; i < n; i++) { Bat[i] = new BatLine(); Pit[i] = new PitLine(); PostBat[i] = new BatLine(); PostPit[i] = new PitLine(); LastStart[i] = LastPitched[i] = -99; }
            for (int i = 0; i < 26; i++) { Rec[i] = new Record(); if (i >= lg.Teams.Count) continue; Plan[i] = !Exact ? AutoPlan(i) : i < ready.Length ? ready[i].Clone() : null; }
            Results = new BoxScore[lg.Schedule.Count]; DayOf = new int[lg.Schedule.Count]; Opening = lg.Schedule[0].Date;
            for (int i = 0; i < DayOf.Length; i++) DayOf[i] = (lg.Schedule[i].Date - Opening).Days;
            LastRegularDay = DayOf[DayOf.Length - 1];
        }

        /// <summary>The computer's own plans for all clubs as the rosters are now, made for shared seasons.</summary>
        internal static ClubPlan[] Standard(League lg) { Season s = new Season(lg, -1, new ClubPlan[0]); ClubPlan[] p = new ClubPlan[26]; for (int i = 0; i < 26; i++) p[i] = s.AutoPlan(i); return p; }
        /// <summary>Back to opening day in place: whoever holds this season keeps a good one. Rosters and plans stay as they are.</summary>
        internal void Clear()
        {
            for (int i = 0; i < Bat.Length; i++) { Bat[i] = new BatLine(); Pit[i] = new PitLine(); PostBat[i] = new BatLine(); PostPit[i] = new PitLine(); LastStart[i] = LastPitched[i] = -99; Fatigue[i] = 0; }
            for (int i = 0; i < 26; i++) { Rec[i] = new Record(); probDay[i] = -1; } Array.Clear(Results, 0, Results.Length); Post.Clear(); News.Clear(); Today = 0; TodaysStarter = -1;
        }

        public DateTime DateOf(int day) { return Opening.AddDays(day); }
        public DateTime TodayDate { get { return DateOf(Today); } }
        public Player P(int i) { return Lg.Players[i]; }

        // ------------------------------------------------------------------ default plans
        static double Value(Player p) { double[] r = p.BatRate; return .33 * r[1] + .34 * r[2] + .47 * r[6] + .78 * r[5] + 1.06 * r[4] + 1.40 * r[3] - .27 * (r[7] + r[0]) + p.Speed * .004; }
        static double PlatoonValue(Player p, bool lefty) { double v = Value(p); if (p.Bats == 'S') return v + .004; bool same = (p.Bats == 'L') == lefty; return v + (same ? (p.Bats == 'L' ? -.018 : 0) : (p.Bats == 'L' ? .004 : .012)); }
        static double Regular(Player p) { return Math.Min(1, p.RealBat.PA / 450.0) * .05; }

        static readonly Pos[] PickOrder = { Pos.C, Pos.SS, Pos.B2, Pos.CF, Pos.B3, Pos.RF, Pos.LF, Pos.B1, Pos.DH };

        /// <summary>Best available nine for a team, ordered sensibly. Looks at all positions together, so nobody is stranded at one he cannot play.</summary>
        public Lineup BestLineup(int team, bool vsLefty, bool dh)
        {
            if (Lg.Custom != null) return Custom.Order(Lg, team, dh);
            int full = dh ? 511 : 255; double[] best = new double[512]; List<int[]> steps = new List<int[]>(); List<Player> men = new List<Player>(); foreach (Player p in Lg.Teams[team].Roster) if (!p.IsPitcher) men.Add(p);
            for (int i = 1; i < 512; i++) best[i] = -1e9;
            foreach (Player p in men)
            {   // best[m]: best total with the positions in m filled by the players seen so far
                double bat = PlatoonValue(p, vsLefty) + Regular(p); int[] step = new int[512]; for (int m = full; m > 0; m--) for (int k = 0; k < 9; k++) if ((m >> k & 1) != 0 && best[m ^ 1 << k] > -1e8)
                        {
                            Pos pos = PickOrder[k]; double fit = p.Fit(pos), v = best[m ^ 1 << k] + bat - (1 - fit) * .30 + (pos == Pos.DH ? 0 : Math.Min(1, p.GamesAt[(int)pos] / 90.0) * .05); if (v > best[m] + 1e-12) { best[m] = v; step[m] = k + 1; }
                        }
                steps.Add(step);
            }
            Dictionary<Pos, int> who = new Dictionary<Pos, int>(); int left = full; while (left != 0 && best[left] < -1e8) left &= left - 1;       // a club with fewer than nine batters
            for (int i = men.Count - 1; i >= 0 && left != 0; i--) if (steps[i][left] != 0) { int k = steps[i][left] - 1; who[PickOrder[k]] = men[i].Index; left ^= 1 << k; }
            return Order(who, dh);
        }

        /// <summary>Batting order from a set of fielders: on-base and speed up top, power in the middle, pitcher ninth.</summary>
        Lineup Order(Dictionary<Pos, int> who, bool dh)
        {
            Lineup l = new Lineup(); List<KeyValuePair<Pos, int>> left = new List<KeyValuePair<Pos, int>>(who); if (Exact) left.Sort(delegate(KeyValuePair<Pos, int> a, KeyValuePair<Pos, int> b) { return a.Key - b.Key; });
            Func<Player, double> obp = delegate(Player p) { double[] r = p.BatRate; return r[1] + r[2] + r[3] + r[4] + r[5] + r[6]; };
            Func<Player, double> slg = delegate(Player p) { double[] r = p.BatRate; return (r[6] + 2 * r[5] + 3 * r[4] + 4 * r[3]) / (1 - r[1] - r[2]); };
            Func<Player, double>[] want = {
                delegate(Player p) { return obp(p) * 1.5 + p.Speed * .32 - slg(p) * .25; },
                delegate(Player p) { return obp(p) * 1.4 + p.Speed * .12 - p.BatRate[0] * .5; },
                delegate(Player p) { return obp(p) * 1.4 + slg(p); },
                delegate(Player p) { return slg(p) + p.BatRate[3]; },
                delegate(Player p) { return slg(p) + obp(p) * .4; }, delegate(Player p) { return slg(p) + obp(p) * .6; },
                delegate(Player p) { return slg(p) + obp(p); }, delegate(Player p) { return slg(p) + obp(p); }, delegate(Player p) { return obp(p); } };
            // reserve the two best bats for 3rd and 4th
            int[] fill = { 2, 3, 0, 1, 4, 5, 6, 7, 8 };
            foreach (int slot in fill)
            {
                if (left.Count == 0) { l.Who[slot] = -1; l.At[slot] = Pos.P; continue; }
                int b = 0; for (int i = 1; i < left.Count; i++) if (want[slot](P(left[i].Value)) > want[slot](P(left[b].Value))) b = i;
                l.Who[slot] = left[b].Value; l.At[slot] = left[b].Key; left.RemoveAt(b);
            }
            return l;
        }

        public ClubPlan AutoPlan(int team)
        {
            ClubPlan c = new ClubPlan();
            for (int i = 0; i < 4; i++) c.Lineups[i] = BestLineup(team, (i & 1) == 1, i < 2);
            AutoStaff(team, c); return c;
        }

        public void AutoStaff(int team, ClubPlan c)
        {
            List<Player> st = new List<Player>(), rp = new List<Player>();
            foreach (Player p in Lg.Teams[team].Roster) if (p.IsPitcher) st.Add(p);
            rp.AddRange(st);
            st.Sort(delegate(Player a, Player b) { return Tie(StarterRank(b).CompareTo(StarterRank(a)), a, b); });
            for (int i = 0; i < 5; i++) c.Rotation[i] = i < st.Count ? st[i].Index : -1;
            rp.RemoveAll(delegate(Player p) { return Array.IndexOf(c.Rotation, p.Index) >= 0; });
            for (int i = 0; i < 6; i++) c.Bullpen[i] = -1;
            rp.Sort(delegate(Player a, Player b) { return Tie((b.RealPit.SV * 10 + b.RealPit.G * .2).CompareTo(a.RealPit.SV * 10 + a.RealPit.G * .2), a, b); });
            if (rp.Count > 0) { c.Bullpen[0] = rp[0].Index; rp.RemoveAt(0); }
            rp.Sort(delegate(Player a, Player b) { return Tie(ReliefRank(b).CompareTo(ReliefRank(a)), a, b); });
            for (int i = 1; i < 6 && rp.Count > 0; i++) { int k = i == 5 ? rp.FindIndex(delegate(Player p) { return p.ReliefOuts >= 5; }) : 0; if (k < 0) k = 0; c.Bullpen[i] = rp[k].Index; rp.RemoveAt(k); }
        }
        int Tie(int c, Player a, Player b) { return c != 0 || !Exact ? c : a.Index - b.Index; }
        static double StarterRank(Player p) { return p.RealPit.GS + Ratings.Overall(p) * .12; }
        static double ReliefRank(Player p) { return Ratings.Overall(p) + Math.Min(60, p.RealPit.G - p.RealPit.GS) * .5; }

        // ------------------------------------------------------------------ choosing today's nine
        public Lineup LineupFor(int team, bool vsLefty, bool dh, bool big)
        {
            if (Managed(team)) return Repair(team, Plan[team].Lineups[(dh ? 0 : 2) + (vsLefty ? 1 : 0)], vsLefty, dh);
            if (Lg.Custom != null) return BestLineup(team, vsLefty, dh);
            if (big) return Exact ? Plan[team].Lineups[(dh ? 0 : 2) + (vsLefty ? 1 : 0)] : BestLineup(team, vsLefty, dh);      // the computer's plan is that very lineup
            // Computer clubs rest and platoon people in proportion to how often they really played.
            Dictionary<Pos, int> who = new Dictionary<Pos, int>(); HashSet<int> used = new HashSet<int>();
            foreach (Pos pos in PickOrder)
            {
                if (pos == Pos.DH && !dh) continue;
                List<Player> c = new List<Player>(); List<double> w = new List<double>(); double sum = 0;
                foreach (Player p in Lg.Teams[team].Roster)
                {
                    int g = p.GamesAt[(int)pos]; if (p.IsPitcher || used.Contains(p.Index) || g == 0) continue;
                    double x = g * Math.Sqrt(Math.Max(.1, p.RealBat.PA / Math.Max(1.0, p.RealBat.G * 4.0)));
                    if (p.Bats != 'S') x *= (p.Bats == 'L') == vsLefty ? .72 : 1.18;
                    x = Exact ? x * Math.Sqrt(Math.Sqrt(x)) : Math.Pow(x, 1.25); c.Add(p); w.Add(x); sum += x;
                }
                if (c.Count == 0) continue;
                double roll = Rng.NextDouble() * sum; int i = 0; while (i < c.Count - 1 && (roll -= w[i]) > 0) i++;
                who[pos] = c[i].Index; used.Add(c[i].Index);
            }
            foreach (Pos pos in PickOrder)
            {   // anything still empty goes to the best remaining bat who can stand there
                if ((pos == Pos.DH && !dh) || who.ContainsKey(pos)) continue;
                Player best = null; double bv = -9;
                foreach (Player p in Lg.Teams[team].Roster) { if (p.IsPitcher || used.Contains(p.Index)) continue; double v = Value(p) - (1 - p.Fit(pos)) * .3; if (v > bv) { bv = v; best = p; } }
                if (best != null) { who[pos] = best.Index; used.Add(best.Index); }
            }
            return Order(who, dh);
        }

        /// <summary>Guards against holes, duplicates and traded players in a saved lineup. Only the places that are wrong get somebody new.</summary>
        public Lineup Repair(int team, Lineup l, bool vsLefty, bool dh)
        {
            HashSet<int> seen = new HashSet<int>(); List<int> holes = new List<int>(); int pit = 0;
            for (int i = 0; i < 9; i++) if (l.At[i] == Pos.P) pit++; else if (l.Who[i] < 0 || !Lg.Teams[team].Roster.Contains(P(l.Who[i])) || !seen.Add(l.Who[i])) holes.Add(i);
            if (pit != (dh ? 0 : 1)) return BestLineup(team, vsLefty, dh); if (holes.Count == 0) return l; Lineup n = l.Clone();
            foreach (int i in holes)
            {
                Player best = null; double bv = -9; foreach (Player p in Lg.Teams[team].Roster) { if (p.IsPitcher || seen.Contains(p.Index)) continue; double v = PlatoonValue(p, vsLefty) + Regular(p) - (1 - p.Fit(n.At[i])) * .3; if (v > bv) { bv = v; best = p; } }
                if (best == null || best.Fit(n.At[i]) < .75) return BestLineup(team, vsLefty, dh); n.Who[i] = best.Index; seen.Add(best.Index);
            }
            return n;
        }

        readonly int[] probable = new int[26], probDay = Fill(26, -1);
        static int[] Fill(int n, int v) { int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }
        /// <summary>Remember an announced starter so the pregame page and the game agree.</summary>
        public void SetProbable(int team, int day, int pitcher) { if (Managed(team)) return; probable[team] = pitcher; probDay[team] = day; }

        public int Rest(int pitcher, int day) { return day - LastStart[pitcher] - 1; }

        /// <summary>A small variation from 0 to 1 that is the same whenever the same day is looked at, so that announced starters survive saving and loading.</summary>
        double Shade(int pitcher, int day) { unchecked { uint h = (uint)(pitcher * 7919 + day * 104729 + Pit[pitcher].Outs * 31 + Lg.Year); h = (h ^ (h >> 15)) * 2654435761u; h = (h ^ (h >> 13)) * 3266489917u; return (h >> 8) / 16777216.0; } }
        /// <summary>Who starts for a club on a given day.</summary>
        public int Starter(int team, int day)
        {
            ClubPlan c = Plan[team]; if (Lg.Custom != null) return Lg.Teams[team].Roster[12].Index;
            if (Managed(team))
            {
                if (TodaysStarter >= 0 && day == Today && team == UserTeam) return TodaysStarter;
                int best = -1;
                for (int k = 0; k < 5; k++)
                {
                    int p = c.Rotation[(c.NextTurn + k) % 5]; if (p < 0) continue;
                    if (Rest(p, day) >= 3 && LastPitched[p] < day - 1) return p;
                    if (best < 0 || LastStart[p] < LastStart[best]) best = p;
                }
                if (best >= 0) return best;
            }
            if (team < probable.Length && probDay[team] == day && probable[team] >= 0 && LastPitched[probable[team]] != day && P(probable[team]).TeamCode == Lg.Teams[team].Code) return probable[team];
            // Computer clubs: whoever is furthest behind his real workload and has had his rest.
            Player pick = null; double bv = -1e9; double prog = (Rec[team].G + 1) / 162.0; bool post = day > LastRegularDay;
            foreach (Player p in Lg.Teams[team].Roster)
            {
                if (!p.IsPitcher || p.RealPit.GS == 0) continue;
                int rest = Rest(p.Index, day); if (LastPitched[p.Index] == day) continue;
                double v = post ? (p.RealPit.GS * .5 + Ratings.Overall(p) * .5) + (rest < 3 ? -60 : 0) : p.RealPit.GS * prog - Pit[p.Index].GS + Shade(p.Index, day) * .6 + (rest < 3 ? -40 : rest < 4 ? -1.2 : 0);
                if (LastPitched[p.Index] == day - 1) v -= 30;       // he came in from the bullpen yesterday
                if (v > bv) { bv = v; pick = p; }
            }
            if (pick == null) foreach (Player p in Lg.Teams[team].Roster) if (p.IsPitcher) { pick = p; break; }
            return pick.Index;
        }

        /// <summary>Somebody who belongs to the starters of a computer club: he keeps his arm for his own next start and does not come in from the bullpen.</summary>
        bool StartsOnly(int team, Player p) { return Array.IndexOf(Plan[team].Rotation, p.Index) >= 0 || p.RealPit.GS * 2 > p.RealPit.G; }
        /// <summary>A game worth a tired starter: the playoffs, a tiebreak, and in the last ten games of the season a race that is still open and within two games, or within four when a loss could end it.</summary>
        public bool Crucial(int team, int day)
        {
            if (day > LastRegularDay) return true; Record me = Rec[team]; if (162 - me.G > 10) return false;
            Team t = Lg.Teams[team]; List<int> l = Standings(t.League, t.Div); int first = l[0], second = first == team ? l[1] : team; int left = 163 - Rec[first].W - Rec[second].L;       // so many wins of the leader or losses of the other settle it
            double gap = GamesBehind(first, second); return left > 0 && (gap <= 2 || gap <= 4 && left <= 2);
        }
        /// <summary>The best starter of a computer club who could help out of the bullpen in a crucial game: rested for two days, and not the one who starts tomorrow. -1: nobody.</summary>
        public int Helper(int team, int starter, int day)
        {
            if (Managed(team) || !Crucial(team, day)) return -1; int s0 = LastStart[starter], p0 = LastPitched[starter]; LastStart[starter] = LastPitched[starter] = day; int next = Starter(team, day + 1); LastStart[starter] = s0; LastPitched[starter] = p0;
            Player best = null; foreach (int i in Plan[team].Rotation) if (i >= 0 && i != starter && i != next && Rest(i, day) >= 2 && LastPitched[i] < day - 1 && P(i).TeamCode == Lg.Teams[team].Code && (best == null || Ratings.Overall(P(i)) > Ratings.Overall(best))) best = P(i);
            return best == null ? -1 : best.Index;
        }
        /// <summary>Relievers ready to throw today, best fit first.</summary>
        public List<int> Pen(int team, int starter, int day)
        {
            List<int> r = new List<int>(); ClubPlan c = Plan[team];
            if (Managed(team)) foreach (int p in c.Bullpen) if (p >= 0 && p != starter && Lg.Teams[team].Roster.Contains(P(p))) r.Add(p);
            foreach (Player p in Lg.Teams[team].Roster)
            {
                if (!p.IsPitcher || p.Index == starter || r.Contains(p.Index)) continue;
                if (Managed(team) ? Array.IndexOf(c.Rotation, p.Index) >= 0 : StartsOnly(team, p) || p.RealPit.G - p.RealPit.GS < 3) continue;
                r.Add(p.Index);
            }
            // a thin bullpen is filled up with those who start now and then, never with the five of the rotation
            if (!Managed(team) && r.Count < 5) foreach (Player p in Lg.Teams[team].Roster) if (r.Count < 5 && p.IsPitcher && p.Index != starter && !r.Contains(p.Index) && Array.IndexOf(c.Rotation, p.Index) < 0) r.Add(p.Index);
            if (r.Count < 3) foreach (Player p in Lg.Teams[team].Roster) if (p.IsPitcher && p.Index != starter && !r.Contains(p.Index) && Rest(p.Index, day) >= 2) r.Add(p.Index);
            int help = Helper(team, starter, day); if (help >= 0 && !r.Contains(help)) r.Add(help); return r;
        }
        /// <summary>Up to four bench bats for a cartridge game: the best hitters left, then anyone.</summary>
        public int[] Bench(int team, Lineup nine, int size)
        {
            List<Player> c = new List<Player>(); foreach (Player p in Lg.Teams[team].Roster) if (!p.IsPitcher && !nine.Has(p.Index)) c.Add(p);
            if (Lg.Custom == null) c.Sort(delegate(Player a, Player b) { return Tie((Value(b) + Regular(b)).CompareTo(Value(a) + Regular(a)), a, b); });
            int[] r = new int[Math.Min(size, c.Count)]; for (int i = 0; i < r.Length; i++) r[i] = c[i].Index; return r;
        }
        /// <summary>Three rested relievers for a cartridge game: the closer, a setup man and somebody who can go long.</summary>
        public int[] DressPen(int team, int starter, int day)
        {
            if (Lg.Custom != null) { List<int> l = new List<int>(); foreach (Player p in Lg.Teams[team].Roster) if (p.IsPitcher && p.Index != starter) l.Add(p.Index); return l.ToArray(); }
            List<int> all = Pen(team, starter, day); int help = Helper(team, starter, day); all.Remove(help); List<int> ok = all.FindAll(delegate(int p) { return !Tired(p, day); }); if (ok.Count < 3) foreach (int p in all) if (!ok.Contains(p)) ok.Add(p);
            List<int> r = new List<int>(); int closer = Plan[team].Bullpen[0]; if (ok.Contains(closer)) { r.Add(closer); ok.Remove(closer); }
            if (!Managed(team)) ok.Sort(delegate(int a, int b) { return Tie(ReliefRank(P(b)).CompareTo(ReliefRank(P(a))), P(a), P(b)); });
            if (ok.Count > 0) { r.Insert(0, ok[0]); ok.RemoveAt(0); }
            if (ok.Count > 0) { int k = 0; for (int i = 1; i < ok.Count; i++) if (P(ok[i]).ReliefOuts > P(ok[k]).ReliefOuts + .8) k = i; r.Insert(0, ok[k]); ok.RemoveAt(k); }
            if (r.Count < 3 && ok.Count > 0) r.Add(ok[0]);       // no closer today: another arm takes his seat
            if (help >= 0) { if (r.Count < 3) r.Insert(0, help); else r[0] = help; } return r.ToArray();
        }
        /// <summary>Which numbers the cartridge shows at the plate: this season, or real life (null).</summary>
        public void Numbers(CartSetup c) { bool post = c.Post; if (!LiveStats) { c.SeasonBat = null; c.SeasonPit = null; return; } c.SeasonBat = delegate(int p) { return (post ? PostBat : Bat)[p]; }; c.SeasonPit = delegate(int p) { return (post ? PostPit : Pit)[p]; }; }
        /// <summary>Default cartridge set-up for a game: today's lineups, starters, bench and bullpen.</summary>
        public CartSetup Dress(Matchup m) { return Shared != null ? Shared.Dress(m) : Clothe(m); }
        internal CartSetup Clothe(Matchup m)
        {
            CartSetup c = new CartSetup(); c.Lg = Lg; c.DH = m.DH; c.Mercy = MercyRule; c.Difficulty = Difficulty; c.Team[0] = m.Away; c.Team[1] = m.Home;
            for (int i = 0; i < 2; i++) c.Starter[i] = Starter(c.Team[i], m.Day);
            for (int i = 0; i < 2; i++) { c.Nine[i] = LineupFor(c.Team[i], P(c.Starter[1 - i]).Throws == 'L', m.DH, m.Series != null).Clone(); c.Bench[i] = Bench(c.Team[i], c.Nine[i], m.DH ? 3 : 4); c.Pen[i] = DressPen(c.Team[i], c.Starter[i], m.Day); c.Helper[i] = Helper(c.Team[i], c.Starter[i], m.Day); }
            bool post = m.Series != null && m.Series.Need > 1;
            c.Post = post; Numbers(c);
            return c;
        }

        public bool Tired(int pitcher, int day) { return Fatigue[pitcher] - 3 * Math.Max(0, day - LastPitched[pitcher] - 1) > 7 && LastPitched[pitcher] >= day - 2; }

        // ------------------------------------------------------------------ the calendar
        public List<int> GamesOn(int day) { List<int> r = new List<int>(); for (int i = 0; i < DayOf.Length; i++) if (DayOf[i] == day) r.Add(i); return r; }
        public bool RegularDone { get { return Today > LastRegularDay || (Post.Count > 0); } }
        public bool SeasonOver { get { return Post.Count > 0 && Post[Post.Count - 1].Name == "WORLD SERIES" && Post[Post.Count - 1].Done; } }

        internal Matchup FromSched(int i) { Matchup m = new Matchup(); SchedGame g = Lg.Schedule[i]; m.Away = g.Away; m.Home = g.Home; m.Day = DayOf[i]; m.SchedIndex = i; m.DH = Lg.Teams[g.Home].League == "AL"; return m; }

        /// <summary>Unplayed games on today's card.</summary>
        public List<Matchup> Pending()
        {
            if (Shared != null) return Shared.Today(); List<Matchup> r = new List<Matchup>();
            if (Post.Count == 0) { foreach (int i in GamesOn(Today)) if (Results[i] == null) r.Add(FromSched(i)); return r; }
            foreach (Series s in Post)
            {
                if (s.Done || s.DayOfGame(s.Games.Count) != Today) continue;
                Matchup m = new Matchup(); m.Series = s; m.Home = s.HomeOfGame(s.Games.Count); m.Away = m.Home == s.High ? s.Low : s.High; m.Day = Today; m.DH = Lg.Teams[m.Home].League == "AL"; r.Add(m);
            }
            return r;
        }
        public Matchup UserGame() { foreach (Matchup m in Pending()) if (m.Away == UserTeam || m.Home == UserTeam) return m; return null; }

        public void Apply(Matchup m, BoxScore b)
        {
            if (Shared != null) { Shared.Played(m, b); return; }
            b.Day = m.Day; bool post = m.Series != null && m.Series.Need > 1;
            if (m.SchedIndex >= 0) Results[m.SchedIndex] = b;
            for (int s = 0; s < 2; s++) { Count(b, s, post); Tire(b, s, m.Day); Turn(Plan[b.TeamOf(s)], b, s); }
            if (m.Series != null)
            {
                Series q = m.Series; q.Games.Add(b); if (b.WinnerTeam == q.High) q.HighW++; else q.LowW++;
                if (q.Done) Champions(q);
            }
            if (m.Away == UserTeam || m.Home == UserTeam) TodaysStarter = -1;
            Milestones(b);
        }

        /// <summary>One side of a finished game goes into the players' totals and, unless it belongs to a series, into the standings.</summary>
        internal void Count(BoxScore b, int s, bool post)
        {
            int team = b.TeamOf(s); foreach (BatEntry e in b.Bat[s]) (post ? PostBat : Bat)[e.Player].Add(e.Line); foreach (PitEntry e in b.Pit[s]) (post ? PostPit : Pit)[e.Player].Add(e.Line); if (post) return;
            Record r = Rec[team]; bool win = b.WinnerSide == s;
            if (win) r.W++; else r.L++; r.RS += b.Runs[s]; r.RA += b.Runs[1 - s];
            if (s == 1) { if (win) r.HW++; else r.HL++; }
            if (Lg.Teams[b.Away].Div == Lg.Teams[b.Home].Div && Lg.Teams[b.Away].League == Lg.Teams[b.Home].League) { if (win) r.DW++; else r.DL++; }
            r.Streak = win ? Math.Max(1, r.Streak + 1) : Math.Min(-1, r.Streak - 1); r.Last.Add(win);
        }
        /// <summary>The arms of one side have worked on this day.</summary>
        internal void Tire(BoxScore b, int s, int day)
        {
            foreach (PitEntry e in b.Pit[s])
            {
                int decay = 3 * Math.Max(0, day - LastPitched[e.Player]); Fatigue[e.Player] = Math.Max(0, Fatigue[e.Player] - decay) + e.Line.Outs + 1;
                LastPitched[e.Player] = day; if (e.Line.GS > 0) LastStart[e.Player] = day;
            }
        }
        /// <summary>After a start the next man of the rotation is up.</summary>
        internal static void Turn(ClubPlan c, BoxScore b, int s) { if (b.Pit[s].Count == 0) return; int k = Array.IndexOf(c.Rotation, b.Pit[s][0].Player); if (k >= 0) c.NextTurn = (k + 1) % 5; }

        internal int NoteDay = -1;                   // shared seasons: the day the news is about
        internal void Note(string s) { News.Insert(0, (NoteDay < 0 ? TodayDate : DateOf(NoteDay)).ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant() + "  " + s.ToUpperInvariant()); if (News.Count > 60) News.RemoveAt(60); }
        internal void Champions(Series q) { Note(Lg.Teams[q.Winner].FullName + (q.Need == 1 ? " WIN THE TIEBREAKER" : " WIN THE " + q.Name + ", " + Math.Max(q.HighW, q.LowW) + "-" + Math.Min(q.HighW, q.LowW))); }
        internal void Milestones(BoxScore b)
        {
            for (int s = 0; s < 2; s++)
            {
                string ab = Lg.Teams[b.TeamOf(s)].Abbr, op = Lg.Teams[b.TeamOf(1 - s)].Abbr;
                foreach (BatEntry e in b.Bat[s])
                {
                    if (e.Line.HR >= 3) Note(P(e.Player).Name + " (" + ab + ") HITS " + e.Line.HR + " HOME RUNS VS " + op);
                    else if (e.Line.H >= 5) Note(P(e.Player).Name + " (" + ab + ") GOES " + e.Line.H + " FOR " + e.Line.AB + " VS " + op);
                    if (e.Line.H - e.Line.D - e.Line.T - e.Line.HR > 0 && e.Line.D > 0 && e.Line.T > 0 && e.Line.HR > 0) Note(P(e.Player).Name + " (" + ab + ") HITS FOR THE CYCLE VS " + op);
                }
                if (b.Pit[s].Count > 0)
                {
                    PitEntry e = b.Pit[s][0];
                    if (b.Hits[1 - s] == 0 && b.Pit[s].Count == 1) Note((e.Line.BB + e.Line.HBP == 0 && b.Errors[s] == 0 ? "PERFECT GAME! " : "NO-HITTER! ") + P(e.Player).Name + " (" + ab + ") VS " + op);
                    else if (e.Line.SO >= 14) Note(P(e.Player).Name + " (" + ab + ") FANS " + e.Line.SO + " " + op);
                }
            }
        }

        public BoxScore Simulate(Matchup m) { if (Shared != null) return Shared.SimulateMine(m); BoxScore b = SimGame.Play(this, m); Apply(m, b); return b; }

        /// <summary>Finish every remaining game today and turn the page.</summary>
        public void FinishDay()
        {
            if (Shared != null) { if (Shared.Today().Count > 0) Shared.SimDay(); return; }      // there the calendar turns by itself
            List<Matchup> l;
            while ((l = Pending()).Count > 0) foreach (Matchup m in l) Simulate(m);
            Advance();
        }

        void Advance()
        {
            if (SeasonOver) return;
            Today++; TodaysStarter = -1;
            if (Post.Count == 0)
            {
                if (Today <= LastRegularDay) return;
                StartTiebreaks();
                if (Post.Count == 0) StartLcs();
            }
            else NextRound();
        }

        // ------------------------------------------------------------------ postseason
        public List<int> Standings(string lg, string div)
        {
            List<int> r = new List<int>(); foreach (Team t in Lg.Teams) if (t.League == lg && t.Div == div) r.Add(t.Index);
            r.Sort(delegate(int a, int b) { int c = Rec[b].Pct.CompareTo(Rec[a].Pct); if (c == 0) c = (Rec[b].W - Rec[b].L).CompareTo(Rec[a].W - Rec[a].L); if (c == 0) c = (Rec[b].RS - Rec[b].RA).CompareTo(Rec[a].RS - Rec[a].RA); return c != 0 ? c : a.CompareTo(b); });
            return r;
        }
        public double GamesBehind(int leader, int t) { return ((Rec[leader].W - Rec[t].W) + (Rec[t].L - Rec[leader].L)) / 2.0; }

        void StartTiebreaks()
        {
            foreach (string lg in new string[] { "AL", "NL" }) foreach (string dv in new string[] { "E", "W" })
                {
                    List<int> s = Standings(lg, dv);
                    if (Rec[s[0]].W == Rec[s[1]].W && Rec[s[0]].L == Rec[s[1]].L) Post.Add(new Series { Name = lg + (dv == "E" ? " EAST" : " WEST") + " TIEBREAKER", High = s[0], Low = s[1], StartDay = Today, Need = 1 });
                }
        }
        void StartLcs()
        {
            foreach (string lg in new string[] { "AL", "NL" })
            {
                int e = Standings(lg, "E")[0], w = Standings(lg, "W")[0];
                // Home field alternated by year: 1986 opened in the AL East and NL West cities, 1987 the other way round.
                bool eastHosts = (lg == "AL") == (Lg.Year % 2 == 0);
                Post.Add(new Series { Name = lg + "CS", High = eastHosts ? e : w, Low = eastHosts ? w : e, StartDay = Today + 1 });
            }
        }
        void NextRound()
        {
            foreach (Series s in Post) if (!s.Done) return;
            Series last = Post[Post.Count - 1];
            if (last.Need == 1) { StartLcs(); return; }
            if (last.Name == "WORLD SERIES") return;
            int al = Post[Post.Count - 2].Winner, nl = last.Winner; bool alHosts = Lg.Year % 2 == 1;
            Post.Add(new Series { Name = "WORLD SERIES", High = alHosts ? al : nl, Low = alHosts ? nl : al, StartDay = Today + 2 });
        }

        // ------------------------------------------------------------------ trades
        public double TradeValue(Player p)
        {
            double v = Ratings.Overall(p) - 50; double use = p.IsPitcher ? Math.Min(1, p.RealPit.Outs / 420.0) : Math.Min(1, p.RealBat.PA / 450.0);
            return Math.Max(0, v) * (.35 + .65 * use) - Math.Max(0, p.Age - 31) * .7 + Math.Max(0, 27 - p.Age) * .5;
        }
        /// <summary>What the user has gained in trades so far. The other clubs allow a little, but not again and again.</summary>
        public double TradeEdge;
        public bool WouldAccept(Player give, Player get) { return TradeValue(give) >= TradeValue(get) - Math.Max(0, 1.5 - TradeEdge); }
        public void Trade(Player mine, Player theirs)
        {
            if (Shared != null) { Shared.Trade(mine.Index, theirs.Index); return; }
            Team a = Lg.Find(mine.TeamCode), b = Lg.Find(theirs.TeamCode); if (a.Index == UserTeam) TradeEdge = Math.Max(0, TradeEdge + TradeValue(theirs) - TradeValue(mine)); Swap(mine, theirs, true);
            if (TodaysStarter == mine.Index || TodaysStarter == theirs.Index) TodaysStarter = -1; Note(a.Abbr + " TRADE " + mine.Name + " TO " + b.Abbr + " FOR " + theirs.Name);
        }
        /// <summary>Two men change clubs, and both clubs fill the places. nines: also the computer's lineups (not needed where it makes a new one every day).</summary>
        internal void Swap(Player mine, Player theirs, bool nines)
        {
            Team a = Lg.Find(mine.TeamCode), b = Lg.Find(theirs.TeamCode);
            a.Roster.Remove(mine); b.Roster.Remove(theirs); a.Roster.Add(theirs); b.Roster.Add(mine); mine.TeamCode = b.Code; theirs.TeamCode = a.Code;
            foreach (int t in new int[] { a.Index, b.Index })
            {
                ClubPlan c = Plan[t]; bool staff = false; if (Managed(t)) { Replace(t, c, t == a.Index ? mine : theirs, t == a.Index ? theirs : mine); continue; }
                if (nines) { ClubPlan n = AutoPlan(t); for (int i = 0; i < 4; i++) c.Lineups[i] = n.Lineups[i]; }
                foreach (int p in c.Rotation) if (p >= 0 && P(p).TeamCode != Lg.Teams[t].Code) staff = true;
                foreach (int p in c.Bullpen) if (p >= 0 && P(p).TeamCode != Lg.Teams[t].Code) staff = true;
                if (staff) AutoStaff(t, c);
            }
        }
        /// <summary>A plan that came from another PC: every man must be on the club, none twice, a pitcher where a pitcher belongs; what is wrong is filled by the computer.</summary>
        internal void Mend(int team, ClubPlan c)
        {
            for (int k = 0; k < 4; k++)
            {
                Lineup l = c.Lineups[k]; int low = k < 2 ? 1 : 0, seen = 0; bool ok = l != null;      // with the DH the places 1 to 9 (C ... RF, DH), without 0 to 8 (P ... RF), each once
                for (int i = 0; ok && i < 9; i++) { int p = (int)l.At[i]; ok = p >= low && p < low + 9 && (seen >> p & 1) == 0 && l.Who[i] < Lg.Players.Count && (l.Who[i] < 0 || p == 0 || !P(l.Who[i]).IsPitcher); if (ok) { seen |= 1 << p; if (p == 0) l.Who[i] = -1; } }
                c.Lineups[k] = ok ? Repair(team, l, (k & 1) == 1, low == 1) : BestLineup(team, (k & 1) == 1, low == 1);
            }
            HashSet<int> used = new HashSet<int>(); for (int i = 0; i < 11; i++) { int w = i < 5 ? c.Rotation[i] : c.Bullpen[i - 5]; if (w >= 0 && w < Lg.Players.Count && P(w).IsPitcher && P(w).TeamCode == Lg.Teams[team].Code && used.Add(w)) continue; if (i < 5) c.Rotation[i] = -1; else c.Bullpen[i - 5] = -1; }
            for (int i = 0; i < 5; i++) { if (c.Rotation[i] >= 0) continue; Player best = null; foreach (Player p in Lg.Teams[team].Roster) if (p.IsPitcher && !used.Contains(p.Index) && (best == null || StarterRank(p) > StarterRank(best))) best = p; if (best != null) { c.Rotation[i] = best.Index; used.Add(best.Index); } }
            if (c.NextTurn < 0 || c.NextTurn > 4) c.NextTurn = 0;
        }

        /// <summary>The user's own orders stay as they are: the new man takes over the old one's place where he can fill it, otherwise the best man left does.</summary>
        void Replace(int team, ClubPlan c, Player gone, Player came)
        {
            for (int k = 0; k < 4; k++)
            {
                Lineup l = c.Lineups[k]; int i = Array.IndexOf(l.Who, gone.Index); if (i >= 0 && l.At[i] != Pos.P && !came.IsPitcher && came.Fit(l.At[i]) >= .8) l.Who[i] = came.Index; l = c.Lineups[k] = Repair(team, l, (k & 1) == 1, k < 2); if (i < 0 || came.IsPitcher || l.Has(came.Index)) continue;
                // he cannot play the old man's position: give him the place of the weakest man he can replace
                int w = -1; double wv = PlatoonValue(came, (k & 1) == 1) + Regular(came) - .01;
                for (int j = 0; j < 9; j++) { if (l.At[j] == Pos.P || came.Fit(l.At[j]) < .95) continue; double v = PlatoonValue(P(l.Who[j]), (k & 1) == 1) + Regular(P(l.Who[j])); if (v < wv) { wv = v; w = j; } }
                if (w >= 0) l.Who[w] = came.Index;
            }
            int r = Array.IndexOf(c.Rotation, gone.Index), b = Array.IndexOf(c.Bullpen, gone.Index); if (b >= 0) c.Bullpen[b] = came.IsPitcher ? came.Index : -1; if (r < 0) return;
            Player best = came.IsPitcher && came.RealPit.GS >= 5 ? came : null; if (best == null) foreach (Player p in Lg.Teams[team].Roster) if (p.IsPitcher && Array.IndexOf(c.Rotation, p.Index) < 0 && (best == null || StarterRank(p) > StarterRank(best))) best = p;
            c.Rotation[r] = best == null ? -1 : best.Index; b = best == null ? -1 : Array.IndexOf(c.Bullpen, best.Index); if (b >= 0) c.Bullpen[b] = came.IsPitcher && came != best ? came.Index : -1;
        }

        // ------------------------------------------------------------------ saving
        /// <summary>The time of the file as this program last read or wrote it.</summary>
        public DateTime Stamp;
        /// <summary>Has another program, such as a second window, written the file since then?</summary>
        public bool Replaced { get { return FileName != null && File.Exists(FileName) && File.GetLastWriteTimeUtc(FileName) != Stamp; } }
        const int Version = 4;                       // 3: before trades were added up; still read
        static readonly byte[] Seal = { (byte)'R', (byte)'B', (byte)'I', (byte)'4' };
        static byte[] Sum(byte[] d, int n) { ulong h = 14695981039346656037; for (int i = 0; i < n; i++) h = (h ^ d[i]) * 1099511628211; return BitConverter.GetBytes(h); }
        /// <summary>Opens a save. Newer ones end in a check sum, so a damaged file is noticed at once.</summary>
        static BinaryReader Reader(string path, out int version)
        {
            byte[] d = File.ReadAllBytes(path); int n = d.Length - 12; bool sealed4 = n > 0; for (int i = 0; i < 4 && sealed4; i++) if (d[n + i] != Seal[i]) sealed4 = false;
            if (sealed4) { byte[] s = Sum(d, n); for (int i = 0; i < 8; i++) if (s[i] != d[n + 4 + i]) throw new InvalidDataException("This save file is damaged."); }
            BinaryReader r = new BinaryReader(new DeflateStream(new MemoryStream(d), CompressionMode.Decompress)); string head; try { head = r.ReadString(); } catch (InvalidDataException) { head = ""; } catch (EndOfStreamException) { throw; } catch (IOException) { head = ""; } if (head != "RBISEASON") throw new InvalidDataException("This is not a season save."); version = r.ReadInt32();
            if (version < 3 || version > Version) throw new InvalidDataException("This save was made by a different version."); if (version >= 4 && !sealed4) throw new InvalidDataException("This save file is damaged."); return r;
        }
        public void Save(string path)
        {
            if (Shared != null) { Shared.Save(path); return; }
            string tmp = path + ".tmp"; MemoryStream f = new MemoryStream();
            using (DeflateStream z = new DeflateStream(f, CompressionMode.Compress, true)) using (BinaryWriter w = new BinaryWriter(z))
            {
                w.Write("RBISEASON"); w.Write(Version); w.Write(Lg.Year); w.Write(UserTeam); w.Write(Today); w.Write(MercyRule); w.Write(LiveStats); w.Write(Difficulty); w.Write(TodaysStarter);
                w.Write(Lg.Players.Count); foreach (Player p in Lg.Players) { w.Write(p.Id); w.Write(p.TeamCode); Bat[p.Index].Save(w); Pit[p.Index].Save(w); PostBat[p.Index].Save(w); PostPit[p.Index].Save(w); w.Write((short)LastStart[p.Index]); w.Write((short)LastPitched[p.Index]); w.Write((short)Fatigue[p.Index]); }
                for (int i = 0; i < 26; i++) { Record r = Rec[i]; foreach (int v in new int[] { r.W, r.L, r.RS, r.RA, r.HW, r.HL, r.DW, r.DL, r.Streak }) w.Write((short)v); w.Write((short)r.Last.Count); foreach (bool b in r.Last) w.Write(b); Plan[i].Save(w); }
                w.Write(Results.Length); foreach (BoxScore b in Results) { w.Write(b != null); if (b != null) b.Save(w); }
                w.Write(Post.Count); foreach (Series s in Post) s.Save(w);
                w.Write(News.Count); foreach (string s in News) w.Write(s); w.Write(TradeEdge);
            }
            byte[] data = f.ToArray(); using (FileStream o = File.Create(tmp)) { o.Write(data, 0, data.Length); o.Write(Seal, 0, 4); o.Write(Sum(data, data.Length), 0, 8); o.Flush(true); }
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
            FileName = path; Stamp = File.GetLastWriteTimeUtc(path);
        }

        /// <summary>Reads just enough of a save to describe it in the load menu.</summary>
        public static bool Peek(string path, out int year, out int team, out int today)
        {
            year = team = today = 0;
            int v; try { using (BinaryReader r = Reader(path, out v)) { year = r.ReadInt32(); team = r.ReadInt32(); today = r.ReadInt32(); return true; } }
            catch (Exception) { return false; }
        }

        public static Season Load(string path, Func<int, League> open)
        {
            int version; using (BinaryReader r = Reader(path, out version))
            {
                int year = r.ReadInt32(), user = r.ReadInt32(); if (year < 1986 || year > 1987 || user < 0 || user > 25) throw new InvalidDataException("This save file is damaged."); League lg = open(year); Season s = new Season(lg, user);
                s.Today = r.ReadInt32(); s.MercyRule = r.ReadBoolean(); s.LiveStats = r.ReadBoolean(); s.Difficulty = r.ReadInt32(); s.TodaysStarter = r.ReadInt32();
                int n = r.ReadInt32(); if (n != lg.Players.Count) throw new InvalidDataException("The player data has changed since this save was made.");
                foreach (Team t in lg.Teams) t.Roster.Clear();
                foreach (Player p in lg.Players)
                {
                    if (r.ReadString() != p.Id) throw new InvalidDataException("The player data has changed since this save was made.");
                    p.TeamCode = r.ReadString(); lg.Find(p.TeamCode).Roster.Add(p);
                    s.Bat[p.Index] = BatLine.Load(r); s.Pit[p.Index] = PitLine.Load(r); s.PostBat[p.Index] = BatLine.Load(r); s.PostPit[p.Index] = PitLine.Load(r); s.LastStart[p.Index] = r.ReadInt16(); s.LastPitched[p.Index] = r.ReadInt16(); s.Fatigue[p.Index] = r.ReadInt16();
                }
                for (int i = 0; i < 26; i++)
                {
                    Record c = s.Rec[i]; c.W = r.ReadInt16(); c.L = r.ReadInt16(); c.RS = r.ReadInt16(); c.RA = r.ReadInt16(); c.HW = r.ReadInt16(); c.HL = r.ReadInt16(); c.DW = r.ReadInt16(); c.DL = r.ReadInt16(); c.Streak = r.ReadInt16();
                    int k = r.ReadInt16(); while (k-- > 0) c.Last.Add(r.ReadBoolean()); s.Plan[i] = ClubPlan.Load(r);
                }
                n = r.ReadInt32(); for (int i = 0; i < n; i++) if (r.ReadBoolean()) s.Results[i] = BoxScore.Load(r);
                n = r.ReadInt32(); while (n-- > 0) s.Post.Add(Series.Load(r));
                n = r.ReadInt32(); while (n-- > 0) s.News.Add(r.ReadString()); if (version >= 4) s.TradeEdge = r.ReadDouble();
                s.FileName = path; s.Stamp = File.GetLastWriteTimeUtc(path); return s;
            }
        }
    }
}

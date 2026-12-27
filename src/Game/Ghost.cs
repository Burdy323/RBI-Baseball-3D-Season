using System;
using System.Collections.Generic;

namespace RbiSeason.Game
{
    /// <summary>Random numbers that depend on nothing but the league's seed and a game: the same on every PC, in every order (splitmix64).</summary>
    sealed class Dice : Random
    {
        ulong s;
        public Dice(uint seed, int game, int use) : base(0) { s = ((ulong)seed << 32 | (uint)game) ^ (ulong)use * 0xD6E8FEB86659FD93UL; Next64(); }
        ulong Next64() { unchecked { ulong z = s += 0x9E3779B97F4A7C15UL; z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL; z = (z ^ z >> 27) * 0x94D049BB133111EBUL; return z ^ z >> 31; } }
        public override double NextDouble() { return (long)(Next64() >> 11) * (1.0 / 9007199254740992.0); }
        protected override double Sample() { return NextDouble(); }
        public override int Next() { return (int)(Next64() >> 33); }
        public override int Next(int max) { return (int)(NextDouble() * max); }
        public override int Next(int min, int max) { return min + (int)(NextDouble() * (max - (double)min)); }
    }

    /// <summary>One man for another: a trade that everybody has accepted as good. Day: the first day on which the computer's clubs feel it.</summary>
    sealed class Swap { public int Give, Get, A, B, Day, Member; public Note Note; }

    /// <summary>What never changes in a year: the calendar, the rosters of opening day and the computer's own plans.</summary>
    sealed class Almanac
    {
        public readonly int Year, Last, Players; public readonly int[] DayOf, Away, Home; public readonly List<int>[] Of = new List<int>[26], On; public readonly int[] Team; public readonly bool[] Arm; public readonly int[][] Men = new int[26][]; public readonly ClubPlan[] Plans; public readonly double[] Worth;
        static readonly Dictionary<string, Almanac> known = new Dictionary<string, Almanac>();
        /// <summary>From a league nobody has traded in yet.</summary>
        public static Almanac For(League lg) { string k = lg.Year + " " + lg.Players.Count + " " + lg.Schedule.Count; lock (known) { Almanac a; if (!known.TryGetValue(k, out a)) known[k] = a = new Almanac(lg); return a; } }
        Almanac(League lg)
        {
            Season s = new Season(lg, -1, new ClubPlan[0]); Year = lg.Year; Last = s.LastRegularDay; Players = lg.Players.Count; DayOf = s.DayOf; int n = DayOf.Length; Away = new int[n]; Home = new int[n]; On = new List<int>[Last + 1]; for (int i = 0; i < 26; i++) Of[i] = new List<int>(); for (int d = 0; d <= Last; d++) On[d] = new List<int>();
            for (int i = 0; i < n; i++) { Away[i] = lg.Schedule[i].Away; Home[i] = lg.Schedule[i].Home; Of[Away[i]].Add(i); Of[Home[i]].Add(i); On[DayOf[i]].Add(i); }
            Team = new int[Players]; Arm = new bool[Players]; Worth = new double[Players]; foreach (Player p in lg.Players) { Team[p.Index] = lg.Find(p.TeamCode).Index; Arm[p.Index] = p.IsPitcher; Worth[p.Index] = s.TradeValue(p); }
            for (int i = 0; i < 26; i++) { List<int> l = new List<int>(); foreach (Player p in lg.Teams[i].Roster) l.Add(p.Index); Men[i] = l.ToArray(); } Plans = Season.Standard(lg);
        }
        /// <summary>Everybody back on his club of opening day, in the old order.</summary>
        public void Rosters(League lg) { for (int i = 0; i < 26; i++) { List<Player> r = lg.Teams[i].Roster; r.Clear(); foreach (int p in Men[i]) { r.Add(lg.Players[p]); lg.Players[p].TeamCode = lg.Teams[i].Code; } } }
    }

    /// <summary>
    /// The season as it would go if the computer ran all 26 clubs: every game between two computer clubs comes from here, on every PC the same, so none of them is ever sent.
    /// Each game has its own random numbers, and only exact arithmetic decides (Season.Exact). A trade is felt from its day on.
    /// </summary>
    sealed class Ghost
    {
        public readonly Season S; public readonly BoxScore[] Games; public readonly uint Seed; readonly Almanac al; List<Swap> made;
        public Ghost(League own, Almanac a, uint seed) { al = a; Seed = seed; S = new Season(own, -1, a.Plans); S.Men = new bool[26]; Games = new BoxScore[a.DayOf.Length]; }
        /// <summary>Works the season out again when the trades are not those of last time. The games before the first trade that is different stay as they are.</summary>
        public void Run(List<Swap> swaps)
        {
            List<Swap> l = new List<Swap>(swaps); for (int i = 1; i < l.Count; i++) { Swap x = l[i]; int j = i; while (j > 0 && l[j - 1].Day > x.Day) { l[j] = l[j - 1]; j--; } l[j] = x; }      // by day, equal days in their order
            int first = 0; if (made != null) { int i = 0; while (i < l.Count && i < made.Count && Same(l[i], made[i])) i++; if (i == l.Count && i == made.Count) return; first = Math.Min(i < l.Count ? l[i].Day : al.Last + 1, i < made.Count ? made[i].Day : al.Last + 1); } made = l;
            al.Rosters(S.Lg); S.Clear(); for (int i = 0; i < 26; i++) S.Plan[i] = al.Plans[i].Clone(); int at = 0;
            for (int d = 0; d <= al.Last; d++)
            {
                while (at < l.Count && l[at].Day <= d) { Swap x = l[at++]; if (S.P(x.Give).TeamCode == S.Lg.Teams[x.A].Code && S.P(x.Get).TeamCode == S.Lg.Teams[x.B].Code) S.Swap(S.P(x.Give), S.P(x.Get), false); }
                S.Today = d; foreach (int g in al.On[d]) { BoxScore b = Games[g]; if (d >= first) { S.Rng = new Dice(Seed, g, 1); Games[g] = b = SimGame.Play(S, S.FromSched(g)); b.Day = d; } for (int s = 0; s < 2; s++) { S.Count(b, s, false); S.Tire(b, s, d); } }
            }
        }
        static bool Same(Swap x, Swap y) { return x.Give == y.Give && x.Get == y.Get && x.A == y.A && x.B == y.B && x.Day == y.Day; }
        /// <summary>The ghost's starting pitcher of one side of a game.</summary>
        public int Starter(int game, int side) { BoxScore b = Games[game]; return b == null || b.Pit[side].Count == 0 ? -1 : b.Pit[side][0].Player; }
    }
}

using System;
using System.Collections.Generic;

namespace RbiSeason.Game
{
    /// <summary>A member's claim to a club from a day on. Won: nobody had the club at that place in the global order.</summary>
    sealed class Claim
    {
        public int Member, Club, From, Stop = int.MaxValue;      // Stop: his entries from this one on do not belong to this claim any more (he left, or took another club)
        public Note Hire, End; public bool Won; public bool[] Pass; public readonly List<Note> Against = new List<Note>();      // Against: who wants to let him go
    }

    /// <summary>What decides a club's plan: a manager comes or goes, sends new orders, or a trade.</summary>
    sealed class Step { public int Club; public bool In, Out; public Note Plan; public Swap Swap; public Note Note; }

    /// <summary>
    /// Week by week: which weeks are closed. A pure function of the set of entries, and more entries never open a closed week again, whoever wrote them and however late they come. The reasoning:
    /// Four kinds of entries can help to close week w: WEEK w (I have advanced), WITHOUT somebody in week w, and LEAVE and FIRE written in week w or before. Each names the managers its writer knew. Week w is closed when there is a
    /// group of such entries, one WEEK among them, in which everybody whom any writer of the group knew to be a manager is done with the week by an entry of the group: he has advanced or left, or enough of them have
    /// passed him over or let him go. "Enough" is the creator alone, or anybody alone whose program had not seen that man in the room for a week (the entry says so), or more than half of the other managers one of these
    /// voters knew. All that a writer had seen has to be here, else his entry does not count yet.
    /// So nobody is left out whom one of them knew; whoever they did not know (he joined at that very moment) begins with the next week. More entries can only make more groups, never spoil one: a group stands by itself.
    /// The signatures need not name the same managers: who has advanced before somebody joined need not say so again.
    /// For each closed week Know says how much of every log its closing had seen. Trades unknown to it are felt later only, and behind the last week it is the end of the regular season. It comes from the smallest group
    /// (whom the others cannot do without); a man they passed over is taken as they knew him, also when his own word arrives later.
    /// </summary>
    sealed class Weeks
    {
        /// <summary>Somebody as one of the managers: by which HIRE (its place in his log). Done, Why: in the week that is being looked at.</summary>
        sealed class Boss { public int Who, Hire, Week, Pass; public bool Done; public List<Word> Why; }
        /// <summary>An entry with the managers its writer knew.</summary>
        sealed class Word { public Note N; public Boss[] Knows; public bool Dead; public int Mark; }
        readonly List<Boss>[] bosses = new List<Boss>[Book.Seats]; int pass, mark;
        public readonly int Count; public readonly int Closed; public readonly List<int[]> Know = new List<int[]>(); readonly Book book;
        readonly List<int>[] hires = new List<int>[Book.Seats]; readonly List<Word>[] gone = new List<Word>[Book.Seats], fires = new List<Word>[Book.Seats], signs, skips;

        public Weeks(Almanac al, Book b)
        {
            book = b; Count = al.Last / 7 + 1; signs = new List<Word>[Count]; skips = new List<Word>[Count]; for (int i = 0; i < Count; i++) { signs[i] = new List<Word>(); skips[i] = new List<Word>(); }
            for (int a = 0; a < Book.Seats; a++) { hires[a] = new List<int>(); bosses[a] = new List<Boss>(); gone[a] = new List<Word>(); fires[a] = new List<Word>(); foreach (Note n in b.Log[a]) if (n.Type == Kind.Hire && n.A < 26 && n.B <= al.Last) hires[a].Add(n.Seq); }
            for (int a = 0; a < Book.Seats; a++)
            {
                Dictionary<int, int> many = new Dictionary<int, int>(); int left = -1; foreach (Note n in b.Log[a])
                {
                    List<Word> l; if (n.Type == Kind.Week && n.B < Count) l = signs[n.B]; else if (n.Type == Kind.Without && n.B < Count && n.A < Book.Seats && n.A != a) l = skips[n.B]; else if (n.Type == Kind.Fire && n.A < Book.Seats && n.A != a) l = fires[n.A]; else if (n.Type == Kind.Leave) { int h = Hired(a, n.Seq); if (h <= left) continue; left = h; l = gone[a]; } else continue;
                    int k = (int)n.Type << 16 | n.B << 8 | (n.Type == Kind.Week || n.Type == Kind.Leave ? 0 : n.A), c; many.TryGetValue(k, out c); if (c >= 16) continue; many[k] = c + 1; Word w = Read(n); if (w != null) l.Add(w);      // 16 times the same is damage or mischief
                }
            }
            while (Closed < Count && Close(Closed)) Closed++;
        }

        /// <summary>The place of his last HIRE before this place in his log, -1: none.</summary>
        int Hired(int member, int before) { List<int> l = hires[member]; for (int i = l.Count - 1; i >= 0; i--) if (l[i] < before) return l[i]; return -1; }
        Word Read(Note n)
        {
            for (int i = 0; i < Book.Seats; i++) if (i != n.Author && n.Seen[i] > book.Count(i)) return null; bool self = (n.U >> n.Author & 1) != 0; if (n.Type == Kind.Week && !self || n.Type != Kind.Leave && n.Type != Kind.Week && !self && n.Author != 0) return null;
            Word w = new Word(); w.N = n; w.Knows = new Boss[Bits(n.U)]; int k = 0; for (int i = 0; i < Book.Seats; i++) if ((n.U >> i & 1) != 0) { int h = Hired(i, i == n.Author ? n.Seq : n.Seen[i]); if (h < 0) return null; Boss c = null; foreach (Boss x in bosses[i]) if (x.Hire == h) c = x; if (c == null) bosses[i].Add(c = new Boss { Who = i, Hire = h }); w.Knows[k++] = c; } return w;
        }
        public static int Bits(uint u) { int n = 0; while (u != 0) { u &= u - 1; n++; } return n; }

        /// <summary>One vote that needs no other: the creator's, or of somebody whose program has not seen the man for a week (then friends who have stopped cannot hold up the last ones).</summary>
        public static bool Alone(Note v) { return v.Author == 0 || v.C != 0; }
        /// <summary>
        /// Votes to let a man go count together only when their writers knew the same entries of his: once he has entered anything new, whoever votes then stands beside nobody who voted before. So an old vote runs out by itself when he plays on,
        /// on every PC alike, and nothing that comes in later changes what two votes are worth together. To pass him over is for one week only: there it makes no difference.
        /// </summary>
        public static int Knew(Note v) { return v.Type == Kind.Fire ? v.Seen[v.A] : 0; }
        /// <summary>Do these votes count against him, to pass him over or to let him go? One that stands alone always, the others when those that count together are more than half of all managers but him, as one of the voters knew them.</summary>
        public static bool Enough(List<Note> votes, int him)
        {
            Dictionary<int, uint> all = new Dictionary<int, uint>(); foreach (Note v in votes) { if (Alone(v)) return true; uint m; all.TryGetValue(Knew(v), out m); all[Knew(v)] = m | 1u << v.Author; } uint not = ~(1u << him); foreach (Note v in votes) if (2 * Bits(all[Knew(v)] & v.U & not) > Bits(v.U & not)) return true; return false;
        }
        List<Word> Votes(int w, Boss b, bool skip) { List<Word> l = null; foreach (Word v in skip ? skips[w] : fires[b.Who]) if (!v.Dead && v.N.A == b.Who && v.N.B <= w && (skip || v.N.Seen[b.Who] > b.Hire)) { if (l == null) l = new List<Word>(); l.Add(v); } return l; }
        static bool Enough(List<Word> votes, int him) { return votes != null && Enough(votes.ConvertAll<Note>(delegate(Word v) { return v.N; }), him); }
        /// <summary>Is he done with this week by an entry that still counts? Asked once in each pass.</summary>
        bool Done(int w, Boss b)
        {
            if (b.Pass == pass) return b.Done; b.Pass = pass; foreach (Word s in signs[w]) if (!s.Dead && s.N.Author == b.Who && s.N.Seq > b.Hire) return b.Done = true; foreach (Word s in gone[b.Who]) if (!s.Dead && s.N.Seq > b.Hire && s.N.B <= w) return b.Done = true; return b.Done = Enough(Votes(w, b, true), b.Who) || Enough(Votes(w, b, false), b.Who);
        }

        bool Close(int w)
        {
            if (signs[w].Count == 0) return false; List<Word> all = new List<Word>(signs[w]); all.AddRange(skips[w]); for (int i = 0; i < Book.Seats; i++) { foreach (Word x in gone[i]) if (x.N.B <= w) all.Add(x); foreach (Word x in fires[i]) if (x.N.B <= w) all.Add(x); } foreach (Word x in all) x.Dead = false;
            // the largest group: whoever names somebody who is not done falls out, until nobody does
            for (bool more = true; more; ) { more = false; pass++; foreach (Word x in all) if (!x.Dead) foreach (Boss b in x.Knows) if (!Done(w, b)) { x.Dead = more = true; break; } } List<Word> best = null; uint seen = 0;
            foreach (Word s in signs[w])
            {
                if (s.Dead || (seen >> s.N.Author & 1) != 0) continue; seen |= 1u << s.N.Author; List<Word> g = new List<Word>(); g.Add(s); s.Mark = ++mark;
                for (int i = 0; i < g.Count && (best == null || g.Count < best.Count); i++) foreach (Boss b in g[i].Knows) { if (b.Why == null || b.Week != w) { b.Why = Reason(w, b); b.Week = w; } foreach (Word x in b.Why) if (x.Mark != mark) { x.Mark = mark; g.Add(x); } }
                if (best == null || g.Count < best.Count) best = g;
            }
            if (best == null) return false; int[] c = new int[Book.Seats]; foreach (Word x in best) { for (int i = 0; i < c.Length; i++) if (i != x.N.Author) c[i] = Math.Max(c[i], x.N.Seen[i]); c[x.N.Author] = Math.Max(c[x.N.Author], x.N.Seq + 1); } Know.Add(c); return true;
        }

        /// <summary>Why somebody is done with a week: the votes against him if they are enough, as many as it takes; else the first thing he has said himself.</summary>
        List<Word> Reason(int w, Boss b)
        {
            List<Word> r = new List<Word>(); for (int k = 0; k < 2; k++) { List<Word> v = Votes(w, b, k == 0); if (!Enough(v, b.Who)) continue; v.Sort(delegate(Word x, Word y) { return Note.Compare(x.N, y.N); }); foreach (Word n in v) if (Alone(n.N)) { r.Add(n); return r; } foreach (Word n in v) { r.Add(n); if (Enough(r, b.Who)) return r.FindAll(delegate(Word x) { return Knew(x.N) == Knew(n.N); }); } }
            Word first = null; foreach (Word s in signs[w]) if (!s.Dead && s.N.Author == b.Who && s.N.Seq > b.Hire && (first == null || s.N.Seq < first.N.Seq)) first = s; foreach (Word s in gone[b.Who]) if (!s.Dead && s.N.Seq > b.Hire && s.N.B <= w && (first == null || s.N.Seq < first.N.Seq)) first = s; r.Add(first); return r;
        }

        /// <summary>His last word that he has advanced in the open week, also when something it had seen is still missing here; null: he has not.</summary>
        public Note Signed(Claim c) { Note r = null; if (c != null) foreach (Note n in book.Log[c.Member]) if (n.Type == Kind.Week && n.B == Closed && n.Seq > c.Hire.Seq && n.Seq < c.Stop) r = n; return r; }
        /// <summary>Who wants to go on without him in the open week.</summary>
        public List<Note> Against(int him) { List<Note> l = new List<Note>(); foreach (List<Note> a in book.Log) foreach (Note n in a) if (n.Type == Kind.Without && n.B == Closed && n.A == him && n.Author != him && (n.Author == 0 || (n.U >> n.Author & 1) != 0)) l.Add(n); return l; }
        /// <summary>The first day on which the computer's clubs may feel this entry: that of the first week which was not closed without knowing it.</summary>
        public int Felt(Note n, int day) { for (int w = day / 7; w < Closed && Know[w][n.Author] <= n.Seq; w++) day = 7 * w + 7; return day; }
    }

    /// <summary>
    /// The regular season as the entries tell it: who manages what, which trades are good, which result counts for which game. A pure function of the set of entries (Order is the global order), the same on every PC.
    /// cut: only the entries below these counts (the regular season as it was closed), null: all.
    /// </summary>
    sealed class Facts
    {
        public readonly Almanac Al; readonly League lg; public readonly int[] Cut;
        public readonly Claim[] Boss = new Claim[26], Of = new Claim[Book.Seats]; public readonly List<Claim>[] Claims = new List<Claim>[Book.Seats]; readonly List<Claim>[] on = new List<Claim>[26];
        public readonly List<Swap> Swaps = new List<Swap>(); public readonly int[] Where; public readonly double[] Edge = new double[Book.Seats];
        public readonly Note[] Best; readonly byte[] rank; readonly Note[][] by = new Note[2][];
        public readonly List<Step> Steps = new List<Step>(); public readonly List<Note> Offers = new List<Note>();      // Offers: not answered yet
        /// <summary>Week by week: the closed weeks, null when everybody goes at his own pace; Shut: the first day that is not closed.</summary>
        public readonly Weeks Weeks; public readonly int Shut; readonly bool[] ready = new bool[Book.Seats];
        /// <summary>Who has been let go: how many of his entries the voters knew (int.MaxValue: nobody let him go, or he has taken a club since).</summary>
        public readonly int[] Fired = new int[Book.Seats];

        public Facts(Almanac al, League league, List<Note> order, int[] cut, Weeks weeks = null)
        {
            Al = al; lg = league; Cut = cut; Weeks = weeks; if (weeks != null) Shut = Math.Min(al.Last + 1, weeks.Closed * 7); Where = (int[])al.Team.Clone(); int games = al.DayOf.Length; Best = new Note[games]; rank = new byte[games]; by[0] = new Note[games]; by[1] = new Note[games];
            Dictionary<long, Note> offers = new Dictionary<long, Note>(); List<Note> played = new List<Note>(); for (int i = 0; i < Fired.Length; i++) Fired[i] = int.MaxValue;
            foreach (Note n in order)
            {
                if (cut != null && n.Seq >= cut[n.Author]) continue; Claim mine = Of[n.Author];
                switch (n.Type)
                {
                    case Kind.Hire:
                        {
                            Fired[n.Author] = int.MaxValue; if (n.A > 25 || n.B > al.Last || mine != null) break; Claim c = new Claim(); c.Member = n.Author; c.Club = n.A; c.From = n.B; c.Hire = n; c.Won = Boss[n.A] == null; List<Claim> l = Claims[n.Author]; if (l == null) Claims[n.Author] = l = new List<Claim>(); if (l.Count > 0 && l[l.Count - 1].Stop > n.Seq) l[l.Count - 1].Stop = n.Seq; l.Add(c);
                            if (on[n.A] == null) on[n.A] = new List<Claim>(); on[n.A].Add(c); if (c.Won) { Boss[n.A] = Of[n.Author] = c; Steps.Add(new Step { Club = n.A, In = true, Note = n }); }
                        }
                        break;
                    case Kind.Leave: { List<Claim> l = Claims[n.Author]; if (l != null && l[l.Count - 1].Stop > n.Seq) l[l.Count - 1].Stop = n.Seq; if (mine != null) Free(mine, n); } break;
                    // Somebody is to go whom the writer knew to be the manager. It takes effect with the vote that makes them enough (see Weeks.Enough); what that man has played without knowing it still counts (see Rank).
                    case Kind.Fire: { Claim c = Voter(n) ? Of[n.A] : null; if (c == null || n.Seen[n.A] <= c.Hire.Seq) break; c.Against.Add(n); if (!Weeks.Enough(c.Against, n.A)) break; Fired[n.A] = Known(c.Against, n.A); Free(c, n); } break;
                    case Kind.Plan: if (mine != null) Steps.Add(new Step { Club = mine.Club, Plan = n, Note = n }); break;
                    case Kind.Trade: if (mine != null && Two(n.A, n.B) && Where[n.A] == mine.Club && Where[n.B] != mine.Club && Boss[Where[n.B]] == null && al.Worth[n.A] >= al.Worth[n.B] - Math.Max(0, 1.5 - Edge[n.Author])) { Edge[n.Author] = Math.Max(0, Edge[n.Author] + al.Worth[n.B] - al.Worth[n.A]); Deal(n.A, n.B, n.D, n); } break;
                    case Kind.Offer: if (mine != null && n.C < Book.Seats && n.C != n.Author && Two(n.A, n.B)) { offers[(long)n.Author << 32 | (uint)n.Seq] = n; Offers.Add(n); } break;
                    case Kind.Answer:
                        {
                            Note o; if (n.A >= Book.Seats || !offers.TryGetValue((long)n.A << 32 | (uint)n.B, out o) || n.Author != o.C && (n.Author != o.Author || n.C != 0) || !Offers.Remove(o)) break;
                            if (n.C != 0 && Good(o)) Deal(o.A, o.B, n.D, n);
                        }
                        break;
                    case Kind.Result: if (n.Game.Kind == 0 && n.Game.Index < games) played.Add(n); break;
                    case Kind.Pass: { Claim c = ClaimOf(n); if (c == null || n.A >= games) break; if (c.Pass == null) c.Pass = new bool[games]; c.Pass[n.A] = true; } break;
                }
            }
            for (int i = Offers.Count - 1; i >= 0; i--) if (!Good(Offers[i])) Offers.RemoveAt(i);
            foreach (Note n in played)
            {
                int g = n.Game.Index, r = Rank(n, g); if (r == 0 || n.Box(lg, al.Away[g], al.Home[g], al.DayOf[g]) == null) continue; int s = ClaimOf(n).Club == al.Away[g] ? 0 : 1; if (by[s][g] == null) by[s][g] = n;
                if (Best[g] == null || r < rank[g]) { Best[g] = n; rank[g] = (byte)r; by[s][g] = n; }
            }
            if (weeks != null && cut == null) foreach (Claim c in Boss) if (c != null) ready[c.Member] = weeks.Signed(c) != null;
        }
        /// <summary>Has he advanced in the open week?</summary>
        public bool Ready(int member) { return ready[member]; }
        /// <summary>Nobody has to play this game any more: it has a result, or its week is closed.</summary>
        public bool Over(int g) { return Best[g] != null || Al.DayOf[g] < Shut; }
        /// <summary>Is it a game of the open week?</summary>
        public bool InWeek(int g) { return Weeks != null && Al.DayOf[g] >= Shut && Al.DayOf[g] < Shut + 7; }

        /// <summary>May the writer of this vote vote about that man? The creator always, the others while they manage a club.</summary>
        internal static bool Voter(Note n) { return n.A < Book.Seats && n.A != n.Author && (n.Author == 0 || (n.U >> n.Author & 1) != 0); }
        /// <summary>How many of his entries the voters knew together.</summary>
        internal static int Known(List<Note> votes, int him) { int k = 0; foreach (Note v in votes) k = Math.Max(k, v.Seen[him]); return k; }
        void Free(Claim c, Note n) { c.End = n; Boss[c.Club] = null; Of[c.Member] = null; Steps.Add(new Step { Club = c.Club, Out = true, Note = n }); }
        bool Two(int give, int get) { return give < Al.Players && get < Al.Players && give != get && Al.Arm[give] == Al.Arm[get]; }
        /// <summary>Can an offer between two managers still be accepted?</summary>
        bool Good(Note o) { Claim a = Of[o.Author], b = Of[o.C]; return a != null && b != null && Where[o.A] == a.Club && Where[o.B] == b.Club; }
        void Deal(int give, int get, int day, Note n)
        {
            Swap x = new Swap { Give = give, Get = get, A = Where[give], B = Where[get], Day = Math.Min(Weeks != null ? Weeks.Felt(n, day) : day, Al.Last + 1), Member = n.Author, Note = n };
            foreach (Swap o in Swaps) if (o.Day > x.Day && (o.Give == give || o.Give == get || o.Get == give || o.Get == get)) x.Day = o.Day;      // never before an earlier trade of the same man
            Swaps.Add(x); Steps.Add(new Step { Club = x.A, Swap = x, Note = n }); Where[give] = x.B; Where[get] = x.A;
        }

        /// <summary>The claim under which a member wrote an entry, null: none.</summary>
        public Claim ClaimOf(Note n) { List<Claim> l = Claims[n.Author]; if (l != null) foreach (Claim c in l) if (n.Seq > c.Hire.Seq && n.Seq < c.Stop) return c; return null; }

        /// <summary>
        /// How much a result is worth: 1 played live, 2 any other of a manager of one of the two clubs, 0 nothing. 3 is for a man whose club turned out to be somebody else's (two took it at once, or he was let go
        /// and another one had it when his results came in): his games count only against another manager, whose calendar may have gone past them, and only when there is nothing better.
        /// </summary>
        int Rank(Note n, int g)
        {
            Claim c = ClaimOf(n); int d = Al.DayOf[g], a = Al.Away[g], h = Al.Home[g]; if (c == null || c.Club != a && c.Club != h || c.From > d) return 0; bool good = c.Won;
            if (good) { Claim now = Boss[c.Club]; if (now != null && now != c && now.From <= d && n.Seq >= now.Hire.Seen[n.Author]) good = false; } if (good) return n.How == 2 ? 1 : 2;
            List<Claim> l = on[c.Club == a ? h : a]; if (l != null) foreach (Claim o in l) if (o.Member != n.Author && o.From <= d) return 3; return 0;
        }

        /// <summary>Who has to play this game for a club; null: the computer.</summary>
        public Claim Owner(int club, int g) { Claim c = Boss[club]; return c != null && c.From <= Al.DayOf[g] ? c : null; }
        public bool Owned(int g) { return Owner(Al.Away[g], g) != null || Owner(Al.Home[g], g) != null; }
        public BoxScore Box(int g) { Note n = Best[g]; return n == null ? null : n.Box(lg, Al.Away[g], Al.Home[g], Al.DayOf[g]); }
        /// <summary>The result that counts: a manager's, or the ghost's where nobody has to play; null: not played yet. Week by week the ghost's results come in when their week is closed, for games nobody has played as well.</summary>
        public BoxScore Shown(int g, Ghost gh) { return Best[g] != null ? Box(g) : (Weeks != null ? Al.DayOf[g] >= Shut : Owned(g)) ? null : gh.Games[g]; }
        /// <summary>The day on a club's own calendar when its arms worked in this game (side 0 visitors): a game played early counts on its day in the schedule, one made up on the day it was made up.</summary>
        public int PlayedOn(int g, int side) { int d = Al.DayOf[g]; if (Best[g] == null) return d; int p = by[side][g] != null ? by[side][g].B : Best[g].C; return Math.Min(Al.Last + 1, Math.Max(d, p)); }
        public bool Passed(Claim c, int g) { return c.Pass != null && c.Pass[g]; }
        /// <summary>A manager's day: his first game that has neither a result nor been passed by him. Week by week: within the open week, and its last day when he is through.</summary>
        public int Day(Claim c) { if (Weeks != null) { if (Shut > Al.Last) return Al.Last + 1; if (!ready[c.Member]) foreach (int g in Al.Of[c.Club]) if (InWeek(g) && Best[g] == null && Al.DayOf[g] >= c.From && !Passed(c, g)) return Al.DayOf[g]; return Math.Min(Al.Last, Shut + 6); } foreach (int g in Al.Of[c.Club]) if (Best[g] == null && Al.DayOf[g] >= c.From && !Passed(c, g)) return Al.DayOf[g]; return Al.Last + 1; }
        /// <summary>Games without a result; before: only those before this day.</summary>
        public int Left(Claim c, int before) { int n = 0; foreach (int g in Al.Of[c.Club]) if (!Over(g) && Al.DayOf[g] >= c.From && Al.DayOf[g] < before) n++; return n; }
        /// <summary>Everybody who manages a club, one bit each.</summary>
        public uint Mask { get { uint m = 0; foreach (Claim c in Boss) if (c != null) m |= 1u << c.Member; return m; } }
        /// <summary>Has every managed club finished its regular season?</summary>
        public bool Complete { get { bool any = false; foreach (Claim c in Boss) if (c != null) { any = true; if (Left(c, int.MaxValue) > 0) return false; } return any; } }

        // ------------------------------------------------------------------ closing the regular season
        /// <summary>
        /// The regular season is over when all its managers have said so (DONE), each knowing the same managers: then what they knew together is the regular season, and nothing that comes in later changes it.
        /// So nobody plays a postseason that a late result would take away again. A signature the creator did not know when he let that man go counts only if there is no closing without it.
        /// </summary>
        public static Facts Closed(Almanac al, League lg, List<Note> order, Book book, Dictionary<ulong, Facts> tried, int[] fired)
        {
            List<Note> done = new List<Note>(); int[] many = new int[Book.Seats]; foreach (Note n in order) if (n.Type == Kind.Done && n.A == 0 && many[n.Author]++ < 64) done.Add(n);
            for (int late = 0; late < 2 && done.Count > 0; late++)
            {
                List<Note> last = new List<Note>(); foreach (Note n in done)
                {
                    if (late == 0 && n.Seq >= fired[n.Author]) continue; for (int i = last.Count - 1; i >= 0; i--) if (last[i].Author == n.Author && last[i].U == n.U) last.RemoveAt(i); last.Add(n);
                    uint have = 0; int[] cut = new int[Book.Seats]; foreach (Note o in last) if (o.U == n.U) { have |= 1u << o.Author; for (int i = 0; i < cut.Length; i++) cut[i] = Math.Max(cut[i], o.Seen[i]); cut[o.Author] = Math.Max(cut[o.Author], o.Seq); }
                    if ((have & n.U) != n.U || (n.U >> n.Author & 1) == 0) continue; bool here = true; ulong key = n.U; for (int i = 0; i < cut.Length; i++) { if (cut[i] > book.Count(i)) here = false; key = unchecked((key ^ (uint)cut[i]) * 1099511628211); } if (!here) continue;
                    Facts f; if (!tried.TryGetValue(key, out f)) { f = new Facts(al, lg, order, cut); if (f.Mask != n.U || !f.Complete) f = null; tried[key] = f; } if (f != null) return f;
                }
            }
            return null;
        }
    }


    /// <summary>One series of the shared postseason. Settled: its winner is certain, also for managers who are not connected.</summary>
    sealed class Round { public int Id; public Series S; public readonly int[] Boss = { -1, -1 }; public bool Settled; public readonly List<Note> Used = new List<Note>(); public bool Has(int club) { return S.High == club || S.Low == club; } public int LastDay { get { return S.Games.Count == 0 ? S.StartDay - 1 : S.DayOfGame(S.Games.Count - 1); } } }

    /// <summary>
    /// The postseason: tiebreakers, league series, World Series as in single player, but every series goes on by itself. Two computer clubs play at once and on every PC alike, a manager plays his games, two managers play each other.
    /// Everything here follows from the closed regular season and the entries behind it.
    /// </summary>
    sealed class Playoff
    {
        public readonly List<Round> Rounds = new List<Round>(); public readonly HashSet<Note> Used = new HashSet<Note>(); public readonly List<Step> Steps = new List<Step>(); public readonly Facts F;
        readonly Dictionary<int, List<Note>> notes = new Dictionary<int, List<Note>>(); readonly int[] left = new int[Book.Seats], known = new int[Book.Seats]; readonly Dictionary<int, Note> signs = new Dictionary<int, Note>(); readonly Ghost gh; readonly bool[] top = new bool[26];
        /// <summary>The votes to let a manager go, also those from the regular season.</summary>
        public readonly List<Note>[] Against = new List<Note>[Book.Seats];
        /// <summary>Is he still the manager he was when the regular season closed?</summary>
        public bool Here(int m) { return m >= 0 && F.Of[m] != null && left[m] == int.MaxValue && known[m] == int.MaxValue; }
        public int Manager(int club) { Claim c = F.Boss[club]; return c != null && Here(c.Member) ? c.Member : -1; }

        public Playoff(Facts f, List<Note> order, Ghost ghost)
        {
            F = f; gh = ghost; for (int i = 0; i < Book.Seats; i++) { left[i] = known[i] = int.MaxValue; Against[i] = f.Of[i] == null ? new List<Note>() : new List<Note>(f.Of[i].Against); }
            foreach (Note n in order)
            {
                if (n.Type == Kind.Result && n.Game.Kind == 1) { List<Note> l; if (!notes.TryGetValue(n.Game.Code, out l)) notes[n.Game.Code] = l = new List<Note>(); l.Add(n); continue; } if (n.Type == Kind.Done && n.A > 0) { signs[n.A << 8 | n.Author] = n; continue; }
                if (n.Seq < f.Cut[n.Author]) continue; bool was = Here(n.Author);
                if (n.Type == Kind.Leave && was) { left[n.Author] = n.Seq; Steps.Add(new Step { Club = f.Of[n.Author].Club, Out = true, Note = n }); }
                else if (n.Type == Kind.Fire && Facts.Voter(n) && Here(n.A) && n.Seen[n.A] > f.Of[n.A].Hire.Seq) { List<Note> l = Against[n.A]; l.Add(n); if (Weeks.Enough(l, n.A)) { known[n.A] = Facts.Known(l, n.A); Steps.Add(new Step { Club = f.Of[n.A].Club, Out = true, Note = n }); } }
                else if (n.Type == Kind.Plan && was) Steps.Add(new Step { Club = f.Of[n.Author].Club, Plan = n, Note = n });
            }
            Prepare(); Season s = gh.S; bool ties = false; int last = f.Al.Last; string[] lgs = { "AL", "NL" }, dvs = { "E", "W" };
            for (int i = 0; i < 4; i++) { List<int> t = s.Standings(lgs[i >> 1], dvs[i & 1]); if (s.Rec[t[0]].W != s.Rec[t[1]].W || s.Rec[t[0]].L != s.Rec[t[1]].L) continue; ties = true; Add(i, t[0], t[1], last + 1, 1); }
            foreach (Round r in Rounds) Run(r); Round[] cs = new Round[2]; bool odd = s.Lg.Year % 2 == 1; int n0 = Rounds.Count;
            for (int k = 0; k < 2; k++)
            {
                bool wait = false; for (int i = 0; i < n0; i++) if (Rounds[i].Id >> 1 == k && !Rounds[i].Settled) wait = true; if (wait) { for (int i = 0; i < 2; i++) { bool tie = false; for (int j = 0; j < n0; j++) if (Rounds[j].Id == k * 2 + i && !Rounds[j].Settled) tie = true; if (!tie) top[s.Standings(lgs[k], dvs[i])[0]] = true; } continue; }
                int e = s.Standings(lgs[k], "E")[0], w = s.Standings(lgs[k], "W")[0]; bool eastHosts = (k == 0) != odd; cs[k] = Add(4 + k, eastHosts ? e : w, eastHosts ? w : e, last + (ties ? 3 : 2), 4); Run(cs[k]);
            }
            if (cs[0] == null || cs[1] == null || !cs[0].Settled || !cs[1].Settled) return; int al = cs[0].S.Winner, nl = cs[1].S.Winner; Run(Add(6, odd ? al : nl, odd ? nl : al, Math.Max(cs[0].LastDay, cs[1].LastDay) + 3, 4));
        }


        Round Add(int id, int high, int low, int day, int need) { Round r = new Round(); r.Id = id; r.S = new Series { Name = GameKey.SeriesName[id], High = high, Low = low, StartDay = day, Need = need }; if (F.Boss[high] != null) r.Boss[0] = F.Boss[high].Member; if (F.Boss[low] != null) r.Boss[1] = F.Boss[low].Member; Rounds.Add(r); return r; }

        /// <summary>The computer's picture at the end of the regular season: the ghost's season with the real results in it. Its clubs decide only between themselves.</summary>
        void Prepare()
        {
            Season s = gh.S; F.Al.Rosters(s.Lg); s.Clear(); s.Today = F.Al.Last + 1; for (int i = 0; i < 26; i++) s.Plan[i] = F.Al.Plans[i].Clone(); foreach (Swap x in F.Swaps) s.Swap(s.P(x.Give), s.P(x.Get), true);
            for (int g = 0; g < F.Best.Length; g++) { BoxScore b = F.Shown(g, gh); if (b != null) for (int k = 0; k < 2; k++) s.Count(b, k, false); } Arms a = new Arms(); for (int g = 0; g < F.Best.Length; g++) { BoxScore b = F.Shown(g, gh); if (b != null) for (int k = 0; k < 2; k++) a.Add(F.PlayedOn(g, k), g, k, b); } a.Tire(s);
        }

        /// <summary>The result that counts for a game of a series, null: none yet.</summary>
        Note Find(Round r, int number, int[] cut)
        {
            List<Note> l; Note best = null; int rank = 9, home = r.S.HomeOfGame(number), away = home == r.S.High ? r.S.Low : r.S.High; if (!notes.TryGetValue(GameKey.Post(r.Id, number).Code, out l)) return null;
            foreach (Note n in l)
            {
                int side = r.Boss[0] == n.Author ? 0 : r.Boss[1] == n.Author ? 1 : -1; if (side < 0 || cut != null && n.Seq >= cut[n.Author] || n.Seq >= left[n.Author]) continue;
                int k = n.Seq >= known[n.Author] ? (r.Boss[1 - side] >= 0 ? 3 : 0) : n.How == 2 ? 1 : 2; if (k == 0 || k >= rank || n.Box(gh.S.Lg, away, home, r.S.DayOfGame(number)) == null) continue; best = n; rank = k;
            }
            return best;
        }
        /// <summary>Would the managers' results alone decide the series?</summary>
        bool Decided(Round r, int[] cut) { int h = 0, l = 0; for (int i = 0; i < 2 * r.S.Need - 1 && h < r.S.Need && l < r.S.Need; i++) { Note n = Find(r, i, cut); if (n == null) return false; if (Winner(r, n, i) == r.S.High) h++; else l++; } return true; }
        int Winner(Round r, Note n, int i) { int home = r.S.HomeOfGame(i); return n.Box(gh.S.Lg, home == r.S.High ? r.S.Low : r.S.High, home, r.S.DayOfGame(i)).WinnerTeam; }

        void Run(Round r)
        {
            Series q = r.S; int[] cut = null; Note a, b; bool sure = false;
            if (r.Boss[0] >= 0 && r.Boss[1] >= 0 && signs.TryGetValue(1 + r.Id << 8 | r.Boss[0], out a) && signs.TryGetValue(1 + r.Id << 8 | r.Boss[1], out b)) { int[] c = new int[Book.Seats]; for (int i = 0; i < c.Length; i++) c[i] = Math.Max(a.Seen[i], b.Seen[i]); c[a.Author] = Math.Max(c[a.Author], a.Seq); c[b.Author] = Math.Max(c[b.Author], b.Seq); if (Decided(r, c)) { cut = c; sure = true; } }
            bool people = Manager(q.High) >= 0 || Manager(q.Low) >= 0, live = true; Season s = gh.S;
            while (!q.Done)
            {
                int n = q.Games.Count, home = q.HomeOfGame(n), away = home == q.High ? q.Low : q.High, day = q.DayOfGame(n); Note x = Find(r, n, cut); BoxScore box;
                if (x != null) { box = x.Box(s.Lg, away, home, day); r.Used.Add(x); Used.Add(x); if (x.How != 2) live = false; } else if (people) break;
                else { Matchup m = new Matchup(); m.Series = q; m.Away = away; m.Home = home; m.Day = day; m.DH = s.Lg.Teams[home].League == "AL"; s.Rng = new Dice(gh.Seed, GameKey.Post(r.Id, n).Code, 1); box = SimGame.Play(s, m); box.Day = day; }
                q.Games.Add(box); if (box.WinnerTeam == q.High) q.HighW++; else q.LowW++; for (int k = 0; k < 2; k++) { s.Count(box, k, q.Need > 1); s.Tire(box, k, day); }
            }
            // Two managers can both have simulated the same games without knowing it. Then the next round waits until both have seen the end of this one.
            r.Settled = q.Done && (sure || live || r.Id == 6 || Manager(q.High) < 0 || Manager(q.Low) < 0);
        }

        /// <summary>Is this member asked to sign that he has seen how a series against another manager ended?</summary>
        public bool WantsSign(Round r, int me)
        {
            if (!r.S.Done || r.Settled || r.Boss[0] != me && r.Boss[1] != me || !Here(me)) return false; Note n; if (!signs.TryGetValue(1 + r.Id << 8 | me, out n)) return true; foreach (Note u in r.Used) if (u.Seq >= (u.Author == me ? n.Seq : n.Seen[u.Author])) return true; return false;
        }

        /// <summary>The day of the postseason that a club has reached, and whether it is out of it (then its manager sees everything that has been played).</summary>
        public int Day(int club, out bool all)
        {
            all = false; int last = F.Al.Last; Round r = null; if (club >= 0) foreach (Round x in Rounds) if (x.Has(club)) r = x;
            if (r != null && !r.S.Done) return r.S.DayOfGame(r.S.Games.Count); if (r != null && r.Id < 6 && r.S.Winner == club) return r.LastDay + 1; if (r == null && club >= 0 && top[club]) return last + 1;
            all = true; int d = last; foreach (Round x in Rounds) d = Math.Max(d, x.LastDay); return Math.Max(last, d) + 1;
        }
        public Round Now(int club) { foreach (Round r in Rounds) if (r.Has(club) && !r.S.Done) return r; return null; }
        public bool Over { get { Round r = Rounds.Count == 0 ? null : Rounds[Rounds.Count - 1]; return r != null && r.Id == 6 && r.S.Done; } }
    }

    /// <summary>Lets the arms of many games work in the order of the days on which they did.</summary>
    sealed class Arms
    {
        readonly List<long> key = new List<long>(); readonly List<BoxScore> box = new List<BoxScore>();
        public void Add(int day, int game, int side, BoxScore b) { key.Add((long)(day + 1000) << 32 | (uint)(game << 1 | side)); box.Add(b); }
        public void Tire(Season s) { long[] k = key.ToArray(); BoxScore[] b = box.ToArray(); Array.Sort(k, b); for (int i = 0; i < k.Length; i++) s.Tire(b[i], (int)(k[i] & 1), (int)(k[i] >> 32) - 1000); }
    }
}

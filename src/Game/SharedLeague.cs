using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RbiSeason.Net;

namespace RbiSeason.Game
{
    /// <summary>Somebody in the league: his club (-1 none), the day he has reached, his record on that day, regular games still to play, how many of them he has already gone past. Computer: he had a club once, and the computer runs it now.
    /// Week by week: Ready: he has advanced in the league's week; Passed: the others go on without him this week; WeekW, WeekL, WeekLeft: his games of this week.</summary>
    public sealed class Manager { public int Member, Club = -1, Day, W, L, Left, Open, WeekW, WeekL, WeekLeft; public string Name = ""; public bool Computer, Ready, Passed; }
    /// <summary>Who has asked to have a game simulated.</summary>
    public enum Ask3 { No, Me, Him }
    /// <summary>A game against another manager (Other; -1: he has left, so the computer plays) that is waiting. Seq: the number of the question, when there is one. Mine, His: who has already gone past it.</summary>
    public sealed class OpenGame { public Matchup Matchup; public Ask3 Asked; public int Other = -1, Seq; public GameKey Key; public bool Mine, His; }
    /// <summary>A trade between two managers waits for an answer: From (a member) offers Give for Get to To. Seq: the number of the offer.</summary>
    public sealed class Deal { public int From, To, Give, Get, Seq; }
    /// <summary>What the list of leagues shows without opening one.</summary>
    public sealed class LeagueCard { public string Path = "", Code = "", Address = "", Name = "", MyName = "", Others = ""; public int Year, Club = -1, Unsent; public DateTime Day, Synced; public bool Known; }

    /// <summary>
    /// A season several players share. Every member only ever adds to his own log; all logs together are the league, and Derive works out the same season from them on every PC, in whatever order they came.
    /// View is that season as this PC's player sees it: a Season for the known pages, with the calendar on his own day. Everything runs on the program's own thread.
    /// </summary>
    public sealed class SharedLeague : ILog
    {
        public string Address = "", Code = "", MyName = "", FileName; public byte[] Secret = new byte[16]; public int Me = -1;
        /// <summary>The season for me; the object stays the same from the moment CREATE is known, also after Derive. UserTeam is -1 while I have no club.</summary>
        public Season View;
        /// <summary>An entry of mine was added: save the file and call Room.Wrote.</summary>
        public Action Wrote;
        /// <summary>Is the room there? Set by Welcome; whoever holds the room sets it to false when the line breaks. Taking a club, letting somebody go, trades and closing the regular season need it.</summary>
        public bool Connected { get { return connected; } set { if (value && !connected) { wake = Environment.TickCount; fresh = true; } connected = value; } } bool connected, fresh; int wake;
        /// <summary>A live game that was broken off: which one, against whom, how far, LiveSetup and snapshot as saved by the live game. Both are dropped when that game has a result; with LiveOther -1 nothing is looked at, and Suspended may hold whatever the pages like.</summary>
        public byte[] Suspended, SuspendedSetup; public GameKey LiveKey; public int LiveFrame, LiveOther = -1;
        /// <summary>When the logs were last the same as the room's.</summary>
        public DateTime Synced;
        /// <summary>So long nothing new must have come in before this PC signs that a season is over: the room may still be sending.</summary>
        public static int Settle = 2500;

        readonly Func<int, League> open; readonly Book book = new Book(); readonly string[] names = new string[Book.Seats]; int stored, sure; List<byte[]> room; int goal;
        Almanac al; Ghost ghost; Facts facts; Playoff post; Picture main, spare; readonly Dictionary<ulong, Facts> tried = new Dictionary<ulong, Facts>(); uint seed; string name = ""; Rules rules = new Rules();
        ClubPlan noted; int starter = -1, starterDay = -1; bool dirty, sign, busy; readonly List<Manager> managers = new List<Manager>(), everybody = new List<Manager>(); readonly List<OpenGame> waiting = new List<OpenGame>(); readonly List<Deal> deals = new List<Deal>();
        SharedLeague(Func<int, League> o) { open = o; for (int i = 0; i < names.Length; i++) names[i] = ""; }

        // ------------------------------------------------------------------ beginning
        public static SharedLeague Create(string address, string code, byte[] secret, string myName, string leagueName, int year, Rules rules, Func<int, League> open)
        {
            byte[] r = new byte[4]; using (System.Security.Cryptography.RandomNumberGenerator g = System.Security.Cryptography.RandomNumberGenerator.Create()) g.GetBytes(r); return Create(address, code, secret, myName, leagueName, year, rules, open, BitConverter.ToUInt32(r, 0));
        }
        internal static SharedLeague Create(string address, string code, byte[] secret, string myName, string leagueName, int year, Rules rules, Func<int, League> open, uint seed)
        {
            SharedLeague s = Join(address, code, secret, myName, open); s.Me = 0; s.names[0] = myName ?? ""; s.book.Write(0, Note.Create(year, seed, leagueName, rules ?? new Rules())); s.Derive(); return s;
        }
        public static SharedLeague Join(string address, string code, byte[] secret, string myName, Func<int, League> open) { SharedLeague s = new SharedLeague(open); s.Address = address ?? ""; s.Code = code ?? ""; s.Secret = secret; s.MyName = myName ?? ""; return s; }

        // ------------------------------------------------------------------ what everybody wants to know
        public string Name { get { return name; } } /// <summary>A copy: only SetRules changes them.</summary>
        public Rules Rules { get { return rules.Clone(); } } /// <summary>The rule which computer player it is in everybody's games against the computer (see CartSetup.Smart).</summary>
        public bool Smart { get { return rules.Smart; } } public int Year { get { return al == null ? 0 : al.Year; } }
        /// <summary>Has the league's first entry arrived?</summary>
        public bool Known { get { return al != null; } }
        /// <summary>My entries the room does not have yet.</summary>
        public int Unsent { get { return Me < 0 ? 0 : Math.Max(0, book.Count(Me) - stored); } }
        /// <summary>Something new came in (or a signature is due): call Derive when no game is running.</summary>
        public bool Dirty { get { return dirty || sign && connected && Environment.TickCount - wake >= Settle; } }
        public int MyClub { get { return View == null ? -1 : View.UserTeam; } }
        /// <summary>Everybody who has a club. Everybody: also those without one.</summary>
        public List<Manager> Managers { get { return managers; } } public List<Manager> Everybody { get { return everybody; } }
        /// <summary>The member who manages a club, -1: the computer.</summary>
        public int ManagerOf(int club) { foreach (Manager m in managers) if (m.Club == club) return m.Member; return -1; }
        public List<OpenGame> Open { get { return waiting; } } public List<Deal> Deals { get { return deals; } }
        public string NameOf(int member) { string n = member >= 0 && member < names.Length ? names[member] : ""; return n != "" ? n : member == Me && MyName != "" ? MyName : "PLAYER " + (member + 1); }
        /// <summary>The regular season is closed: standings and rosters are final, nobody can join, the series run.</summary>
        public bool Closed { get { return post != null; } }
        Claim Mein { get { return facts == null || Me < 0 ? null : facts.Of[Me]; } }

        // ------------------------------------------------------------------ week by week
        /// <summary>The league goes on week by week, and the regular season is not over.</summary>
        public bool Weekly { get { return weeks != null && post == null; } } Weeks weeks;
        /// <summary>The league's week, from 0: the first one that is not closed. The same as Weeks when the regular season is over.</summary>
        public int Week { get { return weeks != null ? weeks.Closed : post != null ? Weeks : 0; } }
        /// <summary>How many weeks the regular season has.</summary>
        public int Weeks { get { return al == null ? 26 : al.Last / 7 + 1; } }
        public DateTime Monday(int week) { return View == null ? DateTime.MinValue : View.DateOf(week * 7); }
        public static int WeekOf(int day) { return day < 0 ? 0 : day / 7; }
        /// <summary>Has he advanced in the league's week?</summary>
        public bool Ready(int member) { return Weekly && member >= 0 && member < Book.Seats && facts.Of[member] != null && facts.Ready(member); }
        /// <summary>Do the others go on without him this week? He need not be waited for any more.</summary>
        public bool Passed(int member) { return Weekly && member >= 0 && member < Book.Seats && facts.Of[member] != null && RbiSeason.Game.Weeks.Enough(weeks.Against(member), member); }
        /// <summary>He has advanced, but one of the managers he knew then has no club now, or another one. His program says it again by itself as soon as it hears of it; until then he is waited for.</summary>
        bool Stale(int member) { Claim c = facts.Of[member]; Note w = weeks.Signed(c); if (w == null) return false; if ((w.U & ~facts.Mask) != 0) return true; for (int i = 0; i < Book.Seats; i++) if (i != member && (w.U >> i & 1) != 0 && facts.Of[i].Hire.Seq >= w.Seen[i]) return true; return false; }
        /// <summary>His games of the league's week without a result.</summary>
        public int LeftIn(int member) { return Undone(member, -1); }
        /// <summary>Of these, the ones against me.</summary>
        public int OpenWith(int member) { return member == Me || MyClub < 0 ? 0 : Undone(member, MyClub); }
        int Undone(int member, int with) { int club = Weekly ? ClubOf(member) : -1, n = 0; if (club >= 0) foreach (int g in al.Of[club]) if (Mine(facts.Of[member], g) && (with < 0 || al.Away[g] == with || al.Home[g] == with)) n++; return n; }
        /// <summary>Is this a game of the open week which a manager still has to play?</summary>
        bool Mine(Claim c, int g) { return facts.InWeek(g) && facts.Best[g] == null && al.DayOf[g] >= c.From; }
        /// <summary>A club's games of a week in the order of the schedule.</summary>
        public List<Matchup> WeekGames(int club, int week) { List<Matchup> l = new List<Matchup>(); if (al != null && club >= 0 && club < 26) foreach (int g in al.Of[club]) if (al.DayOf[g] / 7 == week) l.Add(View.FromSched(g)); return l; }
        /// <summary>The result of a game as far as I may see it; null: none yet, or its week is not closed.</summary>
        public BoxScore ResultOf(Matchup m)
        {
            if (m == null || View == null) return null; if (m.SchedIndex >= 0) return View.Results[m.SchedIndex]; if (m.Series != null) foreach (Series q in View.Post) if (q.Name == m.Series.Name) { int n = Number(m); return n < q.Games.Count ? q.Games[n] : null; } return null;
        }
        /// <summary>A manager's wins and losses in one week. For others in the league's week too: only the MANAGERS page shows that.</summary>
        public Record WeekRecord(int member, int week) { Record r = new Record(); int club = al == null ? -1 : ClubOf(member); if (club >= 0) foreach (int g in al.Of[club]) if (al.DayOf[g] / 7 == week) { BoxScore b = facts.Shown(g, ghost); if (b != null) if (b.WinnerTeam == club) r.W++; else r.L++; } return r; }
        /// <summary>May I advance? No: I have already, or I have no club. computer, managers: my games of this week that are still open.</summary>
        public bool CanAdvance(out int computer, out int managers) { computer = managers = 0; if (!Weekly || MyClub < 0) return false; foreach (int g in al.Of[MyClub]) if (Mine(Mein, g)) if (Rival(g) >= 0) managers++; else computer++; return !facts.Ready(Me); }
        /// <summary>The manager on the other side of one of my games of the schedule, -1: the computer.</summary>
        int Rival(int g) { Claim o = facts.Owner(al.Away[g] == MyClub ? al.Home[g] : al.Away[g], g); return o == null ? -1 : o.Member; }

        /// <summary>
        /// I am done with this week: my open games against the computer are simulated, and those against managers who have advanced before me. Then I wait for the others; when I am the last one the week closes at once.
        /// Works offline and cannot be taken back. The lines are for the page. Nothing happens (no lines, Week has changed) when the others have closed the week meanwhile, so that nobody advances in a week he has not seen.
        /// </summary>
        public List<string> Advance()
        {
            List<string> r = new List<string>(); int now = Week, a, b; if (Dirty) Derive(); if (Week != now || !CanAdvance(out a, out b)) return r; Action tell = Wrote; Wrote = null;
            try
            {
                for (int i = 0; i < 40; i++)
                {
                    GameKey k = new GameKey(); int o = -1; bool any = false; foreach (GameKey x in MyWeek()) { o = Rival(x.Index); if (o >= 0 && !facts.Ready(o) && facts.Passed(Mein, x.Index)) continue; k = x; any = true; break; } if (!any) break;
                    if (o >= 0 && !facts.Ready(o)) { Write(Note.Pass(k.Index)); Derive(); continue; } Matchup m = Of(k); BoxScore x2 = Sim(m); int day = al.DayOf[k.Index]; Keep(m, x2, o < 0 ? 1 : 4); r.Add(Day(day) + " " + Line(x2) + (o < 0 ? "" : " (" + NameOf(o) + ")")); Derive(); if (Week != now) break;
                }
                if (Week == now && !facts.Ready(Me)) Write(Note.Week(now, facts.Mask, book.Counts()));
            }
            finally { Wrote = tell; } if (Wrote != null) Wrote(); Derive(); return r;
        }

        /// <summary>How many days ago this program last saw a member in the room or got something new from him, -1: not known. The pages know it (see Online.Unseen).</summary>
        public Func<int, int> Unseen; public const int LongGone = 7;
        /// <summary>He has not been seen for a week: whoever is still there may pass him over or let him go alone, so that friends who have stopped cannot hold up the last ones.</summary>
        public bool Away(int member) { return Unseen != null && member != Me && Unseen(member) >= LongGone; }
        /// <summary>Which managers have already said this about him, and how many it takes: one if I decide alone, else more than half of all the others. mine: I have said it already, and once more would change nothing.</summary>
        void Votes(List<Note> l, int member, out int have, out int need, out bool mine)
        {
            uint all = 0; bool alone = Me == 0 || Away(member), done = false; mine = false; foreach (Note n in l) { bool a = RbiSeason.Game.Weeks.Alone(n); all |= 1u << n.Author; if (a) done = true; if (n.Author == Me && (a || !alone)) mine = true; }
            uint others = Bosses & ~(1u << member); have = RbiSeason.Game.Weeks.Bits(all & (others | 1u)); need = alone || done ? 1 : RbiSeason.Game.Weeks.Bits(others) / 2 + 1;
        }
        /// <summary>Everybody who manages a club now, one bit each.</summary>
        uint Bosses { get { uint m = 0; foreach (Manager x in managers) m |= 1u << x.Member; return m; } }
        /// <summary>Can I say now that the league goes on without him this week? I must have advanced myself, and I must be connected: otherwise he may be done long since. have: how many have said it, need: how many it takes. False with have and need filled in: I have said it already.</summary>
        public bool WithoutOk(int member, out int have, out int need)
        {
            have = need = 0; if (!Weekly || member < 0 || member >= Book.Seats || member == Me || ClubOf(member) < 0) return false; bool mine; Votes(weeks.Against(member), member, out have, out need, out mine); return !mine && connected && room == null && (MyClub >= 0 ? facts.Ready(Me) : Me == 0) && (!facts.Ready(member) || Stale(member)) && !Passed(member);
        }
        /// <summary>His open games of this week are simulated as soon as all the others have advanced; what he has finished offline still counts when it arrives. Nothing happens when WithoutOk says no.</summary>
        public void Without(int member) { int a, b, now = Week; if (Dirty) Derive(); if (Week != now || !WithoutOk(member, out a, out b)) return; Write(Note.Without(member, now, Away(member), facts.Mask, book.Counts())); Derive(); }
        /// <summary>The same for letting him go for good, at any pace and also in the postseason: his club goes to the computer.</summary>
        public bool FireOk(int member, out int have, out int need)
        {
            have = 0; need = 1; if (facts == null || Me < 0 || member < 0 || member >= Book.Seats || member == Me || ClubOf(member) < 0) return false; bool mine; Votes(Against(member), member, out have, out need, out mine); return !mine && connected && room == null && (Me == 0 || MyClub >= 0);
        }
        /// <summary>The votes to let him go that still count: he has entered nothing since (see Weeks.Knew).</summary>
        List<Note> Against(int member) { return (post != null ? post.Against[member] : facts.Of[member].Against).FindAll(delegate(Note v) { return RbiSeason.Game.Weeks.Knew(v) == book.Count(member); }); }
        /// <summary>One vote of mine was not enough, and since then somebody has left whom I still counted then: if it is enough with today's managers, it is given again by itself, for I cannot vote twice. True: written.</summary>
        bool Again()
        {
            foreach (Manager m in managers) for (int k = 0; k < 2; k++)
                {
                    if (m.Member == Me || k == 1 && (!Weekly || facts.Ready(m.Member) || Passed(m.Member))) continue; List<Note> l = k == 0 ? Against(m.Member) : weeks.Against(m.Member); Note last = null; foreach (Note n in l) if (n.Author == Me) last = n; if (last == null || (last.U & ~Bosses) == 0) continue;
                    l = new List<Note>(l); l.Add(new Note { Type = k == 0 ? Kind.Fire : Kind.Without, A = m.Member, Author = Me, U = Bosses, Seen = book.Counts() }); if (!RbiSeason.Game.Weeks.Enough(l, m.Member)) continue; sign = true; if (!connected || Environment.TickCount - wake < Settle) return false;
                    sign = false; Write(k == 0 ? Note.Fire(m.Member, Week, false, Bosses, book.Counts()) : Note.Without(m.Member, Week, false, Bosses, book.Counts())); return true;
                }
            return false;
        }
        /// <summary>The last closed week this player has not been shown yet, -1: none. Seen: he has looked at it (save the file then).</summary>
        public int Closing { get { return weeks != null && MyClub >= 0 && weeks.Closed - 1 > shown ? weeks.Closed - 1 : -1; } } int shown = -1;
        public void Seen(int week) { if (week > shown) shown = week; }
        /// <summary>My open games of the league's week, the next one first: in the order of the schedule, then those I have left for later, against the computer before those against managers.</summary>
        List<GameKey> MyWeek()
        {
            List<GameKey> l = new List<GameKey>(); if (!Weekly || MyClub < 0) return l; for (int k = 0; k < 3; k++) foreach (int g in al.Of[MyClub]) if (Mine(Mein, g) && (!facts.Passed(Mein, g) ? 0 : Rival(g) < 0 ? 1 : 2) == k) l.Add(GameKey.Regular(g)); return l;
        }
        /// <summary>The rule for games between managers; week by week there is none to choose: they are left for later in the week.</summary>
        int Between { get { return weeks != null ? 0 : rules.Games; } }

        // ------------------------------------------------------------------ from the entries to the season
        /// <summary>Works everything out from the entries. Orders changed on a page since the last time are written down first.</summary>
        public void Derive()
        {
            if (busy) return; busy = true;
            try
            {
                NotePlan(); dirty = false; Work(); for (int i = 0; i < 9 && Sign(); i++) Work();
            }
            catch (Exception) { dirty = true; throw; } finally { busy = false; }
        }
#if TEST
        /// <summary>So many times working out the season fails.</summary>
        public int Boom;
#endif

        void Work()
        {
            List<Note> order = book.Order; if (al == null && !Begin()) return;
#if TEST
            if (Boom > 0) { Boom--; throw new InvalidOperationException("test"); }
#endif
            int pace = book.Log[0][0].Rules.Pace; foreach (Note n in order) if (n.Type == Kind.Rules && n.Author == 0) { rules = n.Rules; rules.Pace = pace; } bool closed;
            if (pace == Rules.Weekly) { weeks = new Weeks(al, book); closed = weeks.Closed == weeks.Count; if (shown >= weeks.Closed) shown = weeks.Closed - 1; facts = new Facts(al, ghost.S.Lg, order, closed ? weeks.Know[weeks.Count - 1] : null, weeks); }
            else { Facts now = new Facts(al, ghost.S.Lg, order, null); facts = Facts.Closed(al, ghost.S.Lg, order, book, tried, now.Fired); closed = facts != null; if (!closed) facts = now; }
            ghost.Run(facts.Swaps); post = closed ? new Playoff(facts, order, ghost) : null; List();
            Fill(main, Me, true); noted = MyClub < 0 ? null : View.Plan[MyClub].Clone(); Ask(order); if (Suspended != null && LiveOther >= 0 && Finished(LiveKey)) { Suspended = SuspendedSetup = null; LiveOther = -1; }
        }

        bool Begin()
        {
            if (book.Count(0) == 0) return false; Note c = book.Log[0][0]; if (c.Type != Kind.Create || c.A < 1986 || c.A > 1987) return false;
            League own = open(c.A), mine = open(c.A); al = Almanac.For(own); seed = c.U; name = c.Text; rules = c.Rules; ghost = new Ghost(own, al, seed); main = new Picture(mine, al); View = main.S; View.Shared = this; View.FileName = FileName; return true;
        }

        /// <summary>A Season object with the rosters and plans it was last filled with.</summary>
        sealed class Picture
        {
            public readonly Season S; readonly Almanac al; ulong key; ClubPlan[] plans; bool[] men, touched; Note[] orders;
            public Picture(League lg, Almanac a) { al = a; S = new Season(lg, -1, a.Plans); S.Men = new bool[26]; }
            /// <summary>Rosters, managers and plans after these steps. Everything up to the last trade or change of manager is remembered.</summary>
            public void Stage(List<Step> a, List<Step> b)
            {
                List<Step> l = new List<Step>(a); if (b != null) l.AddRange(b); int k = l.Count; while (k > 0 && l[k - 1].Plan != null) k--; ulong h = 14695981039346656037; for (int i = 0; i < k; i++) h = unchecked((h ^ ((ulong)(uint)l[i].Note.Author << 40 | (ulong)(uint)l[i].Note.Seq << 8 | (uint)l[i].Note.Type)) * 1099511628211);
                if (plans == null || h != key)
                {
                    key = h; al.Rosters(S.Lg); orders = new Note[26]; touched = new bool[26]; for (int i = 0; i < 26; i++) { S.Plan[i] = al.Plans[i].Clone(); S.Men[i] = false; }
                    for (int i = 0; i < k; i++)
                    {
                        Step t = l[i]; if (t.Plan != null) { orders[t.Club] = t.Plan; continue; }
                        if (t.Swap == null) { orders[t.Club] = null; S.Men[t.Club] = t.In; S.Plan[t.Club] = touched[t.Club] ? S.AutoPlan(t.Club) : al.Plans[t.Club].Clone(); continue; }
                        Swap x = t.Swap; Follow(x.A); Follow(x.B); touched[x.A] = touched[x.B] = true; S.Swap(S.P(x.Give), S.P(x.Get), true);
                    }
                    for (int i = 0; i < 26; i++) Follow(i); plans = new ClubPlan[26]; for (int i = 0; i < 26; i++) plans[i] = S.Plan[i].Clone(); men = (bool[])S.Men.Clone();
                }
                for (int i = 0; i < 26; i++) { S.Plan[i] = plans[i].Clone(); S.Men[i] = men[i]; } for (int i = k; i < l.Count; i++) orders[l[i].Club] = l[i].Plan; for (int i = 0; i < 26; i++) Follow(i);
            }
            void Follow(int club) { Note n = orders[club]; if (n == null) return; orders[club] = null; ClubPlan p = n.Plan.Clone(); S.Mend(club, p); S.Plan[club] = p; }
        }

        /// <summary>My club, -1 none (also when the club's regular season was closed with me and I have left since).</summary>
        int ClubOf(int member) { Claim c = member < 0 || member >= Book.Seats ? null : facts.Of[member]; return c == null || post != null && !post.Here(member) ? -1 : c.Club; }
        /// <summary>The day a member has reached. Whoever has no club sees as much as the manager who is furthest.</summary>
        int DayOf(int member, out bool all)
        {
            all = false; int club = ClubOf(member); if (post != null) return post.Day(club, out all); if (club >= 0) return facts.Day(facts.Of[member]); int d = facts.Shut; if (weeks != null) return d; foreach (Claim c in facts.Boss) if (c != null) d = Math.Max(d, facts.Day(c)); return d;
        }
        /// <summary>My signature under the regular season must be in the room before I go on: then nobody can have joined without my knowing.</summary>
        bool Certain { get { if (Mein == null) return true; int at = -1; foreach (Note n in book.Log[Me]) { if (n.Type == Kind.Done && n.A == 0 || (n.Type == Kind.Week || n.Type == Kind.Without || n.Type == Kind.Fire) && weeks != null && n.B == Weeks - 1) at = n.Seq; if (n.Type == Kind.Result && n.Game.Kind == 1) return true; } return sure > at; } }

        /// <summary>The league as one member sees it on his day: all games of his own club, everybody else's from the days before.</summary>
        void Fill(Picture p, int member, bool mine)
        {
            Season v = p.S; int club = ClubOf(member), was = v.UserTeam, wasDay = v.Today, keep = v.TodaysStarter; bool all, series = post != null && (!mine || Certain); int today = DayOf(member, out all); if (post != null && !series) { today = al.Last + 1; all = false; }
            p.Stage(facts.Steps, post == null ? null : post.Steps); v.Clear(); v.UserTeam = club; v.Today = today; v.MercyRule = rules.Mercy; v.LiveStats = rules.Live; v.Difficulty = rules.Skill; v.TradeEdge = member < 0 || member >= Book.Seats ? 0 : facts.Edge[member];
            if (mine) { if (starter >= 0) { keep = starter; wasDay = starterDay; was = club; starter = -1; } if (was != club || wasDay != today) keep = -1; } else keep = -1;
            // every other manager's arms are as rested as on his own calendar, whatever day it is on mine
            int[] shift = new int[26]; int[] until = new int[26]; for (int c = 0; c < 26; c++) { until[c] = int.MaxValue; if (post == null && c != club && facts.Boss[c] != null) { until[c] = facts.Day(facts.Boss[c]); shift[c] = today - until[c]; } }
            Arms arms = new Arms(); int news = 0; for (int g = 0; g < al.DayOf.Length; g++)
            {
                BoxScore b = facts.Shown(g, ghost); int d = al.DayOf[g], a = al.Away[g], h = al.Home[g]; while (news < facts.Swaps.Count && facts.Swaps[news].Day <= d) News(v, facts.Swaps[news++], today);
                if (b == null) continue; bool see = d < (weeks != null ? facts.Shut : today) || (a == club || h == club) && facts.Best[g] != null; if (see) { v.Results[g] = b; v.Count(b, 0, false); v.Count(b, 1, false); v.NoteDay = Math.Min(d, today); v.Milestones(b); }
                for (int s = 0; s < 2; s++) { int c = s == 0 ? a : h; bool his = until[c] != int.MaxValue; if (!see && !his) continue; int on = facts.PlayedOn(g, s); if (on > (his ? until[c] : today)) continue; arms.Add(on + shift[c], g, s, b); }
            }
            while (news < facts.Swaps.Count) News(v, facts.Swaps[news++], today); arms.Tire(v);
            if (series) foreach (Round r in post.Rounds)
                {
                    bool own = r.Has(club); Series q = new Series { Name = r.S.Name, High = r.S.High, Low = r.S.Low, StartDay = r.S.StartDay, Need = r.S.Need }; v.Post.Add(q);
                    for (int i = 0; i < r.S.Games.Count; i++) { BoxScore b = r.S.Games[i]; int d = r.S.DayOfGame(i); if (!all && !own && d >= today) break; q.Games.Add(b); if (b.WinnerTeam == q.High) q.HighW++; else q.LowW++; v.NoteDay = d; for (int s = 0; s < 2; s++) { v.Count(b, s, q.Need > 1); v.Tire(b, s, d); } v.Milestones(b); if (q.Done) v.Champions(q); }
                }
            v.NoteDay = -1; Turns(v, today);
            if (keep >= 0 && club >= 0 && v.P(keep).TeamCode == v.Lg.Teams[club].Code && v.LastPitched[keep] != today) v.TodaysStarter = keep;
            if (mine) { v.FileName = FileName; foreach (Matchup m in Today()) { Announce(m); break; } }
        }

        void News(Season v, Swap x, int today) { v.NoteDay = Math.Max(0, Math.Min(x.Day - 1, today)); v.Note(v.Lg.Teams[x.A].Abbr + " TRADE " + v.P(x.Give).Name + " TO " + v.Lg.Teams[x.B].Abbr + " FOR " + v.P(x.Get).Name); }

        /// <summary>Whose turn it is in the managers' rotations: as they last ordered it, and the next man after every start since.</summary>
        void Turns(Season v, int today)
        {
            foreach (Note n in book.Order)
            {
                if (n.Type == Kind.Plan || n.Type == Kind.Hire) { Claim c = facts.Of[n.Author]; if (c != null && v.Men[c.Club] && n.Seq >= c.Hire.Seq) v.Plan[c.Club].NextTurn = n.Plan == null ? 0 : Math.Min(4, (int)n.Plan.NextTurn); continue; }
                if (n.Type != Kind.Result) continue; bool r = n.Game.Kind == 0; int g = n.Game.Index; if (r ? g >= facts.Best.Length || facts.Best[g] != n : post == null || !post.Used.Contains(n)) continue; BoxScore b = null;
                if (r) b = facts.Box(g); else foreach (Round q in post.Rounds) if (q.Id == n.Game.Series && n.Game.Number < q.S.Games.Count) b = q.S.Games[n.Game.Number]; if (b == null) continue;
                for (int s = 0; s < 2; s++) { int c = b.TeamOf(s); if (!v.Men[c] || r && facts.PlayedOn(g, s) > (post != null ? int.MaxValue : c == v.UserTeam ? today : facts.Day(facts.Boss[c]))) continue; Season.Turn(v.Plan[c], b, s); }
            }
        }

        /// <summary>The computer sends the man who started this game in the ghost season, if he can.</summary>
        void Announce(Matchup m)
        {
            if (m.SchedIndex < 0) return; for (int s = 0; s < 2; s++) { int c = s == 0 ? m.Away : m.Home, p = ghost.Starter(m.SchedIndex, s); if (!View.Managed(c) && p >= 0) View.SetProbable(c, m.Day, p); }
        }

        void List()
        {
            managers.Clear(); everybody.Clear(); for (int i = 0; i < Book.Seats; i++)
            {
                List<Claim> had = facts.Claims[i]; if (had == null && names[i] == "" && i != Me) continue; Manager m = new Manager(); m.Member = i; m.Name = NameOf(i); m.Club = ClubOf(i); m.Computer = m.Club < 0 && had != null && had[had.Count - 1].Won; everybody.Add(m); if (m.Club < 0) continue; managers.Add(m);
                bool all; Claim c = facts.Of[i]; m.Day = DayOf(i, out all); m.Left = facts.Left(c, int.MaxValue); m.Open = facts.Left(c, m.Day); foreach (int g in al.Of[c.Club]) { BoxScore b = al.DayOf[g] < m.Day || facts.Best[g] != null ? facts.Shown(g, ghost) : null; if (b != null) if (b.WinnerTeam == c.Club) m.W++; else m.L++; }
                if (Weekly) { m.Ready = facts.Ready(i); m.Passed = Passed(i); Record r = WeekRecord(i, Week); m.WeekW = r.W; m.WeekL = r.L; m.WeekLeft = LeftIn(i); }
            }
        }
        Manager Find(int member) { foreach (Manager m in everybody) if (m.Member == member) return m; return null; }

        /// <summary>Questions that nobody has answered, open games and offers.</summary>
        void Ask(List<Note> order)
        {
            waiting.Clear(); deals.Clear(); int club = MyClub; if (club < 0) return; Dictionary<long, Note> asked = new Dictionary<long, Note>();
            foreach (Note n in order) if (n.Type == Kind.AskSim) asked[(long)n.Author << 32 | (uint)n.Seq] = n; else if (n.Type == Kind.SimOk && n.A < Book.Seats) { long k = (long)n.A << 32 | (uint)n.B; Note a; if (asked.TryGetValue(k, out a) && (n.A != n.Author || n.C == 0) && Plays(a.Game, n.Author)) asked.Remove(k); }
            foreach (int g in al.Of[club])
            {
                if (post != null) break; Claim me = Mein; int d = al.DayOf[g]; if (d < me.From || facts.Best[g] != null || weeks != null && !facts.InWeek(g)) continue; Claim o = facts.Owner(al.Away[g] == club ? al.Home[g] : al.Away[g], g); OpenGame w = new OpenGame(); w.Mine = d < View.Today || facts.Passed(me, g); w.His = o != null && (facts.Passed(o, g) || d < facts.Day(o)); if (weeks != null) { if (facts.Ready(Me)) w.Mine = true; if (o != null && facts.Ready(o.Member)) w.His = true; }
                w.Other = o == null ? -1 : o.Member; w.Key = GameKey.Regular(g); Question(w, asked); if (w.Mine || o != null && (weeks != null || w.His || w.Asked != Ask3.No || d == View.Today)) { w.Matchup = Of(w.Key); waiting.Add(w); }
            }
            foreach (Matchup m in post == null ? new List<Matchup>() : Today()) { int o = Other(m); if (o < 0) continue; OpenGame w = new OpenGame(); w.Key = KeyOf(m); w.Matchup = m; w.Other = o; Question(w, asked); waiting.Add(w); }
            if (post == null) foreach (Note n in facts.Offers) if (n.Author == Me || n.C == Me) deals.Add(new Deal { From = n.Author, To = n.C, Give = n.A, Get = n.B, Seq = n.Seq });
        }
        void Question(OpenGame w, Dictionary<long, Note> asked) { if (w.Other < 0) return; foreach (Note n in asked.Values) if (n.Game.Code == w.Key.Code) { if (n.Author == w.Other) { w.Asked = Ask3.Him; w.Seq = n.Seq; } else if (n.Author == Me && w.Asked != Ask3.Him) { w.Asked = Ask3.Me; w.Seq = n.Seq; } } }
        /// <summary>Is this member one of the two managers of a game?</summary>
        bool Plays(GameKey k, int member) { int c = ClubOf(member); if (c < 0) return false; if (k.Kind == 0) return k.Index < al.DayOf.Length && (al.Away[k.Index] == c || al.Home[k.Index] == c); if (post != null) foreach (Round r in post.Rounds) if (r.Id == k.Series) return r.Has(c); return false; }

        // ------------------------------------------------------------------ games
        public GameKey KeyOf(Matchup m) { if (m.Code >= 0) return GameKey.Of(m.Code); return m.SchedIndex >= 0 ? GameKey.Regular(m.SchedIndex) : GameKey.Post(Math.Max(0, Array.IndexOf(GameKey.SeriesName, m.Series.Name)), Number(m)); }
        /// <summary>Which game of its series: told by its day, since the series may have gone on meanwhile.</summary>
        static int Number(Matchup m) { for (int i = 0; i < 2 * m.Series.Need - 1; i++) if (m.Series.DayOfGame(i) == m.Day) return i; return m.Series.Games.Count; }
        /// <summary>A game as the pages want it. Day is my day when I play it now, and its own day when it lies ahead.</summary>
        public Matchup Of(GameKey k)
        {
            Matchup m; if (k.Kind == 0) { m = View.FromSched(k.Index); m.Day = Math.Max(m.Day, View.Today); m.Code = k.Code; return m; }
            foreach (Series q in View.Post) if (q.Name == GameKey.SeriesName[k.Series]) { m = new Matchup(); m.Series = q; m.Home = q.HomeOfGame(k.Number); m.Away = m.Home == q.High ? q.Low : q.High; m.Day = q.DayOfGame(k.Number); m.DH = View.Lg.Teams[m.Home].League == "AL"; m.Code = k.Code; return m; } return null;
        }
        bool Finished(GameKey k) { if (k.Kind == 0) return k.Index < facts.Best.Length && facts.Over(k.Index) || post != null; if (post != null) foreach (Round r in post.Rounds) if (r.Id == k.Series) return k.Number < r.S.Games.Count || r.S.Done; return false; }
        /// <summary>The box score that counts for a game, null: none yet. How: the way it came about (see Report), -1: not known, or the computer's own.</summary>
        public int How(GameKey k) { return k.Kind == 0 && facts != null && k.Index < facts.Best.Length && facts.Best[k.Index] != null ? facts.Best[k.Index].How : -1; }
        public BoxScore Score(GameKey k) { if (k.Kind == 0) return weeks != null ? facts.Shown(k.Index, ghost) : facts.Box(k.Index); if (post != null) foreach (Round r in post.Rounds) if (r.Id == k.Series && k.Number < r.S.Games.Count) return r.S.Games[k.Number]; return null; }

        /// <summary>My games of today that have neither a result nor been put aside, in order. Week by week: when there are none left this week, the ones I had left for later; empty: my week is done.</summary>
        public List<GameKey> MyGamesToday()
        {
            List<GameKey> l = new List<GameKey>(); if (View == null || MyClub < 0) return l;
            if (post != null) { Round r = Certain ? post.Now(MyClub) : null; if (r != null) l.Add(GameKey.Post(r.Id, r.S.Games.Count)); return l; }
            if (weeks != null) { l = MyWeek(); if (l.Count > 0 && !facts.Passed(Mein, l[0].Index)) l.RemoveAll(delegate(GameKey k) { return al.DayOf[k.Index] != al.DayOf[l[0].Index] || facts.Passed(Mein, k.Index); }); return l; }
            if (View.Today <= al.Last) foreach (int g in al.On[View.Today]) if ((al.Away[g] == MyClub || al.Home[g] == MyClub) && facts.Best[g] == null && !facts.Passed(Mein, g)) l.Add(GameKey.Regular(g)); return l;
        }
        internal List<Matchup> Today() { List<Matchup> l = new List<Matchup>(); foreach (GameKey k in MyGamesToday()) { Matchup m = Of(k); if (m != null) l.Add(m); } return l; }

        /// <summary>The other manager of one of my games, -1: the computer.</summary>
        public int Other(Matchup m)
        {
            int club = MyClub; if (m == null || club < 0 || m.Away != club && m.Home != club) return -1; int o = m.Away == club ? m.Home : m.Away; if (post != null) return post.Manager(o); if (m.SchedIndex < 0) return -1; Claim c = facts.Owner(o, m.SchedIndex); return c == null ? -1 : c.Member;
        }
        /// <summary>Is it a game of my club against the computer?</summary>
        public bool Mine(Matchup m) { return m != null && MyClub >= 0 && (m.Away == MyClub || m.Home == MyClub) && Other(m) < 0; }

        /// <summary>One of my games is over. how: 0 played against the computer, 1 simulated, 2 played live (both managers report it), 3 simulated by agreement, 4 simulated by the rule. It is written down whatever has come in meanwhile.</summary>
        public void Report(Matchup m, BoxScore b, int how) { Keep(m, b, how); Derive(); }
        void Keep(Matchup m, BoxScore b, int how) { if (Me < 0 || View == null) return; int o = Other(m); Manager his = o < 0 ? null : Find(o); Write(Note.Result(KeyOf(m), how, View.Today, his == null ? View.Today : his.Day, b)); b.Day = m.SchedIndex >= 0 && m.Series == null ? View.DayOf[m.SchedIndex] : m.Day; }       // the day is for the page that shows this box score now

        /// <summary>Season.Apply on View: a game against the computer has been played.</summary>
        internal void Played(Matchup m, BoxScore b)
        {
#if TEST
            if (!Mine(m)) throw new InvalidOperationException("A game that is not mine alone needs Report.");
#endif
            Report(m, b, 0);
        }

        /// <summary>Puts a game against another manager aside; my calendar goes on. Only where the rules allow it.</summary>
        public void PutAside(Matchup m) { if (m == null || post != null || m.SchedIndex < 0 || Between != 0 || Other(m) < 0 || facts.Over(m.SchedIndex) || weeks != null && !facts.InWeek(m.SchedIndex) || facts.Passed(Mein, m.SchedIndex)) return; Write(Note.Pass(m.SchedIndex)); Derive(); }

        /// <summary>Simulates one of my games: against the computer, or against another manager where the rule says so. Null when that is not allowed; the box score that counts when it already had one.</summary>
        public BoxScore SimulateMine(Matchup m)
        {
            if (m == null || MyClub < 0) return null; if (Dirty) Derive(); GameKey k = KeyOf(m); if (Finished(k)) return Score(k); m = Of(k); if (m == null || MyClub < 0 || m.Away != MyClub && m.Home != MyClub || Ahead_(k)) return null; int o = Other(m); if (o >= 0 && Between != 2) return null;
            BoxScore b = Sim(m); Report(m, b, o < 0 ? 1 : 4); return Score(k) ?? b;
        }
        /// <summary>A game that two managers have begun live and put away, up to a pitch: the simulator goes on from there instead of playing a new one. null: there is none on this PC.</summary>
        public Func<Matchup, CartGame> Begun;
        BoxScore Sim(Matchup m)
        {
            CartGame g = Begun == null ? null : Begun(m); View.Rng = new Dice(seed, KeyOf(m).Code, 2); Announce(m); if (g == null) return SimGame.Play(View, m); if (!g.Finished) SimGame.Resume(View, m, g.Box, g.ToHandoff()); return g.Box;
        }
        /// <summary>Week by week nobody plays anywhere but in the league's week.</summary>
        bool Ahead_(GameKey k) { return Weekly && k.Kind == 0 && !facts.InWeek(k.Index); }


        /// <summary>Set-up for a game on the cartridge: both clubs as their managers want them, the computer's with the starter of the ghost season.</summary>
        public CartSetup Dress(Matchup m) { View.Rng = new Dice(seed, KeyOf(m).Code, 3); Announce(m); return View.Clothe(m); }

        /// <summary>How far ahead of the last manager I am, and who that is; 0 when nobody is behind.</summary>
        int Lead(out Manager last) { last = null; if (View == null) return 0; foreach (Manager m in managers) if (m.Member != Me && m.Club >= 0 && m.Left > 0 && m.Day <= al.Last && (last == null || m.Day < last.Day)) last = m; return last == null ? 0 : Math.Max(0, View.Today - last.Day); }

        /// <summary>The rule DAYS APART holds my calendar: nothing of today may be played against the computer, simulated or put aside. "": it does not. Week by week there is no such rule.</summary>
        public string TooFar { get { Manager last; return View == null || MyClub < 0 || post != null || weeks != null || rules.Apart <= 0 || View.Today > al.Last || Lead(out last) < rules.Apart ? "" : last.Name + " IS " + (View.Today - last.Day) + " DAYS BEHIND. THE RULES ALLOW " + rules.Apart + "."; } }
        /// <summary>Why SimDay cannot go on, for the player; "" when it can.</summary>
        public string Blocked
        {
            get
            {
                if (View == null || MyClub < 0) return "YOU HAVE NO CLUB"; if (View.SeasonOver) return "THE SEASON IS OVER"; List<Matchup> l = Today();
                if (Weekly) { int pc, men; bool may = CanAdvance(out pc, out men); return pc > 0 ? "" : !may ? Waiting : men > 0 ? "ONLY GAMES AGAINST OTHER MANAGERS ARE LEFT THIS WEEK" : "YOUR WEEK IS DONE: ADVANCE"; }
                if (l.Count == 0) { if (Loose() != null) return ""; string w = Waiting; return w != "" ? w : "NOTHING LEFT TO PLAY"; }
                string far = TooFar; if (far != "") return far;
                int o = Other(l[0]); if (o >= 0 && (Between == 1 || post != null && Between == 0)) return "TODAY'S GAME AGAINST " + NameOf(o) + " IS PLAYED LIVE OR BY AGREEMENT"; return "";
            }
        }

        /// <summary>A game I had put aside and may simulate alone now: the other manager has left, or the rule has changed and my season is over.</summary>
        OpenGame Loose() { foreach (OpenGame w in waiting) if (post == null && weeks == null && w.Mine && (w.Other < 0 || rules.Games == 2 && View.Today > al.Last)) return w; return null; }

        /// <summary>One step of SIM AHEAD: all my games of today by the rules, and one that has been waiting for nobody. The lines say what happened, such as MAY 14  W 5-3 VS NYA; none: see Blocked. Week by week it never goes beyond the week the player has in front of him.</summary>
        public List<string> SimDay()
        {
            List<string> r = new List<string>(); int now = Week; if (Dirty) Derive(); if (weeks != null && Week != now || Blocked != "") return r; OpenGame w = Loose(); if (w != null) { BoxScore b = SimulateMine(w.Matchup); if (b != null) r.Add(Day(b.Day) + " " + Line(b) + "  MADE UP"); }
            int day = View.Today; string date = Day(day) + " "; for (int i = 0; i < 4 && MyClub >= 0 && View.Today == day && Week == now; i++)
            {
                List<Matchup> l = Today(); if (l.Count == 0) break; Matchup m = l[0]; int o = Other(m); if (o >= 0 && Between != 2) { if (Between == 1 || post != null || facts.Passed(Mein, m.SchedIndex)) break; string opp = View.Lg.Teams[m.Away == MyClub ? m.Home : m.Away].Abbr; PutAside(m); r.Add(date + "PUT ASIDE: " + (m.Home == MyClub ? "VS " : "AT ") + opp + " (" + NameOf(o) + ")"); continue; }
                BoxScore b = SimulateMine(m); if (b == null) break; r.Add(date + Line(b)); if (post != null) break;
            }
            return r;
        }
        string Day(int d) { return View.DateOf(d).ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant().PadRight(7); }
        string Line(BoxScore b) { int me = b.Home == MyClub ? 1 : 0; return (b.WinnerSide == me ? "W " : "L ") + b.Runs[me] + "-" + b.Runs[1 - me] + (me == 1 ? " VS " : " AT ") + View.Lg.Teams[b.TeamOf(1 - me)].Abbr; }

        /// <summary>The game that is next between me and another manager, also one ahead of our calendars; null: none.</summary>
        public Matchup NextLive(int other)
        {
            if (View == null || MyClub < 0 || other == Me) return null; if (post != null) { foreach (Matchup m in Today()) if (Other(m) == other) return m; return null; }
            foreach (int g in al.Of[MyClub]) if (facts.Best[g] == null && al.DayOf[g] >= Mein.From && (weeks == null || facts.InWeek(g))) { Claim c = facts.Owner(al.Away[g] == MyClub ? al.Home[g] : al.Away[g], g); if (c != null && c.Member == other) return Of(GameKey.Regular(g)); } return null;
        }

        /// <summary>Asks the other manager to let the computer play a game of ours. When he has already asked the same, that is my yes.</summary>
        public bool AskSim(Matchup m)
        {
            if (m == null || Other(m) < 0) return false; if (Dirty) Derive(); GameKey k = KeyOf(m); if (Other(m) < 0 || Finished(k) || Ahead_(k)) return false; foreach (OpenGame w in waiting) if (w.Key.Code == k.Code) { if (w.Asked == Ask3.Me) return true; if (w.Asked == Ask3.Him) return AnswerSim(w, true); }
            Write(Note.AskSim(k)); Derive(); return true;
        }
        /// <summary>yes: this PC simulates the game at once and reports it. no: his question, or my own, is taken off the list.</summary>
        public bool AnswerSim(OpenGame g, bool yes)
        {
            if (g == null || g.Asked == Ask3.No) return false; if (Dirty) Derive(); OpenGame w = null; foreach (OpenGame x in waiting) if (x.Key.Code == g.Key.Code && x.Asked == g.Asked) w = x; if (w == null || yes && w.Asked != Ask3.Him) return false;
            Note no = Note_(w); if (no == null) return false; if (!yes) { Write(Note.SimOk(no.Author, no.Seq, false)); Derive(); return true; }
            BoxScore b = Sim(w.Matchup); Action tell = Wrote; Wrote = null; try { Write(Note.SimOk(no.Author, no.Seq, true)); } finally { Wrote = tell; } Report(w.Matchup, b, 3); return true;      // both entries together, so that no file has only one of them
        }
        Note Note_(OpenGame w) { int a = w.Asked == Ask3.Him ? w.Other : Me; return a >= 0 && w.Seq < book.Count(a) ? book.Log[a][w.Seq] : null; }

        // ------------------------------------------------------------------ clubs
        /// <summary>The first day nobody has reached yet; more than the last day of the season: only opening day is left to begin with. Week by week: the first day of the league's week, where everybody begins.</summary>
        public int FreeFromDay { get { int d = 0; if (weeks != null) return Week * 7; if (facts != null) foreach (Claim c in facts.Boss) if (c != null) d = Math.Max(d, facts.Day(c)); return d == 0 ? 0 : d + 1; } }
        public List<int> FreeClubs() { List<int> l = new List<int>(); if (facts != null && post == null) for (int i = 0; i < 26; i++) if (facts.Boss[i] == null) l.Add(i); return l; }
        public bool Hire(int club, bool fromOpeningDay, out string why)
        {
            why = ""; if (Dirty) Derive(); if (!Known || Me < 0 || room != null) why = "THE LEAGUE HAS NOT ARRIVED YET"; else if (!connected && (Me != 0 || stored > 0)) why = "YOU ARE OFFLINE"; else if (post != null) why = "THE REGULAR SEASON IS OVER"; else if (MyClub >= 0) why = "YOU ALREADY HAVE A CLUB";
            else if (club < 0 || club > 25 || facts.Boss[club] != null) why = "SOMEBODY ELSE HAS THIS CLUB"; else if (!fromOpeningDay && FreeFromDay > al.Last) why = "THE SEASON IS ALREADY PLAYED: BEGIN ON OPENING DAY"; if (why != "") return false;
            if (weeks != null) shown = Week - 1; Write(Note.Hire(club, fromOpeningDay && weeks == null ? 0 : FreeFromDay, book.Counts())); Derive(); if (MyClub == club) return true; why = "SOMEBODY ELSE HAS THIS CLUB"; return false;
        }
        /// <summary>My club goes back to the computer. What I have played stays.</summary>
        public void Leave() { if (Me < 0 || MyClub < 0) return; Write(Note.Leave(Week, Bosses & ~(1u << Me), book.Counts())); Derive(); }
        /// <summary>My vote that somebody who will not come back loses his club to the computer; enough by itself when I am the creator or he has not been seen for a week (see FireOk). True: he is gone now; false: not possible, or it takes more votes.</summary>
        public bool Fire(int member) { if (Dirty) Derive(); int a, b; if (!FireOk(member, out a, out b)) return false; Write(Note.Fire(member, Week, Away(member), Bosses, book.Counts())); Derive(); return ClubOf(member) < 0; }
        /// <summary>For the creator: new rules, valid at once for everybody.</summary>
        public bool SetRules(Rules r) { if (Me != 0 || r == null || !Known) return false; r = r.Clone(); r.Pace = rules.Pace; if (!r.Same(rules)) { Write(Note.NewRules(r)); Derive(); } return true; }

        /// <summary>After the pages for lineups and pitchers: writes the orders down if they have changed.</summary>
        public void NotePlan()
        {
            if (View == null || noted == null || MyClub < 0 || Me < 0 || Equal(noted, View.Plan[MyClub])) return; noted = View.Plan[MyClub].Clone(); Write(Note.Orders(noted)); dirty = true;
        }
        static bool Equal(ClubPlan a, ClubPlan b)
        {
            for (int i = 0; i < 4; i++) for (int k = 0; k < 9; k++) if (a.Lineups[i].Who[k] != b.Lineups[i].Who[k] || a.Lineups[i].At[k] != b.Lineups[i].At[k]) return false;
            for (int i = 0; i < 5; i++) if (a.Rotation[i] != b.Rotation[i]) return false; for (int i = 0; i < 6; i++) if (a.Bullpen[i] != b.Bullpen[i]) return false; return a.NextTurn == b.NextTurn;
        }

        // ------------------------------------------------------------------ trades
        bool Market(out string why)
        {
            why = ""; if (View == null || MyClub < 0) why = "YOU HAVE NO CLUB"; else if (!connected) why = "TRADES NEED A CONNECTION"; else if (post != null || View.Today > al.Last) why = "YOUR REGULAR SEASON IS OVER"; return why == "";
        }
        bool Pair(int give, int get, out string why)
        {
            why = ""; if (give < 0 || get < 0 || give >= al.Players || get >= al.Players || facts.Where[give] != MyClub || facts.Where[get] == MyClub) why = "THAT MAN IS NOT THERE ANY MORE"; else if (al.Arm[give] != al.Arm[get]) why = "TRADE A PITCHER FOR A PITCHER, OR A HITTER FOR A HITTER"; return why == "";
        }
        /// <summary>Would a computer club accept this trade?</summary>
        public bool TradeOk(int give, int get, out string why)
        {
            if (!Market(out why) || !Pair(give, get, out why)) return false; if (facts.Boss[facts.Where[get]] != null) { why = NameOf(facts.Boss[facts.Where[get]].Member) + " MANAGES THAT CLUB: MAKE HIM AN OFFER"; return false; }
            if (!View.WouldAccept(View.P(give), View.P(get))) { why = View.Lg.Teams[facts.Where[get]].Nick.ToUpperInvariant() + " SAY NO: THEY WANT MORE FOR " + View.P(get).Last.ToUpperInvariant(); return false; } return true;
        }
        /// <summary>A trade with a computer club. Nothing happens when TradeOk says no.</summary>
        public void Trade(int give, int get) { string why; if (Dirty) Derive(); if (!TradeOk(give, get, out why)) return; NotePlan(); Write(Note.Trade(give, get, Ahead)); Derive(); }
        /// <summary>The computer's clubs feel a trade from the first day nobody has reached; week by week from the next week on.</summary>
        int Ahead { get { return Math.Min(al.Last + 1, weeks != null ? Week * 7 + 7 : Math.Max(1, FreeFromDay)); } }
        /// <summary>Offers a man to another manager for one of his. False: not possible (see OfferOk).</summary>
        public bool Offer(int member, int give, int get) { string why; if (Dirty) Derive(); if (!OfferOk(member, give, get, out why)) return false; foreach (Deal d in deals) if (d.From == Me && d.To == member && d.Give == give && d.Get == get) return true; Write(Note.Offer(member, give, get)); Derive(); return true; }
        public bool OfferOk(int member, int give, int get, out string why)
        {
            if (!Market(out why) || !Pair(give, get, out why)) return false; Manager m = Find(member); if (m == null || m.Club < 0 || member == Me || facts.Where[get] != m.Club) { why = "THAT MAN IS NOT THERE ANY MORE"; return false; } if (m.Day > al.Last) { why = m.Name + " HAS FINISHED HIS REGULAR SEASON"; return false; } return true;
        }
        /// <summary>yes: the two men change clubs. no: refused, or taken back when it is my own offer.</summary>
        public void Answer(Deal d, bool yes)
        {
            if (d == null) return; if (Dirty) Derive(); Deal x = null; foreach (Deal o in deals) if (o.From == d.From && o.Seq == d.Seq) x = o; string why; if (x == null || yes && (x.From == Me || !OfferOk(x.From, x.Get, x.Give, out why))) return; NotePlan(); Write(Note.Answer(x.From, x.Seq, yes, Ahead)); Derive();
        }

        // ------------------------------------------------------------------ the end of the season
        /// <summary>For whom my season has to wait now that I have nothing to play; "" when it does not.</summary>
        public string Waiting
        {
            get
            {
                if (View == null || MyClub < 0 || View.SeasonOver) return ""; if (Weekly) return Expecting; if (Today().Count > 0) return "";
                if (post != null)
                {
                    if (!Certain) return "CONNECT ONCE TO START THE POSTSEASON"; foreach (Round r in post.Rounds) if (!r.Settled) { int a = post.Manager(r.S.High), b = post.Manager(r.S.Low), w = a == Me || a < 0 ? b : a; if (w >= 0 && w != Me) return "WAITING FOR " + NameOf(w) + (r.S.Done ? " TO CONNECT" : " (" + r.S.Name + ")"); } return "";
                }
                Manager far = null; int more = 0; foreach (Manager m in managers) if (m.Member != Me && m.Club >= 0 && m.Left > 0) { more++; if (far == null || m.Left > far.Left) far = m; } int mine = facts.Left(Mein, int.MaxValue);
                if (mine > 0) { OpenGame w = null; foreach (OpenGame o in waiting) if (o.Mine) { w = o; break; } return mine + (mine == 1 ? " GAME IS" : " GAMES ARE") + " STILL TO BE MADE UP" + (w != null && w.Other >= 0 ? ", NEXT ONE WITH " + NameOf(w.Other) : ""); }
                if (far != null) return "WAITING FOR " + far.Name + " (" + far.Left + (far.Left == 1 ? " GAME LEFT)" : " GAMES LEFT)") + (more > 1 ? " AND " + (more - 1) + " MORE" : "");
                if (!connected) return "CONNECT ONCE TO START THE POSTSEASON"; foreach (Manager m in managers) if (m.Member != Me && m.Club >= 0 && !Signed(m.Member)) return "WAITING FOR " + m.Name + " TO CONNECT"; return "CLOSING THE REGULAR SEASON";
            }
        }

        /// <summary>I have advanced: for whom the week still waits.</summary>
        string Expecting
        {
            get
            {
                if (!facts.Ready(Me)) return ""; Manager far = null; int more = 0; foreach (Manager m in managers) if (m.Member != Me && !m.Ready && !m.Passed) { more++; if (far == null || m.WeekLeft > far.WeekLeft) far = m; }
                if (far == null) { foreach (Manager m in managers) if (m.Member != Me && !m.Passed && Stale(m.Member)) return "WAITING FOR " + m.Name + " TO CONNECT"; return connected ? "ONE MOMENT: THE WEEK IS BEING CLOSED" : "CONNECT TO CLOSE THE WEEK"; } return "WAITING FOR " + far.Name + (far.WeekLeft == 0 ? " TO ADVANCE" : far.WeekLeft == 1 ? " (1 GAME LEFT)" : " (" + far.WeekLeft + " GAMES LEFT)") + (more > 1 ? " AND " + (more - 1) + " MORE" : "");
            }
        }

        bool Signed(int member) { bool r = false; foreach (Note n in book.Log[member]) if (n.Type == Kind.Done && n.A == 0) r = n.U == facts.Mask; return r; }
        /// <summary>Signs what has ended for me: the regular season once every managed club is through, a series of two managers once it is decided. True: something was written.</summary>
        bool Sign()
        {
            sign = false; if (facts == null || Me < 0 || room != null || ClubOf(Me) < 0) return false; if (Again()) return true;
            if (post != null) { foreach (Round r in post.Rounds) if (post.WantsSign(r, Me)) { Write(Note.Done(1 + r.Id, 1u << r.Boss[0] | 1u << r.Boss[1], book.Counts())); return true; } return false; }
            if (weeks != null)
            {   // I have advanced, but one of those I knew then has no club now, or another one: say it again with today's managers, so that nobody waits for him
                if (!Stale(Me)) return false; Write(Note.Week(Week, facts.Mask, book.Counts())); return true;
            }
            if (!facts.Complete) return false; Note last = null; foreach (Note n in book.Log[Me]) if (n.Type == Kind.Done && n.A == 0 && n.U == facts.Mask) last = n; bool old = last == null; if (!old) foreach (Note b in facts.Best) if (b != null && b.Seq >= (b.Author == Me ? last.Seq : last.Seen[b.Author])) old = true; if (!old) return false;
            sign = true; if (!connected || Environment.TickCount - wake < Settle) return false; sign = false; Write(Note.Done(0, facts.Mask, book.Counts())); return true;
        }

        // ------------------------------------------------------------------ the logs
        bool Write(byte[] entry)
        {
            Note n = book.Write(Me, entry);
#if TEST
            if (n == null) throw new InvalidOperationException("An entry did not fit: " + entry.Length);
#endif
            if (n == null) return false; dirty = true; if (Wrote != null) Wrote(); return true;
        }

        public int Count(int author) { return author == Me && room != null ? room.Count : book.Count(author); }
        public byte[] Get(int author, int seq) { return author == Me && room != null ? room[seq] : book.Log[author][seq].Raw; }

        public void Take(int author, int first, List<byte[]> entries)
        {
            if (author < 0 || author >= Book.Seats || first < 0 || entries == null) return;
            if (author == Me && room != null) { for (int i = 0; i < entries.Count; i++) if (first + i == room.Count && entries[i] != null && entries[i].Length <= Book.MaxEntry) room.Add(entries[i]); if (room.Count >= goal) Join(); return; }
            int have = book.Count(author); if (first > have) return; int at = first; List<Note> l = book.Log[author];
            while (at < have && at - first < entries.Count && Same(l[at].Raw, entries[at - first])) at++; if (at - first >= entries.Count) return;
            if (at < have)
            {   // the room is right. My own entries from here on go behind its version, another member's are simply replaced
                List<byte[]> now = new List<byte[]>(); for (int i = 0; i < at; i++) now.Add(l[i].Raw); for (int i = at - first; i < entries.Count; i++) if (entries[i] != null && entries[i].Length <= Book.MaxEntry) now.Add(entries[i]); else break;
                if (author == Me) { room = now; goal = Math.Max(first + entries.Count, 0); if (room.Count >= goal) Join(); return; } book.Replace(author, now); tried.Clear();
            }
            else for (int i = at - first; i < entries.Count; i++) if (book.Add(author, entries[i]) == null) break;
            dirty = true; wake = Environment.TickCount;
        }
        static bool Same(byte[] a, byte[] b) { if (b == null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

        /// <summary>The men votes of mine were about that never reached the room, one bit each. The pages say so and set it back.</summary>
        public uint Lost;
        /// <summary>
        /// The first count after a new connection also tells what never arrived. A vote among it was written on a line that was dead already: the others have gone on without it, and a week or a season they have closed since must not close
        /// in another way now. It is taken out, and the player can say it again. Everything else of mine goes in as it would have after a week offline.
        /// What the room has once confirmed (sure) stays, also when it has fewer entries now, because its file was damaged: the others have it all, and it is simply sent again.
        /// </summary>
        public void Stored(int count)
        {
            bool first = fresh; fresh = false; if (Me < 0) return; if (room != null) { goal = Math.Max(goal, count); if (room.Count >= goal) Join(); return; }
            if (count > book.Count(Me)) { room = Raw(Me); goal = count; return; }      // the room knows more of me than this PC: a restored file. The rest follows through Take
            bool wait = post != null && !Certain; sure = Math.Max(sure, count); if (first) for (int i = sure; i < book.Count(Me); i++) if (Vote(book.Log[Me][i])) { room = Raw(Me).GetRange(0, sure); goal = sure; Join(); stored = Math.Max(0, count); return; }
            stored = count; if (Unsent == 0) Synced = DateTime.UtcNow; if (wait && Certain) dirty = true;
        }
        static bool Vote(Note n) { return n.Type == Kind.Without || n.Type == Kind.Fire; }
        public void Forked(int count) { if (Me < 0) return; room = new List<byte[]>(); goal = Math.Max(0, count); if (goal == 0) Join(); }
        public void Welcome(int me, List<Member> members)
        {
            if (me < 0 || me >= Book.Seats) return; if (Me >= 0 && Me != me) { stored = sure = 0; room = null; noted = null; } if (Me != me) dirty = true; Me = me; Connected = true; if (members != null) foreach (Member m in members) if (m.Id >= 0 && m.Id < names.Length && m.Name != null && names[m.Id] != m.Name) { names[m.Id] = m.Name; dirty = true; }
        }
        List<byte[]> Raw(int author) { List<byte[]> l = new List<byte[]>(); foreach (Note n in book.Log[author]) l.Add(n.Raw); return l; }

        static string Body(byte[] raw) { return raw == null || raw.Length < Note.Head ? "" : raw[0] + Convert.ToBase64String(raw, Note.Head, raw.Length - Note.Head); }
        /// <summary>My log in the room is complete here. What this PC had written and the room does not have goes behind it, as far as it still means something. No finished game is dropped unless I have another result of the same game.</summary>
        void Join()
        {
            List<byte[]> old = Raw(Me), now = room; room = null; int same = 0; while (same < old.Count && same < now.Count && Same(old[same], now[same])) same++; List<Note> mine = new List<Note>(book.Log[Me]); HashSet<string> twice = new HashSet<string>(); for (int i = same; i < now.Count; i++) twice.Add(Body(now[i])); book.Replace(Me, now); tried.Clear(); stored = sure = Math.Min(goal, book.Count(Me)); dirty = true; wake = Environment.TickCount; if (same >= old.Count) return;
            Dictionary<int, int> had = new Dictionary<int, int>(); bool club = false; int which = -1; foreach (Note n in book.Log[Me]) { if (n.Type == Kind.Result) had[n.Game.Code] = had.ContainsKey(n.Game.Code) ? Math.Max(had[n.Game.Code], n.How == 2 ? 2 : 1) : n.How == 2 ? 2 : 1; else if (n.Type == Kind.Pass && !had.ContainsKey(n.A)) had[n.A] = 0; else if (n.Type == Kind.Hire) { club = true; which = n.A; } else if (n.Type == Kind.Leave) club = false; }
            Note plan = null; for (int i = same; i < mine.Count; i++) if (mine[i].Type == Kind.Plan) plan = mine[i]; bool wrote = false; uint back = 0;      // back: whom I had let go without anybody hearing of it
            for (int i = same; i < mine.Count; i++)
            {
                Note n = mine[i]; int h; bool add; byte[] raw = n.Raw; if (Vote(n) && !twice.Contains(Body(n.Raw))) { Lost |= 1u << n.A; if (n.Type == Kind.Fire) back |= 1u << n.A; } switch (n.Type)
                {
                    case Kind.Result: add = !had.TryGetValue(n.Game.Code, out h) || h < (n.How == 2 ? 2 : 1); if (add) had[n.Game.Code] = n.How == 2 ? 2 : 1; break;
                    case Kind.Pass: add = !had.ContainsKey(n.A); if (add) had[n.A] = 0; break;
                    case Kind.Plan: add = n == plan; break; case Kind.Hire: add = !club || which != n.A; club = true; which = n.A; break; case Kind.Leave: add = club; club = false; break;
                    case Kind.Create: case Kind.Broken: case Kind.Done: case Kind.Without: case Kind.Fire: add = false; break; default: add = !twice.Contains(Body(n.Raw)); break;
                }
                if ((n.U | back) != n.U) if (n.Type == Kind.Week) raw = Note.Week(n.B, n.U | back, n.Seen); else if (n.Type == Kind.Leave) raw = Note.Leave(n.B, n.U | back, n.Seen);       // he is a manager still: I have not advanced over his head
                if (add) { book.Write(Me, raw); wrote = true; }
            }
            if (wrote && Wrote != null) Wrote();
        }

        // ------------------------------------------------------------------ the file
        static readonly byte[] Seal = { (byte)'R', (byte)'B', (byte)'L', (byte)'1' }; const int Version = 3;
        static byte[] Sum(byte[] d, int n) { ulong h = 14695981039346656037; for (int i = 0; i < n; i++) h = (h ^ d[i]) * 1099511628211; return BitConverter.GetBytes(h); }
        static void Blob(BinaryWriter w, byte[] b) { w.Write(b == null ? -1 : b.Length); if (b != null) w.Write(b); }
        static byte[] Blob(BinaryReader r) { int n = r.ReadInt32(); if (n < 0) return null; if (n > r.BaseStream.Length - r.BaseStream.Position) throw new InvalidDataException("This league file is damaged."); return r.ReadBytes(n); }

        /// <summary>Everything, at once or not at all: a new file is written beside the old one and takes its place. The one before stays as .bak.</summary>
        public void Save(string path)
        {
            if (path == null) return; if (!busy) NotePlanQuietly(); MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); w.Write(Version);
            LeagueCard c = Card(); w.Write(c.Known); w.Write(c.Code); w.Write(c.Address); w.Write(c.Name); w.Write(c.MyName); w.Write(c.Others); w.Write(c.Year); w.Write(c.Club); w.Write(c.Day.Ticks); w.Write(c.Synced.Ticks); w.Write(c.Unsent);
            Blob(w, Secret); w.Write(Me); w.Write(sure); w.Write(View == null ? -1 : starter >= 0 ? starter : View.TodaysStarter); w.Write(View == null ? -1 : starter >= 0 ? starterDay : View.Today); foreach (string s in names) w.Write(s);
            Blob(w, Suspended); Blob(w, SuspendedSetup); w.Write(LiveKey.Code); w.Write(LiveFrame); w.Write(LiveOther); w.Write(shown);
            foreach (List<Note> l in book.Log) { w.Write(l.Count); foreach (Note n in l) { w.Write((ushort)n.Raw.Length); w.Write(n.Raw); } }
            w.Flush(); byte[] data = m.ToArray(); string tmp = path + ".tmp"; using (FileStream o = File.Create(tmp)) { o.Write(data, 0, data.Length); o.Write(Seal, 0, 4); o.Write(Sum(data, data.Length), 0, 8); o.Flush(true); }
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak"); else File.Move(tmp, path); FileName = path; if (View != null) { View.FileName = path; View.Stamp = File.GetLastWriteTimeUtc(path); }
        }
        void NotePlanQuietly() { Action tell = Wrote; Wrote = null; try { NotePlan(); } finally { Wrote = tell; } }
        LeagueCard Card()
        {
            LeagueCard c = new LeagueCard(); c.Known = Known; c.Code = Code ?? ""; c.Address = Address ?? ""; c.Name = name; c.MyName = MyName ?? ""; c.Year = Year; c.Club = MyClub; c.Day = View == null ? DateTime.MinValue : View.TodayDate; c.Synced = Synced; c.Unsent = Unsent; StringBuilder o = new StringBuilder(); for (int i = 0; i < names.Length; i++) if (i != Me && names[i] != "") o.Append(o.Length > 0 ? ", " : "").Append(names[i]); c.Others = o.ToString(); return c;
        }
        static BinaryReader Reader(string path)
        {
            byte[] d = File.ReadAllBytes(path); int n = d.Length - 12; if (n < 4) throw new InvalidDataException("This is not a league file."); for (int i = 0; i < 4; i++) if (d[n + i] != Seal[i]) throw new InvalidDataException("This is not a league file."); byte[] s = Sum(d, n); for (int i = 0; i < 8; i++) if (s[i] != d[n + 4 + i]) throw new InvalidDataException("This league file is damaged.");
            BinaryReader r = new BinaryReader(new MemoryStream(d, 0, n)); if (r.ReadInt32() != Version) throw new InvalidDataException("This league was saved by a different version."); return r;
        }
        static LeagueCard Card(BinaryReader r, string path) { LeagueCard c = new LeagueCard(); c.Path = path; c.Known = r.ReadBoolean(); c.Code = r.ReadString(); c.Address = r.ReadString(); c.Name = r.ReadString(); c.MyName = r.ReadString(); c.Others = r.ReadString(); c.Year = r.ReadInt32(); c.Club = r.ReadInt32(); c.Day = new DateTime(r.ReadInt64()); c.Synced = new DateTime(r.ReadInt64()); c.Unsent = r.ReadInt32(); return c; }
        /// <summary>Just enough for the list of leagues, null: the file cannot be read.</summary>
        public static LeagueCard Peek(string path) { try { using (BinaryReader r = Reader(path)) return Card(r, path); } catch (Exception) { return null; } }

        public static SharedLeague Load(string path, Func<int, League> open)
        {
            using (BinaryReader r = Reader(path))
            {
                LeagueCard c = Card(r, path); SharedLeague s = Join(c.Address, c.Code, null, c.MyName, open); s.FileName = path; s.Synced = c.Synced; s.Secret = Blob(r); s.Me = r.ReadInt32(); s.stored = s.sure = r.ReadInt32(); s.starter = r.ReadInt32(); s.starterDay = r.ReadInt32(); for (int i = 0; i < Book.Seats; i++) s.names[i] = r.ReadString();
                s.Suspended = Blob(r); s.SuspendedSetup = Blob(r); s.LiveKey = GameKey.Of(r.ReadInt32()); s.LiveFrame = r.ReadInt32(); s.LiveOther = r.ReadInt32(); s.shown = r.ReadInt32();
                for (int a = 0; a < Book.Seats; a++) { int n = r.ReadInt32(); while (n-- > 0) { byte[] e = r.ReadBytes(r.ReadUInt16()); if (s.book.Add(a, e) == null) throw new InvalidDataException("This league file is damaged."); } }
                s.Derive(); if (s.View != null) s.View.Stamp = File.GetLastWriteTimeUtc(path); return s;
            }
        }

        // ------------------------------------------------------------------ comparing PCs
        /// <summary>Check number of the ghost season and of everything that follows from the entries: two PCs with the same entries have the same one, whoever sits there.</summary>
        public ulong Finger()
        {
            ulong h = 14695981039346656037; if (facts == null) return h; for (int g = 0; g < facts.Best.Length; g++) { h = Mix(h, facts.Best[g] == null ? -1 : facts.Best[g].Author << 20 | facts.Best[g].Seq); h = Mix(h, Hash(ghost.Games[g])); h = Mix(h, facts.PlayedOn(g, 0) << 10 | facts.PlayedOn(g, 1)); }
            foreach (int t in facts.Where) h = Mix(h, t); foreach (Swap x in facts.Swaps) h = Mix(h, x.Give * 4000 + x.Get + x.Day * 8000000); foreach (Claim c in facts.Boss) h = Mix(h, c == null ? -1 : c.Member * 1000 + c.From); for (int i = 0; i < Book.Seats; i++) { h = Mix(h, ClubOf(i)); h = Mix(h, (int)(facts.Edge[i] * 1000)); }
            h = Mix(h, rules.Games | rules.Apart << 4 | rules.Skill << 12 | (rules.Mercy ? 1 << 16 : 0) | (rules.Live ? 1 << 17 : 0) | (rules.Smart ? 1 << 18 : 0)); if (weeks != null) { h = Mix(h, weeks.Closed + 1); foreach (int[] k in weeks.Know) foreach (int v in k) h = Mix(h, v); for (int i = 0; i < Book.Seats; i++) h = Mix(h, facts.Ready(i) ? 1 : 0); } if (post != null) foreach (Round r in post.Rounds) { h = Mix(h, r.Id << 16 | r.S.High << 8 | r.S.Low); h = Mix(h, r.Settled ? 1 : 0); h = Mix(h, r.S.StartDay); foreach (BoxScore b in r.S.Games) h = Mix(h, Hash(b)); } return h;
        }
        /// <summary>
        /// A check number of what this program makes of a year: a season from a fixed seed in which the computer has all clubs, with two trades and a postseason. A version that works out the computer's games differently has another one,
        /// even if nobody has thought of saying so. About a fifth of a second; lg belongs to it alone.
        /// </summary>
        public static uint Check(League lg)
        {
            Almanac al = Almanac.For(lg); Ghost g = new Ghost(lg, al, 19860407); List<Swap> l = new List<Swap>(); for (int k = 0; k < 2; k++) { int[] w = { -1, -1 }; for (int s = 0; s < 2; s++) foreach (int p in al.Men[4 + 15 * s]) if (w[s] < 0 && al.Arm[p] == (k == 1)) w[s] = p; l.Add(new Swap { Give = w[0], Get = w[1], A = 4, B = 19, Day = 50 + 40 * k }); }
            g.Run(l); ulong h = 14695981039346656037; foreach (BoxScore b in g.Games) h = Mix(h, Hash(b)); List<Note> none = new List<Note>(); Facts f = new Facts(al, lg, none, new int[Book.Seats]); f.Swaps.AddRange(l); foreach (Round r in new Playoff(f, none, g).Rounds) foreach (BoxScore b in r.S.Games) h = Mix(h, Hash(b)); return (uint)(h ^ h >> 32);
        }
        static ulong Mix(ulong h, int v) { return unchecked((h ^ (uint)v) * 1099511628211); }
        static ulong Mix(ulong h, ulong v) { return unchecked((h ^ v ^ v >> 32) * 1099511628211); }
        internal static ulong Hash(BoxScore b) { if (b == null) return 7; MemoryStream m = new MemoryStream(); b.Save(new BinaryWriter(m)); ulong h = 14695981039346656037; foreach (byte x in m.ToArray()) h = Mix(h, x); return h; }

        /// <summary>For tests: the league through another member's eyes, on this PC.</summary>
        internal Season Look(int member) { if (spare == null) spare = new Picture(open(al.Year), al); Fill(spare, member, false); return spare.S; }
        internal Facts TestFacts { get { return facts; } } internal Playoff TestPost { get { return post; } } internal Weeks TestWeeks { get { return weeks; } } internal bool TestCertain { get { return Certain; } } internal Ghost TestGhost { get { return ghost; } } internal Book TestBook { get { return book; } } internal Almanac TestAlmanac { get { return al; } }
    }
}

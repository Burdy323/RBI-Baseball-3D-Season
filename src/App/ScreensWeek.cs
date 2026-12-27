using System;
using System.Collections.Generic;
using System.Globalization;
using RbiSeason.Game;
using RbiSeason.Net;

namespace RbiSeason.App
{
    /// <summary>A league that goes on week by week: words, small pictures and the way ADVANCE goes, for all pages that need them.</summary>
    static class Wk
    {
        public static readonly string[] Dn = { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" };
        /// <summary>The league goes on week by week and its regular season is not over.</summary>
        public static bool On(Season s) { return s != null && s.Shared != null && s.Shared.Weekly; }
        /// <summary>The league was made week by week, whatever part of the season it is in.</summary>
        public static bool Kind(SharedLeague l) { return l != null && l.Known && l.Rules.Pace == Rules.Weekly; }
        /// <summary>The last week that is closed, -1: none.</summary>
        public static int Last(SharedLeague l) { return !Kind(l) ? -1 : l.Weekly ? l.Week - 1 : l.Weeks - 1; }
        public static string Many(int n) { return n + (n == 1 ? " GAME" : " GAMES"); }
        public static string Md(DateTime d) { return d.ToString("MMM d", CultureInfo.InvariantCulture).ToUpperInvariant(); }
        /// <summary>APR 13-19, APR 27-MAY 3</summary>
        public static string Span(SharedLeague l, int w) { DateTime a = l.Monday(w), b = a.AddDays(6); return Md(a) + "-" + (a.Month == b.Month ? b.Day.ToString() : Md(b)); }
        /// <summary>The line of the season page that advances.</summary>
        public static string Line(SharedLeague l) { return l.Week + 1 >= l.Weeks ? "END THE REGULAR SEASON" : "ADVANCE TO WEEK " + (l.Week + 2); }
        /// <summary>What comes when all have advanced.</summary>
        public static string Then(SharedLeague l) { return l.Week + 1 >= l.Weeks ? "THE POSTSEASON" : "WEEK " + (l.Week + 2); }
        /// <summary>The other managers, those we wait for first.</summary>
        public static List<Manager> Others(SharedLeague l) { List<Manager> r = new List<Manager>(); for (int k = 0; k < 3; k++) foreach (Manager m in l.Managers) if (m.Member != l.Me && (m.Ready ? 1 : m.Passed ? 2 : 0) == k) r.Add(m); return r; }
        /// <summary>For how many other managers the league waits: they have not advanced, and nobody goes on without them.</summary>
        public static int Missing(SharedLeague l) { int n = 0; foreach (Manager m in l.Managers) if (m.Member != l.Me && !m.Ready && !m.Passed) n++; return n; }
        /// <summary>READY, PASSED or 3 LEFT, with its colour.</summary>
        public static string State(Manager m, out uint ink) { ink = m.Ready ? Ink.Green : m.Passed ? Ink.Dim : Ink.Gold; return m.Ready ? "READY" : m.Passed ? "PASSED" : m.WeekLeft + " LEFT"; }
        /// <summary>My open games against other managers this week: BOB, or BOB (2), DAD (1). which: 0 all, 1 those who have advanced, 2 those who have not; n: how many games.</summary>
        public static string Against(App a, int which, out int n)
        {
            SharedLeague l = a.Net.League; List<string> r = new List<string>(); n = 0; foreach (Manager m in l.Managers) { int k = m.Member == l.Me || which == 1 && !m.Ready || which == 2 && m.Ready ? 0 : l.OpenWith(m.Member); if (k == 0) continue; n += k; r.Add(m.Name + " (" + k + ")"); } return r.Count == 1 ? r[0].Substring(0, r[0].LastIndexOf(" (")) : string.Join(", ", r.ToArray());
        }
        public static string Against(App a) { int n; return Against(a, 0, out n); }

        /// <summary>ADVANCE was chosen. A question only when something is open.</summary>
        public static void Advance(App a)
        {
            SharedLeague l = a.Net.League; int comp, men; if (l == null || !l.CanAdvance(out comp, out men)) { a.Snd.Bad(); return; } if (comp + men == 0) { Go(a); return; } string t = "Still open this week:"; int now, later; string ready = Against(a, 1, out now), wait = Against(a, 2, out later);
            if (comp > 0) t += "\n" + Many(comp).ToLowerInvariant() + " against the computer: simulated now."; if (now > 0) t += "\n" + Many(now).ToLowerInvariant() + " against " + ConnectScreen.Short(ready, 40) + ":\n  simulated now, because the other side has advanced already.";
            if (later > 0) t += "\n" + Many(later).ToLowerInvariant() + " against " + ConnectScreen.Short(wait, 40) + ":\n  simulated when both of you have advanced.\n  Until then you can still play live."; comp += now;
            foreach (Kept k in a.Net.Shelf) if (k.Kind == 0 && !Online.Played3(a.Season, k.Kind, k.A, k.B)) { t += "\nThe game you have begun with " + k.Name + (l.Ready(k.Other) ? " continues from where it stands." : " may still be\n  finished live. When the week closes it is dropped or simulated."); break; }
            a.Push(new Ask(Line(l) + "?", t + "\nAdvancing cannot be taken back.", new string[] { comp > 0 ? "SIMULATE THE REST AND ADVANCE (" + Many(comp) + ")" : "ADVANCE", "NOT YET" }, delegate(int r) { if (r == 0 && a.Net.League == l) Go(a); }));
        }
        static void Go(App a)
        {
            SharedLeague l = a.Net.League; int w = l.Week; List<string> t = l.Advance(); a.Net.Renew(); a.SaveSeason(); if (t != null && t.Count > 0) a.Push(new AheadScreen(t, w));
        }

        /// <summary>Seven days of a club: whom it plays and how that ended. The frame is today; blue is another manager's club.</summary>
        public static void Strip(Canvas c, Season s, int club, int week, int today, float x, float y, float w)
        {
            List<Matchup> l = s.Shared.WeekGames(club, week); float step = w / 7; for (int d = 0; d < 7; d++)
            {
                float q = x + d * step, mid = q + step / 2; int day = week * 7 + d; bool now = day == today; if (now) { c.Rect(q, y, step, 33, Ink.Line); c.Box(q, y, step, 33, Ink.Gold); } c.TextC(Dn[d], mid, y + 3, now ? Ink.Gold : Ink.Dim); List<Matchup> g = l.FindAll(delegate(Matchup m) { return Day(s, m) == day; }); if (g.Count == 0) continue;
                int o = g[0].Home == club ? g[0].Away : g[0].Home; c.TextC(s.Lg.Teams[o].Abbr, mid, y + 13, s.Managed(o) ? Ink.Blue : Ink.Text); for (int i = 0; i < g.Count; i++) { BoxScore b = s.Shared.ResultOf(g[i]); bool won = b != null && b.WinnerTeam == club; c.Text(b == null ? "-" : won ? "W" : "L", (float)Math.Round(mid - g.Count * 4 + i * 8), y + 23, b == null ? Ink.Dim : won ? Ink.Green : Ink.Red); }
            }
        }
        /// <summary>The day in the schedule. Matchup.Day of an open game may be a later one.</summary>
        public static int Day(Season s, Matchup m) { return m.SchedIndex >= 0 ? s.DayOf[m.SchedIndex] : m.Day; }
    }

    /// <summary>What happened in a week that is closed: every manager's games, his division, whom he plays next, and all results. Comes up by itself once a week, and can be opened from MANAGERS.</summary>
    sealed class WeekScreen : Screen
    {
        /// <summary>One manager's week.</summary>
        sealed class Man1 { public Manager M; public Record W; public List<Matchup> Games; public List<BoxScore> Box = new List<BoxScore>(); }
        int week, tab, sel, col, row, had = -1, round = -1; readonly bool news; double from = -1; Season of; readonly List<Man1> men = new List<Man1>(); readonly List<BoxScore>[] days = new List<BoxScore>[7]; Season S { get { return A.Season; } } SharedLeague L { get { return A.Net.League; } }
        /// <param name="news">It comes up by itself: from now on this week counts as seen.</param>
        public WeekScreen(int week, bool news) { this.week = week; this.news = news; }
        public override void Enter(App a) { base.Enter(a); if (news) { L.Seen(week); a.SaveSeason(); } Build(); sel = Math.Max(0, men.FindIndex(delegate(Man1 m) { return m.M.Member == L.Me; })); }
        /// <summary>Looks everything up once, and again when the season was worked out anew.</summary>
        void Build()
        {
            if (had == week && round == A.Net.Round && of == S) return; int who = sel < men.Count && had >= 0 ? men[sel].M.Member : -1; had = week; round = A.Net.Round; of = S; men.Clear();
            foreach (Manager m in L.Managers) { Man1 q = new Man1 { M = m, W = L.WeekRecord(m.Member, week), Games = L.WeekGames(m.Club, week) }; foreach (Matchup g in q.Games) q.Box.Add(L.ResultOf(g)); men.Add(q); }
            men.Sort(delegate(Man1 a, Man1 b) { int k = (b.W.W - b.W.L).CompareTo(a.W.W - a.W.L); if (k == 0) k = b.M.W.CompareTo(a.M.W); return k != 0 ? k : a.M.Member.CompareTo(b.M.Member); }); int at = men.FindIndex(delegate(Man1 m) { return m.M.Member == who; }); if (at >= 0) sel = at;
            for (int d = 0; d < 7; d++) { days[d] = new List<BoxScore>(); foreach (int g in S.GamesOn(week * 7 + d)) if (S.Results[g] != null) days[d].Add(S.Results[g]); }
        }
        public override void Frame(Canvas c, bool active)
        {
            if (L == null || S == null || S.Shared != L || L.MyClub < 0 || Wk.Last(L) < 0) { if (active) A.Pop(); return; } int last = Wk.Last(L); week = Math.Max(0, Math.Min(week, last)); Build(); sel = Math.Max(0, Math.Min(sel, men.Count - 1)); if (from < 0) from = A.Time;
            Header(c, "THE WEEK OF " + Wk.Md(L.Monday(week)), "WEEK " + (week + 1) + " OF " + L.Weeks); tab = Tabs(c, active, 10, 27, tab, "MANAGERS", "ALL RESULTS"); if (week == last) c.TextR(L.Weekly ? "WEEK " + (L.Week + 1) + " HAS BEGUN: " + Wk.Span(L, L.Week) : "THE REGULAR SEASON IS OVER", 630, 30, Ink.Gold);
            if (tab == 0) People(c, active, last); else Results(c, active, last);
        }
        static string Turn { get { return "" + Canvas.ArrowL + Canvas.Arrow; } }
        void People(Canvas c, bool active, int last)
        {
            bool few = men.Count <= 12; float h = few ? 187 : 296, step = Math.Min(14, (h - 18) / Math.Max(1, men.Count)); c.Panel(8, 44, 372, h, "MANAGER"); c.Text("CLUB", 152, 48, Ink.Dim); c.TextR("WEEK", 226, 48, Ink.Dim); c.TextR("SEASON", 282, 48, Ink.Dim); if (active) sel = Move(sel, men.Count, false);
            for (int i = 0; i < men.Count; i++)
            {
                Man1 q = men[i]; float y = 60 + i * step, ty = y + (float)Math.Floor((step - 8) / 2); c.Row(i, ref sel, 10, y, 368, step - 1); c.Text(q.M.Name, 16, ty, q.M.Member == L.Me ? Ink.Gold : Ink.Text); Team t = S.Lg.Teams[q.M.Club]; TeamChip(c, t, 152, ty); c.Text(t.Abbr, 164, ty, Ink.Text); c.TextR(q.W.W + "-" + q.W.L, 226, ty, q.W.W > q.W.L ? Ink.Green : q.W.W < q.W.L ? Ink.Red : Ink.Text); c.TextR(q.M.W + "-" + q.M.L, 282, ty, Ink.Dim);
                for (int k = 0; k < q.Box.Count; k++) { BoxScore b = q.Box[k]; bool won = b != null && b.WinnerTeam == q.M.Club; c.Text(b == null ? "-" : won ? "W" : "L", 293 + k * 9, ty, b == null ? Ink.Dim : won ? Ink.Green : Ink.Red); }
            }
            if (men.Count == 0) { Foot(c, active, last, null); return; } Man1 m = men[sel]; Team me = S.Lg.Teams[m.M.Club]; string at = me.League + me.Div;
            c.Panel(386, 44, 246, 187, me.Nick.ToUpperInvariant()); c.TextR(m.M.Name, 626, 48, m.M.Member == L.Me ? Ink.Gold : Ink.Blue); float yy = 62, gs = Math.Min(11.5f, 104f / Math.Max(1, m.Games.Count)); for (int i = 0; i < m.Games.Count; i++, yy += gs) { Matchup g = m.Games[i]; bool home = g.Home == m.M.Club; int o = home ? g.Away : g.Home; BoxScore b = m.Box[i]; c.Text(Wk.Dn[Wk.Day(S, g) % 7], 394, yy, Ink.Dim); c.Text((home ? "VS " : "AT ") + S.Lg.Teams[o].Abbr, 426, yy, S.Managed(o) ? Ink.Blue : Ink.Text); if (b == null) c.Text("-", 482, yy, Ink.Dim); else { bool won = b.WinnerTeam == m.M.Club; int s = home ? 1 : 0; c.Text((won ? "W " : "L ") + b.Runs[s] + "-" + b.Runs[1 - s] + (b.Line[0].Count > 9 ? " F" + b.Line[0].Count : ""), 482, yy, won ? Ink.Green : Ink.Red); } Manager f = A.Net.ManagerOf(o); if (f != null) c.TextR(Canvas.Cut(f.Name, b == null ? 16 : Math.Min(16, (626 - 482 - 8) / 8 - (4 + b.Runs[0].ToString().Length + b.Runs[1].ToString().Length + (b.Line[0].Count > 9 ? 4 : 0)))), 626, yy, Ink.Blue); }
            if (m.Games.Count == 0) c.Text("NO GAMES", 394, 62, Ink.Dim); yy = 176; if (week + 1 >= L.Weeks) c.Text("THAT WAS THE LAST WEEK.", 394, yy, Ink.Gold); else { c.Text("WEEK " + (week + 2) + ":", 394, yy, Ink.Gold); foreach (string s in Trips(m.M.Club, week + 1)) { yy += 11; if (yy < 222) { string[] p = s.Split('|'); c.Text(p[0], 394, yy, p[1] != "" ? Ink.Blue : Ink.Text); c.TextR(p[1], 626, yy, Ink.Blue); } } }
            string now = week == last ? "" : " NOW"; Division(c, me.League, me.Div, 386, 237, 246, m.M.Club, now); if (few) { float x = 8; foreach (string d in new string[] { "ALE", "ALW", "NLE", "NLW" }) if (d != at) { Division(c, d.Substring(0, 2), d.Substring(2), x, 237, 120, m.M.Club, now); x += 126; } } Foot(c, active, last, m);
        }
        /// <summary>The opponents of a club in a week, one line a series, with the manager's name: VS NYA  3 GAMES|BOB</summary>
        List<string> Trips(int club, int w) { List<string> r = new List<string>(); int o = -1, n = 0; bool home = false; foreach (Matchup g in L.WeekGames(club, w)) { bool h = g.Home == club; int q = h ? g.Away : g.Home; if (q != o || h != home) { Trip(r, o, home, n); o = q; home = h; n = 0; } n++; } Trip(r, o, home, n); if (r.Count == 0) r.Add("NO GAMES|"); return r; }
        void Trip(List<string> r, int o, bool home, int n) { if (n == 0) return; Manager f = A.Net.ManagerOf(o); r.Add((home ? "VS " : "AT ") + S.Lg.Teams[o].Abbr + "  " + Wk.Many(n) + "|" + (f == null ? "" : Canvas.Cut(f.Name, 12))); }
        void Division(Canvas c, string lg, string dv, float x, float y, float w, int club, string now)
        {
            List<int> l = S.Standings(lg, dv); c.Panel(x, y, w, 103, lg + (dv == "E" ? " EAST" : " WEST") + now); bool wide = w > 200; if (wide) c.TextR("W   L   GB", x + w - 8, y + 4, Ink.Dim); for (int i = 0; i < l.Count; i++)
            {
                Team t = S.Lg.Teams[l[i]]; Record r = S.Rec[t.Index]; float yy = y + 18 + i * 12; if (t.Index == club) c.Rect(x + 1, yy - 2, w - 2, 12, Ink.Line); uint ink = t.Index == S.UserTeam ? Ink.Gold : S.Managed(t.Index) ? Ink.Blue : Ink.Text; TeamChip(c, t, x + (wide ? 6 : 4), yy); c.Text(wide ? Fmt.Pad(t.Nick.ToUpperInvariant(), 11) : t.Abbr, x + (wide ? 18 : 14), yy, ink); string wl = r.W + "-" + r.L;
                if (wide) { c.TextR(r.W.ToString(), x + w - 80, yy, Ink.Text); c.TextR(r.L.ToString(), x + w - 48, yy, Ink.Text); } else c.TextR(wl, x + (wl.Length > 5 ? 86 : 81), yy, Ink.Text); c.TextR(Fmt.Gb(S.GamesBehind(l[0], t.Index)), x + w - (wide ? 6 : 2), yy, Ink.Dim);
            }
        }
        void Foot(Canvas c, bool active, int last, Man1 m)
        {
            Footer(c, "ok", news ? "CONTINUE" : "CLOSE", "alt2", "BOX SCORES", "page", "ALL RESULTS", Turn, "OTHER WEEK"); if (!active || A.Time < from + .4) return;       // a button that was meant for the page below does not count
            if (Back()) { A.Pop(); return; } if (Nav.Ok) { A.Snd.Ok(); A.Pop(); return; } int w = Math.Max(0, Math.Min(last, week + (Nav.Right ? 1 : 0) - (Nav.Left ? 1 : 0))); if (w != week) { week = w; A.Snd.Move(); return; }
            if (Nav.Alt2 && m != null) { List<BoxScore> l = m.Box.FindAll(delegate(BoxScore b) { return b != null; }); if (l.Count == 0) { A.Snd.Bad(); return; } A.Snd.Ok(); A.Push(new BoxScreen(l, 0)); }
        }
        /// <summary>Every result of the week, a column for each day, and the four divisions.</summary>
        void Results(Canvas c, bool active, int last)
        {
            int hit = -1; if (active && A.Time >= from + .4) { int o = col * 100 + row, w = week; if (Nav.Down) row++; if (Nav.Up) row--; if (Nav.Left) { if (col > 0) col--; else if (week > 0) { week--; col = 6; } } if (Nav.Right) { if (col < 6) col++; else if (week < last) { week++; col = 0; } } if (w != week) Build(); row = Math.Max(0, Math.Min(row, days[col].Count - 1)); if (o != col * 100 + row || w != week) A.Snd.Move(); }
            row = Math.Max(0, Math.Min(row, days[col].Count - 1)); c.Panel(8, 44, 624, 187); c.Rect(9, 45, 622, 13, Ink.Bar); for (int d = 0; d < 7; d++)
            {
                float x = 10 + d * 89; c.TextC(Wk.Dn[d] + " " + L.Monday(week).AddDays(d).Day, x + 44, 48, d == col ? Ink.Gold : Ink.Dim); if (d > 0) c.Rect(x - 1, 58, 1, 172, Ink.Line); if (days[d].Count == 0) c.TextC("NO GAMES", x + 44, 64, Ink.Dim); float step = Math.Min(12, 168f / Math.Max(1, days[d].Count));
                for (int i = 0; i < days[d].Count; i++)
                {
                    BoxScore b = days[d][i]; float y = 60 + i * step; if (In.MouseMoved && c.Over(x, y, 87, step)) { col = d; row = i; } bool on = d == col && i == row; if (on) c.Rect(x, y, 87, step - .5f, Ink.Sel); else if (b.Away == S.UserTeam || b.Home == S.UserTeam) c.Rect(x, y, 87, step - .5f, Ink.Line); if (active && c.Clicked(x, y, 87, step)) { col = d; row = i; hit = i; }
                    for (int s = 0; s < 2; s++) { int t = b.TeamOf(s); bool won = b.WinnerSide == s; c.Text(S.Lg.Teams[t].Abbr, x + 1 + s * 44, y + 2, t == S.UserTeam ? Ink.Gold : S.Managed(t) ? Ink.Blue : won ? Ink.Text : Ink.Dim); c.TextR(b.Runs[s].ToString(), x + 42 + s * 44, y + 2, won ? Ink.White : Ink.Dim); }
                }
            }
            string now = week == last ? "" : " NOW"; float q = 8; foreach (string d in new string[] { "ALE", "ALW", "NLE", "NLW" }) { Division(c, d.Substring(0, 2), d.Substring(2), q, 237, 153, S.UserTeam, now); q += 157; }
            Footer(c, "ok", "BOX SCORE", "page", "MANAGERS", "back", news ? "CONTINUE" : "CLOSE"); if (!active || A.Time < from + .4) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = row; if (hit < 0) return; if (days[col].Count == 0) { A.Snd.Bad(); return; } A.Snd.Ok(); A.Push(new BoxScreen(days[col], hit));
        }
    }
}

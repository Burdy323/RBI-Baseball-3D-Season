using System;
using System.IO;
using RbiSeason.Nes;
using System.Collections.Generic;
using RbiSeason.Game;

namespace RbiSeason.App
{
    /// <summary>Home page of a season.</summary>
    sealed class HubScreen : Screen
    {
        int sel; readonly List<string> items = new List<string>();
        Season S { get { return A.Season; } } bool Shared { get { return S.Shared != null; } } Matchup Mine { get { return A.Net.Today; } }
        public override void Resume() { A.Snd.Source = null; }
        public override void Leave() { if (S != null && (S.FileName == null || !System.IO.File.Exists(S.FileName) || System.IO.File.GetLastWriteTimeUtc(S.FileName) == S.Stamp)) A.SaveSeason(); }
        void Build()
        {
            items.Clear(); if (Wk.On(S)) Week(); else { state = ""; if (S.SeasonOver) items.Add("SEASON SUMMARY"); else if (Mine != null) { items.Add("PLAY TODAY'S GAME"); items.Add("SIM TODAY'S GAME"); } else if (!Shared) items.Add("GO TO NEXT GAME"); if (!S.SeasonOver && (!Shared || Mine != null || S.Shared.Blocked == "")) items.Add("SIM AHEAD..."); if (Shared) items.Add("MANAGERS"); }
            items.Add("LINEUPS"); items.Add("ROTATION AND BULLPEN"); items.Add("SCHEDULE"); items.Add("STANDINGS"); items.Add("LEAGUE LEADERS"); items.Add("TEAMS AND STATS"); if (S.Post.Count == 0) items.Add("TRADE"); else items.Add("PLAYOFFS"); items.Add("SETTINGS"); items.Add("SAVE AND EXIT"); if (state == "") return; int k = items.IndexOf(at); if (state != was) { sel = 0; was = state; } else sel = Math.Max(0, k);       // when the week goes on, the line that counts now is chosen; otherwise the choice stays where it is
        }
        string state = "", was = "", at = ""; int comp, men; bool ready;
        /// <summary>The lines of a league that goes on week by week: what is left of the week, then ADVANCE. When nothing is left ADVANCE comes first.</summary>
        void Week()
        {
            SharedLeague l = S.Shared; l.CanAdvance(out comp, out men); ready = l.Ready(l.Me); bool done = !ready && comp + men == 0; state = l.Week + (ready ? "R" : done ? "D" : "P"); if (done) items.Add(Wk.Line(l));
            if (Mine != null && comp + men > 0) { items.Add(ready || comp == 0 ? "PLAY THE OPEN GAME" : "PLAY TODAY'S GAME"); if (!ready && comp > 0) items.Add("SIM TODAY'S GAME"); } if (!ready && comp > 0) items.Add("SIM REST OF THE WEEK"); if (!ready && !done) items.Add(Wk.Line(l)); items.Add("MANAGERS");
        }
        /// <summary>In the place of today's game: my week is done, or I have advanced and wait. False: there is a game to play.</summary>
        bool Waits(Canvas c)
        {
            SharedLeague l = S.Shared; if (!ready && comp + men > 0) return false; int miss = Wk.Missing(l); if (!ready) { Record w = l.WeekRecord(l.Me, l.Week); c.Text(w.W + "-" + w.L, 220, 54, w.W > w.L ? Ink.Green : w.W < w.L ? Ink.Red : Ink.Text, 2); c.Text("THIS WEEK", 224 + (w.W + "-" + w.L).Length * 16, 60, Ink.Dim); Pages.Say(c, "NOTHING IS LEFT TO PLAY. CHOOSE " + (l.Week + 1 >= l.Weeks ? Wk.Line(l) : "ADVANCE") + ".\n\n" + Wk.Then(l) + (miss == 0 ? " BEGINS AT ONCE" + (A.Net.Heads > 1 ? ": THE OTHERS ARE READY." : ".") : " BEGINS WHEN " + (miss == 1 ? Wk.Others(l)[0].Name + " HAS" : miss + " OTHERS HAVE") + " ADVANCED TOO."), 220, 78, 24, Ink.Text); return true; }
            List<Manager> o = Wk.Others(l); c.Text(miss == 0 ? "ONE MOMENT..." : "WAITING FOR", 220, 53, Ink.Gold); int most = men > 0 ? 4 : 5; for (int i = 0; i < miss && i < most; i++) { float y = 66 + i * 11; if (i == most - 1 && miss > most) { c.Text("AND " + (miss - i) + " MORE", 220, y, Ink.Dim); break; } c.Text(o[i].Name, 220, y, A.Net.IsOnline(o[i].Member) ? Ink.Green : Ink.Text); c.TextR(o[i].WeekLeft + " LEFT", 416, y, Ink.Gold); }
            if (men > 0) c.Text(Canvas.Cut("STILL OPEN: " + Wk.Against(A), 25), 220, 112, Ink.Blue); bool off = !l.Connected; Pages.Say(c, off ? "OFFLINE: YOUR ADVANCE IS SENT WITH THE NEXT CONNECTION." : Wk.Then(l) + " BEGINS WHEN ALL HAVE ADVANCED.", 220, 123, 25, off ? Ink.Red : Ink.Dim); return true;
        }
        /// <summary>The middle of the page in a league that goes on week by week: the seven days, the record, the news.</summary>
        void Days(Canvas c, Record r, List<string> wish)
        {
            SharedLeague l = S.Shared; c.Panel(212, 162, 210, 51, "WEEK " + (l.Week + 1)); c.TextR(Wk.Span(l, l.Week), 416, 166, Ink.Text); Wk.Strip(c, S, S.UserTeam, l.Week, ready || comp + men == 0 || Mine == null ? -1 : Wk.Day(S, Mine), 214, 178, 206);
            c.Panel(212, 219, 210, 48, "SEASON SO FAR"); c.Text(r.W + "-" + r.L, 220, 237, Ink.Text, 2); c.TextR(Fmt.Pct(r) + ((r.W + "-" + r.L).Length > 5 ? "  " : " STREAK ") + r.StreakText, 416, 237, Ink.Dim); c.TextR("HOME " + r.HW + "-" + r.HL, 416, 249, Ink.Dim);
            c.Panel(212, 273, 210, 67, "NEWS"); int line = 0; foreach (string n in wish) foreach (string w in Wrap(n, 25)) if (line < 5) c.Text(w, 220, 289 + line++ * 10, Ink.Gold); foreach (string n in S.News) foreach (string w in Wrap(n, 25)) if (line < 5) c.Text(w, 220, 289 + line++ * 10, Ink.Text); if (line == 0) c.Text("All quiet so far.", 220, 289, Ink.Dim);
        }
        /// <summary>A shared season week by week: who has advanced and who has not.</summary>
        void Race(Canvas c, float y)
        {
            float h = 340 - y; if (h < 30) return; SharedLeague l = S.Shared; uint ink; string t = A.Net.Line(out ink); int row = 0, most = (int)((h - 17) / 11); bool brief = t.Length <= 15; c.Panel(8, y, 196, h, "LEAGUE"); if (brief) c.TextR(t, 198, y + 4, ink); else foreach (string s in Wrap(t, 23)) if (row < Math.Min(2, most)) { c.Text(s.Trim(), 16, y + 18 + row * 11, ink); row++; }
            List<Manager> o = Wk.Others(l); if (A.Net.Heads < 2) { if (row < most) c.Text("CODE " + Net.Wire.Show(l.Code), 16, y + 18 + row * 11, Ink.Dim); return; } int room = most - row, show = o.Count <= room ? o.Count : room - 1; for (int i = 0; i < show; i++, row++) { string at = Wk.State(o[i], out ink); c.Text(Canvas.Cut(o[i].Name, 16), 16, y + 18 + row * 11, A.Net.IsOnline(o[i].Member) ? Ink.Green : Ink.Text); c.TextR(at, 198, y + 18 + row * 11, ink); }
            if (show < o.Count) { int fine = 0; for (int i = show; i < o.Count; i++) if (o[i].Ready) fine++; c.Text("AND " + (o.Count - show) + " MORE, " + (fine == o.Count - show ? "ALL" : fine.ToString()) + " READY", 16, y + 18 + row * 11, Ink.Dim); }
        }
        public override void Frame(Canvas c, bool active)
        {
            if (S == null) { if (active) A.Pop(); return; }
            Build(); bool wk = state != ""; float step = wk ? 15 : 17; Team me = S.Lg.Teams[S.UserTeam]; List<string> wish = Shared ? A.Net.Wishes() : null; Record r = S.Rec[S.UserTeam]; Header(c, me.FullName.ToUpperInvariant(), (wk ? "WEEK " + (S.Shared.Week + 1) + " OF " + S.Shared.Weeks + "  " : "") + (!wk ? Fmt.Date(S.TodayDate) : Mine == null || comp + men == 0 ? Wk.Span(S.Shared, S.Shared.Week) : Fmt.Date(S.DateOf(Wk.Day(S, Mine)))) + ", " + S.TodayDate.Year); Stripe(c, me, 0, 23, 640, 3);
            c.Panel(8, 34, 196, items.Count * step + 10); if (active) sel = Move(sel, items.Count, true); sel = Math.Min(sel, items.Count - 1); int hit = -1; for (int i = 0; i < items.Count; i++) { float y = 39 + i * step; if (c.Row(i, ref sel, 10, y, 192, step - 1) && active) hit = i; c.Text(items[i], 20, y + (wk ? 4 : 5), i == sel ? Ink.White : wk && items[i] == Wk.Line(S.Shared) ? Ink.Gold : Ink.Text); if (Shared && items[i] == "MANAGERS" && wish.Count > 0) c.TextR("(" + wish.Count + ")", 196, y + (wk ? 4 : 5), Ink.Gold); } at = items[sel];
            if (wk) Race(c, 39 + items.Count * step + 11); else if (Shared) People(c, 39 + items.Count * 17 + 11);

            // next game
            c.Panel(212, 34, 210, 122, S.Post.Count > 0 ? "POSTSEASON" : !wk ? "TODAY" : ready ? "YOU HAVE ADVANCED" : comp + men == 0 ? "WEEK " + (S.Shared.Week + 1) + " IS DONE" : comp == 0 ? men + (men == 1 ? " OPEN GAME" : " OPEN GAMES") + " THIS WEEK" : "TODAY"); if (wk && !ready && comp > 0) c.TextR(comp + men + " LEFT THIS WEEK", 416, 38, Ink.Text); Matchup m = Mine; Manager foe = m == null || !Shared ? null : A.Net.ManagerOf(m.Home == S.UserTeam ? m.Away : m.Home);
            if (wk && Waits(c)) { }
            else if (m != null)
            {
                Team o = S.Lg.Teams[m.Home == S.UserTeam ? m.Away : m.Home]; c.Text((m.Home == S.UserTeam ? "VS " : "AT ") + o.Nick.ToUpperInvariant(), 220, 54, Ink.Text, o.Nick.Length > 8 ? 1 : 2); c.Rect(399, 49, 19, 28, Ink.Grass); Dress(c, o, Uniform.Shirts(S.Lg.Teams[m.Away], S.Lg.Teams[m.Home])[o.Index == m.Away ? 0 : 1], 402, 51, 1); Record or = S.Rec[o.Index]; c.Text(m.Series != null ? m.Series.Name + " GAME " + (m.Series.Games.Count + 1) : foe != null ? "" : or.W + "-" + or.L + "  " + (m.DH ? "DH" : "NO DH"), 220, 76, Ink.Dim); if (foe != null && m.Series == null) c.Text(foe.Name + (A.Net.IsOnline(foe.Member) ? " ONLINE" : ""), 220, 81, A.Net.IsOnline(foe.Member) ? Ink.Green : Ink.Blue);
                int[] sp = { S.Starter(S.UserTeam, m.Day), OppStarter(o.Index, m.Day) }; for (int k = 0; k < 2; k++) { Player p = S.P(sp[k]); PitLine q = S.Pit[p.Index]; c.Text(p.Throws + "HP " + Canvas.Cut(p.Name, 20), 220, 94 + k * 28, k == 0 ? Ink.Text : Ink.Dim); c.Text(q.W + "-" + q.L + "  " + Fmt.Era(q.Era) + " ERA", 252, 105 + k * 28, Ink.Dim); }
            }
            else if (S.SeasonOver) { int w = S.Post[S.Post.Count - 1].Winner; c.Text("WORLD CHAMPIONS", 220, 58, Ink.Gold); c.Text(S.Lg.Teams[w].City.ToUpperInvariant(), 220, 74, Ink.Text); c.Text(S.Lg.Teams[w].Nick.ToUpperInvariant(), 220, 88, Ink.Text, 2); if (w == S.UserTeam) c.Text("CONGRATULATIONS, SKIP!", 220, 114, Ink.Green); }
            else if (Shared) Pages.Say(c, S.Shared.Waiting != "" ? A.Net.WaitText : S.Shared.Blocked != "" ? S.Shared.Blocked : "NO GAME TODAY", 220, 56, 24, Ink.Gold);
            else { c.Text("NO GAME TODAY", 220, 60, Ink.Dim); }

            if (wk) Days(c, r, wish); else { c.Panel(212, 162, 210, 92, "SEASON SO FAR"); c.Text(r.W + "-" + r.L, 220, 180, Ink.Text, 2); c.TextR(Fmt.Pct(r), 414, 182, Ink.Gold); c.Text("HOME " + r.HW + "-" + r.HL, 220, 202, Ink.Dim); c.TextR("ROAD " + (r.W - r.HW) + "-" + (r.L - r.HL), 414, 202, Ink.Dim); c.Text("RUNS " + r.RS + " - " + r.RA, 220, 215, Ink.Dim); c.TextR("LAST 10 " + r.L10, 414, 228, Ink.Dim); c.Text("STREAK " + r.StreakText, 220, 228, Ink.Dim); c.Text("LAST:", 220, 241, Ink.Dim); string last = LastGame(); c.Text(last, 268, 241, last.StartsWith("W") ? Ink.Green : Ink.Red); }

            // division
            string dv = (me.League == "AL" ? "AL " : "NL ") + (me.Div == "E" ? "EAST" : "WEST"); List<int> st = S.Standings(me.League, me.Div); c.Panel(430, 34, 202, 20 + st.Count * 13, dv); c.TextR("W   L   GB", 624, 38, Ink.Dim);
            for (int i = 0; i < st.Count; i++) { Team t = S.Lg.Teams[st[i]]; Record q = S.Rec[t.Index]; float y = 51 + i * 13; if (t.Index == S.UserTeam) c.Rect(431, y - 1, 200, 12, Ink.Line); TeamChip(c, t, 436, y + 1); c.Text(Fmt.Pad(t.Nick.ToUpperInvariant(), 11), 448, y + 1, Ink.Text); c.TextR(q.W.ToString(), 552, y + 1, Ink.Text); c.TextR(q.L.ToString(), 584, y + 1, Ink.Text); c.TextR(Fmt.Gb(S.GamesBehind(st[0], t.Index)), 626, y + 1, Ink.Dim); }

            // scoreboard for the previous day
            float sy = 34 + 20 + st.Count * 13 + 6; c.Panel(430, sy, 202, 340 - sy, wk ? "LAST SCORES" : "AROUND THE LEAGUES"); List<string> sc = Scores(); int rows = (int)((340 - sy - 18) / 11); for (int i = 0; i < sc.Count && i < rows; i++) c.Text(sc[i], 438, sy + 18 + i * 11, Ink.Text); if (sc.Count == 0) if (wk) Pages.Say(c, "The other clubs play their week when all managers have advanced.", 438, sy + 18, 23, Ink.Dim); else c.Text("Opening day!", 438, sy + 18, Ink.Dim); if (wk && sc.Count > 0) c.TextR(Wk.Md(S.DateOf(S.Shared.Week * 7 - 1)), 626, sy + 4, Ink.Dim);
            if (!wk) { c.Panel(212, 260, 210, 80, "NEWS"); int line = 0; if (wish != null) foreach (string n in wish) { foreach (string w in Wrap(n, 25)) { if (line >= 6) break; c.Text(w, 220, 276 + line * 10, Ink.Gold); line++; } } foreach (string n in S.News) { foreach (string w in Wrap(n, 25)) { if (line >= 6) break; c.Text(w, 220, 276 + line * 10, Ink.Text); line++; } if (line >= 6) break; } if (S.News.Count == 0 && line == 0) c.Text("All quiet so far.", 220, 276, Ink.Dim); }
            Footer(c, "ok", "SELECT", "back", "TITLE SCREEN"); if (!active) return; if (Shared && S.Shared.Closing >= 0 && Wk.Kind(S.Shared)) { A.Push(new WeekScreen(S.Shared.Closing, true)); return; } if (Back()) { Exit(); return; } if (Nav.Ok) hit = sel; if (hit < 0) return; A.Snd.Ok();
            if (wk && items[hit] == Wk.Line(S.Shared)) { Wk.Advance(A); return; }
            switch (items[hit])
            {
                case "PLAY THE OPEN GAME": if (men > 1 || foe == null) A.Push(new ManagersScreen(1)); else ManagersScreen.Versus(A, m); break; case "SIM REST OF THE WEEK": A.Push(new AheadScreen(S.Shared.Week * 7 + 7)); break;
                case "MANAGERS": A.Push(new ManagersScreen(wish.Count > 0 && A.Net.League.Deals.Exists(delegate(Deal q) { return q.To == A.Net.League.Me; }) ? 2 : wish.Count > 0 && (A.Net.Votes() == "" || A.Net.Calls.Count > 0 || A.Net.League.Open.Exists(Online.AskedByHim)) ? 1 : 0)); break;
                case "PLAY TODAY'S GAME": if (Far()) break; if (foe != null) ManagersScreen.Versus(A, m); else A.Push(new PregameScreen(m)); break; case "SIM TODAY'S GAME": if (Far()) break; if (foe != null) ManagersScreen.Versus(A, m); else SimUserGame(A, m); break; case "GO TO NEXT GAME": A.Push(new SimScreen(-1, false)); break;
                case "SIM AHEAD...": Ahead(); break; case "LINEUPS": A.Push(new LineupScreen(-1)); break; case "ROTATION AND BULLPEN": A.Push(new StaffScreen()); break; case "SCHEDULE": A.Push(new ScheduleScreen()); break; case "STANDINGS": A.Push(new StandingsScreen()); break;
                case "LEAGUE LEADERS": A.Push(new LeadersScreen()); break; case "TEAMS AND STATS": A.Push(new TeamScreen(S.UserTeam)); break; case "TRADE": A.Push(new TradeScreen()); break; case "PLAYOFFS": case "SEASON SUMMARY": A.Push(new PlayoffScreen()); break; case "SETTINGS": A.Push(new SettingsScreen()); break; case "SAVE AND EXIT": Exit(); break;
            }
        }
        int oppDay = -1, oppTeam = -1, oppPick;       // the computer's choice has a random part, so ask once a day
        int OppStarter(int t, int day) { if (oppDay != day || oppTeam != t || S.LastPitched[oppPick] == day || S.P(oppPick).TeamCode != S.Lg.Teams[t].Code) { oppDay = day; oppTeam = t; oppPick = S.Starter(t, day); S.SetProbable(t, day, oppPick); } return oppPick; }
        /// <summary>A shared season: the connection and who is there.</summary>
        void People(Canvas c, float y)
        {
            float h = 340 - y; if (h < 30) return; uint ink; string t = A.Net.Line(out ink); c.Panel(8, y, 196, h, "LEAGUE"); int row = 0, most = (int)((h - 20) / 11); foreach (string l in Wrap(t, 23)) if (row < most) { c.Text(l.Trim(), 16, y + 18 + row * 11, ink); row++; }
            foreach (Manager q in A.Net.League.Managers) if (q.Member != A.Net.League.Me && A.Net.IsOnline(q.Member) && row < most) { c.Text(q.Name + " ONLINE", 16, y + 18 + row * 11, Ink.Green); row++; } if (A.Net.Heads < 2 && row < most) c.Text("CODE " + Net.Wire.Show(A.Net.League.Code), 16, y + 18 + row * 11, Ink.Dim);
        }
        void Exit() { if (A.SaveSeason()) A.Pop(); else A.Push(new Ask("EXIT WITHOUT SAVING?", "The season could not be saved.", new string[] { "STAY", "EXIT ANYWAY" }, delegate(int r) { if (r == 1) A.Pop(); })); }
        /// <summary>Is my calendar held by the rule DAYS APART? A game against another manager may still be played live, so its page opens.</summary>
        bool Far() { if (!Shared || Mine == null || S.Shared.Other(Mine) >= 0 || S.Shared.TooFar == "") return false; A.Snd.Bad(); A.Note(S.Shared.TooFar); return true; }
        void Ahead()
        {
            int rule = Shared ? S.Shared.Rules.Games : 0; A.Push(new Ask("SIM AHEAD", !Shared ? "Every game is simulated, including yours." : rule == 0 ? "Your games are simulated. Games against other\nmanagers are put aside: you can still play them later." : rule == 1 ? "Your games are simulated up to the next one\nagainst another manager." : "Every game is simulated, also those against\nother managers.", S.Post.Count > 0 ? new string[] { "ONE DAY", "TO THE END OF THE POSTSEASON" } : new string[] { "ONE DAY", "ONE WEEK", "ONE MONTH", "TO THE END OF THE REGULAR SEASON" }, delegate(int r)
            {
                if (r < 0) return; int to = S.Post.Count > 0 ? (r == 0 ? S.Today + 1 : 9999) : Math.Min(S.LastRegularDay + 1, r == 0 ? S.Today + 1 : r == 1 ? S.Today + 7 : r == 2 ? S.Today + 30 : 9999); if (Shared) { A.Push(new AheadScreen(to)); return; } A.Push(new SimScreen(to, true));       // the postseason is never played without asking
            }));
        }
        public static void SimUserGame(App a, Matchup m)
        {
            BoxScore b; if (a.Season.Shared != null) { b = a.Net.League.SimulateMine(m); a.Net.Renew(); a.SaveSeason(); if (b == null) return; } else { b = a.Season.Simulate(m); AfterUserGame(a); } a.Push(new BoxScreen(new List<BoxScore>(new BoxScore[] { b }), 0));
        }
        /// <summary>Once the user has no more games today, the other clubs play and the calendar turns.</summary>
        public static void AfterUserGame(App a) { if (a.Season.UserGame() == null) a.Season.FinishDay(); a.SaveSeason(); }
        string LastGame() { BoxScore b = null; for (int i = 0; i < S.Results.Length && S.DayOf[i] <= S.Today; i++) if (S.Results[i] != null && (S.Results[i].Away == S.UserTeam || S.Results[i].Home == S.UserTeam)) b = S.Results[i]; foreach (Series q in S.Post) foreach (BoxScore g in q.Games) if (g.Away == S.UserTeam || g.Home == S.UserTeam) b = g; return b == null ? "-" : Line(S, b, S.UserTeam); }
        public static string Line(Season s, BoxScore b, int team) { int me = b.Home == team ? 1 : 0; return (b.WinnerSide == me ? "W " : "L ") + b.Runs[me] + "-" + b.Runs[1 - me] + (me == 1 ? " VS " : " AT ") + s.Lg.Teams[b.TeamOf(1 - me)].Abbr; }
        /// <summary>The scores of the last day; week by week of the last day on which everybody has played.</summary>
        List<string> Scores()
        {
            List<string> r = new List<string>(); int to = Wk.On(S) ? S.Shared.Week * 7 - 1 : S.Today; for (int d = to; d >= 0 && d > to - 8 && r.Count == 0; d--) { foreach (int i in S.GamesOn(d)) if (S.Results[i] != null) r.Add(Score(S, S.Results[i])); foreach (Series q in S.Post) foreach (BoxScore b in q.Games) if (b.Day == d) r.Add(Score(S, b)); } return r;
        }
        public static string Score(Season s, BoxScore b) { return Fmt.Pad(s.Lg.Teams[b.Away].Abbr, 3) + b.Runs[0].ToString().PadLeft(3) + "  " + Fmt.Pad(s.Lg.Teams[b.Home].Abbr, 3) + b.Runs[1].ToString().PadLeft(3) + (b.Line[0].Count > 9 ? "  F" + b.Line[0].Count : "  F"); }
        public static List<string> Wrap(string s, int w) { List<string> r = new List<string>(); string cur = ""; foreach (string word in s.Split(' ')) { if (cur.Length + word.Length + 1 > w && cur != "") { r.Add(cur); cur = " " + word; } else cur += (cur == "" ? "" : " ") + word; } if (cur != "") r.Add(cur); return r; }
    }

    /// <summary>Simulates days until a target, with a running scoreboard. B stops it.</summary>
    sealed class SimScreen : Screen
    {
        readonly int target; readonly bool mine; readonly List<string> ticker = new List<string>(); double wait; bool ending;
        /// <param name="to">Stop when this day is reached; -1 stops at the user's next game.</param>
        public SimScreen(int to, bool playMine) { target = to; mine = playMine; }
        public override void Leave() { if (!ending) A.SaveSeason(); }
        public override void Frame(Canvas c, bool active)
        {
            Season s = A.Season; bool stop = s.SeasonOver || (target >= 0 ? s.Today >= target : s.UserGame() != null) || (s.Post.Count > 0 && target >= 0 && target <= s.LastRegularDay + 1);
            if (active && !stop && Back()) stop = true;
            if (!stop && active)
            {
                wait -= A.Dt; int span = target < 0 ? 7 : Math.Min(target, s.LastRegularDay + 25) - s.Today; int per = span > 60 ? 3 : 1; if (wait <= 0)
                { for (int k = 0; k < per; k++) { if (s.SeasonOver || (target >= 0 ? s.Today >= target : s.UserGame() != null) || (s.Post.Count > 0 && target == s.LastRegularDay + 1)) break; int day = s.Today, had = s.Post.Count; s.FinishDay(); Collect(s, day); if (had == 0 && s.Post.Count > 0 && target >= 0) break; } wait = span > 40 ? .02 : .09; }
            }
            Header(c, "SIMULATING", Fmt.Date(s.TodayDate)); c.Panel(150, 34, 340, 300, "YOUR RESULTS"); int n = Math.Min(24, ticker.Count); for (int i = 0; i < n; i++) { string t = ticker[ticker.Count - n + i]; c.Text(t, 166, 52 + i * 11.5f, t.Contains(" W ") ? Ink.Green : t.Contains(" L ") ? Ink.Red : Ink.Dim); }
            Record r = s.Rec[s.UserTeam]; c.TextR(r.W + "-" + r.L, 482, 38, Ink.Text); Footer(c, "back", "STOP HERE"); if (stop && active) { if (!ending) { ending = true; A.SaveSeason(); } A.Pop(); }
        }
        void Collect(Season s, int day)
        {
            string d = Fmt.Pad(Fmt.Date(s.DateOf(day)), 11); bool any = false; foreach (int i in s.GamesOn(day)) { BoxScore b = s.Results[i]; if (b != null && (b.Away == s.UserTeam || b.Home == s.UserTeam)) { ticker.Add(d + " " + HubScreen.Line(s, b, s.UserTeam)); any = true; } }
            foreach (Series q in s.Post) foreach (BoxScore b in q.Games) if (b.Day == day) { ticker.Add(d + " " + (b.Away == s.UserTeam || b.Home == s.UserTeam ? HubScreen.Line(s, b, s.UserTeam) : HubScreen.Score(s, b))); any = true; } if (!any) ticker.Add(d + " OFF DAY");
        }
    }

    /// <summary>Batting order editor: four line-ups (right/left-handed starter, with and without the DH).</summary>
    sealed class LineupScreen : Screen
    {
        int tab, sel, side, pick = -1, top; readonly int startTab; static readonly string[] Tab = { "VS RHP + DH", "VS LHP + DH", "VS RHP NO DH", "VS LHP NO DH" };
        public LineupScreen(int t) { startTab = t; }
        /// <summary>For an exhibition: its own season, and what to do when the page is closed.</summary>
        public LineupScreen(int t, Season exhibition, Action closed) { startTab = t; given = exhibition; this.closed = closed; } readonly Season given; readonly Action closed; BatLine Line(Player p) { return given != null ? p.RealBat : S.Bat[p.Index]; }
        public override bool Keeps { get { return pick >= 0; } }
        Season S { get { return given ?? A.Season; } }
        public override void Enter(App a) { base.Enter(a); int home = S.Lg.Teams[S.UserTeam].League == "AL" ? 0 : 2; Matchup m = given != null ? null : a.Net.Today; tab = startTab >= 0 ? startTab : m == null ? home : m.DH ? 0 : 2; }
        public override void Leave() { if (given == null) A.SaveSeason(); else if (closed != null) closed(); }
        Lineup L { get { return S.Plan[S.UserTeam].Lineups[tab]; } }
        List<Player> BenchOf() { List<Player> r = new List<Player>(); foreach (Player p in S.Lg.Teams[S.UserTeam].Roster) if (!p.IsPitcher && !L.Has(p.Index)) r.Add(p); r.Sort(delegate(Player a, Player b) { return Ratings.Overall(b).CompareTo(Ratings.Overall(a)); }); return r; }
        public static string PosList(Player p) { string s = ""; List<int> o = new List<int>(); for (int i = 1; i < 9; i++) if (p.GamesAt[i] > 0) o.Add(i); o.Sort(delegate(int a, int b) { return p.GamesAt[b].CompareTo(p.GamesAt[a]); }); foreach (int i in o) if (s.Length < 7) s += (s == "" ? "" : "/") + League.PosNames[i]; return s == "" ? "DH" : s; }
        public override void Frame(Canvas c, bool active)
        {
            S.Plan[S.UserTeam].Lineups[tab] = S.Repair(S.UserTeam, L, (tab & 1) == 1, tab < 2); Header(c, "LINEUPS", S.Lg.Teams[S.UserTeam].Nick.ToUpperInvariant()); int nt = Tabs(c, active, 10, 27, tab, Tab); if (nt != tab) { tab = nt; pick = -1; return; }
            List<Player> bench = BenchOf(); int right = bench.Count + 2; if (active) { int os = side; if (Nav.Left) side = 0; if (Nav.Right) side = 1; if (os != side) { A.Snd.Move(); sel = 0; } sel = Move(sel, side == 0 ? 9 : right, true); } int hit = -1;
            c.Panel(8, 46, 396, 294, "BATTING ORDER"); c.TextR("AVG HR CON POW SPD", 398, 50, Ink.Dim);
            for (int i = 0; i < 9; i++)
            {
                float y = 63 + i * 27; if (In.MouseMoved && c.Over(10, y, 392, 26)) { side = 0; sel = i; } int s = side == 0 ? sel : -1; if (c.Row(i, ref s, 10, y, 392, 26) && active) { side = 0; sel = hit = i; } if (pick == i) c.Box(10, y, 392, 26, Ink.Gold);
                bool pit = L.At[i] == Pos.P; c.Text((i + 1).ToString(), 18, y + 9, Ink.Gold); c.Text(pit ? "P" : League.PosName(L.At[i]), 34, y + 9, pit || S.P(L.Who[i]).Fit(L.At[i]) > .94 ? Ink.Text : Ink.Red); if (pit) { c.Text("STARTING PITCHER", 60, y + 9, Ink.Dim); continue; }
                Player p = S.P(L.Who[i]); BatLine b = Line(p); c.Text(Fmt.Name(p, 19), 60, y + 4, Ink.Text); c.Text("BATS " + p.Bats + "  " + PosList(p), 60, y + 15, Ink.Dim); Stat(c, b, p, 398, y + 9);
            }
            c.Panel(410, 46, 222, 294, "BENCH"); c.TextR("AVG OVR", 624, 50, Ink.Dim); int vis = 14; if (side == 1) top = Math.Max(Math.Min(top, sel), sel - vis + 1); top = Math.Max(0, Math.Min(top, right - vis));
            for (int i = top; i < right && i < top + vis; i++)
            {
                float y = 63 + (i - top) * 19.5f; if (In.MouseMoved && c.Over(412, y, 218, 19)) { side = 1; sel = i; } int s = side == 1 ? sel : -1; if (c.Row(i, ref s, 412, y, 218, 19) && active) { side = 1; sel = hit = i; }
                if (i >= bench.Count) { c.Text(i == bench.Count ? "SET THIS ONE FOR ME" : "COPY TO ALL FOUR", 420, y + 6, Ink.Gold); continue; } Player p = bench[i]; BatLine b = Line(p); c.Text(Fmt.Pad(p.ShortName, 16), 420, y + 2, Ink.Text); c.Text(p.Bats + " " + PosList(p), 420, y + 11, Ink.Dim); c.TextR(Fmt.Avg(b.Avg), 592, y + 6, Ink.Dim); c.TextR(Ratings.Overall(p).ToString(), 624, y + 6, Ink.Text);
            }
            if (pick >= 0) Footer(c, "ok", side == 0 ? "SWAP" : "PUT HIM IN", "back", "CANCEL"); else Footer(c, "ok", side == 0 ? "PICK UP" : "SELECT", "alt", "CHANGE POSITION", "alt2", "PLAYER CARD", "page", "LINEUP", "back", "DONE"); if (!active) return; if (Nav.Ok) hit = sel;
            if (Back()) { if (pick >= 0) pick = -1; else A.Pop(); return; }
            if (Nav.Alt2) { int who = side == 0 ? L.Who[sel] : sel < bench.Count ? bench[sel].Index : -1; if (who >= 0) A.Push(new CardScreen(who, given)); return; }
            if (Nav.Alt && side == 0 && L.At[sel] != Pos.P)
            {   // trade gloves with whoever has the next position
                Pos want = L.At[sel]; for (int k = 0; k < 10; k++) { want = (Pos)((int)want % 9 + 1); int o = Array.IndexOf(L.At, want); if (o >= 0 && o != sel) { L.At[o] = L.At[sel]; L.At[sel] = want; break; } } A.Snd.Move(); return;
            }
            if (hit < 0) return;
            if (side == 1 && hit >= bench.Count) { A.Snd.Ok(); if (hit == bench.Count) S.Plan[S.UserTeam].Lineups[tab] = S.BestLineup(S.UserTeam, (tab & 1) == 1, tab < 2); else CopyAll(); pick = -1; return; }
            if (side == 0) { if (L.At[hit] == Pos.P) { A.Snd.Bad(); A.Note("THE PITCHER BATS NINTH"); return; } if (pick < 0) { pick = hit; A.Snd.Move(); } else { int w = L.Who[hit]; Pos a = L.At[hit]; L.Who[hit] = L.Who[pick]; L.At[hit] = L.At[pick]; L.Who[pick] = w; L.At[pick] = a; pick = -1; A.Snd.Ok(); } }
            else if (pick < 0) { A.Snd.Bad(); A.Note("PICK UP A STARTER FIRST, THEN HIS REPLACEMENT"); } else { int at = pick; bool odd = bench[hit].Fit(L.At[at]) < .6; L.Who[at] = bench[hit].Index; pick = -1; side = 0; sel = at; A.Snd.Ok(); if (odd) A.Note("OUT OF POSITION: EXPECT ERRORS IN SIMULATED GAMES"); }
        }
        void CopyAll()
        {
            Lineup src = L.Clone(); for (int k = 0; k < 4; k++)
            {
                if (k == tab) continue; bool from = tab < 2, to = k < 2; Lineup n = src.Clone();
                if (from && !to) { int d = Array.IndexOf(n.At, Pos.DH); for (int i = d; i < 8; i++) { n.Who[i] = n.Who[i + 1]; n.At[i] = n.At[i + 1]; } n.Who[8] = -1; n.At[8] = Pos.P; }
                if (!from && to) { Player best = null; foreach (Player p in S.Lg.Teams[S.UserTeam].Roster) if (!p.IsPitcher && !n.Has(p.Index) && (best == null || Ratings.Overall(p) * Math.Min(1, p.RealBat.PA / 300.0) > Ratings.Overall(best) * Math.Min(1, best.RealBat.PA / 300.0))) best = p; n.Who[8] = best.Index; n.At[8] = Pos.DH; }
                S.Plan[S.UserTeam].Lineups[k] = n;
            }
            A.Note("COPIED TO ALL FOUR LINEUPS");
        }
        public static void Stat(Canvas c, BatLine b, Player p, float right, float y) { c.TextR(Ratings.SpeedNo(p).ToString(), right, y, Ink.Text); c.TextR(Ratings.Power(p).ToString(), right - 32, y, Ink.Text); c.TextR(Ratings.Contact(p).ToString(), right - 64, y, Ink.Text); c.TextR(b.HR.ToString(), right - 96, y, Ink.Dim); c.TextR(Fmt.Avg(b.Avg), right - 120, y, Ink.Dim); }
    }

    /// <summary>Five starters, six bullpen roles and everybody else.</summary>
    sealed class StaffScreen : Screen
    {
        int sel, side, pick = -1, top; public override bool Keeps { get { return pick >= 0; } } bool Today { get { return A.Net.Today != null; } } Season S { get { return A.Season; } } ClubPlan P { get { return S.Plan[S.UserTeam]; } }
        public override void Leave() { A.SaveSeason(); }
        int Get(int i) { return i < 5 ? P.Rotation[i] : P.Bullpen[i - 5]; }
        void Put(int i, int v) { if (i < 5) P.Rotation[i] = v; else P.Bullpen[i - 5] = v; }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "ROTATION AND BULLPEN", S.Lg.Teams[S.UserTeam].Nick.ToUpperInvariant()); List<Player> rest = new List<Player>(); foreach (Player p in S.Lg.Teams[S.UserTeam].Roster) if (p.IsPitcher && Array.IndexOf(P.Rotation, p.Index) < 0 && Array.IndexOf(P.Bullpen, p.Index) < 0) rest.Add(p); rest.Sort(delegate(Player a, Player b) { return Ratings.Overall(b).CompareTo(Ratings.Overall(a)); });
            int right = rest.Count + 1; if (active) { int os = side; if (Nav.Left) side = 0; if (Nav.Right) side = 1; if (os != side) { sel = 0; A.Snd.Move(); } sel = Move(sel, side == 0 ? 11 : right, true); } int hit = -1, day = Today ? S.Today : S.Today + 1, next = S.SeasonOver ? -1 : S.Starter(S.UserTeam, day); c.Panel(8, 30, 428, 310, "STAFF"); c.TextR("VEL BRK STA OVR", 430, 34, Ink.Dim); c.TextR("ERA", 302, 34, Ink.Dim); c.TextR("W-L", 256, 34, Ink.Dim);
            for (int i = 0; i < 11; i++)
            {
                float y = 47 + i * 26 + (i >= 5 ? 6 : 0); if (In.MouseMoved && c.Over(10, y, 424, 25)) { side = 0; sel = i; } int s = side == 0 ? sel : -1; if (c.Row(i, ref s, 10, y, 424, 25) && active) { side = 0; sel = hit = i; } if (pick == i) c.Box(10, y, 424, 25, Ink.Gold);
                c.Text(i < 5 ? "STARTER " + (i + 1) : ClubPlan.PenRoles[i - 5], 18, y + 4, Ink.Gold); int w = Get(i); if (w < 0) { c.Text("OPEN", 98, y + 9, Ink.Dim); continue; } Player p = S.P(w); if (i < 5 && w == next) c.Text(Today ? "TODAY" : "UP NEXT", 18, y + 14, Ink.Green);
                PitLine q = S.Pit[w]; c.Text(Fmt.Name(p, 14), 98, y + 4, Ink.Text); int since = S.Today - S.LastPitched[w]; c.Text(p.Throws + "HP " + (since > 30 ? "FRESH" : S.Tired(w, S.Today) ? "TIRED" : since <= 1 ? "NO REST" : since == 2 ? "1 DAY REST" : since - 1 + " DAYS REST"), 98, y + 14, S.Tired(w, S.Today) ? Ink.Red : Ink.Dim); Stat(c, q, p, 430, y + 9);
            }
            c.Panel(442, 30, 190, 310, "OTHER PITCHERS"); int vis = 14; if (side == 1) top = Math.Max(Math.Min(top, sel), sel - vis + 1); top = Math.Max(0, Math.Min(top, right - vis));
            for (int i = top; i < right && i < top + vis; i++) { float y = 47 + (i - top) * 20.5f; if (In.MouseMoved && c.Over(444, y, 186, 20)) { side = 1; sel = i; } int s = side == 1 ? sel : -1; if (c.Row(i, ref s, 444, y, 186, 20) && active) { side = 1; sel = hit = i; } if (i == rest.Count) { c.Text("SET STAFF FOR ME", 452, y + 7, Ink.Gold); continue; } Player p = rest[i]; c.Text(Fmt.Pad(p.ShortName, 16), 452, y + 2, Ink.Text); c.Text(p.PosText + "  " + p.Throws + "HP  " + Fmt.Era(S.Pit[p.Index].Era), 452, y + 12, Ink.Dim); c.TextR(Ratings.Overall(p).ToString(), 624, y + 7, Ink.Text); }
            if (pick >= 0) Footer(c, "ok", side == 0 ? "SWAP" : "GIVE HIM THE JOB", "back", "CANCEL"); else Footer(c, "ok", "PICK UP", "alt", "STARTS NEXT", "alt2", "PLAYER CARD", "back", "DONE"); if (!active) return; if (Nav.Ok) hit = sel; if (Back()) { if (pick >= 0) pick = -1; else A.Pop(); return; }
            if (Nav.Alt2) { int w = side == 0 ? Get(sel) : sel < rest.Count ? rest[sel].Index : -1; if (w >= 0) A.Push(new CardScreen(w)); return; } if (Nav.Alt && side == 0 && sel < 5) { int w = Get(sel); if (w < 0) { A.Snd.Bad(); return; } P.NextTurn = sel; S.TodaysStarter = Today ? w : -1; A.Snd.Ok(); if (S.Rest(w, day) < 3) A.Note(day == S.Today ? "SHORT REST: IN SIMULATED GAMES HE TIRES EARLY AND IS HIT HARDER" : "HE NEEDS MORE REST: THE NEXT MAN STARTS TOMORROW"); return; } if (hit < 0) return;
            if (side == 1 && hit == rest.Count) { S.AutoStaff(S.UserTeam, P); pick = -1; A.Snd.Ok(); return; }
            if (side == 0) { if (pick < 0) { pick = hit; A.Snd.Move(); } else { int v = Get(hit); Put(hit, Get(pick)); Put(pick, v); pick = -1; A.Snd.Ok(); } } else if (pick < 0) { A.Snd.Bad(); A.Note("PICK UP A JOB ON THE LEFT FIRST"); } else { Put(pick, rest[hit].Index); pick = -1; side = 0; A.Snd.Ok(); }
        }
        public static void Stat(Canvas c, PitLine q, Player p, float right, float y) { c.TextR(Ratings.Overall(p).ToString(), right, y, Ink.Text); c.TextR(Ratings.Stamina(p).ToString(), right - 32, y, Ink.Text); c.TextR(Ratings.Break(p).ToString(), right - 64, y, Ink.Text); c.TextR(Ratings.Velocity(p).ToString(), right - 96, y, Ink.Text); c.TextR(Fmt.Era(q.Era), right - 128, y, Ink.Dim); c.TextR(q.W + "-" + q.L, right - 174, y, Ink.Dim); }
    }

    /// <summary>Month calendar for one club.</summary>
    sealed class ScheduleScreen : Screen
    {
        DateTime cur; int team; Season S { get { return A.Season; } }
        public override void Enter(App a) { base.Enter(a); team = S.UserTeam; int d = S.Post.Count > 0 ? S.Today : Math.Min(S.Today, S.LastRegularDay); cur = S.DateOf(d); }
        public override void Frame(Canvas c, bool active)
        {
            DateTime first = new DateTime(cur.Year, cur.Month, 1); Header(c, "SCHEDULE  " + S.Lg.Teams[team].Nick.ToUpperInvariant(), cur.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant());
            string[] dn = { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" }; for (int i = 0; i < 7; i++) c.TextC(dn[i], 8 + i * 89.2f + 44, 27, Ink.Dim); int off = (int)first.DayOfWeek, days = DateTime.DaysInMonth(cur.Year, cur.Month); bool open = false;
            for (int d = 1; d <= days; d++)
            {
                int k = off + d - 1; float x = 8 + k % 7 * 89.2f, y = 38 + k / 7 * 51; DateTime dt = new DateTime(cur.Year, cur.Month, d); bool on = d == cur.Day; int day = (dt - S.Opening).Days; if (active && In.Click && c.Over(x, y, 87, 49)) { if (on) open = true; else { cur = dt; A.Snd.Move(); } on = d == cur.Day; }
                c.Rect(x, y, 87, 49, on ? Ink.Sel : Ink.Panel); if (Wk.On(S) && day >= 0 && SharedLeague.WeekOf(day) == S.Shared.Week) c.Rect(x, y + 47, 87, 2, Ink.Gold); if (day == S.Today) c.Box(x, y, 87, 49, Ink.Gold); c.Text(d.ToString(), x + 4, y + 4, day == S.Today ? Ink.Gold : Ink.Dim); if (day < 0) continue; int line = 0;
                foreach (Series q in S.Post) foreach (BoxScore b in q.Games) if (b.Day == day && (b.Away == team || b.Home == team)) { int me = b.Home == team ? 1 : 0; bool w = b.WinnerSide == me; c.Text((me == 1 ? "" : "AT ") + S.Lg.Teams[b.TeamOf(1 - me)].Abbr, x + 26, y + 4, me == 1 ? Ink.Text : Ink.Blue); c.Text((w ? "W " : "L ") + b.Runs[me] + "-" + b.Runs[1 - me], x + 10, y + 19, w ? Ink.Green : Ink.Red); c.Text(q.Need == 1 ? "TIEBREAK" : q.Name == "WORLD SERIES" ? "W SERIES" : q.Name, x + 10, y + 34, Ink.Gold); line++; }
                if (day > S.LastRegularDay) continue;
                foreach (int g in S.GamesOn(day)) { SchedGame sg = S.Lg.Schedule[g]; if (sg.Away != team && sg.Home != team) continue; if (line == 0) { bool home = sg.Home == team; c.Text((home ? "" : "AT ") + S.Lg.Teams[home ? sg.Away : sg.Home].Abbr, x + 26, y + 4, home ? Ink.Text : Ink.Blue); } BoxScore b = S.Results[g]; if (b != null) { int me = b.Home == team ? 1 : 0; bool w = b.WinnerSide == me; c.Text((w ? "W " : "L ") + b.Runs[me] + "-" + b.Runs[1 - me], x + 10, y + 19 + line * 13, w ? Ink.Green : Ink.Red); } else if (S.Shared != null && (S.Managed(sg.Away) && S.Managed(sg.Home) || team == S.UserTeam && day < S.Today)) c.Text(day < S.Today ? "OPEN" : "MANAGER", x + 10, y + 19 + line * 13, day < S.Today ? Ink.Gold : Ink.Blue); else if (line == 1) c.Text("(2 GAMES)", x + 8, y + 32, Ink.Dim); line++; }
            }
            Footer(c, "ok", "BOX SCORE / SIM TO HERE", "page", "MONTH", "alt", "NEXT TEAM", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } DateTime o = cur;
            if (Nav.Left) cur = cur.AddDays(-1); if (Nav.Right) cur = cur.AddDays(1); if (Nav.Up) cur = cur.AddDays(-7); if (Nav.Down) cur = cur.AddDays(7); if (Nav.PageUp || In.Wheel > 0) cur = cur.AddMonths(-1); if (Nav.PageDown || In.Wheel < 0) cur = cur.AddMonths(1); if (cur < new DateTime(S.Opening.Year, S.Opening.Month, 1)) cur = o; int end = S.Post.Count > 0 ? Math.Max(S.LastRegularDay, S.Today) : S.LastRegularDay; if (cur > S.DateOf(end)) cur = S.DateOf(end); if (cur != o) A.Snd.Move();
            if (Nav.Alt) { team = (team + 1) % 26; A.Snd.Move(); } if (!Nav.Ok && !open) return; int cd = (cur - S.Opening).Days; List<BoxScore> bx = new List<BoxScore>(); bool wk = Wk.On(S); foreach (int g in S.GamesOn(cd)) if (S.Results[g] != null && (S.Results[g].Away == team || S.Results[g].Home == team)) bx.Add(S.Results[g]); foreach (Series q in S.Post) foreach (BoxScore b in q.Games) if (b.Day == cd && (b.Away == team || b.Home == team)) bx.Add(b);
            if (wk && cd >= 0 && bx.Count == 0 && SharedLeague.WeekOf(cd) > S.Shared.Week) { A.Snd.Bad(); A.Note("THE LEAGUE IS IN WEEK " + (S.Shared.Week + 1) + ", " + Wk.Span(S.Shared, S.Shared.Week) + ". ADVANCE FIRST"); return; }
            if (S.Shared != null && team == S.UserTeam) foreach (int g in S.GamesOn(cd)) { SchedGame sg = S.Lg.Schedule[g]; if (S.Results[g] == null && (sg.Away == team || sg.Home == team) && S.Post.Count == 0 && (cd < S.Today || S.Managed(sg.Away) && S.Managed(sg.Home))) { Matchup om = Online.Game(S, 0, g, 0); if (cd > S.Today && !(wk && S.Shared.Ready(S.Shared.Me))) { string he = A.Net.NameOf(S.Shared.Other(om)); A.Snd.Ok(); A.Push(new Ask(Online.Title(S, om), he + " manages the other club.", new string[] { "PLAY IT LIVE NOW", "SIM TO HERE", "BACK" }, delegate(int r) { if (r == 0) A.Net.Invite(S.Shared.Other(om), om); else if (r == 1) { A.Pop(); A.Push(new AheadScreen(cd)); } })); } else { A.Snd.Ok(); ManagersScreen.Versus(A, om); } return; } }
            if (bx.Count > 0) { A.Snd.Ok(); A.Push(new BoxScreen(bx, 0)); } else if (wk && S.Shared.Ready(S.Shared.Me)) { A.Snd.Bad(); A.Note("YOU HAVE ADVANCED. WAITING FOR THE OTHERS"); } else if (cd > S.Today && S.Post.Count == 0) { A.Snd.Ok(); A.Push(new Ask("SIM TO " + Fmt.Date(cur) + "?", "Your games before then are simulated too.", new string[] { "SIM", "CANCEL" }, delegate(int r) { if (r == 0) { A.Pop(); A.Push(S.Shared != null ? (Screen)new AheadScreen(cd) : new SimScreen(cd, true)); } })); } else A.Snd.Bad();
        }
    }

    sealed class StandingsScreen : Screen
    {
        int col, row; public override void Frame(Canvas c, bool active)
        {
            Season s = A.Season; Header(c, "STANDINGS", Wk.On(s) ? (s.Shared.Week == 0 ? "YOUR GAMES OF WEEK 1" : "AFTER WEEK " + s.Shared.Week + ", AND YOUR GAMES SINCE") : Fmt.Date(s.TodayDate)); string[] nm = { "AL EAST", "NL EAST", "AL WEST", "NL WEST" }; if (active) { if (Nav.Left || Nav.Right) { col ^= 1; A.Snd.Move(); } row = Move(row, 14, true); if (row % 7 >= s.Standings(col == 0 ? "AL" : "NL", row < 7 ? "E" : "W").Count) row = Nav.Down ? (row + 1) % 14 : row - 1; } int hit = -1, team = -1;
            for (int k = 0; k < 4; k++)
            {
                float x = 8 + (k & 1) * 314, y = 30 + (k >> 1) * 156; string lg = (k & 1) == 0 ? "AL" : "NL", dv = k < 2 ? "E" : "W"; List<int> l = s.Standings(lg, dv); c.Panel(x, y, 310, 150, nm[k]); string[] hd = { "W", "L", "PCT", "GB", "STRK", "L10" }; float[] hx = { 114, 142, 182, 222, 260, 304 }; for (int i = 0; i < 6; i++) c.TextR(hd[i], x + hx[i], y + 4, Ink.Dim);
                for (int i = 0; i < l.Count; i++)
                {
                    int id = (k & 1) * 100 + (k >> 1) * 7 + i, cur = col * 100 + row; float yy = y + 18 + i * 18; if (In.MouseMoved && c.Over(x + 2, yy, 306, 17)) { col = k & 1; row = (k >> 1) * 7 + i; cur = col * 100 + row; } int sel = cur == id ? i : -1; if (c.Row(i, ref sel, x + 2, yy, 306, 17) && active) { hit = l[i]; } if (cur == id) team = l[i]; Team t = s.Lg.Teams[l[i]]; Record r = s.Rec[l[i]];
                    TeamChip(c, t, x + 7, yy + 5); c.Text(Fmt.Pad(t.Nick.ToUpperInvariant(), 10), x + 19, yy + 5, t.Index == s.UserTeam ? Ink.Gold : s.Shared != null && s.Managed(t.Index) ? Ink.Blue : Ink.Text); c.TextR(r.W.ToString(), x + 114, yy + 5, Ink.Text); c.TextR(r.L.ToString(), x + 142, yy + 5, Ink.Text); c.TextR(Fmt.Pct(r), x + 182, yy + 5, Ink.Text); c.TextR(Fmt.Gb(s.GamesBehind(l[0], l[i])), x + 222, yy + 5, Ink.Dim); c.TextR(r.StreakText, x + 260, yy + 5, r.Streak > 0 ? Ink.Green : r.Streak < 0 ? Ink.Red : Ink.Dim); c.TextR(r.L10, x + 304, yy + 5, Ink.Dim);
                }
            }
            Footer(c, "ok", "TEAM STATS", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = team; if (hit >= 0) { A.Snd.Ok(); A.Push(new TeamScreen(hit)); }
        }
    }

    sealed class LeadersScreen : Screen
    {
        int lg, kind, cat, row;
        sealed class Cat { public string Name; public bool Rate, Low; public Func<BatLine, double> B; public Func<PitLine, double> P; public Func<double, string> F; }
        static string N(double v) { return ((int)Math.Round(v)).ToString(); }
        static readonly Cat[] BatCats = { new Cat { Name = "BATTING AVERAGE", Rate = true, B = delegate(BatLine b) { return b.Avg; }, F = Fmt.Avg }, new Cat { Name = "HOME RUNS", B = delegate(BatLine b) { return b.HR; }, F = N }, new Cat { Name = "RUNS BATTED IN", B = delegate(BatLine b) { return b.RBI; }, F = N }, new Cat { Name = "HITS", B = delegate(BatLine b) { return b.H; }, F = N }, new Cat { Name = "STOLEN BASES", B = delegate(BatLine b) { return b.SB; }, F = N }, new Cat { Name = "OPS", Rate = true, B = delegate(BatLine b) { return b.Ops; }, F = Fmt.Avg2 } };
        static readonly Cat[] PitCats = { new Cat { Name = "EARNED RUN AVERAGE", Rate = true, Low = true, P = delegate(PitLine b) { return b.Era; }, F = Fmt.Era }, new Cat { Name = "WINS", P = delegate(PitLine b) { return b.W; }, F = N }, new Cat { Name = "STRIKEOUTS", P = delegate(PitLine b) { return b.SO; }, F = N }, new Cat { Name = "SAVES", P = delegate(PitLine b) { return b.SV; }, F = N }, new Cat { Name = "INNINGS", P = delegate(PitLine b) { return b.Outs; }, F = delegate(double v) { return (int)v / 3 + "." + (int)v % 3; } }, new Cat { Name = "WHIP", Rate = true, Low = true, P = delegate(PitLine b) { return b.Whip; }, F = Fmt.Era } };
        public override void Frame(Canvas c, bool active)
        {
            Season s = A.Season; Header(c, "LEAGUE LEADERS", kind == 0 ? "BATTING" : "PITCHING"); lg = Tabs(c, active, 10, 27, lg, "AMERICAN", "NATIONAL", "BOTH LEAGUES"); if (active && (Nav.Alt || c.Clicked(500, 27, 130, 14))) { kind ^= 1; A.Snd.Move(); } c.Rect(500, 27, 130, 14, Ink.Bar); c.TextC(kind == 0 ? "SHOW PITCHING" : "SHOW BATTING", 565, 30, Ink.Gold);
            Cat[] cats = kind == 0 ? BatCats : PitCats; if (active) { if (Nav.Left || Nav.Right) { cat = cat / 3 * 3 + (cat % 3 + (Nav.Right ? 1 : 2)) % 3; A.Snd.Move(); } int o = cat / 3 * 10 + row, n = Move(o, 20, true); cat = cat % 3 + n / 10 * 3; row = n % 10; } int hit = -1, cur = -1;
            for (int k = 0; k < 6; k++)
            {
                float x = 8 + k % 3 * 209, y = 45 + k / 3 * 150; c.Panel(x, y, 206, 146, cats[k].Name); List<KeyValuePair<double, Player>> l = Top(s, cats[k]);
                for (int i = 0; i < l.Count && i < 10; i++) { float yy = y + 16 + i * 12.8f; if (In.MouseMoved && c.Over(x + 2, yy, 202, 12)) { cat = k; row = i; } int sel = cat == k && row == i ? i : -1; if (c.Row(i, ref sel, x + 2, yy, 202, 12) && active) hit = l[i].Value.Index; if (cat == k && row == i) cur = l[i].Value.Index; Player p = l[i].Value; bool me = p.TeamCode == s.Lg.Teams[s.UserTeam].Code; c.Text(Fmt.Pad(p.ShortName, 15), x + 8, yy + 2, me ? Ink.Gold : Ink.Text); c.Text(s.Lg.Find(p.TeamCode).Abbr, x + 130, yy + 2, Ink.Dim); c.TextR(cats[k].F(l[i].Key), x + 200, yy + 2, Ink.Text); }
                if (l.Count == 0) c.Text("No games yet.", x + 8, y + 20, Ink.Dim);
            }
            Footer(c, "ok", "PLAYER CARD", "page", "LEAGUE", "alt", kind == 0 ? "PITCHING" : "BATTING", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = cur; if (hit >= 0) { A.Snd.Ok(); A.Push(new CardScreen(hit)); }
        }
        List<KeyValuePair<double, Player>> Top(Season s, Cat k)
        {
            List<KeyValuePair<double, Player>> r = new List<KeyValuePair<double, Player>>(); foreach (Player p in s.Lg.Players)
            {
                Team t = s.Lg.Find(p.TeamCode); if (lg < 2 && t.League != (lg == 0 ? "AL" : "NL")) continue; int g = s.Rec[t.Index].G; double v; if (k.B != null) { BatLine b = s.Bat[p.Index]; if (b.PA == 0 || (k.Rate && b.PA < (int)(g * 3.1))) continue; v = k.B(b); } else { PitLine b = s.Pit[p.Index]; if (b.Outs == 0 || (k.Rate && b.Outs < g * 3)) continue; v = k.P(b); }
                if (!k.Rate && v <= 0) continue; r.Add(new KeyValuePair<double, Player>(v, p));
            }
            r.Sort(delegate(KeyValuePair<double, Player> a, KeyValuePair<double, Player> b) { int q = k.Low ? a.Key.CompareTo(b.Key) : b.Key.CompareTo(a.Key); return q != 0 ? q : a.Value.Index.CompareTo(b.Value.Index); }); return r;
        }
    }

    /// <summary>Full statistics for any club, sortable, simulated or real life.</summary>
    sealed class TeamScreen : Screen
    {
        int team, kind, sel, top, sort = 13; bool real; public TeamScreen(int t) { team = t; }
        static readonly string[] BH = { "G", "AB", "R", "H", "2B", "3B", "HR", "RBI", "BB", "SO", "SB", "AVG", "OBP", "SLG" }, PH = { "G", "GS", "W", "L", "SV", "CG", "IP", "H", "ER", "HR", "BB", "SO", "ERA", "WHIP" }; static readonly float[] XH = { 226, 256, 282, 308, 334, 360, 386, 418, 444, 472, 500, 540, 582, 628 }, XP = { 226, 252, 276, 300, 326, 350, 398, 426, 452, 476, 504, 536, 584, 628 };
        static double Val(object o, int k) { BatLine b = o as BatLine; if (b != null) return new double[] { b.G, b.AB, b.R, b.H, b.D, b.T, b.HR, b.RBI, b.BB, b.SO, b.SB, b.Avg, b.Obp, b.Slg }[k]; PitLine p = (PitLine)o; return new double[] { p.G, p.GS, p.W, p.L, p.SV, p.CG, p.Outs, p.H, p.ER, p.HR, p.BB, p.SO, p.Era, p.Whip }[k]; }
        static string Txt(object o, int k) { double v = Val(o, k); if (o is BatLine) return k < 11 ? ((int)v).ToString() : Fmt.Avg2(v); return k == 6 ? ((PitLine)o).IpText : k < 12 ? ((int)v).ToString() : Fmt.Era(v); }
        public override void Frame(Canvas c, bool active)
        {
            Season s = A.Season; Team t = s.Lg.Teams[team]; Record r = s.Rec[team]; Header(c, t.FullName.ToUpperInvariant(), r.W + "-" + r.L); Stripe(c, t, 0, 23, 640, 3); if (active) { int nt = Page(team, 26); if (nt != team) { team = nt; sel = 0; } if (Nav.Alt || c.Clicked(10, 29, 160, 13)) { kind ^= 1; sel = 0; A.Snd.Move(); } if (Nav.Alt2 || c.Clicked(420, 29, 210, 13)) { real = !real; A.Snd.Move(); } sort = Side(sort, 14); }
            t = s.Lg.Teams[team]; c.Text(kind == 0 ? "BATTING" : "PITCHING", 10, 32, Ink.Gold); c.TextR(real ? "REAL " + s.Lg.Year + " STATS" : "THIS SEASON'S STATS", 630, 32, real ? Ink.Blue : Ink.Gold);
            List<Player> l = new List<Player>(); foreach (Player p in t.Roster) if (p.IsPitcher == (kind == 1)) l.Add(p); Func<Player, object> line = delegate(Player p) { return kind == 0 ? (object)(real ? p.RealBat : s.Bat[p.Index]) : (real ? p.RealPit : s.Pit[p.Index]); }; bool low = kind == 1 && (sort >= 12);
            l.Sort(delegate(Player a, Player b) { object x = line(a), y = line(b); bool ex = kind == 1 ? ((PitLine)x).Outs == 0 : ((BatLine)x).PA == 0, ey = kind == 1 ? ((PitLine)y).Outs == 0 : ((BatLine)y).PA == 0; if (ex != ey) return ex ? 1 : -1; int q = low ? Val(x, sort).CompareTo(Val(y, sort)) : Val(y, sort).CompareTo(Val(x, sort)); return q != 0 ? q : a.Index.CompareTo(b.Index); });
            c.Panel(8, 44, 624, 296); c.Rect(9, 45, 622, 13, Ink.Bar); c.Text("PLAYER", 14, 48, Ink.Dim); string[] h = kind == 0 ? BH : PH; float[] X = kind == 0 ? XH : XP; for (int i = 0; i < 14; i++) { c.TextR(h[i], X[i], 48, i == sort ? Ink.Gold : Ink.Dim); if (active && c.Clicked(X[i] - 26, 45, 28, 13)) sort = i; }
            if (active) sel = Move(sel, l.Count, false); int vis = 22; top = Math.Max(0, Math.Min(Math.Max(Math.Min(top, sel), sel - vis + 1), Math.Max(0, l.Count - vis))); int hit = -1;
            for (int i = top; i < l.Count && i < top + vis; i++) { float y = 60 + (i - top) * 12.6f; if (c.Row(i, ref sel, 10, y, 620, 12) && active) hit = i; Player p = l[i]; object o = line(p); c.Text(Fmt.Pad(p.ShortName, 17), 14, y + 2, Ink.Text); c.Text(p.PosText, 158, y + 2, Ink.Dim); c.Text(kind == 0 ? p.Bats.ToString() : p.Throws.ToString(), 184, y + 2, Ink.Dim); for (int k = 0; k < 14; k++) c.TextR(Txt(o, k), X[k], y + 2, k == sort ? Ink.Gold : Ink.Text); }
            Footer(c, "page", "TEAM", "alt", kind == 0 ? "PITCHING" : "BATTING", "alt2", real ? "SEASON" : "REAL LIFE", "ok", "CARD", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel; if (hit >= 0 && l.Count > 0) { A.Snd.Ok(); A.Push(new CardScreen(l[hit].Index)); }
        }
    }

    sealed class CardScreen : Screen
    {
        readonly int who; readonly Season given; public CardScreen(int p) : this(p, null) { }
        /// <summary>exhibition: a season nobody plays; its page has only the numbers from before. null: the season that is open.</summary>
        public CardScreen(int p, Season exhibition) { who = p; given = exhibition; Overlay = true; }
        static void Bar(Canvas c, string n, int v, float x, float y) { c.Text(n, x, y, Ink.Dim); c.Rect(x + 72, y, 110, 7, Ink.Bar); c.Rect(x + 72, y, 110 * v / 99f, 7, v >= 80 ? Ink.Green : v >= 55 ? Ink.Gold : Ink.Red); c.TextR(v.ToString(), x + 206, y, Ink.Text); }
        public override void Frame(Canvas c, bool active)
        {
            Season s = given ?? A.Season; Player p = s.P(who); Team t = s.Lg.Find(p.TeamCode); c.Rect(0, 0, 640, 360, 0xB0000000); c.Rect(90, 70, 460, 218, Ink.Deep); c.Box(90, 70, 460, 218, Ink.Gold); Stripe(c, t, 91, 71, 458, 5); c.Text(p.Name.ToUpperInvariant(), 104, 86, Ink.Text, 2); c.Text(t.FullName.ToUpperInvariant() + "   " + p.PosText + "   AGE " + p.Age, 104, 108, Ink.Dim); c.Text("BATS " + (p.Bats == 'S' ? "BOTH" : p.Bats == 'L' ? "LEFT" : "RIGHT") + "   THROWS " + (p.Throws == 'L' ? "LEFT" : "RIGHT"), 104, 120, Ink.Dim);
            if (p.CartOffset >= 0 && s.Lg.Custom == null) c.TextR("ON THE ORIGINAL CARTRIDGE", 540, 120, Ink.Gold); string[] h; string[][] rows;
            if (!p.IsPitcher) { Bar(c, "CONTACT", Ratings.Contact(p), 104, 140); Bar(c, "POWER", Ratings.Power(p), 104, 154); Bar(c, "SPEED", Ratings.SpeedNo(p), 330, 140); Bar(c, "OVERALL", Ratings.Overall(p), 330, 154); c.Text("PLAYS " + LineupScreen.PosList(p), 104, 170, Ink.Dim); h = new string[] { "G", "AB", "R", "H", "2B", "3B", "HR", "RBI", "SB", "AVG", "OPS" }; rows = new string[][] { Bat(s.Bat[who]), Bat(p.RealBat), Bat(s.PostBat[who]) }; }
            else { Bar(c, "VELOCITY", Ratings.Velocity(p), 104, 140); Bar(c, "BREAK", Ratings.Break(p), 104, 154); Bar(c, "STAMINA", Ratings.Stamina(p), 330, 140); Bar(c, "OVERALL", Ratings.Overall(p), 330, 154); h = new string[] { "G", "GS", "W", "L", "SV", "IP", "H", "BB", "SO", "ERA", "WHIP" }; rows = new string[][] { Pit(s.Pit[who]), Pit(p.RealPit), Pit(s.PostPit[who]) }; }
            float[] x = p.IsPitcher ? new float[] { 210, 236, 260, 284, 308, 356, 386, 414, 444, 492, 540 } : new float[] { 218, 250, 278, 306, 334, 362, 390, 422, 450, 492, 540 }; c.Rect(96, 186, 448, 13, Ink.Bar); for (int i = 0; i < 11; i++) c.TextR(h[i], x[i], 189, Ink.Gold); string[] nm = { "SEASON", s.Lg.Custom != null ? "CARD" : "REAL " + s.Lg.Year, "PLAYOFFS" }; int n = s.Post.Count > 0 ? 3 : 2; for (int k = given != null ? 1 : 0; k < n; k++) { c.Text(nm[k], 104, 206 + k * 16, k == 1 ? Ink.Blue : Ink.Text); for (int i = 0; i < 11; i++) c.TextR(rows[k][i], x[i], 206 + k * 16, k == 1 ? Ink.Blue : Ink.Text); }
            c.Text("In-game name: " + Name(p), 104, 268, Ink.Dim); Footer(c, "back", "CLOSE"); if (active && (Back() || Nav.Ok || In.Click)) A.Pop();
        }
        static string Name(Player p) { string s = ""; for (int i = 1; i < 7; i++) { int g = p.Card[i]; s += g < 10 ? (char)('0' + g) : g < 0x24 ? (char)('A' + g - 10) : g >= 0x28 && g < 0x42 ? (char)('a' + g - 0x28) : g == 0x25 ? '.' : ' '; } return s; }
        static string[] Bat(BatLine b) { return new string[] { b.G + "", b.AB + "", b.R + "", b.H + "", b.D + "", b.T + "", b.HR + "", b.RBI + "", b.SB + "", Fmt.Avg(b.Avg), Fmt.Avg2(b.Ops) }; }
        static string[] Pit(PitLine b) { return new string[] { b.G + "", b.GS + "", b.W + "", b.L + "", b.SV + "", b.IpText, b.H + "", b.BB + "", b.SO + "", Fmt.Era(b.Era), Fmt.Era(b.Whip) }; }
    }

    sealed class TradeScreen : Screen
    {
        int side, selA, selB, topA, topB, other = -1; int give = -1, get = -1; Season S { get { return A.Season; } }
        public TradeScreen() { } public TradeScreen(int club) { other = club; }
        public override void Enter(App a) { base.Enter(a); if (other < 0) other = (S.UserTeam + 1) % 26; }
        /// <summary>A trade in a shared season: with the computer at once, with another manager after his answer. Both only while connected.</summary>
        void Shared(Player g, Player w, Manager man)
        {
            SharedLeague l = A.Net.League; string why; if (!A.Net.Synced) { A.Snd.Bad(); A.Note("TRADES NEED THE CONNECTION"); return; } if (man != null) { if (l.OfferOk(man.Member, g.Index, w.Index, out why) && l.Offer(man.Member, g.Index, w.Index)) { A.Net.Renew(); A.Net.Save(); A.Snd.Ok(); A.Note(man.Name + " GETS YOUR OFFER"); } else { A.Snd.Bad(); A.Note(why == "" ? "THAT IS NOT POSSIBLE NOW" : why); } return; }
            if (l.TradeOk(g.Index, w.Index, out why)) { l.Trade(g.Index, w.Index); A.Net.Renew(); A.SaveSeason(); A.Snd.Ok(); A.Note("DEAL! " + w.Name + " IS YOURS"); } else { A.Snd.Bad(); A.Note(why != "" ? why : S.Lg.Teams[other].Nick + " SAY NO"); }
        }
        List<Player> R(int t) { List<Player> l = new List<Player>(S.Lg.Teams[t].Roster); l.Sort(delegate(Player a, Player b) { return S.TradeValue(b).CompareTo(S.TradeValue(a)); }); return l; }
        public override void Frame(Canvas c, bool active)
        {
            Manager man = S.Shared == null ? null : A.Net.ManagerOf(other); Header(c, "TRADE", man != null ? "OFFER FOR " + man.Name : "ONE PLAYER FOR ONE PLAYER"); if (active) { if (Nav.Left && side == 1) { side = 0; A.Snd.Move(); } if (Nav.Right && side == 0) { side = 1; A.Snd.Move(); } int o = Page(other, 26); if (o != other) { if (o == S.UserTeam) o = (o + (Nav.PageDown ? 1 : 25)) % 26; other = o; selB = 0; get = -1; } }
            List<Player> a = R(S.UserTeam), b = R(other); if (active) { if (side == 0) selA = Move(selA, a.Count, false); else selB = Move(selB, b.Count, false); } int ha = List(c, active, a, S.UserTeam, 8, 0, ref selA, ref topA, give), hb = List(c, active, b, other, 324, 1, ref selB, ref topB, get);
            Footer(c, "ok", "OFFER / ASK FOR", "page", "OTHER TEAM", "alt2", "PLAYER CARD", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) { if (side == 0) ha = selA; else hb = selB; } if (Nav.Alt2) { A.Push(new CardScreen((side == 0 ? a[selA] : b[selB]).Index)); return; }
            if (ha >= 0) { give = give == a[ha].Index ? -1 : a[ha].Index; A.Snd.Move(); } if (hb >= 0) { get = get == b[hb].Index ? -1 : b[hb].Index; A.Snd.Move(); }
            if (give >= 0 && get >= 0)
            {
                Player g = S.P(give), w = S.P(get); give = get = -1; string body = "You send   " + g.Name + " (" + Ratings.Overall(g) + ")\nYou get    " + w.Name + " (" + Ratings.Overall(w) + ")"; if (g.IsPitcher != w.IsPitcher) { A.Snd.Bad(); A.Note("TRADE A PITCHER FOR A PITCHER, OR A HITTER FOR A HITTER"); return; } int left = 0; foreach (Player p in S.Lg.Teams[other].Roster) if (p.PosText == w.PosText) left++;
                if (man != null) body += "\n" + man.Name + " decides about it.";
                A.Push(new Ask("MAKE THIS OFFER?", body, new string[] { "OFFER IT", "FORGET IT" }, delegate(int r) { if (r != 0) return; if (S.Shared != null) { Shared(g, w, man); return; } if (S.WouldAccept(g, w)) { S.Trade(g, w); A.SaveSeason(); A.Snd.Ok(); A.Note("DEAL! " + w.Name + " IS YOURS"); } else { A.Snd.Bad(); A.Note(S.Lg.Teams[other].Nick + " SAY NO: THEY WANT MORE FOR " + w.Last); } }));
            }
        }
        int List(Canvas c, bool active, List<Player> l, int team, float x, int me, ref int sel, ref int top, int mark)
        {
            Team t = S.Lg.Teams[team]; c.Panel(x, 30, 308, 310, t.FullName.ToUpperInvariant()); c.TextR("AGE OVR", x + 302, 34, Ink.Dim); int vis = 22, hit = -1; top = Math.Max(0, Math.Min(Math.Max(Math.Min(top, sel), sel - vis + 1), Math.Max(0, l.Count - vis)));
            for (int i = top; i < l.Count && i < top + vis; i++) { float y = 46 + (i - top) * 13; if (In.MouseMoved && c.Over(x + 2, y, 304, 13)) { side = me; sel = i; } int s = side == me ? sel : -1; if (c.Row(i, ref s, x + 2, y, 304, 13) && active) hit = i; Player p = l[i]; if (p.Index == mark) c.Box(x + 2, y, 304, 13, Ink.Gold); c.Text(Fmt.Pad(p.PosText, 3), x + 8, y + 3, Ink.Gold); c.Text(Fmt.Name(p, 20), x + 34, y + 3, Ink.Text); c.TextR(p.IsPitcher ? Fmt.Era(S.Pit[p.Index].Era) : Fmt.Avg(S.Bat[p.Index].Avg), x + 234, y + 3, Ink.Dim); c.TextR(p.Age.ToString(), x + 266, y + 3, Ink.Dim); c.TextR(Ratings.Overall(p).ToString(), x + 300, y + 3, Ink.Text); } return hit;
        }
    }

    sealed class PlayoffScreen : Screen
    {
        int sel; public override void Frame(Canvas c, bool active)
        {
            Season s = A.Season; Header(c, "POSTSEASON " + s.Lg.Year, s.SeasonOver ? "FINAL" : Fmt.Date(s.TodayDate)); List<BoxScore> all = new List<BoxScore>(); int n = 0; foreach (Series q in s.Post) n += q.Games.Count; if (active) sel = Move(sel, n, true); int k = 0, hit = -1, ties = 0; float y = 32;
            // one-game tiebreakers in a small row on top, then the league series side by side, then the World Series
            foreach (Series q in s.Post) if (q.Need == 1)
                {
                    float x = 8 + ties % 4 * 157; if (ties > 0 && ties % 4 == 0) y += 38; ties++; c.Panel(x, y, 153, 34, q.Name); foreach (BoxScore b in q.Games) { if (c.Row(k, ref sel, x + 3, y + 17, 147, 13) && active) hit = k; c.Text(HubScreen.Score(s, b), x + 9, y + 20, Ink.Text); all.Add(b); k++; }
                }
            if (ties > 0) y += 38; float step = ties == 0 ? 14 : ties <= 4 ? 13 : 11, ht = 36 + 7 * step; int col = 0;
            foreach (Series q in s.Post)
            {
                if (q.Need == 1) continue; Team h = s.Lg.Teams[q.High], l = s.Lg.Teams[q.Low]; bool ws = q.Name == "WORLD SERIES"; if (ws) { y += ht + 4; col = 0; } float w = ws ? 624 : 310, x = 8 + col++ * 314; c.Panel(x, y, w, ht, q.Name); if (q.Done) c.TextR(s.Lg.Teams[q.Winner].Nick.ToUpperInvariant() + " WIN", x + w - 8, y + 4, Ink.Green);
                TeamChip(c, h, x + 10, y + 21); c.Text(h.Nick.ToUpperInvariant() + " " + q.HighW, x + 24, y + 21, Ink.Text); TeamChip(c, l, x + w / 2, y + 21); c.Text(l.Nick.ToUpperInvariant() + " " + q.LowW, x + w / 2 + 14, y + 21, Ink.Text);
                for (int i = 0; i < q.Games.Count; i++) { BoxScore b = q.Games[i]; float yy = y + 34 + i * step; if (c.Row(k, ref sel, x + 4, yy, w - 8, step - 1) && active) hit = k; c.Text("GAME " + (i + 1) + "  " + HubScreen.Score(s, b), x + 12, yy + (step - 8) / 2, Ink.Text); if (ws) { string win = "", lose = ""; foreach (PitEntry e in b.Pit[b.WinnerSide]) if (e.Dec == 'W') win = s.P(e.Player).Last; foreach (PitEntry e in b.Pit[1 - b.WinnerSide]) if (e.Dec == 'L') lose = s.P(e.Player).Last; c.Text("W " + win + "  L " + lose, x + 250, yy + (step - 8) / 2, Ink.Dim); } all.Add(b); k++; }
            }
            if (s.SeasonOver) { int w = s.Post[s.Post.Count - 1].Winner; c.TextC(s.Lg.Teams[w].FullName.ToUpperInvariant() + " ARE WORLD CHAMPIONS", 320, Math.Max(330, Math.Min(336, y + ht + 3)), Ink.Gold); }
            Footer(c, "ok", "BOX SCORE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok && n > 0) hit = sel; if (hit >= 0) { A.Snd.Ok(); A.Push(new BoxScreen(all, hit)); }
        }
    }

    sealed class BoxScreen : Screen
    {
        readonly List<BoxScore> list; int at; readonly League given; public BoxScreen(List<BoxScore> l, int i) { list = l; at = i; }
        /// <summary>An exhibition. played: its console, for a save state; null: none.</summary>
        public BoxScreen(BoxScore b, League lg, CartGame played) { list = new List<BoxScore>(); list.Add(b); given = lg; game = played; } readonly CartGame game; string saved;
        /// <summary>The console has come to the end of the game (a game whose rest was simulated has not).</summary>
        bool CanSave { get { return game != null && game.M.Ram[0x22] >= 0x12 && !game.M.Jammed; } }
        /// <summary>The runs by inning and the totals, 48 high.</summary>
        public static void Head(Canvas c, BoxScore b, Team[] t, float top)
        {
            c.Panel(8, top, 624, 48); int n = Math.Max(9, Math.Max(b.Line[0].Count, b.Line[1].Count)), show = Math.Min(n, 15), from = n - show; for (int i = 0; i < show; i++) c.TextR((from + i + 1).ToString(), 240 + i * 20, top + 4, Ink.Dim); string[] rhe = { "R", "H", "E" }; for (int i = 0; i < 3; i++) c.TextR(rhe[i], 562 + i * 30, top + 4, Ink.Gold);
            for (int s = 0; s < 2; s++) { float y = top + 17 + s * 14; bool w = b.Runs[s] > b.Runs[1 - s]; c.Rect(16, y, 5, 8, Ink.Rgb(t[s].Rgb1)); c.Rect(21, y, 3, 8, Ink.Rgb(t[s].Rgb2)); c.Text(t[s].FullName.ToUpperInvariant(), 30, y, w ? Ink.Gold : Ink.Text); for (int i = 0; i < show && from + i < b.Line[s].Count; i++) c.TextR(b.Line[s][from + i] < 0 ? "X" : b.Line[s][from + i].ToString(), 240 + i * 20, y, Ink.Text); c.TextR(b.Runs[s].ToString(), 562, y, w ? Ink.Gold : Ink.Text); c.TextR(b.Hits[s].ToString(), 592, y, Ink.Text); c.TextR(b.Errors[s].ToString(), 622, y, Ink.Text); }
        }
        static readonly string[] BH = { "AB", "R", "H", "2B", "3B", "HR", "RBI", "BB", "SO", "PIT" }, PH = { "IP", "H", "R", "ER", "BB", "SO", "PIT" }; static readonly float[] BX = { 122, 136, 150, 170, 190, 210, 238, 258, 278, 305 }, PX = { 172, 190, 206, 226, 248, 270, 305 };
        public override void Frame(Canvas c, bool active)
        {
            League lg = given ?? A.Season.Lg; BoxScore b = list[at]; Team[] t = { lg.Teams[b.Away], lg.Teams[b.Home] }; Header(c, t[0].Abbr + " AT " + t[1].Abbr, given == null ? Fmt.Date(A.Season.DateOf(b.Day)) : "EXHIBITION"); Head(c, b, t, 28); bool pitches = b.Counted;
            for (int s = 0; s < 2; s++)
            {
                float x = 8 + s * 314; c.Panel(x, 80, 310, 260, Canvas.Cut(t[s].Nick.ToUpperInvariant(), 9)); for (int i = 0; i < 10; i++) c.TextR(BH[i], x + BX[i], 84, Ink.Dim); int bats = b.Bat[s].Count; float step = Math.Min(11, 222f / Math.Max(1, bats + b.Pit[s].Count)); float y = 97; int last = -1;
                foreach (BatEntry e in b.Bat[s]) { Player p = lg.Players[e.Player]; BatLine l = e.Line; bool sub = e.At == Pos.DH && (!b.DH || e.Order == last); last = e.Order; int[] v = { l.AB, l.R, l.H, l.D, l.T, l.HR, l.RBI, l.BB, l.SO, e.Pitches }; c.Text(Canvas.Cut(p.Last, 9), x + 6, y, Ink.Text); c.Text(sub ? "PH" : League.PosName(e.At), x + 82, y, Ink.Dim); for (int i = 0; i < 10; i++) c.TextR(i == 9 && !pitches ? "-" : v[i].ToString(), x + BX[i], y, v[i] == 0 ? Ink.Dim : i == 9 ? Ink.Blue : Ink.Text); y += step; }
                y = 340 - 4 - b.Pit[s].Count * step - 13; c.Rect(x + 1, y, 308, 12, Ink.Bar); c.Text("PITCHING", x + 6, y + 2, Ink.Gold); for (int i = 0; i < 7; i++) c.TextR(PH[i], x + PX[i], y + 2, Ink.Dim); y += 14; foreach (PitEntry e in b.Pit[s]) { string d = e.Dec == ' ' ? "" : " (" + e.Dec + ")"; c.Text(Canvas.Cut(lg.Players[e.Player].Last, 12) + d, x + 6, y, e.Dec == 'W' ? Ink.Green : e.Dec == 'L' ? Ink.Red : Ink.Text); PitLine l = e.Line; string[] v = { l.IpText, l.H + "", l.R + "", l.ER + "", l.BB + "", l.SO + "", pitches ? e.Pitches + "" : "-" }; for (int i = 0; i < 7; i++) c.TextR(v[i], x + PX[i], y, i == 6 ? Ink.Blue : Ink.Text); y += step; }
            }
            if (list.Count > 1) Footer(c, "page", "GAME " + (at + 1) + " OF " + list.Count, "back", "CLOSE"); else if (CanSave) Footer(c, "alt", saved == null ? "SAVE AS .NS7" : "SAVED: " + saved, "back", "CLOSE"); else Footer(c, "back", "CLOSE"); if (!active) return; at = Page(at, list.Count); if (Nav.Alt && CanSave) { Keep(b, t, lg); return; } if (Back() || Nav.Ok) A.Pop();
        }
        /// <summary>Writes the end of the game as a Nestopia save state, named like those of the stats site: VISITORS-at-HOME-date-time.ns7.</summary>
        void Keep(BoxScore b, Team[] t, League lg)
        {
            if (saved != null) { A.Snd.Move(); return; } try
            {
                Machine m = Ns7.Copy(game.M); for (int i = 0; i < 1200 && m.Ram[0x22] < 0x13 && !m.Jammed; i++) m.RunFrame(); for (int i = 0; i < 2; i++) { int k = lg.Custom != null ? b.TeamOf(i) : Array.IndexOf(Eight, t[i].Code); if (k >= 0) m.Ram[0x116 + i] = (byte)k; }
                byte[] d = Ns7.Write(m, lg.Custom != null ? lg.Custom.Crc : Ns7.Crc(A.Prg)); string dir = Path.Combine(A.SaveDir, "ns7"), n = Word(t[0].Nick) + "-at-" + Word(t[1].Nick) + "-" + DateTime.Now.ToString("yyyy-MM-dd-HH-mm", System.Globalization.CultureInfo.InvariantCulture) + ".ns7"; Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, n), d); saved = n; A.Snd.Ok(); A.Note("SAVED IN THE FOLDER SAVES/NS7");
            }
            catch (IOException e) { A.Snd.Bad(); A.Note(e.Message); } catch (UnauthorizedAccessException e) { A.Snd.Bad(); A.Note(e.Message); }
        }
        static readonly string[] Eight = { "CAL", "BOS", "DET", "MIN", "HOU", "NYN", "SLN", "SFN" };       // the clubs of the original cartridge, in its order
        static string Word(string s) { string r = ""; foreach (char q in s.ToUpperInvariant()) r += q >= 'A' && q <= 'Z' || q >= '0' && q <= '9' ? q : '-'; return r; }
    }
}

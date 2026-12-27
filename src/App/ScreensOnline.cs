using System;
using System.Collections.Generic;
using System.Text;
using RbiSeason.Game;
using RbiSeason.Net;

namespace RbiSeason.App
{
    /// <summary>First page of MULTIPLAYER: everything can be reached from here, with an explanation of the line that is chosen.</summary>
    sealed class OnlineScreen : Screen
    {
        sealed class Item { public string Text, Value = "", Help = ""; public Action Go; }
        readonly List<Item> items = new List<Item>(); int sel; string at = ""; double look; List<Online.Seat> seats = new List<Online.Seat>(); bool asked;
        public override void Enter(App a) { base.Enter(a); Resume(); A.Net.Prepare(); if (A.Net.HostHere) A.Net.StartServer(); }
        public override void Resume() { A.Season = null; A.Snd.Source = null; seats = A.Net.Seats(); look = 0; }
        void Add(string text, string value, string help, Action go) { items.Add(new Item { Text = text, Value = value, Help = help, Go = go }); }
        /// <summary>Does something for which the others must know my name.</summary>
        void Named(Action go) { if (A.Net.Name != "") { go(); return; } AskName(A, go); }
        public static void AskName(App a, Action then) { a.Push(new TextScreen("YOUR NAME", "The others see this name. 1 to 16 letters or numbers.", a.Net.Name, 16, Online.NameLetters, delegate(string s) { return s.Trim() == "" ? "TYPE A NAME FIRST" : ""; }, delegate(string s) { a.Net.Name = s; if (then != null) then(); })); }
        void Build()
        {
            items.Clear(); Online n = A.Net; bool relay = n.Relay != ""; string house = "\n\nThere is no relay address yet, so this works inside your house only. To play over the internet, choose CONNECTION.";
            foreach (Online.Seat s in seats) if (s.Game != null) { Online.Seat q = s; Add("CONTINUE AGAINST " + s.Game.Name, "", "Your game was not finished: " + s.Game.Text + ".\n\nYour friend chooses the same line on his PC, or JOIN A GAME with the code " + Wire.Show(s.Code) + ".", delegate { Named(delegate { n.Sit(q, false); }); }); break; }
            Add("PLAY A GAME ONLINE", "", "One game against a friend, with any two clubs.\n\nYou get a short code. Your friend chooses JOIN A GAME on his PC and types it. That is all." + (relay ? "" : house), delegate { Named(n.HostGame); });
            Add("JOIN A GAME", "", "A friend has told you a code, for one game or for a league.\n\nType it here." + (relay ? "" : house), delegate { Named(Join); });
            int k = 0; foreach (Lan.Found f in Lan.Seen()) if (!n.Own(f) && k++ < 5) { Lan.Found q = f; Add("JOIN " + Canvas.Cut(f.Host == "" ? f.Name : f.Host, 16), f.Kind == "LEAGUE" ? "LEAGUE" : "IN THIS HOUSE", (f.Kind == "LEAGUE" ? "The league " + f.Name : "A game") + " on another PC in this house.\n\nNo code is needed.", delegate { Named(delegate { n.Enter(q.Code, q.Address); }); }); }
            Add("SEASONS WITH FRIENDS", "", "A whole season in one league, and every manager has his own club.\n\nYou play or simulate your games of the week, one at a time, then you advance. When all have advanced, the next week begins. This also works offline.", delegate { Named(delegate { A.Push(new SeasonsScreen()); }); });
            Add("YOUR NAME", n.Name == "" ? "-" : n.Name, "The name that the others see.", delegate { AskName(A, null); });
            Add("CONNECTION", relay ? "" : "NOT SET UP", "The address of the relay (the meeting place on the internet), direct connections, and this PC as the meeting place for your house.", delegate { A.Push(new ConnectScreen()); });
            Add("BACK", "", "Back to the title page.", A.Pop);
        }
        void Join() { CodePage(A); }
        public static void CodePage(App a)
        {
            a.Push(new TextScreen("JOIN WITH A CODE", "Type the code that your friend has told you. It has 6 or 8 characters.", "", 8, Online.CodeLetters, delegate(string s) { return s.Length < 6 || s.Length == 7 ? "THE CODE HAS 6 OR 8 CHARACTERS" : !Wire.Good(s) ? "THERE IS A TYPING MISTAKE IN THIS CODE" : ""; }, delegate(string s)
            { if (!a.Net.Enter(s, a.Net.AddressOf(s))) a.Push(new Ask("NO WAY TO THIS CODE", "Nobody in this house has it, and there is no relay\naddress for the internet yet.", new string[] { "TYPE THE ADDRESS", "BACK" }, delegate(int r) { if (r == 0) a.Push(new ConnectScreen()); })); }) { Code = true });
        }
        public override void Frame(Canvas c, bool active)
        {
            if (A.Time > look) { look = A.Time + 3; Lan.Look(); A.Net.Reread(); } Build(); int was = items.FindIndex(delegate(Item i) { return i.Text == at; }); if (was >= 0) sel = was;       // a game that is found in the house must not push the choice away
            Header(c, "MULTIPLAYER", A.Net.Name == "" ? null : A.Net.Name); c.Panel(8, 34, 290, items.Count * 20 + 12); if (active) sel = Move(sel, items.Count, true); sel = Math.Min(sel, items.Count - 1); int hit = -1;
            for (int i = 0; i < items.Count; i++) { float y = 40 + i * 20; if (c.Row(i, ref sel, 10, y, 286, 19) && active) hit = i; c.Text(items[i].Text, 20, y + 6, i == sel ? Ink.White : Ink.Text); if (items[i].Value != "") c.TextR(items[i].Value, 290, y + 6, Ink.Gold); } at = items[sel].Text;
            c.Panel(306, 34, 326, 176, items[sel].Text); Pages.Say(c, items[sel].Help, 316, 56, 38, Ink.Text);
            c.Panel(306, 218, 326, 120, "GOOD TO KNOW"); Pages.Say(c, "Every player needs his own copy of this program and his own cartridge file. Only button presses, results and lineups are sent, never anything from the cartridge.", 316, 238, 38, Ink.Dim);
            Footer(c, "ok", "SELECT", "back", "BACK"); if (!active) return; if (!asked) { asked = true; if (A.Net.Name == "") { AskName(A, null); return; } } if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel; if (hit >= 0) { A.Snd.Ok(); items[hit].Go(); }
        }
    }

    /// <summary>Small things that several of these pages draw.</summary>
    static class Pages
    {
        /// <summary>Running text with line breaks; returns the y below it.</summary>
        public static float Say(Canvas c, string t, float x, float y, int w, uint ink) { foreach (string p in t.Split('\n')) { if (p == "") { y += 6; continue; } foreach (string l in HubScreen.Wrap(p, w)) { c.Text(l.TrimStart(), x, y, ink); y += 11; } } return y; }
        /// <summary>A code in large letters.</summary>
        public static void Code(Canvas c, string code, float mid, float y, float k) { string s = Wire.Show(code); c.Rect(mid - s.Length * 4 * k - 10, y - 7, s.Length * 8 * k + 20, 8 * k + 14, 0xFF000000); c.Box(mid - s.Length * 4 * k - 10, y - 7, s.Length * 8 * k + 20, 8 * k + 14, Ink.Gold); c.TextC(s, mid, y, Ink.White, k); }
        public static string Dots(double t) { return new string('.', (int)(t * 2) % 4).PadRight(3); }
        /// <summary>NOW, 5 MINUTES AGO, 2 DAYS AGO.</summary>
        public static string Ago(DateTime t) { if (t == DateTime.MinValue) return "NEVER"; double m = (DateTime.UtcNow - t).TotalMinutes; if (m < 2) return "JUST NOW"; if (m < 90) return (int)m + " MIN AGO"; if (m < 48 * 60) return (int)(m / 60) + " HOURS AGO"; return (int)Math.Min(9999, m / 1440) + " DAYS AGO"; }
        /// <summary>last seen 2 days ago</summary>
        public static string Seen(DateTime t) { return t == DateTime.MinValue ? "not seen yet" : "last seen " + Ago(t).ToLowerInvariant(); }
        public static string[] Games = { "PLAY LIVE, ELSE PUT ASIDE", "PLAY LIVE ALWAYS", "SIMULATE WHEN SOMEBODY IS AHEAD" };
        public static string Apart(int d) { return d <= 0 ? "NO LIMIT" : d + " DAYS"; }
    }

    /// <summary>
    /// Text entry. Keyboard: just type (Ctrl+V pastes), ENTER is done, ESC goes back; the arrow keys go to the letters on the screen, then ENTER presses the marked one. Controller and mouse: the letters on the screen.
    /// </summary>
    sealed class TextScreen : Screen
    {
        readonly string title, help, letters; public string Extra = "";       /* characters that can be typed or pasted, but have no key on the screen */ readonly int max; readonly Func<string, string> check; readonly Action<string> done; string value, wrong = ""; int sel; bool arrows, marked; public bool Code; public string[] Parts = new string[0]; const int Per = 11;
        public TextScreen(string title, string help, string value, int max, string letters, Func<string, string> check, Action<string> done) { this.title = title; this.help = help; this.value = value; this.max = max; this.letters = letters; this.check = check; this.done = done; }
        public override bool Keeps { get { return true; } }
        public override void Enter(App a) { base.Enter(a); a.Typed.Length = 0; marked = value != ""; }
        int Keys { get { return letters.Length + Parts.Length + 2; } }       // the letters, whole pieces, DELETE, DONE
        void Put(string s) { if (marked) value = ""; marked = false; foreach (char q in s) { char k = letters.IndexOf(q) >= 0 || Extra.IndexOf(q) >= 0 ? q : letters.IndexOf(char.ToUpperInvariant(q)) >= 0 ? char.ToUpperInvariant(q) : char.ToLowerInvariant(q); if (letters.IndexOf(k) < 0 && Extra.IndexOf(k) < 0) { if (!Code || q != '-' && q != ' ') wrong = "THIS CHARACTER CANNOT BE USED"; continue; } if (value.Length >= max) { A.Snd.Bad(); return; } value += k; wrong = ""; } }
        void Delete() { marked = false; if (value.Length > 0) { value = value.Substring(0, value.Length - 1); A.Snd.Move(); } else A.Snd.Bad(); wrong = ""; }
        void Finish() { wrong = check == null ? "" : check(value); if (wrong != "") { A.Snd.Bad(); return; } A.Snd.Ok(); if (Code && !Seen()) { until = In.Now + 2; return; } Go(); }
        void Go() { string v = value; until = 0; A.Pop(); done(v); } double until, look; bool Seen() { foreach (Lan.Found f in Lan.Seen()) if (f.Code == value) return true; return false; }
        void Press(int k) { if (k < letters.Length) { A.Snd.Move(); Put(letters[k].ToString()); } else if (k < letters.Length + Parts.Length) { A.Snd.Move(); Put(Parts[k - letters.Length]); } else if (k == Keys - 2) Delete(); else Finish(); }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, title, null); c.Text(help, 20, 36, Ink.Text); float k = value.Length > 34 ? 1 : 2; bool caret = (int)(A.Time * 2) % 2 == 0;
            c.Rect(20, 52, 600, 34, 0xFF000000); c.Box(20, 52, 600, 34, Ink.Gold); if (Code) { string s = value.PadRight(value.Length > 6 ? 8 : 6, '_'); c.TextC(s.Substring(0, s.Length / 2) + "-" + s.Substring(s.Length / 2), 320, 61, Ink.White, 2); } else { if (marked) c.Rect(28, 58, value.Length * 8 * k + 4, 21, Ink.Sel); c.Text(value + (caret && !marked ? "_" : ""), 30, k > 1 ? 61 : 65, Ink.White, k); }       // a text that is marked goes away when one types
            c.TextR(value.Length + "/" + max, 612, 92, Ink.Dim); if (wrong != "") c.Text(wrong, 20, 92, Ink.Red); if (Code && In.Now > look) { look = In.Now + (until > 0 ? .1 : 2); Lan.Look(); }       // a friend in the house may have made his room while this page was open: look once more before anybody says that there is none
            if (until > 0) { c.Text("LOOKING FOR IT" + Pages.Dots(A.Time), 20, 92, Ink.Gold); if (active && (Seen() || In.Now > until)) { Go(); return; } if (active && Back()) until = 0; active = false; } int hit = -1, n = letters.Length; float top = 108;
            for (int i = 0; i < n; i++) { float x = 32 + i % Per * 53, y = top + i / Per * 28; if (Key(c, i, letters[i] == ' ' ? "SPACE" : letters[i].ToString(), x, y, 50, letters[i] == ' ' ? 1 : 2, active)) hit = i; }
            float yy = top + (n + Per - 1) / Per * 28 + 6, xx = 32; for (int i = n; i < Keys; i++) { string t = i < n + Parts.Length ? Parts[i - n] : i == Keys - 2 ? "DELETE" : "DONE"; float w = Math.Max(103, t.Length * 8 + 16); if (Key(c, i, t, xx, yy, w, 1, active)) hit = i; xx += w + 3; }
            bool pad = In.PadLast || In.Scripted; if (pad) Footer(c, "ok", "TYPE THE LETTER", "alt2", "DELETE", "alt", "DONE", "back", "BACK"); else Footer(c, "ENTER", arrows ? "PRESS THE MARKED ONE" : "DONE", "CTRL+V", "PASTE", "ESC", "BACK"); if (!active) return;
            int o = sel; int row = sel < n ? sel / Per : -1, col = sel < n ? sel % Per : -1, rows = (n + Per - 1) / Per; if (Nav.Right) sel = (sel + 1) % Keys; if (Nav.Left) sel = (sel + Keys - 1) % Keys;
            if (Nav.Down) sel = row < 0 ? Math.Min(n - 1, (sel - n) * 2) : row == rows - 1 ? n + Math.Min(Keys - n - 1, col / 2) : sel + Per < n ? sel + Per : n + Math.Min(Keys - n - 1, col / 2); if (Nav.Up) sel = row < 0 ? Math.Min(n - 1, (rows - 1) * Per + Math.Min(Per - 1, (sel - n) * 2)) : row == 0 ? n + Math.Min(Keys - n - 1, col / 2) : sel - Per; if (sel != o) { A.Snd.Move(); arrows = true; }
            foreach (char q in A.Typed.ToString()) { if (q == '\r') { if (arrows) Press(sel); else Finish(); if (A.Top != this) return; } else if (q == '\b') Delete(); else if (q == 27) { A.Snd.Back(); A.Pop(); return; } else if (q == 22) { arrows = false; Put(Clip()); } else if (q >= ' ') { arrows = false; if (q != ' ' || letters.IndexOf(' ') >= 0 || Extra.IndexOf(' ') >= 0) { A.Snd.Move(); Put(q.ToString()); } } }
            if (hit >= 0) { Press(hit); return; } if (In.RightClick) { A.Snd.Back(); A.Pop(); return; } if (!pad) return;       // with the keyboard the same keys are letters
            if (Nav.Ok) { Press(sel); return; } if (Nav.Alt2) { Delete(); return; } if (Nav.Alt) { Finish(); return; } if (Nav.Back) { A.Snd.Back(); A.Pop(); }
        }
        bool Key(Canvas c, int i, string t, float x, float y, float w, float k, bool active) { if (In.MouseMoved && c.Over(x, y, w, 25)) { sel = i; arrows = false; } c.Rect(x, y, w, 25, i == sel ? Ink.Sel : i >= Keys - 2 ? Ink.Line : Ink.Panel); c.Box(x, y, w, 25, i == sel ? Ink.Gold : Ink.Line); c.TextC(t, x + w / 2, y + (k > 1 ? 5 : 9), i == Keys - 1 ? Ink.Gold : Ink.Text, k); return active && c.Clicked(x, y, w, 25); }
        static string Clip() { try { string s = System.Windows.Forms.Clipboard.GetText(); return s.Length > 300 ? s.Substring(0, 300) : s.Trim(); } catch (System.Runtime.InteropServices.ExternalException) { return ""; } catch (System.Threading.ThreadStateException) { return ""; } }
    }

    /// <summary>Address of the relay, direct connection, this PC as the meeting place.</summary>
    sealed class ConnectScreen : Screen
    {
        int sel; Room probe; string found = ""; uint foundInk; double until; static readonly string[] Help = {
            "The relay is a small program on the internet where the players' PCs meet. One of you sets it up once (see README) and gives the address to the others: it is in the file relay.txt in the folder data, so it also travels with the game folder. A relay with a key: paste address, blank and key.",
            "Asks the relay whether it is there and whether it speaks the same language as this program.",
            "ON: the PCs also try to reach each other without the relay, which makes live games quicker. The other player's PC then learns your internet address.\n\nOFF: everything goes through the relay.",
            "ON: this PC is the meeting place for the games and leagues that you begin. Good for one house: the others see your game in their MULTIPLAYER list. Windows may ask once whether it may be reached in the private network.\n\nThis PC must be on while the others play or bring their leagues up to date.",
            "Back." };
        public override void Leave() { if (probe != null) probe.Dispose(); probe = null; A.Net.Idle(); }
        public override void Frame(Canvas c, bool active)
        {
            Online n = A.Net; string[] t = { "RELAY ADDRESS", "TRY THE RELAY", "DIRECT CONNECTION", "HOST ON THIS PC", "BACK" }, v = { n.Relay == "" ? "NONE" : Short(n.Relay, 48), "", n.Direct ? "ON" : "OFF", n.HostHere ? "ON" : "OFF", "" };
            Header(c, "CONNECTION", null); c.Panel(20, 34, 600, 112); if (active) sel = Move(sel, 5, true); int hit = -1; for (int i = 0; i < 5; i++) { float y = 40 + i * 20; if (c.Row(i, ref sel, 24, y, 592, 19) && active) hit = i; c.Text(t[i], 36, y + 6, i == sel ? Ink.White : Ink.Text); if (v[i] != "") c.TextR(i == sel && (i == 2 || i == 3) ? Canvas.ArrowL + " " + v[i] + " " + Canvas.Arrow : v[i], 606, y + 6, i == 0 && n.Relay == "" ? Ink.Red : Ink.Gold); }
            if (probe != null) { probe.Poll(); if (probe.State == RoomState.Refused) { bool ok = probe.ErrorCode == 1; Found(ok ? "THE RELAY ANSWERS. EVERYTHING IS READY." : probe.Problem, ok ? Ink.Green : Ink.Red); } else if (probe.State == RoomState.Offline && probe.Problem != "" || A.Time > until) Found(probe.Problem == "" ? "THE RELAY DOES NOT ANSWER" : probe.Problem, Ink.Red); else { found = "ASKING" + Pages.Dots(A.Time); foundInk = Ink.Gold; } }
            if (found != "") c.TextR(found, 606, 66, foundInk); c.Panel(20, 154, 600, 98, t[sel]); Pages.Say(c, Help[sel], 32, 174, 71, Ink.Text);
            c.Panel(20, 260, 600, 78, "THIS PC"); if (n.Server == null) Pages.Say(c, n.Relay == "" ? "Without a relay address you can play inside your house: choose PLAY A GAME ONLINE, and the others find it in their MULTIPLAYER list." : "Not a meeting place at the moment.", 32, 280, 71, Ink.Dim);
            else { c.Text("The others in this house find your games by themselves. If not, they", 32, 280, Ink.Text); c.Text("type one of these as RELAY ADDRESS:", 32, 291, Ink.Text); string[] a = n.Server.Addresses; for (int i = 0; i < a.Length && i < 4; i++) c.Text(Short(a[i], 34), 32 + i % 2 * 290, 308 + i / 2 * 12, Ink.Gold); if (a.Length == 0) c.Text("NO NETWORK", 32, 308, Ink.Red); }
            Footer(c, "ok", sel == 2 || sel == 3 ? "CHANGE" : "SELECT", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel; bool turn = hit >= 0 || Nav.Left || Nav.Right; if (!turn) return;
            if (sel == 2) { A.Snd.Move(); n.Direct = !n.Direct; return; } if (sel == 3) { A.Snd.Move(); n.HostHere = !n.HostHere; if (n.HostHere) { if (!n.StartServer()) n.HostHere = false; } else n.Idle(); return; } if (hit < 0) return; A.Snd.Ok();
            if (sel == 0) A.Push(new TextScreen("RELAY ADDRESS", "For example  rbi-relay.yourname.workers.dev  or  192.168.1.5", Bare(n.Relay), 100, "abcdefghijklmnopqrstuvwxyz0123456789.-:/_", delegate(string s) { string key; return s.Trim() == "" || Online.Parted(s, out key) != "" ? "" : "THIS IS NOT A COMPLETE ADDRESS"; }, delegate(string s) { n.SetRelay(s); found = ""; }) { Parts = new string[] { ".workers.dev", "192.168." }, Extra = " ABCDEFGHIJKLMNOPQRSTUVWXYZ!#$%&()*+,;=?@[]^{|}~'\"" });
            else if (sel == 1) { n.Reread(); if (n.Relay == "") { A.Snd.Bad(); Found("THERE IS NO ADDRESS YET", Ink.Red); return; } if (probe != null) probe.Dispose(); probe = n.Probe(); until = A.Time + 9; } else A.Pop();
        }
        void Found(string s, uint ink) { found = s; foundInk = ink; if (probe != null) probe.Dispose(); probe = null; }
        static string Bare(string a) { return a.StartsWith("wss://") ? a.Substring(6) : a; }
        public static string Short(string s, int n) { return s.Length <= n ? s : s.Substring(0, n - 3) + "..."; }
    }

    /// <summary>The table of a live game: clubs, men, rules, and both managers' READY. All of it is in Online.Table; this page only shows and changes it.</summary>
    sealed class LobbyScreen : Screen
    {
        int sel; readonly Squad squad = new Squad(); readonly bool ready; bool readied; readonly List<string> rows = new List<string>(); uint kept;
        /// <summary>The table this page is for: a page of an older table leaves the new one alone.</summary>
        public Meet Table { get; private set; }
        public LobbyScreen(bool ready) { this.ready = ready; }
        Meet T { get { return A.Net.Table == Table ? Table : null; } }
        public override void Enter(App a) { base.Enter(a); Table = a.Net.Table; First(); }
        public override void Leave() { if (T != null) A.Net.LeaveTable(); }
        public override void Resume() { A.Snd.Source = null; if (T != null && T.League && !A.Net.Played) { Staff u = Usual(); T.Mine.Nine[0] = u.Nine[0]; T.Mine.Nine[1] = u.Nine[1]; T.Changed(); } }
        Staff Usual() { Matchup m = Online.Game(A.Season, T.Kind, T.A, T.B); return Dressing.Usual(A.Season, A.Season.UserTeam, m != null ? m.DH : T.DH, m != null ? m.Day : A.Season.Today); }
        /// <summary>My usual men, or my club of last time.</summary>
        void First()
        {
            if (T.League) { T.Mine.Set(Usual()); T.Changed(); return; } Season s = A.Net.Clubs; string code = A.Cfg.Get("mpclub", T.Host ? "MIN" : "SLN"); int k = -1; foreach (Team t in s.Lg.Teams) if (t.Code == code) k = t.Index; T.Mine.Set(new Staff { Club = k < 0 ? 0 : k }); T.DH = s.Lg.Teams[k < 0 ? 0 : k].League == "AL"; T.Changed();
        }
        void Club(int club) { T.Mine.Set(new Staff { Club = club }); T.Changed(); A.Cfg.Set("mpclub", A.Net.Clubs.Lg.Teams[club].Code); if (T.Host && T.HostSide == 1) { T.DH = A.Net.Clubs.Lg.Teams[club].League == "AL"; T.Ruled(); } }
        static void Cycle(int[] seats, int i, List<int> pool, int d) { int k = pool.IndexOf(seats[i]); for (int n = 0; n < pool.Count; n++) { k = (k + d + pool.Count) % pool.Count; if (Array.IndexOf(seats, pool[k]) < 0) { seats[i] = pool[k]; return; } } }
        string ParkName(Season s, Matchup m) { Grounds g = Sites.Choose(T.Park, s.Lg.Teams[m.Home].Code); return (T.Park == Sites.Auto ? "AUTO: " : "") + (g == null ? "ORIGINAL PARK" : g.Name.ToUpperInvariant()); }

        /// <summary>What is going on, and what is awaited.</summary>
        string State(out uint ink)
        {
            Meet t = T; Room r = A.Net.Room; string he = A.Net.HisName; ink = Ink.Gold; if (r.State == RoomState.Refused) { ink = Ink.Red; return r.Problem; } if (r.State != RoomState.Online) return r.State == RoomState.Connecting ? "Connecting to the meeting place" + Pages.Dots(A.Time) : (r.Problem == "" ? "NO CONNECTION" : r.Problem) + "\nTrying again" + Pages.Dots(A.Time);
            string dots = Pages.Dots(A.Time); if (t.Other < 0) return t.Host ? "Waiting for your friend" + dots + "\nTell him the code. You can choose your men meanwhile." : "Nobody is here. Waiting for the host" + dots; if (!t.Online && !(t.Met && t.HisPhase == Meet.Gone)) return he + " IS NOT CONNECTED\nWaiting" + dots; if (!t.Met) return t.Host && t.League ? "Asking " + he + dots : "Waiting for " + he + dots;
            if (!t.SameBuild) { ink = Ink.Red; A.Up.Look(); return "YOUR PROGRAMS ARE NOT THE SAME. Both players need the same version. " + (A.Up.State == Updater.Is.Nothing ? "Each of you: go back to the title page. It looks for a newer version by itself." : "Yours has found a newer one: go back to the title page and install it."); }
            switch (t.HisPhase) { case Meet.Ringing: return he + " sees your invitation" + dots; case Meet.NotNow: ink = Ink.Red; return he + " SAYS: NOT NOW"; case Meet.Busy: return he + " is in another game. He has got a note. You can wait here" + dots; case Meet.Gone: ink = Ink.Red; return he + " HAS LEFT" + (t.League ? "" : "\nHe can come back with the same code."); }
            if (A.Net.Lacking) { ink = Ink.Red; return he + " HAS CHOSEN THE TEAMS OF A CUSTOM ROM. Choose the same .nes file (and the same names) under CUSTOM ROM on the title page."; }
            if (t.Trouble != "") { ink = Ink.Red; return t.Trouble; } if (t.Starting || t.Ready && t.HisReady) { ink = Ink.Green; return "HERE WE GO" + dots; } if (t.HisReady) { ink = Ink.Green; return he + " IS READY. Choose " + (t.GoesOn != "" ? "CONTINUE" : "PLAY BALL") + " when you are."; } if (t.Ready) return "You are ready. Waiting for " + he + dots; ink = Ink.Text; return t.GoesOn != "" ? "Choose CONTINUE. The game continues when both are ready." : "Choose your men, then PLAY BALL. The game begins when both are ready.";
        }

        public override void Frame(Canvas c, bool active)
        {
            Online n = A.Net; Meet t = T; if (t == null || n.Room == null) { if (active) A.Pop(); return; } if (t.League && n.Played) { if (active) A.Pop(); return; }
            Season s = n.Clubs; if (t.League) { Matchup g = Online.Game(s, t.Kind, t.A, t.B); if (g == null || Online.Played3(s, t.Kind, t.A, t.B)) { if (active) { A.Note("THIS GAME HAS A RESULT ALREADY"); A.Pop(); } return; } }
            if (active && !t.League && !t.Host && t.Met && t.His.Club == t.Mine.Club) Club((t.Mine.Club + 1) % s.Lg.Teams.Count);       // the host was here first
            if (active && !t.League && t.Mine.Club >= s.Lg.Teams.Count) Club(t.Met && t.His.Club == 0 ? 1 : 0); if (n.Lacking && t.Ready) t.Ready = false;
            string going = t.GoesOn; if (active && ready && !readied && t.Met && going != "") { readied = true; t.Ready = true; }
            Matchup m; CartSetup cs = n.Dressed(out m); int mine = n.MySide; Header(c, t.League ? Online.Title(s, m) : "GAME AGAINST " + (t.Other < 0 ? "A FRIEND" : n.HisName), n.Room.State == RoomState.Online ? (n.Room.Rtt > 0 ? "CONNECTED, " + (int)(n.Room.Rtt * 1000) + " MS" : "CONNECTED") : "NOT CONNECTED");
            rows.Clear(); rows.Add(t.Ready ? "READY!|" + (t.HisReady ? "" : "NOT YET") : going != "" ? "CONTINUE" : "PLAY BALL"); rows.Add("VIEW|" + (A.Cfg.Bool("view3d", false) ? "3D" : "CLASSIC")); rows.Add("TIME OF DAY|" + Hours.Setting(A.Cfg));
            if (going != "") { if (t.Host) rows.Add("BEGIN A NEW GAME INSTEAD"); }
            else
            {
                if (!t.League) rows.Add("YOUR CLUB|" + s.Lg.Teams[t.Mine.Club].FullName.ToUpperInvariant()); if (t.Host) { if (!t.League) { rows.Add("YOU PLAY|" + (t.HostSide == 1 ? "AT HOME" : "AWAY")); rows.Add("SEASON|" + A.YearName(t.Year)); rows.Add("DESIGNATED HITTER|" + (t.DH ? "YES" : "NO")); rows.Add("10-RUN RULE|" + (t.Mercy ? "ON" : "OFF")); } rows.Add("BALLPARK|" + ParkName(s, m)); }
                rows.Add("STARTER|" + s.P(cs.Starter[mine]).Name); for (int i = 0; i < cs.Pen[mine].Length; i++) rows.Add("RELIEVER " + (i + 1) + "|" + s.P(cs.Pen[mine][i]).Name); for (int i = 0; i < cs.Bench[mine].Length; i++) rows.Add("PINCH HITTER " + (i + 1) + "|" + s.P(cs.Bench[mine][i]).Name); rows.Add("CHANGE THE LINEUP...");
            }
            if (rows.Count > 1 && t.GoOn == false && t.Host && kept != 0) rows.Add("TAKE UP THE OLD GAME AFTER ALL");
            float step = rows.Count > 16 ? 13.6f : rows.Count > 14 ? 14.6f : 16; if (active) squad.Keys(Nav, A, s, !t.League, cs); c.Panel(8, 30, 330, rows.Count * step + 10); if (active) sel = Move(sel, rows.Count, true); sel = Math.Min(sel, rows.Count - 1); int hit = -1;
            for (int i = 0; i < rows.Count; i++) { float y = 35 + i * step; if (c.Row(i, ref sel, 10, y, 326, step - 1) && active) hit = i; string[] p = rows[i].Split('|'); c.Text(p[0], 18, y + 4, i == 0 ? (t.Ready ? Ink.Green : Ink.Gold) : Ink.Text); if (p.Length > 1) { string v = Canvas.Cut(p[1], (int)(300 - p[0].Length * 8) / 8); c.TextR(i == sel && i > 0 ? Canvas.ArrowL + v + Canvas.Arrow : v, 330, y + 4, i == sel ? Ink.White : Ink.Dim); } }
            float py = Math.Max(262, 30 + rows.Count * step + 14); uint ink; string say = State(out ink); c.Panel(8, py, 330, 342 - py); float ty = Pages.Say(c, say, 16, py + 7, 39, ink);
            if (!t.Host && !t.League && going == "" && t.Met && ty < 318) c.Text(A.YearName(t.Year) + (t.Year < 1988 ? " SEASON, " : ", ") + (t.DH ? "DH" : "NO DH") + ", " + (t.Mercy ? "10-RUN RULE" : "NO 10-RUN RULE"), 16, ty + 3, Ink.Dim); if (!t.Host && going == "" && t.Met && ty < 307) c.Text(Canvas.Cut(ParkName(s, m), 40), 16, ty + 14, Ink.Dim);
            if (t.HostWins + t.GuestWins > 0) { int me = t.Host ? t.HostWins : t.GuestWins, him = t.HostWins + t.GuestWins - me; c.Text("GAMES WON: YOU " + me + ", " + n.HisName + " " + him, 16, 331, Ink.Gold); }
            for (int k = 0; k < 2; k++) if (k == mine || t.League || t.Met && t.His.Club >= 0) Card(c, s, cs, k, 30 + k * 157, k == mine ? "YOU" : n.HisName, k == mine ? t.Ready : t.HisReady, going, k == mine); else Empty(c, 30 + k * 157);
            Footer(c, "ok", sel == 0 ? (t.Ready ? "NOT READY" : "I AM READY") : "CHANGE", "alt", squad.NextNumbers(s, !t.League), "alt2", squad.Bench ? "LINEUPS" : "BENCH", "page", "ROSTERS", "back", t.League && t.Host && t.HisPhase != Meet.Here ? "CALL IT OFF" : "LEAVE"); if (!active) return;
            if (Back()) { if (!t.League && t.Online && t.Met && t.HisPhase == Meet.Here) A.Push(new Ask("LEAVE " + n.HisName + "?", "You can come back with the same code while he waits.", new string[] { "STAY", "LEAVE" }, delegate(int r) { if (r == 1) A.Pop(); })); else A.Pop(); return; }
            int d = (Nav.Right || (Nav.Ok || hit >= 0) && sel > 0 ? 1 : 0) - (Nav.Left ? 1 : 0); if ((Nav.Ok || hit >= 0) && sel == 0) { if ((n.Room.State != RoomState.Online || n.Lacking) && !t.Ready) { A.Snd.Bad(); return; } A.Snd.Ok(); t.Ready = !t.Ready; return; } if (d == 0 || sel == 0) return; bool ok = Nav.Ok || hit >= 0; A.Snd.Move(); string q = rows[sel].Split('|')[0];
            if (q == "VIEW") A.Cfg.Set("view3d", !A.Cfg.Bool("view3d", false)); else if (q == "TIME OF DAY") A.Cfg.Set("hour", Hours.Next(Hours.Setting(A.Cfg), d)); else if (q == "BEGIN A NEW GAME INSTEAD") { if (!ok) return; A.Push(new Ask("BEGIN A NEW GAME?", "The old one (" + going + ") will not be finished.", new string[] { "KEEP THE OLD ONE", "BEGIN A NEW GAME" }, delegate(int r) { if (r != 1 || T == null) return; T.GoOn = false; T.Ruled(); kept = 1; sel = 0; })); }
            else if (q == "TAKE UP THE OLD GAME AFTER ALL") { if (ok) { t.GoOn = true; t.Ruled(); sel = 0; } } else if (q == "YOUR CLUB") { if (ok) A.Push(new ClubScreen(s.Lg, t.Met && t.His != null ? t.His.Club : -1, n.HisName, delegate(int k) { if (T != null) Club(k); })); else { int k = t.Mine.Club; do k = (k + d + s.Lg.Teams.Count) % s.Lg.Teams.Count; while (t.Met && k == t.His.Club); Club(k); } }
            else if (q == "YOU PLAY") { t.HostSide = 1 - t.HostSide; A.Cfg.Set("mphome", t.HostSide); t.Ruled(); } else if (q == "SEASON") { string code = s.Lg.Teams[t.Mine.Club].Code; t.Year = A.NextYear(t.Year, d); if (t.Year < 1988) A.Cfg.Set("year", t.Year); League lg = n.Clubs.Lg; Team same = lg.Find(code); t.Mine.Set(new Staff { Club = same != null ? same.Index : 0 }); t.Ruled(); } else if (q == "DESIGNATED HITTER") { t.DH = !t.DH; t.Ruled(); } else if (q == "10-RUN RULE") { t.Mercy = !t.Mercy; t.Ruled(); }
            else if (q == "BALLPARK") { t.Park = Sites.Next(t.Park, d); A.Cfg.Set("ballpark", t.Park); t.Ruled(); } else if (q == "STARTER") { int[] one = { cs.Starter[mine] }; Cycle(one, 0, Dressing.Starters(s, cs.Team[mine]), d); t.Mine.Starter = one[0]; Array.Copy(cs.Pen[mine], t.Mine.Pen, Math.Min(3, cs.Pen[mine].Length)); t.Changed(); }
            else if (q.StartsWith("RELIEVER")) { Array.Copy(cs.Pen[mine], t.Mine.Pen, Math.Min(3, cs.Pen[mine].Length)); Cycle(t.Mine.Pen, q[9] - '1', Dressing.Arms(s, cs.Team[mine], cs.Starter[mine], m.Day), d); t.Changed(); }
            else if (q.StartsWith("PINCH")) { Array.Copy(cs.Bench[mine], t.Mine.Bench, Math.Min(4, cs.Bench[mine].Length)); Cycle(t.Mine.Bench, q[13] - '1', new List<int>(s.Bench(cs.Team[mine], cs.Nine[mine], 99)), d); t.Changed(); }
            else if (q.StartsWith("CHANGE") && ok && !t.League) Order(s, cs, m, mine);
            else if (q.StartsWith("CHANGE") && ok) A.Push(new LineupScreen((m.DH ? 0 : 2) + (s.P(cs.Starter[1 - mine]).Throws == 'L' ? 1 : 0)));
        }
        /// <summary>The batting order of an exhibition. While its page is open the season of the table belongs to my club; afterwards the two orders (against right and left) go to the table.</summary>
        void Order(Season s, CartSetup cs, Matchup m, int mine)
        {
            int club = cs.Team[mine], was = s.UserTeam, from = m.DH ? 0 : 2; bool left = s.P(cs.Starter[1 - mine]).Throws == 'L'; for (int i = 0; i < 2; i++) { Lineup l = T.Mine.Nine[i]; if (l != null) s.Plan[club].Lineups[from + i] = l.Clone(); } if (T.Mine.Nine[left ? 1 : 0] == null) s.Plan[club].Lineups[from + (left ? 1 : 0)] = cs.Nine[mine].Clone(); s.UserTeam = club;
            A.Push(new LineupScreen(from + (left ? 1 : 0), s, delegate
            {
                s.UserTeam = was; if (T == null || A.Net.Clubs != s || T.Mine.Club != club) return; for (int i = 0; i < 2; i++) T.Mine.Nine[i] = s.Plan[club].Lineups[(T.DH ? 0 : 2) + i].Clone(); T.Changed();
            }));
        }
        void Card(Canvas c, Season s, CartSetup cs, int t, float y, string who, bool ready, string going, bool me)
        {
            Team tm = s.Lg.Teams[cs.Team[t]]; c.Panel(344, y, 288, 153, tm.FullName.ToUpperInvariant()); Stripe(c, tm, 345, y + 14, 286, 2); c.Text((t == 1 ? "HOME: " : "AWAY: ") + who, 352, y + 21, me ? Ink.White : Ink.Blue); c.TextR(ready ? "READY" : "NOT READY", 626, y + 21, ready ? Ink.Green : Ink.Dim); if (going != "") { Dress(c, tm, Uniform.Shirts(s.Lg.Teams[cs.Team[0]], s.Lg.Teams[cs.Team[1]])[t], 360, y + 50, 3); c.Text(me ? "THE GAME CONTINUES:" : "", 420, y + 70, Ink.Gold); if (me) c.Text(going, 420, y + 86, Ink.Text); return; }
            squad.Draw(c, s, !T.League, cs, t, y + 32);
        }
        /// <summary>The other side while nobody is there: the code.</summary>
        void Empty(Canvas c, float y)
        {
            c.Panel(344, y, 288, 153, T.Host ? "YOUR FRIEND" : "THE HOST"); if (!T.Host) { Pages.Code(c, A.Net.Room.Code, 488, y + 50, 3); c.TextC("WAITING FOR THE HOST", 488, y + 100, Ink.Dim); return; } if (T.Other >= 0) { c.TextC(A.Net.HisName, 488, y + 50, Ink.Text, 1); c.TextC("NOT HERE NOW. THE CODE IS STILL", 488, y + 66, Ink.Dim); Pages.Code(c, A.Net.Room.Code, 488, y + 90, 3); return; }
            c.TextC("TELL YOUR FRIEND THIS CODE", 488, y + 26, Ink.Gold); Pages.Code(c, A.Net.Room.Code, 488, y + 50, 4); c.TextC("HE CHOOSES MULTIPLAYER,", 488, y + 106, Ink.Text); c.TextC("JOIN A GAME, AND TYPES IT.", 488, y + 118, Ink.Text); if (A.Net.InHouse) c.TextC("IN THIS HOUSE NO CODE IS NEEDED.", 488, y + 136, Ink.Dim);
        }
    }

    /// <summary>All leagues on this PC, a new one, or one with a code.</summary>
    sealed class SeasonsScreen : Screen
    {
        int sel, top; List<Online.Card> cards; public override void Enter(App a) { base.Enter(a); cards = a.Net.Leagues(); if (cards.Count > 0) sel = 2; }
        public override void Frame(Canvas c, bool active)
        {
            Header(c, "SEASONS WITH FRIENDS", A.Net.Name); c.Panel(20, 30, 600, 46); int n = cards.Count + 2; if (active) sel = Move(sel, n, false); int hit = -1; string[] t = { "BEGIN A NEW LEAGUE", "JOIN A LEAGUE WITH A CODE" }, w = { "YOU MAKE THE RULES AND GET A CODE", "A FRIEND HAS TOLD YOU ONE" }; for (int i = 0; i < 2; i++) { float y = 34 + i * 19; if (c.Row(i, ref sel, 24, y, 592, 18) && active) hit = i; c.Text(t[i], 36, y + 5, Ink.Gold); c.TextR(w[i], 606, y + 5, Ink.Dim); }
            c.Panel(20, 82, 600, 258, "YOUR LEAGUES"); if (cards.Count == 0) { c.TextC("NONE YET", 320, 180, Ink.Dim); Pages.Say(c, "In a league everybody manages his own club. The season is played week by week: you play or simulate your games when you have time, then you advance, and when all have advanced the next week begins. You can also let everybody go at his own pace.", 80, 204, 60, Ink.Dim); }
            int k = Math.Max(0, sel - 2), vis = 6; top = Math.Max(Math.Min(top, k), k - vis + 1); for (int i = top; i < cards.Count && i < top + vis; i++)
            {
                Online.Card q = cards[i]; float y = 98 + (i - top) * 40; if (c.Row(i + 2, ref sel, 24, y, 592, 39) && active) hit = i + 2; c.Text(q.Name + (q.Year > 0 ? "  " + q.Year : ""), 36, y + 4, q.Year > 0 ? Ink.White : Ink.Red); c.TextR(Wire.Show(q.Code), 606, y + 4, Ink.Gold); c.Text(q.Club == "" ? "NO CLUB YET" : q.Club + ", " + q.Day, 36, y + 16, Ink.Text); c.TextR("SYNCED " + Pages.Ago(q.Synced), 606, y + 16, Ink.Dim); c.Text(q.Others == "" ? "NOBODY ELSE YET" : ConnectScreen.Short("WITH " + q.Others, 70), 36, y + 28, Ink.Dim);
            }
            if (sel >= 2) Footer(c, "ok", "OPEN", "alt2", "TAKE OFF THE LIST", "back", "BACK"); else Footer(c, "ok", "SELECT", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel;
            if (Nav.Alt2 && sel >= 2) { Online.Card q = cards[sel - 2]; A.Push(new Ask("TAKE " + q.Name + " OFF THE LIST?", "You keep your club in the league. Its file only moves\nto the folder removed. JOIN with the code brings it back.", new string[] { "KEEP IT HERE", "TAKE IT OFF" }, delegate(int r) { if (r != 1) return; A.Net.Remove(q); cards = A.Net.Leagues(); sel = Math.Min(sel, cards.Count + 1); })); return; }
            if (hit < 0) return; A.Snd.Ok(); if (hit == 0) A.Push(new NewLeagueScreen()); else if (hit == 1) OnlineScreen.CodePage(A); else A.Net.OpenLeague(cards[hit - 2].File);
        }
    }

    /// <summary>Name, year and rules of a new league; also the page where its creator changes the rules later.</summary>
    sealed class NewLeagueScreen : Screen
    {
        int at, sel, year = 1987; string name = ""; Rules r = new Rules(); readonly bool change; static readonly int[] Days = { 0, 7, 14, 30 };
        public NewLeagueScreen() { } public NewLeagueScreen(Rules now) { r = now.Clone(); change = true; }
        public override void Enter(App a) { base.Enter(a); if (change) return; year = a.Cfg.Int("year", 1987) == 1986 ? 1986 : 1987; name = Canvas.Cut(a.Net.Name + (a.Net.Name.EndsWith("S") ? "'" : "'S") + " LEAGUE", 20); r.Skill = a.Cfg.Int("difficulty", 1) & 3; r.Mercy = a.Cfg.Bool("mercy", true); r.Live = a.Cfg.Bool("livestats", true); r.Smart = a.Cfg.Bool("brain", true); }
        public override void Frame(Canvas c, bool active)
        {
            string[] t = { change ? "KEEP THESE RULES" : "BEGIN THE LEAGUE", "GAMES BETWEEN MANAGERS", "DAYS APART", "COMPUTER SKILL", "10-RUN MERCY RULE", "SHOW SEASON STATS AT BAT", "NAME", "SEASON", "PACE", "COMPUTER PLAYS LIKE" }, v = { "", Pages.Games[r.Games], Pages.Apart(r.Apart), CartGame.DiffName[r.Skill], r.Mercy ? "ON" : "OFF", r.Live ? "ON" : "REAL-LIFE STATS", name, year.ToString(), Rules.PaceName[r.Pace & 1], SettingsScreen.Minds[r.Smart ? 0 : 1] };
            string[] h = { change ? "The new rules count for everybody from now on." : "On the next page you choose your club. Then you get the code for your friends. They can join at any time, also in the middle of the season.",
                r.Games == 0 ? "Both here: play it live. If one of you goes ahead, the game is put aside. You can play it at any later time, or agree to have it simulated." : r.Games == 1 ? "Nobody can go past a game against another manager before the two have played it. Good for people who always play together." : "If one of you goes ahead, his program simulates the games against the others. Nothing stays open.",
                "How far one manager may be ahead of the slowest one. NO LIMIT: everybody at his own pace.", "How good the computer clubs play in the games on the console.", "A game ends when somebody leads by ten runs, as on the cartridge.", "What the console shows for each man: his numbers of this season, or those of his real year.", "So that you find it again in your list.", "The real schedule, clubs and players of this year.",
                r.Pace == Rules.Weekly ? "Everybody plays or simulates his games of the same week, and when all have advanced the next week begins." : "Everybody goes through the season as fast as he likes, and games between two managers wait until both are there.",
                r.Smart ? "The computer clubs on the console are led by this program's own manager, who thinks about every pitch. It is the same for everybody." : "The computer clubs on the console play as they always did on the cartridge. It is the same for everybody." };
            List<int> rows = new List<int>(); rows.Add(0); if (!change) rows.Add(8); if (r.Pace == Rules.Own) { rows.Add(1); rows.Add(2); } rows.Add(3); rows.Add(9); rows.Add(4); rows.Add(5); if (!change) { rows.Add(6); rows.Add(7); }      // GAMES and APART mean nothing in a league that goes on week by week
            int n = rows.Count; float step = n > 9 ? 17.5f : 19; Header(c, change ? "RULES OF THE LEAGUE" : "NEW LEAGUE", change ? Rules.PaceName[r.Pace & 1] : null); c.Panel(20, 34, 600, n * step + 12); if (active) at = Move(at, n, true); at = Math.Min(at, n - 1); int hit = -1; for (int i = 0; i < n; i++) { float y = 40 + i * step; int k = rows[i]; if (c.Row(i, ref at, 24, y, 592, step - 1) && active) hit = i; c.Text(t[k], 36, y + 5, i == 0 ? Ink.Gold : i == at ? Ink.White : Ink.Text); if (v[k] != "") c.TextR(i == at && k != 6 ? Canvas.ArrowL + " " + v[k] + " " + Canvas.Arrow : v[k], 606, y + 5, Ink.Gold); } sel = rows[at];
            c.Panel(20, 224, 600, 60, t[sel]); Pages.Say(c, h[sel], 32, 243, 71, Ink.Text); if (!change && (A.Net.HostHere || A.Net.Relay == "")) { c.Panel(20, 290, 600, 48); Pages.Say(c, "This league will be kept on this PC: the others can reach it from the moment you open it until you close the program. For a league over the internet set up the relay first (CONNECTION).", 32, 296, 71, Ink.Dim); }
            Footer(c, "ok", sel == 0 ? "GO" : "CHANGE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } bool ok = Nav.Ok || hit >= 0; int d = (Nav.Right || ok ? 1 : 0) - (Nav.Left ? 1 : 0); if (d == 0) return; if (sel == 0) { if (!ok) return; A.Snd.Ok(); if (change) { A.Pop(); if (A.Net.League != null) A.Net.League.SetRules(r); A.Net.Renew(); } else A.Net.NewLeague(name, year, r); return; } A.Snd.Move();
            switch (sel)
            {
                case 1: r.Games = (r.Games + d + 3) % 3; break; case 2: r.Apart = Days[(Math.Max(0, Array.IndexOf(Days, r.Apart)) + d + 4) % 4]; break; case 3: r.Skill = (r.Skill + d + 4) % 4; break; case 4: r.Mercy = !r.Mercy; break; case 5: r.Live = !r.Live; break;
                case 6: if (ok) A.Push(new TextScreen("NAME OF THE LEAGUE", "Up to 20 letters or numbers.", name, 20, Online.NameLetters, delegate(string s) { return s.Trim() == "" ? "TYPE A NAME FIRST" : ""; }, delegate(string s) { name = s.Trim(); })); break; case 7: year = 3973 - year; A.Cfg.Set("year", year); break; case 8: r.Pace = 1 - (r.Pace & 1); break; case 9: r.Smart = !r.Smart; break;
            }
        }
    }

    /// <summary>Waits until the league has arrived from the meeting place.</summary>
    sealed class JoinScreen : Screen
    {
        double since = -1; public override void Frame(Canvas c, bool active)
        {
            Online n = A.Net; if (n.League == null) { if (active) A.Pop(); return; } if (since < 0) since = A.Time; Room r = n.Room; Header(c, "JOINING A LEAGUE", n.Name); c.Panel(120, 90, 400, 150); Pages.Code(c, n.League.Code, 320, 112, 3); bool bad = r != null && r.State == RoomState.Refused; string t = r == null ? "THE MEETING PLACE CANNOT BE REACHED" : bad ? r.Problem : r.State == RoomState.Online ? "THE LEAGUE IS COMING" + Pages.Dots(A.Time) : A.Time - since > 8 ? (r.Problem == "" ? "THE MEETING PLACE DOES NOT ANSWER" : r.Problem) : "CONNECTING" + Pages.Dots(A.Time);
            float y = 160; foreach (string l in HubScreen.Wrap(t, 46)) { c.TextC(l.Trim(), 320, y, bad ? Ink.Red : Ink.Text); y += 12; } if (bad && r.ErrorCode == 1) { c.TextC("ASK YOUR FRIEND FOR THE CODE AGAIN. IF HIS PC", 320, y + 8, Ink.Dim); c.TextC("KEEPS THE LEAGUE, HE HAS TO OPEN IT THERE FIRST.", 320, y + 20, Ink.Dim); } else if (!bad && A.Time - since > 8) c.TextC("YOU CAN WAIT HERE OR TRY AGAIN LATER.", 320, y + 8, Ink.Dim);
            Footer(c, "back", "BACK"); if (!active) return; if (n.League.Known) { n.Renew(); A.Net.Save(); if (n.League.MyClub < 0) A.Swap(new ClubScreen()); else A.Swap(new HubScreen()); return; } if (Back()) A.Pop();
        }
    }

    /// <summary>All clubs of a year. In a league: which one do I manage, and from which day on. At a table: with which one do I play.</summary>
    sealed class ClubScreen : Screen
    {
        int sel, col; League lg; readonly List<int>[] cols = new List<int>[4]; readonly Action<int> pick; readonly int taken = -1; readonly string by = "";
        public ClubScreen() { } public ClubScreen(League l, int taken, string by, Action<int> pick) { lg = l; this.taken = taken; this.by = by; this.pick = pick; }
        public override void Enter(App a) { base.Enter(a); if (pick == null) lg = a.OpenLeague(a.Net.League.Year); string[] k = { "ALE", "ALW", "NLE", "NLW" }; for (int i = 0; i < 4; i++) { cols[i] = new List<int>(); foreach (Team t in lg.Teams) if (lg.Custom != null ? t.Index * 4 / lg.Teams.Count == i : t.League + t.Div == k[i]) cols[i].Add(t.Index); } }
        public override void Leave() { if (pick == null && A.Net.League != null && A.Net.League.MyClub < 0) A.Net.Save(); }
        string Owner(int club) { if (pick != null) return club == taken ? by : ""; Manager m = A.Net.ManagerOf(club); return m == null ? "" : m.Name; }
        public override void Frame(Canvas c, bool active)
        {
            SharedLeague l = A.Net.League; if (pick == null && l == null) { if (active) A.Pop(); return; } Header(c, "CHOOSE YOUR CLUB", pick != null ? null : l.Name + "  " + Wire.Show(l.Code)); string[] names = lg.Custom != null ? new string[] { "", "", "", "" } : new string[] { "AL EAST", "AL WEST", "NL EAST", "NL WEST" }; if (active) { col = Side(col, 4); sel = Move(sel, cols[col].Count, true); } sel = Math.Min(sel, cols[col].Count - 1); int hit = -1;
            for (int k = 0; k < 4; k++) { float x = 10 + k * 156; c.Panel(x, 34, 152, 184, names[k]); for (int i = 0; i < cols[k].Count; i++) { Team t = lg.Teams[cols[k][i]]; float y = 49 + i * 24; if (In.MouseMoved && c.Over(x + 2, y, 148, 23)) { col = k; sel = i; } int s = col == k ? sel : -1; if (c.Row(i, ref s, x + 2, y, 148, 23) && active) hit = i; string o = Owner(t.Index); float ny = o == "" ? y + 8 : y + 3; TeamChip(c, t, x + 7, ny); c.Text(t.Nick.ToUpperInvariant(), x + 20, ny, o == "" ? Ink.Text : Ink.Dim); if (o != "") c.Text(o, x + 20, y + 13, Ink.Blue); } }
            Team m = lg.Teams[cols[col][sel]]; c.Panel(10, 224, 620, 116); Stripe(c, m, 11, 225, 618, 4); c.Rect(578, 238, 42, 54, Ink.Grass); Dress(c, m, m.Shirt, 586, 241, 2); c.Text(m.FullName.ToUpperInvariant(), 20, 238, Ink.Text, 2); c.Text(m.Park.ToUpperInvariant() + (m.Turf ? "   ARTIFICIAL TURF" : "   GRASS"), 20, 260, Ink.Dim); if (lg.Custom == null) c.Text("REAL " + lg.Year + " RECORD " + m.RealW + "-" + m.RealL, 20, 273, Ink.Gold);
            string own = Owner(m.Index); if (own != "") c.Text(own + " HAS THIS CLUB", 20, 292, Ink.Red); else if (pick == null) { int free = l.FreeFromDay; Pages.Say(c, l.Closed ? "The regular season is over: nobody can take a club any more." : !l.Connected ? "Taking a club needs the connection, so that no two of you take the same one. " + Waits() : l.Weekly ? (l.Week == 0 ? "You begin on opening day. The computer manages every club that nobody takes." : "The league is in week " + (l.Week + 1) + " of " + l.Weeks + ". You take this club over at once, from " + Fmt.Date(l.Monday(l.Week)) + " on. Until then the computer has managed it.") : free > l.View.LastRegularDay ? "Somebody has already played the whole season. You begin on opening day." : free > 0 ? "The league has begun. You can play the whole season from opening day, or take this club over on " + Fmt.Date(lg2(free)) + ", the first day that nobody has reached yet. Until then the computer has managed it." : "You begin on opening day. The computer manages every club that nobody takes.", 20, 292, 74, Ink.Text); }
            Footer(c, "ok", pick == null ? "MANAGE THIS CLUB" : "PLAY WITH THIS CLUB", "back", "BACK"); if (!active) return; if (Back()) { if (pick == null) { A.Net.Save(); A.Home(); } else A.Pop(); return; } if (Nav.Ok) hit = sel; if (hit < 0) return; int club = cols[col][hit]; if (Owner(club) != "") { A.Snd.Bad(); A.Note(Owner(club) + " HAS THIS CLUB"); return; } A.Snd.Ok();
            if (pick != null) { A.Pop(); pick(club); return; } if (!l.Connected) { A.Snd.Bad(); A.Note(A.Net.Room != null && A.Net.Room.State == RoomState.Connecting ? "ONE MOMENT, CONNECTING..." : "THIS NEEDS THE CONNECTION"); return; } if (l.Weekly) { int w = l.Week; A.Push(new Ask("MANAGE THE " + lg.Teams[club].Nick.ToUpperInvariant() + "?", w == 0 ? "From opening day, 162 games." : "From week " + (w + 1) + " on, " + Fmt.Date(l.Monday(w)) + ".", new string[] { "TAKE THIS CLUB", "GO BACK" }, delegate(int r) { if (r == 0) Hire(club, A.Net.League != null && A.Net.League.Week == 0); })); return; }
            bool late = l.FreeFromDay > 0 && l.FreeFromDay <= l.View.LastRegularDay; A.Push(new Ask("MANAGE THE " + lg.Teams[club].Nick.ToUpperInvariant() + "?", late ? "Where do you begin?" : "From opening day, 162 games.", late ? new string[] { "ON OPENING DAY", "ON " + Fmt.Date(lg2(l.FreeFromDay)), "GO BACK" } : new string[] { "TAKE THIS CLUB", "GO BACK" }, delegate(int r) { if (r < 0 || r == (late ? 2 : 1)) return; Hire(club, r == 0); }));
        }
        DateTime lg2(int day) { return A.Net.DateOf(lg.Year, day); } string Waits() { uint ink; Room r = A.Net.Room; return "NOW: " + A.Net.Line(out ink) + (r == null || r.State != RoomState.Offline && r.State != RoomState.Refused ? "" : ". The league is looked for at " + r.Address.Replace("wss://", "") + " (see MULTIPLAYER, CONNECTION)."); }
        void Hire(int club, bool opening)
        {
            Online n = A.Net; string why; if (n.League == null) return; if (!n.League.Hire(club, opening, out why)) { A.Snd.Bad(); A.Note(why); return; } n.Renew(); n.Save(); if (n.League.MyClub < 0) return; A.Season = n.League.View; bool alone = n.Heads < 2 && n.League.Me == 0; A.Swap(new HubScreen()); if (alone) A.Push(new ManagersScreen(3));
        }
    }

    /// <summary>The people of a league: who is where, open games, trades, the code and the rules.</summary>
    sealed class ManagersScreen : Screen
    {
        int tab, sel, top; public ManagersScreen(int t) { tab = t; } Online N { get { return A.Net; } } SharedLeague L { get { return A.Net.League; } } Season S { get { return A.Season; } }
        static string Day(Season s, int day) { return day > s.LastRegularDay ? "DONE" : s.DateOf(day).ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant(); }
        public override void Frame(Canvas c, bool active)
        {
            if (L == null || S == null || S.Shared != L) { if (active) A.Pop(); return; } uint ink; string line = N.Line(out ink); Header(c, "MANAGERS", null); c.TextR(line, 630, 7, ink); int open = N.Waiting().Count, deals = L.Deals.Count; int nt = Tabs(c, active, 10, 27, tab, "MANAGERS", "OPEN GAMES" + (open > 0 ? " " + open : ""), "TRADES" + (deals > 0 ? " " + deals : ""), "THE LEAGUE"); if (nt != tab) { tab = nt; sel = top = 0; return; }
            if (active && Nav.Alt && Wk.Last(L) >= 0) { A.Snd.Ok(); A.Push(new WeekScreen(Wk.Last(L), false)); return; }
            if (tab == 0) if (Wk.On(S)) Week(c, active); else People(c, active); else if (tab == 1) Games(c, active); else if (tab == 2) Deals(c, active); else House(c, active);
        }
        /// <summary>The managers in a league that goes on week by week: who has advanced, and what the others still have to play.</summary>
        void Week(Canvas c, bool active)
        {
            List<Manager> l = new List<Manager>(L.Everybody); l.Sort(delegate(Manager a, Manager b) { return a.Club < 0 != b.Club < 0 ? (a.Club < 0 ? 1 : -1) : a.Member.CompareTo(b.Member); }); c.Panel(8, 44, 624, 296); c.Rect(9, 45, 622, 13, Ink.Bar); c.Text("MANAGER", 26, 48, Ink.Dim); c.Text("CLUB", 164, 48, Ink.Dim); c.TextR("WEEK " + (L.Week + 1), 316, 48, Ink.Gold); c.TextR("LEFT", 358, 48, Ink.Dim); c.Text("READY", 370, 48, Ink.Dim); c.TextR("SEASON", 470, 48, Ink.Dim); c.Text("NOW", 482, 48, Ink.Dim);
            int hit = List(c, active, l.Count, 60, 12.6f, 20, delegate(int i, float y)
            {
                Manager m = l[i]; bool me = m.Member == L.Me, on = N.IsOnline(m.Member); Member r = N.Room == null ? null : N.Room.Find(m.Member); c.Rect(14, y + 3, 6, 6, me ? Ink.Gold : on ? Ink.Green : Ink.Line); c.Text(m.Name, 26, y + 2, me ? Ink.Gold : m.Club < 0 ? Ink.Dim : Ink.Text); if (m.Club < 0) c.Text(m.Computer ? "THE COMPUTER HAS HIS CLUB NOW" : "HAS NO CLUB YET", 164, y + 2, Ink.Dim);
                else { Team t = S.Lg.Teams[m.Club]; TeamChip(c, t, 164, y + 2); c.Text(Canvas.Cut(t.Nick.ToUpperInvariant(), 10), 176, y + 2, Ink.Text); c.TextR(m.WeekW + "-" + m.WeekL, 316, y + 2, Ink.Text); c.TextR(m.WeekLeft == 0 ? "-" : m.WeekLeft.ToString(), 358, y + 2, m.WeekLeft > 0 && !m.Ready ? Ink.Gold : Ink.Dim); c.Text(m.Ready ? "READY" : m.Passed ? "PASSED" : "NO", 370, y + 2, m.Ready ? Ink.Green : m.Passed ? Ink.Dim : Ink.Gold); c.TextR(m.W + "-" + m.L, 470, y + 2, Ink.Dim); }
                c.Text(me ? "THAT IS YOU" : N.Odd(m.Member) ? "OTHER VERSION!" : on ? Canvas.Cut(r.Status == "" ? "ONLINE" : r.Status, 18) : Canvas.Cut(N.LastSeen(m.Member) == DateTime.MinValue ? "NOT SEEN YET" : "SEEN " + Pages.Ago(N.LastSeen(m.Member)), 18), 482, y + 2, on ? Ink.Green : Ink.Dim);
            });
            if (N.Heads < 2) { c.TextC("NOBODY ELSE HAS A CLUB YET. TELL YOUR FRIENDS THE CODE:", 320, 220, Ink.Dim); Pages.Code(c, L.Code, 320, 246, 3); } c.Rect(9, 313, 622, 26, Ink.Bar); string votes = N.Votes(); int miss = Wk.Missing(L); bool mine = L.Ready(L.Me); int ok = 0; string gone = ""; foreach (Manager m in L.Managers) if (m.Ready) ok++; else if (m.Passed) gone += (gone == "" ? "" : ", ") + m.Name; if (votes == "" && gone != "") votes = "THIS WEEK THE LEAGUE CONTINUES WITHOUT " + gone; c.Text(N.Heads < 2 ? "WEEK " + (L.Week + 1) + " ENDS WHEN YOU ADVANCE." : ok + " OF " + N.Heads + " HAVE ADVANCED. " + (mine ? Wk.Then(L) + " BEGINS WHEN ALL HAVE." : miss == 0 ? "ALL THE OTHERS WAIT FOR YOU." : "YOU HAVE NOT YET."), 16, 317, Ink.Text); c.Text(votes != "" ? Canvas.Cut(votes, 76) : mine && miss > 0 ? "SOMEBODY DOES NOT COME? CHOOSE HIM: YOU CAN CONTINUE WITHOUT HIM." : "", 16, 328, votes != "" ? Ink.Gold : Ink.Dim);
            if (Wk.Last(L) >= 0) Footer(c, "ok", "CHOOSE", "alt", "THE LAST WEEK", "page", "NEXT PAGE", "back", "BACK"); else Footer(c, "ok", "CHOOSE", "page", "NEXT PAGE", "back", "BACK"); if (hit >= 0 && hit < l.Count) Person(l[hit]);
        }
        /// <summary>What to do with one of the managers.</summary>
        void Person(Manager o)
        {
            if (o.Member == L.Me) { A.Pop(); return; } if (o.Club < 0) { A.Note(o.Name + " HAS NO CLUB"); return; } int have, need, fh, fn; string ahead = ""; Matchup next = L.NextLive(o.Member); bool on = N.IsOnline(o.Member), without = L.WithoutOk(o.Member, out have, out need), fire = L.FireOk(o.Member, out fh, out fn); if (next != null && L.Weekly && SharedLeague.WeekOf(Wk.Day(S, next)) != L.Week) { ahead = "\nYour next game: " + Online.Title(S, next) + "."; next = null; } string seen = S.Lg.Teams[o.Club].FullName + (on ? ", online now" : ", " + Pages.Seen(N.LastSeen(o.Member)));
            List<string> w = new List<string>(); if (next != null) w.Add("PLAY LIVE: " + Online.Title(S, next)); if (!S.RegularDone) w.Add("OFFER A TRADE"); if (without) w.Add("CONTINUE WITHOUT HIM THIS WEEK" + Vote(have, need)); if (fire) w.Add("HIS CLUB TO THE COMPUTER" + Vote(fh, fn)); w.Add("BACK");
            string body = seen + "\n" + (o.Ready ? "He has advanced." : o.Passed ? "The league continues without him this week." : "He has " + Wk.Many(o.WeekLeft).ToLowerInvariant() + " left this week" + (o.WeekLeft == 0 ? " and has not advanced yet." : ".")) + (next == null ? ahead : on ? "" : "\nYou two can play when he is online."); if (!without && have > 0 && !o.Passed) body += "\nGo on without him this week: " + have + " of " + need + " are for it."; if (!fire && fh > 0) body += "\nHis club to the computer: " + fh + " of " + fn + " are for it.";
            if (!without && !o.Ready && !o.Passed && have == 0) body += !L.Ready(L.Me) ? "\nWhen you have advanced, you can continue without him." : !L.Connected ? "\nGoing on without him needs the connection." : "";
            A.Push(new Ask(o.Name, body, w.ToArray(), delegate(int r)
            {
                if (r < 0 || A.Net.League == null) return; if (w[r].StartsWith("PLAY")) N.Invite(o.Member, next); else if (w[r].StartsWith("OFFER")) A.Push(new TradeScreen(o.Club));
                else if (w[r].StartsWith("CONTINUE")) A.Push(new Ask("CONTINUE WITHOUT " + o.Name + "?", Seen(o, on) + "When all the others have advanced, his open games of week " + (L.Week + 1) + "\nare simulated and the league continues.\nGames he has already finished still count when they arrive.\nWhen he is back he continues in the league's week." + Need(o, have, need, ""), new string[] { "WAIT", "CONTINUE WITHOUT HIM" }, delegate(int q) { if (q != 1 || L == null) return; if (!N.Synced) { A.Snd.Bad(); A.Note("THIS NEEDS THE CONNECTION"); return; } int w0 = L.Week; L.Without(o.Member); N.Renew(); N.Save(); if (L.Weekly && L.Week == w0) { int a, b; L.WithoutOk(o.Member, out a, out b); A.Note(L.Passed(o.Member) ? "THE LEAGUE CONTINUES WITHOUT " + o.Name + " THIS WEEK" : a > 0 ? Counts(a, b) : "THAT IS NOT POSSIBLE NOW"); } }));
                else if (w[r].StartsWith("HIS CLUB")) LetGo(o, on, fh, fn);
            }));
        }
        static string Vote(int have, int need) { return need > 1 ? " (" + have + " OF " + need + ")" : ""; }
        static string Counts(int have, int need) { return "YOUR VOTE COUNTS: " + have + " OF " + need; }
        /// <summary>How many managers it takes, for both questions: the creator alone, anybody alone when the man has not been seen for a week, else more than half of the others.</summary>
        string Need(Manager o, int have, int need, string but)
        {
            if (L.Me == 0) return ""; if (L.Away(o.Member)) return "\nHe has not been here for " + L.Unseen(o.Member) + " days: now one manager alone may decide it."; if (need <= 1) return "\nYou decide this alone.";
            return (have + 1 >= need ? "\nYours is the vote that decides: " + need + " of " + need + "." : "\nIt happens when " + need + " managers want it. " + (have == 0 ? "You would be the first." : have + (have == 1 ? " wants" : " want") + " it already.") + "\nWhen he has not been here for " + SharedLeague.LongGone + " days, one alone may decide it.") + "\nA vote cannot be taken back" + but + ".";
        }
        string Seen(Manager o, bool on) { return on ? o.Name + " is online now: you could ask him first.\n" : o.Name + " was " + (N.LastSeen(o.Member) == DateTime.MinValue ? "never here while you were" : Pages.Seen(N.LastSeen(o.Member))) + ".\n"; }
        void LetGo(Manager o, bool on, int have, int need)
        {
            A.Push(new Ask(o.Name + "'S CLUB TO THE COMPUTER?", Seen(o, on) + "The computer manages the " + S.Lg.Teams[o.Club].Nick + " from now on, for good.\nHis results stay. Only for somebody who does not come back." + Need(o, have, need, ", but it runs out when he plays on"), new string[] { "NO", need <= 1 || have + 1 >= need ? "HIS CLUB TO THE COMPUTER" : "VOTE FOR IT" }, delegate(int q)
            {
                if (q != 1 || L == null) return; if (!N.Synced) { A.Snd.Bad(); A.Note("THIS NEEDS THE CONNECTION"); return; } bool gone = L.Fire(o.Member); N.Renew(); N.Save(); int a, b; L.FireOk(o.Member, out a, out b); A.Note(gone ? "THE COMPUTER HAS HIS CLUB NOW" : a > 0 ? Counts(a, b) : "THAT IS NOT POSSIBLE NOW");
            }));
        }
        /// <summary>A list with a scroll position; row draws line i at y. The line that was chosen or -1; -2: the page was left.</summary>
        int List(Canvas c, bool active, int n, float y0, float step, int vis, Action<int, float> row)
        {
            if (active) sel = Move(sel, n, false); sel = Math.Max(0, Math.Min(sel, n - 1)); top = Math.Max(0, Math.Min(Math.Max(Math.Min(top, sel), sel - vis + 1), Math.Max(0, n - vis))); int hit = -1; for (int i = top; i < n && i < top + vis; i++) { float y = y0 + (i - top) * step; if (c.Row(i, ref sel, 10, y, 620, step - 1) && active) hit = i; row(i, y); }
            if (n > vis) { float h = vis * step; c.Rect(627, y0, 3, h, Ink.Bar); c.Rect(627, y0 + h * top / n, 3, h * vis / n, Ink.Dim); } if (!active) return -1; if (Back()) { A.Pop(); return -2; } if (Nav.Ok && n > 0) hit = sel; if (hit >= 0) A.Snd.Ok(); return hit;
        }
        void People(Canvas c, bool active)
        {
            List<Manager> l = new List<Manager>(L.Everybody); l.Sort(delegate(Manager a, Manager b) { return a.Club < 0 != b.Club < 0 ? (a.Club < 0 ? 1 : -1) : a.Day != b.Day ? b.Day.CompareTo(a.Day) : a.Member.CompareTo(b.Member); }); c.Panel(8, 44, 624, 296); c.Rect(9, 45, 622, 13, Ink.Bar); c.Text("MANAGER", 26, 48, Ink.Dim); c.Text("CLUB", 164, 48, Ink.Dim); c.Text("PLAYS", 262, 48, Ink.Dim); c.TextR("W-L", 370, 48, Ink.Dim); c.TextR("LEFT", 416, 48, Ink.Dim); c.TextR("OPEN", 460, 48, Ink.Dim); c.Text("NOW", 474, 48, Ink.Dim);
            int hit = List(c, active, l.Count, 60, 12.6f, 22, delegate(int i, float y)
            {
                Manager m = l[i]; bool me = m.Member == L.Me, on = N.IsOnline(m.Member); Member r = N.Room == null ? null : N.Room.Find(m.Member); c.Rect(14, y + 3, 6, 6, me ? Ink.Gold : on ? Ink.Green : Ink.Line); c.Text(m.Name, 26, y + 2, me ? Ink.Gold : m.Club < 0 ? Ink.Dim : Ink.Text); if (m.Club < 0) c.Text(m.Computer ? "THE COMPUTER HAS HIS CLUB NOW" : "HAS NO CLUB YET", 164, y + 2, Ink.Dim); else { Team t = S.Lg.Teams[m.Club]; TeamChip(c, t, 164, y + 2); c.Text(Canvas.Cut(t.Nick.ToUpperInvariant(), 10), 176, y + 2, Ink.Text); c.Text(Day(S, m.Day), 262, y + 2, Ink.Text); c.TextR(m.W + "-" + m.L, 370, y + 2, Ink.Text); c.TextR(m.Left.ToString(), 416, y + 2, Ink.Dim); c.TextR(m.Open.ToString(), 460, y + 2, m.Open > 0 ? Ink.Gold : Ink.Dim); }
                c.Text(me ? "THAT IS YOU" : N.Odd(m.Member) ? "OTHER VERSION!" : on ? Canvas.Cut(r.Status == "" ? "ONLINE" : r.Status, 19) : Canvas.Cut(N.LastSeen(m.Member) == DateTime.MinValue ? "NOT SEEN YET" : "SEEN " + Pages.Ago(N.LastSeen(m.Member)), 19), 474, y + 2, on ? Ink.Green : Ink.Dim);
            });
            if (N.Heads < 2) { c.TextC("NOBODY ELSE HAS A CLUB YET. TELL YOUR FRIENDS THE CODE:", 320, 220, Ink.Dim); Pages.Code(c, L.Code, 320, 246, 3); } Footer(c, "ok", "PLAY / TRADE", "page", "NEXT PAGE", "back", "BACK"); if (hit < 0 || hit >= l.Count) return; Manager o = l[hit]; if (o.Member == L.Me) { A.Pop(); return; } if (o.Club < 0) { A.Note(o.Name + " HAS NO CLUB"); return; }
            List<string> w = new List<string>(); Matchup next = L.NextLive(o.Member); if (next != null) w.Add("PLAY LIVE: " + Online.Title(S, next)); if (!S.RegularDone && o.Day <= S.LastRegularDay) w.Add("OFFER A TRADE"); int fh, fn; bool fire = L.FireOk(o.Member, out fh, out fn); if (fire) w.Add("HIS CLUB TO THE COMPUTER" + Vote(fh, fn)); w.Add("BACK");
            A.Push(new Ask(o.Name, S.Lg.Teams[o.Club].FullName + (N.IsOnline(o.Member) ? ", online now" : ", " + Pages.Seen(N.LastSeen(o.Member))) + (next == null ? "\nNo games are left between you two." : "") + (!fire && fh > 0 ? "\nHis club to the computer: " + fh + " of " + fn + " are for it." : ""), w.ToArray(), delegate(int r)
            {
                if (r < 0) return; if (w[r].StartsWith("PLAY")) N.Invite(o.Member, next); else if (w[r].StartsWith("OFFER")) A.Push(new TradeScreen(o.Club));
                else if (w[r].StartsWith("HIS CLUB")) LetGo(o, N.IsOnline(o.Member), fh, fn);
            }));
        }
        void Games(Canvas c, bool active)
        {
            List<OpenGame> l = N.Waiting(); c.Panel(8, 44, 624, 296); c.Rect(9, 45, 622, 13, Ink.Bar); c.Text("DATE", 14, 48, Ink.Dim); c.Text("GAME", 80, 48, Ink.Dim); c.Text("AGAINST", 200, 48, Ink.Dim); int hit = List(c, active, l.Count, 60, 14, 20, delegate(int i, float y)
            {
                OpenGame g = l[i]; Matchup m = g.Matchup; int k, a, b; Online.Key3(S, m, out k, out a, out b); Kept kept = N.Shelved(k, a, b); c.Text(k == 1 ? "GAME " + (b + 1) : Online.DayText(S, m), 14, y + 3, Ink.Text); c.Text(m.Title(S.Lg), 80, y + 3, Ink.Text); bool on = N.IsOnline(g.Other); c.Text(g.Other < 0 ? "THE COMPUTER" : N.NameOf(g.Other), 200, y + 3, on ? Ink.Green : Ink.Text);
                string t = kept != null ? "BEGUN: " + kept.Text : Online.AskedByHim(g) ? "HE ASKS TO SIMULATE IT" : Online.AskedByMe(g) ? "YOU ASKED TO SIMULATE IT" : Wk.On(S) && g.Other >= 0 ? (on ? "HE IS ONLINE" : L.Ready(g.Other) ? "HE HAS ADVANCED" : "THIS WEEK") : (g.Mine && g.Other >= 0 ? "" : g.Other < 0 ? "PLAY OR SIMULATE IT" : g.His ? "HE HAS PUT IT ASIDE" : "TODAY") + (on ? (g.Mine ? "" : ", ") + "HE IS ONLINE" : ""); c.TextR(t, 622, y + 3, Online.AskedByHim(g) ? Ink.Gold : Ink.Dim);
            });
            if (l.Count == 0) { c.TextC("NO OPEN GAMES", 320, 170, Ink.Dim); c.TextC(Wk.Kind(L) ? (L.Weekly ? "YOUR GAMES OF THE WEEK AGAINST OTHER MANAGERS WAIT HERE." : "POSTSEASON GAMES AGAINST OTHER MANAGERS WAIT HERE.") : "GAMES AGAINST OTHER MANAGERS THAT WERE PUT ASIDE OR BROKEN OFF WAIT HERE.", 320, 188, Ink.Dim); } Footer(c, "ok", "PLAY / SIMULATE", "page", "NEXT PAGE", "back", "BACK"); if (hit >= 0 && hit < l.Count) Versus(A, l[hit].Matchup);
        }
        /// <summary>What to do with a game against another manager.</summary>
        public static void Versus(App a, Matchup m)
        {
            Online n = a.Net; SharedLeague l = n.League; int other = l.Other(m), k, x, y; Online.Key3(a.Season, m, out k, out x, out y); if (Online.Played3(a.Season, k, x, y)) { a.Note("THIS GAME HAS A RESULT ALREADY"); return; } if (other < 0) { Alone(a, m); return; } OpenGame g = null; foreach (OpenGame q in l.Open) if (q.Key.Code == l.KeyOf(m).Code) g = q; string he = n.NameOf(other); bool on = n.IsOnline(other); List<string> w = new List<string>(); bool today = false; foreach (GameKey q in l.MyGamesToday()) if (q.Code == l.KeyOf(m).Code) today = true; bool past = g != null && g.Mine; Kept kept = n.Shelved(k, x, y); if (l.Weekly && k == 0) { Weekly(a, m, other, g, kept, today); return; }
            string body = kept != null ? "You two have begun this game: " + kept.Text + "." + (on ? "" : "\n" + he + " is not online (" + Pages.Seen(n.LastSeen(other)) + ").") : on ? he + " is online: play it now." : he + " is not online (" + Pages.Seen(n.LastSeen(other)) + ")."; if (on) w.Add(kept != null ? "CONTINUE" : "INVITE " + he + " TO PLAY NOW"); bool him = g != null && Online.AskedByHim(g), mine = g != null && Online.AskedByMe(g);
            if (him) { body += "\n" + he + " asks to have it simulated."; w.Add("AGREE: SIMULATE IT"); w.Add("NO, WE PLAY IT"); } else if (mine) body += "\nYou have asked to have it simulated. He has not answered yet."; else if (l.Rules.Games != 2 || k == 1) w.Add(!today || k == 1 || l.Rules.Games == 1 ? "ASK HIM TO SIMULATE IT" : "PUT IT ASIDE AND ASK HIM TO SIMULATE IT"); string far = today ? l.TooFar : ""; if (far != "") { w.RemoveAll(delegate(string q) { return q.StartsWith("PUT IT ASIDE"); }); body += "\n" + far; } if (today && k == 0 && l.Rules.Games == 0 && far == "") { w.Insert(on ? 1 : 0, "PUT IT ASIDE AND CONTINUE"); body += "\nPut aside, it can be played live at any later time."; }
            if ((today && far == "" || past) && l.Rules.Games == 2) { w.Add("SIMULATE IT"); body += "\nBy the rules of this league you may simulate it."; } if (today && l.Rules.Games == 1 && k == 0) body += "\nIn this league nobody goes past an unplayed game."; if (kept != null && w.Exists(delegate(string q) { return q.Contains("SIMULATE"); })) body += "\nSimulated, it continues from there."; w.Add("BACK");
            a.Push(new Ask(Online.Title(a.Season, m), body, w.ToArray(), delegate(int r)
            {
                if (r < 0) return; string s = w[r]; if (s.StartsWith("INVITE") || s == "CONTINUE") { n.Invite(other, m); return; } if (s == "BACK") return; if (s.StartsWith("PUT IT ASIDE")) l.PutAside(m); if (s.Contains("ASK HIM")) { if (l.AskSim(m)) a.Note(he + " GETS THE QUESTION"); else a.Note("THAT IS NOT POSSIBLE FOR THIS GAME"); } BoxScore b = null;
                if (s.StartsWith("AGREE")) { if (!l.AnswerSim(g, true)) a.Note("THAT IS NOT POSSIBLE ANY MORE"); else b = l.Score(l.KeyOf(m)); } else if (s.StartsWith("NO,")) l.AnswerSim(g, false); else if (s == "SIMULATE IT") b = l.SimulateMine(m); n.Renew(); a.SaveSeason(); if (b != null) a.Push(new BoxScreen(new List<BoxScore>(new BoxScore[] { b }), 0));
            }));
        }
        /// <summary>The same in a league that goes on week by week: live at any time of the week, or simulated when both agree, or when the week closes.</summary>
        static void Weekly(App a, Matchup m, int other, OpenGame g, Kept kept, bool today)
        {
            Online n = a.Net; SharedLeague l = n.League; string he = n.NameOf(other); int week = SharedLeague.WeekOf(Wk.Day(a.Season, m)); if (week != l.Week) { a.Snd.Bad(); a.Note("THE LEAGUE IS IN WEEK " + (l.Week + 1) + ". THIS GAME IS IN WEEK " + (week + 1)); return; } bool on = n.IsOnline(other), him = g != null && Online.AskedByHim(g), mine = g != null && Online.AskedByMe(g); List<string> w = new List<string>();
            string body = (kept != null ? "You two have begun this game: " + kept.Text + ".\n" : "") + (on ? he + " is online: play it now." : he + " is not online (" + Pages.Seen(n.LastSeen(other)) + ")."); w.Add(kept != null ? "CONTINUE LIVE" : "PLAY LIVE" + (on ? ": INVITE " + he : " (HE IS NOT HERE NOW)"));
            int comp, men; if (l.CanAdvance(out comp, out men) && comp > 0 && today) w.Add("LATER THIS WEEK"); if (him) { body += "\nHe asks to have it simulated."; w.Add("AGREE: SIMULATE IT"); w.Add("NO, WE PLAY IT"); } else if (mine) body += "\nYou have asked to have it simulated. He has not answered yet."; else w.Add("ASK TO SIMULATE IT"); body += "\nIt can be played live at any time this week. If it is still open when\nboth of you have advanced, it is simulated."; if (kept != null) body += "\nSimulated, it continues from there."; w.Add("BACK");
            a.Push(new Ask(Online.Title(a.Season, m), body, w.ToArray(), delegate(int r)
            {
                if (r < 0 || n.League != l) return; BoxScore b = null; string s = w[r]; if (s == "BACK") return; if (s.StartsWith("PLAY LIVE") || s.StartsWith("CONTINUE")) { n.Invite(other, m); return; } if (s.StartsWith("LATER")) l.PutAside(m); else if (s.StartsWith("ASK")) a.Note(l.AskSim(m) ? he + " GETS THE QUESTION" : "THAT IS NOT POSSIBLE FOR THIS GAME"); else if (s.StartsWith("AGREE")) { if (!l.AnswerSim(g, true)) a.Note("THAT IS NOT POSSIBLE ANY MORE"); else b = l.Score(l.KeyOf(m)); } else if (s.StartsWith("NO,")) l.AnswerSim(g, false); n.Renew(); a.SaveSeason(); if (b != null) a.Push(new BoxScreen(new List<BoxScore>(new BoxScore[] { b }), 0));
            }));
        }
        /// <summary>A game that was put aside, and then the other manager has left: the computer has his club.</summary>
        static void Alone(App a, Matchup m)
        {
            int k, x, y; Online.Key3(a.Season, m, out k, out x, out y); Kept kept = a.Net.Shelved(k, x, y); a.Push(new Ask(Online.Title(a.Season, m), "The computer manages the other club now." + (kept == null ? "" : "\nYou two had begun this game: " + kept.Text + ".\nSimulated, it continues from there. Played, it begins anew."), new string[] { "PLAY IT NOW", "SIMULATE IT", "BACK" }, delegate(int r)
            {
                if (a.Net.League == null) return; if (r == 0) a.Push(new PregameScreen(m)); else if (r == 1) { BoxScore b = a.Net.League.SimulateMine(m); a.Net.Renew(); a.SaveSeason(); if (b != null) a.Push(new BoxScreen(new List<BoxScore>(new BoxScore[] { b }), 0)); }
            }));
        }
        void Deals(Canvas c, bool active)
        {
            List<Deal> l = new List<Deal>(L.Deals); c.Panel(8, 44, 624, 296, "TRADE OFFERS BETWEEN MANAGERS"); int hit = List(c, active, l.Count, 62, 38, 7, delegate(int i, float y)
            {
                Deal d = l[i]; bool mine = d.From == L.Me; Player g = S.P(mine ? d.Give : d.Get), w = S.P(mine ? d.Get : d.Give); c.Text(mine ? "YOU ASKED " + N.NameOf(d.To) : N.NameOf(d.From) + " ASKS YOU", 18, y + 4, mine ? Ink.Dim : Ink.Gold); c.Text("YOU GIVE  " + Fmt.Pad(g.PosText, 3) + g.Name + " (" + Ratings.Overall(g) + ")", 18, y + 15, Ink.Text); c.Text("YOU GET   " + Fmt.Pad(w.PosText, 3) + w.Name + " (" + Ratings.Overall(w) + ")", 18, y + 26, Ink.Text); c.TextR(mine ? "NO ANSWER YET" : "YOUR ANSWER?", 620, y + 15, mine ? Ink.Dim : Ink.Gold);
            });
            if (l.Count == 0) { c.TextC("NO OFFERS", 320, 170, Ink.Dim); c.TextC("TO MAKE ONE, CHOOSE A MANAGER ON THE FIRST PAGE.", 320, 188, Ink.Dim); } Footer(c, "ok", "ANSWER", "page", "NEXT PAGE", "back", "BACK"); if (hit < 0 || hit >= l.Count) return; Deal o = l[hit]; bool my = o.From == L.Me; if (!N.Synced) { A.Snd.Bad(); A.Note("TRADES NEED THE CONNECTION"); return; }
            A.Push(new Ask(my ? "TAKE THE OFFER BACK?" : "ACCEPT THIS TRADE?", "You give  " + S.P(my ? o.Give : o.Get).Name + "\nYou get   " + S.P(my ? o.Get : o.Give).Name, my ? new string[] { "LET IT STAND", "TAKE IT BACK" } : new string[] { "ACCEPT", "REFUSE", "DECIDE LATER" }, delegate(int r) { if (r < 0 || !N.Synced) return; if (my) { if (r == 1) { N.TakenBack(o); L.Answer(o, false); } } else if (r == 1) L.Answer(o, false); else if (r == 0) { string no; if (!L.OfferOk(o.From, o.Get, o.Give, out no)) { A.Snd.Bad(); A.Note(no); return; } L.Answer(o, true); } N.Renew(); }));
        }
        void House(Canvas c, bool active)
        {
            uint ink; string line = N.Line(out ink); c.Panel(8, 44, 624, 124, L.Name + "  " + L.Year); c.Text("THE CODE FOR YOUR FRIENDS", 20, 66, Ink.Text); Pages.Code(c, L.Code, 130, 88, 2); Pages.Say(c, "They choose MULTIPLAYER, SEASONS WITH FRIENDS, JOIN A LEAGUE WITH A CODE.", 20, 118, 30, Ink.Dim); bool creator = L.Me == 0;
            c.Text("CONNECTION", 280, 66, Ink.Dim); c.Text(Canvas.Cut(line, 32), 370, 66, ink); c.Text("KEPT ON", 280, 79, Ink.Dim); c.Text(ConnectScreen.Short(N.InHouse ? "THIS PC" : L.Address.StartsWith("wss://") ? L.Address.Substring(6) : L.Address, 32), 370, 79, Ink.Text); bool wk = Wk.Kind(L); string[] k = { "PACE", wk ? "NOW" : "GAMES", wk ? "" : "APART", "COMPUTER", "10 RUNS", "AT BAT" }, v = { wk ? Rules.PaceName[0] : "EVERYBODY AT HIS OWN", wk ? (L.Weekly ? "WEEK " + (L.Week + 1) + " OF " + L.Weeks + ", " + Wk.Span(L, L.Week) : "THE POSTSEASON") : Pages.Games[Math.Max(0, Math.Min(2, L.Rules.Games))], wk ? "" : Pages.Apart(L.Rules.Apart), CartGame.DiffName[L.Rules.Skill & 3] + ", " + SettingsScreen.Minds[L.Smart ? 0 : 1], L.Rules.Mercy ? "ON" : "OFF", L.Rules.Live ? "STATS OF THIS SEASON" : "REAL-LIFE STATS" }; for (int i = 0, y = 95; i < 6; i++) if (k[i] != "") { c.Text(k[i], 280, y, Ink.Dim); c.Text(v[i], 370, y, Ink.Text); y += 12; }
            List<string> w = new List<string>(); if (N.Room == null || N.Room.State == RoomState.Refused || N.Room.State == RoomState.Offline) w.Add("CONNECT AGAIN|"); int lastw = Wk.Last(L); if (lastw >= 0) w.Add("THE LAST WEEK|" + Wk.Span(L, lastw)); if (creator) { w.Add("CHANGE THE RULES|"); w.Add("NEW MANAGERS MAY JOIN|" + (N.Room != null && N.Room.Locked ? "NO" : "YES")); } w.Add("GIVE UP YOUR CLUB|"); w.Add("BACK|"); c.Panel(8, 176, 624, w.Count * 20 + 12); if (active) sel = Move(sel, w.Count, true); sel = Math.Min(sel, w.Count - 1); int hit = -1;
            for (int i = 0; i < w.Count; i++) { float y = 182 + i * 20; if (c.Row(i, ref sel, 12, y, 616, 19) && active) hit = i; string[] p = w[i].Split('|'); c.Text(p[0], 24, y + 6, Ink.Text); if (p[1] != "") c.TextR(p[1], 618, y + 6, Ink.Gold); } Footer(c, "ok", "SELECT", "page", "NEXT PAGE", "back", "BACK"); if (!active) return; if (Back()) { A.Pop(); return; } if (Nav.Ok) hit = sel; if (hit < 0) return; A.Snd.Ok(); string s = w[hit].Split('|')[0];
            if (s == "BACK") A.Pop(); else if (s == "THE LAST WEEK") A.Push(new WeekScreen(lastw, false)); else if (s == "CONNECT AGAIN") N.Retry(); else if (s == "CHANGE THE RULES") A.Push(new NewLeagueScreen(L.Rules)); else if (s == "NEW MANAGERS MAY JOIN") { if (N.Room != null && N.Room.State == RoomState.Online) N.Room.Admin(N.Room.Locked ? 1 : 0, 0); else { A.Snd.Bad(); A.Note("THIS NEEDS THE CONNECTION"); } }
            else A.Push(new Ask("GIVE UP YOUR CLUB?", "The computer manages it from now on. Your results stay.\n" + (L.Closed ? "The regular season is over: you cannot take a club again\nand will not see this season any more." : "You can take another club, or this one if it is still free."), new string[] { "KEEP IT", "GIVE IT UP" }, delegate(int r) { if (r != 1) return; L.Leave(); N.Save(); N.Renew(); }));
        }
    }

    /// <summary>Somebody wants to play now.</summary>
    sealed class InviteScreen : Screen
    {
        readonly Meet call; int sel; double from = -1; public InviteScreen(Meet c) { call = c; Overlay = true; } public override bool Keeps { get { return true; } }
        public override void Frame(Canvas c, bool active)
        {
            if (!A.Net.Calls.Contains(call)) { if (active) { A.Pop(); A.Note("THE INVITATION WAS TAKEN BACK"); } return; } if (from < 0) { from = A.Time; A.Snd.Ok(); } string he = A.Net.NameOf(call.Other), t = A.Net.CallText(call), go = call.GoesOn; c.Rect(0, 0, 640, 360, 0xA0000000); c.Rect(130, 112, 380, 128, Ink.Deep); c.Box(130, 112, 380, 128, Ink.Gold); c.TextC(he + (go != "" ? " WANTS TO CONTINUE" : " WANTS TO PLAY"), 320, 124, Ink.Gold, he.Length < (go != "" ? 6 : 9) ? 2 : 1); c.TextC(t, 320, 150, Ink.Text); c.TextC(go != "" ? "YOUR GAME STANDS " + go : call.SameBuild ? "LIVE, NOW" : "HIS PROGRAM IS NOT THE SAME AS YOURS", 320, 164, call.SameBuild ? Ink.Dim : Ink.Red);
            string[] o = { "ACCEPT", "NOT NOW" }; if (active) sel = Move(sel, 2, true); int hit = -1; for (int i = 0; i < 2; i++) { float y = 186 + i * 20; if (c.Row(i, ref sel, 220, y, 200, 19) && active) hit = i; c.TextC(o[i], 320, y + 6, Ink.Text); } if (!active || A.Time < from + .4) return;       // a button that was meant for the page below does not count
            if (Nav.Ok) hit = sel; if (Back()) hit = 1; if (hit < 0) return; A.Snd.Ok(); A.Pop(); if (hit == 0) A.Net.Accept(call); else A.Net.Refuse(call);
        }
    }

    /// <summary>SIM AHEAD in a shared season: my own games are simulated day by day, those against other managers after the rule of the league.</summary>
    sealed class AheadScreen : Screen
    {
        readonly int target; readonly List<string> ticker = new List<string>(); double wait; bool end; int aside, played, stuck; string why = "";
        /// <param name="to">Stop when this day is reached.</param>
        public AheadScreen(int to) { target = to; }
        /// <summary>Everything has been simulated already: this page only shows what happened.</summary>
        public AheadScreen(List<string> done, int of) { foreach (string t in done) { ticker.Add(t.ToUpperInvariant()); played++; } end = true; week = of; } int week = -1;
        /// <summary>Week by week: what is left to do now.</summary>
        string Now(SharedLeague l, int comp, int men)
        {
            if (!l.Weekly || l.Week != week) return "Week " + (week + 1) + " is over."; if (l.Ready(l.Me)) return Wk.Missing(l) > 0 ? "You have advanced. " + (l.Week + 1 >= l.Weeks ? "The postseason" : "Week " + (l.Week + 2)) + " begins when all have." : "You have advanced."; if (comp > 0) return "";
            return men == 0 ? "Your week is done. Now you can advance." : (men == 1 ? "One game" : men + " games") + " against " + ConnectScreen.Short(Wk.Against(A), 40) + (men == 1 ? " is" : " are") + " still open. Play live this week, or advance: what is open when both of you have advanced is simulated.";
        }
        public override void Enter(App a) { base.Enter(a); a.Net.Batch = true; } public override void Leave() { A.Net.Batch = false; A.Net.Save(); }
        static bool Later(string t) { return t.IndexOf("ASIDE", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("LATER", StringComparison.OrdinalIgnoreCase) >= 0; }
        static string Mark(Season s) { int n = 0; foreach (Series q in s.Post) n += q.Games.Count; string m = s.Today + "/" + s.Post.Count + "/" + n + "/" + s.Shared.Open.Count; foreach (GameKey k in s.Shared.MyGamesToday()) m += "," + k.Code; return m; }
        public override void Frame(Canvas c, bool active)
        {
            Season s = A.Season; SharedLeague l = A.Net.League; if (l == null || s == null || s.Shared != l) { if (active) A.Pop(); return; } int had = s.Post.Count;
            if (active && !end && Back()) { end = true; why = "STOPPED"; } bool wk = l.Weekly; int comp = 0, men = 0; if (wk) { l.CanAdvance(out comp, out men); if (week < 0) week = l.Week; if (comp == 0 || l.Week != week || l.Ready(l.Me)) end = true; }
            if (active && !end && (wait -= A.Dt) <= 0)
            {
                int span = Math.Min(target, s.LastRegularDay + 25) - s.Today; for (int k = 0; k < (span > 60 ? 3 : 1) && !end; k++)
                {
                    bool late = s.Post.Count == 0 && s.Today > s.LastRegularDay && target > s.LastRegularDay && l.Blocked == "";      // the calendar is through, but games are left that I may simulate alone
                    if (s.SeasonOver || s.Today >= target && !late || had == 0 && s.Post.Count > 0) { end = true; break; } if (l.Weekly) { l.CanAdvance(out comp, out men); if (comp == 0 || l.Week != week) { end = true; break; } } string was = Mark(s); foreach (string t in l.SimDay()) { ticker.Add(week < 0 ? t.ToUpperInvariant() : t.ToUpperInvariant().Replace("PUT ASIDE", "FOR LATER")); if (Later(t)) aside++; else played++; } A.Net.Fresh(); s = A.Season;
                    if (Mark(s) == was) { A.Net.Renew(); s = A.Season; if (Mark(s) == was && ++stuck > 2) { end = true; why = l.Waiting != "" ? l.Waiting : l.Blocked != "" ? l.Blocked : "THE CALENDAR CANNOT CONTINUE"; } } else stuck = 0;
                } wait = span > 40 ? .02 : .09; if (end) { A.Net.Batch = false; A.Net.Save(); }
            }
            Header(c, end ? "SIMULATED" : "SIMULATING", week >= 0 ? "WEEK " + (week + 1) + " OF " + l.Weeks : Fmt.Date(s.TodayDate)); c.Panel(20, 34, 380, 300, "YOUR GAMES"); int n = Math.Min(24, ticker.Count); for (int i = 0; i < n; i++) { string t = ticker[ticker.Count - n + i]; c.Text(Canvas.Cut(t, 45), 30, 52 + i * 11.5f, t.Contains(" W ") ? Ink.Green : t.Contains(" L ") ? Ink.Red : Later(t) ? Ink.Gold : Ink.Dim); } Record r = s.Rec[s.UserTeam]; c.TextR(r.W + "-" + r.L, 392, 38, Ink.Text);
            c.Panel(408, 34, 212, 300, end ? "DONE" : "GOING AHEAD" + Pages.Dots(A.Time)); float y = Pages.Say(c, played + (played == 1 ? " GAME" : " GAMES") + " SIMULATED" + (aside > 0 ? "\n" + aside + (week >= 0 ? " LEFT FOR LATER" : " PUT ASIDE") : ""), 416, 54, 25, Ink.Text) + 6; if (why != "") y = Pages.Say(c, why, 416, y, 25, Ink.Gold) + 6; if (week >= 0) y = Pages.Say(c, end ? Now(l, comp, men) : "", 416, y, 25, Ink.Dim) + 6; else if (aside > 0) y = Pages.Say(c, "Games against other managers wait under MANAGERS, OPEN GAMES. Play them live whenever you two like, or agree to simulate them.", 416, y, 25, Ink.Dim) + 6; if (end) { uint ink; c.Text(Canvas.Cut(A.Net.Line(out ink), 25), 416, 318, ink); }
            if (end) Footer(c, "ok", "CONTINUE", "back", "BACK"); else Footer(c, "back", "STOP HERE"); if (active && end && (Nav.Ok || In.Click || Nav.Back || A.ForceFast)) { A.Snd.Ok(); A.Pop(); }
        }
    }
}

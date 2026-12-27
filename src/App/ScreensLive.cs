using System;
using System.Collections.Generic;
using System.IO;
using RbiSeason.Game;
using RbiSeason.Net;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// A game against somebody on another PC. The consoles on both sides run in step (NetPlay); view, sound and controls are everybody's own. A menu does not end the connection, it only makes the other side wait.
    /// Tells through done how it has ended, exactly once.
    /// </summary>
    sealed class LiveScreen : PlayScreen
    {
        readonly LiveSetup set; readonly IRoom room; readonly int other; readonly string name; readonly bool host; readonly Action<LiveScreen, LiveEnd> done; PeerLink link; NetPlay net; readonly List<byte[]> early = new List<byte[]>(); readonly object gate = new object();
        double endAt = -1, house = 1; int half = -1; bool told, asked, healed; string mark = ""; double markAt = -9;

        /// <summary>otherName: how the other player is called on this page. host: this side has the first controller and decides when the two do not agree.</summary>
        public LiveScreen(LiveSetup setup, IRoom room, int other, string otherName, bool host, Action<LiveScreen, LiveEnd> done) { set = LiveSetup.FromBytes(setup.ToBytes(), delegate { return setup.Cart.Lg; }); this.room = room; this.other = other; this.host = host; this.done = done; name = Plain(otherName); }
        static string Plain(string s) { string t = ""; foreach (char q in (s ?? "").ToUpperInvariant()) if (q >= ' ' && q <= '~' && t.Length < 14) t += q; t = t.Trim(); return t == "" ? "THE OTHER PLAYER" : t; }

        /// <summary>The box score as it stands; after LiveEnd.Finished the final one, the same on both sides.</summary>
        public BoxScore Box { get { return net.Game.Box; } }
        /// <summary>The console of the game, for a save state of its end.</summary>
        public CartGame Played { get { return net.Game; } }
        /// <summary>The running game, packed: goes into LiveSetup.Resume when it is taken up again. FrameNo: how far it is.</summary>
        public byte[] Snapshot() { return net.Game.M.Jammed ? null : LivePack.Snapshot(net.Game); } public int FrameNo { get { return net == null ? set.ResumeFrame : net.Frame; } }
        public LiveSetup Setup { get { return set; } } public bool Simulated { get { return net.Simulated; } } public string Why { get { return net.Why; } }
        /// <summary>The page has told how the game has ended: it only waits to be taken away.</summary>
        public bool Told { get { return told; } }
        /// <summary>Set when done is called while this page is being removed anyway (the window is closed): then done only stores the result and must not touch the pages.</summary>
        public bool Closing;
        /// <summary>The league's season: for the simulator (host only) and for the size of the crowd. May be null.</summary>
        public Season Lines; /// <summary>Which game of the league it is; null: an exhibition.</summary>
        public Matchup Of;
        /// <summary>Called with a snapshot and its frame every half-inning and when the game is suspended.</summary>
        public Action<byte[], int> Keep;
        /// <summary>A message of the room whose first byte is 1 to 15. From any thread.</summary>
        public void Hear(int from, byte[] data) { lock (gate) { if (link == null) { if (from == other && early.Count < 200) early.Add(data); return; } } link.Hear(from, data); }
#if TEST
        public NetPlay TestNet { get { return net; } }
#endif

        public override void Enter(App a)
        {
            base.Enter(a); PeerLink l = new PeerLink(room, other, set.Session, a.Cfg.Bool("direct", true)); net = new NetPlay(set, l, host, Fresh); net.Lines = Lines; net.Of = Of; net.Renewed = Again; lock (gate) { foreach (byte[] d in early) l.Hear(other, d); early.Clear(); link = l; } room.Busy = true;
            light = Hours.Night(a.Cfg, net.Game.Set.Park, set.Cart.Season && Of != null ? Lines : null, Of, set.Session.GetHashCode() & 0xFFFF); net.Game.Set.Night = light; if (Lines != null && set.Cart.Season) try { Matchup m = new Matchup(); m.Away = set.Cart.Team[0]; m.Home = set.Cart.Team[1]; m.Day = Lines.Today; house = CrowdSound.House(m, Lines); } catch (Exception) { house = 1; } Begin(net.Game.M);
        }
        /// <summary>Until the first frame has run the console shows only its leftovers from being switched on: then the page stays black.</summary>
        bool drawn;
        /// <summary>A console for this game. The ballpark's pictures write their colours into the cartridge's program, so they belong to it from the start, on both sides and in every view.</summary>
        CartGame Fresh() { return Console(A, set); }
        public static CartGame Console(App a, LiveSetup set) { set.Cart.Park = set.ParkCode == "" ? null : Sites.Of(set.ParkCode); CartGame g = new CartGame(a.Rom, set.Cart); if (g.M.Park != null) Sites.Picture(g.M, a.Park.Map, g); return g; }
        /// <summary>The game goes on from the other side's snapshot, on a new console: views, sound, stands and announcer begin with it.</summary>
        bool light; void Again() { double h = hintUntil; net.Game.Set.Night = light; Begin(net.Game.M); hintUntil = h; if (A.Top != this) A.Snd.Source = null; half = -1; if (net.Heals > 0 && !healed) { healed = true; A.Note("THE TWO CONSOLES WERE MADE EQUAL AGAIN"); } }

        protected override bool Live { get { return true; } } protected override bool Running { get { return !told && !net.Ended && !net.Game.Finished; } } protected override CartGame Game { get { return net.Game; } } protected override double House { get { return house; } }
        protected override bool Quiet { get { return net.Stalled > .3; } } protected override void Tick() { }
        protected override bool Next() { bool made = net.Step(In.PadFor(0, true)); if (made) { drawn = true; int h = net.Game.Inning * 2 + net.Game.Half; if (h != half) { half = h; if (Keep != null && !net.Game.Finished) Keep(Snapshot(), net.Frame); } } return made; }

        /// <summary>The connection, once a picture, whatever page is on top.</summary>
        public override void Always(bool away)
        {
            if (told) return; net.Pictures = A.Top == this && !away ? A.Ease.Rate : 0; net.Menu = A.Top != this; net.Away = away; net.Poll(); if (net.Refused) { net.Refused = false; A.Note(name + " WANTS TO PLAY ON"); } if (net.HisWish && !asked && !net.Wish) A.Note(name + " ASKS TO SIMULATE THE REST - SEE THE MENU"); asked = net.HisWish; if (net.Ended) Finish(net.End);
        }
        void Finish(LiveEnd how)
        {
            if (told) return; told = true; if (how != LiveEnd.Finished && how != LiveEnd.Left) Store(); for (int i = 0; i < 20 && A.Top != this; i++) A.Pop(); A.Snd.Source = null; if (net.Why == "LEFT") A.Note(name + (how == LiveEnd.Suspended ? " HAS LEFT. THE GAME CAN CONTINUE LATER" : " HAS LEFT THE GAME")); else if (net.Why != "") A.Note(net.Why); done(this, how);
        }
        void Store() { if (Keep != null && !net.Game.Finished && net.Frame > 0) try { Keep(Snapshot(), net.Frame); } catch (IOException) { } }
        /// <summary>The page goes. If that is not because the game is over, the window is being closed: a finished game counts, another one is suspended.</summary>
        public override void Leave()
        {
            base.Leave(); if (!told) { told = true; Closing = true; LiveEnd how = net.Game.Finished ? LiveEnd.Finished : LiveEnd.Suspended; if (how == LiveEnd.Suspended) Store(); net.Leave(true); done(this, how); } room.Busy = false; net.Dispose();
        }

        public override void Frame(Canvas c, bool active)
        {
            if (told) return; Step(active); Hud(c, active); if (Bare) return; if (!drawn && !net.Game.Finished) c.Rect(0, 0, 640, 360, 0xFF000000); Mark(c); if (!net.Game.Finished) { Waiting(c, active); return; } if (endAt < 0) endAt = In.Now + 1.2;
            BoxScore b = net.Game.Box; float y = three && A.ModernStyle ? 268 : 178; c.Rect(170, y, 300, 74, Ink.Deep | 0xFF000000); c.Box(170, y, 300, 74, Ink.Gold); c.TextC(net.Simulated ? "FINAL (SIMULATED)" : "FINAL", 320, y + 8, Ink.Gold); for (int i = 0; i < 2; i++) { Team t = set.Cart.Lg.Teams[b.TeamOf(i)]; TeamChip(c, t, 186, y + 24 + i * 15); c.Text(t.FullName.ToUpperInvariant(), 200, y + 24 + i * 15, Ink.Text); c.TextR(b.Runs[i].ToString(), 456, y + 24 + i * 15, b.WinnerSide == i ? Ink.Gold : Ink.Text); }
            c.TextC(net.Over ? "PRESS ANY BUTTON" : "COMPARING THE BOX SCORES...", 320, y + 58, Ink.Dim); if (active && net.Over && In.Now > endAt && (Nav.Any || In.Click || A.ForceFast)) { A.Snd.Ok(); Finish(LiveEnd.Finished); }
        }

        string MenuKey { get { Device d = In.Key1; foreach (Device x in In.All()) if (In.PadLast && x != In.Key1 && x != In.Key2) { d = x; break; } return d.BindText(Act.Menu); } }
        /// <summary>Why the game stands still.</summary>
        void Waiting(Canvas c, bool active)
        {
            double t = net.Stalled; string s = null; Member m = room.Find(other); bool cut = link.Silent > 1.5 && (room.State != RoomState.Online || m != null && !m.Online);
            if (net.Simulating) s = "SIMULATING THE REST..."; else if (t < .3 || !active) return; else if (cut && room.State == RoomState.Refused) s = room.Problem; else if (cut && room.State != RoomState.Online) s = "RECONNECTING..."; else if (cut) s = name + " HAS LOST THE CONNECTION - WAITING"; else if (link.Silent < 1.5 && net.HisAway) s = name + "'S WINDOW IS MINIMIZED"; else if (link.Silent < 1.5 && net.HisMenu) s = name + " IS IN THE MENU"; else if (t > .7) s = "WAITING FOR " + name; if (s == null) return;
            string u = t < 10 ? "" : (t < 60 ? (int)t + " SECONDS" : (int)(t / 60) + (t < 120 ? " MINUTE" : " MINUTES")) + "    " + MenuKey + ": MENU"; float w = Math.Max(s.Length, u.Length) * 8 + 24, y = 150; c.Rect(320 - w / 2, y, w, u == "" ? 20 : 33, 0xE0000000); c.Box(320 - w / 2, y, w, u == "" ? 20 : 33, Ink.Gold); c.TextC(s, 320, y + 6, Ink.Text); if (u != "") c.TextC(u, 320, y + 19, Ink.Dim);
        }
        /// <summary>The way, the round trip, and how many frames my pad is held back; small, at the edge.</summary>
        void Mark(Canvas c)
        {
            if (!A.Cfg.Bool("netmark", true)) return; if (In.Now - markAt > 1) { markAt = In.Now; string r = link.Route; mark = r == "" ? "NO CONNECTION" : r + (link.Timed ? " " + Math.Round(link.Rtt * 1000) + " MS" : "") + " DELAY " + net.Delay; if (net.Pictures > 0 && net.Pictures < Ease.Few) mark += "  THIS PC IS SLOW: " + net.Pictures + " FPS"; else if (net.HisPictures > 0 && net.HisPictures < Ease.Few) mark += "  " + name + "'S PC IS SLOW: " + net.HisPictures + " FPS"; } float w = mark.Length * 8 + 6, x = three && A.ModernStyle ? 135 : 638 - w; c.Rect(x, 1, w, 10, 0x90000000); c.Text(mark, x + 3, 2, link.Route == "" ? Ink.Gold : Ink.Dim);       // the modern view has a picture of a base in that corner
        }

        protected override void Menu()
        {
            CartGame g = net.Game; bool shown = A.Cfg.Bool("netmark", true); string sim = net.HisWish && !net.Wish ? "YES, SIMULATE THE REST" : net.Wish ? "DO NOT SIMULATE THE REST" : "ASK TO SIMULATE THE REST"; List<string> o = new List<string>(new string[] { "BACK TO THE GAME", three ? "SWITCH TO THE CLASSIC VIEW" : "SWITCH TO THE 3D VIEW", sim, "CONTROLS", "SETTINGS", shown ? "HIDE THE CONNECTION MARK" : "SHOW THE CONNECTION MARK", "LEAVE THE GAME", "BOX SCORE AND LINEUPS" }); if (net.HisWish && !net.Wish) o.Insert(3, "NO, PLAY ON"); bool no = o.Count == 9;
            A.Push(new Ask("GAME MENU", (g.Inning < 1 ? "Before the first pitch" : (g.Half == 0 ? "Top" : "Bottom") + " of inning " + g.Inning + ", " + g.Outs + " out") + "\n" + (no ? name + " asks to simulate the rest." : net.Wish ? "Waiting for " + name + "'s answer: simulate the rest?" : name + " waits while you are here."), o.ToArray(), delegate(int r)
            {
                if (told) return; if (no && r > 3) r--; else if (no && r == 3) { net.Ask(false); return; } if (r == 1) { three = !three; A.Cfg.Set("view3d", three); } else if (r == 2) { net.Ask(!net.Wish); if (net.Wish && !net.HisWish) A.Note(name + " HAS BEEN ASKED. THE GAME CONTINUES MEANWHILE"); }
                else if (r == 3) A.Push(new ControlsScreen()); else if (r == 4) A.Push(new SettingsScreen()); else if (r == 7) A.Push(new BoardScreen(net.Game)); else if (r == 5) { A.Cfg.Set("netmark", !shown); A.Cfg.Save(); }
                else if (r == 6) A.Push(new Ask("LEAVE THE GAME?", set.Cart.Season ? "The game is put aside for both of you.\nYou can continue later from this very moment." : "The game ends for both of you.", new string[] { "KEEP PLAYING", "LEAVE" }, delegate(int q) { if (q == 1 && !told) { net.Leave(); Finish(net.End); } }));
            }));
        }
    }
}

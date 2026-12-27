using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Net
{
    /// <summary>
    /// Two consoles in step. Both computers run the same game and exchange nothing but what is held on the controllers; a frame is only made when both pads for it are there. What I hold now counts Delay frames later,
    /// so that it has arrived over there in time. If a side is lost or the two consoles should ever differ, the one with the later frame (or the host) sends its whole game, and both go on from there.
    /// No drawing, no sound, no window: LiveScreen shows it, a console program can test it. Everything runs on the thread that calls Poll and Step.
    /// </summary>
    public sealed class NetPlay : IDisposable
    {
        const int Ring = 1024, MostDelay = 12, MostPads = 64, Head = 42;
        // what a packet says about its sender
        const int InMenu = 1, IsAway = 2, WantsAll = 4, IsDone = 8, IsFresh = 16, IsSimulating = 32, IsHost = 64;
        // letters
        const byte AllOfIt = 1, TheBox = 2, WishSim = 3, NoSim = 4, Leaving = 5;

        public readonly LiveSetup Set; public readonly PeerLink Link; public readonly bool Host; readonly Func<CartGame> make; readonly uint finger;
        public CartGame Game { get; private set; }
        /// <summary>Another CartGame has taken the place of the old one (a snapshot was loaded): whoever watches the console begins anew.</summary>
        public Action Renewed;

        public NetPlay(LiveSetup set, PeerLink link, bool host, Func<CartGame> make)
        {
            Set = set; Link = link; Host = host; this.make = make; byte[] b = Guid.NewGuid().ToByteArray(); life = (ushort)(b[0] | b[1] << 8); if (life == 0) life = 1; Game = make(); finger = Game.Finger(); now = Now; frameAt = heardAt = now; if (set.Resume != null && !LivePack.Load(Game, set.Resume)) Game = make(); Rewind();
        }
        static double Now { get { return PeerLink.Clock(); } }

        // ------------------------------------------------------------------ what the screen wants to know

        public int Frame { get { return Game.Frames; } } public int Delay { get { return delay; } }
        /// <summary>I look at a menu, or my window is away: my side sends no pads, so the other one waits.</summary>
        public bool Menu, Away;
        public bool HisMenu { get { return (his & InMenu) != 0; } } public bool HisAway { get { return (his & IsAway) != 0; } } public bool HisSim { get { return (his & IsSimulating) != 0; } }
        /// <summary>Both sides play from the same snapshot, and both know it.</summary>
        public bool Synced { get { return synced && sure; } } public bool Met { get { return hisLife != 0; } }
        /// <summary>For how many seconds the game has been waiting for the other side; 0 while it runs.</summary>
        public double Stalled { get { return Game.Finished || Ended ? 0 : waiting ? now - frameAt : 0; } } bool waiting = true;
        /// <summary>The last out has been made here. Over: and over there as well, with the same box score (or he does not answer any more).</summary>
        public bool Over { get; private set; } public bool Simulated { get; private set; }
        public bool Ended { get; private set; } public LiveEnd End { get; private set; } public string Why = "";
        /// <summary>Simulate the rest: I want it, he wants it. It happens when both do.</summary>
        public bool Wish { get; private set; } public bool HisWish { get; private set; } public bool Refused; public bool Simulating { get { return rest != null || HisSim; } }
        public int Heals, Waits, Stalls, Gives, Late;       // how often the consoles were made equal again, a frame was waited for level running, the game stood still, a snapshot was sent; frames that stood still
        /// <summary>The league's season, for the simulator (host only); null: a plain one is made.</summary>
        public Season Lines;
        /// <summary>Which game of the league this is (host only): its day tells the simulator who is rested. null: an exhibition.</summary>
        public Matchup Of;
        /// <summary>How many pictures a second each side draws, 0 not known. It only tells the players whose PC is slow; older versions send 0.</summary>
        public int Pictures, HisPictures;

        // ------------------------------------------------------------------ pads

        readonly byte[] mine = new byte[Ring], theirs = new byte[Ring]; int mineTop, hisTop, acked, delay = 3; byte carry, last; bool fill; ushort life, hisLife, oldLife; byte epoch, hisEpoch; bool synced, sure, fresh = true, want; int his, hisFrame; double now, frameAt, heardAt, gaveAt = -99;
        /// <summary>Both queues begin at the frame where the console stands.</summary>
        void Rewind() { mineTop = hisTop = acked = Game.Frames; carry = last = 0; fill = true; sure = false; known = false; hisLagKnown = false; ResetSpare(); for (int i = 0; i < Checks; i++) { myAt[i] = hisAt[i] = -1; } lastCheck = -1; waiting = true; frameAt = now; }
        void Begin(byte e) { epoch = e; synced = true; fresh = false; want = false; Rewind(); guess = Link.Timed ? Now + .5 : double.MaxValue; delay = Link.Timed ? Need : 4; }
        /// <summary>The delay this way needs, as far as its times are known. guess: until then the delay follows them, half a second from the first known time on (the very first answers may have
        /// waited for the other program, and the direct way may be found just now), instead of growing only after pads have come too late, or shrinking in many seconds.</summary>
        int Need { get { return Math.Max(1, Math.Min(Link.Direct ? MostDelay / 2 + 1 : MostDelay - 2, (int)Math.Ceiling((Link.Rtt / 2 + Link.Jitter * 2) * 60) + 1)); } } double guess;

        bool Holding { get { return Menu || Away; } }

        /// <summary>A frame is due, and this is what I hold. True: the console has made it. False: it stands still (Stalled), or everything is over.</summary>
        public bool Step(Pad pad)
        {
            now = Now; if (Ended || Game.Finished) { waiting = false; return false; } if (rest != null) return false; if (!Synced) { waiting = true; Speak(false); return false; } int f = Game.Frames; byte p = (byte)pad;
            if (Host && Wish && HisWish && Game.Quiet) { StartRest(); Speak(true); return false; }
            if (now < guess && Link.Timed) { if (guess == double.MaxValue) guess = now + .5; delay = Math.Max(Math.Min(4, delay), Need); } carry |= (byte)(p & ~last); last = p; bool changed = false; if (!Holding)
            {
                int top = f + delay + 1; if (fill) { fill = false; while (mineTop < top - 1) mine[mineTop++ & Ring - 1] = 0; }       // after a pause nothing is held for the first moments
                for (int i = 0; i < 2 && mineTop < top; i++) { byte v = (byte)(p | carry); if (mineTop > acked && v != mine[mineTop - 1 & Ring - 1]) changed = true; mine[mineTop++ & Ring - 1] = v; carry = 0; }       // the delay has grown: the same pad twice; it has shrunk: none this time, but a new press is not forgotten
            }
            else { fill = true; carry = 0; }
            bool have = hisTop > f, both = !Holding && (his & (InMenu | IsAway)) == 0; Spare(have ? hisTop - f - 1 : -1, both);
            if (!have || mineTop <= f) { if (!waiting) { waiting = true; Stalls++; } Late++; Speak(changed); return false; }
            if (both && known && hisLagKnown && now - levelAt > .5) { double ahead = (myLag - hisLag) / 2; int gap = ahead > 4 ? 2 : ahead > 2.5 ? 6 : 20; if (ahead > 1 && f - skipAt >= gap) { skipAt = f; Waits++; myLag -= 1; hisLag += 1; Speak(changed); return false; } }
            Pad a = (Pad)mine[f & Ring - 1], b = (Pad)theirs[f & Ring - 1]; try { if (Host) Game.Frame(a, b); else Game.Frame(b, a); } catch (Exception) { Stop(LiveEnd.Broken, "THE GAME PROGRAM STOPPED"); return false; }
            waiting = false; frameAt = now; f++; if ((f & 63) == 0) { int i = f / 64 % Checks; myAt[i] = f; mySum[i] = Game.Sum(); lastCheck = i; Compare(i); } if (Game.Finished) Finish(); Speak(changed || Game.Finished); return true;
        }

        // ------------------------------------------------------------------ running level, and how much delay is needed

        double myLag, hisLag, levelAt; bool known, hisLagKnown; int skipAt;
        // he measures how early my pads arrive (the smallest reserve in half a second, below 0: so many frames too late), I measure his; each side sets its own delay from what the other one reports
        double bucketAt; int least = 127, late; bool spoilt; byte bucket; sbyte spare = 127; byte hisBucket; readonly List<int> reserve = new List<int>(); int deaf;
        void ResetSpare() { bucketAt = now; least = 127; late = 0; spoilt = true; spare = 127; reserve.Clear(); deaf = 4; levelAt = now; }
        void Spare(int frames, bool both)
        {
            if (!both) { spoilt = true; known = hisLagKnown = false; levelAt = now; } if (frames < 0) { late++; frames = -late; if (late > 24) spoilt = true; } else late = 0; least = Math.Min(least, frames); if (now - bucketAt < .5) return;       // more than 24: a real halt, no delay would help against that
            spare = spoilt || least == 127 ? (sbyte)127 : (sbyte)Math.Max(-30, Math.Min(100, least)); bucket++; bucketAt = now; least = 127; spoilt = !both;
        }
        void Reported(byte no, sbyte s)
        {
            if (no == hisBucket) return; hisBucket = no; if (s == 127 || Holding) return; if (deaf > 0) { deaf--; return; } reserve.Add(s); if (reserve.Count > 12) reserve.RemoveAt(0);
            int n = reserve.Count, a = 99, b = 99; for (int i = Math.Max(0, n - 4); i < n; i++) { int v = reserve[i]; if (v < a) { b = a; a = v; } else if (v < b) b = v; }       // the second smallest of the last two seconds: one late packet changes nothing
            if (n >= 2 && b < 0 && delay < MostDelay) { delay = Math.Min(MostDelay, delay + Math.Max(1, Math.Min(3, -b))); reserve.Clear(); deaf = 2; return; } if (n < 6) return;
            a = b = 99; foreach (int v in reserve) if (v < a) { b = a; a = v; } else if (v < b) b = v; if (delay > 1 && (b >= 3 || n == 12 && b >= 1 && a >= 0)) { delay = Math.Max(1, delay - Math.Max(1, b / 2)); reserve.Clear(); deaf = 1; }       // far too careful: down soon; a little: only after six quiet seconds
        }

        // ------------------------------------------------------------------ packets

        double saidAt = -99; int saidTop = -1, saidFrame;
        /// <summary>Straight: every frame. Through the room as well (some 7000 requests of the relay for a game of 20 minutes): waiting for the next packet would be felt as delay on the pad. While nothing moves: only signs of life.</summary>
        void Speak(bool changed)
        {
            double since = now - saidAt; bool moved = mineTop != saidTop || Game.Frames != saidFrame; if (Link.Direct ? moved || since > .1 : since > .012 && (moved || changed || late1) || since > (Synced && waiting ? .5 : .2)) { late1 = false; Say(); } else if (changed) late1 = true;
        }
        bool late1;       // a change that had to wait for its turn
        int flagsSaid; int Flags { get { return (Menu ? InMenu : 0) | (Away ? IsAway : 0) | (want ? WantsAll : 0) | (Game.Finished ? IsDone : 0) | (fresh ? IsFresh : 0) | (rest != null ? IsSimulating : 0) | (Host ? IsHost : 0); } }
        void Say()
        {
            saidAt = now; saidTop = mineTop; saidFrame = Game.Frames; flagsSaid = Flags; int n = synced ? Math.Min(MostPads, mineTop - acked) : 0; byte[] b = new byte[Head + n]; MemoryStream m = new MemoryStream(b); BinaryWriter w = new BinaryWriter(m);
            w.Write(0); w.Write((byte)flagsSaid); w.Write(epoch); w.Write(life); w.Write(synced ? hisLife : (ushort)0); w.Write(finger); w.Write(Game.Frames); w.Write((short)(known ? Math.Max(-9000, Math.Min(9000, myLag * 16)) : short.MinValue)); w.Write(bucket); w.Write(spare); w.Write(hisTop); w.Write(acked);
            bool done = Game.Finished; w.Write(done ? -1 : lastCheck < 0 ? 0 : myAt[lastCheck]); w.Write(done ? Game.Box.Sum() : lastCheck < 0 ? 0 : mySum[lastCheck]); w.Write((byte)n); w.Write((byte)Math.Max(0, Math.Min(255, Pictures))); for (int i = 0; i < n; i++) b[Head + i] = mine[acked + i & Ring - 1]; uint h = LivePack.Sum(b, 4, b.Length); for (int i = 0; i < 4; i++) b[i] = (byte)(h >> i * 8); Link.Send(b);
        }

        void Take(byte[] b)
        {
            if (b.Length < Head || BitConverter.ToUInt32(b, 0) != LivePack.Sum(b, 4, b.Length)) return; BinaryReader r = new BinaryReader(new MemoryStream(b)); r.ReadInt32(); int flags = r.ReadByte(); byte e = r.ReadByte(); ushort l = r.ReadUInt16(), to = r.ReadUInt16(); uint fp = r.ReadUInt32(); int f = r.ReadInt32(); short lag = r.ReadInt16(); byte no = r.ReadByte(); sbyte s = r.ReadSByte(); int ack = r.ReadInt32(), first = r.ReadInt32(), at = r.ReadInt32(); uint sum = r.ReadUInt32(); int n = r.ReadByte(), rate = r.ReadByte();
            if (l == 0 || l == oldLife || f < 0 || first < 0 || n > MostPads || Head + n > b.Length || ((flags & IsHost) != 0) == Host) return; if (fp != finger) { Stop(LiveEnd.Broken, "THE TWO PROGRAMS ARE NOT THE SAME"); return; }
            if (l != hisLife) { oldLife = hisLife; hisLife = l; if (oldLife != 0) { synced = sure = false; waiting = true; gaveAt = -99; } hisFrame = -1; } heardAt = now; hisEpoch = e; bool new_ = f >= hisFrame || e != epoch; if (new_) { his = flags; HisPictures = rate; }
            if (!synced || to != life || e != epoch) { hisFrame = f; Settle(e, to, f, flags); return; }
            if (!sure) { sure = true; frameAt = now; hisFrame = f; levelAt = now; } if (ack > acked && ack <= mineTop) acked = ack; for (int i = 0; i < n; i++) if (first + i == hisTop && hisTop < Game.Frames + 256) theirs[hisTop++ & Ring - 1] = b[Head + i]; if (!new_) return;
            if ((flags & (InMenu | IsAway | IsDone)) == 0 && !Holding && !Game.Finished) { double d = Game.Frames - f; if (!known) { known = true; myLag = d; } else myLag += (d - myLag) * (Link.Direct ? .04 : .1); if (lag != short.MinValue) { hisLagKnown = true; hisLag = lag / 16.0; } } hisFrame = f; Reported(no, s);
            if ((flags & IsDone) != 0) { hisDone = true; hisBox = sum; Agree(); } else if (at > 0 && (at & 63) == 0) { int i = at / 64 % Checks; hisAt[i] = at; hisSum[i] = sum; Compare(i); }
            if (Host && (flags & WantsAll) != 0 && !Game.Finished) Heal();
        }

        // ------------------------------------------------------------------ check numbers, and making the consoles equal

        const int Checks = 32; readonly int[] myAt = new int[Checks], hisAt = new int[Checks]; readonly uint[] mySum = new uint[Checks], hisSum = new uint[Checks]; int lastCheck = -1, bad; double healedAt = -99;
        void Compare(int i) { if (myAt[i] < 0 || myAt[i] != hisAt[i] || mySum[i] == hisSum[i]) return; if (Host) Heal(); else if (!want) { want = true; Say(); } }
        void Heal() { if (now - healedAt > 120) bad = 0; healedAt = now; Heals++; if (++bad > 5) { Stop(LiveEnd.Broken, "THE TWO GAMES DO NOT AGREE"); return; } Give(); }
        /// <summary>My game counts from here on.</summary>
        void Give()
        {
            byte e = (byte)(Math.Max(1, Math.Max((int)epoch, hisEpoch)) + 1); if (e < 2 || e > 250) { Stop(LiveEnd.Broken, "THE TWO GAMES DO NOT AGREE"); return; } Begin(e); gaveAt = now; Gives++; Post();
        }
        void Post() { byte[] s = LivePack.Snapshot(Game); MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); w.Write(AllOfIt); w.Write(epoch); w.Write(hisLife); w.Write(life); w.Write(s); w.Flush(); Link.Reliable(m.ToArray()); Say(); }

        /// <summary>The other side does not play from where I play. Who gives, who takes?</summary>
        void Settle(byte e, ushort to, int f, int flags)
        {
            if (fresh && e <= 1 && ((flags & IsFresh) != 0 || to == life) && f == Game.Frames) { Begin(1); Say(); return; }       // both have just come, with the same game
            if (synced) { if (epoch > e || epoch == e && Host) { if (epoch > 1 && now - gaveAt > 4 && Link.Pending == 0 && gaveAt > 0) { gaveAt = now; Post(); } } return; }       // mine is on its way to him, or his to me
            if (Game.Frames > f || Game.Frames == f && Host) Give(); else if (now - saidAt > .1) Say();
        }

        void Letters()
        {
            byte[] d; while (Link.Letter(out d)) if (d.Length > 0) switch (d[0])
                    {
                        case AllOfIt: if (d.Length > 6 && !Over) Accept(d); break;
                        case TheBox: if (d.Length > 2) Result(d[1] == 1, d); break;
                        case WishSim: if (d.Length < 2) break; if (d[1] < round) { Link.Reliable(new byte[] { NoSim, round }); break; } round = d[1]; HisWish = true; break;
                        case NoSim: if (Wish && !HisWish) Refused = true; Wish = HisWish = false; if (d.Length > 1) round = Math.Max(round, d[1]); break;
                        case Leaving: if (Game.Finished) Over = true; else if (lastBox != null) Put(lastBox, false); else Stop(Set.Cart.Season || d.Length > 1 && d[1] == 1 ? LiveEnd.Suspended : LiveEnd.Left, "LEFT"); break;
                    }
        }
        void Accept(byte[] d)
        {
            byte e = d[1]; ushort to = (ushort)(d[2] | d[3] << 8), from = (ushort)(d[4] | d[5] << 8); if (to != life || from == 0 || from == oldLife || e < 2 || e < epoch || e == epoch && (Host || synced && sure)) return; byte[] s = new byte[d.Length - 6]; Buffer.BlockCopy(d, 6, s, 0, s.Length); CartGame g = make();
            if (!LivePack.Load(g, s)) { if (++refusals > 3) Stop(LiveEnd.Broken, "THE TWO GAMES DO NOT AGREE"); return; } bool again = !fresh && synced; Game = g; hisLife = from; hisFrame = g.Frames; hisEpoch = e; rest = null; if (again) Heals++; Begin(e); if (Renewed != null) Renewed(); if (Game.Finished) Finish(); Say();
        }
        int refusals;

        // ------------------------------------------------------------------ the end

        bool hisDone; uint hisBox; double doneAt = -1;
        void Finish() { if (doneAt >= 0) return; if (Game.M.Jammed && !Game.Box.Final) { Stop(LiveEnd.Broken, "THE GAME PROGRAM STOPPED"); return; } doneAt = now; waiting = false; SendBox(); Agree(); if (!Host && !Over && lastBox != null) Put(lastBox, false); }
        void SendBox() { byte[] p = LivePack.Box(Game.Box), d = new byte[p.Length + 2]; d[0] = TheBox; d[1] = (byte)(Simulated ? 1 : 0); Buffer.BlockCopy(p, 0, d, 2, p.Length); Link.Reliable(d); }
        void Agree() { if (Game.Finished && hisDone && (Host || hisBox == Game.Box.Sum())) Over = true; }
        /// <summary>A finished box score from the other side. The host's counts if they differ; either one also ends a game that stands still a few frames before its end while nothing more comes.</summary>
        void Result(bool sim, byte[] d)
        {
            if (Over || Ended) return; byte[] p = new byte[d.Length - 2]; Buffer.BlockCopy(d, 2, p, 0, p.Length); BoxScore b = LivePack.Box(p, Set.Cart.Lg.Players.Count); BoxScore g = Game.Box; if (b == null || !b.Final || b.Away != g.Away || b.Home != g.Home || b.DH != g.DH || b.Runs[0] < g.Runs[0] || b.Runs[1] < g.Runs[1]) return;
            if (sim) { if (!Host) Put(b, true); } else if (!Game.Finished) lastBox = b; else if (!Host) Put(b, false);
        }
        BoxScore lastBox;
        void Put(BoxScore b, bool sim) { Game.Box.Take(b); Game.Finished = true; Simulated = sim; if (doneAt < 0) doneAt = now; waiting = false; if (!Host || !sim) Over = true; Say(); }
        void Stop(LiveEnd how, string why) { if (Ended || Over) return; Ended = true; End = how; Why = why; waiting = false; }
        /// <summary>I go. The other side is told if it can be reached. later: not for good (my window is being closed); then an exhibition can be taken up again like a league game.</summary>
        public void Leave(bool later = false) { if (!Ended && !Over) { Link.Reliable(new byte[] { Leaving, (byte)(later ? 1 : 0) }); Stop(Set.Cart.Season || later ? LiveEnd.Suspended : LiveEnd.Left, ""); } }

        // ------------------------------------------------------------------ the rest by the simulator

        sealed class Rest { public volatile bool Ready; public CartGame Copy; public BoxScore Box; } Rest rest; double restNo = -99;
        byte round;       // how often one of us has taken the question back: a yes that crossed a no on its way does not count
        /// <summary>Yes: I should like to simulate the rest, or agree to it. No: I would not, or not any more.</summary>
        public void Ask(bool yes) { if (Over || Ended || Game.Finished) return; if (yes == Wish && (yes || !HisWish)) return; Wish = yes; Refused = false; if (!yes) { HisWish = false; round++; } Link.Reliable(new byte[] { yes ? WishSim : NoSim, round }); }
        void StartRest()
        {
            if (now - restNo < 3) return; Rest r = new Rest(); byte[] s = Game.SaveGame(); r.Copy = make(); r.Copy.LoadGame(s); Season se = Lines; rest = r; ThreadPool.QueueUserWorkItem(delegate { try { Play(r, se); } catch (Exception) { r.Box = null; } r.Ready = true; });
        }
        /// <summary>The computer finishes a ball in play for both sides, then the simulator has it. The league's own season is not touched here, on another thread: then the last step waits for Poll.</summary>
        void Play(Rest r, Season se)
        {
            CartGame g = r.Copy; if (!ToPitch(g)) return; if (!g.Finished && se == null) { se = new Season(g.Set.Lg, g.Set.Team[1]); se.LiveStats = false; Simulate(se, null, g); } r.Box = g.Box;
        }
        /// <summary>The computer finishes a ball in play for both sides, unseen and unheard. True: the simulator can go on from here, or the game is over.</summary>
        public static bool ToPitch(CartGame g) { g.M.Ram[0xC5] = g.M.Ram[0xC6] = 0x80; g.M.Mute = g.M.Ppu.NoDraw = true; for (int i = 0; i < 4000 && !g.Quiet && !g.Finished; i++) g.Frame(Pad.None, Pad.None); return g.Finished ? g.Box.Final : g.Quiet; }
        static void Simulate(Season se, Matchup m, CartGame g) { if (m == null) { m = new Matchup(); m.Away = g.Box.Away; m.Home = g.Box.Home; m.DH = g.Box.DH; m.Day = Math.Max(g.Box.Day, se.Today); } SimGame.Resume(se, m, g.Box, g.ToHandoff()); g.Finished = true; }
        void EndRest()
        {
            Rest r = rest; rest = null; if (!Wish || !HisWish) return; try { if (r.Box != null && !r.Copy.Finished) Simulate(Lines, Of, r.Copy); } catch (Exception) { r.Box = null; } if (r.Box == null || !r.Box.Final) { restNo = now; return; } Simulated = true; Put(r.Box, true); SendBox(); Agree();
        }

        // ------------------------------------------------------------------

        /// <summary>Once a picture, also when no frame is due or the window is away.</summary>
        public void Poll()
        {
            now = Now; Link.Poll(); if (Ended) return; if (Holding) { spoilt = true; known = hisLagKnown = false; levelAt = now; } byte[] p; for (int k = 0; k < 600 && Link.Receive(out p); k++) { Take(p); if (Ended) return; } Letters(); if (Ended) return; if (rest != null && rest.Ready) EndRest();
            if (Game.Finished && !Over) { double t = now - doneAt; if (t > 6 && now - heardAt > 3 || t > 20) Over = true; }
            if (lastBox != null && !Game.Finished && waiting && now - frameAt > (Host ? 5 : 2)) Put(lastBox, false);
            if (Flags != flagsSaid && now - saidAt > .034) Say(); else Speak(false);
        }
        public void Dispose() { Link.Dispose(); }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RbiSeason.Game;

namespace RbiSeason.Net
{
    /// <summary>The men whom one manager sends into a live game.</summary>
    public sealed class Staff
    {
        public int Club = -1, Starter = -1; public readonly int[] Pen = { -1, -1, -1 }, Bench = { -1, -1, -1, -1 };     // -1: somebody suitable
        /// <summary>[0] against a right-handed starter, [1] against a left-handed one; null: the best nine.</summary>
        public readonly Lineup[] Nine = new Lineup[2];
        public void Set(Staff o) { Club = o.Club; Starter = o.Starter; Array.Copy(o.Pen, Pen, 3); Array.Copy(o.Bench, Bench, 4); for (int i = 0; i < 2; i++) Nine[i] = o.Nine[i] == null ? null : o.Nine[i].Clone(); }
        public void Save(BinaryWriter w) { w.Write((sbyte)Club); w.Write((short)Starter); foreach (int p in Pen) w.Write((short)p); foreach (int p in Bench) w.Write((short)p); foreach (Lineup l in Nine) { w.Write(l != null); if (l != null) l.Save(w); } }
        public static Staff Load(BinaryReader r)
        {
            Staff s = new Staff(); s.Club = r.ReadSByte(); if (s.Club < -1 || s.Club > 25) throw new InvalidDataException("club"); s.Starter = r.ReadInt16(); for (int i = 0; i < 3; i++) s.Pen[i] = r.ReadInt16(); for (int i = 0; i < 4; i++) s.Bench[i] = r.ReadInt16();
            for (int i = 0; i < 2; i++) if (r.ReadBoolean()) s.Nine[i] = Lineup.Load(r); return s;
        }
    }

    /// <summary>Puts the men of two managers together for the cartridge. Whatever does not fit (a man who was traded away, somebody twice, rubbish from the line) is replaced by somebody who does.</summary>
    public static class Dressing
    {
        static bool Man(Season s, int club, int p, bool pitcher) { return p >= 0 && p < s.Lg.Players.Count && s.P(p).IsPitcher == pitcher && s.P(p).TeamCode == s.Lg.Teams[club].Code; }
        /// <summary>A question that Season answers only for the user's own club.</summary>
        static T As<T>(Season s, int club, Func<T> ask) { int was = s.UserTeam; s.UserTeam = club; try { return ask(); } finally { s.UserTeam = was; } }

        /// <summary>What a manager would send out if he changed nothing.</summary>
        public static Staff Usual(Season s, int club, bool dh, int day)
        {
            Staff f = new Staff(); f.Club = club; f.Starter = As(s, club, delegate { return s.Starter(club, day); }); int[] pen = As(s, club, delegate { return s.DressPen(club, f.Starter, day); }); for (int i = 0; i < 3 && i < pen.Length; i++) f.Pen[i] = pen[i];
            for (int i = 0; i < 2; i++) f.Nine[i] = Nine(s, club, s.Plan[club].Lineups[(dh ? 0 : 2) + i], i == 1, dh); return f;
        }
        /// <summary>A lineup that the cartridge can take: every position once, hitters of this club only.</summary>
        public static Lineup Nine(Season s, int club, Lineup l, bool lefty, bool dh)
        {
            if (Sound(s, club, l, dh)) return l.Clone(); bool range = l != null; int seen = 0; for (int i = 0; range && i < 9; i++) { if (l.Who[i] >= s.Lg.Players.Count || (int)l.At[i] > 9) range = false; else seen |= 1 << (int)l.At[i]; }
            if (range && seen == (dh ? 0x3FE : 0x1FF)) { l = s.Repair(club, l, lefty, dh); if (Sound(s, club, l, dh)) return l.Clone(); } return s.BestLineup(club, lefty, dh);
        }
        static bool Sound(Season s, int club, Lineup l, bool dh)
        {
            if (l == null) return false; int seen = 0; for (int i = 0; i < 9; i++) { int a = (int)l.At[i]; if (a > 9 || (seen >> a & 1) != 0) return false; seen |= 1 << a; if (l.At[i] == Pos.P) { if (dh || i != 8) return false; continue; } if (!Man(s, club, l.Who[i], false)) return false; for (int k = 0; k < i; k++) if (l.Who[k] == l.Who[i]) return false; } return seen == (dh ? 0x3FE : 0x1FF);
        }
        static int[] Fill(int[] wish, List<int> pool, int n)
        {
            n = Math.Min(n, pool.Count); int[] r = new int[n]; List<int> left = new List<int>(pool); for (int i = 0; i < n; i++) { r[i] = i < wish.Length && left.Contains(wish[i]) ? wish[i] : -1; left.Remove(r[i]); } for (int i = 0; i < n; i++) if (r[i] < 0) { r[i] = left[0]; left.RemoveAt(0); } return r;
        }
        /// <summary>All arms of a club for one day without its starter, the best three first.</summary>
        public static List<int> Arms(Season s, int club, int starter, int day)
        {
            List<int> r = new List<int>(); foreach (int p in As(s, club, delegate { return s.DressPen(club, starter, day); })) r.Add(p); foreach (int p in As(s, club, delegate { return s.Pen(club, starter, day); })) if (!r.Contains(p)) r.Add(p);
            foreach (Player p in s.Lg.Teams[club].Roster) if (p.IsPitcher && p.Index != starter && !r.Contains(p.Index)) r.Add(p.Index); return r;
        }
        /// <summary>Everybody who can start, in the order of the roster.</summary>
        public static List<int> Starters(Season s, int club) { List<int> r = new List<int>(); foreach (Player p in s.Lg.Teams[club].Roster) if (p.IsPitcher) r.Add(p.Index); return r; }

        /// <summary>The set-up of the game from both sides' wishes (null: the usual men). The same answer on both PCs as long as they know the same clubs.</summary>
        public static CartSetup Dress(Season s, Matchup m, Staff away, Staff home)
        {
            CartSetup c = new CartSetup(); c.Lg = s.Lg; c.DH = m.DH; c.Team[0] = m.Away; c.Team[1] = m.Home; Staff[] f = { away, home };
            for (int i = 0; i < 2; i++) { if (f[i] == null || f[i].Club != c.Team[i]) f[i] = Usual(s, c.Team[i], m.DH, m.Day); c.Starter[i] = Man(s, c.Team[i], f[i].Starter, true) ? f[i].Starter : Usual(s, c.Team[i], m.DH, m.Day).Starter; }
            for (int i = 0; i < 2; i++)
            {
                bool lefty = s.P(c.Starter[1 - i]).Throws == 'L'; c.Nine[i] = Nine(s, c.Team[i], f[i].Nine[lefty ? 1 : 0], lefty, m.DH); List<int> bats = new List<int>(s.Bench(c.Team[i], c.Nine[i], 99));
                c.Bench[i] = Fill(f[i].Bench, bats, m.DH ? 3 : 4); c.Pen[i] = Fill(f[i].Pen, Arms(s, c.Team[i], c.Starter[i], m.Day), 3);
            }
            c.Post = m.Series != null && m.Series.Need > 1; s.Numbers(c); return c;
        }
    }

    /// <summary>A live game that was put away in the middle and can be taken up again.</summary>
    public sealed class Kept
    {
        public uint Id; public int Other = -1, Kind, A, B, Side, Frame; public string Name = "", Text = ""; public byte[] Setup, Shot;       // Id: the same on both PCs. Side: which club was mine (0 visitors). Setup: LiveSetup without its snapshot
        const int Most = 300000;
        public void Save(BinaryWriter w) { w.Write(Id); w.Write((short)Other); w.Write((byte)Kind); w.Write((ushort)A); w.Write((byte)B); w.Write((byte)Side); w.Write(Frame); Meet.Str(w, Name, 16); Meet.Str(w, Text, 40); Blob(w, Setup); Blob(w, Shot); }
        public static Kept Load(BinaryReader r)
        {
            Kept k = new Kept(); k.Id = r.ReadUInt32(); k.Other = r.ReadInt16(); k.Kind = r.ReadByte(); k.A = r.ReadUInt16(); k.B = r.ReadByte(); k.Side = r.ReadByte() & 1; k.Frame = r.ReadInt32(); k.Name = Meet.Str(r, 16); k.Text = Meet.Str(r, 40); k.Setup = Blob(r); k.Shot = Blob(r); if (k.Id == 0 || k.Frame < 0) throw new InvalidDataException("kept game"); return k;
        }
        static void Blob(BinaryWriter w, byte[] b) { w.Write(b.Length); w.Write(b); } static byte[] Blob(BinaryReader r) { int n = r.ReadInt32(); if (n < 0 || n > Most) throw new InvalidDataException("size"); byte[] b = r.ReadBytes(n); if (b.Length != n) throw new EndOfStreamException(); return b; }
        /// <summary>The same score seen from the other side: 3-2 IN THE 5TH becomes 2-3 IN THE 5TH.</summary>
        public static string Flip(string t) { string[] p = t.Split(' '), q = p[0].Split('-'); if (q.Length != 2) return t; p[0] = q[1] + "-" + q[0]; return string.Join(" ", p); }
        public byte[] Pack() { MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m)) Save(w); return m.ToArray(); }
        /// <summary>null: damaged.</summary>
        public static Kept Open(byte[] d) { try { using (BinaryReader r = new BinaryReader(new MemoryStream(d))) return Load(r); } catch (IOException) { return null; } catch (InvalidDataException) { return null; } }
        public bool Same(int kind, int a, int b) { return Kind == kind && A == a && B == b; }

        // several of them in one piece: what a league file keeps
        public const int Room = 40;
        public static byte[] Pack(List<Kept> l) { if (l.Count == 0) return null; MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m)) { w.Write((byte)l.Count); foreach (Kept k in l) k.Save(w); } return m.ToArray(); }
        public static List<Kept> Shelf(byte[] d) { List<Kept> l = new List<Kept>(); if (d == null || d.Length == 0) return l; try { using (BinaryReader r = new BinaryReader(new MemoryStream(d))) { int n = Math.Min(Room, (int)r.ReadByte()); while (n-- > 0) l.Add(Load(r)); } } catch (IOException) { } catch (InvalidDataException) { } return l; }
    }

    /// <summary>
    /// Two managers meet at a table to play one live game (or several, in an exhibition room). The host decides, the guest confirms. Both sides always send their complete state and repeat it until the other one has
    /// confirmed that very state, so a message may be lost, come twice or come late, and either program may be started again in between. No drawing, no clock of its own: Poll gets the time.
    /// </summary>
    public sealed class Meet
    {
        public const byte HostSays = 16, GuestSays = 17, Start = 18, Shot = 19;       // first bytes of the messages
        public const int Ringing = 0, Here = 1, NotNow = 2, Busy = 3, Gone = 9;       // Phase of a guest; a host has Here (he sits at the table) or Gone (called off)
        public const int Finished = 0, Left = 1, PutAway = 2;                          // how a game ended (Over)
        const int Part = 30000, Parts = 24;

        public readonly IRoom Room; public readonly bool Host, League; public int Other = -1; public uint Table { get; private set; }
        // ---- the host decides
        public int Year = 1987, HostSide = 1, HostWins, GuestWins; public bool DH = true, Mercy = true, GoOn = true; public string Park = "AUTO"; public int Kind, A, B;       // Kind, A, B: the league game (0 regular season: A = number in the schedule; 1 postseason: A = series, B = game)
        uint rules = 1;
        sealed class Side { public uint Life, Rev, Seen, SeenLife, Live, Got, Bad, Over, KeptId, ReadyFor; public int How, Kept, Ask, Phase; public string Build = "", KeptText = ""; public bool Ready; public Staff Men = new Staff(); }
        readonly Side me = new Side(); Side he = new Side(); bool met; readonly Random rnd;

        /// <summary>The host's program makes the packed set-up of the game with this number (null: not possible, see Trouble). fresh: a new game; else one that is taken up from Best.</summary>
        public Func<uint, Kept, byte[]> Make;
        /// <summary>Begin: the packed set-up, number of the console session, number of the game (the same when it is taken up again).</summary>
        public Func<byte[], uint, uint, bool> Go;
        /// <summary>My newest snapshot of the game that is played or was put away here, null: none.</summary>
        public Func<Kept> Newest;
        /// <summary>The other one gave his snapshot, which is later than mine.</summary>
        public Action<Kept> Given;
        /// <summary>The game that runs here is over for the other one (Finished, Left, PutAway) and his program did not get round to saying so.</summary>
        public Action<int> Ended;
        public string Trouble = "";

        public Meet(IRoom room, bool host, bool league, int other, string build) { Room = room; Host = host; League = league; Other = other; rnd = new Random(Guid.NewGuid().GetHashCode()); me.Life = Number(); me.Rev = 1; me.Build = build; me.Phase = Here; if (host) Table = Number(); }
        uint Number() { uint n; do n = (uint)rnd.Next(1 << 16) << 16 | (uint)rnd.Next(1 << 16); while (n == 0); return n; }

        // ---- what the pages show and change
        public Staff Mine { get { return me.Men; } }
        /// <summary>null: nothing heard from him yet.</summary>
        public Staff His { get { return met ? he.Men : null; } }
        public bool Met { get { return met; } } public bool Online { get; private set; } public double Since { get; private set; }      // Online: he is connected, or not, since then
        /// <summary>My program's check number may come a moment after the table was made, but before anything is sent.</summary>
        public string MyBuild { set { if (me.Build == value) return; me.Build = value; me.Rev++; } }
        public string HisBuild { get { return he.Build; } } public bool SameBuild { get { return !met || he.Build == me.Build; } }
        public int HisPhase { get { return met ? he.Phase : Ringing; } } public int Phase { get { return me.Phase; } set { if (me.Phase != value) { me.Phase = value; if (value != Here) me.Ready = false; me.Rev++; } } }
        public bool Ready { get { return me.Ready && (Host || me.ReadyFor == rules); } set { if (me.Ready == value && (Host || me.ReadyFor == rules)) return; me.Ready = value; me.ReadyFor = rules; Trouble = ""; me.Rev++; } }
        public bool HisReady { get { return met && he.Ready && (!Host || he.ReadyFor == rules); } }
        public bool Starting { get { return start != null && (me.Ready || me.Live != 0); } } public uint Live { get { return me.Live; } } public bool HisLive { get { return met && he.Live != 0; } }
        /// <summary>Another number whenever something has changed on either side.</summary>
        public uint Stamp { get { return unchecked(me.Rev * 1000003 + he.Rev * 7919 + he.Life + Table + rules * 31); } }
        public bool Told { get { return he.SeenLife == me.Life && he.Seen == me.Rev; } }
        /// <summary>My club or my men have changed: I am not ready any more.</summary>
        public void Changed() { me.Ready = false; me.Rev++; }
        /// <summary>The host has changed something that both must agree to.</summary>
        public void Ruled() { me.Ready = false; rules++; me.Rev++; }
        /// <summary>Text of the game that will be taken up ("" none).</summary>
        public string GoesOn { get { if (!GoOn) return ""; bool his = met && he.KeptId != 0 && (me.KeptId == 0 || he.Kept > me.Kept); return his ? Kept.Flip(he.KeptText) : me.KeptId != 0 ? me.KeptText : ""; } }
        /// <summary>Tells the other one which snapshot this PC has.</summary>
        public void Keep(Kept k) { uint id = k == null ? 0 : k.Id; int f = k == null ? 0 : k.Frame; string t = k == null ? "" : k.Text; if (id == me.KeptId && f == me.Kept && t == me.KeptText) return; me.KeptId = id; me.Kept = f; me.KeptText = t; me.Rev++; }
        /// <summary>The game that ran here is over.</summary>
        public void Over(int how) { me.Over = me.Live; me.How = how; me.Live = 0; me.Ready = false; start = null; me.Rev++; if (how != PutAway) Keep(null); }
        /// <summary>A guest's meeting for a table that somebody has invited to; null: not a sound invitation.</summary>
        public static Meet Called(IRoom room, int from, byte[] data, string build, double now) { Meet m = new Meet(room, false, true, from, build); m.me.Phase = Ringing; return data.Length > 0 && data[0] == HostSays && m.Hear(from, data, now) && m.he.Phase == Here ? m : null; }
        /// <summary>Somebody whose program has been started again asks who still plays with him: the game is A, B of this kind. His program's table is unknown here.</summary>
        public static bool Waits(byte[] data, out int kind, out int a, out int b) { kind = a = b = 0; try { using (BinaryReader r = new BinaryReader(new MemoryStream(data))) { if (r.ReadByte() != GuestSays) return false; r.ReadUInt32(); Side s = Read(r); kind = r.ReadByte(); a = r.ReadUInt16(); b = r.ReadByte(); return s.Live != 0 && s.Phase == Here; } } catch (IOException) { return false; } catch (InvalidDataException) { return false; } }

        // ---- sending
        double due, last = -9, wait = 1; uint told; bool ack; byte[] start; uint session, game, lifeThen; double startDue, startWait, shotDue, lone = -1; Kept best;
        public void Poll(double now)
        {
            bool on = Room.State == RoomState.Online; if (on && !League) { Member q = Other >= 0 ? Room.Find(Other) : null; if (q == null || !q.Online) foreach (Member m in Room.Members) if (m.Id != Room.Me && (m.Online || q == null)) { if (Other != m.Id) { Other = m.Id; met = false; he = new Side(); } q = m; } }
            Member o = on && Other >= 0 ? Room.Find(Other) : null; bool h = o != null && o.Online; if (h != Online) { Online = h; Since = now; due = now; wait = 1; ack = h; he.SeenLife = 0; startDue = shotDue = now; startWait = 1.5; } if (!h) { lone = -1; return; }
            if (Host) Decide(now); else if (he.Ask > 0 && met && now >= shotDue) Give(now);
            // the other one's game is over and mine still runs: his last words were lost
            if (me.Live != 0 && met && he.Over == me.Live && he.Live != me.Live) { if (lone < 0) lone = now; else if (now - lone > 6) { lone = -1; if (Ended != null) Ended(he.How); } } else lone = -1;
            if (Table == 0) return; if (ack || me.Rev != told && now >= last + .1 || !Told && now >= due) Say(now);
        }
        void Say(double now)
        {
            if (me.Rev != told) { told = me.Rev; wait = 1; } ack = false; last = now; due = now + wait; wait = Math.Min(6, wait * 1.6); MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m))
            {
                w.Write(Host ? HostSays : GuestSays); w.Write(Table); w.Write(!Told); w.Write(me.Life); w.Write(me.Rev); w.Write(he.Life); w.Write(he.Rev); w.Write((byte)me.Phase); Str(w, me.Build, 40); w.Write(me.Live); w.Write(me.Got); w.Write(me.Bad); w.Write(me.Over); w.Write((byte)me.How); w.Write(me.KeptId); w.Write(me.Kept); Str(w, me.KeptText, 40); w.Write(me.Ask); w.Write(me.Ready); w.Write(me.ReadyFor); me.Men.Save(w);
                w.Write((byte)Kind); w.Write((ushort)A); w.Write((byte)B); if (Host) { w.Write((ushort)Year); w.Write((byte)((DH ? 1 : 0) | (Mercy ? 2 : 0) | (GoOn ? 4 : 0) | (League ? 8 : 0) | (HostSide == 1 ? 16 : 0))); Str(w, Park, 8); w.Write(rules); w.Write((byte)HostWins); w.Write((byte)GuestWins); }
            }
            Room.Send(Other, m.ToArray());
        }
        internal static void Str(BinaryWriter w, string s, int max) { StringBuilder b = new StringBuilder(); foreach (char c in s) if (b.Length < max) b.Append(c >= ' ' && c < 127 ? c : '?'); w.Write((byte)b.Length); foreach (char c in b.ToString()) w.Write((byte)c); }
        internal static string Str(BinaryReader r, int max) { int n = r.ReadByte(); if (n > max) throw new InvalidDataException("text"); byte[] d = r.ReadBytes(n); if (d.Length < n) throw new EndOfStreamException(); StringBuilder b = new StringBuilder(); foreach (byte c in d) b.Append(c >= 32 && c < 127 ? (char)c : '?'); return b.ToString(); }
        static Side Read(BinaryReader r)
        {
            Side s = new Side(); r.ReadBoolean(); s.Life = r.ReadUInt32(); s.Rev = r.ReadUInt32(); s.SeenLife = r.ReadUInt32(); s.Seen = r.ReadUInt32(); s.Phase = r.ReadByte(); s.Build = Str(r, 40); s.Live = r.ReadUInt32(); s.Got = r.ReadUInt32(); s.Bad = r.ReadUInt32(); s.Over = r.ReadUInt32(); s.How = r.ReadByte(); s.KeptId = r.ReadUInt32(); s.Kept = r.ReadInt32(); s.KeptText = Str(r, 40); s.Ask = r.ReadInt32(); s.Ready = r.ReadBoolean(); s.ReadyFor = r.ReadUInt32(); s.Men = Staff.Load(r); return s;
        }

        // ---- hearing
        /// <summary>A message with a first byte from 16 on. False: it does not belong to this table.</summary>
        public bool Hear(int from, byte[] d, double now)
        {
            if (Other >= 0 && from != Other || d.Length < 5) return false; try { using (BinaryReader r = new BinaryReader(new MemoryStream(d)))
            {
                int type = r.ReadByte(); uint t = r.ReadUInt32(); if (Host != (type == GuestSays || type == Shot)) return false;
                if (type == Start || type == Shot) { if (t != Table || t == 0) return false; Piece(r, type, now); return true; } if (type != HostSays && type != GuestSays || Host && t != Table) return false;
                Side s = Read(r); bool want = d[5] != 0; int kind = r.ReadByte(), a = r.ReadUInt16(), b = r.ReadByte(); if (League && Table != 0 && (kind != Kind || a != A || b != B)) return false;
                if (Host) { if (Late(s, true)) return true; }
                else
                {
                    int year = r.ReadUInt16(), f = r.ReadByte(); string park = Str(r, 8); uint ru = r.ReadUInt32(); int hw = r.ReadByte(), gw = r.ReadByte(); if (year < 1986 || year > 32000 || League != ((f & 8) != 0)) return false;
                    if (t != Table && Table != 0 && (me.Phase == Gone || me.Phase == NotNow || s.Phase == Gone)) return false;       // a table that was left does not swallow the invitation to a new one
                    if (Late(s, t == Table)) return true;
                    if (t != Table) { Table = t; me.Got = me.Bad = 0; me.Ready = false; me.Rev++; pieces = null; if (me.Live != 0 && Newest != null) Keep(Newest()); }      // the host's program was started again, or this is the first word from him
                    Kind = kind; A = a; B = b; Year = year; DH = (f & 1) != 0; Mercy = (f & 2) != 0; GoOn = (f & 4) != 0; HostSide = (f & 16) != 0 ? 1 : 0; Park = park; HostWins = hw; GuestWins = gw; if (rules != ru) { rules = ru; if (me.Ready) { me.Ready = false; me.Rev++; } }
                }
                if (he.Ask != s.Ask) shotDue = now; if (Host && met && s.Life != he.Life && me.Live == 0) me.Ask = 0; he = s; Other = from; met = true; if (want) ack = true; return true;
            } } catch (IOException) { return false; } catch (InvalidDataException) { return false; }
        }

        /// <summary>An older state than the one that is known. When only such ones come, what is known must be wrong.</summary>
        bool Late(Side s, bool same) { if (met && same && s.Life == he.Life && s.Rev < he.Rev && ++late < 4) return true; late = 0; return false; } int late;

        // a message in pieces: the set-up of a game, or a snapshot
        byte[][] pieces; uint pieceId; uint pieceGame;
        void Send(byte type, uint id, uint gameId, byte[] d) { int n = Math.Max(1, (d.Length + Part - 1) / Part); for (int i = 0; i < n; i++) { MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m)) { w.Write(type); w.Write(Table); w.Write(id); w.Write(gameId); w.Write((byte)i); w.Write((byte)n); int at = i * Part, k = Math.Min(Part, d.Length - at); w.Write(d, at, k); } Room.Send(Other, m.ToArray()); } }
        void Piece(BinaryReader r, int type, double now)
        {
            uint id = r.ReadUInt32(), g = r.ReadUInt32(); int i = r.ReadByte(), n = r.ReadByte(); if (n < 1 || n > Parts || i >= n || id == 0) return; byte[] d = r.ReadBytes(Part);
            if (type == Start) { if (id == me.Got || id == me.Bad || id == me.Over) { ack = true; return; } if (me.Phase != Here || !Ready && me.Live == 0) { ack = true; return; } } else if (me.Ask == 0) return;
            if (pieces == null || pieceId != id || pieces.Length != n) { pieces = new byte[n][]; pieceId = id; pieceGame = g; } pieces[i] = d; int all = 0; foreach (byte[] p in pieces) { if (p == null) return; all += p.Length; }
            byte[] whole = new byte[all]; int at = 0; foreach (byte[] p in pieces) { Buffer.BlockCopy(p, 0, whole, at, p.Length); at += p.Length; } pieces = null;
            if (type == Start) { bool ok = Go != null && Go(whole, id, g); if (ok) { me.Got = me.Live = id; me.Ready = false; lone = -1; } else me.Bad = id; me.Rev++; return; }
            Kept k = Kept.Open(whole); if (k == null || k.Frame < me.Ask - 1) return; best = k; me.Ask = 0; k.Side = 1 - k.Side; if (Given != null) Given(k); me.KeptId = k.Id; me.Kept = k.Frame; me.KeptText = k.Text; me.Rev++; startDue = now;
        }
        void Give(double now) { shotDue = now + 4; Kept k = Newest == null ? null : Newest(); if (k == null || k.Frame < he.Ask - 1) { if (k == null && me.KeptId != 0) Keep(null); return; } Send(Shot, k.Id, k.Id, k.Pack()); }

        // ---- the host begins the game
        /// <summary>"" when the game can begin as soon as both are ready.</summary>
        public string Why { get { return !Online ? "AWAY" : !met ? "SILENT" : !SameBuild ? "BUILD" : he.Phase != Here ? "PHASE" : me.Men.Club < 0 || he.Men.Club < 0 || me.Men.Club == he.Men.Club ? "CLUBS" : ""; } }
        /// <summary>He agrees: READY, or still in a game that is to be taken up. A game that I have ended for good must be over for him first, he does not slide into the next one.</summary>
        bool Willing { get { return HisReady || he.Live != 0 && he.Live != session && (he.Live != me.Over || GoOn && me.KeptId != 0); } }
        bool Lost { get { return me.Live != 0 && he.Live != me.Live && he.Life != lifeThen; } }       // I still play, but his program has been started again
        void Decide(double now)
        {
            if (start != null)
            {
                if (met && he.Got == session) { byte[] d = start; start = null; lifeThen = he.Life; if (Go != null && Go(d, session, game)) { me.Live = session; me.Ready = false; lone = -1; } else { me.Over = session; me.How = League ? PutAway : Left; } me.Rev++; return; }
                if (met && he.Bad == session) { start = null; me.Ready = false; me.Over = session; me.Rev++; Trouble = "THE GAME COULD NOT BE HANDED OVER"; return; }
                if (Why != "" || !(me.Ready || me.Live != 0) || !Willing) { start = null; me.Over = session; me.How = Left; me.Rev++; return; }
                if (now >= startDue) { startDue = now + startWait; startWait = Math.Min(8, startWait * 1.6); Send(Start, session, game, start); } return;
            }
            bool lost = Lost; if (lost && Newest != null) { Kept k = Newest(); if (k != null && (k.Id != me.KeptId || k.Frame > me.Kept)) Keep(k); }
            if (Why != "" || me.Live != 0 && !lost) return;
            // whoever has the later snapshot gives it, before anybody is ready: then it goes on at once
            if (GoOn && he.KeptId != 0 && (me.KeptId == 0 || he.Kept > me.Kept)) { if (me.Ask != he.Kept + 1) { me.Ask = he.Kept + 1; me.Rev++; } return; } if (me.Ask != 0) { me.Ask = 0; me.Rev++; }
            if (!(me.Ready || lost) || !(Willing || lost && he.Live != 0)) return;
            Kept from = GoOn && me.KeptId != 0 ? best != null && best.Id == me.KeptId && best.Frame >= me.Kept ? best : Newest == null ? null : Newest() : null; session = Number(); game = from != null ? from.Id : session; start = Make == null ? null : Make(session, from); if (start == null) { me.Ready = false; me.Rev++; if (Trouble == "") Trouble = "THE GAME COULD NOT BE SET UP"; return; }
            startDue = now; startWait = 1.5; best = null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace RbiSeason.Game
{
    /// <summary>What the players of a shared season have agreed on. The creator may change it at any time.</summary>
    public sealed class Rules
    {
        /// <summary>How the season goes on: week by week for everybody together (Games and Apart mean nothing then), or everybody at his own pace. Chosen when the league is made, never changed.</summary>
        public int Pace; public const int Weekly = 0, Own = 1;
        public static readonly string[] PaceName = { "WEEK BY WEEK", "EVERYBODY AT HIS OWN PACE" };
        /// <summary>Games between two managers: 0 live, put aside when somebody goes ahead; 1 nobody passes an unplayed game; 2 simulated when somebody goes ahead.</summary>
        public int Games;
        /// <summary>How many days somebody may be ahead of the last one: 0 as many as he likes, or 7, 14, 30.</summary>
        public int Apart;
        /// <summary>Skill, Smart (which of the two computer players) and Mercy hold for everybody's games against the computer.</summary>
        public int Skill = 1; public bool Mercy = true, Live = true, Smart = true;
        public static readonly string[] GamesName = { "LIVE, PUT ASIDE IF SOMEBODY GOES AHEAD", "NOBODY PASSES AN UNPLAYED GAME", "SIMULATED WHEN SOMEBODY GOES AHEAD" };
        public static readonly int[] ApartDays = { 0, 7, 14, 30 };
        public Rules Clone() { return (Rules)MemberwiseClone(); }
        public bool Same(Rules o) { return o != null && Pace == o.Pace && Games == o.Games && Apart == o.Apart && Skill == o.Skill && Mercy == o.Mercy && Live == o.Live && Smart == o.Smart; }
        internal void Save(BinaryWriter w) { w.Write((byte)Games); w.Write((byte)Apart); w.Write((byte)Skill); w.Write((byte)((Mercy ? 1 : 0) | (Live ? 2 : 0) | (Pace == Own ? 4 : 0) | (Smart ? 8 : 0))); }
        internal static Rules Load(BinaryReader r) { Rules u = new Rules(); u.Games = Math.Min(2, (int)r.ReadByte()); u.Apart = r.ReadByte(); u.Skill = r.ReadByte() & 3; int f = r.ReadByte(); u.Mercy = (f & 1) != 0; u.Live = (f & 2) != 0; u.Pace = (f & 4) != 0 ? Own : Weekly; u.Smart = (f & 8) != 0; return u; }
    }

    /// <summary>Which game: a place in the schedule, or a series and the number of the game in it (from 0).</summary>
    public struct GameKey
    {
        public int Kind, Index, Series, Number;      // Kind 0 regular season (Index), 1 postseason (Series, Number)
        public static readonly string[] SeriesName = { "AL EAST TIEBREAKER", "AL WEST TIEBREAKER", "NL EAST TIEBREAKER", "NL WEST TIEBREAKER", "ALCS", "NLCS", "WORLD SERIES" };
        public static GameKey Regular(int index) { GameKey k = new GameKey(); k.Index = index; return k; }
        public static GameKey Post(int series, int number) { GameKey k = new GameKey(); k.Kind = 1; k.Series = series; k.Number = number; return k; }
        /// <summary>The same in two numbers: place in the schedule, or series and game.</summary>
        public int A { get { return Kind == 0 ? Index : Series; } } public int B { get { return Kind == 0 ? 0 : Number; } }
        /// <summary>The key as one number below 65536.</summary>
        public int Code { get { return Kind == 0 ? Index : 0x8000 | Series << 8 | Number; } }
        public static GameKey Of(int code) { return code < 0x8000 ? Regular(code) : Post(code >> 8 & 127, code & 255); }
        public override bool Equals(object o) { return o is GameKey && ((GameKey)o).Code == Code; }
        public override int GetHashCode() { return Code; }
        public override string ToString() { return Kind == 0 ? "GAME " + Index : (Series < 7 ? SeriesName[Series] : "SERIES " + Series) + " GAME " + (Number + 1); }
    }

    enum Kind { Broken = 0, Create = 1, Hire = 2, Leave = 3, Fire = 4, Plan = 5, Result = 6, Pass = 7, Trade = 8, Offer = 9, Answer = 10, AskSim = 11, SimOk = 12, Rules = 13, Done = 14, Week = 15, Without = 16 }

    /// <summary>
    /// One entry of a log, taken apart. What cannot be read is Broken and counts for nothing, on every PC alike. Whether an entry makes sense (is the man on that club?) is decided in Facts.
    /// Beyond the list in the design: HIRE, FIRE and DONE carry how many entries of everybody their writer knew, RESULT the day of both managers, TRADE and ANSWER the day from which the
    /// computer's clubs feel the trade, and 14 DONE says: for me this is over (0 the regular season, 1 + n the series n), and these members were the managers.
    /// Week by week: 15 WEEK says I have advanced, 16 WITHOUT go on without him this week. These two, LEAVE and FIRE all carry who the managers were as far as their writer knew (one bit a member), how many
    /// entries of everybody he knew, and the league's week in which he wrote it: that is all the closing of a week is decided from (see Weeks). WITHOUT and FIRE are votes, and FIRE is the same at every pace; both also say
    /// (C) whether their writer's program had not seen the man in the room for a week: such a vote needs no other.
    /// Games lamport and contents every entry has a check number of the one before it in the same log: two logs with the same entry in the same place are the same all the way up to it.
    /// </summary>
    sealed class Note
    {
        public const int Head = 9;                   // type, lamport, check number of the entry before
        public const uint Top = 0x3FFFFFFF;          // a lamport number beyond this is damage or mischief; nobody may drive the others' counters to the end
        public Kind Type; public int Author, Seq; public uint Lam; public byte[] Raw;
        public int A, B, C, D; public uint U; public string Text = ""; public Rules Rules; public ClubPlan Plan; public int[] Seen; public GameKey Game;
        int boxAt; bool tried; BoxScore box;
        public int How { get { return A; } }
        /// <summary>Global order: lamport, author, place in his log.</summary>
        public static int Compare(Note x, Note y) { return x.Lam != y.Lam ? (x.Lam < y.Lam ? -1 : 1) : x.Author != y.Author ? x.Author - y.Author : x.Seq - y.Seq; }

        public static Note Read(int author, int seq, byte[] raw, uint before)
        {
            Note n = new Note(); n.Author = author; n.Seq = seq; n.Raw = raw; n.Lam = before; if (raw.Length < Head) return n; uint lam = BitConverter.ToUInt32(raw, 1); if (lam > Top) return n; if (lam > before) n.Lam = lam;      // never lower than the entry before it in the same log
            try
            {
                using (BinaryReader r = new BinaryReader(new MemoryStream(raw, Head, raw.Length - Head, false)))
                {
                    Kind t = (Kind)raw[0]; switch (t)
                    {
                        case Kind.Create: n.A = r.ReadUInt16(); n.U = r.ReadUInt32(); n.Text = Str(r, 40); n.Rules = Rules.Load(r); break;
                        case Kind.Hire: n.A = r.ReadByte(); n.B = r.ReadUInt16(); n.Seen = Counts(r); break;
                        case Kind.Leave: n.B = r.ReadByte(); n.U = r.ReadUInt32(); n.Seen = Counts(r); break;
                        case Kind.Fire: case Kind.Without: n.A = r.ReadByte(); n.B = r.ReadByte(); n.C = r.ReadByte(); n.U = r.ReadUInt32(); n.Seen = Counts(r); break;
                        case Kind.Week: n.B = r.ReadByte(); n.U = r.ReadUInt32(); n.Seen = Counts(r); break;
                        case Kind.Plan: n.Plan = ClubPlan.Load(r); break;
                        case Kind.Result: if (r.ReadByte() == 0) n.Game = GameKey.Regular(r.ReadUInt16()); else { int s = r.ReadByte(); n.Game = GameKey.Post(s, r.ReadByte()); if (s > 6 || n.Game.Number > 6) return n; } n.A = r.ReadByte(); n.B = r.ReadUInt16(); n.C = r.ReadUInt16(); n.boxAt = raw.Length - (int)(r.BaseStream.Length - r.BaseStream.Position); if (n.A > 4) return n; break;
                        case Kind.Pass: n.A = r.ReadUInt16(); break;
                        case Kind.Trade: n.A = r.ReadUInt16(); n.B = r.ReadUInt16(); n.D = r.ReadUInt16(); break;
                        case Kind.Offer: n.C = r.ReadByte(); n.A = r.ReadUInt16(); n.B = r.ReadUInt16(); break;
                        case Kind.Answer: case Kind.SimOk: n.A = r.ReadByte(); n.B = r.ReadInt32(); n.C = r.ReadByte(); if (t == Kind.Answer) n.D = r.ReadUInt16(); break;
                        case Kind.AskSim: n.Game = GameKey.Of(r.ReadUInt16()); break;
                        case Kind.Rules: n.Rules = Rules.Load(r); break;
                        case Kind.Done: n.A = r.ReadByte(); n.U = r.ReadUInt32(); n.Seen = Counts(r); break;
                        default: return n;
                    }
                    n.Type = t;
                }
            }
            catch (IOException) { n.Type = Kind.Broken; } catch (ArgumentException) { n.Type = Kind.Broken; }
            return n;
        }

        static string Str(BinaryReader r, int max) { int n = r.ReadUInt16(); byte[] b = r.ReadBytes(Math.Min(n, 4096)); if (b.Length < n) throw new EndOfStreamException(); string s = Encoding.UTF8.GetString(b); StringBuilder t = new StringBuilder(); foreach (char c in s) if (c >= ' ' && c < 127 && t.Length < max) t.Append(c); return t.ToString(); }
        static void Str(BinaryWriter w, string s) { byte[] b = Encoding.UTF8.GetBytes(s ?? ""); w.Write((ushort)b.Length); w.Write(b); }
        static int[] Counts(BinaryReader r) { int[] c = new int[Book.Seats]; int n = r.ReadByte(); while (n-- > 0) { int a = r.ReadByte(), v = r.ReadUInt16(); if (a < c.Length) c[a] = v; } return c; }
        static void Counts(BinaryWriter w, int[] c) { int n = 0; foreach (int v in c) if (v > 0) n++; w.Write((byte)n); for (int i = 0; i < c.Length; i++) if (c[i] > 0) { w.Write((byte)i); w.Write((ushort)Math.Min(65535, c[i])); } }

        /// <summary>The box score of a RESULT, null when it is damaged or belongs to another game. Taken apart once, when it is needed.</summary>
        public BoxScore Box(League lg, int away, int home, int day)
        {
            if (!tried) { tried = true; box = Unpress(Raw, boxAt, lg); } if (box == null || box.Away != away || box.Home != home) return null;
            box.Day = day; box.DH = lg.Teams[home].League == "AL"; return box;
        }

        // ------------------------------------------------------------------ writing
        /// <summary>An entry without its place; Stamp puts that in when it goes into the log.</summary>
        static byte[] Entry(Kind t, Action<BinaryWriter> body) { MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m)) { w.Write((byte)t); w.Write(0L); if (body != null) body(w); w.Flush(); return m.ToArray(); } }
        public static byte[] Create(int year, uint seed, string name, Rules u) { return Entry(Kind.Create, delegate(BinaryWriter w) { w.Write((ushort)year); w.Write(seed); Str(w, name); u.Save(w); }); }
        public static byte[] Hire(int club, int from, int[] seen) { return Entry(Kind.Hire, delegate(BinaryWriter w) { w.Write((byte)club); w.Write((ushort)from); Counts(w, seen); }); }
        /// <summary>week: the league's week as the writer sees it (0 where everybody goes at his own pace); members: the managers he knows.</summary>
        public static byte[] Leave(int week, uint members, int[] seen) { return Entry(Kind.Leave, delegate(BinaryWriter w) { w.Write((byte)week); w.Write(members); Counts(w, seen); }); }
        /// <summary>A vote about a member; away: my program has not seen him in the room for a week.</summary>
        public static byte[] Fire(int member, int week, bool away, uint members, int[] seen) { return Vote(Kind.Fire, member, week, away, members, seen); }
        public static byte[] Without(int member, int week, bool away, uint members, int[] seen) { return Vote(Kind.Without, member, week, away, members, seen); }
        static byte[] Vote(Kind t, int member, int week, bool away, uint members, int[] seen) { return Entry(t, delegate(BinaryWriter w) { w.Write((byte)member); w.Write((byte)week); w.Write((byte)(away ? 1 : 0)); w.Write(members); Counts(w, seen); }); }
        public static byte[] Week(int week, uint members, int[] seen) { return Entry(Kind.Week, delegate(BinaryWriter w) { w.Write((byte)week); w.Write(members); Counts(w, seen); }); }
        public static byte[] Orders(ClubPlan p) { return Entry(Kind.Plan, p.Save); }
        public static byte[] Result(GameKey g, int how, int day, int his, BoxScore b) { return Entry(Kind.Result, delegate(BinaryWriter w) { w.Write((byte)g.Kind); if (g.Kind == 0) w.Write((ushort)g.Index); else { w.Write((byte)g.Series); w.Write((byte)g.Number); } w.Write((byte)how); w.Write((ushort)day); w.Write((ushort)his); w.Write(Press(b)); }); }
        public static byte[] Pass(int index) { return Entry(Kind.Pass, delegate(BinaryWriter w) { w.Write((ushort)index); }); }
        public static byte[] Trade(int give, int get, int day) { return Entry(Kind.Trade, delegate(BinaryWriter w) { w.Write((ushort)give); w.Write((ushort)get); w.Write((ushort)day); }); }
        public static byte[] Offer(int member, int give, int get) { return Entry(Kind.Offer, delegate(BinaryWriter w) { w.Write((byte)member); w.Write((ushort)give); w.Write((ushort)get); }); }
        public static byte[] Answer(int author, int seq, bool yes, int day) { return Entry(Kind.Answer, delegate(BinaryWriter w) { w.Write((byte)author); w.Write(seq); w.Write((byte)(yes ? 1 : 0)); w.Write((ushort)day); }); }
        public static byte[] AskSim(GameKey g) { return Entry(Kind.AskSim, delegate(BinaryWriter w) { w.Write((ushort)g.Code); }); }
        public static byte[] SimOk(int author, int seq, bool yes) { return Entry(Kind.SimOk, delegate(BinaryWriter w) { w.Write((byte)author); w.Write(seq); w.Write((byte)(yes ? 1 : 0)); }); }
        public static byte[] NewRules(Rules u) { return Entry(Kind.Rules, u.Save); }
        public static byte[] Done(int stage, uint members, int[] seen) { return Entry(Kind.Done, delegate(BinaryWriter w) { w.Write((byte)stage); w.Write(members); Counts(w, seen); }); }
        /// <summary>The entry with its place: lamport number and the check number of the entry before it (null: the first one).</summary>
        public static byte[] Stamp(byte[] raw, uint lam, byte[] before) { byte[] r = (byte[])raw.Clone(); BitConverter.GetBytes(lam).CopyTo(r, 1); uint h = 2166136261; if (before != null) foreach (byte b in before) h = unchecked((h ^ b) * 16777619); BitConverter.GetBytes(h).CopyTo(r, 5); return r; }

        public static byte[] Press(BoxScore b) { MemoryStream m = new MemoryStream(); using (DeflateStream z = new DeflateStream(m, CompressionMode.Compress, true)) using (BinaryWriter w = new BinaryWriter(z)) b.Save(w); return m.ToArray(); }
        /// <summary>Nothing that comes in may crash a page or eat memory: at most 16 KB, clubs and players that exist, numbers a game can have.</summary>
        static BoxScore Unpress(byte[] raw, int at, League lg)
        {
            byte[] d = new byte[16384]; int n = 0; BoxScore b;
            try
            {
                using (DeflateStream z = new DeflateStream(new MemoryStream(raw, at, raw.Length - at, false), CompressionMode.Decompress)) while (n < d.Length) { int k = z.Read(d, n, d.Length - n); if (k <= 0) break; n += k; } if (n >= d.Length) return null;
                b = BoxScore.Load(new BinaryReader(new MemoryStream(d, 0, n, false)));
            }
            catch (IOException) { return null; } catch (InvalidDataException) { return null; } catch (ArgumentException) { return null; }
            if (b.Away > 25 || b.Home > 25) return null; b.Final = true;
            for (int s = 0; s < 2; s++)
            {
                foreach (int v in b.Line[s]) if (v < -1) return null;
                foreach (BatEntry e in b.Bat[s]) { if (e.Player < 0 || e.Player >= lg.Players.Count || (int)e.At > 9) return null; BatLine l = e.Line; foreach (int v in new int[] { l.G, l.AB, l.R, l.H, l.D, l.T, l.HR, l.RBI, l.SB, l.CS, l.BB, l.SO, l.HBP, l.SH, l.SF, l.GDP }) if (v < 0 || v > 255) return null; }
                foreach (PitEntry e in b.Pit[s]) { if (e.Player < 0 || e.Player >= lg.Players.Count || !lg.Players[e.Player].IsPitcher) return null; if (e.Dec != 'W' && e.Dec != 'L' && e.Dec != 'S') e.Dec = ' '; PitLine l = e.Line; foreach (int v in new int[] { l.G, l.GS, l.CG, l.SHO, l.W, l.L, l.SV, l.Outs, l.H, l.R, l.ER, l.HR, l.BB, l.SO, l.HBP, l.BF }) if (v < 0 || v > 255) return null; }
            }
            return b;
        }
    }

    /// <summary>All logs of a league as this PC has them. Entries are never changed; only a man's own log is ever replaced, when the room has another one (see SharedLeague.Forked).</summary>
    sealed class Book
    {
        public const int Seats = 32, Limit = 6000, MaxEntry = 4096, MaxBytes = 16 << 20;      // members, entries a member, bytes an entry, bytes in all (the room takes half of that)
        public readonly List<Note>[] Log = new List<Note>[Seats]; public uint Last;      // highest lamport number seen
        List<Note> order; int bytes;
        public Book() { for (int i = 0; i < Seats; i++) Log[i] = new List<Note>(); }
        public int Count(int a) { return a < 0 || a >= Seats ? 0 : Log[a].Count; }
        public int[] Counts() { int[] c = new int[Seats]; for (int i = 0; i < Seats; i++) c[i] = Log[i].Count; return c; }
        public Note Add(int author, byte[] raw)
        {
            List<Note> l = Log[author]; if (l.Count >= Limit || raw == null || raw.Length > MaxEntry || bytes + raw.Length > MaxBytes) return null; bytes += raw.Length; Note n = Note.Read(author, l.Count, raw, l.Count == 0 ? 0 : l[l.Count - 1].Lam); l.Add(n); if (n.Lam > Last) Last = n.Lam;
            if (order != null) { if (order.Count == 0 || Note.Compare(order[order.Count - 1], n) < 0) order.Add(n); else order = null; } return n;
        }
        /// <summary>A new entry of my own goes behind the others.</summary>
        public Note Write(int author, byte[] raw) { List<Note> l = Log[author]; return Add(author, Note.Stamp(raw, Math.Min(Note.Top, Last + 1), l.Count == 0 ? null : l[l.Count - 1].Raw)); }
        public void Replace(int author, List<byte[]> all) { foreach (Note n in Log[author]) bytes -= n.Raw.Length; Log[author].Clear(); order = null; foreach (byte[] b in all) Add(author, b); }
        /// <summary>Every entry in the global order.</summary>
        public List<Note> Order { get { if (order == null) { order = new List<Note>(); foreach (List<Note> l in Log) order.AddRange(l); order.Sort(Note.Compare); } return order; } }
    }
}

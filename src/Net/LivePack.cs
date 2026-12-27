using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using RbiSeason.Game;

namespace RbiSeason.Net
{
    /// <summary>A live game's setup as bytes. It carries everything the console shows, so that both computers hold the same numbers: the season lines of all dressed men travel along and stay as they are for the whole game.</summary>
    public sealed partial class LiveSetup
    {
        const byte Version = 2;

        public void Save(BinaryWriter w)
        {
            CartSetup c = Cart; w.Write(Version); w.Write((short)(c.Lg != null ? c.Lg.Year : Year)); w.Write(ParkCode != "" || c.Park == null ? ParkCode ?? "" : c.Park.Code); w.Write((byte)HostSide); w.Write(Session); w.Write(Cut(Title, 40));
            w.Write((byte)((c.DH ? 1 : 0) | (c.Mercy ? 2 : 0) | (c.Post ? 4 : 0) | (c.Season ? 8 : 0) | (c.SeasonBat != null ? 16 : 0) | (c.SeasonPit != null ? 32 : 0) | (c.Smart ? 64 : 0))); w.Write((byte)c.Difficulty); w.Write(c.Seed);
            for (int t = 0; t < 2; t++) { w.Write((byte)c.Team[t]); c.Nine[t].Save(w); w.Write((short)c.Starter[t]); Men(w, c.Bench[t]); Men(w, c.Pen[t]); w.Write((short)c.Helper[t]); }
            List<int> l = Dressed(c); if (c.SeasonBat != null) foreach (int p in l) c.SeasonBat(p).Save(w); if (c.SeasonPit != null) foreach (int p in l) c.SeasonPit(p).Save(w);
            w.Write(ResumeFrame); w.Write(Resume == null ? 0 : Resume.Length); if (Resume != null) w.Write(Resume);
        }
        static string Cut(string s, int n) { return s == null ? "" : s.Length > n ? s.Substring(0, n) : s; }
        static void Men(BinaryWriter w, int[] a) { int n = Math.Min(8, a.Length); w.Write((byte)n); for (int i = 0; i < n; i++) w.Write((short)a[i]); }
        /// <summary>Every man in uniform, once, in an order that is the same everywhere.</summary>
        static List<int> Dressed(CartSetup c)
        {
            List<int> l = new List<int>(); for (int t = 0; t < 2; t++) { foreach (int p in c.Nine[t].Who) Add(l, p); Add(l, c.Starter[t]); foreach (int p in c.Bench[t]) Add(l, p); foreach (int p in c.Pen[t]) Add(l, p); } l.Sort(); return l;
        }
        static void Add(List<int> l, int p) { if (p >= 0 && !l.Contains(p)) l.Add(p); }

        /// <summary>
        /// Reads a setup. InvalidDataException (or EndOfStreamException) for anything that cannot be a game. Cart.Park stays empty: the ballparks belong to the program, LiveScreen finds the one named ParkCode.
        /// open: the league of a year, with the clubs as they are for this game.
        /// </summary>
        public static LiveSetup Load(BinaryReader r, Func<int, League> open)
        {
            LiveSetup s = new LiveSetup(); if (r.ReadByte() != Version) throw Bad(); s.Year = r.ReadInt16(); if (s.Year != 1986 && s.Year != 1987) throw Bad(); s.ParkCode = Word(r, 3); foreach (char q in s.ParkCode) if (q < 'A' || q > 'Z') throw Bad(); s.HostSide = r.ReadByte(); if (s.HostSide > 1) throw Bad(); s.Session = r.ReadUInt32(); s.Title = Word(r, 40);
            CartSetup c = s.Cart = new CartSetup(); League lg = c.Lg = open(s.Year); if (lg == null) throw Bad(); int f = r.ReadByte(); c.DH = (f & 1) != 0; c.Mercy = (f & 2) != 0; c.Post = (f & 4) != 0; c.Season = (f & 8) != 0; c.Smart = (f & 64) != 0; c.Difficulty = r.ReadByte(); if (c.Difficulty > 3) throw Bad(); c.Seed = r.ReadInt32(); if (c.Seed == 0) throw Bad();      // 0 would be another game on each PC
            for (int t = 0; t < 2; t++)
            {
                c.Team[t] = r.ReadByte(); if (c.Team[t] >= lg.Teams.Count) throw Bad(); Lineup l = c.Nine[t] = Lineup.Load(r); c.Starter[t] = Man(r, lg); c.Bench[t] = Men(r, lg); c.Pen[t] = Men(r, lg); c.Helper[t] = Man(r, lg); if (c.Helper[t] >= 0 && Array.IndexOf(c.Pen[t], c.Helper[t]) < 0) throw Bad();
                HashSet<int> seen = new HashSet<int>(); HashSet<Pos> where = new HashSet<Pos>(); for (int i = 0; i < 9; i++) { if (!where.Add(l.At[i]) || l.At[i] < Pos.P || l.At[i] > Pos.DH || l.Who[i] < -1 || l.Who[i] >= lg.Players.Count || l.Who[i] < 0 && l.At[i] != Pos.P) throw Bad(); if (l.At[i] != Pos.P && !seen.Add(l.Who[i])) throw Bad(); }
                if (c.Starter[t] < 0 || !lg.Players[c.Starter[t]].IsPitcher || c.DH != (Array.IndexOf(l.At, Pos.P) < 0) || !c.DH && l.At[8] != Pos.P) throw Bad(); if (!seen.Add(c.Starter[t])) throw Bad(); foreach (int p in c.Bench[t]) if (p >= 0 && !seen.Add(p)) throw Bad(); foreach (int p in c.Pen[t]) if (p >= 0 && (!seen.Add(p) || !lg.Players[p].IsPitcher)) throw Bad();
            }
            if (c.Team[0] == c.Team[1]) throw Bad(); List<int> men = Dressed(c); if ((f & 16) != 0) { Dictionary<int, BatLine> d = new Dictionary<int, BatLine>(); foreach (int p in men) d[p] = BatLine.Load(r); c.SeasonBat = delegate(int p) { BatLine b; return d.TryGetValue(p, out b) ? b : new BatLine(); }; }
            if ((f & 32) != 0) { Dictionary<int, PitLine> d = new Dictionary<int, PitLine>(); foreach (int p in men) d[p] = PitLine.Load(r); c.SeasonPit = delegate(int p) { PitLine b; return d.TryGetValue(p, out b) ? b : new PitLine(); }; }
            s.ResumeFrame = r.ReadInt32(); int n = r.ReadInt32(); if (n < 0 || n > LivePack.Most || s.ResumeFrame < 0) throw Bad(); if (n > 0) { s.Resume = r.ReadBytes(n); if (s.Resume.Length < n) throw Bad(); } c.Control[s.HostSide] = 0; c.Control[1 - s.HostSide] = 1; return s;
        }
        static Exception Bad() { return new InvalidDataException("This is not a live game."); }
        static string Word(BinaryReader r, int most) { string s = r.ReadString(); if (s.Length > most) throw Bad(); foreach (char q in s) if (q < ' ' || q > '~') throw Bad(); return s; }
        static int Man(BinaryReader r, League lg) { int p = r.ReadInt16(); if (p < -1 || p >= lg.Players.Count) throw Bad(); return p; }
        static int[] Men(BinaryReader r, League lg) { int n = r.ReadByte(); if (n > 8) throw Bad(); int[] a = new int[n]; for (int i = 0; i < n; i++) a[i] = Man(r, lg); return a; }

        public byte[] ToBytes() { MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); Save(w); w.Flush(); return m.ToArray(); }
        /// <summary>As Load, but every kind of broken data ends in one kind of exception.</summary>
        public static LiveSetup FromBytes(byte[] b, Func<int, League> open)
        {
            try { return Load(new BinaryReader(new MemoryStream(b)), open); } catch (EndOfStreamException) { throw Bad(); } catch (ArgumentException) { throw Bad(); } catch (FormatException) { throw Bad(); }
        }
    }

    /// <summary>Snapshots of a live game and finished box scores, packed for the way through the room and for files.</summary>
    public static class LivePack
    {
        /// <summary>No packed thing is larger, and none unfolds to more than eight times this.</summary>
        public const int Most = 32768;

        /// <summary>A check number, the size, then the data deflated.</summary>
        public static byte[] Pack(byte[] raw)
        {
            MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); w.Write(Sum(raw, raw.Length)); w.Write(raw.Length); w.Flush(); using (DeflateStream d = new DeflateStream(m, CompressionLevel.Fastest, true)) d.Write(raw, 0, raw.Length); return m.ToArray();
        }
        /// <summary>null: damaged.</summary>
        public static byte[] Unpack(byte[] p)
        {
            if (p == null || p.Length < 9 || p.Length > Most) return null; uint sum = BitConverter.ToUInt32(p, 0); int n = BitConverter.ToInt32(p, 4); if (n < 0 || n > Most * 8) return null; byte[] raw = new byte[n];
            try { using (DeflateStream d = new DeflateStream(new MemoryStream(p, 8, p.Length - 8), CompressionMode.Decompress)) { int at = 0; while (at < n) { int k = d.Read(raw, at, n - at); if (k <= 0) return null; at += k; } } } catch (Exception) { return null; } return Sum(raw, n) == sum ? raw : null;
        }
        public static uint Sum(byte[] b, int n) { return Sum(b, 0, n); }
        public static uint Sum(byte[] b, int from, int n) { uint h = 2166136261; for (int i = from; i < n; i++) h = unchecked((h ^ b[i]) * 16777619); return h; }

        public static byte[] Snapshot(CartGame g) { return Pack(g.SaveGame()); }
        /// <summary>Loads a snapshot into a game with the same setup; false: it is damaged or belongs to another game, and nothing has changed.</summary>
        public static bool Load(CartGame g, byte[] snapshot) { byte[] raw = Unpack(snapshot); if (raw == null) return false; try { g.LoadGame(raw); return true; } catch (InvalidDataException) { return false; } }

        public static byte[] Box(BoxScore b) { MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); b.Save(w); w.Flush(); return Pack(m.ToArray()); }
        /// <summary>null: no box score of this league.</summary>
        public static BoxScore Box(byte[] p, int players)
        {
            byte[] raw = Unpack(p); if (raw == null) return null; try { BoxScore b = BoxScore.Load(new BinaryReader(new MemoryStream(raw))); return b.Sane(players) ? b : null; } catch (EndOfStreamException) { return null; }
        }
    }
}

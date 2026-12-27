using System;
using System.Collections.Generic;
using System.IO;

namespace RbiSeason.Game
{
    public sealed class BatEntry { public int Player, Order, Pitches; public Pos At; public BatLine Line = new BatLine(); }
    public sealed class PitEntry { public int Player; public PitLine Line = new PitLine(); public char Dec = ' '; public int Pitches; }   // W, L, S or blank. Pitches: seen by the batter, thrown by the pitcher

    /// <summary>Everything kept about a finished (or running) game.</summary>
    public sealed class BoxScore
    {
        public int Away, Home, Day;
        public bool DH, Arcade, Final;
        public readonly int[] Runs = new int[2], Hits = new int[2], Errors = new int[2];
        public readonly List<int>[] Line = { new List<int>(), new List<int>() };   // runs per inning, -1 = did not bat
        public readonly List<BatEntry>[] Bat = { new List<BatEntry>(), new List<BatEntry>() };
        public readonly List<PitEntry>[] Pit = { new List<PitEntry>(), new List<PitEntry>() };

        /// <summary>Were the pitches of this game counted? Games of older versions have none.</summary>
        public bool Counted { get { for (int s = 0; s < 2; s++) foreach (PitEntry e in Pit[s]) if (e.Pitches > 0) return true; return false; } }

        public int TeamOf(int side) { return side == 0 ? Away : Home; }
        public int WinnerSide { get { return Runs[0] > Runs[1] ? 0 : 1; } }
        public int WinnerTeam { get { return TeamOf(WinnerSide); } }

        public BatEntry Batter(int side, int player, int order, Pos at)
        {
            foreach (BatEntry e in Bat[side]) if (e.Player == player) return e;
            BatEntry n = new BatEntry(); n.Player = player; n.Order = order; n.At = at; n.Line.G = 1;
            int i = Bat[side].Count; while (i > 0 && Bat[side][i - 1].Order > order) i--;
            Bat[side].Insert(i, n); return n;
        }
        public PitEntry Pitcher(int side, int player)
        {
            foreach (PitEntry e in Pit[side]) if (e.Player == player) return e;
            PitEntry n = new PitEntry(); n.Player = player; n.Line.G = 1; if (Pit[side].Count == 0) n.Line.GS = 1; Pit[side].Add(n); return n;
        }

        // ---- decisions: fed run by run by the simulator and by the cartridge bridge
        int winCand = -1, loseCand = -1, leadSide = -1; readonly Dictionary<int, int> entryLead = new Dictionary<int, int>();
        public void NotePitcherIn(int side, int player) { if (!entryLead.ContainsKey(player)) entryLead[player] = Runs[side] - Runs[1 - side]; }
        public void NoteRun(int side, int inning, int charged, int pitcherOfScorer)
        {
            while (Line[side].Count < inning) Line[side].Add(0);
            Line[side][inning - 1]++; Runs[side]++;
            if (Runs[side] == Runs[1 - side]) { leadSide = -1; winCand = loseCand = -1; }
            else if (Runs[side] > Runs[1 - side] && leadSide != side) { leadSide = side; winCand = pitcherOfScorer; loseCand = charged; }
        }
        public void NoteHalf(int side, int inning) { while (Line[side].Count < inning) Line[side].Add(0); }

        public void Finish()
        {
            if (Final) return; Final = true;
            while (Line[1].Count < Line[0].Count) Line[1].Add(-1);
            if (Runs[0] == Runs[1] || Pit[0].Count == 0 || Pit[1].Count == 0) return;
            int w = WinnerSide; List<PitEntry> ws = Pit[w], ls = Pit[1 - w];
            PitEntry win = null, lose = null;
            foreach (PitEntry e in ws) if (e.Player == winCand) win = e;
            foreach (PitEntry e in ls) if (e.Player == loseCand) lose = e;
            if (win == null) win = ws[0]; if (lose == null) lose = ls[0];
            if (win == ws[0] && win.Line.Outs < 15 && ws.Count > 1)
            {   // starter must go five: give it to the most effective reliever
                PitEntry best = ws[1]; foreach (PitEntry e in ws) if (e != ws[0] && e.Line.Outs - 2 * e.Line.R > best.Line.Outs - 2 * best.Line.R) best = e; win = best;
            }
            win.Dec = 'W'; win.Line.W = 1; lose.Dec = 'L'; lose.Line.L = 1;
            PitEntry last = ws[ws.Count - 1]; int lead;
            if (last != win && ws.Count > 1 && entryLead.TryGetValue(last.Player, out lead) && lead > 0 && ((lead <= 3 && last.Line.Outs >= 1) || last.Line.Outs >= 9)) { last.Dec = 'S'; last.Line.SV = 1; }
            for (int s = 0; s < 2; s++) if (Pit[s].Count == 1) { Pit[s][0].Line.CG = 1; if (Runs[1 - s] == 0) Pit[s][0].Line.SHO = 1; }
        }

        public void Save(BinaryWriter w)
        {
            bool n = Counted;
            w.Write((byte)Away); w.Write((byte)Home); w.Write((short)Day); w.Write((byte)((DH ? 1 : 0) | (Arcade ? 2 : 0) | (Final ? 4 : 0) | (n ? 8 : 0)));
            for (int s = 0; s < 2; s++)
            {
                w.Write((byte)Runs[s]); w.Write((byte)Hits[s]); w.Write((byte)Errors[s]); w.Write((byte)Line[s].Count); foreach (int v in Line[s]) w.Write((sbyte)v);
                w.Write((byte)Bat[s].Count); foreach (BatEntry e in Bat[s]) { w.Write((short)e.Player); w.Write((byte)e.Order); w.Write((byte)e.At); e.Line.Save(w); if (n) w.Write((short)e.Pitches); }
                w.Write((byte)Pit[s].Count); foreach (PitEntry e in Pit[s]) { w.Write((short)e.Player); w.Write((byte)e.Dec); e.Line.Save(w); if (n) w.Write((short)e.Pitches); }
            }
        }
        public static BoxScore Load(BinaryReader r)
        {
            BoxScore b = new BoxScore(); b.Away = r.ReadByte(); b.Home = r.ReadByte(); b.Day = r.ReadInt16(); int f = r.ReadByte(); b.DH = (f & 1) != 0; b.Arcade = (f & 2) != 0; b.Final = (f & 4) != 0; bool count = (f & 8) != 0;
            for (int s = 0; s < 2; s++)
            {
                b.Runs[s] = r.ReadByte(); b.Hits[s] = r.ReadByte(); b.Errors[s] = r.ReadByte(); int n = r.ReadByte(); while (n-- > 0) b.Line[s].Add(r.ReadSByte());
                n = r.ReadByte(); while (n-- > 0) { BatEntry e = new BatEntry(); e.Player = r.ReadInt16(); e.Order = r.ReadByte(); e.At = (Pos)r.ReadByte(); e.Line = BatLine.Load(r); if (count) e.Pitches = r.ReadInt16(); b.Bat[s].Add(e); }
                n = r.ReadByte(); while (n-- > 0) { PitEntry e = new PitEntry(); e.Player = r.ReadInt16(); e.Dec = (char)r.ReadByte(); e.Line = PitLine.Load(r); if (count) e.Pitches = r.ReadInt16(); b.Pit[s].Add(e); }
            }
            return b;
        }

        // ---- a running game (snapshots of live games)
        /// <summary>The same with everything that decides later about victory, defeat and save.</summary>
        public void SaveRunning(BinaryWriter w)
        {
            Save(w); w.Write(winCand); w.Write(loseCand); w.Write((sbyte)leadSide); List<int> k = new List<int>(entryLead.Keys); k.Sort(); w.Write((byte)k.Count); foreach (int p in k) { w.Write(p); w.Write(entryLead[p]); }
        }
        public static BoxScore LoadRunning(BinaryReader r)
        {
            BoxScore b = Load(r); b.winCand = r.ReadInt32(); b.loseCand = r.ReadInt32(); b.leadSide = r.ReadSByte(); int n = r.ReadByte(); while (n-- > 0) { int p = r.ReadInt32(); b.entryLead[p] = r.ReadInt32(); } return b;
        }
        /// <summary>Takes over everything another box score says; this object stays the one that others hold.</summary>
        public void Take(BoxScore o)
        {
            if (o == this) return; Away = o.Away; Home = o.Home; Day = o.Day; DH = o.DH; Arcade = o.Arcade; Final = o.Final; winCand = o.winCand; loseCand = o.loseCand; leadSide = o.leadSide; entryLead.Clear(); foreach (KeyValuePair<int, int> e in o.entryLead) entryLead[e.Key] = e.Value;
            for (int s = 0; s < 2; s++) { Runs[s] = o.Runs[s]; Hits[s] = o.Hits[s]; Errors[s] = o.Errors[s]; Line[s].Clear(); Line[s].AddRange(o.Line[s]); Bat[s].Clear(); Bat[s].AddRange(o.Bat[s]); Pit[s].Clear(); Pit[s].AddRange(o.Pit[s]); }
        }
        /// <summary>Can this be a box score of a league with so many players? One that came from another computer may say anything.</summary>
        public bool Sane(int players)
        {
            if (Away > 25 || Home > 25 || Away == Home) return false; for (int s = 0; s < 2; s++)
            {
                int sum = 0; foreach (int v in Line[s]) { if (v < -1) return false; sum += Math.Max(0, v); } if (sum != Runs[s]) return false;
                HashSet<int> men = new HashSet<int>(); foreach (BatEntry e in Bat[s]) if (e.Player < 0 || e.Player >= players || e.Order > 9 || e.At > Pos.DH || e.At < Pos.P || e.Pitches < 0 || !men.Add(e.Player)) return false;
                men.Clear(); foreach (PitEntry e in Pit[s]) if (e.Player < 0 || e.Player >= players || " WLS".IndexOf(e.Dec) < 0 || e.Pitches < 0 || !men.Add(e.Player)) return false;
            }
            return true;
        }
        /// <summary>A check number of all that is saved: two computers that have played the same game have the same.</summary>
        public uint Sum() { MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); Save(w); w.Flush(); uint h = 2166136261; byte[] b = m.GetBuffer(); int n = (int)m.Length; for (int i = 0; i < n; i++) h = unchecked((h ^ b[i]) * 16777619); return h; }
    }
}

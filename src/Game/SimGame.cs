using System;
using System.Collections.Generic;

namespace RbiSeason.Game
{
    /// <summary>
    /// Plate-appearance simulator. Batter, pitcher, park and platoon rates are combined with the odds-ratio method,
    /// and runners advance with 1980s-typical frequencies. It can also pick up a half-finished cartridge game.
    /// </summary>
    public sealed class SimGame
    {
        sealed class Runner { public int Who, Pitcher; public bool Earned; }
        sealed class Side
        {
            public int Team, Pitcher, Slot; public Lineup Nine; public List<int> Pen; public readonly HashSet<int> Used = new HashSet<int>();
            public int BF, Outs, RunsIn, Target, Short, Helper = -1; public bool Starter; public bool PitcherBats { get { return Array.IndexOf(Nine.At, Pos.P) >= 0; } }
        }

        readonly Season se; readonly League lg; readonly Random rng; readonly Matchup m; readonly BoxScore box;
        readonly Side[] sd = { new Side(), new Side() }; readonly Runner[] on = new Runner[3];
        int inning = 1, half, outs, missed;      // missed: outs the defence gave away, for earned-run accounting
        readonly bool big; bool homer;

        SimGame(Season s, Matchup mu, BoxScore b) { se = s; lg = s.Lg; rng = s.Rng; m = mu; box = b; big = mu.Series != null; }

        public static BoxScore Play(Season s, Matchup mu)
        {
            BoxScore b = new BoxScore(); b.Away = mu.Away; b.Home = mu.Home; b.DH = mu.DH;
            SimGame g = new SimGame(s, mu, b);
            int[] sp = { s.Starter(mu.Away, mu.Day), s.Starter(mu.Home, mu.Day) };
            for (int i = 0; i < 2; i++) g.Seat(i, s.LineupFor(b.TeamOf(i), s.P(sp[1 - i]).Throws == 'L', mu.DH, g.big), sp[i]);
            g.Run(); return b;
        }

        /// <summary>State handed over when the player leaves a cartridge game and wants the rest simulated.</summary>
        public sealed class Handoff { public int Inning = 1, Half, Outs; public int[] Pitcher = new int[2], Slot = new int[2]; public Lineup[] Nine = new Lineup[2]; public int[] Bases = { -1, -1, -1 }, BasePit = { -1, -1, -1 }; public bool[] BaseEarned = { true, true, true }; }

        public static void Resume(Season s, Matchup mu, BoxScore b, Handoff h)
        {
            SimGame g = new SimGame(s, mu, b);
            for (int i = 0; i < 2; i++)
            {
                g.Seat(i, h.Nine[i], h.Pitcher[i]); g.sd[i].Slot = h.Slot[i];
                foreach (BatEntry e in b.Bat[i]) g.sd[i].Used.Add(e.Player); foreach (PitEntry e in b.Pit[i]) g.sd[i].Used.Add(e.Player);
                PitLine pl = b.Pitcher(i, h.Pitcher[i]).Line; g.sd[i].BF = pl.BF; g.sd[i].Outs = pl.Outs; g.sd[i].RunsIn = pl.R; g.sd[i].Starter = b.Pit[i].Count == 1; if (!g.sd[i].Starter) g.sd[i].Target = 9;
                int ps = Array.IndexOf(h.Nine[i].At, Pos.P);       // somebody has batted for the pitcher: he bats on, and a new arm comes in
                if (ps >= 0 && h.Nine[i].Who[ps] >= 0 && h.Nine[i].Who[ps] != h.Pitcher[i]) { g.sd[i].Nine.Who[ps] = h.Nine[i].Who[ps]; g.sd[i].Target = 0; g.sd[i].Starter = false; g.sd[i].Outs = 99; }
            }
            g.inning = h.Inning; g.half = h.Half; g.outs = h.Outs;
            for (int i = 0; i < 3; i++) if (h.Bases[i] >= 0) g.on[i] = new Runner { Who = h.Bases[i], Pitcher = h.BasePit[i] >= 0 ? h.BasePit[i] : h.Pitcher[1 - h.Half], Earned = h.BaseEarned[i] };
            g.Run();
        }

        void Seat(int side, Lineup nine, int pitcher)
        {
            Side t = sd[side]; t.Team = box.TeamOf(side); t.Nine = nine.Clone(); t.Pitcher = pitcher; t.Starter = true; t.Pen = se.Pen(t.Team, pitcher, m.Day); t.Helper = se.Helper(t.Team, pitcher, m.Day);
            for (int i = 0; i < 9; i++) { if (t.Nine.At[i] == Pos.P) t.Nine.Who[i] = pitcher; t.Used.Add(t.Nine.Who[i]); }
            t.Used.Add(pitcher);
            Player p = lg.Players[pitcher];             t.Target = (int)Math.Round(p.StartOuts + .9 + Gauss() * 4.6);
            t.Short = Math.Max(0, 3 - Math.Max(0, se.Rest(pitcher, m.Day))); if (se.LastPitched[pitcher] > se.LastStart[pitcher] && se.LastPitched[pitcher] >= m.Day - 3) t.Short++; t.Target -= 5 * t.Short;       // a starter on short rest is hit harder and leaves earlier
            box.Pitcher(side, pitcher); box.NotePitcherIn(side, pitcher);
            for (int i = 0; i < 9; i++) if (t.Nine.Who[i] >= 0) box.Batter(side, t.Nine.Who[i], i, t.Nine.At[i]);
        }

        double Gauss() { if (se.Exact) { double x = -6; for (int i = 0; i < 12; i++) x += rng.NextDouble(); return x; } return Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(6.283185307 * rng.NextDouble()); }
        bool Chance(double p) { return rng.NextDouble() < p; }
        BatLine BL(int side, int who) { return box.Batter(side, who, 9, Pos.DH).Line; }
        PitLine PL(int side, int who) { return box.Pitcher(side, who).Line; }

        void Run()
        {
            while (true)
            {
                if (half == 1 && inning >= 9 && box.Runs[1] > box.Runs[0]) break;
                box.NoteHalf(half, inning); HalfInning();
                if (half == 0) { half = 1; if (inning >= 9 && box.Runs[1] > box.Runs[0]) break; }
                else { half = 0; if (inning >= 9 && box.Runs[0] != box.Runs[1]) break; inning++; }
                outs = missed = 0; on[0] = on[1] = on[2] = null;
            }
            box.Finish();
        }

        void HalfInning()
        {
            Side bat = sd[half], fld = sd[1 - half];
            while (outs < 3)
            {
                Manage(1 - half);
                int slot = bat.Slot, who = PinchHit(bat, slot);
                Steals(bat, fld); if (outs >= 3) { break; }
                PlateAppearance(bat, fld, who, slot);
                bat.Slot = (slot + 1) % 9;
                if (half == 1 && inning >= 9 && box.Runs[1] > box.Runs[0]) return;
            }
        }

        // ------------------------------------------------------------- the manager
        void Manage(int side)
        {
            Side t = sd[side]; int lead = box.Runs[side] - box.Runs[1 - side]; bool pull;
            if (t.Starter)
            {
                pull = t.Outs >= t.Target || (t.RunsIn >= 5 && t.Outs < 21 && t.BF > 14) || t.RunsIn >= 7;
                if (pull && t.RunsIn <= 1 && t.Outs >= t.Target && t.BF < 36) pull = false;
                if (pull && t.Outs >= 23 && lead > 3 && t.RunsIn < 5) pull = false;       // let him finish
                if (!pull && inning >= 9 && lead > 0 && lead <= 3 && t.BF > 32) pull = true;
                if (pull && (on[0] != null || on[1] != null || on[2] != null) && outs > 0 && t.RunsIn < 3 && Chance(.5)) pull = false;
            }
            else
            {
                pull = t.Outs >= t.Target || t.RunsIn >= 4;
                if (inning == 9 && outs == 0 && lead > 0 && lead <= 3 && Closer(t) >= 0 && t.Pitcher != Closer(t)) pull = true;
            }
            if (pull) NewPitcher(side);
        }
        int Closer(Side t) { int c = se.Plan[t.Team].Bullpen[0]; return c >= 0 && !t.Used.Contains(c) && t.Pen.Contains(c) && !se.Tired(c, m.Day) ? c : -1; }

        void NewPitcher(int side)
        {
            Side t = sd[side]; int lead = box.Runs[side] - box.Runs[1 - side]; int pick = -1;
            if (inning >= 9 && lead >= 0 && lead <= 3) pick = Closer(t);
            else if (inning == 8 && lead > 0 && lead <= 2 && Chance(.35)) pick = Closer(t);
            if (pick < 0)
            {
                double bv = -1e9, prog = (se.Rec[t.Team].G + 1) / 162.0; int left = Math.Max(1, (9 - inning) * 3 + 3 - outs);
                foreach (int p in t.Pen)
                {
                    if (t.Used.Contains(p) || se.Tired(p, m.Day)) continue; Player q = lg.Players[p]; double v;
                    if (se.Managed(t.Team))
                    {
                        int role = Array.IndexOf(se.Plan[t.Team].Bullpen, p); bool close = Math.Abs(lead) <= 2 && inning >= 7;
                        v = role < 0 ? -6 : role == 0 ? -3 : close ? 10 - role : inning <= 5 ? role : 5 - Math.Abs(role - 3.5); v += rng.NextDouble() * 1.5 - Math.Max(0, se.Pit[p].G - 85 * prog - 6) * .5;
                    }
                    else v = Math.Min(((q.RealPit.Outs - q.RealPit.GS * 18.0) * prog - se.Pit[p].Outs + se.Pit[p].GS * 18) * .12, ((q.RealPit.G - q.RealPit.GS) * prog * 1.1 - (se.Pit[p].G - se.Pit[p].GS)) * .5) + (Math.Abs(lead) <= 2 ? Ratings.Overall(q) * .15 : 0) + (p == se.Plan[t.Team].Bullpen[0] ? -4 : 0) + (left > 6 ? q.ReliefOuts * .5 : 0) + rng.NextDouble() * 3;
                    if (!se.Managed(t.Team) && p == t.Helper) v += Math.Abs(lead) <= 3 && inning >= 5 ? 6 : -30;       // a starter helps out only while the game is open
                    if (v > bv) { bv = v; pick = p; }
                }
            }
            if (pick < 0) foreach (int p in t.Pen) if (!t.Used.Contains(p)) { pick = p; break; }
            if (pick < 0) { t.Target += 6; return; }
            int old = Array.IndexOf(t.Nine.At, Pos.P);
            t.Pitcher = pick; t.Used.Add(pick); t.BF = t.Outs = t.RunsIn = 0; t.Starter = false;
            t.Target = Math.Max(1, (int)Math.Round(lg.Players[pick].ReliefOuts * 1.35 + .5 + Gauss() * 1.6)); if (inning > 9) t.Target += 3;
            box.Pitcher(side, pick); box.NotePitcherIn(side, pick);
            if (old >= 0) t.Nine.Who[old] = pick;
        }

        int PinchHit(Side t, int slot)
        {
            int who = t.Nine.Who[slot]; if (t.Nine.At[slot] != Pos.P || who != t.Pitcher) return who;
            int lead = box.Runs[half] - box.Runs[1 - half]; bool men = on[1] != null || on[2] != null;
            bool go = (t.Starter ? (inning >= 7 && lead <= 0 && t.Outs + 4 >= t.Target) || (inning >= 6 && lead < 0 && men) || t.Outs + 1 >= t.Target : inning >= 6 && (t.Outs + 1 >= t.Target || (lead < 0 && inning >= 7)));
            if (!go || t.Pen.TrueForAll(delegate(int p) { return t.Used.Contains(p); })) return who;
            Player best = null; double bv = -9; bool lefty = lg.Players[sd[1 - half].Pitcher].Throws == 'L';
            foreach (Player p in lg.Teams[t.Team].Roster)
            {
                if (p.IsPitcher || t.Used.Contains(p.Index)) continue; double[] r = p.BatRate;
                double v = r[1] + r[2] + r[6] * 1.4 + r[5] * 2 + r[4] * 2.6 + r[3] * 3.4 + ((p.Bats == 'L') != lefty ? .03 : 0) + rng.NextDouble() * .16; if (v > bv) { bv = v; best = p; }
            }
            if (best == null) return who;
            t.Used.Add(best.Index); t.Nine.Who[slot] = best.Index; box.Batter(half, best.Index, slot, Pos.DH); t.Target = 0; t.Starter = false; t.Outs = 99;   // forces a new arm next half
            return best.Index;
        }

        void Steals(Side bat, Side fld)
        {
            if (on[0] == null || on[1] != null) return;
            Player r = lg.Players[on[0].Who]; if (r.Steal <= .01 || Math.Abs(box.Runs[0] - box.Runs[1]) > 6) return;
            if (!Chance(r.Steal * .77)) return;
            if (Chance(r.StealOk)) { BL(half, r.Index).SB++; on[1] = on[0]; on[0] = null; }
            else { BL(half, r.Index).CS++; on[0] = null; Out(fld, 1); }
        }

        void Out(Side fld, int n) { for (int i = 0; i < n && outs < 3; i++) { outs++; fld.Outs++; PL(1 - half, fld.Pitcher).Outs++; } }

        void Score(Runner r, int batter, bool rbi)
        {
            if (half == 1 && inning >= 9 && box.Runs[1] > box.Runs[0] && !homer) return;       // the game ended when the winning run scored
            Side fld = sd[1 - half]; BL(half, r.Who).R++; PitLine p = PL(1 - half, r.Pitcher); p.R++; if (r.Earned && outs + missed < 3) p.ER++;
            if (r.Pitcher == fld.Pitcher) fld.RunsIn++;
            if (rbi) BL(half, batter).RBI++;
            box.NoteRun(half, inning, r.Pitcher, sd[half].Pitcher);
        }

        // ------------------------------------------------------------- one trip to the plate
        void PlateAppearance(Side bat, Side fld, int who, int slot)
        {
            if (bat.Nine.At[slot] == Pos.P && who == bat.Pitcher) box.Batter(half, who, slot, Pos.P);
            Player b = lg.Players[who], p = lg.Players[fld.Pitcher]; BatLine bl = BL(half, who); PitLine pl = PL(1 - half, fld.Pitcher);
            pl.BF++; fld.BF++;
            // sacrifice bunt
            bool bunt = outs < 2 && (on[0] != null || on[1] != null) && on[2] == null;
            if (bunt) bunt = b.IsPitcher ? Chance(.68) : outs == 0 && Chance(Math.Abs(box.Runs[0] - box.Runs[1]) <= 2 ? (inning >= 7 ? 5 : 2.8) * Math.Max(0, .064 - b.BatRate[3] - b.BatRate[5] * .5) : 0);
            if (bunt) { Thrown(who, fld.Pitcher, pl.BF, 8); bl.SH++; if (on[1] != null) { on[2] = on[1]; on[1] = null; } if (on[0] != null) { on[1] = on[0]; on[0] = null; } Out(fld, 1); return; }

            double[] w = new double[8]; double sum = 0, pf = lg.Teams[box.Home].ParkFactor, tired = fld.Starter ? Math.Max(0, fld.BF - 24) * .011 + fld.Short * .07 : Math.Max(0, fld.BF - 9) * .02;
            bool same = b.Bats != 'S' && b.Bats == p.Throws;
            for (int i = 0; i < 8; i++) w[i] = b.BatRate[i] * p.PitRate[i] / lg.PitBase[i];
            double hit = (1 + (pf - 1) * .45) * (half == 1 ? 1.022 : .978) * (1 + tired) * .977, hrf = (1 + (pf - 1) * .9) * (half == 1 ? 1.04 : .96) * (1 + tired * 1.5) * .962;
            w[0] *= same ? 1.06 : .95; w[1] *= (same ? .90 : 1.02) * (1 + tired); hit *= same ? .975 : 1.02; hrf *= same ? .92 : 1.07;
            w[3] *= hrf; w[4] *= hit; w[5] *= hit; w[6] *= hit;
            for (int i = 0; i < 8; i++) sum += w[i];
            double roll = rng.NextDouble() * sum; int o = 0; while (o < 7 && (roll -= w[o]) > 0) o++;
            Runner me = new Runner { Who = who, Pitcher = fld.Pitcher, Earned = true }; Thrown(who, fld.Pitcher, pl.BF, o);
            switch (o)
            {
                case 0: bl.AB++; bl.SO++; pl.SO++; Out(fld, 1); return;
                case 1: bl.BB++; pl.BB++; Walk(me, who); return;
                case 2: bl.HBP++; pl.HBP++; Walk(me, who); return;
                case 3:
                    homer = true; bl.AB++; bl.H++; bl.HR++; pl.H++; pl.HR++; box.Hits[half]++;
                    for (int i = 2; i >= 0; i--) if (on[i] != null) { Score(on[i], who, true); on[i] = null; }
                    Score(me, who, true); homer = false; return;
                case 4: Hit(bl, pl); bl.T++; for (int i = 2; i >= 0; i--) if (on[i] != null) { Score(on[i], who, true); on[i] = null; } on[2] = me; return;
                case 5:
                    Hit(bl, pl); bl.D++; if (on[2] != null) { Score(on[2], who, true); on[2] = null; } if (on[1] != null) { Score(on[1], who, true); on[1] = null; }
                    if (on[0] != null) { if (Chance(.29 + .3 * Spd(on[0]) + (outs == 2 ? .14 : 0))) Score(on[0], who, true); else on[2] = on[0]; on[0] = null; } on[1] = me; return;
                case 6: Single(bl, pl, me, who); return;
                default: InPlayOut(bl, pl, me, who, fld); return;
            }
        }
        static readonly int[] Deep = { 0, 1, 1, 2, 2, 3, 3, 4 }, Short = { 0, 0, 1, 2, 2, 3, 4, 5 };
        /// <summary>How many pitches this trip took. It has a chance of its own, made from who and when, so that the game itself comes out the same as before pitches were counted.</summary>
        void Thrown(int who, int pitcher, int nth, int how)
        {
            uint h = unchecked((uint)(who * 7919 + pitcher * 104729 + nth * 31337 + inning * 613 + box.Day * 97) * 2654435761u); int k = (int)(h >> 29), n = how == 0 ? 3 + Deep[k] : how == 1 ? 4 + Deep[k] : how == 8 ? 1 + k / 4 : 1 + Short[k];
            box.Batter(half, who, 0, Pos.DH).Pitches += n; box.Pitcher(1 - half, pitcher).Pitches += n;
        }
        double Spd(Runner r) { return lg.Players[r.Who].Speed; }
        void Hit(BatLine bl, PitLine pl) { bl.AB++; bl.H++; pl.H++; box.Hits[half]++; }
        void Walk(Runner me, int who)
        {
            if (on[0] != null) { if (on[1] != null) { if (on[2] != null) Score(on[2], who, true); on[2] = on[1]; } on[1] = on[0]; } on[0] = me;
        }
        void Single(BatLine bl, PitLine pl, Runner me, int who)
        {
            Hit(bl, pl); if (on[2] != null) { Score(on[2], who, true); on[2] = null; }
            if (on[1] != null) { if (Chance(.40 + .32 * Spd(on[1]) + (outs == 2 ? .16 : 0))) Score(on[1], who, true); else on[2] = on[1]; on[1] = null; }
            if (on[0] != null) { if (on[2] == null && Chance(.10 + .32 * Spd(on[0]) + (outs == 2 ? .06 : 0))) on[2] = on[0]; else on[1] = on[0]; on[0] = null; }
            on[0] = me;
        }
        void InPlayOut(BatLine bl, PitLine pl, Runner me, int who, Side fld)
        {
            // error? weighted by who is in the field
            double glove = 0; for (int i = 0; i < 9; i++) { int f = fld.Nine.Who[i]; if (fld.Nine.At[i] != Pos.P && fld.Nine.At[i] != Pos.DH && f >= 0) { Player q = lg.Players[f]; glove += q.Fielding * (1 + (1 - q.Fit(fld.Nine.At[i])) * 3) / 8; } }
            if (Chance(.034 * glove))
            {
                bl.AB++; box.Errors[1 - half]++; me.Earned = false; missed++;
                if (on[2] != null) { Score(on[2], who, false); on[2] = null; } if (on[1] != null) { on[2] = on[1]; on[1] = null; } if (on[0] != null) { on[1] = on[0]; on[0] = null; } on[0] = me; return;
            }
            bool ground = Chance(.53);
            if (ground)
            {
                if (on[0] != null && outs < 2 && Chance(.455 - .16 * lg.Players[who].Speed))
                {
                    bl.AB++; bl.GDP++; on[0] = null; bool third = on[2] != null && outs == 0; Runner r3 = on[2], r2 = on[1]; Out(fld, 2);
                    if (outs < 3) { if (third) { Score(r3, who, false); on[2] = null; } if (r2 != null) { on[2] = r2; on[1] = null; } } return;
                }
                bl.AB++; bool force = on[0] != null && Chance(.42); Out(fld, 1); if (outs >= 3) return;
                if (on[2] != null && Chance(on[0] != null ? .42 : .38)) { Score(on[2], who, true); on[2] = null; }
                if (on[1] != null && on[2] == null && Chance(.62)) { on[2] = on[1]; on[1] = null; }
                if (force) { on[0] = me; } else if (on[0] != null && on[1] == null) { on[1] = on[0]; on[0] = null; }
                return;
            }
            bool deep = Chance(.62); Out(fld, 1);
            if (deep && outs < 3)
            {
                if (on[2] != null && Chance(.93)) { bl.SF++; Score(on[2], who, true); on[2] = null; if (on[1] != null && Chance(.3)) { on[2] = on[1]; on[1] = null; } return; }
                if (on[1] != null && on[2] == null && Chance(.22)) { on[2] = on[1]; on[1] = null; }
            }
            bl.AB++;
        }
    }
}

using System;
using System.Collections.Generic;

namespace RbiSeason.Game
{
    /// <summary>The computer manager in the field: pitches, relievers, the way to the ball, and where to throw it.</summary>
    public sealed partial class Brain
    {
        // ------------------------------------------------------------------ pitching

        // Speed: held Up slow, nothing medium, Down fast. Slow and fast cost 2 of the pitcher's stamina, medium 1; without stamina every pitch makes him slower for good. A slow one may drop out of reach at the last moment.
        // Left or Right at the release turns the ball by 40h/256 a frame, held in flight it bends it by the pitcher's curve.
        /// <summary>
        /// Once in a while a pitcher cannot find the plate for a batter or two; that is where walks come from. More often those who walked many in real life, and tired ones.
        /// </summary>
        public static int Wild = 32; bool lost; int lostKey = -1;
        void Control(int b, int s, int arm)
        {
            int key = Inning * 64 + Outs * 16 + Rd(0x120 + Others) + 4096 * Rd(0x118 + Others); if (key == lostKey || b + s > 0) return; lostKey = key; int who = Host != null ? Host.CurPitcher[side] : -1; double way = 1;
            if (who >= 0) { PitLine l = set.Lg.Players[who].RealPit; way = Math.Max(.4, Math.Min(2, (l.BB + 9) / (l.BF + 100.0) / .0887)); } if (arm < 2) way *= 1.5; if (Rd(0xB3) != 0 && Rd(0xB4) != 0 && Rd(0xB5) != 0) way *= .5; lost = VRand(1000) < Wild * way; if (lost && Log != null) Log("lost the plate");
        }
        /// <summary>% of pitches for which he takes the place on the rubber and the angle that suit the target. The others often fall short of it, towards the middle of the plate: his mistakes, more of them on the easier levels.</summary>
        public static int[] Line = { 10, 25, 40, 55 };
        /// <summary>From a tournament of strong players (22% slow, 41% medium, 36% fast, nearly every ball bent): the least share of slow and fast pitches, and % of balls that break late.</summary>
        public static bool Edge = true; int lastSpeed = -1; public static double Mix = .6; public static int LateShare = 30; int flown;
        sealed class PitchPlan { public int Target, Speed, X0, Angle, Wait, Late; public bool Ready; }
        PitchPlan plan;

        /// <summary>The share of slow and fast pitches the staff can afford, so that its stamina lasts for the pitches still to be expected.</summary>
        double Budget() { int fresh; Fresh(off, out fresh); double left = Math.Max(1, 9 - Inning + (3 - Outs) / 3.0) * (pitches + 10) / (halves + 1.0); return Math.Max(0, Math.Min(1, (Rd(0x60D + off) + fresh - left) / left)); }

        /// <summary>
        /// The share of slow and fast pitches with which the starter lasts through the fifth inning: ten pitches an inning, a medium one costs half a point of his arm and the others one and a half. Never under a quarter, for then he would be easy to hit.
        /// </summary>
        double Lasting(int arm) { double innings = 5 - Inning + (3 - Outs) / 3.0; return innings <= 0 ? 1 : Math.Max(.25, arm / (innings * 10) - .53); }
        public static bool Pace = true;

        /// <summary>How much a situation is worth a good pitch, about 1 on average.</summary>
        double Weight(int balls, int strikes)
        {
            double w = 1; int lead = Lead, on = (Rd(0xB3) != 0 ? 1 : 0) + (Rd(0xB4) != 0 ? 1 : 0) + (Rd(0xB5) != 0 ? 1 : 0); if (Rd(0xB4) != 0 || Rd(0xB5) != 0) w *= 1.4; if (Inning >= 6 && Math.Abs(lead) <= 2) w *= 1.5; if (lead >= 0 && on + 1 >= lead) w *= 1.2; if (Math.Abs(lead) >= 5) w *= .5;
            w *= Math.Max(.6, Math.Min(1.6, (Rd(0x628 + BatOff) + 150) / 270.0)) * (Rd(0x629 + BatOff) >= 20 ? 1.25 : 1); if (strikes == 2) w *= 1.5; if (balls == 3) w *= .6; return w;
        }

        PitchPlan Choose()
        {
            int b = Rd(0x11D), s = Rd(0x11C), hand = Rd(0x627 + BatOff) & 1, soft = Soft[Skill], arm = Rd(0x60D + FldOff); PitchPlan p = new PitchPlan(); Control(b, s, arm);
            if (VRand(100) < (lost ? 82 : 3))
            {   // well outside: nobody has to swing at that
                bool far = VRand(2) == 1; p.Target = far ? 0x96 + VRand(5) : 0x65 + VRand(5); p.X0 = far ? 0x87 : 0x79; p.Angle = far ? 1 : 2; p.Speed = arm < 2 ? 1 : 1 + VRand(2); p.Wait = 20 + VRand(40); return p;
            }
            // just off the plate, for swings at nothing: mostly when ahead, more against somebody who goes after them
            int chase = b == 3 ? 15 : s == 2 ? 75 : s > b ? 50 : b > s ? 25 : 40; if (outN >= 8 && b < 3) chase = Math.Min(90, (int)(chase * Math.Max(.5, Math.Min(1.6, .5 + 2.0 * outSwung / outN))));
            bool out_ = Rand(100) < chase, right = Rand(100) < (!Edge ? 50 : (hand == 1) == out_ ? 60 : 40); Rate lo = half[hand * 2], hi = half[hand * 2 + 1]; if (lo.N >= 5 && hi.N >= 5 && Math.Abs(lo.Of - hi.Of) > .1) right = Rand(100) < 70 == hi.Of < lo.Of;       // the half of the plate he hits less
            p.Target = out_ ? Edge ? right ? 0x8C + Rand(4) : 0x74 - Rand(4) : right ? 0x8E + Rand(5) : 0x6D + Rand(5) : right ? 0x88 + Rand(3) - soft : 0x76 + Rand(3) + soft;
            double[] w = s == 2 && b < 3 ? new double[] { 30, 25, 45 } : new double[] { 15, 35, 50 }; if (speed[0].N >= 6 && speed[1].N >= 6 && speed[2].N >= 6) for (int i = 0; i < 3; i++) w[i] = Math.Max(5, w[i] * (1.3 - speed[i].Of));
            if (Edge && b + s > 0 && lastSpeed >= 0) { w[lastSpeed] *= .65; if (lastSpeed != 1) w[2 - lastSpeed] *= 1.3; } double q = Rand(1000) / 1000.0 * (w[0] + w[1] + w[2]); p.Speed = q < w[0] ? 0 : q < w[0] + w[1] ? 1 : 2; double share = Budget(), much = Weight(b, s), may = share <= 0 && much >= 2.5 ? .35 : share * much;
            if (p.Speed == 0 && thefts > 0 && (Rd(0xB3) != 0 && Rd(0xB4) == 0 || Rd(0xB4) != 0 && Rd(0xB5) == 0)) p.Speed = 2;                  // no slow ball for somebody who steals
            may = Math.Max(may, Mix * Math.Min(1.5, much)); if (Pace && Rd(0x600 + off) == 0x0C) may = Math.Min(may, Lasting(arm)); if (arm < 2 || p.Speed != 1 && Rand(1000) >= may * 1000) p.Speed = 1; lastSpeed = p.Speed; p.Late = Rand(100) < LateShare ? 5 + Rand(8) : 0; p.X0 = 0x79 + Rand(15); p.Angle = Rand(3); if (Edge && Rand(100) < Line[Skill]) { bool to = p.Target > 0x80; p.X0 = to ? 0x7E + Rand(11) : 0x82 - Rand(11); p.Angle = Rand(100) < 70 ? to ? 1 : 2 : 0; } p.Wait = 20 + Rand(40); return p;
        }

        /// <summary>What a pitcher has to offer: speeds, curves and drop. a: address of a record in memory, or -1 for the card of a slot.</summary>
        double Stuff(int a, int slot) { Func<int, int> g = delegate(int i) { return a >= 0 ? Rd(a + i) : Card(off, slot, i); }; return (g(9) + g(10) + g(11)) / 3.0 + 2 * ((g(12) >> 4) + (g(12) & 15)) + 2 * (g(7) >> 4); }

        /// <summary>Time for a new pitcher: the arm is empty, or a small lead in the ninth belongs to the best man in the bullpen.</summary>
        bool Bullpen()
        {
            int sum, n = Fresh(off, out sum), arm = Rd(0x60D + off); if (n == 0 || !MayAsk) return false; double use = Math.Max(12, Drain()), left = Math.Max(.34, 9 - Inning + (3 - Outs) / 3.0) * use; int best = -1, longest = -1;
            for (int i = 0x0C; i <= 0x0F; i++) if (Rd(0x640 + off + i) == 0 && !Kept(i)) { if (best < 0 || Stuff(-1, i) > Stuff(-1, best)) best = i; if (longest < 0 || Card(off, i, 13) > Card(off, longest, 13)) longest = i; }
            bool save = Inning >= 9 && Lead >= 1 && Lead <= 3 && Outs == 0 && Rd(0xB3) + Rd(0xB4) + Rd(0xB5) == 0 && Rd(0x11C) + Rd(0x11D) == 0 && arm < 1.5 * use && Stuff(-1, best) > Stuff(0x600 + off, 0) + 4;
            if (arm > 1 && !save) return false; wantArm = save || Card(off, best, 13) >= left ? best : longest; relief = true; AskTime(); Status = "bullpen"; return true;
        }

        void Pitch(int st)
        {
            int o = Ptr(5), x = Rd(o + 4); Toss ball = Pitched();
            if (st == 7)
            {
                if (Rd(o + 1) != 4 || relief) return; if (plan == null) { if (Bullpen()) return; plan = Choose(); }
                if (!plan.Ready && x < plan.X0 - 1) press |= BR; else if (!plan.Ready && x > plan.X0 + 1) press |= BL; else { plan.Ready = true; plan.Wait--; if (plan.Wait <= 0) press |= plan.Speed == 0 ? BU : plan.Speed == 2 ? BD : 0; if (plan.Wait <= -2) press |= BA; }
                Status = "pitch " + plan.Target + " speed " + plan.Speed; return;
            }
            if (plan == null) return; if (ball.St < 3) { flown = 0; press |= plan.Speed == 0 ? BU : plan.Speed == 2 ? BD : 0; press |= plan.Angle == 1 ? BR : plan.Angle == 2 ? BL : 0; return; }
            if (ball.St == 3 && ++flown > plan.Late) { double n, at = Plate(ball, out n); int curve = Rd(0x60C + FldOff); if (plan.Target > at + .5 && curve >> 4 > 0) press |= BR; else if (plan.Target < at - .5 && (curve & 15) > 0) press |= BL; }
        }

        // ------------------------------------------------------------------ after the ball

        bool snapped; int[] seq; int seqAt, throws, chaser, holdMan = -1, holdWait, reactWait; bool late, chaseAir; double errY, errX;
        void Send(params int[] keys) { seq = keys; seqAt = 0; }

        void Field()
        {
            if (seq != null) { press |= seq[seqAt++]; if (seqAt >= seq.Length) seq = null; return; }
            int bst = Rd(Ptr(0) + 1); bool held = Rd(0x149) != 0; if (bst == 0) throws = 0;
            if (held && (bst == 8 || bst == 9)) { lastSeen = false; Hold(); if (seq != null) press |= seq[seqAt++]; }
            else if (!held && bst >= 3 && bst <= 5) Chase();
            else { lastSeen = false; chaser = 0; if (!held) late = false; }
        }

        /// <summary>
        /// All fielders who are after the ball move together with the pad. So one is chosen and steered: whoever can catch it in the air with most time to spare, else who has it first, else the nearest runs to where it comes down.
        /// </summary>
        void Chase()
        {
            if (!late) { late = true; reactWait = VRand(React[Skill] + 1); errY = Bell(Route[Skill]); errX = Bell(Route[Skill]); chaser = 0; }
            Path(); if (reactWait > 0) { reactWait--; return; } if (gone) { Status = "field: gone"; return; } Men(); int who = -1, when = 0; double ty = 0, tx = 0, far = 0, a, b, c, d, spare = 0; bool air = false;
            if (chaser > 0) { Man f = men[chaser - 5]; if (f.St == 3) { bool up = land > 1 && chaseAir; int i = Catch(f, up, 3, out a, out b, out c, out d); if (i > 0) { who = chaser - 5; when = i; ty = a; tx = b; far = c; air = up; } } }
            if (who < 0 && land > 1) for (int k = 0; k < 9; k++) if (men[k].St == 3) { int i = Catch(men[k], true, 0, out a, out b, out c, out d); if (i > 0 && (who < 0 || d > spare)) { who = k; when = i; ty = a; tx = b; far = c; spare = d; air = true; } }
            if (who < 0) for (int k = 0; k < 9; k++) if (men[k].St == 3) { int i = Catch(men[k], false, 0, out a, out b, out c, out d); if (i > 0 && (who < 0 || i < when || i == when && c < far)) { who = k; when = i; ty = a; tx = b; far = c; } }
            // the error never exceeds half the way, or he would stand beside a dead ball for good
            if (who >= 0) { chaser = who + 5; chaseAir = air; double k = Math.Min(1, when / 40.0), off = Dist(0, 0, errY / 2, errX) * k, all = Dist(men[who].Y, men[who].X, ty, tx); if (off > all / 2) k *= all / 2 / off; ty += errY * k / 2; tx += errX * k; far = Dist(men[who].Y, men[who].X, ty, tx); }
            else
            {
                chaser = 0; int e = (land > 0 ? land : pn) - 1; for (int k = 0; k < 9; k++) if (men[k].St == 3) { double q = Dist(men[k].Y, men[k].X, py[e] - 6, px[e]); if (who < 0 || q < far) { who = k; far = q; ty = py[e] - 6; tx = px[e]; } }
                if (who >= 0 && Stand(py[e], px[e], men[who], out a, out b)) { ty = a; tx = b; far = Dist(men[who].Y, men[who].X, ty, tx); }       // not into the seats: there he would stick
            }
            if (who < 0) return; if (far > .3) press |= Way(men[who], ty, tx); Status = "field " + (who + 5) + (air ? " air " : " ") + when;
        }
        /// <summary>The way to a place. In front of the side seats nobody gets further out: there he has to go up along them first.</summary>
        int Way(Man f, double ty, double tx)
        {
            int k = Toward(f.Y, f.X, ty, tx), back, front; bool outward = f.X < 0x180 ? (k & BL) != 0 : (k & BR) != 0; if (!outward) return k; BallPath.Limits(prg, m.Park as Grounds, (int)f.X + (f.X < 0x180 ? -1 : 1), out back, out front);
            if (f.Y < front && ty > f.Y - 12) return BU; if (f.Y >= back) return BD; return k;
        }
        /// <summary>One of the pad's eight directions.</summary>
        static int Toward(double y1, double x1, double y2, double x2) { double dy = 2 * (y2 - y1), dx = x2 - x1, ay = Math.Abs(dy), ax = Math.Abs(dx); return (ax > .41 * ay ? dx > 0 ? BR : BL : 0) | (ay > .41 * ax ? dy > 0 ? BU : BD : 0); }

        // ------------------------------------------------------------------ with the ball in hand

        sealed class Play { public int Base; public bool Carry, Double, Tag; public double Margin, Value, Time; public Runner On; }

        /// <summary>Will somebody be there to catch a throw? Only men whom the cartridge has sent to that base count: on the bag, or there eight frames before the ball.</summary>
        bool Covered(int b, double t, int holder) { foreach (Man f in men) if (f.T != holder && (f.St == 6 + 2 * b || f.St == 7 + 2 * b)) { double d = ToBase(f.Y, f.X, b); if (d <= 4 || d / .53 + 8 <= t) return true; } return false; }

        void Hold()
        {
            int hp = W16(0x62); if (Rd(hp) == 6 && !snapped && Rd(0xB9) == 0) { snapped = true; holdMan = hp; holdWait = VRand(React[Skill] + 1); }       // the catcher has to see him go first
            if (holdMan == hp && holdWait > 0) { holdWait--; return; } Men(); double hy = PosY(hp), hx = PosX(hp); int holder = Rd(hp), at = Rd(0x184); List<Runner> rs = Runners(); Play p = Decide(hy, hx, holder, (Rd(hp + 10) * 16 + 128) / 256.0, at, rs);
            if (p != null)
            {
                int d = BaseKey[p.Base]; if (p.Carry) Send(0, 0, d | BB, d | BB, d, d); else { Send(0, 0, d | BA, d | BA, d, d); throws++; }       // direction and A together: the harder throw
                holdMan = hp; holdWait = 8; Status = "field: " + (p.Tag ? "tag " : p.Carry ? "run " : "throw ") + p.Base + (p.Double ? " double play" : ""); if (Log != null) Log(Status + " margin " + (int)p.Margin); return;
            }
            // nothing to win: a ball held in the outfield goes to the base ahead of the lead runner
            Runner first = null; foreach (Runner r in rs) if (r.To > 0 && r.Dir > 0 && (first == null || r.To > first.To)) first = r; double near = 999; for (int b = 1; b <= 4; b++) near = Math.Min(near, ToBase(hy, hx, b));
            if (hy > 0xE8 && near > 50) { int b = first == null ? 2 : first.To < 4 ? first.To + 1 : 4; if (at != b && Covered(b, 40, holder)) { int d = BaseKey[b]; Send(0, 0, d | BA, d | BA, d, d); holdMan = hp; holdWait = 8; return; } }
            holdMan = hp; holdWait = 4; Status = "field: hold";
        }

        /// <summary>
        /// Every out that can be had, with the frames to spare: time of the runner against time of the ball, thrown or carried. Then what it is worth: the lead runner, a double play, the game's situation, and above all no throw that lets the man on third score.
        /// </summary>
        Play Decide(double hy, double hx, int holder, double arm, int at, List<Runner> rs)
        {
            int outs = Outs, lead = Lead; bool deep = hy > 0xE8, last = Inning >= 9 && side == 0; List<Play> l = new List<Play>();
            // the run that ends the game: the other side bats in the last half inning and is level, or behind by less than the runners on the way
            bool sudden = last && lead <= 0; int worth = sudden ? 90 : lead >= 5 || lead <= -7 ? 28 : 45;
            foreach (Runner r in rs)
            {
                int to; double dist; bool force = false;
                // somebody who left too early on a caught fly is out at the base he started from, wherever he has got to
                if (r.Tag != 0) { to = r.T - 1; if (to < 1 || r.To == 0 && r.On == to) continue; dist = r.To > 0 && r.From == to ? r.DFrom : Leg + (r.To > 0 ? r.DFrom : 0); force = true; } else if (r.To == 0 || r.OnBag && r.Dir == 0) continue; else if (r.Dir > 0 || Forced(rs, r.To)) { to = r.To; dist = r.DTo; force = Forced(rs, r.To); } else if (r.Dir < 0 || r.DTo >= r.DFrom) { to = r.From; dist = r.DFrom; } else { to = r.To; dist = r.DTo; }
                double way = ToBase(hy, hx, to), carry = at == to ? 0 : way / HolderPace, thrown = at == to ? 0 : 10 + way / arm + (to == 2 && hy < 0x80 && Math.Abs(hx - 0x180) < 0x10 ? 20 : 0);        // from home to second the pitcher stands in the way and has to throw again
                bool run = !(thrown < carry && Covered(to, thrown, holder)); double t = run ? carry : thrown, margin = dist / r.V - (force ? 0 : 10 / r.V) - t;
                if (at != to && margin > (deep ? 15 : (holder == 5 || holder == 6 && Rd(0xB5) == 0) && Rd(0xB9) == 0 ? -12 : 3)) { Play p = new Play(); p.Base = to; p.Carry = run; p.Margin = margin; p.Value = to == 4 && outs < 2 ? worth : force ? 20 : 15; p.On = r; p.Time = t; l.Add(p); }
                // Between two bases, and the ball is on one of them: go at a man who comes or stands; after one who runs away only if he is caught before the base.
                if ((at == r.From || at == r.To) && r.Tag == 0 && !(r.To == at && Forced(rs, at)))
                {
                    bool behind = at == r.From; double gap = behind ? r.DFrom : r.DTo, rest = behind ? r.DTo : r.DFrom; int away = behind ? r.Dir : -r.Dir; if (gap <= 0) continue; Play p = new Play(); p.Base = behind ? r.To : r.From; p.Carry = p.Tag = true; p.On = r;
                    if (away > 0) { p.Time = gap / Math.Max(.05, HolderPace - r.V); if (p.Time * r.V >= rest - 8) continue; p.Margin = rest / r.V - p.Time; p.Value = 18; } else { p.Time = gap / (HolderPace + (away < 0 ? r.V : 0)); p.Margin = 40; p.Value = 26; }
                    l.Add(p);
                }
            }
            int going = 0, head = 0; foreach (Runner r in rs) if (r.To > 0 && r.Dir > 0) { going++; head = Math.Max(head, r.To); }
            foreach (Play p in l)
            {
                p.Value += Math.Min(Math.Max(p.Margin, 0), 60) / 10; if (head > 0 && p.On.To == head) p.Value += going >= 2 ? 8 : 2;
                if (p.Base != 1 && outs < 2) foreach (Runner r in rs) if (r.T == 1 && r.To == 1) { double t = p.Time + 10 + Between(p.Base, 1) / Relay; if (t < r.DTo / r.V - 3 && Covered(1, t, holder)) { p.Value += 30; p.Double = true; } }
                if (p.Margin < 10) p.Value -= 8; if (outs == 2) p.Value += Math.Min(p.Margin, 40) * .5; if (!p.Carry && (throws >= 3 && p.Margin < 15 || throws >= 6 && p.Base != 4)) p.Value = -100;       // no endless throwing
            }
            foreach (Runner r in rs)
            {   // who could score meanwhile? (the first-and-third trick)
                double d = r.To == 4 ? r.DTo : r.On == 3 || r.To == 3 && r.Dir < 0 ? Leg : -1; if (d < 0) continue;
                foreach (Play p in l) if (p.Base != 4 && p.On != r) { double back = p.Time + 10 + Between(p.Base, 4) / Relay; if (d / r.V < back && !(outs == 1 && p.Double) && !(outs == 2 && (p.Base == 1 || Forced(rs, p.Base)))) p.Value -= sudden ? 200 : lead >= 5 ? 12 : 40; }
            }
            Play best = null; foreach (Play p in l) if (p.Value > 0 && (best == null || p.Value > best.Value)) best = p; return best;
        }
    }
}

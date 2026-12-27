using System;
using System.Collections.Generic;

namespace RbiSeason.Game
{
    /// <summary>The computer manager's men on the bases, and the pictures of the field that running and fielding share: runners, fielders, the way of the ball.</summary>
    public sealed partial class Brain
    {
        // ------------------------------------------------------------------ the field

        // Everything on the field moves evenly in the measure (2 * Y, X). Bases as the cartridge's throws aim at them: first, second, third, home.
        static readonly int[] BaseY = { 0, 0x9E, 0xD6, 0x9E, 0x66 }, BaseX = { 0, 0x1F0, 0x180, 0x110, 0x180 }, BaseKey = { 0, BR, BU, BL, BD };
        const double Leg = 0x70 * 1.41421;                                  // from base to base
        const double FielderPace = .52, HolderPace = .93, Relay = 2.375;    // a fielder after the ball; one who carries it; a throw with a freshly pressed direction
        static double ToBase(double y, double x, int b) { return Dist(y, x, BaseY[b], BaseX[b]); }
        static double Between(int a, int b) { return Dist(BaseY[a], BaseX[a], BaseY[b], BaseX[b]); }
        double PosY(int o) { return W16(o + 2) + Rd(o + 6) / 256.0; }
        double PosX(int o) { return W16(o + 4) + Rd(o + 7) / 256.0; }

        enum Act { Stay, Go, Back }
        /// <summary>A batter or runner. To, From: the bases he is between (From 4: the plate), 0 when he stands on one (On). Dir: 1 on, -1 back, 0 stands.</summary>
        sealed class Runner
        {
            public int T, To, From, On, Dir, Tag, Ret; public bool OnBag; public double Y, X, V, Prog, DTo, DFrom;
            public Act Do; public int K, Floor, Dest; public double Pos; public bool Probe, Home;
            public bool Moving { get { return To > 0 && !(OnBag && Dir <= 0); } }
        }
        List<Runner> Runners()
        {
            List<Runner> l = new List<Runner>(); for (int t = 1; t <= 4; t++)
            {
                int p = Ptr(t), st = Rd(p + 1); if (st >= 0x11) continue; Runner r = new Runner(); r.T = t; r.Y = PosY(p); r.X = PosX(p); r.Ret = Rd(p + 10); r.Tag = Rd(p + 12); int v = Rd(p + 9); r.V = v > 0x20 && v < 0xF0 ? v * 1.41421 / 256 : .7;
                int seg = st <= 2 ? 1 : st == 5 || st == 6 ? 2 : st == 9 || st == 10 ? 3 : st == 13 || st == 14 ? 4 : 0;
                if (seg == 0) { r.On = st <= 4 ? 1 : st <= 8 ? 2 : st <= 12 ? 3 : 4; r.OnBag = true; }
                else
                {
                    int x0 = BaseX[seg == 1 ? 4 : seg - 1]; r.Prog = Math.Min(1, Math.Abs(r.X - x0) / 0x70); r.To = seg; r.From = seg == 1 ? 4 : seg - 1; r.DTo = (1 - r.Prog) * Leg; r.DFrom = r.Prog * Leg;
                    r.Dir = t == 1 && seg == 1 || r.Ret == 0 ? 1 : r.Ret < 0x80 ? -1 : 0; r.OnBag = r.DFrom < 6;
                }
                l.Add(r);
            }
            return l;
        }
        /// <summary>The cartridge's rule: a runner on his way to a base is forced if there are as many runners behind him as bases.</summary>
        static bool Forced(List<Runner> rs, int b) { if (b == 1) return true; int n = 0; foreach (Runner r in rs) if (r.To > 0 ? r.To < b : r.On < b) n++; return n >= b - 1; }

        struct Man { public int T, P, St, Arm; public double Y, X; }
        readonly Man[] men = new Man[9];
        void Men() { for (int i = 0; i < 9; i++) { int p = Ptr(5 + i); men[i].T = 5 + i; men[i].P = p; men[i].St = Rd(p + 1); men[i].Arm = Rd(p + 10); men[i].Y = PosY(p); men[i].X = PosX(p); } }

        // ------------------------------------------------------------------ the way of the ball

        const int Far = 400; readonly double[] py = new double[Far], px = new double[Far], ph = new double[Far];
        int pn, land, pathAt = -1; bool gone, lastSeen; double lastY, lastX;       // land: number of the step on which it comes down, 0 not yet; gone: over the wall

        readonly BallPath ball = new BallPath();
        /// <summary>Where a ball that nobody holds will be, step by step, until 90 frames after it comes down.</summary>
        void Path()
        {
            if (pathAt == frame) return; pathAt = frame; ball.Read(m); lastSeen = true; lastY = ball.Row; lastX = ball.Column; land = ball.Bounced ? 1 : 0; gone = false; pn = 0;
            for (int i = 1; i <= Far; i++)
            {
                ball.Step(); py[i - 1] = ball.Row; px[i - 1] = ball.Column; ph[i - 1] = ball.Height; pn = i; if (land == 0 && ball.Bounced) land = i; if (ball.State == 6) { gone = !ball.Foul; if (land == 0) land = i; break; } if (land > 0 && i >= land + 90) break;
            }
        }

        /// <summary>
        /// The first step on which this fielder can have the ball: in the air before it comes down, or low enough later. He catches what is 1-12 above his Y, from 5 to his left to 6 to his right, and lower than 12. 0: never.
        /// ty, tx: where he has to stand; slack: frames' worth of way to spare. grace: so much too late is still tried.
        /// </summary>
        int Catch(Man f, bool air, double grace, out double ty, out double tx, out double way, out double slack)
        {
            int last = air ? land : pn; for (int i = 1; i <= last; i++)
            {
                if (ph[i - 1] >= 11.5) continue; if (!Stand(py[i - 1], px[i - 1], f, out ty, out tx)) continue; way = Dist(f.Y, f.X, ty, tx); slack = FielderPace * (i - 1) - way; if (slack >= -grace) return i;
            }
            ty = tx = way = slack = 0; return 0;
        }
        /// <summary>The place nearest to a fielder from which he reaches a ball, on this side of the walls.</summary>
        bool Stand(double y, double x, Man f, out double ty, out double tx)
        {
            tx = Math.Max(x - 5, Math.Min(x + 4, f.X)); ty = Math.Max(y - 11, Math.Min(y - 2, f.Y)); int back, front; for (int k = 0; k < 6; k++)
            {
                BallPath.Limits(prg, m.Park as Grounds, (int)tx, out back, out front); double lo = Math.Max(y - 11, front), hi = Math.Min(y - 1.3, back); if (lo <= hi) { ty = Math.Max(lo, Math.Min(hi, ty)); return true; } tx += x < 0x180 ? 2 : -2; if (tx > x + 4 || tx < x - 5) return false;
            }
            return false;
        }
        /// <summary>Will a ball in the air be caught by somebody?</summary>
        bool Caught() { Path(); if (land <= 1 || gone) return false; Men(); double a, b, c, d; foreach (Man f in men) if (Catch(f, true, 0, out a, out b, out c, out d) > 0) return true; return false; }

        /// <summary>The earliest frame on which the defence can have the ball at a base.</summary>
        double Defence(int b)
        {
            int o = Ptr(0), bst = Rd(o + 1); double react = Delay(); if (gone) return 999;
            if (Rd(0x149) != 0 && (bst == 8 || bst == 9)) { if (Rd(0x184) == b) return 0; int hp = W16(0x62); double d = ToBase(PosY(hp), PosX(hp), b); return react + Math.Min(d / HolderPace, 10 + d / ((Rd(hp + 10) * 16 + 128) / 256.0)); }
            if (bst == 0x0B || bst == 0x0D)
            {   // in the air between two fielders, or about to be thrown; DC: the base it goes to
                int to = Rd(0xDC); if (to < 1 || to > 4) to = 2; double y = PosY(o), x = PosX(o), v = 2; if (bst == 0x0B && lastSeen) v = Math.Max(.5, Math.Min(4, Dist(lastY, lastX, y, x)));
                double t = ToBase(y, x, to) / v + (bst == 0x0D ? 7 : 0); return to == b ? t : t + react + 10 + Between(to, b) / 1.9;
            }
            Path(); double best = 999; for (int k = 0; k < 9; k++) for (int i = 1; i <= pn; i += 3) if (ph[i - 1] < 10 && Dist(men[k].Y, men[k].X, py[i - 1], px[i - 1]) <= .55 * i) { best = Math.Min(best, i + react + 19 + ToBase(py[i - 1], px[i - 1], b) / 1.9); break; }
            return best < 999 ? best : pn + react + 19 + ToBase(py[pn - 1], px[pn - 1], b) / 1.9;
        }

        // ------------------------------------------------------------------ running

        // B and the direction of the next base: go. A freshly pressed and the direction of the last one: back. The orders hold until the next one.
        int[] runSeq; int runAt, runWait, turn; bool running; readonly int[] jitter = new int[5]; readonly bool[] probed = new bool[5]; readonly double[] reach = new double[5];

        double Def(int b) { if (reach[b] < 0) reach[b] = Defence(b); return reach[b]; }
        void Seen() { int o = Ptr(0); lastSeen = true; lastY = PosY(o); lastX = PosX(o); }

        /// <summary>Further frames a runner wants to have in hand, by the state of the game: careful when far behind or when the out would be a silly one, bold when one run decides.</summary>
        int Care(int to)
        {
            int c = 0, lead = Lead, o = Outs, inn = Inning; if (lead <= -4) c += 6; if (to == 3 && o != 1) c += 3; if (to == 4 && o == 2) c -= 3; if (to == 4 && o == 0) c += 3; if (to == 4 && inn >= 8 && (lead == 0 || lead == -1)) c -= 2; return c;
        }

        public static bool OnTheFly = true;
        /// <summary>
        /// Runs that cost nothing while a fly is still in the air: with two outs everybody's, for a catch ends the inning anyway, and always the batter's, who is out if it is caught. The good players of the tournaments do not wait at first base; when the ball drops they are at second.
        /// </summary>
        static bool Free(Runner r, List<Runner> all, bool inAir, int outs)
        {
            if (!OnTheFly || !inAir || r.Tag != 0) return false; if (outs == 2) return true; int next = r.To > 0 ? r.To : r.On + 1; if (r.T != 1 || next > 2) return false; foreach (Runner q in all) if (q.T != 1 && (q.To > 0 ? q.To < 4 : q.On < 3)) return false; return true;
        }

        void Run()
        {
            int bst = Rd(Ptr(0) + 1); if (runSeq != null) { press |= runSeq[runAt++]; if (runAt >= runSeq.Length) runSeq = null; Seen(); return; }
            if (lift && bst < 3) press |= BD; if (bst == 0) { Status = "run: wait"; return; }                                                   // the play is not set up yet
            if (!running) { running = true; runWait = VRand(4); lastSeen = false; for (int i = 0; i < 5; i++) { jitter[i] = VRand(2 * Jitter[Skill] + 1) - Jitter[Skill]; probed[i] = false; } }
            if (runWait > 0) { runWait--; return; }
            Men(); List<Runner> rs = Runners(), all = rs; int outs = Outs; for (int i = 0; i < 5; i++) reach[i] = -1; if (Rd(0x149) == 0 && bst < 6) Path(); else gone = false;
            bool inAir = bst == 3 && Rd(0x17C) == 0 && Rd(0x149) == 0 && Rd(Ptr(0) + 9) > 2 && Rd(0x17B) == 0, caught = inAir && outs < 2 && Caught();
            // 1) what each of them would like to do
            foreach (Runner r in rs)
            {
                if (r.Moving)
                {
                    r.K = r.From; r.Pos = r.To - 1 + r.Prog; double tR = r.DTo / r.V, tB = r.DFrom / r.V; bool batter = r.T == 1 && r.To == 1;
                    if (r.Tag != 0) r.Do = Act.Back; else if (Free(r, all, inAir, outs)) r.Do = Act.Go; else if (stealBase > 0 && r.To == stealBase && r.T == stealBase) r.Do = Act.Go; /* a thief does not turn round */ else if (batter || gone) r.Do = Act.Go; else if (Forced(rs, r.To) && !caught) r.Do = Act.Go; else if (caught) r.Do = Act.Back; else if (inAir && outs == 2) r.Do = Act.Go;
                    else if (tR + 6 + Care(r.To) + jitter[r.T] < Def(r.To)) r.Do = Act.Go; else if (tB + 4 + jitter[r.T] < Def(r.From)) r.Do = Act.Back; else r.Do = Def(r.To) - tR > Def(r.From) - tB ? Act.Go : Act.Back;
                    r.Floor = batter ? 1 : r.From;
                }
                else
                {
                    int k = r.On > 0 ? r.On : r.From; r.K = r.Floor = k; r.Pos = k; r.Do = Act.Stay;
                    if (gone && k < 4 || k < 4 && Free(r, all, inAir, outs)) r.Do = Act.Go;
                    else if (caught && r.T >= 2 && k > r.T - 1 && k < 4) { r.Do = Act.Back; r.Home = true; }                         // he has run too far on a fly: back to the base he came from
                    else if (k < 4 && r.Tag == 0 && !inAir)
                    {
                        double tR = ToBase(r.Y, r.X, k + 1) / r.V, d = Def(k + 1);
                        if (tR + (k == 3 ? 4 : 10) + Care(k + 1) + jitter[r.T] < d) r.Do = Act.Go; else if (tR - 20 < d && Def(k) > 45 && !probed[r.T]) { r.Do = Act.Go; r.Probe = true; }      // a few steps to see what they do; looked at again every frame
                    }
                }
                r.Dest = r.Do == Act.Go ? r.To > 0 ? r.To : (r.On > 0 ? r.On : r.From) + 1 : r.Do == Act.Back ? r.Home ? r.K - 1 : r.From : r.K;
            }
            // 2) never two on one base, the lead runner first. On a fly that will be caught the batter is out and pushes nobody.
            if (caught) rs = rs.FindAll(delegate(Runner r) { return r.T != 1; }); rs = new List<Runner>(rs); rs.Sort(delegate(Runner a, Runner b) { return a.Pos != b.Pos ? b.Pos.CompareTo(a.Pos) : b.T.CompareTo(a.T); });
            for (int i = rs.Count - 1; i > 0; i--) { Runner l = rs[i - 1], t = rs[i]; if (l.Dest < 4 && l.Dest <= t.Floor) { l.Do = Act.Go; l.Dest = l.To > 0 ? l.To : l.K + 1; } }
            for (int i = 1; i < rs.Count; i++) { Runner l = rs[i - 1], t = rs[i]; if (l.Dest < 4 && t.Dest >= l.Dest) { if (t.Moving) { t.Do = Act.Back; t.Dest = t.From; } else { t.Do = Act.Stay; t.Dest = t.K; } } }
            // 3) the buttons
            int back = 0, go = 0, n = 0; int[] g = new int[4]; foreach (Runner r in all)
            {
                if (r.Do == Act.Back && r.Home) back |= BaseKey[r.K - 1]; else if (r.Do == Act.Back && r.Moving && r.Dir >= 0 && !(r.T == 1 && r.To == 1)) back |= BaseKey[r.From];
                else if (r.Do == Act.Go && (!r.Moving || r.Dir != 1) && r.Dest <= 4) { g[n++] = BaseKey[r.Dest]; go |= BaseKey[r.Dest]; if (r.Probe) probed[r.T] = true; }
            }
            Seen(); if (back != 0) { runSeq = new int[] { back | BA, back | BA, back }; runAt = 0; press |= back; Status = "run: back " + back; }
            else if (n > 0) { if ((go & (BU | BD)) == (BU | BD) || (go & (BL | BR)) == (BL | BR)) go = g[++turn / 4 % n]; press |= BB | go; Status = "run: go " + go; } else Status = "run: hold";      // opposite directions take turns
        }

        // ------------------------------------------------------------------ pinch hitters and steals

        int asked = -1;
        /// <summary>A hitter's worth, about 150 for an ordinary one: average, homers, power and the size of his sweet spot. at: address of his record, or -1 for the card of a slot.</summary>
        double Worth(int at, int slot) { Func<int, int> g = delegate(int i) { return at >= 0 ? Rd(at + i) : Card(off, slot, i); }; return g(8) + 1.2 * g(9) + ((g(11) | g(12) << 8) - 780) * .25 - 1.5 * g(10) + 30; }

        /// <summary>For a pitcher who would not get through another inning, as long as the bullpen can cover the rest; and late in a game that is not lost yet, for a weak hitter.</summary>
        void PinchHit()
        {
            int order = Rd(0x120 + side), key = Inning * 16 + Outs * 4 + order * 4096; if (asked == key || !MayAsk) return; asked = key; if (Rd(0x11C) + Rd(0x11D) != 0 || Inning < 1) return;
            int sum, n = Fresh(off, out sum), inn = Inning, bench = 0, best = -1; if (order == 9 && n == 0) return;       // the cartridge refuses it then
            for (int i = 8; i < 12; i++) if (Rd(0x640 + off + i) == 0) { bench++; if (best < 0 || Worth(-1, i) > Worth(-1, best)) best = i; } if (best < 0) return; double gain = Worth(-1, best) - Worth(0x620 + off, 0); int lead = Lead;
            if (order == 9 && !set.DH)
            {
                double use = Drain(); if (use <= 0) use = 18; int arm = Rd(0x60D + off), left = 9 - inn + (side == 1 ? 0 : 1); if (Rd(0x600 + off) >> 4 != 0 || gain < 10) return;
                bool spent = arm < use && (inn >= 9 || sum >= use * left || n >= 2 && arm <= use * .25), chance = inn >= 7 && lead <= 0 && lead >= -5 && (n >= 2 || inn >= 9); if (!spent && !chance) return;
            }
            else
            {
                bool men = Rd(0xB3) + Rd(0xB4) + Rd(0xB5) != 0; if (Skill == 0 || inn < 7 || lead > 0 || lead < -4 || inn < 9 && !men || gain < (inn >= 9 ? 35 : 50) || !set.DH && bench < 2 && inn < 9) return;
            }
            pinchSlot = best; pinch = true; AskTime(); Status = "bat: pinch hitter"; if (Log != null) Log(Status + " gain " + (int)gain);
        }

        int tapKeys, taps, stealBase; bool looked;
        // Frames from the catcher's catch until the ball is at the base, if he throws at once; measured. On the way to second the pitcher cuts it off and has to throw again.
        const int ToSecond = 132, ToThird = 89;
        /// <summary>
        /// Off with the pitch. While a pitch is under way the cartridge shows the same speed for every runner; his own stands in B6-B8. How often he goes is his real habit of 1986/87, how sure he has to be depends on the throws seen so far.
        /// </summary>
        int Steal(int st)
        {
            if (st != 8) { taps = 0; looked = false; return 0; } if (taps > 0) { taps--; return tapKeys; } if (looked) return 0; looked = true; int lead = Lead; if (lead >= 7 || lead <= -5 || Inning >= 8 && lead <= -3) return 0;
            int from = Rd(0xB3) != 0 && Rd(0xB4) == 0 ? 1 : Rd(0xB4) != 0 && Rd(0xB5) == 0 ? 2 : 0; if (from == 0 || from == 2 && Outs == 2) return 0; double s = Rd(0xB5 + from); if (s < 0x60 || s > 0xC0) return 0;
            int who = Host != null ? Host.BaseWho[from - 1] : -1; double habit = who >= 0 ? set.Lg.Players[who].Steal * .77 : Math.Max(0, (s - 130) / 40);
            double man = (112 - 3 * s / 16 - 12) * 256 / s, wait = 9; if (snaps.Count > 0) { wait = 0; foreach (int f in snaps) wait += f; wait = (wait + 9) / (snaps.Count + 1); }
            double spare = (from == 1 ? ToSecond + 1.6 * wait : ToThird + wait) - man - 6 * Math.Max(0, stealFail - stealOk);
            // a defence that is asleep is robbed by everybody, a quick one only by those who are faster than the throw
            if (spare > 20) habit = Math.Max(habit, .3); double go = 1 - Math.Pow(1 - Math.Min(.95, habit), .75); go *= Math.Max(0, Math.Min(1.4, (spare + 9) / 14)); if (Rand(1000) >= go * 1000) return 0;
            tapKeys = BB | BaseKey[from + 1]; taps = 3; stealBase = from + 1; Status = "bat: steal " + stealBase; if (Log != null) Log(Status + " speed " + s + " spare " + (int)spare); return tapKeys;
        }
        // B9: the bat met the ball, then the try says nothing. If the base he left is taken, he went back or somebody walked.
        void StealResult(int st)
        {
            if (stealBase > 0 && st == 0x0A && Rd(0xB9) != 0) stealBase = 0; if (stealBase == 0 || st != 7) return; bool there = Rd(0xB3 + stealBase - 1) != 0, back = Rd(0xB3 + stealBase - 2) != 0;
            if (there) stealOk++; else if (!back) stealFail++; if (Log != null) Log("steal " + (there ? "SAFE" : back ? "foul" : "OUT")); stealBase = 0;
        }
    }
}

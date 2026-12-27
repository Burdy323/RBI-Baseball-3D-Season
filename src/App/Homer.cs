using System;

namespace RbiSeason.App
{
    /// <summary>
    /// A home run over Fenway's green wall goes on after the cartridge has let go of the ball: it hangs in the net and rolls down to the top of the wall, or it comes down in the street behind, on a roof or on a car.
    /// Only the picture knows of it. One step per console frame.
    /// </summary>
    sealed partial class Fx
    {
        const double Falls = .0094, Hops = .019; int own, ownAge, hits, lampCar = -1, lampFor; Vec ownV; double netS, netT, netV, netR;       // Falls: gravity in feet per frame and frame, as the cartridge's; Hops: after the first bounce, so that it comes to rest while the scene lasts. own: 0 the console's ball, 1 flying, 2 in the net, 3 lies still
        /// <summary>The park's own ball stands where it is, not in front of everything.</summary>
        public bool Own { get { return own > 0; } }

        /// <summary>The console's ball is there again, or the scene has ended.</summary>
        void NoHomer() { if (own == 0 && lampCar < 0) return; own = 0; lampCar = -1; FenwayPark.SagDeep = 0; }

        /// <summary>No ball from the console in this frame. True: the park shows its own.</summary>
        bool Homer(bool field, bool seenNow)
        {
            if (!field || !(m.Park is RbiSeason.Game.FenwayGround)) { NoHomer(); return false; } if (own == 0)
            {
                if (!was || !wasField || m.Ram[0x8F] == 0 || pasts < 8 || !FenwayPark.OverStreet(lastBall)) return false;
                double s, t, off; FenwayPark.InNet(lastBall, out s, out t, out off); ownV = (past[0] - past[3]) * (1 / 3.0); ownAge = hits = 0; netR = BallR; own = 1;
                if (FenwayPark.OverMonster(s) && t > 0 && t < FenwayPark.NetLong && off > -4 && off < 6) { own = 2; netS = s; netT = Math.Min(t, FenwayPark.NetLong - 1.5); netV = 0; }
            }
            ownAge++; if (own == 2) InTheNet(); else if (own == 1) Flies(seenNow); else Travel(lastBall, 99, 0, true, false, false); BallOn = true; Lamps(seenNow); return true;
        }

        /// <summary>The mesh gives way and swings back; the ball rolls down in it until it lies over the top of the wall.</summary>
        void InTheNet()
        {
            double n = ownAge, deep = 1.1 * (1 - Math.Exp(-n / 4)) + 2.1 * Math.Exp(-n / 9) * Math.Sin(n * .40); if (n > 16) { netV = Math.Min(.42, netV + .016); netT -= netV; } netS += (n < 40 ? Vec.Dot(ownV, FenwayPark.WallWay) * .5 * Math.Exp(-n / 7) : 0); netR += (1.25 - netR) * .05; double low = netR * 1.35;
            if (netT < low) { netT = low; netV = netV > .12 ? -netV * .3 : 0; if (netV == 0 && Math.Abs(netR - 1.25) < .01) own = 3; } FenwayPark.SagAt = netS; FenwayPark.SagUp = netT; FenwayPark.SagDeep = Math.Max(.02, deep); BallR = netR; Travel(FenwayPark.NetPoint(netS, netT) + FenwayPark.NetFace * netR, 99, 0, true, false, false); ShadowOn = false;
        }

        void Flies(bool seenNow)
        {
            Vec p = lastBall; ownV.Y -= (float)(hits == 0 ? Falls : Hops); BallR = Math.Max(1.05, BallR - .012); int hit = FenwayPark.Strike(ref p, ref ownV, BallR); if (hit > 0)
            {
                hits++; double hard = Math.Min(1, .35 + ownV.Length * .5); Vec at = p - new Vec(0, (float)BallR, 0); if (seenNow && hits < 5 && hit != 3) Puffs(at, hard, 7); else if (seenNow && hit == 3) Puffs(p, hard * .6, 5); if (hit >= 4) { lampCar = hit - 4; lampFor = 0; }
                if (Math.Abs(ownV.Y) < .10) ownV.Y = 0; if (hits > 5) { ownV = ownV * .9; ownV.Y = 0; } if (ownV.Length < .02 || hits > 60) own = 3;
            }
            Travel(p, 99, 0, true, seenNow, false); ShadowOn = true; Shadow = new Vec(p.X, FenwayPark.Floor(p), p.Z); ShadowR = BallR * 1.15;
        }
        /// <summary>Grey street dust.</summary>
        void Puffs(Vec p, double k, int n) { for (int i = 0; i < n; i++) { Vec v = Out(6 * k, R(1, 4) * k); Bit b = Make(p + new Vec(v.X * .08, .3, v.Z * .08), v, R(.7, 1.1) * k, R(2, 3.2) * k, 0xC9C3B6, .55, R(24, 40)); b.Drag = .90f; b.Kind = 1; b.Turn = (float)R(0, 6); b.Spin = (float)R(-.03, .03); b.Floor = false; Put(ref b); } }

        /// <summary>The car that was hit blinks a while.</summary>
        void Lamps(bool seenNow) { if (lampCar < 0) return; if (lampFor++ > 260) { lampCar = -1; return; } if (lampFor % 26 != 1 || !seenNow) return; for (int k = 0; k < 4; k++) { Vec c = FenwayPark.CarLamp(lampCar, k); Flash(c, 3.4, 0xFF9A1E, 1, 16, 0, .35f); Flash(c, 1.3, 0xFFD27A, 1, 15, 0, .2f); } }
    }
}

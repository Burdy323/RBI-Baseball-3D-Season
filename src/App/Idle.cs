using System;

namespace RbiSeason.App
{
    /// <summary>
    /// What men do while they wait: small movements laid over a pose that stands still. All of them are given a weight and are faded in and out by whoever uses them, so that nothing ends in one frame.
    /// Places of hands are written in the space of the chest as it is modelled (Rig: shoulders at x 1.1, y 3.45), so that they stay in front of the belly however he leans.
    /// </summary>
    static class Idle
    {
        static double Ease(double x, double a, double b) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }
        /// <summary>From the modelling space of the chest to the space of this pose.</summary>
        static float[] Chest(Pose p) { float[] h = Mat.Mul(Mat.Move(p.Hip), Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll)); return Mat.Mul(Mat.Mul(h, Mat.Mul(Mat.Move(Rig.ChestAt - Rig.HipAt), Mat.Turn(p.ChestYaw, p.ChestPitch, p.ChestRoll))), Mat.Move(-Rig.ChestAt)); }

        // ------------------------------------------------------------------ the fist knocks into the glove

        const double Up = 22, Beat = 19, Down = 25;
        /// <summary>How many frames it takes to knock so many times.</summary>
        public static double KnockLong(int times) { return Up + times * Beat + Down; }
        static readonly Vec Glove = new Vec(-.60, 3.05, 2.22), Away = new Vec(.84, 3.05, 2.28), In = new Vec(-.10, 3.22, 2.68), Look = new Vec(.66, .34, .67).Unit;       // wrist of the glove; fist before the knock and in the pocket; which way the pocket looks
        /// <summary>He lifts the glove before his chest, pocket up and to the other hand, and knocks the fist into it two or three times. c: frames since he began; w: 0 .. 1, to fade it.</summary>
        public static void Knock(Pose p, double c, int times, double w)
        {
            double end = KnockLong(times), k = Ease(c, 0, Up) * (1 - Ease(c, end - Down, end)) * w; if (k <= 0) return; double hit = 0; for (int i = 0; i < times; i++) { double s = Up - 2 + i * Beat; hit = Math.Max(hit, Ease(c, s, s + 7) * (1 - Ease(c, s + 9, s + Beat))); }
            p.ShrugL = Vec.Mix(p.ShrugL, new Vec(.10, 0, .55), k); p.ShrugR = Vec.Mix(p.ShrugR, new Vec(-.10, 0, .55), k); p.HipPitch += (5 - p.HipPitch) * k; p.Hip.Z += (float)((-.07 - p.Hip.Z) * k); p.ChestPitch += (-1 + hit * 1.2 - p.ChestPitch) * k; p.Hip.Y -= (float)(hit * k * .035); float[] b = Chest(p); Vec round = new Vec(0, 0, k * (1 - k) * 1.0), wide = new Vec(-k * (1 - k) * .9, 0, k * (1 - k) * 1.4);
            Vec l = Mat.Point(b, Glove + new Vec(-.07, -.05, -.02) * hit), r = Mat.Point(b, Vec.Mix(Away, In, hit)); p.HandL = Vec.Mix(p.HandL, l, k) + wide; p.HandR = Vec.Mix(p.HandR, r, k) + round;
            p.ElbowL = Vec.Mix(p.ElbowL, new Vec(-.7, -1, -.1), k); p.ElbowR = Vec.Mix(p.ElbowR, new Vec(1, -.7, -.1), k); p.Arms += (1.14 - p.Arms) * k; p.GloveOpen += (.85 - hit * .2 - p.GloveOpen) * k;
            double turn = Ease(c, Up * .1, Up * .9) * (1 - Ease(c, end - Down * .9, end - Down * .1)) * w; p.Held += (1 - p.Held) * turn; p.Palm = Vec.Mix(p.Palm, Look, turn);
        }
        /// <summary>So many frames lie between two gestures of one man (17 seconds).</summary>
        public const int Every = 1900;

        // ------------------------------------------------------------------ the runner with a lead

        /// <summary>He rocks from one foot to the other, ready to go either way: the hips swing to the side, the free heel comes up, the hands swing. t: frames; w: how much.</summary>
        public static void Rock(Pose p, double t, double w)
        {
            if (w <= 0) return; double u = t * 2 * Math.PI / 90, s = Math.Sin(u), c = Math.Cos(u); p.Hip.X += (float)(s * .18 * w); p.Hip.Y -= (float)((.02 + .10 * c * c) * w); p.HipRoll += s * 1.4 * w; p.ChestRoll -= s * 3.4 * w; p.ChestPitch += c * c * 2 * w; p.HeadPitch -= c * c * 2 * w; p.HeelL += Math.Max(0, s) * 13 * w; p.HeelR += Math.Max(0, -s) * 13 * w;
            Vec side = new Vec(s * .12 * w, -.08 * c * c * w, 0), swing = new Vec(0, 0, c * .13 * w); p.HandL = p.HandL + side + swing; p.HandR = p.HandR + side - swing;
        }
    }
}

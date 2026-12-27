using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Busch Stadium, St. Louis, 1986: artificial turf and very deep alleys; a padded concrete wall in one even curve, the bleachers directly on top of it.</summary>
    public sealed class SLN : Grounds
    {
        public SLN()
        {
            Code = "SLN"; Name = "Busch Stadium"; double[] a = { -45, -40, -35, -29.5, -24, -18, -12, -6, 0, 6, 12, 18, 24, 29.5, 35, 40, 45 }, d = { 330, 343, 360, 374, 386, 397, 406, 412, 414, 412, 406, 397, 386, 374, 360, 343, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 10.5, Behind.Seats, .42); Close();
        }
        // behind the bleachers an open walk runs round on the level of the middle deck; over its rear part, in dead centre over all of it, lies the front of the upper deck
        public override double Floor(double x, double d)
        {
            double walk = Along(x, 126, 52, 150, 42, 162, 40, 198, 37, 234, 36, 258, 33, 510, 33, 534, 36, 570, 37, 606, 40, 618, 42, 642, 52); if (Math.Abs(x - HomeX) < 129) { if (d >= 39.5) return 75 + (d - 39.5) * .95; }
            else { double next = Along(x, 126, 86, 138, 78, 162, 71, 180, 66.5, 198, 64, 216, 60.5, 252, 57, 516, 57, 552, 60.5, 570, 64, 588, 66.5, 606, 71, 630, 78, 642, 86); if (d >= next) return 92 + (d - next) * .7; } return d >= walk ? 43 : Math.Min(43, base.Floor(x, d));
        }
        /// <summary>A value that changes with the direction: pairs of x and value, straight between them.</summary>
        static double Along(double x, params double[] p) { int i = 2; while (i < p.Length - 2 && x > p[i]) i += 2; return p[i - 1] + (p[i + 1] - p[i - 1]) * Math.Max(0, Math.Min(1, (x - p[i - 2]) / (p[i] - p[i - 2]))); }
    }
    sealed class SLNPicture : RoundBowl
    {
        // turf, white, night sky, red, earth, black, blue; yellow, grey for the shaded sides of the arches
        const byte Yellow = X1, Grey = X2;
        public SLNPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x01, 0x28, 0x10 }) { Open(); }
        const double Bay = 26;      // feet from arch to arch, 96 of them round the stadium
        /// <summary>Red shirts on red seats: hardly a white one among them.</summary>
        byte Sea(double s, double t, int x, int y) { byte f = Fan(x, y); return Mod(s + 26, 52) < 1.4 ? N : f == Wh && (x * 5 + y * 3) % 7 > 1 ? R : f; }
        protected override void Scenery()
        {
            Mounds(134, 512, 7, B); Mounds(150, 526, 7, B);
            // red seats directly on top of the wall; the middle deck ends at the alleys, between them lies an open dark gap under the upper deck
            Ribbon(0, 180, -8, 24, 14, 28, Z.Crowd, Sea); Ribbon(24, 180, 24, 36, 31, 37, Z.Crowd, Sea); Front(24, 180, 24, 30, 2, 3, Wh, 3);
            Ribbon(0, 24, 24, 36, 29, 40, Z.Far, (s, t, x, y) => N); Ribbon(0, 24.5, 24, 25, 28, 29, Z.Top, (s, t, x, y) => Wh); Ribbon(0, 24, 25, 25.5, 28, 52, Z.Top, (s, t, x, y) => Mod(s, Bay) < 1.6 ? Wh : Leave);
            Ribbon(0, 180, 36, 58, 42, 53, Z.Crowd, Sea); Front(0, 180, 36, 41, 2, 4, Wh, 4);
            // the crown of the stadium: white concrete arches side by side, the sky in every one of them
            Ribbon(0, 180, 58, 66, 53, 71, Z.Top, (s, t, x, y) => { double u = (Mod(s, Bay) - Bay / 2) / (Bay / 2 - 2); return t < .08 || t > .9 ? Wh : Math.Abs(u) < 1 && t < .08 + .74 * Math.Sqrt(1 - u * u) ? N : Wh; });
            HittersEye(352, 416, 280); BoardFrame(8, 1, K, false); foreach (int x in new int[] { 168, 472 }) { LampBoard(x, 238, x + 128, 264, K, Yellow); Fill(x, 238, x + 128, 239, Wh, Z.Far); Fill(x, 263, x + 128, 264, Wh, Z.Far); }
            foreach (int s in new int[] { -24, 0, 24 }) Figures(s == 0 ? "414" : "386", Col(s), 4, false, Wh, E);
        }
    }
}

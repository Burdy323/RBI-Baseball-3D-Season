using System;
using System.Collections.Generic;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>County Stadium, Milwaukee, 1986: red and dark green seats under a flat roof with lamp racks, low dark blue bleachers with open sky above them, a huge black board on steel legs in right-centre and the light blue loudspeaker tower behind centre field.</summary>
    sealed class MILModel : OpenModel
    {
        const int Teal = 0x24594E, Gold = 0xE2B13C, Navy = 0x34508C, Red = 0xBB2E36, Moss = 0x4A6158, Sky0 = 0x86BDE6, Grey = 0xD9DCDB, Amber = 0xFFC04A, Night = 0x17191B, Hill = 0x5E9147;
        public MILModel(Render r) : base(r) { }

        protected override void Build()
        {
            // a fresh, clear day over flat land
            Weather(Day.Clear); Clouds = .55; HazeThick = .24; SunFrom = new Vec(-.32, .89, -.32); Land = 0x6A9A4C; Mower = Mow.Chequer; MowWide = 24; Track = 0xA5613F;

            // ten feet all round, dark blue-green pads with a yellow-gold line and digits; a red metal fence behind home
            Wall(-60, 60, Gold, Of(Stuff.Pads, Teal)); FoulWall(Gold, Of(Stuff.Pads, Teal)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 43.4, 3, 4.4, "315", Gold); Sign(s * 28.6, 3, 4.4, "362", Gold); Sign(s * 13.4, 3, 4.4, "392", Gold); } Sign(0, 3, 4.4, "402", Gold);
            WallAt(Walls, 153, 207, -.7, 0, 3.7, Red, Of(Stuff.Metal, Red)); Poles(0xF4CB2E, 80, true); Dugouts(Teal, 0xE8E6DC, 0x1B2620); Pens(6, 27, 2, Of(Stuff.Cast, 0x9BA1A2), White);

            // the double-decked stand from pole to pole: red in front, dark grey-green behind; a narrow mezzanine between the decks; flat roof with lamp racks
            int[] both = { Red, Red, Moss, Moss, Moss }; Edge low = FoulSeats(45, new Tier { Rows = 17, Seats = both, People = .46, Shell = -1 });
            Edge mez = Deck(Walls, 45.5, 314.5, low.D - 22, low.Y + 9, new Tier { Rows = 3, Seats = new int[] { Red }, People = .5, Face = 0xE7E5DC, FaceHigh = 4, Shell = -1, Posts = 32, PostRgb = Grey }); Band(Walls, 45.5, 314.5, low.D - 22, low.Y + 9, 4, 0x2B2F33, 0xE7E5DC, null); Edge u = Deck(Walls, 45.5, 314.5, mez.D - 5, mez.Y + 10, new Tier { Rows = 14, Rise = 1.85, Seats = both, People = .42, Face = 0xE7E5DC, FaceHigh = 4, Shell = 0xB4BABA, ShellOf = Stuff.Cast, BackRgb = 0x8E9698 });
            double y = u.Y + 14; Roof(Walls, 45.5, 314.5, u.D - 34, u.D + 4, y, y + 2, 0x7B8184, Grey); Ceiling(Walls, 45.5, 314.5, u.D - 34, u.D + 4, y, y + 2, 0xB4BCBC); LampRow(Walls, 47, 313, u.D - 33, y, 54, 6, 3, 1.5);
            foreach (int s in new int[] { -1, 1 }) Ramps(On(Walls, s * 46.5, u.D + 30, 0) + SideWay(s) * 6, y + 6, s);
            Gable(low, mez, u, y); Doors(Walls, 47, 311, u.D + 1.2, low.Y + 1, 30, 14, 8, 0x2E3438, 0xD9DCDB, Red); Outer(Walls, 46, 314, u.D, u.Y, 3, 26, 17, 6, 0x4A5257, Grey, 20, 40, 60);

            // left and centre: one curve of bleachers behind a dark gap; the middle blocks are dark green and empty
            double top = HighAt(0); Tier blue = new Tier { Rows = 16, Kind = Sit.Benches, Seats = new int[] { Navy }, People = .55, Ground = true, Face = 0x2B3A58, Shell = 0x78838A, ShellOf = Stuff.Metal, Back = 3.4, BackRgb = 0x9AA3A8 }, eye = blue.Copy(); eye.Rows = 11; eye.People = 0; eye.Seats = new int[] { 0x2C5E45 }; eye.Concrete = 0x3B6B53; eye.Face = 0x24493A; eye.BackRgb = 0x2C5E45;
            Edge left = Deck(Walls, -43.5, -8.2, 3.5, top + .8, blue), mid = Deck(Walls, -8, 5.6, 3.5, top + .8, eye); Tier right = blue.Copy(); right.Rows = 15; Deck(Walls, 27.4, 43.5, 3.5, top + .8, right);

            // the great board on its steel legs, home bullpen below it; the loudspeaker tower; slim light poles and the flag
            Great(Beyond(18.6, 44, 60)); Speakers(Beyond(-2.4, mid.D * 1.3 + 13, 0), 112);
            for (int i = 0; i < 3; i++) Tower(Beyond(6.9 + i * 1.75, 52 + i * 2, 0), 112 - i * 3, 2, 3, Mast.Single, 0xEDEFEC); foreach (double a in new double[] { 31, 38 }) Tower(Beyond(a, 70, 0), 112, 4, 3, Mast.Single, 0xEDEFEC); Fly(Beyond(4.4, 58, 0), 84, 18, Flag.Stars); foreach (double a in new double[] { -20, -34 }) Tower(Beyond(a, left.D + 10, 0), 112, 4, 3, Mast.Single, 0xEDEFEC);

            // beyond: a wooded green hill with an old brick building, power lines on the left, car parks beside the stand, a motorway
            Hills(12, 62, 560, 130, a => Ridge(a), Hill); Old(At(33, 690, 62.6)); Wood(); Trees(9, 58, 160, 250, 120, 7.4, Leaf.Round); Trees(-60, 8, 330, 420, 150, 8, Leaf.Round); Wires(); Road(.1, 34, false, 30, 0x85888A, new Vec(-1000, 0, 262), new Vec(-840, 0, 286), new Vec(-680, 0, 311), new Vec(-540, 0, 334), new Vec(-420, 0, 355), new Vec(-310, 0, 376), new Vec(-205, 0, 398), new Vec(-105, 0, 421), new Vec(-5, 0, 446), At(12, 482, 0));
            Func<Vec, bool> all = delegate(Vec p) { return true; }; foreach (int s in new int[] { -1, 1 }) Lot(s < 0 ? -640 : 262, -330, s < 0 ? -262 : 640, 160, .6, 0x7B7E81, -.3, all); Trees(60, 300, 420, 620, 120, 8, Leaf.Round);
            LensBack = 2.5; LensRight = -14; LensHigh = 22; LensAim = -13;
        }

        /// <summary>The board of 1980: dim yellow bulbs, blank light blue panels on top, four legs of steel lattice.</summary>
        void Great(Vec m)
        {
            Vec n = Home(m), x = RightOf(n); Plate(Still, m - n * .3, n, 6, Night, 55, Box(-46, -21.4, 46, 21.4)); for (int i = 0; i < 4; i++) Plate(Still, m - n * .3, n, 5, Sky0, 87, Box(-46 + i * 23.1, 22.4, -46 + i * 23.1 + 22.4, 33.6)); Plate(Still, m - n * .5, n, 4, White, 47, Box(-47, 21.3, 47, 22.5)); Plate(Still, m - n * .5, n, 4, White, 47, Box(-47, 33.5, 47, 34.6)); Live(m, n, 86, Amber);
            Still.Ink(0xC3CACC, 47); foreach (double k in new double[] { -36, -12, 12, 36 }) { Vec f = m - n * 3.6 + x * k; Truss(Still, new Vec(f.X, 0, f.Z) - x * 3, new Vec(f.X, 0, f.Z) + x * 3, 0, m.Y - 21.4, 1, 3, .7, true); }
        }
        /// <summary>A smooth light blue cylinder with dark loudspeakers round its upper part.</summary>
        void Speakers(Vec p, double high) { Still.Ink(Sky0, 103); Vec a = p, b = p + Up * high; Still.Tube(new Vec[] { a, b }, new double[] { 5.4, 5.4 }, 22); Still.Ink(0xEDEFEC, 47); Drum(Still, p, high, high + 1.4, 5.9, 5.9, 22); Vec n = Home(p), x = RightOf(n); Still.Ink(0x252B30, 55); foreach (double y in new double[] { high - 7, high - 19 }) for (int k = -1; k <= 1; k++) { double w = k * .75; Vec d = n * Math.Cos(w) + x * Math.Sin(w), t = new Vec(-d.Z, 0, d.X); Slab(Still, p + d * 6 + Up * y, t * 1.9, Up * 3.4, d * 1.4); } }
        /// <summary>A tall light grey tower with ramps that climb round it, at the end of the grandstand.</summary>
        void Ramps(Vec p, double high, int s)
        {
            Vec n = Home(p), x = RightOf(n); const double w = 15; const double S = 13.5; Still.Ink(0x596266, 47); Slab(Still, p + Up * (high / 2), x * (w - 2.4), Up * (high / 2 - 1), n * (w - 2.4)); Still.Ink(Grey, 47); foreach (int i in new int[] { -1, 1 }) foreach (int j in new int[] { -1, 1 }) Slab(Still, p + x * (i * (w - 1)) + n * (j * (w - 1)) + Up * (high / 2), x * 1.3, Up * (high / 2), n * 1.3);
            Vec[] d = { n, x, -n, -x }; for (int f = -2; f < 9; f++) for (int k = 0; k < 4; k++) { Vec o = d[k], t = d[(k + 1) % 4]; double y0 = S * (f + k * .5), y1 = y0 + S * .5; if (y0 < -7 || y1 > high - 4) continue; Vec a = p + o * w - t * w, b = p + o * w + t * w; Still.Ink(Grey, 103); Still.Quad(a + Up * y0, b + Up * y1, b + Up * (y1 + 4.6), a + Up * (y0 + 4.6), o); Still.Quad(a + Up * (y0 + 4.6), b + Up * (y1 + 4.6), b + Up * (y1 + 4.6) - o * 1.6, a + Up * (y0 + 4.6) - o * 1.6, Up); }
            Still.Ink(0xC7CCCC, 75); Slab(Still, p + Up * high, x * (w + .6), Up * 1.2, n * (w + .6));
        }
        /// <summary>The orange end wall of the grandstand beside the left field pole: a low part at the end of the lower deck and the high one that closes the mezzanine and the upper deck.</summary>
        void Gable(Edge low, Edge mez, Edge u, double y)
        {
            const int Paint = 0xEE8A2C; Vec[] c = Corners(); double h0 = HighAt(c[0].X * .999); Line l = Walls.Part(Turn(-1), -40); Vec o = l.Out[0]; double k = o.Length; o = o.Unit; Vec n = new Vec(o.Z, 0, -o.X), p = new Vec(c[0].X, 0, c[0].Z) + n * .5; Plate(Still, p, n, 1, Paint, 103, Side1(n, o, .4, 0, (low.D + 1.4) * k, 0, (low.D + 1.4) * k, low.Y + 3.4, .4, h0 + 1.6));
            l = Walls.Part(300, 314.5); o = l.Out[l.Out.Count - 1]; k = o.Length; o = o.Unit; n = new Vec(o.Z, 0, -o.X); Vec e = l.P[l.P.Count - 1]; p = new Vec(e.X, 0, e.Z) + n * .8; double f = low.D - 22, g = mez.D - 5; Plate(Still, p, n, 1.4, Paint, 103, Side1(n, o, f * k, h0 + f / 3.3 * 1.35 + 1, (u.D + 1.6) * k, 4, (u.D + 1.6) * k, y - .8, (u.D - 12) * k, y - 2.2, g * k, mez.Y + 11.4, f * k, low.Y + 10.4));
        }
        /// <summary>Corners given as depth and height, turned into those of a plate that looks along n.</summary>
        static double[] Side1(Vec n, Vec o, params double[] dy) { double s = Vec.Dot(RightOf(n), o) > 0 ? 1 : -1; double[] q = new double[dy.Length]; for (int i = 0; i < dy.Length; i += 2) { q[i] = dy[i] * s; q[i + 1] = dy[i + 1]; } return q; }
        /// <summary>An old brick building with a clock tower on the hill.</summary>
        void Old(Vec p) { Vec s = Home(p); Far.Ink(0x9A9184, 44); Slab(Far, p - Up * 6, RightOf(s) * 45, Up * 5.6, s * 16.5); House(p, 88, 30, 26, Front.Brick, 0xA8623F, Top.Flat, 0x6D5A50); House(p + Home(p) * 4, 22, 24, 50, Front.Brick, 0xA8623F, Top.Flat, 0x6D5A50); Vec n = Home(p), q = p + n * 4; Far.Ink(0x3E4347, 47); Far.Tube(new Vec[] { q + Up * 50, q + Up * 68 }, new double[] { 15, .3 }, 4); Plate(Far, q + n * 12.4 + Up * 41, n, .6, 0xF4F2E8, 47, Disc(0, 0, 5, 5, 16)); }
        /// <summary>Trees on the near slope of the hill.</summary>
        void Wood()
        {
            Random q = new Random(5); double[] y = { 0, .30, .62, .88, 1 }, f = { 0, .30, .58, .82, 1 }; int[] c = { 0x3F8A3A, 0x4C9A3F, 0x357A38, 0x2F6E37 }; for (int i = 0; i < 95; i++) { double a = 14 + 42 * q.NextDouble(), t = .04 + .92 * q.NextDouble(); if (Math.Abs(a - 33) < 5.5 && t > .55) continue; int k = 0; while (k < 3 && t > f[k + 1]) k++; double h = y[k] + (y[k + 1] - y[k]) * (t - f[k]) / (f[k + 1] - f[k]); Put(Leaf.Round, At(a, 560 + 130 * t, Slope(a, k, t < f[0] ? 0 : (t - f[k]) / (f[k + 1] - f[k])) - .4), 5 + 2.4 * q.NextDouble(), c[q.Next(4)], q.NextDouble() * 360); }
        }
        /// <summary>Height of the hill as the kit builds it: between the lines k and k + 1 of its slope.</summary>
        static double Slope(double a, int k, double t) { double[] y = { 0, .30, .62, .88, 1 }; double a0 = 12 + Math.Floor((a - 12) / 2) * 2, w = (a - a0) / 2, h = 0; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) { double b = a0 + i * 2; int m = k + j; h += (i == 0 ? 1 - w : w) * (j == 0 ? 1 - t : t) * Ridge(b) * y[m] * (m > 0 && m < 4 ? 1 + .10 * Math.Sin(b * .9 + m) : 1); } return h - 1; }
        static double Ridge(double a) { return 58 * Math.Exp(-Math.Pow(Math.Max(0, Math.Abs(a - 33) - 3) / 9.6, 2)) + 5; }       // flat on top, as wide as the building
        /// <summary>Two steel pylons with cross arms and wires that hang between them.</summary>
        void Wires()
        {
            Vec[] f = { At(-66, 640, 0), At(-43, 560, 0), At(-26, 610, 0), At(-12, 760, 0) }; Vec[][] tip = new Vec[4][]; for (int i = 0; i < 4; i++) { Vec p = f[i], d = (f[Math.Min(3, i + 1)] - f[Math.Max(0, i - 1)]).Unit, x = new Vec(-d.Z, 0, d.X); Far.Ink(0xB9C1C3, 47); Pylon(Far, p, 26, 5, 128, 7, .8); tip[i] = new Vec[4]; int k = 0; foreach (double y in new double[] { 104, 124 }) { Beam(Far, p + Up * y - x * 24, p + Up * y + x * 24, .9, 5); foreach (int s in new int[] { -1, 1 }) tip[i][k++] = p + Up * (y - 3) + x * (s * 22); } }
            Far.Ink(0xC9D0D2, 47); for (int i = 0; i < 3; i++) for (int k = 0; k < 4; k++) { const int N = 8; for (int j = 0; j < N; j++) { double a = j / (double)N, b = (j + 1.0) / N; Beam(Far, Vec.Mix(tip[i][k], tip[i + 1][k], a) - Up * (56 * a * (1 - a)), Vec.Mix(tip[i][k], tip[i + 1][k], b) - Up * (56 * b * (1 - b)), .5, 4); } }
        }
    }
}

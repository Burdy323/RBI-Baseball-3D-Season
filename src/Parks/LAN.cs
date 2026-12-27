using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Dodger Stadium, Los Angeles, 1986: steep decks in bright colours to the poles, then two pavilions with folded roofs, six-cornered boards, palms and the mountains; very low walls in the corners, a blue fence over a track of red brick.</summary>
    public sealed class LAN : Grounds
    {
        public LAN()
        {
            Code = "LAN"; Name = "Dodger Stadium";
            At(-45, 330, 3.83, Behind.Seats, .55); At(-37, 354, 8, Behind.Seats, .35); At(-35, 360, 8, Behind.Seats, .35); At(-25, 370, 8, Behind.Seats, .35); At(-14, 385, 8, Behind.Seats, .35); At(-5, 395, 8, Behind.Open, .35); At(0, 400, 8, Behind.Open, .35);
            At(5, 395, 8, Behind.Seats, .35); At(14, 385, 8, Behind.Seats, .35); At(25, 370, 8, Behind.Seats, .35); At(35, 360, 8, Behind.Seats, .35); At(37, 354, 3.83, Behind.Seats, .55); At(45, 330, 3.83, Behind.Seats, .55); Close();
        }
        /// <summary>In dead centre the ground is flat up to the screens, behind them lies a bank that runs out into the park. The pavilions: rows of benches, the folded roof over the rear half, behind it the land. At the poles the yellow seats and the planted slope (LANModel).</summary>
        public override double Floor(double x, double d)
        {
            double t = Deep(x, d), a = Math.Abs(Math.Atan2((x - HomeX) * FeetX, (Back(x) + d - HomeY) * FeetZ)) * 180 / Math.PI, h; if (Math.Abs(x - HomeX) < 49 + .65 * t) h = t < 9.8 ? .5 : t < 34 ? 19.6 : Math.Max(0, 19.8 - (t - 34) * .479);
            else if (a < 36.2) { h = 8.8 + .409 * Math.Max(0, t - 1.5); h = t > 48 ? 0 : h + (38.5 - h) * Math.Max(0, Math.Min(1, (t - 29) / 4)); }
            else h = t < 37 ? 4.6 + .409 * Math.Max(0, t - 1.5) : Math.Max(0, 11 - Math.Max(0, t - 39.4) * .215);
            return Math.Max(2, h / .6682);
        }
        /// <summary>Depth behind the wall in the units of the model (ParkModel.Round: along a slanting wall they are shorter); at a bend the nearer stretches count too, as the rows of seats run on parallel there.</summary>
        double Deep(double x, double d)
        {
            double far = 0; int s = Stretch(x); for (int i = Math.Max(0, s - 1); i <= Math.Min(Wall.Length - 2, s + 1); i++) { double dx = (Wall[i + 1].X - Wall[i].X) * FeetX, dz = (Wall[i + 1].Y - Wall[i].Y) * FeetZ, n = Math.Sqrt(dx * dx + dz * dz); far = Math.Max(far, ((Back(x) + d - Wall[i].Y) * FeetZ * dx - (x - Wall[i].X) * FeetX * dz) / n / Math.Max(.85, Math.Min(1.3, 1.367 * dx / n))); } return far;
        }
    }
    sealed class LANPicture : ParkKit
    {
        // grass, white, night sky, yellow seats, crushed brick, black, blue; orange and pale turquoise seats, dry hills, grey mountains
        public LANPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x28, 0x16, 0x0F, 0x1C, 0x27, 0x2C, 0x18, 0x00 }) { Open(); }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, R); Pole(park.RightPole, 90, R); }
        static double Peak(double x, double at, double top, double left, double right) { return top + (x < at ? (at - x) * left : (x - at) * right); }
        static int Mountains(int x)
        {
            double r = 262 + 3 * Math.Sin(x / 17.0); foreach (int[] p in Ranges) r = Math.Min(r, Peak(x, p[0], p[1], p[2] / 100.0, p[3] / 100.0)); return (int)r;
        }
        /// <summary>Shadow on the right flank of every peak: a plain wedge from the top.</summary>
        static bool Gully(int x, int y) { foreach (int[] p in Ranges) { if (p.Length < 5) continue; int v = y - p[1] - 2, u = x - p[0]; if (v >= 0 && u * 5 >= v && u * 5 <= v * 4 && v + u * 2 < 46) return true; } return false; }
        static readonly int[][] Ranges = { new int[] { 30, 238, 30, 34, 1 }, new int[] { 104, 226, 38, 30, 1 }, new int[] { 170, 232, 30, 28 }, new int[] { 226, 220, 40, 42 }, new int[] { 280, 208, 44, 36, 1 }, new int[] { 340, 220, 30, 30 }, new int[] { 430, 226, 30, 34 }, new int[] { 490, 206, 40, 46, 1 }, new int[] { 540, 226, 34, 36 }, new int[] { 610, 218, 36, 34 }, new int[] { 676, 232, 30, 30, 1 }, new int[] { 740, 226, 36, 30, 1 } };
        static int Hill(int x) { return 276 + (int)(5 * Math.Sin(x / 31.0) + 3 * Math.Sin(x / 13.0)) + Math.Abs(x - 384) / 12 - Math.Max(0, 12 - Math.Abs(x - 384) / 8); }
        protected override void Backdrop()
        {
            // the mountains, the dry hills round the park, trees at their foot
            for (int x = 0; x < W; x++) { int t = Mountains(x); for (int y = t; y < 420; y++) Behind(x, y, Gully(x, y) ? N : X4); } Hills(0, W, Hill, H, X3, K);
            for (int i = 0; i < Palms.Length; i += 2) Palm(Palms[i], Palms[i + 1]); Trees(0, W, x => 306 + (x - 384) * (x - 384) / 900, H, G, K);
        }
        static readonly int[] Palms = { 258, 222, 272, 212, 287, 220, 479, 220, 495, 212, 509, 222, 40, 330, 56, 306, 72, 322, 90, 296, 104, 318, 118, 302, 648, 302, 662, 316, 676, 294, 694, 322, 712, 304, 730, 328 };
        /// <summary>A tall fan palm: thin trunk, a round tuft, hanging leaves.</summary>
        void Palm(int x, int row)
        {
            for (int y = row + 6; y < 480; y++) { int b = x + (y - row) / 40; Behind(b, y, Wh); Behind(b + 1, y, N); }
            string[] p = { "...##...##...", ".#####.#####.", "##.#######.##", "#..#######..#", "..####.####..", ".##..#.#..##.", ".#...#.#...#.", ".....#.#....." }; for (int v = 0; v < p.Length; v++) for (int u = 0; u < p[v].Length; u++) if (p[v][u] == '#') Dot(x - 6 + u, row + v, G, Z.Far);
        }
        protected override void Scenery()
        {
            int g0 = Col(-7), g1 = Col(7); foreach (int s in new int[] { -1, 1 })
            {
                // tall mast with a bank of lamps right behind each board
                int cx = s < 0 ? Col(-23) : Col(24); for (int y = 200; y < 330; y++) for (int k = -2; k < 2; k++) Behind(cx + k, y, k == -2 || k == 1 ? Wh : N); Lamps(cx - 32, cx + 32, 184, 2);
                Posts(cx - 36, cx + 36, 255, 340, Wh); if (s < 0) Screen(cx - 48, 222, cx + 48, 268); else { Hexagon(cx - 52, cx + 52, 232, 260, 12); for (int i = 0; i < 4; i++) Write(Line9[i], cx - 42, 230 + i * 7, X1, Z.Far); } 
                // a pavilion: red benches in front, grey-blue ones behind, dark under the folded roof, which runs straight although the fence before it bends
                int x0 = s < 0 ? Col(-36) : g1, x1 = s < 0 ? g0 : Col(36), r0 = Foot(x0), r1 = Foot(x1); double fold = (x1 - x0) / Math.Round((x1 - x0) / 16.0);
                for (int x = x0; x < x1; x++) { int line = r0 + (r1 - r0) * (x - x0) / (x1 - x0) - 58, z = (int)Math.Round(Math.Abs((x - x0) % fold - fold / 2) * 16 / fold); for (int y = line - 9 + z; y < line + 9; y++) Dot(x, y, y < line - 6 + z || y == line + 8 ? Wh : E, Z.Top); int low = Foot(x) - park.High(x), split = (line + 15 + low) / 2; for (int y = line + 9; y < low; y++) { byte f = Fan(x, y); Dot(x, y, x == x0 || x == x1 - 1 || (x - x0) % 40 == 20 ? Wh : y < line + 14 || y == split ? N : f != R ? f : y < split ? E : B, Z.Top); } }
                // the decks: yellow, orange, pale turquoise, blue; white fronts
                Ring(s, 37.5, 0, 24, 4, 11, R, Wh, 0, 0); Ring(s, 46, 24, 44, 15, 23, X1, Wh, 4, 4); Ring(s, 48, 44, 72, 27, 39, X2, Wh, 4, 4); Ring(s, 50, 72, 98, 44, 56, E, Wh, 4, 4); Edge(s < 0 ? -180 : 50, s < 0 ? -50 : 180, 98, 58, 5, 2, Wh, 0);
                Flag(384 + s * 88 - (s < 0 ? 2 : 0), 194, Foot(384 + s * 88) - 13, s < 0, 18, 11, s < 0 ? B : E, Wh, s < 0);
            }
            // dark screens behind the pitcher, set back behind the fence
            for (int i = 0; i < 3; i++) for (int x = 342 + i * 28; x < 370 + i * 28; x++) for (int y = 288; y < Foot(x) - park.High(x); y++) Dot(x, y, y == 288 || x == 342 + i * 28 || x == 369 + i * 28 ? X4 : K, Z.Wall);
            Posts(330, 438, 262, 316, Wh); Hexagon(312, 456, 222, 274, 16); BoardFrame(0, 0, K, false); for (int x = 320; x < 448; x++) Dot(x, 224, K, Z.Far); for (int y = 224; y < 272; y++) { Dot(320, y, K, Z.Far); Dot(447, y, K, Z.Far); }
            foreach (int s in new int[] { -1, 1 }) { Dist("360", s * 34, Wh); Dist("370", s * 25, Wh); Dist("385", s * 14, Wh); Dist("395", s * 5, Wh); }
        }
        static readonly string[] Line9 = { "  123 456 789  R H E", "", "V 000 100 20   3 8 0", "H 102 000 1    4 9 1" };
        /// <summary>A board with six corners: upright sides, a point above and below its middle, and a thin light frame.</summary>
        void Hexagon(int x0, int x1, int row0, int row1, int tip) { double half = (x1 - x0) / 2.0; for (int x = x0; x < x1; x++) { int t = (int)Math.Round(tip * (1 - Math.Abs(x + .5 - x0 - half) / half)); for (int y = row0 - t; y < row1 + t; y++) Dot(x, y, y < row0 - t + 2 || y >= row1 + t - 2 || x < x0 + 2 || x >= x1 - 2 ? Wh : K, Z.Far); } }
        /// <summary>The video screen over the left pavilion, a black board with round corners; it shows a ball.</summary>
        void Screen(int x0, int row0, int x1, int row1) { for (int y = row0; y < row1; y++) for (int x = x0; x < x1; x++) { int u = Math.Max(0, Math.Max(x0 + 5 - x, x - x1 + 6)), v = Math.Max(0, Math.Max(row0 + 5 - y, y - row1 + 6)), q = u * u + v * v; if (q < 30) Dot(x, y, q > 14 || x == x0 || x == x1 - 1 || y == row0 || y == row1 - 1 ? Wh : K, Z.Far); } Fill(x0 + 20, row0 + 6, x1 - 20, row1 - 6, E, Z.Far); int cx = (x0 + x1) / 2, cy = (row0 + row1) / 2; for (int y = -13; y < 14; y++) for (int x = -13; x < 14; x++) if (x * x + y * y < 170) Dot(cx + x, cy + y, Math.Abs(Math.Abs(x) - 5 - y * y / 30) < 1 ? B : Wh, Z.Far); }
        /// <summary>A distance painted on the face of the wall in a direction: every digit follows the slope; large, or small where the wall is steep. Never beyond the face; if it does not fit there, the next columns towards centre field are tried.</summary>
        void Dist(string s, double angle, byte ink)
        {
            int at = Col(angle), to = at < 384 ? 1 : -1; for (int step = 0; step < 14; step++) for (int small = 0; small < 2; small++)
                {
                    int w = small == 0 ? 5 : 3, h = small == 0 ? 7 : 5, x0 = at + to * step - s.Length * (w + 1) / 2; int[] row = new int[s.Length]; bool fits = x0 > park.LeftPole + 3 && x0 + s.Length * (w + 1) < park.RightPole - 2; for (int k = 0; k < s.Length && fits; k++) { int lo = 0, hi = H; for (int i = 0; i < w; i++) { int c = x0 + k * (w + 1) + i, f = Foot(c); lo = Math.Max(lo, f - park.High(c) + 2); hi = Math.Min(hi, f); } if (hi - lo < h + small) fits = false; row[k] = lo + (hi - lo - h + 1) / 2; }
                    if (fits) { for (int k = 0; k < s.Length; k++) for (int y = 0; y < h; y++) for (int i = 0; i < w; i++) if ((small == 0 ? Big[s[k] - '0'][y * 5 + i] : Small[s[k] - '0'][y * 3 + i]) == '#') Dot(x0 + k * (w + 1) + i, row[k] + y, ink, Z.Wall); return; }
                }
        }
        /// <summary>One deck on a side of the field, -1 left, 1 right, from its end in the outfield round to behind home: front edge with its shadow, rows of people, the end.</summary>
        void Ring(int s, double from, double d0, double d1, double h0, double h1, byte seats, byte front, int face, int shade) { double a = s < 0 ? -180 : from, b = s < 0 ? -from : 180; Tier(a, b, d0, d1, h0, h1, 44, seats); if (face > 0) Edge(a, b, d0, h0, 2, face, front, shade); EndOf(s * from, d0, d1, h0, h1); }
    }
}

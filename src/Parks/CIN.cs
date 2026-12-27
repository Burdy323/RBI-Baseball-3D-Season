using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Riverfront Stadium, Cincinnati, 1986: a closed bowl on artificial turf; the same low plywood fence in an even curve from pole to pole, the seats right behind it.</summary>
    public sealed class CIN : Grounds
    {
        public CIN()
        {
            Code = "CIN"; Name = "Riverfront Stadium"; double[] a = { -45, -39.5, -34, -28, -22, -16.5, -11, -5.5, 0, 5.5, 11, 16.5, 22, 28, 34, 39.5, 45 }, d = { 330, 342, 354, 365, 375, 387, 396, 402, 404, 402, 396, 387, 375, 365, 354, 342, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 8, Behind.Seats, .35); Close();
        }
        /// <summary>Behind the wall lies an empty recess: there the ball sinks out of sight. In right field it is filled with seats. Behind it the ring of green seats begins, 18 feet over the field.</summary>
        public override double Floor(double x, double d)
        {
            double u = Math.Abs(x - 384), ring = u < 180 ? 14.5 : u < 200 ? 18 : u < 250 ? 18.5 : u < 270 ? 23 : u < 287 ? 33 : 28; if (d < ring) return x < 578 ? Math.Max(1, 13 - 2 * d) : d < (u < 250 ? 14.5 : ring) ? 13 + d * .3 : 2;       // the recess, in right field with its block of seats
            double red = u < 120 ? 44 : u < 150 ? 49 : u < 215 ? 54 + Math.Max(0, u - 170) * .12 : 999, gold = u < 60 ? 39.5 : u < 120 ? 999 : u < 215 ? 45 + Math.Max(0, u - 150) * .13 : u < 233 ? 49 : u < 251 ? 44 : u < 269 ? 49 : 999; if (d >= red) return 84 + (d - red) * 1.05; if (d >= gold) return u < 215 ? 61 : 52 + (d - gold) * .5;       // here it strikes the front of a deck above
            return u < 60 ? 30 + (d - 16) * .4 : 27 + (d - ring) * Math.Min(.55, .55 - (u - 150) * .003);
        }
    }
    sealed class CINPicture : RoundBowl
    {
        // turf, white, night sky, red, earth, black, green-black wall; yellow, green and blue seats, dark red turf of the track
        const byte Yellow = X1, Green = X2, Blue = X3, Rust = X4;
        public CINPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x0B, 0x28, 0x1B, 0x11, 0x06 }) { Open(); }
        protected override int TrackDeep { get { return 6; } }
        protected override byte Track(int x) { return Rust; }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? Yellow : E; }
        protected override void Scenery()
        {
            // beside the field the track is wide, and the pitchers warm up on it
            for (int x = 0; x < W; x++) for (int y = 477; y < H; y++) if (zone[y * W + x] == (byte)Z.Flat && art[y * W + x] == G && y > Foot(x) && Math.Min(x, W - 1 - x) - (y - 400) < 16) Dot(x, y, Rust, Z.Flat); Mounds(137, 510, 7, B); Mounds(155, 528, 7, B);
            // behind the wall a dark empty space, only in right field filled with a few rows; then the green level, a shaded open one with the yellow seats, and the red upper deck in two tiers. Blue: the lowest level, from pole to pole round home
            Bank(45, 180, 0, 14, 5, 12, Blue); { Cloth low = Mixed(Green, Green, 52); Ribbon(23, 45, -5, 13, 8, 14, Z.Crowd, (s, t, x, y) => s < 0 ? Leave : low(s, t, x, y)); }
            Bank(0, 180, 13, 27, 13, 20, Green); Bank(0, 180, 27, 36, 22, 27, Yellow); Bank(0, 180, 36, 50, 31, 38, R); Bank(0, 180, 50, 65, 39, 47, R);
            Front(0, 180, 13, 13, 2, 3, Wh, 3); Front(0, 180, 27, 21, 2, 2, Wh, 0); Front(0, 180, 36, 30, 2, 3, Wh, 5); Front(0, 180, 50, 38, 1, 1, N, 0);
            // the roof: a light ring, on it two rows of lamps all the way round, and flags
            Ribbon(0, 180, 65, 69, 47, 48, Z.Top, (s, t, x, y) => Wh); Ribbon(0, 180, 69, 74, 49, 54, Z.Far, (s, t, x, y) => Mod(s, 4.2) < 2.6 && Mod(t, .5) > .18 ? Wh : K);
            for (int i = -4; i < 5; i++) if (i != 0) { int x, row; Seen(i * 9, 74, 54, out x, out row); Flag(x, row - 13, row + 1, false, 10, 6, R, R, false); } Flag(383, 184, 200, false, 18, 11, R, Wh, true);
            // the long black board under the roof, blank panels at its ends
            BoardFrame(0, 8, K, false); Fill(320, 217, 448, 224, K, Z.Far); foreach (int x in new int[] { 256, 448 }) { LampBoard(x, 216, x + 64, 240, K, Yellow); Fill(x, 239, x + 64, 240, Wh, Z.Far); } Fill(256, 216, 512, 217, Wh, Z.Far); foreach (int x in new int[] { 212, 512 }) { Fill(x, 220, x + 44, 240, Wh, Z.Far); Fill(x + 1, 221, x + 43, 239, E, Z.Far); }
            // here fell hit number 4,192
            for (int y = -7; y <= 7; y++) for (int x = -13; x <= 13; x++) { double e = x * x / 169.0 + y * y / 49.0; if (e <= 1.02 && e > .72) Dot(277 + x, 408 + y, Wh, Z.Flat); } Write("4192", 270, 406, Wh, Z.Flat);
            // the feet and the metres; the real ones stand over each other, for that this wall is too low
            Figures("404 123.13", 384, 3, true, Yellow, E); foreach (int s in new int[] { -1, 1 }) { int x = Col(s * 22); Figures("375", x - s * 10, 3, true, Yellow, E); Figures("114.30", x + s * 10, 3, true, Yellow, E); }
        }
    }

    /// <summary>
    /// The round bowls of the sixties and seventies (Cincinnati, Atlanta, St. Louis, Pittsburgh, Philadelphia): what the kit's Tier and Edge cannot draw goes round their field as a ribbon: arches, rows of lamps, glass, empty benches. All five are symmetrical, so the way is worked out once, from centre field over the right corner to home, and painted on both sides.
    /// </summary>
    abstract class RoundBowl : ParkKit
    {
        // the console has one entry for the ground, and the last of its two places in memory counts: the grass of the artificial turf has to stand in both
        protected RoundBowl(Machine m, FieldMap f, CartGame g, byte[] inks) : base(m, f, g, inks) { m.Cart.Prg[FieldMap.AtPalette + 16] = inks[G]; }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        /// <summary>Trees outside the closed bowl, where the picture shows the ground beside and behind it.</summary>
        protected override void Backdrop() { Trees(0, W, x => 500, H, G, K); }

        readonly System.Collections.Generic.List<double[]> way = new System.Collections.Generic.List<double[]>(); bool[] kept; double turn; protected double away;       // away: how much this piece of the ring lies beyond the field (1) or on our side of it (-1)
        /// <summary>Remembers field and walls, which nothing covers, and walks along the wall: place and direction outwards.</summary>
        void Begin()
        {
            kept = new bool[W * H]; for (int i = 0; i < kept.Length; i++) { Z z = (Z)zone[i]; kept[i] = z == Z.Flat || z == Z.Side || z == Z.Wall || z == Z.Top; }
            System.Collections.Generic.List<double[]> c = new System.Collections.Generic.List<double[]>(); c.Add(new double[] { 384, park.Back(390) }); foreach (Grounds.Corner k in park.Wall) if (k.X > 385) c.Add(new double[] { k.X, k.Y }); double end = c[c.Count - 1][0]; c.Add(new double[] { end + .01, end - 448 }); c.Add(new double[] { 464, 16 }); c.Add(new double[] { 384, 16 });
            // the bowl is round where the wall has a dent beside the pole
            for (int i = 1; i < c.Count - 1; ) { double[] p = c[i - 1], q = c[i], r = c[i + 1]; if ((q[0] - p[0]) * (r[1] - q[1]) - (q[1] - p[1]) * (r[0] - q[0]) > 0) { c.RemoveAt(i); if (i > 1) i--; } else i++; }
            double last = Math.PI / 2; for (int i = 1; i < c.Count; i++)
            {
                double ex = c[i][0] - c[i - 1][0], ey = c[i][1] - c[i - 1][1], l = Math.Sqrt(ex * ex + ey * ey); if (l < 1) continue; double n = Math.Atan2(ex, -ey); while (n > last + Math.PI) n -= 2 * Math.PI; while (n < last - Math.PI) n += 2 * Math.PI;
                for (double b = last; b > n; b -= .004) way.Add(new double[] { c[i - 1][0], c[i - 1][1], Math.Cos(b), Math.Sin(b) }); last = n; if (c[i][0] == end) turn = n; for (double u = 0; u < l; u += .4) way.Add(new double[] { c[i - 1][0] + ex * u / l, c[i - 1][1] + ey * u / l, Math.Cos(n), Math.Sin(n) });
            }
        }
        protected delegate byte Cloth(double s, double t, int x, int row);
        /// <summary>A ribbon round the field between two directions (degrees from centre, both sides alike), from d0 pixels behind the wall and h0 over the ground to d1 and h1. ink is asked with the way along it in feet from centre field (left: negative), 0 .. 1 across it, and the pixel; Leave: nothing there.</summary>
        protected void Ribbon(double a0, double a1, double d0, double d1, double h0, double h1, Z z, Cloth ink)
        {
            if (kept == null) Begin(); double s = 0, lx = 0, ly = 0, D0 = d0, D1 = d1, H0 = h0, H1 = h1; bool first = true; int n = (int)((d1 - d0 + Math.Abs(h1 - h0)) * (d1 - d0 < 2 ? 2.2 : 3)) + 1; foreach (double[] w in way)
            {
                // on our side of the field we look down on the stands from behind: there they are drawn wider and lower, or their height would hide them
                double bend = turn - Math.Atan2(w[3], w[2]); if (bend < -2) bend += 2 * Math.PI; double wide = bend <= 0 ? 1 : bend > 1 ? 1.5 : Math.Min(1.5, 1 / Math.Cos(bend)), low = 1.6 - .6 * wide; d0 = D0 * wide; d1 = D1 * wide; h0 = H0 * low; h1 = H1 * low;
                double a = Math.Atan2((w[0] + w[2] * d0 - Grounds.HomeX) * Grounds.FeetX, (w[1] + w[3] * d0 - Grounds.HomeY) * Grounds.FeetZ) * 180 / Math.PI, qx = (w[0] + w[2] * d0) * Grounds.FeetX, qy = (w[1] + w[3] * d0) * Grounds.FeetZ; if (!first) s += Math.Sqrt((qx - lx) * (qx - lx) + (qy - ly) * (qy - ly)); first = false; lx = qx; ly = qy; if (a < (a0 > 0 ? a0 : -3) || a > a1) continue; away = w[3];
                for (int i = n; i >= 0; i--) { double t = (double)i / n, k = d0 + (d1 - d0) * t; int row = H - (int)Math.Round(w[1] + w[3] * k + h0 + (h1 - h0) * t), x = (int)Math.Round(w[0] + w[2] * k); for (int side = 0; side < 2; side++) { int at = side == 0 ? x : W - x; if (at < 0 || at >= W || row < 0 || row >= H || kept[row * W + at]) continue; byte c = ink(side == 0 ? s : -s, t, at, row); if (c != Leave) Dot(at, row, c, z); } }
            }
        }
        /// <summary>Rows of people whose seats have a colour the console does not know: two of its colours in turns. An aisle every so many feet.</summary>
        protected Cloth Mixed(byte a, byte b, double aisle) { return (s, t, x, y) => { byte f = Fan(x, y); return Mod(s + aisle / 2, aisle) < 1.4 ? N : f == R ? (y & 2) == 0 ? a : b : f; }; }
        /// <summary>Rows of people, as Tier, but perfectly round; on both sides.</summary>
        protected void Bank(double a0, double a1, double d0, double d1, double h0, double h1, byte seats) { Ribbon(a0, a1, d0, d1, h0, h1, Z.Crowd, Mixed(seats, seats, 52)); }
        /// <summary>The front edge of a deck, as Edge: wide pixels of an ink and a white line behind them, its face where it looks at us, and the shadow under it.</summary>
        protected void Front(double a0, double a1, double d, double h, double wide, int face, byte ink, int shade) { Ribbon(a0, a1, d, d + .1, h - face - shade, h, Z.Top, (s, t, x, y) => away < .1 ? Leave : t * (face + shade) < shade ? N : ink); Ribbon(a0, a1, d, d + wide + 1, h, h, Z.Top, (s, t, x, y) => t > wide / (wide + 1) ? Wh : ink); }
        /// <summary>What is left of v after whole steps, never negative.</summary>
        protected static double Mod(double v, double step) { return v - Math.Floor(v / step) * step; }
        /// <summary>A dot that covers neither field nor wall.</summary>
        protected void Lay(int x, int row, byte c, Z z) { if (x >= 0 && x < W && row >= 0 && row < H && !kept[row * W + x]) Dot(x, row, c, z); }
        /// <summary>A number on the wall, its middle at a column and so many pixels over the ground; every figure stands level, and they climb with the wall in even steps. small: 3 x 5 pixels a figure, else 5 x 7. Only on ink 'on', or on everything (Leave).</summary>
        protected void Figures(string s, int x, int up, bool small, byte ink, byte on)
        {
            int w = small ? 3 : 5, h = small ? 5 : 7, wide = -1; foreach (char c in s) wide += c == '.' ? 2 : w + 1; double slope = (park.Back(x - 8) - park.Back(x + 8)) / 16, at = -wide / 2.0; foreach (char c in s)
            {
                int left = x + (int)Math.Round(at), row = Foot(x) - up - h + (int)Math.Round(slope * (at + w / 2.0)); string g = c == ' ' ? "" : c == '.' ? new string('.', (h - 1) * w) + "#" : small ? Small[Letters.IndexOf(c)] : Big[c - '0'];
                for (int i = 0; i < g.Length; i++) if (g[i] == '#' && (on == Leave || art[(row + i / w) * W + left + i % w] == on)) Dot(left + i % w, row + i / w, ink, Z.Wall); at += c == '.' ? 2 : w + 1;
            }
        }
        /// <summary>A bullpen mound of so many pixels to each side of its rubber, on both sides of the field.</summary>
        protected void Mounds(int x, int row, int wide, byte earth) { for (int s = 0; s < 2; s++) for (int v = -3; v <= 3; v++) for (int u = -wide; u <= wide; u++) if (u * u + v * v * 5 <= wide * wide) Dot(s == 0 ? x + u : W - 1 - x - u, row + v, v == 0 && Math.Abs(u) < 2 ? Wh : earth, Z.Flat); }
    }
}

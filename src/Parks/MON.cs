using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Olympic Stadium, Montreal, 1986: still without its cloth roof. A ring of concrete ribs lies over the far, half empty decks, the sky stands in the oval hole, and over centre field leans the tower that is not finished yet.</summary>
    public sealed class MON : Grounds
    {
        public MON()
        {
            Code = "MON"; Name = "Olympic Stadium"; double[] a = { -45, -37, -26, -13, 0, 13, 26, 37, 45 }, d = { 325, 348, 375, 396, 404, 396, 375, 348, 325 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 12, Behind.Pen, .35); Close();
        }
        /// <summary>The ring on which the three decks stand (feet, home plate = origin): its middle before home, half its width, half its depth, how square it is; height of the wall in front of the first row.</summary>
        public const double Mid = 136, Across = 206, Deep = 244, Square = 2.25, Rail = 8;
        /// <summary>Behind the fence lies a wide bare floor; only at the far ring do the seats begin.</summary>
        public override double Floor(double x, double d)
        {
            double u = Math.Abs(x - HomeX) * FeetX / Across, z = (Back(x) + d - HomeY) * FeetZ - Mid; if (u >= .98) return 2; double k = Math.Pow(u, Square), ring = Deep * Math.Pow(1 - k, 1 / Square), gx = Math.Pow(u, Square - 1) / Across, gz = Math.Pow(ring / Deep, Square - 1) / Deep, n = (z - ring) * gz / Math.Sqrt(gx * gx + gz * gz); return n < 0 ? 2 : (Rail + n * 1.35 / 3.3) / .6682;
        }
    }
    sealed class MONPicture : ParkKit
    {
        // turf, white, concrete, yellow seats, red (rubber track, poles), black, blue of the fence and the lowest seats; night sky, orange (middle deck, foul lines on the ring), yellow that does not blink
        public MONPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x10, 0x38, 0x16, 0x0F, 0x01, 0x0C, 0x27, 0x38 }) { m.Cart.Prg[FieldMap.AtPalette + 16] = 0x1A; Open(); }        // the figures' first palette brings the console's backdrop with it: without this the turf would be the green of natural grass
        static int Edge0(int x) { double d = (x - 383.5) / 170; return 222 - (int)(42 * (1 - Math.Exp(-d * d))); }       // the hole in the roof: here begins the sky
        protected override bool Round { get { return true; } }
        protected override int PenWall { get { return 0; } }
        protected override void Poles() { Pole(park.LeftPole, 96, B); Pole(park.RightPole, 96, B); }
        // the wide floor behind the fence: bare concrete, only at two places the turf of a bullpen
        protected override void PenGround(int x, int row0, int row1) { for (int y = row0; y < row1; y++) Dot(x, y, N, Z.Flat); }
        protected override void Backdrop()
        {
            // the ring: its inner beam with the lamps, then ribs that spread from the middle of the stadium, all the way down behind the stands
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                {
                    int e = Edge0(x); if (y < e) { Behind(x, y, X1); continue; } if (y < e + 9) { int u = x % 12, v = y - Edge0(x - u + 6); Behind(x, y, y == e || y == e + 8 ? Wh : u > 1 && u < 10 && v > 1 && v < 7 ? (u > 2 && u < 9 && v > 2 && v < 6 ? Wh : K) : N); continue; }
                    double a = Math.Atan2(x - 383.5, 350 - y) * 22 + 100, f = a - Math.Floor(a); Behind(x, y, f < .16 ? X1 : f < .32 ? Wh : N);
                }
            Tower();
        }
        void Sky(int x, int y, byte ink) { if (x >= 0 && x < W && y >= 0 && y < Edge0(x)) Dot(x, y, ink, Z.Far); }
        /// <summary>The stump of the tower and its cranes; it stands behind the ring and leans over the field.</summary>
        void Tower()
        {
            for (int y = 164; y < 246; y++)
            {
                double t = (246 - y) / 82.0, mid = 462 - 62 * t - 18 * t * t, half = 46 - 20 * t; int a = (int)(mid - half), b = (int)(mid + half); if (y < 172 && (a + y) % 3 == 0) continue;
                for (int x = a; x < b; x++) { double k = (x - a) / (double)(b - a); if (y < 170 && x % 5 > 1) continue; Sky(x, y, k < .12 ? Wh : k > .8 ? X1 : y % 12 == 4 ? Wh : k > .4 && k < .5 && y % 12 > 6 ? X1 : N); }
            }
            Crane(520, 180, -44, 22); Crane(372, 168, 40, -16);
        }
        void Crane(int x0, int row, int jib, int tail) { for (int y = row - 6; y < 250; y++) for (int k = 0; k < 4; k++) if (k == 0 || k == 3 || k == y % 4) Sky(x0 + k, y, Wh); int a = Math.Min(jib, tail), b = Math.Max(jib, tail); for (int i = a; i <= b; i++) { Sky(x0 + 1 + i, row, Wh); if ((i & 3) == 0) Sky(x0 + 1 + i, row - 1, Wh); Sky(x0 + 1 + i, row - 2 - Math.Max(0, 4 - Math.Abs(i) / 8), Wh); } for (int y = row; y < row + 14; y++) Sky(x0 + jib * 3 / 4, y, Wh); Weight(x0 + (tail > 0 ? tail - 4 : tail + 1), row + 1); }
        void Weight(int x, int row) { for (int y = 0; y < 5; y++) for (int i = 0; i < 6; i++) Sky(x + i, row + y, Wh); }
        protected override void Scenery()
        {
            Lines(118, 160); Lines(650, 608);
            // bare floor, then three far decks: blue shells below, orange ones in the narrow middle deck, yellow ones above; people sit only in some of the blocks
            Tier(-180, 180, 0, 18, 1, 2, 0); for (int i = 0; i < art.Length; i++) if (zone[i] == (byte)Z.Crowd) { art[i] = N; zone[i] = (byte)Z.Side; }
            Shells(22, 34, 7, 12, E); Shells(38, 50, 16, 21, X2); Shells(54, 74, 25, 34, X3); int[] full = { -180, -120, -98, -84, -62, -50, -33, -24, 14, 22, 46, 56, 80, 96, 124, 180 }; for (int i = 0; i < full.Length; i += 2) { Tier(full[i], full[i + 1], 22, 33, 7, 12, 0, E); Tier(full[i] + 5, full[i + 1] + 3, 54, 73, 25, 34, 0); }
            Edge(-180, 180, 17, 6, 4, 6, N, 0); Edge(-180, 180, 34, 15, 3, 5, N, 3); Edge(-180, 180, 50, 24, 3, 5, N, 3); Edge(-180, 180, 74, 35, 2, 3, N, 0);
            Gaps(); Pens(); Meter(664, 212); BoardFrame(8, 8, K, false);
            Sign("99", 128, 3, Wh, E); Sign("114", Col(-26) + 2, 6, Wh, E); Sign("123", 384, 7, Wh, E); Sign("114", Col(26) - 2, 6, Wh, E); Sign("99", 641, 3, Wh, E);
        }
        /// <summary>Between the last row of a stand and its rim single pixels stay open; without this the ceiling would show there as specks.</summary>
        void Gaps() { for (int y = 2; y < H - 2; y++) for (int x = 2; x < W - 2; x++) { int q = y * W + x; if (zone[q] == Far && ((zone[q - W] != Far || zone[q - 2 * W] != Far) && (zone[q + W] != Far || zone[q + 2 * W] != Far) || (zone[q - 1] != Far || zone[q - 2] != Far) && (zone[q + 1] != Far || zone[q + 2] != Far))) art[q] = N; } }
        const byte Far = (byte)Z.Far;
        void Shells(int d0, int d1, double h0, double h1, byte ink) { for (int d = d1 - 4; d >= d0; d -= 4) Edge(-180, 180, d, h0 + (h1 - h0) * (d - d0) / (d1 - d0), 3, 4, ink, 0); }
        /// <summary>The bullpens on the floor in both alleys: a strip of turf with two mounds.</summary>
        void Pens() { foreach (int s in new int[] { 0, 1 }) for (int k = 0; k < 60; k++) { int x = s == 0 ? 192 + k : 575 - k, top = Foot(x) - park.High(x); for (int y = top - 9; y < top - 1; y++) Dot(x, y, k > 13 && k < 21 || k > 39 && k < 47 ? B : G, Z.Flat); } }
        /// <summary>The foul line goes on in orange on the underside of the ring.</summary>
        void Lines(int x0, int x1) { for (int y = 360; y > 150; y--) { int x = x0 + (x1 - x0) * (360 - y) / 210; for (int k = -2; k < 3; k++) if (y >= Edge0(x + k)) Behind(x + k, y, X2); } }
        /// <summary>The noise meter: a slim board with a column of lamps, on two cables from the ring.</summary>
        void Meter(int x, int row) { for (int y = Edge0(x + 8) + 8; y < row; y++) { Dot(x + 2, y, K, Z.Far); Dot(x + 13, y, K, Z.Far); } Fill(x, row, x + 16, row + 56, K, Z.Far); for (int i = 0; i < 9; i++) Fill(x + 3, row + 3 + i * 6, x + 13, row + 6 + i * 6, i > 3 ? B : Wh, Z.Far); }
    }
}

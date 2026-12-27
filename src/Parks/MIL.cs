using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>County Stadium, Milwaukee, 1986: an even round wall; low dark blue bleachers under a wide sky, empty green benches in centre, the huge black board on steel legs with the bullpen under it, the light blue tower of the loudspeakers.</summary>
    public sealed class MIL : Grounds
    {
        public MIL()
        {
            Code = "MIL"; Name = "County Stadium";
            At(-45, 315, 10); At(-30, 362, 10); At(-22.5, 382, 10); At(-15, 392, 10); At(0, 402, 10); At(6, 394.7, 10, Behind.Pen, .42); At(15, 392, 10, Behind.Pen, .42); At(22.5, 382, 10, Behind.Pen, .42); At(27, 369, 10); At(30, 362, 10); At(45, 315, 10); Close();
        }
        /// <summary>Behind the bullpen lies a lawn, no seats; behind the last row of the bleachers the ground (MILModel).</summary>
        public override double Floor(double x, double d) { double t = Deep(x, d), u = x - HomeX; return u > 59 + .39 * d && u < 231 + .42 * d || t > (x > 276 && u < 231 ? 40 : 56) ? 2 : (10.7 + .409 * Math.Max(0, t - 3.5)) / .6682; }
        /// <summary>Depth behind the wall in the units of the model (ParkModel.Round: along a slanting wall they are shorter); at a bend the nearer stretches count too, as the rows of seats run on parallel there.</summary>
        double Deep(double x, double d)
        {
            double far = 0; int s = Stretch(x); for (int i = Math.Max(0, s - 1); i <= Math.Min(Wall.Length - 2, s + 1); i++) { double dx = (Wall[i + 1].X - Wall[i].X) * FeetX, dz = (Wall[i + 1].Y - Wall[i].Y) * FeetZ, n = Math.Sqrt(dx * dx + dz * dz); far = Math.Max(far, ((Back(x) + d - Wall[i].Y) * FeetZ * dx - (x - Wall[i].X) * FeetX * dz) / n / Math.Max(.85, Math.Min(1.3, 1.367 * dx / n))); } return far;
        }
    }
    sealed class MILPicture : ParkKit
    {
        // grass, white, night sky, red, earth, black, dark green; golden line, figures, poles and end wall, light blue, grey, dark blue benches
        public MILPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x0B, 0x27, 0x21, 0x00, 0x01 }) { Open(); }
        const int BoardR = 536; int EyeL { get { return Col(-8); } } int GapL { get { return Col(6); } } int GapR { get { return Col(27); } }       // right end of the big board; from left to right the empty green benches, the bullpen under the board
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - Math.Max(2, Math.Abs(Foot(x + 1) - Foot(x))) ? X1 : E; }
        protected override int PenWall { get { return 0; } }

        protected override void Backdrop()
        {
            // parking lots full of cars; wires on high masts on the left, a green hill with an old brick building behind right field
            Hills(0, 310, x => 330 + (207 - x) / 12, 476, G, N); Hills(500, W, x => 298 - (int)(30 * Math.Exp(-(x - 596) * (x - 596) / 3600.0)) + (x > 596 ? (x - 596) / 4 : 0), 476, G, N); Old(572, 248);
            for (int x = 0; x < W; x++) for (int y = 470; y < H; y++) Behind(x, y, y == 470 ? Wh : X3);
            for (int s = 0; s < 2; s++) for (int k = 0; k < 22; k++) for (int c = 0; c < 9; c++) { int x = s == 0 ? 3 + c * 14 : W - 13 - c * 14, y = 476 + k * 11; byte ink = (c * 5 + k * 3) % 4 == 0 ? B : (c + k * 2) % 3 == 0 ? R : (c * 3 + k) % 5 == 0 ? X2 : Wh; if ((c * 7 + k * 5) % 6 != 0) for (int u = 0; u < 10; u++) for (int v = 0; v < 5; v++) Behind(x + u, y + v, v == 1 && u > 1 && u < 8 ? K : ink); }
            Pylon(156, 224); Pylon(84, 248); for (int i = -1; i <= 1; i++) for (int k = 0; k < 90; k++) { double t = k / 72.0; int hang = (int)(24 * t + 40 * t * (1 - t)); if (k < 72) Behind(156 + i * 9 - k, 236 + hang, Wh); Behind(84 + i * 9 - k, 260 + hang, Wh); }
            // the tower of the loudspeakers, smooth and round
            for (int y = 200; y < 330; y++) for (int u = 0; u < 16; u++) { bool horns = y > 203 && y < 210 || y > 213 && y < 220; Behind(264 + u, y, y == 200 ? Wh : horns && u > 0 && u < 15 ? K : u == 3 || u == 4 ? Wh : u > 12 ? X4 : X2); }
            foreach (int x in new int[] { 288, 295, 302 }) { for (int y = 216; y < 300; y++) Behind(x, y, Wh); Fill(x - 2, 213, x + 3, 217, Wh, Z.Far); }
            // the low wall round the ground and small trees in the gap
            int g0 = GapL, g1 = GapR; Trees(g0 - 30, 630, x => Along(x, 54) + Math.Max(0, Math.Max(g0 + 16 - x, (x - 556) * 2)), 420, G, K);
            for (int x = g0; x < g1; x++) { int wall = Along(x, 38); for (int y = wall; y < Foot(x); y++) Dot(x, y, y >= wall + 9 ? G : y == wall || x == g1 - 1 ? Wh : X3, y >= wall + 9 ? Z.Flat : Z.Far); }
        }
        void Old(int x, int row) { Fill(x, row + 16, x + 48, row + 40, B, Z.Far); Fill(x, row + 16, x + 48, row + 18, Wh, Z.Far); for (int i = 0; i < 6; i++) for (int k = 0; k < 2; k++) if (i != 2 && i != 3) Fill(x + 2 + i * 8, row + 21 + k * 8, x + 6 + i * 8, row + 26 + k * 8, K, Z.Far); Fill(x + 16, row, x + 32, row + 40, B, Z.Far); for (int k = 0; k < 8; k++) Fill(x + 16 + k, row - k, x + 32 - k, row - k + 1, K, Z.Far); Fill(x + 21, row + 5, x + 27, row + 11, Wh, Z.Far); Fill(x + 22, row + 20, x + 26, row + 32, K, Z.Far); }
        void Pylon(int x, int row) { for (int k = 0; k < 110; k++) { int w = 1 + k / 14, c = 2 * w * (k % 14) / 13; Behind(x - w, row + k, Wh); Behind(x + w, row + k, Wh); if (k > 27) { Behind(x - w + c, row + k, X3); Behind(x + w - c, row + k, X3); } } foreach (int k in new int[] { 6, 14 }) for (int u = -11; u <= 11; u++) Behind(x + u, row + k, Wh); }

        protected override void Scenery()
        {
            // the towers with the ramps, light grey, and the end wall in orange beside the left pole
            foreach (int t in new int[] { 10, W - 42 }) for (int x = t; x < t + 32; x++) for (int y = 290; y < 420; y++) Behind(x, y, y == 290 || x == t || x == t + 31 ? Wh : (y + (x - t) / 4) % 12 < 5 ? X3 : Wh);
            int xa, ra, xb, rb; Seen(-45.5, 1, 6, out xa, out ra); Seen(-45.5, 68, 37, out xb, out rb); for (int x = xb; x <= xa; x++) { int row = rb + (ra - rb) * (x - xb) / (xa - xb); for (int y = row - 15; y < row + 10; y++) Behind(x, y, X1); }
            // two decks under a flat roof of corrugated metal round to the poles, a line of lamps with the score between them; low bleachers in the outfield, half empty, behind a dark gap
            int g0 = GapL, g1 = GapR, eye = EyeL; for (int x = Left; x < Right; x++) if (x < g0 || x >= g1) for (int y = Along(x, x < 142 || x > 626 ? 60 : 28); y < Foot(x) - park.High(x); y++) Behind(x, y, N);
            Tier(-44, -8.2, 8, 34, 18, 30, 0, X4); Tier(27, 44, 8, 34, 18, 30, 0, X4); Empty(140, eye + 8); Empty(g1 - 8, 628); Edge(-44, -8.2, 34, 30, 2, 1, N, 0); Edge(27, 44, 34, 30, 2, 1, N, 0); EndOf(-8.2, 8, 35, 18, 31); EndOf(27, 8, 35, 18, 31); EndOf(-44, 8, 35, 18, 31); EndOf(44, 8, 35, 18, 31);
            // the blocks behind the pitcher: dark green, nobody sits there
            for (int x = eye - 6; x < g0; x++) for (int y = Along(x, 42); y < Along(x, 24); y++) { int up = Foot(x) - y; if (x >= eye || zone[y * W + x] == (byte)Z.Far) Dot(x, y, up == 42 || x == g0 - 1 ? Wh : up % 4 == 1 ? N : E, Z.Wall); }
            foreach (int s in new int[] { -1, 1 })
            {
                double a = s < 0 ? -180 : 46, b = s < 0 ? -46 : 180; Tier(a, b, 0, 20, 6, 12, 48); Tier(a, b, 20, 36, 12, 18, 48, E); Tier(a, b, 40, 58, 26, 33, 48); Tier(a, b, 58, 78, 33, 42, 48, E); Edge(a, b, 36, 24, 4, 7, K, 3); EndOf(s * 46, 0, 36, 6, 18); EndOf(s * 46, 40, 72, 26, 39); Canopy(a, b, 70, 50, 26, X3, N, 24, 26); EndOf(s * 46, 70, 96, 50, 50);
                int x, row; foreach (int g in new int[] { 53, 60, 67 }) { Seen(s * g, 83, 50, out x, out row); Lamps(x - 12, x + 12, row - 8, 2); }
            }
            // the board: black, wider than high, dim yellow bulbs, on legs of steel; blank panels on top
            foreach (int x in new int[] { 336, 392, 448, 504 }) for (int y = 272; y < Along(x, x < g0 ? 42 : 38); y++) for (int u = 0; u < 16; u++) { int v = y & 15; if (u < 2 || u > 13 || u == v || u == 15 - v) Dot(x + u, y, Wh, Z.Far); }
            // two pitchers warm up in the pen, behind them the low wall
            foreach (int x in new int[] { 484, 552 }) { int y = Along(x, 22); for (int u = -7; u <= 7; u++) for (int v = -2; v <= 2; v++) if (u * u + v * v * 9 < 46) Dot(x + u, Along(x + u, 22) + v, B, Z.Flat); Fill(x - 1, y - 11, x + 2, y - 8, B, Z.Far); Fill(x - 2, y - 8, x + 3, y - 3, Wh, Z.Far); Fill(x - 2, y - 3, x, y, Wh, Z.Far); Fill(x + 1, y - 3, x + 3, y, Wh, Z.Far); Fill(x + 3, y - 9, x + 5, y - 6, Wh, Z.Far); }
            BoardFrame(8, 8, K, false); Fill(312, 208, BoardR, 280, K, Z.Far); Fill(320, 224, 448, 272, K, Z.Far); for (int x = 312; x < BoardR; x++) { Dot(x, 216, Wh, Z.Far); Dot(x, 279, Wh, Z.Far); } for (int y = 216; y < 280; y++) { Dot(312, y, Wh, Z.Far); Dot(BoardR - 1, y, Wh, Z.Far); }
            int[] edge = { 312, 376, 432, 488, BoardR }; for (int i = 0; i < 4; i++) { int a = edge[i], b = edge[i + 1]; Fill(a, 192, b, 216, X2, Z.Far); Fill(a, 192, b, 193, Wh, Z.Far); Fill(a, 192, a + 1, 216, Wh, Z.Far); Fill(b - 1, 192, b, 216, Wh, Z.Far); }
            string[] man = { "............##....", "...........##.....", "....###...##......", "...#####.##.......", "...#####.##.......", "....###..##.......", "....########......", "...#########......", "..#######.##......", "..#######.........", "..#######.........", "..######..........", "..#######.........", "..########........", ".####..####.......", ".###....###.......", ".###.....###......", "..###....###......", "..###.....###.....", "..####....####...." };
            for (int y = 0; y < man.Length; y++) for (int x = 0; x < man[y].Length; x++) { Fill(462 + x * 3, 218 + y * 3, 464 + x * 3, 220 + y * 3, man[y][x] == '#' ? B : K, Z.Far); }
            Feet("315", 117, 2); Sign("362", Col(-30) + 15, 4, X1, E); Sign("392", Col(-15), 5, X1, E); Sign("402", 384, 5, X1, E); Sign("392", Col(15), 5, X1, E); Sign("362", Col(30) - 15, 4, X1, E); Feet("315", 640, 2);
        }
        /// <summary>Empties some blocks of the bleachers: dark blue benches.</summary>
        void Empty(int x0, int x1) { for (int x = x0; x < x1; x++) for (int y = Along(x, 84); y < Foot(x); y++) { int up = Foot(x) - y; if (zone[y * W + x] == (byte)Z.Crowd && (x / 40 * 7 + Math.Min(2, (up - 25) / 13) * 3) % 5 < 2) Dot(x, y, (up & 3) == 0 ? N : X4, Z.Side); } }
        /// <summary>A distance in small figures on a steep piece of the wall, every figure as high over the ground as the last.</summary>
        void Feet(string s, int x, int up) { for (int i = 0; i < s.Length; i++) Letter(s[i], x + i * 4, up, X1); }
    }
}

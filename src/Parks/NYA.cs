using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Yankee Stadium, New York, 1986: three steep decks without a post, deep left centre with the bullpens and the monuments behind the wall, and over the bleachers one long wall of boards that carries the white frieze.</summary>
    public sealed class NYA : Grounds
    {
        public NYA()
        {
            Code = "NYA"; Name = "Yankee Stadium"; At(-45, 312, 8); At(-28, 379, 7, Behind.Pen, .42); At(-22.5, 402, 7, Behind.Pen, .42); At(-15, 411, 7, Behind.Pen, .42); At(-9, 400, 7); At(0, 410, 7); At(17, 385, 9); At(22.5, 375, 9); At(30, 353, 10); At(45, 310, 10); Close();       // the point at -9 lies on the straight line between the neighbours; there the court ends
        }
        // left: a few bleachers up to the court with the bullpens and the monuments, whose rear wall stands deeper towards the corner; right: bleachers, flatter seen from home the nearer the pole
        public override double Floor(double x, double d)
        {
            if (x < 148 && d < (146 - x) / .28) return High(x) + d * .13; if (x < 293 - d * .32) { double rear = Along(x, 126, 90, 138, 78, 150, 53.5, 162, 45.5, 174, 37, 198, 37, 210, 38.5, 222, 39, 234, 37, 270, 36.5, 293, 30); return d < rear ? 2 : 26 + (d - rear) / 2; }
            return High(x) + d * Along(x, 543, .5, 546, .44, 594, .43, 606, .4, 618, .36, 630, .27, 643, .18);
        }
        /// <summary>A value that changes with the direction: pairs of x and value, straight between them.</summary>
        static double Along(double x, params double[] p) { int i = 2; while (i < p.Length - 2 && x > p[i]) i += 2; return p[i - 1] + (p[i + 1] - p[i - 1]) * Math.Max(0, Math.Min(1, (x - p[i - 2]) / (p[i] - p[i - 2]))); }
    }
    sealed class NYAPicture : ParkKit
    {
        // grass, white, night sky, blue seats, earth (also amber lamps), black, royal blue pads; golden poles, light stone, dark green screens, red
        public NYAPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x11, 0x17, 0x0F, 0x01, 0x27, 0x37, 0x0A, 0x16 }) { Open(); }
        const int WallL = 136, WallR = 608, Boards = 232, Crown = 208;        // ends of the long wall of boards; rows of the wall's and the frieze's upper edge
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override int PenWall { get { return 26; } }
        protected override void Backdrop()
        {
            // flats on all sides, the round chimney, the court house of light stone with its upright strips of windows
            for (int x = 0; x < W; x++) for (int y = 312; y < H; y++) if (x < 160 || x > 600) Behind(x, y, K); for (int k = 0; k < 8; k++) foreach (int s in new int[] { 0, 1 }) for (int i = 0; i < 4; i++) { int x = s == 0 ? i * 40 - 8 : 616 + i * 40, row = 272 + k * 64 + (i == 0 || i == 2 ? 16 : i == 1 ? 32 : 0); House(x, x + 39, row, row + 53, B, K); }
            House(144, 184, 192, 240, B, K); House(192, 232, 176, 240, B, K); House(240, 272, 192, 240, B, K); Fill(376, 160, 392, 240, K, Z.Far); Fill(376, 160, 392, 162, Wh, Z.Far);
            for (int x = 464; x < 568; x++) for (int y = 176; y < 240; y++) { bool step = x < 472 || x >= 560; if (step && y < 184) continue; Dot(x, y, y < 179 || step && y < 187 ? Wh : !step && y > 182 && x % 8 > 4 ? K : X2, Z.Far); }
            House(576, 600, 176, 240, B, K); House(600, 624, 192, 224, B, K);
            // the elevated railway, seen through the gap beside the right field stand
            for (int x = WallR; x < W; x++) for (int y = 240; y < 290; y++) Dot(x, y, y < 256 ? (y == 240 || y == 255 || x % 64 < 2 ? Wh : y > 242 && y < 249 && x % 8 > 1 && x % 8 < 6 ? K : E) : y < 262 ? (y == 256 || y == 261 || x % 6 == 0 ? Wh : K) : x % 32 < 3 ? Wh : N, Z.Far);
        }
        protected override void Scenery()
        {
            // bleachers without a roof fill the ground between the wall and the boards
            for (int x = WallL; x < WallR + 16; x++) for (int y = 272; y < Foot(x); y++) if (zone[y * W + x] == (byte)Z.Far) Dot(x, y, x < WallL + 2 || x > WallR + 13 ? Wh : (x - WallL) % 40 < 2 ? N : Fan(x, y), Z.Crowd);
            foreach (int s in new int[] { -1, 1 })
            {
                // three decks from pole to pole round home plate; the upper one is steep and ends first
                double low = s * 32, top = s * 35, a = s < 0 ? -180 : low, b = s < 0 ? low : 180, c = s < 0 ? -180 : top, e = s < 0 ? top : 180; Tier(a, b, 0, 34, 6, 16, 48); Tier(a, b, 34, 50, 18, 25, 48); Tier(c, e, 50, 88, 29, 50, 48);
                Edge(a, b, 34, 18, 2, 4, Wh, 4); Edge(c, e, 50, 29, 2, 4, Wh, 5); EndOf(low, 0, 50, 6, 25); EndOf(top, 50, 88, 29, 50); Canopy(c, e, 82, 52, 11, E, E, 0, 0);
                int last = -99, lastRow = 0; for (double k = 36; k < 112; k += 1.2) { int x, row; Seen(s * k, 95, 52, out x, out row); if (Math.Abs(x - last) + Math.Abs(row - lastRow) < 9) continue; last = x; lastRow = row; if (row < H) Lamps(x - 4, x + 4, row - 6, 1); }
            }
            Frieze(); BoardWall(); Court();
            // three empty black blocks behind the pitcher
            for (int x = 312; x < 456; x++) for (int y = 272; y < Foot(x) - park.High(x); y++) Dot(x, y, y == 272 || (x - 312) % 48 < 2 || x > 453 ? Wh : K, Z.Wall);
            for (int i = 0; i < 3; i++) { int x = Col(-28) + 6 + i * 4; Write("379".Substring(i, 1), x, Foot(x + 1) - 7, Wh, Z.Wall); } for (int i = 0; i < 3; i++) { int x = 632 + i * 4; Write("310".Substring(i, 1), x, Foot(x) - 6, Wh, Z.Wall); } Sign("411", Col(-15) + 4, 1, Wh, E); Sign("410", 384, 1, Wh, E); Sign("385", Col(17) - 12, 1, Wh, E); Sign("353", Col(30) - 13, 3, Wh, E);
        }
        /// <summary>The white frieze on the whole length of the wall of boards: bays with an arch and slats over it; small flags on top.</summary>
        void Frieze()
        {
            for (int x = WallL; x < WallR; x++)
            {
                int u = (x - WallL) % 16; double c = Math.Abs(u - 7.5) / 7.5; int arch = Crown + 8 + (int)(c * c * 12); for (int y = Crown; y < Boards; y++) if (y < Crown + 3 || u == 0 || u == 15 || y >= arch && y < arch + 3 || y < arch && (u & 1) == 0 || y == Boards - 1) Dot(x, y, Wh, Z.Far); else Dot(x, y, N, Z.Far);
            }
            for (int x = WallL + 15; x < WallR; x += 32) if (!(x > 208 && x < 236) && !(x > 456 && x < 590)) { Fill(x, Crown - 12, x + 1, Crown, Wh, Z.Far); for (int y = 0; y < 5; y++) Fill(x + 1, Crown - 12 + y, x + 8 - y, Crown - 11 + y, y % 2 == 0 ? R : Wh, Z.Far); }
        }
        static readonly string[] Portrait = { "......######....", "....##########..", "...###########..", "...############.", "...oooooooo#####", "..ooooo.oo.oo...", "..oooooooooooo..", "...ooooooooooo..", "...oooooo##oo...", "....oooooooo....", "..####oooo####..", "################" };
        string last = "";
        /// <summary>Balls, strikes and outs on top of the black box.</summary>
        protected override void Score(bool first)
        {
            string s = game == null ? "000" : "" + (char)('0' + Math.Min(3, game.Balls)) + (char)('0' + Math.Min(2, game.Strikes)) + (char)('0' + Math.Min(2, game.Outs)); if (s == last && !first) return; last = s;
            Fill(320, 210, 448, 218, K, Z.Far); Write("BALL", 326, 211, X1, Z.Far); Write(s.Substring(0, 1), 346, 211, Wh, Z.Far); Write("STRIKE", 366, 211, X1, Z.Far); Write(s.Substring(1, 1), 394, 211, Wh, Z.Far); Write("OUT", 418, 211, X1, Z.Far); Write(s.Substring(2, 1), 434, 211, Wh, Z.Far); if (!first) Tiles(40, 26, 56, 28);
        }
        /// <summary>The wall of boards under the frieze.</summary>
        void BoardWall()
        {
            Fill(WallL, Boards, WallR, 272, E, Z.Far); Fill(160, Boards, 184, 272, Wh, Z.Far); Fill(184, Boards, 216, 272, K, Z.Far); for (int i = 0; i < 6; i++) { Fill(188, 236 + i * 6, 200, 238 + i * 6, B, Z.Far); Fill(204, 236 + i * 6, 207, 238 + i * 6, Wh, Z.Far); }
            Fill(216, Boards, 232, 272, Wh, Z.Far); LampBoard(232, Boards, 312, 272, K, B); Fill(278, 234, 310, 270, K, Z.Far); Clock(292, 252, 11, B);
            BoardFrame(8, 24, K, false);
            Fill(456, Boards, 536, 272, K, Z.Far); Fill(464, 240, 528, 264, E, Z.Far); for (int y = 0; y < Portrait.Length; y++) for (int x = 0; x < Portrait[y].Length; x++) if (Portrait[y][x] != '.') Fill(476 + x * 2, 240 + y * 2, 478 + x * 2, 242 + y * 2, Portrait[y][x] == '#' ? Wh : B, Z.Far);
            Fill(456, Boards, 464, 272, X4, Z.Far); Fill(536, Boards, 560, 272, X4, Z.Far); Fill(584, Boards, 592, 272, Wh, Z.Far); Fill(WallL, Boards - 1, 312, Boards, Wh, Z.Far); Fill(456, Boards - 1, WallR, Boards, Wh, Z.Far);
        }
        /// <summary>Between the outfield wall and the bleachers in left centre: bullpens, lawn, the monuments with the tall flagpole.</summary>
        void Court()
        {
            for (int x = Col(-28); x < 293; x++)
            {
                int top = Foot(x) - park.High(x), back = Foot(x) - Grounds.PenDeep - PenWall; for (int y = back; y < top; y++) Dot(x, y, y < back + 6 ? Wh : y < back + 10 ? X3 : x < 218 && (x % 32 < 10) ? B : G, y < back + 10 ? Z.Wall : Z.Flat);
            }
            foreach (int x in new int[] { 252, 266, 280 }) { int foot = Foot(x + 5) - 16; Fill(x, foot - 16, x + 10, foot, Wh, Z.Side); Fill(x + 2, foot - 13, x + 8, foot - 7, N, Z.Side); Fill(x - 1, foot - 2, x + 11, foot, N, Z.Side); }
            Fill(236, 174, 238, Foot(236) - 18, Wh, Z.Far); for (int y = 0; y < 16; y++) for (int x = 0; x < 24; x++) Dot(232 - x, 176 + y, x < 11 && y < 9 ? ((x + y * 2) % 4 == 1 ? Wh : E) : (y >> 1 & 1) == 0 ? X4 : Wh, Z.Far); Fill(233, 176, 236, 177, Wh, Z.Far); Fill(233, 191, 236, 192, Wh, Z.Far);
        }
    }
}

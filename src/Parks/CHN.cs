using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Wrigley Field, Chicago, 1986: a brick wall under ivy with a wire basket on top, higher in both corners where it steps back into the wells; low bleachers, the hand-worked board with the round clock over them, brick houses across the street, no lights.</summary>
    public sealed class CHN : Grounds
    {
        public CHN()
        {
            Code = "CHN"; Name = "Wrigley Field"; const Behind s = Behind.Seats;
            At(-45, 355, 15.9, s, .15); At(-37, 357, 12.5, s, .15); At(-31, 349, 11.3, s, .15); At(-22.5, 352, 11.3, s, .15); At(-15, 368, 11.3, s, .15); At(0, 394, 11.3, s, .15); At(4, 400, 11.3, s, .15); At(10, 403, 11.3, s, .15); At(16, 391, 11.3, s, .15); At(24, 368, 11.3, s, .15); At(31, 358, 11.3, s, .15); At(37, 363, 15.5, s, .15); At(45, 353, 15.5, s, .15); Close();
        }
        /// <summary>The bleachers lie lower than the boxes in both corners, and behind their last row is the street.</summary>
        public override double Floor(double x, double d)
        {
            bool left = x < 384; double b = left ? 4 + (108 - x) * 1.65 : 4 + (x - 665) * 2.1, end = left ? x < 111 ? 40 + (108 - x) * .6 : x < 153 ? 49.5 : x < 195 ? 54.5 : 99 : x < 591 ? 99 : x < 621 ? 58.5 : x < 658 ? 49.5 : 40 + (x - 660) * .6; if (d > end) return 0;
            if (b < 4) return base.Floor(x, d); if (d >= b) return 16.5 + d * .52 - (left ? Math.Max(0, 100 - x) * .2 : Math.Max(0, x - 676) * .2); return d < (left ? x < 63 ? 14 : 24.5 : x > 700 ? 19 : 28.5) ? base.Floor(x, d) : 0;
        }
    }
    sealed class CHNPicture : ParkKit
    {
        // grass, white, sky, blue, brick, black, dark green; yellow figures and poles, red for the flag
        public CHNPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x11, 0x17, 0x0F, 0x0B, 0x28, 0x16 }) { Open(); }
        const int EyeL = 320, EyeR = 464;       // the green section without people
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        // leaves on the bricks; plain boards on top of the high corners; the basket of wire along the edge
        protected override byte Face(int x, int up, int high, int i)
        {
            if (up == high - 1 || up == high - 4) return Wh; if (up > high - 4) return N; if (high > 22 && up > 14) return E;
            int row = up / 4, u = x + (row & 1) * 4 & 7, leaf = x + (row & 1) * 4 >> 3; up &= 3; return (leaf * 7 + row * 5 + leaf * leaf) % 13 < 10 && (up == 3 && u > 1 && u < 5 || up == 2 && (u == 1 || u == 5) || up == 1 && u == 5) ? G : E;
        }
        protected override void Backdrop()
        {
            Cloud(236, 236, 3); Cloud(486, 222, 2); Cloud(148, 206, 2); Cloud(560, 252, 2); Cloud(96, 262, 3); Cloud(640, 218, 3); Cloud(20, 226, 2); Cloud(740, 268, 2);
            Trees(0, W, x => x < 96 || x > 670 ? 388 : House8(x, 84), H, G, K);
            for (int y = 0; y < 72; y++) { int w = y < 26 ? y / 9 : 3; for (int u = -w; u <= w; u++) Behind(244 + u, House8(244, 126) + y, u == -w || u == w || y == 26 ? Wh : K); }       // a steeple
            int[] a = { 40, 64, 96, 1, 64, 96, 104, 0, 664, 696, 104, 2, 696, 736, 96, 0, 96, 120, 88, 0, 120, 152, 104, 1, 152, 184, 96, 0, 184, 216, 104, 0, 216, 240, 104, 2, 248, 288, 104, 0, 288, 328, 88, 2, 480, 504, 104, 1, 504, 544, 96, 0, 544, 568, 104, 2, 568, 608, 104, 0, 608, 640, 96, 1, 640, 664, 88, 0 };
            for (int i = 0; i < a.Length; i += 4) Flats(a[i], a[i + 1], House8((a[i] + a[i + 1]) / 2, a[i + 2]), a[i + 3]);
        }
        int House8(int x, int up) { return Along(x, up) >> 3 << 3; }
        /// <summary>A house of three storeys across the street: 0 brick, 1 grey stone, 2 brick with round bays; people sit on the flat roof.</summary>
        void Flats(int x0, int x1, int row, int kind)
        {
            for (int x = x0; x < x1; x++) for (int y = row; y < row + 110; y++)
                {
                    int u = x - x0 & 7, v = y - row & 15; bool pane = u > 1 && u < 6 && v > 4 && v < 13, edge = x == x0 || x == x1 - 1; byte c = y < row + 2 ? Wh : y < row + 4 ? K : edge ? K : pane ? v == 8 ? Wh : K : v == 13 && u > 0 && u < 7 ? Wh : kind == 1 ? (v == 0 ? B : Wh) : kind == 2 && v == 1 ? K : B; Behind(x, y, c);
                }
            for (int x = x0 + 5; x < x1 - 6; x += 5 + (x * 7 & 3)) { Fill(x, row - 5, x + 2, row - 3, Wh, Z.Far); Fill(x, row - 3, x + 2, row, R, Z.Far); }
        }
        void Cloud(int x, int row, int size)
        {
            int[] c = { 0, 5, 10, 8, 20, 10, 31, 7, 39, 4 }; for (int k = 0; k < c.Length; k += 2) { int cx = x + c[k] * size / 2, r = c[k + 1] * size / 2; for (int y = -r; y <= 0; y++) for (int u = -r; u <= r; u++) if (u * u + y * y <= r * r) Behind(cx + u, row + y, Wh); }
        }

        protected override void Scenery()
        {
            // the two decks under their flat roof go round home plate and end at the poles; from there low bleachers up to the green section, a few rows on top of the high corners
            foreach (int s in new int[] { -1, 1 })
            {
                double a = s < 0 ? -180 : 46, b = s < 0 ? -46 : 180; Tier(a, b, 0, 40, 6, 20, 0, E); Tier(a, b, 40, 76, 24, 42, 0, E); Edge(a, b, 40, 24, 3, 6, N, 0); EndOf(s * 46, 0, 40, 6, 20); EndOf(s * 46, 40, 76, 24, 42); Canopy(a, b, 70, 48, 26, E, N, 26, 24); EndOf(s * 46, 70, 96, 48, 48);
                a = s < 0 ? -40 : 5; b = s < 0 ? -5 : 40; byte[] was = (byte[])art.Clone(), then = (byte[])zone.Clone(); Tier(a, b, 0, 32, 16, 30, 48); Edge(a, b, 32, 30, 3, 1, N, 0); End(s, was, then);
                for (int x = s < 0 ? 78 : 650; x < (s < 0 ? 116 : 689); x++) { int top = Foot(x) - park.High(x); for (int y = top - 16; y < top; y++) if (zone[y * W + x] == (byte)Z.Far) Dot(x, y, y == top - 16 ? Wh : y < top - 13 ? N : Fan(x, y), Z.Crowd); }
            }
            // green carpet from the wall up to the board
            for (int x = EyeL; x < EyeR + 16; x++) for (int y = 280; y < Foot(x) - park.High(x); y++) if (x < EyeR || zone[y * W + x] == (byte)Z.Far) Dot(x, y, E, Z.Wall);
            // the board: scores of both leagues on its wings, the strip with the news below, the clock and the mast with the pennants above
            BoardFrame(32, 4, E, false);
            string[] l = { "NY 0201", "PIT 100", "STL 003", "MON 020", "ATL 001", "SF 0000", "BOS 210", "DET 001", "CLE 040", "MIL 000", "TEX 102", "KC 0030" };
            for (int i = 0; i < 6; i++) { Write(l[i], 290, 226 + i * 8 - (i & 1), Wh, Z.Far); Write(l[6 + i], 451, 226 + i * 8 - (i & 1), Wh, Z.Far); }
            Fill(288, 272, 480, 280, K, Z.Far); Write("NORTH SIDE BASEBALL - TODAY 1 20 PM IN THE SUN", 292, 274, Wh, Z.Far); Dot(409, 275, Wh, Z.Far); Dot(409, 277, Wh, Z.Far);
            Clock(384, 215, 7, E);
            for (int y = 168; y < 208; y++) { Dot(383, y, Wh, Z.Far); Dot(384, y, Wh, Z.Far); }
            Fill(356, 184, 412, 185, Wh, Z.Far); for (int i = 0; i < 6; i++) { int x = i < 3 ? 357 + i * 9 : 388 + (i - 3) * 9; for (int y = 0; y < 8; y++) for (int u = 0; u < 7 - y * 3 / 4; u++) Dot(x + u, 185 + y, i % 2 == 0 ? R : Wh, Z.Far); }
            Flag(383, 168, 170, false, 16, 9, X2, Wh, true);
            // the number of the first man whose number was put away flies from the left pole
            for (int y = 0; y < 9; y++) for (int u = 0; u < 13; u++) Dot((int)park.LeftPole + 1 + u, Foot(park.LeftPole) - 90 + y, Wh, Z.Pole); Write("14", (int)park.LeftPole + 4, Foot(park.LeftPole) - 88, R, Z.Pole);
            Feet("355", 84, 14); Feet("353", 670, 14); Sign("368", Col(-15), 5, X1, Leave); Sign("400", Col(4), 5, X1, Leave); Sign("368", Col(24), 5, X1, Leave);
        }
        /// <summary>The bleachers end square to the wall at the corner of the well: what the kit painted beyond that line goes back to what was there, and the line is drawn in white.</summary>
        void End(int s, byte[] was, byte[] then)
        {
            Grounds.Corner c = s < 0 ? park.Wall[2] : park.Wall[park.Wall.Length - 3], n = s < 0 ? park.Wall[3] : park.Wall[park.Wall.Length - 4]; double l = Math.Sqrt((c.X - n.X) * (c.X - n.X) + (c.Y - n.Y) * (c.Y - n.Y)), run = -(c.Y - n.Y) / l * -s, rise = (c.X - n.X) / l * s; int foot = (int)Math.Round(H - c.Y) - 21, top = (int)Math.Round(foot - 34 * rise - 13);
            for (int y = 0; y < H; y++) { int at = (int)Math.Round(c.X + s * Math.Abs(run) * 34 * Math.Max(0, Math.Min(1, (foot - y) / (double)(foot - top)))); for (int x = s < 0 ? 0 : at + 1; x < (s < 0 ? at : W); x++) if (zone[y * W + x] != (byte)Z.Wall) { art[y * W + x] = was[y * W + x]; zone[y * W + x] = then[y * W + x]; } if (y >= top && y < foot) { Dot(at, y, Wh, Z.Top); Dot(at + s, y, Wh, Z.Top); } }
        }
        /// <summary>A distance in small figures on a steep piece of the wall, every figure as high over the ground as the last.</summary>
        void Feet(string s, int x, int up) { for (int k = -1; k < s.Length * 4; k++) for (int v = -1; v < 7; v++) { int y = Foot(x + k) - up - v; if (art[y * W + x + k] == G) Dot(x + k, y, E, Z.Wall); } for (int i = 0; i < s.Length; i++) Letter(s[i], x + i * 4, up, X1); }
    }
}

using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Memorial Stadium, Baltimore, 1986: a horseshoe open to centre field, with brick row houses and trees across the street; short lines behind the dark high walls of the stands, then a low sea-green padded fence from the 360 marks.</summary>
    public sealed class BAL : Grounds
    {
        public BAL()
        {
            Code = "BAL"; Name = "Memorial Stadium";
            At(-45, 309, 14, Behind.Seats, .55); At(-32, 360, 7, Behind.Pen, .42); At(-27, 376, 7, Behind.Pen, .42); At(-19, 387, 7, Behind.Open, .42); At(-10, 400, 7, Behind.Open, .42); At(0, 405, 7, Behind.Open, .42); At(10, 400, 7, Behind.Open, .42); At(19, 387, 7, Behind.Pen, .42); At(27, 376, 7, Behind.Pen, .42); At(32, 360, 14, Behind.Seats, .55); At(45, 309, 14, Behind.Seats, .55); Close();
        }
        // the grass bank in centre field rises slowly
        public override double Floor(double x, double d)
        {
            double u = Math.Abs(x - 384); if (Wall[Stretch(x)].Back == Behind.Open || u < 192) return Math.Min(24, d * .6); if (Wall[Stretch(x)].Back == Behind.Seats) return u < 257 && d > 20 ? d < 40 ? 2 : 14 + (d - 40) * .4 : 23 + (u > 268 ? d * .15 : d * .03);       // the high corners: the rows run along the line there
            double pen = u < 204 ? 19 : u < 232 ? PenDeep : PenDeep + (u - 232) * .6; return d < pen ? 2 : 14 + (d - pen) * .42;
        }
    }
    sealed class BALPicture : ParkKit
    {
        // grass, white, night sky, orange, brick and earth, black, sea-green pads; yellow poles; blue boxes, faded red upper boxes
        public BALPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x27, 0x17, 0x0F, 0x1B, 0x28, 0x11, 0x26 }) { Open(); }
        int End(int side) { return (int)Math.Round(park.Wall[side == 0 ? 4 : 8].X); }          // here the single deck ends on both sides
        protected override byte PenInk { get { return N; } }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        static int Bank(int x) { return 296 + (x - 384) * (x - 384) / 900; }
        protected override void Backdrop()
        {
            // brick row houses among trees across the street, low green hills behind them
            Hills(0, W, x => 236 + (int)(5 * Math.Sin(x / 41.0) + 3 * Math.Sin(x / 17.0)) + (x - 384) * (x - 384) / 5000, H, G, N);
            for (int i = 0; i < 26; i++) { int x = 176 + i * 16, row = 256 + (x + 8 - 384) * (x + 8 - 384) / 3000 / 8 * 8; if (i % 7 == 6) continue; Row(x, row, i); }
            Trees(0, W, x => 284 + (x - 384) * (x - 384) / 1500, H, G, K);
        }
        /// <summary>One of the row houses: two storeys of brick, flat roof with a cornice, a porch.</summary>
        void Row(int x0, int row, int i)
        {
            for (int x = x0; x < x0 + 16; x++) for (int y = row; y < row + 40; y++) { int u = x - x0, v = y - row; bool pane = u % 8 > 1 && u % 8 < 6 && (v > 5 && v < 12 || v > 17 && v < 24); Behind(x, y, v < 1 ? Wh : v < 3 ? K : u == 15 ? K : pane ? (v % 12 == 8 || (u % 8 == 3 && i % 3 == 0) ? Wh : K) : v == 15 ? Wh : B); }
        }
        protected override void Scenery()
        {
            int a = End(0), b = End(1);
            Tower(16, 232, 6, 4, 2, 420); Tower(704, 232, 6, 4, 2, 420); Tower(168, 200, 5, 4, 1, 420); Tower(560, 200, 5, 4, 1, 420);
            // the horseshoe: the lower deck goes round both corners and stops behind the bullpens, the upper one, open to the sky, stops before the poles
            for (int k = 1; k < 6; k++) foreach (int x in new int[] { Left - k, Right + k }) { int f = Foot(x < 384 ? Left : Right); for (int y = f - 23 + k; y < f - k; y++) Dot(x, y, y < f - 21 + k ? Wh : E, Z.Wall); }       // the corner wall goes on a little beyond the pole
            foreach (int s in new int[] { -1, 1 })
            {
                Ring(s, 19, 180, 0, 50, 8, 36); Rim(s, 19, 46, 48, 35, 2, 3, R, 0); EndOf(s * 19, 14, 50, 14, 36);
                Ring(s, 44, 180, 50, 104, 42, 74); Rim(s, 44, 180, 50, 42, 4, 6, R, 6); Rim(s, 44, 180, 104, 74, 2, 3, N, 0); EndOf(s * 44, 50, 104, 42, 74);
            }
            // the boards' white posts stand behind the evergreens
            Posts(328, 344, 272, 312, Wh); Posts(424, 440, 272, 312, Wh); Posts(472, 536, 264, 312, Wh);
            // grass bank with evergreens in centre field
            for (int x = a; x < b; x++) for (int y = Bank(x); y < Foot(x) - park.High(x); y++) Dot(x, y, G, Z.Flat);
            for (int x = a + 8; x < b - 6; x += 12) if (x < 500) for (int y = 0; y < 20; y++) { int w = y > 17 ? 0 : (y % 6 + 1) * 2 / 3 + y / 6; for (int u = -w; u <= w; u++) Dot(x + u, Bank(x) - 10 + y, y > 17 ? B : E, Z.Far); }
            // black board, the video board right of it
            BoardFrame(8, 8, K, true); LampBoard(464, 232, 544, 264, K, B);
            Write("309", 105, 484, Wh, Z.Wall); Write("309", 653, 484, Wh, Z.Wall); foreach (int s in new int[] { -1, 1 }) { Sign("360", Col(s * 30) - s * 5, 1, Wh, E); Sign("376", Col(s * 24), 1, Wh, E); Sign("387", Col(s * 16), 1, Wh, E); } Sign("405", 384, 2, Wh, E);
            // the flag on the rim of the left stand where the only fair ball left the park
            Here(150, 292);
        }
        void Ring(int s, double a0, double a1, double d0, double d1, double h0, double h1) { Tier(s < 0 ? -a1 : a0, s < 0 ? -a0 : a1, d0, d1, h0, h1, 40); }
        void Rim(int s, double a0, double a1, double d, double h, double wide, int face, byte ink, int shade) { Edge(s < 0 ? -a1 : a0, s < 0 ? -a0 : a1, d, h, wide, face, ink, shade); }
        void Here(int x, int row) { for (int y = row; y < row + 16; y++) Dot(x, y, Wh, Z.Far); Fill(x + 1, row, x + 20, row + 9, R, Z.Far); Write("HERE", x + 3, row + 2, N, Z.Far); }
    }
}

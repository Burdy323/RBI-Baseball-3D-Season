using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Arlington Stadium, 1986: an evenly round fence, behind it one huge bank of open bleachers from pole to pole, and on its rim a second wall, thirty feet high, of billboards with five boards in it.</summary>
    public sealed class TEX : Grounds
    {
        public TEX()
        {
            Code = "TEX"; Name = "Arlington Stadium"; double[] a = { -45, -33, -22.5, -11, 0, 11, 22.5, 33, 45 }, d = { 330, 361, 380, 395, 400, 395, 380, 361, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 11, Behind.Seats, .35); Close();
        }
    }
    sealed class TEXPicture : ParkKit
    {
        // grass, white, night sky, red, earth, black, blue; dark green, dark brown, pale blue benches, yellow poles
        public TEXPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x01, 0x0B, 0x07, 0x31, 0x28 }) { Open(); }
        const int High = 48, Deep = 50, Up = 24;       // height of the billboards; how far behind the fence and how high over the ground they stand
        // left edges of the billboards and boards from pole to pole
        static readonly int[] From = { 72, 88, 104, 120, 168, 216, 272, 312, 456, 496, 552, 600, 648, 664, 680, 697 };
        protected override bool Round { get { return true; } }
        protected override int TrackDeep { get { return 13; } }
        protected override byte Track(int x) { return R; }
        protected override void Poles() { Pole(park.LeftPole, 90, X4); Pole(park.RightPole, 90, X4); }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - Math.Max(2, Math.Abs(Foot(x + 1) - Foot(x))) ? Wh : E; }
        protected override void Backdrop()
        {
            Tower(144, 176, 5, 4, 2, 420); Tower(584, 176, 5, 4, 2, 420); Tower(272, 160, 4, 3, 2, 420); Tower(464, 160, 4, 3, 2, 420);
            // flat land and cars round the sunken bowl
            for (int y = 452; y < H; y++) for (int x = 0; x < W; x++) Behind(x, y, G); for (int s = 0; s < 2; s++) for (int k = 0; k < 24; k++) for (int i = 0; i < 9; i++) { int x = s == 0 ? 4 + i * 14 : W - 14 - i * 14, y = 462 + k * 11; byte c = (i * 5 + k * 3) % 4 == 0 ? N : (i + k * 2) % 3 == 0 ? R : Wh; if ((i * 7 + k * 5) % 6 != 0) for (int u = 0; u < 10; u++) for (int v = 0; v < 5; v++) Behind(x + u, y + v, v == 1 && u > 1 && u < 8 ? K : c); }
        }
        /// <summary>Where the billboards stand: the rim of the bleachers in every column.</summary>
        readonly int[] rim = new int[W];
        void Rims()
        {
            for (int x = 0; x < W; x++) { double best = 0; for (int i = 1; i < park.Wall.Length; i++) { Grounds.Corner a = park.Wall[i - 1], b = park.Wall[i]; double l = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)), nx = (a.Y - b.Y) / l * Deep, ny = (b.X - a.X) / l * Deep; if (x >= a.X + nx && x <= b.X + nx) best = Math.Max(best, a.Y + ny + (b.Y - a.Y) * (x - a.X - nx) / (b.X - a.X)); if (Math.Abs(x - b.X) < Deep) best = Math.Max(best, b.Y + Math.Sqrt(Deep * Deep - (x - b.X) * (x - b.X))); } rim[x] = H - (int)Math.Round(best) - Up; }
        }

        protected override void Scenery()
        {
            // one wide bank of benches right round the field, the largest in outfield; the small upper deck behind home plate lies below the picture
            Tier(-180, 180, 0, Deep, 6, Up, 40, X3); Tier(-180, -52, 0, 24, 6, 15, 40, X2); Tier(48, 180, 0, 24, 6, 15, 40, X2); EndOf(-52, 0, 24, 6, 15); EndOf(48, 0, 24, 6, 15); Edge(-180, 180, 24, 15, 2, 1, N, 0); Edge(-180, 180, Deep, Up, 2, 3, E, 0);
            // three empty blocks of dark brown seats behind the pitcher, green covers over their front rows
            for (int x = 344; x < 424; x++) for (int y = 280; y < Foot(x) - park.High(x); y++) { int up = Foot(x) - park.High(x) - y; Dot(x, y, x == 370 || x == 397 ? N : up <= 9 ? X1 : up % 4 == 1 ? N : X2, Z.Wall); }
            // the second wall on the rim, from pole to pole
            Rims(); int n = From.Length - 1; for (int i = 0; i < n; i++) if (i != 7) Bill(i, From[i], From[i + 1] - From[i]);
            for (int i = 0; i < 3; i++) Flag(350 + i * 34, 176, 212, false, 15, 9, i == 1 ? R : i == 0 ? Wh : E, i == 1 ? Wh : i == 0 ? R : Wh, i == 1);
            BoardFrame(8, 13, K, false);
            Feet("330", 105, 4); Sign("380", Col(-22.5) + 11, 6, Wh, E); Sign("400", Col(2.5), 6, Wh, E); Sign("380", Col(22.5) - 11, 6, Wh, E); Feet("330", 652, 4);
        }
        string last = "";
        /// <summary>The main board in right-centre shows this game: runs, balls, strikes, outs.</summary>
        protected override void Score(bool first)
        {
            string[] s = { "VISITORS 0", "HOME     0", "BALL    0", "STRIKE  0", "OUT     0" };
            if (game != null) { BoxScore b = game.Box; for (int t = 0; t < 2; t++) s[t] = game.Set.Lg.Teams[b.TeamOf(t)].Abbr.PadRight(3).Substring(0, 3) + "    " + Math.Min(99, b.Runs[t]).ToString().PadLeft(3); s[2] = "BALL     " + Math.Min(3, game.Balls); s[3] = "STRIKE   " + Math.Min(2, game.Strikes); s[4] = "OUT      " + game.Outs % 3; }
            string all = string.Join("", s); if (all == last && !first) return; last = all; int x0 = From[9]; Lines(x0, 7, 8, s); if (!first) Tiles(x0 >> 3, rim[x0] - High >> 3, x0 + 63 >> 3, rim[x0 + 55] + 7 >> 3);
        }
        /// <summary>Paints one pixel of a billboard: u from its left edge, v from its upper edge; it follows the rim.</summary>
        void On(int x0, int u, int v, byte ink) { Dot(x0 + u, rim[x0 + u] - High + v, ink, Z.Far); }
        void Box(int x0, int u0, int v0, int u1, int v1, byte ink) { for (int u = u0; u < u1; u++) for (int v = v0; v < v1; v++) On(x0, u, v, ink); }
        /// <summary>Lines of small letters on a black board; every letter level, the line along the rim.</summary>
        void Lines(int x0, int u0, int step, string[] s) { Box(x0, 4, 4, u0 + 44, High - 4, K); for (int k = 0; k < s.Length; k++) for (int i = 0; i < s[k].Length; i++) Write(s[k].Substring(i, 1), x0 + u0 + i * 4, rim[x0 + u0 + i * 4 + 1] - High + (step == 8 ? 6 : 4) + k * step, (step == 8 ? k : k >> 1) % 2 == 0 ? Wh : B, Z.Far); }
        /// <summary>One billboard, High pixels high: pictures without any name, or one of the boards.</summary>
        void Bill(int i, int x0, int w)
        {
            byte ground = i == 0 || i == 14 ? R : i == 1 || i == 13 ? Wh : i == 2 || i == 4 || i == 12 ? X1 : i == 3 || i == 5 || i == 9 || i == 11 ? K : i == 6 ? N : Wh; Box(x0, 0, 0, w, High, ground);
            if (i == 3) Lines(x0, 7, 11, new string[] { "CHI 01 4", "STL 30 5", "SF 002 3", "LA 110 7" });
            if (i == 5) Lines(x0, 7, 8, new string[] { "NY 003 5TH", "DET 010 6", "KC 200 3RD", "CAL 012 4", "MIL 000 2" });
            if (i == 11)
            {   // time and temperature
                Lines(x0, 7, 8, new string[] { "TIME 8 05" }); Box(x0, 32, 7, 33, 8, Wh); Box(x0, 32, 9, 33, 10, Wh); for (int k = 0; k < 2; k++) Digit(9 - k, x0 + 11 + k * 13, rim[x0 + 16 + k * 13] - High + 22, Wh, Z.Far); int deg = rim[x0 + 39] - High + 21; Fill(x0 + 38, deg, x0 + 42, deg + 4, Wh, Z.Far); Fill(x0 + 39, deg + 1, x0 + 41, deg + 3, K, Z.Far);
            }
            if (i == 4) { for (int k = 0; k < 28; k++) Box(x0, 8 + k, 38 - k, 11 + k + k / 9, 40 - k + k / 14, B); Disc(x0, 14, 14, 6, Wh); }
            if (i == 6) { Box(x0, 16, 0, w, 24, Wh); Box(x0, 16, 24, w, High, R); Star(x0, 8, 24, 7, Wh); }
            if (i == 8)
            {   // sun and cactus
                Disc(x0, 27, 16, 9, R); Box(x0, 2, 40, w - 2, 46, R); Box(x0, 12, 10, 18, 42, G); Box(x0, 5, 18, 8, 29, G); Box(x0, 5, 26, 12, 29, G); Box(x0, 22, 22, 25, 33, G); Box(x0, 18, 30, 25, 33, G);
            }
            if (i == 10)
            {   // a boot
                Box(x0, 14, 7, 27, 32, B); Box(x0, 14, 28, 36, 38, B); Box(x0, 32, 28, 38, 32, Wh); Box(x0, 13, 38, 38, 41, K); Box(x0, 13, 41, 19, 44, K); Box(x0, 14, 12, 27, 14, K); for (int k = 0; k < 5; k++) { On(x0, 18 + k, 18 + k, Wh); On(x0, 22 + k, 22 - k, Wh); }
            }
            for (int u = 0; u < w; u++) for (int v = 0, n = Math.Max(1, Math.Max(rim[Math.Max(0, x0 + u - 1)], rim[Math.Min(W - 1, x0 + u + 1)]) - rim[x0 + u]); v < Math.Min(n, High); v++) On(x0, u, v, Wh); Box(x0, 0, High - 1, w, High, Wh); byte post = i == 8 || i == 10 || i == 1 || i == 13 ? K : Wh; Box(x0, 0, 0, 1, High, post); Box(x0, w - 1, 0, w, High, post);
        }
        void Disc(int x0, int cu, int cv, int r, byte ink) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r + r / 2) On(x0, cu + x, cv + y, ink); }
        void Star(int x0, int cu, int cv, int r, byte ink) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) { double a = Math.Atan2(x, -y) / (2 * Math.PI) * 5, f = Math.Abs(a - Math.Round(a)) * 2, d = Math.Sqrt(x * x + y * y); if (d <= r * (1 - f * .62) + .3) On(x0, cu + x, cv + y, ink); } }
        /// <summary>A distance in small figures on a steep piece of the wall, every figure as high over the ground as the last.</summary>
        void Feet(string s, int x, int up) { for (int i = 0; i < s.Length; i++) Letter(s[i], x + i * 4, up, Wh); }
    }
}

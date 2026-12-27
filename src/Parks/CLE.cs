using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Municipal Stadium, Cleveland, 1986: a low padded fence that stands free in a giant oval; behind it empty ground, then far bleachers, and two decks with a roof that end in open steel on both sides; the lake beyond.</summary>
    public sealed class CLE : Grounds
    {
        public CLE()
        {
            Code = "CLE"; Name = "Municipal Stadium"; const Behind o = Behind.Open;
            At(-45, 320, 8, Behind.Seats, .42); At(-38, 360, 8, o, .35); At(-25, 377, 8, o, .35); At(-12, 387, 8, o, .35); At(0, 400, 8, o, .35); At(13, 395, 8, o, .35); At(25, 385, 8, o, .35); At(38, 360, 8, Behind.Seats, .42); At(45, 320, 8, Behind.Seats, .42); Close();
        }
        // behind the middle of the fence flat ground, then the slope under the far bleachers; at both sides the ground stays flat up to the front wall of the great stand
        static double Fade(double w) { double t = Math.Max(0, Math.Min(1, (146 - w) / 48)); return t * t * (3 - 2 * t); }
        public override double Floor(double x, double d)
        {
            if (Wall[Stretch(x)].Back != Behind.Open) return Math.Min(base.Floor(x, d), 13 + Math.Max(0, Math.Abs(x - 384) - 270) * .2 + Math.Min(d, 16) * .06); double w = Math.Abs(x - HomeX) * FeetX; if (w > 150) { double front = w < 163 ? 372 - (w - 150) * 3.6 : 325 - (w - 163) * 10, z = (Back(x) + d - HomeY) * FeetZ; if (z > front) return 14 + (z - front) / FeetZ * .45; }
            return d < 12 ? Math.Max(0, 8 - d) : Math.Min(30, (d - 12) * .8) * Fade(w);
        }
    }
    sealed class CLEPicture : ParkKit
    {
        // grass, white, night sky, straw yellow, earth, black, royal blue; red front rows, yellow poles, grey steel and roof, the lake
        public CLEPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x38, 0x17, 0x0F, 0x11, 0x16, 0x28, 0x00, 0x1C }) { Open(); }
        const int BenchL = 208, BenchR = 560, Lower = 36, Upper = 84, Low = 200;       // ends of the bleachers; depth of the lower deck and of both
        const double EndX = 166, EndY = 372;       // here the front of the grandstand ends on the left; on the right the same mirrored
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X2); Pole(park.RightPole, 90, X2); }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 1 ? Wh : E; }
        static int BenchTop(int x) { return 272 + (x - 384) * (x - 384) / 1400; }
        static int Ground(int x) { int k = Math.Max(BenchL, Math.Min(BenchR, x)); return 304 + (k - 384) * (k - 384) / 1500 + Math.Abs(x - k) / 3; }

        // ------------------------------------------------------------------ the oval: the kit's stands follow the wall, but this grandstand leaves the inner fence at the corner and runs straight on

        float[] off, run;
        /// <summary>For every place of the ground its distance from the front of the grandstand (-1: in front of it or beyond its end), and where along it that is.</summary>
        void Survey()
        {
            off = new float[W * (H + Low)]; run = new float[off.Length]; int n = park.Wall.Length;
            for (int s = 0; s < 2; s++)
            {
                Grounds.Corner a = s == 0 ? park.Wall[1] : park.Wall[n - 2], b = s == 0 ? park.Wall[2] : park.Wall[n - 3], c = s == 0 ? park.Wall[0] : park.Wall[n - 1]; double[] px = { 384, 304, Flip(s, c.X), Flip(s, c.X), Flip(s, a.X), Flip(s, b.X), EndX }, py = { 16, 16, 320 - Flip(s, c.X), c.Y, a.Y, b.Y, EndY };
                for (int x = 0; x < 384; x++) for (int r = 0; r < H + Low; r++)
                    {
                        double y = r - Low, best = 1e9, where = 0, at = 0; bool on = false; for (int i = 1; i < px.Length; i++)
                        {
                            double ex = px[i] - px[i - 1], ey = py[i] - py[i - 1], l = Math.Sqrt(ex * ex + ey * ey); if (l < .01) continue; double t = ((x - px[i - 1]) * ex + (y - py[i - 1]) * ey) / l, u = Math.Max(0, Math.Min(l, t)), dx = x - px[i - 1] - ex * u / l, dy = y - py[i - 1] - ey * u / l, d = Math.Sqrt(dx * dx + dy * dy);
                            if (d < best) { best = d; where = at + u; on = (i < px.Length - 1 || t <= l) && ex * (y - py[i - 1]) - ey * (x - px[i - 1]) >= 0; } at += l;
                        }
                        int q = r * W + (s == 0 ? x : W - 1 - x); off[q] = on ? (float)best : -1; run[q] = (float)where;
                    }
            }
        }
        static double Flip(int s, double x) { return s == 0 ? x : W - x; }
        void Put(int x, int row, byte c, Z z) { if (row >= 0 && row < H) { Z k = (Z)zone[row * W + x]; if (k != Z.Flat && k != Z.Side && k != Z.Wall && k != Z.Top) paint[row * W + x] = (byte)(c + 1); if (z == Z.Top) top[row * W + x] = true; else top[row * W + x] = false; } }
        byte[] paint; bool[] top;

        protected override void Backdrop()
        {
            // the lake beyond the open end, the town's trees beside the stands, then the empty ground behind the fence
            for (int x = 0; x < W; x++) for (int y = 288; y < H; y++) Behind(x, y, y == 288 || y % 12 == 6 && (x + y * 3) % 40 < 12 && Ground(x - (x + y * 3) % 40) > y + 3 && Ground(x - (x + y * 3) % 40 + 12) > y + 3 ? Wh : X4); Trees(0, 90, x => 430, H, G, K); Trees(W - 90, W, x => 430, H, G, K);
            Tower(16, 200, 6, 3, 2, 420); Tower(W - 64, 200, 6, 3, 2, 420);
            for (int x = Left; x <= Right; x++) for (int y = Ground(x); y < Foot(x); y++) if (H - y < Front(x)) Dot(x, y, y < Ground(x) + 3 ? B : G, Z.Flat);
        }
        /// <summary>Field y up to which the ground reaches at a column: the front of the grandstand.</summary>
        double Front(int x) { double k = x < 384 ? x : W - x, a = x < 384 ? park.Wall[2].X : W - park.Wall[park.Wall.Length - 3].X, y = park.Wall[2].Y; return k >= EndX ? 1000 : k < a ? 0 : y + (k - a) * (EndY - y) / (EndX - a); }

        protected override void Scenery()
        {
            Survey(); Grandstand(); Bleachers();
            // the wide board with its clock
            BoardFrame(40, 8, K, false); Clock(300, 238, 11, B); string[] other = { "NY  2 0", "BOS 4 1", "TOR 0 0", "KC  3 5", "OAK 1 2", "MIN 6 3" }; for (int k = 0; k < 6; k++) Write(other[k], 453, 224 + k * 8, B, Z.Far);
            Feet("360", Col(-38) + 12, 3); Sign("377", Col(-25) + 16, 2, Wh, E); Sign("387", Col(-12) + 12, 2, Wh, E); Sign("400", 384, 2, Wh, E); Sign("395", Col(13) - 12, 2, Wh, E); Sign("385", Col(25) - 16, 2, Wh, E); Feet("360", Col(38) - 26, 3);
        }
        string last = "";
        /// <summary>Under the clock: inning and outs of this game.</summary>
        protected override void Score(bool first)
        {
            string s = "INN " + (game == null ? 1 : Math.Max(1, Math.Min(99, game.Inning))), t = "OUT " + (game == null ? 0 : game.Outs % 3); if (s + t == last && !first) return; last = s + t; Fill(288, 255, 318, 271, K, Z.Far); Write(s, 291, 256, B, Z.Far); Write(t, 291, 264, B, Z.Far); if (!first) Tiles(36, 31, 40, 34);
        }
        /// <summary>A distance in small figures on a steep piece of the wall, every figure as high over the ground as the last.</summary>
        void Feet(string s, int x, int up) { for (int i = 0; i < s.Length; i++) Letter(s[i], x + i * 4, up, Wh); }
        static double Rise(double d) { return d < Lower ? 6 + d * .4 : 26 + (d - Lower) * .42; }
        /// <summary>Two decks round the oval: yellow seats, most of them empty, white posts, the row of boxes under the upper deck, the roof with its steel edge, open steel where it ends.</summary>
        void Grandstand()
        {
            paint = new byte[W * H]; top = new bool[W * H]; const int Edge = 70, Back = 98, High = 58; Steel(Back, High);
            for (int r = H + Low - 1; r > 1; r--) for (int x = 0; x < W; x++)
                {
                    int q = r * W + x; double d = off[q], along = run[q]; if (d < 0 || d > Upper) continue; int row = H - (r - Low) - (int)Math.Round(Rise(d)); byte seat = d < 9 || d > Lower && d < Lower + 12 ? X1 : R; bool full = d < 20 ? (Math.Abs(x - park.LeftPole) < 16 || Math.Abs(x - park.RightPole) < 16) || ((int)along / 26 * 5 + (int)d / 10) % 4 > 0 : ((int)along / 26 * 7 + (int)d / 12 * 5) % 11 < 2;
                    if (d < 1.5) for (int k = 0; k < 7; k++) Put(x, row + k, k == 0 ? Wh : E, Z.Side); else for (int k = 0; k < 3; k++) if (full) { byte c = row + k >= 0 && row + k < H ? Fan(x, row + k) : N; Put(x, row + k, c == R ? seat : c, Z.Crowd); } else Put(x, row + k, (int)d % 4 == 0 ? N : seat, Z.Side);
                }
            // the boxes: a white line, windows, a white line; then the roof
            for (int pass = 0; pass < 2; pass++) for (int r = H + Low - 1; r > 1; r--) for (int x = 0; x < W; x++)
                    {
                        int q = r * W + x; double d = off[q], along = run[q]; int y = r - Low; bool front = d >= 0 && off[q - 2 * W] < d;
                        if (pass == 0 && d >= Lower && d < Lower + 3) { int row = H - y - 26; for (int k = 0; k < (front ? 9 : 2); k++) Put(x, row + k, k == 0 || k == 8 ? Wh : k > 2 && k < 6 && (x + row) % 9 < 5 ? Wh : N, Z.Top); }
                        if (pass == 1 && d >= Edge && d <= Back) { int row = H - y - High; if (d < Edge + 1.4 && (int)along % 24 == 0) for (int k = 0; k < 26; k++) Put(x, row + k, Wh, Z.Top); bool line = d < Edge + 1.3 || d > Back - 1.3 || d > Edge + 9 && d < Edge + 10.3; bool cross = d < Edge + 10 && ((x + row) % 8 == 0 || (x - row + W) % 8 == 0); for (int k = 0; k < (line ? 2 : 1); k++) Put(x, row + k, line || cross ? Wh : d < Edge + 10 ? N : X3, Z.Top); }
                    }
            for (int s = 0; s < 2; s++) { double nx, ny; Across(s, out nx, out ny); Line(s, EndX + nx * Edge, H - EndY - ny * Edge - High, EndX + nx * (Back + 1), H - EndY - ny * (Back + 1) - High, Wh); }
            for (int i = 0; i < paint.Length; i++) if (paint[i] > 0) Dot(i % W, i / W, (byte)(paint[i] - 1), top[i] ? Z.Top : paint[i] - 1 == R || paint[i] - 1 == X1 || paint[i] - 1 == N ? Z.Side : Z.Crowd);
        }
        /// <summary>Direction from the front of the grandstand to its back, at its end. Returns 0.</summary>
        int Across(int s, out double nx, out double ny) { Grounds.Corner b = park.Wall[s == 0 ? 2 : park.Wall.Length - 3]; double ex = EndX - Flip(s, b.X), ey = EndY - b.Y, l = Math.Sqrt(ex * ex + ey * ey); nx = -ey / l; ny = ex / l; return 0; }
        /// <summary>The open end of the grandstand on both sides: white posts and beams with grey crosses between them, one sees the lake through it. The seats and the roof are painted over it.</summary>
        void Steel(int deep, int high)
        {
            double nx, ny; const int Cells = 6, Up = 4;
            for (int s = 0; s < 2; s++) for (int pass = 0; pass < 2; pass++) for (int i = Across(s, out nx, out ny); i <= Cells; i++) for (int k = 0; k <= Up; k++)
                        {
                            double d0 = i * deep / (double)Cells, d1 = (i + 1) * deep / (double)Cells, h0 = k * high / (double)Up, h1 = (k + 1) * high / (double)Up; double x0 = EndX + 1 + nx * d0, x1 = EndX + 1 + nx * d1, y0 = H - EndY - ny * d0, y1 = H - EndY - ny * d1;
                            if (pass == 0) { if (i < Cells && k < Up) { Line(s, x0, y0 - h0, x1, y1 - h1, X3); Line(s, x0, y0 - h1, x1, y1 - h0, X3); } } else { if (k < Up) Line(s, x0, y0 - h0, x0, y0 - h1, Wh); if (i < Cells) Line(s, x0, y0 - h0, x1, y1 - h0, Wh); }
                        }
        }
        void Line(int s, double x0, double y0, double x1, double y1, byte ink) { int n = (int)Math.Ceiling(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0))); for (int i = 0; i <= n; i++) { int x = (int)Math.Round(x0 + (x1 - x0) * i / n), y = (int)Math.Round(y0 + (y1 - y0) * i / n); Put(s == 0 ? x : W - 1 - x, y, ink, Z.Top); } }
        /// <summary>Blue benches far away without a roof; a few people, a dark block behind the pitcher, and the man with the big drum.</summary>
        void Bleachers()
        {
            for (int x = BenchL; x < BenchR; x++) { int first = BenchTop(x), low = Ground(x); for (int y = first; y < low; y++) { int v = y - first; Dot(x, y, v == 0 || y >= low - 2 || x == BenchL || x == BenchR - 1 ? Wh : x >= 352 && x < 416 ? (v % 6 == 0 ? E : N) : v % 4 == 0 || x % 48 == 0 ? N : E, Z.Side); } }
            for (int k = 0; k < 44; k++) { int x = BenchL + 5 + k * 8, bench = (k * 5 + k / 7) % 7, y = BenchTop(x) + 2 + bench * 4; if (k % 3 == 1 || x > 344 && x < 420 || x > 252 && x < 300 || y + 4 > Ground(x) - 2) continue; Fill(x, y, x + 2, y + 1, B, Z.Side); Fill(x, y + 1, x + 2, y + 4, Wh, Z.Side); }
            // the drum from the front, the man behind it with his mallet up
            const int dx = 264, dy = 291; for (int y = -8; y <= 8; y++) for (int x = -8; x <= 8; x++) { int d = x * x + y * y; if (d <= 68) Dot(dx + 8 + x, dy + 8 + y, d > 52 ? K : d > 34 ? X1 : Wh, Z.Side); }
            Fill(dx + 19, dy - 3, dx + 24, dy - 1, K, Z.Side); Fill(dx + 19, dy - 1, dx + 24, dy + 3, B, Z.Side); Fill(dx + 17, dy + 3, dx + 25, dy + 13, Wh, Z.Side); Fill(dx + 18, dy + 13, dx + 25, dy + 16, K, Z.Side); for (int k = 0; k < 6; k++) Fill(dx + 11 + k, dy - 4 + k, dx + 13 + k, dy - 3 + k, k < 3 ? K : B, Z.Side); Fill(dx + 9, dy - 7, dx + 13, dy - 3, Wh, Z.Side);
        }
    }
}

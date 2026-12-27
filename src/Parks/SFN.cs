using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Candlestick Park, San Francisco, 1986: a closed ring of bare grey concrete with half empty orange-red seats; a wire fence one looks through, bare ground behind it, the crooked block of football seats in right field, red light masts round the rim and fog coming over it.</summary>
    public sealed class SFN : Grounds
    {
        public SFN()
        {
            Code = "SFN"; Name = "Candlestick Park"; double[] a = { -45, -34, -22, -11, 0, 11, 22, 34, 45 }, d = { 335, 349, 365, 388, 400, 388, 365, 349, 335 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 9, Behind.Seats, .25); Close();
        }
        /// <summary>Depth of the bare strip between the wire and the stand: a gap in left, a widening wedge in right, where the football seats stand in a straight line.</summary>
        public int Gap(double x) { return x < 424 ? 28 : Math.Max(26, (int)(720 - Back(x) - Front2(x))); }
        /// <summary>Row of the foot of the football seats.</summary>
        public static double Front2(double x) { return 306 + (x - 440) * .39; }
        // in centre field there is nothing but bare ground between the two stands, as far as the front of the upper deck
        public override double Floor(double x, double d)
        {
            if (x > 263 && (x < 439 || x < 462 && d > 34 + (x - 441) * .85)) return d < 53 ? 2 : 48 + (d - 53) * .78; double next = x < 300 ? Along(x, 126, 73, 138, 68, 162, 64, 186, 59, 198, 57, 216, 60, 240, 68, 263, 66) : Along(x, 462, 53.5, 492, 54, 504, 57, 516, 64, 534, 60, 546, 54, 582, 54, 600, 57, 612, 61, 624, 64, 636, 61, 642, 64);       // depth of the upper deck's front edge
            int gap = Gap(x) + (x < 180 || x > 228 && x < 300 ? 2 : 0); return d < gap ? 2 : d < next ? 12 + (d - gap) / 2 : 50 + (d - next) * .6;
        }
        /// <summary>A value that changes with the direction: pairs of x and value, straight between them.</summary>
        static double Along(double x, params double[] p) { int i = 2; while (i < p.Length - 2 && x > p[i]) i += 2; return p[i - 1] + (p[i + 1] - p[i - 1]) * Math.Max(0, Math.Min(1, (x - p[i - 2]) / (p[i] - p[i - 2]))); }
    }
    sealed class SFNPicture : ParkKit
    {
        // grass, white, night sky, orange-red seats, clay, black, grey concrete; yellow poles, bare tan ground, dark concrete and car parks, the red of plaques, masts and pads
        public SFNPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x10, 0x28, 0x37, 0x2D, 0x06 }) { Open(); }
        const int Block0 = 438, Block1 = 638;       // the football seats
        protected override bool Round { get { return true; } }
        protected override byte Shade { get { return X3; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        // bare wire under a dark rail, with light posts: one sees the ground behind; the mesh itself is too fine for the picture
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? K : x % 14 == 6 ? Wh : X2; }
        protected override void Backdrop()
        {
            // car parks all round, the bare hill over the left field side
            Hills(0, W, x => 316 + (int)(4 * Math.Sin((x & ~7) / 27.0)), H, X3, K); Hills(0, 330, x => 184 + (int)(((x & ~3) - 96) * ((x & ~3) - 96) / (x < 96 ? 700.0 : 1100.0)), 420, B, K);
        }
        protected override void Scenery()
        {
            foreach (int a in new int[] { -62, -36, -14, 14, 36, 62 }) Mast(a);
            // bare ground up to the stands, and the dark under the upper deck
            Edge(-45, 45, 0, 0, 62, 1, X2, 0); Edge(-180, 180, 30, 14, 34, 14, X3, 0);
            // the lower stand: at the foul lines close to the field, in left field behind the gap, with a red padded wall; none in right field
            Edge(-45, 5, 28, 8, 40, 8, X3, 0); Tier(-45, -10, 28, 54, 9, 19, 44); Edge(-45, -10, 28, 9, 2, 9, X4, 0); EndOf(-10, 28, 54, 9, 19);
            Edge(5, 45, 28, 0, 24, 1, X2, 0); foreach (int s in new int[] { -1, 1 }) Ring(s, 45, 0, 46, 6, 22, R, E, 0, 0);
            // the upper deck goes all the way round, under a lip of bare concrete
            Tier(-180, 180, 60, 86, 28, 41, 44); Edge(-180, 180, 58, 28, 2, 7, E, 5); Edge(-180, 180, 86, 45, 9, 5, E, 0);
            Empty(); Football(); Strip(); Children(); int[] w = { 494, 209, 44, 4, 640, 214, 104, 8, 578, 236, 66, 5, 716, 240, 74, 7, 652, 258, 44, 4, 740, 270, 46, 5, 236, 214, 58, 4, 176, 234, 48, 4 }; for (int i = 0; i < w.Length; i += 4) Wisp(w[i], w[i + 1], w[i + 2], w[i + 3]);
            BoardFrame(8, 8, K, false); Plaque("335", -42); Plaque("365", -22); Plaque("400", 0); Plaque("365", 22); Plaque("335", 42);
        }
        /// <summary>A light mast outside the rim: a group of red posts with a bank of lamps.</summary>
        void Mast(double angle) { int x, row; Seen(angle, 98, 44, out x, out row); int top = Math.Max(164, row - 34); for (int y = top; y < row + 24; y++) for (int i = 0; i < 3; i++) { Dot(x - 14 + i * 13, y, X4, Z.Far); Dot(x - 13 + i * 13, y, X4, Z.Far); } Lamps(x - 24, x + 24, top - 2, 2); }
        /// <summary>Most seats are empty; people sit in groups. Empty seats are no crowd: they do not blink at a home run.</summary>
        void Empty() { for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (zone[y * W + x] == (byte)Z.Crowd && !Taken(x, y)) Dot(x, y, y % 4 == 3 ? N : R, Z.Side); }
        static bool Taken(int x, int y) { int a = x >> 3, b = y >> 3; return (a * 5 + b * 3 + a * b + (a >> 2) * 3) % 8 < 3; }
        static readonly string[] Lines = { "BALL 2  STRIKE 1  OUT 2    SFN 5  NYN 3   CHN 4", "LAN 0  HOU 2    SLN 3  PIT 1    ATL 5  CIN 3" };
        /// <summary>The electronic board: a very long low strip on the lip of the upper deck in left field; it bends with the deck.</summary>
        void Strip()
        {
            int x, row, x0 = 0, x1 = 0, before = 0; int[] top = new int[W]; for (double a = -33; a <= -8; a += .25) { Seen(a, 58, 31, out x, out row); if (a == -33) { x0 = x; before = row; } for (int c = x1 == 0 ? x : x1 + 1; c <= x; c++) top[c] = before + (row - before) * (c - x1) / Math.Max(1, x - x1); if (x > x1) { x1 = x; before = row; } }
            for (int c = x0; c <= x1; c++) for (int y = -1; y < 17; y++) Dot(c, top[c] + y, y == -1 || y == 16 || c == x0 || c == x1 ? Wh : K, Z.Top); for (int i = 0; i < 2; i++) for (int k = 0; k < Lines[i].Length && x0 + 9 + k * 4 < x1; k++) Write(Lines[i].Substring(k, 1), x0 + 5 + k * 4, top[x0 + 6 + k * 4] + 2 + i * 7, i == 0 ? X1 : Wh, Z.Top);
        }
        /// <summary>A distance on a red plaque that hangs on the wire and follows its slope; small digits where it is steep.</summary>
        void Plaque(string s, double angle)
        {
            int at = Col(angle), to = at < 384 ? 1 : -1; for (int step = 0; step < 14; step++) for (int small = 0; small < 2; small++)
                {
                    int w = small == 0 ? 5 : 3, h = small == 0 ? 7 : 5, wide = s.Length * (w + 1) + 1, x0 = at + to * step - wide / 2; int[] row = new int[s.Length]; bool fits = x0 > park.LeftPole + 2 && x0 + wide < park.RightPole - 1; for (int k = 0; k < s.Length && fits; k++) { int lo = 0, hi = H; for (int i = 0; i < w; i++) { int c = x0 + 1 + k * (w + 1) + i, f = Foot(c); lo = Math.Max(lo, f - park.High(c) + 2); hi = Math.Min(hi, f - 1); } if (hi - lo < h) fits = false; row[k] = lo + (hi - lo - h + 1) / 2; }
                    if (!fits) continue; for (int c = x0; c < x0 + wide; c++) for (int y = Foot(c) - park.High(c) + 1; y < Foot(c); y++) Dot(c, y, X4, Z.Wall);
                    for (int k = 0; k < s.Length; k++) for (int y = 0; y < h; y++) for (int i = 0; i < w; i++) if ((small == 0 ? Big[s[k] - '0'][y * 5 + i] : Small[s[k] - '0'][y * 3 + i]) == '#') Dot(x0 + 1 + k * (w + 1) + i, row[k] + y, Wh, Z.Wall); return;
                }
        }
        /// <summary>The fold-out stand of the other sport: straight, crooked to the fence, on a plain grey front.</summary>
        void Football()
        {
            for (int x = Block0; x < Block1; x++) { int f = (int)SFN.Front2(x), t = f - 42; for (int y = t; y < f; y++) { int v = y - t; if (zone[y * W + x] == (byte)Z.Wall) break; bool crowd = Taken(x, y); Dot(x, y, v < 2 || x < Block0 + 2 || x >= Block1 - 2 ? Wh : v > 31 ? v == 32 ? Wh : E : (x - Block0) % 40 > 37 ? Wh : crowd ? Fan(x, y) : y % 4 == 3 ? N : R, crowd && v > 1 && v < 32 ? Z.Crowd : Z.Side); } }
        }
        static readonly string[] Boy = { "..##..", "..##..", ".####.", "#.##.#", "..##..", ".#..#.", "#...#." };
        /// <summary>Children wait behind the wire for a ball.</summary>
        void Children() { foreach (int x in new int[] { 160, 212, 246, 290, 326 }) { int row = Foot(x) - 26 + x % 3; for (int y = 0; y < 7; y++) for (int i = 0; i < 6; i++) if (Boy[y][x % 4 < 2 ? i : 5 - i] == '#') Dot(x + i, row + y, y < 2 ? K : y < 5 ? X4 : N, Z.Side); } }
        /// <summary>A long streak of fog, thin at its ends: grey, a little lighter in its middle, and one sees through its edges.</summary>
        void Wisp(int cx, int row, int half, int thick) { for (int x = cx - half; x < cx + half; x++) { double u = (x - cx) / (double)half, t = 1.5 * thick * (1 - u * u) * (.9 + .1 * Math.Sin(x / 13.0 + cx)); for (int y = (int)-t; y <= t; y++) { double r = Math.Abs(y) / Math.Max(1, t); bool odd = (x + row + y & 1) == 0; if (r < .34) Dot(x, row + y, odd ? Wh : E, Z.Far); else if (r < .7 ? odd : odd && (x >> 1 & 1) == 0) Dot(x, row + y, E, Z.Far); } } }
        /// <summary>One deck on a side of the field, -1 left, 1 right, from its end in the outfield round to behind home: front edge with its shadow, rows of people, the end.</summary>
        void Ring(int s, double from, double d0, double d1, double h0, double h1, byte seats, byte front, int face, int shade) { double a = s < 0 ? -180 : from, b = s < 0 ? -from : 180; Tier(a, b, d0, d1, h0, h1, 44, seats); if (face > 0) Edge(a, b, d0, h0, 2, face, front, shade); EndOf(s * from, d0, d1, h0, h1); }
    }
}

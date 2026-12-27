using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Veterans Stadium, Philadelphia, 1986: artificial turf; an even fence of twelve feet, wood below and clear plastic above, the bullpens behind it in left and right field, a few rows of seats between them.</summary>
    public sealed class PHI : Grounds
    {
        public PHI()
        {
            Code = "PHI"; Name = "Veterans Stadium"; double[] a = { -45, -40.5, -36, -31.5, -27, -20, -13, -6.5, -3, 0, 3, 6.5, 13, 20, 27, 31.5, 36, 40.5, 45 }, d = { 330, 341, 352, 362, 371, 385, 396, 405, 407.4, 408, 407.4, 405, 396, 385, 371, 362, 352, 341, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 12, a[i] < -27 || a[i] >= 27 ? Behind.Pen : Behind.Seats, .35); Close();
        }
        /// <summary>Behind the fence the bullpens or the low seats, then the concrete front of the big stands.</summary>
        public override double Floor(double x, double d)
        {
            double w = Math.Abs(x - HomeX), ring = Along(w, 66, 15, 126, 16, 150, 17.5, 186, 18, 210, 20, 234, 21.5, 246, 22.5, 258, 26), next = Along(w, 72, 31.5, 102, 33.5, 126, 34, 150, 36, 174, 37, 186, 38, 198, 41, 210, 43, 234, 47, 246, 50, 258, 55);       // depth of the two decks' front edges
            return d >= next ? 78 + (d - next) * (1 - w / 520) : d >= ring ? 37.5 + (d - ring) * .55 : Wall[Stretch(x)].Back == Behind.Pen ? d < ring - 4 ? 2 : 27 : 20.5 + d * .5;
        }
        /// <summary>A value that changes with the direction: pairs of x and value, straight between them.</summary>
        static double Along(double x, params double[] p) { int i = 2; while (i < p.Length - 2 && x > p[i]) i += 2; return p[i - 1] + (p[i + 1] - p[i - 1]) * Math.Max(0, Math.Min(1, (x - p[i - 2]) / (p[i] - p[i - 2]))); }
    }
    sealed class PHIPicture : RoundBowl
    {
        // turf, white, night sky, red, brown, black, dark green; yellow, orange, bare concrete, pale yellow
        const byte Yellow = X1, Orange = X2, Bare = X3, Pale = X4;
        public PHIPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x0B, 0x28, 0x27, 0x10, 0x38 }) { Open(); }
        protected override int PenWall { get { return 0; } }
        bool Pen(int x) { return park.Wall[park.Stretch(x)].Back == Grounds.Behind.Pen; }
        /// <summary>The fence: green wood, on it clear panes between posts; behind them the bullpens, or the dark sheet in front of the low seats.</summary>
        protected override byte Face(int x, int up, int high, int i) { int step = Math.Max(1, Foot(x < 384 ? x - 1 : x + 1) - Foot(x)); return up >= high - 2 || up <= 10 && up > 10 - step || up > 10 && Math.Abs(x - 384) % 24 == 12 ? Wh : up < 10 ? E : Pen(x) ? G : K; }
        protected override void Scenery()
        {
            Ribbon(24, 48, -4, 16, 0, 0, Z.Flat, (s, t, x, y) => G);
            // the colours of autumn, one for every level: brown only beside the field, then red, orange, and yellow at the very top; right behind the fence a few rows of red ones
            Bank(60, 180, 0, 16, 5, 13, B); Ribbon(47, 60, 0, 16, 5, 13, Z.Wall, (s, t, x, y) => Bare);
            Bank(0, 180, 17, 30, 37, 43, R); Ribbon(0, 180, 30, 43, 46, 52, Z.Crowd, Mixed(Orange, R, 60)); Ribbon(0, 180, 43, 56, 54, 61, Z.Crowd, Mixed(Pale, Orange, 60));
            Front(0, 180, 16, 36, 2, 7, Bare, 3); Ribbon(24, 49, 16, 16.1, 0, 30, Z.Wall, (s, t, x, y) => Bare); Bank(0, 27, 0, 16, 20, 27, R); Ribbon(27, 27.6, 0, 16, 20, 27, Z.Top, (s, t, x, y) => Wh); Front(0, 180, 30, 45, 2, 3, Bare, 2); Front(0, 180, 43, 53, 1, 1, N, 1);
            // new in 1986: the glass boxes all round the rim, over them the edge of the roof with its lamps
            Ribbon(0, 180, 56, 58, 61, 70, Z.Top, (s, t, x, y) => t < .12 || t > .88 || Mod(s, 13) < 2 ? Wh : K); Ribbon(0, 180, 58, 62, 70, 75, Z.Far, (s, t, x, y) => t < .3 ? Bare : Mod(s, 7) < 4.4 ? Wh : K);
            // two boards on top of the upper deck, between them the bell
            foreach (int x in new int[] { 232, 456 }) { LampBoard(x, 196, x + 80, 236, K, Yellow); Fill(x, 196, x + 80, 197, Wh, Z.Far); Fill(x, 235, x + 80, 236, Wh, Z.Far); }
            BoardFrame(8, 1, K, false); Bell(384, 198); Star(600, 262);
            // the green of the bullpens rises over the fence without steps
            int[] green = new int[W]; for (int x = Left; x <= Right; x++) { int top = Foot(x) - park.High(x); while (green[x] < 40 && art[(top - 1 - green[x]) * W + x] == G) green[x]++; }
            for (int x = 114; x <= W - 114; x++) if (Pen(x)) { int sum = -12, top = Foot(x) - park.High(x); for (int k = -9; k < 10; k++) sum += green[x + k]; for (int k = 0; k < Math.Max(green[x], sum / 19); k++) Dot(x, top - 1 - k, k < sum / 19 ? G : Bare, k < sum / 19 ? Z.Flat : Z.Wall); }
            foreach (int s in new int[] { -25, 0, 25 }) Figures(s == 0 ? "408" : "371", Col(s), s == 0 ? 2 : 3, s != 0, Wh, E);
        }
        static readonly int[] Half = { 4, 6, 7, 8, 8, 8, 9, 9, 9, 9, 9, 10, 10, 11, 11, 12, 13, 15, 16, 16 };
        /// <summary>The bell with its yoke, its waist, its lip and the crack.</summary>
        void Bell(int cx, int row)
        {
            // a dark line round it, so that it stands clear of the lamps and the seats behind
            for (int y = -2; y < 5; y++) for (int x = -14; x < 14; x++) if (y < 4 || x >= -4 && x < 4) Lay(cx + x, row + y, K, Z.Far); for (int y = -2; y < Half.Length; y++) { int w = Half[Math.Max(0, y)] + 2; for (int x = -w; x < w; x++) Lay(cx + x, row + 5 + y, K, Z.Far); }
            for (int y = 0; y < 5; y++) for (int x = -12; x < 12; x++) if (y < 3 && x > -12 + y || x >= -2 && x < 2) Lay(cx + x, row + y, y == 0 ? Bare : Bare, Z.Far);
            for (int y = 0; y < Half.Length; y++) for (int x = -Half[y]; x < Half[y]; x++) Lay(cx + x, row + 5 + y, (x == 2 + (y >> 1 & 1) || x == 3 && y > 14) && y > 7 ? K : (x == -Half[y] + 2 || x == -Half[y] + 3) && y > 1 && y < 15 ? Wh : x < -1 || y == 16 ? Orange : B, Z.Far);
        }
        /// <summary>Where the longest homer came down: a plain star on a tunnel of the upper deck.</summary>
        void Star(int x0, int row) { Fill(x0, row, x0 + 16, row + 16, K, Z.Top); string[] s = { ".......##.......", ".......##.......", "......####......", "..############..", "...##########...", "....########....", "....########....", "...####..####...", "...##......##..." }; for (int y = 0; y < s.Length; y++) for (int x = 0; x < 16; x++) if (s[y][x] == '#') Dot(x0 + x, row + 3 + y, Yellow, Z.Top); }
    }
}

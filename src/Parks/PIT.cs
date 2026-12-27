using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Three Rivers Stadium, Pittsburgh, 1986: artificial turf, a plain blue wooden fence ten feet high in one even curve in front of a perfectly round bowl.</summary>
    public sealed class PIT : Grounds
    {
        public PIT()
        {
            Code = "PIT"; Name = "Three Rivers Stadium"; double[] a = { -45, -41, -37, -32, -27, -20, -13, -6.5, -3, 0, 3, 6.5, 13, 20, 27, 32, 37, 41, 45 }, d = { 335, 345, 355, 366, 375, 386, 394, 398.5, 399.8, 400, 399.8, 398.5, 394, 386, 375, 366, 355, 345, 335 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 10, a[i] < -37 || a[i] >= 37 ? Behind.Pen : Behind.Seats, .35); Close();
        }
        /// <summary>Behind the red seats, where the round bowl comes near, stands its wall with the three gold rows of the club level on top, right above it begins the upper deck (PITModel).</summary>
        public override double Floor(double x, double d)
        {
            double low = base.Floor(x, d), edge = x < HomeX ? 108 - x : x - 660; if (edge > -5) low = d < edge * 2.6 ? 2 : 16 + d * .28;        // the bullpens in the corners, behind and beside them the seats
            double u = Math.Abs(x - HomeX), n = d - 30.7 - .02 * u - .0037 * Math.Pow(Math.Max(0, u - 200), 2); if (n <= 0) return low;
            return Math.Max(low, (n < 3 ? 22.5 + n * 6 : n < 8 ? 40.5 + (n - 3) * .3 : n < 10.5 ? 42 + (n - 8) * 4.8 : 54 + (n - 10.5) * .76) / .6682);
        }
    }
    sealed class PITPicture : RoundBowl
    {
        // turf, white, night sky, red, earth, black, blue; yellow bulbs, gold and dark orange seats, bare concrete
        const byte Bulb = X1, Gold = X2, Pale = X3, Bare = X4;
        public PITPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x11, 0x28, 0x27, 0x38, 0x10 }) { Open(); }
        protected override int PenWall { get { return 0; } }
        /// <summary>Rows of empty seats, here and there somebody in them. Not zone Crowd: seats do not blink at a home run.</summary>
        byte Empty(double s, double t, int rows, byte seat, byte other, int people) { if (Mod(s + 29, 58) < 2) return Bare; double v = t * rows; if (v - Math.Floor(v) < .34) return N; int n = (int)Math.Floor(s / 1.4), k = (n * 7919 + (int)v * 104729 ^ n * (int)v * 31) & 0xFF; return k < people ? Wh : ((int)v & 1) == 0 ? seat : other; }
        protected override void Scenery()
        {
            // red seats behind the fence; the club level: bare concrete, its windows, a few gold rows; the huge upper deck, gold in front and dark orange above, most of its seats empty
            Bank(0, 180, -4, 24, 10, 23, R);
            Ribbon(0, 180, 26, 32, 33, 37, Z.Side, (s, t, x, y) => Empty(s, t, 3, Gold, Pale, 14)); Front(0, 180, 24, 32, 2, 9, Bare, 2); Ribbon(0, 180, 24, 24.2, 25, 30, Z.Top, (s, t, x, y) => Mod(s, 10) < 7.6 ? K : Leave);
            Ribbon(0, 180, 32, 43, 42, 47, Z.Side, (s, t, x, y) => Empty(s, t, 4, Gold, Pale, 16)); Ribbon(0, 180, 43, 67, 47, 59, Z.Side, (s, t, x, y) => Empty(s, t, 8, R, Gold, 10)); Front(0, 180, 32, 42, 2, 4, Bare, 3);
            // the rim: concrete, on it a string of lamps
            Front(0, 180, 67, 60, 4, 3, Bare, 0); Ribbon(0, 180, 71, 72, 63, 67, Z.Far, (s, t, x, y) => Mod(s, 7) < 3.6 && t > .2 && t < .85 ? Wh : K);
            // the board of 1983 at the very top: the picture in colours, beside it the letters
            BoardFrame(8, 8, K, false); Video(256, 216);
            foreach (int s in new int[] { -27, 0, 27 }) Figures(s == 0 ? "400" : "375", Col(s), s == 0 ? 4 : 3, false, Wh, E);
        }
        static readonly string[] Batter = { "......ww......b.", ".....wwww....b..", ".....bbb....b...", ".....bbb...b....", "....wwwww.b.....", "...wwwwwwww.....", "...wwwwww.......", "....wwwww.......", "....wwww........", "....wwwww.......", "...www.www......", "...ww...ww......", "..ww.....ww.....", "..ww.....ww.....", ".www.....www...." };
        void Video(int x0, int row)
        {
            Fill(x0, row, x0 + 56, row + 56, K, Z.Far); Fill(x0, row, x0 + 56, row + 1, Wh, Z.Far); Fill(x0, row, x0 + 1, row + 56, Wh, Z.Far); Fill(x0, row + 55, x0 + 56, row + 56, Wh, Z.Far); Fill(x0 + 8, row + 8, x0 + 48, row + 30, E, Z.Far); Fill(x0 + 8, row + 30, x0 + 48, row + 48, G, Z.Far);
            for (int y = 0; y < Batter.Length; y++) for (int x = 0; x < 16; x++) if (Batter[y][x] != '.') Fill(x0 + 12 + x * 2, row + 14 + y * 2, x0 + 14 + x * 2, row + 16 + y * 2, Batter[y][x] == 'w' ? Wh : B, Z.Far);
        }
    }
}

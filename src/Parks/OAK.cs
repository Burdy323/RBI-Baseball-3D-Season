using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Oakland-Alameda County Coliseum, 1986: a round bowl of three decks that stops at the poles; the outfield is open: two low blocks of benches, a grass slope with trees, two long black boards on white posts, and the brown-green hills.</summary>
    public sealed class OAK : Grounds
    {
        public OAK()
        {
            Code = "OAK"; Name = "Oakland-Alameda County Coliseum"; double[] a = { -45, -38, -34, -28, -22.5, -11, -6, 0, 6, 11, 22.5, 28, 34, 38, 45 }, d = { 330, 348, 356, 365, 372, 390, 391.3, 397, 391.3, 390, 372, 365, 356, 348, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 8, i == 0 || i == 6 || i == 7 || i > 12 ? Behind.Open : Behind.Seats, .38); Close();
        }
        // in the gaps between the bowl and the benches, and in dead centre, the ground rises gently; behind the last bench (deeper towards the poles) lies the grass slope
        public override double Floor(double x, double d) { double w = Math.Abs(x - HomeX); if (w < 72 && d > (w - 50) * 2.1) return Math.Min(40, 2 + d / 2); double last = 44 + Math.Max(0, Math.Abs(x - 389) - 215) * .25; return d > last ? Math.Min(24.7 + (d - last) * .42, High(x) + d / 2) : High(x) + d / 2; }
    }
    sealed class OAKPicture : ParkKit
    {
        // grass, white, night sky, orange seats, dry grass and dirt, black, dark green fence; yellow numbers and poles; olive hills and upper seats, concrete, red
        public OAKPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x27, 0x17, 0x0F, 0x0B, 0x28, 0x18, 0x10, 0x16 }) { Open(); }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        // the far range; low behind the board, where the cartridge's flags need clear sky
        static double Ridge(int x) { return Math.Max(217 - Math.Max(0, Math.Abs(x - 384) - 66) * .4, 222 - 6 * Math.Sin((x + 30) / 58.0) - 3 * Math.Sin(x / 23.0 + 1) - 7 * Math.Exp(-(x - 540) * (x - 540) / 9000.0)); }
        // the slopes in front of the far range: middle, top, width; by turns olive and brown, the nearest first
        static readonly int[] Slope = { 60, 300, 52, 214, 292, 46, 330, 270, 40, 452, 272, 44, 566, 286, 52, 706, 296, 50, 128, 268, 40, 282, 240, 34, 396, 246, 40, 486, 238, 36, 634, 262, 44, 230, 246, 40, 548, 246, 40, 20, 262, 46, 748, 260, 40 };
        /// <summary>Upper edge of the grass slope behind the benches.</summary>
        int Bank(int x) { int c = Math.Max(Left, Math.Min(Right, x)); return Math.Max(Foot(c) - 74, 266 + Math.Abs(x - 384) / 12); }
        protected override void Backdrop()
        {
            for (int x = 0; x < W; x++)
            {
                int crest = (int)Ridge(x); for (int y = crest; y < 480; y++)
                {
                    byte c = E; for (int i = 0; i < Slope.Length; i += 3) { double u = (x - Slope[i]) / (double)Slope[i + 2]; int t = Math.Max(crest + 7, Slope[i + 1] + (int)(10 * u * u)); if (y < t) continue; c = y < t + 1 ? E : (i / 3 & 1) == 0 ? X2 : B; break; } Behind(x, y, c);
                }
            }
            for (int i = 0; i < Homes.Length; i += 2) Home(Homes[i], Homes[i + 1]);
            // gum trees, then the row of round trees and the wooden fence on top of the grass slope
            for (int i = 0; i < Gum.Length; i += 3) GumTree(Gum[i], Gum[i + 1], Gum[i + 2]);
            for (int c = 8; c < W; c += 18) Crown(c, Bank(c) - 5, 7 + c * 5 % 3);
            for (int x = 0; x < W; x++) { int top = Bank(x); bool steep = Math.Abs(Bank(x + 2) - Bank(x - 2)) > 3; for (int y = top - 4; y < H; y++) Behind(x, y, y >= top ? G : steep || x % 7 == 0 || y == top - 4 || y == top - 2 ? B : art[y * W + x]); }
            foreach (int s in new int[] { 0, 1 }) Trees(s * (W - 100), 100 + s * (W - 100), x => 500, H, G, K);       // outside the bowl
        }
        static readonly int[] Homes = { 238, 254, 518, 252, 30, 276, 70, 312, 726, 276, 690, 310 };
        /// <summary>A house far away on the hills.</summary>
        void Home(int x0, int row) { for (int y = 0; y < 9; y++) for (int x = 0; x < 12; x++) if (y > 3 || x >= 5 - y - y / 2 && x <= 6 + y + y / 2) Behind(x0 + x, row + y, y < 4 ? K : (x == 2 || x == 3 || x == 8 || x == 9) && (y == 5 || y == 6) ? K : Wh); }
        void Crown(int cx, int cy, int r) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r + 2) Behind(cx + x, cy + y, y < 1 && x * x + y * y > (r - 1) * (r - 1) ? K : G); }
        static readonly int[] Gum = { 266, 240, 0, 288, 226, 2, 304, 244, 1, 466, 242, 1, 482, 224, 2, 502, 238, 0, 128, 306, 1, 640, 308, 2 };
        /// <summary>A gum tree: a pale bare trunk with loose tufts, higher than wide.</summary>
        void GumTree(int x, int row, int kind)
        {
            for (int y = row + 6; y < Math.Min(row + 60, Bank(x) - 4); y++) { Behind(x, y, Wh); Behind(x + 1, y, E); }
            int[] t = kind == 0 ? new int[] { 0, 4, 6, -5, 11, 5, 5, 15, 6 } : kind == 1 ? new int[] { 1, 4, 7, -6, 13, 6, 6, 18, 6, -4, 24, 5 } : new int[] { -1, 5, 8, 7, 13, 6, -7, 18, 7, 5, 27, 6 };
            for (int i = 0; i < t.Length; i += 3) { int r = t[i + 2]; for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) if (u * u + v * v * 2 <= r * r + 1) Behind(x + t[i] + u, row + t[i + 1] + v, v * 2 > r - 1 || u > r - 2 ? E : G); }
        }
        protected override void Scenery()
        {
            foreach (int s in new int[] { -1, 1 })
            {
                // the long board high on the slope, behind it the very tall light standard on four white poles
                int cx = 384 + s * 208, x0 = cx - 56, x1 = cx + 56; for (int i = 0; i < 4; i++) for (int y = 192; y < 300; y++) { Behind(cx - 20 + i * 13, y, Wh); Behind(cx - 19 + i * 13, y, Wh); } Lamps(cx - 32, cx + 32, 168, 3);
                Bulbs(x0, 262, x1, 294, s < 0 ? Line9 : Messages); foreach (int k in new int[] { x0 + 8, x0 + 40, x0 + 70, x1 - 10 }) for (int y = 294; y < Bank(k) + 14; y++) { Dot(k, y, Wh, Z.Far); Dot(k + 1, y, Wh, Z.Far); }
                // a tall flagpole beside the middle, a row of small flags at the foot of the slope
                Flag(384 + s * 84, 196, 292, s < 0, 18, 11, s < 0 ? X4 : X1, s < 0 ? Wh : X1, s < 0); for (int i = 0; i < 7; i++) { int px = 384 + s * (100 + i * 9), foot = Foot(px) - 38; for (int y = foot - 24; y < foot; y++) Dot(px, y, Wh, Z.Far); for (int y = 0; y < 6; y++) for (int u = 1; u < 7; u++) Dot(px + s * u, foot - 24 + y, i % 3 == 0 ? X4 : i % 3 == 1 ? X1 : Wh, Z.Far); }
                // benches on a concrete base with a concrete wall behind them
                double a = s < 0 ? -38 : 6, b = s < 0 ? -6 : 38; Tier(a, b, 0, 25, 7, 17, 44); Edge(a, b, 25, 17, 3, 4, X3, 0); EndOf(s * 38, 0, 28, 7, 18);
                // the bowl: orange below, dark green and olive above, bare concrete in front of each deck
                Ring(s, 43, 0, 34, 6, 16, R, X3, 0, 0); Ring(s, 45, 34, 56, 18, 28, X2, X3, 5, 5); Ring(s, 48, 56, 88, 32, 48, E, X3, 5, 5); Edge(s < 0 ? -180 : 48, s < 0 ? -48 : 180, 88, 48, 2, 3, X3, 0);
                // the bullpens lie open in the wide foul ground: two mounds on either side
                for (int i = 0; i < 2; i++) { int mx = 168 + i * 26, my = 530 + i * 13; for (int y = -5; y < 6; y++) for (int u = -12; u < 13; u++) if (u * u + y * y * 5 < 140) Dot(s < 0 ? mx + u : W - 1 - mx - u, my + y, y == 0 && u > -3 && u < 3 ? Wh : B, Z.Flat); }
            }
            // dark green boxes in the gap behind the pitcher
            int e0 = Col(-6), e1 = Col(6); for (int k = e0; k < e1; k++) for (int y = 288; y < Foot(k) - park.High(k); y++) Dot(k, y, y == 288 || (k - e0) % ((e1 - e0) / 4) == 0 ? K : E, Z.Wall);
            BoardFrame(8, 8, K, true); Posts(328, 440, 272, 288, Wh);
            foreach (int s in new int[] { -1, 1 }) { Dist("330", s * 41, X1); Dist("375", s * 22.5, X1); } Dist("400", 0, X1);
        }
        static readonly string[] Line9 = { "      123 456 789  R H E", "", "VIS   010 002 0    3 7 0", "0AK   200 000 1    3 8 1" }, Messages = { "CAL 3   NYA 1   SEA 4  F", "TEX 5   DET 6   CHA 2", "CLE 2   MIL 0   KCA 1  7", "TOR 7   BAL 2   MIN 5" };
        /// <summary>One of the two long boards of electric bulbs, with a white frame.</summary>
        void Bulbs(int x0, int row0, int x1, int row1, string[] text) { Fill(x0, row0, x1, row1, Wh, Z.Far); Fill(x0 + 1, row0 + 1, x1 - 1, row1 - 1, K, Z.Far); for (int i = 0; i < text.Length; i++) Write(text[i], x0 + 8, row0 + 4 + i * 6 + (i > 1 ? 1 : 0), Wh, Z.Far); }
        /// <summary>A distance painted on the face of the wall in a direction: every digit follows the slope; large, or small where the wall is steep. Never beyond the face; if it does not fit there, the next columns towards centre field are tried.</summary>
        void Dist(string s, double angle, byte ink)
        {
            int at = Col(angle), to = at < 384 ? 1 : -1; for (int step = 0; step < 14; step++) for (int small = 0; small < 2; small++)
                {
                    int w = small == 0 ? 5 : 3, h = small == 0 ? 7 : 5, x0 = at + to * step - s.Length * (w + 1) / 2; int[] row = new int[s.Length]; bool fits = x0 > park.LeftPole + 3 && x0 + s.Length * (w + 1) < park.RightPole - 2; for (int k = 0; k < s.Length && fits; k++) { int lo = 0, hi = H; for (int i = 0; i < w; i++) { int c = x0 + k * (w + 1) + i, f = Foot(c); lo = Math.Max(lo, f - park.High(c) + 2); hi = Math.Min(hi, f); } if (hi - lo < h + small) fits = false; row[k] = lo + (hi - lo - h + 1) / 2; }
                    if (fits) { for (int k = 0; k < s.Length; k++) for (int y = 0; y < h; y++) for (int i = 0; i < w; i++) if ((small == 0 ? Big[s[k] - '0'][y * 5 + i] : Small[s[k] - '0'][y * 3 + i]) == '#') Dot(x0 + k * (w + 1) + i, row[k] + y, ink, Z.Wall); return; }
                }
        }
        /// <summary>One deck on a side of the field, -1 left, 1 right, from its end in the outfield round to behind home: front edge with its shadow, rows of people, the end.</summary>
        void Ring(int s, double from, double d0, double d1, double h0, double h1, byte seats, byte front, int face, int shade) { double a = s < 0 ? -180 : from, b = s < 0 ? -from : 180; Tier(a, b, d0, d1, h0, h1, 44, seats); if (face > 0) Edge(a, b, d0, h0, 2, face, front, shade); EndOf(s * from, d0, d1, h0, h1); }
    }
}

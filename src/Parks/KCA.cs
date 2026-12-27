using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Royals Stadium, Kansas City, 1986: a perfectly round fence, twelve feet high all the way; behind it no seats, but a grass slope, the fountains in right centre field and the board in the shape of a shield with a crown.</summary>
    public sealed class KCA : Grounds
    {
        public KCA()
        {
            Code = "KCA"; Name = "Royals Stadium"; double[] a = { -45, -38, -30, -24, -16, -8, 0, 8, 16, 24, 30, 38, 45 }, d = { 330, 351, 372, 385, 399, 407, 410, 407, 399, 385, 372, 351, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 12, Behind.Open, .42); Close();
        }
        // Behind the fence as in the 3D park (KCAModel): seats on top of the wall at both poles, the bullpens, the slope with its crest, in right centre the two basins of the water works.
        public override double Floor(double x, double d)
        {
            double wx = (x - HomeX) * FeetX, wz = (Back(x) + d - HomeY) * FeetZ, a = Math.Atan2(wx, wz) * 180 / Math.PI, b = Math.Abs(a); if (b > 38) return 20 + (x < 105 || x > 663 ? d * .1 : d / 2);
            double r = 0; for (int i = 0; i + 1 < Wall.Length; i++) { double x0 = (Wall[i].X - HomeX) * FeetX, z0 = (Wall[i].Y - HomeY) * FeetZ, x1 = (Wall[i + 1].X - HomeX) * FeetX, z1 = (Wall[i + 1].Y - HomeY) * FeetZ, c0 = x0 * wz - z0 * wx, c1 = x1 * wz - z1 * wx; if (c0 <= 0 && c1 >= 0 && c1 - c0 > 1e-9) { double t = c0 / (c0 - c1), px = x0 + (x1 - x0) * t, pz = z0 + (z1 - z0) * t; r = Math.Sqrt(px * px + pz * pz); break; } }
            double f = Math.Max(0, Math.Sqrt(wx * wx + wz * wz) - r); if (b > 30.4 && f < 74) return 0; if (a > 6.8 && a < 27.6 && f > 9 && f < 38) return (f < 24 ? 14.2 : 23.4) / .6682;
            double u = Math.Min(1, b / 31), q = Math.Max(0, Math.Min(1, (b - 27.8) / 2.6)); return Math.Min(22 + 11 * (1 - u * u * u * u) - 9 * q * q * (3 - 2 * q), 4 + f * .598) / .6682;
        }
    }
    sealed class KCAPicture : ParkKit
    {
        // turf, white, night sky, orange seats, earth, black, green fence; its dark strip; red track and top deck, gold second deck; yellow poles
        public KCAPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x0C, 0x27, 0x17, 0x0F, 0x1B, 0x0B, 0x16, 0x37, 0x28 }) { Open(); }
        // upper edge of the grass: highest in centre field, it comes down to the fence before both stands
        int Slope(int x) { double u = (x - 384) / 250.0; return Foot(x) - park.High(Math.Max(Left, Math.Min(Right, x))) - (int)(30 * (1 - u * u)); }
        protected override bool Round { get { return true; } }
        protected override byte Track(int x) { return X2; }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? Wh : up >= high - 11 ? X1 : E; }
        protected override void Poles() { Pole(park.LeftPole, 90, X4); Pole(park.RightPole, 90, X4); }
        protected override void Backdrop()
        {
            Hills(0, W, x => 258 + (int)(6 * Math.Sin(x / 47.0) + 4 * Math.Sin(x / 19.0)), H, G, K); Trees(0, W, x => 272 + (x - 384) * (x - 384) / 2600, H, G, K);
            for (int x = 135; x < 634; x++) for (int y = Slope(x); y < Foot(x); y++) Dot(x, y, y < Slope(x) + 1 && Foot(x) - park.High(x) - y > 7 ? Wh : G, Z.Flat);
        }
        protected override void Scenery()
        {
            // three decks to the poles, one colour in front of each
            Tower(8, 224, 4, 4, 1, 470); Tower(728, 224, 4, 4, 1, 470);
            foreach (int s in new int[] { -1, 1 })
            {
                Deck3(s, 40, 0, 34, 6, 16, R); Deck3(s, 44, 34, 54, 17, 26, X3); Deck3(s, 47, 54, 90, 27, 45, X2);
                Line3(s, 44, 34, 17); Line3(s, 47, 54, 27); if (s < 0) Edge(-180, -47, 90, 45, 2, 3, N, 0); else Edge(47, 180, 90, 45, 2, 3, N, 0);
            }
            // the water: upper basin with its fall, the lower pools, the jets
            for (int x = 410; x < 584; x++)
            {
                int up = Slope(x) + 6, low = Foot(x) - park.High(x); for (int y = up; y < low; y++) { int v = y - up; byte c = v < 4 ? E : v < 14 ? ((x * 5 + y * 3) % 7 < 3 ? E : Wh) : v < 16 ? N : (x + y * 2) % 13 == 0 ? Wh : E; Dot(x, y, c, Z.Far); }
            }
            for (int i = 0; i < 12; i++) { int x = 418 + i * 14, h = i % 3 == 1 ? 34 : 22, foot = Slope(x) + 8; for (int v = 0; v < h; v++) { int w = v > h - 5 ? 2 : v > h / 2 ? 1 : 0; for (int u = -w; u <= w; u++) if ((u + v & 1) == 0 || w == 0) Dot(x + u, foot - v, Wh, Z.Far); } foreach (int s in new int[] { -1, 1 }) for (int v = 0; v < h * 2 / 3; v += 2) Dot(x + s * (3 + v / 8), foot - h + 3 + v, Wh, Z.Far); }
            foreach (int s in new int[] { -1, 1 }) for (int i = 0; i < 3; i++) for (int y = 196; y < 292; y++) Behind(383 + s * (92 + i * 6), y, Wh);       // three tall white poles on each side of the board
            // the shield with its crown
            BoardFrame(16, 2, K, false); for (int y = 272; y < 296; y++) { int half = 80 * (296 - y) / 24; for (int x = 384 - half; x < 384 + half; x++) Dot(x, y, x < 385 - half || x > 382 + half ? Wh : K, Z.Far); }
            for (int x = 304; x < 464; x++) { int u = Math.Abs((x - 304) % 32 - 16); for (int y = 208 + 14 - u; y < 222; y++) Dot(x, y, y > 218 ? Wh : R, Z.Far); }
            for (int x = 304; x < 465; x += 32) Fill(x - 2, 204, x + 2, 208, Wh, Z.Far);
            
            foreach (int s in new int[] { -1, 1 }) { Sign("330", 384 + s * 262, 5, Wh, Leave); Sign("385", Col(s * 24), 10, Wh, X1); Sign("410", Col(s * 8), 10, Wh, X1); }
        }
        void Deck3(int s, double from, double d0, double d1, double h0, double h1, byte seats) { if (s < 0) Tier(-180, -from, d0, d1, h0, h1, 48, seats); else Tier(from, 180, d0, d1, h0, h1, 48, seats); EndOf(s * from, d0, d1, h0, h1); }
        void Line3(int s, double from, double d, double h) { if (s < 0) Edge(-180, -from, d, h, 3, 5, R, 5); else Edge(from, 180, d, h, 3, 5, R, 5); }
    }
}

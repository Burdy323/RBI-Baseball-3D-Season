using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Tiger Stadium, Detroit, 1986: a closed box of two decks close to the field; straight walls and a deep centre between two sudden corners; in right field the upper deck hangs ten feet over the grass; the flagpole stands in play.</summary>
    public sealed class DET : Grounds
    {
        public DET()
        {
            Code = "DET"; Name = "Tiger Stadium"; double[] a = { -45, -30, -23.7, -13.2, -7.2, 0, 4.5, 6.5, 16.5, 30, 45 }, d = { 340, 352, 365, 400, 430, 425, 427, 415, 370, 336, 325 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 9, Behind.Seats, .42); Close();
        }
        /// <summary>The first rows sit behind the wire on top of the pads. Farther back, in right field already above the wall, a ball meets the upper deck first; in between the height climbs quickly from one deck to the other, so that a low ball still comes down under the upper deck (DETModel).</summary>
        public override double Floor(double x, double d)
        {
            double t = Deep(x, d), a = Math.Atan2((x - HomeX) * FeetX, (Back(x) + d - HomeY) * FeetZ) * 180 / Math.PI, low = 5.4 + .41 * Math.Max(0, t - 1.7); bool right = x - HomeX > 108 + 1.2 * d - .007 * Math.Pow(Math.Max(0, d - 20), 2); double from = right ? 5 : 20.5, up = right ? 29 + .4242 * (t + 7.6) : 29 + (a < -15 ? .576 : .485) * (t - 20);
            return (low + (up - low) * Math.Max(0, Math.Min(1, (t - from) / 4.5))) / .6682;
        }
        /// <summary>Depth behind the wall in the units of the model (ParkModel.Round: along a slanting wall they are shorter); at a bend the nearer stretches count too, as the rows of seats run on parallel there.</summary>
        double Deep(double x, double d)
        {
            double far = 0; int s = Stretch(x); for (int i = Math.Max(0, s - 1); i <= Math.Min(Wall.Length - 2, s + 1); i++) { double dx = (Wall[i + 1].X - Wall[i].X) * FeetX, dz = (Wall[i + 1].Y - Wall[i].Y) * FeetZ, n = Math.Sqrt(dx * dx + dz * dz); far = Math.Max(far, ((Back(x) + d - Wall[i].Y) * FeetZ * dx - (x - Wall[i].X) * FeetX * dz) / n / Math.Max(.85, Math.Min(1.3, 1.367 * dx / n))); } return far;
        }
    }
    sealed class DETPicture : ParkKit
    {
        // grass, white, night sky, orange, earth, black, deep blue; yellow poles, light blue rail and deck fronts, blue seats, red for the flag
        public DETPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x26, 0x17, 0x0F, 0x01, 0x28, 0x21, 0x11, 0x16 }) { Open(); }
        const int Pad = 9, RoofL = -15, RoofR = 12;       // height of the pads, over them the screen of wire; between these directions the bleachers have no roof
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override byte Face(int x, int up, int high, int i) { return up < Pad ? E : up == Pad ? Wh : up == high - 1 ? X2 : N; }
        // the brick blocks of the town outside
        protected override void Backdrop() { for (int s = 0; s < 2; s++) for (int i = 0; i < 6; i++) { int x = s == 0 ? i * 32 : W - 32 - i * 32; House(x, x + 32, 488 + (i & 1) * 12 + i * 14, H, B, K); } }

        protected override void Scenery()
        {
            // two decks all round; the front rows of the upper one are orange; no roof over the bleachers in centre
            Lower(-180, RoofL); Upper(-180, RoofL, 34, 24); Lower(36, 180); Upper(45, 180, 34, 24);
            Tier(RoofL, RoofR, 0, 12, 14, 18, 0, X3); Tier(RoofL, RoofR, 12, 34, 24, 32, 0, X3); Edge(RoofL, RoofR, 12, 23, 3, 5, E, 4); Edge(RoofL, RoofR, 34, 32, 2, 2, E, 0);
            // in right field the upper deck comes forward over the wall: deep shade under it, lamps under its edge
            Upper(RoofR, 45.6, 0, 30); Canopy(-180, RoofL, 66, 52, 26, E, N, 20, 26); Canopy(RoofR, 180, 66, 52, 26, E, N, 20, 26); for (int x = 0; x < W; x++) { double at = Math.Atan2((x - 384) * Grounds.FeetX, park.Back(x) * Grounds.FeetZ - 96 * Grounds.FeetZ) * 180 / Math.PI; if (at < RoofR || at > 45) continue; int f = Foot(x); for (int y = f - 25; y < f - park.High(x); y++) Dot(x, y, y < f - 21 && x % 10 < 4 ? Wh : N, Z.Crowd); }
            EndOf(RoofL, 34, 72, 26, 44); EndOf(RoofR, 0, 72, 32, 45); EndOf(RoofL, 66, 92, 52, 52); EndOf(RoofR, 66, 92, 52, 52); Closed(45.8, 0, 38, 32, 40, 12);
            // light towers of every width stand on the roof
            Rack(-38, 7); Rack(-22, 4); Rack(18, 4); Rack(32, 9);
            // the board on top of the bleachers, a plain panel on each side
            BoardFrame(24, 8, K, false); foreach (int x in new int[] { 264, 472 }) { Fill(x, 232, x + 32, 272, E, Z.Far); for (int u = 0; u < 32; u++) for (int y = 272; zone[y * W + x + u] == (byte)Z.Far; y++) Dot(x + u, y, u == 31 ? Wh : E, Z.Far); for (int k = 0; k < 40; k++) { Dot(x, 232 + k, Wh, Z.Far); Dot(x + 31, 232 + k, Wh, Z.Far); if (k < 32) Dot(x + k, 232, Wh, Z.Far); } }
            string[] other = { "NY 2", "BO 5", "BA 0", "TO 3", "CL 1", "MI 4" }; for (int k = 0; k < 6; k++) Write(other[k], 452, 224 + k * 8, B, Z.Far);
            // the flagpole stands in play
            const int px = 306; int ground = Foot(px) + 7; for (int y = 168; y < ground; y++) for (int u = 0; u < 2; u++) Dot(px + u, y, Wh, Z.Pole); Flag(px, 168, 169, true, 26, 15, X4, Wh, true);
            Feet("340", 100, 2); Feet("365", 176, 2); Sign("440", 384, 1, Wh, E); Feet("415", 453, 2); Feet("370", 536, 2); Feet("325", 648, 2);
        }
        /// <summary>The closed side of an upper deck that ends: a smooth wall with a light edge, down from the rows between two places behind the wall.</summary>
        void Closed(double a, int d0, int d1, double h0, double h1, int high) { for (int pass = 0; pass < 2; pass++) for (int d = d0; d <= d1; d++) { int x, row; Seen(a, d, h0 + (h1 - h0) * (d - d0) / (d1 - d0), out x, out row); for (int y = row; y < row + (pass == 0 ? high : 2); y++) for (int u = -1; u < 2; u++) if (y > 0 && y < H && zone[y * W + x + u] != (byte)Z.Flat && zone[y * W + x + u] != (byte)Z.Pole) Dot(x + u, y, pass == 0 ? E : Wh, Z.Top); } }
        /// <summary>The upper deck with its front edge so far behind the wall and so high, orange rows in front.</summary>
        void Upper(double a, double b, double d, double h) { Tier(a, b, d, 76, h + 2, 46, 0, X3); Edge(a, b, d, h, 3, 6, X2, 5); Edge(a, b, d + 5, h + 3, 4, 1, R, 0); }
        /// <summary>The lower deck, right behind the wall.</summary>
        void Lower(double a, double b) { Tier(a, b, 0, 34, 6, 20, 0, X3); }
        /// <summary>A light tower on the roof in this direction, so many lamps wide; its lamps stay clear of the roof.</summary>
        void Rack(double a, int cols) { int x, row, w = cols * 8; Seen(a, 88, 52, out x, out row); x = Math.Max(0, Math.Min(W - w, x - w / 2)); for (int u = x; u < x + w; u++) { int y = 160; while (y < row && zone[y * W + u] == (byte)Z.Far) y++; row = Math.Min(row, y); } Tower(x, (row >> 3 << 3) - 32, cols, 3, 2, row + 80); }
        /// <summary>A distance in small figures on a steep piece of the wall, every figure as high over the ground as the last.</summary>
        void Feet(string s, int x, int up) { for (int i = 0; i < s.Length; i++) Letter(s[i], x + i * 4, up, Wh); }
    }
}

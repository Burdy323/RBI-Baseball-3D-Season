using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Hubert H. Humphrey Metrodome, Minneapolis, 1986: blue seats under a white roof held up by air; in right field the high sheet of blue plastic, in left field clear plastic panes on top of the wall.</summary>
    public sealed class MIN : Grounds
    {
        public MIN()
        {
            Code = "MIN"; Name = "Metrodome";
            At(-45, 343, 13); At(-22.5, 370, 13); At(-16, 385, 13); At(-13, 391, 7); At(0, 408, 7); At(14.4, 380, 23, Behind.Seats, .2); At(18, 367, 23, Behind.Seats, .2); At(45, 327, 23, Behind.Seats, .2); Close();       // the loose plastic lets a ball drop straight down
        }
        /// <summary>Behind the clear panes in left the seats begin on top of the pads (6 feet lower than the panes end); at the left end of the high sheet the low seats of centre go on behind its corner.</summary>
        public override double Floor(double x, double d)
        {
            double t = Deep(x, d), h = base.Floor(x, d); if (x < 257) h -= 9 + d * .07; else if (High(x) > 30) h = x < 560 && d > 14 + (x - 524) * 1.67 ? 12 + d / 2 : h - d * .13;
            return h + ((47 + .606 * (t - 36)) / .6682 - h) * Math.Max(0, Math.Min(1, (t - 36.5) / 4));        // farther back a ball meets the upper deck first, which begins 36 feet behind the wall; the climb from one deck to the other lies hidden under it
        }
        /// <summary>Depth behind the wall in the units of the model (ParkModel.Round: along a slanting wall they are shorter); at a bend the nearer stretches count too, as the rows of seats run on parallel there.</summary>
        double Deep(double x, double d)
        {
            double far = 0; int s = Stretch(x); for (int i = Math.Max(0, s - 1); i <= Math.Min(Wall.Length - 2, s + 1); i++) { double dx = (Wall[i + 1].X - Wall[i].X) * FeetX, dz = (Wall[i + 1].Y - Wall[i].Y) * FeetZ, n = Math.Sqrt(dx * dx + dz * dz); far = Math.Max(far, ((Back(x) + d - Wall[i].Y) * FeetZ * dx - (x - Wall[i].X) * FeetX * dz) / n / Math.Max(.85, Math.Min(1.3, 1.367 * dx / n))); } return far;
        }
    }
    sealed class MINPicture : ParkKit
    {
        // turf, white, grey-white roof, blue seats, earth, black, dark blue walls; yellow poles
        public MINPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x10, 0x11, 0x17, 0x0F, 0x0C, 0x28 }) { Open(); }
        protected override bool Round { get { return true; } }
        protected override byte Shade { get { return E; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override byte Track(int x) { return B; }
        protected override byte Face(int x, int up, int high, int i)
        {
            if (high > 30) return up >= high - 2 ? Wh : E;       // the smooth sheet
            if (high > 16) return up < 12 ? E : up == 12 || up >= high - 2 || x % 16 == 0 ? Wh : Leave;               // pads, then clear panes in frames
            return up >= high - 2 ? Wh : E;
        }
        protected override void Backdrop()
        {
            // quilted cloth between crossing cables, brighter at the seams
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) { double dx = x - 383.5, k = 1 + (y - 80) / 420.0, u = dx / k, v = y * 1.6 + dx * dx / 900; bool seam = Mod(u + v, 54) < 1.3 || Mod(u - v, 54) < 1.3; Behind(x, y, seam ? Wh : N); }
        }
        static double Mod(double a, double b) { return a - Math.Floor(a / b) * b; }
        protected override void Scenery()
        {
            // two decks all the way round, the ring where the roof begins, lamps on it
            Tier(-180, 180, 0, 36, 6, 18, 48); Tier(-180, 180, 36, 78, 21, 42, 48); Edge(-180, 180, 36, 21, 4, 5, N, 6); Edge(-180, 180, 78, 42, 3, 4, R, 0); foreach (int a in new int[] { 14, 21, 28, 35, 42 }) for (int s = -1; s < 2; s += 2) { int x, row; Seen(s * a, 80, 46, out x, out row); Lamps(x - 12, x + 12, row - 8, 1); }
            // people behind the clear panes
            for (int x = Left; x < 384; x++) if (park.High(x) > 16) for (int y = Foot(x) - (int)park.High(x) + 2; y < Foot(x) - 13; y++) if (x % 16 != 0) Dot(x, y, Fan(x, y), Z.Crowd);
            // folded football seats over the sheet
            for (int x = (int)park.Wall[6].X + 1; x < Right; x++) { int top = Foot(x) - park.High(x); for (int y = top - 12; y < top; y++) Dot(x, y, (top - y) % 6 == 0 ? Wh : R, Z.Far); }
            HittersEye(352, 416, 279); BoardFrame(8, 8, K, false); LampBoard(176, 208, 264, 240, K, B);
            Sign("343", 108, 2, Wh, E); Sign("408", 384, 2, Wh, E); Sign("327", 648, 12, Wh, E);
        }
    }
}

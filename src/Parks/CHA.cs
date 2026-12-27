using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Comiskey Park, Chicago, 1986: two straight concrete walls under roofed double decks, an inner fence with the bullpens behind it in dead centre, and the scoreboard with the pinwheels.</summary>
    public sealed class CHA : Grounds
    {
        public CHA()
        {
            Code = "CHA"; Name = "Comiskey Park";
            At(-45, 347, 9.83, Behind.Seats, .5); At(-20, 382, 9.83, Behind.Seats, .5); At(-13, 409, 7.5, Behind.Pen, .35); At(0, 402, 7.5, Behind.Pen, .35); At(13, 409, 9.83, Behind.Seats, .5); At(20, 382, 9.83, Behind.Seats, .5); At(45, 347, 9.83, Behind.Seats, .5); Close();
        }
        /// <summary>Beside the bullpens the ball falls on the planted slope between the stands and the bleachers.</summary>
        public override double Floor(double x, double d)
        {
            double u = Math.Abs(x - 384), f = base.Floor(x, d); if (u >= 162 || Wall[Stretch(x)].Back == Behind.Pen) return f; if (u < 131.5) return d < PenDeep ? 2 : 14 + (d - PenDeep) / 2; return Math.Min(f, 15.6 + (u - 135) * .375 + (Math.Max(d, 14) - 16) * .32);
        }
    }
    sealed class CHAPicture : ParkKit
    {
        // grass, white, night sky, green seats, earth, black, dark green walls and roof; yellow rails; red and blue for the board and its pinwheels
        public CHAPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x1B, 0x17, 0x0F, 0x0B, 0x28, 0x16, 0x11 }) { Open(); }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override void Backdrop() { Trees(0, 90, x => 470, H, G, K); Trees(W - 90, W, x => 470, H, G, K); }
        // openings in the wall with wire screens: there the picnic tables stand
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? X1 : up > 2 && up < high - 4 && Mesh(x) && x % 12 > 2 ? (x + up & 1) == 0 && up % 2 == 0 ? E : N : E; }
        bool Mesh(int x) { double u = Math.Abs(x + .5 - 384); return u > 206 && u < 250; }
        protected override void Scenery()
        {
            // low bleachers behind the bullpens in the only gap; on both sides of it two decks under a flat roof on posts, right round the field
            Tier(-14, 14, 16, 46, 12, 18, 0);
            foreach (int s in new int[] { -1, 1 })
            {
                double a = s < 0 ? -180 : 13, b = s < 0 ? -13 : 180; Tier(s < 0 ? -180 : 12.2, s < 0 ? -12.2 : 180, 0, 40, 6, 20, 0); Tier(a, b, 40, 76, 24, 42, 0); Edge(a, b, 40, 24, 3, 6, E, 0); Edge(a, b, 42, 24, 1, 1, X1, 0); Canopy(a, b, 70, 48, 26, E, N, 26, 24);
                int x, row; Seen(s * 22, 96, 48, out x, out row); Lamps(x - 24, x + 24, row - 16, 2); Seen(s * 33, 96, 48, out x, out row); Lamps(x - 24, x + 24, row - 16, 2);
            }
            HittersEye(352, 416, 288);
            // the board that explodes: ten masts, eight wheels
            BoardFrame(8, 0, X3, false); Posts(328, 344, 272, 288, E); Posts(424, 440, 272, 288, E); byte[] ink = { X2, X1, X3 }; for (int i = 0; i < 9; i++) { int x = 316 + i * 17, up = (int)(3 - (i - 4) * (i - 4) / 5.0); for (int y = 212 - up; y < 224; y++) Dot(x, y, Wh, Z.Far); Wheel(x, 214 - up, 7, 5, ink[i % 3], Wh); }
            foreach (int s in new int[] { -1, 1 }) { Sign("347", 384 + s * 266, 5, Wh, E); Sign("382", Col(s * 20), 4, Wh, E); } Sign("409", Col(-13) + 14, 3, Wh, E);
        }
    }
}

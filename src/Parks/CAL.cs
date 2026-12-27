using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Anaheim Stadium, 1986: a closed bowl of three decks; symmetrical fence in straight pieces, very low in both corners, higher at the bullpen gates.</summary>
    public sealed class CAL : Grounds
    {
        public CAL()
        {
            Code = "CAL"; Name = "Anaheim Stadium";
            At(-45, 333, 4.75); At(-42, 350, 4.75); At(-38.5, 362, 9); At(-36, 362, 7.86); At(-21, 370, 7.86); At(-11, 386, 7.5); At(0, 404, 7.86); At(11, 386, 7.86); At(21, 370, 7.86); At(36, 362, 9); At(38.5, 362, 4.75); At(42, 350, 4.75); At(45, 333, 4.75); Close();
        }
        /// <summary>The bullpens between the seats and the low corners; there the rows run along the line.</summary>
        public override double Floor(double x, double d)
        {
            double u = Math.Abs(x - 384); if (u < 266) return base.Floor(x, d); if (u < 285) return d < 2 ? High(x) : d < 20 ? 2 : d < 24 ? 12.6 : 27 + (d - 26) * .45; return u < 297 ? d > 38 ? 2 : 8 + d * .04 : 10 + d * .08;
        }
    }
    sealed class CALPicture : ParkKit
    {
        // grass, white, night sky, orange seats, brown, black, dark blue-green fence; yellow poles; red-brown lower seats, tan top deck
        public CALPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x27, 0x17, 0x0F, 0x0B, 0x28, 0x16, 0x37 }) { Open(); }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override void Backdrop() { Trees(0, 90, x => 470, H, G, K); Trees(W - 90, W, x => 470, H, G, K); }
        protected override void Scenery()
        {
            // three decks all the way round: two front edges and the rim
            Tier(-180, 180, 0, 34, 6, 16, 48, X2); Tier(-180, 180, 34, 54, 18, 26, 48); Tier(-180, 180, 54, 84, 28, 42, 48, X3); Edge(-180, 180, 34, 18, 3, 5, R, 5); Edge(-180, 180, 54, 28, 3, 5, R, 5); Edge(-180, 180, 84, 42, 2, 3, N, 0);
            HittersEye(344, 424, 280); BoardFrame(8, 8, K, true);
            Posts(160, 224, 232, 256, Wh); LampBoard(152, 192, 232, 232, K, B); Posts(552, 616, 224, 250, Wh); LampBoard(536, 208, 632, 224, K, B);
            Tower(64, 200, 5, 3, 2, 420); Tower(264, 176, 5, 3, 2, 230); Tower(476, 176, 5, 3, 2, 230); Tower(664, 200, 5, 3, 2, 420);
            foreach (int s in new int[] { -1, 1 }) { Sign("362", Col(s * 34), 1, Wh, E); Sign("370", Col(s * 21), 2, Wh, E); Sign("386", Col(s * 11), 2, Wh, E); } Sign("404", 384, 3, Wh, E);
        }
    }
}

using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Memorial Stadium, Baltimore, 1986: a roofless horseshoe with bands of coloured seats, open to centre field, where brick row houses and trees look over a grass bank. High walls in the corners, then a low sea-green fence.</summary>
    sealed class BALModel : ParkModel
    {
        const int Sea = 0x2F8F78, Shade = 0x1F7A63, Deep = 0x2A6B5A, Cream = 0xEFE9D2, Orange = 0xE8792B, Amber = 0xFFB13B, Tan = 0xD8C49A, Grass = 0x4E8A38;
        const double End = 19, Step = 32;        // here the single deck ends on both sides; here the walls drop from 14 to 7 feet
        public BALModel(Render r) : base(r) { }

        protected override void Build()
        {
            // soft, humid summer day; grey cinders on the track
            Weather(Day.Hazy); SkyTop = 0x4A86CC; SkyMid = 0x8DBCE2; SkyLow = 0xE3E9E4; Clouds = .55; HazeThick = .34; Track = 0x9A948B; Mower = Mow.Diagonal; MowWide = 18; Land = 0x5B8A44;

            // corners: high painted concrete with pads and an orange line; between them the low padded fence, 360 on cream stripes
            Wall(-60, 60, Shade, Of(Stuff.Pads, Sea)); Wall(-60, -Step, Orange, Of(Stuff.Pads, Sea, 6.6), Of(Stuff.Cast, Deep)); Wall(Step, 60, Orange, Of(Stuff.Pads, Sea, 6.6), Of(Stuff.Cast, Deep)); FoulWall(Cream, Of(Stuff.Pads, Shade));
            foreach (int s in new int[] { -1, 1 }) { Wall(s < 0 ? -Step : Step - 1.7, s < 0 ? -Step + 1.7 : Step, -1, Of(Stuff.Plain, Cream)); Sign(s * (Step - .85), 2.2, 3.6, "360", 0x1D3B34); Sign(s * 43.6, 1.4, 4, "309", Cream); Sign(s * 25, 2.8, 3.8, "376", Cream); Sign(s * 13, 2.8, 3.8, "387", Cream); } Sign(0, 2.8, 3.8, "405", Cream);
            Poles(0xF0A020, 84, true); Dugouts(0x2C6B55, Cream, 0x1B2620);

            // lower deck: blue boxes, green reserved seats, tan benches at both ends round to the fence
            Edge low = FoulSeats(62, 298, new Tier { Rows = 17, Seats = new int[] { 0x4A78B8, 0x2F7D4A }, People = .58, Shell = 0xA0604A, ShellOf = Stuff.Brick }); Tier ends = new Tier { Rows = 15, Seats = new int[] { Tan }, Kind = Sit.Benches, Shell = 0xA0604A, ShellOf = Stuff.Brick, Back = 4, People = .55 }; Edge end = FoulSeats(Step, 62, ends); FoulSeats(298, 360 - Step, ends);
            // the ends run on behind the bullpens, on a green wall
            Pens(-Step, -End, 2, Of(Stuff.Cast, Deep), Cream); Pens(End, Step, 1, Of(Stuff.Cast, Deep), Cream); Tier wing = ends.Copy(); wing.Rows = 11; wing.Ground = true; wing.Face = Deep; Edge far = Deck(Walls, -Step, -End, PenBack + 1.4, PenTop, wing); Deck(Walls, End, Step, PenBack + 1.4, PenTop, wing);
            foreach (double a in new double[] { -26, 21 }) Roof(Walls, a, a + 5, PenBack - 6, PenBack, 8.2, 8.6, Shade, Cream);        // over the relievers' bench, on the straight piece of the fence
            // upper deck on concrete columns, open to the sky: pale yellow, faded red, silver
            Edge rim = Deck(Walls, 60, 300, low.D - 20, low.Y + 13, new Tier { Rows = 17, Rise = 1.9, Seats = new int[] { 0xE6D79A, 0xC77F86, 0xC77F86, 0xD9D9DE, 0xD9D9DE }, People = .42, Face = 0xD9D3C4, FaceHigh = 5, Stripe = Orange, Posts = 26, Shell = 0xA0604A, ShellOf = Stuff.Brick });

            // centre field: grass bank with evergreens, hedge, flagpole; black amber board and video board on white posts, green bleachers
            Bank(Walls, -End, End, 1, .2, 34, 15, Grass, 81); Bank(Walls, -End, End, 34, 15, far.D, 15.4, Grass, 81); Bank(Walls, -48, 48, far.D, 15.4, 240, 17, Grass, 81, 60); Hedge(Walls, -End, 6, 35, 14, 5, 5, 0x2F6E37); Fly(Beyond(0, 34, 14), 45, 17, Flag.Stars);
            foreach (double a in new double[] { -17.5, -15.8, -5.2, -3.4, -1.6, 2.4, 4.2 }) Put(Leaf.Conifer, Beyond(a, 30, 11), 3.4, 0x2B6640, a * 40); foreach (double a in new double[] { -16.6, -13, -9, -7, -4.3, 1.2, 3.3 }) Put(Leaf.Bush, Beyond(a, 14, 4.6), 2.6, 0x3F7D3C, a * 50);
            Deck(Walls, 6, End, 20, 11.6, new Tier { Rows = 7, Kind = Sit.Benches, Seats = new int[] { 0x2F7D4A }, Ground = true, Face = 0x24463A, Shell = 0x24463A, People = .75 });
            Board(Beyond(-11, 40, 42), 60, 0x17191B, 4, 2.6, Amber, 12, White); Board(Beyond(12.5, 62, 47), 46, 0x20262A, 3, 3, -1, 14, White);

            // light towers, and the flag where the only fair ball left the park
            foreach (int s in new int[] { -1, 1 }) { Tower(Beyond(s * 25, far.D + 26, 0), 118, 8, 6, Mast.Lattice, 0xB9C2C0, 9); foreach (double a in new double[] { 58, 84, 118 }) Tower(On(Walls, s * a, rim.D + 9, 0), 124, 9, 5, Mast.Lattice, 0xB9C2C0, 9); }
            Fly(On(Walls, -40, end.D + .7, end.Y + 4), 15, 15, Flag.Word, Orange, 0, "HERE");

            // across the street: brick row houses with porches among trees, low green hills behind them
            Town(-40, 40, 92, 215, new Homes { Porch = true, High0 = 19, High1 = 21, Wide0 = 17, Wide1 = 19, Deep = 24, Street = 62, Share = .93 });
            LensAim = 25; Trees(-40, 40, 66, 74, 26, 4.2, Leaf.Round); Trees(-60, 60, 112, 330, 210, 7.6, Leaf.Round); Trees(60, 300, 130, 260, 120, 8, Leaf.Round); Hills(-70, 70, 620, 160, a => 62 + 12 * System.Math.Sin(a * .13) + 6 * System.Math.Sin(a * .37 + 1), 0x6E9A62);
            Tomatoes(new Vec(-131, 0, 92));
        }

        /// <summary>The groundskeeper's tomato plants beside the left field line.</summary>
        void Tomatoes(Vec p) { Spot(p, 4.6, 1); for (int i = 0; i < 6; i++) { Vec q = p + new Vec(i % 3 * 2.6 - 2.6, 0, i / 3 * 3.4 - 1.7); Put(Leaf.Bush, q, 1.15, 0x3E8A35, i * 50); Still.Ink(0xCDB68A, 47); Beam(Still, q, q + Up * 2.6, .07, 4); Still.Ink(0xD23A28, 47); for (int k = 0; k < 4; k++) Still.Ball(q + new Vec(System.Math.Cos(k * 1.6) * .85, .55 + k % 2 * .5, System.Math.Sin(k * 1.6) * .85), .24, .24, .24, 4); } }
    }
}

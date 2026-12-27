using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Hubert H. Humphrey Metrodome, Minneapolis, 1986: two decks of bright blue seats close under a white cloth roof held up by air; in right field the high rippling sheet of dark blue plastic with folded football seats over it, in left field clear panes on top of the wall.</summary>
    sealed class MINModel : HallModel
    {
        const int Navy = 0x1F3260, Sheet0 = 0x21376C, Blue = 0x2A60C4, Deep = 0x22489E, Pale = 0xCFD1CE, Yel = 0xF2D23C;
        const double PaneEnd = -13, Step = 14.4;       // here the panes end, here the high sheet begins
        public MINModel(Render r) : base(r) { }

        protected override void Stand()
        {
            Carpet(0x8A9F60, 0x93A868, 0xB08C72); Dirt0 = 0x9C6A48; Seam = 0x7D9158;

            // walls: pads in centre, panes on the pads in left, the high sheet in right; numbers only where the park has them
            Wall(-60, 60, White, Of(Stuff.Pads, Navy)); Wall(-60, PaneEnd, White, Of(Stuff.Pads, Navy, 7.7), Of(Stuff.Panes, 0xCFE2EA)); Wall(Step, 60, 0x2E4884, Of(Stuff.Canvas, Sheet0)); FoulWall(Pale, Of(Stuff.Pads, Navy));
            Sign(-43.2, 1.8, 4.4, "343", White); Sign(0, 1.5, 4.8, "408", White); Sign(42.4, 1.8, 5, "327", White);
            Poles(Yel, 62, false); Dugouts(Navy, Pale, 0x1B2230); FoulPens(150, Navy);

            // lower deck: people behind the panes in left; folded, empty football seats in centre and over the sheet
            Tier low = new Tier { Rows = 15, Seats = new int[] { Blue, Deep }, Bands = Pattern.Mixed, People = .8 }; FoulSeats(68, 152, low); foreach (int[] s in new int[][] { new int[] { 45, 59, 9 }, new int[] { 59, 62, 11 }, new int[] { 62, 65, 13 }, new int[] { 65, 68, 14 } }) { Tier under = low.Copy(); under.Rows = s[2]; FoulSeats(s[0], s[1], under); } FoulSeats(208, 315, low); Behindhome(low);
            Tier left = low.Copy(); left.Ground = true; left.Rows = 15; left.Face = Navy; left.People = .82; Deck(Walls, -45, PaneEnd, 1.6, 8.3, left);
            Tier folded = new Tier { Rows = 13, Rise = 1.6, Seats = new int[] { Blue, Deep }, Bands = Pattern.Mixed, People = 0, Ground = true, EyeFrom = -6, EyeTo = 6, EyeRgb = 0x18233F, Back = 1 }; Deck(Walls, PaneEnd, Step + .8, 1.6, HighAt(0), folded);
            Tier over = folded.Copy(); over.Rows = 11; over.Rise = 1.35; over.EyeTo = over.EyeFrom = 0; { Vec[] c = Corners(); Vec a = c[c.Length - 2], b = c[c.Length - 1], u = (a - b).Unit * .25; while (Math.Atan2(a.X, a.Z) * 180 / Math.PI > Step) a = a + u; double y = HighAt(On(Walls, 30, 0, 0).X); Line l = Through(a, b); l.Out[0] = l.Out[0] + (a - b).Unit * .77; over.Pitch = 2.8; Deck(l, -90, 90, 1.4, y, over); Bank(Walls, Step, 20, .8, y - .35, 7, y - .35, 0xC4C1B8, 44); }       // on a straight line of its own: the rows run parallel up to the left end of the sheet, which turns a little there; the end is cut aslant, as MIN.Floor has it

            // upper deck with a light concrete front all the way round, over it the ring where the roof begins, then the cloth
            Tier up = new Tier { Rows = 16, Rise = 2.0, Seats = new int[] { Blue, Deep }, Bands = Pattern.Mixed, People = .55, Face = Pale, FaceHigh = 6, FaceOf = Stuff.Concrete, Shell = Pale, Back = 4, BackRgb = 0xDADCD8 };
            Edge rim = Deck(Walls, -180, 180, 36, 47, up); const double Top = 200; double foot = rim.Y + 4;
            Hall(Walls, rim.D + .4, foot, Top, Shell.Cloth, 0xECEEEC, 40, .55, 17);

            // between the decks the private boxes with their dark panes: two levels beside the infield, one over the last row in left field
            foreach (double y in new double[] { 24.5, 34.5 }) Boxes(Walls, 66, 294, 55.3, y, y + 10, 10.5, 0xC9CCC9, 0x2C3A48); Boxes(Walls, 294, 314.6, 54.6, 33, 45, 10.5, 0xC9CCC9, 0x2C3A48); Boxes(Walls, -44.6, Step + .5, 52.6, 33, 45, 10.5, 0xC9CCC9, 0x2C3A48);

            // the lamp board over the last rows in left field, loudspeakers from the roof
            Board(On(Walls, -25, rim.D - 22, rim.Y + 16), 58, 0x15171A, 3, 2, 0xFFE7A6, rim.Y - 12); LensAim = 12; LensBack = 2.5;
            // the lamps stand on the last rows but one: nearer to the rear wall the ends of the boards would go through the cloth; after the scoreboard, so that they leave its place free
            LampRow(Walls, -180, 180, rim.D - 6.5, rim.Y - 4.1, 44, 4, 2, 9.1);
            foreach (int k in new int[] { -3, -2, -1, 1, 2, 3 }) Speaker(At(k * 13, 296 - Math.Abs(k) * 12, 110), 4.4, Top);
        }

        /// <summary>Behind home a high dark blue wall with a row of windows and the big round grille of the ventilation, seats on top of it.</summary>
        void Behindhome(Tier low)
        {
            int from = Still.N; WallAt(Walls, 152, 208, 1, 0, 13, Pale, Of(Stuff.Pads, Navy)); Below(from); Tier rear = low.Copy(); rear.Rows = 11; rear.Ground = true; Deck(Walls, 152, 208, 2.4, 12.6, rear);
            from = Still.N; foreach (int i in new int[] { -3, -2, -1, 0, 1, 3, 4 }) { Vec p = new Vec(i * 8.4 - 4, 8.6, -89.3 - .9); Still.Ink(0xC9D6DC, 47); Slab(Still, p, new Vec(3.2, 0, 0), Up * 1.9, new Vec(0, 0, .3)); Still.Ink(0x2C3844, 55); Slab(Still, p + new Vec(0, 0, .35), new Vec(2.8, 0, 0), Up * 1.5, new Vec(0, 0, .1)); }
            Vec c = new Vec(13, 6.4, -89.9), n = new Vec(0, 0, 1); for (int k = 0; k < 5; k++) { double r = 4.6 - k * .95; double[] o = new double[40]; for (int i = 0; i < 20; i++) { o[i * 2] = Math.Cos(i * Math.PI / 10) * r; o[i * 2 + 1] = Math.Sin(i * Math.PI / 10) * r; } Plate(Still, c + n * (k * .06), n, .3, k % 2 == 0 ? 0xAEB7BC : 0x2A3238, 47, o); } Below(from);
        }
    }
}

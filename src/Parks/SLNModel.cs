using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Busch Stadium, St. Louis, 1986: the round stadium with the crown of 96 open white arches, the sky in every one of them; a sea of red seats right on top of an even blue padded wall, an open gap above the bleachers, two long low lamp boards, the great silver arch outside.</summary>
    sealed class SLNModel : RoundModel
    {
        const int Pad = 0x24509E, Red = 0xC23330, Red2 = 0xB12B2A, White1 = 0xF1EFE8, Cover = 0x2A5AA8, Black1 = 0x1B1F21, Amber = 0xFFC247, Shade = 0x93A0A8;
        const double Alley = 24, B0 = 11, B1 = 30;     // the middle deck ends at the alleys; between these directions the two boards take the place of the first rows of the upper deck
        public SLNModel(Render r) : base(r) { }

        protected override void Build()
        {
            // white-hot summer sky; bright, fast carpet with a rust-coloured track, the pitchers warm up beside the lines
            Weather(Day.Hazy); SkyTop = 0x4C8FD6; SkyMid = 0x9CCBEA; SkyLow = 0xF0EDE0; Clouds = .16; Carpet(0x378A50, 0x459E5E, 0xB0683F); TrackWide = 11; TrackSide = 9; FoulPens(150, 0x7A5A3C); Mounds(150, 0xB5683F);

            Wall(-60, 60, White1, Of(Stuff.Pads, Pad)); FoulWall(White1, Of(Stuff.Pads, Pad)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.6, 3, 5, "330", White); Sign(s * 23.2, 3, 5, "386", White); } Centre("414", 3, 5, White);
            Poles(0xF7CB2B, 80, true); Dugouts(Red, White1, 0x232B2E);

            // red seats directly on top of the wall all the way round; blue canvas in dead centre
            Tier low = new Tier { Rows = 9, Seats = new int[] { Red, Red2 }, Bands = Pattern.Mixed, People = .58, Shell = -1, Back = 0, Rise = 1.25 }; Tier field = low.Copy(); field.Ground = true; field.Rise = 1.35; field.EyeFrom = -7; field.EyeTo = 7; field.EyeRgb = Cover; Deck(Walls, -45, 45, 1.5, HighAt(0), field);

            // the middle deck up to the alleys; between them an open gap with white pillars
            double cut; Line ring = RimAt(Ring(28, 195, 192, 198, 222, 238, 244), 50, out cut); LowerBowl(ring, low, 17); WallAt(ring, 50, 310, 4.4, 0, 22.8, -1, Of(Stuff.Cast, 0xB5B3AA)); Edge a = Deck(ring, Alley, 360 - Alley, 0, 33.5, new Tier { Rows = 6, Rise = 1.5, Seats = new int[] { Red }, People = .55, Face = White1, FaceHigh = 4.5, Shell = -1, Back = 3 });
            WallAt(ring, -Alley - 1, Alley + 1, 24, 0, 46, -1, Of(Stuff.Cast, Shade)); Bank(ring, -Alley, Alley, 1, 28.8, 24, 28.8, 0xB5B3AA, 44); WallAt(ring, -Alley, Alley, 1.2, 27.4, 31.2, White1, Of(Stuff.Plain, White1)); Line gap = ring.Part(-Alley, Alley).Even(4, 25); Still.Ink(White1, 47); for (int i = 0; i < gap.P.Count; i++) if (Math.Abs(gap.A[i]) < B0) Beam(Still, gap.At(i, 10, 28.8), gap.At(i, 10, 45), .8, 8);
            // the upper deck; where the boards stand its first rows are missing
            Tier up = new Tier { Rows = 5, Rise = 2, Seats = new int[] { Red, Red2 }, People = .52, Face = White1, FaceHigh = 6, Shell = -1, Back = 0 }; Deck(ring, B1, 360 - B1, 8, 50, up); Edge b = Deck(ring, -B0, B0, 8, 50, up); Tier rest = up.Copy(); rest.Rows = 9; rest.FaceHigh = 8; rest.Shell = White1; rest.Back = 2.5; Edge c = Deck(ring, -180, 180, b.D, b.Y, rest);

            // the crown: open arches with the sky in them under a thin roof ring that leans inwards
            double y0 = c.Y + 2.4; Crown(ring, cut, c.D - .4, y0, 19.4, 19, 5.5, 3, White1); Lay(ring, cut, -180, 180, c.D - 3.4, c.D + 5.4, y0 + 19.2, y0 + 20.8, 0xE2E0D7, White1, 1.6); Facade(ring, c.D + 1.45, y0, 19.4, 3, 2.6, White1, 0x7F8A8E, 0, 16, 30, 42, 56, 66);

            // two long low boards at the front of the upper deck, left the messages, right the line score
            foreach (int s in new int[] { -1, 1 })
            {
                Facet q = Facets(ring, s * (B0 + B1) / 2 - 8.4, s * (B0 + B1) / 2 + 8.4, 1, 3, 54.5)[0]; Vec n = q.N, m = q.Mid + n * 1.5, x = RightOf(n); Box(m, n, 118, 20, 4, Black1, White1); Legs(m - n * 2, n, 100, 28.6, 44, 5, .8, White1); if (s > 0) { Live(m + n * .3 - x * 37, n, 37, -1); LampBoard(m + n * .2 + x * 20, 72, 15.5, "~|{innings}|R\n~{away}|{awayline}|{awayruns}\n~{home}|{homeline}|{homeruns}", Amber, 0, 0, -1, 0, 0, n); BoardMid = m - x * 37; }
                else LampBoard(m + n * .2, 112, 16, "<AT BAT  {batter}|AVG {avg}|HR {hr}\n<PITCHER  {pitcher}|ERA {era}|{time}\nBALL {balls}    STRIKE {strikes}    OUT {outs}", Amber, 0, 0, -1, 0, 0, n);
            }
            LensHigh = 40; LensBack = 3.5; LensAim = 31; LensRight = 24; Ribs(ring, cut, c.D - 3.2, c.D + 5.2, y0 + 18.4, y0 + 20.4, 26, 0xC9C6BC); Under(ring, 0xA9A8A0); foreach (double w in new double[] { -9, 0, 9 }) Fly(On(ring, w, c.D + 3, y0 + 20), w == 0 ? 30 : 20, w == 0 ? 20 : 13, w == 0 ? Flag.Stars : Flag.Plain, Red, White);

            Outside(ring);
        }

        /// <summary>The city round the stadium, the wide river, and the silver arch on the left field side: seen from high above, from the field it hides behind the crown.</summary>
        void Outside(Line ring)
        {
            Land = 0x7D8F66; Field(-90, 60, 1010, 1250, 0x7E8F88, 94); Vec c = At(-34, 930, 0), x = RightOf(Home(c)); const int N = 28; Vec[] p = new Vec[N + 1]; double[] r = new double[N + 1]; for (int i = 0; i <= N; i++) { double u = -1 + 2.0 * i / N, s = Math.Sign(u) * Math.Pow(Math.Abs(u), .72), k = 2.9; p[i] = c + x * (s * 128) + Up * (252 * (Math.Cosh(k) - Math.Cosh(k * s)) / (Math.Cosh(k) - 1)); r[i] = 5 + 8 * Math.Abs(s); } Far.Ink(0xCBD3D8, 47); Far.Tube(p, r, 6);
            Trees(-60, 0, 520, 640, 60, 8, Leaf.Round); Grove(ring, -180, 180, 76, 104, 130, 7); Homes city = new Homes { Front = Front.Office, Top = Top.Flat, High0 = 34, High1 = 120, Wide0 = 40, Wide1 = 74, Deep = 46, Gap = 26, Street = 92, Walls = new int[] { 0xB98A6A, 0xC9BFAA, 0x9FAEB8, 0xA3634C, 0xD5CFC0 } }; Town(4, 62, 200, 400, city); Town(-62, -6, 200, 290, city); Town(66, 116, 230, 420, city); Town(-116, -66, 230, 420, city); CarPark(At(180, 460, 0), 520, 186, .5);
        }
    }
}

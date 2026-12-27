using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Atlanta-Fulton County Stadium, 1986: a round bowl with blue seats below and a huge orange upper deck; a free-standing dark see-through fence with a yellow line, a wide strip of grass with the bullpens, then a high dark green wall with two long lamp boards; long banks of lamps lie on the white roof ring; red Georgia clay.</summary>
    sealed class ATLModel : RoundModel
    {
        const int Dark1 = 0x34584A, Blue = 0x6CA2DC, Pale = 0x86BCEB, Orange = 0xE5642F, Red = 0xCF4A33, White1 = 0xF0EFE9, Black1 = 0x1B1F21, Amber = 0xFFC247, Clay = 0xB8592F;
        const double High0 = 24.1, Gap = 9;            // the wall of the stadium; the gap for the small board under the roof
        public ATLModel(Render r) : base(r) { }

        protected override void Build()
        {
            // pale southern sky; a poor, patchy lawn and bright red clay
            Weather(Day.Hazy); SkyTop = 0x6CA3DA; SkyMid = 0xA9CDE8; SkyLow = 0xF0E9DA; Clouds = .5; Mower = Mow.Squares; MowWide = 24; GrassDark = 0x4C8A2E; GrassLight = 0x5C9834; Dirt0 = Clay; Track = Clay; TrackWide = 12;

            // the free-standing fence: dark clear panels between thin posts, a yellowish line on top
            Wall(-60, 60, 0xE3C64A, Of(Stuff.Panes, 0x2F463F)); FoulWall(White1, Of(Stuff.Pads, Dark1)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.4, 3, 4.6, "330", White, 0x2F4F43); Sign(s * 22.6, 3, 4.6, "385", White, 0x2F4F43); } Centre("402", 3, 4.4, White, 0x2F4F43); foreach (double w in new double[] { 26.5, 29, 31.5, 34, 36.5, 39 }) Plaque(w);
            Poles(0xF1CE4E, 78, true); Dugouts(0x3C6EA8, White1, 0x232B2E);

            // the strip with the bullpens, then the dark wall of the stadium with blank blue panels
            double cut; Line ring = RimAt(Ring(14.6, 181, 181, 189, 216, 233, 239), 54.6, out cut); WallAt(ring, -50, 50, 0, 0, High0 - .6, -1, Of(Stuff.Cast, Dark1)); WallAt(ring, 50, 310, 1.2, 0, High0 - 1, -1, Of(Stuff.Cast, 0xC9C7BE)); Pens(-45, -26, 2, Of(Stuff.Cast, Dark1), -1); Pens(26, 45, 1, Of(Stuff.Cast, Dark1), -1); Bank(Walls, -45, 45, .2, .3, 24, .3, 0x558F33, 81);
            foreach (Facet q in Facets(ring, -6.2, 6.2, 3, -1.3, 13)) Panel(q.Mid, q.N, q.Wide - 1.6, 16, 0x4E86C6, -1); foreach (Facet q in Facets(ring, 27, 40, 4, -2.3, 14)) Panel(q.Mid, q.N, q.Wide - 1.6, 13, 0x4E86C6, -1);

            // two long black boards with lamps on that wall, at the height of the field: messages and other parks left, the game right
            string[] left = { "{away} AT {home}\n<AB  {batter}\n<P  {pitcher}", "INNING\n{inning}\nOUT {outs}", "WELCOME\nTIME\n{time}" }, right = { "BALL|{balls}\nSTRIKE|{strikes}\nOUT|{outs}", "|R\n{away}|{awayruns}\n{home}|{homeruns}", "H|E\n{awayhits}|{awayerrors}\n{homehits}|{homeerrors}" };
            Facet[] l = Facets(ring, -25, -9.5, 3, -1.4, 16.1), k = Facets(ring, 7.5, 24, 3, -1.4, 16.1); for (int i = 0; i < 3; i++) { Box(l[i].Mid, l[i].N, l[i].Wide + .4, 14.4, 1.2, Black1, -1); LampBoard(l[i].Mid + l[i].N * .2, l[i].Wide - 4, 11.8, left[i], Amber, 0, 0, -1, 0, 0, l[i].N); Box(k[i].Mid, k[i].N, k[i].Wide + .4, 14.4, 1.2, Black1, -1); LampBoard(k[i].Mid + k[i].N * .2, k[i].Wide - 4, 11.8, right[i], Amber, 0, 0, -1, 0, 0, k[i].N); }

            // light blue seats, a very narrow middle deck, the huge orange one
            LowerBowl(ring, new Tier { Rise = 1.2, Seats = new int[] { Blue }, People = .48, Shell = -1 }, 15, 0xB3B1A8);
            Edge a = Deck(ring, -180, 180, .4, High0, new Tier { Rows = 9, Seats = new int[] { Blue, 0x5F96D2 }, Bands = Pattern.Mixed, People = .42, Face = White1, FaceHigh = 3.4, Shell = -1, Back = 2 });
            Deck(ring, -180, 180, 20, 45.5, new Tier { Rows = 3, Rise = 1.5, Seats = new int[] { Blue }, People = .3, Face = White1, FaceHigh = 5, Stripe = Pale, Shell = -1, Back = 3 });
            Tier up = new Tier { Rows = 9, Rise = 2, Seats = new int[] { Orange, Orange, Red }, Bands = Pattern.Mixed, People = .36, Face = White1, FaceHigh = 5, Stripe = Pale, Shell = -1, Back = 0 }; Edge b = Deck(ring, -180, 180, 15, 59, up); Tier last = up.Copy(); last.Rows = 7; last.FaceHigh = .5; last.Stripe = -1; last.Shell = 0xD8D6CE; last.Back = 2; last.People = .22; Edge c = Deck(ring, Gap, 360 - Gap, b.D, b.Y, last); Tunnels(ring, -66, -Gap - 3, b.D + 3.3, b.Y + 2, 70, 6.6, 0xD8D6CE); Tunnels(ring, Gap + 3, 66, b.D + 3.3, b.Y + 2, 70, 6.6, 0xD8D6CE);

            // the white roof ring on open slats, long banks of lamps lying on it, flags
            double top = c.Y + 17; Under(ring, 0xA9A8A0); LensHigh = 48; Lay(ring, cut, -180, 180, c.D - 13, c.D + 2, top + 2, top - 1, 0xCFCDC4, White1, 2.3); Facade(ring, c.D + 1.45, c.Y + 1.7, 22, 3.6, 2.6, White1, 0x6F7F86, 0, 16, 33, 46, 62, 73); Ribs(ring, cut, c.D - 12.6, c.D + 2, top + 1.9, top - 1, 26, 0xBAB8AE); Slats(ring, cut, c.D + .6, c.Y + 2.15, top - 1.4); LampBanks(ring, cut, c.D - 11, top + 1.4, 84, 15, 2, 1.45, Housing, 0xA3ABAD); Fly(On(ring, -1.1, c.D - 4, top - .2), 34, 15, Flag.Stars); foreach (double w in new double[] { -41, -24, 24, 41 }) Fly(On(ring, w, c.D - 4, top - .2), 24, 13, Flag.Plain, Math.Abs(w) < 30 ? 0x3C6EA8 : Orange, White);

            // the small board high up under the roof, a blank panel on either side
            WallAt(ring, -Gap - .5, Gap + .5, c.D + .3, 0, top - 3, -1, Of(Stuff.Cast, 0xD8D6CE)); Vec m = On(ring, 0, b.D + 8, b.Y + 20), n = new Vec(0, 0, -1), x = RightOf(n); Plinth(m, n, 111, b.Y, m.Y - 11.8, 0xD8D6CE); Box(m, n, 53, 24.6, 4, Black1, White1); Live(m + n * .3, n, 48, Amber); foreach (int s in new int[] { -1, 1 }) Panel(m + x * (s * 42) + n * 1.4, n, 25, 19, 0x4E86C6, White1);

            Outside(ring);
        }

        /// <summary>A small blank white plaque on the fence in right field.</summary>
        void Plaque(double w) { Vec d, p = Foot(w, out d), n = Norm(p, p + d); Still.Ink(White1, 47); Slab(Still, p + n * .3 + Up * 6.6, d * 2, Up * 1.25, n * .14); }

        /// <summary>Upright slats behind the last row of seats: the light comes in between them.</summary>
        void Slats(Line ring, double cut, double d, double y0, double y1) { Line l = ring.Part(-cut, cut).Even(d, 7); Still.Ink(0xE2E0D8, 47); for (int i = 0; i < l.P.Count; i++) { Vec p = l.At(i, d, (y0 + y1) / 2), o = l.Out[i].Unit; if (Math.Abs(l.A[i]) < Gap) continue; Slab(Still, p, new Vec(-o.Z, 0, o.X) * .7, Up * ((y1 - y0) / 2), o * .8); } }

        /// <summary>Car parks, the great crossing of motorways and many trees; the towers of the city behind the third base side.</summary>
        void Outside(Line ring)
        {
            Land = 0x6A9A4C; CarPark(At(0, 600, 0), 640, 210, .5); CarPark(At(104, 450, 0), 260, 380, .45, 90); CarPark(At(-104, 450, 0), 260, 380, .45, 90); Road(12, 50, false, 34, 0x9A9B98, At(80, 900, 0), At(40, 840, 0), At(0, 830, 0), At(-45, 880, 0), At(-80, 980, 0)); Road(5, 40, false, 24, 0x9A9B98, At(58, 1120, 0), At(20, 860, 0), At(-12, 880, 0), At(-26, 1150, 0));
            Grove(ring, -180, 180, 88, 112, 120, 7); Trees(-50, 50, 480, 640, 110, 9, Leaf.Round); Town(-60, -20, 560, 740, new Homes { Front = Front.Office, Top = Top.Flat, High0 = 70, High1 = 200, Wide0 = 40, Wide1 = 66, Deep = 46, Gap = 34, Street = 90, Share = .7, Walls = new int[] { 0xD8D2C4, 0x9DB0C0, 0xC2A88C, 0xB8C3CC } });
        }
    }
}

using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Veterans Stadium, Philadelphia, 1986: a high closed ring in the colours of autumn, brown, terracotta, orange and yellow above each other; a green fence whose upper half is clear, the bullpens behind it; on the rim a new row of glass boxes, two big black boards and the bell between them.</summary>
    sealed class PHIModel : RoundModel
    {
        const int Fence1 = 0x2E7650, Brown = 0x7A4A32, Terra = 0xB2492F, Orange = 0xE27C30, Yolk = 0xF2C03A, Bare = 0xBFBAAE, Light = 0xD2CDC1, Glass0 = 0x4A6272, Black1 = 0x1B1F21, Amber = 0xFFC247;
        const double Pen = 27;
        public PHIModel(Render r) : base(r) { }

        protected override void Build()
        {
            // hazy July sky; green carpet with its seams, brown track
            Weather(Day.Hazy); SkyTop = 0x5F97D0; SkyMid = 0xA0C6E2; Carpet(0x367C4C, 0x438E58, 0xA06A48); TrackWide = 11; Seam = 0x2C6843; SeamStep = 15;

            // the fence: green wood below, clear panes above
            Wall(-60, 60, White, Of(Stuff.Boards, Fence1, 7), Of(Stuff.Panes, 0xBFD4D2)); FoulWall(White, Of(Stuff.Boards, Fence1)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.6, 1.4, 4.4, "330", White); Sign(s * 24.6, 1.4, 4.4, "371", White); } Centre("408", 1.4, 4.4, White);
            Poles(0xF7CB2B, 80, true); Dugouts(0x7A3A34, Light, 0x232B2E);

            // behind it: the bullpens in left and right on carpet, a few rows of low red seats between them, their front hung with a dark sheet; then the concrete front of the big stands
            double cut; Line ring = RimAt(Ring(14.6, 181, 181, 189, 216, 233, 239), 58.6, out cut); WallAt(ring, -50, 50, 0, 0, 20.5, -1, Of(Stuff.Cast, Bare)); Bank(Walls, -45, 45, 12, .3, 24, .3, 0x8B9088, 44); Pens(-45, -Pen, 1, Of(Stuff.Cast, Bare), -1); Pens(Pen, 45, 2, Of(Stuff.Cast, Bare), -1);
            Deck(Walls, -Pen, Pen, 1.8, HighAt(0) + .2, new Tier { Rows = 4, Pitch = 2.9, Rise = 1.2, Seats = new int[] { Terra }, People = .6, Ground = true, Face = 0x39443F, Shell = -1, Back = 0, EyeFrom = -7, EyeTo = 7, EyeRgb = 0x39443F }); foreach (int s in new int[] { -1, 1 }) Vacant(new Vec(s * 77, 0, 326.8), new Vec(0, 0, -1), 1, 1, 14, 20);       // two seats of the last row lie under the edge of the deck above
            // dark brown field level from pole to pole round behind home
            LowerBowl(ring, new Tier { Rise = 1.2, Seats = new int[] { Brown }, People = .5, Shell = -1 }, 15, 0xA39E93); WallAt(ring, 50, 310, 4.4, 0, 20.6, -1, Of(Stuff.Cast, Bare));

            // terracotta, a press and club level with windows, orange, and yellow at the very top
            Edge a = Deck(ring, -180, 180, 0, 24.1, new Tier { Rows = 9, Seats = new int[] { Terra, 0xA8432C }, People = .42, Face = Light, FaceOf = Stuff.Cast, FaceHigh = 5, Shell = -1, Back = 2, BackRgb = Bare });
            Edge b = Deck(ring, -180, 180, 17, 51, new Tier { Rows = 8, Rise = 1.9, Seats = new int[] { Orange, 0xD87229 }, People = .34, Face = Bare, FaceOf = Stuff.Cast, FaceHigh = 9.5, Shell = -1, Back = 2, BackRgb = Bare }); Windows(ring, -180, 180, 16.4, 43.2, 48.4, 11, 2.2, Glass0);
            Edge c = Deck(ring, -180, 180, b.D + 1.2, b.Y + 3, new Tier { Rows = 7, Rise = 2.1, Seats = new int[] { Yolk, 0xE9B432 }, People = .2, Face = Light, FaceHigh = 3, Shell = Bare, Back = 4, BackRgb = Bare }); Tunnels(ring, -66, 66, b.D + 7.8, b.Y + 7.2, 66, 6.6, Bare);

            // new in 1986: glass boxes all round the rim under a narrow roof edge with its ring of lamps
            double foot = c.Y + 4.5, d = c.D - 4; Deck(ring, -180, 180, d, foot + 9, new Tier { Rows = 1, Pitch = 9, Rise = 0, Kind = Sit.Bare, People = 0, Face = Light, FaceHigh = 9, Shell = Bare, Back = 0 }); Windows(ring, -180, 180, d - .5, foot + 1, foot + 8.4, 13, 1.3, 0x54788C);
            double top = foot + 13; Lay(ring, cut, -180, 180, d - 5, d + 7, top, top, 0xC8C3B6, Light, 2.3); Facade(ring, d + 10.4, foot + 9, 17, 3.4, 2.4, Light, 0x6A7375, 0, 15, 32, 45, 62, 74); Band(ring, cut, d - 4.2, top + .2, top + 6, Housing); Ribs(ring, cut, d - 2.6, d + 7, top, top, 26, 0xB9B4A8); Lamps(ring, cut, d - 4.3, top + 3.1, 5.4, 1.8);

            // two big black boards on top, the pictures left, the line score right, and the bell between them
            foreach (int s in new int[] { -1, 1 }) { Facet q = Facets(ring, s * 14 - 4.4, s * 14 + 4.4, 1, d - 8.5, foot + 11)[0]; Vec m = q.Mid, n = q.N; Box(m, n, 60, 30, 5, Black1, Light); Legs(m - n * 3, n, 40, c.Y - 12, foot - 3, 3, .8, Steel); if (s < 0) { Live(m + n * .3, n, 54, -1); Vec x = RightOf(n), f = m - n * 2.4 + Up * 14.8; Fly(f - x * 19.6, 9.2, 9.7, Flag.Away); Fly(f + x * 11.9, 9.2, 9.7, Flag.Home); } else LampBoard(m + n * .2, 56, 26, Lines, Amber, 0, 0, -1, 0, 0, n); }
            LensHigh = 46; LensBack = 3.2; LensAim = 58; LensRight = 34; BoardMid = BoardMid + Up * 14; Under(ring, 0xA9A8A0); Bell(On(ring, 0, d - 2, top + .5)); Star(On(ring, 33, b.D + 7.4, b.Y + 7.2));

            Outside(ring);
        }

        /// <summary>The replica of the old bell on the catwalk at the very top: yoke, waist, lip and the crack.</summary>
        void Bell(Vec foot)
        {
            Vec n = new Vec(0, 0, -1), x = RightOf(n); Shape g = Still; g.Ink(0x59626A, 47); Slab(g, foot + Up * 1.2, x * 15, Up * 1.2, n * 7); foreach (int s in new int[] { -1, 1 }) { Slab(g, foot + x * (s * 12.4) + Up * 14, x * .9, Up * 13, n * 1.4); Beam(g, foot + x * (s * 12.4) + Up * 14 - n * 5, foot + x * (s * 12.4) + Up * 24, .5, 5); }
            g.Ink(0x6E4A2E, 47); Slab(g, foot + Up * 27.4, x * 13.6, Up * 1.9, n * 1.8); Slab(g, foot + Up * 29.8, x * 8.6, Up * 1.1, n * 1.6); double[] y = { 4.2, 4.9, 6.2, 8.4, 12, 16.5, 20.4, 22.6, 24, 24.8 }, r = { 8.9, 9.1, 8.3, 7.1, 6.2, 5.7, 5.3, 4.5, 2.8, .2 }; Vec[] p = new Vec[y.Length]; for (int i = 0; i < y.Length; i++) p[i] = foot + Up * y[i];
            g.Ink(0xBA7A34, 47); g.Tube(p, r, 22); g.Ink(0x8C5629, 47); foreach (double h in new double[] { 6.4, 19.8 }) { double w = h < 10 ? 8.3 : 5.5; g.Tube(new Vec[] { foot + Up * (h - .4), foot + Up * h, foot + Up * (h + .4) }, new double[] { w, w + .3, w }, 22); }
            g.Ink(0x3E2716, 47); Vec last = new Vec(); double[] cy = { 4.4, 6.4, 8.4, 10.6, 12.6, 14.6 }, cr = { 9.05, 8.25, 7.12, 6.6, 6.13, 5.95 }, ca = { .20, .27, .19, .28, .21, .25 }; for (int i = 0; i < cy.Length; i++) { Vec q = foot + Up * cy[i] + (n * Math.Cos(ca[i]) + x * Math.Sin(ca[i])) * (cr[i] + .1); if (i > 0) Beam(g, last, q, .3, 5); last = q; }
        }

        /// <summary>Where the longest homer came down: a yellow star on the dark front of an exit tunnel, high up in right field.</summary>
        void Star(Vec p)
        {
            Vec n = Home(p), x = RightOf(n), m = p + Up * 4.6 + n * 1.2; Box(m, n, 11, 11, 7, 0x2A3034, Light); Vacant(m, n, 5.7, 7, m.Y - 10, m.Y + 5.4); Vec c = m + n * .35; Still.Ink(0xF6C832, 47); for (int i = 0; i < 5; i++) { double w = Math.PI / 2 + i * Math.PI * .4; Vec tip = Ray(c, x, w, 4.5), l = Ray(c, x, w - Math.PI / 5, 1.8), r = Ray(c, x, w + Math.PI / 5, 1.8); Still.Tri(tip, l, r, n); Still.Tri(c, l, r, n); }
        }
        static Vec Ray(Vec c, Vec x, double w, double r) { return c + x * (Math.Cos(w) * r) + Up * (Math.Sin(w) * r); }

        /// <summary>A flat sports park in the south of the city: car parks on every side, a round hall, rows of brick houses beyond.</summary>
        void Outside(Line ring)
        {
            Land = 0x79915C; CarPark(At(0, 640, 0), 1100, 310, .4); CarPark(At(102, 480, 0), 300, 560, .4, 90); CarPark(At(-102, 480, 0), 300, 560, .4, 90); Grove(ring, -180, 180, 92, 112, 110, 6.5);
            Vec h = At(36, 760, 0); Far.Ink(0xC9BFAE, 103); Drum(Far, h, 0, 44, 92, 98, 28); Far.Ink(0x8D5A46, 47); Drum(Far, h, 44, 52, 100, 96, 28); Town(-62, 62, 560, 760, new Homes { High0 = 20, High1 = 24, Wide0 = 17, Wide1 = 20, Street = 66, Top = Top.Flat, Share = .8 }); Road(9, 40, false, 24, 0x8D8F90, At(74, 800, 0), At(30, 890, 0), At(-20, 910, 0), At(-70, 860, 0));
        }
    }
}

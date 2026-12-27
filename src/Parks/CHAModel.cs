using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Comiskey Park, Chicago, 1986: long straight dark green walls with a yellow line under roofed double decks that go all the way round, open only in dead centre, where the blue scoreboard with its nine pinwheels stands over the bleachers and the bullpens.</summary>
    sealed class CHAModel : OldPark
    {
        const int Wall0 = 0x27654C, Inner = 0x2E7774, Seat = 0x2F8052, Shade = 0x2A6049, Roof0 = 0x4C7A66, Cream = 0xECE8DB, Gold = 0xF0C62A, Blue = 0x2F5AB4, Grey = 0xA3ADA5, Amber = 0xFFB13B, Red = 0xCF4030;
        const double Gap = 13.2, Eye = 3.6;     // where the stands end beside the bleachers; the empty block behind the pitcher
        public CHAModel(Render r) : base(r) { }

        protected override void Build()
        {
            // midsummer in the Middle West
            Weather(Day.Clear); Mower = Mow.Stripes; MowWide = 20; Land = 0x6F9455;

            // concrete with the yellow line; in centre the lower inner fence; in both alleys openings with screens, behind them the picnic tables
            Wall(-60, 60, Yellow, Of(Stuff.Concrete, Wall0)); Wall(-13, 13, Mul(Inner, 1.25), Of(Stuff.Pads, Inner)); FoulWall(Gold, Of(Stuff.Concrete, Wall0)); foreach (int s in new int[] { -1, 1 }) { for (int i = 0; i < 4; i++) { double a = s * (26.4 + i * 2.6); Wall(a - .95, a + .95, Yellow, Of(Stuff.Concrete, Wall0, 2.6), Of(Stuff.Fence, 0x9DB0A6, 8.3), Of(Stuff.Concrete, Wall0)); } Picnic(s); }
            foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.4, 2.6, 5, "347", White); Sign(s * 21.4, 2.6, 5, "382", White); Sign(s * 11.6, 1.6, 4.4, "409", White); }
            Poles(0xF7CB2B, 64, false); Verge(); Dugouts(Shade, Cream, 0x1B2620);

            // two decks from the left side of the bleachers round behind home to the right side, a flat roof over everything
            Edge low = FoulSeats(Gap, 360 - Gap, new Tier { Rows = 13, Seats = new int[] { Seat }, People = .8, Shell = Cream, ShellOf = Stuff.Brick }); Tier up = new Tier { Rows = 10, Rise = 1.9, Seats = new int[] { Seat }, People = .8, Face = Shade, FaceHigh = 4.5, Stripe = Gold, Posts = 27, PostRgb = White, Shell = Cream, ShellOf = Stuff.Brick, Lift = a => Dip(a, 7, 50, 105) };
            double d = low.D - 14, y = low.Y + 13; Edge u = Deck(Walls, Gap, 360 - Gap, d, y, up); Tier plain = new Tier { Rows = 13, Ground = true }; foreach (int s in new int[] { -1, 1 }) { Cheek(s * Gap, -s, d, y, up); Cheek(s * Gap, -s, 5.4, low.Y - 13 * plain.Rise, plain); } double y1 = u.Y + 11.5; Cover(Walls, Gap, 360 - Gap, d + 3, u.D + 3, y1, y1 + 2, Roof0, White, 0xB9C8C4); Props(Walls, Gap, 360 - Gap, d + 5, a => y + 1.9 + Dip(a, 7, 50, 105), y1, 27, .42, White);
            // bright round openings in the back wall of the lower deck; outside white brick with rows of arches
            foreach (int s in new int[] { -1, 1 }) Openings(Walls, s < 0 ? -45 : Gap + 1, s < 0 ? -Gap - 1 : 45, low.D + 1.1, low.Y + 4, 13.5, 8, 9.5, true, 0xCFE4F2, true); Openings(Walls, 45, 315, u.D + .9, 22, 17, 10.5, 13, true, 0xCFE4F2, true); Openings(Walls, 45, 315, u.D + 1.4, 2, 17, 10.5, 15, false, 0x6F7F78, false); Outer = u.Y + 3; Band(Walls, 45, 315, u.D, 37, 38.6, 0xC9C2B0, 47); Band(Walls, 45, 315, u.D, 18.2, 19.4, 0xC9C2B0, 47); Openings(Walls, 45, 315, u.D + 1.4, 22, 17, 10.5, 13, false, 0x6F7F78, false);
            foreach (int s in new int[] { -1, 1 }) { foreach (double a in new double[] { 20, 33, 60, 88, 122 }) Tower(On(Walls, s * a, u.D - 13, y1 + 1.2), y1 + 40, a < 40 ? 7 : 8, 4, Mast.Lattice, 0xC9D1CC, 7); }

            // dead centre: bullpens behind the fence, a green wall, grey benches with the empty block and the row of loudspeakers
            Pens(-13, 0, 2, Of(Stuff.Concrete, Wall0), Cream); Pens(0, 13, 1, Of(Stuff.Concrete, Wall0), Cream);
            // the fence between the two pens, with a post where it meets the wall behind them
            { Line c = Walls.Part(0, 13); Vec f = c.At(0, .3, HighAt(0) + .06), g = c.At(0, PenBack, PenTop + .06), e = c.At(0, PenBack, 0), x = RightOf(Home(e)); Still.Ink(Cream, 47); Slab(Still, Vec.Mix(f, g, .5), x * .32, Vec.Cross((g - f).Unit, x).Unit * .16, (g - f) * .5); Still.Ink(Wall0, 44); Slab(Still, e + Up * (PenTop + .5) * .5, x * .85, Up * (PenTop + .5) * .5, Home(e) * .7); Still.Ink(Cream, 47); Slab(Still, e + Up * (PenTop + .68), x * 1.05, Up * .2, Home(e) * .9); }
            double b0 = PenBack + 1.4; Edge mid = Deck(Walls, -12.6, 12.6, b0, PenTop, new Tier { Rows = 10, Kind = Sit.Benches, Seats = new int[] { Grey }, Ground = true, Face = Wall0, FaceOf = Stuff.Concrete, EyeFrom = -Eye, EyeTo = Eye, EyeRgb = 0x2A6A4C, Shell = Cream, ShellOf = Stuff.Brick });
            Bank(Walls, -12.9, 12.9, PenBack + .8, PenTop - .5, b0 + .3, PenTop - .5, 0xB9B5AB, 44); foreach (int s in new int[] { -1, 1 }) { Slope(s, b0, b0 + 33); Cheek(s * 12.6, s, b0, PenTop, new Tier { Rows = 10, Ground = true }); }
            foreach (double a in new double[] { -Eye, Eye }) Rail(Walls, a, b0, PenTop + .2, mid.D, mid.Y, 3, White); for (int i = 0; i < 8; i++) { double a = (i - 3.5) * Eye / 4.4; Vec p = On(Walls, a, b0 + .2, PenTop + 2.6); Disc(p, Home(p), 1.75, 1.4, 0x59635F, 14); Disc(p + Home(p) * .12, Home(p), 1.05, .3, 0x2E3633, 12); }

            // the foul poles bend back at the top and join the roof
            Thin.Ink(0xF7CB2B, 47); foreach (int s in new int[] { -1, 1 }) { Vec p = Beyond(s * 45, 0, 64), q = On(Walls, s * 44.6, d + 3, y1 - 1), o = new Vec(q.X - p.X, 0, q.Z - p.Z); Thin.Tube(new Vec[] { p, p + Up * 4 + o * .04, p + Up * 7 + o * .16, q }, new double[] { .46, .46, .42, .36 }, 8); }
            Exploder(Beyond(0, 66, mid.Y + 27)); Fly(Beyond(-11.6, 66, 0), 86, 17, Flag.Stars);

            // the south side: bungalows and two-flats, trees, car parks; the motorway in the east
            Town(-64, 64, 150, 400, new Homes { Wide0 = 20, Wide1 = 26, Deep = 34, High0 = 15, High1 = 27, Gap = 9, Street = 74, Top = Top.Gable }); Trees(-13, 13, 84, 112, 16, 6.5, Leaf.Round); Trees(-64, 64, 120, 420, 190, 7, Leaf.Round); Trees(110, 250, 150, 330, 60, 8, Leaf.Round);
            CarPark(At(96, 420, 0), 300, 250, .7, 90); CarPark(At(-96, 420, 0), 300, 250, .7, 90); Road(9, 46, false, 30, 0x8D8F90, At(30, 980, 0), At(48, 800, 0), At(70, 720, 0), At(100, 760, 0), At(122, 980, 0));
        }

        /// <summary>The wedge between the end of the double deck and the bleachers: a planted slope that rises like the seats on both sides.</summary>
        void Slope(int s, double near, double far)
        {
            double top = HighAt(s * 100.0) - .4; Vec a0 = On(Walls, s * (Gap - .05), 1.1, top), b0 = On(Walls, s * 13.02, near, top - .6), n = new Vec(0, 1, -.4).Unit; Still.Ink(0x4F8F3C, 81); const int N = 6; for (int i = 0; i < N; i++)
            {
                double d0 = near + (far - near) * i / N, d1 = near + (far - near) * (i + 1) / N; Vec p = On(Walls, s * Gap, d0, top + .409 * d0), q = On(Walls, s * Gap, d1, top + .409 * d1), u = On(Walls, s * 12.62, d0, PenTop - .4 + .409 * (d0 - near)), v = On(Walls, s * 12.62, d1, PenTop - .4 + .409 * (d1 - near));
                if (i == 0) { Still.Tri(a0, p, u, n); } Still.Quad(u, p, q, v, n); if (i == N - 1) { Still.Ink(Cream, 85); Fence(Still, v, q, -1, v.Y, q.Y, Home(p) * -1, 0); } if (i % 2 == 1) for (int k = 1; k < 4; k++) Put(Leaf.Bush, Vec.Mix(Vec.Mix(p, u, k / 4.0), Vec.Mix(q, v, k / 4.0), .3 + .15 * k), 2.6 + (i + k) % 3 * .6, k % 2 == 0 ? 0x4B9136 : 0x5AA03E, k * 70);
            }
        }

        /// <summary>A shady room behind the wall of one alley: floor, tables and guests, seen through the screens.</summary>
        void Picnic(int s)
        {
            double a0 = s < 0 ? -36 : 24.6, a1 = a0 + 11.4; Bank(Walls, a0, a1, 1.5, 1.45, 5.3, 1.45, 0xB9B5AB, 44); WallAt(Walls, a0, a1, .4, -.3, 2.45, -1, Of(Stuff.Concrete, Wall0)); Line l = Walls.Part(a0 + .8, a1 - .8).Even(2.9, 3.1);
            for (int i = 1; i + 1 < l.P.Count; i++) { Vec p = l.At(i, 2.7, 1.5), n = -l.Out[i].Unit; if (i % 4 == 0) { Still.Ink(0xB5513F, 47); Slab(Still, p + Up * 1.4, RightOf(n) * 2.6, Up * .2, n * 1.1); } else Fan(p, n, 1.22, 9000 + (s > 0 ? 1 : 0), n); }
        }

        // ------------------------------------------------------------------ the exploding scoreboard

        Vec hub, look; const double Step = 14.2; static readonly int[] Wheel = { 0x3FA35A, 0xE8602C, 0x3FA35A, 0xF2C62E, 0xD63A30, 0xF2C62E, 0x3FA35A, 0xE8602C, 0x3FA35A };
        static double Mast0(int i) { return 38 - (i - 4) * (i - 4) * .62; }
        /// <summary>A blue box with two dark screens, a clock between them, plain panels in red, light blue and yellow, a red disc on top, and over it nine pinwheels on poles in an arch.</summary>
        void Exploder(Vec m)
        {
            Vec n = Home(m), x = RightOf(n); hub = m + n * .8; look = n; Panel(m - n * 4, n, 0, 0, 128, 42, 4, Blue, 47); foreach (double k in new double[] { -21, 21 }) Panel(m, n, 0, k * .99, 128.6, 1.2, .5, White, 47); foreach (double k in new double[] { -64, 64 }) Panel(m, n, k * .995, 0, 1.2, 42, .5, White, 47);
            foreach (int s in new int[] { -1, 1 })
            {
                Panel(m, n, s * 33.5, 0, 57, 27.4, .5, 0x1A1D21, 55); Panel(m, n, s * 33.5, 17, 57, 4.6, .5, Red, 47); Panel(m, n, s * 33.5 - 14.4, -17, 28, 4.6, .5, s < 0 ? 0x86BEE8 : 0xF2CB45, 47); Panel(m, n, s * 33.5 + 14.4, -17, 28, 4.6, .5, s < 0 ? 0xF2CB45 : 0x86BEE8, 47);
            }
            Live(m + n * .7 - x * 33.5, n, 54, -1); LampBoard(m + n * .7 + x * 33.5, 54, 25.6, "{away}|{awayruns}|{awayhits}|{awayerrors}\n{home}|{homeruns}|{homehits}|{homeerrors}\n{inning}|{time}\nB {balls}|S {strikes}|O {outs}", Amber, 0, 0, -1, 0, 0, n);
            Clock(m + n * .9 + Up * 1.5, 3.4, 0xF7F3E4, White); Panel(m, n, 0, -10.5, 7, 7.5, .5, 0xF2CB45, 47); Legs(m - n * 4, n, 108, 0, m.Y - 20, 7, 1.1, 0x9FB0BC); Disc(m + Up * 25 + n * .6, n, 8, 1.6, White, 28); Disc(m + Up * 25 + n * .8, n, 7.1, .3, Red, 28);
            Still.Ink(0xE8ECEC, 47); for (int i = 0; i < 9; i++) Beam(Still, m + x * ((i - 4) * Step) - n * 1.4 + Up * 20, m + x * ((i - 4) * Step) - n * 1.4 + Up * Mast0(i), .55, 7); LensBack = 4.3; LensAim = 33.5; LensRight = 0;
        }
        static readonly Shape blades = new Shape(); static Model wheels; double turned, seen = -1;
        /// <summary>The pinwheels turn slowly in the wind, and fast as long as the stands celebrate a home run.</summary>
        public override void Add(Shot s, GameState g)
        {
            base.Add(s, g); if (s.Lens.Parallel || s.Lens.Reach < 50) return; if (r.Time != seen)
            {
                if (seen >= 0) turned += Math.Max(0, Math.Min(.1, r.Time - seen)) * (.35 + 6 * g.Party); seen = r.Time; blades.N = 0; Vec x = RightOf(look); const int K = 10; const double R = 6.1; for (int i = 0; i < 9; i++)
                {
                    Vec c = hub + x * ((i - 4) * Step) + Up * Mast0(i); double w0 = (i % 2 == 0 ? 1 : -1) * turned + i * .7; for (int k = 0; k < K; k++)
                    {
                        double a = w0 + k * 2 * Math.PI / K, b = a + 2 * Math.PI / K, m = (a + b) / 2; Vec p = c + (x * Math.Cos(a) + Up * Math.Sin(a)) * R + look * .9, q = c + (x * Math.Cos(m) + Up * Math.Sin(m)) * R + look * .45, t = c + (x * Math.Cos(b) + Up * Math.Sin(b)) * R, h = c + look * .5; blades.Ink(k % 2 == 0 ? Wheel[i] : 0xF6F4EA, 47); blades.Tri(h, p, q, look); blades.Tri(h, q, t, look); blades.Tri(h - look * .3, t - look * .3, q - look * .3, -look); blades.Tri(h - look * .3, q - look * .3, p - look * .3, -look);
                    }
                    blades.Ink(0xF6F4EA, 47); blades.Ball(c + look * .9, .9, .9, .6, 5);
                }
                if (wheels == null) wheels = new Model(blades); else wheels.Mesh.Upload(blades.V, blades.N, true);
            }
            Still(s, wheels, true);
        }
    }
}

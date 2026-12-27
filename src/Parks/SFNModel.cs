using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Candlestick Park, 1986: a closed ring of bare grey concrete with half empty orange-red seats, a wire fence one looks through, bare ground behind it, the crooked block of football seats in right field, a long black strip of a scoreboard on the lip of the upper deck, red light masts round the rim, the bare hill over left field and fog coming over the edge.</summary>
    sealed class SFNModel : WestModel
    {
        const int Wire = 0xC2C7C8, Rail0 = 0x4A5054, Plaque = 0xB23A2E, Red = 0xE0562C, Red2 = 0xD2452E, Stone = 0xB4B2AB, Shade = 0x9C9A94, Sand = 0xD9B987, Mast0 = 0xB8402F, Hill0 = 0xA88A58, Bulb = 0xFFE3A6;
        const double Strip0 = 23, Wall0 = 8, End = 10;       // depth of the bare strip in left, height of the red wall behind it, where the lower stand ends
        public SFNModel(Render r) : base(r) { }

        static double Bay(double a) { double u = (a + 46) / 56; return u * u >= 1 ? 0 : 246 * (1 - u * u) * (1 - .35 * u * u) + 7 * Math.Sin(a * .23) * (1 - u * u); }

        protected override void Build()
        {
            // a cold afternoon: grey fog over a pale blue sky, low sun; orange-red clay
            Weather(Day.Hazy); SkyTop = 0x7C9BBB; SkyMid = 0xA6BBCC; SkyLow = 0xDEE3E5; Clouds = .78; GroundShade = 0xBDBBB2; Haze = 0xDCE2E5; HazeThick = .5; SunLight = .82; SkyLight = .62; Track = 0xBE6B43; Dirt0 = 0xBA6B42; Mower = Mow.Diagonal; MowWide = 20; Land = 0x8E8F88;

            // bare wire under a dark rail, posts that stick out above it, small red plaques
            Wall(-60, 60, Rail0, Of(Stuff.Fence, Wire)); FoulWall(Stone, Of(Stuff.Concrete, Stone)); Line w = Walls.Part(-45, 45); Still.Ink(0xA9AFB2, 47); double since = 99; for (int i = 0; i + 1 < w.P.Count; i++) { Vec a = w.P[i], b = w.P[i + 1]; double l = (b - a).Length; int posts = Math.Max(1, (int)Math.Round(l / 10)); for (int m = 0; m < posts; m++, since += l / posts) if (since > 14) { since = 0; Vec p = Vec.Mix(a, b, m / (double)posts) + w.Out[i].Unit * .15; Beam(Still, new Vec(p.X, 0, p.Z), new Vec(p.X, 10.8, p.Z), .24, 6); } }
            foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.4, 3.3, 3.4, "335", White, Plaque); Sign(s * 23.5, 3.3, 3.4, "365", White, Plaque); } Sign(0, 3.3, 3.4, "400", White, Plaque);
            Poles(0xF7CB2B, 60, true); Dugouts(0x8E8C86, Stone, 0x2A2D2E); FoulPens(160, 0x6B4A30);

            // bare tan ground between the wire and the stands
            Bank(Walls, -50, 50, 0, .12, 62, .12, Sand, 81);
            // the lower stand beside the lines and, behind the gap, in left field on a red padded wall
            FoulSeats(45, new Tier { Rows = 11, Seats = new int[] { Red, Red2 }, People = .5, Shell = Shade }); Edge e = Deck(Walls, -47, -End, Strip0 + 1.4, Wall0, new Tier { Rows = 8, Seats = new int[] { Red, Red2 }, People = .48, Ground = true, Face = Stone, Shell = Shade }); WallAt(Walls, -47, -End, Strip0, 0, Wall0 + .6, 0xD8D4C8, Of(Stuff.Pads, Plaque));
            // the football seats: a straight block, crooked to the fence
            Line crook = Through(new Vec(31, 0, 356), new Vec(145.6, 0, 268.8)); Deck(crook, -90, 90, 0, Wall0, new Tier { Rows = 10, Rise = 1.24, Seats = new int[] { Red, Red2 }, People = .5, Ground = true, Face = Stone, FaceOf = Stuff.Cast, Shell = Shade });

            // the upper deck goes all the way round, under a lip of bare concrete; its rear wall closes the dark below
            Tier up = new Tier { Rows = 13, Rise = 2, Seats = new int[] { Red, Red2, Red }, People = .4, Face = Stone, FaceOf = Stuff.Cast, FaceHigh = 5.5, Shell = Stone, Posts = 44, PostRgb = Stone }; Edge rim = Deck(Walls, -180, 180, 45, 32, up); WallAt(Walls, -End, 56, 62, 0, 33, -1, Of(Stuff.Cast, 0xD6D4CD));
            const int Lip = 0xD2D0C8; foreach (int k in new int[] { 0, 1 }) { int n0 = Still.N; double a = k == 0 ? -45 : 45, b = k == 0 ? 45 : 315; Roof(Walls, a, b, rim.D - 8, rim.D - 1, rim.Y + 14.5, rim.Y + 13.2, Lid.Flat, Lip, Lip, 1.6, 0, 0); Roof(Walls, a, b, rim.D - 1, rim.D + 3.4, rim.Y + 13.2, rim.Y + 9.4, Lid.Flat, Lip, Lip, 1.2, 0, 0); Roof(Walls, a, b, rim.D + 3.4, rim.D + 5, rim.Y + 9.4, rim.Y + 1.5, Lid.Flat, Lip, Lip, 1.2, 0, 0); Raise(n0); Lining(Walls, a, b, 0xC4C2BA, rim.D - 7.9, rim.Y + 12.7, rim.D - 1, rim.Y + 11.6, rim.D + 2.5, rim.Y + 8.2, rim.D + 3.4, rim.Y + .6); } Strip();

            // red light masts outside the rim, the bare hill behind left field, car parks, fog
            foreach (double a in new double[] { -36, -14, 14, 36 }) Mast3(a, rim.D + 12, rim.Y + 58); foreach (double a in new double[] { 76, 118, 242, 284 }) Tower(On(Walls, a, rim.D + 12, 0), rim.Y + 64, 9, 3, Mast.Lattice, Mast0, 14);
            Rolling(-100, 12, 450, 290, Bay, Hill0, 81, .025); CarPark(At(28, 520, 0), 420, 186, .4, -28); CarPark(At(100, 480, 0), 420, 186, .4, 90); Trees(-72, 0, 230, 470, 190, 3.4, Leaf.Bush, 0x8E9A52, 0x7E8E4A, 0x9A9450, 0x6E8044); Trees(-60, -8, 180, 300, 26, 5, Leaf.Round, 0x6E8046, 0x7E8E4A); Fog();
            foreach (double a in new double[] { -34, -29.6, -29, -24.6, -18, -17.4, -13 }) { Vec p = On(Walls, a, 5 + 3 * Math.Sin(a * 3), .15); Fan(p, new Vec(0, 0, 60) - p, 1.15, 900, new Vec(0, 0, 60) - p); }
        }
        protected override double LandAt(Vec p) { return Math.Max(base.LandAt(p), Roll(p, 450, 290, Bay, .025) - .5); }

        /// <summary>The electronic board: a very long low strip on the lip of the upper deck in left field; it bends with the deck.</summary>
        void Strip()
        {
            const double D = 43.3, Mid = 34, H = 14; double[] a = { -33, -22.3, -21.7, -11.3, -10.6, -7.9 }; string[] t = { "~|{innings}|R|H|E\n~{away}|{awayline}|{awayruns}|{awayhits}|{awayerrors}\n~{home}|{homeline}|{homeruns}|{homehits}|{homeerrors}", "<AT BAT  {batter}|{avg}\n<PITCHER  {pitcher}|{era}\nBALL {balls}    STRIKE {strikes}    OUT {outs}", "{inning}\n{time}" };
            WallAt(Walls, -33.6, -7.4, D, Mid - H / 2 - 1, Mid + H / 2 + 1, 0x3A4147, Of(Stuff.Plain, Board0));
            for (int i = 0; i < 3; i++) { Vec p = On(Walls, a[i * 2], D, Mid), q = On(Walls, a[i * 2 + 1], D, Mid), n = Norm(p, q); LampBoard((p + q) * .5 + n * .5, (q - p).Length, H, t[i], Bulb, 0, 0, -1, 0, 0, n); if (i == 1) { BoardMid = On(Walls, -22, D, Mid); BoardFace = Home(BoardMid); BoardWide = 122; } }
        }
        /// <summary>A light mast: three red posts with braces and a bank of lamps.</summary>
        void Mast3(double a, double d, double top) { Vec p = On(Walls, a, d, 0), n = Home(p), x = RightOf(n); Still.Ink(Mast0, 47); for (int i = -1; i < 2; i++) Beam(Still, p + x * (i * 9), p + x * (i * 9) + Up * top, .9, 7); for (double y = 14; y + 20 < top; y += 20) for (int i = -1; i < 1; i++) { Beam(Still, p + x * (i * 9) + Up * y, p + x * (i * 9 + 9) + Up * (y + 20), .35, 4); Beam(Still, p + x * (i * 9) + Up * (y + 20), p + x * (i * 9 + 9) + Up * (y + 20), .35, 4); } Tower(new Vec(p.X, top - 8, p.Z), top + 6, 9, 3, Mast.None); }

        /// <summary>Sea fog that comes over the rim, mostly in centre and right field: long thin streaks that lie flat in the air, one above the other, each in many thin layers so that its edges fade away.</summary>
        void Fog()
        {
            double[] f = { -3, 300, 138, 100, 7, 4, 380, 168, 210, 11, 12, 270, 124, 170, 10, 20, 360, 146, 240, 14, 27, 240, 118, 150, 9, 33, 330, 172, 200, 11, 39, 290, 134, 220, 13, 48, 250, 114, 180, 10, 54, 340, 156, 220, 12, 66, 300, 130, 200, 11, 17, 185, 104, 110, 7, 30, 205, 112, 140, 8.5, 41, 190, 100, 120, 7.5, 23, 220, 122, 130, 8 }; for (int i = 0; i < f.Length; i += 5) Wisp(Beyond(Math.Min(44, f[i]), f[i + 1], f[i + 2]) + (f[i] > 44 ? RightOf(Home(Beyond(44, 100, 0))) * ((f[i] - 44) * 9) : new Vec(0, 0, 0)), f[i + 3], f[i + 4]);
        }
        double Fade = 1;
        void Wisp(Vec c, double half, double thick)
        {
            const int N = 26, K = 8; Vec n = Home(c), x = RightOf(n); for (int k = 0; k < K; k++) { Fade = k / (K - 1.0); double w = half * (1 - k * .10), t = thick * (1 - k * .115); Vec o = c + n * (k * 1.5); for (int i = 0; i < N; i++) { double u0 = i * 2.0 / N - 1, u1 = (i + 1) * 2.0 / N - 1, h0 = t * Lens0(u0), h1 = t * Lens0(u1), s0 = 1.6 * Math.Sin(u0 * 7 + c.X * .1) * (1 - u0 * u0), s1 = 1.6 * Math.Sin(u1 * 7 + c.X * .1) * (1 - u1 * u1); Sheet(o + x * (u0 * w) + Up * (s0 - h0 * .7), o + x * (u1 * w) + Up * (s1 - h1 * .7), o + x * (u1 * w) + Up * (s1 + h1), o + x * (u0 * w) + Up * (s0 + h0), n); } }
        }
        static double Lens0(double u) { double e = 1 - u * u; return e * e * (.8 + .2 * Math.Cos(u * 9)); }
        /// <summary>One thin layer of mist: the mesh of the wire fence, so fine that only its veil is left.</summary>
        void Sheet(Vec a, Vec b, Vec c, Vec d, Vec n) { int m = (int)(0xD2 + Fade * 0x28); Glass.Ink(m << 16 | (m + 5) << 8 | Math.Min(255, m + 9), 83); const double K = 90; Vec x = RightOf(n), light = SunFrom.Unit; foreach (Vec p in new Vec[] { a, b, c, a, c, d }) Glass.Vertex(p, light, Vec.Dot(p, x) * K, p.Y * K); }
    }
}

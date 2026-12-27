using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Three Rivers Stadium, Pittsburgh, 1986: a perfectly round bowl of bare concrete, the same on every side, red seats below, a club level behind windows, a huge upper deck in gold and dark orange with hardly anybody in it; a plain royal blue fence in one even curve, the picture board at the very top.</summary>
    sealed class PITModel : RoundModel
    {
        const int Royal = 0x2A5DB4, Red = 0xCB4034, Gold = 0xF0B73A, Pale = 0xF3CB62, Rust = 0xD2622B, Bare = 0xBDB8AC, Light = 0xCFCABD, Glass0 = 0x44596A, Black1 = 0x1B1F21, Amber = 0xFFC247;
        const double Pen = 38, Gap = 12.5;
        public PITModel(Render r) : base(r) { }

        protected override void Build()
        {
            // a grey-white, hazy sky over the three rivers; bright carpet, brown track
            Weather(Day.Hazy); SkyTop = 0x7FA6CC; SkyMid = 0xB4CADA; SkyLow = 0xE9E7DD; Clouds = .62; Carpet(0x3A8650, 0x48985C, 0xA8704A); TrackWide = 11;

            Wall(-60, 60, White, Of(Stuff.Plain, Royal)); FoulWall(White, Of(Stuff.Pads, Royal)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.6, 3, 4.8, "335", White); Sign(s * 27.6, 3, 4.8, "375", White); } Centre("400", 3, 4.8, White);
            Poles(0xF7CB2B, 76, true); Dugouts(0x55595C, Gold, 0x232B2E);

            // red field level: right behind the fence, in both corners behind the bullpens; round behind home as far as the ring
            Tier low = new Tier { Rows = 9, Seats = new int[] { Red, 0xBE3A30, 0xD24A3C }, Bands = Pattern.Mixed, People = .46, Shell = -1, Back = 0, Rise = 1.25 }; Tier field = low.Copy(); field.Ground = true; field.Rise = 1.35; Deck(Walls, -Pen, Pen, 1.5, HighAt(0), field);
            Pens(-45, -Pen, 2, Of(Stuff.Cast, Bare), Light); Pens(Pen, 45, 1, Of(Stuff.Cast, Bare), Light); Tier wing = field.Copy(); wing.Rows = 7; wing.Face = Bare; Deck(Walls, -45, -Pen, PenBack + 1.4, PenTop, wing); Deck(Walls, Pen, 45, PenBack + 1.4, PenTop, wing);

            // the club level: concrete with a band of windows, three gold rows on top; the restaurant with its high windows on the right side
            double cut; Line ring = RimAt(Ring(28, 195, 192, 198, 222, 238, 244), 48.6, out cut); LowerBowl(ring, low, 17, 0xAFAAA0); WallAt(ring, -52, 52, 5, 0, 27, -1, Of(Stuff.Cast, Bare)); Bank(Walls, -45, 45, 14.6, .3, 34, .3, 0xA9A8A0, 44); Edge c = Deck(ring, -180, 180, 0, 39, new Tier { Rows = 3, Rise = 1.5, Seats = new int[] { Gold }, People = .16, Face = Bare, FaceOf = Stuff.Cast, FaceHigh = 11.5, Shell = -1, Back = 3, BackRgb = Bare }); Windows(ring, -180, 41, -.5, 29.4, 35, 11, 2.6, Glass0); Windows(ring, 41, 68, -.55, 28.6, 37.4, 8, .8, 0x5C86A0); Windows(ring, 68, 180, -.5, 29.4, 35, 11, 2.6, Glass0);
            // the upper deck: gold in front, dark orange above; the board stands in a gap of its last rows
            Edge a = Deck(ring, -180, 180, 7, 53.6, new Tier { Rows = 6, Rise = 1.9, Seats = new int[] { Gold, Pale, Gold, Pale, Rust, 0xC85A28 }, People = .17, Face = Light, FaceOf = Stuff.Cast, FaceHigh = 6, Shell = -1, Back = 0 });
            // the rear wall of the upper seats reaches into the rim above it, so that no strip of sky shows between them
            Edge b = Deck(ring, Gap, 360 - Gap, a.D, a.Y, new Tier { Rows = 9, Rise = 2, Seats = new int[] { Rust, 0xC85A28, 0xDA6C30 }, People = .09, Face = Light, FaceHigh = .5, Shell = Bare, Back = 10.2, BackRgb = Bare }); foreach (int s in new int[] { -1, 1 }) Tunnels(ring, s < 0 ? -64 : Gap + 3, s < 0 ? -Gap - 3 : 64, a.D + 3.3, a.Y + 2, 74, 6.6, Bare);
            // painted seats where the longest homers came down
            foreach (double w in new double[] { 31, 36.5 }) { Vec p = On(ring, w, a.D + 3.3 * (w < 33 ? 2 : 4) + 1.9, a.Y + (w < 33 ? 4 : 8)), k = Home(p); Still.Ink(0xF4F0E2, 47); Slab(Still, p + Up * 1.3, RightOf(k) * 1.3, Up * 1.35, k * .85); }

            // the rim: bare concrete with one string of lamps
            double top = b.Y + 9; Under(ring, 0xA9A8A0); Lay(ring, cut, -180, 180, b.D - 8, b.D + 3, top + 2, top + 2, Light, Light, 2.3); Facade(ring, b.D + 1.45, top - 1, 30, 5, 2.6, Light, 0x6C7678, 0, 16, 34, 47, 66, 78); Band(ring, cut, b.D - 6.8, top + 2.2, top + 8, Housing); Ribs(ring, cut, b.D - 5.2, b.D + 3, top + 2, top + 2, 26, 0xBBB6A9); Lamps(ring, cut, b.D - 6.9, top + 5, 7.4, 2.1);

            // the board of 1983 at the very top: the picture in colours, black message board beside it
            WallAt(ring, -Gap - .5, Gap + .5, b.D + .3, 0, top + 1.2, -1, Of(Stuff.Cast, Bare)); Vec m = On(ring, 0, a.D + 13, a.Y + 17.4), n = new Vec(0, 0, -1), x = RightOf(n); Plinth(m, n, 114, a.Y, m.Y - 10.5, Bare); Box(m, n, 120, 20.4, 4, Black1, Light); Vec v = m - x * 38; Live(v + n * .3, n, 40, -1); BoardMid = v; LensHigh = 46; LensAim = 28; LensRight = 30; Fly(On(ring, -6.4, b.D - 6, top + 2.2), 15.2, 10, Flag.Away); Fly(On(ring, -3.4, b.D - 6, top + 2.2), 15.2, 10, Flag.Home);       // the flags of the two clubs stand on the rim behind the band with the lamps
            LampBoard(m + n * .2 + x * 21, 74, 17, "~|{innings}|R|H|E\n~{away}|{awayline}|{awayruns}|{awayhits}|{awayerrors}\n~{home}|{homeline}|{homeruns}|{homehits}|{homeerrors}", Amber, 0, 0, -1, 0, 0, n);

            Outside(ring);
        }

        /// <summary>The place where three rivers meet: water on two sides, golden bridges, the towers of the city across it, green hills.</summary>
        void Outside(Line ring)
        {
            Land = 0x6E9A54; Field(-20, 100, 520, 760, 0x5F8C9C, 94); Field(-80, -20, 560, 800, 0x5F8C9C, 94); Grove(ring, -70, 70, 85, 160, 120, 7.5); Grove(ring, 70, 290, 85, 200, 100, 8); Hills(-85, 100, 1010, 150, w => 74 + 18 * Math.Sin(w * .09) + 8 * Math.Sin(w * .33 + 1), 0x6A955C);
            Town(0, 42, 440, 620, new Homes { Front = Front.Office, Top = Top.Flat, High0 = 70, High1 = 210, Wide0 = 38, Wide1 = 66, Deep = 44, Gap = 24, Street = 90, Walls = new int[] { 0x7F8C94, 0xC9C2B0, 0x9A7B62, 0xA9BAC4 } }); Bridge(At(-14, 505, 0), At(-11, 815, 0)); Bridge(At(58, 505, 0), At(52, 800, 0)); CarPark(At(-110, 500, 0), 260, 310, .45, 80); CarPark(At(180, 420, 0), 480, 186, .4);
        }
        /// <summary>A golden steel arch over the river, its road hung from it.</summary>
        void Bridge(Vec a, Vec b)
        {
            Vec d = b - a, x = d.Unit, s = new Vec(-x.Z, 0, x.X); double l = d.Length; Far.Ink(0x7C8285, 75); Slab(Far, (a + b) * .5 + Up * 13, x * (l / 2 + 30), Up * 1.4, s * 13); foreach (double t in new double[] { .1, .9 }) { Far.Ink(0xC6BCA6, 85); Slab(Far, a + d * t + Up * 5, x * 5, Up * 9, s * 14); }
            Far.Ink(0xE9B933, 47); foreach (int k in new int[] { -1, 1 }) { Vec last = new Vec(); for (int i = 0; i <= 16; i++) { double t = .1 + .8 * i / 16, u = (t - .5) / .4; Vec p = a + d * t + s * (k * 13) + Up * (13 + 58 * (1 - u * u)); if (i > 0) Beam(Far, last, p, 2, 5); if (i % 2 == 0) Beam(Far, p, a + d * t + s * (k * 13) + Up * 13, .6, 4); last = p; } }
        }
    }
}

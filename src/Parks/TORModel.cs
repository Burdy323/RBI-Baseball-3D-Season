using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Exhibition Stadium, Toronto, 1986: a football ground. Low open stands round home and both lines; the only roof covers one long straight stand that begins close behind left field and runs away past centre. Behind right field lies the rest of the football carpet, with the scoreboard alone on two blue posts; the lake is behind the stands.</summary>
    sealed class TORModel : ParkModel
    {
        const int Blue = 0x2F74C0, Deep = 0x2A55A0, Teal = 0x3F9A9A, Alu = 0xB9BEC2, Turf0 = 0x3C8354, Turf1 = 0x47925E, Track0 = 0xA84A3C, Pale = 0xE9ECEA, Roof0 = 0x6C97C9, Bulb = 0xFFB13B, Post = 0xA9CFE3, Digit = 0xC5281F;
        // the long stand runs from A to B; U: along it, V: away from the field
        static readonly Vec A = new Vec(-218, 0, 218.4), B = new Vec(232, 0, 533.4), U = (B - A).Unit, V = new Vec(-U.Z, 0, U.X);
        const double First = 7, RowRise = 1.75, Rows = 20;
        public TORModel(Render r) : base(r) { }

        protected override void Build()
        {
            // pale, cool light from the lake; bright turf, brick-red track
            Weather(Day.Clear); SkyTop = 0x5B97D3; SkyMid = 0x9CC6E6; SkyLow = 0xE8EFF2; Clouds = .58; Haze = 0xDDE7EC; HazeThick = .34; SunRgb = 0xFFF5E4; Carpet(Turf0, Turf1, Track0); Land = 0x77A05C;

            // the fence: eight feet of blue pads, four feet of open wire above
            Wall(-60, 60, White, Of(Stuff.Pads, Blue, 8.9), Of(Stuff.Fence, 0xDFE5E6)); FoulWall(White, Of(Stuff.Pads, Blue));
            foreach (int s in new int[] { -1, 1 }) { Sign(s * 41.6, 2.4, 4.2, "330", Digit, White); Sign(s * 17.6, 2.4, 4.2, "375", Digit, White); } Centre("400", 2.4, 4.2, Digit, White);
            Poles(0xF4A62A, 72, true); Dugouts(Deep, White, 0x1B2620); FoulPens(150, 0xA9B0B3); Mounds(150, 0xB4684A);

            // low open stands: teal chairs behind home and third base, bare metal benches on the first base side, which run on past the pole
            Tier teal = new Tier { Rows = 17, Rise = 1.2, Seats = new int[] { Teal }, People = .5, Shell = 0xC4C6C4, BackRgb = Alu }, metal = teal.Copy(); metal.Seats = new int[] { Alu }; metal.Kind = Sit.Benches; metal.People = .44; FoulSeats(132, 315, teal);
            Vec[] c = Corners(); Vec e = c[c.Length - 1], dir = new Vec(122.9, 0, 239.3).Unit; e.Y = 0; double a1 = Math.Atan2(e.X, e.Z) * 180 / Math.PI + .6; FoulSeats(a1, 132, metal);
            Line pole = Walls.Part(a1, 60), past = Through(e + dir * 74, e, pole.P[0]); past.Out[past.Out.Count - 1] = pole.Out[0]; Still.Ink(0xB9B5AB, 44); for (int i = 0; i + 1 < past.P.Count; i++) if ((past.P[i] - e).Length < 1) Still.Quad(past.At(i, .4, 12.9), past.At(i + 1, .4, 12.9), past.At(i + 1, 5.5, 14.4), past.At(i, 5.5, 14.4), Up); { Line j = Walls.Part(a1 - .2, a1 + .2); int k = j.P.Count - 1; Still.Quad(j.At(0, .4, 12.74), j.At(k, .4, 12.74), j.At(k, 5.5, 14.22), j.At(0, 5.5, 14.22), Up); }
            metal.Ground = true; metal.Face = Blue; metal.FaceOf = Stuff.Pads; Deck(past, -180, 180, 5.4, 14.7, metal);

            // the long roofed stand: blue seats, black covers over the blocks behind the pitcher, lamps on the edge of the roof
            Line n = Through(A, B); Tier seats = new Tier { Rows = 10, Rise = RowRise, Seats = new int[] { 0x2F62B4 }, People = .47, Ground = true, Face = Deep, FaceOf = Stuff.Pads, Shell = -1, Back = .05, BackRgb = 0xAFAEA8, EyeFrom = -7.6, EyeTo = 8.4, EyeRgb = 0x46535F };
            Edge mid = Deck(n, -180, 180, 0, First, seats); Tier high = seats.Copy(); high.EyeFrom = high.EyeTo = 0; high.Ground = false; high.FaceHigh = 2.2; high.Face = 0xC4C1B8; high.FaceOf = Stuff.Plain; high.Back = 3; high.Shell = 0xC4C6C4; Edge rim = Deck(n, -180, 180, mid.D + 1.5, mid.Y + .6, high);
            Roof(n, -180, 180, -7, rim.D + 5, 59, 64, Lid.Flat, Roof0, Blue, 5.4, 0, 0); Beams(rim); LampRow(n, -180, 180, -4, 59.6, 46, 3, 2, 1.6);

            // the rest of the football field, the scoreboard far away on it
            Gridiron(); Bigboard();

            // the fair: halls, a white stage with a round roof, the cable car, behind them the towers of the city; a motorway behind the long stand
            Fair(); City(); Cable(); Road(15, 46, false, 44, 0x8F9294, new Vec(-1050, 0, -110), new Vec(-700, 0, 90), new Vec(-300, 0, 335), new Vec(60, 0, 590), new Vec(240, 0, 716), new Vec(620, 0, 925)); Trees(-62, -6, 150, 330, 92, 8, Leaf.Round); Trees(-6, 12, 196, 330, 28, 8, Leaf.Round); Trees(50, 62, 210, 420, 26, 7.5, Leaf.Round);
            foreach (double a in new double[] { 60, 78, 112 }) foreach (int k in new int[] { -1, 1 }) Tower(On(Walls, a + k * (a < 65 ? 1.6 : 3), 70, 0), 104, 3, 2, Mast.Single, Post); foreach (double a in new double[] { 235, 262, 300 }) Tower(On(Walls, a, 72, 0), 104, 4, 2, Mast.Single, Post);
            PressBox(new Vec(0, 0, -176), 60, 10, 42); Fly(Beyond(-49, 74, 0), 78, 18, Flag.Leaf);
            CarPark(At(-110, 452, 0), 200, 330, .3, 118); CarPark(At(172, 235, 0), 330, 84, .4); CarPark(At(93, 352, 0), 260, 124, .36, 90); Trees(105, 175, 176, 196, 26, 6, Leaf.Round); Trees(-178, -64, 130, 170, 46, 7.5, Leaf.Round); Trees(-150, -66, 330, 640, 90, 9, Leaf.Round);
            Lake(); Gulls();
        }
        /// <summary>A place by the measures of the football field: feet along the long stand, feet from its front towards the infield.</summary>
        static Vec Grid(double along, double before, double y) { Vec p = A + U * along - V * before; p.Y = (float)y; return p; }
        const double Goal = 398;        // the far end of the football field

        /// <summary>A number in dead centre, where the wall has a corner: every digit stands on the piece of wall behind it, the middle one right over the corner. plate: colour of a board behind it, which goes round the corner too.</summary>
        void Centre(string text, double up, double high, int rgb, int plate = -1)
        {
            double[] w = new double[text.Length]; double all = 0; for (int i = 0; i < w.Length; i++) { w[i] = high * (text[i] == '1' ? .5 : text[i] == '.' ? .3 : .62); all += w[i]; } double at = -all / 2; Vec d, m = Foot(0, out d); if (plate >= 0) foreach (int s in new int[] { -1, 1 }) { Foot(s * .02, out d); Vec n = Norm(new Vec(), d), a = m + Norm(new Vec(), new Vec(1, 0, 0)) * .34 + Up * (up - high * .16), b = m + d * (s * (all / 2 + high * .24)) + n * .34 + Up * (up - high * .16), t = Up * (high * 1.32); Still.Ink(plate, 47); Still.Quad(a, b, b + t, a + t, n); } for (int i = 0; i < w.Length; i++)
            {
                double x = at + w[i] / 2, half = w[i] / 2; at += w[i]; Vec p = x < 0 ? Foot(-.02, out d) : Foot(.02, out d); if (Math.Abs(x) < half * .7) { double rise = Math.Abs(d.Z) * (half + Math.Abs(x)); Letters(new Vec(x, up + high / 2, m.Z - .45 - rise), new Vec(0, 0, -1), high, text[i].ToString(), rgb); continue; } Vec n = Norm(new Vec(), d); Letters(m + d * x + n * .45 + Up * (up + high / 2), n, high, text[i].ToString(), rgb);
            }
        }

        /// <summary>Real, low mounds of earth over the painted ones of the kit's bullpens beside the foul lines, so that the edge of the track does not run through them. t: as in FoulPens.</summary>
        void Mounds(double t, int clay)
        {
            for (int s = -1; s <= 1; s += 2) { Vec dir = new Vec(s * 122.9, 0, 239.3).Unit, o = new Vec(s * 239.3, 0, -122.9).Unit, a = new Vec(s * 45.9, 0, -89.3) + dir * t - o * 13, b = a + dir * 46; Still.Ink(clay, 81); Drum(Still, a, .02, .24, 4.6, 4.4, 18); Drum(Still, b, .02, .16, 4.1, 3.9, 18); Still.Ink(White, 47); Slab(Still, a + Up * .3, dir * .28, Up * .06, o); Slab(Still, b + Up * .2, dir * .7, Up * .05, o * .7); }
        }

        /// <summary>The press box behind home: three storeys of glass between pale floors, on the rear edge of the stand.</summary>
        void PressBox(Vec m, double x, double z, double high)
        {
            Vec u = new Vec(1, 0, 0), w = new Vec(0, 0, 1); Lot(m, x + 3, Far.N); Far.Ink(0xD4D8D6, 103); Slab(Far, m + Up * (high / 2 - 6), u * x, Up * (high / 2 - 6), w * z); Far.Ink(0x5B7384, 47); Slab(Far, m + Up * (high - 7), u * (x - .6), Up * 6.6, w * (z - .5)); Slab(Far, m + Up * (high * .36), u * (x - 3), Up * 2.6, w * (z + .15));
            Far.Ink(0xE6E9E6, 47); foreach (double y in new double[] { high - 13.4, high - 6.9, high }) Slab(Far, m + Up * y, u * (x + 1), Up * .6, w * (z + 1)); for (int i = 0; i <= 15; i++) foreach (int k in new int[] { -1, 1 }) Slab(Far, m + Up * (high - 7) + u * (x * (i / 7.5 - 1) * .985) + w * (k * (z - .4)), u * .35, Up * 6.4, w * .3); Far.Ink(0xB9C0C0, 47); Slab(Far, m + Up * (high + 3) - w * 2, u * 14, Up * 2.6, w * 5);
        }

        /// <summary>Posts under the roof, white bands along its edge, ribs on top.</summary>
        void Beams(Edge rim)
        {
            double all = (B - A).Length; int c = 17; for (int i = 0; i <= c; i++) { double at = 1 + (all - 2) * i / c, d = 21; Vec p = A + U * at + V * d; Still.Ink(White, 47); Beam(Still, new Vec(p.X, First + 6 * RowRise, p.Z), new Vec(p.X, 58, p.Z), .62, 7); }
            { double d1 = rim.D + 4.6; Vec p = A - V * 6.6 + Up * 59.15, q = B - V * 6.6 + Up * 59.15, z = A + V * d1 + Up * 64.12, w = B + V * d1 + Up * 64.12, o = (Up * (d1 + 6.6) - V * 5).Unit; Still.Ink(Roof0, 87); foreach (int k in new int[] { 0, 1 }) { Vec a = Vec.Mix(p, z, k * .5), b = Vec.Mix(q, w, k * .5), c1 = Vec.Mix(q, w, .5 + k * .5), e = Vec.Mix(p, z, .5 + k * .5); double y0 = k * 40 + 4, y1 = y0 + 40; Still.Vertex(a, o, 0, y0); Still.Vertex(b, o, all, y0); Still.Vertex(c1, o, all, y1); Still.Vertex(a, o, 0, y0); Still.Vertex(c1, o, all, y1); Still.Vertex(e, o, 0, y1); } }
            Line l = Through(A, B); foreach (double a in new double[] { -7.5, -3.6, .4, 4.4, 8.3 }) { Vec p = On(l, a, .3, First + .5), q = On(l, a, 9 * 3.3 + 1, First + 9 * RowRise + .7); Still.Ink(0xDDE0DE, 47); Beam(Still, p, q, .16, 4); }
            foreach (double y in new double[] { 54.6, 56.4, 58.2 }) { Still.Ink(White, 47); Vec p = A - V * 7.12, q = B - V * 7.12, n = -V; Still.Quad(p + Up * y, q + Up * y, q + Up * (y + .5), p + Up * (y + .5), n); }
        }

        /// <summary>The unused half of the football field between the fence and the long stand, with a line every five yards.</summary>
        void Gridiron()
        {
            const double side = 13, near = 232; for (double a = -46; a < 60; a += 2)
            {
                double b = a + 2; Vec p = Beyond(a, 1.1, .03), q = Beyond(b, 1.1, .03); Vec p1 = Out(a, side - 11, near, Goal + 26), q1 = Out(b, side - 11, near, Goal + 26); if ((p1 - p).Length < 1 || Vec.Dot(p1 - p, p) < 0 || Vec.Dot(q1 - q, q) < 0) continue; Still.Ink(Turf1, 81); for (int k = 0; k < 5; k++) { Vec w = Up * .03; Vec c0 = Vec.Mix(p, p1, k / 5.0), c1 = Vec.Mix(q, q1, k / 5.0), c2 = Vec.Mix(q, q1, (k + 1) / 5.0), c3 = Vec.Mix(p, p1, (k + 1) / 5.0); Still.Quad(c0 + w, c1 + w, c2 + w, c3 + w, Up); }
            }
            Glass.Ink(0xF1F2EA, 47); for (double t = Goal; t > 150; t -= 11.3) Line0(t, side, near - 14); Side(side); Side(near - 14);
        }
        /// <summary>From home in this direction to the edge of the carpet.</summary>
        static Vec Out(double a, double side, double near, double goal) { Vec d = At(a, 1, 0); double r = 900; double v = Vec.Dot(d, V), u = Vec.Dot(d, U), v0 = Vec.Dot(A, V) - side, v1 = Vec.Dot(A, V) - near, u1 = Vec.Dot(A, U) + goal; if (v > 1e-6) r = Math.Min(r, v0 / v); if (v < -1e-6) r = Math.Min(r, v1 / v); if (u > 1e-6) r = Math.Min(r, u1 / u); return d * r; }
        bool Free(Vec p) { double a = Math.Atan2(p.X, p.Z) * 180 / Math.PI; Vec w; return a > -44 && a < 60 && new Vec(p.X, 0, p.Z).Length > Foot(a, out w).Length + 2.2; }
        void Line0(double along, double from, double to) { for (double d = from; d < to - .1; d += 6) { Vec p = Grid(along, d, .13), q = Grid(along, Math.Min(to, d + 6), .13); if (!Free(p) || !Free(q)) continue; Vec w = U * .3; Still.Ink(0xEFF1E8, 47); Still.Quad(p - w, p + w, q + w, q - w, Up); } }
        void Side(double before) { for (double t = 20; t < Goal - .1; t += 9) { Vec p = Grid(t, before, .14), q = Grid(Math.Min(Goal, t + 9), before, .14); if (!Free(p) || !Free(q)) continue; Vec w = V * .32; Still.Ink(0xEFF1E8, 47); Still.Quad(p - w, q - w, q + w, p + w, Up); } }

        /// <summary>The scoreboard: a low, very wide black box with yellow lamps and a higher middle part, on two thick blue posts.</summary>
        void Bigboard()
        {
            Vec m = Beyond(41.6, 146, 47), n = Home(m), x = RightOf(n); const double W = 57, H = 17; Legs(m - n * 3, n, 76, 0, 32, 2, 2.6, Blue);
            Plate(Still, m, n, 5.6, 0x1C2024, 55, -W, -H, W, -H, W, H, -W, H); Plate(Still, m - n * .2, n, 5.2, 0x1C2024, 55, -22, H - 1, 22, H - 1, 22, H + 10, -22, H + 10); Still.Ink(Blue, 47); foreach (double y in new double[] { -H - .35, H + .35 }) Slab(Still, m + Up * y - n * 2.6, x * (W + .8), Up * .5, n * 3.1); foreach (int s in new int[] { -1, 1 }) Slab(Still, m + x * (s * (W + .3)) - n * 2.6, x * .4, Up * (H + .4), n * 3.1);
            LampBoard(m + n * .2, 108, 31, "~|{innings}|R|H|E\n~{away}|{awayline}|{awayruns}|{awayhits}|{awayerrors}\n~{home}|{homeline}|{homeruns}|{homehits}|{homeerrors}\n<AT BAT  {batter}|{avg}|<BALL {balls}   STRIKE {strikes}   OUT {outs}", Bulb, 0, 0, -1, 0, 0, n); LampBoard(m + n * .2 + Up * (H + 5), 40, 6.6, "{inning}|{time}", Bulb, 0, 0, -1, 0, 0, n);
            BoardMid = m + Up * 3; BoardFace = n; BoardWide = 104; LensBack = 2.5; LensAim = -24; LensHigh = 24;
        }
        /// <summary>Between the innings the camera stands to the left, so that the foul pole is not in front of the board and the end of the long stand comes into the picture.</summary>
        public override Lens BoardLens(double e, double aspect) { LensRight = -(64 - 12 * e) / (1.5 - e); return base.BoardLens(e, aspect); }

        /// <summary>Low white halls on asphalt and the stage building with its curved roof.</summary>
        void Fair()
        {
            Field(23, 62, 410, 660, 0x85898A, 75); Hall(At(32, 602, 0), 140, 26, 0xECEBE4, 0x3E7FC0, 6); Hall(At(48, 505, 0), 130, 23, 0xE3E6E4, 0xC8574A, -8); Hall(At(59, 520, 0), 96, 20, 0xECE4D2, 0x4F9A78, 5); Hall(At(20, 720, 0), 110, 30, 0xDEDACD, 0x8C989E, 0);
            Vec m = At(34.6, 470, 0), n = Home(m), x = RightOf(n); const int N = 14; const double W = 36, H = 32, L = 26; for (int i = 0; i < N; i++) { double a = Math.PI * i / N, b = Math.PI * (i + 1) / N; Vec p = m - x * (Math.Cos(a) * W) + Up * (Math.Sin(a) * H), q = m - x * (Math.Cos(b) * W) + Up * (Math.Sin(b) * H), o = ((p + q) * .5 - m).Unit, p1 = m - x * (Math.Cos(a) * W * .82) + Up * (Math.Sin(a) * H * .8), q1 = m - x * (Math.Cos(b) * W * .82) + Up * (Math.Sin(b) * H * .8); Far.Ink(0xF2F3EE, 47); Far.Quad(p + n * L, q + n * L, q - n * L, p - n * L, o); Far.Quad(p + n * L, q + n * L, q1 + n * L, p1 + n * L, n); Far.Ink(0xBFC9CE, 47); Far.Quad(p1 + n * L, q1 + n * L, q1 + n * 4, p1 + n * 4, -o); Far.Ink(0x4A5A6B, 47); Far.Tri(m + n * 4, p1 + n * 4, q1 + n * 4, n); }
            Far.Ink(0xD5D8D4, 47); Slab(Far, m + Up * 2 + n * 14, x * (W * .8), Up * 2, n * 14); Trees(24, 62, 250, 420, 40, 6.5, Leaf.Round);
        }

        /// <summary>A low exhibition hall: white panels, a band of windows, a coloured edge under the flat roof.</summary>
        void Hall(Vec foot, double wide, double high, int rgb, int edge, double turn)
        {
            House(foot, wide, 60, high, Front.Cast, rgb, Top.Flat, 0xA9B2B5, turn); double w = turn * Math.PI / 180; Vec m = Home(foot), n = new Vec(m.X * Math.Cos(w) - m.Z * Math.Sin(w), 0, m.X * Math.Sin(w) + m.Z * Math.Cos(w)), x = RightOf(n); Vec f = new Vec(foot.X, 0, foot.Z);
            Far.Ink(edge, 47); Slab(Far, f + Up * (high - 1.4), x * (wide / 2 + .5), Up * 1.6, n * 30.6); Far.Ink(0x52697A, 47); int c = (int)(wide / 13); for (int i = 0; i < c; i++) Slab(Far, f + x * ((i - (c - 1) / 2.0) * wide / c) + Up * (high * .55) + n * 30, x * (wide / c * .38), Up * (high * .15), n * .3); Far.Ink(0x6E8592, 47); Slab(Far, f + Up * 3.7 + n * 30, x * 7, Up * 3.9, n * .5);
        }

        /// <summary>The towers of the city, small at the horizon, and the slim tower with its needle.</summary>
        void City()
        {
            Town(27, 40, 640, 700, new Homes { Front = Front.Office, Top = Top.Flat, Wide0 = 30, Wide1 = 46, Deep = 34, High0 = 62, High1 = 150, Gap = 16, Street = 60, Share = .85, Walls = new int[] { 0xB9C3CA, 0xC9CCC8, 0xA9B7C2, 0xD3CDBF, 0x9FB2C0 } });
            Vec p = At(30.6, 800, 0); Far.Ink(0xD9DAD5, 47); Drum(Far, p, 0, 150, 9.5, 4.6, 10); Far.Ink(0xF1F1EC, 47); Drum(Far, p, 146, 153, 7, 13, 14); Far.Ink(0x5B6C78, 47); Drum(Far, p, 153, 157, 12.4, 12.4, 14); Far.Ink(0xF1F1EC, 47); Drum(Far, p, 157, 162, 13, 8, 14); Far.Ink(0xD9DAD5, 47); Drum(Far, p, 162, 200, 3.6, 2.6, 8); Far.Ink(0xF1F1EC, 47); Drum(Far, p, 198, 203, 4.6, 4.4, 10); Drum(Far, p, 203, 262, 1.6, .5, 6);
        }

        /// <summary>The cable car over the fair: masts, two ropes, small coloured cabins hanging on them.</summary>
        void Cable()
        {
            Vec[] m = { At(37, 640, 0), At(47, 575, 0), At(57, 545, 0), At(68, 560, 0) }; const double H = 66; int[] c = { 0xC8433B, 0xF0C23A, 0x2F74C0, 0x3E8E5A, 0xE8E4D6 }; int k = 0; for (int i = 0; i < m.Length; i++) { Vec d = (m[Math.Min(i + 1, m.Length - 1)] - m[Math.Max(i - 1, 0)]).Unit, s = new Vec(-d.Z, 0, d.X); Far.Ink(0xC9D3D6, 47); Beam(Far, m[i], m[i] + Up * H, 1.3, 7); Slab(Far, m[i] + Up * H, s * 8, Up * .7, d * .8); if (i + 1 == m.Length) break; foreach (int q in new int[] { -1, 1 }) { const int N = 8; for (int j = 0; j < N; j++) { double t = j / (double)N, u = (j + 1.0) / N; Vec a = Rope(m[i], m[i + 1], t, H) + s * (q * 7.5), b = Rope(m[i], m[i + 1], u, H) + s * (q * 7.5); Far.Ink(0x596469, 47); Beam(Far, a, b, .16, 4); if (j % 3 != 1) continue; Far.Ink(0x596469, 47); Beam(Far, a, a - Up * 5, .2, 4); Far.Ink(c[k++ % c.Length], 47); Slab(Far, a - Up * 8, d * 2.6, Up * 3, s * 2.2); Far.Ink(0xE8EEF0, 47); Slab(Far, a - Up * 7, d * 2.7, Up * 1, s * 2.3); } } }
        }
        static Vec Rope(Vec a, Vec b, double t, double h) { Vec p = Vec.Mix(a, b, t); p.Y = (float)(h + .4 - 9 * 4 * t * (1 - t)); return p; }

        /// <summary>The lake behind the stands, with a few sails.</summary>
        void Lake()
        {
            Vec w = At(140, 1, 0), t = new Vec(-w.Z, 0, w.X); Far.Ink(0x5F93B4, 94); for (int i = -5; i < 5; i++) for (int j = 0; j < 4; j++) { Vec a = w * (330 + j * 190) + t * (i * 200) - Up * .2; Far.Quad(a, a + t * 200, a + t * 200 + w * 190, a + w * 190, Up); }
            Far.Ink(0xD8D2BE, 81); for (int i = -5; i < 5; i++) { Vec a = w * 322 + t * (i * 200) - Up * .1; Far.Quad(a, a + t * 200, a + t * 200 + w * 9, a + w * 9, Up); }
            for (int i = 0; i < 9; i++) { Vec p = w * (430 + i * 137 % 260) + t * (-560 + i * 131); Far.Ink(0xEEF0EC, 47); Slab(Far, p + Up * .6, t * 5, Up * .8, w * 1.5); Far.Ink(i % 3 == 0 ? 0xD9573F : 0xF6F6F0, 47); Far.Tri(p + Up * 2 - t * 4, p + Up * 2 + t * 4, p + Up * 16 + t * .5, w); Far.Tri(p + Up * 2 - t * 4, p + Up * 2 + t * 4, p + Up * 16 + t * .5, -w); }
        }

        /// <summary>Gulls from the lake: they sit on the carpet behind the fence, on the board and on the roof.</summary>
        void Gulls()
        {
            foreach (double[] q in new double[][] { new double[] { 14, 30, .1 }, new double[] { 17, 44, .1 }, new double[] { 22, 26, .1 }, new double[] { 24.5, 40, .1 }, new double[] { 31, 34, .1 }, new double[] { 36, 28, .1 }, new double[] { 9, 26, .1 } }) Gull(Beyond(q[0], q[1], q[2]), q[1] * 40);
            Vec m = Beyond(41.6, 146, 0), x = RightOf(Home(m)); foreach (double k in new double[] { -46, -39, 33, 50 }) Gull(m + x * k - Home(m) * 2 + Up * 65, k * 30); foreach (double k in new double[] { 60, 150, 163, 330, 420 }) Gull(A + U * k - V * 5 + Up * 59.4, k * 9);
        }
        void Gull(Vec p, double turn)
        {
            double a = turn * Math.PI / 180; Vec d = new Vec(Math.Sin(a), 0, Math.Cos(a)), s = new Vec(d.Z, 0, -d.X); Thin.Ink(0xF6F6F2, 47); Thin.Ball(p + Up * 1.15, .62, .55, .62, 6); Thin.Ball(p + Up * 1.9 + d * .6, .36, .36, .36, 5); Thin.Ink(0x9FA9B0, 47); Thin.Ball(p + Up * 1.35 - d * .35, .66, .38, .66, 5); Thin.Ink(0xE8A23A, 47); Thin.Tri(p + Up * 1.95 + d * .85 - s * .14, p + Up * 1.95 + d * .85 + s * .14, p + Up * 1.82 + d * 1.5, Up); foreach (int k in new int[] { -1, 1 }) Beam(Thin, p + s * (k * .2), p + s * (k * .2) + Up * .8, .07, 4);
        }
    }
}

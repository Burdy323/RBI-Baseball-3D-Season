using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Olympic Stadium, Montreal, 1986: a far oval of three decks, half empty, blue, burnt orange and yellow; a ring of pale concrete ribs lies over them, the sky stands in its oval hole, and over centre field leans the tower that is not finished yet, with its cranes. A wide bare floor with the bullpens lies behind the blue fence with its metres.</summary>
    sealed class MONModel : HallModel
    {
        const int Blue = 0x1D3F8F, Shell0 = 0x2F5DB4, Burnt = 0xD0662B, Sun = 0xF0C832, Stone = 0xCFCABC, Pale = 0xDDD8CB, Red = 0xC9382E, Bulb0 = 0xFFE9A0;
        public MONModel(Render r) : base(r) { }

        protected override void Stand()
        {
            Weather(Day.Clear); Clouds = .42; Carpet(0x3F8352, 0x4A955E, 0xB5543C); Seam = 0x387549; TrackWide = 13; Dirt0 = 0xA65A3C; Land = 0x9FA39B; HungShade = true; HungLow = 75; GroundShade = 0xBFC0B0;

            // the wooden fence with its metres, red poles
            Wall(-60, 60, 0x3A62BE, Of(Stuff.Boards, Blue)); FoulWall(Pale, Of(Stuff.Boards, Blue)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.6, 2.6, 5.4, "99", White); Sign(s * 27.6, 2.6, 5.4, "114", White); } Sign(0, 2.6, 5.4, "123", White);
            Poles(Red, 92, true); Dugouts(Blue, Pale, 0x1B2230);

            // bare floor all round, the two bullpens on it
            Line ring = Oval(MON.Mid, MON.Across, MON.Deep, MON.Square); Bank(Walls, -180, 180, .6, .06, 78, .06, 0xB9B4A6, 44); Pen(-25.7, -14); Pen(14, 25.7); Floor(ring); foreach (int s in new int[] { -1, 1 }) Things(s);

            // three decks, far away and half empty: blue shells below, burnt orange in the narrow middle deck, yellow above
            Tier low = new Tier { Rows = 13, Seats = new int[] { Shell0 }, People = .34, Ground = true, Face = Stone, FaceOf = Stuff.Cast, Shell = -1 }; Edge a = Deck(ring, -180, 180, 0, MON.Rail, low);
            Edge b = Deck(ring, -180, 180, a.D - 8, a.Y + 10, new Tier { Rows = 6, Rise = 1.6, Seats = new int[] { Burnt }, People = .16, Face = Stone, FaceHigh = 5, FaceOf = Stuff.Cast, Shell = -1 });
            Tier high = new Tier { Rows = 13, Rise = 2.05, Seats = new int[] { Sun }, People = .24, Face = Stone, FaceHigh = 5, FaceOf = Stuff.Cast, Shell = Pale, Back = 4, BackRgb = Pale }; Edge c = Deck(ring, 10, 350, b.D - 8, b.Y + 11, high);
            WallAt(ring, -10.5, 10.5, b.D + 6, b.Y - 2, c.Y + 5, -1, Of(Stuff.Cast, Stone)); Bank(ring, -10.5, 10.5, b.D + 1.4, b.Y + 2.8, b.D + 6, b.Y + 2.8, Stone, 44); WallAt(ring, -11, 11, c.D + 1.4, 0, c.Y + 4, -1, Of(Stuff.Cast, Pale));
            Marker(ring, a.D - 8 + 3 * 3.3, a.Y + 10 + 3 * 1.6);

            // the board of yellow-white bulbs in a gap of the upper deck
            Board(On(ring, 0, b.D + 2, b.Y + 28), 92, 0x1B1D20, 5, 2.6, Bulb0, b.Y + 3, Stone); LensRight = 0; Fly(On(ring, -9.3, b.D + 4.2, b.Y + 2.8), 36, 16, Flag.Away); Fly(On(ring, 7.25, b.D + 4.2, b.Y + 2.8), 36, 16, Flag.Home);        // the flags of the two clubs beside the board: over it the ribs of the ring hang too low

            // the ring of concrete, the noise meter under it, the tower outside
            Ring(ring, c.D + 9, c.Y + 14, 128); Fins(ring, c.D + 9, c.Y + 15); Meter(On(ring, 31, -26, 88), 128); Tower0(At(7, 650, 0)); Crane(At(-7, 660, 0), 262, 40, -108); Crane(At(17.5, 670, 0), 236, 150, 100);
            Trees(-180, 180, 190, 420, 170, 8, Leaf.Round); Field(-180, 180, 470, 560, 0xC3BEB1, 75);
        }

        /// <summary>The camera between the innings stands behind second base and looks up: the board, the ribs, the hole with the sky and the tower in it.</summary>
        public override Lens BoardLens(double e, double aspect) { Vec eye = new Vec(22 - 14 * e, 9, 30 + 12 * e); return Sight.From(eye, eye + new Vec(-.02, .187, 1) * 100, .385, aspect, new Vec(0, 0, 330), 190); }

        /// <summary>A bullpen on the open floor: a strip of turf with two mounds and plates, a bench beside it.</summary>
        void Pen(double from, double to)
        {
            Line l = Walls.Part(from, to); double all = 0, run = 0; const double D0 = 17.5, D1 = 29; for (int i = 0; i + 1 < l.P.Count; i++) all += (l.At(i + 1, D0) - l.At(i, D0)).Length; double deep = (l.At(0, D1) - l.At(0, D0)).Length; Still.Ink((int)Math.Min(255, all) << 16 | (int)(deep / 64 * 256) << 8 | 255, 102);
            for (int i = 0; i + 1 < l.P.Count; i++) { double len = (l.At(i + 1, D0) - l.At(i, D0)).Length; Vec[] c = { l.At(i, D0, .3), l.At(i + 1, D0, .3), l.At(i + 1, D1, .3), l.At(i, D1, .3) }; double[] u = { run, run + len, run + len, run }, v = { 0, 0, deep, deep }; foreach (int k in new int[] { 0, 1, 2, 0, 2, 3 }) Still.Vertex(c[k], Up, u[k], v[k]); run += len; }
            Line m = l.Even(D1, all / 2); if (m.P.Count < 3) return; Vec n = -m.Out[1].Unit, d = RightOf(n), p = m.At(1, D1 + 1.6, 0); Still.Ink(0x8A5A3A, 47); Slab(Still, p + Up * 1.5, d * 11, Up * .16, n * .8); foreach (int k in new int[] { -1, 0, 1 }) Slab(Still, p + Up * .7 + d * (k * 9.5), d * .25, Up * .7, n * .6); for (int k = 0; k < 4; k++) Fan(p + d * (-7 + k * 4.5) + n * .1 + Up * .15, n, 1.32, 600 + (from < 0 ? 0 : 1), n);
        }

        /// <summary>Joints between the plates of the floor, and blue doors in the wall below the first row.</summary>
        void Floor(Line ring)
        {
            Line l = Walls.Even(30, 30); Still.Ink(0x9B9689, 44); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, 1.5, .1), b = l.At(i, 76, .1), w = (l.At(i + 1, 30) - l.At(i, 30)).Unit * .22; Still.Quad(a - w, a + w, b + w, b - w, Up); foreach (double d in new double[] { 15, 33 }) { Vec p = l.At(i, d, .1), q = l.At(i + 1, d, .1), o = l.Out[i].Unit * .22; Still.Quad(p - o, q - o, q + o, p + o, Up); } }
            foreach (double a in new double[] { -52, -34, -11, 11, 34, 52, 70, 100, 140, 180, 220, 260, 290 }) { Vec p = On(ring, a, -.2, 0), q = On(ring, a + 2, -.2, 0), n = Norm(p, q), x = RightOf(n), m = p + Up * 3.4; Still.Ink(Pale, 47); Slab(Still, m, x * 6.6, Up * 3.6, n * .5); Still.Ink(0x2B56AE, 104); foreach (int s in new int[] { -1, 1 }) Slab(Still, m + x * (s * 3) + n * .35, x * 2.8, Up * 3.1, n * .4); }
        }

        /// <summary>What stands about on the bare floor: rolled up covers and turf, small stands on wheels against the wall of the ring, service carts, the folded batting cage; a yellow line in front of the ring's wall.</summary>
        void Things(int s)
        {
            Vec p, d; Place(s * 63, 10, out p, out d); Roll(p, d, 21, 2.3, 0x3E72CC); Place(s * 5.5, 33, out p, out d); for (int i = 0; i < 3; i++) Roll(p - Home(p) * (i * 3.5), d, 9, 1.6, i == 1 ? 0x4A955E : 0x3F8352); Place(s * 5.5, 34.8, out p, out d); Roll(p + Up * 2.9, d, 9, 1.6, 0x4A955E);
            foreach (double a in s < 0 ? new double[] { 57, 72, 90 } : new double[] { 60, 78, 96 }) Bleacher(On(Walls, s * a, a < 65 ? 52 : 58, 0), 15); Cart(On(Walls, s * 51.5, 30, 0), s * 40, 0xF2F0E8, 0x2B56AE); Cart(On(Walls, s * 82, 24, 0), s * 160, 0xF0C63A, 0xE8E6DE); Cart(On(Walls, s * 31, 50, 0), s * -60, 0xF2F0E8, 0x2B56AE);
            Place(s * 74, 30, out p, out d); Vec n = new Vec(d.Z, 0, -d.X); if (s < 0) { Still.Ink(0x3E5A8C, 47); Vec[] c = { p - d * 9 - n * 7, p + d * 9 - n * 7, p + d * 9 + n * 7, p - d * 9 + n * 7 }; for (int i = 0; i < 4; i++) { Beam(Still, c[i] + Up * .4, c[i] + Up * 9, .28, 5); Beam(Still, c[i] + Up * 9, c[(i + 1) % 4] + Up * 9, .28, 5); if (i == 2) continue; Vec e = c[(i + 1) % 4]; Still.Ink(0x8D9298, 47); Beam(Still, c[i] + Up * .6, e + Up * .6, .2, 4); for (int k = 0; k < 5; k++) { Beam(Still, Vec.Mix(c[i], e, k / 5.0) + Up * .6, Vec.Mix(c[i], e, (k + 1) / 5.0) + Up * 9, .09, 3); Beam(Still, Vec.Mix(c[i], e, k / 5.0) + Up * 9, Vec.Mix(c[i], e, (k + 1) / 5.0) + Up * .6, .09, 3); } Still.Ink(0x3E5A8C, 47); } }
            else for (int i = 0; i < 5; i++) { Still.Ink(i % 2 == 0 ? 0x2B56AE : 0x3E72CC, 47); Slab(Still, p + d * (i * 4.6 - 9) + Up * 1.5, d * 1.9, Up * 1.5, n * 2.6); }
            Line r = Oval(MON.Mid, MON.Across, MON.Deep, MON.Square); if (s > 0) Bank(r, -180, 180, -6.8, .16, -5.8, .16, 0xDDB23C, 44);
        }
        void Place(double angle, double depth, out Vec p, out Vec d) { p = On(Walls, angle, depth, 0); d = (On(Walls, angle + .4, depth, 0) - On(Walls, angle - .4, depth, 0)).Unit; }
        /// <summary>A rolled up cover on two low blocks.</summary>
        void Roll(Vec p, Vec d, double half, double r, int rgb) { Vec a = p - d * half + Up * (r + .3), b = p + d * half + Up * (r + .3); Still.Ink(rgb, 47); Still.Tube(new Vec[] { a, b }, new double[] { r, r }, 14); foreach (int s in new int[] { -1, 1 }) { Vec e = s < 0 ? a : b, o = d * s, u = Vec.Cross(o, Up).Unit; for (int k = 0; k < 3; k++) { double q = r * (1 - k * .36); Still.Ink(Mul(rgb, k % 2 == 0 ? .82 : 1.25), 47); for (int i = 0; i < 14; i++) { double w = i * Math.PI / 7, v = w + Math.PI / 7; Vec m = e + o * (k * .05 + .01); Still.Tri(m, m + (u * Math.Cos(w) + Up * Math.Sin(w)) * q, m + (u * Math.Cos(v) + Up * Math.Sin(v)) * q, o); } } } Still.Ink(0x6B6F74, 47); Vec x = Vec.Cross(d, Up).Unit; foreach (double t in new double[] { -.7, .7 }) Slab(Still, p + d * (half * t) + Up * .35, d * .5, Up * .35, x * (r * .9)); }
        /// <summary>A small stand of four benches on wheels, folded and out of use.</summary>
        void Bleacher(Vec p, double half) { Vec n = Home(p), x = RightOf(n); for (int k = 0; k < 4; k++) { Vec q = p - n * (k * 2.1) + Up * (1.3 + k * 1.15); Still.Ink(k % 2 == 0 ? Shell0 : 0x3F6FC6, 47); Slab(Still, q, x * half, Up * .16, n * .62); Still.Ink(0x8D9298, 47); for (int i = -2; i <= 2; i++) { Vec f = q + x * (i * half * .46); Beam(Still, new Vec(f.X, 0, f.Z), f, .14, 4); } } Still.Ink(0x7B8086, 47); for (int i = -2; i <= 2; i++) { Vec f = p + x * (i * half * .46); Beam(Still, f + Up * 1.1, f - n * 6.3 + Up * 4.6, .14, 4); Beam(Still, f + Up * .3, f - n * 6.3 + Up * .3, .14, 4); } }
        /// <summary>A small service cart with a roof.</summary>
        void Cart(Vec p, double turn, int rgb, int roof) { double a = turn * Math.PI / 180; Vec d = new Vec(Math.Sin(a), 0, Math.Cos(a)), x = new Vec(d.Z, 0, -d.X); Still.Ink(rgb, 47); Slab(Still, p + Up * 1.5, d * 3.9, Up * .6, x * 2); Slab(Still, p + d * 2.7 + Up * 2.6, d * 1.0, Up * .6, x * 1.9); Slab(Still, p - d * 1.9 + Up * 2.5, d * 1.8, Up * .5, x * 1.95); Still.Ink(0x23272D, 47); Slab(Still, p + d * .5 + Up * 2.5, d * .5, Up * .5, x * 1.6); foreach (int i in new int[] { -1, 1 }) foreach (int j in new int[] { -1, 1 }) { Vec w = p + d * (i * 2.5) + x * (j * 1.75) + Up * .85; Still.Tube(new Vec[] { w - x * .35, w + x * .35 }, new double[] { .85, .85 }, 9); Still.Tri(w + x * (j * .36) + Up * .8, w + x * (j * .36) - Up * .6 + d * .6, w + x * (j * .36) - Up * .6 - d * .6, x * j); Beam(Still, p + d * (i * 1.5 + .4) + x * (j * 1.7) + Up * 2, p + d * (i * 1.5 + .4) + x * (j * 1.7) + Up * 6.4, .12, 4); } Still.Ink(roof, 47); Slab(Still, p + d * .4 + Up * 6.5, d * 2.6, Up * .18, x * 2.1); }
        /// <summary>Upright fins of concrete on the outside of the stands.</summary>
        void Fins(Line ring, double d, double top)
        {
            Line l = ring.Even(d, 34); int n = l.P.Count - 1; Shape g = Hung; for (int i = 0; i < n; i++)
            {
                Vec p = l.At(i, d + 2.2, 0), o = (l.At(i, d + 6, 0) - l.At(i, d, 0)).Unit, x = new Vec(o.Z, 0, -o.X), a = l.At(i, d - .6, top + .3), b = l.At(i + 1, d - .6, top + .3), a1 = l.At(i, d + 2.4, top + .3), b1 = l.At(i + 1, d + 2.4, top + .3), dn = Up * -2.6;
                g.Ink(0xD9D3C4, 47); Slab(g, p + Up * (top / 2 - .6), x * 1.5, Up * (top / 2 - .6), o * 2); g.Ink(Pale, 47); g.Quad(a, b, b1, a1, Up); g.Quad(a1 + dn, b1 + dn, b1, a1, Norm(b1, a1));
            }
        }

        /// <summary>One yellow shell among the orange ones of the middle deck in right field: here the longest ball came down.</summary>
        void Marker(Line ring, double d, double y) { Vec p = On(ring, 31, d + 1.6, y + 1.3), n = Home(p), x = RightOf(n); Still.Ink(0xFFE04A, 47); Slab(Still, p, x * 1.5, Up * .5, n * 1.1); Slab(Still, p + Up * 1.5 - n * 1.0, x * 1.5, Up * 1.4, n * .3); }

        /// <summary>
        /// The roof ring: ribs like the consoles of a shell run from behind the last row up to the beam round the hole, a skin between them; lamps in that beam; on it and on the ribs above both foul lines an orange line.
        /// </summary>
        void Ring(Line ring, double d0, double y0, double y1)
        {
            const int K = 6; Line l = ring.Even(d0, 34); int n = l.P.Count - 1; Shape g = Hung; Func<double, double, Vec> at = (u, t) => { int i = Math.Min(n - 1, (int)u); double f = u - i, a = l.A[i] + (l.A[i + 1] - l.A[i]) * f, front = Math.Abs(a) < 70 ? Math.Pow(Math.Cos(a * Math.PI / 140), 2) : 0, d1 = -34 + 24 * front, d = d0 + (d1 - d0) * t; Vec p = Vec.Mix(l.At(i, d), l.At(i + 1, d), f); p.Y = (float)(y0 + (y1 - 12 * front - y0) * Math.Pow(Math.Sin(t * Math.PI / 2), .85)); return p; };
            for (int i = 0; i < n; i++)
            {
                double a = (l.A[i] + l.A[i + 1]) / 2; bool line = Math.Abs(Math.Abs(a) - 45) < 180.0 / n; for (int k = 0; k < K; k++)
                {
                    double t0 = k / (double)K, t1 = (k + 1.0) / K, h0 = 13 - 7 * t0, h1 = 13 - 7 * t1; const double W = .46; Vec p0 = at(i, t0), p1 = at(i + W, t0), p2 = at(i + W, t1), p3 = at(i, t1), q1 = at(i + 1, t0), q2 = at(i + 1, t1), u0 = Up * h0, u1 = Up * h1, side = (p1 - p0).Unit;
                    Vec under = Vec.Cross(p1 - p0, p3 - p0).Unit; if (under.Y > 0) under = -under; Under(g, p0 - u0, p1 - u0, p2 - u1, p3 - u1, under, 0xDDD7C9); Under(g, p0 - u0, p3 - u1, p3, p0, -side, 0xB5AFA0); Under(g, p1 - u0, p2 - u1, p2, p1, side, 0xC4BEB0); Under(g, p1, q1, q2, p2, under, 0xA39E92);
                    g.Ink(Pale, 44); g.Quad(p0 + Up, q1 + Up, q2 + Up, p3 + Up, -under); if (line) { Vec w = (p1 - p0) * .22, dn = Up * -.25; Under(g, p0 - u0 + w + dn, p1 - u0 - w + dn, p2 - u1 - w + dn, p3 - u1 + w + dn, under, 0xF07A22); }
                }
                // the beam round the hole, with lamps on its lower half; the outer wall
                Vec e = at(i, 1), f = at(i + 1, 1), o = Norm(e, f), t = o * 1.6; g.Ink(0xF3EEE2, 47); g.Quad(e - Up * 9 + t, f - Up * 9 + t, f + Up * 4 + t, e + Up * 4 + t, o); g.Quad(e - Up * 9 + t, f - Up * 9 + t, f - Up * 9 - t, e - Up * 9 - t, -Up); g.Quad(e - Up * 9 - t, f - Up * 9 - t, f - t, e - t, -o); g.Quad(e + Up * 4 + t, f + Up * 4 + t, f + Up * 4 - t * 2, e + Up * 4 - t * 2, Up);
                if (line) { g.Ink(0xF07A22, 47); Vec m = Vec.Mix(e, f, .23), w = (f - e).Unit * 1.9; g.Quad(m - w - Up * 8.6 + t * 1.1, m + w - Up * 8.6 + t * 1.1, m + w + Up * 3.6 + t * 1.1, m - w + Up * 3.6 + t * 1.1, o); }
                foreach (double b in new double[] { .5, .84 }) { Vec m = Vec.Mix(e, f, b) - Up * 3 + t * 1.08, x = (f - e).Unit; g.Ink(0x2B3036, 55); g.Quad(m - x * 3.3 - Up * 3, m + x * 3.3 - Up * 3, m + x * 3.3 + Up * 3, m - x * 3.3 + Up * 3, o); g.Ink(0xFFF8E2, 52); foreach (int s in new int[] { -1, 1 }) g.Quad(m + x * (s * 1.6 - 1.25) - Up * 2.1 + o * .1, m + x * (s * 1.6 + 1.25) - Up * 2.1 + o * .1, m + x * (s * 1.6 + 1.25) + Up * 2.1 + o * .1, m + x * (s * 1.6 - 1.25) + Up * 2.1 + o * .1, o); }
                Vec c0 = at(i, 0), c1 = at(i + 1, 0), z = new Vec(c0.X, y0 - 20, c0.Z), z1 = new Vec(c1.X, y0 - 20, c1.Z), back = Norm(c0, c1); Under(g, z, z1, c1, c0, back, 0xB9B4A6); g.Ink(Pale, 103); Vec far = back * -1.6; Fence(g, new Vec(c1.X, 0, c1.Z) + far, new Vec(c0.X, 0, c0.Z) + far, 0, y0 + 1, y0 + 1, -back, i * 34);
            }
        }

        /// <summary>The noise meter: a slim board with a column of lamps on two cables from the ring.</summary>
        void Meter(Vec p, double high) { Vec n = Home(p), x = RightOf(n); Hung.Ink(0x1B1D20, 55); Slab(Hung, p, x * 5, Up * 17, n * 1.4); for (int i = 0; i < 9; i++) { Hung.Ink(i < 5 ? 0xE2493A : 0xF7F3E6, 52); Slab(Hung, p + n * 1.45 + Up * (-14 + i * 3.5), x * 3.4, Up * 1.05, n * .1); } Hung.Ink(0x4B5057, 47); foreach (int s in new int[] { -1, 1 }) Beam(Hung, p + x * (s * 4) + Up * 17, p + x * (s * 4) + Up * (high - p.Y), .2, 4); }

        /// <summary>The unfinished tower: a hollow of concrete that leans over the stadium, broader below, with joints, dark openings and the raw steel of the next storey on top.</summary>
        void Tower0(Vec foot)
        {
            const double High = 285; const int N = 12; Shape g = Far; Vec n = Home(foot), x = RightOf(n); Func<double, Vec> spine = t => foot + n * (30 * t + 80 * t * t) - x * (34 * t + 74 * t * t) + Up * (High * t); Func<double, double> half = t => 66 - 34 * t, deep = t => 46 - 20 * t;
            for (int k = 0; k < N; k++)
            {
                double t0 = k / (double)N, t1 = (k + 1.0) / N; Vec[] a = Cut(spine(t0), x, n, half(t0), deep(t0)), b = Cut(spine(t1), x, n, half(t1), deep(t1)); for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; Vec o = Vec.Cross(a[j] - a[i], b[i] - a[i]).Unit; if (Vec.Dot(o, (a[i] + a[j]) * .5 - spine(t0)) < 0) o = -o; g.Ink(i == 1 ? 0xE4DFD1 : i == 0 || i == 2 ? 0xCFC9BA : 0xB9B3A4, 47); g.Quad(a[i], a[j], b[j], b[i], o); }
                Vec p = Vec.Mix(b[1], b[2], .0), q = b[2], up = (b[1] - a[1]).Unit, f = Vec.Cross(b[2] - b[1], up).Unit; if (Vec.Dot(f, n) < 0) f = -f; g.Ink(0x9D978A, 47); g.Quad(p + f * .3 - up * .9, q + f * .3 - up * .9, q + f * .3, p + f * .3, f); if (k > 2 && k % 2 == 1) { Vec m = Vec.Mix(Vec.Mix(a[1], a[2], .5), Vec.Mix(b[1], b[2], .5), .5) + f * .35, w = (a[2] - a[1]).Unit; g.Ink(0x36506E, 55); g.Quad(m - w * 7 - up * 5, m + w * 7 - up * 5, m + w * 7 + up * 5, m - w * 7 + up * 5, f); }
            }
            Vec[] c = Cut(spine(1), x, n, half(1), deep(1)); g.Ink(0xA9A396, 44); for (int i = 1; i < 5; i++) g.Tri(c[0], c[i], c[i + 1], Up); Vec lean = (spine(1) - spine(.96)).Unit; for (int i = 0; i < 6; i++) { Vec p = c[i], q = c[(i + 1) % 6]; for (int k = 0; k < 6; k++) { g.Ink(0x8E5B3C, 47); Vec r0 = Vec.Mix(p, q, k / 6.0); Beam(g, r0, r0 + lean * (9 + (k * 5 + i * 3) % 7), .5, 4); } g.Ink(0xD9A23C, 47); if (i != 4) { Vec d = (q - p) * .5; Slab(g, (p + q) * .5 + lean * 3, d * .7, lean * 3, Vec.Cross(d, lean).Unit * .6); } }
        }
        static Vec[] Cut(Vec m, Vec x, Vec n, double w, double d) { return new Vec[] { m - x * w - n * (d * .1), m - x * (w * .62) + n * d, m + x * (w * .62) + n * d, m + x * w - n * (d * .1), m + x * (w * .5) - n * d, m - x * (w * .5) - n * d }; }

        /// <summary>A tower crane: mast, jib with its rope and hook, counterweight. turn: the way of the jib in degrees.</summary>
        void Crane(Vec foot, double high, double tail, double turn)
        {
            Shape g = Far; double a = turn * Math.PI / 180, w = 4; Vec d = new Vec(Math.Sin(a), 0, Math.Cos(a)), s = new Vec(d.Z, 0, -d.X), t = foot + Up * high; const int Col = 0xF1EEE2; g.Ink(Col, 47); Vec[] leg = { d * w + s * w, d * -w + s * w, d * -w - s * w, d * w - s * w }; for (int i = 0; i < 4; i++) { Beam(g, foot + leg[i], t + leg[i], .8, 4); for (int k = 8; k < high / 14; k++) { double y0 = k * 14, y1 = Math.Min(high, y0 + 14); Beam(g, foot + leg[i] + Up * y0, foot + leg[(i + 1) % 4] + Up * y1, .42, 3); } }
            Vec peak = t + Up * 26, end = t + d * 120 + Up * 2, back = t - d * 38 + Up * 2; Slab(g, t + Up * 3 + s * 4, d * 4, Up * 4, s * 3); Beam(g, t + leg[0], peak, .7, 4); Beam(g, t + leg[2], peak, .7, 4); foreach (int k in new int[] { -1, 1 }) Beam(g, back + s * (k * 2.6), end + s * (k * 2.6), .7, 4); Beam(g, back + Up * 7, end + Up * 5, .7, 4); for (int k = 0; k < 13; k++) { Vec p = Vec.Mix(back, end, k / 13.0), q = Vec.Mix(back, end, (k + .5) / 13.0) + Up * 6; Beam(g, p + s * 2.6, q, .36, 3); Beam(g, q, Vec.Mix(back, end, (k + 1) / 13.0) - s * 2.6, .36, 3); } Beam(g, peak, Vec.Mix(t, end, .7) + Up * 6, .3, 3); Beam(g, peak, back + Up * 7, .3, 3);
            g.Ink(0x8D9094, 47); Slab(g, back + d * 6 - Up * 5, d * 6, Up * 6, s * 3.4); g.Ink(0x3A4046, 47); Vec h = Vec.Mix(t, end, .72); Beam(g, h, h - Up * 46, .3, 3); Slab(g, h - Up * 48, d * 2, Up * 2, s * 2);
        }
    }
}

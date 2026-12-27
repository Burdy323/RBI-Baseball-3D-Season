using System;
using System.Collections.Generic;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Royals Stadium, Kansas City, 1986: one round green fence, behind it no seats but a mown slope, the fountains in right centre field and the tall board in the shape of a shield with a crown; three decks, each in its own colour, whose top curves down to the poles.</summary>
    sealed class KCAModel : ParkModel
    {
        const int Pad = 0x2F7A55, Band = 0x1F5B3E, Red = 0xC8402F, Gold = 0xE2A93B, Orange = 0xD9702B, Stone = 0x8C8578, Cream = 0xEDE7D6, Track0 = 0xB0433A, Slope = 0x6B9A4A, Night = 0x1C2024, Yard = 0xD2CCBC, Shell0 = 0xCBC6BA;
        const double Pen0 = 30.4, Pen1 = 38, PenLong = 74, Wet0 = 6.8, Wet1 = 27.6, Low = 14.2, High0 = 23.4;     // bullpens (directions, length); the water works: directions, height of both basins
        public KCAModel(Render r) : base(r) { }

        protected override void Build()
        {
            // a hot, clear summer day in the Midwest; turf with a red track
            Weather(Day.Clear); SkyTop = 0x2F74D2; SkyMid = 0x6AAAE8; SkyLow = 0xE2ECEE; Clouds = .46; Haze = 0xDCE3DE; HazeThick = .24; Carpet(0x3A8450, 0x46965C, Track0); Land = 0x739A50;

            // the fence: twelve feet all the way, a dark strip along the top that carries the numbers; wire in front of the bullpens
            Wall(-60, 60, White, Of(Stuff.Pads, Pad, 7.2), Of(Stuff.Pads, Band)); FoulWall(Cream, Of(Stuff.Pads, 0x2F6652));
            foreach (int s in new int[] { -1, 1 }) { Wall(s < 0 ? -Pen1 : Pen0, s < 0 ? -Pen0 : Pen1, White, Of(Stuff.Fence, 0xC2CCC6)); Sign(s * 41.6, 7.8, 4.5, "330", White); Sign(s * 23, 7.8, 4.5, "385", White); Sign(s * 7, 7.8, 4.5, "410", White); }
            Poles(0xDF5A2C, 72, true); foreach (int s in new int[] { -1, 1 }) { Vec p = Real(s * 45, 330, 0); Thin.Ink(0xF2C21A, 47); Beam(Thin, p, p + Up * 30, .58, 8); } Dugouts(0x2F6652, Cream, 0x1B2620);

            // three decks: orange, gold, red; the lower one goes round both poles on top of the green wall
            Tier low = new Tier { Rows = 12, Seats = new int[] { Orange }, People = .5, Shell = Shell0, Back = 4 }; FoulSeats(64, 296, low); Tier few = low.Copy(); few.Rows = 11; few.Back = 3.2; FoulSeats(45, 64, few); FoulSeats(296, 315, few); Tier end = low.Copy(); end.Seats = new int[] { Red }; FoulSeats(Pen1, 45, end); FoulSeats(315, 360 - Pen1, end);
            Edge loge = Deck(Walls, 45, 315, 43.2, 33, new Tier { Rows = 6, Rise = 1.6, Seats = new int[] { Gold }, People = .42, Face = Cream, FaceHigh = 5, Stripe = Gold, Shell = -1, Posts = 38, PostRgb = Cream });
            Tier top = new Tier { Rows = 16, Rise = 1.9, Seats = new int[] { Red }, People = .43, Face = Cream, FaceHigh = 4.5, Shell = Shell0, BackRgb = Cream }; Edge rim = Deck(Walls, 90, 270, loge.D - 4.5, loge.Y + 10.5, top); Horn(1, loge.D - 4.5, loge.Y + 10.5, top); Horn(-1, loge.D - 4.5, loge.Y + 10.5, top);
            Roof(Walls, 80, 280, rim.D - 15, rim.D + 4, rim.Y + 13, rim.Y + 11, 0xD9D3C4, Cream); LampRow(Walls, 92, 268, rim.D - 13, rim.Y + 13, 70, 7, 3); Outside(rim.D + 1.45, rim.Y + 1.6, 19, 2.8, 2.8, 0, 15, 27, 39, 52, 64);

            // behind the fence: bullpens, the slope with its round pines, white flags, the board, the water
            foreach (int s in new int[] { -1, 1 }) Pen(s); Ground(); Water(); Shield();
            for (double a = -27.9; a < -9; a += 1.75) Put(Leaf.Round, Beyond(a, 44, LandAt(Beyond(a, 44, 0)) - .3), 2.5 + .35 * Math.Sin(a * 5), a % 3.5 < -1.7 ? 0x3B7E3E : 0x35713A, a * 60); foreach (double a in new double[] { 10, 12.2, 14.4, 16.8, 19, 21.3, 23.5, 25.6, 28.6 }) Put(Leaf.Round, Beyond(a, 58, LandAt(Beyond(a, 58, 0)) - .3), 2.6 + .3 * Math.Sin(a * 4), 0x37763B, a * 50);
            for (int i = 0; i < 7; i++) { Vec p = Beyond(-24.5 + i * 1.5, 39, 0); Fly(new Vec(p.X, LandAt(p), p.Z), 17, 5, Flag.Plain, White, 0xDDE3E8); }

            // dark shrubs below the board, behind the pitcher
            for (int row = 0; row < 7; row++) for (double a = -5.4 + row % 2 * .55; a < 5.6; a += 1.08) { double d = 7 + row * 4.9; Put(Leaf.Bush, On(a, d) - Up * .4, 3.1 + .3 * Math.Sin(a * 9 + row), row % 3 == 1 ? 0x24583A : 0x1F4F35, a * 70 + row * 40); }

            // the motorway, a brown hillside with trees; car parks round the stands, light towers behind both corners
            Vec[] way = new Vec[15]; for (int i = 0; i < 15; i++) way[i] = At(-63 + i * 9, Lane(-63 + i * 9), 0); Road(27.4, 40, false, 40, 0x83868A, way); Lorries();
            Trees(-46, 46, 214, 300, 46, 8, Leaf.Round, 0x4F8A3E, 0x5F9444, 0x457A3A); Trees(-50, 50, 330, 560, 170, 10, Leaf.Round, 0x4F8A3E, 0x6B8E45, 0x457A3A, 0x7C8A48); Trees(-78, -52, 190, 420, 60, 9, Leaf.Round); Trees(52, 78, 190, 420, 60, 9, Leaf.Round);
            foreach (int s in new int[] { -1, 1 }) foreach (double a in new double[] { 127 }) Ramp(On(Walls, s * a, rim.D + 24, 0), rim.Y - 6);
            foreach (int s in new int[] { -1, 1 }) { Tower(Beyond(s * 42.2, 84, 0), 132, 6, 5, Mast.Lattice, 0xD9DEDC, 8); CarPark(At(s * 100, 470, 0), 300, 520, .38, 90); } CarPark(At(180, 420, 0), 700, 310, .34);
        }

        // ------------------------------------------------------------------ the land behind the fence

        static double Soft(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        /// <summary>Height of the crest of the slope in a direction: highest behind the board, lower towards the bullpens.</summary>
        static double Crest(double a) { double u = Math.Min(1, Math.Abs(a) / 31); return 22 + 11 * (1 - u * u * u * u) - 9 * Soft((Math.Abs(a) - 27.8) / 2.6); }
        /// <summary>How far from home the motorway runs in a direction.</summary>
        static double Lane(double a) { return 506 + 134 * a * a / 3844; }
        /// <summary>Height of the land in a direction, so many feet behind the fence: the slope, the level with the motorway, the hillside.</summary>
        double Rises(double a, double d)
        {
            double top = Crest(a), y = 4 + d * .598, k = 1.8; if (y > top - k) { double t = (y - top + k) / (2 * k); y = t >= 1 ? top : top - k + 2 * k * (t - t * t * .5); }
            double b = Math.Abs(a), side = 1 - Soft((b - 33) / 13); if (d > 60) y = top + (26.4 - top) * Soft((d - 70) / 60); y *= side; Vec w; return y + Soft((d + Foot(a, out w).Length - Lane(a) - 34) / 330) * (78 + 14 * Math.Sin(a * .11 + .6) + 7 * Math.Sin(a * .31)) * (1 - Soft((b - 46) / 22));
        }
        protected override double LandAt(Vec p) { double a = Math.Atan2(p.X, p.Z) * 180 / Math.PI; Vec w; if (Math.Abs(a) > 72) return -.4; double d = new Vec(p.X, 0, p.Z).Length - Foot(a, out w).Length; return d < 1 ? -.4 : Math.Max(-.4, Rises(a, d) - .4); }
        Vec On(double a, double d) { return Beyond(a, d, Rises(a, d)); }
        void Point(Shape g, double a, double d) { Vec n = Vec.Cross(On(a, d + 1) - On(a, d - 1), On(a + .3, d) - On(a - .3, d)).Unit; if (n.Y < 0) n = -n; Vec p = On(a, d); double brown = Soft((p.Length - Lane(a) - 10) / 130), flat = Soft((Math.Abs(a) - 46) / 20); n = (n + Home(p) * (.22 * (1 - flat))).Unit; n = Vec.Mix(n, Up, flat).Unit; p.Y -= (float)(.52 * flat);       // towards the car parks it runs out into the flat land without an edge
            g.Ink(Blend(Blend(Slope, 0xA08D5C, brown * .8), Land, flat), 81); g.Vertex(p, n, 0, 0); }
        static int Blend(int a, int b, double t) { int v = 0; for (int s = 0; s < 24; s += 8) v |= (int)((a >> s & 255) * (1 - t) + (b >> s & 255) * t) << s; return v; }
        /// <summary>The land as one smooth surface from the fence to the ridge. The basins and the bullpens are left open.</summary>
        void Ground()
        {
            double[] near = { .8, 5, 9, 16, 24, 31, 38, 44, 50, 56, 64, PenLong + .3, PenLong + 4 }, far = { PenLong + 4, 92, 110, 130, 180, 225, 265, 310, 360, 415, 475, 555, 600 };
            for (int half = 0; half < 2; half++)
            {
                double[] ds = half == 0 ? near : far; const double edge = 48, step = 1.6; List<double> al = new List<double>(); if (half == 1) for (int i = 1; i < 8; i++) { al.Add(edge + i * 20 / 7.0); al.Add(-edge - i * 20 / 7.0); } foreach (double q in new double[] { -6, 6, Wet0, Wet1, Pen0, -Pen0, Pen1, -Pen1 }) al.Add(q); int n = (int)Math.Ceiling(2 * edge / step); for (int i = 0; i <= n; i++) al.Add(-edge + 2 * edge * i / n); al.Sort();
                for (int i = 0; i + 1 < al.Count; i++) for (int k = 0; k + 1 < ds.Length; k++)
                    {
                        double a = al[i], b = al[i + 1], m = (a + b) / 2, d = ds[k], e = ds[k + 1]; if (b - a < .01 || half == 0 && Math.Abs(m) > Pen0 && (Math.Abs(m) < Pen1 && e <= PenLong + 1 || Math.Abs(m) > Pen1 && d < 30) || half == 0 && m > Wet0 && m < Wet1 && d >= 9 && e <= 38) continue; Shape g = half == 0 ? Still : Far;
                        if (half == 0 && Math.Abs(m) < 6 && e <= 38) { Vec u = Up * .1, o = Vec.Cross(On(m, e) - On(m, d), On(b, d) - On(a, d)).Unit; if (o.Y < 0) o = -o; g.Ink(0x33683F, 81); g.Quad(On(a, d) + u, On(b, d) + u, On(b, e) + u, On(a, e) + u, o); continue; }
                        Point(g, a, d); Point(g, b, d); Point(g, b, e); Point(g, a, d); Point(g, b, e); Point(g, a, e);
                    }
            }
        }

        /// <summary>One bullpen: a narrow yard at a right angle to the fence between two walls, with two mounds and plates.</summary>
        void Pen(int s)
        {
            double a0 = s * Pen0, a1 = s * Pen1; Vec[] c = { Beyond(a0, .8, .3), Beyond(a1, .8, .3), Beyond(a1, PenLong, .3), Beyond(a0, PenLong, .3) }; Still.Ink(0x43915A, 81); Still.Quad(c[0], c[1], c[2], c[3], Up); const int N = 8;
            foreach (int k in new int[] { 0, 1 }) for (int i = 0; i < N; i++)
                {
                    double a = k == 0 ? a0 : a1, d = .9 + (PenLong - .9) * i / N, e = .9 + (PenLong - .9) * (i + 1) / N; Vec p = Beyond(a, d, 0), q = Beyond(a, e, 0), o = Vec.Cross(q - p, Up).Unit; if (Vec.Dot(o, Beyond((a0 + a1) / 2, d, 0) - p) < 0) o = -o; double h = k == 0 ? Rises(a0, d) + 1.6 : 13.4, h1 = k == 0 ? Rises(a0, e) + 1.6 : 13.4; h = Math.Max(h, 9); h1 = Math.Max(h1, 9);
                    Still.Ink(Yard, 103); Fence(Still, p, q, 0, h, h1, o, d); Fence(Still, p - o * .9, q - o * .9, 0, h, h1, -o, d); Still.Ink(Cream, 47); Still.Quad(p + o * .15 + Up * h, q + o * .15 + Up * h1, q - o + Up * h1, p - o + Up * h, Up); Still.Quad(p + o * .15 + Up * (h - .5), q + o * .15 + Up * (h1 - .5), q + o * .15 + Up * h1, p + o * .15 + Up * h, o);
                }
            { Vec p = Beyond(a0, PenLong, 0), q = Beyond(a1, PenLong, 0), o = Home((p + q) * .5); double h = Rises(a0, PenLong) + 1.6, h1 = 13.4; Still.Ink(Yard, 103); Fence(Still, p, q, 0, h, h1, o, 0); Still.Ink(Cream, 47); Still.Quad(p + Up * h + o * .15, q + Up * h1 + o * .15, q + Up * h1 - o, p + Up * h - o, Up); }
            foreach (double t in new double[] { .3, .7 }) { double a = a0 + (a1 - a0) * t; Vec m = Beyond(a, 58, 0), pl = Beyond(a, 14, 0); Still.Ink(0xB4774C, 81); Drum(Still, m, .3, .75, 4.6, 3.2, 14); Drum(Still, pl, .3, .42, 3.6, 3.5, 14); Still.Ink(White, 47); Vec x = RightOf(Home(m)); Slab(Still, m + Up * .85, x, Up * .1, Home(m) * .25); Slab(Still, pl + Up * .47, x * .75, Up * .05, Home(m) * .75); }
            { Vec p = Beyond(a0 + (a1 - a0) * .055, 36, 0), d = Home(p), n = RightOf(d) * s; Still.Ink(0x7A5A3C, 47); Slab(Still, p + Up * 1.65, d * 9, Up * .14, n * .75); foreach (int k in new int[] { -1, 1 }) Slab(Still, p + d * (k * 7.5) + Up * .95, d * .2, Up * .65, n * .6); }
        }

        /// <summary>The water works: a lower and an upper basin of stone along the fence, a fall between them, two rows of jets.</summary>
        void Water()
        {
            const int N = 13; double[] a = new double[N + 1]; for (int i = 0; i <= N; i++) a[i] = Wet0 + (Wet1 - Wet0) * i / N; const double D0 = 9, D1 = 10.6, D2 = 24, D3 = 36.4, D4 = 38;
            for (int i = 0; i < N; i++)
            {
                double p = a[i], q = a[i + 1], m = (p + q) / 2; Vec o = Home(Beyond(m, 20, 0)); Still.Ink(Stone, 97); Face(p, q, D0, 6, Low + .9, o); Face(p, q, D2, Low - 1, High0 + .7, o); Face(p, q, D4 - 1.6, High0 - 1, 27.6, o); Top0(p, q, D0, D1, Low + .9); Top0(p, q, D2, D2 + 1.4, High0 + .1); Top0(p, q, D4 - 1.6, D4 + .4, 27.6); Still.Ink(Mul(Stone, .8), 97); Face(p, q, D1, Low - 1, Low + .9, -o);
                Still.Ink(0x4E93B8, 94); Top0(p, q, D1, D2, Low); Top0(p, q, D2 + 1.4, D3, High0); Falls(Beyond(p, D2 - .3, 0), Beyond(q, D2 - .3, 0), Low, High0 + .25);
                if (i % 2 == 0) Jets(Beyond(m, 31, High0), Beyond(m, 31, High0), 1, i % 4 == 2 ? 44 : 30, 3.0); if (i % 2 == 1) Jets(Beyond(m, 14, Low), Beyond(m, 14, Low), 1, 24, 2.3);
            }
            foreach (double e in new double[] { Wet0, Wet1 }) { Vec n = RightOf(Home(Beyond(e, 20, 0))) * (e == Wet0 ? 1 : -1); double w = e == Wet0 ? .35 : -.35; Vec b0 = Beyond(e, D0, 0), b1 = Beyond(e, D2, 0), b2 = Beyond(e, D4 + .4, 0), c0 = Beyond(e - w, D0, 0), c2 = Beyond(e - w, D4 + .4, 0); Still.Ink(Stone, 97); Still.Quad(b0, b2, b2 + Up * 28, b0 + Up * 16, n); Still.Quad(c0, c2, c2 + Up * 28, c0 + Up * 16, -n); Still.Quad(b0 + Up * 16, b2 + Up * 28, c2 + Up * 28, c0 + Up * 16, (Up * 29 + Home(b0) * 12).Unit); Still.Quad(b0, c0, c0 + Up * 16, b0 + Up * 16, Home(b0)); }
        }
        void Face(double p, double q, double d, double y0, double y1, Vec n) { Still.Quad(Beyond(p, d, y0), Beyond(q, d, y0), Beyond(q, d, y1), Beyond(p, d, y1), n); }
        void Top0(double p, double q, double d, double e, double y) { Still.Quad(Beyond(p, d, y), Beyond(q, d, y), Beyond(q, e, y), Beyond(p, e, y), Up); }

        // ------------------------------------------------------------------ the board

        /// <summary>The tall board: a shield, black with yellow lamps and a white edge, a tan panel above, a plain gold crown on top; three tall white poles on each side.</summary>
        void Shield()
        {
            const double W = 32, T = 34, S = -16, B = -36; Vec m = Beyond(0, 54, 70), n = Home(m); Legs(m - n * 3.2, n, 34, 30, 60, 2, 1.7, Cream);
            Plate(Still, m - n * .35, n, 3, White, 47, -W - 1.4, T + 1.4, -W - 1.4, S - .8, 0, B - 1.8, W + 1.4, S - .8, W + 1.4, T + 1.4); Plate(Still, m, n, 2, Night, 55, -W, T, -W, S, 0, B, W, S, W, T); Plate(Still, m + n * .12, n, .3, 0xCFA45A, 47, -W + 1.6, 23.5, W - 1.6, 23.5, W - 1.6, T - 1.4, -W + 1.6, T - 1.4);
            LampBoard(m + n * .3 + Up * 4, 60, 36, Lines, 0xF4D34A, 0, 0, -1, 0, 0, n); LampBoard(m + n * .3 - Up * 20, 26, 6.4, "{time}", 0xF4D34A, 0, 0, -1, 0, 0, n); BoardMid = m + Up * 4; BoardFace = n; BoardWide = 60;
            double y = T + 1.4; Vec x = RightOf(n), c = m - n * 1.6; Still.Ink(White, 47); Slab(Still, c + Up * (y + .85), x * (W + 1.8), Up * 1, n * 2.1); int five = 5; double w = 2 * (W + .6) / five; for (int i = 0; i < five; i++) { double u = -W - .6 + w * (i + .5), h = i == 2 ? 15 : 12.5; Plate(Still, m - n * .3 + Up * (y + 1.7), n, 2.4, 0xDDA92F, 47, u - w / 2, 0, u + w / 2, 0, u + w / 2, 3.4, u, h, u - w / 2, 3.4); Still.Ink(0xF6E9BE, 47); Still.Ball(c + x * u + Up * (y + 2 + h + .6), 1.5, 1.5, 1.5, 8); }
            foreach (int s in new int[] { -1, 1 }) for (int i = 0; i < 3; i++) { Vec p = m + x * (s * (42 + i * 5.4)) - n * 1; p.Y = (float)(LandAt(p) - .2); if (s < 0 && i == 1) { Fly(p, 108, 17, Flag.Stars); continue; } Thin.Ink(0xF4F4EE, 47); Beam(Thin, p, new Vec(p.X, i == 1 ? 140 : 134, p.Z), .42, 7); Thin.Ball(new Vec(p.X, i == 1 ? 140.4 : 134.4, p.Z), .8, .8, .8, 5); }
            LensBack = 4.45; LensAim = 30; LensRight = 6; LensHigh = 27;
        }

        // ------------------------------------------------------------------ the top deck beside the poles

        /// <summary>Rows of the top deck at a place so many feet from the pole along the stand: two at the pole, all sixteen from 175 feet on, in a sweeping curve.</summary>
        static double Rows(double q) { double t = Math.Max(0, Math.Min(1, q / 172)); return 2.05 + 13.95 * (1 - Math.Pow(1 - t, 1.75)); }
        double Away(double a) { Vec d; return (Foot(a, out d) - Pole0).Length; }
        /// <summary>The corner where the outfield wall and the right foul wall meet, and its direction.</summary>
        Vec Pole0 { get { Vec[] c = Corners(); Vec e = c[c.Length - 1]; return new Vec(e.X, 0, e.Z); } } double Pole1 { get { return Math.Atan2(Pole0.X, Pole0.Z) * 180 / Math.PI; } }
        /// <summary>The end of the top deck on one side (1 right, -1 left): groups of rows, each shorter than the one below, and round them one curved wall that comes down to two rows at the pole.</summary>
        void Horn(int s, double d, double y, Tier t)
        {
            int[] at = { 0, 2, 5, 8, 12, 16 }; for (int k = 0; k + 1 < at.Length; k++)
            {
                double a = Pole1; while (a < 89 && Rows(Away(a)) < at[k + 1]) a += .2; Tier q = t.Copy(); q.Rows = at[k + 1] - at[k]; q.Back = 0; q.Shell = -1; if (k > 0) { q.Face = q.Concrete; q.FaceHigh = 2.6; } Deck(Walls, s > 0 ? a : 270, s > 0 ? 90 : 360 - a, d + at[k] * t.Pitch, y + at[k] * t.Rise, q);
            }
            Line l0 = Walls.Part(s > 0 ? 45 : 270, s > 0 ? 90 : 315).Even(d + 10, 8); int N = l0.P.Count - 1; Vec[] f = new Vec[N + 1], z = new Vec[N + 1], o = new Vec[N + 1]; double[] run = new double[N + 1]; for (int i = 0; i <= N; i++)
            {
                int j = s > 0 ? i : N - i; double r = Rows((new Vec(Math.Abs(l0.P[j].X), 0, l0.P[j].Z) - Pole0).Length); f[i] = l0.At(j, d + 1.6, y - .4); z[i] = l0.At(j, d + r * t.Pitch + .1, y + r * t.Rise); o[i] = (new Vec(z[i].X, 0, z[i].Z) - new Vec(f[i].X, 0, f[i].Z)).Unit; if (i > 0) run[i] = run[i - 1] + (z[i] - z[i - 1]).Length;
            }
            Vec up = Up * 3; for (int i = 0; i < N; i++)
            {
                Vec a = z[i], b = z[i + 1], oa = o[i] * 1.4, ob = o[i + 1] * 1.4, n = (o[i] + o[i + 1]).Unit, l = Up * 1.6; Still.Ink(t.Concrete, 44); Still.Quad(f[i], f[i + 1], b - l, a - l, (Up * 2 - n).Unit); Still.Ink(Cream, 47); Still.Quad(a - l * 1.4, b - l * 1.4, b + up, a + up, -n); Still.Quad(a + up, b + up, b + up + ob, a + up + oa, Up); Still.Ink(Shell0, 103); Vec g0 = new Vec(a.X, 0, a.Z) + oa, g1 = new Vec(b.X, 0, b.Z) + ob; Fence(Still, g0, g1, -1, a.Y + 3, b.Y + 3, n, run[i]);
            }
            { Vec p = l0.At(s > 0 ? 0 : N, 44, 0), q = z[0] + o[0] * 1.4; double h = z[0].Y + 3; Vec n = Vec.Cross(q - p, Up).Unit; if (n.Z < 0) n = -n; Still.Ink(Shell0, 103); Fence(Still, new Vec(p.X, 0, p.Z), new Vec(q.X, 0, q.Z), -1, y + 2.4, h, n, 0); }        // the end wall falls towards the field with the rows; at one height it stood out over them as a thin spike
        }

        /// <summary>The outside of the stands: upright ribs of concrete, between them long openings into the walks, each with its parapet. Where the stand is before the field for the field camera the kit leaves its upper half out, and these pieces with it.</summary>
        void Outside(double d, double y1, double bay, double pier, double deep, params double[] holes)
        {
            const int hole = 0x6E787A; Line l = Walls.Part(90, 270).Even(d, bay); int n = l.P.Count; double off = bay * bay / 1900 + .3; for (int i = 0; i < n; i++)
            {
                Vec a = l.At(i, d, 0), u = l.Out[i].Unit, t = new Vec(-u.Z, 0, u.X) * (pier / 2); if (i > 0 && (a - l.At(i - 1, d, 0)).Length < pier * 2.2 && i + 1 < n) continue; Piece(a - t, a + t, u, deep, 0, y1, Shell0); if (i + 1 == n) break;
                int k = i + 1; while (k + 1 < n && (l.At(k, d, 0) - a).Length < pier * 2.2) k++; Vec b = l.At(k, d, 0), x = (b - a).Unit, o = (u + l.Out[k]).Unit, p = a + x * (pier * .3), q = b - x * (pier * .3);
                for (int j = 0; j + 1 < holes.Length; j += 2) { Piece(p, q, o, off, holes[j], holes[j + 1], hole); if (holes[j] > 2) Piece(p, q, o, off + .8, holes[j] - .4, holes[j] + 2.8, Cream); }
            }
        }
        /// <summary>A block on the outer wall from a to b, standing out so many feet, from y0 to y1.</summary>
        void Piece(Vec a, Vec b, Vec o, double outwards, double y0, double y1, int rgb) { Line l = new Line(); l.P.Add(a); l.P.Add(b); l.Out.Add(-o); l.Out.Add(-o); l.A.Add(0); l.A.Add(1); Roof(l, 0, 1, -outwards, 2.2, y1, y1, Lid.Flat, rgb, rgb, y1 - y0, 0, 0); }

        /// <summary>A round ramp of concrete beside the stand, as the people go up to the top deck: floors round a core.</summary>
        void Ramp(Vec foot, double high) { Still.Ink(Mul(Shell0, .8), 103); Drum(Still, foot, -1, high - 2, 9, 9, 14); int n = (int)(high / 11); for (int i = 1; i <= n; i++) { double y = high * i / n; Still.Ink(Shell0, 44); Drum(Still, foot, y - 4, y, 22, 22, 22); } for (int i = 0; i < 8; i++) { double w = i * Math.PI / 4; Beam(Still, foot + new Vec(Math.Cos(w) * 19, 0, Math.Sin(w) * 19), foot + new Vec(Math.Cos(w) * 19, high - 3, Math.Sin(w) * 19), 1, 6); } }

        /// <summary>Lorries on the motorway.</summary>
        void Lorries() { foreach (double a in new double[] { -33, -14, -3.5, 13, 34 }) { Vec p = At(a, Lane(a) + (a > 0 ? 8.5 : -10.5), 27.6), d = RightOf(Home(p)), n = Home(p); Far.Ink(a == -14 || a == 34 ? 0xC9B27A : 0xE9E7DE, 47); Slab(Far, p + Up * 8, d * 15, Up * 5, n * 3.9); Far.Ink(a < 0 ? 0xB63A32 : 0x2F5E9E, 47); Slab(Far, p + d * (a < 0 ? -20 : 20) + Up * 5.6, d * 3.6, Up * 4, n * 3.7); Far.Ink(0x24282B, 47); foreach (double w in new double[] { -12, -8, 9, 20 }) foreach (int k in new int[] { -1, 1 }) Slab(Far, p + d * (a < 0 ? -w : w) + n * (k * 3.4) + Up * 1.3, d * 1.3, Up * 1.3, n * .5); } }
    }
}

using System;
using System.Collections.Generic;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Municipal Stadium, Cleveland, 1986: a low padded fence alone in the middle of a giant oval, thousands of empty yellow and red seats under a roof with a truss edge, far blue bleachers with a wide black board, and the grey lake behind.</summary>
    sealed class CLEModel : OpenModel
    {
        const int Blue = 0x2459B4, Yell = 0xE2C76A, Red = 0xBE3A3C, Bench = 0x4B80BE, Post = 0xE7E9E6, Iron = 0x9BA5AA, Sand = 0xC9AE84, Amber = 0xFFB13B, Night = 0x17191B, Lake = 0x6F93AC, Grass = 0x4F8C3A;
        const double Gap = 21.5, End0 = 17.6;        // here the great stand ends, left and right of the open end; and here the far bleachers
        public CLEModel(Render r) : base(r) { }

        protected override void Build()
        {
            // cool light from the lake, much cloud, a little fog
            Weather(Day.Clear); SkyTop = 0x6C93BC; SkyMid = 0x9DB9CF; SkyLow = 0xDCE4E8; Clouds = .8; Haze = 0xD3DDE3; HazeThick = .34; SunLight = .86; SkyLight = .62; SunRgb = 0xFDF4E4; Land = Grass; Mower = Mow.Stripes; MowWide = 20; Track = 0x9C6A45;

            // blue canvas pads with small white digits, everywhere the same height
            Wall(-60, 60, White, Of(Stuff.Pads, Blue)); FoulWall(White, Of(Stuff.Pads, Blue)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 43.4, 2.4, 3.8, "320", White); Sign(s * 36, 2.4, 3.8, "360", White); } Sign(-23.4, 2.4, 3.8, "377", White); Sign(-13.4, 2.4, 3.8, "387", White); Sign(0, 2.4, 3.8, "400", White); Sign(14.4, 2.4, 3.8, "395", White); Sign(23.4, 2.4, 3.8, "385", White);
            Poles(0xF4CB2E, 78, true); Dugouts(Blue, 0xE8E6DC, 0x1B2430); FoulPens(150, Blue);

            // the oval: along the foul walls and the corners, then straight on behind the fence to the open end
            Line oval = Oval0(); double a0 = Gap, a1 = 360 - Gap; WallAt(oval, a0, 37.9, 0, 0, 8.7, White, Of(Stuff.Pads, Blue)); WallAt(oval, 322.1, a1, 0, 0, 8.7, White, Of(Stuff.Pads, Blue));
            Tier low = new Tier { Rows = 19, Seats = new int[] { Red, Yell, Yell, Yell }, People = .26, Ground = true, Shell = -1, Lift = delegate(double a) { return Climb(a) * 9.6; } }; Walk(oval, a0, a1); Edge e = Deck(oval, a0, a1, 5.4, .4, low);
            Tier up = new Tier { Rows = 17, Rise = 1.85, Seats = new int[] { Red, Yell, Yell, Yell, Yell }, People = .24, Face = Post, FaceHigh = 7, Posts = 30, PostRgb = Post, Shell = Sand, ShellOf = Stuff.Brick, Lift = delegate(double a) { return Climb(a) * 5; } }; Edge u = Deck(oval, a0, a1, e.D - 22, e.Y + 13, up); Band(oval, a0, a1, e.D - 22, e.Y + 13, 7, 0x33424E, Post, up.Lift);
            // the roof on its posts, with the truss along its front edge
            double front = u.D - 27, y = u.Y + 5 + 13; int n1 = Still.N; Roof(oval, a0, a1, front, u.D + 4, y, y + 3, 0x868D90, Post); Raise(n1); Ceiling(oval, a0, a1, front, u.D + 4, y, y + 3, 0xB9C0BE);
            int from = Still.N; Still.Ink(Post, 47); Line t0 = oval.Part(a0, a1).Even(front + .8, 13); for (int i = 0; i + 1 < t0.P.Count; i++) { Vec p = t0.At(i, front + .8, y - 9.4), q = t0.At(i + 1, front + .8, y - 9.4), t1 = Up * 7.6; Beam(Still, p, q, .34, 5); Beam(Still, p, p + t1, .24, 4); Beam(Still, i % 2 == 0 ? p : p + t1, i % 2 == 0 ? q + t1 : q, .26, 4); }
            Line mids = oval.Part(a0, a1).Even(front + 7, 30); for (int i = 0; i < mids.P.Count; i++) { Vec p = mids.At(i, front + 7, 0); double w = mids.A[i]; if (Math.Abs(w - 180) < 118) continue; Still.Ink(Post, 47); Beam(Still, new Vec(p.X, u.Y - (u.D - front - 7) / 3.3 * 1.85 - 1.5, p.Z), new Vec(p.X, y, p.Z), .6, 6); } Raise(from);
            n1 = Still.N; foreach (double t in new double[] { 30, 58, 92 }) foreach (int s in new int[] { 1, -1 }) Tower(On(oval, s > 0 ? t : 360 - t, u.D - 8, y + 1.5), y + 38, 10, 4, Mast.Lattice, 0xC6CCCE, 7); Raise(n1);

            // the open ends of the stand: bare steel
            Still.Ink(Iron, 47); foreach (bool last in new bool[] { false, true }) { Vec w = (End(oval, last, 0, 0) - oval.At(last ? oval.P.Count - 2 : 1, 0, 0)).Unit * 2.2; Truss(Still, End(oval, last, 3, 0) + w, End(oval, last, u.D + 3, 0) + w, 0, y, 7, 6, .62, true); }

            // the open end: dirt path, grass slope, far bleachers without a roof, a dark empty block in the middle and the black board on top
            Mound();
            Tier far = new Tier { Rows = 17, Kind = Sit.Benches, Seats = new int[] { Bench }, People = .2, Ground = true, Face = 0xDFE3E0, Shell = 0x8F9AA0, ShellOf = Stuff.Metal, Section = 40 }; Tier lone = far.Copy(); lone.People = 0; Deck(Walls, -End0, -12.9, 47, 21, far); Deck(Walls, -12.9, -10.9, 47, 21, lone); Deck(Walls, -10.9, -7, 47, 21, far); Deck(Walls, 7, End0, 47, 21, far); Tier eye = far.Copy(); eye.Seats = new int[] { 0x27405C }; eye.People = 0; eye.Concrete = 0x34495F; eye.Face = 0x2C4258; Edge m = Deck(Walls, -7, 7, 47, 21, eye);
            Wide0(Beyond(0, 104, m.Y + 25)); Drum0(On(Walls, -11.6, 47 + 13 * 3.3, 21 + 13 * 1.35));

            // the lake up to the horizon, a breakwater, trees along the shore
            Field(-84, 84, 540, 1600, Lake, 94, -.2); Field(-80, 80, 528, 541, 0xB9B4A4, 97, .4); Trees(-60, -26, 190, 260, 40, 7, Leaf.Round); Trees(26, 60, 190, 260, 40, 7, Leaf.Round); Trees(60, 300, 170, 420, 150, 8, Leaf.Round); LensBack = 2.7; LensRight = 12; LensHigh = 26;
        }

        /// <summary>The line of the great stand, from its open end in right field clockwise to the one in left.</summary>
        Line Oval0()
        {
            List<Vec> p = new List<Vec>(); Vec[] c = Corners(); int n = c.Length; foreach (int s in new int[] { 1, -1 })
            {
                List<Vec> q = new List<Vec>(); q.Add(new Vec(s * 150, 0, 372)); q.Add(new Vec(s * 163, 0, 325)); q.Add(new Vec(s * 168, 0, 275)); for (int i = 0; i < n; i++) { Vec v = c[s > 0 ? n - 1 - i : i]; double a = Math.Abs(Math.Atan2(v.X, v.Z)) * 180 / Math.PI; if (v.X * s > 0 && a > 37) { if (a < 39) q.Insert(3, v); else q.Add(v); } }
                q.Sort(delegate(Vec a, Vec b) { return b.Z.CompareTo(a.Z); }); for (int k = 8; k >= 0; k--) q.Add(Side(s, k / 9.0)); if (s > 0) { p.AddRange(q); p.Add(new Vec(0, 0, SideZ)); } else { q.Reverse(); p.AddRange(q); }
            }
            return Through(p.ToArray());
        }
        /// <summary>The empty ground behind the fence, which rises to the far bleachers exactly as the balls find it.</summary>
        void Mound()
        {
            const int N = 46, M = 14; const double W = 148; double ex = Math.Abs(On(Walls, End0, 47, 0).X) - 3; Line l = Walls.Part(-41, 41); Vec[,] g = new Vec[N + 1, M + 1], n = new Vec[N + 1, M + 1];
            for (int i = 0; i <= N; i++)
            {
                double x = -W + 2 * W * i / N; if (Math.Abs(Math.Abs(x) - ex) < W / N) x = Math.Sign(x) * ex; double z0 = BackAt(x) + 1.2, z1 = z0 + 40; for (int k = 0; k + 1 < l.P.Count; k++) { Vec a = l.At(k, 48), b = l.At(k + 1, 48); if (a.X <= x && x <= b.X && b.X > a.X + .001) { z1 = a.Z + (b.Z - a.Z) * (x - a.X) / (b.X - a.X); break; } }
                for (int k = 0; k <= M; k++) { double z = z0 + (z1 - z0) * k / M; g[i, k] = new Vec(x, Low(x, z), z); double sx = (Low(x - 3, z) - Low(x + 3, z)) / 6, sz = (Low(x, z - 3) - Low(x, z + 3)) / 6; n[i, k] = new Vec(sx, 1, sz).Unit; }
            }
            for (int i = 0; i <= N; i++) { g[i, M - 1] = Vec.Mix(g[i, M - 2], g[i, M], .5); n[i, M - 1] = Vec.Mix(n[i, M - 2], n[i, M], .5).Unit; }
            for (int i = 0; i < N; i++)
            {   // the dirt path in front of the bleachers runs out in a round at both ends
                bool strip = Math.Abs(g[i, M].X) < ex + .1 && Math.Abs(g[i + 1, M].X) < ex + .1; Still.Ink(Grass, 81); for (int k = 0; k < (strip ? M - 2 : M); k++) Patch0(g[i, k], g[i + 1, k], g[i + 1, k + 1], g[i, k + 1], n[i, k], n[i + 1, k], n[i + 1, k + 1], n[i, k + 1]); if (!strip) continue;
                double c0 = Cut0(ex - Math.Abs(g[i, M].X)), c1 = Cut0(ex - Math.Abs(g[i + 1, M].X)); Vec p = Vec.Mix(g[i, M - 2], g[i, M], c0), q = Vec.Mix(g[i + 1, M - 2], g[i + 1, M], c1), pn = Vec.Mix(n[i, M - 2], n[i, M], c0).Unit, qn = Vec.Mix(n[i + 1, M - 2], n[i + 1, M], c1).Unit;
                if (c0 + c1 > 0) Patch0(g[i, M - 2], g[i + 1, M - 2], q, p, n[i, M - 2], n[i + 1, M - 2], qn, pn); Still.Ink(0xA0714C, 81); Patch0(p, q, g[i + 1, M], g[i, M], pn, qn, n[i + 1, M], n[i, M]);
            }
        }
        /// <summary>How much of the width of the path is still grass, so far from its end?</summary>
        static double Cut0(double far) { double t = 1 - Math.Max(0, Math.Min(1, far / 13)); return 1 - Math.Sqrt(1 - t * t); }
        void Patch0(Vec a, Vec b, Vec c, Vec d, Vec na, Vec nb, Vec nc, Vec nd) { Corner0(a, na); Corner0(b, nb); Corner0(c, nc); Corner0(a, na); Corner0(c, nc); Corner0(d, nd); }
        void Corner0(Vec p, Vec n) { Still.Vertex(p, n, p.X, p.Z); }
        double Low(double x, double z) { return Math.Max(.1, z - BackAt(x) < 11 ? 0 : LandsAt(new Vec(x, 0, z))) - (Math.Abs(x) > 147.5 ? .4 : 0); }
        /// <summary>The walk between the low wall and the first row, which climbs with the wall in the corners.</summary>
        void Walk(Line oval, double from, double to) { Line l = oval.Part(from, to); Still.Ink(0xB9B5AB, 44); for (int i = 0; i + 1 < l.P.Count; i++) { double k0 = Climb(l.A[i]), k1 = Climb(l.A[i + 1]); Still.Quad(l.At(i, .5, .1 + k0 * 8.1), l.At(i + 1, .5, .1 + k1 * 8.1), l.At(i + 1, 5.5, .1 + k1 * 9.6), l.At(i, 5.5, .1 + k0 * 9.6), Up); } }

        /// <summary>The wide black board: the game in amber lamps, a clock at its upper left, other games on the right.</summary>
        void Wide0(Vec m)
        {
            Vec n = Home(m), x = RightOf(n); Plate(Still, m - n * .4, n, 4.5, Night, 55, Box(-62, -18, 62, 18)); Plate(Still, m - n * .3, n, 4.7, Post, 47, Box(-63, 17.9, 63, 19)); Legs(m - n * 3, n, 112, 0, m.Y - 18, 6, 1, Iron); Live(m + n * .1, n, 70, Amber); Clock(m - x * 49 + Up * 6.5 + n * .4, 7, White, 0x6E7376);
            LampBoard(m - x * 49 - Up * 9.8 + n * .1, 20, 12, "INN {inning}\nOUT {outs}", Amber, 0, 0, -1, 0, 0, n); LampBoard(m + x * 49 + n * .1, 21, 31, "~NY|2|0\n~BOS|4|1\n~TOR|0|0\n~KC|3|5\n~OAK|1|2", Amber, 0, 0, -1, 0, 0, n);
        }
        /// <summary>One lone man with a big bass drum, high up in the bleachers.</summary>
        void Drum0(Vec p) { Vec n = Home(p), x = RightOf(n), c = p + n * 1.2 + Up * 4.6 - x * 5.4; Fan(p, n, 1.6, 700, n); Still.Ink(Red, 47); Still.Tube(new Vec[] { c - n * 1.3, c + n * 1.3 }, new double[] { 3.9, 3.9 }, 20); Plate(Still, c + n * 1.32, n, .1, Red, 47, Disc(0, 0, 3.9, 3.9, 20)); Plate(Still, c + n * 1.52, n, .1, 0xF3EBD6, 47, Disc(0, 0, 3.45, 3.45, 20)); Plate(Still, c - n * 1.22, n, .1, 0xF3EBD6, 47, Disc(0, 0, 3.8, 3.8, 20)); }
    }
}

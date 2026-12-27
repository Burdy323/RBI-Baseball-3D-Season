using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>
    /// What lies round Fenway Park and what moves in it: the net that gives way to a ball, the streets behind the bleachers and beside the stands, and what a home run meets when it comes down there.
    /// </summary>
    sealed partial class FenwayPark
    {
        // ------------------------------------------------------------------ the net over the Monster

        static readonly Vec NetWay = new Vec(0, NetUp, NetOut);
        /// <summary>The net's face towards the field, square to it.</summary>
        public static Vec NetFace { get { Vec n = Vec.Cross(Md, NetWay).Unit; return Vec.Dot(n, Mn) < 0 ? -n : n; } }
        public static readonly double NetLong = NetWay.Length;
        /// <summary>Where a ball lies in the net and how deep: feet from the left field corner, feet up along the mesh, depth (0: nothing).</summary>
        public static double SagAt, SagUp, SagDeep; double sagAt, sagUp, sagDeep; readonly Shape mesh = new Shape();
        static double Dent(double s, double t) { double x = s - SagAt - (t - SagUp) * Vec.Dot(NetWay, Md) / NetLong, y = t - SagUp, r = (x * x + y * y) / 42; return r >= 1 ? 0 : SagDeep * (1 - r) * (1 - r); }
        /// <summary>A point of the net: feet along the wall, feet up along the mesh.</summary>
        public static Vec NetPoint(double s, double t) { return M(s, Tall, -.2) + NetWay * (t / NetLong) - NetFace * Dent(s, t); }
        /// <summary>The same point the other way round: off is how far a place lies before the net, on the field's side.</summary>
        public static void InNet(Vec p, out double s, out double t, out double off) { double k = (p.Y - Tall) / NetUp; Vec q = p - M(0, Tall, -.2) - NetWay * k; off = Vec.Dot(q, Mn) * Vec.Dot(Mn, NetFace); t = k * NetLong; s = Vec.Dot(q, Md); }
        public static Vec WallWay { get { return Md; } }
        public static bool OverMonster(double s) { return s > -Hidden && s < Ml; }

        void Net(Shape g)
        {
            g.N = 0; g.Ink(0xF2F5EE, 74); List<double> x = new List<double> { -Hidden, Ml }; if (SagDeep > 0) for (int i = -9; i <= 9; i++) { double q = SagAt + i * 1.1; if (q > -Hidden + .1 && q < Ml - .1) x.Add(q); } x.Sort(); int rows = SagDeep > 0 ? 18 : 1;
            for (int i = 0; i + 1 < x.Count; i++) for (int j = 0; j < rows; j++) { double t0 = NetLong * j / rows, t1 = NetLong * (j + 1) / rows; Knot(g, x[i], t0); Knot(g, x[i + 1], t0); Knot(g, x[i + 1], t1); Knot(g, x[i], t0); Knot(g, x[i + 1], t1); Knot(g, x[i], t1); }
        }
        static void Knot(Shape g, double s, double t) { g.Vertex(NetPoint(s, t), NetFace, s, t); }
        /// <summary>The mesh is made anew only when the ball in it has moved.</summary>
        void Sag() { if (sagAt == SagAt && sagUp == SagUp && sagDeep == SagDeep) return; sagAt = SagAt; sagUp = SagUp; sagDeep = SagDeep; Net(mesh); net.Mesh.Upload(mesh.V, mesh.N, true); }

        // ------------------------------------------------------------------ what a ball meets behind the wall

        /// <summary>Houses across the street { from, to, front, height } and the cars before them { middle, how far off }, in feet along the Monster and behind it.</summary>
        static readonly List<double[]> Blocks = new List<double[]>(), Cars = new List<double[]>();
        static readonly double[] Masts = { 46, 138 }; const double MastOff = 21;
        /// <summary>Is this place over Lansdowne Street, where nobody sits?</summary>
        public static bool OverStreet(Vec p) { double s = Vec.Dot(p - W[0], Md), off = Vec.Dot(p - W[0], Mn); if (s > -Hidden && s < Ml) return off < 0; double d = p.Z - LineC(p.X); return s >= Ml && p.X < Valley && d > -2 && p.X < Cut(Math.Max(d, 3)) + .8; }
        /// <summary>One step of a ball that flies on behind the wall: p its middle, v feet per frame, r its radius. Returns what it has struck: 0 nothing, 1 the ground, 2 a roof, 3 the front of a house, 4 and more a car (its number + 4).</summary>
        public static int Strike(ref Vec p, ref Vec v, double r)
        {
            Vec old = p; p = p + v; double s = Vec.Dot(p - W[0], Md), off = Vec.Dot(p - W[0], Mn);
            foreach (double[] b in Blocks) if (s >= b[0] && s < b[1] && off < b[2] + r && off > b[2] - 46 && p.Y - r < b[3])
                {
                    if (old.Y - r >= b[3] - .5) { p.Y = (float)(b[3] + r); v = new Vec(v.X * .72, -v.Y * .45, v.Z * .72); return 2; }
                    double into = Vec.Dot(v, Mn); if (into < 0) { v = (v - Mn * (into * 1.38)) * .8; p = p + Mn * (b[2] + r - off); return 3; }
                }
            for (int i = 0; i < Cars.Count; i++) if (Math.Abs(s - Cars[i][0]) < 7.6 && Math.Abs(off - Cars[i][1]) < 2.9 && p.Y - r < 4.4 && old.Y - r > 2) { p.Y = (float)(4.4 + r); v = new Vec(v.X * .6 + Mn.X * .06, Math.Abs(v.Y) * .52, v.Z * .6 + Mn.Z * .06); return i + 4; }
            if (p.Y - r < Floor(off)) { p.Y = (float)(Floor(off) + r); v = new Vec(v.X * .74, Math.Abs(v.Y) * .42, v.Z * .74); return 1; } return 0;
        }
        public static double Floor(Vec p) { return Floor(Vec.Dot(p - W[0], Mn)); }
        static double Floor(double off) { return off < -14 && off > -50 ? -.3 : .1; }
        /// <summary>Lamps at the corners of a car.</summary>
        public static Vec CarLamp(int car, int k) { return M(Cars[car][0] + (k % 2 * 2 - 1) * 8.1, 2.8, Cars[car][1] + (k / 2 * 2 - 1) * 2.1); }

        /// <summary>The small window in the hitting view while nobody is on third: this game's part of the scoreboard on the wall, from the ground to the top.</summary>
        public static Lens WallLens(double aspect) { double s0 = Board0 - 1.6, s1 = Board0 + (Board1 - Board0) * 1364 / 2048 - .3, wide = (s1 - s0) / 2, mid = (s0 + s1) / 2; const double far = 170; return Sight.From(M(mid, 24, far), M(mid, Math.Max(12, wide / aspect - 2.5), 0), wide / aspect / far, aspect, M(mid, 10, 8), 62); }

        // ------------------------------------------------------------------ small parts

        /// <summary>How much light a row of seats gets: less under the roof.</summary>
        static double Shade = 1; static int Dim(int c) { if (Shade == 1) return c; return (int)((c >> 16 & 255) * Shade) << 16 | (int)((c >> 8 & 255) * Shade) << 8 | (int)((c & 255) * Shade); }
        static void Disc(Shape g, Vec c, double r, int rgb) { g.Ink(rgb, 47); for (int i = 0; i < 14; i++) g.Tri(c, c + Way(i * 360 / 14.0) * r, c + Way((i + 1) * 360 / 14.0) * r, Up); }
        /// <summary>One lamp of a light tower: a shallow grey dish with a small warm glass in it.</summary>
        static void Dish(Shape g, Vec c, Vec x, Vec y, Vec n)
        {
            const int N = 12; for (int i = 0; i < N; i++) { double a = 2 * Math.PI * i / N, b = 2 * Math.PI * (i + 1) / N; Vec p = x * Math.Cos(a) + y * Math.Sin(a), q = x * Math.Cos(b) + y * Math.Sin(b), h = n * .14; g.Ink(0xB4B6AC, 47); g.Quad(c + p * .7 - h, c + q * .7 - h, c + q * 1.4, c + p * 1.4, n); g.Ink(0xD8D6C8, 52); g.Tri(c - h, c + p * .7 - h, c + q * .7 - h, n); }
        }
        /// <summary>Stretches of the roof that carry seats: behind home plate and in right field. Along the foul lines it is empty.</summary>
        static bool Boxes(int i) { return i >= 5 && i < 14 || i >= Curve - 1 && i < Ring - 1; }

        /// <summary>Floors and faces of the houses across the street, one after the other; 25 feet are two floors.</summary>
        static readonly int[] Floors = { 3, 2, 4, 3, 3, 2, 4 }, Style = { 0, 2, 1, 2, 0, 1, 2 };
        static double Fit(double w, int style) { double bay = style == 0 ? 11 : style == 2 ? 18 : 9; return Math.Max(2, Math.Round(w / bay)) * bay; }
        /// <summary>Flat cloth roofs over some of the doors, in plain colours.</summary>
        static void Awnings(Shape g, Vec a, Vec x, Vec n, double w)
        {
            int[] c = { 0x44705D, 0x8E4038, 0xBDB296, 0x3F5C78 }; int k = 0; for (double s = 9; s < w; s += 18, k++) { if (k % 3 == 1) continue; g.Ink(c[(k + (int)w) % 4], 47); Slab(g, a + x * s + n * 1.7 + Up * 10.4, x * 7.4, (Up + n * .22).Unit * .14, (n - Up * .22).Unit * 1.7); }
        }
        void Plant(Vec p, double size, Random q)
        {
            int[] leaf = { 0x45723F, 0x51804A, 0x3C6639, 0x5A8650, 0x47704A }; int id = 400 + (int)((p.X + 500) / 95), c = leaf[q.Next(5)]; Block b; if (!crowd.TryGetValue(id, out b)) { crowd[id] = b = new Block(); b.Tree = true; }
            b.At.AddRange(new float[] { p.X, p.Y, p.Z, (float)size, 1, 1, 1, 5 + (float)q.NextDouble(), (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, (float)(q.NextDouble() * 360) }); Grow(b, p, 36);
        }

        // ------------------------------------------------------------------ streets and roofs round the park

        static Vec Pd { get { return new Vec(1, 0, Kp).Unit; } } static Vec Pn { get { return new Vec(-Kp, 0, 1).Unit; } }
        /// <summary>A place behind the right field bleachers: feet to the right along their back wall, feet behind it.</summary>
        static Vec Q(double t, double y, double off) { return new Vec(Valley, y, LineP(Valley) + First + RowsP * Pitch) + Pd * t + Pn * off; }
        static double BehindPens(Vec p) { return Vec.Dot(p - Q(0, 0, 0), Pn); }
        static double BehindWall(Vec p) { return Vec.Dot(p - W[0], Mn); }
        static readonly int[] Paints = { 0xB63A32, 0x2F5E9E, 0xE8E4D6, 0x7A8B8F, 0x3E7D5C, 0xD3A23A, 0x5A3B32, 0xC9CDD0, 0x274060, 0x9C6B45 };

        delegate Vec Place(double t, double y, double off);
        /// <summary>A street between two pavements, with cars at both kerbs: near, far: its edges; t0, t1: from where to where, for the road and for the pavements.</summary>
        static void Road(Shape g, Place at, Vec way, Vec up, double near, double far, double t0, double t1, double p0, double p1, Random q)
        {
            g.Ink(0x54575B, 75); g.Quad(at(t0, -.3, near), at(t1, -.3, near), at(t1, -.3, far), at(t0, -.3, far), Up); g.Ink(0x98958D, 44); g.Quad(at(p0, .1, near - 7), at(p1, .1, near - 7), at(p1, .1, near), at(p0, .1, near), Up); g.Quad(at(p0, .1, far), at(p1, .1, far), at(p1, .1, far + 7), at(p0, .1, far + 7), Up);
            g.Ink(0x8E8A82, 47); g.Quad(at(p0, -.3, near), at(p1, -.3, near), at(p1, .1, near), at(p0, .1, near), up); g.Quad(at(p0, -.3, far), at(p1, -.3, far), at(p1, .1, far), at(p0, .1, far), -up); g.Ink(0xD8D4C4, 47); double mid = (near + far) / 2; for (double t = t0 + 8; t < t1 - 14; t += 17) g.Quad(at(t, -.26, mid - .3), at(t + 8, -.26, mid - .3), at(t + 8, -.26, mid + .3), at(t, -.26, mid + .3), Up);
            for (double t = Math.Max(t0, p0) + 16; t < Math.Min(t1, p1) - 14; t += 20 + q.NextDouble() * 9) { if (q.NextDouble() < .7) Car(g, at(t, -.3, near + 4), way, Paints[q.Next(10)]); if (q.NextDouble() < .7) Car(g, at(t + 8, -.3, far - 4), -way, Paints[q.Next(10)]); }
        }
        /// <summary>Flat roof of a garage or shop: two boxes and a chimney.</summary>
        static void Top(Shape g, Vec c, Vec x, Vec n, double w, double d, double h, Random q)
        {
            g.Ink(0x7E8886, 47); Slab(g, c + x * (w * (-.25 + .1 * q.NextDouble())) + n * (d * .1) + Up * (h + 1), x * 2.6, Up * 1.1, n * 2.2); g.Ink(0x9A5A46, 47); Slab(g, c + x * (w * .33) - n * (d * .22) + Up * (h + 1.9), x * 1.2, Up * 2, n * 1.6);
        }
        static int[] brick = { 0xA4543F, 0x8F4A3C, 0xB4694D, 0x9C5B49, 0xB57A5A };

        /// <summary>One quarter of the town: drawn only when it is in the picture.</summary>
        sealed class Part { public Model Model; public Vec Lo, Hi; }
        readonly List<Part> town = new List<Part>();
        void Quarter(Shape g)
        {
            Part p = new Part(); p.Lo = new Vec(1e9, 1e9, 1e9); p.Hi = new Vec(-1e9, -1e9, -1e9); for (int i = 0; i < g.N; i += 12) { p.Lo = new Vec(Math.Min(p.Lo.X, g.V[i]), Math.Min(p.Lo.Y, g.V[i + 1]), Math.Min(p.Lo.Z, g.V[i + 2])); p.Hi = new Vec(Math.Max(p.Hi.X, g.V[i]), Math.Max(p.Hi.Y, g.V[i + 1]), Math.Max(p.Hi.Z, g.V[i + 2])); }
            p.Model = g.Done(); town.Add(p);
        }

        void Outskirts(Shape thin)
        {
            Random q = new Random(11); Shape g = new Shape();
            // behind the right field bleachers: garages, a street, shops and a few trees
            for (double t = 8; t < 262; ) { int st = t < 60 ? 1 : 2; double w = Fit(36 + q.NextDouble() * 24, st), h = q.Next(3) == 0 ? 12 : 25; Vec c = Q(t + w / 2, 0, 12); House(g, c, Pd, w, 36, h, brick[q.Next(5)], 76, 1); Top(g, c + Pn * 18, Pd, Pn, w, 36, h, q); t += w + 3; }
            Road(g, Q, Pd, Pn, 60, 84, -44, 420, -32, 420, q); for (double t = -20; t < 400; ) { int st = q.Next(3) == 0 ? 1 : 2; double w = Fit(40 + q.NextDouble() * 34, st), h = q.Next(4) == 0 ? 25 : 12; if (q.Next(3) > 0) { Vec c = Q(t + w / 2, 0, 95); House(g, c, Pd, w, 36, h, brick[q.Next(5)], 76, h > 20 ? st : 2); Top(g, c + Pn * 18, Pd, Pn, w, 36, h, q); } else for (int k = 0; k < 2; k++) Plant(Q(t + w * (.3 + .4 * k), -.4, 104 + q.NextDouble() * 16), 5 + q.NextDouble() * 2, q); t += w + 6; }
            for (double t = 6; t < 400; t += 34) Plant(Q(t, 0, 89), 3.4 + q.NextDouble() * .8, q); for (int i = 0; i < 40; i++) Plant(Q(q.NextDouble() * 420 - 10, -.4, 152 + q.NextDouble() * 90), 6 + q.NextDouble() * 3, q);
            // beside the stands along both foul lines
            for (int side = -1; side <= 1; side += 2)
            {
                Quarter(g); g = new Shape();
                Vec a = new Vec(side * SideX, 0, SideZ), dir = new Vec(side * SideDir.X, 0, SideDir.Z), o = new Vec(side * SideOut.X, 0, SideOut.Z); Place at = delegate(double t, double y, double off) { return a + dir * t + o * off + Up * y; }; const double near = 84, far = 106;
                Func<double, double, double> until = delegate(double d, double kerb) { Vec p = a + o * d; return side < 0 ? (-kerb - BehindWall(p)) / Vec.Dot(dir, Mn) : (60 - kerb - BehindPens(p)) / Vec.Dot(dir, Pn); };       // where it meets the other street
                double end = Math.Min(until(near, side < 0 ? 14 : 0), until(far, side < 0 ? 14 : 0)), walk = Math.Min(until(near - 7, side < 0 ? 4 : 7), until(far + 7, side < 0 ? 4 : 7)); Road(g, at, dir, o, near, far, -60, end, -60, walk, q); g.Ink(0x98958D, 44); g.Quad(at(-60, .06, RoofOut), at(walk, .06, RoofOut), at(walk, .06, near - 7), at(-60, .06, near - 7), Up);
                for (double t = -50; t < walk - 40; ) { int st = q.Next(3); double w = Fit(36 + q.NextDouble() * 30, st), h = q.Next(3) == 0 ? 25 : 12; if (t + w > walk) break; Vec c = at(t + w / 2, 0, far + 9); if (q.Next(5) > 0) { House(g, c, new Vec(o.Z, 0, -o.X), w, 36, h, brick[q.Next(5)], 76, h < 20 ? 2 : st); Top(g, c + o * 18, dir, o, w, 36, h, q); } else Plant(at(t + w / 2, -.4, far + 22), 6, q); t += w + 5; }
            }
            Quarter(g); g = new Shape();
            // on the roof along the foul lines: seams, hatches and vents; a white rail along its front edge everywhere
            List<Vec> r0 = Round(RoofIn), r1 = Round(RoofOut), f = Round(RoofIn + .5); for (int i = 0; i + 1 < r0.Count; i++)
            {
                double l = (f[i + 1] - f[i]).Length; int n = Math.Max(1, (int)Math.Round(l / 6)); Vec e = Up * (RoofY + .5); thin.Ink(0xEEF0E8, 47); Beam(thin, f[i] + e + Up * 1.7, f[i + 1] + e + Up * 1.7, .17, 5); Beam(thin, f[i] + e + Up * .9, f[i + 1] + e + Up * .9, .10, 4); for (int j = 0; j < n; j++) { Vec p = Vec.Mix(f[i], f[i + 1], j / (double)n) + e; Beam(thin, p, p + Up * 1.7, .13, 4); }
                if (Boxes(i)) continue; Vec d = (r0[i + 1] - r0[i]).Unit; for (double t = 6; t < l - 3; t += 12) { double k = t / l; Vec p = Vec.Mix(r0[i], r0[i + 1], k) + Up * (RoofY + .06), z = Vec.Mix(r1[i], r1[i + 1], k) + Up * (RoofY + 2.06); g.Ink(0x4D5A55, 47); g.Quad(p - d * .35, p + d * .35, z + d * .35, z - d * .35, Up); }
                if (l > 30) { Vec p = Vec.Mix(Vec.Mix(r0[i], r1[i], .55), Vec.Mix(r0[i + 1], r1[i + 1], .55), .28) + Up * (RoofY + 2), x = (r1[i] - r0[i]).Unit; g.Ink(0x86918C, 47); Slab(g, p, d * 2.6, Up * 1.2, x * 2.0); g.Ink(0x9FC0D2, 47); Slab(g, p + Up * 1.3 + d * 14, d * 2.4, Up * .3, x * 1.8); g.Ink(0x6E7A75, 47); Slab(g, p + Up * .6 + d * 14, d * 2.8, Up * .6, x * 2.2); Vec v = p + d * 26; g.Tube(new Vec[] { v - Up * 1, v + Up * 2 }, new double[] { .8, .8 }, 10); Disc(g, v + Up * 2, 1.1, 0x86918C); }
            }
            // plain flags on the back edge of that roof
            foreach (int i in FlagsAt) { Vec p = r1[i] + (r0[i] - r1[i]).Unit * 1 + Up * (RoofY + 2); thin.Ink(0xE6E8EA, 47); Beam(thin, p, p + Up * 12, .2, 6); thin.Ball(p + Up * 12.1, .36, .36, .36, 5); Poles.Add(p + Up * 11.8); }
            Quarter(g);
        }
        static readonly int[] FlagsAt = { 1, 2, 3, 4, 15, 16, 17 }; readonly List<Vec> Poles = new List<Vec>(); static readonly int[] FlagRgb = { 0xC4483E, 0xF1EFE6, 0x2F6D4F };
        /// <summary>Those flags in the wind.</summary>
        void SideFlags(Shape cloth) { for (int k = 0; k < Poles.Count; k++) for (int i = 0; i < 6; i++) for (int j = 0; j < 2; j++) { cloth.Ink(FlagRgb[k % 3], 53); Cell(cloth, Poles[k] + new Vec(.2, 0, 0), 7, 3.8, i, j, 6, 2, k * 1.7, true); } }
    }
}

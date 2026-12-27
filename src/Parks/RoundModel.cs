using System;
using System.Collections.Generic;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>
    /// The round multi-purpose bowls of the sixties and seventies: Cincinnati, Pittsburgh, Philadelphia, St. Louis, Atlanta. They share the ring on which their upper levels stand, the lower stands that fill the space between the foul lines and that ring,
    /// lamps set into a rim, bands of windows, exit tunnels, long boards. Colours, rim, boards, walls and surroundings belong to each park.
    /// </summary>
    abstract class RoundModel : ParkModel
    {
        protected RoundModel(Render r) : base(r) { }
        /// <summary>Colour of the frames in which the lamps of a rim sit.</summary>
        protected const int Housing = 0x39424A;
        const double Pole = 44, MidZ = 118; const int Steps = 32;       // up to this direction the ring runs along the outfield wall; the middle of the field lies so many feet before home
        static readonly double[] Turns = { 92, 110, 127, 150, 165, 180 }, LenAt = { 0, 75, 115, 150, 180 }, LenIs = { 1.08, 1.0, 1.15, 1.08, 1.0 };

        /// <summary>
        /// The ring of the bowl. In the outfield it follows the wall at depth d (on the line Walls); from pole to pole round behind home it is a smooth curve. far: its distance from the middle of the field in the directions 92, 110, 127, 150, 165 and 180 degrees as seen from there.
        /// </summary>
        protected Line Ring(double d, params double[] far)
        {
            Line w = Walls.Part(0, Pole); int m = w.P.Count - 1; Vec a = w.At(m, d, 0), b = w.At(m - 1, d, 0); double end = Turn(a); int n = far.Length + 1; double[] t = new double[n], r = new double[n], s = new double[n];
            // the foul side: a curve through the given distances that leaves the outfield without a kink
            t[0] = end; r[0] = Far0(a); for (int i = 1; i < n; i++) { t[i] = Turns[i - 1]; r[i] = far[i - 1]; } s[0] = (r[0] - Far0(b)) / (end - Turn(b)); for (int i = 1; i < n - 1; i++) { double h0 = t[i] - t[i - 1], h1 = t[i + 1] - t[i], d0 = (r[i] - r[i - 1]) / h0, d1 = (r[i + 1] - r[i]) / h1; s[i] = (d0 * h1 + d1 * h0) / (h0 + h1); }
            // distances in even steps from centre field to home, then smoothed: the wall is a polygon, the bowl is round
            double[] q = new double[Steps + 1]; for (int k = 0; k <= Steps; k++)
            {
                double x = 180.0 * k / Steps; if (x < end) { int i = 0; while (i < m - 1 && Turn(w.At(i + 1, d, 0)) < x) i++; Vec e = w.At(i, d, 0), f = w.At(i + 1, d, 0); double sx = Math.Sin(x * Math.PI / 180), cx = Math.Cos(x * Math.PI / 180), c0 = e.X * cx - (e.Z - MidZ) * sx, c1 = f.X * cx - (f.Z - MidZ) * sx; q[k] = k == 0 ? w.At(0, d, 0).Z - MidZ : Far0(Vec.Mix(e, f, Math.Max(0, Math.Min(1, c0 / (c0 - c1))))); }
                else { int i = 0; while (i < n - 2 && x > t[i + 1]) i++; double h = t[i + 1] - t[i], u = (x - t[i]) / h, v = u * u, c = v * u; q[k] = (2 * c - 3 * v + 1) * r[i] + (c - 2 * v + u) * h * s[i] + (3 * v - 2 * c) * r[i + 1] + (c - v) * h * s[i + 1]; }
            }
            for (int pass = 0; pass < 5; pass++) { double[] o1 = (double[])q.Clone(); for (int k = 0; k <= Steps; k++) q[k] = (o1[k == 0 ? 1 : k - 1] + 2 * o1[k] + o1[k == Steps ? k - 1 : k + 1]) / 4; }
            List<Vec> p = new List<Vec>(); for (int k = 0; k <= Steps; k++) { double x = Math.PI * k / Steps; p.Add(new Vec(k == 0 || k == Steps ? 0 : Math.Sin(x) * q[k], 0, MidZ + Math.Cos(x) * q[k])); }
            // the way outwards in every point, made even, a little longer beside the foul lines so that the outer rim comes out rounder than the field
            int z = p.Count - 1; Vec[] o = new Vec[z + 1]; for (int i = 0; i <= z; i++) { Vec q0 = i == 0 ? Flip(p[1]) : p[i - 1], q1 = i == z ? Flip(p[z - 1]) : p[i + 1], g = (q1 - q0).Unit; o[i] = new Vec(-g.Z, 0, g.X); }
            for (int pass = 0; pass < 4; pass++) { Vec[] o1 = new Vec[z + 1]; for (int i = 0; i <= z; i++) o1[i] = ((i == 0 ? Flip(o[1]) : o[i - 1]) + o[i] * 2 + (i == z ? Flip(o[z - 1]) : o[i + 1])).Unit; o = o1; }
            for (int i = 0; i <= z; i++) { double x = Turn(p[i]); int k = 0; while (k < LenAt.Length - 2 && x > LenAt[k + 1]) k++; double u = (x - LenAt[k]) / (LenAt[k + 1] - LenAt[k]); u = u * u * (3 - 2 * u); o[i] = o[i] * (LenIs[k] + (LenIs[k + 1] - LenIs[k]) * u); }
            Line l = new Line(); l.Closed = true; l.P.Add(p[z]); l.Out.Add(o[z]); l.A.Add(-180); for (int i = z - 1; i > 0; i--) l.Add(Flip(p[i]), Flip(o[i])); for (int i = 0; i < z; i++) l.Add(p[i], o[i]); l.P.Add(p[z]); l.Out.Add(o[z]); l.A.Add(180); return l;
        }
        static Vec Flip(Vec v) { return new Vec(-v.X, v.Y, v.Z); }
        static double Turn(Vec p) { return Math.Atan2(p.X, p.Z - MidZ) * 180 / Math.PI; }
        static double Far0(Vec p) { return Math.Sqrt(p.X * p.X + (p.Z - MidZ) * (p.Z - MidZ)); }

        /// <summary>The lower stands between the foul walls and the ring, from pole to pole round behind home: everywhere as many rows as there is room for in front of the ring, at most so many. floor: colour of the walk between the last row and the front of the ring.</summary>
        protected void LowerBowl(Line ring, Tier t, int most, int floor = 0xA9A8A0)
        {
            t = t.Copy(); t.Back = 0; double a = 45; int rows = Fit(ring, 45, most); for (double b = 45 + Bit; b < 180; b += Bit) { int n = Fit(ring, b, most); if (n == rows) continue; Both(a, b, rows, t); Walk(ring, a, b, rows, t, floor); Joint(b); a = b; rows = n; } Tier c = t.Copy(); c.Rows = rows; FoulSeats(a, 360 - a, c); Walk(ring, a, 180, rows, t, floor);
        }
        const double Bit = 3;
        void Both(double a, double b, int rows, Tier t) { Tier c = t.Copy(); c.Rows = rows; FoulSeats(a, b, c); FoulSeats(360 - b, 360 - a, c); }
        /// <summary>How much of the way up to the outfield wall the foul wall has gone at a place on it (0..1), as the kit lifts the seats beside it.</summary>
        double Climb(Vec p) { Vec[] c = Corners(); Vec e = c[c.Length - 1]; double k = Math.Max(0, 1 - new Vec(Math.Abs(p.X) - e.X, 0, p.Z - e.Z).Length / SideSlope); return k * k * (3 - 2 * k); }
        double Corner1 { get { Vec[] c = Corners(); return HighAt(c[c.Length - 1].X * .999); } }
        /// <summary>A thin plate over the joint of two pieces of the walk behind the foul wall, on both sides of the field: on the sloping part they do not quite meet.</summary>
        void Joint(double angle)
        {
            Line l = Walls.Part(angle - .25, angle + .25); if (l.P.Count < 2 || Climb(l.P[0]) <= 0) return; double h = Corner1; Still.Ink(0xB9B5AB, 44); for (int i = 0; i + 1 < l.P.Count; i++) { double k0 = Climb(l.P[i]), k1 = Climb(l.P[i + 1]); Vec a = l.At(i, .5, .1 * (1 - k0) + (h - .5) * k0 + .04), b = l.At(i + 1, .5, .1 * (1 - k1) + (h - .5) * k1 + .04), c = l.At(i + 1, 5.45, .14 + k1 * (h + .9)), e = l.At(i, 5.45, .14 + k0 * (h + .9)); Still.Quad(a, b, c, e, Up); Still.Quad(Flip(a), Flip(b), Flip(c), Flip(e), Up); }
        }
        /// <summary>The floor from the rear edge of the last row of a piece of the lower stands to the front of the ring, so that no pit lies between them.</summary>
        void Walk(Line ring, double from, double to, int rows, Tier t, int rgb)
        {
            Line l = Walls.Part(from == 45 ? Angle2(Corners()[Corners().Length - 1]) : from, to); double h = Corner1, d = 5.4 + rows * t.Pitch, up = .34 + rows * t.Rise; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                double f0 = Reach(ring, l, i, d), f1 = Reach(ring, l, i + 1, d); if (Math.Max(f0, f1) - d < .4) continue; double y0 = up + Climb(l.P[i]) * (h + .9), y1 = up + Climb(l.P[i + 1]) * (h + .9); Vec a = l.At(i, d, y0), b = l.At(i + 1, d, y1), c = l.At(i + 1, f1, y1), e = l.At(i, f0, y0); if (Blocks(a) || Blocks(b) || Blocks(c) || Blocks(e)) continue;
                Still.Ink(rgb, 44); Still.Quad(a, b, c, e, Up); Still.Quad(Flip(a), Flip(b), Flip(c), Flip(e), Up);
            }
        }
        double Reach(Line ring, Line l, int i, double d) { double q = d; while (q < 90 && Inside(ring, l.At(i, q))) q += .5; return q + 4; }
        /// <summary>Rows that have room between the foul wall and the front of the ring in this direction and the next few degrees.</summary>
        int Fit(Line ring, double a, int most)
        {
            double room = 99; for (int i = 0; i <= 6; i++) { Line l = Walls.Part(a + Bit * i / 6, a + Bit * i / 6 + .05); if (l.P.Count == 0) continue; double d = 5; while (d < room && Inside(ring, l.At(0, d))) d += .5; room = Math.Min(room, d); } return Math.Max(1, Math.Min(most, (int)((room - 4.9) / 3.3)));
        }
        static bool Inside(Line ring, Vec p) { double w = Turn(p); for (int i = 0; i + 1 < ring.P.Count; i++) { double a = i == 0 ? -180 : Turn(ring.P[i]), b = i + 2 == ring.P.Count ? 180 : Turn(ring.P[i + 1]); if (w < a || w > b || b <= a) continue; double u = (w - a) / (b - a); return Far0(p) < Far0(ring.P[i]) * (1 - u) + Far0(ring.P[i + 1]) * u; } return true; }

        /// <summary>The bare floor under the stands beside the foul lines and behind home; the field camera sees a little of it where a level is left out.</summary>
        protected void Under(Line ring, int rgb) { Bank(Walls, 45, 315, 6.2, .2, 60, .2, rgb, 44); Bank(ring, 46, 314, -6, 0, 60, 0, rgb, 44); }

        /// <summary>Would this place hide a part of the field from the field camera? The same rule as in the kit, for the park's own shapes.</summary>
        protected bool Blocks(Vec p)
        {
            Vec[] w = Corners(); double x = Math.Abs(p.X); if (x > w[w.Length - 1].X) return false; double front = x < 45.9 ? -89.3 : -89.3 + (x - 45.9) * 239.3 / 122.9; if (p.Z > front) return false; return p.Y > 24 && x < 112 || p.Z + p.Y * 1.664 > front + 7;
        }
        /// <summary>The same line once more. The kit sets posts under a roof wherever a deck of the same line ends below it; small pieces of a rim want none.</summary>
        protected static Line Own(Line l) { Line c = new Line(); c.Closed = l.Closed; c.P.AddRange(l.P); c.Out.AddRange(l.Out); c.A.AddRange(l.A); return c; }
        /// <summary>
        /// Finds the two directions that matter for the field camera, which looks down from behind home. cut: here the bowl is widest, at the very edge of its picture; up to here the rim with its lamps is drawn in every picture, from here on round behind home only when somebody stands on the field: so its end is never seen. side: here the bowl begins to stand before the field, and the kit leaves out the upper rows; the outer wall is drawn up to there. d: depth of the inner edge of the rim.
        /// </summary>
        double side = 180;
        protected Line RimAt(Line ring, double d, out double cut)
        {
            Vec[] w = Corners(); double end = w[w.Length - 1].X + .4, most = 0; cut = 180; side = 180; for (int i = 0; i + 1 < ring.P.Count; i++)
            {
                if (ring.At(i, d).X > most) { most = ring.At(i, d).X; cut = Angle2(ring.P[i]); } if (ring.A[i] < 80 || ring.At(i + 1, d).X > end) continue; double t = (ring.At(i, d).X - end) / (ring.At(i, d).X - ring.At(i + 1, d).X); side = Angle2(Vec.Mix(ring.P[i], ring.P[i + 1], Math.Max(0, Math.Min(1, t)))); return ring.Cut(side).Cut(-side);
            }
            return ring;
        }
        /// <summary>
        /// A flat ring or a piece of one, from depth d0 to d1, height y0 in front and y1 behind, high: height of its front edge. Up to the direction cut it stays in every picture, beyond it the kit leaves it out of the field view. post: foot of posts under it (null: none), one every 28 feet, none nearer to the middle than gap degrees.
        /// </summary>
        protected void Lay(Line ring, double cut, double from, double to, double d0, double d1, double y0, double y1, int rgb, int edge, double high, Edge? post = null, double gap = 0)
        {
            Line own = Own(ring); if (from < -cut) Roof(own, from, Math.Min(to, -cut), d0, d1, y0, y1, Lid.Flat, rgb, edge, high, 0, 0); if (to > cut) Roof(own, Math.Max(from, cut), to, d0, d1, y0, y1, Lid.Flat, rgb, edge, high, 0, 0); from = Math.Max(from, -cut); to = Math.Min(to, cut); if (to - from < .02) return;
            Line l = ring.Part(from, to); double run = 0; Vec th = Up * high; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d0, y0), b = l.At(i + 1, d0, y0), c = l.At(i + 1, d1, y1), e = l.At(i, d1, y1), o = (l.Out[i] + l.Out[i + 1]).Unit, n = Vec.Cross(e - a, b - a).Unit; double len = (c - e).Length; if (len < .02) continue; if (n.Y < 0) n = -n;
                Still.Ink(rgb, 75); Strip(Still, a, b, c, e, n, run, len); Still.Ink(Mul(rgb, .62), 47); Still.Quad(a - th, b - th, c - Up * .6, e - Up * .6, -Up); Still.Ink(edge, 47); Still.Quad(a - th, b - th, b, a, -o); Still.Quad(e - Up * .6, c - Up * .6, c, e, o); run += len; if (i == 0) Still.Quad(a - th, e - Up * .6, e, a, (a - b).Unit); if (i + 2 == l.P.Count) Still.Quad(b - th, c - Up * .6, c, b, (b - a).Unit);
            }
            if (!post.HasValue) return; double at = post.Value.D; Line m = ring.Part(-180, 180).Even(at, 28); for (int i = 0; i + 1 < m.P.Count; i++) { if (Math.Abs(m.A[i]) < gap) continue; Vec foot = m.At(i, at, post.Value.Y), top = m.At(i, at, y0 + (y1 - y0) * (at - d0) / (d1 - d0) - .5); if (m.A[i] >= from && m.A[i] <= to) { Still.Ink(edge, 47); Beam(Still, foot, top, .5, 6); } else { double w = m.A[i], u = .5 / Math.Max(60, new Vec(foot.X, 0, foot.Z).Length) * 57.3; Roof(own, w - u, w + u, at - .5, at + .5, top.Y, top.Y, Lid.Flat, edge, edge, top.Y - foot.Y, 0, 0); } }
        }
        static double Angle2(Vec p) { return Math.Atan2(p.X, p.Z) * 180 / Math.PI; }

        /// <summary>An upright band along a line, from height y0 to y1: the edge of a rim, the housing of a row of lamps.</summary>
        protected void Band(Line line, double cut, double d, double y0, double y1, int rgb) { Lay(line, cut, -180, 180, d, d + 1.3, y1, y1, rgb, rgb, y1 - y0); Line l = line.Part(-cut, cut); Still.Ink(Mul(rgb, .9), 47); for (int i = 0; i + 1 < l.P.Count; i++) Still.Quad(l.At(i, d + 1.35, y0), l.At(i + 1, d + 1.35, y0), l.At(i + 1, d + 1.35, y1), l.At(i, d + 1.35, y1), (l.Out[i] + l.Out[i + 1]).Unit); }

        /// <summary>One row of round lamps all round a rim, every step feet, looking down at the field. From direction cut on, beside the lines and behind home, they are plain bright blocks, which the kit leaves out of the picture of the field camera together with the rim.</summary>
        protected void Lamps(Line ring, double cut, double d, double y, double step, double size)
        {
            Line l = ring.Part(-cut, cut).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y), b = l.At(i + 1, d, y); Bulb((a + b) * .5, (Norm(a, b) - Up * .22).Unit, size); }
            Line own = Own(ring); l = ring.Part(cut, 360 - cut).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++) { double k = l.A[i], w = l.A[i + 1] - k, u = Math.Min(.45, size / step); for (int q = 0; q < 3; q++) { double v = u * (q == 0 ? 1 : q == 1 ? .74 : .4), h = size * (q == 0 ? .4 : q == 1 ? .72 : .98); Roof(own, k + w * (.5 - v), k + w * (.5 + v), d - .4 - q * .06, d + .3, y + h, y + h, Lid.Flat, 0xFFFDF0, 0xFFFDF0, h * 2, 0, 0); } }
        }
        /// <summary>Raised seams across a flat roof ring, every step feet, so that it does not look like one empty white plain from above.</summary>
        protected void Ribs(Line ring, double cut, double d0, double d1, double y0, double y1, double step, int rgb) { d1 -= .4; Line l = ring.Part(-180, 180).Even(d0, step); for (int i = 0; i + 1 < l.P.Count; i++) { double k = l.A[i], w = (l.A[i + 1] - k) * .45 / step; if (k < cut && k + w * 2 > cut || k < -cut && k + w * 2 > -cut) continue; Lay(ring, cut, k, k + w * 2, d0, d1, y0 + .3, y1 + .3, rgb, rgb, .35); } }
        /// <summary>A lamp: a dark ring and a round, bright glass.</summary>
        protected void Bulb(Vec m, Vec n, double r)
        {
            const int N = 7; Vec x = RightOf(n), u = Vec.Cross(n, x).Unit, c = m + n * .12, tip = m + n * (r * .55); for (int k = 0; k < N; k++) { double w0 = 2 * Math.PI * k / N, w1 = 2 * Math.PI * (k + 1) / N; Vec e0 = x * Math.Cos(w0) + u * Math.Sin(w0), e1 = x * Math.Cos(w1) + u * Math.Sin(w1); Still.Ink(0x6B7478, 47); Still.Quad(c + e0 * (r * .92), c + e1 * (r * .92), c + e1 * (r * 1.22), c + e0 * (r * 1.22), n); Still.Ink(0xFFF8E2, 52); Still.Tri(tip, c + e0 * r, c + e1 * r, n); }
        }
        /// <summary>Long flat banks of lamps on short legs all round a rim, with a gap between each two: step feet from one to the next. Dark in front, light behind.</summary>
        protected void LampBanks(Line ring, double cut, double d, double y, double step, int cols, int rows, double size, int frame, int back)
        {
            Line l = ring.Part(-cut, cut).Even(d, step); double s = size * 2.7, w = cols * s / 2 + .5, h = rows * s / 2 + .4; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), m = (a + b) * .5, x = (b - a).Unit, n = (Norm(a, b) - Up * .2).Unit, u = (Up + Norm(a, b) * .2).Unit, c = m + Up * (h + 2); Still.Ink(back, 47); Slab(Still, c - n * .45, x * (w + .3), u * (h + .3), n * .45); foreach (int k in new int[] { -2, -1, 1, 2 }) Slab(Still, m + x * (w * k * .42) + Up * 1.2, x * .3, Up * 1.3, n * .3); Still.Ink(frame, 55); Slab(Still, c + n * .2, x * w, u * h, n * .25);
                for (int p = 0; p < cols; p++) for (int q = 0; q < rows; q++) Bulb(c + x * ((p - (cols - 1) / 2.0) * s) + u * ((q - (rows - 1) / 2.0) * s) + n * .5, n, size);
            }
            // behind home the same in simple blocks, which the kit leaves out where they would hide the field
            Line own = Own(ring); l = ring.Part(cut, 360 - cut).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++)
            {
                double mid = (l.A[i] + l.A[i + 1]) / 2, k = (l.A[i + 1] - l.A[i]) / (l.At(i + 1, d) - l.At(i, d)).Length, z = rows * s + .8; Roof(own, mid - w * k, mid + w * k, d, d + .4, y + 2 + z, y + 2 + z, Lid.Flat, frame, frame, z, 0, 0); Roof(own, mid - w * k, mid + w * k, d + .45, d + .9, y + 2.2 + z, y + 2.2 + z, Lid.Flat, back, back, z, 0, 0); foreach (int q in new int[] { -1, 1 }) Roof(own, mid + (q * w * .7 - .4) * k, mid + (q * w * .7 + .4) * k, d + .2, d + .8, y + 2, y + 2, Lid.Flat, back, back, 2, 0, 0);
                for (int p = 0; p < cols; p++) for (int q = 0; q < rows; q++) { double e = mid + (p - (cols - 1) / 2.0) * s * k, v = y + 2.4 + (q + .5) * s; Roof(own, e - size * .9 * k, e + size * .9 * k, d - .5, d + .1, v + size * .9, v + size * .9, Lid.Flat, 0xFFF8E2, 0xFFF8E2, size * 1.8, 0, 0); }
            }
        }

        /// <summary>Open round arches along a rim, the kit's Arches; up to the direction cut they stay in the picture of the field camera.</summary>
        protected void Crown(Line line, double cut, double d, double y, double bay, double high, double deep, double post, int rgb)
        {
            Arches(line, cut, 360 - cut, d, y, bay, high, deep, post, rgb); Line l = line.Part(-cut, cut).Even(d, bay); const int N = 10; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), x = (b - a).Unit, o = (l.Out[i] + l.Out[i + 1]).Unit, back = o * deep; double w = (b - a).Length, rad = (w - post) / 2, spring = Math.Max(0, high - rad - Math.Max(.6, post * .6)); Vec c = a + x * (w / 2) + Up * spring; Still.Ink(rgb, 47);
                foreach (int k in new int[] { 0, 1 }) { Vec z = k == 0 ? new Vec() : back, m = k == 0 ? -o : o; for (int j = 0; j < N; j++) { Vec p = Bow1(c, x, rad, high - spring, j, N), q = Bow1(c, x, rad, high - spring, j + 1, N); Still.Quad(p + z, q + z, new Vec(q.X, y + high, q.Z) + z, new Vec(p.X, y + high, p.Z) + z, m); } Still.Quad(a + z, a + x * (post / 2) + z, a + x * (post / 2) + Up * high + z, a + Up * high + z, m); Still.Quad(b - x * (post / 2) + z, b + z, b + Up * high + z, b - x * (post / 2) + Up * high + z, m); }
                Still.Quad(a + Up * high, b + Up * high, b + Up * high + back, a + Up * high + back, Up); Still.Ink(Mul(rgb, .86), 47); for (int j = 0; j < N; j++) { Vec p = Bow1(c, x, rad, high - spring, j, N), q = Bow1(c, x, rad, high - spring, j + 1, N); Still.Quad(p, q, q + back, p + back, (c - (p + q) * .5).Unit); } foreach (int k in new int[] { 0, 1 }) { Vec p = k == 0 ? a + x * (post / 2) : b - x * (post / 2); Still.Quad(p, p + back, p + back + Up * spring, p + Up * spring, x * (k == 0 ? 1 : -1)); }
            }
        }
        static Vec Bow1(Vec c, Vec x, double r, double most, int j, int n) { double w = Math.PI * j / n; return c - x * (Math.Cos(w) * r) + Up * Math.Min(most - .3, Math.Sin(w) * r); }

        /// <summary>
        /// The outside of a closed bowl: upright pillars of concrete every bay feet on the outer wall, between them long openings into the walks inside, each with its parapet. d: depth of the outer wall, y1: its height, holes: lower and upper edge of each row of openings.
        /// </summary>
        protected void Facade(Line ring, double d, double y1, double bay, double pier, double deep, int rgb, int hole, params double[] holes)
        {
            double off = bay * bay / 1900 + .16; Line back = Own(ring); for (int i = 0; i < back.Out.Count; i++) back.Out[i] = -back.Out[i]; for (int half = 0; half < 2; half++) { bool own = half == 0; Line l = (own ? ring.Part(-side, side) : ring.Part(side, 360 - side)).Even(d, bay); for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, 0), b = l.At(i + 1, d, 0), x = (b - a).Unit, o = (l.Out[i] + l.Out[i + 1]).Unit, u = l.Out[i].Unit; double k = l.A[i], w = l.A[i + 1] - k, s = pier / bay / 2;
                Shape g = own ? Still : Wrapped; double off0 = off; if (!own) off = Math.Max(off, Bulge(ring, k, k + w, d, a, o) + .3); g.Ink(rgb, 103); Slab(g, a + u * (deep / 2 - .4) + Up * (y1 / 2 - .4), new Vec(-u.Z, 0, u.X) * (pier / 2), Up * (y1 / 2 + .4), u * (deep / 2 + .4)); if (!own) Roof(back, k - w * s, k + w * s, -d - deep, 2 - d, y1, y1, Lid.Flat, rgb, rgb, y1, 0, 0);
                for (int j = 0; j + 1 < holes.Length; j += 2) { double y0 = holes[j], y2 = holes[j + 1]; { Vec p = a + x * (pier / 2) + o * off, q = b - x * (pier / 2) + o * off; g.Ink(hole, 47); g.Quad(p + Up * y0, q + Up * y0, q + Up * y2, p + Up * y2, o); g.Ink(Mul(hole, .78), 47); g.Quad(p + Up * (y2 - (y2 - y0) * .3) + o * .05, q + Up * (y2 - (y2 - y0) * .3) + o * .05, q + Up * y2 + o * .05, p + Up * y2 + o * .05, o); if (y0 > 2) { g.Ink(Mul(rgb, 1.06), 44); Slab(g, (p + q) * .5 + Up * (y0 + 1.2) + o * .35, x * ((q - p).Length / 2 + .35), Up * 1.6, o * .4); } }
                    if (!own) { Roof(back, k + w * s * .5, k + w * (1 - s * .5), -d - off0, 2 - d, y2, y2, Lid.Flat, hole, hole, y2 - y0, 0, 0); if (y0 > 2) Roof(back, k + w * s * .7, k + w * (1 - s * .7), -d - off0 - .7, 2 - d, y0 + 2.8, y0 + 2.8, Lid.Flat, Mul(rgb, 1.06), Mul(rgb, 1.06), 3.2, 0, 0); } } off = off0;
            } }
        }

        /// <summary>A number in dead centre, where the wall has a corner: every digit stands on the piece of wall behind it, the middle one right over the corner. plate: colour of a board behind it, which goes round the corner too.</summary>
        protected void Centre(string text, double up, double high, int rgb, int plate = -1)
        {
            double[] w = new double[text.Length]; double all = 0; for (int i = 0; i < w.Length; i++) { w[i] = high * (text[i] == '1' ? .5 : text[i] == '.' ? .3 : .62); all += w[i]; } double at = -all / 2; Vec d, m = Foot(0, out d); if (plate >= 0) foreach (int s in new int[] { -1, 1 }) { Foot(s * .02, out d); Vec n = Norm(new Vec(), d), a = m + Norm(new Vec(), new Vec(1, 0, 0)) * .34 + Up * (up - high * .16), b = m + d * (s * (all / 2 + high * .24)) + n * .34 + Up * (up - high * .16), t = Up * (high * 1.32); Still.Ink(plate, 47); Still.Quad(a, b, b + t, a + t, n); } for (int i = 0; i < w.Length; i++)
            {
                double x = at + w[i] / 2, half = w[i] / 2; at += w[i]; Vec p = x < 0 ? Foot(-.02, out d) : Foot(.02, out d); if (Math.Abs(x) < half * .7) { double rise = Math.Abs(d.Z) * (half + Math.Abs(x)); Letters(new Vec(x, up + high / 2, m.Z - .45 - rise), new Vec(0, 0, -1), high, text[i].ToString(), rgb); continue; } Vec n = Norm(new Vec(), d); Letters(m + d * x + n * .45 + Up * (up + high / 2), n, high, text[i].ToString(), rgb);
            }
        }

        /// <summary>Real, low mounds of earth over the painted ones of the kit's bullpens beside the foul lines, so that the edge of the track does not run through them. t: as in FoulPens.</summary>
        protected void Mounds(double t, int clay)
        {
            for (int s = -1; s <= 1; s += 2) { Vec dir = new Vec(s * 122.9, 0, 239.3).Unit, o = new Vec(s * 239.3, 0, -122.9).Unit, a = new Vec(s * 45.9, 0, -89.3) + dir * t - o * 13, b = a + dir * 46; Still.Ink(clay, 81); Drum(Still, a, .02, .24, 4.6, 4.4, 18); Drum(Still, b, .02, .16, 4.1, 3.9, 18); Still.Ink(White, 47); Slab(Still, a + Up * .3, dir * .28, Up * .06, o); Slab(Still, b + Up * .2, dir * .7, Up * .05, o * .7); }
        }

        /// <summary>A band of windows on a wall that stands on the line: one pane every bay feet between pillars, with a light reflection in its upper part.</summary>
        protected void Windows(Line line, double from, double to, double d, double y0, double y1, double bay, double pillar, int glass)
        {
            Line own = Own(line), l = line.Part(from, to).Even(d, bay); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y0), b = l.At(i + 1, d, y0), x = (b - a).Unit * (pillar / 2), n = Norm(a, b), h = Up * (y1 - y0); if (Blocks(a + h) || Blocks(b + h)) { double k = l.A[i], w = l.A[i + 1] - k, u = pillar / bay / 2; Roof(own, k + w * u, k + w * (1 - u), d, d + .6, y1, y1, Lid.Flat, glass, glass, y1 - y0, 0, 0); continue; } a = a + x; b = b - x; Still.Ink(glass, 47); Still.Quad(a, b, b + h, a + h, n); Vec e = n * .06; Still.Ink(Mul(glass, 1.32), 47); Still.Quad(a + h * .56 + e, b + h * .56 + e, b + h * .94 + e, a + h * .94 + e, n); }
        }

        /// <summary>Exit tunnels among the seats of a deck: concrete boxes with a dark opening, every step feet. d, y: front edge and height of the row in front of which they stand.</summary>
        protected void Tunnels(Line line, double from, double to, double d, double y, double step, double deep, int rgb)
        {
            Line l = line.Part(from, to).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), m = (a + b) * .5, x = (b - a).Unit, n = Norm(a, b); if (Blocks(m + Up * 7)) continue; Still.Ink(rgb, 44); Slab(Still, m - n * (deep / 2) + Up * 3.1, x * 4.4, Up * 3.7, n * (deep / 2)); Vacant(m, n, 4.4, deep, m.Y - 5, m.Y + 6.8); Still.Ink(0x4A5054, 47); Vec q = m + n * .08; Still.Quad(q - x * 2.7 + Up * .2, q + x * 2.7 + Up * .2, q + x * 2.7 + Up * 5.4, q - x * 2.7 + Up * 5.4, n); }
        }

        /// <summary>Nobody sits here: takes the people out of a box in the seats (middle of its front, way it faces, half its width, depth, between two heights), or a head looks out of its top. To be called after the deck.</summary>
        protected void Vacant(Vec front, Vec n, double half, double deep, double low, double high)
        {
            foreach (Block b in crowd.Values) if (!b.Tree) for (int i = b.Who.Count - 1; i >= 0; i--)
                    {
                        Vec p = new Vec(b.At[i * 12], b.At[i * 12 + 1], b.At[i * 12 + 2]); if (p.Y < low || p.Y > high) continue; Vec q = p - front; double back = -(q.X * n.X + q.Z * n.Z), side = Math.Abs(q.X * n.Z - q.Z * n.X); if (back < -.7 || back > deep + .7 || side > half + .9) continue; b.At.RemoveRange(i * 12, 12); b.Who.RemoveAt(i); b.Row.RemoveAt(i);
                    }
        }

        /// <summary>Trees strewn round the stadium between two depths behind the ring.</summary>
        protected void Grove(Line ring, double from, double to, double d0, double d1, int count, double size)
        {
            Line l = ring.Part(from, to).Even(d0, 6); int[] green = { 0x3F8A3A, 0x4C9A3F, 0x357A38, 0x5BA648, 0x2F6E37 }; List<Vec> done = new List<Vec>(); uint h = (uint)(count * 7919 + (int)from + 400); for (int i = 0, bad = 0; i < count && bad < count * 8; )
            {
                double[] q = new double[4]; for (int k = 0; k < 4; k++) { h = h * 1664525u + 1013904223u; q[k] = (h >> 8) / 16777216.0; } int at = (int)(q[0] * (l.P.Count - 1)); Vec p = l.At(at, d0 + (d1 - d0) * q[1], -.4); bool near = false; foreach (Vec o in done) if ((o - p).Length < size * 1.5) near = true; if (near) { bad++; continue; } done.Add(p); i++; Put(Leaf.Round, p, size * (.8 + .4 * q[2]), green[(int)(q[3] * green.Length)], q[2] * 360);
            }
        }

        /// <summary>A flat piece in front of a round wall: its middle, the way it looks, its width.</summary>
        protected struct Facet { public Vec Mid, N; public double Wide; }
        /// <summary>The way from one direction to another in so many flat pieces of the same width, at depth d and height y.</summary>
        protected static Facet[] Facets(Line line, double from, double to, int count, double d, double y) { Line p = line.Part(from, to); double all = 0; for (int i = 0; i + 1 < p.P.Count; i++) all += (p.At(i + 1, d) - p.At(i, d)).Length; Line l = p.Even(d, all / count); Facet[] f = new Facet[l.P.Count - 1]; for (int i = 0; i < f.Length; i++) { Vec a = l.At(i, d, y), b = l.At(i + 1, d, y); f[i].Mid = (a + b) * .5; f[i].N = Norm(a, b); f[i].Wide = (b - a).Length; } return f; }
        /// <summary>A long box for a board: dark matte front with a light frame round it. mid: the middle of its front.</summary>
        protected void Box(Vec mid, Vec n, double wide, double high, double deep, int face, int frame)
        {
            Vec x = RightOf(n); Still.Ink(face, 55); Slab(Still, mid - n * (deep / 2), x * (wide / 2), Up * (high / 2), n * (deep / 2)); if (frame < 0) return; Still.Ink(frame, 47); foreach (int s in new int[] { -1, 1 }) { Slab(Still, mid + Up * (s * (high / 2 + .35)) - n * (deep / 2 - .3), x * (wide / 2 + .7), Up * .4, n * (deep / 2 + .1)); Slab(Still, mid + x * (s * (wide / 2 + .35)) - n * (deep / 2 - .3), x * .4, Up * (high / 2), n * (deep / 2 + .1)); }
        }
        /// <summary>The concrete base of a long board, from the deck behind it up to its lower edge.</summary>
        protected void Plinth(Vec mid, Vec n, double wide, double y0, double y1, int rgb) { Still.Ink(rgb, 44); Slab(Still, new Vec(mid.X, (y0 + y1) / 2, mid.Z) - n * 3, RightOf(n) * (wide / 2), Up * ((y1 - y0) / 2), n * 2.2); }
        /// <summary>A blank painted panel with its frame.</summary>
        protected void Panel(Vec mid, Vec n, double wide, double high, int rgb, int frame) { Box(mid, n, wide, high, 1.6, rgb, frame); }
    }
}

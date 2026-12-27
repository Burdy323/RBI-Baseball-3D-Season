using System;
using System.Collections.Generic;
using RbiSeason.App;
using RbiSeason.Game;

namespace RbiSeason.Parks
{
    /// <summary>What Shea, Cleveland, Milwaukee and Arlington share: a line of stands of their own, cars that keep clear of the park, steelwork, relief pictures and things that move.</summary>
    abstract class OpenModel : ParkModel
    {
        protected OpenModel(Render r) : base(r) { }

        /// <summary>Own things on or above the seats beside the lines and behind home: like the kit's roofs and lamps they are left out for the field camera, which looks at their backs.</summary>
        readonly Shape above = new Shape(); Model high;
        /// <summary>Moves everything added to Still since it had n numbers to these things.</summary>
        protected void Raise(int n)
        {
            int k = Still.N - n; if (above.V.Length < above.N + k) Array.Resize(ref above.V, (above.N + k) * 2); Array.Copy(Still.V, n, above.V, above.N, k); above.N += k; Still.N = n;
        }
        public override void Add(Shot s, GameState g)
        {
            base.Add(s, g); Lens l = s.Lens; if (l.Parallel || l.Reach < 50 || above.N == 0) return; if (high == null) high = above.Done(); if (l.Eye.Z > SideZ + 1 || Modern.TestLook0 != null && l.Eye.Length < 2000) s.Items.Add(new Item(high));
        }

        /// <summary>How far the low foul wall has climbed to the outfield wall in this direction (0..1), as the kit's FoulSeats counts it.</summary>
        protected double Climb(double a)
        {
            while (a > 180) a -= 360; Vec[] c = Corners(); double a0 = Math.Atan2(c[0].X, c[0].Z) * 180 / Math.PI, a1 = Math.Atan2(c[c.Length - 1].X, c[c.Length - 1].Z) * 180 / Math.PI; if (a >= a0 && a <= a1) return 1;
            Vec d, e = a < 0 ? c[0] : c[c.Length - 1]; double k = Math.Max(0, 1 - (Foot(a, out d) - e).Length / 46); return k * k * (3 - 2 * k);
        }
        /// <summary>A place on the right-hand foul wall, t 0 behind home .. 1 at the outfield corner; s -1: the left one.</summary>
        protected Vec Side(int s, double t) { Vec[] c = Corners(); Vec e = s < 0 ? c[0] : c[c.Length - 1]; return Vec.Mix(new Vec(s * SideX, 0, SideZ), e, t); }
        protected static Vec SideWay(int s) { return new Vec(s * SideDir.X, 0, SideDir.Z); }
        protected static Vec SideBack(int s) { return new Vec(s * SideOut.X, 0, SideOut.Z); }
        /// <summary>Direction of the corner where the outfield wall meets the foul wall (s -1 left, 1 right), a little beyond the pole.</summary>
        protected double Turn(int s) { Vec[] c = Corners(); Vec e = s < 0 ? c[0] : c[c.Length - 1]; return Math.Atan2(e.X, e.Z) * 180 / Math.PI; }
        /// <summary>A place on a line at a share of its length (0..1), feet behind it.</summary>
        protected static Vec End(Line l, bool last, double d, double y) { return l.At(last ? l.P.Count - 1 : 0, d, y); }
        /// <summary>Feet behind the outfield wall as seen from home.</summary>
        protected double Behind0(Vec p) { Vec d; double a = Math.Atan2(p.X, p.Z) * 180 / Math.PI; if (Math.Abs(a) > 60) return -1; Vec f = Foot(a, out d); return new Vec(p.X, 0, p.Z).Length - f.Length; }

        static readonly int[] Paint0 = { 0xC23B32, 0x2F62B0, 0xEDE9DC, 0x7F9095, 0x3E7D5C, 0xD9A83E, 0x6A4438, 0xCDD2D5, 0x2B4670, 0xA8714A, 0xF4F0E6, 0x93313A, 0x5C8FC4 };
        /// <summary>A car park from corner to corner (feet, x and z): its asphalt, and cars only where clear says so.</summary>
        protected void Lot(double x0, double z0, double x1, double z1, double full, int rgb, double y, Func<Vec, bool> clear)
        {
            if (rgb >= 0) { Far.Ink(rgb, 82); Vec[] c = { new Vec(x0, y, z0), new Vec(x1, y, z0), new Vec(x1, y, z1), new Vec(x0, y, z1) }; double[] u = { 0, x1 - x0, x1 - x0, 0 }, v = { 0, 0, z1 - z0, z1 - z0 }; foreach (int i in new int[] { 0, 1, 2, 0, 2, 3 }) Far.Vertex(c[i], Up, u[i], v[i]); }
            Random q = new Random((int)(x0 * 3 + z0 * 7 + x1)); for (double b = 0; b + 21 <= z1 - z0; b += 62) foreach (double at in new double[] { 12, 50 }) if (b + at + 9 <= z1 - z0) for (double s = 4.5; s < x1 - x0; s += 9) { bool there = q.NextDouble() < full; int k = q.Next(Paint0.Length), turn = q.Next(2) * 180; double off = q.NextDouble() * 1.4 - .7; Vec p = new Vec(x0 + s, y, z0 + b + at + off); if (there && clear(p)) Put(Leaf.Car, p, 1, Paint0[k], turn); }
        }

        /// <summary>A frame of steel between two feet: posts, beams and crosses, high feet high in so many storeys.</summary>
        protected static void Truss(Shape g, Vec a, Vec b, double y0, double y1, int bays, int floors, double thick, bool cross)
        {
            for (int i = 0; i <= bays; i++) { Vec p = Vec.Mix(a, b, i / (double)bays); Beam(g, new Vec(p.X, y0, p.Z), new Vec(p.X, y1, p.Z), thick, 5); }
            for (int j = 0; j <= floors; j++) { double y = y0 + (y1 - y0) * j / floors; if (j > 0) Beam(g, new Vec(a.X, y, a.Z), new Vec(b.X, y, b.Z), thick * .8, 5); if (j == floors || !cross) continue; double u = y0 + (y1 - y0) * (j + 1) / floors; for (int i = 0; i < bays; i++) { Vec p = Vec.Mix(a, b, i / (double)bays), q = Vec.Mix(a, b, (i + 1.0) / bays); Beam(g, new Vec(p.X, y, p.Z), new Vec(q.X, u, q.Z), thick * .55, 4); Beam(g, new Vec(q.X, y, q.Z), new Vec(p.X, u, p.Z), thick * .55, 4); } }
        }
        /// <summary>A steel mast that grows narrower towards its top: four legs with crosses.</summary>
        protected static void Pylon(Shape g, Vec foot, double w0, double w1, double y1, int steps, double thick)
        {
            Vec[] o = { new Vec(-1, 0, -1), new Vec(1, 0, -1), new Vec(1, 0, 1), new Vec(-1, 0, 1) }; for (int k = 0; k < steps; k++) { double t0 = k / (double)steps, t1 = (k + 1.0) / steps, a = w0 + (w1 - w0) * t0, b = w0 + (w1 - w0) * t1; for (int j = 0; j < 4; j++) { Vec p = foot + o[j] * (a / 2) + Up * (y1 * t0), q = foot + o[j] * (b / 2) + Up * (y1 * t1), p2 = foot + o[(j + 1) % 4] * (a / 2) + Up * (y1 * t0), q2 = foot + o[(j + 1) % 4] * (b / 2) + Up * (y1 * t1); Beam(g, p, q, thick, 5); Beam(g, p, q2, thick * .55, 4); Beam(g, p2, q, thick * .55, 4); Beam(g, q, q2, thick * .6, 4); } }
        }
        /// <summary>A round disc or oval as corners for Plate.</summary>
        protected static double[] Disc(double x, double y, double rx, double ry, int n) { double[] o = new double[n * 2]; for (int i = 0; i < n; i++) { o[i * 2] = x + Math.Cos(i * 2 * Math.PI / n) * rx; o[i * 2 + 1] = y + Math.Sin(i * 2 * Math.PI / n) * ry; } return o; }
        /// <summary>A rectangle as corners for Plate.</summary>
        protected static double[] Box(double x0, double y0, double x1, double y1) { return new double[] { x0, y0, x1, y0, x1, y1, x0, y1 }; }

        /// <summary>A long building along a line from depth d0 to d1 and height y0 to y1: its front in layers (coats from below to above), sides, back and a flat roof.</summary>
        protected void Range(Line line, double from, double to, double d0, double d1, double y0, double y1, int wall, int roof, params Coat[] coats)
        {
            WallAt(line, from, to, d0, y0, y1, -1, coats); Line l = line.Part(from, to); int n = l.P.Count; if (n < 2) return; for (int i = 0; i + 1 < n; i++) { Vec a = l.At(i, d0 + .2, y1), b = l.At(i + 1, d0 + .2, y1), c = l.At(i + 1, d1, y1), e = l.At(i, d1, y1); Still.Ink(roof, 75); Still.Quad(a + Up * .06, b + Up * .06, c + Up * .06, e + Up * .06, Up); Still.Ink(wall, 47); Fence(Still, new Vec(c.X, 0, c.Z), new Vec(e.X, 0, e.Z), y0, y1 + .06, y1 + .06, (l.Out[i] + l.Out[i + 1]).Unit, 0); if (y0 > 1) Still.Quad(l.At(i, d0, y0), l.At(i + 1, d0, y0), l.At(i + 1, d1, y0), l.At(i, d1, y0), -Up); }
            foreach (int i in new int[] { 0, n - 1 }) { Vec w = (l.At(i == 0 ? 1 : n - 2, d0) - l.At(i, d0)).Unit * -1, o = w * .06; Still.Ink(wall, 47); Still.Quad(l.At(i, d0, y0) + o, l.At(i, d1, y0) + o, l.At(i, d1, y1 + .06) + o, l.At(i, d0, y1 + .06) + o, new Vec(w.X, 0, w.Z).Unit); }
        }

        /// <summary>Where a flat board of this width stands before a curved wall (line, depth) without cutting into it: its middle on the ground, and the way it looks.</summary>
        protected static Vec Chord(Line line, double angle, double d, double wide, out Vec n)
        {
            Line l = line.Part(angle - 16, angle + 16).Even(d, 1); int m = 0, last = 0; for (int i = 0; i < l.P.Count; i++) if (Math.Abs(l.A[i] - angle) < Math.Abs(l.A[m] - angle) - 1e-4) m = last = i; else if (Math.Abs(l.A[i] - angle) < Math.Abs(l.A[m] - angle) + 1e-4) last = i; m = (m + last) / 2; int h = (int)Math.Ceiling(wide / 2) + 1; Vec a = l.At(Math.Max(0, m - h), d, 0), b = l.At(Math.Min(l.P.Count - 1, m + h), d, 0); n = Norm(a, b); double most = 0; for (int i = Math.Max(0, m - h); i <= Math.Min(l.P.Count - 1, m + h); i++) most = Math.Max(most, Vec.Dot(l.At(i, d, 0) - a, n)); return (a + b) * .5 + n * most;
        }

        /// <summary>The front of an upper deck (its front edge at depth d and height y) with its coloured band: one piece without gaps at the bends. Left out for the field camera.</summary>
        protected void Band(Line line, double from, double to, double d, double y, double high, int rgb, int face, Func<double, double> lift)
        {
            int n0 = Still.N; Line l = line.Part(from, to); for (int i = 0; i + 1 < l.P.Count; i++) { double h0 = y + (lift == null ? 0 : lift(l.A[i])), h1 = y + (lift == null ? 0 : lift(l.A[i + 1])); Vec a = l.At(i, d - .5, h0), b = l.At(i + 1, d - .5, h1); if ((b - a).Length < .02) continue; double[] cut = { -high, -high * .78, -high * .22, 1.2 }; for (int k = 0; k < 3; k++) { Still.Ink(k == 1 ? rgb : face, 47); Still.Quad(a + Up * cut[k], b + Up * cut[k], b + Up * cut[k + 1], a + Up * cut[k + 1], -(l.Out[i] + l.Out[i + 1]).Unit); } } Raise(n0);
        }

        /// <summary>A light ceiling under a flat roof of the kit (the same numbers), whose own underside is almost black in its shade. Left out for the field camera like the roof.</summary>
        protected void Ceiling(Line line, double from, double to, double d0, double d1, double y0, double y1, int rgb)
        {
            int n0 = Still.N; Line l = line.Part(from, to); Still.Ink(rgb, 47); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d0 + .1, y0 - 2.42), b = l.At(i + 1, d0 + .1, y0 - 2.42); if ((b - a).Length < .02) continue; Still.Quad(a, b, l.At(i + 1, d1 - .1, y1 - .74), l.At(i, d1 - .1, y1 - .74), (Up * -.35 - (l.Out[i] + l.Out[i + 1]).Unit).Unit); } Raise(n0);
        }

        /// <summary>Whether the kit leaves this place out for the field camera because it would hide the field (the same rule).</summary>
        bool Before(Vec p) { double c = Math.Abs(Corners()[0].X), x = Math.Abs(p.X), front = x <= 45.9 ? -89.3 : -89.3 + (x - 45.9) * 239.3 / 122.9; if (x > c) return false; return p.Y > 24 && p.Z < front && x < 112 || p.Z < front && p.Z + p.Y * Sight.Cos / Sight.Sin > front + 7; }

        /// <summary>Openings and ledges on the outer wall of a stand, which the field camera sees from behind: d and top: rear edge of its last row, back: height of the wall behind it; floors: heights of the ledges, each with a row of dark openings above it.</summary>
        protected void Outer(Line line, double from, double to, double d, double top, double back, double step, double wide, double high, int dark, int ledge, params double[] floors)
        {
            Line l = line.Part(from, to); double run = 0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, 0) + l.Out[i].Unit * 1.45, b = l.At(i + 1, d, 0) + l.Out[i + 1].Unit * 1.45, w = (b - a).Unit, o = (l.Out[i] + l.Out[i + 1]).Unit; double len = (b - a).Length; if (len < .02) continue; int n0 = Still.N; bool hid = Before(l.At(i, d, top + back)) || Before(l.At(i + 1, d, top + back)); foreach (double y in floors)
                {
                    Still.Ink(ledge, 47); Still.Quad(a + o * .5 + Up * (y - 1.3), b + o * .5 + Up * (y - 1.3), b + o * .5 + Up * y, a + o * .5 + Up * y, o); Still.Quad(a + Up * y, b + Up * y, b + o * .5 + Up * y, a + o * .5 + Up * y, Up);
                    for (int k = (int)Math.Floor(run / step); k * step < run + len; k++) { double x0 = Math.Max(0, k * step + (step - wide) / 2 - run), x1 = Math.Min(len, k * step + (step + wide) / 2 - run); if (x1 - x0 < .3) continue; Still.Ink(dark, 47); Still.Quad(a + w * x0 + o * .16 + Up * (y + 1.6), a + w * x1 + o * .16 + Up * (y + 1.6), a + w * x1 + o * .16 + Up * (y + 1.6 + high), a + w * x0 + o * .16 + Up * (y + 1.6 + high), o); }
                }
                if (hid) { Wrap(Still, n0); Raise(n0); } run += len;
            }
        }
        /// <summary>Doors with light frames and a coloured strip over them in the rear wall of a walk, as one sees them from the field between two decks: d: depth of the wall, y: height of the walk.</summary>
        protected void Doors(Line line, double from, double to, double d, double y, double step, double wide, double high, int dark, int frame, int strip)
        {
            int n0 = Still.N; Line l = line.Part(from, to); double run = 0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), w = (b - a).Unit, o = -(l.Out[i] + l.Out[i + 1]).Unit; double len = (b - a).Length; if (len < .02) continue; Still.Ink(strip, 47); Still.Quad(a + o * .1 + Up * (high + 1), b + o * .1 + Up * (high + 1), b + o * .1 + Up * (high + 2.4), a + o * .1 + Up * (high + 2.4), o);
                for (int k = (int)Math.Floor(run / step); k * step < run + len; k++) for (int j = 0; j < 2; j++) { double e = j == 0 ? .7 : 0, x0 = Math.Max(0, k * step + (step - wide) / 2 - e - run), x1 = Math.Min(len, k * step + (step + wide) / 2 + e - run); if (x1 - x0 < .3) continue; Vec q = o * (.2 + j * .14); Still.Ink(j == 0 ? frame : dark, 47); Still.Quad(a + w * x0 + q, a + w * x1 + q, a + w * x1 + q + Up * (high + e), a + w * x0 + q + Up * (high + e), o); } run += len;
            }
            Raise(n0);
        }

        /// <summary>Things that move: a model of its own, where it is, and whether it throws a shadow.</summary>
        protected void Show(Shot s, Model m, Vec at, double yaw, double scale) { Item i = new Item(m, Mat.Mul(Mat.Move(at), Mat.Mul(Mat.Yaw(yaw), Mat.Scale(scale, scale, scale)))); i.Shadow = false; s.Items.Add(i); }
    }
}

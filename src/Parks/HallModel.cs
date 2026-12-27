using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>
    /// For parks with a roof over the field (the three domes, the ring of Montreal): things that hang under the roof are left out when the camera looks down from above it. With loudspeakers on wires, a round wall of private boxes, pictures of lamps and the way a vault curves.
    /// </summary>
    abstract class HallModel : ParkModel
    {
        /// <summary>What hangs over the field. HungLow: a camera higher than this does not see it. HungShade: it throws a shadow when the camera looks at the board; nearer cameras work out shadows for a small box only, whose edge would cut the shadow of a roof on the field.</summary>
        protected readonly Shape Hung = new Shape(); protected double HungLow = 70; protected bool HungShade; Model hung; static Model last, lastFold; readonly Shape fold = new Shape(); Model folded; int kitFold;
        protected HallModel(Render r) : base(r) { }
        protected abstract void Stand();
        protected sealed override void Build() { Stand(); if (last != null) last.Mesh.Dispose(); hung = last = Hung.N > 0 ? Hung.Done() : null; if (lastFold != null) lastFold.Mesh.Dispose(); folded = lastFold = fold.N > 0 ? fold.Done() : null; }
        public override void Add(Shot s, GameState g) { base.Add(s, g); Lens l = s.Lens; if (folded != null && (Modern.TestLook0 == null || l.Eye.Length > 2000)) foreach (Item i in s.Items) if (i.Model != null && !i.Shadow && !i.Net && i.Model.Mesh.Count == kitFold) i.Model = folded; if (hung == null || l.Parallel || l.Reach < 50 || l.Eye.Y > HungLow && !(Modern.TestLook0 != null && HungShade && l.Eye.Length < 2000)) return; Still(s, hung, HungShade && l.Focus.Z > 250 && l.Eye.Z > 20); }

        /// <summary>
        /// Dome, and its roof folded outwards for the field camera. The kit folds it out all the way round; behind home it then lies over the plate and over every pop fly there. Here it begins behind the last row that can be seen from above (rows: how far behind the low wall that is, in feet as the camera sees them).
        /// The kit's own one is known by its number of corners and exchanged; should the kit leave out that part itself one day, the number is another one and nothing is exchanged.
        /// </summary>
        protected void Hall(Line ring, double d, double y, double top, Shell kind, int rgb, int ribs, double light, double rows)
        {
            Dome(ring, d, y, top, kind, rgb, ribs, light); int n = ring.P.Count; kitFold = (n - 1) * 24; double all = 0, run = 0; for (int i = 0; i + 1 < n; i++) all += (ring.At(i + 1, d) - ring.At(i, d)).Length; double[] e = new double[n]; for (int i = 0; i < n; i++) { e[i] = d; while (e[i] < d + 200 && Covers(ring.At(i, e[i], y), rows)) e[i] += 3; } fold.Ink(Mul(rgb, .96), kind == Shell.Ribs ? 91 : kind == Shell.Skylights ? 92 : 93);
            for (int i = 0; i + 1 < n; i++) { double u0 = run / all * ribs; run += (ring.At(i + 1, d) - ring.At(i, d)).Length; double u1 = run / all * ribs; for (int k = 0; k < 4; k++) { double f0 = y - k * k * 1.6, f1 = y - (k + 1) * (k + 1) * 1.6, t0 = k / 6.0, t1 = (k + 1) / 6.0; Vec a = ring.At(i, e[i] + k * 32, f0), b = ring.At(i + 1, e[i + 1] + k * 32, f0), c = ring.At(i + 1, e[i + 1] + k * 32 + 32, f1), p = ring.At(i, e[i] + k * 32 + 32, f1), o = (Up * 3 + ring.Out[i]).Unit; fold.Vertex(a, o, u0, t0); fold.Vertex(b, o, u1, t0); fold.Vertex(c, o, u1, t1); fold.Vertex(a, o, u0, t0); fold.Vertex(c, o, u1, t1); fold.Vertex(p, o, u0, t1); } }
        }
        /// <summary>Takes what was drawn into Still since that moment (from = Still.N then) over to the things that the field camera does not see.</summary>
        protected void Below(int from) { int n = Still.N - from; while (Hung.N + n > Hung.V.Length) Array.Resize(ref Hung.V, Hung.V.Length * 2); Array.Copy(Still.V, from, Hung.V, Hung.N, n); Hung.N += n; Still.N = from; }
        /// <summary>Does this place, seen by the field camera, lie before the field or before the low rows behind home?</summary>
        protected bool Covers(Vec p, double rows) { Vec[] w = Corners(); if (p.X < w[0].X || p.X > w[w.Length - 1].X) return false; double front = (G.Front(p.X / Sight.FeetX + Sight.HomeX) - Sight.HomeY) * Sight.FeetZ; return p.Z < front && p.Z + p.Y * Sight.Cos / Sight.Sin > front - rows; }

        /// <summary>A plate of concrete that is seen from below: evenly lit, as under a dome.</summary>
        protected static void Under(Shape g, Vec a, Vec b, Vec c, Vec d, Vec n, int rgb) { g.Ink(rgb, 91); g.Vertex(a, n, .25, .055); g.Vertex(b, n, .25, .055); g.Vertex(c, n, .25, .055); g.Vertex(a, n, .25, .055); g.Vertex(c, n, .25, .055); g.Vertex(d, n, .25, .055); }

        /// <summary>A place on the vault that Dome draws over a line: u once round (0..1), t from the foot (0) to the middle (1); drop: so many feet below it.</summary>
        protected static Vec Vault(Line ring, double d, double y, double top, double u, double t, double drop)
        {
            int n = ring.P.Count; Vec mid = new Vec(); double all = 0; for (int i = 0; i + 1 < n; i++) { mid = mid + ring.At(i, d) * (1.0 / (n - 1)); all += (ring.At(i + 1, d) - ring.At(i, d)).Length; } mid.Y = 0; u = (u - Math.Floor(u)) * all; int k = 0; for (; k + 2 < n; k++) { double l = (ring.At(k + 1, d) - ring.At(k, d)).Length; if (u <= l) break; u -= l; }
            double len = (ring.At(k + 1, d) - ring.At(k, d)).Length; Vec p = Vec.Mix(ring.At(k, d), ring.At(k + 1, d), len < .01 ? 0 : Math.Min(1, u / len)); double a = t * Math.PI / 2; Vec q = mid + (new Vec(p.X, 0, p.Z) - mid) * (t >= 1 ? 0 : Math.Pow(Math.Cos(a), .8) * (1 - drop / 300)); q.Y = (float)(y + (top - y) * Math.Pow(Math.Sin(a), .9) - drop); return q;
        }

        /// <summary>A loudspeaker on two wires: a dark box with a pale cone that looks down at the seats behind home; high: where the wires end.</summary>
        protected void Speaker(Vec p, double size, double high)
        {
            Vec n = Home(p), x = RightOf(n), tilt = (n - Up * .45).Unit, y = Vec.Cross(tilt, x).Unit; if (y.Y < 0) y = -y; Hung.Ink(0x2B2F35, 55); Slab(Hung, p, x * size, y * size, tilt * (size * .7)); Vec f = p + tilt * (size * .72);
            for (int ring = 0; ring < 3; ring++) { double r = size * (ring == 0 ? .84 : ring == 1 ? .62 : .24); Hung.Ink(ring == 1 ? 0x4B5057 : 0xE9E7DE, 47); f = f + tilt * .06; for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8, b = a + Math.PI / 8; Hung.Tri(f, f + (x * Math.Cos(a) + y * Math.Sin(a)) * r, f + (x * Math.Cos(b) + y * Math.Sin(b)) * r, tilt); } }
            Hung.Ink(0x5A6066, 47); foreach (int s in new int[] { -1, 1 }) { Vec q = p + x * (s * size * .8) + y * size; Beam(Hung, q, new Vec(q.X, high, q.Z), .16, 4); }
        }

        /// <summary>A picture of lamps on a board: characters from above to below, each a lamp; # in the first colour, o in the second. step: feet from lamp to lamp.</summary>
        protected void Bulbs(Vec mid, Vec n, double step, string[] rows, int rgb, int rgb2) { Vec x = RightOf(n); for (int j = 0; j < rows.Length; j++) for (int i = 0; i < rows[j].Length; i++) if (rows[j][i] != '.' && rows[j][i] != ' ') Bulb(mid + x * ((i - (rows[j].Length - 1) / 2.0) * step) + Up * (((rows.Length - 1) / 2.0 - j) * step), n, step * .42, rows[j][i] == '#' ? rgb : rgb2); }
        /// <summary>One lamp: a little bright disc of six corners.</summary>
        protected void Bulb(Vec p, Vec n, double r, int rgb) { Vec x = RightOf(n); Thin.Ink(rgb, 52); Vec[] c = new Vec[6]; for (int i = 0; i < 6; i++) c[i] = p + x * (Math.Cos(i * Math.PI / 3) * r) + Up * (Math.Sin(i * Math.PI / 3) * r); for (int i = 1; i < 5; i++) Thin.Tri(c[0], c[i], c[i + 1], n); }

        /// <summary>A ring of private boxes under the roof: a light wall with a row of dark panes, one every step feet; where it would hide the field from above, the field camera does not see it.</summary>
        protected void Boxes(Line line, double from, double to, double d, double y0, double y1, double step, int wall, int pane)
        {
            Line l = line.Part(from, to).Even(d, step); double h = y1 - y0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Shape g = Covers(l.At(i, d, y1), 17) ? Hung : Still; Vec a = l.At(i, d, y0), b = l.At(i + 1, d, y0), n = Norm(a, b), t = Up * h, p = Vec.Mix(a, b, .1) + n * .12 + Up * (h * .28), q = Vec.Mix(a, b, .9) + n * .12 + Up * (h * .28), v = Up * (h * .46); g.Ink(wall, 47); g.Quad(a, b, b + t, a + t, n); g.Ink(pane, 55); g.Quad(p, q, q + v, p + v, n); g.Ink(Mul(wall, .8), 47); g.Quad(p + n * .5 - Up * .3, q + n * .5 - Up * .3, q + n * .5, p + n * .5, n); g.Quad(p + n * .5, q + n * .5, q, p, Up);
            }
        }

        /// <summary>A white or coloured board with a word on the front edge of a deck: angle, depth and height of its middle, half its width.</summary>
        protected void Plaque(Line line, double angle, double d, double y, double half, double high, string text, int rgb, int ink) { Vec a = On(line, angle - .8, d, y), b = On(line, angle + .8, d, y), n = Norm(a, b), m = (a + b) * .5 + n * .3; Still.Ink(rgb, 47); Slab(Still, m, RightOf(n) * half, Up * (high * .72), n * .25); if (text != null) Letters(m + n * .34, n, high, text, ink); }
    }
}

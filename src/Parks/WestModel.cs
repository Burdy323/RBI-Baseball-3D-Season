using System;
using RbiSeason.App;
using RbiSeason.Game;

namespace RbiSeason.Parks
{
    /// <summary>What the four ballparks of California share: a line round the field that moves away from the wall by direction, hills one can plant on, tall palms and gum trees, streaks of fog.</summary>
    abstract class WestModel : ParkModel
    {
        protected const int Amber = 0xFFB13B, Board0 = 0x1E242A;
        protected WestModel(Render r) : base(r) { }

        /// <summary>Roofs, rims and lamps over the outfield stands that the field camera, which looks down on them from far behind home, would show cut off at the corners: they are left out of its picture as the kit does beside the lines.</summary>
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

        /// <summary>A light lining under a roof or behind the last row, through these depths and heights: the kit's own undersides are almost black in their shade. Seen from the field only.</summary>
        protected void Lining(Line line, double from, double to, int rgb, params double[] dy)
        {
            int n0 = Still.N; Line l = line.Part(from, to); Still.Ink(rgb, 47); for (int i = 0; i + 1 < l.P.Count; i++) for (int k = 0; k + 3 < dy.Length; k += 2) { Vec a = l.At(i, dy[k], dy[k + 1]), b = l.At(i + 1, dy[k], dy[k + 1]); if ((b - a).Length < .02) continue; Still.Quad(a, b, l.At(i + 1, dy[k + 2], dy[k + 3]), l.At(i, dy[k + 2], dy[k + 3]), (Up * .15 - (l.Out[i] + l.Out[i + 1]).Unit).Unit); } Raise(n0);
        }

        /// <summary>A roof of folded metal whose folds stay equally wide in front and equally wide behind, also where the wall below turns a corner; posts at depth post from height foot.</summary>
        protected void Zigzag(Line line, double from, double to, double d0, double d1, double y0, double y1, double step, double wave, int rgb, int edge, double post, double foot)
        {
            Line l = line.Part(from, to); double[] len = new double[3], at = { d0, d1, post }; for (int k = 0; k < 3; k++) for (int i = 0; i + 1 < l.P.Count; i++) len[k] += (l.At(i + 1, at[k]) - l.At(i, at[k])).Length; int n = 2 * (int)Math.Round((len[0] + len[1]) / 2 / step); Line f = l.Even(d0, len[0] / n), r = l.Even(d1, len[1] / n), q = l.Even(post, len[2] / n); double run = 0;
            for (int i = 0; i < n && i + 1 < f.P.Count && i + 1 < r.P.Count; i++)
            {
                double u0 = i % 2 * wave, u1 = (i + 1) % 2 * wave; Vec a = f.At(i, d0, y0 + u0), b = f.At(i + 1, d0, y0 + u1), c = r.At(i + 1, d1, y1 + u1), e = r.At(i, d1, y1 + u0), o = (f.Out[i] + f.Out[i + 1]).Unit, th = Up * 1.3, m = Vec.Cross(e - a, b - a).Unit; if (m.Y < 0) m = -m; double w = (c - e).Length;
                Still.Ink(rgb, 47); Strip(Still, a, b, c, e, m, run, w); run += w; Still.Ink(Mul(edge, .86), 47); Still.Quad(a - th, b - th, c - Up * .6, e - Up * .6, (Up * -.35 - o).Unit); Still.Ink(edge, 47); Still.Quad(a - th, b - th, b, a, -o); Still.Quad(e - Up * .6, c - Up * .6, c, e, o);
                if (i == 0) Still.Quad(a - th, e - Up * .6, e, a, (a - b).Unit); if (i == n - 1) Still.Quad(b - th, c - Up * .6, c, b, (b - a).Unit);
            }
            for (int i = 0; i <= n && i < q.P.Count; i += 2) { double t = (post - d0) / (d1 - d0); Vec p = q.At(i, post, foot); Beam(Still, p, new Vec(p.X, y0 + (y1 - y0) * t - .4, p.Z), .5, 6); }
        }

        /// <summary>The line of all walls moved outwards: by(direction -180..180, place on the wall, way outwards) gives the depth.</summary>
        protected Line Shifted(Func<double, Vec, Vec, double> by)
        {
            Line w = Walls, l = new Line(); l.Closed = true; for (int i = 0; i < w.P.Count; i++) { double a = w.A[i]; while (a > 180) a -= 360; while (a < -180) a += 360; l.Add(w.At(i, by(a, w.P[i], w.Out[i])), w.Out[i]); } return l;
        }

        /// <summary>Height of rounded hills at a place: from their foot (feet from home) smoothly up to the ridge and down again behind it; -1 in front of them and behind them, where nothing is built any more. rough: gullies and shoulders, 0 none.</summary>
        protected static double Roll(Vec p, double feet, double deep, Func<double, double> ridge, double rough = 0)
        {
            double a = Math.Atan2(p.X, p.Z) * 180 / Math.PI, f = (Math.Sqrt(p.X * p.X + p.Z * p.Z) - feet) / deep; if (f <= 0 || f >= 1.3) return -1; double g = f > 1 ? 2 - f : f, w = g * g * (3 - 2 * g), h = Math.Max(0, ridge(a)); if (rough > 0) w *= 1 + rough * (1 - g) * (Math.Sin(a * 1.25 + f * 3) + .6 * Math.Sin(a * 2.7 - f * 5 + 1)); return h * w - 1;
        }
        /// <summary>Hills without edges between two directions, as high as Roll says, so that trees and houses can stand on them. material: 81 grass and dry land, 97 rock. soft: over so many degrees both ends run out into the plain.</summary>
        protected void Rolling(double from, double to, double feet, double deep, Func<double, double> ridge, int rgb, int material, double rough = 0, double soft = 0)
        {
            if (soft > 0) { Func<double, double> full = ridge; ridge = a => { double e = Math.Max(0, Math.Min(1, Math.Min(a - from, to - a) / soft)); return full(a) * e * e * (3 - 2 * e); }; }
            int n = (int)Math.Ceiling((to - from) / 1.5); const int K = 11; Vec[,] p = new Vec[n + 1, K + 1], o = new Vec[n + 1, K + 1]; for (int i = 0; i <= n; i++) for (int k = 0; k <= K; k++) { Vec q = At(from + (to - from) * i / n, feet + deep * (.001 + 1.3 * k / K), 0); q.Y = (float)(Roll(q, feet, deep, ridge, rough) - (soft > 0 ? feet / 400 : 0)); const double E = 7; double e = Roll(q + new Vec(E, 0, 0), feet, deep, ridge, rough) - Roll(q - new Vec(E, 0, 0), feet, deep, ridge, rough), v = Roll(q + new Vec(0, 0, E), feet, deep, ridge, rough) - Roll(q - new Vec(0, 0, E), feet, deep, ridge, rough); p[i, k] = q; o[i, k] = new Vec(-e, 2 * E, -v).Unit; }
            Far.Ink(rgb, material); for (int i = 0; i < n; i++) for (int k = 0; k < K; k++) foreach (int c in new int[] { 0, 1, 2, 0, 2, 3 }) { int x = i + (c == 1 || c == 2 ? 1 : 0), y = k + (c > 1 ? 1 : 0); Far.Vertex(p[x, y], o[x, y], x, y); }
        }

        /// <summary>Banked earth outside the stands: along a line through these depths and heights (d0, y0, d1, y1 ...), a colour and a material for every strip. Behind home it stays so low that it hides nothing from the field camera.</summary>
        protected void Mound(Line line, double from, double to, double[] dy, int[] look, double side = 130)
        {
            Banked = 100; Line l = line.Part(from, to); for (int k = 0; k + 3 < dy.Length; k += 2) { Still.Ink(look[k], look[k + 1]); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = Low(l.At(i, dy[k], dy[k + 1])), b = Low(l.At(i + 1, dy[k], dy[k + 1])), c = Low(l.At(i + 1, dy[k + 2], dy[k + 3])), e = Low(l.At(i, dy[k + 2], dy[k + 3])), n = Vec.Cross(e - a, b - a).Unit; if (n.Y < 0) n = -n; Still.Quad(a, b, c, e, n); } }
            // both ends run out into the land in a soft round shoulder
            const int N = 9, M = 8; double most = 1, last = dy[dy.Length - 2]; for (int k = 1; k < dy.Length; k += 2) most = Math.Max(most, dy[k]); foreach (int i in new int[] { 0, l.P.Count - 1 })
            {
                Vec w = (l.At(i, dy[0]) - l.At(i == 0 ? 1 : i - 1, dy[0])).Unit * side; Vec[,] g = new Vec[N + 1, M + 1]; for (int j = 0; j <= N; j++)
                {
                    double d = dy[0] + (last - dy[0]) * j / N, h = dy[1]; for (int k = 0; k + 3 < dy.Length; k += 2) if (d >= dy[k]) h = dy[k + 1] + (dy[k + 3] - dy[k + 1]) * Math.Min(1, (d - dy[k]) / (dy[k + 2] - dy[k])); for (int m = 0; m <= M; m++) { double x = m / (double)M, s = 1 - x * x * (3 - 2 * x); g[j, m] = l.At(i, d, -.8 + (h + .8) * s) + w * (x * (.4 + .6 * Math.Max(0, h) / most)); }
                }
                Still.Ink(look[0], 81); for (int j = 0; j < N; j++) for (int m = 0; m < M; m++) foreach (int c in new int[] { 0, 1, 2, 0, 2, 3 }) { int x = j + (c == 1 || c == 2 ? 1 : 0), y = m + (c > 1 ? 1 : 0); Vec o = Vec.Cross(g[Math.Min(N, x + 1), y] - g[Math.Max(0, x - 1), y], g[x, Math.Min(M, y + 1)] - g[x, Math.Max(0, y - 1)]).Unit; if (o.Y < 0) o = -o; Still.Vertex(g[x, y], o, g[x, y].X, g[x, y].Z); }
            }
        }
        /// <summary>The same place, lowered if the field camera would see it in front of the field.</summary>
        protected Vec Low(Vec p) { double x = Math.Abs(p.X); if (x > Math.Abs(Corners()[0].X)) return p; double front = x <= 45.9 ? -89.3 : -89.3 + (x - 45.9) * 239.3 / 122.9; p.Y = (float)Math.Min(p.Y, Math.Max(-.5, (front + 4 - p.Z) * Sight.Sin / Sight.Cos)); return p; }
        /// <summary>A tall, slender fan palm.</summary>
        protected void TallPalm(Vec p, double high, double size) { double y = high - size * 4.6; if (y > 0) { Far.Ink(0x6B4A30, 47); Far.Tube(new Vec[] { p - Up, p + Up * (y + 1) }, new double[] { size * .2, size * .165 }, 7); p = p + Up * y; } Put(Leaf.Palm, p, size, 0x4E8F3F, p.X * 7 + p.Z * 3); }

        /// <summary>A gum tree: pale bare trunk, loose tufts high above the ground.</summary>
        protected void Gum(Vec p, double high, int rgb)
        {
            Vec t = p + Up * (high * .62); double lean = Math.Sin(p.X * .7) * high * .06; Far.Ink(0xD9CDB8, 47); Far.Tube(new Vec[] { p - Up, p + Up * (high * .34) + new Vec(lean * .4, 0, 0), t + new Vec(lean, 0, 0) }, new double[] { high * .026, high * .020, high * .012 }, 6);
            for (int i = 0; i < 5; i++) { double w = i * 2.4 + p.Z, o = high * (i == 0 ? 0 : .14 + .03 * (i % 3)), y = high * (i == 0 ? .92 : .58 + .075 * i); Vec c = p + new Vec(lean + Math.Cos(w) * o, y, Math.Sin(w) * o); if (i > 0) { Far.Ink(0xD9CDB8, 47); Beam(Far, t + new Vec(lean * .8, -high * .1, 0), c, high * .008, 4); } Far.Ink(i % 2 == 0 ? rgb : Mul(rgb, .88), 51); Far.Ball(c, high * .135, high * .085, high * .135, 6); }
        }
    }
}

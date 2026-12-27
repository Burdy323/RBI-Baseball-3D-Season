using System;
using RbiSeason.App;
using RbiSeason.Game;

namespace RbiSeason.Parks
{
    /// <summary>What the four old parks (Comiskey, Tiger Stadium, Wrigley, Yankee Stadium) have in common: posts between the seats, rails, and flat things that hang on boards and walls.</summary>
    abstract class OldPark : ParkModel
    {
        protected OldPark(Render r) : base(r) { }

        /// <summary>For the Lift of an upper deck: so many feet lower beside the infield than in the outfield, because the lower deck there begins on the ground and not on top of the outfield wall. a0, a1: directions between which it sinks.</summary>
        protected static double Dip(double a, double by, double a0, double a1) { double t = Math.Max(0, Math.Min(1, (Math.Abs(a) - a0) / (a1 - a0))); return -by * t * t * (3 - 2 * t); }

        /// <summary>Would a thing here stand between the field camera and the field? (The same question the kit asks for decks.)</summary>
        protected bool InTheWay(Vec p)
        {
            Vec[] w = Corners(); double x = Math.Abs(p.X); if (p.X < w[0].X || p.X > w[w.Length - 1].X) return false; double front = x <= 45.9 ? -89.6 : -89.6 + (x - 45.9) * 239.3 / 122.9; return p.Z < front && (p.Y > 24 && x < 112 || p.Z + p.Y * Sight.Cos / Sight.Sin > front + 7);
        }

        // what the field camera leaves out: posts, ceilings and other things of these parks beside the foul lines and behind home (as the kit does with its roofs)
        readonly Shape own = new Shape(); static Model shown; static OldPark owner;
        /// <summary>The shape for something here: things that turn their back to the field camera go into the one that it leaves out.</summary>
        protected Shape Own(Vec p) { double a = Math.Abs(Math.Atan2(p.X, p.Z) * 180 / Math.PI); return a > 45.5 || InTheWay(p) ? own : Still; }
        public override void Add(Shot s, GameState g)
        {
            base.Add(s, g); Lens l = s.Lens; if (l.Parallel || l.Reach < 50) return; if (owner != this) { if (shown != null) shown.Mesh.Dispose(); shown = own.N > 0 ? new Model(own) : null; owner = this; own.V = new float[0]; }
            if (shown != null && (l.Eye.Z > SideZ + 1 || Modern.TestLook0 != null && l.Eye.Length < 2000)) Still(s, shown, true);
        }

        /// <summary>Slender posts in a row along a line at depth d: from height y0 (by direction) up to y1.</summary>
        protected void Props(Line line, double from, double to, double d, Func<double, double> y0, double y1, double step, double thick, int rgb)
        {
            Line l = line.Part(from, to).Even(d, step); for (int i = 0; i < l.P.Count; i++) { double a = l.A[i]; while (a > 180) a -= 360; Vec p = l.At(i, d, y0(a)), q = l.At(i, d, y1); Shape g = Own(q); g.Ink(rgb, 47); Beam(g, p, q, thick, 6); }
        }

        /// <summary>A box that hangs on a surface: m its place there, n the way it looks, x and y the middle of the box to the right and up from m, w and h its size, deep how far it stands out.</summary>
        protected void Panel(Vec m, Vec n, double x, double y, double w, double h, double deep, int rgb, int material) { Still.Ink(rgb, material); Slab(Still, m + RightOf(n) * x + Up * y + n * (deep / 2 - .1), RightOf(n) * (w / 2), Up * (h / 2), n * (deep / 2 + .1)); }       // its back sinks a little into what it hangs on

        /// <summary>Ground right up to the walls beside the foul lines: the kit's ground ends at the line of the flat picture and leaves a strip of bare land before a wall that stands farther out. This lies a hair under it and has the same look.</summary>
        protected void Verge()
        {
            Line l = Walls.Part(45, 315); Still.Ink(0xFFFFFF, 80); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, -11, -.03), b = l.At(i + 1, -11, -.03), c = l.At(i + 1, .2, -.03), e = l.At(i, .2, -.03); Still.Quad(a, b, c, e, Up); }
        }

        /// <summary>A smooth face over the side of a deck that ends in the open: the kit's own side wall lies a hair inside the deck, so the edges of the steps show through it as a row of small teeth. angle: where the deck ends, side: +1 if it ends on the right (seen from home), -1 on the left, d and y its front edge there.</summary>
        protected void Cheek(double angle, int side, double d, double y, Tier t)
        {
            double d1 = d + t.Rows * t.Pitch, y1 = y + t.Rows * t.Rise; Vec a = On(Walls, angle, d, t.Ground ? 0 : y - t.FaceHigh), b = On(Walls, angle, d1, t.Ground ? 0 : y1 - 1.6), c = On(Walls, angle, d1, y1 + t.Back), e = On(Walls, angle, d, y + 1.2), o = new Vec(b.X - a.X, 0, b.Z - a.Z).Unit, n = new Vec(o.Z, 0, -o.X) * side, w = n * .15;
            Shape g = InTheWay(e) || InTheWay(c) ? own : Still; g.Ink(Mul(t.Concrete, .95), 44); g.Quad(a + w, b + w, c + w, e + w, n);
        }

        /// <summary>A pipe rail that goes up through the seats in one direction, from depth d0 and height y0 to d1 and y1, on short posts.</summary>
        protected void Rail(Line line, double angle, double d0, double y0, double d1, double y1, double high, int rgb)
        {
            Still.Ink(rgb, 47); Vec a = On(line, angle, d0, y0), b = On(line, angle, d1, y1); int n = Math.Max(1, (int)Math.Round((b - a).Length / 7)); foreach (double h in new double[] { high, high * .55 }) Beam(Still, a + Up * h, b + Up * h, .16, 5); for (int i = 0; i <= n; i++) { Vec p = Vec.Mix(a, b, i / (double)n); Beam(Still, p, p + Up * high, .16, 5); }
        }

        /// <summary>A flat roof with a light ceiling, so that it is not black from below.</summary>
        protected void Cover(Line line, double from, double to, double d0, double d1, double y0, double y1, int rgb, int edge, int ceiling) { 
            Roof(line, from, to, d0, d1, y0, y1, rgb, edge); Line l = line.Part(from, to); double a0 = y0 - 2.38, a1 = y1 - .68; Vec one = Up * .04; for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d0 + .2, a0), b = l.At(i + 1, d0 + .2, a0), c = l.At(i + 1, d1 - .2, a1), e = l.At(i, d1 - .2, a1); Shape g = Own((a + c) * .5); g.Ink(ceiling, 52); g.Quad(a, b, c, e, -Up); }
            // steel under it: a beam at every post and two purlins along it
            l = line.Part(from, to).Even(d1, 27); for (int i = 0; i < l.P.Count; i++) { Vec a = l.At(i, d0 + .6, a0 - .02), b = l.At(i, d1 - .6, a1 - .02); Shape g = Own((a + b) * .5); g.Ink(Mul(ceiling, .8), 52); Beam(g, a, b, .34, 4); if (i + 1 < l.P.Count) foreach (double t in new double[] { .36, .7 }) Beam(g, Vec.Mix(a, b, t), Vec.Mix(l.At(i + 1, d0 + .6, a0 - .02), l.At(i + 1, d1 - .6, a1 - .02), t), .2, 4); }
        }

        /// <summary>Round-headed openings with daylight behind them, painted in a row on a wall that follows a line at depth d: height y of their sill, one every step feet, wide and high. inward: they look at the field, otherwise at the street. glow: they shine.</summary>
        protected void Openings(Line line, double from, double to, double d, double y, double step, double wide, double high, bool inward, int rgb, bool glow)
        {
            Line l = line.Part(from, to).Even(d, step); double[] o = new double[22]; for (int i = 0; i < 9; i++) { double w = i * Math.PI / 8; o[i * 2] = Math.Cos(w) * wide / 2; o[i * 2 + 1] = high - wide / 2 + Math.Sin(w) * wide / 2; } o[18] = -wide / 2; o[19] = 0; o[20] = wide / 2; o[21] = 0;
            int n0 = own.N; for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), n = Norm(a, b), m = (a + b) * .5; if (!inward) n = -n; if ((b - a).Length < wide + 1) continue; Plate(inward ? Own(m + Up * high) : Out0(m, (b - a).Unit), m + n * (inward ? .12 : .9), n, inward ? .1 : .2, rgb, glow ? 52 : 47, o); } if (!inward) Wrap(own, n0);
        }

        /// <summary>How high the outer wall reaches that Openings, Bands and Slots are painted on: where the kit leaves out that wall in the field view, they go with it.</summary>
        protected double Outer = 70;
        Shape Out0(Vec m, Vec along) { foreach (int k in new int[] { -1, 0, 1 }) if (InTheWay(new Vec(m.X, Outer, m.Z) + along * (k * 36))) return own; return Still; }
        /// <summary>A band of another colour on the outside of a deck whose rear edge follows a line at depth d (the kit puts its outer wall 1.4 feet behind that edge).</summary>
        protected void Band(Line line, double from, double to, double d, double y0, double y1, int rgb, int material) { Line l = line.Part(from, to); double run = 0; int n0 = own.N; for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, 0), b = l.At(i + 1, d, 0), o = -Norm(a, b); double len = (b - a).Length; if (len < .05) continue; Shape g = Out0((a + b) * .5, (b - a).Unit); g.Ink(rgb, material); Fence(g, a + o * 1.65, b + o * 1.65, y0, y1, y1, o, run); run += len; } Wrap(own, n0); }
        /// <summary>Upright openings, windows or pillars on the outside of a wall: one every step feet, so wide, from height y0 to y1.</summary>
        protected void Slots(Line line, double from, double to, double d, double y0, double y1, double step, double wide, int rgb, int material) { int n0 = own.N; Line l = line.Part(from, to).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y0), b = l.At(i + 1, d, y0), x = (b - a).Unit, m = (a + b) * .5, o = -Norm(a, b); if ((b - a).Length < wide + .5) continue; Shape g = Out0(m, x); g.Ink(rgb, material); Vec p = m - x * (wide / 2) + o * 1.9, q = m + x * (wide / 2) + o * 1.9, u = Up * (y1 - y0); g.Quad(p, q, q + u, p + u, o); } Wrap(own, n0); }

        /// <summary>Takes what was drawn into Still since that moment (from = Still.N then) out of the field camera's picture.</summary>
        protected void Leave(int from) { int n = Still.N - from; while (own.N + n > own.V.Length) Array.Resize(ref own.V, own.V.Length * 2); Array.Copy(Still.V, from, own.V, own.N, n); own.N += n; Still.N = from; }

        /// <summary>A round disc that looks the way n.</summary>
        protected void Disc(Vec m, Vec n, double radius, double thick, int rgb, int corners) { double[] o = new double[corners * 2]; for (int i = 0; i < corners; i++) { double w = i * 2 * Math.PI / corners; o[i * 2] = Math.Cos(w) * radius; o[i * 2 + 1] = Math.Sin(w) * radius; } Plate(Still, m, n, thick, rgb, 47, o); }
    }
}

using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>
    /// Third part of the kit for ballparks: the stands round home in the picture of the field camera.
    /// That camera looks down from far behind home. Upper decks beside the dugouts and behind home would cover the seats below them, the dugouts and at last the field; when they are left out there, the stadium looks sawn off.
    /// So they are not left out: from the foul lines on they sink, more and more towards home, just as far as is needed so that they cover nothing (everything keeps its place on the ground, only heights shrink, and the order of the levels stays the same),
    /// go on round home and leave the picture at its lower edge. Nobody ever sees an end. Every other camera sees the stands as they are built.
    /// The parks need not know about it. What they keep out of that picture by themselves (roofs, lamps, press boxes in Raised) stays out.
    /// </summary>
    abstract partial class ParkModel
    {
        const int Only = 1 << 21, Twin = 1 << 22;       // people of the field camera's picture; and with Rear: those of a block that has hidden rows already
        /// <summary>Heights up to here never change: the low walls, the dugouts, the first rows. Where a raised stand begins right behind the low wall (steep), it sinks behind home, where no dugout is, nearly to the ground.</summary>
        double Firm(double a) { return steep ? 4 - 2.8 * Ease0((a - 132) / 14) : 4; }
        bool steep;
        /// <summary>Earth banked up against the back of the stands sinks with them; over so many feet behind them it comes back to its own height. 0: there is none.</summary>
        protected double Banked = 0;
        /// <summary>For things that only the field camera's picture needs, at their true height: they sink with the decks. What a park hides there by itself on the outer wall belongs in here once more.</summary>
        protected readonly Shape Wrapped = new Shape();
        /// <summary>Takes a copy of what was drawn into a shape since it had n numbers. Behind home, where the wall turns quickly, it moves out half a foot: flat windows would sink into the round wall.</summary>
        protected void Wrap(Shape g, int n)
        {
            for (int i = n; i + 35 < g.N; i += 36) { Copy(g.V, i, Wrapped); for (int k = Wrapped.N - 36; k < Wrapped.N; k += 12) { float[] v = Wrapped.V; double a = Math.Abs(Math.Atan2(v[k], v[k + 2]) * 180 / Math.PI), far = Math.Sqrt((double)v[k] * v[k] + (double)v[k + 2] * v[k + 2]), o = 1 + .7 * Ease0((a - 138) / 7) / Math.Max(1, far); v[k] = (float)(v[k] * o); v[k + 2] = (float)(v[k + 2] * o); } }
        }
        /// <summary>How far a line stands out over the straight way between two of its points, a at the direction from, o the way outwards.</summary>
        protected static double Bulge(Line line, double from, double to, double d, Vec a, Vec o) { Line l = line.Part(from, to).Even(d, 1); double m = 0; for (int i = 0; i < l.P.Count; i++) m = Math.Max(m, Vec.Dot(l.At(i, d, 0) - a, o)); return m; }
        /// <summary>What was drawn into Still since it had n numbers stands beside the stands and does not sink with them.</summary>
        protected void Stay(int n) { alone.Add(n); alone.Add(Still.N); }
        readonly List<int> alone = new List<int>();
        readonly List<int> parts = new List<int>(); double[] sag, rimAt; Model whole, turned;

        /// <summary>Remembers which part of the hidden things belongs to the decks: that added since rear had so many numbers.</summary>
        void Keep(int from) { if (rear.N > from) { parts.Add(from); parts.Add(rear.N); } }

        /// <summary>How far a place may reach over the front line of the field camera's picture there, in feet of ground: beside the outfield as everywhere in the kit; the dugouts stay free, and near home a few rows of the lower stand.</summary>
        static double Reach0(double x) { x = Math.Abs(x); return x > 124 ? 7 : x > 110 ? -19 + 26 * Ease0((x - 110) / 14) : x > 68 ? -19 : x > 56 ? -8 - 11 * (x - 56) / 12 : -8; }
        static double Ease0(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }

        /// <summary>Works out by direction (0 centre field .. 180 behind home, both sides alike) how much of their height the decks keep, and how far the stands reach.</summary>
        void Measure()
        {
            double[] need = new double[181]; rimAt = new double[181]; for (int i = 0; i <= 180; i++) need[i] = 1; steep = false; foreach (Rim r in rims) if (r.D0 < 5 && r.Y0 > 9 && r.From < 170 && r.To > 190) steep = true; foreach (Rim r in rims)
            {
                Line l = r.On.Part(r.From, r.To).Even(r.D, 2.5); bool low = r.Y0 + Raise(r, 180) < 3 && r.D0 < 8; double rise = (r.Y - r.Back - r.Y0) / (r.D - r.D0); for (int i = 0; i < l.P.Count; i++)
                {
                    double lift = Raise(r, l.A[i]); Vec far = l.At(i, r.D + 6, 0); int f = (int)Math.Round(Math.Abs(Angle(far))); rimAt[f] = Math.Max(rimAt[f], far.Length); if (low) continue; for (double d = r.D0; ; d = Math.Min(r.D, d + 3.3))
                    {
                        double y = d >= r.D ? r.Y : r.Y0 + (d - r.D0) * rise + 5; y += lift; Vec p = l.At(i, d, 0); double firm = Firm(Math.Abs(Angle(p))); if (y > firm && Math.Abs(p.X) < Beyond0) { double front = FrontAt(p.X); if (p.Z < front) { double most = (front + Reach0(p.X) - p.Z) * Sight.Sin / Sight.Cos; int a = (int)Math.Round(Math.Abs(Angle(p))); if (y > most) need[a] = Math.Min(need[a], Math.Max(steep && r.D0 < 5 ? .05 : .3, (most - firm) / (y - firm))); } }
                        if (d >= r.D) break;
                    }
                }
            }
            for (int i = 1; i <= 180; i++) { need[i] = Math.Min(need[i], need[i - 1]); if (rimAt[i] == 0) rimAt[i] = rimAt[i - 1]; } double[] near = (double[])rimAt.Clone(); for (int i = 0; i <= 180; i++) rimAt[i] = Math.Max(near[i], Math.Max(near[Math.Max(0, i - 1)], near[Math.Min(180, i + 1)]));
            const int R = 7; double[] low1 = new double[181]; for (int i = 0; i <= 180; i++) { low1[i] = 1; for (int k = -2 * R; k <= 2 * R; k++) low1[i] = Math.Min(low1[i], need[Math.Max(0, Math.Min(180, i + k))]); } sag = low1; for (int pass = 0; pass < 2; pass++) { double[] b = new double[181]; for (int i = 0; i <= 180; i++) { double s = 0; for (int k = -R; k <= R; k++) { int j = i + k; s += sag[j < 0 ? 0 : j > 180 ? 360 - j : j]; } b[i] = s / (2 * R + 1); } sag = b; }
#if TEST
            string o = "  sag"; for (int i = 60; i <= 180; i += 10) o += " " + i + ":" + sag[i].ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); Console.WriteLine(G.Code + o);
#endif
        }

        /// <summary>An upper stand that ends beside the infield, at this direction on both sides: for the field camera it does not begin with an upright edge but grows out of the lower stand over so many feet. front: its depth on the line Walls; share: how much of its own depth lies over the lower stand; under: height of the lower stand at a depth.</summary>
        protected void Wing(double angle, double feet, double front, double share, Func<double, double> under) { wingAt = Along(On(walls, angle, 0, 0)); wingLong = feet; wingFront = front; wingShare = share; wingUnder = under; }
        double wingAt, wingLong, wingFront, wingShare; Func<double, double> wingUnder;
        static double Along(Vec p) { return Vec.Dot(new Vec(Math.Abs(p.X) - SideX, 0, p.Z - SideZ), SideDir); }
        /// <summary>Depth behind the low wall and the way outwards there, round the corner as well.</summary>
        static Vec Off(Vec p, out double d) { Vec q = new Vec(Math.Abs(p.X), 0, p.Z), c = new Vec(SideX, 0, SideZ); Vec o = q - (q.X < SideX ? new Vec(q.X, 0, SideZ) : c + SideDir * Math.Max(0, Along(p))); d = o.Length; if (Vec.Dot(o, SideOut + new Vec(0, 0, -1)) < 0) d = -d; o = d > .01 ? o * (1 / d) : new Vec(); return new Vec(Math.Sign(p.X) * o.X, 0, o.Z); }
        Vec Winged(Vec p)
        {
            double d, t = (wingAt - Along(p)) / wingLong; if (t < -.05 || t >= 1) return p; Vec o = Off(p, out d); if (d < wingFront - .5) return p; double low = wingUnder(d); if (p.Y <= low && low < wingUnder(1e6)) return p; double e = Ease0(t), d1 = wingFront + (d - wingFront) * (d < wingFront ? 1 : wingShare + (1 - wingShare) * e);
            Vec v = p - o * (d - d1); if (p.Y > low) v.Y = (float)(wingUnder(d1) + (p.Y - low) * e); return v;
        }
        double WingPeople(Vec p) { if (wingUnder == null) return 1; double d, t = (wingAt - Along(p)) / wingLong; Off(p, out d); if (t > -.07 && t < .07 && d > wingFront + 5) return 0; return t >= 1 || t < -.05 || d < wingFront || p.Y < wingUnder(d) ? 1 : wingShare + (1 - wingShare) * Ease0(t); }

        /// <summary>The way outwards by direction (0..359 clockwise from centre field), taken from the outermost line of the stands and smoothed. Round home the outer wall bends in a few flat pieces, and the light would give each of them a shade of its own: bands of colour beside each other. For the field camera's picture the light goes over from one to the next.</summary>
        Vec[] way;
        void Ways()
        {
            Vec[] sum = new Vec[360]; double[] far = new double[360]; foreach (Rim r in rims)
            {
                Line l = r.On.Part(r.From, r.To); for (int i = 0; i + 1 < l.P.Count; i++)
                {
                    Vec a = l.At(i, r.D + 1.4, 0), b = l.At(i + 1, r.D + 1.4, 0); double len = (b - a).Length; if (len < .1) continue; Vec o = -Norm(a, b); int n = Math.Max(1, (int)(len * 2)); for (int k = 0; k < n; k++) { Vec p = Vec.Mix(a, b, (k + .5) / n); int q = ((int)Math.Round(Angle(p)) + 720) % 360; double d = p.Length; if (d > far[q] + 1) { far[q] = d; sum[q] = new Vec(); } if (d > far[q] - 1) sum[q] = sum[q] + o; }
                }
            }
            for (int pass = 0; pass < 2; pass++) { Vec[] b = new Vec[360]; for (int i = 0; i < 360; i++) { for (int k = -8; k <= 8; k++) { Vec v = sum[(i + k + 360) % 360]; if (v.Length > .001) b[i] = b[i] + v.Unit; } } sum = b; } way = sum;
        }
        /// <summary>Light for a corner of a triangle, v[at..]: the smoothed way outwards when it lies on the outer wall and looks outwards. False: it stays as it is.</summary>
        bool Soft(float[] v, int at, out Vec n)
        {
            n = new Vec(v[at + 3], v[at + 4], v[at + 5]); if (way == null || Math.Abs(n.Y) > .05) return false; Vec p = new Vec(v[at], 0, v[at + 2]); double a = Angle(p), turn = Math.Abs(a); if (turn < 118) return false; int i = Math.Min(179, (int)turn); double t = turn - i, off = p.Length - (rimAt[i] + (rimAt[i + 1] - rimAt[i]) * t); if (off < -9 || off > 1.5) return false;
            a = (a + 360) % 360; int j = (int)a % 360; Vec w = Vec.Mix(way[j].Unit, way[(j + 1) % 360].Unit, a - Math.Floor(a)).Unit; if (Vec.Dot(w, n) < .8) return false; n = Vec.Mix(n, w, Ease0((turn - 118) / 8)).Unit; return true;
        }
        /// <summary>The cap on the outermost wall gets another colour in the field camera's picture, so that it runs on from the cap of the stand beside it.</summary>
        protected void Topping(int was, int now) { capWas = was; capNow = now; }
        int capWas = -1, capNow; static bool Ink0(float[] v, int at, int rgb) { return Math.Abs(v[at + 8] * 255 - (rgb >> 16 & 255)) < .4 && Math.Abs(v[at + 9] * 255 - (rgb >> 8 & 255)) < .4 && Math.Abs(v[at + 10] * 255 - (rgb & 255)) < .4; }
        bool Capped(float[] v, int at) { if (capWas < 0 || !Ink0(v, at, capWas)) return false; for (int k = 0; k < 36; k += 12) { Vec p = new Vec(v[at + k], 0, v[at + k + 2]); if (p.Length < rimAt[Math.Min(180, (int)Math.Round(Math.Abs(Angle(p))))] - 9) return false; } return true; }
        bool Bent(float[] v, int at) { Vec n; for (int k = 0; k < 36; k += 12) if (Soft(v, at + k, out n) && Vec.Dot(n, new Vec(v[at + k + 3], v[at + k + 4], v[at + k + 5])) < .9995) return true; return false; }

        /// <summary>The place of a point of the stands in the picture of the field camera.</summary>
        Vec Sunk(Vec p)
        {
            if (wingUnder != null && p.Z < 60) p = Winged(p);
            if (p.Y <= 1 || p.Z > 150) return p; double a = Math.Abs(Angle(p)), firm = Firm(a); if (p.Y <= firm) return p; int i = Math.Min(179, (int)a); double t = a - i, s = sag[i] + (sag[i + 1] - sag[i]) * t; if (s > .9995 || Behind(p) < 1.2) return p;
            double far = Math.Sqrt((double)p.X * p.X + (double)p.Z * p.Z) - (rimAt[i] + (rimAt[i + 1] - rimAt[i]) * t); if (far > 0) { if (far >= Banked) return p; s += (1 - s) * Ease0(far / Banked); }
            p.Y = (float)(firm + (p.Y - firm) * s); return p;
        }

        static readonly float[] tri = new float[36];
        /// <summary>Divides what a shape holds between from and to: triangles that stay as they are go to still (null: they are taken for the other two as well), the others to home as they are and to field as the field camera sees them.</summary>
        void Part(Shape s, int from, int to, Shape still, Shape home, Shape field)
        {
            for (int i = from; i + 35 < to; i += 36)
            {
                bool moved = false; for (int k = 0; k < 36 && !moved; k += 12) { Vec p = new Vec(s.V[i + k], s.V[i + k + 1], s.V[i + k + 2]); moved = (Sunk(p) - p).Length > .02; } moved |= Bent(s.V, i) || Capped(s.V, i);
                for (int k = 0; k < alone.Count && moved && s == Still; k += 2) moved = i < alone[k] || i >= alone[k + 1]; if (!moved) { if (still != null) Copy(s.V, i, still); continue; } if (home != null) Copy(s.V, i, home); if (still == null && Over(s.V, i)) continue; Array.Copy(s.V, i, tri, 0, 36); Bend0((float[])tri.Clone(), field, 0);
            }
        }
        /// <summary>Beside the outfield some upper decks reach so far out that the kit leaves their front rows away: that stays so where the stands have hardly begun to sink.</summary>
        bool Over(float[] v, int at) { Vec m = new Vec(); for (int k = 0; k < 36; k += 12) m = m + Sunk(new Vec(v[at + k], v[at + k + 1], v[at + k + 2])) * (1 / 3f); if (Math.Abs(m.X) < Beyond0 - 12) return false; double front = FrontAt(m.X); return m.Z < front && m.Z + m.Y * Sight.Cos / Sight.Sin > front + 8; }
        const double Beyond0 = 128;
        static void Copy(float[] v, int at, Shape to) { while (to.N + 36 > to.V.Length) Array.Resize(ref to.V, to.V.Length * 2); Array.Copy(v, at, to.V, to.N, 36); to.N += 36; }
        /// <summary>Lowers a triangle; where its edges would leave the curve it is cut at the middle of the edge. Every edge decides by itself, so neighbours fit.</summary>
        void Bend0(float[] t, Shape field, int deep)
        {
            int cut = -1; double most = 0; if (deep < 16) for (int e = 0; e < 3; e++)
                {
                    int a = e * 12, b = (e + 1) % 3 * 12; Vec p = new Vec(t[a], t[a + 1], t[a + 2]), q = new Vec(t[b], t[b + 1], t[b + 2]), m = (p + q) * .5; double l = (q - p).Length; if (l < 3 || (Sunk(m) - (Sunk(p) + Sunk(q)) * .5).Length < .15) continue; if (l > most) { most = l; cut = e; }
                }
            if (cut < 0) { if (Capped(t, 0)) for (int k = 0; k < 36; k += 12) { t[k + 8] = (capNow >> 16 & 255) / 255f; t[k + 9] = (capNow >> 8 & 255) / 255f; t[k + 10] = (capNow & 255) / 255f; } for (int k = 0; k < 36; k += 12) { Vec w; if (Soft(t, k, out w)) { t[k + 3] = w.X; t[k + 4] = w.Y; t[k + 5] = w.Z; } Vec to = Sunk(new Vec(t[k], t[k + 1], t[k + 2])); t[k] = to.X; t[k + 1] = to.Y; t[k + 2] = to.Z; } Copy(t, 0, field); return; }
            float[] u = (float[])t.Clone(); int x = cut * 12, y = (cut + 1) % 3 * 12; for (int k = 0; k < 12; k++) { float m = (t[x + k] + t[y + k]) * .5f; t[y + k] = m; u[x + k] = m; } Bend0(t, field, deep + 1); Bend0(u, field, deep + 1);
        }

        /// <summary>A building outside the park, at this place, reaching so many feet round it, added to Far since that had n numbers. Behind home the field camera looks over its roof into the stands: where the roof would cover seats, the building is left out of that picture as a whole.</summary>
        protected void Lot(Vec foot, double reach, int n) { lots.Add(new double[] { foot.X, foot.Z, reach, n }); }
        readonly List<double[]> lots = new List<double[]>(); Model town;
        void Lots()
        {
            // the lower edge of the seats in that picture: the top of the outermost wall
            List<double[]> edge = new List<double[]>(); foreach (Rim r in rims) { Line l = r.On.Part(r.From, r.To).Even(r.D, 6); double[] last = null; for (int i = 0; i < l.P.Count; i++) { Vec p = l.At(i, r.D + 1.4, r.Y + Raise(r, l.A[i])); double a = Math.Abs(Angle(p)); if (a < 80 || p.Length < rimAt[Math.Min(180, (int)Math.Round(a))] - 9) { last = null; continue; } double[] q = { p.X, p.Z * Sight.Sin + Sunk(p).Y * Sight.Cos }; if (last != null) edge.Add(new double[] { last[0], last[1], q[0], q[1] }); last = q; } }
            Shape g = new Shape(); for (int i = 0; i < lots.Count; i++)
            {
                double[] b = lots[i]; int n0 = (int)b[3], n1 = i + 1 < lots.Count ? (int)lots[i + 1][3] : Far.N; if (Math.Abs(Angle(new Vec(b[0], 0, b[1]))) < 80) continue; bool over = false; List<int> own1 = new List<int>(); for (int k = n0; k + 35 < n1; k += 36)
                {
                    bool near = true; for (int c = 0; c < 36; c += 12) if (Math.Abs(Far.V[k + c] - b[0]) > b[2] || Math.Abs(Far.V[k + c + 2] - b[1]) > b[2]) near = false; if (!near) continue; own1.Add(k);
                    for (int c = 0; c < 36 && !over; c += 12) for (int s = 0; s < 6 && !over; s++) { int e = k + (c + 12) % 36; Vec p = Vec.Mix(new Vec(Far.V[k + c], Far.V[k + c + 1], Far.V[k + c + 2]), new Vec(Far.V[e], Far.V[e + 1], Far.V[e + 2]), s / 6.0); double high = p.Z * Sight.Sin + p.Y * Sight.Cos; foreach (double[] q in edge) if ((p.X - q[0]) * (p.X - q[2]) <= 0 && Math.Abs(q[2] - q[0]) > .01 && high > q[1] + (q[3] - q[1]) * (p.X - q[0]) / (q[2] - q[0]) - 1.5) over = true; }
                }
                if (over) foreach (int k in own1) { Copy(Far.V, k, g); Far.V[k + 11] = -1; }
            }
            if (g.N == 0) return; int m = 0; for (int k = 0; k + 35 < Far.N; k += 36) if (Far.V[k + 11] != -1) { if (m != k) Array.Copy(Far.V, k, Far.V, m, 36); m += 36; } Far.N = m; town = g.Done();
#if TEST
            Console.WriteLine(G.Code + "  buildings behind home: " + g.N / 36 + " triangles left out for the field camera");
#endif
        }

        /// <summary>Makes the models of the stands: what every camera sees, and the part round home as it is and as the field camera sees it.</summary>
        Model Turn()
        {
            if (rims.Count == 0) return Still.Done(); Measure(); Ways(); Lots(); Shape all = new Shape(), home = new Shape(), field = new Shape(); Part(Still, 0, Still.N, all, home, field); for (int i = 0; i + 1 < parts.Count; i += 2) Part(rear, parts[i], parts[i + 1], null, null, field); Part(Wrapped, 0, Wrapped.N, null, null, field); Wrapped.V = new float[0]; Wrapped.N = 0;
            if (home.N > 0) whole = home.Done(); if (field.N > 0) turned = field.Done();
#if TEST
            Console.WriteLine(G.Code + "  round home: " + home.N / 36 + " triangles moved, " + field.N / 36 + " for the field camera");
#endif
            return all.Done();
        }

        /// <summary>The same for the people: a block that sinks is shown twice, as it is and as the field camera sees it. Whoever sits under another deck there is not needed.</summary>
        void TurnPeople()
        {
            if (sag == null) return; foreach (KeyValuePair<int, Block> q in new List<KeyValuePair<int, Block>>(crowd))
            {
                Block b = q.Value; if (b.Tree ? Banked == 0 : q.Key < 1000) continue; int men = b.At.Count / 12; bool gone = (q.Key & Rear) != 0, any = gone; for (int i = 0; i < men && !any; i++) { Vec p = Sitter(b, i); any = (Sunk(p) - p).Length > .02 || WingPeople(p) < 1; } if (!any) continue;
                int key = q.Key & ~Rear | Only; Block f; if (!crowd.TryGetValue(key, out f)) f = new Block(); f.Tree = b.Tree; f.Holders = b.Tree ? b.Holders : 0; for (int i = 0; i < men; i++) { Vec p = Sitter(b, i), s = Sunk(p); if (!b.Tree && (i * 37 % 100 >= 100 * WingPeople(p) || Roofed(p) || Math.Abs(s.X) < 46 && s.Z < FrontAt(s.X) && s.Z + (s.Y + Head) * Sight.Cos / Sight.Sin > FrontAt(s.X) + 4.8)) continue; f.At.AddRange(b.At.GetRange(i * 12, 12)); f.At[f.At.Count - 12] = s.X; f.At[f.At.Count - 11] = s.Y; f.At[f.At.Count - 10] = s.Z; Grow(f, s, b.Tree ? 40 : 5); if (b.Tree) continue; f.Who.Add(b.Who[i]); f.Row.Add(b.Row[i]); Grow(f, s + new Vec(0, 6, 0), 5); }
                if (!gone) { crowd.Remove(q.Key); crowd[q.Key | Rear | Twin] = b; } if (f.At.Count > 0) crowd[key] = f; if (f.Tree) f.Near = f.Far = leaves[f.Holders].Done().At(f.At.ToArray());
            }
        }
        const double Head = 6.2;        // so high above his step a spectator's cap ends: behind home nobody's head stands before the field
        static Vec Sitter(Block b, int i) { return new Vec(b.At[i * 12], b.At[i * 12 + 1], b.At[i * 12 + 2]); }
        /// <summary>Does another deck lie over this place?</summary>
        bool Roofed(Vec p)
        {
            foreach (Rim r in rims) { if (r.Y0 + Raise(r, Angle(p)) < p.Y + 4) continue; Line l = r.On; for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, r.D0 + 1), b = l.At(i + 1, r.D0 + 1), c = l.At(i + 1, r.D), d = l.At(i, r.D); if (p.X < Math.Min(Math.Min(a.X, b.X), Math.Min(c.X, d.X)) || p.X > Math.Max(Math.Max(a.X, b.X), Math.Max(c.X, d.X)) || !Within(p, new Vec[] { a, b, c, d })) continue; double w = (l.A[i] + l.A[i + 1]) / 2; for (int t = -360; t <= 360; t += 360) if (w + t > r.From && w + t < r.To) return true; } }
            return false;
        }
    }
}

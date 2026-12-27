#if TEST
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RbiSeason.Game;

namespace RbiSeason.App
{
    /// <summary>Only in the test program: measures the finished park against the rules of its Grounds and says in notes what looks like a mistake; the step probe:what,what:name writes the details to log/name.txt.</summary>
    abstract partial class ParkModel
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        struct Tri3 { public Vec A, B, C, N; public int Rgb, Mat, Src; public double X0, X1, Z0, Z1, Y0, Y1; }
        List<Tri3> all; const int Cl = 8, Gn = 200, G0 = -800; List<int>[] cell; static readonly string[] SrcName = { "still", "thin", "far", "glass", "rear", "over", "screen", "ground" };
        void Keep()
        {
            all = new List<Tri3>(); Shape[] s = { Still, Thin, Far, Glass, rear, over, screen }; for (int k = 0; k < s.Length; k++) Take(s[k], k);
            cell = new List<int>[Gn * Gn]; for (int i = 0; i < all.Count; i++) { Tri3 t = all[i]; if (t.X1 - t.X0 > 500) continue; for (int a = Ix(t.X0); a <= Ix(t.X1); a++) for (int b = Ix(t.Z0); b <= Ix(t.Z1); b++) { int c = b * Gn + a; if (cell[c] == null) cell[c] = new List<int>(); cell[c].Add(i); } }
        }
        /// <summary>The short form, run when a park is built.</summary>
        void SelfCheck()
        {
            Keep(); StringBuilder o = new StringBuilder(); Balls(); Fans3(o); Fight3(o); Holes3(o); Trees3(o); string text = o.ToString().Replace("\r", ""); double both = 0; string first = null;
            foreach (string l in text.Split('\n'))
            {
                string[] p = l.Split(' '); if (l.Contains(" sq ft ")) { double q = double.Parse(p[0], Inv); if (q > 20) { both += q; if (first == null) first = l.Substring(l.IndexOf("ft ") + 3); } }
                if (l.Contains(" people, ") && (p[2] != "0" || p[6] != "0" || p[8] != "0")) Note("people: " + p[2] + " in the air, " + p[6] + " sunk into something, " + p[8] + " with a ceiling at the head"); if (l.Contains("bare land") && int.Parse(p[0]) > 3) Note(l.Trim() + ": a hole in the ring of the stands? (probe:holes)"); if (l.Contains(" inside something, ") && p[6] != "0") Note(p[6] + " trees or cars stand inside something (probe:trees)");
            }
            if (both > 0) Note(both.ToString("0", Inv) + " square feet of surfaces lie in the same place and will flicker, most: " + first + " (probe:fight)");
        }
        /// <summary>Where do balls come down (Grounds) and what is built there? Boards and decks more than 12 feet above that height hang over the place; what lies below them is hidden and does not count. Walls that run almost straight away from home are left out: Grounds measures the depth along the field there, which no stand can follow.</summary>
        void Balls()
        {
            for (int s = 0; s + 1 < G.Wall.Length; s++)
            {
                int n = 0, high = 0, low = 0; double most = 0; for (double px = G.Wall[s].X + 1.5; px < G.Wall[s + 1].X - 1; px += 3) for (double d = 2; d <= 44; d += 3)
                    {
                        Vec w = World(px, G.Back(px) + d); double f = G.Floor(px, d) * High, best = 1e9; bool under = false; Vec e0 = Corners()[s], e1 = Corners()[s + 1]; if (Math.Abs(e1.Z - e0.Z) > 1.7 * Math.Abs(e1.X - e0.X)) continue; foreach (Hit3 h in Column(w.X, w.Z, true)) { if (h.Y >= f + 12) under = true; else if (Math.Abs(h.Y - f) < Math.Abs(best)) best = h.Y - f; } if (under && best < -3.5) continue; n++; if (best > 1e8) best = -f; if (best > 3.5) high++; else if (best < -3.5) low++; if (Math.Abs(best) > Math.Abs(most)) most = best;
                    }
                if (n > 0 && high + low > n * .12) Note("behind the wall from direction " + Angle(Corners()[s]).ToString("0", Inv) + " to " + Angle(Corners()[s + 1]).ToString("0", Inv) + " " + (high + low) * 100 / n + " % of the places are more than 3.5 feet off the height at which balls come down (" + (high > low ? "built too high" : "built too low") + ", most " + most.ToString("0.0", Inv) + ")");
            }
        }
        static int Ix(double v) { return Math.Max(0, Math.Min(Gn - 1, (int)Math.Floor((v - G0) / Cl))); }
        void Take(Shape s, int src) { for (int i = 0; i + 36 <= s.N; i += 36) { Tri3 t = new Tri3(); t.A = new Vec(s.V[i], s.V[i + 1], s.V[i + 2]); t.B = new Vec(s.V[i + 12], s.V[i + 13], s.V[i + 14]); t.C = new Vec(s.V[i + 24], s.V[i + 25], s.V[i + 26]); t.N = Vec.Cross(t.B - t.A, t.C - t.A); if (t.N.Length < 1e-4) continue; t.N = t.N.Unit; t.Rgb = (int)(s.V[i + 8] * 255 + .5) << 16 | (int)(s.V[i + 9] * 255 + .5) << 8 | (int)(s.V[i + 10] * 255 + .5); t.Mat = (int)(s.V[i + 11] + .5); t.Src = src; t.X0 = Math.Min(t.A.X, Math.Min(t.B.X, t.C.X)); t.X1 = Math.Max(t.A.X, Math.Max(t.B.X, t.C.X)); t.Z0 = Math.Min(t.A.Z, Math.Min(t.B.Z, t.C.Z)); t.Z1 = Math.Max(t.A.Z, Math.Max(t.B.Z, t.C.Z)); t.Y0 = Math.Min(t.A.Y, Math.Min(t.B.Y, t.C.Y)); t.Y1 = Math.Max(t.A.Y, Math.Max(t.B.Y, t.C.Y)); all.Add(t); } }
        struct Hit3 { public double Y; public int I; }
        /// <summary>All surfaces of a column, from above to below.</summary>
        List<Hit3> Column(double x, double z, bool flat)
        {
            List<Hit3> l = new List<Hit3>(); List<int> c = cell[Ix(z) * Gn + Ix(x)]; if (c != null) foreach (int i in c) { Tri3 t = all[i]; if (t.Src == 1 || t.Src == 3 || t.Src == 6) continue; if (x < t.X0 || x > t.X1 || z < t.Z0 || z > t.Z1 || Math.Abs(t.N.Y) < (flat ? .25 : .02)) continue; double d = (t.B.X - t.A.X) * (t.C.Z - t.A.Z) - (t.C.X - t.A.X) * (t.B.Z - t.A.Z); if (Math.Abs(d) < 1e-9) continue; double u = ((x - t.A.X) * (t.C.Z - t.A.Z) - (t.C.X - t.A.X) * (z - t.A.Z)) / d, v = ((t.B.X - t.A.X) * (z - t.A.Z) - (x - t.A.X) * (t.B.Z - t.A.Z)) / d; if (u < -1e-6 || v < -1e-6 || u + v > 1 + 1e-6) continue; Hit3 h = new Hit3(); h.Y = t.A.Y + u * (t.B.Y - t.A.Y) + v * (t.C.Y - t.A.Y); h.I = i; l.Add(h); }
            l.Sort(delegate(Hit3 a, Hit3 b) { return b.Y.CompareTo(a.Y); }); return l;
        }
        string Say(int i) { Tri3 t = all[i]; return SrcName[t.Src] + "/m" + t.Mat + "/" + t.Rgb.ToString("X6"); }

        internal void Analyse(string what, string file)
        {
            StringBuilder o = new StringBuilder(); string[] w = what.Split(','); foreach (string q in w)
            {
                o.AppendLine("== " + q + " " + G.Code); if (q == "land") Land3(o); else if (q == "fans") Fans3(o); else if (q == "fight") Fight3(o); else if (q == "wall") Wall3(o); else if (q == "holes") Holes3(o); else if (q == "trees") Trees3(o); else if (q == "chairs") Chairs3(o);
            }
            File.WriteAllText(file, o.ToString());
        }
        /// <summary>Behind the outfield wall: height by Grounds against the surfaces that are there.</summary>
        void Land3(StringBuilder o)
        {
            for (double px = G.Wall[0].X - 6; px < G.Wall[G.Wall.Length - 1].X + 7; px += 6) { double back = G.Back(px); o.AppendFormat(Inv, "x{0:0} back {1:0} H{2} {3}:", px, back, G.High(px), G.Wall[G.Stretch(px)].Back); for (double d = 1; d <= 61; d += 5) { double wx = (px - Sight.HomeX) * FX, wz = (back + d - Sight.HomeY) * FZ, f = G.Floor(px, d) * High; List<Hit3> c = Column(wx, wz, true); double best = 1e9; int at = -1; foreach (Hit3 h in c) if (Math.Abs(h.Y - f) < Math.Abs(best - f)) { best = h.Y; at = h.I; } o.AppendFormat(Inv, " {0:0}:{1:0.0}/{2}", d, f, at < 0 ? "-" : best.ToString("0.0", Inv)); } o.AppendLine(); }
        }
        /// <summary>People: do they stand on something, is there room over their heads, does anybody sit in somebody else?</summary>
        void Fans3(StringBuilder o)
        {
            int n = 0, air = 0, sunk = 0, roof = 0, twin = 0; Dictionary<long, List<Vec>> near = new Dictionary<long, List<Vec>>(); foreach (KeyValuePair<int, Block> kv in crowd) if (!kv.Value.Tree) { float[] a = kv.Value.At.ToArray(); for (int i = 0; i + 11 < a.Length; i += 12)
                    {
                        Vec p = new Vec(a[i], a[i + 1], a[i + 2]); n++; List<Hit3> c = Column(p.X, p.Z, true); double below = -99, above = 99; int bi = -1, ai = -1; foreach (Hit3 h in c) { if (h.Y <= p.Y + .6 && h.Y > below) { below = h.Y; bi = h.I; } if (h.Y > p.Y + 1.6 && h.Y - p.Y < above) { above = h.Y - p.Y; ai = h.I; } } if (below < 0 && p.Z < BackAt(p.X)) below = 0; double gap = p.Y - below;       // relievers sit on the field
                        if (gap > .45) { air++; if (air < 25) o.AppendFormat(Inv, "AIR {0:0.0} at {1:0.0},{2:0.0},{3:0.0} block {4} over {5}\n", gap, p.X, p.Y, p.Z, kv.Key, bi < 0 ? "-" : Say(bi)); } if (gap < -.3) { sunk++; if (sunk < 25) o.AppendFormat(Inv, "SUNK {0:0.0} at {1:0.0},{2:0.0},{3:0.0} block {4} {5}\n", -gap, p.X, p.Y, p.Z, kv.Key, Say(bi)); } if (above < 6.2) { roof++; if (roof < 40) o.AppendFormat(Inv, "HEAD {0:0.0} at {1:0.0},{2:0.0},{3:0.0} block {4} {5}\n", above, p.X, p.Y, p.Z, kv.Key, Say(ai)); }
                        long k = (long)Math.Floor(p.X / 2 + 1000) * 4000 + (long)Math.Floor(p.Z / 2 + 1000); for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { List<Vec> l; if (near.TryGetValue(k + dx * 4000 + dz, out l)) foreach (Vec q in l) if ((q - p).Length < 1.15) { twin++; if (twin < 25) o.AppendFormat(Inv, "TWIN {0:0.00} at {1:0.0},{2:0.0},{3:0.0} block {4}\n", (q - p).Length, p.X, p.Y, p.Z, kv.Key); } } List<Vec> m; if (!near.TryGetValue(k, out m)) near[k] = m = new List<Vec>(); m.Add(p);
                    } }
            o.AppendLine(n + " people, " + air + " in the air, " + sunk + " sunk, " + roof + " with less than 6.2 feet of room, " + twin + " closer than 1.15 feet to another");
        }
        /// <summary>Surfaces in the same place: parallel, nearer than .05 feet, different colour or material, overlapping.</summary>
        void Fight3(StringBuilder o)
        {
            Dictionary<string, double> area = new Dictionary<string, double>(); Dictionary<string, string> where = new Dictionary<string, string>(); double[] bu = { .333, .6, .2, .2, .45, .45, .1 }, bv = { .333, .2, .6, .2, .45, .1, .45 };
            for (int i = 0; i < all.Count; i++) { Tri3 t = all[i]; if (t.X1 - t.X0 > 300 || t.Src == 1) continue; double ar = Vec.Cross(t.B - t.A, t.C - t.A).Length * .5; if (ar < .3) continue; for (int s = 0; s < bu.Length; s++) { Vec p = t.A + (t.B - t.A) * bu[s] + (t.C - t.A) * bv[s]; List<int> c = cell[Ix(p.Z) * Gn + Ix(p.X)]; if (c == null) continue; foreach (int j in c) { if (j <= i) continue; Tri3 q = all[j]; if (q.Src == 1 || q.Rgb == t.Rgb && q.Mat == t.Mat || q.Mat == 72 || t.Mat == 72) continue; if (p.X < q.X0 - .05 || p.X > q.X1 + .05 || p.Z < q.Z0 - .05 || p.Z > q.Z1 + .05 || p.Y < q.Y0 - .05 || p.Y > q.Y1 + .05) continue; if (Math.Abs(Vec.Dot(t.N, q.N)) < .9995) continue; double off = Vec.Dot(p - q.A, q.N); if (Math.Abs(off) > .035) continue; if (!In(p - q.N * off, q)) continue; string k = Say(i) + " ~ " + Say(j); double was; area.TryGetValue(k, out was); area[k] = was + ar / bu.Length; if (!where.ContainsKey(k)) where[k] = string.Format(Inv, "{0:0.0},{1:0.0},{2:0.0} gap {3:0.000}, plates {4} and {5}", p.X, p.Y, p.Z, off, At3(t), At3(q)); } } }
            List<string> keys = new List<string>(area.Keys); keys.Sort(delegate(string a, string b) { return area[b].CompareTo(area[a]); }); foreach (string k in keys) if (area[k] > 1) o.AppendFormat(Inv, "{0:0} sq ft {1} first at {2}\n", area[k], k, where[k]);
        }
        static string At3(Tri3 t) { return string.Format(Inv, "({0:0.00},{1:0.0},{2:0.00} {3:0.00},{4:0.0},{5:0.00} {6:0.00},{7:0.0},{8:0.00})", t.A.X, t.A.Y, t.A.Z, t.B.X, t.B.Y, t.B.Z, t.C.X, t.C.Y, t.C.Z); }
        static bool In(Vec p, Tri3 q) { Vec a = Vec.Cross(q.B - q.A, p - q.A), b = Vec.Cross(q.C - q.B, p - q.B), c = Vec.Cross(q.A - q.C, p - q.C); return Vec.Dot(a, q.N) > -1e-3 && Vec.Dot(b, q.N) > -1e-3 && Vec.Dot(c, q.N) > -1e-3; }
        /// <summary>First thing that a level ray from the field towards the wall meets, column by column.</summary>
        void Wall3(StringBuilder o)
        {
            for (double px = G.Wall[0].X + .5; px < G.Wall[G.Wall.Length - 1].X; px += 4) { double wx = (px - Sight.HomeX) * FX, zb = BackAt(wx), hb = HighAt(wx); o.AppendFormat(Inv, "x{0:0} z{1:0.0} h{2:0.0}:", px, zb, hb); foreach (double y in new double[] { .3, 1.5, hb - .7, hb - .1, hb + .3, hb + 2 }) { double best = 1e9; int at = -1; Ray(wx, y, zb - 45, zb + 60, out at, out best); o.AppendFormat(Inv, " y{0:0.0}:{1}", y, at < 0 ? "-" : (best - zb).ToString("0.00", Inv) + "(" + all[at].Mat + ")"); } o.AppendLine(); }
        }
        void Ray(double x, double y, double z0, double z1, out int at, out double best)
        {
            at = -1; best = 1e9; for (int c = Ix(z0); c <= Ix(z1); c++) { List<int> l = cell[c * Gn + Ix(x)]; if (l == null) continue; foreach (int i in l) { Tri3 t = all[i]; if (t.Src == 1 || x < t.X0 || x > t.X1 || y < t.Y0 || y > t.Y1 || Math.Abs(t.N.Z) < .01) continue; double d = (t.B.X - t.A.X) * (t.C.Y - t.A.Y) - (t.C.X - t.A.X) * (t.B.Y - t.A.Y); if (Math.Abs(d) < 1e-9) continue; double u = ((x - t.A.X) * (t.C.Y - t.A.Y) - (t.C.X - t.A.X) * (y - t.A.Y)) / d, v = ((t.B.X - t.A.X) * (y - t.A.Y) - (x - t.A.X) * (t.B.Y - t.A.Y)) / d; if (u < 0 || v < 0 || u + v > 1) continue; double z = t.A.Z + u * (t.B.Z - t.A.Z) + v * (t.C.Z - t.A.Z); if (z >= z0 && z < best) { best = z; at = i; } } }
        }
        /// <summary>Inside the ring of the stands: gaps of one to eight feet between two built things, where one looks down to the bare land. Wider places are open ground that belongs to the park.</summary>
        void Holes3(StringBuilder o)
        {
            int n = 0; Line l = walls; for (double a = -180; a < 180; a += 1.5) { Line p = l.Part(a, a + .02); if (p.P.Count == 0) continue; string s = ""; int bad = 0; double open = -1; for (double d = .5; d < 45; d += .5) { Vec q = p.At(0, d); List<Hit3> c = Column(q.X, q.Z, true); bool bare = c.Count == 0 || c[0].Y < -.4; if (bare) { if (open < 0) open = d; continue; } if (open >= 0 && d - open > .9 && d - open < 8.1) { s += string.Format(Inv, " from {0:0.0} to {1:0.0}", open, d); bad++; } open = -1; } if (bad > 0) { n++; o.AppendFormat(Inv, "{0:0.0}: {1}\n", a, s.Length > 200 ? s.Substring(0, 200) + "..." : s); } } o.AppendLine(n + " directions with a gap down to the bare land within 45 feet of the wall");
        }
        void Trees3(StringBuilder o)
        {
            int n = 0, inside = 0, air = 0, cars = 0; foreach (Block b in crowd.Values) if (b.Tree) { float[] a = b.At.ToArray(); for (int i = 0; i + 11 < a.Length; i += 12)
                    {
                        n++; Vec p = new Vec(a[i], a[i + 1], a[i + 2]); bool car = b.Holders == 5; if (car) cars++; if (Math.Abs(p.X) > 780 || p.Z < -780 || p.Z > 780) continue; List<Hit3> c = Column(p.X, p.Z, true); double top = -.5; int ti = -1; foreach (Hit3 h in c) { if (h.Y > p.Y + 1.2 && h.Y < p.Y + (car ? 5 : 40) && all[h.I].Src != 2) { inside++; if (inside < 30) o.AppendFormat(Inv, "INSIDE kind {0} at {1:0},{2:0.0},{3:0} size {4:0.0} under {5} at height {6:0.0}\n", b.Holders, p.X, p.Y, p.Z, a[i + 3], Say(h.I), h.Y); break; } if (h.Y <= p.Y + 1.2 && h.Y > top) { top = h.Y; ti = h.I; } } if (car && p.Y > 1) continue; if (p.Y - top > (b.Holders == 1 ? 1.4 : .8) || top - p.Y > .9) { air++; if (air < 30) o.AppendFormat(Inv, "HEIGHT kind {0} at {1:0},{2:0.0},{3:0}: ground there {4:0.0} {5}\n", b.Holders, p.X, p.Y, p.Z, top, ti < 0 ? "land" : Say(ti)); }
                    } }
            o.AppendLine(n + " trees and cars (" + cars + " cars), " + inside + " inside something, " + air + " at a wrong height");
        }
        /// <summary>Places from which paper and lightning come: is there a person, is the row drawn in the field view?</summary>
        void Chairs3(StringBuilder o)
        {
            int n = 0, hid = 0, empty = 0; Random q = new Random(4); List<Vec> men = new List<Vec>(), back = new List<Vec>(); foreach (KeyValuePair<int, Block> kv in crowd) if (!kv.Value.Tree) { float[] a = kv.Value.At.ToArray(); for (int i = 0; i + 11 < a.Length; i += 12) ((kv.Key & Rear) != 0 ? back : men).Add(new Vec(a[i], a[i + 1], a[i + 2])); }
            Dictionary<int, int> at = new Dictionary<int, int>(); for (int i = 0; i < 6000; i++) { Vec p; double x = q.NextDouble() * 400 - 200; if (!SeatAt(x, q.NextDouble(), out p)) continue; p.Y -= 4.6f; n++; double d0 = 1e9, d1 = 1e9; foreach (Vec m in men) d0 = Math.Min(d0, (m - p).Length); foreach (Vec m in back) d1 = Math.Min(d1, (m - p).Length); if (d1 < d0) { hid++; int k = (int)Math.Floor(p.X / 20) * 20; int c; at.TryGetValue(k, out c); at[k] = c + 1; } else if (d0 > 4) empty++; } o.AppendLine(n + " throws, " + hid + " from rows that the field view leaves out, " + empty + " more than 4 feet from anybody"); foreach (KeyValuePair<int, int> k in at) o.AppendLine("  hidden near x " + k.Key + ": " + k.Value);
        }
    }
    sealed partial class App
    {
        /// <summary>probe:what,what:name  measures the park of the running game (land, fans, fight, wall, holes, trees, chairs) and writes log/name.txt beside the pictures' folder.</summary>
        void Probe(string what, string name) { ParkModel p = Ballpark.Now; if (p == null) { Console.WriteLine("no park"); return; } string dir = System.IO.Path.Combine(TestDir, "../log"); System.IO.Directory.CreateDirectory(dir); p.Analyse(what, System.IO.Path.Combine(dir, name + ".txt")); Console.WriteLine("probe " + name); }
    }
}
#endif

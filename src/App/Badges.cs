using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace RbiSeason.App
{
    /// <summary>
    /// The marks on the caps of 1986, drawn here from points for the clubs that wore letters (outlines after the cap logos of that year). Places are in a square of 100 x 100, y down; how large a mark becomes is decided by the edges of what was drawn.
    /// Baltimore, Cleveland, Milwaukee and Toronto had pictures on their caps: those come from files (BadgeMap), and only when a file is missing a plain round badge with the initial stands in.
    /// </summary>
    static class Badges
    {
        const int White = 0xF7F6F1, Navy = 0x14224A, Royal = 0x1B43A8, Red = 0xC8102E, Orange = 0xF26A1B, Gold = 0xF7B51E;
        public static readonly string[] Codes = { "ATL", "BAL", "BOS", "CAL", "CHA", "CHN", "CIN", "CLE", "DET", "HOU", "KCA", "LAN", "MIL", "MIN", "MON", "NYA", "NYN", "OAK", "PHI", "PIT", "SDN", "SEA", "SFN", "SLN", "TEX", "TOR", "AL", "NL" };

        // ------------------------------------------------------------------ shapes

        /// <summary>An outline as a list of closed lines; solid parts run one way round and holes the other, so that parts laid over each other become one.</summary>
        sealed class Form
        {
            public readonly List<PointF[]> Rings = new List<PointF[]>();
            static double Area(IList<PointF> p) { double a = 0; for (int i = 0; i < p.Count; i++) { PointF q = p[i], r = p[(i + 1) % p.Count]; a += (double)q.X * r.Y - (double)r.X * q.Y; } return a; }
            public Form Ring(List<PointF> p, bool hole) { if (p.Count < 3) return this; if (Area(p) < 0 != hole) p.Reverse(); Rings.Add(p.ToArray()); return this; }
            public Form And(params Form[] more) { foreach (Form f in more) Rings.AddRange(f.Rings); return this; }
            public GraphicsPath Path() { GraphicsPath g = new GraphicsPath(FillMode.Winding); foreach (PointF[] r in Rings) g.AddPolygon(r); return g; }
            /// <summary>The same without its holes.</summary>
            public Form Solid() { Form f = new Form(); foreach (PointF[] r in Rings) if (Area(r) >= 0) f.Rings.Add(r); return f; }
            /// <summary>The same, moved, stretched about its corner and leaning to the right.</summary>
            public Form Set(double x, double y, double kx, double ky, double lean = 0) { Form f = new Form(); foreach (PointF[] r in Rings) { List<PointF> q = new List<PointF>(); foreach (PointF p in r) q.Add(new PointF((float)(x + p.X * kx - p.Y * lean), (float)(y + p.Y * ky))); f.Ring(q, Area(r) < 0); } return f; }
        }

        static double N(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
        /// <summary>Outlines written as points "x,y"; a point with ~ behind it lies on a curve, one with :r is a corner rounded with that radius, the others are sharp corners. "/" begins a hole, "+" another solid part.</summary>
        static Form Cut(string s)
        {
            Form f = new Form(); bool hole = false; List<PointF> p = new List<PointF>(); List<bool> soft = new List<bool>(); List<double> turn = new List<double>(); foreach (string t in (s + " +").Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (t == "/" || t == "+") { if (p.Count > 2) f.Ring(Round(Ease(p, turn, soft), soft), hole); p.Clear(); soft.Clear(); turn.Clear(); hole = t == "/"; continue; }
                bool c = t.EndsWith("~"); string[] q = t.TrimEnd('~').Split(',', ':'); p.Add(new PointF((float)N(q[0]), (float)N(q[1]))); soft.Add(c); turn.Add(q.Length > 2 ? N(q[2]) : 0);
            } return f;
        }
        /// <summary>Outlines followed point by point, in ten-thousandths of the mark's greater side: "x,y" goes straight there, "a,b,c,d,x,y" in a curve with the two guides a,b and c,d. "/" begins a hole, "+" another solid part.</summary>
        static Form Trace(string s)
        {
            Form f = new Form(); bool hole = false; List<PointF> p = new List<PointF>(); foreach (string t in (s + " +").Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (t == "/" || t == "+") { f.Ring(p, hole); p.Clear(); hole = t == "/"; continue; } string[] q = t.Split(','); double[] v = new double[q.Length]; for (int i = 0; i < v.Length; i++) v[i] = N(q[i]) / 100; if (v.Length == 2) { p.Add(new PointF((float)v[0], (float)v[1])); continue; }
                PointF a = p[p.Count - 1]; for (int k = 1; k <= 24; k++) { double u = k / 24.0, w = 1 - u, b0 = w * w * w, b1 = 3 * w * w * u, b2 = 3 * w * u * u, b3 = u * u * u; p.Add(new PointF((float)(b0 * a.X + b1 * v[0] + b2 * v[2] + b3 * v[4]), (float)(b0 * a.Y + b1 * v[1] + b2 * v[3] + b3 * v[5]))); }
            } return f;
        }
        /// <summary>Puts a small arc in the place of every corner that has a radius.</summary>
        static List<PointF> Ease(List<PointF> p, List<double> turn, List<bool> soft)
        {
            List<PointF> r = new List<PointF>(); List<bool> k = new List<bool>(); int n = p.Count; for (int i = 0; i < n; i++)
            {
                if (turn[i] <= 0) { r.Add(p[i]); k.Add(soft[i]); continue; } PointF a = Toward(p[i], p[(i + n - 1) % n], turn[i]), c = Toward(p[i], p[(i + 1) % n], turn[i]), b = p[i];
                for (int j = 0; j <= 10; j++) { double t = j / 10.0, u = 1 - t, w = .75, q = u * u + 2 * u * t * w + t * t; r.Add(new PointF((float)((u * u * a.X + 2 * u * t * w * b.X + t * t * c.X) / q), (float)((u * u * a.Y + 2 * u * t * w * b.Y + t * t * c.Y) / q))); k.Add(false); }
            } soft.Clear(); soft.AddRange(k); return r;
        }
        static PointF Toward(PointF a, PointF b, double d) { double x = b.X - a.X, y = b.Y - a.Y, n = Math.Max(1e-6, Math.Sqrt(x * x + y * y)); d = Math.Min(d, n * .5) / n; return new PointF((float)(a.X + x * d), (float)(a.Y + y * d)); }
        /// <summary>A closed line through the points: straight between corners, round through the soft ones.</summary>
        static List<PointF> Round(List<PointF> p, List<bool> soft)
        {
            int n = p.Count; List<PointF> r = new List<PointF>(); for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; PointF b = p[i], c = p[j]; if (!soft[i] && !soft[j]) { r.Add(b); continue; }
                double x = c.X - b.X, y = c.Y - b.Y, l = Math.Max(1e-6, Math.Sqrt(x * x + y * y)); x /= l; y /= l; double[] u = soft[i] ? Way(p[(i + n - 1) % n], b, c) : null, v = soft[j] ? Way(b, c, p[(j + 1) % n]) : null;
                if (u == null) u = Turned(v, x, y); if (v == null) v = Turned(u, x, y); double e = l * 2 / 3 / Math.Max(.6, 1 + u[0] * x + u[1] * y), f = l * 2 / 3 / Math.Max(.6, 1 + v[0] * x + v[1] * y);
                for (int k = 0; k < 24; k++) { double t = k / 24.0, w = 1 - t, q0 = w * w * w, q1 = 3 * w * w * t, q2 = 3 * w * t * t, q3 = t * t * t; r.Add(new PointF((float)(q0 * b.X + q1 * (b.X + u[0] * e) + q2 * (c.X - v[0] * f) + q3 * c.X), (float)(q0 * b.Y + q1 * (b.Y + u[1] * e) + q2 * (c.Y - v[1] * f) + q3 * c.Y))); }
            } return r;
        }
        /// <summary>The way a line has in b when a circle goes through all three points: points on a circle give a true circle, without flat places between them.</summary>
        static double[] Way(PointF a, PointF b, PointF c) { double x = b.X - a.X, y = b.Y - a.Y, u = c.X - b.X, v = c.Y - b.Y, p = Math.Max(1e-6, x * x + y * y), q = Math.Max(1e-6, u * u + v * v); x = x / p + u / q; y = y / p + v / q; p = Math.Max(1e-9, Math.Sqrt(x * x + y * y)); return new double[] { x / p, y / p }; }
        /// <summary>The same way seen from the other end of a stretch (x, y), so that the stretch becomes one even bow.</summary>
        static double[] Turned(double[] t, double x, double y) { double k = 2 * (t[0] * x + t[1] * y); return new double[] { k * x - t[0], k * y - t[1] }; }
        static Form Oval(double x, double y, double rx, double ry, bool hole = false, double turn = 0) { List<PointF> p = new List<PointF>(); double c = Math.Cos(turn), s = Math.Sin(turn); for (int i = 0; i < 96; i++) { double a = i * Math.PI / 48, u = Math.Cos(a) * rx, v = Math.Sin(a) * ry; p.Add(new PointF((float)(x + u * c - v * s), (float)(y + u * s + v * c))); } return new Form().Ring(p, hole); }
        static Form Star(double x, double y, double r, double r2) { List<PointF> p = new List<PointF>(); for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5, q = i % 2 == 0 ? r : r2; p.Add(new PointF((float)(x + Math.Sin(a) * q), (float)(y - Math.Cos(a) * q))); } return new Form().Ring(p, false); }

        // ------------------------------------------------------------------ painting

        /// <summary>What was painted so far, in the square of 100; the picture is made when its edges are known.</summary>
        sealed class Easel
        {
            struct Coat { public Form Form; public int Rgb; public double Rim; } readonly List<Coat> coats = new List<Coat>(); public readonly int Ground;
            public Easel(int ground) { Ground = ground; }
            public void Fill(int rgb, params Form[] f) { Coat c = new Coat(); c.Form = new Form().And(f); c.Rgb = rgb; coats.Add(c); }
            /// <summary>The same shape wider by rim on all sides, to be painted before it.</summary>
            public void Rim(int rgb, double rim, params Form[] f) { Coat c = new Coat(); c.Form = new Form().And(f); c.Rgb = rgb; c.Rim = rim; coats.Add(c); }
            public RectangleF Edges() { RectangleF b = RectangleF.Empty; bool any = false; foreach (Coat c in coats) { using (GraphicsPath p = c.Form.Path()) { RectangleF q = p.GetBounds(); q.Inflate((float)c.Rim, (float)c.Rim); b = any ? RectangleF.Union(b, q) : q; any = true; } } return b; }
            public void Paint(Graphics g)
            {
                foreach (Coat c in coats) using (GraphicsPath p = c.Form.Path()) using (SolidBrush b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(c.Rgb))))
                    {
                        if (c.Rim > 0) using (System.Drawing.Pen n = new System.Drawing.Pen(b, (float)c.Rim * 2)) { n.LineJoin = LineJoin.Round; g.DrawPath(n, p); } g.FillPath(b, p);
                    }
            }
        }
        /// <summary>How far apart two colours are for the eye, roughly 0..1.</summary>
        static double Apart(int a, int b) { double r = (a >> 16 & 255) - (b >> 16 & 255), g = (a >> 8 & 255) - (b >> 8 & 255), l = (a & 255) - (b & 255); return Math.Sqrt(r * r * .3 + g * g * .59 + l * l * .11) / 255; }

        /// <summary>The mark of a club as a square picture of s x s pixels with a clear border, made for a ground of this colour. w, h: how much of the square the mark fills.</summary>
        public static Bitmap Draw(string code, int ground, int s, out float w, out float h)
        {
            Easel e = new Easel(ground); Paint(e, code); RectangleF b = e.Edges(); Bitmap p = new Bitmap(s, s, PixelFormat.Format32bppPArgb); const float room = .90f; float k = s * room / Math.Max(1, Math.Max(b.Width, b.Height)); w = b.Width * k / s; h = b.Height * k / s;
            using (Graphics g = Graphics.FromImage(p)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TranslateTransform(s / 2f, s / 2f); g.ScaleTransform(k, k); g.TranslateTransform(-b.X - b.Width / 2, -b.Y - b.Height / 2); e.Paint(g); } return p;
        }

        // ------------------------------------------------------------------ the owner's own pictures

        static readonly string[] Kinds = { ".png", ".jpg", ".jpeg", ".gif", ".bmp" };
        /// <summary>The picture for a club in the folder of logos: CODE_cap for cap and helmet, else CODE; for the other places CODE, else CODE_cap. Null: there is none.</summary>
        public static string Find(string folder, string code, bool cap)
        {
            try { foreach (string n in cap ? new string[] { code + "_cap", code } : new string[] { code, code + "_cap" }) foreach (string k in Kinds) { string f = Path.Combine(folder, n + k); if (File.Exists(f)) return f; } } catch (ArgumentException) { } return null;
        }
        /// <summary>Like Draw, but from a picture file: a plain white ground is taken away, the empty border cut off, and a fine light line laid round the mark where it would be lost on this ground. Null when the file cannot be used.</summary>
        public static Bitmap FromFile(string file, int ground, int s, out float w, out float h)
        {
            w = h = 0; try
            {
                FileInfo f = new FileInfo(file); if (!f.Exists || f.Length < 32 || f.Length > 48 << 20) return null;
                using (FileStream q = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (!Whole(q)) return null;       // only half a file: Windows would draw the upper part of it
                    using (Image i = Image.FromStream(q, false, false))
                    {
                        if (i.Width < 8 || i.Height < 8 || (long)i.Width * i.Height > 64000000L) return null; const int Work = 720; double k = Math.Min(1, Work / (double)Math.Max(i.Width, i.Height)); int W = Math.Max(1, (int)(i.Width * k)), H = Math.Max(1, (int)(i.Height * k));
                        using (Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics g = Graphics.FromImage(b)) using (ImageAttributes a = new ImageAttributes()) { g.InterpolationMode = k < 1 ? InterpolationMode.HighQualityBicubic : InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.HighQuality; a.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(i, new Rectangle(0, 0, W, H), 0, 0, i.Width, i.Height, GraphicsUnit.Pixel, a); }
                            int[] p = new int[W * H]; Copy(b, p, false); if (Solid(p, W, H)) Bare(p, W, H); Sweep(p, W, H); int x0 = W, y0 = H, x1 = -1, y1 = -1; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if ((p[y * W + x] >> 24 & 255) > 40) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                            if (x1 - x0 < 3 || y1 - y0 < 3) return null; bool rim = Lost(p, W, x0, y0, x1, y1, ground); Copy(b, p, true); float cw = x1 - x0 + 1, ch = y1 - y0 + 1, line = rim ? Math.Max(cw, ch) * .022f : 0, z = s * .90f / (Math.Max(cw, ch) + 2 * line); w = (cw + 2 * line) * z / s; h = (ch + 2 * line) * z / s;
                            Bitmap o = new Bitmap(s, s, PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(o))
                            {
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.SmoothingMode = SmoothingMode.AntiAlias; RectangleF at = new RectangleF((s - cw * z) / 2, (s - ch * z) / 2, cw * z, ch * z), from = new RectangleF(x0, y0, cw, ch);
                                g.DrawImage(b, at, from, GraphicsUnit.Pixel);
                            } if (rim) Rim(o, line * z); return o;
                        }
                    }
                }
            }
            catch (Exception) { w = h = 0; return null; }       // broken, locked or not a picture at all: the game goes on with our own mark
        }
        /// <summary>Is a png complete? Goes from piece to piece up to the closing one; what a drawing program has written behind it does not matter. Other kinds are left to Windows.</summary>
        static bool Whole(Stream q)
        {
            byte[] b = new byte[8]; bool ok = true; if (q.Read(b, 0, 8) == 8 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G') for (ok = false; !ok && q.Read(b, 0, 8) == 8;) { long n = (long)b[0] << 24 | (long)b[1] << 16 | (long)b[2] << 8 | b[3]; ok = b[4] == 'I' && b[5] == 'E' && b[6] == 'N' && b[7] == 'D'; if (q.Position + n + 4 > q.Length) break; q.Position += n + 4; }
            q.Position = 0; return ok;
        }
        public static void Copy(Bitmap b, int[] p, bool back) { BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), back ? ImageLockMode.WriteOnly : ImageLockMode.ReadOnly, b.PixelFormat); try { for (int y = 0; y < b.Height; y++) { IntPtr q = new IntPtr(d.Scan0.ToInt64() + y * (long)d.Stride); if (back) Marshal.Copy(p, y * b.Width, q, b.Width); else Marshal.Copy(q, p, y * b.Width, b.Width); } } finally { b.UnlockBits(d); } }
        static bool Pale(int c) { int r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255; return Math.Min(r, Math.Min(g, b)) > 232; }
        /// <summary>Has the picture a white border without any hole in it?</summary>
        static bool Solid(int[] p, int w, int h) { int all = 0, pale = 0; for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; if (y > 0 && y < h - 1 && x > 0 && x < w - 1) { i += w - 2 - x; continue; } all++; if ((p[i] >> 24 & 255) < 250) return false; if (Pale(p[i])) pale++; } return pale > all * .7; }
        /// <summary>Takes away the white that is connected with the border; white inside the mark stays. The pixels along the new edge lose only their share of white.</summary>
        static void Bare(int[] p, int w, int h)
        {
            bool[] gone = new bool[w * h]; int[] list = new int[w * h]; int n = 0; for (int i = 0; i < w * h; i++) { int x = i % w, y = i / w; if ((x == 0 || y == 0 || x == w - 1 || y == h - 1) && Pale(p[i])) { gone[i] = true; list[n++] = i; } }
            for (int k = 0; k < n; k++) { int i = list[k], x = i % w; if (x > 0) Take(p, gone, list, ref n, i - 1); if (x < w - 1) Take(p, gone, list, ref n, i + 1); if (i >= w) Take(p, gone, list, ref n, i - w); if (i < w * (h - 1)) Take(p, gone, list, ref n, i + w); }
            for (int i = 0; i < w * h; i++)
            {
                if (gone[i]) { p[i] = 0xFFFFFF; continue; } int x = i % w, y = i / w; bool edge = x > 0 && gone[i - 1] || x < w - 1 && gone[i + 1] || y > 0 && gone[i - w] || y < h - 1 && gone[i + w]; if (!edge) continue;
                int c = p[i], a = 255 - Math.Min(c >> 16 & 255, Math.Min(c >> 8 & 255, c & 255)); if (a < 8) { p[i] = 0xFFFFFF; continue; } int o = 0; for (int q = 0; q < 24; q += 8) o |= Math.Max(0, Math.Min(255, 255 - (255 - (c >> q & 255)) * 255 / a)) << q; p[i] = a << 24 | o;
            }
        }
        /// <summary>Tiny loose specks beside the mark (small print) would only be dirt on a cap: they are left out.</summary>
        static void Sweep(int[] p, int w, int h)
        {
            int[] part = new int[w * h], list = new int[w * h]; List<int> size = new List<int>(); size.Add(0); int most = 0; for (int s = 0; s < w * h; s++)
            {
                if (part[s] != 0 || (p[s] >> 24 & 255) <= 24) continue; int no = size.Count, n = 0; part[s] = no; list[n++] = s; for (int k = 0; k < n; k++) { int i = list[k], x = i % w, y = i / w; for (int d = 0; d < 9; d++) { int a = x + d % 3 - 1, b = y + d / 3 - 1; if (a < 0 || b < 0 || a >= w || b >= h) continue; int j = b * w + a; if (part[j] == 0 && (p[j] >> 24 & 255) > 24) { part[j] = no; list[n++] = j; } } } size.Add(n); most = Math.Max(most, n);
            }
            for (int i = 0; i < w * h; i++) if (part[i] == 0 || size[part[i]] < most * .005) p[i] &= 0xFFFFFF;
        }
        /// <summary>Lays a light line of this width (pixels) round what is drawn, behind it. Each pixel learns its distance to the mark in two passes over the picture.</summary>
        static void Rim(Bitmap o, float wide)
        {
            int s = o.Width; int[] p = new int[s * s]; Copy(o, p, false); float[] d = new float[s * s]; for (int i = 0; i < d.Length; i++) { int a = p[i] >> 24 & 255; d[i] = a < 24 ? 1e6f : 1 - a / 255f; }
            for (int y = 1; y < s - 1; y++) for (int x = 1; x < s - 1; x++) { int i = y * s + x; d[i] = Math.Min(d[i], Math.Min(Math.Min(d[i - 1], d[i - s]) + 1, Math.Min(d[i - s - 1], d[i - s + 1]) + 1.4142f)); } for (int y = s - 2; y > 0; y--) for (int x = s - 2; x > 0; x--) { int i = y * s + x; d[i] = Math.Min(d[i], Math.Min(Math.Min(d[i + 1], d[i + s]) + 1, Math.Min(d[i + s + 1], d[i + s - 1]) + 1.4142f)); }
            for (int i = 0; i < p.Length; i++) { float k = Math.Max(0, Math.Min(1, wide + .5f - d[i])) * (1 - (p[i] >> 24 & 255) / 255f); if (k <= 0) continue; int q = 0; for (int n = 0; n < 32; n += 8) q |= Math.Min(255, (p[i] >> n & 255) + (int)(k * (n == 24 ? 255 : White >> n & 255) + .5f)) << n; p[i] = q; } Copy(o, p, true);
        }
        static void Take(int[] p, bool[] gone, int[] list, ref int n, int i) { if (gone[i] || !Pale(p[i])) return; gone[i] = true; list[n++] = i; }
        /// <summary>Would a good part of the mark's outline be lost on this ground?</summary>
        static bool Lost(int[] p, int w, int x0, int y0, int x1, int y1, int ground)
        {
            int all = 0, lost = 0, d = Math.Max(2, (x1 - x0) / 120); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    int c = p[y * w + x]; if ((c >> 24 & 255) < 200) continue; bool edge = x - d < x0 || x + d > x1 || y - d < y0 || y + d > y1 || (p[y * w + x - d] >> 24 & 255) < 60 || (p[y * w + x + d] >> 24 & 255) < 60 || (p[(y - d) * w + x] >> 24 & 255) < 60 || (p[(y + d) * w + x] >> 24 & 255) < 60; if (!edge) continue; all++; if (Apart(c & 0xFFFFFF, ground) < .24) lost++;
                } return lost > all * .22;
        }

        // ------------------------------------------------------------------ the marks

        static void Paint(Easel e, string code)
        {
            switch (code)
            {
                case "ATL": Atlanta(e); break; case "BOS": Boston(e); break; case "CAL": California(e); break; case "CHA": WhiteSox(e); break; case "CHN": Cubs(e); break; case "CIN": Cincinnati(e); break; case "DET": Detroit(e); break; case "HOU": Houston(e); break;
                case "KCA": KansasCity(e); break; case "LAN": LosAngeles(e); break; case "MIN": Minnesota(e); break; case "MON": Montreal(e); break; case "NYA": Yankees(e); break; case "NYN": Mets(e); break; case "OAK": Oakland(e); break; case "PHI": Philadelphia(e); break;
                case "PIT": Pittsburgh(e); break; case "SDN": SanDiego(e); break; case "SEA": Seattle(e); break; case "SFN": SanFrancisco(e); break; case "SLN": StLouis(e); break; case "TEX": Texas(e); break;
                case "BAL": Roundel(e, "BAL", Orange, 0x141414, White); break; case "CLE": Roundel(e, "CLE", Red, Navy, White); break; case "MIL": Roundel(e, "MIL", Gold, Royal, White); break; case "TOR": Roundel(e, "TOR", White, 0x1D66B8, Red); break;
                case "AL": AllStars(e, true); break; case "NL": AllStars(e, false); break; default: Roundel(e, code, White, Navy, Red); break;
            }
        }

        // letters that several marks share, in their own squares
        static Form BlockA() { return Cut("38,0 62,0 86,84 94,84 94,100 56,100 56,84 64,84 61,72 39,72 36,84 44,84 44,100 6,100 6,84 14,84 / 43,56 57,56 50,28"); }
        static Form BlockL() { return Cut("4,0 50,0 50,16 38,16 38,82 64,82 64,60 82,60 82,100 4,100 4,84 14,84 14,16 4,16"); }
        static Form BlockN() { return Cut("2,0 34,0 66,56 66,16 56,16 56,0 96,0 96,16 86,16 86,100 64,100 32,44 32,84 42,84 42,100 2,100 2,84 12,84 12,16 2,16"); }
        static Form BlockM() { return Cut("2,0 34,0 54,50 74,0 106,0 106,16 97,16 97,84 106,84 106,100 68,100 68,84 77,84 77,40 60,84 48,84 31,40 31,84 40,84 40,100 2,100 2,84 11,84 11,16 2,16"); }
        static Form BlockT() { return Cut("6,4 94,4 94,38 80,38 75,25 63,25 63,78 76,83 76,97 24,97 24,83 37,78 37,25 25,25 20,38 6,38"); }
        static Form FancyB() { return Cut("2,2 14,6~ 28,5~ 54,3~ 73,9~ 80,25~ 74,40~ 64,48 77,55~ 84,72~ 76,90~ 56,97~ 28,95~ 14,94~ 2,98 9,86~ 12,72~ 12,58 2,50 12,42 12,28~ 9,14~ / 33,20 45,19~ 53,29~ 46,41~ 33,41 / 33,57 47,57~ 57,69~ 48,82~ 33,81"); }
        /// <summary>The C of the wishbone: heavy at the back, thin necks, upright blades.</summary>
        static Form BladeC() { return Cut("99,3 97,20~ 99,41 92,31~ 81,20~ 66,15~ 45,24~ 36,50~ 45,76~ 66,85~ 81,80~ 92,69~ 99,59 97,80~ 99,97 91,91~ 81,94~ 60,99~ 34,95~ 11,78~ 2,50~ 11,22~ 34,5~ 60,1~ 81,6~ 91,9~"); }

        // <traced> the 22 letter marks of 1986, each part followed on the picture of the real cap logo; only the colour of the cloth is the game's own
        static void Atlanta(Easel e) { e.Fill(White, Trace("8667,-13 8662,158,8617,206,8532,347 7769,1618,7199,3016,7085,4505 7067,4737,7047,5054,7075,5285 7793,5010,8452,4611,8582,3788 8612,3599,8620,3328,8857,3591 9026,3778,9041,4238,8997,4473 8826,5393,7993,5869,7167,6123 7284,6855,7776,8127,8516,8406 8934,8564,9368,8067,9438,7678 9484,7420,9472,7294,9460,7038 9442,6645,9848,7165,9898,7297 10147,7955,9937,8933,9209,9197 7602,9779,6642,7523,6445,6295 6279,6317,6110,6352,5944,6376 5365,6460,4760,6510,4196,6680 3738,7619,2912,9376,1680,9347 809,9325,76,8845,1,7928 -17,7705,75,7326,262,7185 357,7350,289,7359,349,7505 583,8072,1198,8432,1805,8313 2330,8211,2708,7547,2971,7124 2047,7539 1977,7570,1983,7561,1911,7569 1897,7447,1908,7374,1964,7262 2283,6618,2896,6246,3551,6012 4440,4157,5549,2119,7216,846 7512,620,8331,74,8667,-13 / 4615,5781 5190,5739,5757,5626,6321,5511 6302,5195,6275,4882,6265,4570 6247,4006,6322,3468,6364,2907 5654,3484,5019,4952,4615,5781")); }
        static void Boston(Easel e) { Form w = Trace("7067,2917 6848,3050,6645,3254,6553,3484 6260,4214 6153,4481,5894,4792,5685,5002 5899,5215,6153,5527,6263,5798 6558,6531 6651,6763,6853,6954,7066,7087 6802,7292,6505,7539,6375,7851 6076,8569 5954,8861,5445,9431,5166,9601 4240,10166,3284,10133,2381,9525 1606,10307,350,10048,-1,8995 742,9033,1528,8556,1528,7743 1528,6095 1528,5612,1189,5227,788,5002 1190,4796,1528,4382,1528,3915 1528,2267 1528,1937,1349,1558,1087,1349 733,1067,443,1010,-1,1009 348,-48,1606,-299,2387,482 3385,-260,4773,-125,5612,793 5749,943,6013,1282,6087,1459 6385,2177 6507,2471,6821,2721,7067,2917 / 3014,1750 3014,3979 3239,4216,3409,4321,3733,4353 4220,4401,4769,4057,4771,3530 4773,3251,4653,3104,4464,2915 5056,2323,4744,1459,3917,1378 3540,1342,3270,1475,3014,1750 / 3014,6029 3014,8255 3270,8513,3495,8654,3873,8629 4734,8571,5067,7720,4464,7090 5453,6228,3880,5013,3014,6029"); if (Apart(e.Ground, Navy) > .25) { e.Rim(Navy, 2.2, w); e.Fill(Navy, w.Solid()); } e.Fill(White, w); e.Fill(0xCA0629, Trace("6579,2918 6274,3216,6251,3497,6129,3876 5989,4314,5621,4749,5226,4998 5496,5197,5803,5526,5922,5829 6217,6584 6285,6759,6437,6951,6574,7088 6027,7566,6060,7703,5814,8332 5256,9758,3473,10146,2356,9105 1931,9821,1011,9882,459,9258 916,9134,1204,9004,1515,8628 1698,8408,1830,8030,1830,7745 1830,6075 1830,5668,1600,5284,1316,5000 1598,4718,1830,4344,1830,3938 1830,2337 1830,1511,1252,901,458,753 739,442,964,320,1387,322 1759,323,2190,550,2351,894 2907,443,3347,273,4067,326 4838,383,5476,941,5849,1594 6189,2189,5952,2365,6579,2918 / 2712,5963 2712,8327 3008,8702,3323,8902,3809,8902 4802,8901,5405,7981,4881,7090 5706,5780,3667,4640,2712,5963 / 2712,1692 2712,4038 3621,5357,5719,4247,4881,2912 5743,1402,3558,400,2712,1692")); }
        static void California(Easel e) { Form w = Trace("3185,790 3736,790 6924,10000 5536,10000 5078,8680 1839,8680 1380,10000 2,10000 + 3462,-14 3583,356 3333,356 / 3458,3990 2392,7077 4522,7077"), g = Trace("3606,370 3739,372,3898,397,4031,410 4566,464,5685,871,5460,1595 5339,1981,4787,2250,4421,2338 3800,2470,3050,2460,2456,2328 1882,2179,1061,1644,1602,990 1931,592,2691,397,3188,381 3330,374,3470,366,3606,370 / 4268,1975 4600,1910,5075,1730,5097,1430 5085,1190,4730,1010,4513,930 4317,854,3985,796,3762,787 3560,780,3350,780,3159,794 2900,812,2620,850,2421,923 2170,1020,1835,1175,1835,1425 1850,1690,2295,1881,2612,1968 3100,2085,3720,2090,4268,1975"); e.Fill(0xF5D02E, g); e.Fill(White, w); e.Fill(0xC1033B, Trace("3463,828 6534,9721 5731,9721 5277,8404 1647,8404 1188,9721 386,9721 / 3459,3163 2003,7353 4916,7353")); }
        static void WhiteSox(Easel e) { e.Fill(White, Trace("3757,0 6101,0 6348,0,6548,184,6548,433 6548,2043 6548,2280,6372,2486,6127,2486 3705,2486 3465,2486,3274,2294,3274,2053 3274,784 3274,638,3254,358,3321,237 3422,56,3553,0,3757,0 + 3006,0 3006,678 866,678 770,678,768,710,768,796 769,881,772,902,862,902 2421,902 2686,902,3006,1093,3006,1384 3006,2138 3006,2338,2778,2486,2595,2486 0,2486 0,1832 2190,1832 2262,1832,2290,1824,2284,1733 2278,1636,2318,1572,2188,1572 558,1572 292,1572,0,1360,0,1076 0,426 0,172,211,0,453,0 + 8384,711 8914,126 8988,44,9113,0,9227,0 10000,0 10000,653 9420,653 8887,1242 9341,1832 10000,1832 10000,2486 9207,2486 9096,2486,8981,2438,8909,2357 8387,1776 7852,2365 7779,2446,7659,2486,7551,2486 6765,2486 6765,1832 7349,1832 7880,1244 7345,653 6765,653 6765,0 7544,0 7658,0,7780,44,7856,128 / 4045,756 4045,1728 4045,1813,4067,1832,4152,1832 5672,1832 5766,1832,5779,1800,5779,1713 5779,766 5779,676,5753,653,5664,653 4176,653 4090,653,4045,657,4045,756")); }
        static void Cubs(Easel e) { e.Fill(White, Trace("9481,7231 8665,8871,7019,9934,5189,10002 3358,10071,1637,9133,702,7558 -233,5984,-233,4024,703,2449 1638,875,3360,-62,5190,6 7020,75,8667,1139,9481,2779 7455,4029 7086,3101,6226,2461,5232,2374 4237,2287,3278,2768,2754,3618 2230,4468,2230,5540,2754,6390 3278,7240,4236,7721,5231,7635 6226,7548,7086,6908,7455,5980 9481,7231")); e.Fill(0xCA0729, Trace("8976,7368 8136,8781,6608,9642,4964,9630 3320,9617,1806,8733,988,7307 170,5881,169,4128,988,2702 1806,1276,3320,392,4964,379 6608,367,8135,1228,8975,2641 7613,3481 7070,2552,6073,1983,4997,1987 3921,1991,2929,2568,2393,3502 1857,4435,1859,5583,2398,6514 2936,7445,3930,8019,5006,8020 6082,8021,7077,7449,7618,6519 8976,7368")); }
        static void Cincinnati(Easel e) { e.Fill(White, Trace("10008,2383 8382,2383 7304,995,4679,855,3346,1930 2837,2340,2379,2977,2448,3660 2613,5274,4400,5946,5817,5847 6729,5782,7600,5437,8294,4826 9960,4826 9247,5999,8099,6710,6777,6983 5861,7172,4460,7121,3590,6776 2655,6406,2079,5682,1426,4956 953,4429,579,3924,-13,3502 268,3341,574,2995,795,2754 803,2745,826,2727,828,2724 1673,1716 1687,1700,1754,1636,1778,1611 2836,500,4030,-19,5567,0 7222,20,9157,778,9968,2308 9980,2331,9995,2359,10008,2383")); }
        static void Detroit(Easel e) { e.Fill(White, Trace("5328,500 5663,1123,6200,1769,6875,2034 6644,2265,6513,2385,6513,2736 6513,6768 6513,7175,6711,7402,6955,7697 5910,7896,5130,8293,4540,9208 3864,8640,3075,8313,2187,8327 1091,8343,457,9071,65,10024 9,9804,14,9656,47,9434 218,8259,1063,7459,2254,7375 2651,6980,2691,6787,2691,6239 2524,6263,2301,6258,2133,6236 2017,6866,1613,7333,1027,7577 785,7678,688,7503,883,7341 1115,7149,1288,6804,1288,6500 1288,5061 919,5061,735,5142,427,5315 -130,5628,103,4551,1288,4352 1288,3906 927,3906,715,3957,408,4135 -135,4449,29,3407,1305,3172 1409,2496,1773,2257,2249,1833 1342,1614,460,1062,49,196 0,93,7,112,2,-1 157,30,159,48,277,149 1743,1397,3680,1351,5328,500 / 3560,5429 3560,5950,3593,6283,3316,6753 3163,7011,2976,7192,2731,7364 3377,7435,3679,7527,4270,7787 4654,7485,4926,7290,5396,7134 5396,5407 4747,5264,4205,5233,3560,5429 / 3936,1961 3550,2436,3560,2820,3560,3406 4213,3599,4740,3567,5396,3427 5396,2230 4907,1749 4581,1864,4276,1914,3936,1961 / 3560,3828 3560,5010 4135,4817,4814,4845,5396,4989 5396,3844 4773,4007,4180,3995,3560,3828 / 2209,2886 2186,2973,2157,3114,2157,3203 2157,5889 2361,5899,2489,5900,2691,5871 2691,5038,2697,4205,2694,3373 2694,3213,2714,3098,2755,2944 2544,2878,2427,2876,2209,2886 / 2343,2538 2552,2557,2690,2587,2890,2646 3078,2378,3268,2191,3518,1983 3271,1983,3058,1973,2812,1948 2595,2129,2481,2297,2343,2538")); }
        static void Houston(Easel e) { e.Fill(0xFF4819, Trace("4996,-25 6308,3845 10022,3845 6947,6449 8046,9960 4995,7783 1916,9973 2994,6453 -24,3845 3717,3845")); e.Fill(White, Trace("2502,3003 4625,3003 4625,3873 4053,3873 4053,5079 5924,5079 5924,3873 5347,3873 5347,3003 7474,3003 7474,3873 6736,3873 6736,7329 7474,7329 7474,8237 5347,8237 5347,7329 5924,7329 5924,5993 4053,5993 4053,7329 4625,7329 4625,8237 4320,8237 2502,8237 2502,7329 3240,7329 3240,3873 2502,3873")); }
        static void KansasCity(Easel e) { e.Fill(White, Trace("1,0 2558,0 2558,341 2080,389,1811,704,1811,1182 1811,3227 1998,3122 2472,2431,2972,1753,3408,1042 3518,862,3574,780,3618,565 3547,296,3280,348,3042,329 3042,0 5300,0 5300,333 4678,333,4475,447,4096,951 3594,1621,3078,2340,2627,3046 3458,3117,3990,3702,4420,4359 4427,4371,4455,4404,4457,4408 5025,5409 5064,5477,5162,5585,5219,5647 5110,4754,5351,3883,5903,3179 6663,2209,7629,2051,8773,2351 9209,2465,9341,2371,9434,1938 9830,1938 9830,4493 9491,4493 9372,3356,8841,2437,7567,2553 5768,2718,5914,6270,6398,7459 6793,8429,7604,9146,8708,8777 9076,8654,9441,8280,9532,7902 9586,7676,9139,7707,9204,7347 9319,6707,10483,7060,9772,8318 9103,9504,7396,9415,6421,8683 5783,8205,5157,7297,4805,6587 3954,4868 3780,4516,3384,3933,3031,3730 2549,3452,2228,3529,1811,3870 1811,5751 1810,5931,1884,6202,2016,6332 2270,6583,2441,6560,2769,6586 2769,6917 1,6917 1,6586 289,6565,447,6586,692,6396 868,6259,962,5987,962,5772 962,1204 962,849,836,543,490,403 321,334,179,341,1,337")); }
        static void LosAngeles(Easel e) { e.Fill(White, Trace("2411,3 2411,874 1644,874 1644,6628 2090,6628 3089,2469 4460,2469 5457,6628 5931,6628 5931,5190 6950,5190 6950,7551 5675,7551 6042,9067 6783,9067 6783,9996 4316,9996 4316,9067 5057,9067 4708,7551 2838,7551 2486,9067 3233,9067 3233,9996 759,9996 759,9067 1507,9067 1871,7551 1,7551 1,6674 759,6674 759,874 42,874 42,3 / 3771,3462 3051,6628 4498,6628")); }
        static void Minnesota(Easel e) { Form c = Trace("1705,6683 1390,6260,862,5822,457,5464 311,5335,135,5177,-23,5064 616,4756,1432,3802,1916,3275 2634,2492,3700,1964,4719,1800 5150,1731,5680,1668,6135,1702 6520,1731,7118,1866,7446,1979 8607,2378,9739,3252,9986,4513 10000,4590,10000,4598,10000,4682 8616,4682 8292,3632,7091,3196,6144,3088 5690,3042,5170,3058,4680,3144 3722,3316,2387,3990,2439,5141 2483,6112,3585,6709,4415,6892 4640,6941,4860,6988,5082,7001 5250,7011,5410,7022,5570,7029 5690,7034,5790,7017,5888,7003 6060,6980,6267,6962,6440,6924 7204,6759,8049,6396,8471,5670 9945,5670 9576,6782,8850,7402,7821,7895 7505,8046,7174,8162,6846,8230 6520,8297,6190,8345,5874,8371 5470,8404,5030,8388,4629,8328 3519,8176,2400,7618,1705,6683"); e.Rim(White, 1.6, c); e.Fill(0xBE0F34, c); e.Fill(White, Trace("9512,423 9458,990,9570,1832,9658,2405 9146,2317,8664,1767,8533,1279 7721,1038,6725,928,5874,907 5874,7002 5829,7005,5586,7030,5570,7029 5082,7001 4998,6997,4884,6979,4795,6970 4801,6089,4819,5196,4823,4319 4825,3800,4835,3256,4846,2740 4859,2138,4852,1517,4855,908 4229,919,3589,981,2970,1048 2728,1074,2482,1118,2239,1151 2016,1847,1584,2143,925,2389 1126,1970,1160,875,1156,383 2773,38,4446,-41,6096,15 7164,51,8311,155,9356,388 9408,400,9458,412,9512,423 + 5874,8371 5874,8815 6630,9761 4188,9761 4784,8774 4784,8352 5108,8378,5553,8408,5874,8371")); }
        static void Montreal(Easel e) { Form all = Trace("6273,811 6646,123,7016,-84,7795,49 8306,136,8612,543,8425,1060 7579,3398 8598,2660,9918,3093,9993,4415 10068,5710,8757,6984,7471,6946 6846,6928,6129,6693,5877,6063 5557,6483,4955,7051,4389,6765 4091,6614,4025,6329,3972,6029 3155,6934,1803,7270,742,6608 -119,6070,-191,4656,335,3855 926,2953,2157,2613,3016,3376 4034,640 4229,116,5049,-117,5542,60 5979,217,6155,352,6273,811"); e.Rim(White, 3, all); e.Fill(White, all); e.Fill(0x002E89, Trace("6273,811 6646,123,7017,-84,7795,49 8307,136,8612,543,8425,1060 7579,3398 8598,2660,9917,3093,9993,4415 10067,5708,8758,6988,7470,6946 6844,6925,6130,6695,5877,6063 5564,6474,4983,7026,4425,6782 4106,6643,4021,6343,3973,6027 4468,5450,4816,4650,5107,3954 5100,3891 5467,3097,5775,2253,6060,1426 6586,-98,4477,-197,4140,731 3134,3493 3015,3382 4034,640 4229,116,5049,-117,5542,60 5979,217,6155,352,6273,811")); e.Fill(0xE70023, Trace("1455,5301 1490,5629,1551,5823,1838,6013 2498,6450,3545,6054,4055,5535 4497,5086,4779,4529,5055,3973 5090,3902,5071,3950,5094,3924 5093,3964,5114,3925,5082,4009 4839,4636,4351,5659,3874,6133 3056,6946,1846,7221,811,6654 -103,6155,-214,4658,335,3859 932,2991,1931,2663,2856,3249 3178,3453,3261,3703,3319,4055 3444,4807,2949,5344,2226,5458 1944,5502,1703,5437,1455,5301 / 1543,4915 1784,5052,2001,5059,2173,4816 2430,4453,1801,4118,1543,4915")); }
        static void Yankees(Easel e) { e.Fill(White, Trace("3636,-11 3322,1012,3447,1494,3758,2479 3975,3165,4243,3823,4585,4466 4982,3707,5349,2932,5655,2126 5866,1569,5992,720,5845,135 6418,479,7071,1092,7428,1656 7156,1742,7035,1773,6825,1983 6443,2366,6125,3240,5900,3750 5646,4323,5410,4916,5129,5478 5525,5808,5954,6096,6331,6446 6504,6607,6646,6761,6806,6937 6613,6111,6511,5337,6588,4490 6665,3647,6931,2628,7646,2093 8120,2244,8526,2538,8877,2887 7726,3404,7579,4597,7624,5717 7655,6493,7995,8020,8735,8414 8798,8448,8883,8490,8953,8521 8478,9048,7828,9597,7252,10013 7113,8271,6354,7232,4953,6238 4921,7001,4898,7777,4940,8540 4967,9021,5224,9332,5593,9623 4819,9714,3895,9741,3134,9556 3993,8963,3852,7978,3892,7079 3910,6665,3879,6222,3880,5804 3880,5700,3846,5584,3817,5480 3049,4892,2519,4410,1853,3709 2205,4753,2141,5636,1957,6703 1953,6730,1937,6843,1935,6853 1582,8380 1553,8502,1541,8748,1521,8885 1468,9238,1466,9587,1469,9950 909,9574,428,9252,-8,8723 1136,6712,2089,4780,176,2853 500,2361,950,1920,1470,1640 1800,2601,2492,3540,3298,4163 3383,4228,3472,4287,3560,4350 3290,3387,2846,2040,1916,1524 2251,835,2951,299,3636,-11")); }
        static void Mets(Easel e) { e.Fill(0xFF6720, Trace("1761,324 2034,72,2327,-80,2700,34 3074,148,3198,797,2851,704 2519,615,2342,844,2235,1127 4772,3785 5102,3414,5391,3173,5853,2982 5853,1500 5853,1141,5641,570,5185,702 4828,805,4951,149,5328,34 5695,-79,5999,71,6265,324 6581,38,6996,-152,7377,135 7557,270,7687,791,7351,702 6867,574,6678,1160,6678,1534 6678,2861 7388,2904,8095,3370,8015,4157 7965,4645,7229,4899,7285,4502 7351,4041,7103,3806,6678,3693 6678,5654 6678,6025,6866,6610,7344,6485 7712,6388,7576,7025,7209,7153 6853,7278,6523,7106,6268,6862 5906,7199,5359,7394,5037,6899 4953,6770,4906,6416,5182,6484 5594,6584,5764,6224,5831,5884 4870,4877 4662,5254,4480,5821,4480,6249 4480,7614 4480,8115,4644,8980,5127,9241 5392,9384,5514,9345,5791,9284 5975,9617,5620,9915,5324,9969 4669,10090,4324,9770,4007,9234 3287,10574,1904,9870,2226,9283 2634,9376,2809,9365,3114,9052 3372,8789,3535,8085,3535,7728 3535,6217 3535,5985,3429,5516,3341,5297 3087,4666,2770,4233,2175,3884 2175,5662 2175,6040,2366,6612,2848,6483 3216,6385,3080,7125,2573,7188 2249,7228,1991,7078,1761,6861 1387,7220,793,7399,507,6846 441,6719,432,6413,677,6485 1133,6618,1348,6050,1348,5690 1348,3692 920,3798,662,4041,732,4502 791,4891,54,4659,4,4156 -76,3362,633,2901,1348,2861 1348,1485 1349,1129,1125,568,677,703 316,811,441,82,910,9 1258,-45,1510,87,1761,324 / 2175,2050 2175,2986 3077,3367,3645,4196,4007,5073 4123,4815,4222,4597,4370,4353 / 5853,3878 5616,4009,5470,4124,5279,4315 5853,4922")); }
        static void Oakland(Easel e) { e.Fill(White, Trace("4942,5909 2942,5909 2480,7364 2804,7398,3023,7444,3332,7548 3654,7271,4056,6985,4486,7185 2999,9021 2675,8623,2260,8476,1756,8499 1041,8532,413,8916,39,9528 -191,8515,666,7684,1583,7437 2778,3790 2840,3599,2772,3357,2624,3223 2322,2951,1994,3068,1695,3274 1785,2891,1927,2696,2262,2490 2571,2300,2874,2299,3180,2502 3472,1667 3569,1390,3503,1008,3203,883 2773,703,2436,966,2155,1269 2295,821,2413,581,2809,303 3222,14,4096,-145,4522,176 4720,325,4928,615,4997,851 6383,5560 6482,5898,6792,7107,6990,7299 7304,7602,7584,7087,7623,6814 7652,6608,7859,6654,7895,6917 8011,7761,7449,8773,6533,8845 6084,8880,5695,8484,5578,8083 5007,6126 4987,6056,4965,5982,4942,5909 + 9805,2860 9422,3200 9199,2974,8946,2910,8636,2939 8462,2956,8278,3070,8334,3266 8406,3520,9080,3546,9299,3632 10021,3911,10295,4550,9579,5046 8956,5478,8098,5163,7569,4716 7909,4313 8195,4532,8859,4871,9182,4617 9481,4382,9027,4163,8818,4121 8394,4035,7474,3781,7640,3182 7796,2622,8328,2380,8876,2431 9271,2467,9524,2576,9805,2860 + 6519,2386 7313,2386 7313,3256 7313,3457,6934,3977,6797,4144 6434,4144 6646,3896,6806,3653,6934,3353 6519,3353 / 3986,2613 3268,4870 4641,4870")); }
        static void Philadelphia(Easel e) { e.Fill(White, Trace("2744,4646 2763,4557,2748,4342,2751,4232 2760,3860,2884,3243,3296,3113 3833,2943,3911,3684,4448,3620 4846,3572,4893,3073,4700,2789 4343,2261,3554,2247,3119,2688 2738,3074,2679,3720,2694,4223 2695,4252,2693,4295,2695,4324 2859,7667 2933,9181,1178,9699,12,10005 12,3863 10,3367,145,2732,340,2278 962,830,2545,-63,4096,10 5616,82,6914,1207,7156,2719 7361,4002,6922,5105,5794,5782 4817,6368,3392,6185,2887,5060 2824,4919,2809,4770,2744,4646 / 4929,3212 4845,3486,4775,3667,4465,3724 4192,3775,3903,3537,3739,3339 3447,2985,2970,3325,2981,3714 2995,4201,3301,4541,3785,4591 4664,4683,5029,3997,4929,3212")); }
        static void Pittsburgh(Easel e) { e.Fill(0xFFC82E, Trace("5304,-12 5572,776,6169,1479,6997,1695 6653,2295,6581,2895,6614,3571 6633,3945,6820,4505,7038,4807 6030,5130,5512,5684,5302,6296 4985,6005,4772,5887,4340,5833 4314,5829,4269,5824,4247,5824 1870,5824 1870,8055 1870,8401,2059,8645,2354,8798 1864,10000 491,10000 1,8799 309,8633,493,8397,493,8036 493,2397 493,2042,302,1799,-1,1639 489,406 4151,406 4625,407,4950,312,5304,-12 / 1870,1599 1870,4592 4745,4592 5137,4592,5441,4396,5441,3970 5441,2267 5441,1859,5104,1599,4715,1599")); }
        static void SanDiego(Easel e) { e.Fill(0xE55302, Trace("5517,1488 4476,1488 4476,1268,4531,1055,4238,1055 1272,1055 1109,1055,1045,1124,1045,1284 1045,3328 1045,3481,1113,3543,1262,3543 2226,3543 2226,2806 1737,2806 1737,1754 6387,1754 6971,1754,7526,2358,7526,2936 7526,8167 7526,8782,7603,9226,7114,9692 6946,9852,6622,10000,6389,10000 1737,10000 1737,8948 2226,8948 2226,8253 1180,8253 568,8253,0,7674,0,7065 0,5583 1045,5583 1045,6976 1045,7133,1111,7198,1267,7198 2226,7198 2226,4598 1162,4598 564,4598,0,4011,0,3417 0,1184 0,576,575,0,1184,0 4328,0 4689,0,5095,222,5294,523 5533,884,5517,1074,5517,1488 / 3267,2806 3267,3543 4324,3543 4548,3543,4807,3641,4989,3763 5269,3949,5517,4354,5517,4695 5517,7107 5517,7358,5359,7681,5192,7860 4986,8082,4649,8253,4342,8253 3267,8253 3267,8948 6262,8948 6409,8948,6482,8884,6482,8734 6482,3029 6482,2863,6407,2806,6249,2806 / 3267,4598 3267,7198 4261,7198 4412,7198,4476,7125,4476,6978 4476,4827 4476,4667,4407,4598,4246,4598")); }
        static void Seattle(Easel e) { e.Fill(0x002878, Trace("6441,3318 9800,3505 10047,3519,10049,3666,9873,3804 7886,5366 8240,6269 9218,6331 9402,6343,9418,6431,9312,6563 8055,8129 8252,9351 8283,9546,8166,9556,8021,9473 5769,8185 5013,8823 4233,8148 1882,9506 1741,9587,1657,9549,1705,9381 2046,8195 602,6538 486,6404,522,6302,704,6293 1725,6240 2048,5373 88,3736 -83,3593,14,3485,210,3475 3429,3315 4725,176 4825,-67,5047,-59,5151,191")); e.Fill(White, Trace("6441,3318 9800,3505 10047,3519,10049,3666,9873,3804 7886,5366 8240,6269 9218,6331 9402,6343,9418,6431,9312,6563 8055,8129 8252,9351 8283,9546,8166,9556,8021,9473 5769,8185 5013,8823 4233,8148 1882,9506 1741,9587,1657,9549,1705,9381 2046,8195 602,6538 486,6404,522,6302,704,6293 1725,6240 2048,5373 88,3736 -83,3593,14,3485,210,3475 3429,3315 4725,176 4825,-67,5047,-59,5151,191 + 4934,1050 6077,3822 8800,3981 7413,5072 7036,4119 6946,4139,6625,4157,6559,4133 6174,3997 6116,3977,5908,3993,5831,4004 5419,2753 4513,2753 4173,3994 3696,3900,3450,4244,2902,4119 2535,5088 1111,3945 3792,3821 + 6114,7426 7547,8258 7588,8617 5886,7630 + 3889,7401 4119,7604 2493,8543 2616,8131 / 3607,3571 384,3707 2359,5288 1918,6448 1016,6489 942,6492,938,6501,862,6530 2320,8187 2053,9107 4261,7832 5013,8482 5739,7869 7931,9123 7790,8038 8964,6564 8353,6503 8271,6495,8174,6492,8088,6485 7611,5258 9535,3744 6265,3571 4935,345")); e.Fill(0xFFCC00, Trace("4659,2977 5252,2977 5673,4231 5754,4223,6106,4201,6158,4218 6534,4342 6541,4345,6584,4337,6597,4337 6704,4342,6783,4345,6891,4323 7819,6747 8430,6791 7536,7890 6108,7058 5008,7980 3906,7024 2477,7855 1519,6765 2120,6765 3048,4336 3311,4360,3395,4348,3642,4253 3808,4189,4159,4188,4341,4204 / 4772,3119 4454,4380 4266,4325,4029,4330,3838,4357 3589,4392,3434,4538,3152,4463 2218,6905 1834,6905 2513,7667 3889,6870 3635,6870 3752,5550 3771,5330,3899,5272,4089,5224 4305,5283,4428,5360,4413,5611 4340,6870 3947,6870 5012,7785 6064,6905 5669,6905 5595,5574 5583,5349,5720,5268,5914,5228 6125,5277,6215,5348,6234,5572 6346,6905 6127,6905 7499,7704 8136,6915 7714,6886 6790,4467 6717,4482,6635,4486,6562,4478 6549,4477,6506,4485,6499,4483 6114,4356 6024,4326,5685,4375,5575,4415 5144,3119 / 3786,6729 4203,6729 4273,5607 4283,5443,4227,5417,4092,5362 3955,5406,3902,5431,3888,5586 / 5799,6765 6198,6765 6099,5576 6075,5285,5713,5294,5731,5606")); }
        static void SanFrancisco(Easel e) { e.Fill(0xE55302, Trace("6203,1426 5217,1426 5217,1171 5217,1032,5176,980,5032,980 1178,980 1034,980,993,1032,993,1171 993,3430 993,3551,1032,3615,1162,3616 2002,3616 2002,2773 1378,2773 1378,1830 7027,1830 7027,3427 6092,3427 6092,2773 2942,2773 2942,3616 5286,3616 5757,3616,6209,4050,6209,4526 6209,7289 6209,7751,5758,8190,5298,8190 2942,8190 2942,9054 3976,9054 3976,10000 972,10000 972,9054 2002,9054 2002,8190 925,8190 436,8190,5,7730,5,7246 5,5426 993,5426 993,7080 993,7191,1027,7255,1149,7255 2002,7255 2002,4620 911,4620 452,4620,5,4178,5,3717 5,901 5,412,475,1,958,1 5244,1 5727,1,6203,412,6203,901 / 2942,4620 2942,5426 4376,5426 4376,6369 2942,6369 2942,7255 5040,7255 5190,7255,5217,7194,5217,7057 5217,4807 5217,4665,5169,4620,5028,4620")); }
        static void StLouis(Easel e) { e.Fill(0x0C2340, Trace("1075,0 3547,0 3547,1292 2999,1292 3004,1450,3004,1398,3173,1404 4049,1436,4945,1563,5796,1760 6320,1881,6901,1745,7412,1601 6453,3197 7038,4254 5914,4254 5914,4381 7235,4547,8052,5609,7678,6919 7172,8689,4443,8754,3001,8373 3001,8624 6385,8624 6822,8624,7059,8311,7321,8017 8289,9064 8024,9348,7896,9503,7553,9707 7296,9860,6858,10000,6557,10000 1075,10000 1075,8624 1621,8624 1621,7954 1158,7782,776,7598,330,7400 1207,6256 1621,6450 1621,5639 969,5443,479,5103,193,4472 -363,3245,316,1837,1621,1479 1621,1292 1075,1292 / 3001,5711 3001,6941 3852,7147,4835,7280,5682,7010 6004,6907,6339,6683,6295,6295 6263,6009,6164,5913,5914,5795 5914,6411 4597,6411 4597,5711 / 3001,2770 3001,4349 4605,4349 4605,4254 3469,4254 4131,3064 5518,3050 4939,2858,3633,2770,3001,2770 / 1621,2902 1425,3088,1308,3241,1303,3525 1297,3837,1395,4027,1621,4234")); e.Fill(White, Trace("1369,293 3256,293 3256,997 2707,997 2707,1699 3701,1682,4730,1820,5696,2040 6068,2125,6416,2116,6791,2051 6251,2961 5124,2551,3899,2476,2707,2475 2707,4641 4891,4641 4891,3960 3971,3960 4302,3358 6204,3358 6542,3960 5622,3960 5622,4636 6560,4704,7466,5227,7471,6265 7476,7466,6564,8009,5497,8186 4575,8339,3607,8253,2707,7997 2707,8924 6366,8924 6740,8924,7076,8719,7329,8458 7891,9065 7535,9433,7030,9711,6511,9711 1369,9711 1369,8924 1914,8924 1914,7753 1525,7611,1169,7461,793,7288 1298,6626 1914,6897 1914,5401 1220,5253,676,4933,418,4243 -18,3082,702,1942,1914,1717 1914,997 1369,997 / 2707,5416 2707,7166 3256,7298,3695,7405,4260,7446 5110,7508,6852,7358,6553,6088 6449,5646,6033,5474,5622,5433 5622,6124 4891,6124 4891,5416 / 1914,4653 1914,2445 1137,2653,781,3404,1149,4122 1319,4454,1565,4577,1914,4653")); }
        static void Texas(Easel e) { e.Fill(White, Trace("2,-3 9998,-3 9998,4057 8301,4057 8301,2159 5835,2159 5835,7208 8371,7208 8371,9336 1629,9336 1629,7208 4165,7208 4165,2159 1699,2159 1699,4057 2,4057")); e.Fill(0xE70023, Trace("9710,286 9710,3768 8604,3768 8604,1845 5557,1845 5557,7491 8084,7491 8084,9049 1916,9049 1916,7491 4452,7491 4452,1845 1409,1845 1409,3768 299,3768 299,286")); }
        /// <summary>The two all-star teams of the cartridge: the letters of the league under three stars.</summary>
        static void AllStars(Easel e, bool american)
        {
            Form a = (american ? BlockA() : BlockN()).Set(0, 34, .62, .66), l = BlockL().Set(63, 34, .62, .66), stars = Star(57, 14, 15, 6.2).And(Star(23, 19, 11, 4.6), Star(91, 19, 11, 4.6)); int rim = american ? Red : Royal; if (Apart(e.Ground, rim) < .22) rim = Navy; e.Rim(rim, 5, a, l, stars, american ? new Form() : Cut("20,40 56,40 56,94 20,94 + 24,24 90,24 90,38 24,38")); e.Fill(White, a, l); e.Fill(Gold, stars);
        }
        static void Roundel(Easel e, string code, int ink, int field, int rim)
        {
            Form disc = Oval(50, 50, 46, 46), i = code == "BAL" ? FancyB().Set(24, 22, .56, .56) : code == "CLE" ? BladeC().Set(21, 22, .54, .56) : code == "MIL" ? BlockM().Set(20, 24, .55, .52) : code == "TOR" ? BlockT().Set(22, 23, .56, .54) : new Form(); e.Rim(rim, 4, disc); e.Fill(field, disc); e.Rim(rim, .1, i); e.Fill(ink, i);
        }
    }
}

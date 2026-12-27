using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>A cartridge sprite picture: 0 = clear, otherwise 1 + palette * 4 + colour.</summary>
    sealed class SpriteImage
    {
        public int W, H; public byte[] Px;
        public int At(int x, int y) { return x < 0 || y < 0 || x >= W || y >= H ? 0 : Px[y * W + x]; }

        /// <summary>
        /// The same picture drawn k times finer, with stair-steps turned into straight edges. It never invents colours and never moves an edge further than half a pixel:
        /// each fine pixel takes the colour of the original pixel or of one of its neighbours (after the xBR rule by Hyllian).
        /// </summary>
        public SpriteImage Finer(int k)
        {
            SpriteImage o = new SpriteImage(); o.W = W * k; o.H = H * k; o.Px = new byte[o.W * o.H]; int[] q = new int[11];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int e = At(x, y); for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) o.Px[(y * k + j) * o.W + x * k + i] = (byte)e;
                    for (int r = 0; r < 4; r++)
                    {   // one corner at a time, turned so that it is the bottom right one
                        int a = r == 0 ? 1 : r == 2 ? -1 : 0, b = r == 1 ? 1 : r == 3 ? -1 : 0; for (int n = 0; n < 11; n++) q[n] = At(x + Dx[n] * a - Dy[n] * b, y + Dx[n] * b + Dy[n] * a);
                        int B = q[0], C = q[1], D = q[2], F = q[3], G = q[4], S = q[5], I = q[6], F4 = q[7], I4 = q[8], H5 = q[9], I5 = q[10]; if (e == F || e == S) continue;
                        int w1 = Df(e, C) + Df(e, G) + Df(I, H5) + Df(I, F4) + 4 * Df(S, F), w2 = Df(S, D) + Df(S, I5) + Df(F, I4) + Df(F, B) + 4 * Df(e, I); if (w1 >= w2 || !(F != B && S != D || e == I && F != I4 && S != I5 || e == G || e == C)) continue;
                        bool left = F == G && S != C && e != G && D != G, up = S == C && F != G && e != C && B != C; byte c = (byte)(Df(e, F) <= Df(e, S) ? F : S);
                        for (int j = 0; j < k; j++) for (int i = 0; i < k; i++)
                            {
                                double u = (i + .5) / k, v = (j + .5) / k; if (!(u + v > 1.5 || left && u * .5 + v > 1 || up && u * 2 + v > 2)) continue; double px = u - .5, py = v - .5;
                                o.Px[(y * k + (int)Math.Floor((px * b + py * a + .5) * k)) * o.W + x * k + (int)Math.Floor((px * a - py * b + .5) * k)] = c;
                            }
                    }
                }
            return o;
        }
        static readonly int[] Dx = { 0, 1, -1, 1, -1, 0, 1, 2, 2, 0, 1 }, Dy = { -1, -1, 0, 0, 1, 1, 1, 0, 1, 2, 2 };
        static int Df(int a, int b) { return a == b ? 0 : a == 0 || b == 0 ? 3 : 2; }
    }

    /// <summary>
    /// A solid made from one sprite picture. Seen from the front it is the sprite itself, colour for colour; it is as thick as a figure should be, with matte sides.
    /// Smooth: stair-steps in the outline are straightened. Otherwise: one block per pixel.
    /// </summary>
    sealed class Solidified : IDisposable
    {
        public readonly Gl.PackedMesh Mesh; public readonly int W, H; byte[] buf = new byte[1 << 16]; int n;
        public const int Unit = 64;                     // vertex units per sprite pixel

        void Put(double x, double y, double z, int c, double nx, double ny, double nz, double ao)
        {
            if (n + 12 > buf.Length) Array.Resize(ref buf, buf.Length * 2); S16(x); S16(y); S16(z); buf[n++] = (byte)c; buf[n++] = 0; double l = Math.Sqrt(nx * nx + ny * ny + nz * nz); buf[n++] = B(nx / l); buf[n++] = B(ny / l); buf[n++] = B(nz / l); buf[n++] = B(ao);
        }
        void S16(double v) { int i = (int)Math.Round(v * Unit); buf[n++] = (byte)i; buf[n++] = (byte)(i >> 8); }
        static byte B(double v) { return (byte)(sbyte)Math.Round(Math.Max(-1, Math.Min(1, v)) * 127); }

        public Solidified(SpriteImage im, double depth, bool smooth)
        {
            W = im.W; H = im.H; if (smooth) Build(im.Finer(5), depth, 5); else Build(im, depth, 1); Mesh = new Gl.PackedMesh(buf, n); buf = null;
        }
        public void Dispose() { Mesh.Dispose(); }

        /// <summary>Distance (in cells) from every cell for which "inside" holds to the nearest one for which it does not. Two sweeps, close enough to round.</summary>
        static float[] Distance(int w, int h, Func<int, int, bool> source)
        {
            float[] d = new float[w * h]; const float A = 1, D = 1.4142f; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) d[y * w + x] = source(x, y) ? 0 : 1e6f;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * w + x; float v = d[i]; if (x > 0) v = Math.Min(v, d[i - 1] + A); if (y > 0) { v = Math.Min(v, d[i - w] + A); if (x > 0) v = Math.Min(v, d[i - w - 1] + D); if (x < w - 1) v = Math.Min(v, d[i - w + 1] + D); } d[i] = v; }
            for (int y = h - 1; y >= 0; y--) for (int x = w - 1; x >= 0; x--) { int i = y * w + x; float v = d[i]; if (x < w - 1) v = Math.Min(v, d[i + 1] + A); if (y < h - 1) { v = Math.Min(v, d[i + w] + A); if (x < w - 1) v = Math.Min(v, d[i + w + 1] + D); if (x > 0) v = Math.Min(v, d[i + w - 1] + D); } d[i] = v; }
            return d;
        }

        /// <summary>
        /// k: cells per sprite pixel. The front is flat, so every pixel stays exactly where the cartridge puts it. Behind it the body is rounded: thin at the outline, full
        /// thickness further in. The camera looks straight ahead and a little down, so only fronts and tops can ever be seen; nothing else is built.
        /// The last vertex value is the finished brightness: the front turns a little darker towards its lower right, tops fade towards the back.
        /// </summary>
        void Build(SpriteImage im, double depth, int k)
        {
            int w = im.W + 2, h = im.H + 2; double u = 1.0 / k, full = depth * 2, round = Math.Max(2.2, depth); float[] d = Distance(w, h, delegate(int x, int y) { return im.At(x - 1, y - 1) == 0; }), back = new float[w * h], hill = new float[w * h];
            for (int i = 0; i < back.Length; i++) if (d[i] > 0) { double t = 1 - Math.Min(1, (d[i] - .5 + .5 / k) * u / round); back[i] = (float)(full * Math.Sqrt(1 - t * t)); hill[i] = (float)Math.Sqrt(1 - t * t); }
            for (int pass = 0; pass < 2 * k; pass++) { float[] o = new float[w * h]; for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++) { int i = y * w + x; o[i] = (hill[i] * 4 + (hill[i - 1] + hill[i + 1] + hill[i - w] + hill[i + w]) * 2 + hill[i - w - 1] + hill[i - w + 1] + hill[i + w - 1] + hill[i + w + 1]) / 16; } hill = o; }
            for (int y = 0; y < im.H; y++) for (int x = 0; x < im.W; x++)
                {
                    int c = im.At(x, y); if (c == 0) continue; int i = (y + 1) * w + x + 1; double X0 = x * u, X1 = X0 + u, Y0 = (im.H - 1 - y) * u, Y1 = Y0 + u, fall = (hill[i - 1] - hill[i + 1]) * .45 + (hill[i - w] - hill[i + w]) * .9, lit = Math.Max(.80, Math.Min(1, 1 - (fall - .04) * k * .34));
                    Face(X0, Y0, 0, X1, Y0, 0, X1, Y1, 0, X0, Y1, 0, c - 1, 0, 0, 1, lit, lit); double z0 = back[i - w], z1 = back[i]; if (z0 < z1 - .01) Face(X0, Y1, -z0, X1, Y1, -z0, X1, Y1, -z1, X0, Y1, -z1, c - 1, 0, 1, 0, Top(z0 / full), Top(z1 / full));
                }
        }
        static double Top(double t) { return .95 - .27 * t; }
        /// <summary>A rectangle a-b-c-d; brightness "near" at a and b, "far" at c and d.</summary>
        void Face(double ax, double ay, double az, double bx, double by, double bz, double cx, double cy, double cz, double dx, double dy, double dz, int c, double nx, double ny, double nz, double near, double far)
        {
            Put(ax, ay, az, c, nx, ny, nz, near); Put(bx, by, bz, c, nx, ny, nz, near); Put(cx, cy, cz, c, nx, ny, nz, far); Put(ax, ay, az, c, nx, ny, nz, near); Put(cx, cy, cz, c, nx, ny, nz, far); Put(dx, dy, dz, c, nx, ny, nz, far);
        }
    }
}

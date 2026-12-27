using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace RbiSeason.App
{
    /// <summary>The three voices of the score display: Text for names, Narrow for tables and small print, Heavy for numbers and calls.</summary>
    enum Face { Text, Narrow, Heavy }

    /// <summary>
    /// Smooth lettering and flat shapes in window pixels (y down), all in one batch and one texture. Letters come from fonts of Windows, kept as distances to
    /// their outline, so one atlas is sharp from 9 to 400 pixels and gives outlines and soft shadows for free. Text is placed by the height of its capitals:
    /// size = capital height in pixels, y = the middle of the capitals. Colours are 0xAARRGGBB. No garbage per frame.
    /// </summary>
    sealed class Pen
    {
        struct Glyph { public float X, Y, W, H, Adv; public short S, T, SW, SH; }        // X, Y, W, H, Adv in em, box from the baseline up; S, T, SW, SH in atlas texels
        const int Em = 64, Over = 2, Reach = 9, AtlasW = 2048, AtlasH = 1024, First = 32, Count = 96; const float Range = Reach * 2;
        /// <summary>Small signs that stand among the letters: triangles up, down, left and right, and a dot.</summary>
        public const char Up = (char)127, Down = (char)1, Left = (char)2, Right = (char)3, Bullet = (char)4;
        readonly Glyph[][] glyphs = new Glyph[3][]; readonly float[] cap = new float[3]; readonly sbyte[][] kern = new sbyte[3][]; readonly int atlas; readonly Gl.Mesh mesh; readonly Gl.Shader sh; float[] v = new float[12 * 6 * 600]; int n, winW, winH;
        const int All = Count + 5;

        public float Alpha = 1, Slant, Squeeze = 1, Whole = 1; float zx, zy, zk = 1;       // Whole: strength of everything, stays until it is changed
        /// <summary>Everything after this grows or shrinks around a point; k = 1 ends it.</summary>
        public void Zoom(float x, float y, float k) { zx = x; zy = y; zk = k; }

        // ------------------------------------------------------------------ making the letters

        static FontFamily Family(params string[] names) { foreach (string s in names) { try { return new FontFamily(s); } catch (ArgumentException) { } } return FontFamily.GenericSansSerif; }

        public Pen()
        {
            byte[][][] made = new byte[3][][]; Thread[] help = new Thread[2]; for (int f = 0; f < 2; f++) { int which = f; help[f] = new Thread(delegate() { try { made[which] = Make(which); } catch (Exception) { } }); help[f].Start(); } made[2] = Make(2); foreach (Thread t in help) t.Join(); if (made[0] == null || made[1] == null) throw new NotSupportedException("The letters could not be drawn.");
            int[] px = new int[AtlasW * AtlasH]; int x = 1, y = 1, row = 0; for (int f = 0; f < 3; f++) for (int i = 0; i < All; i++)
            {
                byte[] d = made[f][i]; if (d == null) continue; Glyph q = glyphs[f][i]; if (x + q.SW + 1 > AtlasW) { x = 1; y += row + 1; row = 0; } if (y + q.SH + 1 > AtlasH) throw new InvalidOperationException("The letter atlas is full."); row = Math.Max(row, q.SH);
                for (int a = 0; a < q.SH; a++) for (int c = 0; c < q.SW; c++) { int o = d[a * q.SW + c]; px[(y + a) * AtlasW + x + c] = o << 24 | o << 16 | o << 8 | o; } q.S = (short)x; q.T = (short)y; glyphs[f][i] = q; x += q.SW + 1;
            }
            atlas = Gl.Texture(AtlasW, AtlasH, px, true, false, false); mesh = new Gl.Mesh(2, 2, 4, 4);
            sh = new Gl.Shader("pen", "in vec2 p; in vec2 t; in vec4 c; in vec4 s; uniform vec2 win; out vec2 uv; out vec4 col; out vec4 q; void main(){ uv=t; col=c; q=s; gl_Position=vec4(p.x/win.x*2.0-1.0,1.0-p.y/win.y*2.0,0,1); }",
                // q.w < 0: a letter (q.x = screen pixels per unit of distance, q.y = grow, q.z = blur); otherwise a box of half size q.xy with corner radius q.z and blur q.w
                "in vec2 uv; in vec4 col; in vec4 q; uniform sampler2D tex; out vec4 o; void main(){ float a; if(q.w<0.0){ float d=(texture(tex,uv).a-0.5)*q.x+q.y; a=clamp(d/max(1.0,q.z)+0.5,0.0,1.0); if(q.z>1.0) a=a*a*(3.0-2.0*a); } else { vec2 e=abs(uv)-q.xy+q.z; float d=min(max(e.x,e.y),0.0)+length(max(e,0.0))-q.z; a=clamp(0.5-d/max(1.0,q.w),0.0,1.0); if(q.w>1.0) a=a*a*(3.0-2.0*a); } a*=col.a; o=vec4(col.rgb*a,a); }", "p", "t", "c", "s");
        }
        /// <summary>One face: sizes, kerning and the pictures of all letters as distances (128 = on the outline). Runs on its own thread.</summary>
        byte[][] Make(int f)
        {
            byte[][] made = new byte[All][]; float[][] left = new float[All][], right = new float[All][]; glyphs[f] = new Glyph[All]; using (Bitmap probe = new Bitmap(8, 8, PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(probe)) using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
            using (FontFamily ff = f == 0 ? Family("Bahnschrift SemiBold SemiConden", "Bahnschrift SemiBold", "Segoe UI Semibold", "Arial") : f == 1 ? Family("Bahnschrift SemiBold Condensed", "Bahnschrift Condensed", "Arial Narrow", "Segoe UI Semibold", "Arial") : Family("Segoe UI Black", "Arial Black", "Arial"))
            {
                FontStyle style = f == 0 || !ff.IsStyleAvailable(FontStyle.Regular) || ff.Name == "Arial" ? FontStyle.Bold : FontStyle.Regular; if (!ff.IsStyleAvailable(style)) style = FontStyle.Regular; float ascent = ff.GetCellAscent(style) / (float)ff.GetEmHeight(style); sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                using (GraphicsPath p = new GraphicsPath(FillMode.Winding)) { p.AddString("H", ff, (int)style, Em * Over, new PointF(0, 0), sf); cap[f] = p.PointCount == 0 ? .7f : p.GetBounds().Height / (Em * Over); }
                using (Font big = new Font(ff, 512, style, GraphicsUnit.Pixel)) for (int i = 0; i < All; i++)
                {
                    Glyph q = new Glyph(); bool sign = i >= Count - 1; string s = ((char)(First + i)).ToString(); using (GraphicsPath p = new GraphicsPath(FillMode.Winding))
                    {
                        if (sign) q.Adv = Sign(p, i - (Count - 1), cap[f]); else { q.Adv = g.MeasureString(s, big, new PointF(0, 0), sf).Width / 512; p.AddString(s, ff, (int)style, Em * Over, new PointF(0, -ascent * Em * Over), sf); }
                        if (p.PointCount > 0)
                        {
                            RectangleF b = p.GetBounds(); int m = Reach * Over + 2, x0 = (int)Math.Floor(b.Left / Over) * Over - m, y0 = (int)Math.Floor(b.Top / Over) * Over - m, w = ((int)Math.Ceiling(b.Right - x0) + m + Over - 1) / Over * Over, h = ((int)Math.Ceiling(b.Bottom - y0) + m + Over - 1) / Over * Over, sw = w / Over, sh = h / Over;
                            float[] d = Distances(p, x0, y0, w, h, q.Adv, out left[i], out right[i]); byte[] o = new byte[sw * sh]; for (int a = 0; a < sh; a++) for (int c = 0; c < sw; c++) { float e = 0; for (int k = 0; k < Over; k++) for (int j = 0; j < Over; j++) e += d[(a * Over + k) * w + c * Over + j]; o[a * sw + c] = (byte)Math.Max(0, Math.Min(255, (int)((e / (Over * Over * Over) / Range + .5f) * 255 + .5f))); }
                            made[i] = o; q.SW = (short)sw; q.SH = (short)sh; q.X = x0 / (float)(Em * Over); q.Y = -y0 / (float)(Em * Over); q.W = w / (float)(Em * Over); q.H = h / (float)(Em * Over);
                        }
                    }
                    glyphs[f][i] = q;
                }
            }
            // optical kerning: letters that leave more air between them than two H are drawn together; digits keep their places in columns
            float even = Gap(right['H' - First], left['H' - First]); kern[f] = new sbyte[Count * Count]; for (int a = 1; a < Count - 1; a++) for (int b = 1; b < Count - 1; b++)
            {
                bool da = a >= '0' - First && a <= '9' - First, db = b >= '0' - First && b <= '9' - First; if (da && db || right[a] == null || left[b] == null || !da && !Letter(a) && a != '.' - First || !db && !Letter(b)) continue; kern[f][a * Count + b] = (sbyte)Math.Round(Math.Max(-.1f, Math.Min(0, -(Gap(right[a], left[b]) - even) * .7f)) * 1000);
            }
            return made;
        }
        static bool Letter(int i) { int c = i + First; return c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z'; }

        /// <summary>Outline of a sign, drawn around the middle of the capitals. Returns its advance in em.</summary>
        static float Sign(GraphicsPath p, int i, float cap)
        {
            float k = Em * Over, m = -cap / 2 * k, r = cap * .42f * k; if (i == 4) { p.AddEllipse(r * .3f, m - r * .55f, r * 1.1f, r * 1.1f); return r * 1.7f / k; }
            float c = r * 1.05f; PointF[] t = i == 0 ? new PointF[] { new PointF(c, m - r * .8f), new PointF(c + r, m + r * .8f), new PointF(c - r, m + r * .8f) } : i == 1 ? new PointF[] { new PointF(c, m + r * .8f), new PointF(c + r, m - r * .8f), new PointF(c - r, m - r * .8f) } : i == 2 ? new PointF[] { new PointF(c - r * .8f, m), new PointF(c + r * .8f, m - r), new PointF(c + r * .8f, m + r) } : new PointF[] { new PointF(c + r * .8f, m), new PointF(c - r * .8f, m - r), new PointF(c - r * .8f, m + r) };
            p.AddPolygon(t); return r * 2.1f / k;
        }

        const int Bands = 14; const float BandTop = .8f, BandLow = -.12f;
        static float Gap(float[] right, float[] left) { float g = 9; for (int i = 0; i < Bands; i++) for (int j = Math.Max(0, i - 1); j <= Math.Min(Bands - 1, i + 1); j++) g = Math.Min(g, right[i] + left[j]); return g; }

        /// <summary>Distance to the outline in supersampled pixels, inside positive, from an antialiased picture of the path; and how much air it leaves left and right at 14 heights, in em.</summary>
        static float[] Distances(GraphicsPath p, int x0, int y0, int w, int h, float adv, out float[] left, out float[] right)
        {
            int[] a = new int[w * h]; GCHandle pin = GCHandle.Alloc(a, GCHandleType.Pinned); using (Bitmap b = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject())) using (Graphics g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TranslateTransform(-x0, -y0); g.FillPath(Brushes.White, p); } pin.Free();
            left = new float[Bands]; right = new float[Bands]; float em = Em * Over; for (int i = 0; i < Bands; i++) { left[i] = right[i] = .3f; float hi = BandTop + (BandLow - BandTop) * i / Bands, lo = BandTop + (BandLow - BandTop) * (i + 1) / Bands; for (int y = Math.Max(0, (int)(-hi * em) - y0); y < Math.Min(h, (int)(-lo * em) - y0); y++) { int s = 0, e = w - 1; while (s < w && (a[y * w + s] >> 24 & 255) < 128) s++; if (s == w) continue; while ((a[y * w + e] >> 24 & 255) < 128) e--; left[i] = Math.Min(left[i], (s + x0) / em); right[i] = Math.Min(right[i], adv - (e + 1 + x0) / em); } }
            float[] outer = new float[w * h], inner = new float[w * h]; for (int i = 0; i < a.Length; i++) { float c = (a[i] >> 24 & 255) / 255f; if (c >= 1) { outer[i] = 0; inner[i] = Far; } else if (c <= 0) { outer[i] = Far; inner[i] = 0; } else { float d = .5f - c; outer[i] = d > 0 ? d * d : 0; inner[i] = d < 0 ? d * d : 0; } }
            Transform(outer, w, h); Transform(inner, w, h); for (int i = 0; i < outer.Length; i++) outer[i] = (float)(Math.Sqrt(inner[i]) - Math.Sqrt(outer[i])); return outer;
        }
        const float Far = 1e12f;
        /// <summary>Squared distance transform, columns then rows.</summary>
        static void Transform(float[] g, int w, int h) { int m = Math.Max(w, h); float[] f = new float[m], z = new float[m + 1]; int[] q = new int[m]; for (int x = 0; x < w; x++) Line(g, x, w, h, f, q, z); for (int y = 0; y < h; y++) Line(g, y * w, 1, w, f, q, z); }
        static void Line(float[] g, int at, int step, int len, float[] f, int[] q, float[] z)
        {
            for (int i = 0; i < len; i++) f[i] = g[at + i * step]; int k = 0; q[0] = 0; z[0] = -Far; z[1] = Far;
            for (int i = 1; i < len; i++) { float s; do { int r = q[k]; s = (f[i] - f[r] + (float)i * i - (float)r * r) / (i - r) / 2; } while (s <= z[k] && --k > -1); k++; q[k] = i; z[k] = s; z[k + 1] = Far; }
            k = 0; for (int i = 0; i < len; i++) { while (z[k + 1] < i) k++; int r = q[k]; g[at + i * step] = f[r] + (float)(i - r) * (i - r); }
        }

        // ------------------------------------------------------------------ drawing

        /// <summary>Rectangles in the last finished picture.</summary>
        public int Quads { get; private set; }
        public void Begin(int w, int h) { winW = w; winH = h; n = 0; Alpha = 1; Slant = 0; Squeeze = 1; zk = 1; }

        /// <summary>Lays everything collected since Begin over the bound picture.</summary>
        public void End()
        {
            Quads = n / 72; if (n == 0) return; mesh.Upload(v, n, true); Gl.glDisable(Gl.DEPTH_TEST); Gl.glDisable(Gl.CULL_FACE); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.ONE, Gl.ONE_MINUS_SRC_ALPHA); sh.Use().Set("tex", 0).Set("win", winW, winH); Gl.UseTex(0, atlas); mesh.Draw(); Gl.glDisable(Gl.BLEND); n = 0;
        }

        void Vert(float x, float y, float s, float t, uint c, float a, float b, float d, float e)
        {
            v[n] = zx + (x - zx) * zk; v[n + 1] = zy + (y - zy) * zk; v[n + 2] = s; v[n + 3] = t; v[n + 4] = (c >> 16 & 255) * (1 / 255f); v[n + 5] = (c >> 8 & 255) * (1 / 255f); v[n + 6] = (c & 255) * (1 / 255f); v[n + 7] = (c >> 24) * (1 / 255f) * Alpha * Whole; v[n + 8] = a; v[n + 9] = b; v[n + 10] = d; v[n + 11] = e; n += 12;
        }
        void Room() { if (n + 72 > v.Length) Array.Resize(ref v, v.Length * 2); }

        /// <summary>A rounded box with four corner colours (top left, top right, bottom left, bottom right). blur: width of a soft edge in pixels, 0 = sharp. turn: degrees around its middle.</summary>
        void Quad(float x, float y, float w, float h, float r, float blur, uint c00, uint c10, uint c01, uint c11, float turn)
        {
            if (w <= 0 || h <= 0) return; Room(); float mx = x + w / 2, my = y + h / 2, hw = w / 2, hh = h / 2, e = 1 + blur * .5f, cs = 1, sn = 0; if (turn != 0) { cs = (float)Math.Cos(turn * Math.PI / 180); sn = (float)Math.Sin(turn * Math.PI / 180); } r = Math.Min(r, Math.Min(hw, hh)); float k = zk;
            for (int i = 0; i < 6; i++) { int j = i == 0 || i == 3 ? 0 : i == 1 ? 1 : i == 5 ? 2 : 3; float lx = (j & 1) == 0 ? -hw - e : hw + e, ly = (j & 2) == 0 ? -hh - e : hh + e; Vert(mx + lx * cs - ly * sn - ly * Slant, my + lx * sn + ly * cs, lx * k, ly * k, j == 0 ? c00 : j == 1 ? c10 : j == 2 ? c01 : c11, hw * k, hh * k, r * k, blur * k); }
        }
        public void Box(float x, float y, float w, float h, float r, uint c) { Quad(x, y, w, h, r, 0, c, c, c, c, 0); }
        public void Grad(float x, float y, float w, float h, float r, uint top, uint low) { Quad(x, y, w, h, r, 0, top, top, low, low, 0); }
        public void Side(float x, float y, float w, float h, float r, uint left, uint right) { Quad(x, y, w, h, r, 0, left, right, left, right, 0); }
        public void Turned(float mx, float my, float size, float r, float turn, uint c) { Quad(mx - size / 2, my - size / 2, size, size, r, 0, c, c, c, c, turn); }
        /// <summary>A line of the given length around a middle point.</summary>
        public void Bar(float mx, float my, float len, float th, float turn, uint c) { Quad(mx - len / 2, my - th / 2, len, th, th / 2, 0, c, c, c, c, turn); }
        /// <summary>The soft shadow of a box, spread over blur pixels.</summary>
        public void Shade(float x, float y, float w, float h, float r, float blur, uint c) { Quad(x, y, w, h, r + blur * .3f, blur, c, c, c, c, 0); }
        public void Dot(float mx, float my, float r, uint c) { Quad(mx - r, my - r, r * 2, r * 2, r, 0, c, c, c, c, 0); }
        public void Glow(float mx, float my, float r, float blur, uint c) { Quad(mx - r, my - r, r * 2, r * 2, r, blur, c, c, c, c, 0); }

        static int Index(char c)
        {
            if (c >= First && c < First + Count - 1) return c - First; if (c == Up) return Count - 1; if (c >= Down && c <= Bullet) return Count - 1 + c; if (c < 128) return 0;
            string d; try { d = c.ToString().Normalize(NormalizationForm.FormD); } catch (ArgumentException) { return '?' - First; } return d[0] >= First && d[0] < First + Count - 1 ? d[0] - First : '?' - First;
        }

        public float Width(string s, float size, Face f)
        {
            if (string.IsNullOrEmpty(s)) return 0; float w = 0; int was = 0; Glyph[] g = glyphs[(int)f]; sbyte[] k = kern[(int)f]; for (int i = 0; i < s.Length; i++) { int c = Index(s[i]); if (was > 0 && c > 0 && c < Count - 1 && was < Count - 1) w += k[was * Count + c] * .001f; w += g[c].Adv; was = c; } return w * size / cap[(int)f] * Squeeze;
        }

        /// <summary>grow: pixels the letters are made fatter (outline); blur: width of the soft edge.</summary>
        void Letters(string s, float x, float y, float size, Face f, uint top, uint low, float grow, float blur)
        {
            Glyph[] g = glyphs[(int)f]; sbyte[] k = kern[(int)f]; float em = size / cap[(int)f], ex = em * Squeeze, foot = y + size / 2, per = em / Em * Range * zk, e = 0; int was = 0; if (size * zk < 13) grow += (13 - size * zk) * .02f;
            for (int i = 0; i < s.Length; i++)
            {
                int c = Index(s[i]); if (was > 0 && c > 0 && c < Count - 1 && was < Count - 1) x += k[was * Count + c] * .001f * ex; Glyph q = g[c]; was = c; if (q.SW > 0)
                {
                    Room(); float x0 = x + q.X * ex - e, x1 = x0 + q.W * ex, y0 = foot - q.Y * em, y1 = y0 + q.H * em, s0 = q.S / (float)AtlasW, s1 = (q.S + q.SW) / (float)AtlasW, t0 = q.T / (float)AtlasH, t1 = (q.T + q.SH) / (float)AtlasH, a = (foot - size / 2 - y0) * Slant, b = (foot - size / 2 - y1) * Slant; a += size / 2 * Slant; b += size / 2 * Slant;
                    uint c0 = top, c1 = low; if (top != low) { c0 = Mix(top, low, (y0 - (foot - size)) / size); c1 = Mix(top, low, (y1 - (foot - size)) / size); }
                    Vert(x0 + a, y0, s0, t0, c0, per, grow, blur, -1); Vert(x1 + a, y0, s1, t0, c0, per, grow, blur, -1); Vert(x1 + b, y1, s1, t1, c1, per, grow, blur, -1); Vert(x0 + a, y0, s0, t0, c0, per, grow, blur, -1); Vert(x1 + b, y1, s1, t1, c1, per, grow, blur, -1); Vert(x0 + b, y1, s0, t1, c1, per, grow, blur, -1);
                }
                x += q.Adv * ex;
            }
        }
        /// <summary>Colour between two, t below 0 and above 1 gives the ends.</summary>
        public static uint Mix(uint a, uint b, float t) { if (t <= 0) return a; if (t >= 1) return b; uint r = 0; for (int i = 0; i < 32; i += 8) { float p = a >> i & 255, q = b >> i & 255; r |= (uint)(p + (q - p) * t + .5f) << i; } return r; }
        public static uint Fade(uint c, float a) { return (uint)Math.Max(0, Math.Min(255, (c >> 24) * a + .5f)) << 24 | c & 0xFFFFFF; }

        /// <summary>Text from x to the right (align 0), around x (1) or ending at x (2). Returns its width.</summary>
        public float Text(string s, float x, float y, float size, Face f, uint c, int align) { if (string.IsNullOrEmpty(s)) return 0; float w = Width(s, size, f); Letters(s, align == 0 ? x : align == 1 ? x - w / 2 : x - w, y, size, f, c, c, 0, 0); return w; }
        /// <summary>The same, squeezed to at most 80 percent of its width and then made smaller until it fits.</summary>
        public float Fit(string s, float x, float y, float size, Face f, uint c, int align, float max) { float was = Squeeze, w = Width(s, size, f); if (w > max && w > 0) { Squeeze = was * Math.Max(.8f, max / w); w = Width(s, size, f); if (w > max) size *= max / w; } w = Text(s, x, y, size, f, c, align); Squeeze = was; return w; }
        /// <summary>A soft shadow under the text that follows, drawn with the same place, size and alignment. blur and drop in pixels.</summary>
        public void Shadow(string s, float x, float y, float size, Face f, uint c, int align, float blur, float drop) { if (string.IsNullOrEmpty(s)) return; float w = Width(s, size, f); Letters(s, align == 0 ? x : align == 1 ? x - w / 2 : x - w, y + drop, size, f, c, c, blur * .25f, blur); }
        /// <summary>A big word: shadow, outline of the given width, and letters shaded from top to bottom.</summary>
        public void Word(string s, float x, float y, float size, Face f, uint top, uint low, uint line, float edge, int align)
        {
            if (string.IsNullOrEmpty(s)) return; float w = Width(s, size, f), l = align == 0 ? x : align == 1 ? x - w / 2 : x - w; Letters(s, l, y + size * .09f, size, f, 0x80000000, 0x80000000, edge, size * .16f); Letters(s, l, y, size, f, line, line, edge, 0); Letters(s, l, y, size, f, top, low, 0, 0);
        }
    }
}

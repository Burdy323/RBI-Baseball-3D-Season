using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    static class Ink
    {
        public const uint Text = 0xFFF4F1E4, Dim = 0xFF93A3CF, Gold = 0xFFFFC93C, Red = 0xFFFF5A50, Green = 0xFF58D26B, Sel = 0xFFC4202C, Line = 0xFF34488A, Grass = 0xFF209800, Panel = 0xE40D1636, Deep = 0xF0080E26, Bar = 0xFF14204C, Black = 0xFF000000, White = 0xFFFFFFFF, Stripe = 0x18FFFFFF, Blue = 0xFF62A8FF;
        public static uint Rgb(int rgb) { return 0xFF000000 | (uint)rgb; }
        public static uint Fade(uint c, double a) { return ((uint)((c >> 24) * a) << 24) | (c & 0xFFFFFF); }
    }

    /// <summary>The 640x360 interface layer: rectangles and text in the cartridge's own lettering, drawn in one batch.</summary>
    sealed class Canvas
    {
        public const int W = 640, H = 360; readonly int atlas; readonly Gl.Mesh mesh; readonly Gl.Shader sh, blit; float[] v = new float[65536]; int n; readonly Gl.Target target; readonly Gl.Mesh quad; readonly Input input; public float Alpha = 1;
        public const char Arrow = (char)128, ArrowL = (char)129, ArrowU = (char)130, ArrowD = (char)131, Dot = (char)132, Star = (char)133, Block = (char)134, Ring = (char)135;

        static readonly string[] Extra = {
            "-",  "........|........|........|.######.|........|........|........|........", "/",  "......##|.....##.|....##..|...##...|..##....|.##.....|##......|........", ":",  "........|..##....|..##....|........|..##....|..##....|........|........",
            ",",  "........|........|........|........|..##....|..##....|.##.....|........", "%",  "##...##.|##..##..|...##...|..##....|.##..##.|##...##.|........|........", "+",  "........|..##....|..##....|######..|..##....|..##....|........|........",
            "!",  "..##....|..##....|..##....|..##....|........|..##....|..##....|........", "?",  ".#####..|##...##.|....##..|...##...|........|...##...|...##...|........", "&",  "..###...|.##.##..|..###...|.###.##.|##.###..|##..##..|.###.##.|........",
            "#",  ".##.##..|#######.|.##.##..|.##.##..|#######.|.##.##..|........|........", "*",  "........|##.##...|.###....|#####...|.###....|##.##...|........|........", "<",  "....##..|...##...|..##....|.##.....|..##....|...##...|....##..|........",
            ">",  ".##.....|..##....|...##...|....##..|...##...|..##....|.##.....|........", "=",  "........|........|.#####..|........|.#####..|........|........|........", ")",  ".##.....|..##....|...##...|...##...|...##...|..##....|.##.....|........",
            "(",  "....##..|...##...|..##....|..##....|..##....|...##...|....##..|........", "\"", ".##.##..|.##.##..|.##.##..|........|........|........|........|........", "_",  "........|........|........|........|........|........|#######.|........", "@",  ".#####..|##...##.|##.####.|##.####.|##.###..|##......|.####...|........",
            "\u0080", ".##.....|.####...|.######.|.#######|.######.|.####...|.##.....|........", "\u0081", ".....##.|...####.|.######.|#######.|.######.|...####.|.....##.|........", "\u0082", "...#....|..###...|.#####..|#######.|#######.|........|........|........", "\u0083", "........|#######.|#######.|.#####..|..###...|...#....|........|........",
            "\u0084", "........|..###...|.#####..|.#####..|.#####..|..###...|........|........", "\u0085", "...#....|...#....|#######.|.#####..|..###...|.##.##..|.#...#..|........", "\u0086", "########|########|########|########|########|########|########|########", "\u0087", "..###...|.#...#..|#.....#.|#.....#.|#.....#.|.#...#..|..###...|........" };

        public Canvas(byte[] chr, Input inp)
        {
            input = inp; int[] px = new int[128 * 128];
            for (int ch = 33; ch < 127; ch++) { char c = (char)ch; int t = c >= '0' && c <= '9' ? c - '0' : c >= 'A' && c <= 'Z' ? c - 'A' + 10 : c >= 'a' && c <= 'z' ? c - 'a' + 0x28 : c == '.' ? 0x25 : c == '\'' ? 0x27 : -1; if (t >= 0) for (int y = 0; y < 8; y++) Row(px, ch, y, chr[0x7000 + t * 16 + y] | chr[0x7000 + t * 16 + y + 8]); }
            for (int i = 0; i < Extra.Length; i += 2) { string[] r = Extra[i + 1].Split('|'); for (int y = 0; y < 8; y++) { int b = 0; for (int x = 0; x < 8; x++) if (r[y][x] == '#') b |= 0x80 >> x; Row(px, Extra[i][0], y, b); } }
            atlas = Gl.Texture(128, 128, px, false, false, false); mesh = new Gl.Mesh(2, 2, 4); target = new Gl.Target(W, H, 1, false, false);
            sh = new Gl.Shader("ui", "in vec2 p; in vec2 t; in vec4 c; out vec2 uv; out vec4 col; void main(){ uv=t; col=vec4(c.rgb*c.a,c.a); gl_Position=vec4(p.x/320.0-1.0,p.y/180.0-1.0,0,1); }", "in vec2 uv; in vec4 col; uniform sampler2D tex; out vec4 o; void main(){ o=col*texture(tex,uv).a; }", "p", "t", "c");
            // sharp-bilinear: crisp pixels at any window size
            blit = new Gl.Shader("blit", "in vec2 p; uniform vec4 box; uniform vec4 src; out vec2 uv; void main(){ uv=mix(src.xy,src.zw,p); gl_Position=vec4(mix(box.xy,box.zw,p),0,1); }", "in vec2 uv; uniform sampler2D tex; uniform vec2 size; uniform float scale; uniform float lines; out vec4 o; void main(){ vec2 t=uv*size; vec2 f=fract(t)-0.5; vec2 r=vec2(0.5-0.5/max(scale,1.0)); vec2 s=clamp((abs(f)-r)*max(scale,1.0),0.0,1.0)*0.5*sign(f); o=texture(tex,(floor(t)+0.5+s)/size); if(lines>0.0){ float l=abs(fract(t.y)-0.5)*2.0; o.rgb*=1.0-lines*l*l; } }", "p");
            quad = new Gl.Mesh(2); quad.Upload(new float[] { 0, 0, 1, 0, 1, 1, 0, 0, 1, 1, 0, 1 }, 12, false);
        }
        static readonly byte[] glyph = new byte[1024 + 64];
        static void Row(int[] px, int ch, int y, int bits) { if (ch < 128) glyph[ch * 8 + y] = (byte)bits; int cx = ch % 16 * 8, cy = ch / 16 * 8; for (int x = 0; x < 8; x++) if ((bits & (0x80 >> x)) != 0) px[(cy + y) * 128 + cx + x] = -1; }

        void Vert(float x, float y, float s, float t, uint c) { v[n] = x; v[n + 1] = y; v[n + 2] = s; v[n + 3] = t; v[n + 4] = (c >> 16 & 255) / 255f; v[n + 5] = (c >> 8 & 255) / 255f; v[n + 6] = (c & 255) / 255f; v[n + 7] = (c >> 24) / 255f * Alpha; n += 8; }
        void Quad(float x, float y, float w, float h, float s0, float t0, float s1, float t1, uint a, uint b)
        {
            if (n + 48 > v.Length) Array.Resize(ref v, v.Length * 2);
            Vert(x, y, s0, t0, a); Vert(x + w, y, s1, t0, a); Vert(x + w, y + h, s1, t1, b); Vert(x, y, s0, t0, a); Vert(x + w, y + h, s1, t1, b); Vert(x, y + h, s0, t1, b);
        }
        const float Sx = (Block % 16 * 8 + 4) / 128f, Sy = (Block / 16 * 8 + 4) / 128f;
        public void Rect(float x, float y, float w, float h, uint c) { Quad(x, y, w, h, Sx, Sy, Sx, Sy, c, c); }
        public void Grad(float x, float y, float w, float h, uint top, uint bottom) { Quad(x, y, w, h, Sx, Sy, Sx, Sy, top, bottom); }
        public void Box(float x, float y, float w, float h, uint c) { Rect(x, y, w, 1, c); Rect(x, y + h - 1, w, 1, c); Rect(x, y + 1, 1, h - 2, c); Rect(x + w - 1, y + 1, 1, h - 2, c); }
        public void Panel(float x, float y, float w, float h) { Rect(x, y, w, h, Ink.Panel); Box(x, y, w, h, Ink.Line); }
        public void Panel(float x, float y, float w, float h, string title) { Panel(x, y, w, h); Rect(x + 1, y + 1, w - 2, 13, Ink.Bar); Text(title, x + 7, y + 4, Ink.Gold); }
        public void Text(string s, float x, float y, uint c) {
#if TEST
            if (picked) { picked = false; App.TestRow = s; }
#endif
            Text(s, x, y, c, 1); }
        public void Text(string s, float x, float y, uint c, float k)
        {
            if (s == null) return;
            foreach (char raw in s) { int ch = raw < 136 ? raw : Plain(raw); if (ch != ' ') { float a = ch % 16 * 8 / 128f, b = ch / 16 * 8 / 128f; Quad(x, y, 8 * k, 8 * k, a, b, a + 8 / 128f, b + 8 / 128f, c, c); } x += 8 * k; }
        }
        static int Plain(char c) { if (char.IsSurrogate(c)) return '?'; string d = c.ToString().Normalize(System.Text.NormalizationForm.FormD); return d[0] < 128 ? d[0] : '?'; }
        public void TextR(string s, float right, float y, uint c) { Text(s, right - s.Length * 8, y, c, 1); }
        public void TextC(string s, float mid, float y, uint c, float k) { Text(s, (float)Math.Round(mid - s.Length * 4 * k), y, c, k); }
        public void TextC(string s, float mid, float y, uint c) { TextC(s, mid, y, c, 1); }
        public void Shadow(string s, float x, float y, uint c, float k) { Text(s, x + k, y + k, 0xC0000000, k); Text(s, x, y, c, k); }
        public static string Cut(string s, int max) { return s.Length <= max ? s : s.Substring(0, max); }

        public bool Over(float x, float y, float w, float h) { return input.MouseX >= x && input.MouseX < x + w && input.MouseY >= y && input.MouseY < y + h; }
        public bool Clicked(float x, float y, float w, float h) { return input.Click && Over(x, y, w, h); }

        /// <summary>One selectable line: follows the mouse, draws its highlight, and reports a click.</summary>
#if TEST
        bool picked;
#endif
        public bool Row(int i, ref int sel, float x, float y, float w, float h)
        {
            if (input.MouseMoved && Over(x, y, w, h)) sel = i; 
#if TEST
            if (sel == i) picked = true;
#endif
            if (sel == i) { Rect(x, y, w, h, Ink.Sel); Rect(x, y, 2, h, Ink.Gold); } else if ((i & 1) == 1) Rect(x, y, w, h, Ink.Stripe);
            if (Clicked(x, y, w, h)) { sel = i; return true; } return false;
        }
        public bool Row(int i, ref int sel, float x, float y, float w) { return Row(i, ref sel, x, y, w, 11); }

        /// <summary>Send this frame's interface to its own picture.</summary>
        public void Flush()
        {
            target.Bind(); Gl.glDisable(Gl.DEPTH_TEST); Gl.glDisable(Gl.CULL_FACE); Gl.glClearColor(0, 0, 0, 0); Gl.glClear(Gl.COLOR); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.ONE, Gl.ONE_MINUS_SRC_ALPHA);
            mesh.Upload(v, n, true); sh.Use().Set("tex", 0); Gl.UseTex(0, atlas); mesh.Draw(); n = 0;
        }
        /// <summary>Lay the interface over whatever has been drawn, centred and as large as fits.</summary>
        public void Composite(int w, int h) { float[] b = Fit(w, h, W, H); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.ONE, Gl.ONE_MINUS_SRC_ALPHA); Gl.glDisable(Gl.DEPTH_TEST); Picture(target.Tex, b[0], b[1], b[2], b[3], w, h, W, H, false, 0); Gl.glDisable(Gl.BLEND); }
        public static float[] Fit(int w, int h, double cw, double ch) { double k = Math.Min(w / cw, h / ch); return new float[] { (float)((w - cw * k) / 2), (float)((h - ch * k) / 2), (float)(cw * k), (float)(ch * k) }; }
        /// <summary>Draw a texture into window pixels (y down). up: the texture was rendered by OpenGL, so its first row is the bottom.</summary>
        public void Picture(int tex, float x, float y, float w, float h, int winW, int winH, int texW, int texH, bool up, float lines) { Crop(tex, x, y, w, h, winW, winH, texW, texH, 0, up ? 1 : 0, 1, up ? 0 : 1, lines); }
        /// <summary>Same, for part of a texture: s0,t0 is the top left corner of the part, s1,t1 the bottom right.</summary>
        public void Crop(int tex, float x, float y, float w, float h, int winW, int winH, int texW, int texH, float s0, float t0, float s1, float t1, float lines)
        {
            blit.Use().Set("box", x / winW * 2 - 1, 1 - (y + h) / winH * 2, (x + w) / winW * 2 - 1, 1 - y / winH * 2).Set("src", s0, t1, s1, t0).Set("tex", 0).Set("size", texW, texH).Set("scale", Math.Max(1, h / (texH * Math.Abs(t1 - t0)))).Set("lines", lines); Gl.UseTex(0, tex); quad.Draw();
        }
        public int GlyphRow(char ch, int y) { return glyph[(ch & 127) * 8 + y]; }
    }
}

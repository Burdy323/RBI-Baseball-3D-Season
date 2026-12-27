using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>One solid to draw: a sprite picture standing at a screen position of the cartridge.</summary>
    sealed class Solid
    {
        public SpriteImage Im; public ulong Key;
        public double X, Y;                  // top left corner on the 256x240 picture
        public double Lift;                  // how high the picture's lower edge is above the ground
        public double Tilt = .5;             // how far one pixel of depth moves down the screen (the camera's angle)
        public double Deep = 4.5;            // half the thickness of the body
        public double Order;                 // nearer is larger
        public bool Shadow = true, Flat;     // Flat: lies in the picture plane, drawn without light
    }

    /// <summary>
    /// The 3D picture. It works in the cartridge's own screen coordinates, so the camera, framing and size of everything are exactly those of the 2D game;
    /// depth comes from the solids, the relief of the scenery, the light and the shadows.
    /// </summary>
    sealed class Diorama
    {
        /// <summary>Relief values: eighths of a pixel, or Text for lettering that stays exactly as the cartridge drew it.</summary>
        public const byte Text = 255;
        public static readonly string[] AaNames = { "OFF", "2X", "4X", "8X" }, AoNames = { "OFF", "LOW", "MEDIUM", "HIGH" };
        /// <summary>Test switch: no light, no depth, no smoothing. Must reproduce the 2D frame.</summary>
        public static bool Plain;

        readonly App app; readonly Gl.Shader map, back, scale, solid, blob; readonly Gl.Mesh full, spots; readonly int bgTex; readonly int[] bg = new int[256 * 240]; Gl.Target pic, fine, lit; readonly float[] pal = new float[48]; float[] sv = new float[1024];
        readonly Dictionary<ulong, Solidified> models = new Dictionary<ulong, Solidified>();
        public int Models { get { return models.Count; } }
        /// <summary>1 = full brightness.</summary>
        public float Dim = 1;

        public Diorama(App a)
        {
            app = a; full = new Gl.Mesh(2); full.Upload(new float[] { -1, -1, 3, -1, -1, 3 }, 6, false); spots = new Gl.Mesh(2, 3); bgTex = Gl.Texture(256, 240, bg, false, false, false);
            const string FullVs = "in vec2 p; out vec2 q; void main(){ q=vec2(p.x*.5+.5,.5-p.y*.5); gl_Position=vec4(p,.9999,1); }";
            map = new Gl.Shader("smoothing", FullVs, MapFs, "p"); back = new Gl.Shader("scenery", FullVs, BackFs, "p"); scale = new Gl.Shader("scaling", FullVs, ScaleFs, "p"); solid = new Gl.Shader("solid", SolidVs, SolidFs, "a", "b");
            blob = new Gl.Shader("shadow", BlobVs, BlobFs, "p", "c");
        }

        // Draws the background finer, turning stair-steps into straight edges with the same rule as the sprites. Alpha carries the relief.
        const string MapFs = @"in vec2 q; out vec4 o; uniform sampler2D pic; uniform float smoothing;
vec4 px(ivec2 i){ return texelFetch(pic,clamp(i,ivec2(0),ivec2(255,239)),0); }
bool eq(vec3 a,vec3 b){ return all(lessThan(abs(a-b),vec3(.002))); } float df(vec3 a,vec3 b){ return eq(a,b)?0.:1.; }
void main(){ vec2 p=vec2(q.x*256.,8.+q.y*224.); ivec2 i=ivec2(floor(p)); vec2 f=fract(p)-.5; vec4 E=px(i); o=E; if(smoothing<.5) return; vec3 e=E.rgb;
 vec4 n[4]; n[0]=px(i+ivec2(1,0)); n[1]=px(i+ivec2(0,1)); n[2]=px(i+ivec2(-1,0)); n[3]=px(i+ivec2(0,-1)); bool d0=eq(e,n[0].rgb),d1=eq(e,n[1].rgb),d2=eq(e,n[2].rgb),d3=eq(e,n[3].rgb); if((d0||d1)&&(d1||d2)&&(d2||d3)&&(d3||d0)) return;
 for(int r=0;r<4;r++){ vec4 F_=n[r],H_=n[(r+1)&3]; vec3 F=F_.rgb,H=H_.rgb; if(eq(e,F)||eq(e,H)) continue; int a=r==0?1:r==2?-1:0,b=r==1?1:r==3?-1:0; ivec2 X=ivec2(a,b),Y=ivec2(-b,a);
  vec2 g=vec2(f.x*float(a)+f.y*float(b),-f.x*float(b)+f.y*float(a))+.5; if(g.x+g.y<1.) continue;
  vec3 D=n[(r+2)&3].rgb,B=n[(r+3)&3].rgb,C=px(i+X-Y).rgb,G=px(i-X+Y).rgb,I=px(i+X+Y).rgb,F4=px(i+X*2).rgb,I4=px(i+X*2+Y).rgb,H5=px(i+Y*2).rgb,I5=px(i+X+Y*2).rgb;
  float w1=df(e,C)+df(e,G)+df(I,H5)+df(I,F4)+4.*df(H,F),w2=df(H,D)+df(H,I5)+df(F,I4)+df(F,B)+4.*df(e,I); if(w1>=w2) continue;
  if(!((!eq(F,B)&&!eq(H,D))||(eq(e,I)&&!eq(F,I4)&&!eq(H,I5))||eq(e,G)||eq(e,C))) continue; bool l=eq(F,G)&&!eq(H,C)&&!eq(e,G)&&!eq(D,G),u=eq(H,C)&&!eq(F,G)&&!eq(e,C)&&!eq(B,C);
  if(g.x+g.y>1.5||(l&&g.x*.5+g.y>1.)||(u&&g.x*2.+g.y>2.)) o=F_; } }";

        // Ambient occlusion of the scenery, one value per console pixel: the ground gets darker where the wall and the stands rise from it. Lettering and window frames neither receive nor cast it.
        const string BackFs = @"in vec2 q; out vec4 o; uniform sampler2D fine; uniform float ao;
float raw(vec2 p){ return textureLod(fine,vec2(p.x/256.,1.-(p.y-8.)/224.),0.).a*255.; } float ht(vec2 p){ float a=raw(p); return a>250.?0.:a; }
void main(){ vec2 p=vec2(q.x*256.,8.+q.y*224.); float h=raw(p); if(ao<=0.||h>250.){ o=vec4(1); return; } float c=0.,w=0.; for(int k=0;k<48;k++){ float t=(float(k)+.5)/48.,r=.5+t*(4.+ao*4.),a=float(k)*2.39996; float d=(ht(p+vec2(cos(a),sin(a)*.8)*r)-h)/8.; float f=1.-t*.8; c+=f*clamp(d/(r*.5+1.),0.,1.); w+=f; } o=vec4(vec3(1.-min(.42,c/w*1.1*ao)),1); }";

        // Brings the scenery to window size: hard pixels, soft light. taps: samples per window pixel (anti-aliasing).
        const string ScaleFs = @"in vec2 q; out vec4 o; uniform sampler2D fine,lit; uniform int taps;
vec3 at(vec2 u){ vec4 c=textureLod(fine,u,0.); return c.a>.985?c.rgb:c.rgb*textureLod(lit,u,0.).r; }
void main(){ vec2 u=vec2(q.x,1.-q.y),w=vec2(abs(dFdx(u.x)),abs(dFdy(u.y))); if(taps<2){ o=vec4(at(u),1); return; } vec3 c=vec3(0); for(int k=0;k<taps;k++){ float a=(float(k)+.5)/float(taps),b=fract(float(k)*.6180339+.25); c+=at(u+(vec2(a,b)-.5)*w); } o=vec4(c/float(taps),1); }";

        // a: position in 1/64 sprite pixels and colour number; b: normal and brightness. at: left edge, lower edge, order, camera tilt
        const string SolidVs = @"in vec4 a; in vec4 b; uniform vec4 at; uniform vec3 pal[16]; uniform float mode,lift; out vec3 n,c; out float lit,up;
void main(){ vec3 p=a.xyz/64.; n=b.xyz; lit=b.w; c=pal[int(a.w+.5)&15]; up=p.y+lift; vec3 s=mode<.5?vec3(at.x+p.x,at.y-p.y+p.z*at.w,at.z+.866*p.z+.5*p.y):vec3(at.x+p.x,at.y-p.y,at.z); gl_Position=vec4(s.x/128.-1.,1.-(s.y-8.)/112.,-s.z/2048.,1); }";
        const string SolidFs = @"in vec3 n,c; in float lit,up; out vec4 o; uniform float mode,ao,lift;
void main(){ if(mode>.5){ o=vec4(c,1); return; } float s=lit; if(lift<.5) s*=1.-.16*min(1.3,ao)*exp(-up*.6); vec3 x=c*s; if(n.y>.5){ float b=1.-max(c.r,max(c.g,c.b)); x+=vec3(.17,.17,.19)*b*b*b*b*lit; } o=vec4(x,1); }";

        // Soft round shadow on the ground under a figure.
        const string BlobVs = "in vec2 p; in vec3 c; out vec3 k; out vec2 scr; void main(){ k=c; scr=vec2(p.x/256.,1.-(p.y-8.)/224.); gl_Position=vec4(p.x/128.-1.,1.-(p.y-8.)/112.,.99,1); }";
        const string BlobFs = "in vec3 k; in vec2 scr; out vec4 o; uniform sampler2D fine; void main(){ if(textureLod(fine,scr,0.).a>.985) discard; float r=max(0.,1.-dot(k.xy,k.xy)); o=vec4(0,0,0,k.z*r*r*(3.-2.*r)); }";

        Solidified Model(Solid s, bool smooth)
        {
            Solidified m; ulong k = s.Key * 2654435761UL + (ulong)(s.Deep * 8) * 2 + (smooth ? 1UL : 0UL); if (models.TryGetValue(k, out m)) return m;
            if (models.Count > 700) { foreach (Solidified o in models.Values) o.Dispose(); models.Clear(); } models[k] = m = new Solidified(s.Im, s.Deep, smooth); return m;
        }

        /// <summary>under: background palette entries; relief: height of each background pixel; colours: the 32 live palette entries; box: where the picture goes in the window.</summary>
        public void Draw(byte[] under, byte[] relief, byte[] colours, List<Solid> list, float[] box, int w, int h)
        {
            bool smooth = app.Cfg.Bool("smooth3d", false) && !Plain; int aa = Plain ? 0 : app.Ease.Aa(app.Cfg.Int("aa", 2)), aoi = Plain ? 0 : app.Ease.Ao(app.Cfg.Int("ao", 2)), samples = Math.Min(1 << aa, Gl.MaxSamples); float ao = aoi == 0 ? 0 : aoi == 1 ? .5f : aoi == 2 ? .9f : 1.5f;
            float less = Plain ? 1 : app.Ease.Scale; int pw = Math.Max(1, (int)Math.Round(box[2] * less)), ph = Math.Max(1, (int)Math.Round(box[3] * less)); if (pic == null || pic.W != pw || pic.H != ph || pic.Samples != samples) { if (pic != null) pic.Dispose(); try { pic = new Gl.Target(pw, ph, samples, true, false); } catch (NotSupportedException) { app.Cfg.Set("aa", 0); pic = new Gl.Target(pw, ph, 1, true, false); } }
            int f = smooth ? Math.Max(1, Math.Min(8, (int)Math.Ceiling(ph / 224.0))) : 1; if (fine == null || fine.W != 256 * f) { if (fine != null) { fine.Dispose(); lit.Dispose(); } fine = new Gl.Target(256 * f, 224 * f, 1, false, false); lit = new Gl.Target(256, 224, 1, false, false); }
            for (int i = 0; i < bg.Length; i++) { int e = under[i]; bg[i] = Tint(Ppu.Rgb[colours[(e & 3) == 0 ? 0 : e] & 63]) | relief[i] << 24; } Gl.Update(bgTex, 256, 240, bg);
            for (int i = 0; i < 16; i++) { int c = Ppu.Rgb[colours[16 + i] & 63]; pal[i * 3] = (c >> 16 & 255) / 255f; pal[i * 3 + 1] = (c >> 8 & 255) / 255f; pal[i * 3 + 2] = (c & 255) / 255f; }
            Gl.glDisable(Gl.BLEND); Gl.glDisable(Gl.CULL_FACE); Gl.glDisable(Gl.DEPTH_TEST); fine.Bind(); Gl.UseTex(0, bgTex); map.Use().Set("pic", 0).Set("smoothing", smooth ? 1f : 0f); full.Draw();
            Gl.UseTex(0, fine.Tex); Filter(Gl.NEAREST); lit.Bind(); back.Use().Set("fine", 0).Set("ao", ao); full.Draw(); Gl.UseTex(1, lit.Tex); Filter(Gl.LINEAR);
            Gl.UseTex(0, fine.Tex); Filter(smooth && aa > 0 ? Gl.LINEAR : Gl.NEAREST); pic.Bind(); Gl.glClear(Gl.COLOR | Gl.DEPTH); scale.Use().Set("fine", 0).Set("lit", 1).Set("taps", 1 << aa); full.Draw();
            if (!Plain)
            {   // round shadows: a wide soft one, and with ambient occlusion a small dark one where the feet touch the ground
                Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.SRC_ALPHA, Gl.ONE_MINUS_SRC_ALPHA); int n = 0; foreach (Solid s in list) if (s.Shadow && !s.Flat)
                    {
                        int l, r; Feet(s.Im, out l, out r); double air = Math.Min(1, s.Lift / 14), cx = s.X + (l + r + 1) / 2.0 + 1, cy = s.Y + s.Im.H + s.Lift - 1, half = Math.Max((r - l + 1) * .5, s.Im.W * .30); n = Oval(n, cx, cy, (half + 3) * (1 - air * .4), half * .34 + 2.4, .62 * (1 - air * .5));
                        if (ao > 0 && air < .1) n = Oval(n, cx - 1, cy + .3, half + 1, half * .16 + 1.4, .42 * ao);
                    }
                if (n > 0) { spots.Upload(sv, n, true); blob.Use().Set("fine", 0); spots.Draw(); } Gl.glDisable(Gl.BLEND);
            }
            Gl.glEnable(Gl.DEPTH_TEST); Gl.glDepthMask(1); Gl.glDepthFunc(Gl.LEQUAL); solid.Use().Set3("pal", pal).Set("ao", ao); foreach (Solid s in list) { solid.Set("mode", Plain || s.Flat ? 1f : 0f); Put(s, smooth); }
            Gl.glDisable(Gl.DEPTH_TEST); pic.Resolve(); app.BindOut(w, h); Gl.glClearColor(0, 0, 0, 1); Gl.glClear(Gl.COLOR); app.Ui.Picture(pic.Tex, box[0], box[1], box[2], box[3], w, h, pw, ph, true, 0);
        }
        static void Filter(int f) { Gl.glTexParameteri(Gl.TEX2D, Gl.MIN, f); Gl.glTexParameteri(Gl.TEX2D, Gl.MAG, f); }
        int Tint(int c) { return Dim == 1 ? c : (int)((c >> 16 & 255) * Dim) << 16 | (int)((c >> 8 & 255) * Dim) << 8 | (int)((c & 255) * Dim); }
        /// <summary>Left and right end of what touches the ground: the lowest rows of the picture.</summary>
        static void Feet(SpriteImage im, out int l, out int r)
        {
            l = im.W; r = -1; int rows = Math.Max(2, im.H / 6); for (int y = im.H - rows; y < im.H; y++) for (int x = 0; x < im.W; x++) if (im.At(x, y) != 0) { l = Math.Min(l, x); r = Math.Max(r, x); } if (r < 0) { l = 0; r = im.W - 1; }
        }
        int Oval(int n, double x, double y, double rx, double ry, double a)
        {
            if (n + 30 > sv.Length) Array.Resize(ref sv, sv.Length * 2); for (int k = 0; k < 6; k++) { float u = k == 1 || k == 2 || k == 4 ? 1 : -1, v = k == 2 || k == 4 || k == 5 ? 1 : -1; sv[n++] = (float)(x + u * rx); sv[n++] = (float)(y + v * ry); sv[n++] = u; sv[n++] = v; sv[n++] = (float)Math.Min(.85, a); } return n;
        }
        void Put(Solid s, bool smooth) { solid.Set("at", (float)s.X, (float)(s.Y + s.Im.H), (float)s.Order, (float)s.Tilt).Set("lift", (float)s.Lift); Model(s, smooth).Mesh.Draw(); }
    }
}

using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>Collects triangles for a Model. 12 floats per vertex: place, normal, u v, colour (0..1, as on the screen), material number.</summary>
    sealed class Shape
    {
        public float[] V = new float[4096]; public int N; float r = 1, g = 1, b = 1, mat;
        /// <summary>Colour 0xRRGGBB and material (see Render.Glsl) of everything added from now on.</summary>
        public Shape Ink(int rgb, int material) { r = (rgb >> 16 & 255) / 255f; g = (rgb >> 8 & 255) / 255f; b = (rgb & 255) / 255f; mat = material; return this; }
        public void Vertex(Vec p, Vec n, double u, double v)
        {
            if (N + 12 > V.Length) Array.Resize(ref V, V.Length * 2); V[N++] = p.X; V[N++] = p.Y; V[N++] = p.Z; V[N++] = n.X; V[N++] = n.Y; V[N++] = n.Z; V[N++] = (float)u; V[N++] = (float)v; V[N++] = r; V[N++] = g; V[N++] = b; V[N++] = mat;
        }
        public void Tri(Vec a, Vec b, Vec c, Vec n) { Vertex(a, n, a.X, a.Z); Vertex(b, n, b.X, b.Z); Vertex(c, n, c.X, c.Z); }
        /// <summary>Four corners in order round the edge; uv runs 0..1 from a to b and a to d.</summary>
        public void Quad(Vec a, Vec b, Vec c, Vec d, Vec n) { Vertex(a, n, 0, 0); Vertex(b, n, 1, 0); Vertex(c, n, 1, 1); Vertex(a, n, 0, 0); Vertex(c, n, 1, 1); Vertex(d, n, 0, 1); }
        public void Box(Vec lo, Vec hi)
        {
            Vec a = lo, b = hi; Vec p0 = new Vec(a.X, a.Y, a.Z), p1 = new Vec(b.X, a.Y, a.Z), p2 = new Vec(b.X, b.Y, a.Z), p3 = new Vec(a.X, b.Y, a.Z), p4 = new Vec(a.X, a.Y, b.Z), p5 = new Vec(b.X, a.Y, b.Z), p6 = new Vec(b.X, b.Y, b.Z), p7 = new Vec(a.X, b.Y, b.Z);
            Quad(p0, p1, p2, p3, new Vec(0, 0, -1)); Quad(p4, p5, p6, p7, new Vec(0, 0, 1)); Quad(p0, p4, p7, p3, new Vec(-1, 0, 0)); Quad(p1, p5, p6, p2, new Vec(1, 0, 0)); Quad(p3, p2, p6, p7, new Vec(0, 1, 0)); Quad(p0, p1, p5, p4, new Vec(0, -1, 0));
        }
        public void Ball(Vec c, double rx, double ry, double rz, int seg)
        {
            for (int i = 0; i < seg; i++) for (int j = 0; j < seg * 2; j++)
                {
                    double t0 = Math.PI * i / seg, t1 = Math.PI * (i + 1) / seg, p0 = Math.PI * j / seg, p1 = Math.PI * (j + 1) / seg; double[] t = { t0, t0, t1, t0, t1, t1 }, p = { p0, p1, p1, p0, p1, p0 };
                    for (int k = 0; k < 6; k++) { double x = Math.Sin(t[k]) * Math.Cos(p[k]), y = Math.Cos(t[k]), z = Math.Sin(t[k]) * Math.Sin(p[k]); Vertex(c + new Vec(x * rx, y * ry, z * rz), new Vec(x / rx, y / ry, z / rz).Unit, p[k] / (2 * Math.PI), t[k] / Math.PI); }
                }
        }
        /// <summary>Round tube along a line of points with a radius at each, open ends.</summary>
        public void Tube(Vec[] p, double[] rad, int seg)
        {
            Vec side = new Vec(1, 0, 0); Vec[] X = new Vec[p.Length], Y = new Vec[p.Length]; for (int i = 0; i < p.Length; i++) { Vec d = (p[Math.Min(i + 1, p.Length - 1)] - p[Math.Max(i - 1, 0)]).Unit; Vec x = side - d * Vec.Dot(side, d); if (x.Length < .05f) x = Vec.Cross(d, new Vec(0, 0, 1)); X[i] = x.Unit; Y[i] = Vec.Cross(d, X[i]); side = X[i]; }
            for (int i = 0; i + 1 < p.Length; i++) for (int j = 0; j < seg; j++) for (int k = 0; k < 6; k++) { int a = i + (k == 2 || k == 4 || k == 5 ? 1 : 0), q = j + (k == 1 || k == 2 || k == 4 ? 1 : 0); double w = 2 * Math.PI * q / seg; Vec n = X[a] * Math.Cos(w) + Y[a] * Math.Sin(w); Vertex(p[a] + n * rad[a], n, q / (double)seg, a / (double)(p.Length - 1)); }
        }
        public Model Done() { return new Model(this); }
    }

    /// <summary>Lamps that hang close together (material 52): middle, the way they look, how many.</summary>
    sealed class Lamps
    {
        public Vec At, Way; public double Many; const double Near = 11;
        public static List<Lamps> Of(Shape s)
        {
            List<Lamps> all = null; for (int i = 0; i + 35 < s.N; i += 36)
            {
                if (s.V[i + 11] != 52) continue; Vec p = new Vec(), n = new Vec(s.V[i + 3], s.V[i + 4], s.V[i + 5]); for (int k = 0; k < 3; k++) p = p + new Vec(s.V[i + k * 12], s.V[i + k * 12 + 1], s.V[i + k * 12 + 2]) * (1 / 3.0); if (all == null) all = new List<Lamps>();
                Lamps to = null; for (int k = all.Count - 1; k >= 0 && to == null; k--) if ((all[k].At * (1 / all[k].Many) - p).Length < Near) to = all[k]; if (to == null) all.Add(to = new Lamps()); to.At = to.At + p; to.Way = to.Way + n; to.Many++;
            }
            if (all != null) foreach (Lamps b in all) { b.At = b.At * (1 / b.Many); b.Way = b.Way.Length < 1e-3f ? new Vec(0, 0, -1) : b.Way.Unit; b.Many /= 8; } return all;
        }
    }

    /// <summary>A fixed mesh on the graphics card.</summary>
    sealed class Model
    {
        public readonly Gl.Mesh Mesh = new Gl.Mesh(3, 3, 2, 4); public int Many;       // Many: number of instances, 0 = drawn once
        public Model(Shape s) { Mesh.Upload(s.V, s.N, false); Banks = Lamps.Of(s); }
        /// <summary>The banks of lamps in this model, null: none. They shine at night.</summary>
        public readonly List<Lamps> Banks;
        /// <summary>Draw the model at many places at once (spectators, seats). 12 floats each: x y z scale, r g b phase (0..1), r2 g2 b2 yaw (degrees; for spectators Crowd.Pack). The colour of the model's vertices with
        /// material 60 is replaced by r g b, with 61 by r2 g2 b2; phase makes each one move in its own time.</summary>
        public Model At(float[] places) { Mesh.Instances(4, places, 4, 4, 4); Many = places.Length / 12; return this; }
    }

    /// <summary>A mesh that follows bones. 18 floats per vertex: place, normal, u v, colour slot (0-11, see Actor.Look), material number, 4 bone numbers, 4 weights.</summary>
    sealed class Skin
    {
        public readonly Gl.Mesh Mesh = new Gl.Mesh(3, 3, 2, 2, 4, 4);
        public Skin(float[] v, int floats) { Mesh.Upload(v, floats, false); }
    }

    /// <summary>One thing in a picture.</summary>
    sealed class Item
    {
        public Model Model; public float[] World = Mat.One(); public bool Shadow = true;        // Shadow: throws one
        public int Shells; public float ShellHeight;     // more than 0: drawn again that many times, each a little higher (grass blades); the material sees the step in 'shell' (0..1]
        public bool Net;                                 // see-through (its material sets 'cover'): drawn last, mixed with what is behind it; no shadow, no occlusion
        public Model Cast;                               // throws the shadow in its place: a simpler mesh, for things that stand around many times
        public Item(Model m) { Model = m; } public Item(Model m, float[] world) { Model = m; World = world; }
    }

    /// <summary>One moving figure in a picture: parts that share the bones.</summary>
    sealed class Actor
    {
        public Skin[] Parts; public float[] Bones;       // 12 floats per bone: the first three rows of its matrix, modelling pose to world
        public readonly float[] Look = new float[36];    // 12 colours, r g b 0..1 as on the screen
        public readonly float[] Face = new float[4];     // free for the player material (mouth, eyes, number ...)
        public void Colour(int slot, int rgb) { Look[slot * 3] = (rgb >> 16 & 255) / 255f; Look[slot * 3 + 1] = (rgb >> 8 & 255) / 255f; Look[slot * 3 + 2] = (rgb & 255) / 255f; }
        public void Pose(float[][] bones, float[] world) { Bones = new float[bones.Length * 12]; for (int i = 0; i < bones.Length; i++) { float[] m = Mat.Mul(world, bones[i]); Array.Copy(m, 0, Bones, i * 12, 12); } }
    }

    /// <summary>A soft see-through spot that always faces the camera: dust, spray, glow, sparks, ball trail.</summary>
    struct Puff { public Vec At; public float Size, R, G, B, A, Kind, Turn, Add; public bool Flat; }        // Kind: 0 soft round, 1 cloud, 2 hard disc, 3 star flash, 4 ring, 5 square, 6 round shadow; Size: radius in feet; Add: 0 paint .. 1 light; Flat: lies on the ground

    /// <summary>Where the picture is seen from.</summary>
    sealed class Lens
    {
        public float[] Clip;             // world to clip space (Mat order)
        public Vec Eye; public bool Parallel; public Vec Look;       // Parallel: no perspective, seen along Look
        public Vec Focus; public float Reach = 150;                  // shadows are worked out for a circle of this radius (feet) round Focus
    }

    /// <summary>One picture to draw: the main view or a window in it. Fill it anew every frame.</summary>
    sealed class Shot
    {
        public Lens Lens; public float X, Y, W, H;       // place in the window, pixels from the top left
        public float Round, Frame, Alpha = 1; public int FrameRgb = 0xFFFFFF;        // rounded corners (pixels), width and colour of the frame
        public readonly List<Item> Items = new List<Item>(); public readonly List<Actor> Actors = new List<Actor>(); public readonly List<Puff> Puffs = new List<Puff>();
        public Vec Sun = new Vec(-.45, .80, -.40);       // direction to the sun
        public int SunRgb = 0xFFF3D8, SkyRgb = 0xBFD9FF, GroundRgb = 0x8FA36A; public float SunLevel = 1.0f, SkyLevel = .52f; public int Clear = 0x7DB9EE;
        public float Cheer;                              // 0..1: how excited the crowd is
        public readonly float[] Crowd = new float[12];   // mood of the spectators, see Crowd.Vs
        public bool Small;                               // a small window: own small shadow picture and few occlusion samples
    }

    /// <summary>
    /// The renderer of the modern 3D view: one sun with soft shadows, sky light, ambient occlusion, multisampling. What a surface looks like is decided by its material number:
    /// 0-19 plain (here), 20-39 players (Body.Glsl), 40-79 ballpark (Ballpark.Glsl). Those two files supply 'void playerSurf(int m, inout Surf s)' and 'void parkSurf(int m, inout Surf s)'.
    /// </summary>
    sealed class Render
    {
        readonly App app; readonly Gl.Mesh full = new Gl.Mesh(2), puffs = new Gl.Mesh(3, 2, 4, 2); Gl.Shader still, skin, many, stillD, skinD, manyD, aoS, blurS, puffS, showS; readonly Gl.Target[] sun = new Gl.Target[2]; float[] pv = new float[4096];
        sealed class Set { public Gl.Target Pic; public Gl.DepthTarget Pre; public Gl.Target Ao, Ao2; public int W, H, Samples, Used; } readonly Dictionary<int, Set> sets = new Dictionary<int, Set>(); int tick;
        public readonly int Noise;                       // 256 x 256 tiling noise with mipmaps: r fine grain, g medium, b coarse, a cells
        public float Time;                               // seconds; stands still when the game is paused
        /// <summary>Textures for the materials, by unit: 4 parkA, 5 parkB, 6 boardT, 7 faceT, 8 wearT, 9 crowdT. 0 = none.</summary>
        public readonly int[] Tex = new int[10]; public float[] Park; static readonly float[] noPark = new float[84];       // Park: colours and choices of a park made with the kit (ParkModel.Pack), null: none
        static readonly string[] TexName = { null, null, null, null, "parkA", "parkB", "boardT", "faceT", "wearT", "crowdT" };

        public Render(App a)
        {
            app = a; full.Upload(new float[] { -1, -1, 3, -1, -1, 3 }, 6, false); Noise = MakeNoise(); string fs = Head + Body.Glsl + Ballpark.Glsl + Light;
            still = new Gl.Shader("still", StillVs, fs, "p", "n", "uv", "c"); skin = new Gl.Shader("figures", SkinVs, fs, "p", "n", "uv", "k", "bi", "bw"); many = new Gl.Shader("crowd", Crowd.Vs, fs, "p", "n", "uv", "c", "i0", "i1", "i2");
            stillD = new Gl.Shader("still depth", StillVs, "void main(){}", "p", "n", "uv", "c"); skinD = new Gl.Shader("figure depth", SkinVs, "void main(){}", "p", "n", "uv", "k", "bi", "bw"); manyD = new Gl.Shader("crowd depth", Crowd.Vs, "void main(){}", "p", "n", "uv", "c", "i0", "i1", "i2");
            aoS = new Gl.Shader("occlusion", FullVs, AoFs, "p"); blurS = new Gl.Shader("blur", FullVs, BlurFs, "p"); puffS = new Gl.Shader("puffs", PuffVs, PuffFs, "p", "q", "c", "k"); showS = new Gl.Shader("show", ShowVs, ShowFs, "p");
        }

        // ------------------------------------------------------------------ shaders

        const string FullVs = "in vec2 p; out vec2 q; void main(){ q=p*.5+.5; gl_Position=vec4(p,0,1); }";
        const string VsOut = "uniform mat4 vp; out vec3 wp,wn,wc; out vec2 wuv; flat out float wm; out float wb;\n";
        const string StillVs = "in vec3 p; in vec3 n; in vec2 uv; in vec4 c; uniform mat4 world; uniform float shellH;\n" + VsOut + "void main(){ vec4 w=world*vec4(p,1); wn=normalize(mat3(world)*n); w.xyz+=wn*shellH; wp=w.xyz; wuv=uv; wc=c.rgb; wm=c.a; wb=0.; gl_Position=vp*w; }";
        const string SkinVs = "in vec3 p; in vec3 n; in vec2 uv; in vec2 k; in vec4 bi; in vec4 bw; uniform vec4 bone[48]; uniform vec3 look[12];\n" + VsOut +
            "void main(){ vec3 P=vec3(0),N=vec3(0); for(int i=0;i<4;i++){ int b=int(bi[i]+.5)*3; vec4 v=vec4(p,1); P+=bw[i]*vec3(dot(bone[b],v),dot(bone[b+1],v),dot(bone[b+2],v)); N+=bw[i]*vec3(dot(bone[b].xyz,n),dot(bone[b+1].xyz,n),dot(bone[b+2].xyz,n)); } wp=P; wn=normalize(N); wuv=uv; wc=look[int(k.x+.5)]; wm=k.y; wb=bi.x; gl_Position=vp*vec4(P,1); }";

        /// <summary>Everything a material may use. Colours inside are linear light; use lin() for colours given as on the screen.</summary>
        const string Head = @"in vec3 wp,wn,wc; in vec2 wuv; flat in float wm; in float wb; out vec4 o;
uniform vec3 eye,look0,sun,sunC,skyC,groundC; uniform float parallel,time,cheer,shell,aoOn; uniform mat4 lightM; uniform vec2 aoPx; uniform vec4 face;
uniform float boxFade,night; uniform sampler2DShadow shadowT; uniform sampler2D aoT,noiseT,parkA,parkB,boardT,faceT,wearT,crowdT;
struct Surf { vec3 p,n,v; vec2 uv; vec3 c; float rough,spec,wrap,glow,occ,sheen,bone; };
// p place, n normal, v direction to the eye, c colour (linear), rough 0..1, spec strength of the highlight, wrap softness of the shadow side, glow own light, occ extra occlusion, sheen soft edge light of cloth
float cover=1.;       // how much of what is behind it a surface hides; only for things drawn as Item.Net
vec3 lin(vec3 c){ return pow(max(c,vec3(0)),vec3(2.2)); }
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float nz(vec2 p){ return texture(noiseT,p).r; }
// night: 1 in a night game, 0 by day and in a dome. The sky of a night game: nearly black overhead, the glow of the town at the horizon, thin clouds lit from below, a few stars; r1, r2: height of two ridges of hills.
vec3 nightSky(vec3 d,float cloudy,float r1,float r2){ float h=max(d.y,0.); vec3 c=mix(lin(vec3(.200,.205,.300)),lin(vec3(.075,.095,.190)),smoothstep(0.,.30,h)); c=mix(c,lin(vec3(.030,.040,.100)),smoothstep(.25,.9,h));
 vec2 q=d.xz/(h+.16)*.055+vec2(time*.0006,.2); float f=texture(noiseT,q).b*.62+texture(noiseT,q*2.7+.3).b*.26+texture(noiseT,q*7.).g*.12,cl=smoothstep(.72-.40*cloudy,1.,f)*smoothstep(.015,.10,h); c=mix(c,lin(vec3(.215,.215,.290)),cl*.7);
 vec2 g=vec2(atan(d.x,d.z)*38.,d.y*42.),i=floor(g),e=vec2(hash(i+1.7),hash(i+9.2))*.7+.15; float w=max(max(fwidth(d.x),fwidth(d.y))*42.,.02),k=hash(i+4.4); if(w<.4) c+=vec3(.75,.82,1.)*smoothstep(w*1.6,0.,length(fract(g)-e))*step(.80,k)*(k-.74)*1.6*(1.-cl)*smoothstep(.05,.25,h);
 float s=fwidth(d.y)+.0006; c=mix(c,lin(vec3(.105,.120,.180)),smoothstep(s,-s,d.y-r1)); return mix(c,lin(vec3(.060,.080,.110)),smoothstep(s,-s,d.y-r2)); }
// A window (id) of a house beyond the park: every third one has light in it at night. a: how much of this spot is glass.
void lamplit(inout Surf s,vec2 id,float a){ if(night<.5) return; float h=hash(id+2.3); vec3 c=h>.90?lin(vec3(.80,.86,.95)):lin(vec3(1.,.80,.47)); if(h>.66){ s.c=mix(s.c,c*(.45+.5*hash(id+7.1)),a); s.glow=max(s.glow,a); } else s.c=mix(s.c,s.c*.35,a); }
// How much of the floodlights reaches a place: the field all of it, the stands less, the town next to nothing.
float flood(vec3 p,int m){ if(night<.5) return 1.; float r=length(p.xz-vec2(0.,110.)),k=mix(1.,.50,smoothstep(205.,330.,r))*mix(1.,.05,smoothstep(330.,540.,r)); k*=mix(1.,.45,smoothstep(45.,110.,p.y)); if(m==41||m==66||m==76||m==77||m==81||m==82||m==97||m==106||m==107) k*=.35; return k; }
vec3 bump(vec3 n,vec3 p,float h,float k){ vec3 dx=dFdx(p),dy=dFdy(p),r1=cross(dy,n),r2=cross(n,dx); float d=dot(dx,r1); vec3 g=sign(d)*(dFdx(h)*r1+dFdy(h)*r2); return normalize(abs(d)*n-k*g); }
";
        const string Light = @"
float shade0(vec3 p,vec3 n){ vec4 q=lightM*vec4(p+n*.05,1); vec3 s=q.xyz*.5+.5; if(s.z>=1.||any(lessThan(s.xy,vec2(0)))||any(greaterThan(s.xy,vec2(1)))) return 1.; vec2 t=1./vec2(textureSize(shadowT,0)); float a=0.;
 for(int i=0;i<16;i++){ float r=sqrt((float(i)+.5)/16.)*2.6,w=float(i)*2.39996; a+=texture(shadowT,vec3(s.xy+vec2(cos(w),sin(w))*r*t,s.z-.0006)); } a/=16.; if(boxFade>.5){ vec2 q0=abs(s.xy*2.-1.); a=mix(a,1.,smoothstep(.78,1.,max(q0.x,q0.y))); } return a; }
void plain(int m,inout Surf s){ if(m==1){ s.rough=.35; s.spec=.35; } else if(m==2){ s.glow=1.; } else if(m==3){ s.rough=.3; s.spec=.8; } else if(m==4){ s.glow=.35; s.rough=.9; s.spec=.02; s.wrap=.6; } }
vec3 lit(Surf s,float fl){ vec3 sunC=sunC*fl,skyC=skyC*mix(.06,1.,fl),groundC=groundC*mix(.06,1.,fl); float d=dot(s.n,sun),k=clamp((d+s.wrap)/(1.+s.wrap),0.,1.); float sh=d>-s.wrap?shade0(s.p,s.n):0.; float ao=aoOn>.5?texture(aoT,gl_FragCoord.xy*aoPx).r:1.; float occ=ao*s.occ;
 vec3 amb=mix(groundC,skyC,s.n.y*.5+.5)*occ; vec3 c=s.c*(sunC*k*sh*mix(1.,occ,.35)+amb); if(night>.5){ vec3 l2=normalize(vec3(-sun.x*2.,sun.y*.55,sun.z)); c+=s.c*sunC*.38*max(dot(s.n,l2),0.)*occ; } vec3 h=normalize(sun+s.v); float e=mix(220.,6.,sqrt(s.rough)); c+=sunC*sh*s.spec*pow(max(dot(s.n,h),0.),e)*step(0.,d); float f=pow(1.-max(dot(s.n,s.v),0.),4.); c+=skyC*f*occ*(s.spec*.5+s.sheen*s.c*2.); return mix(c,s.c,s.glow); }
void main(){ Surf s; s.p=wp; s.n=normalize(wn); s.v=parallel>.5?-look0:normalize(eye-wp); if(dot(s.n,s.v)<0.&&int(wm+.5)!=50) s.n=-s.n; s.uv=wuv; s.c=lin(wc); s.rough=.8; s.spec=.05; s.wrap=.12; s.glow=0.; s.occ=1.; s.sheen=0.; s.bone=wb; int m=int(wm+.5);
 if(m>=20&&m<40) playerSurf(m,s); else if(m>=40&&m<80) parkSurf(m,s); else if(m>=80) kitSurf(m,s); else plain(m,s); vec3 c=lit(s,flood(s.p,m)); if(m>=40&&m!=96&&park[6].w>0.&&!(night>.5&&m==52)) c=mix(c,night>.5?lin(vec3(.115,.125,.190)):lin(park[6].rgb),1.-exp(-max(length(wp-vec3(0,0,110))-330.,0.)*park[6].w)); c=mix(c,1.-exp(-(c-.75)*4.)*.25,step(.75,c)); o=vec4(pow(clamp(c,0.,1.),vec3(1./2.2)),cover); }";

        // Occlusion from the depth picture. Works in world space, so it is the same size in every view.
        const string AoFs = @"in vec2 q; out vec4 o; uniform sampler2D depthT; uniform mat4 vp,inv; uniform float radius,power; uniform int taps;
vec3 at(vec2 u){ float d=texture(depthT,u).r; vec4 w=inv*vec4(u*2.-1.,d*2.-1.,1); return w.xyz/w.w; }
void main(){ float d=texture(depthT,q).r; if(d>=1.){ o=vec4(1); return; } vec3 p=at(q); vec2 t=1./vec2(textureSize(depthT,0)); vec3 l=at(q-vec2(t.x,0)),r=at(q+vec2(t.x,0)),b=at(q-vec2(0,t.y)),a=at(q+vec2(0,t.y)); vec3 dx=distance(l,p)<distance(r,p)?p-l:r-p,dy=distance(b,p)<distance(a,p)?p-b:a-p; vec3 n=normalize(cross(dy,dx)); vec4 e=inv*vec4(q*2.-1.,-1,1); if(dot(n,e.xyz/e.w-p)<0.) n=-n;
 float s=fract(52.9829189*fract(dot(gl_FragCoord.xy,vec2(.06711056,.00583715))))*6.2832,c=0.; vec3 u=normalize(abs(n.y)<.9?cross(n,vec3(0,1,0)):cross(n,vec3(1,0,0))),v=cross(n,u);
 for(int i=0;i<taps;i++){ float f=(float(i)+.5)/float(taps),w=s+float(i)*2.39996,z=sqrt(1.-f*.93),g=mix(.12,1.,f*f)*radius; vec3 k=p+(u*cos(w)*sqrt(f*.93)+v*sin(w)*sqrt(f*.93)+n*z)*g+n*.02; vec4 h=vp*vec4(k,1); vec2 m=h.xy/h.w*.5+.5; vec3 x=at(m); vec3 y=x-p; float len=length(y); vec4 hx=vp*vec4(x,1); if(hx.z/hx.w<h.z/h.w-1e-6) c+=smoothstep(2.2,.6,len/radius)*max(0.,dot(n,y)/max(len,1e-3)+.25); }
 o=vec4(vec3(pow(clamp(1.-c/float(taps)*1.25,0.,1.),power)),1); }";
        const string BlurFs = @"in vec2 q; out vec4 o; uniform sampler2D pic,depthT; uniform mat4 inv; uniform vec2 dir;
vec3 at(vec2 u){ float d=texture(depthT,u).r; vec4 w=inv*vec4(u*2.-1.,d*2.-1.,1); return w.xyz/w.w; }
void main(){ vec3 p=at(q); float s=0.,w=0.; for(int i=-3;i<=3;i++){ vec2 u=q+dir*float(i); float k=exp(-float(i*i)*.12)*exp(-distance(at(u),p)*1.2); s+=texture(pic,u).r*k; w+=k; } o=vec4(vec3(s/max(w,1e-4)),1); }";

        const string PuffVs = "in vec3 p; in vec2 q; in vec4 c; in vec2 k; uniform mat4 vp; out vec2 s; out vec4 col; flat out float kind; flat out float add; out float sd; void main(){ s=q; col=c; kind=mod(k.x,10.); add=floor(k.x/10.)*.1; sd=k.y; gl_Position=vp*vec4(p,1); }";
        const string PuffFs = @"in vec2 s; in vec4 col; flat in float kind; flat in float add; in float sd; out vec4 o; uniform sampler2D noiseT,depthT; uniform vec2 px; uniform mat4 inv; uniform float soft;
vec3 at(float d){ vec4 w=inv*vec4(gl_FragCoord.xy*px*2.-1.,d*2.-1.,1); return w.xyz/w.w; }
void main(){ float r=length(s),a; int k=int(kind+.5); if(k==1){ float n=texture(noiseT,s*.11+sd*.37).g*.7+texture(noiseT,s*.23-sd*.21).b*.6; a=smoothstep(1.,.1,r)*smoothstep(.25,.95,n+.45*(1.-r)); } else if(k==2) a=smoothstep(1.,.9,r); else if(k==3){ float w=atan(s.y,s.x); a=smoothstep(1.,.0,r/(.45+.55*pow(abs(cos(w*4.)),6.))); } else if(k==4) a=smoothstep(.0,.12,1.-r)*smoothstep(.62,.82,r); else if(k==5) a=1.; else if(k==6) a=smoothstep(1.,.62,r); else { a=max(0.,1.-r*r); a*=a; } if(soft>.5&&k==1) a*=smoothstep(.0,.9,distance(at(texture(depthT,gl_FragCoord.xy*px).r),at(gl_FragCoord.z))); a*=col.a; if(a<.003) discard; o=vec4(col.rgb*a,a*(1.-add)); }";

        const string ShowVs = "in vec2 p; out vec2 q; uniform vec4 at; void main(){ q=p*.5+.5; vec2 u=vec2(q.x,1.-q.y); gl_Position=vec4(at.xy+u*at.zw,0,1); }";
        const string ShowFs = @"in vec2 q; out vec4 o; uniform sampler2D pic; uniform vec2 size; uniform float round0,frame,alpha; uniform vec3 rim;
void main(){ if(any(lessThan(q,vec2(0)))||any(greaterThan(q,vec2(1)))) discard; vec3 c=texture(pic,q).rgb; if(round0<=0.&&frame<=0.){ o=vec4(c,alpha); return; } vec2 p=(q-.5)*size,b=size*.5-round0; vec2 d=abs(p)-b; float e=length(max(d,0.))+min(max(d.x,d.y),0.)-round0; float a=clamp(.5-e,0.,1.); c=mix(c,rim,clamp(e+frame+.5,0.,1.)); o=vec4(c,a*alpha); }";

        // ------------------------------------------------------------------ drawing

        static float[] Rgb(int c, float k) { return new float[] { (float)Math.Pow((c >> 16 & 255) / 255.0, 2.2) * k, (float)Math.Pow((c >> 8 & 255) / 255.0, 2.2) * k, (float)Math.Pow((c & 255) / 255.0, 2.2) * k }; }
        static Vec V(float[] a) { return new Vec(a[0], a[1], a[2]); }

        /// <summary>From the sun: a square of side 2 * reach round the focus, moved in whole shadow pixels so that edges do not crawl.</summary>
        static float[] SunView(Lens l, Vec sunDir, int size)
        {
            Vec z = -sunDir.Unit, x = Vec.Cross(new Vec(0, 1, 0), z).Unit, y = Vec.Cross(z, x); float r = l.Reach, px = 2 * r / size; double cx = Math.Round(Vec.Dot(l.Focus, x) / px) * px, cy = Math.Round(Vec.Dot(l.Focus, y) / px) * px, cz = Vec.Dot(l.Focus, z);
            return new float[] { x.X / r, x.Y / r, x.Z / r, (float)(-cx / r), y.X / r, y.Y / r, y.Z / r, (float)(-cy / r), z.X / (r * 1.6f), z.Y / (r * 1.6f), z.Z / (r * 1.6f), (float)(-cz / (r * 1.6f)), 0, 0, 0, 1 };
        }

        Set Targets(int w, int h, int samples)
        {
            int key = w * 100000 + h * 10 + (samples > 1 ? samples : 0); Set s; if (sets.TryGetValue(key, out s)) { s.Used = tick; return s; }
            List<int> old = new List<int>(); foreach (KeyValuePair<int, Set> q in sets) if (tick - q.Value.Used > 30 || q.Value.W == w && q.Value.H == h) old.Add(q.Key); foreach (int k in old) { Set o = sets[k]; o.Pic.Dispose(); o.Pre.Dispose(); o.Ao.Dispose(); o.Ao2.Dispose(); sets.Remove(k); }
            s = new Set(); s.W = w; s.H = h; s.Samples = samples; s.Used = tick; try { s.Pic = new Gl.Target(w, h, samples, true, false); } catch (NotSupportedException) { s.Pic = new Gl.Target(w, h, 1, true, false); }
            int aw = Math.Max(1, w > 2000 ? w / 2 : w), ah = Math.Max(1, w > 2000 ? h / 2 : h); s.Pre = new Gl.DepthTarget(aw, ah, false); s.Ao = new Gl.Target(aw, ah, 1, false, false); s.Ao2 = new Gl.Target(aw, ah, 1, false, false); sets[key] = s; return s;
        }

        void Depth(Shot s, float[] vp, bool shadow)
        {
            stillD.Use().Set("vp", vp).Set("shellH", 0f); foreach (Item i in s.Items) { if (i.Model.Many > 0 || i.Net || shadow && !i.Shadow) continue; stillD.Set("world", i.World); i.Model.Mesh.Draw(); }
            bool on = false; foreach (Item i in s.Items) { if (i.Model.Many == 0 || shadow && !i.Shadow) continue; if (!on) { on = true; manyD.Use().Set("vp", vp).Set("time", Time).Set4("crowd", s.Crowd); } Model m = shadow && i.Cast != null ? i.Cast : i.Model; m.Mesh.DrawMany(m.Many); }
            skinD.Use().Set("vp", vp); foreach (Actor a in s.Actors) { skinD.Set4("bone", a.Bones); foreach (Skin k in a.Parts) k.Mesh.Draw(); }
        }

        void Common(Gl.Shader g, Shot s, float[] vp, float[] light, bool ao, int w, int h)
        {
            Lens l = s.Lens; Vec sn = s.Sun.Unit; float[] a = Rgb(s.SunRgb, s.SunLevel), b = Rgb(s.SkyRgb, s.SkyLevel), c = Rgb(s.GroundRgb, s.SkyLevel * .75f); Vec lk = l.Look.Unit;
            g.Use().Set("vp", vp).Set("lightM", light).Set("eye", l.Eye.X, l.Eye.Y, l.Eye.Z).Set("look0", lk.X, lk.Y, lk.Z).Set("parallel", l.Parallel ? 1f : 0f).Set("sun", sn.X, sn.Y, sn.Z).Set("sunC", a[0], a[1], a[2]).Set("skyC", b[0], b[1], b[2]).Set("groundC", c[0], c[1], c[2])
                .Set("time", Time).Set4("park", Park ?? noPark).Set("boxFade", Park != null ? 1f : 0f).Set("cheer", s.Cheer).Set("night", ParkModel.Floodlit ? 1f : 0f).Set("shell", 0f).Set("aoOn", ao ? 1f : 0f).Set("aoPx", 1f / w, 1f / h).Set("shadowT", 1).Set("aoT", 2).Set("noiseT", 3); for (int i = 4; i < Tex.Length; i++) g.Set(TexName[i], i);
        }

        /// <summary>Draws one picture and lays it into the window.</summary>
        public void Draw(Shot s, int winW, int winH)
        {
            tick++; Ease ease = app.Ease; int aa = ease.Aa(app.Cfg.Int("aa", 2)), aoi = ease.Ao(app.Cfg.Int("ao", 2)), samples = Math.Min(1 << aa, Gl.MaxSamples), fullW = Math.Max(8, (int)Math.Round(s.W)), fullH = Math.Max(8, (int)Math.Round(s.H)), w = Math.Max(8, (int)(fullW * ease.Scale)), h = Math.Max(8, (int)(fullH * ease.Scale)); Set t = Targets(w, h, samples); float[] vp = s.Lens.Clip;
            if (s.Small && aoi > 1) aoi = 1; int si = s.Small ? 1 : 0, big = s.Small ? 1024 : ease.Level >= 3 ? 1024 : ease.Level == 2 ? 2048 : winH > 1300 ? 4096 : 3072; if (sun[si] == null || sun[si].W != big) { if (sun[si] != null) sun[si].Dispose(); sun[si] = new Gl.Target(big, big, 1, false, true); } float[] light = SunView(s.Lens, s.Sun, big);
            Gl.glDisable(Gl.BLEND); Gl.glDisable(Gl.CULL_FACE); Gl.glEnable(Gl.DEPTH_TEST); Gl.glDepthMask(1); Gl.glDepthFunc(Gl.LEQUAL); for (int i = 1; i < Tex.Length; i++) Gl.UseTex(i, 0);
            sun[si].Bind(); Gl.glClear(Gl.DEPTH); Gl.glEnable(Gl.POLYGON_OFFSET); Gl.glPolygonOffset(2.2f, 3f); Depth(s, light, true); Gl.glDisable(Gl.POLYGON_OFFSET);
            if (aoi > 0)
            {
                t.Pre.Bind(); Gl.glClear(Gl.DEPTH); Depth(s, vp, false); float[] inv = Mat.Inverse(vp); Gl.glDisable(Gl.DEPTH_TEST); Gl.UseTex(0, t.Pre.DepthTex); t.Ao.Bind(); aoS.Use().Set("depthT", 0).Set("vp", vp).Set("inv", inv).Set("radius", 1.5f).Set("power", aoi == 1 ? .8f : aoi == 2 ? 1.3f : 1.8f).Set("taps", aoi == 1 ? 10 : aoi == 2 ? 18 : 32); full.Draw();
                for (int k = 0; k < 2; k++) { (k == 0 ? t.Ao2 : t.Ao).Bind(); Gl.UseTex(0, k == 0 ? t.Ao.Tex : t.Ao2.Tex); Gl.UseTex(1, t.Pre.DepthTex); blurS.Use().Set("pic", 0).Set("depthT", 1).Set("inv", inv).Set("dir", k == 0 ? 1f / t.Ao.W : 0f, k == 0 ? 0f : 1f / t.Ao.H); full.Draw(); } Gl.glEnable(Gl.DEPTH_TEST);
            }
            t.Pic.Bind(); float[] sky = { (s.Clear >> 16 & 255) / 255f, (s.Clear >> 8 & 255) / 255f, (s.Clear & 255) / 255f }; Gl.glClearColor(sky[0], sky[1], sky[2], 1); Gl.glClear(Gl.COLOR | Gl.DEPTH); Gl.UseTex(1, sun[si].DepthTex); Gl.UseTex(2, t.Ao.Tex); Gl.UseTex(3, Noise); for (int i = 4; i < Tex.Length; i++) Gl.UseTex(i, Tex[i]);
            Common(skin, s, vp, light, aoi > 0, w, h); foreach (Actor a in s.Actors) { skin.Set4("bone", a.Bones).Set3("look", a.Look).Set("face", a.Face[0], a.Face[1], a.Face[2], a.Face[3]); foreach (Skin k in a.Parts) k.Mesh.Draw(); }
            Common(still, s, vp, light, aoi > 0, w, h); foreach (Item i in s.Items) { if (i.Model.Many > 0 || i.Net) continue; still.Set("world", i.World).Set("shellH", 0f).Set("shell", 0f); i.Model.Mesh.Draw(); }
            bool any = false; foreach (Item i in s.Items) any |= i.Model.Many > 0; if (any) { Common(many, s, vp, light, aoi > 0, w, h); many.Set4("crowd", s.Crowd); foreach (Item i in s.Items) if (i.Model.Many > 0) i.Model.Mesh.DrawMany(i.Model.Many); }
            any = false; foreach (Item i in s.Items) any |= i.Shells > 0; if (any) { still.Use(); foreach (Item i in s.Items) for (int k = 1; k <= i.Shells; k++) { still.Set("world", i.World).Set("shellH", i.ShellHeight * k / i.Shells).Set("shell", k / (float)i.Shells); i.Model.Mesh.Draw(); } }
            any = false; foreach (Item i in s.Items) any |= i.Net; if (any) { Common(still, s, vp, light, false, w, h); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.SRC_ALPHA, Gl.ONE_MINUS_SRC_ALPHA); Gl.glDepthMask(0); foreach (Item i in s.Items) if (i.Net) { still.Set("world", i.World).Set("shellH", 0f).Set("shell", 0f); i.Model.Mesh.Draw(); } Gl.glDepthMask(1); Gl.glDisable(Gl.BLEND); }
            int own = s.Puffs.Count; if (ParkModel.Floodlit && !s.Small) Glare(s); Puffs(s, vp, aoi > 0 ? t.Pre.DepthTex : 0, w, h); s.Puffs.RemoveRange(own, s.Puffs.Count - own); Gl.glDisable(Gl.DEPTH_TEST); t.Pic.Resolve();
            app.BindOut(winW, winH); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.SRC_ALPHA, Gl.ONE_MINUS_SRC_ALPHA); Gl.UseTex(0, t.Pic.Tex); float[] f = Raw(s.FrameRgb); showS.Use().Set("pic", 0).Set("at", (float)Math.Round(s.X) * 2 / winW - 1, 1 - (float)Math.Round(s.Y) * 2 / winH, fullW * 2f / winW, -fullH * 2f / winH).Set("size", (float)fullW, (float)fullH).Set("round0", s.Round).Set("frame", s.Frame).Set("alpha", s.Alpha).Set("rim", f[0], f[1], f[2]); full.Draw(); Gl.glDisable(Gl.BLEND);
        }
        static float[] Raw(int c) { return new float[] { (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f }; }

        /// <summary>At night: a soft shine in front of every bank of lamps that looks towards the camera.</summary>
        static void Glare(Shot s)
        {
            foreach (Item i in s.Items) if (i.Model.Banks != null) foreach (Lamps b in i.Model.Banks)
                    {
                        Vec to = s.Lens.Parallel ? -s.Lens.Look.Unit : (s.Lens.Eye - b.At).Unit; double k = Vec.Dot(b.Way, to); if (k < .12) continue; double big = 3 + 1.9 * Math.Sqrt(b.Many); for (int j = 0; j < 2; j++) { Puff q = new Puff(); q.At = b.At + to * 5; q.Size = (float)(j == 0 ? big : big * 2.6); q.A = (float)((j == 0 ? .30 : .09) * Math.Min(1, k * 1.5)); q.R = .93f; q.G = .96f; q.B = 1; q.Add = 1; s.Puffs.Add(q); }
                    }
        }

        void Puffs(Shot s, float[] vp, int depthTex, int w, int h)
        {
            if (s.Puffs.Count == 0) return; Lens l = s.Lens; int n = 0; foreach (Puff q in s.Puffs)
            {
                Vec z = l.Parallel ? l.Look.Unit : (q.At - l.Eye).Unit, x = Vec.Cross(new Vec(0, 1, 0), z).Unit, y = Vec.Cross(z, x); if (q.Flat) { x = new Vec(1, 0, 0); y = new Vec(0, 0, 1); } float kind = q.Kind + 10 * (int)(q.Add * 10 + .5f); double c = Math.Cos(q.Turn) * q.Size, d = Math.Sin(q.Turn) * q.Size; if (n + 66 > pv.Length) Array.Resize(ref pv, pv.Length * 2);
                for (int k = 0; k < 6; k++) { float u = k == 1 || k == 2 || k == 4 ? 1 : -1, v = k == 2 || k == 4 || k == 5 ? 1 : -1; Vec p = q.At + x * (u * c - v * d) + y * (u * d + v * c); pv[n++] = p.X; pv[n++] = p.Y; pv[n++] = p.Z; pv[n++] = u; pv[n++] = v; pv[n++] = q.R; pv[n++] = q.G; pv[n++] = q.B; pv[n++] = q.A; pv[n++] = kind; pv[n++] = q.Turn; }
            }
            puffs.Upload(pv, n, true); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.ONE, Gl.ONE_MINUS_SRC_ALPHA); Gl.glDepthMask(0); Gl.UseTex(0, Noise); Gl.UseTex(1, depthTex != 0 ? depthTex : Noise); puffS.Use().Set("vp", vp).Set("noiseT", 0).Set("depthT", 1).Set("soft", depthTex != 0 ? 1f : 0f).Set("px", 1f / w, 1f / h).Set("inv", depthTex != 0 ? Mat.Inverse(vp) : vp); puffs.Draw(); Gl.glDepthMask(1); Gl.glDisable(Gl.BLEND);
        }

        /// <summary>Tiling noise. r: every pixel its own value, slightly softened; g: features of 8 pixels; b: features of 32 pixels; a: round cells.</summary>
        static int MakeNoise()
        {
            const int S = 256; Random r = new Random(7); double[][] l = new double[4][]; int[] step = { 1, 8, 32 };
            for (int k = 0; k < 3; k++)
            {
                l[k] = new double[S * S]; double amp = 1, sum = 0; for (int st = step[k]; st >= 1 && amp > .12; st /= 2, amp *= .5)
                {
                    int g = S / st; double[] v = new double[g * g]; for (int i = 0; i < v.Length; i++) v[i] = r.NextDouble(); sum += amp;
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { double fx = (x % st) / (double)st, fy = (y % st) / (double)st; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); int a = x / st, b = y / st, a1 = (a + 1) % g, b1 = (b + 1) % g; l[k][y * S + x] += amp * ((v[b * g + a] * (1 - fx) + v[b * g + a1] * fx) * (1 - fy) + (v[b1 * g + a] * (1 - fx) + v[b1 * g + a1] * fx) * fy); }
                }
                for (int i = 0; i < l[k].Length; i++) l[k][i] /= sum;
            }
            l[3] = new double[S * S]; const int C = 16; double[] cx = new double[C * C], cy = new double[C * C]; for (int i = 0; i < C * C; i++) { cx[i] = r.NextDouble(); cy[i] = r.NextDouble(); }
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { double px = x / (double)S * C, py = y / (double)S * C, m = 9; int ix = (int)px, iy = (int)py; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { int q = ((iy + b + C) % C) * C + (ix + a + C) % C; double dx = ix + a + cx[q] - px, dy = iy + b + cy[q] - py; m = Math.Min(m, dx * dx + dy * dy); } l[3][y * S + x] = Math.Min(1, Math.Sqrt(m)); }
            int[] t = new int[S * S]; for (int i = 0; i < t.Length; i++) t[i] = B(l[3][i]) << 24 | B(l[0][i]) << 16 | B(l[1][i]) << 8 | B(l[2][i]); return Gl.Texture(S, S, t, true, true, true);
        }
        static int B(double v) { return (int)(Math.Max(0, Math.Min(1, v)) * 255 + .5); }
    }
}

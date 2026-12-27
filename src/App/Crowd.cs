using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>
    /// The people in the stands. Every spectator is the same small mesh, drawn thousands of times; the graphics card moves the parts of each one by his own numbers, the time and the mood of the park,
    /// so that nothing is built anew while the game runs. A man sits, claps, gets up from his seat, bends his knees, jumps, waves his arms or whirls a towel, and everything in between: his own energy
    /// (0..1) decides, and that follows the mood of the park with a delay of his own. So nobody changes from one frame to the next, and a pause freezes all of them.
    /// </summary>
    static class Crowd
    {
        // Mesh: the colour of a vertex holds its part. red: 0 body, 1 head, 2 arm, 3 leg, 4 thing in the right hand; green: 0 left, 1 right (things: 1 pennant, 2 towel, 3 foam hand);
        // blue: limbs: 0 first bone, 1 second, 2 both in one (things: 0 the club's livelier colour, 1 the other one, 2 white).
        // Limbs are stored along their bone: y from 0 to 1 is the way from joint to joint, x and z lie across it.
        const double Hip = 1.30, Neck = 1.72;           // height of the hip of a sitting man over his step, and of the neck over the hip

        /// <summary>A spectator. simple: for the far stands.</summary>
        public static Shape Fan(bool simple)
        {
            Shape g = new Shape(); int a = simple ? 3 : 4, b = simple ? 6 : 8, n = simple ? 3 : 4; Part(g, 0, 0, 0, 60); Ballpark.Egg(g, new Vec(0, 2.05 - Hip, 0), .74, 1.0, .56, a, b, 0, Math.PI);
            Part(g, 1, 0, 0, 62); Ballpark.Egg(g, new Vec(0, 3.55 - Hip - Neck, .02), .62, .62, .6, a, b, 0, Math.PI); Part(g, 1, 0, 0, 61); Ballpark.Egg(g, new Vec(0, 3.70 - Hip - Neck, -.05), simple ? .80 : .73, simple ? .72 : .66, simple ? .80 : .73, 2, b, 0, Math.PI * .5);
            if (!simple) g.Tube(new Vec[] { new Vec(0, 3.72 - Hip - Neck, .45), new Vec(0, 3.66 - Hip - Neck, 1.0) }, new double[] { .42, .02 }, 6);
            for (int s = 0; s < 2; s++)
            {
                Part(g, 2, s, 0, 60); Limb(g, n, -.10, .20, 1.06, .235); Part(g, 2, s, 1, 62); if (simple) Limb(g, n, -.10, .17, 1.02, .25, 1.24, .05); else Limb(g, n, -.10, .165, .74, .17, 1.0, .25, 1.24, .06);
                if (simple) { Part(g, 3, s, 2, 63); Limb(g, n, 0, .36, 1.04, .30); } else { Part(g, 3, s, 0, 63); Limb(g, n, -.05, .37, 1.08, .32); Part(g, 3, s, 1, 63); Limb(g, n, -.06, .31, 1.04, .27); }
            }
            return g;
        }
        static void Part(Shape g, int part, int side, int bone, int material) { g.Ink(part << 16 | side << 8 | bone, material); }
        /// <summary>A round limb along y. at: place on the bone and radius, in turn.</summary>
        static void Limb(Shape g, int sides, params double[] at)
        {
            for (int i = 0; i + 3 < at.Length; i += 2) for (int j = 0; j < sides; j++) for (int k = 0; k < 6; k++)
                    {
                        int e = k == 2 || k == 4 || k == 5 ? i + 2 : i; double w = 2 * Math.PI * (j + (k == 1 || k == 2 || k == 4 ? 1 : 0)) / sides, c = Math.Cos(w), s = Math.Sin(w), slope = (at[i + 1] - at[i + 3]) / Math.Max(.05, at[i + 2] - at[i]); if (slope > 1.5) slope = 1.5;
                        g.Vertex(new Vec(c * at[e + 1], at[e], s * at[e + 1]), new Vec(c, slope, s).Unit, 0, at[e]);
                    }
        }

        /// <summary>What some of them wave: pennant, towel and big foam hand in one mesh; everybody shows only the one he has. Origin: the hand, y along the forearm. The cloths are flat strips (u v) that the shader bends.</summary>
        public static Shape Things()
        {
            Shape g = new Shape(); Part(g, 4, 1, 2, 53); Post(g, .05, -.25, 2.35); const int N = 4;
            for (int i = 0; i < N; i++) for (int j = 0; j < 2; j++) { Part(g, 4, 1, j, 53); Cloth(g, i / (double)N, (i + 1) / (double)N, j * .5, j * .5 + .5); }
            for (int i = 0; i < N; i++) for (int j = 0; j < 2; j++) { Part(g, 4, 2, 0, 53); Cloth(g, i / (double)N, (i + 1) / (double)N, j * .5, j * .5 + .5); }
            Part(g, 4, 3, 0, 53); Ballpark.Egg(g, new Vec(0, .75, 0), .64, .74, .34, 4, 8, 0, Math.PI); Ballpark.Egg(g, new Vec(.16, 1.65, 0), .25, .86, .25, 4, 6, 0, Math.PI); Ballpark.Egg(g, new Vec(-.56, 1.0, .02), .22, .46, .22, 3, 6, 0, Math.PI); return g;
        }
        static void Post(Shape g, double r, double y0, double y1) { for (int j = 0; j < 3; j++) { double a = j * Math.PI * 2 / 3, b = (j + 1) * Math.PI * 2 / 3; Vec p = new Vec(Math.Cos(a) * r, 0, Math.Sin(a) * r), q = new Vec(Math.Cos(b) * r, 0, Math.Sin(b) * r), lo = new Vec(0, y0, 0), hi = new Vec(0, y1, 0); g.Quad(p + lo, q + lo, q + hi, p + hi, (p + q).Unit); } }
        static void Cloth(Shape g, double u0, double u1, double v0, double v1) { Vec n = new Vec(0, 0, 9); g.Vertex(new Vec(), n, u0, v0); g.Vertex(new Vec(), n, u1, v0); g.Vertex(new Vec(), n, u1, v1); g.Vertex(new Vec(), n, u0, v0); g.Vertex(new Vec(), n, u1, v1); g.Vertex(new Vec(), n, u0, v1); }

        /// <summary>The last number of a spectator: which way he looks (degrees), which way his row faces the field, whose supporter he is (0 nobody's, 1 the visitors', 2 the home club's) and what he has with him (0 nothing, 1 pennant, 2 towel, 3 foam hand).</summary>
        public static float Pack(double yaw, Vec row, int club, int thing)
        {
            while (yaw > 180) yaw -= 360; while (yaw < -180) yaw += 360; int d = (int)Math.Round(Math.Atan2(row.X, row.Z) / (2 * Math.PI) * 64) & 63; return (float)(yaw + 720 * (club + 4 * thing + 16 * d));
        }
        /// <summary>One in three has something to wave.</summary>
        public static int Thing(int who) { int h = (int)((uint)who * 2654435761u >> 27); return h < 4 ? 1 : h < 9 ? 2 : h < 11 ? 3 : 0; }

        /// <summary>Tells a picture in what mood the park is.</summary>
        public static void Mood(Shot s, GameState g)
        {
            s.Cheer = g.Cheer; float[] m = s.Crowd; m[0] = g.Cheer; m[1] = g.Party; m[2] = g.PartyClub; int a = g.Rgb1[g.PartyClub], b = g.Rgb2[g.PartyClub]; if ((a | b) == 0) { a = 0xC8433B; b = 0xF4F2EC; } if (Lively(b) > Lively(a)) { int c = a; a = b; b = c; } a = Cloth(a); b = Cloth(b);
            for (int k = 0; k < 3; k++) { m[4 + k] = .055f + (a >> (16 - 8 * k) & 255) / 255f * .84f; m[8 + k] = .055f + (b >> (16 - 8 * k) & 255) / 255f * .84f; }
            // Now and then a wave rolls through the stands, one way and then the other.
            const double first = 60, every = 265, speed = 2.4; double t = g.PartyFor - first; int no = (int)Math.Floor(t / every); double x = -300 + (t - no * every) * speed; m[3] = -9999; m[7] = 1; if (g.Party > 0 && t >= 0) { m[7] = (no & 1) == 0 ? 1 : -1; m[3] = (float)(x * m[7]); }
        }
        /// <summary>Colour of paper and cloth in the hands of the fans: black or nearly black would look like holes in the picture, so it becomes cream white.</summary>
        public static int Cloth(int c) { return (c >> 16 & 255) * .30 + (c >> 8 & 255) * .59 + (c & 255) * .11 < 38 ? 0xF1EEE4 : c; }
        static double Lively(int c) { int a = c >> 16 & 255, b = c >> 8 & 255, d = c & 255; return Math.Max(a, Math.Max(b, d)) - Math.Min(a, Math.Min(b, d)) + Math.Max(a, Math.Max(b, d)) * .3; }

        /// <summary>A seat of the outfield stands, x feet to the right of centre and so far (0..1) towards the last row: where confetti, streamers and the lightning of cameras come from. False: nobody sits there.</summary>
        public static bool Seat(double x, double back, out Vec p) { if (Ballpark.Now != null) return Ballpark.Now.SeatAt(x, back, out p); if (Ballpark.Fen) return FenwayPark.Seat(x, back, out p); double z0 = Ballpark.WallZ(x) + 4, z1 = Ballpark.BackZ(x) - 5, z = z0 + (z1 - z0) * back; p = new Vec(x, Ballpark.Floor(x, z) + 5, z); return Math.Abs(x) > 29 && Math.Abs(x) < 236 && z1 > z0; }

        /// <summary>
        /// Vertex shader of everything that stands around many times: spectators, their things, trees.
        /// crowd[0]: noise of the park 0..1, home run 0..1, club that hit it (0 visitors, 1 home), where the wave is (feet right of centre); crowd[1]: the club's livelier colour, way of the wave (1 or -1); crowd[2]: its other colour.
        /// </summary>
        public const string Vs = @"in vec3 p; in vec3 n; in vec2 uv; in vec4 c; in vec4 i0; in vec4 i1; in vec4 i2; uniform float time; uniform vec4 crowd[3];
uniform mat4 vp; out vec3 wp,wn,wc; out vec2 wuv; flat out float wm; out float wb;
float R,r1,r2,r3,r4,wave,thing,st,arms,clap,eat,jump,dip,sq,roll,lean; vec3 hip;
// The body bends like a soft toy: more the higher the point lies over the hip. dip squashes, a jump stretches.
vec3 body(vec3 v){ v.xz*=1.+.5*sq; v.y*=1.-sq; float h=max(v.y,0.); v.x+=roll*h*(.55+.22*h); v.z+=lean*h; v.y-=(roll*roll+lean*lean)*.45*h; return v+hip; }
vec3 bodyN(vec3 m){ return vec3(m.x,m.y-roll*m.x-lean*m.z,m.z); }
// Point and normal of a limb from a to z with a joint that bends towards pole; L: length of each of its two bones.
void limb(vec3 a,inout vec3 z,vec3 pole,float L,float bone,out vec3 v,out vec3 m){
 vec3 d=z-a; float l=max(length(d),.02); d/=l; if(l>1.97*L){ l=1.97*L; z=a+d*l; } vec3 o=normalize(pole-d*dot(pole,d)),w=cross(d,o),k=a+d*l*.5+o*sqrt(max(L*L-l*l*.25,0.)); vec3 s=bone==1.?k:a,f=bone==0.?k:z,y=normalize(f-s),x=cross(y,w); v=s+(f-s)*p.y+w*p.x+x*p.z; m=w*n.x+y*n.y+x*n.z; }
// Where a hand is, seen from the hip; s: -1 left, 1 right.
vec3 hand(float s){
 float w=time*(8.+3.5*r3)+R*50.; vec3 lap=vec3(.40,.44,.84); if(s>0.) lap=mix(lap,vec3(.12,2.0,.80),eat); vec3 q=mix(lap,vec3(.08+.50*(.5+.5*sin(w*1.7)),1.32+.40*r1,.84),clap),u;
 float t=w*.85+s*(.2+1.3*r1); if(s>0.&&thing==2.) u=vec3(.62+.42*cos(w*1.1),3.05,.42*sin(w*1.1)); else if(s>0.&&thing>0.){ float a=.22+.62*sin(w*(thing==3.?.62:.8)); u=vec3(.60+1.8*sin(a),1.35+1.8*cos(a),.12+.15*cos(w)); }
 else if(r2<.22) u=vec3(.12+.75*(.5+.5*sin(w*1.25)),3.05,.35); else if(r2<.42) u=vec3(.85+.12*sin(t),2.55+.62*sin(t*1.1),.30-.2*sin(t)); else u=vec3(1.02+.46*sin(t),3.02+.16*cos(t),.10+.38*cos(t*.9));
 u=mix(u,vec3(.80,3.22,.05),wave); u.y-=.45*dip; return mix(q,u,arms)*vec3(s,1,1); }
void main(){
 wuv=uv; wm=c.a; wb=i1.w; int mat=int(c.a+.5);
 if(i1.w>=4.){ float a=radians(i2.w); mat3 r=mat3(cos(a),0,-sin(a),0,1,0,sin(a),0,cos(a)); vec3 v=p; v.x+=sin(time*.9+i1.w*30.)*.04*p.y; wp=r*(v*i0.w)+i0.xyz; wn=r*n; wc=mat==61?i2.rgb:c.rgb; gl_Position=vp*vec4(wp,1); return; }
 int part=int(c.r*255.+.5); float side=c.g*255.,bone=floor(c.b*255.+.5),pack=floor((i2.w+360.)/720.),club=mod(pack,4.); thing=mod(floor(pack/4.),4.); float row=floor(pack/16.)*.0981748,yaw=radians(i2.w-720.*pack);
 R=i1.w; wb=floor(R*4096.+.5)/4096.; r1=fract(R*13.7); r2=fract(R*71.3); r3=fract(R*337.9); r4=fract(R*1931.7);
 // his own energy: at a home run the visitors' or the home club's people, then those who came for the game, then the others
 float own=crowd[0].z>.5?(club==1.?mix(.50,.80,r4):1.):(club==1.?1.:club==2.?mix(.44,.82,r4):mix(.80,1.,r4)); float party=clamp(crowd[0].y*1.8-r1*.8,0.,1.)*own, stir=smoothstep(r2*.62,r2*.62+.34,crowd[0].x)*mix(.14,.66,r3),e=max(party,stir);
 clap=smoothstep(.02,.14,e); st=smoothstep(.24,.44,e); arms=smoothstep(.42,.62,e); eat=(1.-clap)*step(r4,.16)*smoothstep(.55,.85,sin(time*.9+R*70.));
 // jumps: down in the knees, up, and softly down again, everybody in his own time; now and then he only waves
 float leap=smoothstep(.52,.86,e)*mix(.62,1.35,r2)*mix(.30,1.,smoothstep(-.55,.25,sin(time*mix(.7,1.2,r4)+R*50.))),q=fract(time*mix(1.45,1.95,r3)+R*40.); jump=0.; dip=0.;
 float dw=(i0.x-crowd[0].w)*crowd[1].w,ahead=exp(-(dw-42.)*(dw-42.)/290.)*party; wave=exp(-dw*dw/560.)*party; leap*=1.-.85*max(wave,ahead);
 if(q<.40) dip=leap*sin(q*7.853982); else { float a=(q-.40)/.60; jump=leap*4.*a*(1.-a); dip=-.45*leap*sin(a*3.14159265); }
 jump+=wave*1.65; dip+=ahead*.90-wave*.45; arms=clamp(arms*(1.-.68*ahead)+wave,0.,1.); dip*=st;
 sq=dip*.17; float t=time*mix(1.6,2.6,r1)+R*30.; roll=(.03+.17*arms)*sin(t)+.05*st*sin(time*.6+R*9.); lean=.06+1.5*st*(1.-st)+.16*max(dip,0.)+.05*clap*sin(time*9.+R*50.)-.14*arms;
 hip=vec3(roll*-.18*st,mix(1.30,2.10,st)-.50*max(dip,0.)+jump+.05*clap*(1.-st)*sin(t*2.),mix(0.,.02,st)-.22*max(dip,0.));
 yaw+=st*.30*sin(time*mix(.35,.7,r3)+R*20.); vec3 v,m;
 if(part==0){ v=body(p); m=bodyN(n); }
 else if(part==1){ float lk=sin(time*mix(.22,.5,r1)+R*60.),h=(smoothstep(-.45,.45,lk)-.5)*mix(1.3,.7,st),k=cos(h),s=sin(h); v=vec3(p.x*k+p.z*s,p.y,p.z*k-p.x*s); m=vec3(n.x*k+n.z*s,n.y,n.z*k-n.x*s); float nod=.12*max(dip,0.)-arms*mix(.25,.55,r1); k=cos(nod); s=sin(nod); v=vec3(v.x,v.y*k-v.z*s,v.z*k+v.y*s); m=vec3(m.x,m.y*k-m.z*s,m.z*k+m.y*s); v=body(v+vec3(0,1.72,0)); m=bodyN(m); }
 else if(part==2){ float s=side*2.-1.; vec3 z=hand(s); limb(vec3(.58*s,1.36,.03),z,mix(vec3(s*.55,-1.,-.30),vec3(s*1.2,-.1,-.15),arms),.93,bone,v,m); v=body(v); m=bodyN(m); }
 else if(part==3){ float s=side*2.-1.; vec3 a=hip+vec3(s*.34,.04,.10*(1.-st)),z=vec3(s*mix(.40,.44,st),.10+max(jump-wave*.12,0.)+.22*jump*(1.-.5*r1),mix(1.05,.10,st)-.10*jump); limb(a,z,vec3(s*.2,.35,1.),1.08,bone,v,m); }
 else {
  // things: they come out of the pocket when he gets wild
  float show=smoothstep(.40,.62,party)*step(abs(side-thing),.5); if(show<=0.){ wp=wn=wc=vec3(0); gl_Position=vec4(2,2,2,1); return; } vec3 h=hand(1.),el=vec3(.58,1.36,.03),up=normalize(h-el+vec3(0,.9,0)); float w=time*(8.+3.5*r3)+R*50.;
  if(thing==1.){ vec3 x=normalize(cross(up,vec3(0,0,1))),z=cross(x,up); float g=cos(w*.8),u=uv.x; if(n.z>8.){ float flap=sin(time*13.-u*5.+R*30.)*.22*u; v=h+(up*(2.3-1.25*mix(uv.y,.5,u*.92))-x*g*u*1.9*(1.-.12*u)+z*flap-up*u*.25*(1.-abs(g)))*show; m=normalize(z*1.2-x*cos(time*13.-u*5.+R*30.)*.5+vec3(0,.3,0)); } else { v=h+(x*p.x+up*p.y+z*p.z)*show; m=x*n.x+z*n.z; } }
  else if(thing==2.){ float a=w*1.1-uv.x*1.25; vec3 d=vec3(cos(a),0,sin(a)); v=h+vec3(0,.1,0)+(d*(.15+uv.x*1.70)+vec3(0,1.15*(.5-uv.y)*(1.-.10*uv.x)+.14*sin(a*2.+uv.x*5.),0)+vec3(-sin(a),0,cos(a))*(uv.y-.5)*.5)*show; m=normalize(vec3(-sin(a),.55,cos(a))); }
  else { vec3 x=normalize(cross(up,vec3(0,0,1))),z=cross(x,up); v=h+(x*p.x+up*p.y+z*p.z)*show; m=x*n.x+up*n.y+z*n.z; }
  v=body(v); }
 float a=yaw,b=row; mat3 r=mat3(cos(a),0,-sin(a),0,1,0,sin(a),0,cos(a)); wp=r*(v*i0.w)+i0.xyz; wp.xz+=vec2(sin(b),cos(b))*(.72*st*i0.w); wn=r*normalize(m);
 wc=mat==60?i1.rgb:mat==61?i2.rgb:mat==63?vec3(.243,.290,.376):mat==62?vec3(max(arms,.35*clap)*(.75+.25*sin(time*5.+R*40.))):bone<.5&&!(thing==2.&&r1<.55)?crowd[1].rgb:bone<1.5?crowd[2].rgb:vec3(.90,.89,.86); gl_Position=vp*vec4(wp,1); }";
    }
}

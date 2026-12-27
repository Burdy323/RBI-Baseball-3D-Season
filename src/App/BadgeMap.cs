using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// Brings the clubs' marks (Badges, or the owner's pictures in the folder "logos" beside the program) into the modern view: on caps and helmets, into the score display and on the flags over the scoreboard.
    /// One picture holds the four that a game needs: for each club, visitors first, the mark of the cap and the mark for everything else. They are drawn for the colour they lie on, the club's cap colour.
    /// </summary>
    static class Emblems
    {
        const int Cell = 512, Room = 32;                 // each mark has a clear border, so that the small copies of the texture do not mix neighbours
        sealed class Job { public string[] Code; public int[] Ground; public string Folder; public int[] Pix; public readonly float[] W = new float[4], H = new float[4]; }
        static int tex; static Job shown, wanted; static GameState of; static Thread aside; static Gl.Shader sh; static Gl.Mesh quad;
        struct Spot { public float X, Y, S, A; public int T; } static readonly List<Spot> spots = new List<Spot>();

        // ------------------------------------------------------------------ which marks

        static readonly string[] Two = { "CA", "CAL", "BO", "BOS", "DT", "DET", "MN", "MIN", "HO", "HOU", "NY", "NYN", "SL", "SLN", "SF", "SFN", "AM", "AL", "NA", "NL" };       // the untouched cartridge's own teams
        static string Code(CartGame game, GameState g, int t) { if (game != null) return game.Set.Lg.Teams[game.Set.Team[t]].Code; int i = Array.IndexOf(Two, g.Club[t]); return i >= 0 && i % 2 == 0 ? Two[i + 1] : ""; }

        /// <summary>Before every picture: the marks of the two clubs in this game. They are drawn aside and appear when they are ready, a moment after the game began.</summary>
        public static void Ready(App app, CartGame game, GameState g, Render r)
        {
            string a = Code(game, g, 0), b = Code(game, g, 1); of = g; if (wanted == null || a != wanted.Code[0] || b != wanted.Code[1] || g.Rgb1[0] != wanted.Ground[0] || g.Rgb1[1] != wanted.Ground[1])
            {
                Job j = new Job(); j.Code = new string[] { a, b }; j.Ground = new int[] { g.Rgb1[0], g.Rgb1[1] }; j.Folder = Folder(app.Root); wanted = j; if (shown != null && (shown.Code[0] != a || shown.Code[1] != b)) shown = null; aside = new Thread(delegate() { Paint(j); }); aside.IsBackground = true; aside.Priority = ThreadPriority.BelowNormal; aside.Start(); if (app.In.Scripted) aside.Join();
            }
            if (shown != wanted && Volatile.Read(ref wanted.Pix) != null) { shown = wanted; if (tex == 0) tex = Gl.Texture(Cell * 2, Cell * 2, shown.Pix, true, false, true); else Gl.Refill(tex, Cell * 2, Cell * 2, shown.Pix); shown.Pix = null; wanted = shown; }
            r.Tex[7] = tex;
        }
        static string Folder(string root)
        {
#if TEST
            string own = Environment.GetEnvironmentVariable("RBI_LOGOS"); if (own != null) return own;
#endif
            return Path.Combine(root, "logos");
        }
        static void Paint(Job j)
        {
            int[] all = new int[Cell * Cell * 4], one = new int[(Cell - 2 * Room) * (Cell - 2 * Room)]; const int s = Cell - 2 * Room; for (int i = 0; i < 4; i++)
            {
                int t = i / 2; string code = j.Code[t]; if (code == "") continue; try
                {
                    string file = Badges.Find(j.Folder, code, i % 2 == 0), other = Badges.Find(j.Folder, code, i % 2 != 0); Bitmap b = file == null ? null : Badges.FromFile(file, j.Ground[t], s, out j.W[i], out j.H[i]); if (b == null && other != file) b = Badges.FromFile(other, j.Ground[t], s, out j.W[i], out j.H[i]); if (b == null) b = Badges.Draw(code, j.Ground[t], s, out j.W[i], out j.H[i]); using (b) Badges.Copy(b, one, false);
                    for (int y = 0; y < s; y++) Array.Copy(one, y * s, all, (i / 2 * Cell + Room + y) * Cell * 2 + i % 2 * Cell + Room, s);
                }
                catch (Exception) { j.W[i] = j.H[i] = 0; }       // no mark is better than no game
            }
            Volatile.Write(ref j.Pix, all);
        }
        /// <summary>Is there a mark for this side (0 visitors, 1 home) of this game?</summary>
        public static bool On(GameState g, int t) { return g == of && shown != null && shown.W[t * 2 + 1] > 0; }

        // ------------------------------------------------------------------ caps and helmets

        /// <summary>The figures that were added to a picture last (from number 'from' on) belong to this club: tells the player material which mark is on the cap, and how large. team: palette of the figure, 0 the side at bat, 1 the other.</summary>
        public static void Wear(Shot s, int from, GameState g, int team, int cap, int shirt)
        {
            int t = team == 0 ? g.Half : 1 - g.Half; if ((cap != g.Rgb1[t] || shirt != g.Rgb2[t]) && cap == g.Rgb1[1 - t] && shirt == g.Rgb2[1 - t]) t = 1 - t; Wear(s, from, g, t);       // at a change of sides the colours say who is who
        }
        public static void Wear(Shot s, int from, GameState g, int club)
        {
            if (g != of || shown == null || shown.W[club * 2] <= 0) return; float size = Math.Min(High / shown.H[club * 2], Wide / shown.W[club * 2]); for (int i = from; i < s.Actors.Count; i++) s.Actors[i].Face[2] = -(2 * club + Math.Min(1.9f, size));
        }
        const float High = .50f, Wide = .68f;            // feet of the modelling pose: the front of the cap is about a foot high

        /// <summary>mark: colour (linear) and cover of place i in the picture, 0 cap and 1 other of the visitors, 2 and 3 of the home club; q runs 0..1 to the right and up. emblem: thread on the cap: lies a little higher than the cloth, takes no shine, and its fine ridges are gone where they would only shimmer. On the helmet (26) it is a flat, smooth picture, a little lighter because the front of the batter's helmet mostly lies in the shade.</summary>
        public const string Glsl = @"vec3 tame(vec3 c); float st(float d);
vec4 mark(int i,vec2 q){ vec4 c=texture(faceT,(vec2(float(i&1),float(i>>1))+.0625+vec2(q.x,1.-q.y)*.875)*.5); vec2 e=step(abs(q-.5),vec2(.54)); return vec4(lin(c.rgb/max(c.a,.004)),c.a*e.x*e.y); }
void emblem(int m,float a,float y,inout Surf s){ if(face.z>-.001||m!=25&&m!=26&&m!=38) return; int i=int(-face.z*.5); float z=-face.z-2.*float(i); vec2 q; float open=1.;
 if(m==25){ float d=y-5.69; q=vec2(-a*1.095*pow(max(1.-pow(max(y-5.28,0.)/.97,2.25),0.),.4444),d*(1.07+.30*d)); }
 else { float r=m==26?1.16:1.13,p=acos(clamp((y-5.10)/r,-1.,1.)),b=m==26?a:a-3.14159265*sign(a); q=vec2(-b*sin(p),(m==26?.94:.91)-p)*r; if(m==38){ float x=sin(a)*r*sin(p); open=(1.-st(.093-abs(x)))*(1.-st(.21-length(vec2(x,(y-5.07)*1.25)))); } }
 vec4 c=mark(i*2,q/z+.5); float w=max(length(dFdx(q)),length(dFdy(q))),t=(q.x*.45+q.y)/.0135,f=fwidth(t),hat=m==26?1.:0.,r0=cos(t*6.2831853)*(1.-smoothstep(.2,.55,f))*(1.-hat),k=1.-smoothstep(.004,.012,w); c.a*=open; vec2 at=(vec2(0.,float(i))+.0625+vec2(q.x/z+.5,.5-q.y/z)*.875)*.5; float soft=textureLod(faceT,at,5.).a,h=(.010*smoothstep(.1,.9,textureLod(faceT,at,3.).a)*open+.0010*r0*c.a)*k*(1.-hat); vec3 n=bump(s.n,s.p,h,1.);
 if(max(abs(q.x),abs(q.y))>z*.5) return; s.c=mix(s.c*(1.-.22*k*open*smoothstep(0.,.5,soft)*(1.-c.a)),tame(c.rgb)*(1.03+.13*hat+.05*r0),c.a);
 if(k>0.&&soft>.01&&dot(n,n)>.5) s.n=n; if(c.a>.5){ s.rough=.95; s.spec=.008; s.sheen=.22; s.wrap=.3; } }
";

        // ------------------------------------------------------------------ score display

        /// <summary>The mark of a side in the score display: middle and height in pixels (a wide one gets a little more room to the sides). It is drawn when the display is finished (Show).</summary>
        public static void Put(GameState g, int t, float x, float y, float size, float alpha) { if (!On(g, t) || alpha <= 0) return; Spot s = new Spot(); s.X = x; s.Y = y; s.S = Math.Min(size / shown.H[t * 2 + 1], size * 1.06f / shown.W[t * 2 + 1]); s.A = Math.Min(1, alpha); s.T = t; spots.Add(s); }
        public static void Show(int w, int h)
        {
            if (spots.Count == 0) return; if (sh == null) { quad = new Gl.Mesh(2); quad.Upload(new float[] { 0, 0, 1, 0, 1, 1, 0, 0, 1, 1, 0, 1 }, 12, false); sh = new Gl.Shader("badges", "in vec2 p; out vec2 q; uniform vec4 at; uniform vec2 win; void main(){ q=p; vec2 u=(at.xy+p*at.zw)/win*2.-1.; gl_Position=vec4(u.x,-u.y,0,1); }", "in vec2 q; out vec4 o; uniform sampler2D pic; uniform float row,alpha; void main(){ o=texture(pic,(vec2(1.,row)+.0625+q*.875)*.5,-.4)*alpha; }", "p"); }
            Gl.glDisable(Gl.DEPTH_TEST); Gl.glDisable(Gl.CULL_FACE); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.ONE, Gl.ONE_MINUS_SRC_ALPHA); Gl.UseTex(0, tex); sh.Use().Set("pic", 0).Set("win", (float)w, (float)h); foreach (Spot s in spots) { sh.Set("at", s.X - s.S / 2, s.Y - s.S / 2, s.S, s.S).Set("row", (float)s.T).Set("alpha", s.A); quad.Draw(); } Gl.glBlendFunc(Gl.SRC_ALPHA, Gl.ONE_MINUS_SRC_ALPHA); Gl.glDisable(Gl.BLEND); spots.Clear();
        }

        // ------------------------------------------------------------------ flags

        /// <summary>The cloth of one flag in the wind. t: 0 visitors, 1 home: the club's cap colour with its mark, a band of the shirt's colour at the pole; -1: the stars and stripes. at: upper corner at the pole; way: where it blows to; tip: a pennant that grows narrow, otherwise four corners. The material turns the mark round on the back, so that nobody sees it mirrored.</summary>
        public static void Fly(Shape s, GameState g, int t, Vec at, Vec way, double w, double h, double time, double phase, bool tip)
        {
            int n = 16, m = 5, c = 0xF4F2EC, d = 0xF4F2EC; bool on = t >= 0 && On(g, t); double narrow = tip ? .62 : 0, band = t < 0 ? 0 : .075, size = 1, mid = 0; if (t >= 0) { c = g.Rgb1[t]; d = g.Rgb2[t]; if ((c | d) == 0) { c = t == 1 ? 0x26477F : 0xC8433B; d = 0xF4F2EC; } }
            if (on) { double a = shown.W[t * 2 + 1], b = shown.H[t * 2 + 1], x0 = w * (band + .035); if (tip) { size = h * (1 - narrow * x0 / w) / (1.12 * b + narrow * h * a / w); mid = x0 + size * a / 2; } else { size = Math.Min(h * .86 / b, (w - x0) * .92 / a); mid = (x0 + w * .97) / 2; } }
            Vec side = new Vec(-way.Z, 0, way.X); Vec[] p = new Vec[(n + 1) * (m + 1)]; double[] X = new double[p.Length], Y = new double[p.Length], U = new double[n + 1]; for (int i = 0; i <= n; i++)
            {
                double u = U[i] = band <= 0 ? i / (double)n : i == 0 ? 0 : band + (1 - band) * (i - 1) / (n - 1); for (int j = 0; j <= m; j++)
                {
                    double v = .5 + (j / (double)m - .5) * (1 - narrow * u), q = time * 5 + phase; int k = i * (m + 1) + j; X[k] = u * w; Y[k] = (.5 - v) * h;
                    p[k] = at + way * (u * w * .97) + new Vec(0, 1, 0) * (-v * h - u * u * h * .14 + Math.Sin(q - u * 7) * h * .04 * u) + side * (Math.Sin(q - u * 8 + v * .5) * w * .075 * u);
                }
            }
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++)
                {
                    int a = i * (m + 1) + j; Vec o = Vec.Cross(p[a + m + 1] - p[a], p[a + 1] - p[a]).Unit; if (Vec.Dot(o, at) > 0) o = -o; int[] q = { a, a + m + 1, a + m + 2, a, a + m + 2, a + 1 };
                    if (t < 0) { s.Ink(0xFFFFFF, 78); foreach (int k in q) s.Vertex(p[k], o, U[k / (m + 1)], k % (m + 1) / (double)m); } else { s.Ink(i == 0 ? d : c, on && i > 0 ? 110 + t : 53); foreach (int k in q) s.Vertex(p[k], o, (X[k] - mid) / size + .5, Y[k] / size + .5); }
                }
        }
        /// <summary>Material 110 and 111, a line of the park materials.</summary>
        public const string FlagGlsl = " else if(m==110||m==111){ s.wrap=.6; s.sheen=.3; vec2 q=s.uv,x=dFdx(q),y=dFdy(q); if(x.x*y.y-x.y*y.x<0.) q.x=1.-q.x; vec4 k=mark(m==110?1:3,q); s.c=mix(s.c,k.rgb,k.a); }\n";
    }

    abstract partial class ParkModel
    {
        double flagTop;                                  // the tips of the poles, 0: none; the camera between the innings leaves room for them
        /// <summary>A park that has not put up flags for the two clubs itself gets them on top of whatever carries its first scoreboard: visitors left, home club right. Not under a roof that hangs too low, and not where something else stands.</summary>
        void ClubFlags()
        {
            foreach (Banner b in banners) if (b.Kind == Flag.Home || b.Kind == Flag.Away) return; double half = BoardWide / 2, low = BoardMid.Y + half * Shape0, far = boarded ? .5 : 12; Vec[] main = null; foreach (Vec[] b in boards) if ((b[0] - BoardMid).Length < far) { main = b; far = (b[0] - BoardMid).Length; } if (main != null) { low = main[0].Y + main[2].Y; half = main[2].X; } else if (!boarded) { low = BoardMid.Y; far = -1; }        // a park with its own kind of board has only said where its middle is: look for the edge from there
            Vec x = RightOf(BoardFace), foot = BoardMid - BoardFace * 2.4; double wide = Math.Max(9, Math.Min(17, half * .36)); for (int n = 0; n < 8; n++)
            {
                // the ordinary places first, then nearer to the middle or the ends; in the second round another flag behind them is no longer in the way
                double r = half * (n % 4 == 0 ? .62 : n % 4 == 1 ? .85 : n % 4 == 2 ? .42 : .97), high = wide * .56 * 1.14 + 3; double[] a = { -r - wide * .3, r - wide * .5 }, top = new double[2], over = new double[2]; if (2 * r < wide * 1.2 + 2) continue; Vec[] at = new Vec[2]; bool free = true;
                for (int t = 0; t < 2; t++) { top[t] = OverBoard(x, a[t], low); over[t] = Math.Max(OverBoard(x, a[t] + wide * .5, low), OverBoard(x, a[t] + wide, low)); if (top[t] > low + 34 || far < 0 && top[t] < low + 1) free = false; } if (Math.Abs(top[0] - top[1]) > 4) free = false; if (!free) continue;
                double y = Math.Max(top[0], top[1]); high += Math.Max(0, Math.Max(over[0], over[1]) - y); for (int t = 0; t < 2; t++) { Vec p = foot + x * a[t]; p.Y = (float)y - .3f; at[t] = p; if (RoofAt(p + Up * high) < y + high + 1.5 || Taken(p + new Vec(wide / 2, 1.5 + Math.Max(0, over[t] - y), 0), wide / 2 + 1, high - Math.Max(0, over[t] - y)) || n < 4 && Crossed(p, wide, high)) free = false; } if (!free) continue;
                for (int t = 0; t < 2; t++) Fly(at[t] - Up * (y - top[t]), high + y - top[t], wide, t == 0 ? Flag.Away : Flag.Home); flagTop = y + high; return;
            }
            Note("no free place on the board for the two clubs' flags");
        }
        /// <summary>Would a flag here and another one that flies already lie over each other, seen from home plate?</summary>
        bool Crossed(Vec p, double wide, double high) { foreach (Banner b in banners) { double k = (p.Z + 60) / Math.Max(1, b.At.Z + 60), x0 = b.At.X * k, y = (b.At.Y - 20) * k + 20; if (x0 < p.X + wide + 1 && x0 + b.W * k > p.X - 1 && y > p.Y && y - b.H * k * 1.2 < p.Y + high) return true; } return false; }
        /// <summary>Upper edge of what carries the board, a feet beside its middle: from the board upwards through everything that follows without a greater gap.</summary>
        double OverBoard(Vec x, double a, double low)
        {
            List<Vec> run = new List<Vec>(); foreach (Shape s in new Shape[] { Still, rear }) for (int i = 0; i + 35 < s.N; i += 36)
                {
                    double y0 = 1e9, y1 = -1e9; bool near = true; for (int k = 0; k < 3 && near; k++) { Vec p = new Vec(s.V[i + k * 12], 0, s.V[i + k * 12 + 2]) - new Vec(BoardMid.X, 0, BoardMid.Z); double back = -Vec.Dot(p, BoardFace); near = back > -4 && back < 9; } if (!near) continue;
                    for (int k = 0; k < 3; k++) { int u = i + k * 12, v = i + (k + 1) % 3 * 12; double b = (s.V[u] - BoardMid.X) * x.X + (s.V[u + 2] - BoardMid.Z) * x.Z - a, c = (s.V[v] - BoardMid.X) * x.X + (s.V[v + 2] - BoardMid.Z) * x.Z - a; if (b > 0 == c > 0) continue; double y = s.V[u + 1] + (s.V[v + 1] - s.V[u + 1]) * b / (b - c); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                    if (y1 > low) run.Add(new Vec(0, y0, y1));
                }
            run.Sort(delegate(Vec u, Vec v) { return u.Y.CompareTo(v.Y); }); double top = low; foreach (Vec q in run) if (q.Y < top + 5) top = Math.Max(top, q.Z); return top;
        }
        /// <summary>Is any corner of the solid things in this box? low: middle of its floor. Of what rises higher than half the box it keeps farther away: a pole may carry something wide, like the pinwheels in Chicago.</summary>
        bool Taken(Vec low, double r, double high) { foreach (Shape s in new Shape[] { Still, rear, Thin }) for (int i = 0; i < s.N; i += 12) if (s.V[i + 1] > low.Y && s.V[i + 1] < low.Y + high && Math.Abs(s.V[i] - low.X) < (s.V[i + 1] > low.Y + high * .5 ? r + 4 : r) && Math.Abs(s.V[i + 2] - low.Z) < 5) return true; return false; }
        /// <summary>How far over the middle of the picture (in parts of half its height) the board stands between the innings, seen from distance d: lower when the flags would otherwise be cut off.</summary>
        double BoardUp(double d, double tan) { return flagTop <= 0 ? .40 : Math.Max(.10, Math.Min(.40, .955 - (flagTop - BoardMid.Y) / (d * tan))); }
    }
}

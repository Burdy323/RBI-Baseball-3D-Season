using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace RbiSeason.App
{
    /// <summary>
    /// The stadium of the modern view, in feet, built on the cartridge's own measures: bags, foul lines, wall line, poles, the height a ball needs to clear the wall and the slope on which it
    /// lands in the stands (1 of height per 2 field pixels of depth) are the console's, so balls and players meet the scenery where the game says so.
    /// Materials: 40 ground, 41 outside, 42 bag, 43 plate, 44 concrete, 45 wall pad, 46 pad with number, 47 painted metal, 48 seats, 51 leaves, 52 lamps, 53 flag, 54 screen, 55 dark cladding, 57 light band, 60 shirt, 61 cap (or tree), 62 skin, 63 trousers, 70 sky.
    /// </summary>
    class Ballpark
    {
        /// <summary>The running game is played in Fenway Park (FenwayPark.cs): then the measures below, asked by crowd, dust and players, are Fenway's, and Add draws that park. Set by Modern before every frame and picture.</summary>
        public static bool Fen; Ballpark other;
        /// <summary>The running game is played under the lights. Set by Modern before every frame and picture.</summary>
        public static bool AtNight;
        /// <summary>The model of the park in which the running game is played, made with the kit (ParkModel.cs); null: the cartridge's own park or Fenway. Set by Modern before every frame and picture.</summary>
        public static ParkModel Now;

        // ------------------------------------------------------------------ measures
        const double B = 63.64; const float Up = .6682f;          // Up: feet of height per field pixel
        /// <summary>Home, first, second, third: middle of the plate's tip and of the bags.</summary>
        public static readonly Vec[] Bags = { new Vec(0, 0, 0), new Vec(B, 0, B), new Vec(0, 0, 2 * B), new Vec(-B, 0, B) };
        public const float BoardW = 84, BoardH = 40; public static readonly Vec SunAt = new Vec(-.45, .80, -.40); public static readonly Vec BoardAt = new Vec(0, 42.5, 361.4), BoardLook = new Vec(0, 0, -1);
        // Outfield wall, right half, from beyond the pole to centre: x, z, height that clears it, row of the upper rail (field pixels).
        static readonly double[] Wx = { 260, 201.8, 174.3, 168.8, 155.9, 146.8, 128.4, 119.2, 105.5, 100.9, 68.8, 64.2, 32.1, 27.5, 0 }, Wz = { 160.8, 160.8, 160.8, 150.1, 187.6, 205.4, 241.2, 253.1, 270.9, 276.9, 308.1, 312.6, 328.3, 330.5, 330.5 };
        static readonly double[] Wh = { 30, 30, 30, 28.8, 26, 24, 20, 20, 20, 20, 20, 20, 20, 20, 20 }, Wr = { 404, 412, 424, 426.4, 432, 436, 444, 448, 448, 448, 448, 448, 448, 448, 448 };
        static double Along(double[] f, double x) { x = Math.Abs(x); for (int i = 1; i < Wx.Length; i++) if (x >= Wx[i]) return x > Wx[0] ? f[0] : f[i] + (f[i - 1] - f[i]) * (x - Wx[i]) / (Wx[i - 1] - Wx[i]); return f[f.Length - 1]; }
        public static double WallZ(double x) { return Now != null ? Now.BackAt(x) : Fen ? FenwayPark.BackAt(x) : Along(Wz, x); }
        public static double WallH(double x) { return Now != null ? Now.HighAt(x) : Fen ? FenwayPark.HighAt(x) : Along(Wh, x) * Up; }
        internal static double BackZ(double x) { double y0 = WallZ(x) / Sight.FeetZ + 96; return ((Along(Wr, x) - Along(Wh, x) + y0 / 2) / 1.5 - 96) * Sight.FeetZ; }
        const double Rise = .5 * .6682 / 1.11649;                 // slope of the outfield stands: the cartridge's floor for balls
        internal const double SideX = 45.9, SideZ = -89.3; internal static readonly Vec SideDir = new Vec(122.9, 0, 239.3).Unit, SideOut = new Vec(239.3, 0, -122.9).Unit; const double SideWall = 2.67;       // right-hand foul wall: start, direction, away from the field
        const double PoleX = 164.5, PoleZ = 160.8;

        public const string Glsl = ParkGlsl.Text + FenwayGlsl.Text + KitGlsl.Text;

        protected sealed class Block { public Vec Lo = new Vec(1e9, 1e9, 1e9), Hi = new Vec(-1e9, -1e9, -1e9); public readonly List<float> At = new List<float>(); public readonly List<int> Who = new List<int>(); public readonly List<Vec> Row = new List<Vec>(); public Model Near, Far, Things; public int Holders; public bool Tree; }
        protected readonly Render r; readonly Model ground, bases, walls, poles, stands, outside, sky, board, screen, flags; protected readonly Dictionary<int, Block> crowd = new Dictionary<int, Block>(); protected readonly Random rnd = new Random(11); readonly int map, digits; protected readonly ParkBoard sign = new ParkBoard();
        readonly Shape near, far, things; protected readonly Shape tree; int[] fans = { -1, -1, -1, -1 }; readonly Shape cloth = new Shape();

        public Ballpark(Render render)
        {
            bool was = Fen; Fen = false; r = render; map = MakeMap(); digits = MakeDigits(); ground = Ground(); bases = Bases(); walls = Walls(); poles = Poles(); stands = Stands(); outside = Outside(); sky = Sky(); Shape b = new Shape(), s = new Shape(); Board(b, s); board = b.Done(); screen = s.Done(); flags = new Model(cloth); near = Crowd.Fan(false); far = Crowd.Fan(true); things = Crowd.Things(); tree = Tree(); foreach (Block q in crowd.Values) if (q.Tree) q.Near = q.Far = tree.Done().At(q.At.ToArray()); Fen = was;
        }
        /// <summary>For another park with the same people: nothing is built here but the spectators' meshes.</summary>
        protected Ballpark(Render render, bool people) { r = render; near = Crowd.Fan(false); far = Crowd.Fan(true); things = Crowd.Things(); tree = Tree(); }

        /// <summary>Puts the whole ballpark into a picture, only ground and bags into the small base windows. g: what the scoreboard says and how loud the crowd is.</summary>
        public virtual void Add(Shot s, GameState g)
        {
            if (Now != null) { Now.Add(s, g); return; } r.Park = null; if (Fen) { if (other == null) other = new FenwayPark(r); other.Add(s, g); return; }
            r.Tex[4] = map; r.Tex[5] = digits; Lens l = s.Lens; Still(s, ground, false); Still(s, bases, true); if (l.Parallel || l.Reach < 50) return;
            sign.Update(g); r.Tex[6] = sign.Tex; Colours(g); Crowd.Mood(s, g); bool fromAbove = l.Look.Unit.Y < -.3f; Still(s, walls, true); Still(s, poles, false); Still(s, stands, true); Still(s, outside, false); Still(s, board, true); Still(s, screen, false); if (!fromAbove) Still(s, sky, false); Wave(g); Still(s, flags, true);
            foreach (Block b in crowd.Values) if (Seen(l.Clip, b.Lo, b.Hi)) { Vec c = (b.Lo + b.Hi) * .5; bool close = fromAbove || (c - l.Eye).Length < 190; Item i = new Item(b.Tree || close ? b.Near : b.Far); i.Shadow = fromAbove; i.Cast = b.Far; s.Items.Add(i); if (g.Party > 0 && b.Holders > 0) { i = new Item(b.Things); i.Shadow = fromAbove; s.Items.Add(i); } }
        }
        protected static void Still(Shot s, Model m, bool shadow) { Item i = new Item(m); i.Shadow = shadow; s.Items.Add(i); }
        /// <summary>Is any of a box inside the picture? Errs on the side of yes.</summary>
        protected static bool Seen(float[] m, Vec lo, Vec hi)
        {
            int all = 63; for (int i = 0; i < 8; i++)
            {
                double x = (i & 1) == 0 ? lo.X : hi.X, y = (i & 2) == 0 ? lo.Y : hi.Y, z = (i & 4) == 0 ? lo.Z : hi.Z, a = m[0] * x + m[1] * y + m[2] * z + m[3], b = m[4] * x + m[5] * y + m[6] * z + m[7], c = m[8] * x + m[9] * y + m[10] * z + m[11], w = m[12] * x + m[13] * y + m[14] * z + m[15];
                all &= (a < -w ? 1 : 0) | (a > w ? 2 : 0) | (b < -w ? 4 : 0) | (b > w ? 8 : 0) | (c < -w ? 16 : 0) | (c > w ? 32 : 0);
            } return all == 0;
        }

        // ------------------------------------------------------------------ ground

        /// <summary>Everything between the walls, cut into strips from the foul wall or backstop to the outfield wall.</summary>
        static Model Ground()
        {
            Shape g = new Shape(); g.Ink(0xFFFFFF, 40); List<double> x = new List<double>(); for (int i = 3; i < Wx.Length; i++) x.Add(Wx[i]); x.Insert(0, 169.1); foreach (double q in new double[] { SideX, 85 }) { int k = 0; while (x[k] > q) k++; x.Insert(k, q); }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i + 1 < x.Count; i++) { Vec a = new Vec(s * x[i], 0, Near(x[i])), b = new Vec(s * x[i + 1], 0, Near(x[i + 1])), c = new Vec(s * x[i + 1], 0, WallZ(x[i + 1]) + .3), d = new Vec(s * x[i], 0, Math.Max(a.Z, WallZ(x[i]) + .3)); const int N = 6; for (int k = 0; k < N; k++) g.Quad(Vec.Mix(a, d, k / (double)N), Vec.Mix(b, c, k / (double)N), Vec.Mix(b, c, (k + 1) / (double)N), Vec.Mix(a, d, (k + 1) / (double)N), new Vec(0, 1, 0)); } return g.Done();
        }
        /// <summary>Is the ground of this park dirt here? The same plan as in pkGround: infield, home plate, mound, deck circles and warning track.</summary>
        public static bool Dirt(Vec p)
        {
            if (Now != null) return Now.DirtAt(p);
            double x = Math.Abs(p.X), z = p.Z, u = (x + z) * .70711, v = (z - x) * .70711; if (Dist(x, z, 0, -.4) < 12.9 || Dist(x, z, 0, 63) < 9.5 || Dist(x, z, 43.6, -42.4) < 3.3) return true;
            if (Dist(x, z, 0, 60.5) < 94 && v > -3.6 && !(v > 3 && u < 87 && Dist(x, z, B, B) > 13 && Dist(x, z, 0, 2 * B) > 13)) return true;
            if (Fen) return FenwayPark.Track(p); for (int i = 3; i < Wx.Length; i++) { bool wall = i + 1 < Wx.Length; if (Off(x, z, Wx[i], Wz[i], wall ? Wx[i + 1] : 0, wall ? Wz[i + 1] : Wz[i]) < 13) return true; }
            return Off(x, z, Wx[3], Wz[3], SideX, SideZ) < 8.5 || Off(x, z, SideX, SideZ, 0, SideZ) < 8.5;
        }
        internal static double Dist(double x, double z, double a, double b) { return Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b)); }
        internal static double Off(double x, double z, double ax, double az, double bx, double bz) { double dx = bx - ax, dz = bz - az, l = dx * dx + dz * dz, k = l < 1e-9 ? 0 : Math.Max(0, Math.Min(1, ((x - ax) * dx + (z - az) * dz) / l)); return Dist(x, z, ax + dx * k, az + dz * k); }
        static double Near(double x) { return x <= SideX ? SideZ - .3 : SideZ - .3 + (x - SideX) * SideDir.Z / SideDir.X; }

        /// <summary>Plan of the ground, one pixel per foot, 512 x 512 from (-256, -128): red distance to the nearest wall (48 ft = 255), green worn grass, blue footprints in the dirt, alpha outfield (255) or foul wall (0).</summary>
        static int MakeMap()
        {
            const int N = 512; int[] t = new int[N * N]; double[] px = new double[Wx.Length + 1], pz = new double[Wx.Length + 1]; int n = 0; for (int i = Wx.Length - 1; i >= 3; i--) { px[n] = Wx[i]; pz[n++] = Wz[i]; } int outer = n - 1; px[n] = SideX; pz[n++] = SideZ; px[n] = 0; pz[n++] = SideZ;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    double wx = Math.Abs(x + .5 - 256), wz = y + .5 - 128, best = 1e9; bool of = false; for (int i = 0; i + 1 < n; i++) { double dx = px[i + 1] - px[i], dz = pz[i + 1] - pz[i], k = Math.Max(0, Math.Min(1, ((wx - px[i]) * dx + (wz - pz[i]) * dz) / (dx * dx + dz * dz))), ex = wx - px[i] - dx * k, ez = wz - pz[i] - dz * k, e = Math.Sqrt(ex * ex + ez * ez); if (e < best) { best = e; of = i < outer; } }
                    double worn = Spot(wx, wz, 0, 292, 15, 11) * .7 + Spot(wx, wz, 101, 214, 14, 11) * .7 + Spot(wx, wz, 0, 52, 7, 5) * .8 + Spot(wx, wz, 74, -8, 9, 16) * .8 + Spot(wx, wz, 30, 165, 13, 6) * .35 + Spot(wx, wz, 90, 118, 12, 7) * .35 + Spot(wx, wz, 0, 15, 9, 4) * .5;
                    double feet = Spot(wx, wz, B, B, 9, 9) + Spot(wx, wz, 0, 2 * B, 9, 9) + Spot(wx, wz, 3.6, -.5, 5, 7) + Spot(wx, wz, 0, -9, 5, 6) + Spot(wx, wz, 0, 61, 5, 6) + Spot(wx, wz, 38, 128, 12, 9) * .8 + Spot(wx, wz, 76, 88, 10, 10) * .8;
                    t[y * N + x] = (of ? 255 : 0) << 24 | By(best / 48) << 16 | By(worn) << 8 | By(feet);
                }
            return Gl.Texture(N, N, t, true, false, true);
        }
        internal static double Spot(double x, double z, double cx, double cz, double rx, double rz) { double d = (x - cx) * (x - cx) / (rx * rx) + (z - cz) * (z - cz) / (rz * rz); return Math.Exp(-d * 1.4); }
        internal static int By(double v) { return (int)(Math.Max(0, Math.Min(1, v)) * 255 + .5); }

        protected static Model Bases()
        {
            Shape g = new Shape(); g.Ink(0xF6F3EA, 42); const int N = 12; const double half = .98, high = .30; for (int b = 1; b < 4; b++) for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) for (int k = 0; k < 6; k++)
                        {
                            double u = Knee((i + (k == 1 || k == 2 || k == 4 ? 1 : 0)) * 2.0 / N - 1), v = Knee((j + (k == 2 || k == 4 || k == 5 ? 1 : 0)) * 2.0 / N - 1); double e = .02, hx = (Pillow(u + e, v) - Pillow(u - e, v)) / (2 * e) * high / half, hz = (Pillow(u, v + e) - Pillow(u, v - e)) / (2 * e) * high / half;
                            double most = Math.Max(Math.Abs(u), Math.Abs(v)), turn = most < 1e-6 ? 1 : most / Math.Pow(Math.Pow(Math.Abs(u), 7) + Math.Pow(Math.Abs(v), 7), 1 / 7.0), x = u * half * turn, z = v * half * turn, c = .70711; Vec nn = new Vec(-hx, 1, -hz).Unit; g.Vertex(Bags[b] + new Vec((x - z) * c, Pillow(u, v) * high, (x + z) * c), new Vec((nn.X - nn.Z) * c, nn.Y, (nn.X + nn.Z) * c), u, v);
                        }
            g.Ink(0xF4F2EC, 43); Vec[] p = { new Vec(0, 0, 0), new Vec(1.06, 0, 1.04), new Vec(1.06, 0, 2.12), new Vec(-1.06, 0, 2.12), new Vec(-1.06, 0, 1.04) }, m = new Vec[5]; Vec mid = new Vec(0, .05, 1.2); for (int i = 0; i < 5; i++) m[i] = Vec.Mix(p[i], mid, .07) + new Vec(0, .046, 0);
            for (int i = 0; i < 5; i++) { int j = (i + 1) % 5; g.Ink(0xF4F2EC, 43); g.Tri(mid, m[i], m[j], new Vec(0, 1, 0)); g.Ink(0x3A3634, 43); Vec o = ((p[i] + p[j]) * .5 - new Vec(0, 0, 1.2)).Unit, nn = (o + new Vec(0, .8, 0)).Unit; g.Tri(p[i], p[j], m[j], nn); g.Tri(p[i], m[j], m[i], nn); }
            g.Ink(0xF1EEE6, 43); g.Box(new Vec(-1.45, 0, 65.15), new Vec(1.45, .09, 65.85)); return g.Done();
        }
        static double Knee(double t) { return Math.Sign(t) * Math.Pow(Math.Abs(t), .55); }       // more steps near the edge
        static double Pillow(double u, double v) { u = Math.Min(1, Math.Abs(u)); v = Math.Min(1, Math.Abs(v)); return Math.Pow(1 - Math.Pow(Math.Max(u, v), 9), .5) * (.93 + .07 * (1 - u * u) * (1 - v * v)); }

        // ------------------------------------------------------------------ walls

        const int Pad = 0x1C4585, Seat = 0x2D5FA6, Rail = 0x2E7D4A; protected const int Yellow = 0xF2C21A, Concrete = 0xC9C6BE, Dark = 0x2A3038;
        protected static Vec Norm(Vec a, Vec b) { Vec d = (b - a).Unit; return new Vec(d.Z, 0, -d.X); }

        /// <summary>Upright strip along a line: uv = feet along it and feet above the ground. h0, h1: height at both ends.</summary>
        protected static void Fence(Shape g, Vec a, Vec b, double low, double h0, double h1, Vec n, double run)
        {
            double l = (b - a).Length; Vec p = new Vec(a.X, low, a.Z), q = new Vec(b.X, low, b.Z), q1 = new Vec(b.X, h1, b.Z), p1 = new Vec(a.X, h0, a.Z); g.Vertex(p, n, run, low); g.Vertex(q, n, run + l, low); g.Vertex(q1, n, run + l, h1); g.Vertex(p, n, run, low); g.Vertex(q1, n, run + l, h1); g.Vertex(p1, n, run, h0);
        }
        protected static void Beam(Shape g, Vec a, Vec b, double w, int seg) { g.Tube(new Vec[] { a, b }, new double[] { w, w }, seg); }

        Model Walls()
        {
            Shape g = new Shape(); List<Vec> line = new List<Vec>(); for (int i = 0; i < Wx.Length; i++) line.Add(new Vec(-Wx[i], WallH(Wx[i]), Wz[i])); for (int i = Wx.Length - 2; i >= 0; i--) line.Add(new Vec(Wx[i], WallH(Wx[i]), Wz[i])); double run = 0;
            for (int i = 0; i + 1 < line.Count; i++)
            {   // pads, a yellow edge on top that says what a home run is, and the coping behind it
                Vec a = line[i], b = line[i + 1], n = Norm(a, b); if (n.Z > 0) n = -n; double l = new Vec(b.X - a.X, 0, b.Z - a.Z).Length; g.Ink(Pad, 45); Fence(g, a, b, 0, a.Y - .55, b.Y - .55, n, run); g.Ink(Yellow, 47); Vec d = new Vec(0, .55, 0), o = n * .16, k = n * -.75; g.Quad(a - d + o, b - d + o, b + o, a + o, n); g.Quad(a + o, b + o, b + k, a + k, new Vec(0, 1, 0)); g.Quad(a - d, b - d, b - d + o, a - d + o, new Vec(0, -1, 0)); g.Ink(Dark, 47); g.Quad(a + k, b + k, b + k - d * 3, a + k - d * 3, -n); run += l;
            }
            for (int s = -1; s <= 1; s += 2)
            {   // foul walls, backstop, poles, dugouts
                Vec a = new Vec(s * SideX, 0, SideZ), dir = new Vec(s * SideDir.X, 0, SideDir.Z), o = new Vec(s * SideOut.X, 0, SideOut.Z); for (int k = 0; k < 8; k++) { Vec p = a + dir * (k * 33.62), q = a + dir * ((k + 1) * 33.62); Low(g, p, q, -o, k * 33.62); }
                Vec c = a + dir * 62 + o * 1.2, e = a + dir * 114 + o * 1.2, back = o * 9.5, h = new Vec(0, 2.95, 0), t = new Vec(0, .5, 0); g.Ink(0x1F4F3A, 55); g.Quad(c + h + t, e + h + t, e + h + t + back, c + h + t + back, new Vec(0, 1, 0)); g.Ink(0xEDEAE0, 47); g.Quad(c + h, e + h, e + h + t, c + h + t, -o); g.Quad(c + h, c + h + back, c + h + t + back, c + h + t, -dir); g.Quad(e + h, e + h + back, e + h + t + back, e + h + t, dir);
                for (int k = 0; k <= 13; k++) { Vec q = c + dir * (k * 4.0) + h + t; g.Ink(0x2B6A4E, 55); g.Quad(q - dir * .14, q + dir * .14, q + dir * .14 + new Vec(0, .16, 0), q - dir * .14 + new Vec(0, .16, 0), -o); g.Quad(q - dir * .14 + new Vec(0, .16, 0), q + dir * .14 + new Vec(0, .16, 0), q + dir * .14 + back + new Vec(0, .16, 0), q - dir * .14 + back + new Vec(0, .16, 0), new Vec(0, 1, 0)); }
                g.Ink(0xE9E5DA, 47); for (int k = 0; k < 2; k++) { Vec q = o * (k == 0 ? .1 : 8.7) + h + t + new Vec(0, .19, 0); g.Quad(c + q, e + q, e + q + o * .7, c + q + o * .7, new Vec(0, 1, 0)); }
                g.Ink(0x1B2026, 55); g.Quad(c - o * 1.1, e - o * 1.1, e - o * 1.1 + h, c - o * 1.1 + h, -o);
            }
            for (int k = 0; k < 3; k++) Low(g, new Vec(-SideX + k * 30.6, 0, SideZ), new Vec(-SideX + (k + 1) * 30.6, 0, SideZ), new Vec(0, 0, 1), k * 30.6);
            // distances on the wall, the classic five
            double[] at = { -150.5, -112, 0, 112, 150.5 }; int[] cell = { 0, 1, 2, 1, 0 }; for (int i = 0; i < 5; i++)
            {
                double x = at[i], e = Math.Abs(x) < 1 ? 1 : 3; Vec p = new Vec(x, 0, WallZ(x)), d = (new Vec(x + e, 0, WallZ(x + e)) - new Vec(x - e, 0, WallZ(x - e))).Unit, n = new Vec(d.Z, 0, -d.X); if (n.Z > 0) n = -n; double wide = 9.1; Vec q = p - d * wide + n * .12 + new Vec(0, 2.7, 0), v = new Vec(0, 8.6, 0); g.Ink(Pad, 46); double u0 = cell[i] / 3.0, u1 = u0 + 1 / 3.0; Vec q1 = q + d * (2 * wide); g.Vertex(q, n, u0, 1); g.Vertex(q1, n, u1, 1); g.Vertex(q1 + v, n, u1, 0); g.Vertex(q, n, u0, 1); g.Vertex(q1 + v, n, u1, 0); g.Vertex(q + v, n, u0, 0);
            }
            return g.Done();
        }
        /// <summary>Foul poles with their fair-side ladder. They throw no shadow: a line that long across left field would only irritate.</summary>
        static Model Poles()
        {
            Shape g = new Shape(); g.Ink(0xF7CB2B, 47); for (int s = -1; s <= 1; s += 2) { Vec f = new Vec(s * PoleX, 0, PoleZ), w = new Vec(-s * .72, 0, .69), u = new Vec(0, 1, 0); Beam(g, f, f + u * 139, .5, 8); Beam(g, f + u * 24 + w * 2.9, f + u * 137 + w * 2.9, .17, 6); for (int k = 0; k <= 20; k++) Beam(g, f + u * (24 + k * 5.65), f + u * (24 + k * 5.65) + w * 2.9, .15, 5); g.Ball(f + u * 139, .75, .75, .75, 5); } return g.Done();
        }
        static void Low(Shape g, Vec p, Vec q, Vec n, double run) { Vec h = new Vec(0, SideWall, 0), b = n * -.7, d = new Vec(0, .3, 0); g.Ink(Pad, 45); Fence(g, p, q, 0, SideWall - .3, SideWall - .3, n, run); g.Ink(0xF1EEE4, 47); g.Quad(p + h - d + n * .08, q + h - d + n * .08, q + h + n * .08, p + h + n * .08, n); g.Quad(p + h + n * .08, q + h + n * .08, q + h + b, p + h + b, new Vec(0, 1, 0)); g.Ink(Concrete, 44); g.Quad(p + h + b, q + h + b, q + b, p + b, -n); }

        // ------------------------------------------------------------------ stands and their people

        /// <summary>One step of a stand: riser, tread and the row of seats on it.</summary>
        static void Step(Shape g, Vec a, Vec b, Vec c, Vec d, double drop, Vec n, double run)
        {
            double l = (b - a).Length; Vec h = new Vec(0, drop, 0); g.Ink(Concrete, 44); g.Quad(a - h, b - h, b, a, n); Fl(g, a, b, c, d, run, l); Vec bk = Vec.Mix(a, d, .62), bk1 = Vec.Mix(b, c, .62), s0 = Vec.Mix(a, d, .34), s1 = Vec.Mix(b, c, .34), u = new Vec(0, 1.15, 0), t = new Vec(0, 2.35, 0); g.Ink(Seat, 48);
            Strip(g, s0 + u, s1 + u, bk1 + u, bk + u, new Vec(0, 1, 0), run, l); Strip(g, bk + u, bk1 + u, bk1 + t - n * .25, bk + t - n * .25, n, run, l);
        }
        protected static void Fl(Shape g, Vec a, Vec b, Vec c, Vec d, double run, double l) { Strip(g, a, b, c, d, new Vec(0, 1, 0), run, l); }
        protected static void Strip(Shape g, Vec a, Vec b, Vec c, Vec d, Vec n, double run, double l) { g.Vertex(a, n, run, 0); g.Vertex(b, n, run + l, 0); g.Vertex(c, n, run + l, 1); g.Vertex(a, n, run, 0); g.Vertex(c, n, run + l, 1); g.Vertex(d, n, run, 1); }

        void Fan(Vec p, Vec look, double size, int block) { Fan(p, look, size, block, look); }
        /// <summary>row: the way down to the field from his row; there he stands when he gets up.</summary>
        protected void Fan(Vec p, Vec look, double size, int block, Vec row)
        {
            Block b; if (!crowd.TryGetValue(block, out b)) crowd[block] = b = new Block(); double yaw = Math.Atan2(look.X, look.Z) * 180 / Math.PI + rnd.NextDouble() * 24 - 12, s = size * (.93 + rnd.NextDouble() * .14); b.Who.Add(rnd.Next(1 << 24));
            b.At.AddRange(new float[] { p.X, p.Y, p.Z, (float)s, 1, 1, 1, (float)rnd.NextDouble(), 1, 1, 1, (float)yaw }); b.Row.Add(row); Grow(b, p, 5); Grow(b, p + new Vec(0, 6, 0), 5);
        }
        protected static void Grow(Block b, Vec p, float m) { b.Lo = new Vec(Math.Min(b.Lo.X, p.X - m), Math.Min(b.Lo.Y, p.Y - m), Math.Min(b.Lo.Z, p.Z - m)); b.Hi = new Vec(Math.Max(b.Hi.X, p.X + m), Math.Max(b.Hi.Y, p.Y + m), Math.Max(b.Hi.Z, p.Z + m)); }

        Model Stands()
        {
            Shape g = new Shape(); const double man = 1.22;
            // Outfield: rows repeat the wall line, each 4.4 ft farther back, on the slope the cartridge gives to a ball that lands there.
            const double pitch = 4.4; List<double> xs = new List<double>(); for (int i = 0; i + 1 < Wx.Length; i++) { int n = Math.Max(1, (int)Math.Ceiling((Wx[i] - Wx[i + 1]) / 9)); for (int k = 0; k < n; k++) xs.Add(-(Wx[i] + (Wx[i + 1] - Wx[i]) * k / n)); } int half = xs.Count; xs.Add(0); for (int i = half - 1; i >= 0; i--) xs.Add(-xs[i]);
            for (int row = 0; row < 30; row++)
            {
                double off = 2 + row * pitch, sink = row == 0 ? 2.1 : .9, run = 0; for (int i = 0; i + 1 < xs.Count; i++)
                {
                    double x0 = xs[i], x1 = xs[i + 1], m = (x0 + x1) / 2, z = WallZ(m) + off; double hole = 19 + 8 * Math.Min(1, off / 27); if (z + pitch * .6 > BackZ(m) || Math.Abs(m) < hole && Math.Abs(m) < hole - 4) continue; if (x1 <= 0) x1 = Math.Min(x1, -hole); else x0 = Math.Max(x0, hole); if (x1 - x0 < .5) continue; double y0 = WallH(x0) - sink + row * pitch * Rise, y1 = WallH(x1) - sink + row * pitch * Rise;
                    Vec a = new Vec(x0, y0, WallZ(x0) + off), b = new Vec(x1, y1, WallZ(x1) + off), d = new Vec(0, 0, pitch); Vec n = Norm(a, b); n = new Vec(n.X, 0, n.Z).Unit; if (n.Z > 0) n = -n; Step(g, a, b, b + d, a + d, row == 0 ? .2 : row == 1 ? pitch * Rise + 1.2 : pitch * Rise, n, run);
                    double l = new Vec(x1 - x0, 0, b.Z - a.Z).Length, dense = Math.Min(1, (x1 - x0) / l * pitch / 3.0); for (double t = Seat1(run); t < l; t += 2.45) { double u = (run + t) % 34; if (u < 3.2 || rnd.NextDouble() > .93 * dense) continue; Vec p = Vec.Mix(a, b, t / l) + new Vec(0, 0, pitch * .45); Fan(p, new Vec(0, 0, 70) - p, man, 100 + (int)Math.Floor((p.X + 270) / 45), new Vec(0, 0, -1)); } run += l;
                }
            }
            for (int i = 0; i + 1 < xs.Count; i++)
            {   // back of the outfield stands: parapet with the green rail
                double x0 = xs[i], x1 = xs[i + 1]; if (Math.Abs((x0 + x1) / 2) < 27) continue; Vec a = new Vec(x0, 0, BackZ(x0)), b = new Vec(x1, 0, BackZ(x1)); double h0 = Floor(x0, a.Z), h1 = Floor(x1, b.Z); g.Ink(Concrete, 44); Fence(g, a, b, -1, h0 + 2.4, h1 + 2.4, new Vec(0, 0, -1), 0); Vec p = new Vec(x0, h0 + 2.4, a.Z), q = new Vec(x1, h1 + 2.4, b.Z), w = new Vec(0, 0, 1.6); g.Ink(Rail, 47); g.Quad(p - w * .1, q - w * .1, q + w, p + w, new Vec(0, 1, 0)); g.Quad(p - w * .1, q - w * .1, q - w * .1 - new Vec(0, 1, 0), p - w * .1 - new Vec(0, 1, 0), new Vec(0, 0, -1)); g.Ink(Concrete, 44); g.Quad(p + w, q + w, new Vec(x1, -1, b.Z + 1.6), new Vec(x0, -1, a.Z + 1.6), new Vec(0, 0, 1));
            }
            for (int s = -1; s <= 1; s += 2)
            {   // cheeks beside the batter's eye
                Vec a = new Vec(s * 18.6, 0, 330.6), b = new Vec(s * 26.9, 0, BackZ(27)); double h0 = WallH(19), h1 = Floor(27, b.Z) + 2.6; Vec n = new Vec(-s, 0, .25).Unit; g.Ink(Concrete, 44); g.Quad(a, b, b + new Vec(0, h1, 0), a + new Vec(0, h0 + .4, 0), n);
            }
            // Foul side: a bowl round the infield and an upper deck along the lines. Low enough that nothing between the field camera and the field is covered.
            { List<Vec> p = Ring(.4, true), q = Ring(5.5, true), b0 = Ring(74.6, true), b1 = Ring(75.6, true); Vec u = new Vec(0, .06, 0), h = new Vec(0, 31, 0); for (int i = 0; i + 1 < p.Count; i++) { Vec n = Norm(b0[i], b0[i + 1]); if (Vec.Dot(n, new Vec(0, 0, 40) - b0[i]) < 0) n = -n; g.Ink(0xB9B5AB, 44); g.Quad(p[i] + u, p[i + 1] + u, q[i + 1] + u, q[i] + u, new Vec(0, 1, 0)); g.Ink(Concrete, 44); g.Quad(b0[i], b0[i + 1], b0[i + 1] + h, b0[i] + h, n); g.Quad(b1[i], b1[i + 1], b1[i + 1] + h, b1[i] + h, -n); g.Ink(Rail, 47); g.Quad(b0[i] + h, b0[i + 1] + h, b1[i + 1] + h, b1[i] + h, new Vec(0, 1, 0)); } }
            for (int row = 0; row < 21; row++) { double d = 5.4 + row * 3.3, y = .4 + row * 1.35, run = 0; List<Vec> p = Ring(d, true), q = Ring(d + 3.3, true); for (int i = 0; i + 1 < p.Count; i++) { Vec u = new Vec(0, y, 0), n = Norm(p[i], p[i + 1]); if (Vec.Dot(n, new Vec(0, 0, 40) - p[i]) < 0) n = -n; Step(g, p[i] + u, p[i + 1] + u, q[i + 1] + u, q[i] + u, row == 0 ? .5 : 1.35, n, run); Vec e = p[i + 1] - p[i], f = (q[i] - p[i]) * .45; double l = e.Length; for (double t = Seat1(run); t < l; t += 2.45) { double c = (run + t) % 36; if (c < 3.2 || rnd.NextDouble() > .92) continue; Vec at = p[i] + e * (t / l) + f + u; if (InDugout(at)) continue; Fan(at, n, man, 200 + Sector(at)); } run += l; } }
            for (int s = -1; s <= 1; s += 2)
            {
                Vec a = new Vec(s * SideX, 0, SideZ), dir = new Vec(s * SideDir.X, 0, SideDir.Z), o = new Vec(s * SideOut.X, 0, SideOut.Z); const double d0 = 60, y0 = 41; for (int row = 0; row < 19; row++)
                {
                    double d = d0 + row * 3.2, y = y0 + row * 1.9; for (int k = 0; k < 9; k++) { double t0 = k * 30, t1 = t0 + 30; Vec p = a + dir * t0 + o * d + new Vec(0, y, 0), q = a + dir * t1 + o * d + new Vec(0, y, 0), e = o * 3.2; Step(g, p, q, q + e, p + e, row == 0 ? .3 : 1.9, -o, t0); for (double t = 1; t < 30; t += 2.45) { double c = (t0 + t) % 36; if (c < 3.2 || rnd.NextDouble() > .9) continue; Fan(p + dir * t + e * .45, -o, man, 300 + (s > 0 ? 20 : 0) + k / 2); } }
                }
                Vec f0 = a + o * d0, f1 = a + dir * 270 + o * d0; g.Ink(0xE8E6DE, 47); Fence(g, f0 - o * .3, f1 - o * .3, y0 - 5, y0 + 1.6, y0 + 1.6, -o, 0); g.Ink(0x20242C, 57); Fence(g, f0 - o * .42, f1 - o * .42, y0 - 4.2, y0 - 1.4, y0 - 1.4, -o, 0); g.Ink(Concrete, 44); Vec lo = new Vec(0, y0 - 5, 0); g.Quad(f0 + lo, f1 + lo, f1 + lo + o * 62, f0 + lo + o * 62, new Vec(0, -1, 0));
                Vec b0 = a + o * (d0 + 61), b1 = b0 + dir * 270; g.Ink(Rail, 47); Fence(g, b0, b1, y0 + 34, y0 + 40, y0 + 40, -o, 0); Vec top = new Vec(0, y0 + 40, 0), w2 = o * 1.8; g.Quad(b0 + top, b1 + top, b1 + top + w2, b0 + top + w2, new Vec(0, 1, 0)); g.Ink(0xD6CFC0, 44); Fence(g, b0 + w2, b1 + w2, -1, y0 + 40, y0 + 40, o, 0);
                for (int k = 0; k < 18; k++) { Vec q0 = b0 + w2 * 1.03 + dir * (k * 15 + 2.5), q1 = q0 + dir * 10; for (int fl = 0; fl < 4; fl++) { g.Ink(0x4A6478, 55); Fence(g, q0, q1, 5 + fl * 18, 16 + fl * 18, 16 + fl * 18, o, 0); } g.Ink(0xB9553A, 44); g.Box(new Vec(Math.Min(q0.X, q0.X - s * .1) - 1, -1, q0.Z - 3.2), new Vec(q0.X + 1, y0 + 38, q0.Z - 1.6)); } for (int k = 0; k <= 9; k++) { g.Ink(0xD8D5CC, 47); Vec q = a + dir * (k * 30) + o * (d0 + 5); Beam(g, q, q + new Vec(0, y0, 0), .9, 7); }
                foreach (double t in new double[] { 0, 270 }) { Vec e0 = a + dir * t + o * d0, e1 = e0 + o * 61; g.Ink(Concrete, 44); g.Quad(e0 + lo, e1 + lo, e1 + new Vec(0, y0 + 36, 0), e0 + new Vec(0, y0 + 1.6, 0), dir * (t < 1 ? -1 : 1)); }
            }
            return g.Done();
        }
        /// <summary>First seat of a stretch that begins so many feet along its row.</summary>
        protected static double Seat1(double run) { return Math.Ceiling(run / 2.45) * 2.45 - run; }
        internal static double Floor(double x, double z) { return WallH(x) - .9 + (z - WallZ(x)) * Rise; }
        /// <summary>How far a place lies behind the low wall beside the field or behind home, in feet; less than 0: on the field.</summary>
        public static double Behind(Vec p) { if (Fen) return FenwayPark.Outside(p); return Math.Max(Vec.Dot(new Vec(Math.Abs(p.X) - SideX, 0, p.Z - SideZ), SideOut), SideZ - p.Z); }
        protected static bool InDugout(Vec p) { Vec q = new Vec(Math.Abs(p.X), 0, p.Z) - new Vec(SideX, 0, SideZ); double t = Vec.Dot(q, SideDir), d = Vec.Dot(q, SideOut); return d < 12.5 && t > 59 && t < 117; }
        static int Sector(Vec p) { return (p.X < 0 ? 0 : 8) + Math.Max(0, Math.Min(7, (int)((p.Z + 160) / 42))); }
        /// <summary>The line at a distance outside the foul walls, from the left corner round behind home to the right corner.</summary>
        static List<Vec> Ring(double d, bool cut)
        {
            List<Vec> l = new List<Vec>(); double end = (159.6 - SideZ - SideOut.Z * d) / SideDir.Z; Vec a = new Vec(SideX, 0, SideZ); for (int i = 0; i <= 9; i++) l.Add(a + SideDir * (end * (9 - i) / 9.0) + SideOut * d); double w0 = Math.Atan2(SideOut.Z, SideOut.X), w1 = -Math.PI / 2; for (int i = 1; i <= 4; i++) { double w = w0 + (w1 - w0) * i / 4; l.Add(a + new Vec(Math.Cos(w) * d, 0, Math.Sin(w) * d)); }
            List<Vec> all = new List<Vec>(); foreach (Vec v in l) all.Add(new Vec(-v.X, 0, v.Z)); for (int i = l.Count - 1; i >= 0; i--) all.Add(l[i]); return all;
        }

        /// <summary>Clothes: a cheerful mixture with plenty of white, blue and pink like the cartridge's crowd; about a third wear the clubs' colours.</summary>
        protected void Colours(GameState g)
        {
            int[] f = { g.Rgb1[0], g.Rgb2[0], g.Rgb1[1], g.Rgb2[1] }; if (f[0] == fans[0] && f[1] == fans[1] && f[2] == fans[2] && f[3] == fans[3]) return; fans = f; bool known = (f[0] | f[1]) != 0 && (f[2] | f[3]) != 0;
            foreach (Block b in crowd.Values)
            {
                if (b.Tree) continue; for (int i = 0; i < b.Who.Count; i++)
                {
                    int w = b.Who[i], c = Clothes[(w & 255) % Clothes.Length], h = Caps[(w >> 8 & 255) % Caps.Length]; int side = Side(b, i); if (known && (w >> 16 & 15) < 6) { c = f[side * 2 + 1]; h = f[side * 2]; if ((w >> 15 & 1) == 0) c = f[side * 2]; }
                    for (int k = 0; k < 3; k++) { b.At[i * 12 + 4 + k] = .055f + (c >> (16 - 8 * k) & 255) / 255f * .84f; b.At[i * 12 + 8 + k] = .075f + (h >> (16 - 8 * k) & 255) / 255f * .82f; }
                }
                People(b, known);
            }
        }
        /// <summary>Whose supporter he would be: 0 the visitors', 1 the home club's.</summary>
        protected virtual int Side(Block b, int i) { int side = b.At[i * 12] < 0 ? 0 : 1; return (b.Who[i] >> 20 & 7) == 0 ? 1 - side : side; }
        /// <summary>Gives a block of the stands to the graphics card: the people, and once more those who have something to wave.</summary>
        void People(Block b, bool known)
        {
            float[] a = b.At.ToArray(); List<float> h = new List<float>(); for (int i = 0; i < b.Who.Count; i++)
            {
                int w = b.Who[i], side = Side(b, i), club, thing = Crowd.Thing(w); club = known && (w >> 16 & 15) < 6 ? side + 1 : 0;
                a[i * 12 + 11] = Crowd.Pack(b.At[i * 12 + 11], b.Row[i], club, thing); if (thing > 0) for (int k = 0; k < 12; k++) h.Add(a[i * 12 + k]);
            }
            if (b.Near == null) { b.Near = near.Done(); b.Far = far.Done(); b.Things = things.Done(); } b.Near.At(a); b.Far.At(a); b.Holders = h.Count / 12; if (b.Holders > 0) b.Things.At(h.ToArray());
        }
        static readonly int[] Clothes = { 0xF4F1EA, 0xF4F1EA, 0xEDEBE6, 0xF7F3E8, 0xE98FB4, 0xF0A0C0, 0xD9658F, 0x3F6FB5, 0x5B8FD0, 0x86B4E3, 0x26477F, 0xC8433B, 0xE0A93A, 0xF1D27A, 0x4C9A62, 0x8E8A84, 0x3C4048, 0xD97A3E, 0x7C5AA0, 0x9BC4B8 };
        static readonly int[] Caps = { 0x2A2019, 0x3A2A1C, 0x5A3D22, 0x8A6134, 0x1F1B1A, 0xC9A25C, 0xF2EFE8, 0x26477F, 0xC8433B, 0x2E2620, 0x46505E, 0xE9E2CF };

        internal static void Egg(Shape g, Vec c, double rx, double ry, double rz, int rings, int sides, double from, double to)
        {
            for (int i = 0; i < rings; i++) for (int j = 0; j < sides; j++) for (int k = 0; k < 6; k++)
                    {
                        if (i == 0 && from <= 0 && k < 3 || i == rings - 1 && to >= Math.PI && k > 2) continue; double t = from + (to - from) * (i + (k == 2 || k == 4 || k == 5 ? 1 : 0)) / rings, p = 2 * Math.PI * (j + (k == 1 || k == 2 || k == 4 ? 1 : 0)) / sides, x = Math.Sin(t) * Math.Cos(p), y = Math.Cos(t), z = Math.Sin(t) * Math.Sin(p); g.Vertex(c + new Vec(x * rx, y * ry, z * rz), new Vec(x / rx, y / ry, z / rz).Unit, p, t);
                    }
        }
        // ------------------------------------------------------------------ beyond the stands

        static Shape Tree() { Shape g = new Shape(); g.Ink(0x6B4A30, 47); g.Tube(new Vec[] { new Vec(0, -.2, 0), new Vec(0, 1.6, 0) }, new double[] { .28, .2 }, 6); g.Ink(0xFFFFFF, 61); Egg(g, new Vec(0, 2.6, 0), 1.25, 1.2, 1.25, 6, 10, 0, Math.PI); Egg(g, new Vec(.75, 2.0, -.35), .85, .8, .85, 5, 8, 0, Math.PI); Egg(g, new Vec(-.7, 2.1, -.45), .9, .85, .85, 5, 8, 0, Math.PI); Egg(g, new Vec(.05, 3.4, .1), .85, .8, .85, 5, 8, 0, Math.PI); return g; }

        Model Outside()
        {
            Shape g = new Shape(); g.Ink(0xFFFFFF, 41); g.Quad(new Vec(-900, -.4, 150), new Vec(900, -.4, 150), new Vec(900, -.4, 900), new Vec(-900, -.4, 900), new Vec(0, 1, 0)); g.Quad(new Vec(-900, -.4, -400), new Vec(900, -.4, -400), new Vec(900, -.4, 150), new Vec(-900, -.4, 150), new Vec(0, 1, 0));
            Random q = new Random(5); int[] leaf = { 0x3F8A3A, 0x4C9A3F, 0x357A38, 0x5BA648, 0x2F6E37 }; for (int i = 0; i < 620; i++)
            {
                double x = q.NextDouble() * 760 - 380, z = 372 + Math.Pow(q.NextDouble(), 1.3) * 250; if (Math.Abs(x) < 62 && z < 392 || z < BackZ(x) + 14 || Math.Abs(z - 402 - .0004 * x * x) < 9 || Math.Abs(Math.Abs(x) - 100) < 34 && z < 372) continue; int id = 400 + (int)((x + 380) / 95); Block b; if (!crowd.TryGetValue(id, out b)) { crowd[id] = b = new Block(); b.Tree = true; } int c = leaf[q.Next(5)]; double s = 5.5 + q.NextDouble() * 3.6;
                Vec p = new Vec(x, -.4, z); if (i < 150) { double sd = i % 2 * 2 - 1, d = 142 + q.NextDouble() * 120, t = q.NextDouble() * 330 - 30; p = new Vec(sd * (SideX + SideDir.X * t + SideOut.X * d), -.4, SideZ + SideDir.Z * t + SideOut.Z * d); id = 420 + (int)(sd + 1) + (int)((p.Z + 200) / 150) * 4; if (!crowd.TryGetValue(id, out b)) { crowd[id] = b = new Block(); b.Tree = true; } } b.At.AddRange(new float[] { p.X, p.Y, p.Z, (float)s, 1, 1, 1, 5 + (float)q.NextDouble(), (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, (float)(q.NextDouble() * 360) }); Grow(b, p, 36);
            }
            return g.Done();
        }

        protected static Model Sky()
        {
            Shape g = new Shape(); g.Ink(0xFFFFFF, 70); const double R = 780; Vec c = new Vec(0, -30, 60); for (int i = 0; i < 8; i++) for (int j = 0; j < 28; j++) { double t0 = i * Math.PI / 16, t1 = (i + 1) * Math.PI / 16, p0 = j * Math.PI / 14, p1 = (j + 1) * Math.PI / 14; Vec a = Dome(c, R, t0, p0), b = Dome(c, R, t0, p1), d = Dome(c, R, t1, p1), e = Dome(c, R, t1, p0); g.Quad(a, b, d, e, new Vec(0, 1, 0)); } return g.Done();
        }
        static Vec Dome(Vec c, double r, double t, double p) { return c + new Vec(Math.Cos(t) * Math.Sin(p) * r, Math.Sin(t) * r, Math.Cos(t) * Math.Cos(p) * r); }

        /// <summary>Scoreboard with its frame, the dark batter's eye under it and the two light towers.</summary>
        void Board(Shape g, Shape s)
        {
            Vec c = BoardAt; double w = BoardW / 2, h = BoardH / 2, z = c.Z; g.Ink(Dark, 55); g.Box(new Vec(-w - 2.2, c.Y - h - 2.2, z + .15), new Vec(w + 2.2, c.Y + h + 2.2, z + 5)); g.Ink(0xD9DDE2, 47); double e = w + 2.2, f = h + 2.2; foreach (int k in new int[] { -1, 1 }) { g.Box(new Vec(-e - .8, c.Y + k * f - .7, z - .9), new Vec(e + .8, c.Y + k * f + .7, z + 5.4)); g.Box(new Vec(k * e - .7, c.Y - f, z - .9), new Vec(k * e + .7, c.Y + f, z + 5.4)); g.Box(new Vec(k * 30 - 1.4, -1, z + 1), new Vec(k * 30 + 1.4, c.Y - h, z + 4)); }
            s.Ink(0xFFFFFF, 54); Vec a = new Vec(-w, c.Y - h, z), b = new Vec(w, c.Y - h, z), n = BoardLook; s.Vertex(a, n, 0, 1); s.Vertex(b, n, 1, 1); s.Vertex(new Vec(w, c.Y + h, z), n, 1, 0); s.Vertex(a, n, 0, 1); s.Vertex(new Vec(w, c.Y + h, z), n, 1, 0); s.Vertex(new Vec(-w, c.Y + h, z), n, 0, 0);
            // batter's eye: dark hedge terraces, so that the ball stands out against it
            for (int k = 0; k < 4; k++) { double z0 = 331.4 + k * 6.6, y0 = 12.6 + k * 2.1, x = 19 + k * 2; g.Ink(0x1E4A2C, 51); g.Quad(new Vec(-x, y0 - 2.4, z0), new Vec(x, y0 - 2.4, z0), new Vec(x, y0, z0), new Vec(-x, y0, z0), new Vec(0, 0, -1)); g.Quad(new Vec(-x, y0, z0), new Vec(x, y0, z0), new Vec(x, y0, z0 + 6.6), new Vec(-x, y0, z0 + 6.6), new Vec(0, 1, 0)); }
            g.Ink(0x173A26, 55); g.Quad(new Vec(-28, 0, 357.6), new Vec(28, 0, 357.6), new Vec(28, c.Y - f, 357.6), new Vec(-28, c.Y - f, 357.6), new Vec(0, 0, -1));
            foreach (int k in new int[] { -1, 0, 1 }) { g.Ink(0xE6E8EA, 47); Beam(g, new Vec(k * 18.3, c.Y + f, z + 2), new Vec(k * 18.3, c.Y + f + 19, z + 2), .28, 6); g.Ball(new Vec(k * 18.3, c.Y + f + 19.2, z + 2), .5, .5, .5, 5); }
            foreach (int k in new int[] { -1, 1 })
            {
                double x = k * 100.9, zz = 351; g.Ink(0xC9CDD2, 47); foreach (int q in new int[] { -1, 1 }) Beam(g, new Vec(x + q * 11.5, -1, zz + 1.5), new Vec(x + q * 11.5, 71, zz + 1.5), 1.05, 8); for (int q = 0; q < 6; q++) Beam(g, new Vec(x - 25, 49 + q * 4.2, zz + .7), new Vec(x + 25, 49 + q * 4.2, zz + .7), .3, 5); g.Ink(0x3A414A, 55); g.Box(new Vec(x - 26.5, 48.2, zz + .3), new Vec(x + 26.5, 72, zz + .8));
                for (int i = 0; i < 12; i++) for (int j = 0; j < 5; j++) { Vec p = new Vec(x - 24.2 + i * 4.4, 50.6 + j * 4.7, zz); g.Ink(0x2A2F36, 55); g.Tube(new Vec[] { p, p + new Vec(0, 0, -.7) }, new double[] { 1.5, 1.95 }, 10); g.Ink(0xFFF8E2, 52); Egg(g, p + new Vec(0, 0, -.25), 1.7, 1.7, .5, 7, 8, 0, Math.PI); }
            }
        }

        double waved = -1;
        /// <summary>The three flags over the scoreboard, moved by the wind: the clubs' marks on their colours, visitors left, between them the stars and stripes.</summary>
        void Wave(GameState g)
        {
            if (waved == r.Time) return; waved = r.Time; cloth.N = 0; for (int k = -1; k <= 1; k++) Emblems.Fly(cloth, g, k < 0 ? 0 : k > 0 ? 1 : -1, new Vec(k * 18.3 + .3, BoardAt.Y + BoardH / 2 + 20.8, BoardAt.Z + 2), new Vec(1, 0, 0), k == 0 ? 12 : 14.6, k == 0 ? 6.6 : 8.8, r.Time, k * 1.3, false);
            flags.Mesh.Upload(cloth.V, cloth.N, true);
        }

        /// <summary>The numbers for the wall, three in a row.</summary>
        static int MakeDigits()
        {
            const int W = 1024, H = 160; using (Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(b)) using (Font f = ParkBoard.Face(132, true)) using (StringFormat m = new StringFormat(StringFormat.GenericTypographic)) { g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; m.Alignment = StringAlignment.Center; m.LineAlignment = StringAlignment.Center; string[] t = { "330", "375", "400" }; for (int i = 0; i < 3; i++) g.DrawString(t[i], f, Brushes.White, new RectangleF(i * W / 3f, 6, W / 3f, H), m); } return Gl.Texture(W, H, ParkBoard.Pixels(b), true, false, true); }
        }
    }

    /// <summary>What the surfaces of the ballpark look like. The ground is worked out from its plan for every pixel, so all edges stay crisp at every size.</summary>
    static class ParkGlsl
    {
        public const string Text = @"
float pkSeg(vec2 p,vec2 a,vec2 b){ vec2 q=p-a,d=b-a; return length(q-d*clamp(dot(q,d)/dot(d,d),0.,1.)); }
float pkBox(vec2 p,vec2 c,vec2 h){ vec2 d=abs(p-c)-h; return length(max(d,0.))+min(max(d.x,d.y),0.); }
float pkWave(float t,float e){ float q=abs(fract(t*.5)*2.-1.); return smoothstep(.5-e,.5+e,q); }
float pkLine(float d,float half0,float w){ float h=max(half0,w*.8); return smoothstep(h+w*.6,h-w*.6,d)*half0/h; }
// Looks down between the blades: x height of the blade that is met (0 none), y its own shade. run: feet sideways per foot of height towards the eye; d, gd: distance to the edge of the grass and its slope.
vec2 pkBlades(vec2 p,vec2 run,float lod,float d,vec2 gd){ float sway=sin(time*1.9+p.x*.21+p.y*.13)*.018; for(int i=0;i<13;i++){ float h=1.-(float(i)+.5)/13.; vec2 o=run*h*.19+vec2(sway*h*h,0.),q=p+o; if(d+dot(gd,o)<0.) continue; float b=textureLod(noiseT,q*vec2(.131,.093),lod).r*.80+textureLod(noiseT,q*.052+.3,lod).g*.34-.07; if(b>h) return vec2(h,textureLod(noiseT,q*vec2(.131,.093)+.5,lod).r); } return vec2(0.); }
float pkEarth(vec2 p){ return texture(noiseT,p*.085).r*.55+texture(noiseT,p*.031+.4).r*.6+texture(noiseT,p*.06+.7).g*1.1; }

void fenSurf(int m,inout Surf s);          // Fenway Park, see FenwayPark.cs
void pkGround(inout Surf s,bool fen){
 vec2 p=s.p.xz,f=vec2(abs(p.x),p.y); float px=max(length(dFdx(p)),length(dFdy(p))),u=(f.x+f.y)*.70711,v=(f.y-f.x)*.70711; vec4 plan=texture(parkA,(p+vec2(256,128))/512.); float wd=plan.r*48.;
 vec4 big=texture(noiseT,p*.0043+.13),mid=texture(noiseT,p*.0171),small=texture(noiseT,p*.083);
 // the plan: distance to the edge of the dirt, below zero inside it
 float infield=max(max(max(3.-v,u-87.),13.-length(f-vec2(63.64))),13.-length(f-vec2(0,127.28))); float skin=max(max(length(p-vec2(0,60.5))-94.,-v-3.6),-infield),home=length(p-vec2(0,-.4))-12.9,rm=length(p-vec2(0,63.)),mound=rm-9.5,deck=length(f-vec2(43.6,-42.4))-3.3,track=wd-mix(8.5,13.,plan.a);
 float edge=min(min(min(skin,home),min(mound,deck)),track),w=max(fwidth(edge)*.7,.03),rag=(small.g-.5)*.75+(texture(noiseT,p*.31).r-.5)*.45*smoothstep(.35,.06,px),d=edge+rag*.7,green=smoothstep(-w,w,d);
 vec3 n=vec3(0,1,0);
 // grass: mown in squares, blades lying in the direction of the mower
 float ew=.035+px*.06; vec2 q=infield<0.?vec2(u-3.,v-3.)/12.:fen?vec2(p.x-10.,p.y-3.)/20.:vec2(p.x+p.y,p.y-p.x)*.70711/21.; float a=pkWave(q.x,ew),b=pkWave(q.y,ew),mow=a+b-2.*a*b; mow=mix(mow,.62,smoothstep(3.9,3.4,edge)); mow=mix(mow,.35,smoothstep(1.,.6,abs(edge-3.6))*.35);
 float bl=texture(noiseT,p*vec2(.071,.0125)).r*.6+texture(noiseT,p*vec2(.117,.021)+.37).r*.4,tuft=texture(noiseT,p*vec2(.045,.02)+.71).g; bl=mix(bl,tuft,.3);
 vec3 lo=lin(vec3(.252,.535,.163)),hi=lin(vec3(.314,.605,.189)); vec3 g=mix(lo,hi,mow); float close=smoothstep(.125,.045,px); g*=mix(.66+.68*bl,1.,close*.75); g*=.86+.28*mix(mid.g,big.b,.5); g=mix(g,g*vec3(1.22,1.04,.72),smoothstep(.52,.80,big.g*.6+mid.b*.4)*.55); g*=1.+(texture(noiseT,p*.006+vec2(time*.012,time*.005)).b-.5)*.10;
 float worn=clamp(plan.g*1.2-mid.g*.55-small.g*.45+.02,0.,.55); g=mix(g,g*vec3(1.75,1.08,1.05),worn*.8); g*=mix(.80,1.,smoothstep(0.,.55,d));
 vec3 gn=normalize(vec3((mid.r-.5)*.05,1.,(small.g-.5)*.16));
 if(close>0.&&d>-.7){ vec2 ax=dFdx(p),ay=dFdy(p); float ex=dFdx(edge),ey=dFdy(edge),det=ax.x*ay.y-ax.y*ay.x; vec2 gd=abs(det)>1e-9?vec2(ex*ay.y-ey*ax.y,ey*ax.x-ex*ay.x)/det:vec2(0); gd=clamp(gd,-1.5,1.5); float lod=max(0.,log2(px*.131*256.)-.8); vec2 k=pkBlades(p,s.v.xz/max(s.v.y,.3),lod,d,gd); float mean=mix(.80,.55,clamp(lod/2.5,0.,1.)); if(k.x>0.){ g*=mix(1.,(1.06+(k.x-mean)*1.15)*(.88+.30*k.y),close); g=mix(g,g*vec3(1.20,1.04,.75),close*smoothstep(.55,1.,k.y)*.5); green=max(green,close*smoothstep(-.6,-.45,d)); } else { g*=mix(1.,.60,close); if(d<.05) green*=1.-close; } }
 // dirt: grains, damp patches, traces of the rake, footprints where people stand
 float e=max(.05,px*.8),h0=pkEarth(p); vec2 slope=vec2(pkEarth(p+vec2(e,0))-h0,pkEarth(p+vec2(0,e))-h0)/e; float grain=texture(noiseT,p*.19).r*.5+texture(noiseT,p*.067+.2).r*.5; vec3 dry=lin(vec3(.705,.436,.266)),damp=lin(vec3(.535,.310,.188)); vec3 c=mix(dry,damp,smoothstep(.34,.76,mid.b*.45+big.g*.25+mid.g*.2+small.g*.1)*.50);
 c*=.82+.36*grain; c*=1.+.16*smoothstep(.22,.08,texture(noiseT,p*.23+.61).a)*step(.55,small.b)*smoothstep(.08,.03,px); c*=.93+.14*small.b; float ray=track<0.?wd:abs(v)<3.6&&u>16.&&u<77.?v+3.6:length(p-vec2(0,60.5)),comb=sin(ray*11.+(mid.g-.5)*7.); float rk=smoothstep(.22,.05,px)*(1.-plan.b); c*=1.+comb*.06*rk; slope+=(track<0.?vec2(0,1):normalize(p-vec2(0,60.5)))*cos(ray*11.+(mid.g-.5)*7.)*.10*rk;
 vec2 fp=p*vec2(.062,.046)+vec2(.11,.37); float hole=smoothstep(.36,.16,texture(noiseT,fp).a)*step(.42,texture(noiseT,p*.021+.55).g+plan.b*.35)*smoothstep(.15,.7,plan.b)*smoothstep(.17,.05,px); c*=1.-.20*hole; float hole2=smoothstep(.36,.16,texture(noiseT,fp+vec2(.0025,.0035)).a); slope+=vec2(1,1)*(hole2-hole)*.35*step(.01,hole);
 c=mix(c,c*vec3(.90,.88,.92),smoothstep(0.,-2.,track)*.7); c*=mix(.62,1.,smoothstep(.02,-.38,d+.05)); vec3 dn=normalize(vec3(-slope.x*.10,1.,-slope.y*.10));
 s.c=mix(c,g,green); n=normalize(mix(dn,gn,green)); s.rough=1.; s.spec=0.; s.wrap=mix(.10,.30,green); s.sheen=.12*green;
 // mound: the rise is only light and shade, men stand at the same height everywhere
 float rise=smoothstep(2.2,4.2,rm)*smoothstep(10.7,7.7,rm); n=normalize(n+vec3((p.x)/max(rm,.1),0.,(p.y-63.)/max(rm,.1))*rise*.32);
 // chalk
 float cw=max(fwidth(v),.02),dust=.80+.20*small.r,ch=0.; vec2 far0=fen?(p.x<0.?vec2(152.8,152.0):vec2(148.8,149.05)):vec2(164.5,160.8); float fl=pkSeg(f,vec2(3.75,3.67),far0); ch=max(ch,pkLine(fl,.19,cw)); if(abs(p.x)<30.&&p.y>-14.&&p.y<6.){ float bw=max(length(vec2(px*.5)),.02); float bx=abs(pkBox(f,vec2(3.45,-.72),vec2(1.95,4.27))); ch=max(ch,pkLine(bx,.16,bw)); float ca=min(pkSeg(f,vec2(1.8,-5.2),vec2(1.8,-8.6)),pkSeg(f,vec2(0,-8.6),vec2(1.8,-8.6))); ch=max(ch,pkLine(ca,.14,bw)); }
 ch=max(ch,pkLine(abs(deck+.75),.17,max(fwidth(deck),.02))*.9); float co=min(pkSeg(vec2(u,v),vec2(68,-15),vec2(88,-15)),min(pkSeg(vec2(u,v),vec2(68,-15),vec2(68,-19)),pkSeg(vec2(u,v),vec2(88,-15),vec2(88,-19)))); ch=max(ch,pkLine(co,.17,cw)*.9); if(p.x>0.) ch=max(ch,pkLine(min(pkSeg(vec2(u,v),vec2(45,-3.1),vec2(86,-4.0)),pkSeg(vec2(u,v),vec2(45,-.7),vec2(45,-3.1))),.13,cw)*.8);
 ch*=smoothstep(.02,.42,dust-.30+small.g*.9-plan.b*.45*small.b)*mix(.93,.86+.14*bl,green); s.c=mix(s.c,lin(vec3(.95,.94,.90))*(.88+.12*grain),clamp(ch,0.,1.)); n=normalize(mix(n,vec3(0,1,0),ch*.6));
 s.n=n; s.occ=mix(.55,1.,smoothstep(0.,5.,wd)); }

// A spectator's own number, the same in every pixel of him: what comes interpolated from the corners differs in the last digit, and hash() would make speckles of that.
float pkWho(float b){ return floor(b*4096.+.5)/4096.; }
void parkSurf(int m,inout Surf s){
 s.spec=0.; s.rough=.95;
 if(m==40) pkGround(s,false); else if(m==64) pkGround(s,true); else if(m>=65&&m<=69||m>=71) fenSurf(m,s);
 else if(m==41){ vec2 p=s.p.xz; float n=texture(noiseT,p*.011).b,k=texture(noiseT,p*.05).g; s.c=mix(lin(vec3(.25,.47,.18)),lin(vec3(.36,.58,.24)),n*.7+k*.3); float path=abs(p.y-402.-.0004*p.x*p.x)-8.; s.c=mix(lin(vec3(.80,.76,.68))*(.92+.16*k),s.c,smoothstep(-.4,.4,path)); }
 else if(m==42){ vec2 a=abs(s.uv); float st=smoothstep(.045,.02,abs(max(a.x,a.y)-.86)),g=texture(noiseT,s.p.xz*.16+s.p.y).r,dirt=texture(noiseT,s.p.xz*.045+.2).g; s.c*=.92+.12*g; s.c*=1.-.16*st; s.c=mix(s.c,lin(vec3(.74,.52,.36)),smoothstep(.50,.85,dirt)*.35+smoothstep(.12,.0,s.p.y)*.4); s.wrap=.25; s.sheen=.15; }
 else if(m==43){ float g=texture(noiseT,s.p.xz*.12).g,k=texture(noiseT,s.p.xz*.3).r; s.c=mix(s.c,lin(vec3(.72,.50,.34)),smoothstep(.52,.9,g+k*.15)*.45); s.c*=.95+.08*k; }
 else if(m==44){ float k=texture(noiseT,s.p.xz*.03+s.p.y*.02).g,g=texture(noiseT,s.p.xz*.11+s.p.y*.07).r; s.c*=.80+.22*k+.12*g; }
 else if(m==45||m==46){ vec2 u=m==46?vec2(dot(s.p.xz,normalize(vec2(-s.n.z,s.n.x))),s.p.y):s.uv; float t=u.x/7.,q=fract(t)-.5,w=fwidth(t),seam=smoothstep(.012+w,.004,.5-abs(q)),g=texture(noiseT,vec2(u.x,s.p.y)*.07).r,k=texture(noiseT,vec2(u.x,s.p.y)*.012).g; if(m==46) seam=0.; s.c*=.86+.10*g+.18*k; s.c*=1.-.45*seam; s.c*=mix(.72,1.,smoothstep(0.,2.4,s.p.y)); s.c=mix(s.c,lin(vec3(.62,.40,.27)),smoothstep(1.3,0.,s.p.y+k*.8)*.35*(1.-.9*boxFade));
  vec3 side=normalize(vec3(-s.n.z,0.,s.n.x)); if(m==45) s.n=normalize(s.n+side*sign(q)*smoothstep(.36,.5,abs(q))*.35); s.wrap=.25; s.sheen=.12; if(m==46){ float a=texture(parkB,s.uv).r,e=max(fwidth(a),.08); if(a<.5-e) discard; s.c=mix(s.c,lin(vec3(.96,.95,.90)),smoothstep(.5-e,.5+e,a)); } }
 else if(m==47){ s.c*=.94+.10*texture(noiseT,s.p.xy*.05+s.p.z*.03).g; s.wrap=.2; s.spec=.03; s.rough=.7; }
 else if(m==48){ float t=s.uv.x/1.75,w=fwidth(t),q=abs(fract(t)-.5),gap=smoothstep(.44-w,.47+w*.5,q)*smoothstep(1.2,.3,w); s.c*=mix(mix(1.05,.42,gap),.93,smoothstep(.3,1.2,w)); s.wrap=.2; }

 else if(m==51||m==61&&s.bone>=4.5){ vec3 q=s.p*.09+s.bone; float a=texture(noiseT,q.xy+q.z*.3).g,b=texture(noiseT,q.zx*1.7+q.y*.4).r,k=texture(noiseT,q.xz*.4+q.y*.2).b; s.c*=.52+.62*a+.34*b; s.c=mix(s.c,s.c*vec3(1.25,1.12,.7),smoothstep(.45,.7,k)*.6); s.n=normalize(s.n+vec3(a-.5,b-.35,k-.5)*.9); s.wrap=.45; s.sheen=.2; }
 else if(m==52){ s.glow=night>.5?1.:.55; s.c*=night>.5?1.3:.97; }
 else if(m==53){ s.wrap=.6; s.sheen=.3; }
 else if(m==54){ vec4 t=texture(boardT,s.uv); vec3 c=lin(t.rgb); if(t.a<.95){ float w=sin((s.uv.x*1.7+s.uv.y*.6)*9.-time*6.); c*=.72+.42*smoothstep(-.4,.9,w); } vec2 q=s.uv*vec2(384.,183.),w=fwidth(q),a=fract(q)-.5; float dot0=smoothstep(.62,.30,length(a)),near0=smoothstep(.55,.16,max(w.x,w.y)); c=mix(c*1.02,c*1.35*dot0,near0*.75)+vec3(.0035,.004,.006); s.c=c; s.glow=1.; }
 else if(m==55){ s.c*=.85+.25*texture(noiseT,s.p.xy*.03+s.p.z*.02).g; }
 else if(m==57){ float x=s.uv.x*.05-time*.12,a=pkWave(x,.02),b=pkWave(x*3.+s.uv.y*.33,.05); vec3 c=mix(vec3(.02,.10,.32),vec3(.05,.30,.62),a); c=mix(c,vec3(.75,.80,.90),(1.-b)*a*.35); s.c=c*(.75+cheer*.5); s.glow=.95; }
 else if(m==60){ float k=hash(vec2(pkWho(s.bone),3.1)),st=k<.22?smoothstep(.30,.36,abs(fract(s.uv.y*2.6)-.5)):0.; s.c*=1.-.35*st; s.wrap=.35; s.sheen=.25; }
 else if(m==61){ s.wrap=.3; s.sheen=.25; }
 else if(m==62){ float k=hash(vec2(pkWho(s.bone),7.7)),glee=wc.r; s.c=k<.62?lin(vec3(.95,.72,.56)):k<.82?lin(vec3(.80,.56,.40)):lin(vec3(.47,.31,.22)); s.wrap=.4; s.sheen=.15;
  if(s.uv.x>.5&&s.uv.x<2.7){ vec2 f=vec2((s.uv.x-1.5708)*sin(s.uv.y),s.uv.y-1.93); float w=max(fwidth(f.x),fwidth(f.y)),near0=smoothstep(.42,.12,w); w=max(w,.02); float mouth=smoothstep(w,-w,length(f/vec2(.26,.07+.20*glee))-1.)*smoothstep(0.,.3,glee+.15),eye=smoothstep(w,-w,length((vec2(abs(f.x)-.30,f.y+.46))/vec2(.085,.12))*.1-.1); s.c=mix(s.c,lin(vec3(.36,.10,.08)),mouth*near0); s.c=mix(s.c,lin(vec3(.10,.07,.06)),eye*near0); } }
 else if(m==63){ s.c*=.6+.9*hash(vec2(pkWho(s.bone),1.3)); s.wrap=.3; }
 else if(m==70&&night>.5){ vec3 d=normalize(s.p-eye); float az=atan(d.x,d.z); s.c=nightSky(d,.5,.030+.030*texture(noiseT,vec2(az*.16,.31)).b+.008*texture(noiseT,vec2(az*.9,.7)).b,.014+.026*texture(noiseT,vec2(az*.23+.4,.77)).b+.004*texture(noiseT,vec2(az*2.3,.2)).g); s.glow=1.; }
 else if(m==70){ vec3 d=normalize(s.p-eye); float h=max(d.y,0.),az=atan(d.x,d.z); vec3 c=mix(lin(vec3(.80,.90,.97)),lin(vec3(.36,.63,.92)),smoothstep(0.,.42,h)); c=mix(c,lin(vec3(.20,.45,.82)),smoothstep(.35,1.,h)); vec2 q=d.xz/(h+.16)*.055+vec2(time*.0006,.2); float f=texture(noiseT,q).b*.62+texture(noiseT,q*2.7+.3).b*.26+texture(noiseT,q*7.).g*.12,cl=smoothstep(.50,.70,f)*smoothstep(.015,.10,h); float sh=texture(noiseT,q+vec2(.010,.016)).b*.62+texture(noiseT,(q+vec2(.010,.016))*2.7+.3).b*.26+.06; vec3 cc=mix(lin(vec3(.99,.985,.97)),lin(vec3(.78,.84,.92)),smoothstep(-.02,.10,sh-f+.06)); c=mix(c,cc,cl*.92);
  float r1=.030+.030*texture(noiseT,vec2(az*.16,.31)).b+.008*texture(noiseT,vec2(az*.9,.7)).b,r2=.014+.026*texture(noiseT,vec2(az*.23+.4,.77)).b+.004*texture(noiseT,vec2(az*2.3,.2)).g,w=fwidth(d.y)+.0006; c=mix(c,lin(vec3(.55,.70,.80)),smoothstep(w,-w,d.y-r1)); c=mix(c,lin(vec3(.38,.57,.50)),smoothstep(w,-w,d.y-r2)); s.c=c; s.glow=1.; }
}
";
    }

    /// <summary>The picture on the big screen: line score, count, names and announcements. Drawn beside the game's own thread and only when something in it has changed.</summary>
    sealed class ParkBoard
    {
        const int W = 1536, H = 731; public int Tex; string shown = "", busy; volatile int[] done;
        /// <summary>Everything the picture depends on, copied so that the drawing thread works on its own data.</summary>
        sealed class Text { public string[] Club = new string[2], Full = new string[2]; public int[] C1 = new int[2], C2 = new int[2]; public string[][] Line = new string[2][]; public string[] R = new string[2], Hi = new string[2], E = new string[2]; public int Inning, Half, B, S, O, First; public bool[] On = new bool[3]; public string Batter, Avg, Hr, Pitcher, Era, Speed, Call, Clock; public bool Home, Over; }

        public static Font Face(float px, bool condensed)
        {
            foreach (string n in condensed ? new string[] { "Bahnschrift SemiBold Condensed", "Bahnschrift Condensed", "Arial Narrow", "Arial" } : new string[] { "Bahnschrift SemiBold", "Bahnschrift", "Segoe UI Semibold", "Arial" }) { try { using (FontFamily f = new FontFamily(n)) return new Font(f, px, f.IsStyleAvailable(FontStyle.Bold) && !n.Contains("Semi") ? FontStyle.Bold : f.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold, GraphicsUnit.Pixel); } catch (ArgumentException) { } }
            return new Font(FontFamily.GenericSansSerif, px, FontStyle.Bold, GraphicsUnit.Pixel);
        }
        public static int[] Pixels(Bitmap b) { int[] p = new int[b.Width * b.Height]; BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); Marshal.Copy(d.Scan0, p, 0, p.Length); b.UnlockBits(d); return p; }

        internal static string Or(string a, string b) { return string.IsNullOrEmpty(a) ? b : a; }
        internal static string At(int[] a, int i) { return a != null && i < a.Length && a[i] >= 0 ? a[i].ToString(CultureInfo.InvariantCulture) : ""; }

        /// <summary>Compares the game with the picture and has it drawn anew when needed. Cheap when nothing changed.</summary>
        public void Update(GameState g)
        {
            if (done != null) { int[] p = done; done = null; if (Tex == 0) Tex = Gl.Texture(W, H, p, true, false, true); else Gl.Refill(Tex, W, H, p); shown = busy; busy = null; }
            if (busy != null) return; string k = Key(g); if (k == shown) return; Text t = Copy(g); busy = k; if (Tex == 0) { try { done = Paint(t); } catch (Exception) { done = new int[W * H]; } Update(g); return; }
            ThreadPool.QueueUserWorkItem(delegate { try { done = Paint(t); } catch (Exception) { done = new int[W * H]; } });
        }
        static string Key(GameState g)
        {
            string s = g.Club[0] + "|" + g.Club[1] + "|" + g.ClubName[0] + "|" + g.ClubName[1] + "|" + g.Inning + "|" + g.Half + "|" + g.Balls + g.Strikes + g.Outs + "|" + g.Batter + "|" + g.BatterAvg + "|" + g.BatterHr + "|" + g.Pitcher + "|" + g.PitcherEra + "|" + g.Speed + "|" + g.Call + "|" + g.HomeRun + g.GameOver + g.On[0] + g.On[1] + g.On[2] + "|"; for (int i = 0; i < 2; i++) { s += g.Rgb1[i] + "," + g.Rgb2[i] + "," + g.Runs[i] + "," + g.Hits[i] + "," + g.Errors[i] + ":"; if (g.Line[i] != null) foreach (int r in g.Line[i]) s += r + ","; } return s;
        }
        static Text Copy(GameState g)
        {
            Text t = new Text(); int n = Math.Max(g.Line[0] == null ? 0 : g.Line[0].Length, g.Inning); t.First = Math.Max(0, n - 10); for (int i = 0; i < 2; i++) { t.Club[i] = Or(g.Club[i], i == 0 ? "VISITORS" : "HOME").Trim().ToUpperInvariant(); t.Full[i] = Or(g.ClubName[i], t.Club[i]).Trim().ToUpperInvariant(); t.C1[i] = g.Rgb1[i]; t.C2[i] = g.Rgb2[i]; if ((t.C1[i] | t.C2[i]) == 0) { t.C1[i] = i == 0 ? 0xC8433B : 0x26477F; t.C2[i] = 0xF1EEE6; } t.Line[i] = new string[10]; for (int k = 0; k < 10; k++) t.Line[i][k] = At(g.Line[i], k + t.First); t.R[i] = g.Runs[i].ToString(CultureInfo.InvariantCulture); t.Hi[i] = g.Hits[i].ToString(CultureInfo.InvariantCulture); t.E[i] = g.Errors[i].ToString(CultureInfo.InvariantCulture); }
            t.Inning = g.Inning; t.Half = g.Half; t.B = g.Balls; t.S = g.Strikes; t.O = g.Outs; for (int i = 0; i < 3; i++) t.On[i] = g.On[i]; t.Batter = Or(g.Batter, "").ToUpperInvariant(); t.Avg = Or(g.BatterAvg, ""); t.Hr = Or(g.BatterHr, ""); t.Pitcher = Or(g.Pitcher, "").ToUpperInvariant(); t.Era = Or(g.PitcherEra, ""); t.Speed = Or(g.Speed, "").Trim(); t.Call = Or(g.Call, "").Trim().ToUpperInvariant(); t.Home = g.HomeRun; t.Over = g.GameOver; return t;
        }

        static Color Rgb(int c) { return Color.FromArgb(c >> 16 & 255, c >> 8 & 255, c & 255); }
        static double Light(int c) { return ((c >> 16 & 255) * .3 + (c >> 8 & 255) * .59 + (c & 255) * .11) / 255; }
        /// <summary>Of a club's two colours the livelier one, for large areas.</summary>
        static Color Panel(int a, int b) { return Rgb(Vivid(b) > Vivid(a) + .1 || Light(a) > .82 ? b : a); }
        /// <summary>Letters on the cap colour: the shirt colour where it can be read, otherwise light or dark.</summary>
        static Color Ink2(int cap, int shirt) { return Math.Abs(Light(cap) - Light(shirt)) > .42 ? Rgb(shirt) : On(Rgb(cap)); }
        static double Vivid(int c) { int a = c >> 16 & 255, b = c >> 8 & 255, d = c & 255; return (Math.Max(a, Math.Max(b, d)) - Math.Min(a, Math.Min(b, d))) / 255.0; }
        static Color On(Color c) { return .3 * c.R + .59 * c.G + .11 * c.B > 150 ? Color.FromArgb(18, 24, 34) : Color.FromArgb(250, 250, 246); }

        internal static void Say(Graphics g, string s, float px, bool narrow, Color c, float x, float y, float w, float h, StringAlignment a)
        {
            if (s.Length == 0) return; using (StringFormat f = new StringFormat(StringFormat.GenericTypographic)) using (SolidBrush b = new SolidBrush(c)) { f.Alignment = StringAlignment.Near; f.LineAlignment = StringAlignment.Center; f.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip; Font t = Face(px, narrow); float l = g.MeasureString(s, t, 4000, f).Width; if (l > w) { t.Dispose(); t = Face(px * w / l * .99f, narrow); l = g.MeasureString(s, t, 4000, f).Width; } float up = t.Size * t.FontFamily.GetCellAscent(t.Style) / t.FontFamily.GetEmHeight(t.Style), tall = t.Size * .70f; f.LineAlignment = StringAlignment.Near; g.DrawString(s, t, b, new PointF(a == StringAlignment.Center ? x + (w - l) / 2 : a == StringAlignment.Far ? x + w - l : x, y + (h + tall) / 2 - up), f); t.Dispose(); }
        }
        internal static void Fill(Graphics g, Color c, float x, float y, float w, float h) { using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        static void Dot(Graphics g, bool on, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(on ? c : Color.FromArgb(38, 48, 64))) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }

        static int[] Paint(Text t)
        {
            using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(bmp)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; if (t.Home) Big(g, t, "HOME RUN!", true); else if (t.Over) Big(g, t, "FINAL", false); else Score(g, t); } int[] p = Pixels(bmp); return p; }
        }

        /// <summary>One announcement over the whole screen in the batting club's colours; pixels a little see-through are the ones the material sets in motion.</summary>
        static void Big(Graphics g, Text t, string s, bool moving)
        {
            int c = t.Half == 0 ? 0 : 1; if (!moving) { int a, b; c = int.TryParse(t.R[0], out a) && int.TryParse(t.R[1], out b) && a > b ? 0 : 1; } Color p = Panel(t.C1[c], t.C2[c]), q = On(p); int al = moving ? 200 : 255; Fill(g, Color.FromArgb(255, p), 0, 0, W, H); if (moving) { g.CompositingMode = CompositingMode.SourceCopy; using (SolidBrush b = new SolidBrush(Color.FromArgb(al, Mix(p, Color.White, .16f)))) for (int i = -8; i < 24; i += 2) g.FillPolygon(b, new PointF[] { new PointF(i * 96, H), new PointF(i * 96 + 96, H), new PointF(i * 96 + 96 + 360, 0), new PointF(i * 96 + 360, 0) }); g.CompositingMode = CompositingMode.SourceOver; }
            Fill(g, Color.FromArgb(14, 20, 32), 0, 0, W, 96); Say(g, t.Full[c], 74, false, Color.White, 40, 4, W - 80, 90, StringAlignment.Center); Say(g, s, 330, true, q, 40, 120, W - 80, 400, StringAlignment.Center); Fill(g, Color.FromArgb(14, 20, 32), 0, H - 176, W, 176); for (int i = 0; i < 2; i++) { float x = i * W / 2f; Fill(g, Rgb(t.C1[i]), x + 40, H - 146, 424, 116); Fill(g, Rgb(t.C2[i]), x + 464, H - 146, 16, 116); Say(g, t.Club[i], 92, true, Ink2(t.C1[i], t.C2[i]), x + 56, H - 146, 392, 116, StringAlignment.Center); Say(g, t.R[i], 128, false, Color.White, x + 490, H - 152, 230, 130, StringAlignment.Center); }
        }
        static Color Mix(Color a, Color b, float k) { return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k)); }

        static void Score(Graphics g, Text t)
        {
            Color ink = Color.FromArgb(244, 246, 250), dim = Color.FromArgb(142, 158, 184), gold = Color.FromArgb(255, 204, 64); using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(18, 30, 54), Color.FromArgb(8, 13, 26), 90f)) g.FillRectangle(b, 0, 0, W, H);
            // line score
            const float x0 = 356, cw = 77, rx = 1142, rw = 124; for (int i = 0; i < 10; i++) { bool now = i + t.First + 1 == t.Inning; Say(g, (i + t.First + 1).ToString(CultureInfo.InvariantCulture), 56, true, now ? gold : dim, x0 + i * cw, 14, cw, 70, StringAlignment.Center); } string[] h = { "R", "H", "E" }; for (int i = 0; i < 3; i++) Say(g, h[i], 56, false, dim, rx + i * rw, 14, rw, 70, StringAlignment.Center);
            for (int i = 0; i < 2; i++)
            {
                float y = 90 + i * 150; Fill(g, Color.FromArgb(26, 40, 68), 0, y, W, 138); Fill(g, Rgb(t.C1[i]), 0, y, 326, 138); Fill(g, Rgb(t.C2[i]), 326, y, 18, 138); Say(g, t.Club[i], 108, true, Ink2(t.C1[i], t.C2[i]), 18, y, 290, 138, StringAlignment.Center);
                for (int k = 0; k < 10; k++) Say(g, t.Line[i][k], 88, true, ink, x0 + k * cw, y, cw, 138, StringAlignment.Center); Say(g, t.R[i], 116, true, gold, rx, y, rw, 138, StringAlignment.Center); Say(g, t.Hi[i], 100, true, ink, rx + rw, y, rw, 138, StringAlignment.Center); Say(g, t.E[i], 100, true, ink, rx + 2 * rw, y, rw, 138, StringAlignment.Center);
            }
            Fill(g, Color.FromArgb(70, 92, 130), rx - 8, 90, 4, 288);
            // count, bases, names or an announcement
            float yy = 404; string[] n = { "BALL", "STRIKE", "OUT" }; int[] v = { t.B, t.S, t.O }, most = { 3, 2, 2 }; Color[] cs = { Color.FromArgb(88, 214, 110), Color.FromArgb(255, 204, 64), Color.FromArgb(240, 84, 70) }; for (int i = 0; i < 3; i++) { Say(g, n[i], 66, true, ink, 36, yy + i * 98, 190, 90, StringAlignment.Near); for (int k = 0; k < most[i]; k++) Dot(g, v[i] > k, cs[i], 268 + k * 74, yy + 46 + i * 98, 27); }
            Fill(g, Color.FromArgb(48, 66, 98), 498, yy, 3, 290); PointF[] at = { new PointF(744, 566), new PointF(650, 472), new PointF(556, 566) }; for (int i = 0; i < 3; i++) using (SolidBrush b = new SolidBrush(t.On[i] ? gold : Color.FromArgb(38, 50, 72))) { float q = 62; g.FillPolygon(b, new PointF[] { new PointF(at[i].X, at[i].Y - q), new PointF(at[i].X + q, at[i].Y), new PointF(at[i].X, at[i].Y + q), new PointF(at[i].X - q, at[i].Y) }); }
            Say(g, t.Inning > 0 ? (t.Half == 0 ? "TOP " : "BOTTOM ") + t.Inning : "", 50, true, dim, 520, 634, 260, 66, StringAlignment.Center); Fill(g, Color.FromArgb(48, 66, 98), 826, yy, 3, 290);
            const float X = 862, Wd = W - X - 36; if (t.Call.Length > 0) { Color c = t.Call.StartsWith("STR") ? cs[1] : t.Call.StartsWith("OUT") ? cs[2] : t.Call.StartsWith("BALL") || t.Call.StartsWith("SAFE") || t.Call.StartsWith("WALK") ? cs[0] : ink; Say(g, t.Call, 220, true, c, X, yy + (t.Speed.Length > 0 ? 0 : 30), Wd, 210, StringAlignment.Center); if (t.Speed.Length > 0) Say(g, t.Speed, 84, true, ink, X, yy + 200, Wd, 90, StringAlignment.Center); }
            else if (t.Batter.Length > 0 || t.Pitcher.Length > 0) { Say(g, "AT BAT", 42, true, dim, X, yy, 300, 50, StringAlignment.Near); Say(g, t.Batter, 100, true, ink, X, yy + 40, Wd * .66f, 104, StringAlignment.Near); Say(g, t.Avg, 78, true, gold, X + Wd * .68f, yy + 42, Wd * .32f, 104, StringAlignment.Far); Say(g, "PITCHER", 42, true, dim, X, yy + 150, 300, 50, StringAlignment.Near); Say(g, t.Pitcher, 100, true, ink, X, yy + 190, Wd * .66f, 104, StringAlignment.Near); Say(g, t.Era, 78, true, gold, X + Wd * .68f, yy + 192, Wd * .32f, 104, StringAlignment.Far); }
            else { Say(g, t.Speed.Length > 0 ? t.Speed : "PLAY BALL!", 170, true, ink, X, yy + 40, Wd, 200, StringAlignment.Center); }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Threading;
using RbiSeason.Game;

namespace RbiSeason.App
{
    /// <summary>
    /// Fenway Park as it stood in 1987, in feet, on the lines and heights of Game/Fenway.cs, where the cartridge's balls bounce and land: the green wall with its scoreboard and the net on top, the flagpole in the corner,
    /// the bleachers with the one red seat, the bullpens, Pesky's Pole, and roofed stands along the foul lines. People, sky and electronic board are those of the other park.
    /// Materials: 64 ground, 65 bullpens, 66 streets, 67 green canvas, 71 sheet metal, 72 painted numbers, 73 scoreboard, 74 net, 75 roof, 76 brick with windows, 77 office tower, 78 flag, 79 square sign.
    /// </summary>
    sealed partial class FenwayPark : Ballpark
    {
        // ------------------------------------------------------------------ measures

        const double FX = Sight.FeetX, FZ = Sight.FeetZ, High = .6682, Rise = .5 * High / FZ;
        const double Tall = Fenway.MonsterHigh * High, Middle = Fenway.CentreHigh * High, PenTop = Fenway.PenHigh * High, RightTop = Fenway.RightHigh * High, Deep = Fenway.PenDeep * FZ, NetUp = Fenway.NetHigh * High, NetOut = Fenway.NetHigh / 2.0 * FZ;
        static Vec P(double x, double y) { return new Vec((x - Sight.HomeX) * FX, 0, (y - Sight.HomeY) * FZ); }
        /// <summary>Corners of the outfield wall: 0 left field corner, 1 end of the Monster, 2 and 3 the Triangle, 4 end of the bullpens, 5-7 the right field curve, 8 Pesky's Pole. Bend: where the foul wall turns to that pole.</summary>
        static readonly Vec[] W = Corners(); static readonly Vec Bend = P(628, 180);
        static Vec[] Corners() { Vec[] v = new Vec[Fenway.Wall.Length]; for (int i = 0; i < v.Length; i++) v[i] = P(Fenway.Wall[i].X, Fenway.Wall[i].Y); return v; }
        static double Px(double x) { return x / FX + Sight.HomeX; }
        public static double BackAt(double x) { return (Fenway.Back(Px(x)) - Sight.HomeY) * FZ; }
        static double FrontAt(double x) { return (Fenway.Front(Px(x)) - Sight.HomeY) * FZ; }
        public static double HighAt(double x) { return Fenway.High(Px(x)) * High; }
        /// <summary>How far a place lies behind the low wall beside the field or behind home, in feet; less than 0: on the field.</summary>
        public static double Outside(Vec p)
        {
            if (p.X > 0 && p.Z > Bend.Z) { Vec n = Norm(Bend, W[8]); return Vec.Dot(p - Bend, n); } return Math.Max(Vec.Dot(new Vec(Math.Abs(p.X) - SideX, 0, p.Z - SideZ), SideOut), SideZ - p.Z);
        }
        /// <summary>Is this the brown track along the walls?</summary>
        public static bool Track(Vec p)
        {
            for (int i = 0; i + 1 < W.Length; i++) if (Off(p.X, p.Z, W[i].X, W[i].Z, W[i + 1].X, W[i + 1].Z) < 13) return true; double x = p.X, z = p.Z;
            return Off(x, z, W[8].X, W[8].Z, Bend.X, Bend.Z) < 8.5 || Off(x, z, Bend.X, Bend.Z, SideX, SideZ) < 8.5 || Off(x, z, W[0].X, W[0].Z, -SideX, SideZ) < 8.5 || Off(x, z, -SideX, SideZ, SideX, SideZ) < 8.5;
        }

        // The Monster: Md along it to the right, Mn towards the field, Ml its length from corner to corner. On the left it goes on behind the stands.
        static readonly Vec Md = (W[1] - W[0]).Unit, Mn = new Vec(Md.Z, 0, -Md.X); static readonly double Ml = (W[1] - W[0]).Length; const double Hidden = 88;
        /// <summary>A point on the Monster: feet from the left field corner, height, distance in front of it.</summary>
        static Vec M(double s, double y, double off) { return W[0] + Md * s + Mn * off + new Vec(0, y, 0); }
        const double Board0 = 91, Board1 = 191, BoardLow = 3.5, BoardTop = 19.9;          // the scoreboard in it

        // Bleachers: rows repeat the centre field wall and the back wall of the bullpens; both lines meet in a valley behind the Triangle.
        static readonly double Kc = (W[2].Z - W[1].Z) / (W[2].X - W[1].X), Kp = (W[4].Z - W[3].Z) / (W[4].X - W[3].X);
        static double LineC(double x) { return W[1].Z + Kc * (x - W[1].X); }
        static double LineP(double x) { return W[3].Z + Deep + Kp * (x - W[3].X); }
        static readonly double Valley = (W[3].Z + Deep - Kp * W[3].X - W[1].Z + Kc * W[1].X) / (Kc - Kp);
        const double Pitch = 4.4, First = 1.5, EyeX = 17; const int RowsC = 12, RowsP = 17;
        /// <summary>Left end of a row of the centre field bleachers: Lansdowne Street cuts them off.</summary>
        static double Cut(double d) { return Math.Max(W[1].X + .6, W[1].X + (d - 3) / 1.105); }

        // Electronic board over the bleachers.
        new const double BoardW = 58, BoardH = 27.6; new static readonly Vec BoardAt = new Vec(15, 52.4, 373);
        /// <summary>One o'clock in the afternoon: the sun stands behind home plate towards first base, so that it shines on the green wall.</summary>
        public new static readonly Vec SunAt = new Vec(.36, .80, -.46);
        /// <summary>Between the innings: the electronic board over the bleachers, the flag, and the end of the Monster. e: 0 at the beginning, 1 later, a little closer. The left edge of the picture always lies just before the league's part of the scoreboard, so that no word of it is cut.</summary>
        public static Lens BoardLens(double e, double aspect)
        {
            const double tan = .34; Vec eye = new Vec(24 - 10 * e, 36, 108 + 24 * e), left = M(Board0 + (Board1 - Board0) * 1364 / 2048 - .4, 0, 0) - eye; double way = Math.Atan2(left.X, left.Z) + Math.Atan(tan * aspect); return Sight.From(eye, eye + new Vec(Math.Sin(way), -.033, Math.Cos(way)) * 240, tan, aspect, new Vec(0, 0, 310), 170);
        }

        // ------------------------------------------------------------------ all together

        readonly Model ground, bases, still, thin, painted, net, sky, screen, flags; readonly int map, digits; readonly WallBoard wall = new WallBoard(); readonly Shape cloth = new Shape(), paint; double waved = -1; static readonly Vec Red = RedSeat();
        static Vec RedSeat() { double x = 112, d = First + 13 * Pitch; return new Vec(x, Middle - .9 + d * Rise, LineP(x) + d); }

        public FenwayPark(Render render) : base(render, true)
        {
            map = MakeMap(); digits = MakeDigits(); ground = Ground(); bases = Bases(); Shape g = new Shape(), t = new Shape(), s = new Shape(); paint = new Shape(); Monster(g, t); Walls(g); Pens(g); Bleachers(g); Stands(g, t); Screen(g, s); Towers(g, t); City(g); Outskirts(t); still = g.Done(); thin = t.Done(); screen = s.Done(); painted = paint.Done(); Net(mesh); net = new Model(mesh); sky = Sky(); flags = new Model(cloth);
            foreach (Block q in crowd.Values) if (q.Tree) q.Near = q.Far = tree.Done().At(q.At.ToArray());
        }

        public override void Add(Shot s, GameState g)
        {
            r.Tex[4] = map; r.Tex[5] = digits; Lens l = s.Lens; Still(s, ground, false); Still(s, bases, true); if (l.Parallel || l.Reach < 50) return;
            sign.Update(g); r.Tex[6] = sign.Tex; wall.Update(g); r.Tex[9] = wall.Tex; Colours(g); Crowd.Mood(s, g); bool fromAbove = l.Look.Unit.Y < -.3f; Still(s, still, true); foreach (Part q in town) if (Seen(l.Clip, q.Lo, q.Hi)) Still(s, q.Model, true); Still(s, thin, false); Still(s, screen, false); if (!fromAbove) Still(s, sky, false); Wave(g); Still(s, flags, true); Sag(); foreach (Model q in new Model[] { painted, net }) { Item n = new Item(q); n.Net = true; n.Shadow = false; s.Items.Add(n); }
            foreach (Block b in crowd.Values) if (Seen(l.Clip, b.Lo, b.Hi)) { Vec c = (b.Lo + b.Hi) * .5; bool close = fromAbove || (c - l.Eye).Length < 190; Item i = new Item(b.Tree || close ? b.Near : b.Far); i.Shadow = fromAbove; i.Cast = b.Far; s.Items.Add(i); if (g.Party > 0 && b.Holders > 0) { i = new Item(b.Things); i.Shadow = fromAbove; s.Items.Add(i); } }
        }
        /// <summary>Boston's people are at home here: one in sixteen is for the visitors.</summary>
        protected override int Side(Block b, int i) { return (b.Who[i] >> 20 & 15) == 0 ? 0 : 1; }

        // ------------------------------------------------------------------ ground

        static Model Ground()
        {
            Shape g = new Shape(); g.Ink(0xFFFFFF, 64); List<double> x = new List<double>(); foreach (Vec v in W) x.Add(v.X); x.Add(-SideX); x.Add(SideX); x.Add(Bend.X); x.Add(0); x.Sort(); const int N = 6; Vec up = new Vec(0, 1, 0);
            for (int i = 0; i + 1 < x.Count; i++) { double x0 = x[i], x1 = x[i + 1]; if (x1 - x0 < .01) continue; Vec a = new Vec(x0, 0, FrontAt(x0) - .3), b = new Vec(x1, 0, FrontAt(x1) - .3), c = new Vec(x1, 0, BackAt(x1) + .3), d = new Vec(x0, 0, BackAt(x0) + .3); for (int k = 0; k < N; k++) g.Quad(Vec.Mix(a, d, k / (double)N), Vec.Mix(b, c, k / (double)N), Vec.Mix(b, c, (k + 1) / (double)N), Vec.Mix(a, d, (k + 1) / (double)N), up); }
            return g.Done();
        }
        /// <summary>Plan of the ground like that of the other park, but the two halves differ: red distance to the nearest wall (48 ft = 255), green worn grass, blue footprints, alpha outfield (255) or foul wall (0).</summary>
        static int MakeMap()
        {
            const int N = 512; int[] t = new int[N * N]; List<Vec> p = new List<Vec>(W); p.Add(Bend); p.Add(new Vec(SideX, 0, SideZ)); p.Add(new Vec(-SideX, 0, SideZ)); p.Add(W[0]);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    double wx = x + .5 - 256, wz = y + .5 - 128, ax = Math.Abs(wx), far = 1e9, side = 1e9; for (int i = 0; i + 1 < p.Count; i++) { double e = Off(wx, wz, p[i].X, p[i].Z, p[i + 1].X, p[i + 1].Z); if (i < W.Length - 1) far = Math.Min(far, e); else side = Math.Min(side, e); } double best = Math.Min(far, side), of = .5 + (side - far) / 24;
                    double worn = Spot(wx, wz, 0, 268, 15, 11) * .7 + Spot(wx, wz, -92, 186, 13, 11) * .7 + Spot(wx, wz, 101, 205, 14, 11) * .7 + Spot(ax, wz, 0, 52, 7, 5) * .8 + Spot(ax, wz, 74, -8, 9, 16) * .8 + Spot(ax, wz, 30, 165, 13, 6) * .35 + Spot(ax, wz, 90, 118, 12, 7) * .35 + Spot(ax, wz, 0, 15, 9, 4) * .5;
                    double feet = Spot(ax, wz, 63.64, 63.64, 9, 9) + Spot(ax, wz, 0, 127.28, 9, 9) + Spot(ax, wz, 3.6, -.5, 5, 7) + Spot(ax, wz, 0, -9, 5, 6) + Spot(ax, wz, 0, 61, 5, 6) + Spot(ax, wz, 38, 128, 12, 9) * .8 + Spot(ax, wz, 76, 88, 10, 10) * .8;
                    t[y * N + x] = By(of) << 24 | By(best / 48) << 16 | By(worn) << 8 | By(feet);
                }
            return Gl.Texture(N, N, t, true, false, true);
        }

        // ------------------------------------------------------------------ walls

        const int Green = 0x3B6E54, GreenDark = 0x2B5542, White = 0xEDEEE6, Brick = 0xA85A44, Steel = 0x6E7F78;
        static readonly Vec Up = new Vec(0, 1, 0);

        /// <summary>A board of any direction: middle, three half edges.</summary>
        static void Slab(Shape g, Vec c, Vec x, Vec y, Vec z)
        {
            foreach (int k in new int[] { -1, 1 }) { Vec a = x * k, b = y * k, d = z * k; g.Quad(c + a - y - z, c + a + y - z, c + a + y + z, c + a - y + z, a.Unit); g.Quad(c + b - x - z, c + b + x - z, c + b + x + z, c + b - x + z, b.Unit); g.Quad(c + d - x - y, c + d + x - y, c + d + x + y, c + d - x + y, d.Unit); }
        }
        /// <summary>One of the painted numbers (see MakeDigits), its middle on a wall; along: to the reader's right; w: width of the field it stands in, twice its height.</summary>
        void Number(int cell, Vec mid, Vec along, double w, int rgb)
        {
            Vec n = new Vec(along.Z, 0, -along.X), x = along * (w / 2), y = Up * (w / 4), c = mid + n * .14; double u0 = cell % 4 / 4.0, u1 = u0 + .25, v0 = cell / 4 / 2.0, v1 = v0 + .5; Shape g = paint; g.Ink(rgb, 72); g.Vertex(c - x - y, n, u0, v1); g.Vertex(c + x - y, n, u1, v1); g.Vertex(c + x + y, n, u1, v0); g.Vertex(c - x - y, n, u0, v1); g.Vertex(c + x + y, n, u1, v0); g.Vertex(c - x + y, n, u0, v0);
        }
        /// <summary>A wall of sheet metal with a cap; a to b from left to right, seen from the field.</summary>
        static void Sheet(Shape g, Vec a, Vec b, double low, double h, double thick, double run)
        {
            Vec n = Norm(a, b), t = Up * h, o = n * .22, k = n * -thick, d = Up * .5; g.Ink(Green, 71); Fence(g, a, b, low, h, h, n, run); g.Ink(GreenDark, 47); g.Quad(a + t - d + o, b + t - d + o, b + t + o, a + t + o, n); g.Quad(a + t + o, b + t + o, b + t + k, a + t + k, Up); g.Quad(a + t - d, b + t - d, b + t - d + o, a + t - d + o, -Up); g.Quad(a + k + Up * low, b + k + Up * low, b + k + t, a + k + t, -n);
        }

        void Monster(Shape g, Shape thin)
        {
            Vec a = M(-Hidden, 0, 0), b = W[1]; Sheet(g, a, b, 0, Tall, 3.4, -Hidden + 90); g.Ink(GreenDark, 71); g.Quad(b, b - Mn * 3.4, b - Mn * 3.4 + Up * Tall, b + Up * Tall, Md);
            // padding at the foot
            g.Ink(0x2F5B47, 45); Fence(g, M(-Hidden, 0, .35), M(Ml, 0, .35), 0, 3.0, 3.0, Mn, 0); g.Ink(0x36664F, 47); g.Quad(M(-Hidden, 3, .35), M(Ml, 3, .35), M(Ml, 3.1, 0), M(-Hidden, 3.1, 0), Up);
            // yellow line at the right end, the pole on the left
            g.Ink(Yellow, 47); g.Quad(M(Ml - .95, 3.1, .08), M(Ml - .1, 3.1, .08), M(Ml - .1, Tall, .08), M(Ml - .95, Tall, .08), Mn); double pole = (Fenway.LeftPole - Fenway.Wall[0].X) * FX / Md.X; thin.Ink(0xF7CB2B, 47); Beam(thin, M(pole, 0, .3), M(pole, Tall + 34, .3), .42, 8); Beam(thin, M(pole + 3, 16, .3), M(pole + 3, Tall + 33, .3), .15, 5); for (int k = 0; k <= 12; k++) Beam(thin, M(pole, 16 + k * 4.95, .3), M(pole + 3, 16 + k * 4.95, .3), .13, 5);
            Number(0, M(pole + 13, 7.0, 0), Md, 10.6, White); Number(1, M(Ml - 7.4, 6.8, 0), Md, 10.6, White);
            // scoreboard
            double s0 = Board0, s1 = Board1; const double o = .5; g.Ink(GreenDark, 47); g.Quad(M(s0 - .6, BoardTop + .6, 0), M(s1 + .6, BoardTop + .6, 0), M(s1 + .6, BoardTop + .6, o + .15), M(s0 - .6, BoardTop + .6, o + .15), Up); g.Quad(M(s0 - .6, BoardLow - .4, o), M(s1 + .6, BoardLow - .4, o), M(s1 + .6, BoardTop + .6, o), M(s0 - .6, BoardTop + .6, o), Mn);
            foreach (int k in new int[] { 0, 1 }) { double s = k == 0 ? s0 - .6 : s1 + .6; g.Quad(M(s, BoardLow - .4, 0), M(s, BoardLow - .4, o), M(s, BoardTop + .6, o), M(s, BoardTop + .6, 0), Md * (k * 2 - 1)); }
            g.Ink(0xFFFFFF, 73); Vec p = M(s0, BoardLow, o + .06), q = M(s1, BoardLow, o + .06), h = Up * (BoardTop - BoardLow); g.Vertex(p, Mn, 0, 1); g.Vertex(q, Mn, 1, 1); g.Vertex(q + h, Mn, 1, 0); g.Vertex(p, Mn, 0, 1); g.Vertex(q + h, Mn, 1, 0); g.Vertex(p + h, Mn, 0, 0);
            // the ladder from its upper left corner to the top, for the man who takes the balls out of the net
            thin.Ink(0x9FB3A6, 47); foreach (double s in new double[] { s0 + .6, s0 + 2.7 }) Beam(thin, M(s, BoardTop + .6, .55), M(s, Tall + .2, .55), .13, 5); for (double y = BoardTop + 1.8; y < Tall; y += 1.5) Beam(thin, M(s0 + .6, y, .55), M(s0 + 2.7, y, .55), .09, 4);
            // posts and ropes of the net
            thin.Ink(GreenDark, 47); for (double s = -Hidden; s <= Ml + .1; s += (Ml + Hidden) / 18) Beam(thin, M(s, Tall, -.5), M(s, Tall, -.5) + NetWay, .22, 6); thin.Ink(0xE9ECE4, 47); Beam(thin, M(-Hidden, Tall, -.2) + NetWay, M(Ml, Tall, -.2) + NetWay, .14, 5);
        }

        /// <summary>Everything else that closes the field: centre field wall, low fences, foul walls and dugouts.</summary>
        void Walls(Shape g)
        {
            double run = 0; for (int i = 1; i < 3; i++) { Sheet(g, W[i], W[i + 1], 0, Middle, 1.2, run); run += (W[i + 1] - W[i]).Length; } g.Ink(Green, 47); Beam(g, W[3] + new Vec(.2, 0, .5), W[3] + new Vec(.2, Middle + .5, .5), 1.05, 14); Disc(g, W[3] + new Vec(.2, Middle + .5, .5), 1.05, GreenDark); Vec d = (W[2] - W[1]).Unit; Number(2, On(0, 8.4), d, 15, White); Number(3, On(53.5, 8.4), d, 15, White); d = (W[4] - W[3]).Unit; Number(4, Vec.Mix(W[3], W[4], .30) + Up * 3.6, d, 9.6, White);
            for (int i = 3; i < 8; i++) Low(g, W[i], W[i + 1], i == 3 ? PenTop : RightTop, i == 3 ? PenTop : RightTop, i * 100);
            Low(g, W[8], Bend, RightTop, 2.67, 0); for (int s = -1; s <= 1; s += 2)
            {
                Vec a = new Vec(s * SideX, 0, SideZ), dir = new Vec(s * SideDir.X, 0, SideDir.Z), o = new Vec(s * SideOut.X, 0, SideOut.Z), e0 = s < 0 ? W[0] : Bend; for (int k = 0; k < 8; k++) { Vec p = Vec.Mix(a, e0, k / 8.0), q = Vec.Mix(a, e0, (k + 1) / 8.0); if (s > 0) Low(g, q, p, 2.67, 2.67, k * 32); else Low(g, p, q, 2.67, 2.67, k * 32); }
                Vec c = a + dir * 62 + o * 1.2, e = a + dir * 114 + o * 1.2, back = o * 9.5, h = new Vec(0, 2.95, 0), t = new Vec(0, .5, 0); g.Ink(0x24513D, 55); g.Quad(c + h + t, e + h + t, e + h + t + back, c + h + t + back, Up); g.Ink(0xDCDDD2, 47); g.Quad(c + h, e + h, e + h + t, c + h + t, -o); g.Quad(c + h, c + h + back, c + h + t + back, c + h + t, -dir); g.Quad(e + h, e + h + back, e + h + t + back, e + h + t, dir); g.Ink(0x1B2620, 55); g.Quad(c - o * 1.1, e - o * 1.1, e - o * 1.1 + h, c - o * 1.1 + h, -o);
                for (int k = 0; k <= 6; k++) { Vec q = c + dir * (k * 8.66) + h + t + Up * .03; g.Ink(0x2F634B, 55); g.Quad(q - dir * .2, q + dir * .2, q + dir * .2 + back, q - dir * .2 + back, Up); }
            }
            for (int k = 0; k < 3; k++) Low(g, new Vec(SideX - (k + 1) * 30.6, 0, SideZ), new Vec(SideX - k * 30.6, 0, SideZ), 2.67, 2.67, k * 30.6);
            // Pesky's Pole, and the number beside it on a plate that looks to home plate
            Vec f = W[8], w = new Vec(.707, 0, -.707); g.Ink(0xF7CB2B, 47); Beam(g, f, f + Up * 46, .42, 8); g.Ball(f + Up * 46, .6, .6, .6, 5); g.Ink(Green, 47); Vec at = f + w * 5.2 + Up * (RightTop + 2.3); Slab(g, at, w * 4.4, Up * 2.1, new Vec(.707, 0, .707) * .15); Number(5, at - new Vec(.707, 0, .707) * .1, w, 9, White);
        }
        static Vec On(double x, double y) { return new Vec(x, y, LineC(x)); }
        /// <summary>Low padded wall with a rail, a to b from left to right for somebody on the field (or anywhere: it is closed on both sides).</summary>
        static void Low(Shape g, Vec a, Vec b, double ha, double hb, double run)
        {
            Vec n = Norm(a, b), mid = (a + b) * .5; if (Vec.Dot(n, new Vec(0, 0, 100) - mid) < 0) n = -n; Vec p = a + Up * ha, q = b + Up * hb, d = Up * .32, k = n * -.8, o = n * .1; g.Ink(0x34644D, 45); Fence(g, a, b, 0, ha - .3, hb - .3, n, run); g.Ink(0x4C8A6A, 47); g.Quad(p - d + o, q - d + o, q + o, p + o, n); g.Quad(p + o, q + o, q + k, p + k, Up); g.Ink(GreenDark, 47); g.Quad(a + k, b + k, q + k, p + k, -n);
        }

        void Pens(Shape g)
        {
            Vec a = W[3], b = W[4], back = new Vec(0, 0, Deep), d = (b - a).Unit, n = Norm(a, b), f = Up * .45; double l = (b - a).Length; if (n.Z > 0) n = -n;
            g.Ink(0xFFFFFF, 65); Vec[] c = { a + f, b + f, b + f + back, a + f + back }; double[] u = { 0, l, l, 0 }, v = { 0, 0, Deep, Deep }; foreach (int k in new int[] { 0, 1, 2, 0, 2, 3 }) g.Vertex(c[k], Up, u[k], v[k]);
            Sheet(g, a + back, b + back, 0, Middle, 1.2, 40); g.Ink(Green, 71); g.Quad(a, a + back, a + back + Up * Middle, a + Up * Middle, new Vec(1, 0, 0)); { Vec o = new Vec(.35, 0, 0), p = b + o + Up * 8.4, q = b + o + back + Up * 13.6; g.Ink(Green, 47); foreach (int k in new int[] { -1, 1 }) g.Quad(b + o + o * k, b + o * (1 + k) + back, q + o * k, p + o * k, new Vec(k, 0, 0)); g.Quad(b, b + o * 2, p + o, p - o, new Vec(0, 0, -1)); g.Ink(0x5E9A79, 47); Slab(g, (p + q) * .5 + Up * .2, o * 1.5, Up * .24, (q - p) * .5 + new Vec(0, .05, .15)); }
            // between the two bullpens; benches at the back wall with the men who wait for their call; rubbers and plates
            Vec m = Vec.Mix(a, b, .5); g.Ink(0x34644D, 47); Slab(g, m + back * .5 + Up * 2.9, new Vec(.3, 0, 0), Up * 2.9, back * .5); foreach (double t in new double[] { .25, .75 })
            {
                Vec p = Vec.Mix(a, b, t) + back + n * 1.7; g.Ink(0x7A5A3C, 47); Slab(g, p + Up * 1.75, d * 9, Up * .14, n * .75); foreach (int k in new int[] { -1, 1 }) Slab(g, p + d * (k * 7.5) + Up * 1.1, d * .2, Up * .65, n * .6);
            }
            g.Ink(White, 47); foreach (double t in new double[] { .10, .42, .58, .90 }) Slab(g, a + d * (l * t) + back * .585 + f, d * (t < .2 || t > .8 ? .25 : .7), Up * .05, n * (t < .2 || t > .8 ? 1.0 : .7));
        }
        /// <summary>Places of the two bullpens' men: pen 0 the visitors', 1 the home club's; man 0 on the bench, 1 on the mound. look: the way he faces.</summary>
        public static Vec PenAt(int pen, int man, out Vec look)
        {
            Vec a = W[3], b = W[4], back = new Vec(0, 0, Deep), d = (b - a).Unit, n = Norm(a, b); if (n.Z > 0) n = -n; double side = pen == 0 ? 1 : -1; if (man == 0) { look = (n + d * (side * .12)).Unit; return Vec.Mix(a, b, pen == 0 ? .25 : .75) + back + n * 1.75 + d * (side * -2.5) + Up * .45; }
            look = (d * side + n * .75).Unit; return Vec.Mix(a, b, pen == 0 ? .10 : .90) + back * .62 + Up * .5;
        }

        // ------------------------------------------------------------------ bleachers

        /// <summary>One step of a stand with what people sit on: 0 bench without a back, 1 red chairs, 2 blue wooden chairs, 3 only the step, 4 green canvas.</summary>
        static void Tier(Shape g, Vec a, Vec b, Vec c, Vec d, double drop, Vec n, double run, int kind)
        {
            double l = (b - a).Length; Vec h = Up * drop; if (kind == 4) { g.Ink(0x2A5741, 67); g.Quad(a - h, b - h, b, a, n); Fl(g, a, b, c, d, run, l); return; }
            g.Ink(Dim(0xB4B2A9), 44); g.Quad(a - h, b - h, b, a, n); Fl(g, a, b, c, d, run, l); if (kind == 3) return; Vec s0 = Vec.Mix(a, d, .34), s1 = Vec.Mix(b, c, .34), k0 = Vec.Mix(a, d, .62), k1 = Vec.Mix(b, c, .62), u = Up * 1.15, t = Up * 2.35;
            if (kind == 0) { g.Ink(0x2F6D62, 47); g.Quad(s0 + u, s1 + u, k1 + u, k0 + u, Up); g.Quad(s0 + u - Up * .3, s1 + u - Up * .3, s1 + u, s0 + u, n); return; }
            g.Ink(Dim(kind == 1 ? 0xB8302F : 0x2B4C82), 48); Strip(g, s0 + u, s1 + u, k1 + u, k0 + u, Up, run, l); Strip(g, k0 + u, k1 + u, k1 + t - n * .25, k0 + t - n * .25, n, run, l);
        }
        const double Man = 1.22;

        void Bleachers(Shape g)
        {
            for (int row = 0; row < RowsP; row++)
            {
                double d = First + row * Pitch, y = Middle - .9 + d * Rise - (row == 0 ? .5 : 0); List<double[]> part = new List<double[]>(); bool split = d < W[2].Z - LineP(W[2].X);       // split: this row runs through the field for a few feet behind the Triangle's corner and leaves them out
               
                if (row < RowsC) { double x0 = Cut(d), x1 = Valley; if (x0 < -EyeX) part.Add(new double[] { x0, -EyeX, 0, 0 }); if (x0 < EyeX) part.Add(new double[] { Math.Max(x0, -EyeX), EyeX, 0, 4 }); part.Add(new double[] { Math.Max(x0, EyeX), x1, 0, 0 }); }
                if (split) { part.Add(new double[] { Valley, Valley + d / (Kc - Kp), 1, 4 }); double kt = (W[3].Z - W[2].Z) / (W[3].X - W[2].X); part.Add(new double[] { (W[2].Z - kt * W[2].X - LineP(0) - d) / (Kp - kt) + .8, W[4].X, 1, 0 }); } else part.Add(new double[] { Valley, W[4].X, 1, 0 });
                foreach (double[] q in part)
                {
                    bool pen = q[2] > 0; Vec n = (pen ? new Vec(Kp, 0, -1) : new Vec(Kc, 0, -1)).Unit; int cuts = Math.Max(1, (int)Math.Ceiling((q[1] - q[0]) / 9)); double run = pen ? (q[0] - Valley) * 1.29 : (q[0] + 200) * 1.03; if (q[1] - q[0] < .4) continue;
                    for (int i = 0; i < cuts; i++)
                    {
                        double x0 = q[0] + (q[1] - q[0]) * i / cuts, x1 = q[0] + (q[1] - q[0]) * (i + 1) / cuts; Vec a = new Vec(x0, y, (pen ? LineP(x0) : LineC(x0)) + d), b = new Vec(x1, y, (pen ? LineP(x1) : LineC(x1)) + d), e = new Vec(0, 0, Pitch); Tier(g, a, b, b + e, a + e, row == 0 ? 1.2 : Pitch * Rise, n, run, (int)q[3]); double l = (b - a).Length;
                        if (q[3] == 0) for (double t = Seat1(run); t < l; t += 2.45) { double u = (run + t) % 34; if (u < 3.2 || rnd.NextDouble() > .93) continue; Vec p = Vec.Mix(a, b, t / l) + new Vec(0, 0, Pitch * .45); if ((p - Red).Length < 7.5) continue; Fan(p, new Vec(0, 0, 70) - p, Man, 100 + (int)Math.Floor((p.X + 270) / 45), n); } run += l;
                    }
                }
            }
            // floor of the wedge behind the Triangle, back walls with a rail, side towards right field
            g.Ink(0x2A5741, 67); double top = Middle - .7; Vec v0 = new Vec(Valley, top, LineC(Valley) + .8), v1 = W[2] + new Vec(-.5, top, .8), v2 = W[3] + new Vec(.6, top, 0), v3 = W[3] + new Vec(.6, top, Deep + 9), v4 = new Vec(Valley, top, LineC(Valley) + 11); g.Tri(v0, v1, v4, Up); g.Tri(v1, v2, v3, Up); g.Tri(v1, v3, v4, Up);
            Rear(g, new Vec(Cut(First + RowsC * Pitch), 0, 0), Valley, RowsC, false); Rear(g, new Vec(Valley, 0, 0), W[4].X, RowsP, true); double x9 = W[4].X, zz = LineP(x9), z9 = zz + First + RowsP * Pitch; g.Ink(Green, 71); g.Quad(new Vec(x9, 0, zz), new Vec(x9, 0, z9), new Vec(x9, Middle + (z9 - zz) * Rise + 2.4, z9), new Vec(x9, Middle + 1.6, zz), new Vec(1, 0, 0));
            // the red seat: where the longest home run ever hit here came down in 1946
            Vec m = Red + new Vec(0, 0, Pitch * .45), n1 = new Vec(Kp, 0, -1).Unit, x = new Vec(-n1.Z, 0, n1.X); g.Ink(0xE01F26, 47); Slab(g, m + Up * 1.35 + n1 * .1, x * 1.35, Up * .28, n1 * .95); Slab(g, m + Up * 2.6 - n1 * .75, x * 1.35, Up * 1.35, n1 * .2);
        }
        /// <summary>Back wall of a stretch of bleachers behind its last row.</summary>
        static void Rear(Shape g, Vec from, double to, int rows, bool pen)
        {
            double d = First + rows * Pitch, y = Middle - .9 + d * Rise; Vec a = new Vec(from.X, 0, (pen ? LineP(from.X) : LineC(from.X)) + d), b = new Vec(to, 0, (pen ? LineP(to) : LineC(to)) + d), n = Norm(a, b), k = new Vec(0, 0, 1.2); if (n.Z > 0) n = -n; g.Ink(Green, 47); g.Quad(a + Up * (y - 1.4), b + Up * (y - 1.4), b + Up * (y + 2.6), a + Up * (y + 2.6), n); g.Quad(a + Up * (y + 2.6), b + Up * (y + 2.6), b + Up * (y + 2.6) + k, a + Up * (y + 2.6) + k, Up); g.Ink(Brick, 76); Fence(g, a + k, b + k, -1, y + 2.6, y + 2.6, -n, 0);
        }

        /// <summary>A place among the people, x feet to the right of centre and so far (0..1) towards the last row; left of centre field, where the Monster stands, in the stand behind third base.</summary>
        public static bool Seat(double x, double back, out Vec p)
        {
            if (x < W[1].X + 2) { double d = 7 + back * 24, t = 248 - .494 * d - (W[1].X + 2 - x) * .7; p = new Vec(-SideX - SideDir.X * t - SideOut.X * d, Tread(0, d) + 5, SideZ + SideDir.Z * t + SideOut.Z * d); return t > 0; }
            if (x > W[4].X) { double t = Math.Min(1, (x - W[4].X) / 74), d = 5 + back * 50; p = Vec.Mix(W[4], W[6], t) + Way(90 * (1 - t)) * d; p.Y = (float)Tread(Ring - 1, d) + 5; return true; }
            bool pen = x > Valley; double e0 = x > Valley - 2 && x < W[3].X + 4 ? 12 : 3, e1 = pen ? RowsP * Pitch - 3 : Math.Min(RowsC * Pitch - 3, (x - W[1].X) * 1.105), e = e0 + (e1 - e0) * back; p = new Vec(x, Middle - .9 + e * Rise + 5, (pen ? LineP(x) : LineC(x)) + e); return Math.Abs(x) > EyeX + 2 && e1 > e0;
        }

        // ------------------------------------------------------------------ stands along the foul lines and round right field

        static Vec Way(double deg) { deg *= Math.PI / 180; return new Vec(Math.Cos(deg), 0, Math.Sin(deg)); }
        const int Ring = 26, Curve = 19;       // points of the line; from Curve on it is the right field corner, whose rows begin on top of the wall
        /// <summary>The line at a distance outside the walls: from the Monster round behind home to Pesky's Pole and on to the bullpens. The points of all lines belong together.</summary>
        static List<Vec> Round(double d)
        {
            List<Vec> l = new List<Vec>(); Vec a = new Vec(-SideX, 0, SideZ), dir = new Vec(-SideDir.X, 0, SideDir.Z), o = new Vec(-SideOut.X, 0, SideOut.Z); double end = (W[0] - a).Length - .494 * d - 1.2; foreach (double t in new double[] { 1000, 204, 153, 102, 51 }) l.Add(a + dir * Math.Min(t, end) + o * d); for (int i = 0; i <= 4; i++) l.Add(a + Way(-152.8 + 62.8 * i / 4) * d);
            a = new Vec(SideX, 0, SideZ); for (int i = 0; i <= 4; i++) l.Add(a + Way(-90 + 62.8 * i / 4) * d); foreach (double t in new double[] { 51, 102, 153 }) l.Add(a + SideDir * t + SideOut * d); l.Add(Bend + Way(-20) * d); l.Add(W[8] + Way(-17) * d); l.Add(W[7] + Way(-14) * d); l.Add(W[6] + Way(0) * d); l.Add(Vec.Mix(W[6], W[5], .5) + Way(18) * d); l.Add(W[5] + Way(36) * d); l.Add(Vec.Mix(W[5], W[4], .5) + Way(63) * d); l.Add(W[4] + new Vec(.7, 0, 0) + Way(90) * d); return l;
        }
        /// <summary>Height of the stand at a point of that line, so far outside the wall.</summary>
        static double Tread(int i, double d) { return i >= Curve ? RightTop - .9 + .3 * d : d < 5.45 ? .06 : .4 + (d - 5.4) * .409; }
        static List<Vec> Round(double d, bool lift) { List<Vec> l = Round(d); for (int i = 0; i < l.Count; i++) l[i] = l[i] + Up * Tread(i, d); return l; }
        const double RoofIn = 47, RoofOut = 66.5, WallAt = 62.4, RoofY = 34; const int Rows = 17;

        void Stands(Shape g, Shape thin)
        {
            { List<Vec> p = Round(.8, true), q = Round(5.5, true); for (int i = 0; i + 1 < p.Count; i++) { g.Ink(0xB4B2A9, 44); g.Quad(p[i], p[i + 1], q[i + 1], q[i], Up); } }
            for (int row = 0; row < Rows; row++)
            {   // red boxes, an aisle, blue wooden seats under the roof, where it is dark
                double d = 5.4 + row * 3.3, run = 0; int kind = row < 10 ? 1 : row == 10 ? 3 : 2; List<Vec> p = Round(d, true), q = Round(d + 3.3, false); for (int i = 0; i < q.Count; i++) q[i] = new Vec(q[i].X, p[i].Y, q[i].Z);
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    Vec n = Norm(p[i], p[i + 1]); if (Vec.Dot(n, new Vec(0, 0, 40) - p[i]) < 0) n = -n; n = new Vec(n.X, 0, n.Z).Unit; Shade = d < RoofIn - 4 ? 1 : d < RoofIn ? .8 : .58; Tier(g, p[i], p[i + 1], q[i + 1], q[i], row == 0 ? .6 : 1.5, n, run, kind); Shade = 1; Vec e = p[i + 1] - p[i], f = (q[i] - p[i]) * .45; double l = e.Length;
                    if (kind != 3) for (double t = Seat1(run); t < l; t += 2.45) { double c = (run + t) % 36; if (c < 3.2 || rnd.NextDouble() > .92) continue; Vec at = p[i] + e * (t / l) + Vec.Mix(f, (q[i + 1] - p[i + 1]) * .45, t / l); if (InDugout(at) && row < 3 || Dist(at.X, at.Z, W[8].X + 8, W[8].Z - 9) < 10 || i >= Ring - 3 && at.X < W[4].X + 3.8 && at.Z > W[4].Z) continue; Fan(at, n, Man, 200 + i, n); } run += l;
                }
            }
            // back wall, roof on its posts, brick outside
            List<Vec> w0 = Round(WallAt), r0 = Round(RoofIn), r1 = Round(RoofOut), po = Round(RoofIn + 1.4, true); Vec up = Up * RoofY, th = Up * 2.3; for (int i = 0; i + 1 < w0.Count; i++)
            {
                Vec n = Norm(r0[i], r0[i + 1]); if (Vec.Dot(n, new Vec(0, 0, 40) - r0[i]) < 0) n = -n; g.Ink(0x55685C, 47); Fence(g, w0[i], w0[i + 1], 0, RoofY, RoofY, n, 0); double l = (r0[i + 1] - r0[i]).Length;
                g.Ink(0x5D6B66, 75); Vec rise = Up * 2; Strip(g, r0[i] + up, r0[i + 1] + up, r1[i + 1] + up + rise, r1[i] + up + rise, Up, i * 40, l); g.Ink(0x3C4A43, 47); g.Quad(r0[i] + up - th, r0[i + 1] + up - th, r1[i + 1] + up, r1[i] + up, -Up); g.Ink(Green, 47); g.Quad(r0[i] + up - th, r0[i + 1] + up - th, r0[i + 1] + up + Up * .5, r0[i] + up + Up * .5, n); g.Ink(0xD9DCD0, 47); g.Quad(r0[i] + up + Up * .1 + n * .06, r0[i + 1] + up + Up * .1 + n * .06, r0[i + 1] + up + Up * .5 + n * .06, r0[i] + up + Up * .5 + n * .06, n);
                g.Ink(Brick, 76); Fence(g, r1[i], r1[i + 1], -1, RoofY + 2, RoofY + 2, -n, i * 44); int k = Math.Max(1, (int)Math.Round(l / 24)); g.Ink(0x2E5C48, 47); for (int j = 0; j < k; j++) { Vec q = Vec.Mix(po[i], po[i + 1], j / (double)k); Beam(g, q, new Vec(q.X, RoofY - 1.8, q.Z), .42, 6); }
            }
            for (int row = 0; row < 3; row++)
            {   // boxes on the roof
                List<Vec> p = Round(RoofIn + 6.6 + row * 3.4), q = Round(RoofIn + 10 + row * 3.4); double y = RoofY + .9 + row * 1.1, run = 0; for (int i = 0; i + 1 < p.Count; i++)
                {
                    if (!Boxes(i)) continue; foreach (int k in new int[] { 0, 1 }) if (!Boxes(i + k * 2 - 1)) { Vec e = k == 0 ? p[i] : p[i + 1], f = k == 0 ? q[i] : q[i + 1], o = (p[i + 1] - p[i]).Unit * (k * 2 - 1); g.Ink(Green, 47); g.Quad(e + Up * RoofY, f + Up * RoofY, f + Up * (y + 2.8), e + Up * (y + 1.6), o); g.Quad(e + Up * RoofY, f + Up * RoofY, f + Up * (y + 2.8), e + Up * (y + 1.6), -o); }
                    Vec n = Norm(p[i], p[i + 1]), a = p[i] + Up * y, b = p[i + 1] + Up * y; if (Vec.Dot(n, new Vec(0, 0, 40) - p[i]) < 0) n = -n; Tier(g, a, b, q[i + 1] + Up * y, q[i] + Up * y, row == 0 ? .9 : 1.1, n, run, 2); double l = (b - a).Length;
                    for (double t = Seat1(run); t < l; t += 2.45) if ((run + t) % 36 >= 3.2 && rnd.NextDouble() < .9) Fan(Vec.Mix(a, b, t / l) + Vec.Mix(q[i] - p[i], q[i + 1] - p[i + 1], t / l) * .45, n, Man, 700 + i, n); run += l; if (row == 2) { g.Ink(Green, 47); Fence(g, q[i], q[i + 1], RoofY, y + 2.8, y + 2.8, n, run); g.Quad(q[i] + Up * RoofY, q[i + 1] + Up * RoofY, q[i + 1] + Up * (y + 2.8) - n * .5, q[i] + Up * (y + 2.8) - n * .5, -n); }
                }
            }
            { Vec a = r0[Ring - 1], b = r1[Ring - 1]; g.Ink(Green, 47); g.Quad(a + up - th, b + up, b + up + Up * 2, a + up + Up * .5, new Vec(-1, 0, 0)); Vec c = Round(5.4, true)[Ring - 1], e = w0[Ring - 1]; g.Ink(0x55685C, 47); g.Quad(new Vec(c.X, 0, c.Z), new Vec(e.X, 0, e.Z), new Vec(e.X, Tread(Ring - 1, WallAt) + 3, e.Z), c + Up * 2.6, new Vec(-1, 0, 0)); }
            // the retired numbers of 1987 on the edge of the right field roof, where it looks to home plate
            for (int k = 0; k < 2; k++)
            {
                Vec a = r0[Ring - 3], b = r0[Ring - 2], d = (b - a).Unit, n = Norm(a, b); if (n.Z > 0) n = -n; if (d.X < 0) d = -d; Vec c = Vec.Mix(a.X < b.X ? a : b, a.X < b.X ? b : a, k == 0 ? .30 : .68) + Up * (RoofY - .7) + n * .35; const double R = 3.3; const int N = 28; for (int j = 0; j < N; j++) { double u = 2 * Math.PI * j / N, v = 2 * Math.PI * (j + 1) / N; Vec p = d * (Math.Cos(u) * R) + Up * (Math.Sin(u) * R), q = d * (Math.Cos(v) * R) + Up * (Math.Sin(v) * R); g.Ink(0xF6F4EC, 47); g.Tri(c, c + p, c + q, n); g.Ink(0xC4262E, 47); Vec z = n * .04; g.Quad(c + p * .97 + z, c + q * .97 + z, c + q * .88 + z, c + p * .88 + z, n); }
                Number(6 + k, c, d, 11.6, 0xC4262E);
            }
        }

        // ------------------------------------------------------------------ electronic board, flags, light

        void Screen(Shape g, Shape s)
        {
            Vec c = BoardAt; double w = BoardW / 2, h = BoardH / 2, z = c.Z, e = w + 1.7, f = h + 1.7; g.Ink(0x14181A, 55); g.Box(new Vec(c.X - e, c.Y - f, z + .15), new Vec(c.X + e, c.Y + f, z + 5)); g.Ink(Green, 47); foreach (int k in new int[] { -1, 1 }) { g.Box(new Vec(c.X - e - .9, c.Y + k * f - .9, z - .9), new Vec(c.X + e + .9, c.Y + k * f + .9, z + 5.4)); g.Box(new Vec(c.X + k * e - .9, c.Y - f, z - .9), new Vec(c.X + k * e + .9, c.Y + f, z + 5.4)); }
            g.Ink(Steel, 47); foreach (double k in new double[] { -.9, -.45, 0, .45, .9 }) g.Box(new Vec(c.X + k * w - .8, -1, z + 1.5), new Vec(c.X + k * w + .8, c.Y - f, z + 3.4)); for (int k = 0; k < 4; k++) Beam(g, new Vec(c.X + (-.9 + k * .45) * w, 6, z + 2.4), new Vec(c.X + (-.45 + k * .45) * w, c.Y - f, z + 2.4), .3, 5);
            s.Ink(0xFFFFFF, 54); Vec a = new Vec(c.X - w, c.Y - h, z), b = new Vec(c.X + w, c.Y - h, z), n = new Vec(0, 0, -1), t = Up * BoardH; s.Vertex(a, n, 0, 1); s.Vertex(b, n, 1, 1); s.Vertex(b + t, n, 1, 0); s.Vertex(a, n, 0, 1); s.Vertex(b + t, n, 1, 0); s.Vertex(a + t, n, 0, 0);
        }
        static readonly Vec Mast = new Vec(W[1].X + 3.4, 0, W[1].Z + 6); const double MastTop = 62;

        /// <summary>Lattice mast with a bank of lamps that looks down on the field.</summary>
        static void Tower(Shape g, Vec foot, double top, double wide, Vec to, int cols, int rows)
        {
            Vec n = new Vec(to.X - foot.X, 0, to.Z - foot.Z).Unit, x = new Vec(-n.Z, 0, n.X); double w = wide / 2; Vec[] leg = { foot - x * w - n * w, foot + x * w - n * w, foot + x * w + n * w, foot - x * w + n * w }; double y0 = foot.Y; g.Ink(0xA9B4B2, 47); foreach (Vec q in leg) Beam(g, q, new Vec(q.X, top, q.Z), .34, 5);
            int steps = (int)Math.Round((top - y0) / (wide * 1.25)); for (int k = 0; k < steps; k++) for (int j = 0; j < 4; j++) { Vec a = leg[j], b = leg[(j + 1) % 4]; double u = y0 + (top - y0) * k / steps, v = y0 + (top - y0) * (k + 1) / steps; Beam(g, new Vec(a.X, u, a.Z), new Vec(b.X, v, b.Z), .17, 4); Beam(g, new Vec(b.X, u, b.Z), new Vec(a.X, v, a.Z), .17, 4); Beam(g, new Vec(a.X, v, a.Z), new Vec(b.X, v, b.Z), .17, 4); }
            double sx = 3.3, sy = 3.5; Vec c = new Vec(foot.X, top - rows * sy / 2 + 2, foot.Z) + n * (w + .8), tilt = (Up + n * .22).Unit, face = Vec.Cross(tilt, x).Unit; if (Vec.Dot(face, n) < 0) face = -face; g.Ink(0x2C4A3C, 55); Slab(g, c, x * (cols * sx / 2 + .5), tilt * (rows * sy / 2 + .5), face * .5); for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++) { Vec p = c + x * ((i - (cols - 1) / 2.0) * sx) + tilt * ((j - (rows - 1) / 2.0) * sy) + face * .5; g.Ink(0x2A2F30, 55); g.Tube(new Vec[] { p, p + face * .55 }, new double[] { .95, 1.45 }, 12); Dish(g, p + face * .5, x, tilt, face); }
        }
        void Towers(Shape g, Shape thin)
        {
            Vec to = new Vec(0, 0, 110); foreach (double s in Masts) Tower(g, M(s, -.3, -MastOff), 96, 7, to, 10, 5); List<Vec> r = Round(RoofIn + 13.5); { Vec p = r[1]; p.Y = (float)RoofY + 1; Tower(g, p, RoofY + 46, 5.5, to, 8, 4); p = Round(RoofOut + 6)[22]; p.Y = -.3f; Tower(g, p, RoofY + 50, 5.5, to, 8, 4); }
            thin.Ink(0xF1F1EA, 47); Beam(thin, Mast, Mast + Up * MastTop, .38, 8); thin.Ink(0xE3B93A, 47); thin.Ball(Mast + Up * (MastTop + .5), .75, .75, .75, 6); foreach (int k in new int[] { -1, 0, 1 }) { Vec q = BoardAt + new Vec(k * 18, BoardH / 2 + 2, 2); thin.Ink(0xE6E8EA, 47); Beam(thin, q, q + Up * 13, .24, 6); thin.Ball(q + Up * 13.1, .42, .42, .42, 5); }
        }

        /// <summary>The flag in the corner and the three pennants on the board, moved by the wind.</summary>
        void Wave(GameState g)
        {
            if (waved == r.Time) return; waved = r.Time; cloth.N = 0; const int N = 14, L = 6; cloth.Ink(0xFFFFFF, 78); for (int i = 0; i < N; i++) for (int j = 0; j < L; j++) { Vec o = Mast + new Vec(.4, MastTop - 1.2, 0); Cell(cloth, o, 17, 9.4, i, j, N, L, 0, false); }
            for (int k = -1; k <= 1; k++) Emblems.Fly(cloth, g, k < 0 ? 0 : k > 0 ? 1 : -1, BoardAt + new Vec(k * 18 + .3, BoardH / 2 + 14.6, 2), new Vec(1, 0, 0), k == 0 ? 10.4 : 15.4, k == 0 ? 5.8 : 9.4, r.Time, k * 1.3 + 2, k != 0); SideFlags(cloth);
            flags.Mesh.Upload(cloth.V, cloth.N, true);
        }
        void Cell(Shape s, Vec o, double w, double h, int i, int j, int n, int m, double phase, bool pennant)
        {
            Vec a = Wind(o, w, h, i, j, n, m, phase, pennant), b = Wind(o, w, h, i + 1, j, n, m, phase, pennant), c = Wind(o, w, h, i + 1, j + 1, n, m, phase, pennant), d = Wind(o, w, h, i, j + 1, n, m, phase, pennant), t = Vec.Cross(b - a, d - a).Unit; if (t.Z > 0) t = -t; double u0 = i / (double)n, u1 = (i + 1) / (double)n, v0 = j / (double)m, v1 = (j + 1) / (double)m;
            s.Vertex(a, t, u0, v0); s.Vertex(b, t, u1, v0); s.Vertex(c, t, u1, v1); s.Vertex(a, t, u0, v0); s.Vertex(c, t, u1, v1); s.Vertex(d, t, u0, v1);
        }
        Vec Wind(Vec o, double w, double h, int i, int j, int n, int m, double phase, bool pennant) { double u = i / (double)n, v = j / (double)m, t = r.Time * 5 + phase; if (pennant) v = .5 + (v - .5) * (1 - .92 * u); return o + new Vec(u * w * .96, -v * h - u * u * h * .16 + Math.Sin(t - u * 7) * h * .045 * u, Math.Sin(t - u * 8 + v * .5) * w * .085 * u); }

        // ------------------------------------------------------------------ the town

        /// <summary>A house: middle of its front on the ground, direction of the front (to the right for somebody who looks at it), width, depth, height.</summary>
        static void House(Shape g, Vec c, Vec x, double w, double d, double h, int rgb, int kind, int style = 1)
        {
            double u = kind == 76 ? style * 4096 : 3, u1 = kind == 76 && style > 1 ? 4096 : u; if (kind == 76) { w = Fit(w, style); d = Fit(d, style == 0 ? 0 : 1); } Vec n = new Vec(x.Z, 0, -x.X), a = c - x * (w / 2), b = c + x * (w / 2), k = n * -d; g.Ink(rgb, kind); Fence(g, a, b, -1, h, h, n, u); Fence(g, b, b + k, -1, h, h, x, u1); Fence(g, a + k, a, -1, h, h, -x, u1); Fence(g, b + k, a + k, -1, h, h, -n, u1); if (style == 2 && kind == 76) Awnings(g, a, x, n, w); if (kind == 76) { g.Ink(0xD8CFBC, 47); Slab(g, c + n * .35 + Up * (h - .6), x * (w / 2 + .3), Up * .6, n * .5); } g.Ink(0x6A6E70, 75); g.Quad(a + Up * (h - .1), b + Up * (h - .1), b + k + Up * (h - .1), a + k + Up * (h - .1), Up);
        }
        /// <summary>What stands on a flat roof: the head of the stairs, skylights, chimneys.</summary>
        static void Roof(Shape g, Vec c, double w, double h, Random q)
        {
            Vec p = c + Md * ((q.NextDouble() - .5) * w * .5) - Mn * (14 + q.NextDouble() * 18) + Up * h; g.Ink(0x8C5241, 47); Slab(g, p + Up * 3.4, Md * 4.4, Up * 3.6, Mn * 3.4); g.Ink(0x5C6462, 47); Slab(g, p + Up * 7.2, Md * 5, Up * .35, Mn * 4);
            for (int i = 0; i < 3; i++) { Vec a = c + Md * ((i - 1) * w * .29 + 2) - Mn * (i % 2 == 0 ? 9 : 36) + Up * h; if ((a - p).Length < 9) continue; g.Ink(0x7E8886, 47); Slab(g, a + Up * .6, Md * 4.2, Up * .8, Mn * 2.6); g.Ink(0x9FC0D2, 47); Slab(g, a + Up * 1.5, Md * 3.7, Up * .25, Mn * 2.1); } g.Ink(0x9A5A46, 47); Slab(g, c + Md * (w * .42) - Mn * 22 + Up * (h + 2.6), Md * 1.5, Up * 3, Mn * 2.2);
        }
        /// <summary>Lansdowne Street behind the green wall, with its pavements and the cars of the time.</summary>
        static void Street(Shape g, Random q)
        {
            g.Ink(0x54575B, 75); g.Quad(M(-170, -.3, -14), M(420, -.3, -14), M(420, -.3, -50), M(-170, -.3, -50), Up); foreach (double o in new double[] { -4, -50 }) { g.Ink(o < -40 ? 0x98958D : 0x6E6C68, 44); g.Quad(M(-170, .1, o), M(420, .1, o), M(420, .1, o - (o < -40 ? 9 : 10)), M(-170, .1, o - (o < -40 ? 9 : 10)), Up); } g.Ink(0x8E8A82, 47); foreach (double o in new double[] { -14, -50 }) g.Quad(M(-170, -.3, o), M(420, -.3, o), M(420, .1, o), M(-170, .1, o), o < -40 ? Mn : -Mn);
            g.Ink(0xE0B63C, 47); for (double s = -160; s < 410; s += 16) g.Quad(M(s, -.26, -31.6), M(s + 8, -.26, -31.6), M(s + 8, -.26, -32.4), M(s, -.26, -32.4), Up); int[] paint = { 0xB63A32, 0x2F5E9E, 0xE8E4D6, 0x7A8B8F, 0x3E7D5C, 0xD3A23A, 0x5A3B32, 0xC9CDD0, 0x274060, 0x9C6B45 }; int no = 0;
            for (double s = -150; s < 400; s += 21 + q.NextDouble() * 7) { if (q.NextDouble() < .8) { Car(g, M(s, -.3, -45.6), Md, paint[no++ % 10]); Cars.Add(new double[] { s, -45.6 }); } if (q.NextDouble() < .55 && Math.Abs(s - 272) > 24 && Math.Abs(s + 7 - Masts[0]) > 13 && Math.Abs(s + 7 - Masts[1]) > 13) Car(g, M(s + 7, -.3, -18.6), -Md, paint[(no * 3 + 1) % 10]); } Car(g, M(128, -.3, -37), Md, 0xE8B93A); Car(g, M(236, -.3, -26.5), -Md, 0xC9CDD0);
        }
        /// <summary>A car like a toy: long bonnet, square cabin. d: the way it stands.</summary>
        static void Car(Shape g, Vec p, Vec d, int rgb)
        {
            Vec x = new Vec(d.Z, 0, -d.X); g.Ink(rgb, 47); Slab(g, p + Up * 2.1, d * 7.4, Up * .95, x * 2.7); g.Ink(0x26323A, 47); Slab(g, p + Up * 3.7 - d * .8, d * 3.7, Up * .75, x * 2.25); g.Ink(rgb, 47); Slab(g, p + Up * 4.55 - d * .8, d * 3.3, Up * .16, x * 2.2); g.Ink(0xD5D8D6, 47); foreach (int k in new int[] { -1, 1 }) Slab(g, p + Up * 1.5 + d * (k * 7.6), d * .25, Up * .3, x * 2.75);
            g.Ink(0x1B1D1F, 47); foreach (int a in new int[] { -1, 1 }) foreach (int b in new int[] { -1, 1 }) { Vec c = p + d * (a * 4.6) + Up * 1.15 + x * (b * 2.35); g.Tube(new Vec[] { c, c + x * (b * .5) }, new double[] { 1.15, 1.15 }, 9); g.Tube(new Vec[] { c + x * (b * .5), c + x * (b * .52) }, new double[] { 1.15, .01 }, 9); }
        }
        void City(Shape g)
        {
            g.Ink(0xFFFFFF, 66); g.Quad(new Vec(-900, -.4, -400), new Vec(900, -.4, -400), new Vec(900, -.4, 900), new Vec(-900, -.4, 900), Up); g = new Shape(); int[] tone = { 0xA4543F, 0x8F4A3C, 0xB4694D, 0x9C5B49, 0xB57A5A }; Random q = new Random(4);
            // warehouses across Lansdowne Street
            for (double s = -150; s < 430; ) { int no = Blocks.Count, st = Style[no % Style.Length]; double w = Fit(44 + q.NextDouble() * 30, st), h = Floors[no % Floors.Length] * 13 - 1, off = -59 - q.NextDouble() * 2.5 - (s < 170 ? 0 : 24); Vec c = M(s + w / 2, 0, off); House(g, c, Md, w, 46, h, tone[q.Next(5)], 76, st); Roof(g, c, w, h, q); Blocks.Add(new double[] { s, s + w, off, h }); s += w + .5; }
            Street(g, q);
            // a tank on one of the roofs
            Vec tk = M(20, 46, -80); g.Ink(0x6B4B35, 47); foreach (int i in new int[] { -1, 1 }) foreach (int j in new int[] { -1, 1 }) Beam(g, tk + new Vec(i * 3, -8, j * 3), tk + new Vec(i * 3, 3, j * 3), .3, 4); g.Ink(0x8A5F41, 47); g.Tube(new Vec[] { tk + Up * 3, tk + Up * 13 }, new double[] { 4.6, 4.4 }, 14); g.Ink(0x59625F, 47); g.Tube(new Vec[] { tk + Up * 13, tk + Up * 16.5 }, new double[] { 5, .1 }, 14);
            Quarter(g); g = new Shape();
            // low houses all round, the big square sign over left field, two towers of the Back Bay over right field
            for (int i = 0; i < 90; i++) { double x = -420 + i * 9.6 + q.NextDouble() * 12, z = 455 + q.NextDouble() * 170 + Math.Abs(x) * .1, h = 13 * (2 + Math.Floor(q.NextDouble() * q.NextDouble() * 4)) - 1; { Vec p = new Vec(x, 0, z); if (x > 20 && BehindPens(p) < 160 || BehindWall(p) > -130 && x < 120) continue; } if (x > -200 && x < -95 && z < 540) continue; Vec d = new Vec(1, 0, (q.NextDouble() - .5) * .5).Unit; House(g, new Vec(x, 0, z), d, 18 + q.NextDouble() * 26, 24, h, q.Next(3) == 0 ? 0xC9BBA0 : tone[q.Next(5)], q.Next(4) == 0 ? 77 : 76); }
            { Vec c = new Vec(-146, 0, 478), x = new Vec(.955, 0, .297), n = new Vec(x.Z, 0, -x.X), m = c + Up * 76 + n * 1; House(g, c - n * 3, x, 46, 30, 51, 0xB79A78, 76); g.Ink(Steel, 47); foreach (int k in new int[] { -1, 0, 1 }) Beam(g, c + x * (k * 9) + Up * 49, c + x * (k * 9) + Up * 69, .5, 5); const double R = 14; Vec a = m - x * R - Up * R, b = m + x * R - Up * R, t = Up * (2 * R); g.Ink(0x8A8F90, 47); Slab(g, m - n * .8, x * (R + .5), Up * (R + .5), n * .5); g.Ink(0xFFFFFF, 79); g.Quad(a, b, b + t, a + t, n); }
            { Vec x = new Vec(.97, 0, -.24).Unit; House(g, new Vec(158, 0, 640), x, 34, 34, 86, 0xB9B4A6, 77); g.Ink(0x8E8C82, 47); g.Box(new Vec(152, 86, 645), new Vec(170, 91, 662)); Beam(g, new Vec(160, 91, 652), new Vec(160, 112, 652), .5, 5); x = new Vec(.90, 0, .43); House(g, new Vec(226, 0, 660), x, 32, 13, 97, 0x7FA9CC, 77); House(g, new Vec(118, 0, 668), new Vec(1, 0, 0), 26, 22, 66, 0xA8957C, 77); House(g, new Vec(268, 0, 640), new Vec(1, 0, 0), 30, 22, 62, 0xB2A48C, 77); }
            Quarter(g); for (int i = 0; i < 26; i++) { double x = -160 - q.NextDouble() * 260, z = 120 + q.NextDouble() * 260; if (Vec.Dot(new Vec(x, 0, z) - W[0], Mn) < -125) Plant(new Vec(x, -.4, z), 5.5 + q.NextDouble() * 3, q); }
        }

        /// <summary>Everything that is painted on the walls: 315, 379, 390, 420, 380, 302 and the two retired numbers, four in a row.</summary>
        static int MakeDigits()
        {
            const int DW = 1024, DH = 256; using (Bitmap b = new Bitmap(DW, DH, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; string[] t = { "315", "379", "390", "420", "380", "302", "9", "4" }; for (int i = 0; i < 8; i++) ParkBoard.Say(g, t[i], 118, true, Color.White, i % 4 * 256, i / 4 * 128, 256, 128, StringAlignment.Center); } return Gl.Texture(DW, DH, ParkBoard.Pixels(b), true, false, true); }
        }
    }

    /// <summary>The scoreboard that is worked by hand, in the foot of the green wall: this game's line score, the count, who is at bat, and how it stands elsewhere in the league. Painted anew when something in it has changed.</summary>
    sealed class WallBoard
    {
        const int W = 2048, H = 336; public int Tex; string shown = "", busy; volatile int[] done;
        sealed class Text { public string[] Club = new string[2], R = new string[2], Hi = new string[2], E = new string[2]; public string[][] Line = new string[2][]; public int First, Inning, B, S, O, Bat; public string[,] Other = new string[4, 5]; }

        public void Update(GameState g)
        {
            if (done != null) { int[] p = done; done = null; if (Tex == 0) Tex = Gl.Texture(W, H, p, true, false, true); else Gl.Refill(Tex, W, H, p); shown = busy; busy = null; }
            if (busy != null) return; string k = g.Club[0] + "|" + g.Club[1] + "|" + g.Inning + (g.GameOver ? "F" : "") + "|" + g.Balls + g.Strikes + g.Outs + "|" + g.BatterNo; for (int i = 0; i < 2; i++) { k += "|" + g.Runs[i] + "," + g.Hits[i] + "," + g.Errors[i] + ":"; if (g.Line[i] != null) foreach (int q in g.Line[i]) k += q + ","; } if (k == shown) return;
            Text t = Copy(g); busy = k; if (Tex == 0) { Draw(t); Update(g); return; } ThreadPool.QueueUserWorkItem(delegate { Draw(t); });
        }
        void Draw(Text t) { try { done = Paint(t); } catch (Exception) { done = new int[W * H]; } }
        static readonly string[] League = { "NY", "TOR", "DET", "MIL", "CLE", "BAL", "KC", "MIN", "OAK", "SEA", "TEX", "CHI", "CAL", "BOS" };
        static Text Copy(GameState g)
        {
            Text t = new Text(); CultureInfo f = CultureInfo.InvariantCulture; int n = Math.Max(g.Line[0] == null ? 0 : g.Line[0].Length, g.Inning); t.First = Math.Max(0, n - 10); for (int i = 0; i < 2; i++) { t.Club[i] = ParkBoard.Or(g.Club[i], i == 0 ? "VISITORS" : "HOME").Trim().ToUpperInvariant(); t.Line[i] = new string[10]; for (int k = 0; k < 10; k++) t.Line[i][k] = ParkBoard.At(g.Line[i], k + t.First); t.R[i] = g.Runs[i].ToString(f); t.Hi[i] = g.Hits[i].ToString(f); t.E[i] = g.Errors[i].ToString(f); }
            t.Inning = g.Inning; t.B = g.Balls; t.S = g.Strikes; t.O = g.Outs; t.Bat = g.BatterNo;
            // four other games of the day; which ones and how they go follows from the two clubs that play here
            uint h = 2166136261; foreach (char c in t.Club[0] + t.Club[1]) h = (h ^ c) * 16777619; List<string> free = new List<string>(); foreach (string c in League) { bool here = false; foreach (string o in t.Club) here |= o.Length > 1 && c.Substring(0, 2) == o.Substring(0, 2); if (!here) free.Add(c); }
            for (int i = 0; i < 4; i++) { for (int k = 0; k < 2; k++) { h = h * 1103515245 + 12345; int at = (int)(h >> 16) % free.Count; t.Other[i, k] = free[at]; free.RemoveAt(at); int runs = 0; uint q = h; for (int e = 0; e < g.Inning; e++) { q = q * 1103515245 + 12345; int v = (int)(q >> 16) % 9; runs += v == 0 ? 2 : v < 3 ? 1 : 0; } t.Other[i, 2 + k] = g.Inning > 0 ? runs.ToString(f) : ""; } t.Other[i, 4] = g.GameOver || g.Inning > 9 ? "F" : g.Inning > 0 ? Math.Max(1, Math.Min(9, g.Inning + (int)(h >> 20) % 3 - 1)).ToString(f) : ""; }
            return t;
        }

        static void Plate(Graphics g, float x, float y, float w, float h) { ParkBoard.Fill(g, Color.FromArgb(38, 74, 57), x, y, w, h); using (System.Drawing.Pen p = new System.Drawing.Pen(Color.FromArgb(206, 216, 204), 2.4f)) g.DrawRectangle(p, x, y, w, h); }
        static void Lamp(Graphics g, bool on, Color c, float x, float y, float r) { using (SolidBrush b = new SolidBrush(Color.FromArgb(20, 40, 31))) g.FillEllipse(b, x - r - 4, y - r - 4, 2 * r + 8, 2 * r + 8); using (SolidBrush b = new SolidBrush(on ? c : Color.FromArgb(58, 84, 70))) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r); }
        static int[] Paint(Text t)
        {
            using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; StringAlignment mid = StringAlignment.Center; Color ink = Color.FromArgb(244, 246, 238); CultureInfo f = CultureInfo.InvariantCulture; g.Clear(Color.FromArgb(48, 92, 70));
                    // line score
                    const float x0 = 268, cw = 80, rx = 1080, rw = 88; for (int i = 0; i < 10; i++) ParkBoard.Say(g, (i + 1 + t.First).ToString(f), 58, true, ink, x0 + i * cw, 4, cw, 62, mid); string[] rhe = { "R", "H", "E" }; for (int i = 0; i < 3; i++) ParkBoard.Say(g, rhe[i], 58, true, ink, rx + i * rw, 4, rw, 62, mid);
                    for (int i = 0; i < 2; i++) { float y = 68 + i * 94; Plate(g, 10, y, 248, 86); ParkBoard.Say(g, t.Club[i], 90, true, ink, 16, y, 236, 86, mid); for (int k = 0; k < 10; k++) { Plate(g, x0 + k * cw + 3, y, cw - 6, 86); ParkBoard.Say(g, t.Line[i][k], 88, true, ink, x0 + k * cw, y, cw, 86, mid); } string[] s = { t.R[i], t.Hi[i], t.E[i] }; for (int k = 0; k < 3; k++) { Plate(g, rx + k * rw + 3, y, rw - 6, 86); ParkBoard.Say(g, s[k], 88, true, ink, rx + k * rw, y, rw, 86, mid); } }
                    // the count with its lamps, and the man at bat
                    string[] n = { "BALL", "STRIKE", "OUT" }; int[] v = { t.B, t.S, t.O }, most = { 3, 2, 2 }; float[] at = { 16, 390, 746 }; Color[] c = { Color.FromArgb(96, 236, 110), Color.FromArgb(255, 72, 54), Color.FromArgb(255, 72, 54) }; for (int i = 0; i < 3; i++) { float wide = i == 0 ? 130 : i == 1 ? 178 : 112; ParkBoard.Say(g, n[i], 60, true, ink, at[i], 262, wide, 68, StringAlignment.Near); for (int k = 0; k < most[i]; k++) Lamp(g, v[i] > k, c[i], at[i] + wide + 34 + k * 62, 296, 24); }
                    ParkBoard.Say(g, "AT BAT", 60, true, ink, 1066, 262, 168, 68, StringAlignment.Near); Plate(g, 1246, 260, 94, 70); if (t.Bat > 0) ParkBoard.Say(g, t.Bat.ToString(f), 74, true, ink, 1246, 260, 94, 70, mid);
                    // the rest of the league
                    ParkBoard.Fill(g, Color.FromArgb(206, 216, 204), 1364, 6, 4, H - 12); ParkBoard.Say(g, "AMERICAN LEAGUE", 58, true, ink, 1378, 4, W - 1388, 62, mid); for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) { float x = 1382 + i % 2 * 334, y = 68 + i / 2 * 134 + k * 62; Plate(g, x, y, 148, 58); ParkBoard.Say(g, t.Other[i, k], 60, true, ink, x, y, 148, 58, mid); Plate(g, x + 154, y, 76, 58); ParkBoard.Say(g, t.Other[i, 2 + k], 60, true, ink, x + 154, y, 76, 58, mid); if (k == 0) { if (t.Other[i, 4] != "F") ParkBoard.Say(g, "IN", 36, true, ink, x + 238, y, 70, 58, mid); } else ParkBoard.Say(g, t.Other[i, 4], 52, true, ink, x + 238, y - 8, 70, 58, mid); }
                    using (System.Drawing.Pen p = new System.Drawing.Pen(Color.FromArgb(222, 228, 216), 5)) g.DrawRectangle(p, 3, 3, W - 6, H - 6);
                }
                return ParkBoard.Pixels(bmp);
            }
        }
    }

    /// <summary>What the surfaces of Fenway Park look like. Called from parkSurf; the ground itself is pkGround with this park's plan.</summary>
    static class FenwayGlsl
    {
        public const string Text = @"
// Windows in rows on a wall, u in feet: x how much glass, y how much frame. bay: distance of the windows, h: height of a floor, w: half width, low, high: lower edge and beginning of the arch.
vec2 fnPane(vec2 u,vec2 bay,float w,float low,float high,float arch){ vec2 q=vec2((fract(u.x/bay.x)-.5)*bay.x,mod(u.y,bay.y)); float e=max(max(fwidth(u.x),fwidth(u.y)),.03),d=max(abs(q.x)-w,max(low-q.y,q.y-high-arch*(1.-min(1.,q.x*q.x/(w*w))))); return vec2(smoothstep(e,-e,d),smoothstep(e,-e,d-.55)); }
void fenSurf(int m,inout Surf s){
 s.spec=0.; s.rough=.95;
 if(m==71){ // sheet metal, painted green: joints with their rivets, a little weather
  vec2 u=s.uv,d=vec2((.5-abs(fract(u.x/10.)-.5))*10.,(.5-abs(fract((u.y-3.)/6.63)-.5))*6.63),w=max(fwidth(u),vec2(.01)); float joint=max(pkLine(d.x,.09,w.x),pkLine(d.y,.07,w.y)),e=max(w.x,w.y),near0=smoothstep(.30,.10,e),k=texture(noiseT,vec2(u.x*.06,u.y*.007)).g,big=texture(noiseT,u*.011).b,g=texture(noiseT,u*.05).r;
  float r1=length(vec2(d.x-.38,(fract(u.y/.95)-.5)*.95)),r2=length(vec2((fract(u.x/.95)-.5)*.95,d.y-.34)),riv=smoothstep(.10+e*.5,.06,min(r1,r2))*near0; s.c*=.84+.14*k+.16*big+.06*g; s.c*=1.-.34*joint; s.c*=1.+.30*riv; s.c*=mix(.86,1.,smoothstep(0.,6.,s.p.y)); s.wrap=.22; }
 else if(m==72){ float a=texture(parkB,s.uv).r,e=max(fwidth(a),.08); cover=smoothstep(.5-e,.5+e,a); s.c*=.95; s.wrap=.22; }
 else if(m==73){ vec3 t=texture(crowdT,s.uv).rgb; s.c=lin(t)*(.94+.08*texture(noiseT,s.uv*vec2(4.,.7)).g); s.glow=.25*smoothstep(.25,.5,max(t.r,t.g)-min(t.r,min(t.g,t.b))); s.wrap=.22; }
 else if(m==74){ vec2 u=s.uv/1.5,w=fwidth(u); vec2 q=vec2(u.x+u.y,u.x-u.y)*.5,v=max(fwidth(q),vec2(1e-4)),d=.5-abs(fract(q)-.5); float a=max(pkLine(d.x,.040,v.x),pkLine(d.y,.040,v.y)); cover=mix(a*.95,.21,smoothstep(.20,.60,max(v.x,v.y))); s.wrap=1.; s.occ=1.; }
 else if(m==75){ vec2 u=s.p.xz; s.c*=.82+.20*texture(noiseT,u*.02).b+.14*texture(noiseT,u*.09).g; }
 else if(m==76){ vec2 u=s.uv,w=fwidth(u); float row=floor(u.y/.62),e=max(w.x,w.y),near0=smoothstep(.34,.08,e); vec2 q=vec2(u.x/1.7+.5*mod(row,2.),u.y/.62),a=.5-abs(fract(q)-.5); float mortar=max(smoothstep(.05,.02,a.x*1.7),smoothstep(.05,.02,a.y*.62))*near0,h=hash(floor(q)); s.c*=mix(1.,.82+.34*h,near0)*(.86+.22*texture(noiseT,u*.013).b); s.c=mix(s.c,lin(vec3(.72,.66,.58)),mortar*.5);
  // face: 0 arched windows, 1 square sash windows, 2 the same over roller doors at the street
  float face=floor(u.x/4096.),ux=u.x-face*4096.,wide=face<.5?11.:9.; vec2 p=face<.5?fnPane(vec2(ux,u.y+1.),vec2(11.,13.),2.7,3.6,8.4,1.9):fnPane(vec2(ux,u.y+1.),vec2(9.,13.),1.9,3.8,10.,0.); bool door=face>1.5&&u.y<12.; if(door) p=fnPane(vec2(ux,u.y),vec2(22.,40.),7.6,-4.,9.2,0.); s.c=mix(s.c,lin(vec3(.74,.69,.60)),p.y);
  if(door){ float t=hash(vec2(floor(ux/22.),7.)),slat=pkLine((.5-abs(fract(u.y/1.15)-.5))*1.15,.16,w.y); vec3 k=t<.3?vec3(.36,.45,.42):t<.55?vec3(.55,.56,.55):t<.8?vec3(.34,.42,.52):vec3(.52,.35,.29); s.c=mix(s.c,lin(k)*(1.-.35*slat),p.x); return; }
  vec2 z=vec2((fract(ux/wide)-.5)*wide,mod(u.y+1.,13.)); float bar=max(pkLine(abs(z.x),.10,w.x),pkLine(abs(z.y-(face<.5?6.4:6.9)),face<.5?.10:.17,w.y)); vec3 glass=mix(lin(vec3(.16,.23,.29)),lin(vec3(.42,.56,.66)),smoothstep(3.,11.,z.y)*.8); s.c=mix(s.c,mix(glass,lin(vec3(.80,.77,.69)),bar),p.x); lamplit(s,vec2(floor(u.x/wide),floor((u.y+1.)/13.)),p.x*(1.-bar)); }
 else if(m==77){ vec2 u=s.uv,w=fwidth(u); float bar=max(pkLine((.5-abs(fract(u.x/3.2)-.5))*3.2,.28,w.x),pkLine((.5-abs(fract(u.y/4.6)-.5))*4.6,.55,w.y)); bool glass=s.c.b>s.c.r*1.3; vec3 g=glass?s.c*(.78+.55*smoothstep(20.,100.,u.y)):s.c*.55; s.c=mix(g,glass?s.c*1.25:s.c,bar*(glass?.5:1.)); lamplit(s,vec2(floor(u.x/3.2),floor(u.y/4.6)),1.-bar); }
 else if(m==78){ vec2 u=s.uv; float e=fwidth(u.y)*13.,q=fract(u.y*6.5),st=smoothstep(-e*.3,e*.3,.5-q); st=mix(st,0.,step(1.,0.)); vec3 c=mix(lin(vec3(.95,.94,.90)),lin(vec3(.74,.14,.18)),st); if(u.x<.42&&u.y<.5385){ c=lin(vec3(.13,.20,.42)); vec2 g=vec2(u.x/.42*6.,u.y/.5385*5.),f=fract(g)-.5; float r=length(f*vec2(1.,.92)),k=max(fwidth(g.x),.05); c=mix(c,lin(vec3(.93,.93,.90)),smoothstep(.24+k*.5,.24-k*.5,r)); } s.c=c; s.wrap=.7; s.sheen=.25; }
 else if(m==79){ vec2 u=s.uv; float e=max(fwidth(u.y),.004),d=max(.18-u.y,abs(u.x-.5)*1.72-(.84-u.y)*.86); s.c=lin(vec3(.95,.94,.91)); s.c=mix(s.c,lin(vec3(.93,.33,.13)),smoothstep(e,-e,d)); s.glow=night>.5?.8:.25; }
 else if(m==65){ // bullpens: grass, two mounds and two plates; uv: feet along the fence and back from it
  vec2 u=s.uv; float l=103.8,n=texture(noiseT,s.p.xz*.083).g,b=texture(noiseT,s.p.xz*.0171).b,k=min(min(length((u-vec2(l*.10,10.5))*vec2(1.,.9))-5.4,length((u-vec2(l*.90,10.5))*vec2(1.,.9))-5.4),min(length(u-vec2(l*.42,10.5))-4.6,length(u-vec2(l*.58,10.5))-4.6)); k=min(k,16.6-u.y); float e=max(fwidth(k),.05),f=smoothstep(-e,e,k+(n-.5)*.8);
  float strip=pkWave(u.x/7.,.05+fwidth(u.x)*.1); vec3 g=mix(lin(vec3(.26,.545,.17)),lin(vec3(.32,.61,.195)),strip)*(.86+.26*b),d=mix(lin(vec3(.70,.435,.265)),lin(vec3(.56,.33,.20)),b)*(.85+.3*n); s.c=mix(d,g,f); s.wrap=.3; }
 else if(m==66){ vec2 p=s.p.xz; float n=texture(noiseT,p*.011).b,k=texture(noiseT,p*.05).g; s.c=mix(lin(vec3(.42,.42,.43)),lin(vec3(.52,.51,.50)),n*.6+k*.4); float green=smoothstep(.0,60.,p.x-40.)*smoothstep(168.,196.,p.y+.8207*p.x-373.3); s.c=mix(s.c,mix(lin(vec3(.27,.41,.24)),lin(vec3(.35,.49,.29)),n*.7+k*.3),green); }
 else if(m==67){ s.c*=.84+.22*texture(noiseT,s.p.xz*vec2(.05,.02)).g; s.wrap=.3; s.sheen=.12; }
}
";
    }
}

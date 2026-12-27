using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Astrodome, Houston, 1986: a net of steel girders with white painted panes for a ceiling; a bowl with a rainbow of seats that ends beside two low terra cotta pavilions; over them and the dark gap in dead centre the giant board of lamps from one end of the outfield to the other, the colour screen in its bright frame in the middle.</summary>
    sealed class HOUModel : HallModel
    {
        const int Slate = 0x566072, Wine = 0xB23A33, Figure = 0xF08A70, Orange = 0xF07A2A, Terra = 0xCC7148, Pale = 0xEDEAE0, Night = 0x20262F, Panel = 0x171A1F, Amber = 0xFFB13B;
        const double End = 25.5, Gap = 3.4;        // here the bowl ends and the pavilions begin; half the gap in dead centre
        public HOUModel(Render r) : base(r) { }

        protected override void Stand()
        {
            Carpet(0x3C7E50, 0x47905C, 0xB4774A); Seam = 0x35714A; TrackWide = 12; Dirt0 = 0xAE7048;

            // one even curve of slate concrete with a dark red line on top and red figures
            Wall(-60, 60, Wine, Of(Stuff.Cast, Slate)); FoulWall(Orange, Of(Stuff.Cast, Slate)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 43.2, 2.2, 4.6, "330", Figure); Sign(s * 24, 2.2, 4.6, "378", Figure); } Sign(0, 2.2, 4.6, "400", Figure);
            Poles(Orange, 84, true); Dugouts(0x34405A, Orange, 0x1B2026); FoulPens(150, Orange); double top = HighAt(0);

            // the bowl: red and orange below, coral above them, then gold, bronze and royal blue, last the ring of private boxes
            Tier red = new Tier { Rows = 14, Seats = new int[] { 0xCF2B30, 0xCF2B30, 0xE56A28 }, People = .62, Face = Pale }; FoulSeats(End, 360 - End, red);
            Edge mid = Deck(Walls, End, 360 - End, 40, top + 31, new Tier { Rows = 7, Rise = 1.7, Seats = new int[] { 0xE8806A }, People = .5, Face = Pale, FaceHigh = 5, Stripe = Orange, Shell = Pale });
            Edge up = Deck(Walls, End, 360 - End, mid.D - 10, mid.Y + 11, new Tier { Rows = 13, Rise = 2.05, Seats = new int[] { 0xE9AE34, 0xE9AE34, 0x9A6236, 0x2F56B4, 0x2F56B4 }, People = .3, Face = Pale, FaceHigh = 5, Shell = Pale, Back = 0 });
            Boxes(Walls, End, 360 - End, up.D + .2, up.Y - 1, up.Y + 11, 11, Pale, 0x2A3D52); Boxes(Walls, 60, 300, 51, 27, 39.5, 15, 0xCFCDC4, 0x454B54); const double Top = 226; double foot = up.Y + 11, deep = up.D + .4;
            Hall(Walls, deep, foot, Top, Shell.Skylights, 0x6E777D, 96, .5, 17); Girders(deep, foot, Top); LampRow(Walls, End + 3, 360 - End - 3, up.D - 5, up.Y + 1, 48, 6, 2, 3);

            // two pavilions under a white canopy, between them the dark gap
            Tier low = new Tier { Rows = 11, Seats = new int[] { Terra }, People = .72, Ground = true, Face = Slate, Shell = Night }; Edge pav = new Edge(); foreach (int s in new int[] { -1, 1 }) { double a = s < 0 ? -End : Gap, b = s < 0 ? -Gap : End; pav = Deck(Walls, a, b, 1.6, top, low); Canopy(s, pav); } Bank(Walls, -End, End, 46, pav.Y + 8, deep - .4, pav.Y + 9.9, Pale, 44); foreach (int s in new int[] { -1, 1 }) WallAt(Walls, s < 0 ? -End - .3 : Gap, s < 0 ? -Gap : End + .3, pav.D + 1.6, pav.Y - .5, pav.Y + 8.4, -1, Of(Stuff.Cast, 0xB4B3AC));
            Deck(Walls, -Gap, Gap, 1.6, top, new Tier { Rows = 11, EyeFrom = -9, EyeTo = 9, EyeRgb = 0x1D232B, People = 0, Ground = true, Face = Slate, Shell = Night, Back = 9, BackRgb = 0x1D232B });

            // a light wall closes the end of the bowl beside the pavilions
            foreach (int s in new int[] { -1, 1 }) { double h0 = pav.Y - 3, h1 = pav.Y + 11.6; Vec a = On(Walls, s * (End + .3), 39, h0), b = On(Walls, s * (End + .3), deep - .5, h0), o = new Vec(b.Z - a.Z, 0, a.X - b.X).Unit * .3, u = Up * (h1 - h0); Still.Ink(0xC9C7BE, 47); Still.Quad(a + o, b + o, b + o + u, a + o + u, o.Unit); Still.Quad(a - o, b - o, b - o + u, a - o + u, -o.Unit); Still.Quad(a - o, a + o, a + o + u, a - o + u, (a - b).Unit); }

            // behind it the dark wall that carries the board, up to the roof
            WallAt(Walls, -End - .1, End + .1, deep - .3, 0, foot + 1, -1, Of(Stuff.Metal, 0x39424F)); Lamps(pav.Y + 10);
            LensBack = 6; LensRight = 16; LensAim = 0; Banner(Beyond(-13, -8, 128), 30, true, Top); Banner(Beyond(13, -8, 128), 30, false, Top); foreach (int k in new int[] { -40, 0, 40 }) Speaker(At(k, 118, 150), 5, Top);
        }

        /// <summary>The white canopy over a pavilion, straight from corner to corner, on posts behind the last row.</summary>
        void Canopy(int s, Edge pav)
        {
            double[] a = { -End - 1.6, -22, -11, -Gap }; Vec[] p = new Vec[4]; for (int i = 0; i < 4; i++) p[i] = Beyond(s < 0 ? a[i] : -a[3 - i], 32, 0); Line l = Through(p); double y = pav.Y + 8.5; Roof(l, -90, 90, 0, 30, y, y + 1.1, Lid.Flat, Pale, Pale, 4, 0, 0);
            Still.Ink(0xD6D3C8, 47); for (int k = 1; k < 6; k++) { Vec q = On(Walls, s * k * 4.4, pav.D - .6, pav.Y); Beam(Still, q, q + Up * 8.3, .5, 6); }
        }

        /// <summary>The giant board: a middle piece and two wings that follow the pavilions; y: its lower edge.</summary>
        void Lamps(double y)
        {
            const double High = 60; Vec c = Beyond(0, 64, y + High / 2), n = new Vec(0, 0, -1), x = new Vec(1, 0, 0); Face(c, n, 41, High); Board(c + Up * 3 + n * .6, 60, 0xF2A32E, 0, 5.5, -1); for (int i = 0; i < 17; i++) { Bulb(c + n * .7 + Up * (3 + 60 * .238 + 2.9) + x * ((i - 8) * 3.9), n, .8, 0xFFF6DC); Bulb(c + n * .7 - Up * (60 * .238 - .1) + x * ((i - 8) * 3.9), n, .8, 0xFFF6DC); }
            foreach (int s in new int[] { -1, 1 })
            {
                Vec a = c + x * (s * 41), b = Beyond(s * 25.4, 60, c.Y), m = (a + b) * .5, w = (b - a).Unit * s, o = new Vec(w.Z, 0, -w.X); double half = (b - a).Length / 2; Face(m, o, half, High); if (s < 0)
                {   // left: the man at bat, balls and strikes; a dome under stars
                    LampBoard(m - w * (half - 42) + Up * 6 + o * .3, 74, 38, "AT BAT|~{batter}|{avg}\nBALL {balls}   STRIKE {strikes}   OUT {outs}\n~{inning}|{time}", Amber, 0, 0, -1, 0, 0, o); Bulbs(m + w * (half - 24) + Up * 4 + o * .3, o, 1.5, Vault0, 0xFFF3CF, Amber);
                }
                else
                {   // right: a ball that bursts in a star, how the others play
                    Bulbs(m - w * (half - 21) + Up * 4 + o * .3, o, 1.5, Burst, 0xFFF3CF, Amber); LampBoard(m + w * (half - 42) + Up * 6 + o * .3, 74, 38, "ATLANTA|3|CINCINNATI|5\nLOS ANGELES|2|SAN DIEGO|6\nNEW YORK|4|PITTSBURGH|0\nCHICAGO|1|ST. LOUIS|7", Amber, 0, 0, -1, 0, 0, o);
                }
            }
            LensBack = 3.0; LensRight = 0;
        }
        /// <summary>A piece of the board: a dark field of lamps in a pale frame.</summary>
        void Face(Vec m, Vec n, double half, double high) { Vec x = RightOf(n); Still.Ink(Panel, 55); Slab(Still, m - n * 2.2, x * half, Up * (high / 2), n * 2); Still.Ink(Pale, 47); foreach (int s in new int[] { -1, 1 }) Slab(Still, m + Up * (s * (high / 2 + .6)) - n * 2.1, x * (half + .4), Up * .7, n * 2.4); }
        static readonly string[] Vault0 = {
            "...#...........o............", "..###................#......", "...#................###.....", "..........#######....#......", ".......####.o.o.####........", ".....###.o..o.o..o.###......", "....##.o....o.o....o.##.....", "...##o......o.o......o##....", "..##........o.o........##...", "..#.....................#...", ".#########################..", ".#.o.o.o.o.o.o.o.o.o.o.o.#..", ".#.o.o.o.o.o.o.o.o.o.o.o.#..", ".#########################.." };
        static readonly string[] Burst = {
            "............o............", "....o.......o.......o....", ".....o......o......o.....", "......o...........o......", ".........#######.........", "........##o###o##........", ".......###o###o###.......", "o.oo...##o#####o##...oo.o", ".......##o#####o##.......", ".......###o###o###.......", "........##o###o##........", ".........#######.........", "......o...........o......", ".....o......o......o.....", "....o.......o.......o....", "............o............" };

        /// <summary>The net of girders under the panes: big diamonds.</summary>
        void Girders(double d, double y, double top)
        {
            const int M = 40, N = 8; Hung.Ink(0x4A5359, 47); for (int k = 0; k < N; k++) { bool thin = k > 4; int m = thin ? M / 2 : M; double t0 = k / (double)N, t1 = (k + 1) / (double)N, sh = thin ? 0 : k % 2 * .5; for (int j = 0; j < m; j++) { Vec a = Vault(Walls, d, y, top, (j + sh) / m, t0, 2.4); foreach (double s in new double[] { -.5, .5 }) { if (k == N - 1 && s > 0) continue; Beam(Hung, a, Vault(Walls, d, y, top, (j + sh + s) / m, t1, 2.4), 1.0, 4); } } }
        }

        /// <summary>A flag that hangs from the girders on two ropes: the country's or the state's.</summary>
        void Banner(Vec c, double wide, bool nation, double top)
        {
            Vec n = Home(c), x = RightOf(n), w = x * (wide / 2), h = Up * (wide * .29); Hung.Ink(0x4A5359, 47); foreach (int s in new int[] { -1, 1 }) { Vec q = c + w * (s * .96) + h; Beam(Hung, q, new Vec(q.X, top, q.Z), .16, 4); } Beam(Hung, c - w + h, c + w + h, .35, 5); foreach (int s in new int[] { 1, -1 })
            {
                Vec o = n * (s * .12); if (nation) { Hung.Ink(0xFFFFFF, 78); Vec[] p = { c - w - h, c + w - h, c + w + h, c - w + h }; double[] u = { 0, 1, 1, 0 }, v = { 1, 1, 0, 0 }; foreach (int i in new int[] { 0, 1, 2, 0, 2, 3 }) Hung.Vertex(p[i] + o, n * s, u[i], v[i]); continue; }
                Vec j = x * (wide / 6); Hung.Ink(0x24407E, 53); Hung.Quad(c - w - h + o, c - j - h + o, c - j + h + o, c - w + h + o, n * s); Hung.Ink(0xF2F0E8, 53); Hung.Quad(c - j + o, c + w + o, c + w + h + o, c - j + h + o, n * s); Hung.Ink(0xC2303A, 53); Hung.Quad(c - j - h + o, c + w - h + o, c + w + o, c - j + o, n * s);
                Vec m = c - x * (wide / 3) + n * (s * .2); double r = wide * .115; Hung.Ink(0xF2F0E8, 53); for (int i = 0; i < 5; i++) { double a = i * 2 * Math.PI / 5; Vec tip = m + x * (Math.Sin(a) * r) + Up * (Math.Cos(a) * r), l = m + x * (Math.Sin(a - .628) * r * .4) + Up * (Math.Cos(a - .628) * r * .4), g = m + x * (Math.Sin(a + .628) * r * .4) + Up * (Math.Cos(a + .628) * r * .4); Hung.Tri(m, l, tip, n * s); Hung.Tri(m, tip, g, n * s); }
            }
        }
    }
}

using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Astrodome, Houston, 1986: an even curve of dark concrete, two low pavilions with a black gap in dead centre, over them the giant board of lamps from one end of the outfield to the other, and a roof of girders and white painted panes.</summary>
    public sealed class HOU : Grounds
    {
        public HOU()
        {
            Code = "HOU"; Name = "Astrodome"; double[] a = { -45, -34, -22, -11, 0, 11, 22, 34, 45 }, d = { 330, 358, 378, 394, 400, 394, 378, 358, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 10, Behind.Seats, .52); Close();
        }
        /// <summary>The rows of the pavilions; over their rear half lies a flat roof at 34 feet, in the gap in centre the ledge above the dark wall (HOUModel).</summary>
        public override double Floor(double x, double d)
        {
            double t = Deep(x, d), low = 10.7 + .409 * Math.Max(0, t - 1.6), u = Math.Abs(x - HomeX), from = u < 48 ? 43 : 24.5 + .08 * Math.Max(0, u - 100);
            return Math.Max(low, low + (34.4 - low) * Math.Max(0, Math.Min(1, (t - from) / 4))) / .6682;
        }
        /// <summary>Depth behind the wall in the units of the model (ParkModel.Round: along a slanting wall they are shorter); at a bend the nearer stretches count too, as the rows of seats run on parallel there.</summary>
        double Deep(double x, double d)
        {
            double far = 0; int s = Stretch(x); for (int i = Math.Max(0, s - 1); i <= Math.Min(Wall.Length - 2, s + 1); i++) { double dx = (Wall[i + 1].X - Wall[i].X) * FeetX, dz = (Wall[i + 1].Y - Wall[i].Y) * FeetZ, n = Math.Sqrt(dx * dx + dz * dz); far = Math.Max(far, ((Back(x) + d - Wall[i].Y) * FeetZ * dx - (x - Wall[i].X) * FeetX * dz) / n / Math.Max(.85, Math.Min(1.3, 1.367 * dx / n))); } return far;
        }
    }
    sealed class HOUPicture : ParkKit
    {
        // turf, white, grey steel of the roof, orange seats, earth (also bronze seats and lamps), black, slate wall; red, coral, royal blue seats, orange that does not blink (poles, gold seats)
        const byte Orange = 0x27;
        public HOUPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x00, Orange, 0x17, 0x0F, 0x2D, 0x16, 0x26, 0x12, Orange }) { m.Cart.Prg[FieldMap.AtPalette + 16] = 0x1A; Open(); }        // the figures' first palette brings the console's backdrop with it: without this the turf would be the green of natural grass
        const int BandL = 152, BandR = 616, BandTop = 216;        // the giant board: 474 real feet wide, 56 high
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 96, X4); Pole(park.RightPole, 96, X4); }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? X1 : E; }

        /// <summary>The net of dark girders that carries the roof: big diamonds.</summary>
        protected override void Backdrop() { for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) { int u = x - 384 + 7200, v = (y - 3) * 9 / 7; if ((u + v) % 72 < 2 || (u - v) % 72 < 2) Behind(x, y, K); } }
        /// <summary>Small panes painted white between the girders, all of one size. Painted last, so that every pane is seen whole: where a stand, a board or a flag would cut one there is only steel.</summary>
        void Panes()
        {
            System.Collections.Generic.List<int> whole = new System.Collections.Generic.List<int>(); for (int i = -43; i < 43; i++) for (int j = -8; j < 104; j++)
                {
                    int x0 = 385 + i * 9, y0 = j * 7 + 1; bool free = true;
                    for (int y = Math.Max(0, y0 - 2); y < Math.Min(H, y0 + 7) && free; y++) for (int x = Math.Max(0, x0 - 2); x < Math.Min(W, x0 + 8); x++) if (zone[y * W + x] != (byte)Z.Far || art[y * W + x] != N) { free = false; break; } if (free) whole.Add((y0 + 100) * 1000 + x0);
                }
            foreach (int p in whole) for (int y = 0; y < 5; y++) for (int x = 0; x < 6; x++) Behind(p % 1000 + x, p / 1000 - 100 + y, Wh);
        }
        /// <summary>Rows of upholstered seats, all empty: an ink with a white line between the rows.</summary>
        void Rows(double a0, double a1, int d0, int d1, double h0, double h1, byte ink) { for (int d = d1 - 5; d >= d0; d -= 5) Edge(a0, a1, d, h0 + (h1 - h0) * (d - d0) / (d1 - d0), 4, 4, ink, 0); }
        protected override void Scenery()
        {
            for (int x = BandL; x < BandR; x++) for (int y = 272; y < 420; y++) Behind(x, y, K);       // the dark wall under the board
            foreach (int s in new int[] { -1, 1 })
            {
                // the bowl ends beside the pavilions; its seats are a rainbow: from the field to the top red, orange, coral, gold, bronze and royal blue, then the ring of private boxes under the roof
                double a = s < 0 ? -180 : 25.5, b = s < 0 ? -25.5 : 180; Tier(a, b, 0, 16, 6, 10, 48, X1); Tier(a, b, 16, 32, 10, 15, 48); Tier(a, b, 32, 50, 17, 25, 48, X2); Rows(a, b, 52, 62, 28, 33, X4); Rows(a, b, 62, 72, 33, 38, B); Rows(a, b, 72, 82, 38, 43, X3);
                Edge(a, b, 32, 17, 3, 5, N, 3); Edge(a, b, 50, 27, 2, 4, N, 3); Edge(a, b, 84, 45, 3, 5, Wh, 0);
                // pavilions: a white canopy over terra cotta seats
                a = s < 0 ? -25.5 : 3; b = s < 0 ? -3 : 25.5; Tier(a, b, 0, 32, 6, 15, 0); Canopy(a, b, 28, 20, 9, Wh, Wh, 0, 0); EndOf(s * 25.5, 0, 50, 6, 25); EndOf(s * 25.5, 50, 87, 27, 45);
            }
            Gaps(); foreach (int k in new int[] { -60, -52, -44, -37, -30, 30, 37, 44, 52, 60 }) { int x, row; Seen(k, 88, 45, out x, out row); Lamps(x - 12, x + 12, row - 8, 1); }
            // over the pavilions and the black gap between them one black band of lamps, in the middle the picture screen in its bright frame
            Fill(BandL, BandTop, BandR, 272, K, Z.Far); Fill(BandL, BandTop, BandR, BandTop + 1, Wh, Z.Far); Fill(BandL, BandTop, BandL + 1, 272, Wh, Z.Far); Fill(BandR - 1, BandTop, BandR, 272, Wh, Z.Far);
            BoardFrame(8, 16, X4, false); for (int x = 316; x < 452; x += 6) Fill(x, 215, x + 2, 217, Wh, Z.Far); Fill(313, 272, 455, 278, X4, Z.Far); for (int x = 312; x < 456; x++) for (int y = 278; y == 278 || y < 284 && (x < 352 || x > 415) && art[y * W + x] == K; y++) Dot(x, y, Wh, Z.Far); Show(0);
            Banner(216, true); Banner(520, false); Panes();
            // the dark red figures are drawn in the lighter red, or nobody could read them on the slate
            Sign("330", 139, 2, X2, E); Sign("378", Col(-22), 4, X2, E); Sign("400", 384, 4, X2, E); Sign("378", Col(22), 4, X2, E); Sign("330", 630, 2, X2, E);
        }

        /// <summary>Between the last row of a stand and its rim some pixels stay open; without this the girders would show there as specks.</summary>
        void Gaps() { for (int y = 5; y < H - 5; y++) for (int x = 0; x < W; x++) { int q = y * W + x; if (zone[q] != Far) continue; bool up = false, down = false; for (int k = 1; k < 6; k++) { up |= zone[q - k * W] != Far; down |= zone[q + k * W] != Far; } if (up && down) art[q] = N; } }
        const byte Far = (byte)Z.Far;
        /// <summary>The two flags that hang from the girders: the country's left, the state's right of the middle.</summary>
        void Banner(int x0, bool nation)
        {
            for (int y = 0; y < 184; y++) { Behind(x0 + 1, y, K); Behind(x0 + 30, y, K); } for (int y = 0; y < 20; y++) for (int x = 0; x < 32; x++) { int u = x - 5, v = y - 10; byte c = nation ? (x < 13 && y < 10 ? ((x + y * 2) % 4 == 1 && y > 0 && y < 9 && x > 0 ? Wh : X3) : (y >> 1 & 1) == 0 ? X1 : Wh) : x < 11 ? (Math.Abs(u) + Math.Abs(v) < 4 ? Wh : X3) : y < 10 ? Wh : X1; Dot(x0 + x, 184 + y, c, Z.Far); }
        }

        // ------------------------------------------------------------------ the lamps; after a home run the show

        int shown = 0, hold = 0; string count = "000";
        protected override void Score(bool first)
        {
            if (first) return; string s = game == null ? "000" : "" + (char)('0' + Math.Min(3, game.Balls)) + (char)('0' + Math.Min(2, game.Strikes)) + (char)('0' + Math.Min(2, game.Outs)); bool same = s == count; count = s; if (m.Ram[0x303] == (Orange | 0x40)) hold = 48; else if (hold > 0) hold--; int want = hold > 0 ? 1 + (m.Ram[1] >> 4 & 1) : 0; if (want == shown && (same || want > 0)) return; shown = want; Show(want); Tiles(BandL >> 3, BandTop >> 3, 39, 34); Tiles(57, BandTop >> 3, BandR >> 3, 34);
        }
        void Bulb(double x, double y, byte ink) { Dot((int)Math.Round(x), (int)Math.Round(y), ink, Z.Far); }
        /// <summary>A picture of lamps, each two pixels wide: # white, o gold.</summary>
        void Picture(string[] p, int x, int row, bool turned) { for (int j = 0; j < p.Length; j++) for (int i = 0; i < p[j].Length; i++) if (p[j][i] != '.') { int u = turned ? p[j].Length - 1 - i : i; Fill(x + u * 2, row + j * 2, x + u * 2 + 2, row + j * 2 + 2, p[j][i] == '#' ? Wh : B, Z.Far); } }
        void Burst(int cx, int cy, int r, int rays) { for (int i = 0; i < rays; i++) for (int k = r / 3; k <= r; k += 2) { double a = Math.PI * 2 * i / rays; Bulb(cx + Math.Cos(a) * k * 1.1, cy + Math.Sin(a) * k, k + 2 > r || (i & 1) == 0 ? Wh : B); } }
        static readonly string[] Bull = {
            "#..............#..........", "#ooo...........#ooo.......", "#ooo...........#ooo.......", "#..............#..........", "##............##..........", ".###..####..###...........", "...##########.............", "....#.####.#..............", "....########ooooooooooo...", ".....######oooooooooooooo.", ".....#.##.#ooooooooooooo.o", "......####.ooooooooooooo.o", "...........ooooooooooooo..", "...........oo.oo...oo.oo..", "...........oo.oo...oo.oo..", "...........oo..oo..oo..oo.", "...........##..##..##..##." };
        static readonly string[] Rider = {
            ".....###..........", ".....####.........", "..##########......", "....ooooo.........", "....ooooo......#.#", ".....ooo......#...", "...#######..####.#", "..#########o###...", "..##.#####......#.", "..##.#####........", "..oo.#####........", ".....ooooo........", ".....ooooo........", "....ooo.ooo.......", "....oo...oo.......", "....oo...oo.......", "...###...###......" };
        void Show(int step)
        {
            Fill(BandL + 2, BandTop + 2, 312, 271, K, Z.Far); Fill(456, BandTop + 2, BandR - 2, 271, K, Z.Far);
            if (step > 0)
            {   // bulls with flags on their horns, a rider who shoots at them, fireworks
                int u = step - 1; Picture(Bull, 252 + u * 4, 228, false); Picture(Bull, 160 + u * 4, 228, false); Burst(224, 238, u == 0 ? 8 : 16, 12); Picture(Rider, 464, 228 - u * 2, false); Picture(Rider, 566, 228 - u * 2, true); Burst(533, 242, u == 0 ? 18 : 10, 16); return;
            }
            // left: outline of the dome under stars, the line score; right: a ball that bursts in a star, the scores of the others
            for (int i = 0; i <= 90; i++) { double a = Math.PI * i / 90; Bulb(282 - Math.Cos(a) * 24, 244 - Math.Sin(a) * 14, Wh); Bulb(282 - Math.Cos(a) * 21, 244 - Math.Sin(a) * 11, B); } Fill(256, 244, 309, 246, Wh, Z.Far); for (int x = 262; x < 306; x += 5) Fill(x, 239, x + 2, 243, B, Z.Far);
            foreach (int s in new int[] { 258224, 268221, 296220, 306226 }) { int x = s / 1000, y = s % 1000; Dot(x, y, Wh, Z.Far); Dot(x - 1, y, B, Z.Far); Dot(x + 1, y, B, Z.Far); Dot(x, y - 1, B, Z.Far); Dot(x, y + 1, B, Z.Far); }
            for (int i = 0; i < 10; i++) for (int k = 7; k < (i % 2 == 0 ? 15 : 11); k++) { double a = Math.PI * i / 5 - Math.PI / 2; Bulb(486 + Math.Cos(a) * k * 1.5, 234 + Math.Sin(a) * k, B); } for (int y = -5; y <= 5; y++) for (int x = -6; x <= 6; x++) if (x * x + y * y < 32) Dot(486 + x, 234 + y, Math.Abs(x) == 3 && y % 2 == 0 ? B : Wh, Z.Far);
            string[] l = { "160 222 AT BAT        24", "160 230 HITS     104", "160 238 HOME RUNS 21", "160 252 BALL", "160 260 STRIKE", "216 252 OUT", "524 222 ATL 3   CIN 5", "524 230 PHI 1   NYN 0", "524 238 LAN 2   SFN 6", "460 252 BOS 4   DET 3   MIL 1   TEX 8", "460 260 NYA 2   TOR 7   KCA 5   CAL 4" };
            foreach (string t in l) for (int i = 8; i < t.Length; i++) if (t[i] != ' ') Write(t[i].ToString(), int.Parse(t.Substring(0, 3)) + (i - 8) * 4, int.Parse(t.Substring(4, 3)), char.IsLetter(t[i]) ? X4 : Wh, Z.Far);
            Write(count.Substring(0, 1), 188, 252, Wh, Z.Far); Write(count.Substring(1, 1), 188, 260, Wh, Z.Far); Write(count.Substring(2, 1), 236, 252, Wh, Z.Far);
        }
    }
}

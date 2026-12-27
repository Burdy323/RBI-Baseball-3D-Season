using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Kingdome, Seattle, 1986: a grey vault of ribbed concrete over a very small field; the wall in right field is twice as high as the rest, over left field the third deck is missing, and behind the fence in centre stands a little yellow ship.</summary>
    public sealed class SEA : Grounds
    {
        public SEA()
        {
            Code = "SEA"; Name = "Kingdome";
            At(-45, 316, 11.5, Behind.Seats, .4); At(-30, 338, 11.5, Behind.Seats, .4); At(-22.5, 357, 11.5, Behind.Seats, .4); At(-14, 381, 11.5, Behind.Seats, .4); At(0, 405, 11.5, Behind.Seats, .4); At(14, 381, 23.25, Behind.Seats, .4); At(22.5, 357, 23.25, Behind.Seats, .4); At(30, 338, 23.25, Behind.Seats, .4); At(45, 316, 23.25, Behind.Seats, .4); Close();
        }
        /// <summary>Behind the left end of the high wall the low seats of centre go on.</summary>
        public override double Floor(double x, double d)
        {
            double next = Along(x, 126, 58, 150, 50, 174, 42, 198, 37, 213, 37, 219, 44.5, 230, 46, 240, 42.5, 250, 37, 372, 37, 384, 34, 396, 37, 510, 37, 528, 42.5, 540, 46.5, 548, 44.5, 554, 37, 570, 37, 582, 40, 594, 43, 606, 46.5, 618, 50.5, 630, 54.5, 642, 58.5);       // depth of the second deck's front edge: from there a ball from home comes down on that
            return d >= next ? 74 + (d - next) * (.65 - Math.Max(0, Math.Abs(x - HomeX) - 150) / 400) : High(x) > 30 && x < 556 && d > 4.5 + (x - 520) * 1.05 ? 19 + d / 2 : High(x) + d * Along(Math.Abs(x - HomeX), 186, .5, 210, .43, 222, .37, 246, .34, 258, .31);       // in the corners the rows run away from home
        }
        /// <summary>A value that changes with the direction: pairs of x and value, straight between them.</summary>
        static double Along(double x, params double[] p) { int i = 2; while (i < p.Length - 2 && x > p[i]) i += 2; return p[i - 1] + (p[i + 1] - p[i - 1]) * Math.Max(0, Math.Min(1, (x - p[i - 2]) / (p[i] - p[i - 2]))); }
    }
    sealed class SEAPicture : ParkKit
    {
        // turf, white, concrete, red-brown seats, earth, black, bright blue walls; yellow (ship, poles, line on the wall), navy, red front of the third deck, empty brown benches
        const byte Seat = 0x06;
        public SEAPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x00, Seat, 0x17, 0x0F, 0x11, 0x38, 0x0C, 0x16, 0x07 }) { m.Cart.Prg[FieldMap.AtPalette + 16] = 0x1A; Open(); }        // the figures' first palette brings the console's backdrop with it: without this the turf would be the green of natural grass
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? X1 : E; }
        protected override void Backdrop()
        {
            // thick ribs that run together over us; every shell between them is lit from one side
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
                {
                    double dx = x - 383.5, dy = y + 130, a = Math.Atan2(dx, dy) * 14 + 100, f = a - Math.Floor(a), r = Math.Sqrt(dx * dx + dy * dy), w = r / 14; bool rib = f * w < 2.2, lit = f < .34 && (x + y & 1) == 0;
                    Behind(x, y, rib || lit ? Wh : N);
                }
        }
        const double Third0 = 9, Third1 = -47;        // the third deck begins right of centre, runs behind home and ends at the left field pole
        protected override void Scenery()
        {
            Speaker(128, 176); Speaker(224, 168); Speaker(320, 184); Speaker(440, 184); Speaker(528, 168); Speaker(640, 184);
            // a grey house, far from full: two decks all the way round, people sit only in some blocks of the second; the third one, quite empty, is missing over left field
            Tier(-180, 180, 0, 34, 6, 16, 48); for (int d = 51; d >= 34; d -= 5) Edge(-180, 180, d, 18 + (d - 34) * .45, 4, 4, X4, 0); int[] full = { -180, -110, -84, -66, -52, -44, -29, -16, 18, 27, 50, 62, 84, 180 }; for (int i = 0; i < full.Length; i += 2) Tier(full[i], full[i + 1], 34, 55, 18, 28, 0); for (int d = 80; d > 57; d -= 6) foreach (int s in new int[] { -1, 1 }) Edge(s < 0 ? -180 : Third0, s < 0 ? Third1 : 180, d, 31 + (d - 58) * .5, 5, 6, X4, 0);
            Edge(-180, 180, 34, 18, 3, 4, E, 4); Edge(Third1, Third0, 56, 28, 2, 3, N, 0); foreach (int s in new int[] { -1, 1 }) { double a = s < 0 ? -180 : Third0, b = s < 0 ? Third1 : 180; Edge(a, b, 55, 32, 3, 11, X3, 0); Edge(a, b, 86, 45, 2, 3, N, 0); EndOf(s < 0 ? Third1 : Third0, 55, 89, 30, 46); }
            Gaps(); foreach (int k in new int[] { 17, 23, 29, 35, 41, 47, 54, -50, -57 }) { int x, row; Seen(k, 89, 45, out x, out row); Lamps(x - 8, x + 8, row - 8, 1); } foreach (int k in new int[] { -24, -31, -38 }) { int x, row; Seen(k, 59, 28, out x, out row); Lamps(x - 8, x + 8, row - 8, 1); }
            // on the front of the third deck in right field the clubs of the first division, one name board beside the other
            string[] clubs = { "BOS", "NYA", "DET", "TOR", "CLE", "MIL", "BAL" }; for (int i = 0; i < 7; i++) { int x = 512 + i * 16, y = 150; while (y < 400 && !(art[y * W + x + 6] == X3 && zone[y * W + x + 6] == (byte)Z.Top)) y++; Fill(x - 1, y + 1, x + 14, y + 8, Wh, Z.Top); Write(clubs[i], x + 1, y + 2, K, Z.Top); }
            // the big board with the colour screen, where the third deck is missing
            Posts(170, 296, 248, 330, Wh); Fill(128, 200, 304, 248, K, Z.Far); Fill(128, 200, 304, 201, Wh, Z.Far); Clock(144, 238, 7, X1); string[] l = { "136 206 AT BAT", "136 214 HITS     104", "136 222 HOME RUNS 21", "160 232 BATTING", "160 240 281", "250 210 1 2 3 4 5 6 7", "250 220 1 0 0 2 0 1", "250 228 0 1 0 0 3 0", "250 240 R 4  H 7  E 0" }; foreach (string t in l) for (int i = 8; i < t.Length; i++) if (t[i] != ' ') Write(t[i].ToString(), int.Parse(t.Substring(0, 3)) + (i - 8) * 4, int.Parse(t.Substring(4, 3)), char.IsLetter(t[i]) || t[4] == '1' && t[2] == '0' ? X1 : Wh, Z.Far);
            Fill(204, 206, 244, 242, E, Z.Far); for (int x = 204; x < 244; x++) for (int y = 230; y < 242; y++) Dot(x, y, B, Z.Far); for (int y = 0; y < Hitter.Length; y++) for (int x = 0; x < Hitter[y].Length; x++) if (Hitter[y][x] != '.') Dot(214 + x, 212 + y, Hitter[y][x] == '#' ? Wh : B, Z.Far);
            for (int x = 352; x < 416; x++) for (int y = 272; y < Foot(x) - park.High(x); y++) Dot(x, y, X2, Z.Wall); BoardFrame(8, 8, K, false);
            Ship(272, 285);
            // white pennants, all alike, hang on the wall in left field
            foreach (int x in new int[] { 152, 170, 188, 228, 246, 264, 282 }) for (int i = 0; i < 11; i++) for (int k = 0; k < 12 - 2 * Math.Abs(i - 5); k++) Dot(x + i, Foot(x + i) - park.High(x + i) + 4 + k, Wh, Z.Wall);
            Sign("316", 130, 4, Wh, E); Sign("357", 214, 6, Wh, E); Sign("405", 384, 6, Wh, E); Sign("357", Col(22.5), 14, Wh, E); Sign("316", 640, 6, Wh, E);
        }
        /// <summary>Between the last row of a stand and its rim single pixels stay open; without this the ceiling would show there as specks.</summary>
        void Gaps() { for (int y = 2; y < H - 2; y++) for (int x = 2; x < W - 2; x++) { int q = y * W + x; if (zone[q] == Far && ((zone[q - W] != Far || zone[q - 2 * W] != Far) && (zone[q + W] != Far || zone[q + 2 * W] != Far) || (zone[q - 1] != Far || zone[q - 2] != Far) && (zone[q + 1] != Far || zone[q + 2] != Far))) art[q] = N; } }
        const byte Far = (byte)Z.Far;
        static readonly string[] Hitter = { "..........###.......", ".........#####......", ".........##oo.......", "..........oo........", "...#....######......", "....#..########.....", ".....#oo######.#....", "......oo#####.......", "........#####.......", "........######......", ".......###.####.....", "......###....###....", "......##......##....", "......##......##....", ".....###......###...", "....................", };
        /// <summary>One of the loudspeakers that hang down from the vault.</summary>
        void Speaker(int x, int row) { for (int y = 0; y < row; y++) { Dot(x + 3, y, Wh, Z.Far); Dot(x + 12, y, Wh, Z.Far); } Fill(x, row, x + 16, row + 16, K, Z.Far); for (int y = -8; y < 8; y++) for (int i = -8; i < 8; i++) { double r = Math.Sqrt((i + .5) * (i + .5) + (y + .5) * (y + .5)); if (r < 6.4 && r > 4.2 || r < 1.6) Dot(x + 8 + i, row + 8 + y, Wh, Z.Far); } }

        // ------------------------------------------------------------------ the ship; after a home run its cannon fires

        static readonly string[] Sails = {
            "..........y.................y...........", "..........yyyy..............yyyy........", "..........yyyyyy............yyyyyy......", "..........yyyy..............yyyy........", "..........y.................y...........",
            "..........w.................w...........", "......wwwwwwwww.........wwwwwwwww.......", ".....wwwwwwwwwww.......wwwwwwwwwww......", ".....wwwwwwwwwww.......wwwwwwwwwww......", ".....wwwwwwwwwwww......wwwwwwwwwwww.....", "......wwwwwwwwwww.......wwwwwwwwwww.....", "......wwwwwwwwww........wwwwwwwwww......", "..........n.................n...........",
            "....wwwwwwwwwwwww.....wwwwwwwwwwwww.....", "...wwwwwwwwwwwwwww...wwwwwwwwwwwwwww....", "...wwwwwwwwwwwwwww...wwwwwwwwwwwwwww....", "...wwwwwwwwwwwwwwww..wwwwwwwwwwwwwwww...", "...wwwwwwwwwwwwwwww..wwwwwwwwwwwwwwww...", "....wwwwwwwwwwwwwww...wwwwwwwwwwwwwww...", "....wwwwwwwwwwwwww....wwwwwwwwwwwwww....",
            "yy........n.................n........y..", "yyyy......n.................n......yyyyy", "yyyyyyy...n.................n...yyyyyyy.", "yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy..", "yynnyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy..", "yynnyynnnyynnnyynnnyynnnyynnnyynnnyyy...", ".yyyyynnnyynnnyynnnyynnnyynnnyynnnyyy...", ".yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy....", "..wwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwwww....", "..yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy.....", "...yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy.....", "...yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy......", "....yyyyyyyyyyyyyyyyyyyyyyyyyyyyyy......", "....yyyyyyyyyyyyyyyyyyyyyyyyyyyyy.......", ".....yyyyyyyyyyyyyyyyyyyyyyyyyyyy......." };
        const int PuffX = 312, PuffY = 288; readonly byte[] still = new byte[40 * 32]; int hold = 0, fired = 0, smoke = 0;
        protected override void Score(bool first)
        {
            if (first) { for (int i = 0; i < still.Length; i++) still[i] = art[(PuffY + i / 40) * W + PuffX + i % 40]; return; }
            if (m.Ram[0x303] == (Seat | 0x40)) hold = 48; else if (hold > 0) hold--; fired = hold > 0 ? fired + 1 : 0; int want = fired == 0 ? 0 : Math.Min(8, 1 + fired / 5 % 24); if (want == smoke) return; smoke = want;       // a shot every two seconds
            for (int i = 0; i < still.Length; i++) { int x = i % 40, y = i / 40, cx = 4 + want * 3, cy = 18 - want, r = 2 + want * 3 / 2, e = (x - cx) * (x - cx) + (y - cy) * (y - cy) * 2; bool puff = want > 0 && want < 8 && e < r * r && (want < 4 || (x + y & 1) == 0 || e < r * r / 3), flash = want == 1 && x < 10 && Math.Abs(y - 18) < 4 - x / 3; art[(PuffY + y) * W + PuffX + x] = flash ? X1 : puff && zone[(PuffY + y) * W + PuffX + x] == (byte)Z.Crowd ? Wh : still[i]; }
            Tiles(PuffX >> 3, PuffY >> 3, PuffX + 40 >> 3, PuffY + 32 >> 3);
        }
        static char Rig(int x, int y) { return y < 0 || y >= Sails.Length || x < 0 || x >= Sails[y].Length ? '.' : Sails[y][x]; }
        void Ship(int x0, int row0)
        {
            for (int y = -2; y < Sails.Length + 14; y++) for (int x = -2; x < 44; x++)
                {
                    char c = Rig(x, y); if (c == '.') for (int k = 0; k < 9; k++) if (Rig(x + k % 3 - 1, y + k / 3 - 1) != '.' || y >= Sails.Length && x > 3 && x < 34) { c = y >= Sails.Length && (x - 5) % 6 < 2 ? 'w' : 'n'; break; }
                    int p = (row0 + y) * W + x0 + x; if (c != '.' && row0 + y < Foot(x0 + x) - park.High(x0 + x)) Dot(x0 + x, row0 + y, c == 'y' ? X1 : c == 'w' ? Wh : N, Z.Side);
                }
        }
    }
}

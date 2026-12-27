using System;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>Fenway Park for the console's own picture.</summary>
    sealed class FenwayPicture : ParkPicture
    {
        public FenwayPicture(Machine machine, FieldMap ground, CartGame g) : base(machine, ground, g, new byte[] { 0x19, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x0B }) { Open(); }

        protected override void Paint()
        {
            for (int x = 0; x < W; x++) Column(x);
            Behind(); Marks(); Poles();
        }

        /// <summary>One column of the outfield: track, wall, what is on top of it and behind it.</summary>
        void Column(int x)
        {
            const int pen = 520, end = 660, belly = 668; int foot = Foot(x), i = Fenway.Stretch(x), front = (int)Math.Round(H - Fenway.Front(x)); if (x < 96) { People(x, 464, foot + 8); return; }
            // inside the park the cartridge's wall and stands make way for grass; right of Pesky's Pole the seats come round it
            for (int y = foot; y < front; y++) if (zone[y * W + x] != (byte)Z.Flat) Dot(x, y, G, Z.Flat);
            if (x > 624) { int upper = x < end ? front : 330; for (int y = upper; y < H - 160; y++) if ((y < foot || y >= front) && (x >= end || zone[y * W + x] == (byte)Z.Flat || y < front + 60)) Dot(x, y, Fan(x, y), Z.Crowd); int edge = x < belly ? Math.Max(4, (int)Math.Round(H - Fenway.Front(x - 1)) - front + 4) : 0; for (int k = 0; k < edge; k++) Dot(x, front + k, k == edge - 1 ? Wh : E, Z.Side); }
            if (x >= belly) return; int high = Fenway.High(x), top = foot - high;
            for (int y = foot; y < foot + 10; y++) if (zone[y * W + x] == (byte)Z.Flat && art[y * W + x] != Wh && y < H - Fenway.Front(x)) Dot(x, y, B, Z.Flat);                 // warning track
            for (int y = 0; y < top; y++) Dot(x, y, N, Z.Far);
            for (int y = top; y < foot; y++) Dot(x, y, y < top + 2 ? Wh : E, y < top + 2 ? Z.Top : Z.Wall);
            if (Fenway.Wall[i].Part == Fenway.Part.Monster)
            {   // the net on top leans out over the street
                int net = Fenway.NetHigh * 3 / 2; for (int k = 0; k < net; k++) { int y = top - 1 - k, u = x + k, v = x - k; bool post = (x - 100) % 24 == 12, mesh = (u & 3) == 0 || (v & 3) == 0 && (k & 1) == 0; Dot(x, y, post || k == net - 1 || mesh && ((x + y) & 1) == 0 ? Wh : N, Z.Far); } return;
            }
            int seats = top; if (x >= pen && x < end)
            {   // bullpens: grass behind the low fence, then the wall of the bleachers
                int back = foot - Fenway.PenDeep; for (int y = back; y < top; y++) Dot(x, y, G, Z.Flat); seats = back - Fenway.CentreHigh; for (int y = seats; y < back; y++) Dot(x, y, y < seats + 1 ? Wh : E, Z.Wall);
            }
            if (x >= pen && x < end)
            {   // two pens, each with its mound and plate, and a fence between them
                int u = (x - pen) % 70, back = foot - Fenway.PenDeep; for (int y = back; y < top; y++) if (x == 589 || x == 590) Dot(x, y, E, Z.Wall); else if (u > 8 && u < 18 || u > 56 && u < 62) Dot(x, y, y == back + 3 && (u == 12 || u == 13 || u == 59) ? Wh : B, Z.Flat);
            }
            int last = StandTop(x); People(x, last, seats); Dot(x, last - 1, E, Z.Crowd); Dot(x, last - 2, E, Z.Crowd);
        }
        /// <summary>Row of the last bench of the bleachers.</summary>
        static int StandTop(int x) { return x < 488 ? 272 : x < 648 ? 272 + (x - 480) / 48 * 8 + 8 : 328; }

        void Behind()
        {
            // the section behind the pitcher stays empty and dark green, so that the hitters see the ball
            for (int x = 352; x < 416; x++) for (int y = 270; y < Foot(x) - Fenway.CentreHigh; y++) Dot(x, y, y % 6 == 0 ? N : E, Z.Wall);
            // electronic board: the cartridge's own digits in a green frame
            Fill(312, 216, 456, 272, E, Z.Far); Fill(312, 216, 456, 217, Wh, Z.Far); Fill(312, 216, 313, 272, Wh, Z.Far); Fill(455, 216, 456, 272, Wh, Z.Far); Fill(320, 224, 448, 272, K, Z.Far);
            for (int ty = 0; ty < TY; ty++) for (int tx = 40; tx < 56; tx++) if (ty >= 28 && ty < 34) cellKind[ty * TX + tx] = Board; else if (ty >= 25 && ty < 27) cellKind[ty * TX + tx] = Flags;
            // brick houses on the far side of Lansdowne Street
            int[] house = { 32, 56, 400, 56, 88, 384, 88, 96, 392, 208, 224, 312, 264, 288, 264 }; for (int i = 0; i < house.Length; i += 3) House(house[i], house[i + 1], house[i + 2]);
            Tower(120, 280); Tower(224, 200); Tower(672, 224); Sign(176, 280); Flag();
            // far away over right field: a glass slab and a tower with a flat top
            Block(544, 208, 560, 3, 4); Block(592, 224, 616, 4, 3);
            // roofs: right field with the retired numbers, and the end of the left field stand
            Roof(648, 312, 736); Roof(32, 456, 96); Plate(664, 312, 9); Plate(696, 312, 4);
            // the one red seat in the right field bleachers
            Fill(600, 304, 608, 312, N, Z.Crowd); Fill(602, 307, 606, 310, R, Z.Crowd);
        }
        void House(int x0, int x1, int row) { for (int x = x0; x < x1; x++) for (int y = row; y < row + 120; y++) { if (!Sky(x, y)) continue; if (Netted(x, y)) break; int u = (x - x0) & 7, v = (y - row) & 15; Dot(x, y, y < row + 2 ? Wh : u > 1 && u < 5 && v > 5 && v < 12 ? (((x >> 3) * 5 + (y >> 4) * 3) % 4 == 0 ? Wh : K) : B, Z.Far); } }
        bool Netted(int x, int row) { return x >= 100 && x < 314 && row >= Foot(x) - Fenway.MonsterHigh - Fenway.NetHigh * 3 / 2; }
        void Block(int x0, int row, int x1, int sx, int sy) { for (int x = x0; x < x1; x++) for (int y = row; y < 320 && Sky(x, y); y++) Dot(x, y, y > row + 1 && x > x0 && x < x1 - 1 && (x - x0) % sx == 1 && (y - row) % sy == 2 ? Wh : K, Z.Far); }
        /// <summary>A light tower: six by four lamps on a lattice mast.</summary>
        void Tower(int x0, int row)
        {
            for (int y = row + 32; y < H && y < Math.Min(row + 200, x0 > W / 2 ? 298 : H); y++) for (int s = 0; s < 2; s++) { int a = x0 + 10 + s * 20; for (int k = 0; k < 8; k++) if (Sky(a + k, y) && !Netted(a + k, y)) Dot(a + k, y, k == 0 || k == 7 || k == (y & 7) || k == 7 - (y & 7) ? Wh : N, Z.Far); }
            for (int y = 0; y < 32; y++) for (int x = 0; x < 48; x++) { int u = (x & 7) - 3, v = (y & 7) - 3; bool lamp = u >= -2 && u <= 3 && v >= -2 && v <= 3 && !((u == -2 || u == 3) && (v == -2 || v == 3)); Dot(x0 + x, row + y, lamp ? Wh : K, Z.Far); }
        }
        /// <summary>The big square sign beyond left field: a red triangle on white, no name on it.</summary>
        void Sign(int x0, int row) { Fill(x0, row, x0 + 32, row + 32, Wh, Z.Far); for (int y = 0; y < 22; y++) for (int x = 16 - y * 12 / 22; x <= 15 + y * 12 / 22; x++) Dot(x0 + x, row + 5 + y, R, Z.Far); for (int y = row + 32; y < row + 60; y++) for (int x = 2; x < 30; x++) if (Sky(x0 + x, y) && !Netted(x0 + x, y) && (x % 9 == 2 || (x + y) % 9 == 0)) Dot(x0 + x, y, Wh, Z.Far); }
        void Flag()
        {
            for (int y = 208; y < Foot(315) - Fenway.CentreHigh; y++) { Dot(308, y, Wh, Z.Far); Dot(309, y, Wh, Z.Far); }
            for (int y = 0; y < 14; y++) for (int x = 0; x < 24; x++) { int row = 210 + y + (x > 7 && x < 16 ? 1 : 0); Dot(307 - x, row, x < 10 && y < 7 ? ((x + y) % 3 == 0 ? Wh : N) : (y >> 1 & 1) == 0 ? R : Wh, Z.Far); }
        }
        /// <summary>The front edge of a roof, its posts between the seats, and the roof behind it.</summary>
        void Roof(int x0, int row, int x1)
        {
            for (int x = x0; x < x1; x++) { for (int y = row - 14; y < row; y++) Dot(x, y, (y - row & 3) == 0 ? N : E, Z.Far); for (int y = row; y < row + 16; y++) Dot(x, y, y < row + 1 || y == row + 15 ? Wh : E, Z.Top); if ((x - x0) % 28 == 20) for (int y = row + 16; y < row + 64; y++) if (zone[y * W + x] == (byte)Z.Crowd) Dot(x, y, Wh, Z.Crowd); }
        }
        void Plate(int x0, int row, int digit) { Fill(x0, row, x0 + 16, row + 16, Wh, Z.Top); for (int y = 0; y < 7; y++) for (int x = 0; x < 5; x++) if (Big[digit][y * 5 + x] == '#') Fill(x0 + 3 + x * 2, row + 1 + y * 2, x0 + 5 + x * 2, row + 3 + y * 2, R, Z.Top); }

        /// <summary>Foul poles: white, as the cartridge's.</summary>
        void Poles() { for (int y = 272; y < Foot(118); y++) { Dot(117, y, Wh, Z.Pole); Dot(118, y, Wh, Z.Pole); } for (int y = 336; y < H - 229; y++) { Dot(643, y, Wh, Z.Pole); Dot(644, y, Wh, Z.Pole); } }

        // ------------------------------------------------------------------ writing on the walls

        const int BoardX0 = 178, BoardX1 = 288, BoardLow = 9, BoardTop = 39, Inning = 198, Step = 6;
        void Marks()
        {
            Number("315", 124, 14); Number("379", 292, 14); Number("390", 375, 11); Number("420", 474, 11); for (int i = 0; i < 3; i++) { Letter("380"[i], 556 + i * 4, 1, Wh); Letter("302"[i], 628 + i * 4, 1, Wh); }       // small, on the low fence itself
            for (int up = 0; up < Fenway.MonsterHigh; up++) { Dot(312, Foot(312) - 1 - up, Wh, Z.Wall); Dot(313, Foot(313) - 1 - up, Wh, Z.Wall); }
            for (int up = BoardTop; up < Fenway.MonsterHigh - 2; up++) { int row = Foot(172) - up; Dot(171, row, Wh, Z.Wall); Dot(175, row, Wh, Z.Wall); if (up % 4 == 0) Fill(171, row, 176, row + 1, Wh, Z.Wall); }        // the ladder to the net
        }

        // ------------------------------------------------------------------ the scoreboard in the wall

        string last = "";
        /// <summary>The hand-operated board: this game's line score and the lamps for balls, strikes and outs. Painted again when it has changed.</summary>
        protected override void Score(bool first)
        {
            string s = ""; if (game != null) { BoxScore b = game.Box; for (int t = 0; t < 2; t++) { s += game.Set.Lg.Teams[b.TeamOf(t)].Abbr.PadRight(3).Substring(0, 3); for (int i = 0; i < 10; i++) { int v = i < b.Line[t].Count ? b.Line[t][i] : -1; s += v < 0 ? ' ' : v > 9 ? '9' : (char)('0' + v); } s += Two(b.Runs[t]) + Two(b.Hits[t]) + Math.Min(9, b.Errors[t]); } s += "" + (char)('0' + Math.Min(3, game.Balls)) + (char)('0' + Math.Min(2, game.Strikes)) + (char)('0' + Math.Min(2, game.Outs)); }
            if (s == last && !first) return; last = s;
            for (int x = BoardX0; x < BoardX1; x++) for (int up = BoardLow; up < BoardTop; up++) Dot(x, Foot(x) - 1 - up, up == BoardLow || up == BoardTop - 1 || x == BoardX0 || x == BoardX1 - 1 || up == 17 ? Wh : E, Z.Wall);
            if (s.Length > 0)
            {
                for (int t = 0; t < 2; t++)
                {   // dark slots with the number plates in them: ten innings, then runs, hits and errors
                    int up = t == 0 ? 29 : 21, o = t * 18; for (int i = 0; i < 3; i++) Letter(s[o + i], 181 + i * 4, up, Wh); for (int i = 0; i < 10; i++) Slot(s[o + 3 + i], Inning + i * Step, up); for (int i = 0; i < 5; i++) Slot(s[o + 13 + i], Totals[i], up);
                }
                int n = s.Length - 3, at = 200; foreach (string g in new string[] { "B...", "S..", "O.." }) { Letter(g[0], at, 11, Wh); at += 5; for (int i = 1; i < g.Length; i++, at += 5) Lamp(at, i <= s[n] - '0'); n++; at += 6; }
            }
            if (!first) Tiles(BoardX0 >> 3, Foot(BoardX1) - BoardTop - 8 >> 3, (BoardX1 >> 3) + 1, (Foot(BoardX0) >> 3) + 1);
        }
        static readonly int[] Totals = { 262, 266, 271, 275, 281 };
        void Slot(char c, int x, int up) { int row = Foot(x + 1.5) - up - 6; Fill(x - 1, row, x + 4, row + 7, N, Z.Wall); Letter(c, x, up, Wh); }
        void Lamp(int x, bool lit) { int row = Foot(x + 1.5) - 15; Fill(x, row, x + 3, row + 3, lit ? Wh : N, Z.Wall); }
        static string Two(int v) { return Math.Min(99, v).ToString().PadLeft(2); }
    }
}

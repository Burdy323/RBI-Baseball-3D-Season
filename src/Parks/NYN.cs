using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Shea Stadium, New York, 1986: four steep decks in four colours that stop at the poles; the outfield is open, with the giant board, the apple in its top hat, the video screen, the parking lot, and the jets from the airport.</summary>
    public sealed class NYN : Grounds
    {
        public NYN()
        {
            Code = "NYN"; Name = "Shea Stadium"; double[] a = { -45, -36, -29.5, -22, -15, 0, 15, 22, 29.5, 36, 45 }, d = { 338, 358, 371, 385, 396, 410, 396, 385, 371, 358, 338 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 8, i < 2 || i > 8 ? Behind.Pen : Behind.Open, .35); Close();
        }
        public override double Floor(double x, double d)       // the car park is flat; only behind the visitors' bullpen in left there are bleachers
        {
            double a = Math.Atan2((x - HomeX) * FeetX, (Back(x) + d - HomeY) * FeetZ) * 180 / Math.PI; if (a > -42 && a < -31) { double s = (Back(x + 1) - Back(x - 1)) / 2 * FeetZ / FeetX, n = d * FeetZ / Math.Sqrt(1 + s * s) - 18; if (n > 0) return (7 + n * .41) / .6682; }
            return Wall[Stretch(x)].Back == Behind.Pen && d < PenDeep ? 2 : 0;
        }
    }
    sealed class NYNPicture : ParkKit
    {
        // grass, white, night sky, red, earth, black, deep blue; orange seats and poles, blue and green seats, asphalt
        public NYNPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x16, 0x17, 0x0F, 0x01, 0x27, 0x11, 0x1B, 0x2D }) { Open(); }
        const int Body0 = 456, Body1 = 640, BodyTop = 196, BodyLow = 304;       // the giant board
        protected override bool Round { get { return true; } }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? Wh : E; }
        protected override void PenGround(int x, int row0, int row1) { for (int y = row0; y < row1; y++) Dot(x, y, G, Z.Flat); }
        protected override void Poles() { Pole(park.LeftPole, 100, X1); Pole(park.RightPole, 100, X1); }
        protected override void Backdrop()
        {
            // workshops and low houses, trees, a thin spire
            for (int y = 212; y < 300; y++) for (int w = 0; w < (y < 236 ? 1 : y < 262 ? 2 : 4); w++) Behind(288 - (y < 262 ? 0 : 1) + w, y, Wh); Fill(285, 260, 293, 262, Wh, Z.Far);
            for (int i = 0; i < Low.Length; i += 3) House(Low[i], Low[i + 1], Low[i + 2], 286, E, N); for (int x = 0; x < W; x++) for (int y = 292; y < 304; y++) Behind(x, y, G);
            Trees(0, W, x => 284, 330, G, K);
            // the parking lot: asphalt with rows of cars, on both sides round the stadium
            for (int x = 0; x < W; x++) for (int y = 304; y < H; y++) { int line = (y - 304) / 8, v = (y - 304) % 8, u = x % 14, n = x / 14, c = (n * 5 + line * 7 + n * line % 4) % 3; bool empty = line % 3 == 2 || (n * 3 + line * 5) % 11 == 0 || Near(n * 14, 304 + line * 8); Behind(x, y, y == 304 ? Wh : !empty && v > 2 && v < 7 && u < 11 && !(v == 3 && (u < 2 || u > 8)) ? (v == 6 && (u == 2 || u == 8) ? K : c == 0 ? Wh : c == 1 ? R : X2) : X4); }
        }
        /// <summary>Is this place too close to the fence for a car? Behind it the ground stays free, so that no car is cut.</summary>
        bool Near(int x, int row) { for (int c = Math.Max(Left, x); c < Math.Min(Right, x + 11); c++) if (row + 8 > Foot(c) - park.High(c) - 5) return true; return false; }
        static readonly int[] Low = { 256, 280, 270, 296, 312, 266 };
        protected override void Scenery()
        {
            Tower(240, 232, 4, 3, 1, 330); Tower(680, 224, 4, 3, 1, 392);
            // the walls behind the bullpens: a closed white upper line and a clean end
            for (int x = Left; x <= Right; x++) if (Pen(x)) { int top = Foot(x) - Grounds.PenDeep - PenWall, next = x < 384 ? x + 1 : x - 1; bool end = !Pen(next); for (int y = end ? top : Math.Min(top, Foot(next) - Grounds.PenDeep - PenWall + 1); y < (end ? top + PenWall : top + 1); y++) Dot(x, y, Wh, Z.Wall); }
            // low benches and the video screen in left field
            Posts(168, 224, 288, 370, Wh); Fill(160, 240, 232, 288, K, Z.Far); Fill(160, 240, 232, 241, Wh, Z.Far); Fill(168, 248, 224, 280, N, Z.Far); for (int y = -13; y < 14; y++) for (int x = -13; x < 14; x++) { int q = x * x + y * y; if (q < 170) Dot(196 + x, 264 + y, Math.Abs(Math.Abs(x) - 5 - y * y / 30) < 1 ? R : Wh, Z.Far); }
            Tier(-42, -31, 6, 34, 10, 24, 0, X4); Edge(-42, -31, 34, 24, 1, 2, Wh, 0); EndOf(-42, 6, 35, 10, 24); EndOf(-31, 6, 35, 10, 24);
            // the four decks, each in its colour, with a row of lamps on the rim
            foreach (int s in new int[] { -1, 1 }) { Ring(s, 45, 0, 22, 5, 12, X1, Wh, 0, 0); Ring(s, 45.5, 22, 42, 16, 25, X2, Wh, 3, 4); Ring(s, 47, 42, 62, 30, 39, X3, Wh, 3, 4); Ring(s, 49, 62, 92, 45, 60, R, Wh, 3, 4); Lights(s, 49, 92, 64); }
            // batter's eye
            for (int x = 344; x < 424; x++) for (int y = 280; y < Foot(x) - park.High(x); y++) Dot(x, y, y == 280 ? Wh : K, Z.Wall);
            Giant(); BoardFrame(8, 8, K, true); Posts(320, 340, 272, 304, Wh); for (int tx = 40; tx < 56; tx++) if (tx % 4 != 0 || tx == 40) for (int ty = 25; ty < 27; ty++) cellKind[ty * TX + tx] = 0;       // of the flags only their own tiles, so that the jet is seen between them
            Badge("37", 276); Badge("14", 294); foreach (int s in new int[] { -1, 1 }) { Dist("338", s * 42, Wh); Dist("358", s * 34.2, Wh); Dist("371", s * 29, Wh); Dist("396", s * 15, Wh); } Dist("410", 0, Wh);
        }
        bool Pen(int x) { return x >= Left && x <= Right && park.Wall[park.Stretch(x)].Back == Grounds.Behind.Pen; }
        /// <summary>A row of lamps along the rim of a side, one every twelve pixels.</summary>
        void Lights(int s, double from, double d, double h) { double a = s < 0 ? -180 : from, b = s < 0 ? -from : 180; Edge(a, b, d, h, 6, 6, K, 0); int px = -99, py = -99; for (double k = from + 1; k < 128; k += .4) { int x, row; Seen(s * k, d + 3, h, out x, out row); if ((x - px) * (x - px) + (row - py) * (row - py) < 144) continue; px = x; py = row; for (int y = 0; y < 4; y++) for (int i = 0; i < 4; i++) if (y % 3 != 0 || i % 3 != 0) Dot(x - 2 + i, row + y, Wh, Z.Top); } }
        /// <summary>The giant board: line-ups, line score and other games in white bulbs; in the middle of its top a plain square panel with the clock. The board with the cartridge's digits is its left wing.</summary>
        void Giant()
        {
            for (int x = Body0; x < Body1; x++) { int foot = Foot(x) - park.High(x); for (int y = BodyLow; y < foot; y++) if ((x - Body0) % 36 < 3) Dot(x, y, Wh, Z.Far); }
            Fill(Body0, BodyTop, Body1, BodyLow, K, Z.Far); Fill(Body0, BodyTop, Body1, BodyTop + 1, Wh, Z.Far); Fill(Body0, BodyLow - 1, Body1, BodyLow, Wh, Z.Far); Fill(Body0, BodyTop, Body0 + 1, 216, Wh, Z.Far); Fill(Body0, 272, Body0 + 1, BodyLow, Wh, Z.Far); Fill(Body1 - 1, BodyTop, Body1, BodyLow, Wh, Z.Far);
            Fill(528, 170, 568, BodyTop, E, Z.Far); Fill(528, 170, 568, 171, Wh, Z.Far); Fill(528, 170, 529, BodyTop, Wh, Z.Far); Fill(567, 170, 568, BodyTop, Wh, Z.Far); Clock(548, 183, 10, N);
            for (int i = 0; i < Text.Length; i++) { Write(Text[i], Body0 + 8, BodyTop + 3 + i * 7, i == 0 || i == 11 ? X1 : Wh, Z.Far); } Fill(545, BodyTop + 4, 546, BodyTop + 72, X1, Z.Far);
        }
        static readonly string[] Text = { "VISITORS    AVG       NEW YORK    AVG", "1 LF 20   273         1 CF  4   295", "2 2B  6   288         2 2B  6   320", "3 1B 24   301         3 1B 17   310", "4 RF  8   296         4 C   8   255", "5 3B 11   267         5 RF 18   259", "6 CF 33   254         6 LF 25   277", "7 SS  2   231         7 3B 20   298", "8 C  15   240         8 SS  3   218", "9 P  41   118         9 P  16   160", "", "OTHER GAMES", "CHN 3 PIT 1  6    LAN 2 SDN 2  4", "SLN 0 PHI 5  8    HOU 1 SFN 0  3", "MON 7 ATL 6  F    BALL 2 STRIKE 1" };
        /// <summary>A white plate with a retired number on the fence.</summary>
        void Badge(string s, int x) { int row = Foot(x + 5) - 10; Fill(x, row, x + 11, row + 7, Wh, Z.Wall); for (int k = 0; k < 2; k++) for (int y = 0; y < 5; y++) for (int i = 0; i < 3; i++) if (Small[s[k] - '0'][y * 3 + i] == '#') Dot(x + 2 + k * 4 + i, row + 1 + y, E, Z.Wall); }

        // ------------------------------------------------------------------ what moves: the apple and the jet

        const int HatX = 440, HatRow = 296, Rest = 11, Full = 18, JetRow = 200; int up = Rest, last = -1, tick, jet = 262; bool[] clear; byte[] trees;
        static readonly string[] Apple = { "...........ww...........", "..........ww.ggg........", "..........w.ggggg.......", ".....rrrr.w.ggg.rr......", "...rrrrrrrwrrrrrrrrr....", "..rrwwrrrrrrrrrrrrrrr...", ".rrwwrrrrrrrrrrrrrrrrr..", ".rrwrrrrrrrrrrrrrrrrrr..", ".rrwrrrrrrrrrrrrrrrrrr..", ".rrrrrrrrrrrrrrrrrrrrr..", ".rrrrrrrrrrrrrrrrrrrrr..", "..rrrrrrrrrrrrrrrrrrr...", "..rrrrrrrrrrrrrrrrrrr...", "...rrrrrrrrrrrrrrrrr....", "...rrrrrrrrrrrrrrrrr....", "....rrrrrrrrrrrrrrr.....", ".....rrrrrrrrrrrrr......", "......rrrr..rrrr........" };
        static readonly string[] Plane = { ".##...............................", ".###..............................", "..###.............................", "..####............................", "..############################....", "..#n#n#n#n#n#n#n#n#n#n#n#n#nn###..", "..eeeeeeeeeeeeeeeeeeeeeeeeeeeeeee.", "....############################..", "..............#######.............", "............######................", "..........#####..................." };
        protected override void Score(bool first)
        {
            byte[] r = m.Ram; tick++; if (first) { clear = new bool[W * 16]; for (int y = 0; y < 16; y++) for (int x = 0; x < W; x++) clear[y * W + x] = Sky(x, JetRow + y); Jet(true); trees = new byte[32 * 48]; for (int y = 0; y < 48; y++) for (int x = 0; x < 32; x++) trees[y * 32 + x] = art[(HatRow - 24 + y) * W + HatX - 16 + x]; }
            // a home run of the home club: the apple comes out of the hat and stays up while the crowd blinks
            bool now = r[0x22] == 0x0A && r[0x8F] != 0 && game != null && game.Half == 1; if ((tick & 1) == 0) up = now ? Math.Min(Full, up + 1) : Math.Max(Rest, up - 1);
            if (up != last || first) { last = up; Hat(); if (!first) Tiles(HatX - 16 >> 3, HatRow - 24 >> 3, HatX + 16 >> 3, HatRow + 16 >> 3); }
            // between the innings a jet goes over the parking lot
            int cx, cy; if (!first && (tick & 1) == 0 && FieldMap.Camera(m, out cx, out cy) && cx == 256 && cy == 296 && r[0x22] == 3) { Jet(false); if (++jet > 456) jet = 216; Jet(true); Tiles(Math.Max(0, jet - 1 >> 3), JetRow >> 3, (jet + 35 >> 3) + 1, (JetRow + 11 >> 3) + 1); if (jet == 216) Tiles(56, JetRow >> 3, 64, (JetRow + 11 >> 3) + 1); }
        }
        void Jet(bool show) { for (int y = 0; y < Plane.Length; y++) for (int i = 0; i < 34; i++) { char c = Plane[y][i]; int x = jet + i; if (c != '.' && x >= 0 && x < W && clear[y * W + x]) Dot(x, JetRow + y, !show || c == 'n' ? N : c == 'e' ? E : Wh, Z.Far); } }
        void Hat()
        {
            int foot = 312; for (int x = HatX - 16; x < HatX + 16; x++) for (int y = HatRow - 24; y < foot + 8; y++) if (y < Foot(x) - park.High(x)) Dot(x, y, trees[(y - HatRow + 24) * 32 + x - HatX + 16], Z.Far);
            for (int v = 0; v < Apple.Length; v++) { int row = HatRow - up + v; if (row >= HatRow) break; for (int i = 0; i < 24; i++) { char c = Apple[v][i]; if (c != '.') Dot(HatX - 12 + i, row, c == 'r' ? R : c == 'g' ? G : Wh, Z.Far); } }
            for (int y = HatRow; y < foot + 8; y++) { int h = y < HatRow + 3 ? 16 : 11 - (y - HatRow) / 8; for (int x = -h; x < h; x++) if (y < Foot(HatX + x) - park.High(HatX + x)) Dot(HatX + x, y, y == HatRow || y == HatRow + 5 ? Wh : K, Z.Far); }
        }
        /// <summary>A distance painted on the face of the wall in a direction: every digit follows the slope; large, or small where the wall is steep. Never beyond the face; if it does not fit there, the next columns towards centre field are tried.</summary>
        void Dist(string s, double angle, byte ink)
        {
            int at = Col(angle), to = at < 384 ? 1 : -1; for (int step = 0; step < 14; step++) for (int small = 0; small < 2; small++)
                {
                    int w = small == 0 ? 5 : 3, h = small == 0 ? 7 : 5, x0 = at + to * step - s.Length * (w + 1) / 2; int[] row = new int[s.Length]; bool fits = x0 > park.LeftPole + 3 && x0 + s.Length * (w + 1) < park.RightPole - 2; for (int k = 0; k < s.Length && fits; k++) { int lo = 0, hi = H; for (int i = 0; i < w; i++) { int c = x0 + k * (w + 1) + i, f = Foot(c); lo = Math.Max(lo, f - park.High(c) + 2); hi = Math.Min(hi, f); } if (hi - lo < h + small) fits = false; row[k] = lo + (hi - lo - h + 1) / 2; }
                    if (fits) { for (int k = 0; k < s.Length; k++) for (int y = 0; y < h; y++) for (int i = 0; i < w; i++) if ((small == 0 ? Big[s[k] - '0'][y * 5 + i] : Small[s[k] - '0'][y * 3 + i]) == '#') Dot(x0 + k * (w + 1) + i, row[k] + y, ink, Z.Wall); return; }
                }
        }
        /// <summary>One deck on a side of the field, -1 left, 1 right, from its end in the outfield round to behind home: front edge with its shadow, rows of people, the end.</summary>
        void Ring(int s, double from, double d0, double d1, double h0, double h1, byte seats, byte front, int face, int shade) { double a = s < 0 ? -180 : from, b = s < 0 ? -from : 180; Tier(a, b, d0, d1, h0, h1, 44, seats); if (face > 0) Edge(a, b, d0, h0, 2, face, front, shade); EndOf(s * from, d0, d1, h0, h1); }
    }
}

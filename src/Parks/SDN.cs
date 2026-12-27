using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>San Diego Jack Murphy Stadium, 1986: a tall concrete horseshoe with orange and brown seats round left field, a big hole in right field: there one low block of benches, the scoreboard tower between two pillars and the dry slopes of the valley. All round, the old green concrete wall stands close behind the low dark fence.</summary>
    public sealed class SDN : Grounds
    {
        public SDN()
        {
            Code = "SDN"; Name = "San Diego Jack Murphy Stadium"; double[] a = { -45, -34, -27, -20, -13, 0, 13, 20, 27, 34, 45 }, d = { 327, 352, 370, 384, 395, 405, 395, 384, 370, 352, 327 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 8.5, Behind.Seats, .35); Close();
        }
        /// <summary>Top of the concrete wall over the foot of the fence: 17.5 feet, three feet behind it at the poles and fifteen in centre.</summary>
        public static int Concrete(double x) { double c = Math.Cos((x - 384) / 290 * Math.PI / 2); return 32 + (int)Math.Round(10 * Math.Max(0, c)); }
        public override double Floor(double x, double d)
        {
            if (x > 288 && d > Along(x, 461, 62.5, 486, 62.5, 510, 59.5, 534, 66, 558, 65.5, 582, 62, 606, 62, 630, 71, 642, 73)) return 2;       // over the stands and out of the park
            // left of the stairs the two orange decks come forward over the brown seats: there a ball from home comes down on them first
            if (x < 461) { double club = Along(x, 126, 48, 150, 39, 174, 39.5, 198, 36.5, 222, 36.5, 246, 39, 270, 36.5, 294, 40), top = x > 288 ? 999 : Along(x, 126, 64.5, 150, 54.5, 174, 51.5, 198, 48, 215, 52, 222, 55, 246, 53, 270, 47.5); if (d >= top) return 93 + (d - top) * .63; if (d >= club) return 65 + (d - club) * .55; }
            int gap = Concrete(x) - 29; return d < gap ? 2 : 29 + (d - gap) / 2;
        }
        /// <summary>A value that changes with the direction: pairs of x and value, straight between them.</summary>
        static double Along(double x, params double[] p) { int i = 2; while (i < p.Length - 2 && x > p[i]) i += 2; return p[i - 1] + (p[i + 1] - p[i - 1]) * Math.Max(0, Math.Min(1, (x - p[i - 2]) / (p[i] - p[i - 2]))); }
    }
    sealed class SDNPicture : ParkKit
    {
        // grass, white, night sky, orange seats, dirt and brown seats, black, dark green fence; yellow line and figures, orange-red field seats, the green of the old wall, bare concrete
        public SDNPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x27, 0x17, 0x0F, 0x0B, 0x28, 0x16, 0x1B, 0x10 }) { Open(); }
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? X1 : E; }
        protected override void Backdrop()
        {
            // the slopes of the valley: dry brown behind, green bush in front, a few houses
            Hills(0, W, x => 258 - (int)(10 * Math.Sin(((x & ~3) - 452) / 66.0) + 5 * Math.Sin((x & ~3) / 21.0)), H, B, K); for (int i = 0; i < Homes.Length; i += 2) Home(Homes[i], Homes[i + 1]); Hills(0, W, x => 306 - (int)(9 * Math.Sin(((x & ~3) - 500) / 30.0) + 4 * Math.Sin((x & ~3) / 12.0)), H, G, K);
        }
        static readonly int[] Homes = { 666, 268, 690, 260, 712, 272, 738, 276 };
        void Home(int x0, int row) { for (int y = 0; y < 9; y++) for (int x = 0; x < 12; x++) if (y > 3 || x >= 5 - y - y / 2 && x <= 6 + y + y / 2) Behind(x0 + x, row + y, y < 4 ? X2 : (x == 2 || x == 3 || x == 8 || x == 9) && (y == 5 || y == 6) ? K : Wh); }
        protected override void Scenery()
        {
            // the board of coloured lamps between its pillars; floodlights on top, the video screen below the line score, loudspeakers beside it
            foreach (int x in new int[] { 528, 648 }) for (int y = 176; y < Math.Min(372, Foot(x) - 24); y++) for (int k = 0; k < 8; k++) Dot(x + k, y, k == 0 ? Wh : X4, Z.Far);
            Fill(536, 184, 648, 280, K, Z.Far); Fill(536, 184, 648, 185, Wh, Z.Far); Fill(536, 279, 648, 280, Wh, Z.Far); Lamps(536, 648, 176, 1); for (int i = 0; i < Lines.Length; i++) Write(Lines[i], 548, 190 + i * 7, i == 0 ? X1 : Wh, Z.Far);
            Fill(568, 224, 616, 272, Wh, Z.Far); Fill(569, 225, 615, 271, N, Z.Far); for (int y = -17; y < 18; y++) for (int x = -17; x < 18; x++) if (x * x + y * y < 292) Dot(592 + x, 248 + y, Math.Abs(Math.Abs(x) - 7 - y * y / 34) < 1 ? X2 : Wh, Z.Far);
            for (int i = 0; i < 5; i++) { Write(Side[i], 542, 226 + i * 8, X1, Z.Far); Write(Side[i + 5], 620, 226 + i * 8, X1, Z.Far); }
            // the horseshoe: orange-red at the field, brown above it, then two orange decks, all with bare concrete in front; on top a thin canopy on posts with lamps
            foreach (int s in new int[] { -1, 1 })
            {
                double field = 45.5, second = s < 0 ? 8 : 40, club = s < 0 ? -6 : 40, top = s < 0 ? 7 : 41;
                // in fair ground the brown seats come right down to the concrete wall
                double fairA = s < 0 ? -48 : 37, fairB = s < 0 ? -8 : 48; Tier(fairA, fairB, 0, 22, 12, 15, 0, B); Ring(s, field, 0, 22, 5, 13, X2, X4, 0, 0); Tier(s < 0 ? -180 : 37, s < 0 ? -second : 180, 22, 44, 15, 24, 44, B); if (s < 0) EndOf(-8, 0, 44, 12, 24); Edge(s < 0 ? -180 : 45.5, s < 0 ? -45.5 : 180, 22, 15, 2, 4, X4, 3);
                Ring(s, club, 44, 60, 28, 35, R, X4, 5, 4); Ring(s, top, 60, 82, 40, 52, R, X4, 5, 4); double a = s < 0 ? -180 : top, b = s < 0 ? -top : 180; Canopy(a, b, 74, 60, 14, X4, Wh, 28, 10); Lights(s, top, 88, 64);
            }
            // the club deck ends in a stair block with a tall flagpole; then the low block of brown benches
            Stair(456); Tier(9, 40, 0, 42, 22, 32, 40, B); Edge(9, 40, 42, 32, 2, 2, X4, 0); EndOf(9, 0, 44, 22, 33); EndOf(40, 0, 44, 22, 33);
            // the old concrete wall, bare and plain, behind the fence
            for (int x = Left; x <= Right; x++) { int foot = Foot(x), fence = foot - park.High(x); for (int y = foot - SDN.Concrete(x); y < fence; y++) Dot(x, y, X3, Z.Side); }
            // covered seats and the dark sheet behind the pitcher
            for (int x = 290; x < 456; x++) for (int y = 262; y < Foot(x) - SDN.Concrete(x); y++) if (zone[y * W + x] == (byte)Z.Far) Dot(x, y, x >= 344 && x < 424 || y % 4 > 0 ? K : B, Z.Side); for (int x = 360; x < 408; x++) for (int y = Foot(x) - SDN.Concrete(x); y < Foot(x) - park.High(x); y++) Dot(x, y, K, Z.Side);
            BoardFrame(8, 8, K, true); Fill(312, 272, 456, 273, Wh, Z.Side);
            // the bullpens lie on the field: their dirt touches the foul lines
            foreach (int s in new int[] { 0, 1 }) for (int k = 124; k < 178; k++) { int x = s == 0 ? k : W - 1 - k, line = (int)Math.Round(H - 96 - (384 - k) * .501); for (int v = 1; v < 13; v++) { bool plate = (k >= 130 && k < 133 || k >= 168 && k < 171) && v > 5 && v < 8; if (zone[(line + v) * W + x] == (byte)Z.Flat) Dot(x, line + v, plate ? Wh : B, Z.Flat); } }
            foreach (int s in new int[] { -1, 1 }) { Dist("327", s * 42, X1); Dist("370", s * 27, X1); } Dist("405", 0, X1);
        }
        /// <summary>A row of lamps along the rim of a side, one every twelve pixels.</summary>
        void Lights(int s, double from, double d, double h) { double a = s < 0 ? -180 : from, b = s < 0 ? -from : 180; Edge(a, b, d, h, 6, 6, K, 0); int px = -99, py = -99; for (double k = from + 1; k < 128; k += .4) { int x, row; Seen(s * k, d + 3, h, out x, out row); if ((x - px) * (x - px) + (row - py) * (row - py) < 144) continue; px = x; py = row; for (int y = 0; y < 4; y++) for (int i = 0; i < 4; i++) if (y % 3 != 0 || i % 3 != 0) Dot(x - 2 + i, row + y, Wh, Z.Top); } }
        /// <summary>A plain block of concrete with a stairway, and the flagpole on it.</summary>
        void Stair(int x0) { for (int y = 232; y < 306; y++) for (int x = x0; x < x0 + 18; x++) Dot(x, y, y == 232 || x == x0 ? Wh : x > x0 + 5 && x < x0 + 13 && (y - 232) % 18 > 6 && y < 290 ? N : X4, Z.Top); Flag(x0 + 9, 192, 232, false, 18, 11, X2, Wh, true); }
        static readonly string[] Lines = { "123 456 789  R H E", "000 110 0    2 6 1", "010 000 3    4 7 0" }, Side = { "LAN 2", "SFN 1", "", "HOU 4", "ATL 3", "CIN 0", "NYN 5", "", "BALL 1", "OUT 2" };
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

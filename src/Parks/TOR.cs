using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Exhibition Stadium, Toronto, 1986: a football ground. A low open stand goes round home and both lines; the only roof covers one long straight stand that begins close behind left field and runs away past centre. Behind right field lies the unused rest of the football carpet, with the scoreboard far away on it.</summary>
    public sealed class TOR : Grounds
    {
        public TOR()
        {
            Code = "TOR"; Name = "Exhibition Stadium"; double[] a = { -45, -33.75, -19, -9.5, 0, 9.5, 19, 33.75, 45 }, d = { 330, 355, 375, 392, 400, 392, 375, 355, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 12, Behind.Open, .4); Close();
        }
        /// <summary>Row of the foot of the long stand; it ends at column StandEnd.</summary>
        public static double StandFoot(double x) { return 374 - x * .205; }
        public const int StandEnd = 560;
        // flat carpet behind the fence, then the steps of the long stand as it stands in the 3D park (TORModel): its front runs through (-218, 218.4) and (232, 533.4) feet, 0.81917 0.57342 is its way; seven feet up, then 20 rows of 3.3 by 1.75 feet
        public override double Floor(double x, double d) { double px = (x - HomeX) * FeetX + 218, pz = (Back(x) + d - HomeY) * FeetZ - 218.4, along = px * .81917 + pz * .57342, deep = pz * .81917 - px * .57342; return deep < 0 || along < 0 || along > 549.3 ? 0 : (7 + Math.Min(67.5, deep) * .5303) / .6682; }
    }
    sealed class TORPicture : ParkKit
    {
        // turf, white, night sky, blue seats of the long stand, brick red track, black, bright blue; orange-yellow (poles, bulbs), aluminium (also the far towers), teal seats, lighter red of the figures, which nobody could read in the red of the track
        public TORPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x1A, 0x20, 0x0C, 0x11, 0x16, 0x0F, 0x11, 0x27, 0x10, 0x2C, 0x26 }) { m.Cart.Prg[FieldMap.AtPalette + 16] = 0x1A; Open(); }        // the figures' first palette brings the console's backdrop with it: without this the turf would be the green of natural grass
        const int Horizon = 248;
        protected override bool Round { get { return true; } }
        protected override void Poles() { Pole(park.LeftPole, 90, X1); Pole(park.RightPole, 90, X1); }
        static int Front(int x) { return (int)TOR.StandFoot(x); }
        static int Top(int x) { return Front(x) - 66 + x / 34; }        // front edge of the roof; far away everything is a little smaller
        // eight feet of pads, over them four feet of open wire: only its posts and the white line on top are drawn
        protected override byte Face(int x, int up, int high, int i) { return up < 13 ? E : up == 13 || up >= high - 1 || x % 16 == 0 ? Wh : Leave; }
        protected override void Backdrop()
        {
            // behind the stand only trees and the masts are seen; to the right the ground lies open as far as the low halls
            foreach (int x in new int[] { 6, 24, 84, 98, 114, 262, 280, 294, 478, 496, 514, 532 }) Tree(x, Top(x) - 14, 9 + x % 4); for (int x = 0; x < W; x++) for (int y = x < TOR.StandEnd ? Front(x) - 20 : Horizon; y < H; y++) if (zone[y * W + x] == (byte)Z.Far) Dot(x, y, G, y < Foot(x) && x >= Left && x <= Right ? Z.Flat : Z.Far);
            Trees(0, 220, x => 500, H, G, K); Trees(W - 220, W, x => 500, H, G, K);
            // the pair of tall poles behind the stand on the right; at the horizon the halls of the fair and very small the towers of the city with the needle
            Mast(708, 392, 560); Mast(740, 392, 560); foreach (int p in new int[] { 566228, 574218, 583224, 612222, 621212, 630226 }) Fill(p / 1000, p % 1000, p / 1000 + 8, Horizon, X2, Z.Far);
            for (int y = 178; y < Horizon; y++) { int w = y < 194 ? 0 : y < 198 ? 1 : y < 203 ? 4 : y < 205 ? 3 : y < 230 ? 1 : 2; for (int x = 600 - w; x <= 600 + w; x++) Behind(x, y, y > 199 && y < 202 ? K : Wh); }
            Hall(560, 616, 236); Hall(712, 768, 232); Stage(588, 630, 262);
            // the football field goes on: a line every five yards
            for (int k = 2; k < 11; k++) for (int y = Horizon; y < 500; y++) { int x = 392 + k * 24 + (y - Horizon) * 3 / 10; if (y > Side(x) && y < Foot(x)) Dot(x, y, Wh, x <= Right ? Z.Flat : Z.Far); }
            for (int x = 453; x < 638; x++) if (Side(x) < Foot(x)) Dot(x, Side(x), Wh, Z.Flat);
        }
        /// <summary>The side line of the football field, along the stand and beyond it.</summary>
        static int Side(int x) { return x < TOR.StandEnd ? Front(x) + 6 : Horizon + 16; }
        /// <summary>A round crown that looks over the roof.</summary>
        void Tree(int cx, int cy, int r) { for (int y = -r; y < 30; y++) for (int u = -r; u <= r; u++) { int e = u * u + Math.Min(0, y) * y; if (e <= r * r) Behind(cx + u, cy + y, y < 0 && e > (r - 1) * (r - 1) - 1 ? K : G); } }
        /// <summary>The white stage building with its curved roof.</summary>
        void Stage(int x0, int x1, int foot) { for (int x = x0; x < x1; x++) { double u = (x - (x0 + x1 - 1) * .5) / (x1 - x0) * 2; int t = foot - 24 + (int)(u * u * 12); for (int y = t; y < foot; y++) Dot(x, y, y < t + 5 || Math.Abs(u) > .75 ? Wh : y < t + 6 ? X2 : K, Z.Far); } }
        /// <summary>A tall slim light pole.</summary>
        void Mast(int x, int row, int foot) { for (int y = row + 16; y < foot; y++) { Behind(x + 11, y, Wh); Behind(x + 12, y, X3); } Lamps(x, x + 24, row, 2); }
        void Hall(int x0, int x1, int row) { for (int x = x0; x < x1; x++) for (int y = row; y < Horizon; y++) Dot(x, y, y == row ? Wh : y < row + 6 ? N : (x - x0) % 8 < 5 && y > row + 9 && y < row + 14 ? N : Wh, Z.Far); }
        static readonly string[] Gull = { ".##.....##.", "####...####", "...##.##...", ".....#....." };
        protected override void Scenery()
        {
            // the long stand: roof on posts, blue benches full of people, a low wall in front
            for (int x = 0; x < TOR.StandEnd; x++)
            {
                int f = Front(x), r = Top(x); for (int y = r - 12; y < f && y < Foot(x) - (x < Left ? 0 : park.High(x)); y++) { byte c = Fan(x, y); Dot(x, y, y < r ? (y == r - 12 || (y - r) % 4 == 0 ? Wh : E) : y == r || y == r + 7 ? Wh : y < r + 7 ? E : y < r + 13 ? N : y < f - 5 ? c : y == f - 5 ? Wh : E, y < r + 8 ? Z.Top : Z.Crowd); }
                if (x % 32 < 2 || x >= TOR.StandEnd - 2) for (int y = r + 8; y < f; y++) Dot(x, y, Wh, Z.Crowd);
            }
            for (int x = 24; x < TOR.StandEnd - 16; x += 40) if (x + 24 < 304 || x > 456) Lamps(x, x + 24, (Top(x + 12) - 14) / 8 * 8, 1);
            // one low open deck round home and the lines: teal on the left and behind home, bare metal benches on the right
            Tier(-180, -46, 0, 40, 5, 20, 48, X3); Tier(46, 180, 0, 40, 5, 20, 48, X2); for (int d = 36; d >= 0; d -= 4) Edge(46, 140, d, 5 + d * 15 / 40.0, 3, 3, X2, 0); Edge(-180, -46, 40, 20, 2, 3, Wh, 0); Edge(46, 180, 40, 20, 2, 3, Wh, 0); EndOf(-46, 0, 42, 5, 20); EndOf(46, 0, 42, 5, 20);
            // the big scoreboard stands alone, far away
            foreach (int x in new int[] { 648, 740 }) Fill(x, 264, x + 5, 292, E, Z.Far); LampBoard(632, 224, 760, 264, K, X1); LampBoard(672, 212, 720, 226, K, X1);
            // black covers over four blocks in the middle of the stand so that the hitters see the ball; the board on its posts
            for (int x = 344; x < 424; x++) for (int y = 272; y < Front(x); y++) Dot(x, y, (x - 344) % 20 == 0 || x == 423 ? Wh : K, Z.Crowd);
            foreach (int x in new int[] { 328, 436 }) Fill(x, 272, x + 4, Front(x) + 4, Wh, Z.Far); BoardFrame(8, 8, K, true);
            // gulls from the lake over the stand
            foreach (int p in new int[] { 150232, 176222, 648196, 664188, 730202 }) for (int y = 0; y < Gull.Length; y++) for (int x = 0; x < Gull[y].Length; x++) if (Gull[y][x] == '#') Dot(p / 1000 + x, p % 1000 + y, Wh, Z.Far);
            Sign("330", 144, 2, X4, E); Sign("375", Col(-19), 3, X4, E); Sign("400", 384, 3, X4, E); Sign("375", Col(19), 3, X4, E); Sign("330", 624, 2, X4, E);
        }
    }
}

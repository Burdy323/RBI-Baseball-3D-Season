using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Oakland-Alameda County Coliseum, 1986: a round grey bowl of three decks that stops at the poles; the outfield lies open: two low blocks of benches, a grass slope with trees on top, two long black boards on white posts, and the brown-green hills with their houses.</summary>
    sealed class OAKModel : WestModel
    {
        const int Fence0 = 0x33604A, Line0 = 0xE4E6D8, Gold = 0xF2CB2E, Orange = 0xE07B32, Stone = 0xBFBBB0, Grass = 0x629A3F, Olive = 0x8C9348, Tan = 0xAF8A52, FarGreen = 0x5F8455, Bulb = 0xFFF0C4;
        const double Bench0 = 38, Gap = 5.2, Bowl0 = 43;      // the benches reach from here to here; there the bowl begins
        public OAKModel(Render r) : base(r) { }

        static double Bump(double a, double at, double wide) { double u = (a - at) / wide; return Math.Max(0, 1 - u * u); }
        static double Near(double a) { return 40 + 66 * Math.Max(Math.Max(Bump(a, -46, 17), .8 * Bump(a, -20, 15)), Math.Max(.86 * Bump(a, 13, 16), Bump(a, 42, 19))); }
        static double Mid(double a) { return 88 + 54 * Math.Max(Math.Max(.8 * Bump(a, -62, 20), Bump(a, -31, 17)), Math.Max(.9 * Bump(a, 0, 15), Math.Max(Bump(a, 28, 14), .8 * Bump(a, 60, 20)))); }

        protected override void Build()
        {
            // sharp Californian sunlight; red-brown track
            Weather(Day.Clear); SkyTop = 0x2F74D0; SkyMid = 0x68AAE8; SkyLow = 0xDCEAF0; Clouds = .22; Haze = 0xDCE4DE; HazeThick = .2; Track = 0xA66340; Dirt0 = 0xB1713F; Mower = Mow.Chequer; MowWide = 22; Land = 0x7F9448;

            // the low, even, dark green fence with yellow figures
            Wall(-60, 60, Line0, Of(Stuff.Pads, Fence0)); FoulWall(Line0, Of(Stuff.Pads, Fence0)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.6, 2.1, 4.2, "330", Gold); Sign(s * 21.4, 2.1, 4.2, "375", Gold); } Sign(0, 2.1, 4.2, "400", Gold);
            Poles(0xF7CB2B, 70, true); Dugouts(0x35704E, Line0, 0x1F2A22); FoulPens(150, 0x6B4A30);

            // the bowl: orange below, green and brownish seats above, bare concrete in front of each deck; a narrow rim
            Edge low = FoulSeats(Bowl0, new Tier { Rows = 13, Seats = new int[] { Orange }, People = .46, Shell = Stone }); Tier up = new Tier { Rows = 6, Rise = 1.7, Seats = new int[] { 0x5E7A42, 0x6E6A40, 0x4C7E4E }, Bands = Pattern.Mixed, People = .4, Face = Stone, FaceOf = Stuff.Cast, FaceHigh = 5, Shell = Stone };
            Edge mid = Deck(Walls, 45, 315, low.D - 13, low.Y + 9, up); up = up.Copy(); up.Rows = 12; up.Rise = 2; up.Seats = new int[] { 0x3F7F4A, 0x4C7E4E, 0x5A7040 }; up.Back = 5; Edge top = Deck(Walls, 48, 312, mid.D - 9, mid.Y + 11, up);

            // the outfield: benches on a concrete base, a gap in the middle with dark green boxes behind the pitcher
            Edge e = new Edge(); Tier bench = new Tier { Rows = 10, Kind = Sit.Benches, Seats = new int[] { 0xC7AE84 }, People = .58, Ground = true, Face = Stone, BackRgb = Stone, Back = 4, Shell = Stone };
            foreach (int s in new int[] { -1, 1 }) e = Deck(Walls, s < 0 ? -Bench0 : Gap, s < 0 ? -Gap : Bench0, 1.5, 8.8, bench);
            Bank(Walls, -Gap, Gap, 1.2, .6, 12, 4.6, Grass, 81); Bank(Walls, -Gap, Gap, 12, 4.6, e.D + 1, 16, Grass, 81); WallAt(Walls, -Gap + .3, Gap - .3, 12, 0, 25, 0x3E7056, Of(Stuff.Boards, 0x2C5742)); for (int i = 0; i < 5; i++) { Vec p = Beyond((i - 2) * (Gap - .3) / 2, 12 * 1.3 - .4, 0); Still.Ink(0x3E7056, 47); Beam(Still, p, p + Up * 25.4, .5, 6); }
            foreach (int s in new int[] { -1, 1 }) Bank(Walls, s < 0 ? -Bowl0 : Bench0, s < 0 ? -Bench0 : Bowl0, 1.2, 1.4, e.D + 1, 16, Grass, 81);

            // grass slope, wooden fence, a row of round trees; on it the two long boards on white posts with a very tall light standard behind each
            Bank(Walls, -Bowl0, Bowl0, e.D + 1, 16, 82, 32, Grass, 81); Bank(Walls, -Bowl0 - 4, Bowl0 + 4, 82, 32, 250, 32, Mul(Grass, .95), 81, 80); Rail(83.5, 32);
            for (double a = -44; a <= 44; a += 3.1) if (Math.Abs(Math.Abs(a) - 36.2) > 3.2 && Math.Abs(Math.Abs(a) - 26) > 1.5 && !Under(On(Walls, a, 93 + 3 * Math.Sin(a * 3), 0), a < 0 ? -26 : 26)) Put(Leaf.Round, On(Walls, a, 93 + 3 * Math.Sin(a * 3), 31.5), 4.4 + .5 * Math.Sin(a * 5), Math.Sin(a * 7) > 0 ? 0x4C9A3F : 0x3F8A3A, a * 40);
            foreach (int s in new int[] { -1, 1 })
            {
                Vec m = On(Walls, s * 26, 64, 62), n = Home(m), x = RightOf(n); Still.Ink(White, 47); Slab(Still, m - n * 1.8, x * 58, Up * 15.6, n * 1.4); LampBoard(m, 113, 28.4, s < 0 ? "~|{innings}|R|H|E\n~{away}|{awayline}|{awayruns}|{awayhits}|{awayerrors}\n~{home}|{homeline}|{homeruns}|{homehits}|{homeerrors}" : "<AT BAT  {batter}|{avg}\n<PITCHER  {pitcher}|{era}\nBALL {balls}    STRIKE {strikes}    OUT {outs}", Bulb, Board0, 0, .1); Legs(m - n * 2.6, n, 98, 14, 47, 4, .8, White); if (s < 0) { BoardMid = m; BoardFace = n; BoardWide = 104; }
                Vec t = On(Walls, s * 26, 88, 31), k = Home(t), z = RightOf(k); Still.Ink(White, 47); for (int i = 0; i < 4; i++) Beam(Still, t + z * (i * 7 - 10.5), new Vec(t.X, 146, t.Z) + z * (i * 7 - 10.5), .8, 7); Tower(new Vec(t.X, 143, t.Z), 156, 11, 4, Mast.None);
                Fly(Beyond(s * 7.2, 74, 16), 92, 19, s < 0 ? Flag.Stars : Flag.Plain, 0x2F7A4E, Gold); int[] c = { 0xC8433B, Gold, 0xF1F1EA, 0x2F7A4E, 0xC8433B, Gold, 0xF1F1EA }; for (int i = 0; i < 7; i++) Fly(On(Walls, s * (9.6 + i * 1.25), e.D + 6, 16.5), 19, 6, Flag.Plain, c[i], c[i]);
            }

            // gum trees, the long line of the East Bay hills with houses far away; a green bank outside the bowl
            double[] g = { -11.5, 122, 54, -9.4, 140, 62, -13.5, 134, 50, 10.4, 126, 58, 12.6, 142, 64, 14.6, 128, 50, -37, 118, 52, -39.5, 132, 60, 38, 120, 56, 40.5, 134, 50, -4, 150, 48, 4.4, 146, 52 }; for (int i = 0; i < g.Length; i += 3) Gum(Beyond(g[i], g[i + 1], 31), g[i + 2], 0x6E9A4A);
            Rolling(-112, 112, 540, 190, Near, Tan, 81, 0, 18); Rolling(-104, 104, 660, 200, Mid, Olive, 81, 0, 18); Rolling(-97, 97, 820, 200, a => 178 + 12 * Math.Sin(a * .07 + .5) + 7 * Math.Sin(a * .19), FarGreen, 81, .1, 18);
            Town(-52, 52, 330, 470, new Homes { Front = Front.Wood, Wide0 = 24, Wide1 = 32, Deep = 24, High0 = 13, High1 = 17, Gap = 60, Street = 66, Share = .42, Walls = new int[] { 0xF0EADA, 0xE7DCC2, 0xEDE6DA }, Roofs = new int[] { 0x6E5A50, 0x8A5644, 0x5F6468 } }); Trees(-60, 60, 300, 500, 130, 5, Leaf.Round, 0x4F7F3C, 0x5D8A42, 0x6C9348);
            Mound(Walls, 62, 298, new double[] { top.D + 1.7, 54, top.D + 40, 30, top.D + 104, -.5 }, new int[] { 0x7A9246, 81, 0x7A9246, 81 }); Trees(76, 284, 215, 330, 90, 7.5, Leaf.Round);
        }
        protected override double LandAt(Vec p) { return Math.Max(base.LandAt(p), Math.Max(Roll(p, 540, 190, Near), Roll(p, 660, 200, Mid)) - .5); }

        /// <summary>Whether a tree would stand right below one of the long boards.</summary>
        bool Under(Vec p, double at) { Vec m = On(Walls, at, 64, 0), n = Home(m), d = p - m; return Math.Abs(Vec.Dot(d, RightOf(n))) < 64 && Math.Abs(Vec.Dot(d, n)) < 9; }

        /// <summary>The wooden fence on top of the slope.</summary>
        void Rail(double d, double y) { Line l = Walls.Part(-Bowl0 - 3.5, Bowl0 + 3.5).Even(d, 9); Still.Ink(0xA9794E, 47); for (int i = 0; i < l.P.Count; i++) { Vec p = l.At(i, d, y); Beam(Still, p - Up, p + Up * 5, .4, 5); if (i + 1 < l.P.Count) foreach (double h in new double[] { 2, 4 }) Beam(Still, p + Up * h, l.At(i + 1, d, y + h), .3, 4); } }
    }
}

using System;
using System.Collections.Generic;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Arlington Stadium, Texas, 1986: a sunken bowl without a roof on a hot evening; pale blue bleachers in one unbroken curve from pole to pole, and all along their top a wall of large pictures with five boards in it.</summary>
    sealed class TEXModel : OpenModel
    {
        const int Royal = 0x2A44A8, Pale = 0x93B9D8, Brown = 0x7A4335, Maroon = 0x7C2B30, Cream = 0xEFE8D8, Orange = 0xD9582E, Green = 0x2C6E46, Amber = 0xFFB13B, Night = 0x17191B, Sand = 0xC8B08A, Plain = 0x8E9C52;
        const double Rim = 24;          // so high lies the land round the sunken field
        public TEXModel(Render r) : base(r) { }
        double back, foot, head;        // the wall of pictures: depth, lower and upper edge

        protected override void Build()
        {
            // the end of a very hot day: a huge sky, yellow and red above the horizon
            Weather(Day.Evening); SkyTop = 0x3F74BE; SkyMid = 0xA6B9D6; SkyLow = 0xF8BE86; Clouds = .34; Haze = 0xEFC79C; HazeThick = .26; SunFrom = new Vec(-.52, .78, -.36); SunLight = 1; SkyLight = .56; Land = Plain; Mower = Mow.Rings; MowWide = 22; GrassDark = 0x4A8A2C; GrassLight = 0x5D9C33; Track = 0xB65238; Dirt0 = 0xB4633F;

            // an even royal blue fence, white numbers, bullpens on the grass beside the lines
            Wall(-60, 60, White, Of(Stuff.Boards, Royal)); FoulWall(White, Of(Stuff.Boards, Royal)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 43.6, 3.4, 4.8, "330", White); Sign(s * 21.4, 3.4, 4.8, "380", White); } Sign(0, 3.4, 4.8, "400", White);
            Poles(0xF4CB2E, 78, true); Dugouts(0x8FBFE4, White, 0x1B2430); FoulPens(150, Royal);

            // one deep deck all the way round: dark red-brown chairs beside the lines, pale blue benches behind them and round the whole outfield, with one walk half way up
            double top = HighAt(0); Tier brown = new Tier { Rows = 9, Seats = new int[] { Brown }, People = .5, Shell = -1, Back = 0 }, pale = new Tier { Rows = 10, Kind = Sit.Benches, Seats = new int[] { Pale }, People = .46, Ground = true, Shell = -1, Back = 0, Section = 40 }; Edge low = FoulSeats(45, brown); double far = Turn(1) + .02, eye = 5;
            Deck(Walls, -far, -eye, 1.5, top, pale); Edge e = Deck(Walls, eye, far, 1.5, top, pale); Deck(Walls, -eye, eye, 1.5, top, new Tier { Rows = 4, Kind = Sit.Cover, Seats = new int[] { Green }, People = 0, Ground = true, Shell = -1, Back = 0 }); Deck(Walls, -eye, eye, 14.7, top + 5.4, new Tier { Rows = 6, Seats = new int[] { 0x5E3A2C }, Bands = Pattern.Rows, People = 0, Ground = true, Shell = -1, Back = 0, Section = 28, Face = Green });
            Tier rear = pale.Copy(); rear.Rows = 12; rear.Back = 2.5; rear.BackRgb = Royal; rear.Shell = Sand; rear.ShellOf = Stuff.Cast; rear.Face = Royal; rear.Lift = delegate(double a) { return Climb(a) * (top + .9); }; Walkway(e.D - .4, 39.4, low.Y - Climb(45) * (top + .9)); Edge rim = Deck(Walls, -180, 180, 39, 13.4, rear);

            // small upper deck behind home, two levels of boxes at both its sides
            Edge u = Deck(Walls, 101, 259, rim.D - 16, rim.Y - Climb(45) * 0 + 12, new Tier { Rows = 12, Rise = 1.9, Seats = new int[] { Pale }, Kind = Sit.Benches, People = .6, Face = Royal, Posts = 32, Shell = Sand }); int boxes = Still.N; foreach (int s in new int[] { 1, -1 }) { double a = s > 0 ? 82 : 261.5, b = s > 0 ? 98.5 : 278; for (int k = 0; k < 2; k++) Range(Walls, a, b, rim.D + 3 + k * 3, rim.D + 26, Rim + 2 + k * 13 + 6, Rim + 2 + k * 13 + 19, Cream, 0xB9B2A2, Of(Stuff.Plain, Cream, 4.4), Of(Stuff.Plain, 0x2D3C48, 10.4), Of(Stuff.Plain, k == 0 ? Cream : Royal)); Range(Walls, a, b, rim.D + 4, rim.D + 25, 0, Rim + 8, Sand, Sand, Of(Stuff.Cast, Sand)); } Raise(boxes); Wing(101, 104, rim.D - 16, .42, d => rim.Y + rear.Back + Math.Min(.3, Math.Min(.1 + (d - rim.D) * .13, (d - rim.D) * .4242)));

            // the wall of pictures on the rim of the bleachers: panels and boards in turn, as wide as the outfield
            back = rim.D + 1.8; foot = 13.4 + rear.Rows * rear.Rise + top + .9; head = foot + 40; WallAt(Walls, -46, 46, back, 0, head, Royal, Of(Stuff.Cast, Sand, foot), Of(Stuff.Metal, Royal));
            { Vec n, p = Chord(Walls, 0, back, 70, out n); Board(p + n * 1.2 + Up * (Mid + .6), 64, Night, 0, 2); }
            Screen(-33, 48, 28, "~CHI|01|4\n~STL|30|5\n~SF|02|3\n~LA|10|7", Amber); Screen(-17, 48, 28, "~NY|003|5TH\n~DET|010|6\n~KC|200|3RD\n~MIL|000|2", White); Screen(19.4, 86, 28, "~|{innings}|R|H|E\n~{away}|{awayline}|{awayruns}|{awayhits}|{awayerrors}\n~{home}|{homeline}|{homeruns}|{homehits}|{homeerrors}\nBALL {balls}|STRIKE {strikes}|OUT {outs}", Amber); Screen(34.2, 38, 28, "{time}\n98\u00B0", White);
            Panel(-46, -44, Orange); Panel(-44, -42, White); Panel(-42, -39.4, Green); Panel(38.2, 41, Green); Panel(41, 43.6, White); Panel(43.6, 46, Orange);
            BatBall(-25); Star(-9.1); Cactus(9.1); Boot(28.2);
            Fly(Rim0(-5), 26, 15, Flag.Plain, 0xF4F2EC, 0xC8433B); Fly(Rim0(0), 30, 16, Flag.Stars); Fly(Rim0(5), 26, 15, Flag.Plain, 0xF4F2EC, Royal);

            // lamps on tall masts, flat dry land with cars, low houses, trees and a water tower
            foreach (int s in new int[] { -1, 1 }) { Tower(On(Walls, s * 30, back + 11, 0), 142, 8, 5, Mast.Lattice, 0xC2C8C8, 9); Tower(On(Walls, s * 13, back + 11, 0), 142, 8, 5, Mast.Lattice, 0xC2C8C8, 9); foreach (double a in new double[] { 62, 80.5 }) Tower(On(Walls, s * a, rim.D + 32, 0), 112, 8, 5, Mast.Lattice, 0xC2C8C8, 9); }
            int land = Still.N; Bank(Walls, -180, 180, rim.D + 1.6, Rim, rim.D + 520, Rim, Plain, 81); Stay(land);
            foreach (int s in new int[] { -1, 1 }) Lot(s < 0 ? -560 : 268, -300, s < 0 ? -268 : 560, 190, .55, 0x8D8B84, Rim + .2, delegate(Vec p) { return true; });
            Trees(-60, 60, 260, 520, 150, 7, Leaf.Round, 0x5E8A3A, 0x6E9440, 0x4F7C38); Trees(60, 300, 330, 560, 150, 7, Leaf.Round, 0x5E8A3A, 0x6E9440, 0x4F7C38); Water(At(-20, 640, Rim)); LensBack = 2.7; LensRight = 6; LensHigh = 40;
        }

        /// <summary>The walk between the lower and the upper rows, all the way round.</summary>
        void Walkway(double d0, double d1, double y) { Still.Ink(0xBDB9AE, 44); Line l = Walls; for (int i = 0; i + 1 < l.P.Count; i++) { double y0 = y + Climb(l.A[i]) * (HighAt(0) + .9), y1 = y + Climb(l.A[i + 1]) * (HighAt(0) + .9); Still.Quad(l.At(i, d0, y0 - .02), l.At(i + 1, d0, y1 - .02), l.At(i + 1, d1, y1 - .02), l.At(i, d1, y0 - .02), Up); } }
        /// <summary>A place on the upper edge of the wall of pictures.</summary>
        Vec Rim0(double a) { Vec n; return Chord(Walls, a, back + .6, 2, out n) - n * .5 + Up * head; }
        double Mid { get { return foot + 22; } }
        Vec Spot0(double a, double wide, out Vec n) { Vec p = Chord(Walls, a, back - .8, wide, out n); return p + n * .1 + Up * Mid; }
        /// <summary>A plain picture panel of the wall, with a white frame line.</summary>
        /// <summary>A flat painted board, half feet to either side, before the curved wall: the ground of a picture.</summary>
        Vec Canvas0(double a, double half, int rgb, out Vec n) { Vec p = Spot0(a, half * 2, out n) + n * .3; Plate(Still, p, n, .8, rgb, 47, Box(-half, -16.8, half, 16.8)); return p; }
        void Panel(double a, double b, int rgb) { WallAt(Walls, a + .12, b - .12, back - .8, foot + 3.4, head - 1.4, -1, Of(Stuff.Boards, rgb)); }
        /// <summary>One of the lamp boards in the wall of pictures.</summary>
        void Screen(double a, double wide, double high, string text, int lamp) { Vec n, p = Spot0(a, wide + 4, out n); LampBoard(p + n * 1, wide, high, text, lamp, Night, 0, 1.6, 0, 0, n); }

        void BatBall(double a) { Vec n, p = Canvas0(a, 27, Green, out n); Plate(Still, p + n * .4, n, .7, 0xC98A4C, 47, 13, 13.6, 15.4, 12, 1.4, -8.2, -9, -13.4, -10.4, -12.2, -.6, -6.4); Plate(Still, p + n * .5, n, .9, 0xF6F3EA, 47, Disc(-8, 5.6, 5.2, 5.2, 20)); foreach (int s in new int[] { -1, 1 }) for (int i = -2; i <= 2; i++) Plate(Still, p + n * .62, n, .3, 0xC8433B, 47, Box(-8 + s * (3.2 - Math.Abs(i) * .35) - .3, 5.6 + i * 1.5 - .5, -8 + s * (3.2 - Math.Abs(i) * .35) + .3, 5.6 + i * 1.5 + .5)); }
        /// <summary>One white star on blue beside a white and a red field.</summary>
        void Star(double a) { Vec n, p = Canvas0(a, 27, White, out n); Plate(Still, p + n * .3, n, .5, 0x26479C, 47, Box(-26, -15.8, -9, 15.8)); Plate(Still, p + n * .3, n, .5, 0xC8403A, 47, Box(-9.06, -15.8, 26, 0)); for (int i = 0; i < 5; i++) { double w = Math.PI / 2 + i * 2 * Math.PI / 5; Plate(Still, p + n * .5, n, .3, 0xF6F3EA, 47, -17.5 + Math.Cos(w) * 6.6, Math.Sin(w) * 6.6, -17.5 + Math.Cos(w + .628) * 2.6, Math.Sin(w + .628) * 2.6, -17.5, 0, -17.5 + Math.Cos(w - .628) * 2.6, Math.Sin(w - .628) * 2.6); } }
        void Cactus(double a)
        {
            Vec n, p = Canvas0(a, 27, White, out n), x = RightOf(n); Plate(Still, p + n * .3, n, .5, 0xE98A3A, 47, Disc(9, 4.5, 8, 8, 24)); Plate(Still, p + n * .4, n, .5, 0xD59A5C, 47, Box(-26, -15.8, 26, -10.4)); Vec c = p + n * .9; Still.Ink(0x3C8F45, 47); Vec q = c - x * 6; Beam(Still, q - Up * 11, q + Up * 10, 2.1, 9); Still.Ball(q + Up * 10, 2.1, 2.1, 2.1, 6);
            foreach (int s in new int[] { -1, 1 }) { Vec j = q + x * (s * 6.4) + Up * (s < 0 ? -2.6 : -.4); Beam(Still, q + Up * (s < 0 ? -2.6 : -.4), j, 1.4, 7); Still.Ball(j, 1.45, 1.45, 1.45, 5); Beam(Still, j, j + Up * 6.4, 1.4, 7); Still.Ball(j + Up * 6.4, 1.4, 1.4, 1.4, 5); }
        }
        void Boot(double a)
        {
            Vec n, p = Canvas0(a, 15, White, out n); const int Hide = 0xA5663A, Dark2 = 0x5E3A26; Plate(Still, p + n * .3, n, .6, Hide, 47, Box(-6.4, -9, 1.2, 12)); Plate(Still, p + n * .34, n, .6, Hide, 47, -6.2, -9.6, 9.8, -9.6, 10.2, -7.6, 7, -5, 1.2, -2.6, -6.2, -4);
            Plate(Still, p + n * .4, n, .6, Dark2, 47, Box(-6.7, 10, 1.5, 12.6)); Plate(Still, p + n * .4, n, .6, 0x3A2A22, 47, Box(-6.6, -11, 10.4, -9.5)); Plate(Still, p + n * .42, n, .6, 0x3A2A22, 47, Box(-6.6, -13.2, -2.4, -10.9)); foreach (double y in new double[] { 6.6, 3.4, .2 }) Plate(Still, p + n * .4, n, .3, 0xF0D8A0, 47, Box(-5.2, y, 0, y + .7));
        }
        /// <summary>A water tower on six legs.</summary>
        void Water(Vec p) { Far.Ink(0xDDE3E2, 47); for (int i = 0; i < 6; i++) { double w = i * Math.PI / 3; Vec o = new Vec(Math.Cos(w), 0, Math.Sin(w)); Beam(Far, p + o * 17, p + o * 12 + Up * 74, 1.1, 5); } Beam(Far, p, p + Up * 74, 2, 7); Far.Ball(p + Up * 86, 21, 14, 21, 9); Far.Ink(0x5D8BBE, 47); Far.Tube(new Vec[] { p + Up * 83, p + Up * 89 }, new double[] { 21.1, 21.1 }, 20); }
        protected override double LandAt(Vec p) { return Rim; }
    }
}

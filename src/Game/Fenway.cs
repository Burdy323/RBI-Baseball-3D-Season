using System;
using RbiSeason.Nes;

namespace RbiSeason.Game
{
    /// <summary>
    /// Fenway Park as it stood in 1987, laid out on the cartridge's field: its shape, and the rules for balls and fielders at its walls.
    /// The cartridge's own park is smaller than a real one (230 feet to a pole that says 330, 330 to a centre that says 400), so Fenway is drawn together in the same way: 0.697 of the real feet along the foul lines,
    /// 0.826 in dead centre. All measures here are the cartridge's field pixels: x to the right, y to centre field, home plate = (384, 96); heights straight up, 0.67 feet each.
    /// </summary>
    public static class Fenway
    {
        // ------------------------------------------------------------------ shape

        /// <summary>One corner of the outfield wall. H: its height from here to the next corner. Part: what stands behind that stretch.</summary>
        public struct Corner { public readonly double X, Y; public readonly int H; public readonly Part Part; public Corner(double x, double y, int h, Part p) { X = x; Y = y; H = h; Part = p; } }
        public enum Part { Monster, Centre, Triangle, Bullpen, RightField, End }

        public const int MonsterHigh = 64, CentreHigh = 28, PenHigh = 10, RightHigh = 8, NetHigh = 24, PenDeep = 16;
        /// <summary>
        /// Foot of the outfield wall from the left field corner round to the right field pole. Real distances: left pole 310 (the wall said 315), end of the Monster 379, centre 390, deepest corner 420, bullpens 383 and 380, Pesky's Pole 302.
        /// From the Belly to the pole the wall comes back below itself: there it is the lower limit of the field (Front), everywhere else the upper one (Back).
        /// </summary>
        public static readonly Corner[] Wall = {
            new Corner(100, 220, MonsterHigh, Part.Monster), new Corner(314, 368.5, CentreHigh, Part.Centre), new Corner(496, 391.5, CentreHigh, Part.Triangle), new Corner(520, 357, PenHigh, Part.Bullpen),
            new Corner(660, 298, RightHigh, Part.RightField), new Corner(668, 278, RightHigh, Part.RightField), new Corner(664, 258, RightHigh, Part.RightField), new Corner(655, 242.5, RightHigh, Part.RightField), new Corner(643.5, 229.5, RightHigh, Part.End) };
        const int Belly = 5, FrontX = 628;                       // Wall[Belly]: farthest to the right; FrontX: where the foul wall leaves the cartridge's line and turns to the pole
        public const double LeftPole = 117.5, RightPole = 643.5;

        /// <summary>Number of the stretch of wall that closes the field towards centre at this column.</summary>
        public static int Stretch(double x) { int i = 0; while (i < Belly - 1 && x >= Wall[i + 1].X) i++; return i; }
        static double On(int i, double x) { Corner a = Wall[i], b = Wall[i + 1]; return a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X); }
        /// <summary>Field y of the outfield wall's foot at a column.</summary>
        public static double Back(double x)
        {
            if (x <= Wall[0].X) return 320 - x > 240 ? 240 : 320 - x; if (x >= Wall[Belly].X) return Wall[Belly].Y; return On(Stretch(x), x);
        }
        /// <summary>Lower limit of the field at a column: the stands along the foul lines and behind home, and right of Pesky's Pole the wall itself.</summary>
        public static double Front(double x)
        {
            double m = x < 384 ? x : 768 - x; if (x >= Wall[Belly].X) return Wall[Belly].Y; if (x > RightPole) { for (int i = Belly; i + 1 < Wall.Length; i++) if (x >= Wall[i + 1].X) return On(i, x); }
            if (x > FrontX) return 180 + (229.5 - 180) * (x - FrontX) / (RightPole - FrontX); return m >= 304 ? 16 : m <= 80 ? 240 : 320 - m;
        }
        public static int High(double x) { return Wall[Stretch(x)].H; }

        /// <summary>
        /// Height of what lies d pixels behind the outfield wall: the net over the Monster, the bleachers, the bullpens and the wall behind them, the seats in the right field corner.
        /// Behind the net a ball drops onto Lansdowne Street: it is gone as soon as the net hides it.
        /// </summary>
        public static double Floor(double x, double d)
        {
            switch (Wall[Stretch(x)].Part)
            {
                case Part.Monster: return d < NetHigh / 2.0 ? MonsterHigh + d * 2 : Math.Max(0, MonsterHigh + NetHigh * 1.5 - d);
                case Part.Bullpen: return d < PenDeep ? 2 : CentreHigh + (d - PenDeep) / 2;
                default: return High(x) + d / 2;
            }
        }
    }

    /// <summary>Fenway Park as one of the parks to play in.</summary>
    public class FenwayGround : Grounds
    {
        public FenwayGround() { Code = "BOS"; Name = "Fenway Park"; Wall = new Corner[Fenway.Wall.Length]; for (int i = 0; i < Wall.Length; i++) Wall[i] = new Corner(Fenway.Wall[i].X, Fenway.Wall[i].Y, Fenway.Wall[i].H, Behind.Seats, Fenway.Wall[i].Part == Fenway.Part.Monster ? .55 : .42); LeftFielder = 262; LeftPole = Fenway.LeftPole; RightPole = Fenway.RightPole; }
        public override double Back(double x) { return Fenway.Back(x); }
        public override double Front(double x) { return Fenway.Front(x); }
        public override int High(double x) { return Fenway.High(x); }
        public override double Floor(double x, double d) { return Fenway.Floor(x, d); }
        protected override double RightEnd { get { return Fenway.RightPole; } }
        protected override double SideFrom { get { return Fenway.Front(628); } }
        protected override int CornerHigh { get { return Fenway.RightHigh; } }
    }
}

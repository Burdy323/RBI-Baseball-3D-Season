using System;

namespace RbiSeason.Game
{
    /// <summary>
    /// What each club wears. A cartridge uniform has two colours: the trim (cap, sleeves, shoes) and the shirt. The menus take their team colours from the same two numbers.
    /// </summary>
    public static class Uniform
    {
        public const int Skin = 0x26, Black = 0x0F; const double Apart = 28;

        /// <summary>Shirts for one game, visitors first. The home club wears its own; the visitors change to grey or white when the two would look alike.</summary>
        public static int[] Shirts(Team away, Team home)
        {
            int v = away.Shirt; if (Distance(v, home.Shirt) < Apart) foreach (int other in new int[] { 0x10, 0x20 }) if (Distance(other, home.Shirt) >= Apart) { v = other; break; }
            return new int[] { v, home.Shirt };
        }

        /// <summary>How different two NES colours look (CIE Lab; about 2 is just noticeable).</summary>
        public static double Distance(int a, int b) { double[] p = Lab(RbiSeason.Nes.Ppu.Rgb[a & 63]), q = Lab(RbiSeason.Nes.Ppu.Rgb[b & 63]); return Math.Sqrt((p[0] - q[0]) * (p[0] - q[0]) + (p[1] - q[1]) * (p[1] - q[1]) + (p[2] - q[2]) * (p[2] - q[2])); }
        static double[] Lab(int rgb)
        {
            double r = Lin(rgb >> 16 & 255), g = Lin(rgb >> 8 & 255), b = Lin(rgb & 255), x = F((.4124 * r + .3576 * g + .1805 * b) / .9505), y = F(.2126 * r + .7152 * g + .0722 * b), z = F((.0193 * r + .1192 * g + .9505 * b) / 1.089);
            return new double[] { 116 * y - 16, 500 * (x - y), 200 * (y - z) };
        }
        static double Lin(int v) { double c = v / 255.0; return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4); }
        static double F(double t) { return t > .008856 ? Math.Pow(t, 1 / 3.0) : 7.787 * t + 16 / 116.0; }
    }
}

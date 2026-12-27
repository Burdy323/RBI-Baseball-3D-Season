using System;
using RbiSeason.App;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.Parks
{
    /// <summary>Atlanta-Fulton County Stadium, 1986: natural grass; a free-standing fence of clear plastic in an even curve, behind it a strip with the bullpens, then the dark concrete wall of the stadium, 22 feet high.</summary>
    public sealed class ATL : Grounds
    {
        public const int Concrete = 36;
        public ATL()
        {
            Code = "ATL"; Name = "Fulton County Stadium"; double[] a = { -45, -39.5, -34, -28, -22, -16.5, -11, -5.5, -1.7, 0, 1.7, 5.5, 11, 16.5, 22, 28, 34, 39.5, 45 }, d = { 330, 345, 359, 373, 385, 392, 397, 401, 402.2, 402, 402.2, 401, 397, 392, 385, 373, 359, 345, 330 }; for (int i = 0; i < a.Length; i++) At(a[i], d[i], 10, Behind.Pen, .35); Close();
        }
        public override double Floor(double x, double d)
        {
            double u = Math.Abs(x - 384), pen = PenDeep + .7 + Math.Max(0, u - 130) * .05 + Math.Max(0, u - 235) * .25 + Math.Max(0, u - 271) * 1.4; if (d < pen) return 2;
            double up = 47 + Math.Max(0, u - 90) * .07; if (u < 214 && d >= up) return 101 + (d - up) * 1.05; if (u >= 214 && u < 252 && d >= 49 + (u - 223) * .25) return 62 + (d - 49 - (u - 223) * .25) * .8;       // here it strikes the front of the deck above
            return Concrete + (d - pen) * .52;
        }
    }
    sealed class ATLPicture : RoundBowl
    {
        // grass, white, night sky, orange, red clay, black, green-black concrete; yellow lamps, light blue seats, red among the orange, grass behind dark plastic
        const byte Lamp = X1, Light = X2, Red = X3, Through = X4;
        public ATLPicture(Machine m, FieldMap f, CartGame g) : base(m, f, g, new byte[] { 0x19, 0x20, 0x0C, 0x27, 0x17, 0x0F, 0x0B, 0x28, 0x21, 0x16, 0x0A }) { Open(); }
        protected override int PenWall { get { return 0; } }
        /// <summary>The fence: dark plastic one can see the bullpens through, thin posts, a light line on top.</summary>
        protected override byte Face(int x, int up, int high, int i) { return up >= high - 2 ? Lamp : Math.Abs(x - 384) % 24 == 12 ? E : Through; }
        protected override void Scenery()
        {
            Ribbon(0, 50, -4, 16, 0, 0, Z.Flat, (s, t, x, y) => G); Ribbon(0, 52, 16, 16.1, 0, 36, Z.Wall, (s, t, x, y) => E); Mounds(89, 485, 4, B); Wall();
            // light blue seats down to the dark wall, a narrow deck half of it for the press, the huge orange one
            Bank(50, 180, -2, 17, 6, 34, Light); Bank(0, 180, 17, 30, 37, 44, Light); Bank(0, 180, 30, 36, 47, 51, Light);
            Ribbon(0, 180, 36, 62, 56, 67, Z.Crowd, Mixed(R, Red, 60));
            Front(0, 180, 16, 36, 0, 1, Wh, 0); Front(0, 180, 30, 46, 2, 3, Wh, 2); Front(0, 180, 36, 56, 2, 4, Light, 2);
            // the white ring of the roof; the lamps lie on it in long rows, there are no towers
            Front(0, 180, 62, 67, 3, 3, Wh, 0); Ribbon(0, 180, 65, 66, 67, 77, Z.Far, (s, t, x, y) => { double u = Mod(Math.Abs(s) + 31, 90); if (u > 62 || Math.Abs(s) > 310) return Leave; if (u < 1.4 || u > 60.6 || (int)(t * 10.9) % 5 == 0 && (Math.Abs(s) < 220 || t < .05 || t > .95)) return K; return Mod(u - 2, 5) < 3.4 || Math.Abs(s) > 220 && Mod(u, 20) > 1.4 ? Wh : K; });       // the last rows are seen from the side: no single lamps there, they would only be noise
            BoardFrame(8, 8, K, false);
            foreach (int s in new int[] { -22, 0, 22 }) Figures(s == 0 ? "402" : "385", Col(s), 4, false, Wh, Leave);
        }
        /// <summary>The dark wall of the stadium behind the bullpens: blank blue panels in centre and in right field, between them the two long black boards.</summary>
        void Wall()
        {
            int l0 = Col(-25), l1 = Col(-10), r0 = Col(7), r1 = Col(24), p0 = Col(27); for (int x = Left; x <= Right; x++)
            {
                int foot = Foot(x) - Grounds.PenDeep, top = foot - ATL.Concrete; bool board = x >= l0 && x < l1 || x >= r0 && x < r1, edge = x == l0 || x == l1 - 1 || x == r0 || x == r1 - 1, panel = x >= 344 && x < 424 || x >= p0 && x < p0 + 36, blue = x < 424 ? (x - 344) % 27 < 26 : (x - p0) % 18 < 17; if (!board && !panel) continue; if (panel) while (foot > top && art[(foot - 1) * W + x] != E) foot--;       // down to the grass of the bullpen
                for (int y = top; y < foot; y++) { int k = y - top; Dot(x, y, board ? edge ? Wh : x / 4 * 4 > (x < 384 ? l0 : r0) + 5 && x / 4 * 4 + 7 < (x < 384 ? l1 : r1) && Writing(x, x / 4 - (x < 384 ? l0 : r0) / 4 - 2, y - (Foot(x / 4 * 4 + 1) - Grounds.PenDeep - ATL.Concrete) - 5) ? Lamp : K : blue && k > 5 && y < foot - 3 ? Light : E, Z.Wall); }
            }
        }
        /// <summary>Lamps that look like writing: columns of names and figures.</summary>
        static bool Writing(int x, int c, int k) { int u = x % 4, r = k / 7; if (k < 0 || k > 27 || k % 7 == 0 || k % 7 == 6 || u == 3 || c % 12 == 5 || c % 12 > 9 || c % 12 > 8 && r % 2 == 1) return false; string g = Small[(c * 7 + r * 11) % 10 + (c % 12 < 5 ? 10 : 0)]; return g[(k % 7 - 1) * 3 + u] == '#'; }
    }
}

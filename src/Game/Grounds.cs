using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.Game
{
    /// <summary>
    /// A ballpark laid out on the cartridge's field: the shape of its outfield, and the rules for balls and fielders at its walls.
    /// The cartridge's own park is smaller than a real one (230 feet to a pole that says 330, 330 to a centre that says 400), so every park is drawn together in the same way: 0.697 of the real feet along the foul lines,
    /// 0.826 in dead centre. All measures here are the cartridge's field pixels: x to the right, y to centre field, home plate = (384, 96); heights straight up.
    /// </summary>
    public abstract class Grounds
    {
        // ------------------------------------------------------------------ shape

        /// <summary>What a ball finds behind a stretch of wall. Seats: people on steps. Pen: a bullpen, then seats. Open: nothing, it falls out of sight.</summary>
        public enum Behind { Seats, Pen, Open }
        /// <summary>One corner of the outfield wall. H: its height from here to the next corner; Soft: how much of its speed a ball keeps that strikes it straight.</summary>
        public struct Corner { public readonly double X, Y, Soft; public readonly int H; public readonly Behind Back; public Corner(double x, double y, int h, Behind b, double soft) { X = x; Y = y; H = h; Back = b; Soft = soft; } }

        /// <summary>The club's three letters in the tables (BAL, NYA ...), and the name of the park.</summary>
        public string Code, Name;
        /// <summary>Corners from the left field corner to the right field corner. The poles stand at LeftPole and RightPole.</summary>
        public Corner[] Wall; public double LeftPole, RightPole;
        /// <summary>Where the left fielder waits, 0: where the cartridge puts him.</summary>
        public int LeftFielder;
        public const double HomeX = 384, HomeY = 96, FeetX = 63.64 / 111, FeetZ = 63.64 / 57;       // feet per pixel across and in depth
        public const double PerFoot = 1.65;                                                        // pixels of height for one real foot of wall
        public const int PenDeep = 16;

        /// <summary>A place of the real park on the cartridge's field. angle: degrees from dead centre, -45 the left foul line, 45 the right one; feet: the real distance from home plate. Beyond 400 feet the field is drawn together more, so that the board still finds its place.</summary>
        public static void Spot(double angle, double feet, out double x, out double y)
        {
            double a = angle * Math.PI / 180, k = .697 + .129 * Math.Max(0, Math.Cos(2 * a)), f = (feet <= 400 ? feet : 400 + (feet - 400) * .5) * k; x = HomeX + f * Math.Sin(a) / FeetX; y = HomeY + f * Math.Cos(a) / FeetZ;
        }
        public static int Pixels(double feetHigh) { return Math.Max(6, (int)Math.Round(feetHigh * PerFoot)); }

        readonly List<Corner> plan = new List<Corner>();
        /// <summary>The next corner of the wall, from the left field pole to the right field pole: angle, real feet from home, real height in feet from here to the next corner, what is behind, how lively a ball comes back.</summary>
        protected void At(double angle, double feet, double high, Behind behind, double soft) { double x, y; Spot(angle, feet, out x, out y); if (plan.Count > 0 && x < plan[plan.Count - 1].X + 2) x = plan[plan.Count - 1].X + 2; plan.Add(new Corner(x, y, Pixels(high), behind, soft)); }
        protected void At(double angle, double feet, double high) { At(angle, feet, high, Behind.Seats, .42); }
        /// <summary>To be called after the last corner: carries the wall on from both poles to the low walls in front of the seats.</summary>
        protected void Close()
        {
            Corner a = plan[0], b = plan[1], y = plan[plan.Count - 2], z = plan[plan.Count - 1]; LeftPole = a.X; RightPole = z.X; double ex, ey; End(a.X, a.Y, a.X - b.X, a.Y - b.Y, out ex, out ey); plan.Insert(0, new Corner(ex, ey, a.H, a.Back, a.Soft));
            End(2 * HomeX - z.X, z.Y, y.X - z.X, z.Y - y.Y, out ex, out ey); plan[plan.Count - 1] = new Corner(z.X, z.Y, y.H, y.Back, y.Soft); plan.Add(new Corner(2 * HomeX - ex, ey, y.H, y.Back, y.Soft)); Wall = plan.ToArray();
        }
        static double Side(double m) { return m >= 304 ? 16 : m <= 80 ? 240 : 320 - m; }
        /// <summary>From a pole on in this direction until the low side wall comes; if the wall would run along the foul line, straight outwards. Given and returned as on the left side.</summary>
        static void End(double x, double y, double dx, double dy, out double ex, out double ey)
        {
            double l = Math.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l; if (dx > -.25) { dx = -.6; dy = -.8; } ex = x; ey = y; for (int i = 0; i < 80 && ey > Side(ex) && ex > 48; i++) { ex += dx * .5; ey += dy * .5; } ey = Math.Max(ey, Side(ex));
        }

        /// <summary>Number of the stretch of wall that closes the field towards centre at this column.</summary>
        public virtual int Stretch(double x) { int i = 0; while (i < Wall.Length - 2 && x >= Wall[i + 1].X) i++; return i; }
        /// <summary>Field y of the outfield wall's foot at a column.</summary>
        public virtual double Back(double x) { if (x <= Wall[0].X || x >= Wall[Wall.Length - 1].X) return Side(x < HomeX ? x : 2 * HomeX - x); int i = Stretch(x); Corner a = Wall[i], b = Wall[i + 1]; return a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X); }
        /// <summary>Lower limit of the field at a column: the stands along the foul lines and behind home.</summary>
        public virtual double Front(double x) { return Side(x < HomeX ? x : 2 * HomeX - x); }
        public virtual int High(double x) { return Wall[Stretch(x)].H; }
        /// <summary>Height of what lies d pixels behind the outfield wall.</summary>
        public virtual double Floor(double x, double d) { Corner c = Wall[Stretch(x)]; return c.Back == Behind.Open ? Math.Max(0, c.H - d) : c.Back == Behind.Pen ? d < PenDeep ? 2 : 14 + (d - PenDeep) / 2 : c.H + d / 2; }
        // only Fenway's right field comes round below the pole
        protected virtual double RightEnd { get { return 1e9; } }
        protected virtual double SideFrom { get { return 0; } }
        protected virtual int CornerHigh { get { return 8; } }

        // ------------------------------------------------------------------ rules

        /// <summary>Places in the cartridge's program where the park has a say: limits of the field for a ball or a fielder, a ball in the air, a ball that has struck a wall.</summary>
        static readonly int[] HookAt = { AtBack, AtFront, AtBall, AtCarom };
        const int AtBack = 0x0E9B1, AtFront = 0x0E9D5, AtBall = 0x0CA92, AtCarom = 0x0CCF1, AtLeftFielder = 0x0DA1F, AtLineUmpires = 0x09F8B;

        /// <summary>Opens the park on a console: marks the places in the program, and moves the left fielder in from the wall where it is near.</summary>
        public static void Open(Machine m, Grounds park) { m.Park = park; foreach (int h in HookAt) m.Hooks[h] = 1; byte[] p = m.Cart.Prg; Umpires(p, park.LeftPole, park.RightPole); if (park.LeftFielder > 0) { p[AtLeftFielder] = (byte)park.LeftFielder; p[AtLeftFielder + 1] = (byte)(park.LeftFielder >> 8); } }

        /// <summary>The two umpires at the foul lines stand on the line, a few steps in front of the poles; the cartridge has them where its own poles are.</summary>
        static void Umpires(byte[] p, double left, double right) { int l = Math.Max(112, (int)left + 18), r = Math.Min(656, (int)right - 18); p[AtLineUmpires] = (byte)(96 + (384 - l) / 2); p[AtLineUmpires + 2] = (byte)l; p[AtLineUmpires + 4] = (byte)(96 + (r - 384) / 2); p[AtLineUmpires + 6] = (byte)r; p[AtLineUmpires + 7] = (byte)(r >> 8); }

        /// <summary>To be called for every marked place of the program; anything that is not the park's business is left alone.</summary>
        public static void Rule(Machine m, int at)
        {
            Grounds park = m.Park as Grounds; if (park == null) return; byte[] r = m.Ram; int o = (r[0x36] | r[0x37] << 8) & 0x7FF;
            switch (at)
            {
                case AtBack: { int v = (int)Math.Ceiling(park.Back(Word(r, o + 4))); r[0xAC] = (byte)v; r[0xAD] = (byte)(v >> 8); } break;
                case AtFront: { int v = (int)Math.Ceiling(park.Front(Word(r, o + 4))); r[0xAE] = (byte)v; r[0xAF] = (byte)(v >> 8); } break;
                case AtBall: park.Ball(m, r, o); break;
                case AtCarom: park.Carom(m, r, o); break;
            }
        }
        static int Word(byte[] r, int a) { return r[a] | r[a + 1] << 8; }
        static double Speed(byte[] r, int a) { return (short)Word(r, a) / 256.0; }
        static void Put(byte[] r, int a, double v) { int k = (int)Math.Round(v * 256); r[a] = (byte)k; r[a + 1] = (byte)(k >> 8); }
        bool Inside(double x, double y) { return y < Math.Ceiling(Back(x)) && (x <= RightEnd || y >= Front(x)); }

        /// <summary>
        /// A ball in the air that is not over the field. The cartridge has a ramp there; these walls are upright: a ball that crosses the line lower than the wall comes back, any other flies on until it is lower than what is behind.
        /// </summary>
        void Ball(Machine m, byte[] r, int o)
        {
            int xi = Word(r, o + 4), yi = Word(r, o + 2); if (Inside(xi, yi)) return; double back = Back(xi); bool corner = xi > RightEnd && yi < back; if (!corner && yi < Math.Ceiling(back)) return;
            double x = xi + r[o + 7] / 256.0, y = yi + r[o + 6] / 256.0, h = Word(r, o + 9) + r[o + 8] / 256.0, vy = Speed(r, 0x13C), vx = Speed(r, 0x13E); if (corner && y < SideFrom) return;       // far down the side: the cartridge's own seats
            bool down = r[0x17C] != 0 || r[o + 1] >= 0x0A, from = Inside(Math.Floor(x - vx), Math.Floor(y - vy)); double d = corner ? 0 : y - back;
            if (down || from && h < High(xi))
            {   // the wall: the ball stays where it was before this step
                if (from) { Place(r, o + 4, o + 7, x - vx); Place(r, o + 2, o + 6, y - vy); }
                r[o + 11] = 0; m.Cpu.PC = 0xCB5E; return;
            }
            int floor = Math.Max(2, Math.Min(255, (int)Math.Round(corner ? CornerHigh : Floor(xi, d)))); r[0x23] = r[0xC9] = (byte)floor; m.Cpu.PC = 0xCB20;       // from here on the cartridge: fair or foul, and is it down?
        }
        /// <summary>The same decision for a ball that is only thought of. 0: over the field; 1: the wall, and the ball stays where it was; 2: the wall; 256 and more: over the wall, 256 + height of what is below it.</summary>
        internal int Meets(int xi, int yi, double y, double x, double y0, double x0, double h, bool down)
        {
            if (Inside(xi, yi)) return 0; double back = Back(xi); bool corner = xi > RightEnd && yi < back; if (!corner && yi < Math.Ceiling(back) || corner && y < SideFrom) return 0;
            bool from = Inside(Math.Floor(x0), Math.Floor(y0)); if (down || from && h < High(xi)) return from ? 1 : 2; return 256 + Math.Max(2, Math.Min(255, (int)Math.Round(corner ? CornerHigh : Floor(xi, corner ? 0 : y - back))));
        }
        static void Place(byte[] r, int whole, int part, double v) { int k = (int)Math.Floor(v * 256 + .5); r[part] = (byte)k; r[whole] = (byte)(k >> 8); r[whole + 1] = (byte)(k >> 16); }

        /// <summary>A ball leaves the outfield wall as from a mirror, slower: hard off concrete and steel, dull off pads, dead in ivy. The cartridge would send it back the way it came.</summary>
        void Carom(Machine m, byte[] r, int o)
        {
            double vx = Speed(r, 0x13E), vy = Speed(r, 0x13C); if (!Reflect(Word(r, o + 4) + r[o + 7] / 256.0, Word(r, o + 2) + r[o + 6] / 256.0, ref vx, ref vy)) return; Put(r, 0x13E, vx); Put(r, 0x13C, vy); m.Cpu.PC = 0xCD27;
        }
        /// <summary>What the wall next to a place makes of a ball's speed. False: no wall there, or the ball is not on its way into it.</summary>
        public bool Reflect(double x, double y, ref double speedX, ref double speedY)
        {
            double best = 9, nx = 0, nz = 0, soft = 0; for (int i = 0; i + 1 < Wall.Length; i++)
            {
                double ax = (x - Wall[i].X) * FeetX, az = (y - Wall[i].Y) * FeetZ, dx = (Wall[i + 1].X - Wall[i].X) * FeetX, dz = (Wall[i + 1].Y - Wall[i].Y) * FeetZ, l = Math.Sqrt(dx * dx + dz * dz), k = Math.Max(0, Math.Min(1, (ax * dx + az * dz) / (l * l))), ex = ax - dx * k, ez = az - dz * k, e = Math.Sqrt(ex * ex + ez * ez);
                if (e < best) { best = e; nx = -dz / l; nz = dx / l; soft = Wall[i].Soft; }
            }
            double vx = speedX * FeetX, vz = speedY * FeetZ, into = vx * nx + vz * nz; if (best >= 9 || into <= 0) return false;
            double sx = vx - nx * into, sz = vz - nz * into; speedX = (sx * .75 - nx * into * soft) / FeetX; speedY = (sz * .75 - nz * into * soft) / FeetZ; return true;
        }
    }
}

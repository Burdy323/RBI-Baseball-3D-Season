using System;

namespace RbiSeason.App
{
    /// <summary>
    /// The camera of the batting view. One perspective camera reproduces the drawn centre panel; the windows on third and first base are parallel views at 30 degrees.
    /// World: feet; the tip of home plate is the origin, x to the right (first base side), y up, z towards centre field.
    /// Screen: the cartridge's own 256x240 picture in edge coordinates (pixel n covers n to n+1), x right, y down, so nothing here depends on the window size.
    /// The camera looks level along +z and sees the ground through a lens shift: upright cards that face it keep their exact 2D shape at any distance.
    /// </summary>
    public static class BatCam
    {
        public const double Focal = 410.6;      // screen lines per unit of (feet across / feet away)
        public const double High = 25.77;       // feet above the ground
        public const double Back = 45.34;       // feet behind the tip of the plate
        public const double Horizon = -28.36;   // screen line of the horizon, above the top of the picture
        public const double Middle = 128;       // screen column straight ahead

        public enum Pane { Centre, Left, Right }

        /// <summary>Feet from the camera (along z) of the ground seen on a screen line.</summary>
        public static double Depth(double line) { return Focal * High / (line - Horizon); }
        /// <summary>Height and width in feet of one screen pixel on an upright card whose foot stands on this line.</summary>
        public static double FeetPerPixel(double footLine) { return High / (footLine - Horizon); }
        /// <summary>Ground point seen at a screen point of the centre panel.</summary>
        public static void Ground(double sx, double sy, out double x, out double z) { double d = Depth(sy); x = (sx - Middle) * d / Focal; z = d - Back; }
        public static void Project(double x, double y, double z, out double sx, out double sy) { double d = z + Back; sx = Middle + Focal * x / d; sy = Horizon + Focal * (High - y) / d; }

        /// <summary>
        /// Texture coordinate that paints the drawn background on the ground: screen column = s / q, screen line = t / q. All three are linear in x and z, so hand
        /// them to the hardware as a homogeneous coordinate (glTexCoord4 with s / width, t / height, 0, q). Plain s, t at the corners of one big quad would bend the picture.
        /// </summary>
        public static void Paint(double x, double z, out double s, out double t, out double q) { q = z + Back; s = Middle * q + Focal * x; t = Horizon * q + Focal * High; }

        // The windows: looking to centre field, 30 degrees down, no perspective. 5 pixels per foot makes the runner 5.5 ft tall.
        public const double WindowScale = 5, ThirdX = 23.5, FirstX = 232.5, BagY = 80.5, Bag = 63.64, Sin = .5, Cos = .8660254037844386;
        /// <summary>
        /// Both matrices move the picture this many cartridge pixels up and to the left. Without it the centres of output pixels fall exactly on the edges of cartridge pixels
        /// whenever the enlargement is not a whole number (4.5 times on a 1080-line screen), and rounding then frays those edges.
        /// </summary>
        public const double Hair = 0.002;
        static double BagX(Pane p) { return p == Pane.Left ? ThirdX : FirstX; }
        static double Side(Pane p) { return p == Pane.Left ? -Bag : Bag; }
        public static void WindowGround(Pane p, double sx, double sy, out double x, out double z) { x = Side(p) + (sx - BagX(p)) / WindowScale; z = Bag - (sy - BagY) / (WindowScale * Sin); }
        public static void WindowProject(Pane p, double x, double y, double z, out double sx, out double sy) { sx = BagX(p) + (x - Side(p)) * WindowScale; sy = BagY - ((z - Bag) * Sin + y * Cos) * WindowScale; }
        public const double WindowFeetPerPixel = 1 / (WindowScale * Cos);       // on an upright card, down the screen; across it is 1 / WindowScale

        /// <summary>
        /// World to clip matrix (column major, for column vectors) of the centre camera for a viewport that shows the screen rectangle x0,y0 - x1,y1. The rectangle may be
        /// larger than the picture: a 16:9 picture of the full 240 lines is x0 = -85.33, x1 = 341.33. Stretching the viewport gives the cartridge's wider pixels.
        /// </summary>
        public static double[] Matrix(double x0, double y0, double x1, double y1, double near, double far)
        {
            x0 += Hair; x1 += Hair; y0 += Hair; y1 += Hair; double w = x1 - x0, h = y1 - y0, a = (far + near) / (far - near), b = -2 * far * near / (far - near), cx = (2 * Middle - x0 - x1) / w, cy = (y0 + y1 - 2 * Horizon) / h; double[] m = new double[16];
            m[0] = 2 * Focal / w; m[5] = 2 * Focal / h; m[8] = cx; m[9] = cy; m[10] = a; m[11] = 1; m[12] = cx * Back; m[13] = cy * Back - 2 * Focal * High / h; m[14] = a * Back + b; m[15] = Back; return m;
        }

        /// <summary>The same for a window. Depth runs over the given number of feet to either side of the bag.</summary>
        public static double[] WindowMatrix(Pane p, double x0, double y0, double x1, double y1, double reach)
        {
            x0 += Hair; x1 += Hair; y0 += Hair; y1 += Hair; double w = x1 - x0, h = y1 - y0, s = WindowScale; double[] m = new double[16]; m[0] = 2 * s / w; m[12] = (2 * (BagX(p) - Side(p) * s) - x0 - x1) / w;
            m[5] = 2 * s * Cos / h; m[9] = 2 * s * Sin / h; m[13] = (y0 + y1 - 2 * (BagY + Bag * Sin * s)) / h; m[6] = -Sin / reach; m[10] = Cos / reach; m[14] = -Bag * Cos / reach; m[15] = 1; return m;
        }

        /// <summary>Where one object of the batting view stands. The foot point is the point of the ground under the anchor of its sprite.</summary>
        public struct Spot
        {
            public Pane In; public double X, Z;            // feet
            public double FootX, FootY;                    // screen point of the anchor: column and line of the object, line = lower edge of the lowest pixels
            public double Across, Up;                      // feet per sprite pixel of its card
            public double Height;                          // ball only: feet above the ground
            public double Size;                            // ball only: drawn diameter in pixels
        }

        /// <summary>
        /// Object table entry (16 bytes at ram[at]) to world, for objects the cartridge has just drawn. Byte 5 of the runners is left over from the last field play and means
        /// nothing here. The table read after Machine.RunFrame belongs to the NEXT picture; keep the result for one frame to match Ppu.Frame. On frames in which the cartridge
        /// draws no figure at all (the whole substitution menu, the first frames of phase 0A, now and then a frame it could not finish in time) keep the previous figures: they
        /// stay on the screen until the sprite memory is cleared (every y = EF), and the table may already have been wiped for the next scene.
        /// </summary>
        public static Spot Find(byte[] ram, int at)
        {
            Spot s = new Spot(); int type = ram[at]; double sx = ram[at + 4], sy = ram[at + 2];
            if (type == 0)
            {
                int f = ram[at + 15]; if ((f == 1 || f == 2) && (ram[1] & 4) == 0) sx += (ram[1] & 2) != 0 ? 1 : -1;       // a drop ball trembles by a pixel until it drops
                Ball(sx, sy, ram[at + 11], sy >= 128 ? 6 : 4, ref s); return s;
            }
            s.In = type == 2 ? Pane.Right : type == 4 ? Pane.Left : Pane.Centre; s.FootX = sx; s.FootY = sy;
            if (s.In == Pane.Centre) { Ground(sx, sy, out s.X, out s.Z); s.Across = s.Up = FeetPerPixel(sy); }
            else { WindowGround(s.In, sx, sy, out s.X, out s.Z); s.Across = 1 / WindowScale; s.Up = WindowFeetPerPixel; }
            return s;
        }

        /// <summary>Is the pitched ball in the picture that this table belongs to? State 3 is the flight; in state 4 it is drawn one last time when it meets the bat or the batter.</summary>
        public static bool BallShown(byte[] ram, int at) { int y = ram[at + 2]; return ram[at] == 0 && (ram[at + 1] == 3 || ram[at + 1] == 4 && y > 0 && y < 0xE0); }

        /// <summary>Ball in flight: centre of the drawn ball and the number of lines its shadow lies below it (object byte 0B). The shadow gives the ground point, the gap the height.</summary>
        public static void Ball(double sx, double sy, double gap, double size, ref Spot s)
        {
            s.In = Pane.Centre; s.FootX = sx; s.FootY = sy + gap; Ground(sx, sy + gap, out s.X, out s.Z); s.Across = s.Up = FeetPerPixel(sy + gap); s.Height = gap * s.Up; s.Size = size;
        }

        /// <summary>The catcher is drawn as a cap and shoulders cut off by the lower edge of the panel. Crouching 4.2 ft tall he squats here; the height is exact so that the top of the cap falls on screen line 216.</summary>
        public const double CatcherZ = -9.1, CatcherTall = High - (216 - Horizon) * (CatcherZ + Back) / Focal;
        public static double CatcherX(double column) { return (column - Middle) * (CatcherZ + Back) / Focal; }
    }
}

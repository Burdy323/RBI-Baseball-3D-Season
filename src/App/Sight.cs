using System;

namespace RbiSeason.App
{
    /// <summary>
    /// The cartridge's cameras for the modern view. Angles and places are the console's own; the picture may be wider or show a little more.
    /// Screen units: the console's 256 x 240 picture (x right, y down), of which lines 8 to 232 are visible.
    /// </summary>
    static class Sight
    {
        // Field view. The console draws field point (x, y) with height h at column x - camX, line 240 - (y - camY) - h, all in pixels. That is a view from 30.9 degrees above, with the diamond a true square.
        public const double HomeX = 384, HomeY = 96, FeetX = 63.64 / 111, FeetZ = 63.64 / 57;          // feet per pixel across, and per pixel of depth
        public static readonly double Sin = FeetX / FeetZ, Cos = Math.Sqrt(1 - Sin * Sin), FeetUp = FeetX / Cos;       // Sin of the camera's downward angle; FeetUp: feet of height per pixel
        /// <summary>Field pixel to world. Heights are the console's, so players are giants: 14 pixels = 9.4 feet. Use FieldMan as their size.</summary>
        public static Vec FromField(double x, double y, double h) { return new Vec((x - HomeX) * FeetX, h * FeetUp, (y - HomeY) * FeetZ); }
        /// <summary>Size of a player in the field view: as tall as his sprite.</summary>
        public const double FieldMan = 1.5;
        /// <summary>How far away the field camera is. The console's picture has no perspective at all; from here men and shadows stand within three of its pixels, a high ball within eight.</summary>
        public const double FieldFar = 9000;

        /// <summary>Field camera for the console's camera place, for a picture of the given width / height. Zoom 1 = the console's 224 lines fill the height; 1.1 shows 10 percent more.</summary>
        public static Lens Field(double camX, double camY, double aspect, double zoom)
        {
            Lens l = new Lens(); Vec at = FromField(camX + 128, camY + 120, 0), dir = new Vec(0, -Sin, Cos); l.Eye = at - dir * FieldFar; l.Look = dir; l.Focus = at; double half = Math.Max(112 * zoom, 130 / aspect) * FeetX; l.Reach = (float)(half * Math.Max(aspect, 2.2) * 1.12);
            l.Clip = Mat.Mul(Lensing(half / FieldFar, aspect, FieldFar - 330, FieldFar + 420), ViewFrom(l.Eye, dir)); return l;
        }
        /// <summary>Hitting camera: the cartridge's (25.8 ft high, 45.3 ft behind the plate, level), showing the screen rectangle x0,y0 - x1,y1. The console's centre panel is 72,8 - 184,232.</summary>
        public static Lens Batting(double x0, double y0, double x1, double y1)
        {
            Lens l = new Lens(); l.Eye = new Vec(0, BatCam.High, -BatCam.Back); l.Look = new Vec(0, 0, 1); l.Focus = new Vec(0, 0, 40); l.Reach = 105; l.Clip = Mat.FromColumns(BatCam.Matrix(x0, y0, x1, y1, 6, 1400)); return l;
        }
        /// <summary>The part of the hitting picture that is shown, in console screen units: { x0, y0, x1, y1 }. Wide: from the scoreboard down to the catcher; near: the console's own 224 lines.</summary>
        public static double[] BatRect(double aspect, bool near)
        {
            double y0 = near ? 8 : WideTop, y1 = near ? 232 : WideFoot, half = (y1 - y0) * aspect / 2; if (half < 64) { half = 64; y0 = y1 - 128 / aspect; } return new double[] { 128 - half, y0, 128 + half, y1 };
        }
        public const double WideTop = -72, WideFoot = 234;
        /// <summary>Window on third (Left) or first base (Right): from 30 degrees above, without perspective. The console's windows are 0,0 - 70,184 and 186,0 - 256,184; the bag is at (23.5 or 232.5, 80.5), 5 pixels per foot.</summary>
        public static Lens Window(BatCam.Pane p, double x0, double y0, double x1, double y1)
        {
            Lens l = new Lens(); l.Parallel = true; l.Look = new Vec(0, -BatCam.Sin, BatCam.Cos); l.Focus = new Vec(p == BatCam.Pane.Left ? -BatCam.Bag : BatCam.Bag, 0, BatCam.Bag); l.Eye = l.Focus - l.Look * 200; l.Reach = 34; l.Clip = Mat.FromColumns(BatCam.WindowMatrix(p, x0, y0, x1, y1, 160)); return l;
        }
        /// <summary>What a base window shows, in console screen units: the bag, the runner's whole lead and his start towards the next base.</summary>
        public static Lens Window(BatCam.Pane p, double aspect) { double y0 = p == BatCam.Pane.Left ? 45 : 32, y1 = y0 + 67, w = (y1 - y0) * aspect, mid = p == BatCam.Pane.Left ? 32 : 224; return Window(p, mid - w / 2, y0, mid + w / 2, y1); }

        /// <summary>Any other camera: from a place to a place. tan: half the height of the picture over the distance.</summary>
        public static Lens From(Vec eye, Vec to, double tan, double aspect, Vec focus, float reach)
        {
            Lens l = new Lens(); l.Eye = eye; l.Look = (to - eye).Unit; l.Focus = focus; l.Reach = reach; l.Clip = Mat.Mul(Lensing(tan, aspect, 5, 1600), ViewFrom(eye, l.Look)); return l;
        }

        static float[] ViewFrom(Vec eye, Vec dir) { Vec z = dir.Unit, x = Vec.Cross(new Vec(0, 1, 0), z).Unit, y = Vec.Cross(z, x); return new float[] { x.X, x.Y, x.Z, -Vec.Dot(x, eye), y.X, y.Y, y.Z, -Vec.Dot(y, eye), z.X, z.Y, z.Z, -Vec.Dot(z, eye), 0, 0, 0, 1 }; }
        static float[] Lensing(double tan, double aspect, double near, double far) { float[] m = new float[16]; m[0] = (float)(1 / (tan * aspect)); m[5] = (float)(1 / tan); m[10] = (float)((far + near) / (far - near)); m[11] = (float)(-2 * far * near / (far - near)); m[14] = 1; return m; }
        /// <summary>World point to window pixels of a picture of size w x h (from its top left corner). False when behind the camera.</summary>
        public static bool ToScreen(Lens l, Vec p, double w, double h, out double x, out double y) { float[] m = l.Clip; double cw = m[12] * p.X + m[13] * p.Y + m[14] * p.Z + m[15]; x = y = 0; if (cw <= 1e-6) return false; x = ((m[0] * p.X + m[1] * p.Y + m[2] * p.Z + m[3]) / cw * .5 + .5) * w; y = (.5 - (m[4] * p.X + m[5] * p.Y + m[6] * p.Z + m[7]) / cw * .5) * h; return true; }
    }
}

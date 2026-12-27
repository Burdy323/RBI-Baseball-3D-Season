using System;

namespace RbiSeason.App
{
    /// <summary>The modern ballpark behind the menus: a slow look from behind the plate across the outfield, dimmed so that the menus stay readable.</summary>
    sealed class Vista
    {
        readonly Shot s = new Shot(); readonly GameState g = new GameState(null, null, null); readonly Lens l = new Lens();
        public void Draw(App app, int w, int h, float light)
        {
            double t = app.Time * .05, turn = Math.Sin(t) * 16, up = 30 + Math.Sin(t * .7 + 1) * 4; Vec eye = new Vec(Math.Sin(t * .5) * 24, up, -58), dir = Mat.Dir(Mat.Yaw(turn), new Vec(0, -.10, 1)).Unit;
            l.Eye = eye; l.Look = dir; l.Focus = new Vec(0, 0, 130); l.Reach = 260; l.Clip = Look(eye, dir, .42, w / (double)h, 8, 1500);
            app.Kit.Draw.Time = (float)app.Time; s.Items.Clear(); s.Actors.Clear(); s.Puffs.Clear(); s.X = s.Y = 0; s.W = w; s.H = h; s.Lens = l; s.Alpha = light; g.Cheer = .12f; app.BindOut(w, h); Gl.glClearColor(.02f, .03f, .07f, 1); Gl.glClear(Gl.COLOR); Ballpark.Fen = Ballpark.AtNight = false; Ballpark.Now = null; app.Kit.Park.Add(s, g); app.Kit.Draw.Draw(s, w, h);
        }
        /// <summary>Free perspective camera; tan: half the picture's height at distance 1.</summary>
        public static float[] Look(Vec eye, Vec dir, double tan, double aspect, double near, double far)
        {
            Vec z = dir.Unit, x = Vec.Cross(new Vec(0, 1, 0), z).Unit, y = Vec.Cross(z, x); float[] v = { x.X, x.Y, x.Z, -Vec.Dot(x, eye), y.X, y.Y, y.Z, -Vec.Dot(y, eye), z.X, z.Y, z.Z, -Vec.Dot(z, eye), 0, 0, 0, 1 }, m = new float[16];
            m[0] = (float)(1 / (tan * aspect)); m[5] = (float)(1 / tan); m[10] = (float)((far + near) / (far - near)); m[11] = (float)(-2 * far * near / (far - near)); m[14] = 1; return Mat.Mul(m, v);
        }
    }
}

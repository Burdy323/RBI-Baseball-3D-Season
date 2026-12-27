using System;
using System.Collections.Generic;
using System.IO;

namespace RbiSeason.App
{
    /// <summary>Test build only: pictures of single parts of the modern 3D view, without a game.</summary>
    sealed partial class App
    {
        /// <summary>Step lab:WHAT:ARG. Draws into the test picture and saves it as WHAT_ARG.png.</summary>
        void Lab(string what, string arg, string dir)
        {
            Shot s = new Shot(); s.W = tw; s.H = th; Lens l = new Lens(); s.Lens = l; double turn = arg == "" ? 0 : double.Parse(arg);
            Vec at = new Vec(0, 2.9, 0), dir2 = Mat.Dir(Mat.Yaw(turn), new Vec(0, -.12, 1)).Unit; l.Eye = at - dir2 * 30; l.Look = dir2; l.Focus = at; l.Reach = 14; Vec z = dir2, x = Vec.Cross(new Vec(0, 1, 0), z).Unit, y = Vec.Cross(z, x); double t = .13, near = 5, far = 400;
            float[] view = { x.X, x.Y, x.Z, -Vec.Dot(x, l.Eye), y.X, y.Y, y.Z, -Vec.Dot(y, l.Eye), z.X, z.Y, z.Z, -Vec.Dot(z, l.Eye), 0, 0, 0, 1 }, proj = new float[16]; proj[0] = (float)(1 / (t * tw / th)); proj[5] = (float)(1 / t); proj[10] = (float)((far + near) / (far - near)); proj[11] = (float)(-2 * far * near / (far - near)); proj[14] = 1; l.Clip = Mat.Mul(proj, view);
            if (what == "glove" || what == "gloveR" || what == "mitt")
            {   // sixteen close pictures of the glove: eight poses, each seen from his front and from behind; glove_00.png ... glove_15.png (use a square picture size)
                Pose[] ps = what == "mitt" ? new Pose[] { Poses.Catch, Poses.Catch, Poses.Catch, Poses.Ready, Poses.Hold, Poses.Under, Poses.Stand, Poses.Pitch.At(76) } : new Pose[] { Poses.Set, Poses.Ready, Poses.Pitch.At(76), Poses.Under, Poses.Hold, Poses.Scoop, Poses.Stand, Poses.Throw.At(7) };
                for (int i = 0; i < 16; i++)
                {
                    Shot q = new Shot(); q.W = tw; q.H = th; Lens c = new Lens(); q.Lens = c; Man m = new Man(); m.Pose = ps[i / 2].Clone(); if (what == "gloveR") m.Pose = m.Pose.Mirror(); m.Team = 1; m.Glove = true; m.GloveRight = what == "gloveR"; m.Gear = what == "mitt"; m.Mask = m.Gear; m.Yaw = i % 2 == 0 ? 205 : what == "mitt" && i < 6 ? i * 18 - 20 : 25; m.At = new Vec(0, 0, 30);
                    Vec aim = Body.GloveAt(m), dv = new Vec(0, -.22, 1).Unit; c.Eye = aim - dv * 30; c.Look = dv; c.Focus = aim; c.Reach = 9; Vec cz = dv, cx = Vec.Cross(new Vec(0, 1, 0), cz).Unit, cy = Vec.Cross(cz, cx); double ct = arg == "" ? .06 : .001 * double.Parse(arg);
                    float[] cv = { cx.X, cx.Y, cx.Z, -Vec.Dot(cx, c.Eye), cy.X, cy.Y, cy.Z, -Vec.Dot(cy, c.Eye), cz.X, cz.Y, cz.Z, -Vec.Dot(cz, c.Eye), 0, 0, 0, 1 }, cp = new float[16]; cp[0] = (float)(1 / (ct * tw / th)); cp[5] = (float)(1 / ct); cp[10] = 405f / 395; cp[11] = -4000f / 395; cp[14] = 1; c.Clip = Mat.Mul(cp, cv);
                    Kit.Park.Add(q, new GameState(null, null, null)); Kit.Body.Add(q, m, 0x101010, 0xFF7A5C, 0xF0A000); Kit.Draw.Draw(q, tw, th); Shoot(Path.Combine(dir, what + "_" + i.ToString("00") + ".png"));
                }
                return;
            }
            if (what == "tris")
            {   // triangles of every part (fine set first, then the light one) and the time that making all of them takes
                Body.Report.Clear(); System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); double best = 1e9; string sum = ""; for (int i = 0; i < 6; i++) { w.Restart(); Body b = new Body(null); best = Math.Min(best, w.Elapsed.TotalMilliseconds); sum = b.Size; } Body.Report.RemoveRange(Body.Report.Count / 6, Body.Report.Count - Body.Report.Count / 6); Console.WriteLine(string.Join("\n", Body.Report.ToArray())); Console.WriteLine("all parts " + sum + "   best of 6: " + best.ToString("0.0") + " ms"); return;
            }
            if (what == "field" || what == "fieldR")
            {   // forty men seen as in the game's field view (31 degrees from above). Rows: running towards the camera (8 moments of a stride), running with yaw 0, 45 ... 315, standing poses, the same turned by 45 degrees, with the ball in the glove. Picture size 2400:1500; smaller for the real size
                Vec look = new Vec(0, -Sight.Sin, Sight.Cos); l.Look = look; l.Eye = look * -300; l.Focus = new Vec(); l.Reach = 34; z = look; x = Vec.Cross(new Vec(0, 1, 0), z).Unit; y = Vec.Cross(z, x); t = 17.0 / 300; float[] v3 = { x.X, x.Y, x.Z, -Vec.Dot(x, l.Eye), y.X, y.Y, y.Z, -Vec.Dot(y, l.Eye), z.X, z.Y, z.Z, -Vec.Dot(z, l.Eye), 0, 0, 0, 1 };
                proj[0] = (float)(1 / (t * tw / th)); proj[5] = (float)(1 / t); proj[10] = 600f / 200; proj[11] = -2f * 400 * 200 / 200; l.Clip = Mat.Mul(proj, v3); Kit.Park.Add(s, new GameState(null, null, null)); System.Reflection.MethodInfo run = typeof(Moves).GetMethod("Run", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                Pose[] st = { Poses.Ready, Poses.Stand, Poses.Hold, Poses.Under, Poses.Scoop, Poses.High, Poses.Stretch, Poses.Squat };
                for (int i = 0; i < 40; i++) { int c = i % 8, w = i / 8; Man m = new Man(); m.Pose = w < 2 ? (Pose)run.Invoke(null, new object[] { w == 0 ? c / 8.0 : .1 + c * .37, 1.0, 6.0, null }) : st[c].Clone(); m.Yaw = w == 0 ? 180 : w == 1 ? c * 45 : w == 2 ? 180 : w == 3 ? 225 : 135 + 30 * (c % 4); if (what == "fieldR") { m.Pose = m.Pose.Mirror(); m.GloveRight = true; m.Yaw = -m.Yaw; } if (w == 4) { m.Ball = m.BallInGlove = true; m.Pose.GloveOpen = Math.Min(.3, m.Pose.GloveOpen); } m.Team = 1; m.Glove = true; m.At = new Vec((c - 3.5) * 6.6, 0, (2 - w) * 12.6 - 6); Kit.Body.Add(s, m, 0x101010, 0xFF7A5C, 0xF0A000); }
                Kit.Draw.Draw(s, tw, th); Shoot(Path.Combine(dir, what + "_" + arg + ".png")); return;
            }
            if (what == "clip")
            {   // the pitch (0..98) and a throw, 24 moments each, seen from the plate: does the glove turn smoothly? picture size 2400:760
                l.Eye = at - dir2 * 90; l.Look = dir2; l.Reach = 40; at = new Vec(0, 7.2, 0); l.Eye = at - dir2 * 90; view[3] = -Vec.Dot(x, l.Eye); view[7] = -Vec.Dot(y, l.Eye); view[11] = -Vec.Dot(z, l.Eye); proj[0] = (float)(1 / (.092 * tw / th)); proj[5] = (float)(1 / .092); l.Clip = Mat.Mul(proj, view); Kit.Park.Add(s, new GameState(null, null, null));
                for (int i = 0; i < 24; i++) { Man m = new Man(); m.Pose = turn == 0 ? Poses.Pitch.At(-2 + i * 4) : turn == 1 ? Poses.Throw.At(-3 + i * 1.3) : Pose.Mix(Poses.Ready, i < 12 ? Poses.Under : Poses.Scoop, i % 12 / 11.0); m.Team = 1; m.Glove = true; m.Yaw = 180; m.At = x * ((i % 12 - 5.5) * 4.4) + new Vec(0, i < 12 ? 7.8 : 0, 0); Kit.Body.Add(s, m, 0x101010, 0xFF7A5C, 0xF0A000); }
                Kit.Draw.Draw(s, tw, th); Shoot(Path.Combine(dir, what + "_" + arg + ".png")); return;
            }
            if (what == "way")
            {   // which way the fingers of the glove point (1 up, -1 down) while he runs: it must not flap up and down with every step
                System.Reflection.BindingFlags hid = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic; System.Reflection.MethodInfo run = typeof(Moves).GetMethod("Run", hid), read = typeof(Body).GetMethod("Read", hid);
                Func<Pose, string> way = delegate(Pose p) { Man m = new Man(); m.Pose = p; m.Glove = true; m.Yaw = 180; object j = read.Invoke(null, new object[] { m }); return ((float[])j.GetType().GetField("Glove").GetValue(j))[5].ToString(" 0.00;-0.00"); };
                foreach (double pace in new double[] { 0, .25, .5, .75, 1 }) { string line = "run " + pace.ToString("0.00") + ": "; for (int i = 0; i < 16; i++) line += way((Pose)run.Invoke(null, new object[] { i / 16.0, pace, 2 + 4 * pace, null })) + " "; Console.WriteLine(line); }
                foreach (string nm in new string[] { "Ready", "Stand", "Hold", "Set", "Squat", "Scoop", "Stunned", "Dive", "After", "Under", "High", "Stretch" })
                {   // bend of the wrist: whole angle, part towards the back of the hand (+) and towards the thumb (+)
                    System.Reflection.FieldInfo pf = typeof(Poses).GetField(nm, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); if (pf == null) { Console.WriteLine("no pose " + nm); continue; }
                    for (int g = 0; g < 2; g++) { Man m = new Man(); m.Pose = (Pose)pf.GetValue(null); m.Glove = true; m.Yaw = 180; m.Gear = m.Mask = g == 1; object j = read.Invoke(null, new object[] { m }); float[] q = (float[])j.GetType().GetField("Glove").GetValue(j); Vec vy = Mat.Dir(q, new Vec(0, 1, 0)), vn = Mat.Dir(q, new Vec(0, 0, 1)), vx = Mat.Dir(q, new Vec(1, 0, 0)), f = ((Vec)j.GetType().GetField("WrL").GetValue(j) - (Vec)j.GetType().GetField("ElL").GetValue(j)).Unit; Console.WriteLine((g == 1 ? "mitt  " : "glove ") + nm.PadRight(8) + " bend " + (Math.Acos(Vec.Dot(vy, f)) * 180 / Math.PI).ToString("0") + "  back " + (Math.Asin(Vec.Dot(f, vn)) * 180 / Math.PI).ToString("0") + "  thumb " + (-Math.Asin(Vec.Dot(f, vx)) * 180 / Math.PI).ToString("0")); }
                }
                Console.WriteLine("Ready " + way(Poses.Ready) + " Stand " + way(Poses.Stand) + " Hold " + way(Poses.Hold) + " Squat " + way(Poses.Squat) + " Scoop " + way(Poses.Scoop) + " Stunned " + way(Poses.Stunned) + " Dive " + way(Poses.Dive) + " After " + way(Poses.After) + " Under " + way(Poses.Under)); return;
            }
            if (what == "fit")
            {   // how the ball lies in glove and mitt: the smallest distance of the leather from the ball for several openings (0 = touches, less than 0 = cuts into it)
                System.Reflection.BindingFlags hid = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic; for (int g = 0; g < 2; g++) foreach (double open in new double[] { 0, .1, .2, .3, .5, .7, 1 })
                {
                    Loft q = new Loft(); typeof(Body).GetMethod("GlovePart", hid).Invoke(null, new object[] { q, g == 1 }); object[] o = { open, g == 1, null, null }; typeof(Body).GetMethod("Fold", hid).Invoke(null, o); float[][] b = new float[16][]; b[12] = (float[])o[2]; b[13] = (float[])o[3]; b[15] = Mat.One();
                    Vec c = (Vec)typeof(Body).GetMethod("Pocket", hid).Invoke(null, new object[] { open, g == 1 }), low = new Vec(99, 99, 99), top = -low, hit = c; double best = 99; for (int i = 0; i < q.V.Count; i += 18) { Vec v = new Vec(q.V[i], q.V[i + 1], q.V[i + 2]), p = new Vec(); for (int k = 0; k < 4; k++) if (q.V[i + 14 + k] > 0) p = p + Mat.Point(b[(int)q.V[i + 10 + k]], v) * q.V[i + 14 + k]; if ((p - c).Length < best) { best = (p - c).Length; hit = p; } low = new Vec(Math.Min(low.X, p.X), Math.Min(low.Y, p.Y), Math.Min(low.Z, p.Z)); top = new Vec(Math.Max(top.X, p.X), Math.Max(top.Y, p.Y), Math.Max(top.Z, p.Z)); }
                    Console.WriteLine((g == 1 ? "mitt  " : "glove ") + open.ToString("0.00") + "  gap " + (best - .2).ToString("0.000") + " at " + hit.X.ToString("0.00") + " " + hit.Y.ToString("0.00") + " " + hit.Z.ToString("0.00") + "   size " + (top.X - low.X).ToString("0.00") + " wide " + (top.Y - low.Y).ToString("0.00") + " long " + (top.Z - low.Z).ToString("0.00") + " deep   x " + low.X.ToString("0.00") + " to " + top.X.ToString("0.00"));
                }
                return;
            }
            if (what == "tabglove" || what == "tabmitt" || what == "tabgloveR")
            {   // turntable: the glove with the forearm alone, from 8 directions (from the palm side, then round to the back and on), upper row open, lower row closed. Picture size 2400 x 760; ARG = height of the picture in feet x 100 (560: large; 3000: as small as in the game)
                double high = arg == "" ? 5.6 : double.Parse(arg) / 100, dist = 90; Vec mid = new Vec(0, 14, 0), look = new Vec(0, -.16, 1).Unit; l.Look = look; l.Eye = mid - look * dist; l.Focus = mid; l.Reach = 16; z = look; x = Vec.Cross(new Vec(0, 1, 0), z).Unit; y = Vec.Cross(z, x); t = high / 2 / dist;
                float[] v2 = { x.X, x.Y, x.Z, -Vec.Dot(x, l.Eye), y.X, y.Y, y.Z, -Vec.Dot(y, l.Eye), z.X, z.Y, z.Z, -Vec.Dot(z, l.Eye), 0, 0, 0, 1 }; proj[0] = (float)(1 / (t * tw / th)); proj[5] = (float)(1 / t); l.Clip = Mat.Mul(proj, v2); Kit.Park.Add(s, new GameState(null, null, null));
                System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; List<object> keep = new List<object>(); foreach (string kit in new string[] { "fine", "light" }) { object k = typeof(Body).GetField(kit, any).GetValue(Kit.Body); foreach (string n in new string[] { "StumpL", "StumpR", "Glove", "Mitt", "Ball" }) keep.Add(k.GetType().GetField(n, any).GetValue(k)); }
                for (int i = 0; i < 16; i++)
                {
                    Man m = new Man(); m.Pose = Poses.Of(Poses.Stand, "hl -1.62 5.05 .35 hr 1.62 5.05 .35"); m.Pose.GloveOpen = i < 8 ? 1 : 0; m.Team = 1; m.Glove = true; m.GloveRight = what == "tabgloveR"; m.Gear = what == "tabmitt"; m.Ball = m.BallInGlove = i >= 8; m.Yaw = 180 + (i % 8) * 45; m.At = new Vec(); Vec c = Body.GloveAt(m); m.At = mid + x * ((i % 8 - 3.5) * 2.2) + y * (i < 8 ? 1.32 : -1.45) - c; Kit.Body.Add(s, m, 0x101010, 0xFF7A5C, 0xF0A000);
                }
                foreach (Actor q in s.Actors) { List<Skin> some = new List<Skin>(); foreach (Skin k in q.Parts) if (keep.Contains(k)) some.Add(k); q.Parts = some.ToArray(); }
                Kit.Draw.Draw(s, tw, th); Shoot(Path.Combine(dir, what + "_" + arg + ".png")); return;
            }
            if (what == "backlist") { Jersey.TestList(this, Path.Combine(Path.Combine(Root, "data"), "numbers.txt")); return; }
            if (what == "tones")
            {   // the six skin tones: standing, and beside them a closer look at the faces (smiling, eyes shut, crying). Picture size 1800:900
                Jersey.TestTones(1, 2, 3, 4, 5, 6); l.Eye = at - dir2 * 60; l.Reach = 26; double tt = turn == 0 ? .075 : .055; Vec up = new Vec(0, turn == 0 ? 0 : 2.4, 0); l.Eye = l.Eye + up; view[3] = -Vec.Dot(x, l.Eye); view[7] = -Vec.Dot(y, l.Eye); view[11] = -Vec.Dot(z, l.Eye); proj[0] = (float)(1 / (tt * tw / th)); proj[5] = (float)(1 / tt); l.Clip = Mat.Mul(proj, view); Kit.Park.Add(s, new GameState(null, null, null));
                for (int i = 0; i < 6; i++) { Man m = new Man(); m.Who = i + 1; m.At = x * ((i - 2.5) * (turn == 0 ? 2.9 : 2.05)); m.Pose = Poses.Stand.Clone(); m.Team = 1; m.Yaw = turn + 180; if (turn == 1) m.Pose.Mouth = 1; if (turn == 2) m.Pose.Mouth = -2.2; if (turn == 3) { m.Pose.Eyes = 0; m.Pose.Mouth = -.6; } Kit.Body.Add(s, m, 0x1230B0, 0xFF7A5C, 0xF0F0F0); }
                Kit.Draw.Draw(s, tw, th); Shoot(Path.Combine(dir, what + "_" + arg + ".png")); return;
            }
            if (what == "row" || what == "row2" || what == "row3")
            {
                object[] all = what == "row" ? new object[] { Poses.Stand, 1, Poses.Ready, 1, Poses.Lead, 0, Poses.Stance, 0, Poses.Set, 1, Poses.Hold, 1, Poses.Judge, 2, Poses.Wait, 0 } : what == "row2" ? new object[] { Poses.Scoop, 1, Poses.Squat, 1, Poses.Under, 1, Poses.Stretch, 1, Poses.Swing.At(6), 0, Poses.Swing.At(14.5), 0, Poses.Pitch.At(38), 1, Poses.Pitch.At(64), 1 } : new object[] { Poses.Dive, 1, Poses.Head1, 0, Poses.Feet1, 0, Poses.Stunned, 1, Poses.Leap, 1, Poses.Pitch.At(76), 1, Poses.Crouch, 2, Poses.Catch, 1 };
                l.Eye = at - dir2 * 60; l.Reach = 26; view[3] = -Vec.Dot(x, l.Eye); view[7] = -Vec.Dot(y, l.Eye); view[11] = -Vec.Dot(z, l.Eye); proj[0] = (float)(1 / (.075 * tw / th)); proj[5] = (float)(1 / .075); l.Clip = Mat.Mul(proj, view); Kit.Park.Add(s, new GameState(null, null, null));
                for (int i = 0; i < 8; i++) { Man m = new Man(); m.At = x * ((i - 3.5) * 4.1); m.Pose = ((Pose)all[i * 2]).Clone(); m.Team = (int)all[i * 2 + 1]; m.Helmet = m.Team == 0; m.Glove = m.Team == 1; m.Yaw = turn + 180 + 25; if (i == 7 && what == "row3") { m.Gear = m.Mask = true; } Kit.Body.Add(s, m, m.Team == 1 ? 0x101010 : 0x1230B0, 0xFF7A5C, m.Team == 1 ? 0xF0A000 : 0xB0B0B0); }
                Kit.Draw.Draw(s, tw, th); Shoot(Path.Combine(dir, what + "_" + arg + ".png")); return;
            }
            Kit.Park.Add(s, new GameState(null, null, null)); for (int i = -1; i <= 1; i++) { Man m = new Man(); m.At = new Vec(i * 4, 0, 0); m.Yaw = 180 + i * 50; if (i == 1) m.Pose.Bat = new Vec(.3, 1, 0); Kit.Body.Add(s, m, i == 0 ? 0x1230B0 : 0x101010, 0xFF7A5C, i == 0 ? 0xB0B0B0 : 0xF0A000); }
            Kit.Draw.Draw(s, tw, th); Shoot(Path.Combine(dir, what + (arg == "" ? "" : "_" + arg) + ".png"));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace RbiSeason.App
{
    /// <summary>
    /// The pitcher. His key pictures are those of the cartridge: hands before the chest, hands over the cap, leg kick, long stride with the ball far behind, arm over the top (or low from the side), bent follow-through, ready.
    /// Every joint has its own row of keys, so that hips, chest, arm and hand can follow each other instead of stopping together. Written for a right-handed man.
    /// Places on the ground and of the pelvis are feet from his place at the pitcher's plate (x = his right, z = to home). Hands, elbows and shoulders are written in the space of the chest as it is modelled (Rig: shoulders at x 1.1, y 3.45; skin of the belly about 1.5 from the middle):
    /// whatever the trunk does, an arm that is outside there stays outside.
    /// </summary>
    static class Pitching
    {
        /// <summary>One row: places of one joint at given moments, joined by curves that never swing beyond a turning point.</summary>
        sealed class Row
        {
            public readonly int N; public double[] T; public double[][] K, M;
            public Row(int n, string words)
            {
                N = n; string[] a = words.Split(','); T = new double[a.Length]; K = new double[a.Length][];
                for (int i = 0; i < a.Length; i++) { string[] w = a[i].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (w.Length != n + 1) throw new FormatException(a[i]); T[i] = double.Parse(w[0], CultureInfo.InvariantCulture); K[i] = new double[n]; for (int j = 0; j < n; j++) K[i][j] = double.Parse(w[j + 1], CultureInfo.InvariantCulture); } Join();
            }
            Row(int n, double[] t, double[][] k) { N = n; T = t; K = k; Join(); }
            /// <summary>The same row, but until 'from' he keeps what he does at the beginning.</summary>
            public Row Late(double from, double to) { List<double> t = new List<double>(); List<double[]> k = new List<double[]>(); t.Add(from); k.Add(K[0]); for (int i = 0; i < T.Length; i++) if (T[i] >= to) { t.Add(T[i]); k.Add(K[i]); } return new Row(N, t.ToArray(), k.ToArray()); }
            void Join()
            {
                int n = T.Length; M = new double[n][]; for (int i = 0; i < n; i++)
                {
                    M[i] = new double[N]; if (i == 0 || i == n - 1) continue; double a0 = T[i] - T[i - 1], a1 = T[i + 1] - T[i]; for (int j = 0; j < N; j++)
                    { double d0 = (K[i][j] - K[i - 1][j]) / a0, d1 = (K[i + 1][j] - K[i][j]) / a1; if (d0 * d1 <= 0) continue; double q = (d0 * a1 + d1 * a0) / (a0 + a1), lim = 3 * Math.Min(Math.Abs(d0), Math.Abs(d1)); M[i][j] = Math.Abs(q) > lim ? Math.Sign(q) * lim : q; }
                }
            }
            void Add(double x, double part, double[] o)
            {
                int n = T.Length; if (x <= T[0] || x >= T[n - 1]) { double[] e = x <= T[0] ? K[0] : K[n - 1]; for (int j = 0; j < N; j++) o[j] += e[j] * part; return; } int i = 0; while (x >= T[i + 1]) i++;
                double d = T[i + 1] - T[i], s = (x - T[i]) / d, s2 = s * s, s3 = s2 * s, h0 = 2 * s3 - 3 * s2 + 1, h1 = (s3 - 2 * s2 + s) * d, h2 = 3 * s2 - 2 * s3, h3 = (s3 - s2) * d; for (int j = 0; j < N; j++) o[j] += part * (K[i][j] * h0 + M[i][j] * h1 + K[i + 1][j] * h2 + M[i + 1][j] * h3);
            }
            /// <summary>The place at a moment; soft: averaged over the frame before and after, which takes the jerk out of the joints between two curves.</summary>
            public double[] At(double x, bool soft) { double[] o = new double[N]; if (soft) { Add(x - 1, .25, o); Add(x, .5, o); Add(x + 1, .25, o); } else Add(x, 1, o); return o; }
        }

        /// <summary>A whole movement: one row for every joint.</summary>
        public sealed class Motion
        {
            static readonly string[] Names = { "hip", "h", "c", "head", "hl", "hr", "el", "er", "sl", "sr", "fl", "fr", "kl", "kr", "g", "a", "up", "to" }; static readonly int[] Size = { 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 5, 5, 3, 3, 1, 1, 4, 3 };
            readonly Row[] rows = new Row[Names.Length];
            /// <summary>Rows as words: "name: moment numbers, moment numbers ...". What is not given comes from the other movement.</summary>
            public Motion(Motion other, params string[] words)
            {
                if (other != null) Array.Copy(other.rows, rows, rows.Length); foreach (string s in words) { int c = s.IndexOf(':'), i = Array.IndexOf(Names, s.Substring(0, c)); rows[i] = new Row(Size[i], s.Substring(c + 1)); } for (int i = 16; i < 18; i++) if (rows[i] == null) rows[i] = new Row(Size[i], i == 16 ? "0 0 1 0 0" : "0 0 0 1"); for (int i = 0; i < rows.Length; i++) if (rows[i] == null) throw new FormatException(Names[i]);
            }
            Motion() { }
            /// <summary>The same movement from the stretch: he stands still until 'from' and is in it from 'to' on.</summary>
            public Motion Late(double from, double to) { Motion m = new Motion(); for (int i = 0; i < rows.Length; i++) m.rows[i] = rows[i].Late(from, to); return m; }
            Vec V(int i, double t, bool soft) { double[] a = rows[i].At(t, soft); return new Vec(a[0], a[1], a[2]); }

            /// <summary>The pose of a moment, as places from the pitcher's plate.</summary>
            public Pose At(double t)
            {
                Pose p = new Pose(); p.Arms = rows[15].At(t, true)[0]; p.Held = 1; p.Hip = V(0, t, true); Vec v = V(1, t, true); p.HipYaw = v.X; p.HipPitch = v.Y; p.HipRoll = v.Z; v = V(2, t, true); p.ChestYaw = v.X; p.ChestPitch = v.Y; p.ChestRoll = v.Z; v = V(3, t, true); p.HeadYaw = v.X; p.HeadPitch = v.Y; p.HeadRoll = v.Z;
                p.ShrugL = V(8, t, true); p.ShrugR = V(9, t, true); float[] c = Chest(p); p.HandL = Mat.Point(c, V(4, t, true)); p.HandR = Mat.Point(c, V(5, t, true)); p.ElbowL = Mat.Point(c, V(6, t, true)) - Mat.Point(c, Rig.ShoulderL + p.ShrugL); p.ElbowR = Mat.Point(c, V(7, t, true)) - Mat.Point(c, Rig.ShoulderR + p.ShrugR);
                double[] f = rows[10].At(t, false); p.FootL = Sole(f); p.ToeL = f[3]; p.HeelL = f[4]; f = rows[11].At(t, false); p.FootR = Sole(f); p.ToeR = f[3]; p.HeelR = f[4]; p.KneeL = V(12, t, true); p.KneeR = V(13, t, true); p.GloveOpen = rows[14].At(t, true)[0]; double[] u = rows[16].At(t, true); p.GloveUp = Mat.Dir(c, new Vec(u[0], u[1], u[2]).Unit * u[3]); p.GloveTo = Mat.Dir(c, V(17, t, true).Unit * u[3]); Stand(p); return p;
            }
        }

        /// <summary>Turns the glove the way the pose asks for (Pose.GloveUp, GloveTo). y, n: fingers and pocket as Body holds them; r: it is on the right hand, Body works in the mirror.</summary>
        public static void Tilt(Pose p, bool r, ref Vec y, ref Vec n)
        {
            double k = Math.Min(1, p.GloveUp.Length); if (k < .01) return; Vec u = p.GloveUp.Unit, o = p.GloveTo.Unit; if (r) { u.X = -u.X; o.X = -o.X; } y = Vec.Mix(y, u, k).Unit; n = Vec.Mix(n, o, k); n = (n - y * Vec.Dot(n, y)).Unit;
        }
        /// <summary>From the modelling space of the chest to the space of this pose.</summary>
        static float[] Chest(Pose p) { float[] h = Mat.Mul(Mat.Move(p.Hip), Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll)); return Mat.Mul(Mat.Mul(h, Mat.Mul(Mat.Move(Rig.ChestAt - Rig.HipAt), Mat.Turn(p.ChestYaw, p.ChestPitch, p.ChestRoll))), Mat.Move(-Rig.ChestAt)); }
        const double Ball = .9, Heel = .72;
        /// <summary>Middle of the sole of a shoe whose ball stands at the given place: when the heel comes up or the toe turns, the ball stays where it is.</summary>
        static Vec Sole(double[] f) { double a = f[3] * Math.PI / 180, h = f[4] * Math.PI / 180, k = Ball * Math.Cos(h), up = h > 0 ? Ball * Math.Sin(h) : -Heel * Math.Sin(h); return new Vec(f[0] - Math.Sin(a) * k, f[1] + up, f[2] - Math.Cos(a) * k); }
        /// <summary>Rig puts the feet of a man who bends his knees a little further away from him; here a standing foot has to stay exactly where it is.</summary>
        static void Stand(Pose p)
        {
            double k = Math.Max(0, Math.Min(1, (p.Hip.Y - 1.0) / .9)) * Math.Max(0, Math.Cos(p.HipPitch * Math.PI / 180)), far = 1 + (Rig.Longer - 1) * (1 - k); float[] h = Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll);
            for (int s = 0; s < 2; s++) { Vec j = p.Hip + Mat.Dir(h, (s == 1 ? Rig.HipR : Rig.HipL) - Rig.HipAt), f = s == 1 ? p.FootR : p.FootL; f.X = (float)(Rig.Wide * (j.X + (f.X / Rig.Wide - j.X) / far)); f.Z = (float)(Rig.Wide * (j.Z + (f.Z / Rig.Wide - j.Z) / far)); if (s == 1) p.FootR = f; else p.FootL = f; }
        }

        // ------------------------------------------------------------------ the cartridge's clock: 0 hands go up (wind-up), 12 over the head, 24 leg kick (from the stretch it begins here), 44 stride, 60 arm over the top, 70 the ball leaves, 86 ready again

        public static readonly Motion Over = new Motion(null,
            "hip: 0 0 2.0 0, 8 -.02 1.97 -.18, 17 -.05 1.97 -.22, 26 .04 1.99 -.08, 34 .04 2.04 -.05, 40 .02 2.02 .10, 46 0 1.92 .65, 52 -.05 1.74 1.50, 57 -.08 1.64 2.30, 61 -.10 1.70 2.75, 66 -.12 1.80 3.05, 70 -.12 1.84 3.25, 76 -.05 1.80 3.45, 84 .12 1.74 3.45, 94 .25 1.76 3.30, 108 .25 1.84 3.25",
            "h: 0 55 1 0, 8 43 0 0, 16 35 -1 0, 24 49 -3 0, 34 86 -6 3, 41 90 -4 4, 47 88 0 5, 52 80 2 4, 57 48 4 2, 61 18 5 0, 65 4 6 -2, 70 -10 10 -4, 76 -26 18 -5, 84 -22 18 -2, 94 -6 14 0, 108 0 13 0",
            "c: 0 8 3 0, 8 14 0 0, 16 24 -6 2, 25 14 -2 0, 34 10 2 2, 41 14 2 3, 47 26 0 5, 53 36 -3 6, 57 38 -6 5, 61 14 -7 -3, 65 6 -3 -7, 70 3 9 -9, 76 -18 16 -5, 84 -18 14 0, 94 -4 9 0, 108 0 8 0",
            "head: 0 0 -1 0, 8 0 0 -3, 16 -3 0 -7, 22 -3 0 -7, 29 0 0 0, 41 2 0 -3, 56 0 0 0, 64 0 0 4, 70 0 3 3, 76 0 0 -2, 86 0 -3 0, 108 0 -5 0",
            "hl: 0 -.32 3.42 1.80, 8 -.30 4.35 1.86, 13 -.04 5.36 1.90, 17 -.04 5.70 1.80, 21 -.02 5.36 1.90, 26 -.30 4.35 1.84, 30 -.34 3.75 1.78, 36 -.36 3.50 1.82, 43 -.40 3.45 1.82, 48 -1.10 3.30 1.75, 53 -1.70 3.35 1.20, 58 -1.75 3.45 1.05, 62 -1.74 3.40 1.20, 66 -1.57 3.34 1.45, 70 -1.38 3.32 1.62, 75 -1.28 3.32 1.70, 84 -1.27 3.20 1.72, 94 -1.32 2.98 1.68, 108 -1.36 2.84 1.64",
            "hr: 0 .36 3.30 1.72, 8 .60 4.20 1.80, 13 .94 5.18 1.62, 17 1.00 5.54 1.44, 21 .98 5.18 1.62, 26 .54 4.22 1.80, 30 .36 3.65 1.70, 36 .36 3.38 1.74, 43 .42 3.30 1.72, 45.5 1.35 2.50 1.55, 48 2.05 2.15 .35, 50.5 2.05 2.30 -1.10, 53.5 1.80 3.05 -2.00, 56 1.95 4.10 -1.75, 58.5 2.15 4.75 -1.10, 61 2.15 5.05 -.65, 65 2.08 5.40 -.50, 68 2.28 5.62 .05, 70 2.50 5.42 .95, 72 2.05 4.40 1.90, 74 1.15 3.45 2.10, 77 .50 2.95 2.02, 82 .48 2.85 1.98, 94 .80 2.68 1.80, 108 .92 2.64 1.74",
            "el: 0 -1.30 2.95 1.35, 8 -1.10 3.10 1.70, 17 .10 3.10 2.00, 22 -.30 3.20 1.95, 30 -1.45 3.15 1.30, 43 -1.32 2.95 1.38, 50 -1.75 3.05 1.00, 58 -1.95 3.05 .40, 66 -2.05 2.30 .35, 75 -2.00 1.75 .40, 94 -2.00 1.95 .35, 108 -2.00 2.10 .30",
            "er: 0 1.35 2.90 1.20, 8 1.60 3.35 1.30, 17 1.90 4.55 1.35, 22 1.84 4.25 1.38, 30 1.45 3.10 1.20, 43 1.40 2.90 1.25, 48 1.95 2.75 .30, 51 1.95 2.90 -.55, 54 1.75 3.30 -1.00, 57 1.95 3.70 -.80, 60 2.10 3.85 -.35, 66 2.15 4.05 -.20, 70 2.10 4.20 .55, 74 1.75 3.25 1.40, 82 1.80 2.72 1.20, 94 1.90 2.60 .90, 108 1.90 2.60 .85",
            "sl: 0 .10 0 .55, 8 .12 .05 .45, 17 .12 .25 .32, 24 .12 .08 .46, 34 .10 0 .55, 43 .10 0 .55, 52 .0 .05 .20, 62 0 0 .08, 72 .0 0 .30, 84 .06 0 .38, 108 .08 0 .35",
            "sr: 0 -.10 0 .50, 8 -.12 .05 .40, 17 -.08 .25 .24, 24 -.10 .08 .42, 34 -.10 0 .50, 43 -.10 0 .50, 48 0 0 .02, 51 .08 0 -.25, 54 .12 .05 -.40, 58 .08 .14 -.25, 61 0 .20 -.05, 68 0 .22 .15, 72 -.02 .08 .22, 82 0 .05 .18, 96 -.04 0 .28, 108 -.05 0 .30",
            "fl: 1 .73 0 1.05 60 0, 5 .10 .28 .85 30 12, 9 -.70 0 .65 -5 0, 20 -.70 0 .65 -5 0, 25 .10 .30 .80 35 25, 30 1.35 1.00 .92 72 25, 35 1.85 1.38 .98 82 20, 41 1.88 1.32 1.08 82 16, 47 1.60 .62 1.98 72 4, 52 .75 .28 3.30 48 -8, 56 -.10 .10 4.35 14 -12, 58.5 -.45 0 4.60 6 0, 86 -.45 0 4.60 6 0, 98 -.95 0 4.45 -28 0",
            "fr: 0 .88 0 -.36 78 0, 8 .88 0 -.36 78 0, 14 .88 0 -.36 58 0, 24 .88 0 -.36 84 0, 47 .88 0 -.36 84 0, 52 .88 0 -.36 76 24, 56 .88 .02 -.20 62 52, 60 .90 .06 .85 50 62, 65 .95 .12 1.75 42 66, 70 1.10 .22 2.25 34 72, 75 1.50 .34 2.75 26 70, 82 1.60 .22 3.70 24 46, 90 1.45 0 4.42 30 0, 108 1.45 0 4.42 30 0",
            "kl: 0 .8 0 .7, 9 -.1 0 1, 20 -.1 .1 1, 30 .9 .7 .5, 42 .9 .7 .5, 50 .7 .4 .8, 57 .1 .1 1, 108 -.45 0 1",
            "kr: 0 1 0 .3, 14 .8 0 .6, 26 1 0 .1, 48 1 0 .2, 56 .8 0 .6, 64 .6 0 .8, 76 .7 0 .7, 90 .5 0 1, 108 .45 0 1",
            "g: 0 .15, 44 .15, 52 .5, 66 .3, 84 .4, 98 .9",
            "a: 0 1.12, 8 1.18, 13 1.32, 17 1.36, 22 1.30, 32 1.12, 44 1.12, 51 1.18, 56 1.16, 62 1.18, 70 1.26, 78 1.10, 88 1.02, 108 1.02",
            "up: 0 .55 .8 .2 0, 6 .55 .8 .1 0, 12 .6 .8 -.2 1, 21 .6 .8 -.2 1, 28 .55 .8 .2 0, 34 -.1 1 .05 0, 39 -.1 1 0 1, 44 -.1 1 .1 1, 49 -.09 .9 .4 1, 54 0 .9 .42 0, 60 .1 1 -.05 0, 67 .1 1 -.12 1, 76 .06 1 -.48 1, 86 -.02 1 -.34 1, 97 -.1 1 -.12 1, 108 -.1 1 0 1",
            "to: 0 .75 -.5 -.45, 28 .75 -.5 -.45, 34 .75 0 .66, 40 .67 .07 .74, 44.5 -.1 .1 1, 49.5 -.92 .09 -.38, 54 -.96 .1 -.2, 60 -.6 .1 .8, 67 .0 .1 1, 76 .55 .15 .85, 86 .45 .1 .9, 97 .15 .05 1, 108 .10 .0 1");
        public static readonly Motion Side = new Motion(Over,
            "hip: 0 0 2.0 0, 8 -.02 1.97 -.18, 17 -.05 1.97 -.22, 26 .04 1.99 -.08, 34 .04 2.04 -.05, 40 .02 2.02 .10, 46 0 1.92 .65, 52 -.02 1.74 1.50, 57 .05 1.62 2.30, 61 .18 1.62 2.75, 66 .34 1.66 3.05, 70 .42 1.70 3.25, 76 .40 1.72 3.45, 84 .32 1.72 3.45, 94 .27 1.76 3.30, 108 .25 1.84 3.25",
            "h: 0 55 1 0, 8 43 0 0, 16 35 -1 0, 24 49 -3 0, 34 86 -6 3, 41 90 -4 4, 47 88 0 5, 52 80 2 4, 57 48 4 6, 61 18 5 8, 65 4 6 9, 70 -10 9 6, 76 -26 16 0, 84 -22 17 -1, 94 -6 14 0, 108 0 13 0",
            "c: 0 8 3 0, 8 14 0 0, 16 24 -6 2, 25 14 -2 0, 34 10 2 2, 41 14 2 3, 47 26 0 5, 53 36 0 4, 57 38 4 6, 61 20 8 16, 65 8 10 21, 70 0 12 20, 76 -20 12 6, 84 -18 11 0, 94 -4 9 0, 108 0 8 0",
            "head: 0 0 -1 0, 8 0 0 -3, 16 -3 0 -7, 22 -3 0 -7, 29 0 0 0, 41 2 0 -3, 56 0 0 0, 64 0 0 9, 70 0 3 8, 77 0 0 0, 86 0 -3 0, 108 0 -5 0",
            "hr: 0 .36 3.30 1.72, 8 .60 4.20 1.80, 13 .94 5.18 1.62, 17 1.00 5.54 1.44, 21 .98 5.18 1.62, 26 .54 4.22 1.80, 30 .36 3.65 1.70, 36 .36 3.38 1.74, 43 .42 3.30 1.72, 45.5 1.35 2.50 1.55, 48 2.05 2.15 .35, 50.5 2.05 2.30 -1.10, 53.5 1.85 2.95 -1.95, 56 2.02 3.35 -1.80, 58.5 2.36 3.30 -1.45, 61 2.80 3.10 -.95, 65 3.08 2.80 -.50, 68 3.36 2.72 -.05, 70 3.44 2.72 .62, 72 2.80 2.80 1.70, 74 1.50 3.08 2.13, 77 .45 3.18 2.05, 82 .28 3.08 2.00, 94 .72 2.74 1.84, 108 .92 2.64 1.74",
            "er: 0 1.35 2.90 1.20, 8 1.60 3.35 1.30, 17 1.90 4.55 1.35, 22 1.84 4.25 1.38, 30 1.45 3.10 1.20, 43 1.40 2.90 1.25, 48 1.95 2.75 .30, 51 1.95 2.90 -.55, 54 1.80 3.05 -1.00, 57 2.00 2.98 -1.00, 61 2.20 2.85 -.90, 65 2.10 2.60 -.60, 70 2.20 2.35 .20, 74 2.00 2.65 1.20, 80 1.78 2.80 1.40, 94 1.90 2.60 .90, 108 1.90 2.60 .85");
        /// <summary>The same without the wind-up, when runners are on base.</summary>
        public static readonly Motion OverSet = Over.Late(24, 34), SideSet = Side.Late(24, 34);
        /// <summary>Back to the plate when the cartridge shows him waiting again: small steps backwards, the hands come together.</summary>
        public static readonly Motion Home = new Motion(null,
            "hip: 0 .25 1.84 3.25, 8 .36 1.94 3.05, 20 .30 1.96 2.05, 34 .12 1.97 .90, 46 0 2.0 .10, 54 0 2.0 0",
            "h: 0 0 13 0, 10 4 4 2, 20 12 1 -2, 32 34 1 2, 44 52 1 0, 54 55 1 0",
            "c: 0 0 8 0, 10 0 4 0, 24 4 3 0, 54 8 3 0",
            "head: 0 0 -5 0, 16 0 -1 0, 54 0 -1 0",
            "hl: 0 -1.36 2.84 1.64, 10 -1.30 2.86 1.66, 28 -.52 3.06 1.90, 42 -.32 3.42 1.80, 54 -.32 3.42 1.80",
            "hr: 0 .92 2.64 1.74, 10 .94 2.64 1.74, 28 .55 2.92 1.80, 42 .36 3.30 1.72, 54 .36 3.30 1.72",
            "el: 0 -2.00 2.10 .30, 12 -1.95 2.20 .50, 34 -1.45 2.85 1.25, 46 -1.30 2.95 1.35, 54 -1.30 2.95 1.35",
            "er: 0 1.90 2.60 .85, 12 1.90 2.62 .88, 34 1.50 2.80 1.15, 46 1.35 2.90 1.20, 54 1.35 2.90 1.20",
            "sl: 0 .08 0 .35, 14 .08 0 .36, 42 .10 0 .55, 54 .10 0 .55",
            "sr: 0 -.05 0 .30, 14 -.05 0 .30, 42 -.10 0 .50, 54 -.10 0 .50",
            "fr: 0 1.45 0 4.42 30 0, 4 1.45 0 4.42 30 0, 10 1.40 .30 3.55 32 8, 16 1.25 0 2.50 38 0, 29 1.25 0 2.50 38 0, 35 1.05 .30 1.00 60 8, 41 .88 0 -.36 78 0",
            "fl: 0 -.95 0 4.45 -28 0, 16 -.95 0 4.45 -28 0, 22 -.78 .30 3.20 -14 8, 28 -.50 0 1.85 4 0, 41 -.50 0 1.85 4 0, 47 .20 .28 1.50 36 8, 52 .73 0 1.05 60 0",
            "kl: 0 -.45 0 1, 30 0 0 1, 52 .8 0 .7",
            "kr: 0 .45 0 1, 24 .6 0 .9, 42 1 0 .3",
            "g: 0 .9, 30 .2, 54 .15",
            "a: 0 1.02, 40 1.12",
            "up: 0 -.1 1 0 1, 10 -.1 1 0 1, 32 -.1 .95 .3 0",
            "to: 0 .10 0 1, 10 .15 0 1, 32 .9 0 .4");
        public static Motion Of(bool side, bool stretch) { return side ? (stretch ? SideSet : Side) : stretch ? OverSet : Over; }

        /// <summary>Moment at which he stands ready after a pitch, and the last one of the way back to his plate.</summary>
        public const double End = 112, Back = 54;
        /// <summary>Breath and weight while he waits.</summary>
        public static void Breathe(Pose p, bool waits, double t, bool stretch, double life, double own)
        {
            double k = waits ? Soft(t, Back - 8, Back + 10) : t > 80 ? Soft(t, End - 12, End + 8) : 1 - (stretch ? Soft(t, 24, 32) : Soft(t, 0, 8)); if (k <= 0) return; double b = Math.Sin(life * 2.1 + own * 6.3) * k, w = Math.Sin(life * .83 + own * 9) * k;
            Vec up = new Vec(w * .03, b * .04, 0); p.ChestPitch += b * 1.1; p.Hip.Y += (float)(b * .02 - .02 * k); p.Hip.X += (float)(w * .04); p.HipRoll += w; p.ChestRoll -= w * .8; p.HandL = p.HandL + up; p.HandR = p.HandR + up;
        }
        static double Soft(double x, double a, double b) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }

        /// <summary>His place moves with him: the way from the pitcher's plate (at) goes from the pose into the man's place in the world.</summary>
        public static void Carry(Man n, Vec at) { Pose p = n.Pose; n.At = at; Vec d = new Vec(p.Hip.X, 0, p.Hip.Z), f = d * Rig.Wide; p.Hip = p.Hip - d; p.HandL = p.HandL - d; p.HandR = p.HandR - d; p.FootL = p.FootL - f; p.FootR = p.FootR - f; n.At = n.At + Mat.Dir(Mat.Yaw(n.Yaw), f * n.Scale); }
    }

    /// <summary>
    /// He shifts along his plate before the pitch: the body follows the cartridge's figure and never runs past it, the feet take real side steps. One foot stands still on the ground while the other one is in the air.
    /// Everything counts console frames; a pause stops it.
    /// </summary>
    sealed class Sidestep
    {
        const int Beat = 5; const double Far = .62; static readonly int[] Lift = { 5, 16, 28, 41, 52 };      // Lift: on his way back the right foot is in the air from the first to the second of these frames, then the left one, and so on
        /// <summary>Place of the body along the plate (feet).</summary>
        public double X;
        double v, r, l, low, from; int foot, last, t;        // r, l: places of his right and left foot; low: how far he bends his knees; foot: the one in the air (1 right, -1 left, 0 none), t: its frame; last: which one went last
        public Sidestep(double x) { X = r = l = x; }
        /// <summary>One console frame. to: place of the figure; begun: he has begun his pitch, the figure does not move any more and both feet go straight to their place. home: frame of his way back to the plate (Pitching.Home); there each foot goes aside only while it is in the air anyway.</summary>
        public void Go(double to, bool begun, double home)
        {
            double most = home < Pitching.Back ? .08 : .3; v = Math.Max(-most, Math.Min(most, (to - X) * .25)); X += v; if (Math.Abs(to - X) < .01) X = to; double wide = Math.Max(Math.Abs(r - X), Math.Abs(l - X)); low += (Math.Min(.28, wide * wide * .36) - low) * .3; double goal = X + v * Beat; goal = begun ? to : goal + Math.Max(-Far, Math.Min(Far, (to - goal) * .8));
            if (home < Pitching.Back) { int i = 0; while (i < Lift.Length && home >= Lift[i]) i++; if (i == 0 || i == Lift.Length) return; double part = 1 / (Lift[i] - home); if (i % 2 == 1) r += (goal - r) * part; else l += (goal - l) * part; return; }
            if (foot == 0)
            {
                double a = Math.Abs(goal - r), b = Math.Abs(goal - l); if (Math.Max(a, b) < .1) { r += (X - r) * .1; l += (X - l) * .1; return; } bool right = Math.Abs(a - b) < .12 ? (last == 0 ? goal < X : last < 0) : a > b; foot = right ? 1 : -1; from = right ? r : l; t = 0;
            }
            t++; double k = t / (double)Beat; k = from + (goal - from) * k * k * (3 - 2 * k); if (foot > 0) r = k; else l = k; if (t >= Beat) { last = foot; foot = 0; }
        }
        /// <summary>Puts the feet of a pose (before it is mirrored for a left-hander) where they stand; he bends his knees as far as the legs need, and leans the way he goes.</summary>
        public void Feet(Pose p, bool lefty)
        {
            double k = lefty ? 1 : -1, a = ((lefty ? l : r) - X) * k, b = ((lefty ? r : l) - X) * k, up = foot == 0 ? 0 : Math.Sin(t * Math.PI / Beat) * Math.Min(.2, .06 + Math.Abs(v) * 1.2); Vec d = new Vec(0, low, 0);
            p.FootR.X += (float)a; p.FootL.X += (float)b; p.Hip = p.Hip - d; p.HandR = p.HandR - d; p.HandL = p.HandL - d; if (lefty ? foot < 0 : foot > 0) p.FootR.Y += (float)up; else p.FootL.Y += (float)up; p.ChestRoll += v * k * 12;
        }
    }
}

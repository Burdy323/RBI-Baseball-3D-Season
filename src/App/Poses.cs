using System;
using System.Collections.Generic;
using System.Globalization;

namespace RbiSeason.App
{
    /// <summary>
    /// The key poses and the motions made of them. Everything is written for a right-handed man in body space (Rig.Pose: feet, x = his right, z = where he faces); left-handers are mirrored.
    /// A pose is a line of words: hip x y z | h yaw pitch roll (pelvis) | c yaw pitch roll (chest) | head yaw pitch roll | hl, hr x y z (fists) | el, er x y z (elbow hints) |
    /// fl, fr x y z toe heel (feet) | kl, kr x y z (knee hints) | bat x y z | g open (glove) | m mouth | e eyes.
    /// </summary>
    static class Poses
    {
        /// <summary>Changes a copy of a pose as the words say.</summary>
        public static Pose Of(Pose from, string words)
        {
            Pose p = from == null ? new Pose() : from.Clone(); string[] w = words.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); int i = 0; while (i < w.Length)
            {
                string k = w[i++]; int n = i; while (n < w.Length && (char.IsDigit(w[n][0]) || w[n][0] == '-' || w[n][0] == '.')) n++; double[] a = new double[5]; for (int j = i; j < n; j++) a[j - i] = double.Parse(w[j], CultureInfo.InvariantCulture); i = n; Vec v = new Vec(a[0], a[1], a[2]);
                switch (k)
                {
                    case "hip": p.Hip = v; break; case "h": p.HipYaw = a[0]; p.HipPitch = a[1]; p.HipRoll = a[2]; break; case "c": p.ChestYaw = a[0]; p.ChestPitch = a[1]; p.ChestRoll = a[2]; break; case "head": p.HeadYaw = a[0]; p.HeadPitch = a[1]; p.HeadRoll = a[2]; break;
                    case "hl": p.HandL = v; break; case "hr": p.HandR = v; break; case "el": p.ElbowL = v; break; case "er": p.ElbowR = v; break; case "kl": p.KneeL = v; break; case "kr": p.KneeR = v; break;
                    case "fl": p.FootL = v; p.ToeL = a[3]; p.HeelL = a[4]; break; case "fr": p.FootR = v; p.ToeR = a[3]; p.HeelR = a[4]; break; case "bat": p.Bat = v.Unit; break; case "g": p.GloveOpen = a[0]; break; case "m": p.Mouth = a[0]; break; case "e": p.Eyes = a[0]; break; case "arm": p.Arms = a[0]; break;
                    case "sl": p.ShrugL = v; break; case "sr": p.ShrugR = v; break; case "held": p.Held = a[0]; break; case "palm": p.Palm = v; break;
                    default: throw new FormatException(k);
                }
            }
            return p;
        }

        // ------------------------------------------------------------------ poses as numbers, for smooth curves

        const int N = 55;
        static void Put(double[] d, ref int i, Vec v) { d[i++] = v.X; d[i++] = v.Y; d[i++] = v.Z; }
        static Vec Get(double[] d, ref int i) { i += 3; return new Vec(d[i - 3], d[i - 2], d[i - 1]); }
        static double[] Numbers(Pose p)
        {
            double[] d = new double[N]; int i = 0; Put(d, ref i, p.Hip); Put(d, ref i, new Vec(p.HipYaw, p.HipPitch, p.HipRoll)); Put(d, ref i, new Vec(p.ChestYaw, p.ChestPitch, p.ChestRoll)); Put(d, ref i, new Vec(p.HeadYaw, p.HeadPitch, p.HeadRoll));
            Put(d, ref i, p.HandL); Put(d, ref i, p.HandR); Put(d, ref i, p.ElbowL); Put(d, ref i, p.ElbowR); Put(d, ref i, p.FootL); Put(d, ref i, p.FootR); Put(d, ref i, p.KneeL); Put(d, ref i, p.KneeR); Put(d, ref i, p.Bat); d[i++] = p.ToeL; d[i++] = p.ToeR; d[i++] = p.HeelL; d[i++] = p.HeelR; d[i++] = p.GloveOpen; d[i++] = p.Mouth; d[i++] = p.Eyes; d[i++] = p.Arms; return d;
        }
        static Pose Pack(double[] d)
        {
            Pose p = new Pose(); int i = 0; p.Hip = Get(d, ref i); Vec v = Get(d, ref i); p.HipYaw = v.X; p.HipPitch = v.Y; p.HipRoll = v.Z; v = Get(d, ref i); p.ChestYaw = v.X; p.ChestPitch = v.Y; p.ChestRoll = v.Z; v = Get(d, ref i); p.HeadYaw = v.X; p.HeadPitch = v.Y; p.HeadRoll = v.Z;
            p.HandL = Get(d, ref i); p.HandR = Get(d, ref i); p.ElbowL = Get(d, ref i); p.ElbowR = Get(d, ref i); p.FootL = Get(d, ref i); p.FootR = Get(d, ref i); p.KneeL = Get(d, ref i); p.KneeR = Get(d, ref i); p.Bat = Get(d, ref i); if (p.Bat.Length > .01f) p.Bat = p.Bat.Unit; p.ToeL = d[i++]; p.ToeR = d[i++]; p.HeelL = d[i++]; p.HeelR = d[i++]; p.GloveOpen = d[i++]; p.Mouth = d[i++]; p.Eyes = d[i++]; p.Arms = d[i++]; return p;
        }

        /// <summary>A motion: poses at given frames, joined by smooth curves that pass through every pose and never swing beyond one that is a turning point.</summary>
        public sealed class Clip
        {
            readonly double[] t; readonly double[][] k, m;
            /// <summary>Pairs of frame number and pose.</summary>
            public Clip(params object[] a)
            {
                int n = a.Length / 2; t = new double[n]; k = new double[n][]; m = new double[n][]; for (int i = 0; i < n; i++) { t[i] = Convert.ToDouble(a[i * 2]); k[i] = Numbers((Pose)a[i * 2 + 1]); }
                for (int i = 0; i < n; i++)
                {
                    m[i] = new double[N]; if (i == 0 || i == n - 1) continue; double a0 = t[i] - t[i - 1], a1 = t[i + 1] - t[i]; for (int j = 0; j < N; j++)
                    { double d0 = (k[i][j] - k[i - 1][j]) / a0, d1 = (k[i + 1][j] - k[i][j]) / a1; if (d0 * d1 <= 0) continue; double q = (d0 * a1 + d1 * a0) / (a0 + a1), lim = 3 * Math.Min(Math.Abs(d0), Math.Abs(d1)); m[i][j] = Math.Abs(q) > lim ? Math.Sign(q) * lim : q; }
                }
            }
            public double End { get { return t[t.Length - 1]; } }
            public Pose At(double x)
            {
                int n = t.Length; if (x <= t[0]) return Pack(k[0]); if (x >= t[n - 1]) return Pack(k[n - 1]); int i = 0; while (x >= t[i + 1]) i++; double d = t[i + 1] - t[i], s = (x - t[i]) / d, s2 = s * s, s3 = s2 * s, h0 = 2 * s3 - 3 * s2 + 1, h1 = (s3 - 2 * s2 + s) * d, h2 = 3 * s2 - 2 * s3, h3 = (s3 - s2) * d;
                double[] o = new double[N]; for (int j = 0; j < N; j++) o[j] = k[i][j] * h0 + m[i][j] * h1 + k[i + 1][j] * h2 + m[i + 1][j] * h3; return Pack(o);
            }
        }

        // ------------------------------------------------------------------ fielders

        public static readonly Pose Stand = Of(null, "hip 0 1.96 -.14 h 0 8 0 c 0 3 0 head 0 -7 0 arm 1.28 hl -1.35 2.12 1.7 hr 1.5 1.95 1.4 el -.8 -.7 -.5 er .85 -.5 -.6 fl -.95 0 .05 -30 0 fr .95 0 0 30 0 kl -.35 0 1 kr .35 0 1 g .8 held 1 palm .5 .15 .85");
        public static readonly Pose Ready = Of(null, "hip 0 1.55 -.5 h 0 25 0 c 0 8 0 head 0 -28 0 arm 1.3 hl -1.3 1.95 2.15 hr 1.25 2.05 2.15 el -.8 -.75 -.5 er .8 -.75 -.5 fl -1.4 0 .1 -34 0 fr 1.4 0 .1 34 0 kl -.6 0 1 kr .6 0 1 g 1 held 1 palm .5 .15 .85");
        /// <summary>An outfielder when the pitch comes: only a little forward.</summary>
        public static readonly Pose Easy = Of(null, "hip 0 1.74 -.36 h 0 17 0 c 0 6 0 head 0 -18 0 arm 1.3 hl -1.32 2.05 1.95 hr 1.27 2.12 1.95 el -.8 -.75 -.5 er .8 -.75 -.5 fl -1.2 0 .1 -32 0 fr 1.2 0 0 32 0 kl -.5 0 1 kr .5 0 1 g .9 held 1 palm .5 .15 .85");
        public static readonly Pose Stretch = Of(null, "hip .05 1.92 .15 h 18 5 0 c 22 0 0 head 0 -4 0 hl -.6 4.0 2.3 hr 1.75 2.55 -.1 el -1 -.4 0 er 1 .1 -.6 fl -.5 0 .85 -8 0 fr .7 .05 -.55 48 14 g 1");
        public static readonly Pose Hold = Of(null, "hip 0 2.0 -.05 h 0 6 0 c 4 3 0 head 0 4 0 arm 1.2 hl -.55 2.55 2.12 hr .55 2.45 2.12 el -1 -.8 -.8 er 1 -.8 -.8 fl -.85 0 .1 -30 0 fr .8 0 -.05 32 0 g .25");
        public static readonly Pose Under = Of(null, "hip 0 2.02 0 h 0 -8 0 c 0 -6 0 head 0 -36 0 hl -1.62 5.05 .7 hr 1.7 4.85 .65 el -1 -.4 0 er 1 -.4 0 fl -.85 0 .25 -30 0 fr .85 0 -.3 36 0 g 1");
        public static readonly Pose High = Of(null, "hip -.1 2.1 0 h -4 -5 7 c -4 -4 12 head 0 -26 4 hl -1.45 5.6 .55 hr 1.6 3.1 1.0 el -1 -.1 .1 er 1 -.2 -.2 fl -.8 0 .3 -26 8 fr .75 .1 -.35 40 24 g .2");
        public static readonly Pose Scoop = Of(null, "hip 0 1.28 -.55 h 0 34 0 c 0 16 0 head 0 14 0 hl -.32 .95 1.9 hr .62 1.15 1.85 el -1 .2 0 er 1 .2 0 fl -1.12 0 .1 -42 0 fr 1.12 0 -.05 42 0 kl -.75 0 1 kr .75 0 1 g .7");
        public static readonly Pose Squat = Of(null, "hip 0 1.15 -.35 h 0 24 0 c 0 10 0 head 0 4 0 hl -.55 1.9 1.75 hr 1.15 1.6 1.45 el -1 0 .1 er 1 0 0 fl -1.05 0 .05 -40 0 fr 1.05 0 .05 40 0 kl -.8 0 1 kr .8 0 1 g .5");
        public static readonly Pose Leap = Of(null, "hip 0 3.3 0 h -8 -4 14 c -4 -4 10 head -14 -24 6 hl -1.35 6.7 .5 hr 1.95 3.2 -.2 el -1 0 .1 er 1 .2 -.3 fl -.4 1.1 .15 -20 24 fr 1.2 1.3 -.6 34 52 g .3 m .3");
        public static readonly Pose Dive = Of(null, "hip 0 1.42 -.3 h 0 72 0 c 0 10 0 head 0 2 0 hl -.5 1.15 3.15 hr 1.35 1.05 2.35 el -1 .3 0 er 1 .3 0 fl -.75 .5 -2.0 -14 78 fr .75 .75 -1.95 14 84 kl -.2 -1 .1 kr .2 -1 .1 g .4 m -.2");
        public static readonly Pose Stunned = Of(null, "hip 0 .98 -.35 h 0 -8 0 c 0 6 4 head 0 -8 10 hl -1.4 1.15 1.3 hr 1.4 1.15 1.25 el -1 .2 0 er 1 .2 0 fl -.85 0 1.05 -32 -28 fr .85 0 1.05 32 -28 kl -.4 1 .3 kr .4 1 .3 m -1 e .3");

        static readonly Pose Cocked = Of(null, "hip .22 2.0 -.15 h 52 0 4 c 22 -6 6 head 0 -3 0 hl -.05 3.5 1.95 hr 1.45 5.0 -1.15 el -1 .2 .2 er .6 .1 -1 fl -.25 .5 1.0 -4 -12 fr .6 0 -.25 72 0 kl -.1 .6 1 g .6");
        static readonly Pose Whip = Of(null, "hip .02 1.96 .3 h 10 2 0 c 6 2 6 head 0 0 0 hl -1.05 3.1 1.35 hr 1.75 4.95 -.2 el -1 0 -.3 er 1 .2 -.3 fl -.42 0 1.15 -6 0 fr .72 .12 -.72 55 26 g .4");
        static readonly Pose Release = Of(null, "hip -.05 1.92 .5 h -14 8 -3 c -12 6 -2 head 0 2 0 hl -1.45 2.75 .7 hr 1.05 4.85 1.6 el -1 -.1 -.5 er 1 .1 .1 fl -.45 0 1.15 -6 0 fr .7 .28 -.7 44 42 g .3");
        static readonly Pose Follow = Of(null, "hip -.1 1.9 .55 h -26 13 -4 c -14 8 0 head 0 2 0 hl -1.75 2.6 .1 hr .5 3.7 2.05 el -1 .1 -.6 er 1 .1 .1 fl -.48 0 1.1 -10 0 fr .75 .3 -.6 34 44 g .3");
        static readonly Pose After9 = Of(Follow, "hip -.1 1.86 .6 h -32 16 -4 c -18 9 0 hr -.1 3.0 2.05 fr .78 .22 -.5 30 40");
        static readonly Pose Watch = Of(null, "hip 0 1.95 .3 h -12 10 0 c -8 5 0 head 0 -2 0 arm 1.2 hl -1.15 2.3 1.7 hr 1.0 1.75 1.95 el -1 -.8 -.4 er 1 0 -.6 fl -.62 0 .85 -18 0 fr .85 0 -.25 36 8 g .5 held 1");
        /// <summary>A throw. The ball leaves the hand at 7.</summary>
        public static readonly Clip Throw = new Clip(-3, Hold, 2.6, Cocked, 5.4, Whip, 7, Release, 9.5, Follow, 16, After9, 25, Watch, 48, Ready);

        // ------------------------------------------------------------------ the pitcher's movements are in Pitching

        public static readonly Pose Set = Pitching.Over.At(-2), After = Pitching.Over.At(Pitching.End);
        public static readonly Pitching.Motion Pitch = Pitching.Over, PitchSide = Pitching.Side;
        /// <summary>Behind the plate: glove up as a target; the top of the cap is at 4.2 ft.</summary>
        public static readonly Pose Catch = Of(null, "hip 0 1.12 -1.75 h 0 36 0 c 0 12 0 head 0 -8 0 hl -.55 2.2 1.05 hr 1.35 1.3 -.1 el -1 -.2 0 er 1 .2 -.3 fl -1.08 0 -.95 -42 6 fr 1.08 0 -.95 42 6 kl -.9 0 1 kr .9 0 1 g 1");

        // ------------------------------------------------------------------ batter: faces the plate, the pitcher is on his left hand side

        public static readonly Pose Stance = Of(null, "hip .1 2.03 0 h 12 2 0 c 54 2 3 head -52 3 0 hl 1.35 3.3 .1 hr 1.45 3.95 -.3 el -.2 -1 .5 er 1 .25 -.7 fl -.85 0 .12 -12 0 fr .85 0 0 14 0 kl -.1 0 1 kr .1 0 1 bat .06 .8 -.6");
        public static readonly Pose Load = Of(null, "hip .3 1.98 -.02 h 20 3 4 c 56 3 5 head -60 3 0 hl 1.4 3.4 -.05 hr 1.5 4.02 -.5 el -.1 -1 .5 er 1 .35 -.8 fl -.76 .1 .2 -8 22 fr .85 0 0 14 0 kl .1 .3 1 kr .1 0 1 bat .15 .75 -.65");
        static readonly Pose Slot = Of(null, "hip .05 1.94 .02 h -10 5 0 c 46 5 6 head -48 6 0 hl 1.0 2.72 1.25 hr 1.45 2.62 .85 el -.3 -.6 .8 er .9 -.6 -.5 fl -1.05 0 .18 -32 0 fr .85 0 0 2 14 bat .5 -.16 -.85");
        static readonly Pose Enter = Of(null, "hip -.1 1.92 .06 h -26 8 0 c 38 8 5 head -36 9 0 hl .15 2.55 1.62 hr .7 2.42 1.62 el -.5 -.7 .4 er .8 -.7 -.2 fl -1.08 0 .18 -45 0 fr .82 .05 .03 -18 30 bat .62 -.42 .66");
        static readonly Pose Meet = Of(null, "hip -.18 1.92 .08 h -36 8 0 c 28 8 2 head -24 11 0 hl -.12 2.6 1.75 hr .3 2.52 1.95 el -.7 -.7 .1 er .8 -.7 0 fl -1.08 0 .18 -55 0 fr .8 .1 .06 -34 42 bat .12 -.2 .97");
        static readonly Pose Level = Of(null, "hip -.22 1.92 .08 h -48 6 0 c 30 5 0 head -24 9 0 hl -.45 2.95 1.72 hr -.42 3.02 2.0 el -.8 -.6 -.1 er .7 -.7 .3 fl -1.08 0 .18 -62 0 fr .78 .14 .08 -48 50 bat -.3 .06 .95");
        static readonly Pose Rise = Of(null, "hip -.26 1.96 .06 h -56 0 0 c 8 0 0 head -30 4 0 hl -1.0 3.4 1.3 hr -.95 3.65 1.55 el -.8 -.4 -.6 er .3 -.7 .8 fl -1.08 0 .18 -70 0 fr .76 .16 .1 -58 56 bat -.5 .5 .7");
        static readonly Pose Wrap = Of(null, "hip -.3 1.98 .04 h -75 -3 -2 c -50 -3 0 head -50 0 0 hl -1.3 3.35 -1.3 hr -1.35 3.75 -.95 el -.2 -.4 -1 er -.8 -.6 .5 fl -1.08 0 .18 -76 0 fr .72 .18 .12 -64 60 bat -.1 .58 -.8");
        static readonly Pose Rest = Of(null, "hip -.22 2.0 .04 h -66 -2 -2 c -46 0 0 head -52 0 0 hl -1.35 3.2 -1.1 hr -1.4 3.6 -.8 el -.2 -.4 -1 er -.8 -.6 .5 fl -1.08 0 .18 -72 0 fr .74 .14 .1 -58 50 bat 0 .7 -.71");
        /// <summary>The swing on the cartridge's clock: 1 the bat drops, 4 low and forward, 7 level over the plate, 10 rising, 13 round the back.</summary>
        public static readonly Clip Swing = new Clip(-3, Stance, 0, Load, 2, Slot, 4, Enter, 6, Meet, 8.2, Level, 11, Rise, 14.5, Wrap, 20, Wrap, 34, Rest);
        static readonly Pose Turning = Of(null, "hip -.16 2.0 .04 h -42 0 0 c -20 0 0 head -44 0 0 hl -1.3 3.1 .8 hr -1.15 3.5 1.05 el -.6 -.8 -.2 er .5 -.8 .3 fl -1.02 0 .17 -50 0 fr .78 .08 .06 -34 30 bat -.12 .97 -.1"), Facing = Of(null, "hip 0 2.02 .02 h -14 1 0 c 22 1 2 head -48 2 0 hl .2 3.15 1.6 hr .42 3.65 1.45 el -.5 -.8 .4 er .9 -.5 -.2 fl -.92 0 .14 -28 0 fr .83 .02 .02 -8 8 bat .05 .95 -.25");
        /// <summary>After a swing: he turns back to the plate and takes the bat along upright before his chest.</summary>
        public static readonly Clip Back = new Clip(0, Rest, 11, Turning, 23, Facing, 36, Stance); public const int BackLong = 36;
        public static readonly Pose Bunt = Of(null, "hip -.05 1.86 0 h -34 8 0 c 6 6 0 head -34 8 0 hl -.5 2.55 1.7 hr .25 2.75 1.75 el -.8 -.6 0 er .8 -.6 0 fl -.95 0 .15 -45 0 fr .85 0 0 -14 10 bat .55 .2 .8");
        public static readonly Pose Wait = Of(null, "hip .05 2.03 0 h 0 2 0 c 12 2 0 head -40 0 0 arm 1.16 sl .15 0 .35 sr -.05 0 .2 hl .3 2.6 2.3 hr 1.0 2.55 2.08 el -.9 -.8 -.3 er 1 -.7 -.4 fl -.8 0 .08 -14 0 fr .8 0 0 16 0 bat .8 -.32 -.4");
        public static readonly Pose Hurt = Of(null, "hip -.1 1.86 -.12 h 34 20 8 c 14 10 6 head 30 18 10 hl 1.05 2.25 1.6 hr 1.6 2.05 1.2 el -.6 -.4 .6 er 1 -.2 -.3 fl -.78 0 .1 8 0 fr .82 0 -.1 62 0 kl .4 0 1 kr .9 0 .4 bat .4 -.85 .3 m -1 e 0");

        // ------------------------------------------------------------------ runners

        /// <summary>Taking a lead: his chest to the pitcher, the feet along the base line (the next base is on his right hand side, a little ahead), arms hanging loosely, ready to go either way.</summary>
        public static readonly Pose Lead = Of(null, "hip .05 1.92 -.12 h -16 12 2 c 14 6 2 head 0 -5 0 arm 1.25 hl -1.9 1.65 .95 hr 1.95 1.6 .95 el -1 0 -1 er 1 0 -1 fl -.95 0 -.55 -40 0 fr .9 0 .5 22 0 kl -.6 0 1 kr .3 0 1");
        public static readonly Pose Head1 = Of(null, "hip 0 1.42 -1.75 h 0 70 0 c 0 12 0 head 0 -4 0 hl -.72 1.0 1.55 hr .72 1.05 1.55 el -1 .3 0 er 1 .3 0 fl -.72 .55 -3.4 -12 80 fr .72 .8 -3.35 12 84 kl -.2 -1 .1 kr .2 -1 .1 m .2");
        public static readonly Pose Feet1 = Of(null, "hip 0 .98 -1.5 h 0 -42 -6 c 0 10 -6 head 0 4 0 hl -2.15 3.5 -2.0 hr 1.95 1.0 -2.6 el -1 .2 -.3 er 1 .3 -.4 fl -.42 .28 .35 -8 -52 fr .7 .05 -.55 40 -24 kl -.2 1 .3 kr .9 .7 .3 m .2");
        /// <summary>Put out: he bawls with his head thrown back, arms limp, or both hands at the head. Only the upper half counts; the legs run and Moves.Weep adds sobs and rubbing fists.</summary>
        public static readonly Pose Sad = Of(null, "hip 0 2.0 0 h 0 6 0 c 0 -2 0 head 0 -21 0 hl -2.1 2.75 .5 hr 2.1 2.75 .5 el -1 .1 -.4 er 1 .1 -.4 m -2 e 0");
        /// <summary>He has scored and runs to the bench with both arms up.</summary>
        public static readonly Pose Glee = Of(null, "hip 0 2.05 0 h 0 4 0 c 0 -3 0 head 0 -12 0 hl -2.05 5.25 .45 hr 2.05 5.25 .45 el -1 -.25 .1 er 1 -.25 .1 m 1 arm 1.15");
        public static readonly Pose Admire = Of(null, "hip 0 2.03 0 h 0 0 0 c 0 -2 0 head 0 -16 0 arm 1.16 sl .15 0 .35 hl .42 2.95 2.2 hr 1.05 3.45 1.9 el -.9 -.8 -.3 er 1 -.7 -.4 fl -.72 0 0 -28 0 fr .72 0 0 30 0 bat .45 .85 -.25 m 1");

        // ------------------------------------------------------------------ umpires

        public static readonly Pose Judge = Of(null, "hip 0 2.04 0 h 0 1 0 c 0 2 0 arm 1.25 hl -1.85 1.5 .4 hr 1.85 1.5 .4 el -1 0 -.7 er 1 0 -.7 fl -.7 0 0 -28 0 fr .7 0 0 28 0");
        /// <summary>The umpires on the bases when the pitch comes.</summary>
        public static readonly Pose Eye = Of(Judge, "hip 0 2.0 -.15 h 0 10 0 c 0 5 0 head 0 -7 0 hl -1.6 1.5 1.05 hr 1.6 1.5 1.05 el -1 0 -.9 er 1 0 -.9 fl -.85 0 0 -28 0 fr .85 0 0 28 0");
        public static readonly Pose Hail = Of(null, "hip 0 2.05 0 h 0 -2 0 c 0 -4 0 head 0 -8 0 hl -1.95 5.0 .3 hr 1.95 5.0 .3 el -1 -.5 0 er 1 -.5 0 fl -.78 0 0 -30 0 fr .78 0 0 30 0 m .4");
        public static readonly Pose Fair = Of(null, "hip .1 2.02 0 h 8 2 4 c 6 2 4 head 18 6 0 arm 1.15 hl -1.85 1.6 .45 hr 2.75 2.75 .55 el -1 0 -.7 er .4 .6 -.6 fl -.8 0 .1 -22 0 fr .9 0 0 42 0");
        public static readonly Pose Safe = Of(null, "hip 0 1.62 -.1 h 0 14 0 c 0 6 0 head 0 -3 0 hl -2.7 3.1 .75 hr 2.7 3.1 .75 el -.2 0 -1 er .2 0 -1 fl -1.12 0 .05 -38 0 fr 1.12 0 .05 38 0 kl -.6 0 1 kr .6 0 1 m .4");
        public static readonly Pose Crouch = Of(null, "hip 0 1.66 -.3 h 0 22 0 c 0 8 0 head 0 -8 0 arm 1.2 hl -1.15 1.2 1.75 hr 1.15 1.2 1.75 el -1 0 -.8 er 1 0 -.8 fl -1.0 0 .1 -36 0 fr 1.0 0 -.1 36 0 kl -.6 0 1 kr .6 0 1");
        static readonly Pose Punch0 = Of(null, "hip .15 1.7 -.1 h 18 8 5 c 12 4 4 head 0 0 0 hl -.7 2.8 1.7 hr 1.65 3.5 -.9 el -1 -.2 0 er 1 .1 -.6 fl -.95 0 .5 -18 0 fr .95 0 -.35 46 0 kl -.4 0 1 kr .6 0 1");
        static readonly Pose Punch1 = Of(null, "hip -.05 1.8 .12 h -12 8 -3 c -10 4 -3 head 0 -2 0 hl -1.35 2.5 .7 hr 1.05 5.25 1.05 el -1 .1 -.6 er 1 -.1 0 fl -.95 0 .5 -18 0 fr .95 0 -.35 40 12 kl -.4 0 1 kr .6 0 1 m .6");
        static readonly Pose Punch2 = Of(null, "hip 0 1.76 .05 h -4 8 0 c -4 4 0 head 0 -2 0 hl -1.4 2.4 .75 hr 1.4 4.85 .75 el -1 .1 -.6 er 1 -.3 0 fl -.95 0 .5 -18 0 fr .95 0 -.35 40 0 kl -.4 0 1 kr .6 0 1 m .3");
        public static readonly Clip Punch = new Clip(-2, Crouch, 3, Punch0, 7, Punch1, 13, Punch2);
    }
}

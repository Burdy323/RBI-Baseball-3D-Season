using System;

namespace RbiSeason.App
{
    /// <summary>A point or direction. World: feet, tip of home plate = origin, x to first base side (right), y up, z to centre field.</summary>
    struct Vec
    {
        public float X, Y, Z;
        public Vec(double x, double y, double z) { X = (float)x; Y = (float)y; Z = (float)z; }
        public static Vec operator +(Vec a, Vec b) { return new Vec(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec operator -(Vec a, Vec b) { return new Vec(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec operator *(Vec a, double k) { return new Vec(a.X * k, a.Y * k, a.Z * k); }
        public static Vec operator -(Vec a) { return new Vec(-a.X, -a.Y, -a.Z); }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public Vec Unit { get { float l = Length; return l < 1e-6f ? new Vec(0, 1, 0) : this * (1 / l); } }
        public static float Dot(Vec a, Vec b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static Vec Cross(Vec a, Vec b) { return new Vec(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public static Vec Mix(Vec a, Vec b, double t) { return a + (b - a) * t; }
    }

    /// <summary>4x4 matrices as float[16], row by row, for column vectors: result = M * v. (Gl.Shader.Set uploads them in this order.)</summary>
    static class Mat
    {
        public static float[] One() { return new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 }; }
        public static float[] Mul(float[] a, float[] b) { float[] m = new float[16]; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) { float s = 0; for (int k = 0; k < 4; k++) s += a[r * 4 + k] * b[k * 4 + c]; m[r * 4 + c] = s; } return m; }
        public static float[] Move(Vec t) { float[] m = One(); m[3] = t.X; m[7] = t.Y; m[11] = t.Z; return m; }
        public static float[] Scale(double x, double y, double z) { float[] m = One(); m[0] = (float)x; m[5] = (float)y; m[10] = (float)z; return m; }
        /// <summary>Turn about the vertical. 0 looks to +z (centre field), 90 to +x (first base side), 180 to the camera behind home. Degrees.</summary>
        public static float[] Yaw(double d) { double a = d * Math.PI / 180; float c = (float)Math.Cos(a), s = (float)Math.Sin(a); return new float[] { c, 0, s, 0, 0, 1, 0, 0, -s, 0, c, 0, 0, 0, 0, 1 }; }
        /// <summary>Lean forward (towards own +z) for positive degrees.</summary>
        public static float[] Pitch(double d) { double a = d * Math.PI / 180; float c = (float)Math.Cos(a), s = (float)Math.Sin(a); return new float[] { 1, 0, 0, 0, 0, c, -s, 0, 0, s, c, 0, 0, 0, 0, 1 }; }
        /// <summary>Lean to the own right (+x) for positive degrees.</summary>
        public static float[] Roll(double d) { double a = d * Math.PI / 180; float c = (float)Math.Cos(a), s = (float)Math.Sin(a); return new float[] { c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 }; }
        /// <summary>Yaw, then pitch, then roll, each in the frame of the one before.</summary>
        public static float[] Turn(double yaw, double pitch, double roll) { return Mul(Yaw(yaw), Mul(Pitch(pitch), Roll(roll))); }
        /// <summary>Columns x, y, z and origin o.</summary>
        public static float[] Frame(Vec x, Vec y, Vec z, Vec o) { return new float[] { x.X, y.X, z.X, o.X, x.Y, y.Y, z.Y, o.Y, x.Z, y.Z, z.Z, o.Z, 0, 0, 0, 1 }; }
        public static Vec Point(float[] m, Vec p) { return new Vec(m[0] * p.X + m[1] * p.Y + m[2] * p.Z + m[3], m[4] * p.X + m[5] * p.Y + m[6] * p.Z + m[7], m[8] * p.X + m[9] * p.Y + m[10] * p.Z + m[11]); }
        public static Vec Dir(float[] m, Vec p) { return new Vec(m[0] * p.X + m[1] * p.Y + m[2] * p.Z, m[4] * p.X + m[5] * p.Y + m[6] * p.Z, m[8] * p.X + m[9] * p.Y + m[10] * p.Z); }
        public static float[] FromColumns(double[] c) { float[] m = new float[16]; for (int r = 0; r < 4; r++) for (int k = 0; k < 4; k++) m[r * 4 + k] = (float)c[k * 4 + r]; return m; }
        public static float[] Inverse(float[] s)
        {
            double[,] a = new double[4, 8]; for (int r = 0; r < 4; r++) { for (int c = 0; c < 4; c++) a[r, c] = s[r * 4 + c]; a[r, 4 + r] = 1; }
            for (int c = 0; c < 4; c++)
            {
                int p = c; for (int r = c + 1; r < 4; r++) if (Math.Abs(a[r, c]) > Math.Abs(a[p, c])) p = r; if (Math.Abs(a[p, c]) < 1e-12) return One();
                if (p != c) for (int k = 0; k < 8; k++) { double t = a[c, k]; a[c, k] = a[p, k]; a[p, k] = t; } double d = a[c, c]; for (int k = 0; k < 8; k++) a[c, k] /= d;
                for (int r = 0; r < 4; r++) if (r != c) { double f = a[r, c]; if (f != 0) for (int k = 0; k < 8; k++) a[r, k] -= f * a[c, k]; }
            }
            float[] m = new float[16]; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) m[r * 4 + c] = (float)a[r, c + 4]; return m;
        }
    }

    /// <summary>
    /// How a player stands. Body space: feet, for a man 6.2 ft tall; origin on the ground under him; x = HIS right hand side, y up, z = the way he faces.
    /// (Seen by the camera behind home, a man with yaw 0 shows his back and his right hand is on the right; with yaw 180 he shows his face and his right hand is on the left.)
    /// Hands and feet are given as places; elbows and knees follow (two-bone solver), bending towards the hints.
    /// </summary>
    sealed class Pose
    {
        public Vec Hip = new Vec(0, 2.05, 0);               // middle of the pelvis
        public double HipYaw, HipPitch, HipRoll;            // degrees
        public double ChestYaw, ChestPitch, ChestRoll;      // relative to the pelvis
        public double HeadYaw, HeadPitch, HeadRoll;         // yaw relative to body space (0 = looks where he faces), whatever the chest does
        public Vec HandL = new Vec(-1.95, 2.1, .3), HandR = new Vec(1.95, 2.1, .3);       // middle of the fist
        public Vec ElbowL = new Vec(-1, -.2, -.6), ElbowR = new Vec(1, -.2, -.6);           // direction the elbow points
        public Vec FootL = new Vec(-.68, 0, 0), FootR = new Vec(.68, 0, 0);               // middle of the sole; y = 0 on the ground
        public double ToeL = -30, ToeR = 30;                // yaw of the shoe
        public double HeelL, HeelR;                         // positive: heel up, toe down
        public Vec KneeL = new Vec(-.25, 0, 1), KneeR = new Vec(.25, 0, 1);                 // direction the knee points
        public Vec Bat;                                     // direction from the hands to the barrel; zero = no bat in the hands
        public double GloveOpen = .5;                       // 0 closed, 1 wide open
        public double Mouth, Eyes = 1;                      // Mouth: 0 neutral, 1 happy open, -1 sad, -2 wailing with tears on the cheeks; Eyes: 1 open, 0 shut
        public double Arms = 1;                             // length of the arms (1 = as they are modelled); hanging arms are a little longer, so that the elbow keeps a soft bend beside the belly
        public Vec ShrugL, ShrugR; public double Held;      // how far a shoulder is moved out of its place (space of the chest); Held 1: glove upright, its elbow where the pose says (0: Body decides)
        public Vec Palm;                                    // which way the pocket of the glove looks (its length: how much of that counts; zero = Body decides)
        public Vec GloveUp, GloveTo;                        // where fingers and pocket of the glove point; their length says how much that counts (0: Body decides, 1: exactly so)
        public double Loose;                                // 1: the glove hangs from the arm like a hand, in line with the forearm, its pocket to his side (running); 0: Body decides
        public Pose Clone() { return (Pose)MemberwiseClone(); }

        static double L(double a, double b, double t) { return a + (b - a) * t; }
        static double A(double a, double b, double t) { double d = (b - a) % 360; if (d > 180) d -= 360; if (d < -180) d += 360; return a + d * t; }
        public static Pose Mix(Pose a, Pose b, double t)
        {
            if (t <= 0) return a.Clone(); if (t >= 1) return b.Clone(); Pose p = new Pose(); p.Hip = Vec.Mix(a.Hip, b.Hip, t); p.HipYaw = A(a.HipYaw, b.HipYaw, t); p.HipPitch = A(a.HipPitch, b.HipPitch, t); p.HipRoll = A(a.HipRoll, b.HipRoll, t);
            p.ChestYaw = L(a.ChestYaw, b.ChestYaw, t); p.ChestPitch = L(a.ChestPitch, b.ChestPitch, t); p.ChestRoll = L(a.ChestRoll, b.ChestRoll, t); p.HeadYaw = L(a.HeadYaw, b.HeadYaw, t); p.HeadPitch = L(a.HeadPitch, b.HeadPitch, t); p.HeadRoll = L(a.HeadRoll, b.HeadRoll, t);
            p.HandL = Vec.Mix(a.HandL, b.HandL, t); p.HandR = Vec.Mix(a.HandR, b.HandR, t); p.ElbowL = Vec.Mix(a.ElbowL, b.ElbowL, t); p.ElbowR = Vec.Mix(a.ElbowR, b.ElbowR, t); p.FootL = Vec.Mix(a.FootL, b.FootL, t); p.FootR = Vec.Mix(a.FootR, b.FootR, t);
            p.ToeL = A(a.ToeL, b.ToeL, t); p.ToeR = A(a.ToeR, b.ToeR, t); p.HeelL = L(a.HeelL, b.HeelL, t); p.HeelR = L(a.HeelR, b.HeelR, t); p.KneeL = Vec.Mix(a.KneeL, b.KneeL, t); p.KneeR = Vec.Mix(a.KneeR, b.KneeR, t);
            p.Bat = a.Bat.Length < .01f ? b.Bat : b.Bat.Length < .01f ? a.Bat : Vec.Mix(a.Bat.Unit, b.Bat.Unit, t).Unit; if (a.Bat.Length < .01f && b.Bat.Length < .01f) p.Bat = new Vec();
            p.Palm = Vec.Mix(a.Palm, b.Palm, t); p.Loose = L(a.Loose, b.Loose, t);
            p.GloveUp = Vec.Mix(a.GloveUp, b.GloveUp, t); p.GloveTo = Vec.Mix(a.GloveTo, b.GloveTo, t);
            p.ShrugL = Vec.Mix(a.ShrugL, b.ShrugL, t); p.ShrugR = Vec.Mix(a.ShrugR, b.ShrugR, t); p.Arms = L(a.Arms, b.Arms, t); p.Held = L(a.Held, b.Held, t); p.GloveOpen = L(a.GloveOpen, b.GloveOpen, t); p.Mouth = L(a.Mouth, b.Mouth, t); p.Eyes = L(a.Eyes, b.Eyes, t); return p;
        }
        /// <summary>The same pose seen in a mirror: left and right change places.</summary>
        public Pose Mirror()
        {
            Pose p = Clone(); p.Hip.X = -Hip.X; p.HipYaw = -HipYaw; p.HipRoll = -HipRoll; p.ChestYaw = -ChestYaw; p.ChestRoll = -ChestRoll; p.HeadYaw = -HeadYaw; p.HeadRoll = -HeadRoll;
            p.Palm = F(Palm);
            p.GloveUp = F(GloveUp); p.GloveTo = F(GloveTo);
            p.HandL = F(HandR); p.HandR = F(HandL); p.ElbowL = F(ElbowR); p.ElbowR = F(ElbowL); p.FootL = F(FootR); p.FootR = F(FootL); p.ToeL = -ToeR; p.ToeR = -ToeL; p.HeelL = HeelR; p.HeelR = HeelL; p.KneeL = F(KneeR); p.KneeR = F(KneeL); p.Bat = F(Bat); p.ShrugL = F(ShrugR); p.ShrugR = F(ShrugL); return p;
        }
        static Vec F(Vec v) { return new Vec(-v.X, v.Y, v.Z); }
    }

    /// <summary>The bones, where they are in the modelling pose, and the solver that turns a Pose into one matrix per bone.</summary>
    static class Rig
    {
        public const int Hip = 0, Chest = 1, Head = 2, UpArmL = 3, ForeArmL = 4, HandL = 5, UpArmR = 6, ForeArmR = 7, HandR = 8, ThighL = 9, ShinL = 10, FootL = 11, ThighR = 12, ShinR = 13, FootR = 14, Bat = 15, Count = 16;

        // Modelling pose (body space, feet): arms hang out sideways at 45 degrees, legs straight down, toes forward, palms down. The mesh is built around these joints.
        public static readonly Vec HipAt = new Vec(0, 2.05, 0), ChestAt = new Vec(0, 2.7, 0), HeadAt = new Vec(0, 4.0, 0);        // HeadAt: where the neck turns; the head itself is above it
        public static readonly Vec ShoulderR = new Vec(1.1, 3.45, 0), ShoulderL = new Vec(-1.1, 3.45, 0), HipR = new Vec(.64, 1.85, 0), HipL = new Vec(-.64, 1.85, 0);
        public const float UpArm = .88f, ForeArm = .88f, Thigh = .80f, Shin = .80f, Ankle = .25f;      // lengths; Ankle: height of the ankle above the sole
        // Poses and meshes are made for short legs. Everybody is drawn with legs that are More feet longer and is then brought back to 6.2 ft (Size: height, Wide: width and depth), so that he stands and does not seem to squat.
        public const float More = .60f, Longer = 1 + More / (Thigh + Shin), Size = 6.2f / (6.2f + More), Wide = .97f;
        static readonly Vec ArmR = new Vec(1, -1, 0).Unit, ArmL = new Vec(-1, -1, 0).Unit, Down = new Vec(0, -1, 0), Back = new Vec(0, 0, -1), Fore = new Vec(0, 0, 1);
        public static Vec ElbowAt(bool right) { return right ? ShoulderR + ArmR * UpArm : ShoulderL + ArmL * UpArm; }
        public static Vec WristAt(bool right) { return right ? ShoulderR + ArmR * (UpArm + ForeArm) : ShoulderL + ArmL * (UpArm + ForeArm); }      // middle of the fist
        public static Vec KneeAt(bool right) { return (right ? HipR : HipL) + Down * Thigh; }
        public static Vec AnkleAt(bool right) { return (right ? HipR : HipL) + Down * (Thigh + Shin); }        // y = .25
        // The bat is modelled standing up: knob at the origin, barrel towards +y, grip (between the hands) at y = .45.
        public const float BatGrip = .45f, BatLong = 3.35f, BatSweet = 2.6f;      // BatSweet: middle of the barrel

        /// <summary>One frame for a stretch of limb: origin at its joint, y along the limb (towards the next joint), z towards the hint.</summary>
        static float[] Limb(Vec o, Vec along, Vec hint)
        {
            Vec y = along.Unit, z = hint - y * Vec.Dot(hint, y); if (z.Length < 1e-3f) { z = new Vec(0, 0, 1) - y * y.Z; if (z.Length < 1e-3f) z = new Vec(1, 0, 0); } z = z.Unit; return Mat.Frame(Vec.Cross(y, z), y, z, o);
        }
        static float[] Bone(float[] now, float[] bind) { return Mat.Mul(now, Mat.Inverse(bind)); }

        static void Two(Vec root, Vec goal, Vec hint, float a, float b, out Vec mid, out Vec end)
        {
            Vec d = goal - root; float l = d.Length, max = (a + b) * .999f; if (l > max) { float k = Math.Min(l / max, 1.18f); a *= k; b *= k; max *= k; if (l > max) { d = d * (max / l); l = max; } } l = Math.Max(l, Math.Abs(a - b) + .02f); l = Math.Max(l, .15f); Vec u = d.Unit; end = root + u * l;
            float x = (a * a - b * b + l * l) / (2 * l), h = (float)Math.Sqrt(Math.Max(0, a * a - x * x)); Vec p = hint - u * Vec.Dot(hint, u); if (p.Length < 1e-3f) p = new Vec(0, 0, 1) - u * u.Z; mid = root + u * x + p.Unit * h;
        }

        /// <summary>How far this pose is upright on its legs: 1 standing or running, 0 squatting, sitting or lying.</summary>
        static double Upright(Pose p) { return Math.Max(0, Math.Min(1, (p.Hip.Y - 1.0) / .9)) * Math.Max(0, Math.Cos(p.HipPitch * Math.PI / 180)); }
        /// <summary>A place he has to reach (feet from his own middle on the ground, already turned his way), as a hand position of this pose.</summary>
        public static Vec Goal(Pose p, Vec at) { return new Vec(at.X / Wide, at.Y / Size - More * Upright(p), at.Z / Wide); }
        /// <summary>The pose for the longer legs: pelvis and fists come up while he stands; the feet stay where they are on the ground, and only one who sits, lies or squats puts them further away.</summary>
        static Pose Tall(Pose o)
        {
            Pose p = o.Clone(); double k = Upright(o), far = 1 + (Longer - 1) * (1 - k); Vec up = new Vec(0, More * k, 0); p.Hip = p.Hip + up; p.HandL = p.HandL + up; p.HandR = p.HandR + up; float[] h = Mat.Turn(o.HipYaw, o.HipPitch, o.HipRoll);
            for (int s = 0; s < 2; s++) { Vec j = o.Hip + Mat.Dir(h, (s == 1 ? HipR : HipL) - HipAt), f = s == 1 ? o.FootR : o.FootL; f = new Vec(j.X + (f.X / Wide - j.X) * far, f.Y / Size, j.Z + (f.Z / Wide - j.Z) * far); if (s == 1) p.FootR = f; else p.FootL = f; } return p;
        }

        /// <summary>One matrix per bone, taking a point of the modelling pose to body space. Lengths of stretched limbs are not scaled; joints simply move apart a little.</summary>
        public static float[][] Solve(Pose p)
        {
            p = Tall(p); float[][] m = new float[Count][]; float[] hip = Mat.Mul(Mat.Move(p.Hip), Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll)); m[Hip] = Mat.Mul(hip, Mat.Move(-HipAt));
            float[] chest = Mat.Mul(hip, Mat.Mul(Mat.Move(ChestAt - HipAt), Mat.Turn(p.ChestYaw, p.ChestPitch, p.ChestRoll))); m[Chest] = Mat.Mul(chest, Mat.Move(-ChestAt));
            Vec neck = Mat.Point(m[Chest], HeadAt); m[Head] = Mat.Mul(Mat.Mul(Mat.Move(neck), Mat.Turn(p.HeadYaw, p.HeadPitch, p.HeadRoll)), Mat.Move(-HeadAt));
            for (int s = 0; s < 2; s++)
            {
                bool r = s == 1; Vec sh = Mat.Point(m[Chest], r ? ShoulderR + p.ShrugR : ShoulderL + p.ShrugL), el, wr, hint = r ? p.ElbowR : p.ElbowL; Two(sh, r ? p.HandR : p.HandL, hint, UpArm * (float)p.Arms, ForeArm * (float)p.Arms, out el, out wr); Vec bd = r ? ArmR : ArmL; int k = r ? UpArmR : UpArmL;
                Vec bendUp = hint - (wr - sh).Unit * Vec.Dot(hint, (wr - sh).Unit); m[k] = Bone(Limb(sh, el - sh, bendUp), Limb(r ? ShoulderR : ShoulderL, bd, Back)); m[k + 1] = Bone(Limb(el, wr - el, bendUp), Limb(ElbowAt(r), bd, Back)); m[k + 2] = Bone(Limb(wr, wr - el, bendUp), Limb(WristAt(r), bd, Back));
                Vec hj = Mat.Point(m[Hip], r ? HipR : HipL), kn, an; float[] shoe = Mat.Mul(Mat.Move(r ? p.FootR : p.FootL), Mat.Turn(r ? p.ToeR : p.ToeL, r ? p.HeelR : p.HeelL, 0)); Vec goal = Mat.Point(shoe, new Vec(0, Ankle, 0)); hint = r ? p.KneeR : p.KneeL; Two(hj, goal, hint, Thigh * Longer, Shin * Longer, out kn, out an);
                k = r ? ThighR : ThighL; Vec bend = hint - (an - hj).Unit * Vec.Dot(hint, (an - hj).Unit); m[k] = Bone(Limb(hj, kn - hj, bend), Limb(r ? HipR : HipL, Down, Fore)); m[k + 1] = Bone(Limb(kn, an - kn, bend), Limb(KneeAt(r), Down, Fore));
                float[] f = Mat.Turn(r ? p.ToeR : p.ToeL, r ? p.HeelR : p.HeelL, 0); m[k + 2] = Mat.Mul(Mat.Mul(Mat.Move(an), f), Mat.Move(-AnkleAt(r)));
            }
            Vec grip = (p.HandL + p.HandR) * .5; m[Bat] = p.Bat.Length < .01f ? Mat.Scale(0, 0, 0) : Mat.Mul(Mat.Mul(Limb(grip, p.Bat, new Vec(0, 1, .3)), Mat.Scale(1 / Wide, 1 / Wide, 1 / Wide)), Mat.Move(new Vec(0, -BatGrip, 0))); return m;
        }
    }

    /// <summary>One person to draw this frame: made by Moves (who, where, which pose), drawn by Body.</summary>
    sealed class Worn { public Vec Y, N, Y0, N0; public int Tick = -999, Step; }
    sealed class Man
    {
        public SpriteKind Kind; public int Obj, Sub;                // who, as in Figure
        public Pose Pose = new Pose(); public Vec At; public double Yaw, Scale = 1;      // world place of the feet, facing (Mat.Yaw), size (1 = 6.2 ft tall)
        public BatCam.Pane Pane;                                    // batting view: Left / Right = seen in the window on third / first base
        public int Who;                                             // which player, as Roll counts them (name and number on his back); 0 nobody
        public int Team;                                            // 0 batting side, 1 fielding side, 2 umpire (also the sprite palette)
        public bool Helmet, Glove, Gear, Mask;                      // batting helmet; fielder's glove; catcher's shin guards and chest protector; face mask
        public bool GloveRight;                                     // glove on the right hand (left-handed thrower)
        public bool Ball;                                           // holds the ball in the throwing hand (or in the glove, when BallInGlove)
        public bool BallInGlove;
        public Worn Worn; public int Tick;                          // how he held the glove in the picture before; the console frame this one belongs to
        public bool Stars;                                          // stunned: stars around the head
        public double Speed;                                        // feet per second over the ground, for dust
        public double Cry; public bool Sob;                         // out and on his way to the bench: 0..1 how much he cries; Sob: new tears fly in this frame
    }
}

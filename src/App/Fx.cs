using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// Ball, dust, sparks and fireworks of the modern view. Everything follows the figures the cartridge draws and moves once per console frame, so a pause freezes it.
    /// Step after every console frame; Add puts the present state into a picture.
    /// </summary>
    sealed partial class Fx
    {
        struct Bit { public Vec P, V; public float Size, Grow, R, G, B, A, Life, Age, Drag, Fall, Turn, Spin, Add, Kind; public bool Flat, Floor, Tail, Flutter; }
        struct Later { public int At; public Vec P; public int Rgb; public double Size; }
        const int Most = 900; readonly Bit[] bits = new Bit[Most]; int many; readonly Random rnd = new Random(5); readonly List<Later> later = new List<Later>(); int now;
        readonly Machine m; readonly FieldMap map; static Model ballModel, starModel; readonly Item ballItem, starProto; readonly List<Item> stars = new List<Item>();

        /// <summary>The ball as it is in the picture now.</summary>
        public bool BallOn, ShadowOn; public Vec Ball, Shadow; public double BallR = .5, ShadowR = .8; bool ballField, was, wasField; Vec lastBall, move; double lastH; float[] turn = Mat.One();
        readonly Vec[] past = new Vec[14]; int pasts;
        /// <summary>The console's own ball in the field view (RealOn: this frame shows it). Led: the picture shows the ball of the Flight instead, a little ahead of it. Front: depth at which a camera on its way draws the ball in front of everything (0: the two usual cameras).</summary>
        public Spot Real; public bool RealOn, Led; public double Front;
        readonly Vec[] at = new Vec[64]; readonly bool[] seen = new bool[64]; readonly int[] feet = new int[64]; readonly double[] pace = new double[64]; Vec impAt; bool impOn, impNear; int impGone; int lastState, fireW, fireX, fireY;
        /// <summary>Rises to 1 when a home run leaves the park, then dies away: for the hint of a camera shake.</summary>
        public double Boom;

        public Fx(Machine machine, FieldMap ground) { m = machine; map = ground; if (ballModel == null) { ballModel = MakeBall(); starModel = MakeStar(); } ballItem = new Item(ballModel); ballItem.Shadow = false; starProto = new Item(starModel); }

        // ------------------------------------------------------------------ shapes

        /// <summary>A baseball of radius 1: white leather, two rows of red stitches along the seam.</summary>
        static Model MakeBall()
        {
            Shape s = new Shape(); s.Ink(0xFFFDF6, 4); s.Ball(new Vec(), 1, 1, 1, 20); s.Ink(0xD0202A, 4); const int N = 72; Vec[] c = new Vec[N + 1]; for (int i = 0; i <= N; i++) { double t = 2 * Math.PI * i / N, a = .44; c[i] = new Vec(Math.Cos(t) * (1 - a) + Math.Cos(3 * t) * a * .72, Math.Sin(t) * (1 - a) - Math.Sin(3 * t) * a * .72, 2 * Math.Sqrt(a * (1 - a)) * Math.Sin(2 * t)).Unit; }
            for (int i = 0; i < N; i++) for (int side = -1; side <= 1; side += 2)
                {
                    Vec d = (c[i + 1] - c[i]).Unit, n = c[i], q = Vec.Cross(n, d).Unit; double w0 = .02, w1 = .135; Vec a = (n + q * (side * w0)).Unit * 1.012, b = (n + q * (side * w1) + d * .035).Unit * 1.012, e = (n + q * (side * w1) + d * .078).Unit * 1.012, f = (n + q * (side * w0) + d * .06).Unit * 1.012; s.Tri(a, b, e, n); s.Tri(a, e, f, n);
                }
            return s.Done();
        }
        /// <summary>A plump five-pointed star of radius 1.</summary>
        static Model MakeStar()
        {
            Shape s = new Shape(); s.Ink(0xFFD83A, 4); Vec[] p = new Vec[10]; for (int i = 0; i < 10; i++) { double w = Math.PI * i / 5, r = (i & 1) == 0 ? 1 : .5; p[i] = new Vec(Math.Sin(w) * r, Math.Cos(w) * r, 0); }
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 10; i++) { Vec c = new Vec(0, 0, .42 * side), a = p[i], b = p[(i + 1) % 10], n = Vec.Cross(a - c, b - c).Unit; if (n.Z * side < 0) n = -n; s.Tri(c, a, b, n); } return s.Done();
        }

        // ------------------------------------------------------------------ helpers

        double R(double a, double b) { return a + (b - a) * rnd.NextDouble(); }
        Vec Out(double flat, double up) { double w = R(0, 2 * Math.PI), r = Math.Sqrt(rnd.NextDouble()) * flat; return new Vec(Math.Cos(w) * r, up, Math.Sin(w) * r); }
        void Put(ref Bit b) { if (many < Most) { bits[many++] = b; return; } bits[rnd.Next(Most)] = b; }
        static Bit Make(Vec p, Vec v, double size, double grow, int rgb, double a, double life) { Bit b = new Bit(); b.P = p; b.V = v; b.Size = (float)size; b.Grow = (float)grow; b.R = (rgb >> 16 & 255) / 255f; b.G = (rgb >> 8 & 255) / 255f; b.B = (rgb & 255) / 255f; b.A = (float)a; b.Life = (float)life; return b; }

        public const int Dirt = 1, Chalk = 2, Grass = 0;
        /// <summary>What the ground is made of at a place, from the cartridge's own ballpark.</summary>
        public int Ground(Vec p) { int c = (int)Math.Floor(p.X / Sight.FeetX + Sight.HomeX), r = FieldMap.H - 1 - (int)Math.Floor(p.Z / Sight.FeetZ + Sight.HomeY); if (c >= 0 && r >= 0 && c < FieldMap.W && r < FieldMap.H && (map.Ground[r * FieldMap.W + c] & 3) == 1 && Math.Abs(p.Z - Math.Abs(p.X)) < 2.5 && p.Z > 0) return Chalk; return Ballpark.Dirt(p) ? Dirt : Grass; }
        static readonly int[] DustRgb = { 0xB9C48A, 0xD9A878, 0xFFFFFF };
        /// <summary>Colour of the dust at a place; a park made with the kit has its own earth, track or carpet.</summary>
        static int DustOf(Vec p, int ground) { return Ballpark.Now == null || ground == Chalk ? DustRgb[ground] : Ballpark.Now.DustAt(p, ground == Dirt); }

        /// <summary>A soft cloud from the ground: k = 1 is a ball bouncing hard, seen in the field view.</summary>
        void Cloud(Vec p, double k, int ground, int n)
        {
            for (int i = 0; i < n; i++) { Vec v = Out(5 * k, R(1.2, 4.5) * k); Bit b = Make(p + new Vec(v.X * .06, .25 * k, v.Z * .06), v, R(.45, .8) * k, R(1.6, 2.6) * k, DustOf(p, ground), ground == Grass ? .30 : ground == Chalk ? .75 : .52, R(22, 38)); b.Drag = .90f; b.Fall = .02f; b.Kind = 1; b.Turn = (float)R(0, 6); b.Spin = (float)R(-.03, .03); b.Floor = true; Put(ref b); }
        }
        /// <summary>Crumbs of earth and grass that fly up and fall back.</summary>
        void Crumbs(Vec p, double k, int ground, int n)
        {
            ParkModel park = Ballpark.Now; if (park != null && ground == Grass && park.Smooth(p)) return;
            for (int i = 0; i < n; i++) { int rgb = park != null && ground == Dirt ? park.CrumbAt(p, i % 2 == 0) : ground == Grass ? (i % 3 == 0 ? 0x7A5230 : i % 2 == 0 ? 0x3E8A2C : 0x5DAE3C) : ground == Chalk ? 0xF6F2E8 : i % 2 == 0 ? 0x9A6238 : 0xC08450; Vec v = Out(7 * k, R(6, 14) * k); Bit b = Make(p + new Vec(0, .2, 0), v, R(.10, .21) * k, 0, rgb, 1, R(22, 40)); b.Fall = .55f * (float)k; b.Drag = .985f; b.Kind = 2; b.Floor = true; Put(ref b); }
        }
        void Flash(Vec p, double size, int rgb, double a, double life, float kind, float add) { Bit b = Make(p, new Vec(), size, 0, rgb, a, life); b.Kind = kind; b.Add = add; b.Turn = (float)R(0, 1.5); Put(ref b); }

        // ------------------------------------------------------------------ one console frame

        /// <summary>batting: the hitting view is shown. seenNow: this console frame will be on the screen (nothing new is made in skipped ones). state: console state $22. lens: the field camera, to hang the fireworks in the picture. held: the console shows nothing, the last picture stays with its ball.</summary>
        public void Step(SpriteTap tap, bool batting, bool field, bool seenNow, Lens lens, bool held)
        {
            now++; RealOn = false; int k = 0; Boom *= .93; for (int i = 0; i < many; i++)
            {
                Bit b = bits[i]; if (++b.Age >= b.Life || batting && b.Kind == 5) continue; b.P = b.P + b.V * (1 / 60.0); b.V = b.Drag > 0 ? b.V * b.Drag : b.V; b.V.Y -= b.Fall; b.Size += b.Grow / 60f; b.Turn += b.Spin; if (b.Flutter) { b.V.X += (float)Math.Sin(now * .13 + b.Turn) * .35f; b.V.Z += (float)Math.Cos(now * .11 + b.Turn * 2) * .3f; }
                if (b.Floor && b.P.Y < .12f) { b.P.Y = .12f; if (b.Kind == 1) b.V.Y = Math.Abs(b.V.Y) * .3f; else { b.V = b.V * .35; b.V.Y = Math.Abs(b.V.Y) * .5f; } } bits[k++] = b;
            }
            many = k; for (int i = later.Count - 1; i >= 0; i--) if (later[i].At <= now) { if (seenNow) Burst(later[i].P, later[i].Rgb, later[i].Size); later.RemoveAt(i); }
            if (held) return; int st = m.Ram[0x22]; Figure ball = null, shadow = null, imp = null, fire = null; if (batting || field) foreach (Figure f in tap.Shown) { if (f.Kind == SpriteKind.Ball) ball = f; else if (f.Kind == SpriteKind.BallShadow) shadow = f; else if (f.Kind == SpriteKind.Impact) imp = f; else if (f.Kind == SpriteKind.Fireworks) fire = f; }
            BallStep(tap, ball, shadow, batting, field, seenNow, st); Impacts(imp, seenNow); Fires(tap, fire, seenNow, lens); if (field) Runners(tap, seenNow); else if (batting) Mound(tap, seenNow); else Array.Clear(seen, 0, seen.Length); lastState = st;
        }

        void BallStep(SpriteTap tap, Figure f, Figure sh, bool batting, bool field, bool seenNow, int st)
        {
            if (f != null) NoHomer(); else if (Homer(field, seenNow)) return; if (f != null && f.Field) { Real = Field(f, sh); RealOn = true; if (Led) return; } if (Led && batting) return; Led = false; BallOn = f != null; ShadowOn = false; if (f == null)
            {
                // the ball went into a glove
                if (was && !wasField && batting && seenNow && lastH > .6 && st != 0x0A) { Pop(Toward(lastBall, Near(lastBall)), .8); } else if (was && wasField && field && seenNow && Hands(tap, lastBall)) Pop(lastBall, 1.35);
                was = false; pasts = 0; return;
            }
            double h; Vec p; if (f.Field) { Take(Real); p = Real.P; h = Real.H; }
            else { BatCam.Spot s = new BatCam.Spot(); BatCam.Ball(f.X, f.Y, f.H, 6, ref s); p = new Vec(s.X, Math.Max(s.Height, .3), s.Z); BallR = Pitched(s.Z, was && !wasField); h = s.Height; p = Released(p, was && !wasField); ShadowOn = true; Shadow = new Vec(p.X, 0, p.Z); ShadowR = BallR * 1.25; }
            Travel(p, h, f.Field ? Real.Floor : 0, f.Field, seenNow, !f.Field && st == 0x0A && lastState != 0x0A);       // contact: the console holds the ball for one picture, then cuts to the field
        }
        int thrown, handAt = -99, let = 99; Vec hand, slip;
        /// <summary>The place of the console's first pitched ball is not the place of the pitcher's hand: in its first frames the ball comes over from there. slip: how far they are apart, sideways and up; let: frames since he has let it go. From the sixth frame on it is exactly the console's.</summary>
        Vec Released(Vec p, bool same)
        {
            if (!same) { let = 99; if (p.Z > 30 && now - handAt < 3) { let = 0; slip = hand - p; slip.Z = 0; if (slip.Length > 4) let = 99; } } else if (let < 99) let++;
            return let > 4 ? p : p + slip * Late[let];
        }
        static readonly double[] Late = { .85, .55, .25, .08, .01 };
        /// <summary>Size of the ball of the hitting view. The pitcher's hand holds a small ball: it grows in the first six frames of the pitch.</summary>
        double Pitched(double z, bool same)
        {
            if (!same) thrown = z > 30 ? 0 : 9; else if (thrown < 9) thrown++; double full = .47 + .16 * Math.Max(0, Math.Min(1, z / 58)), hand = .24; return thrown > 5 ? full : hand + (full - hand) * Smooth((thrown + .4) / 6);
        }
        /// <summary>Height of the ball over what lies under it, in pixels. In the cartridge a ball never comes to rest: it sinks by a pixel, a tenth at a time, and is lifted again, as long as it lies there. On the television nobody sees that; here it would hop. So the lowest pixel counts as the ground, and up to the fourth the height comes back.</summary>
        static double Lies(double h) { return h >= 4 ? h : Math.Max(0, (h - 1.1) * 4 / 2.9); }
        /// <summary>The ball of the field view, from its figure and its shadow's.</summary>
        public static Spot Field(Figure f, Figure sh)
        {
            Spot s = new Spot(); double px = f.H < 0 ? 3.1 : f.H < 96 ? 3.1 + 5.1 * Smooth(f.H / 96) : 8.2; double low = sh == null ? 0 : sh.H, h = low + Lies(f.H - low); s.R = px / 2 * Sight.FeetX; s.P = Sight.FromField(f.X, f.Y, h); s.P.Y += (float)(s.R * .9); s.H = h * Sight.FeetUp; s.Shadow = s.P; s.Shadow.Y = 0; if (sh != null) { s.Shade = true; s.Shadow = Sight.FromField(sh.X, sh.Y, sh.H); s.Floor = sh.H * Sight.FeetUp; } s.ShadowR = Math.Max(1.35, s.R * 1.18); return s;
        }
        void Take(Spot s) { BallR = s.R; Shadow = s.Shadow; ShadowOn = s.Shade; ShadowR = s.ShadowR; }
        /// <summary>Once per console frame while Led: the ball on its way from the bat into the field view.</summary>
        public void Fly(Spot s, bool seenNow) { if (was && !wasField) { wasField = true; move = new Vec(); pasts = Math.Min(pasts, 1); } BallOn = true; Take(s); Travel(s.P, s.H, s.Floor, true, seenNow, false); }
        /// <summary>No ball in this frame, and nobody caught it.</summary>
        public void Hide() { BallOn = ShadowOn = was = false; pasts = 0; }
        /// <summary>The console's ball again.</summary>
        public void Resume(bool seenNow) { if (RealOn) Fly(Real, seenNow); else Hide(); Led = false; }

        /// <summary>Spin, trail and bounce of the ball on its way to p. h: feet above the grass; floor: height of what lies under it.</summary>
        void Travel(Vec p, double h, double floor, bool field, bool seenNow, bool contact)
        {
            bool fresh = !was || wasField != field; Vec d = fresh ? new Vec() : p - lastBall; double speed = d.Length; if (speed > 25) { d = new Vec(); pasts = 0; } if (fresh) pasts = 0;
            if (speed > .02) { Vec axis = Vec.Cross(new Vec(0, 1, 0), d); if (axis.Length < .01f) axis = new Vec(1, 0, 0); double w = field ? Math.Min(28, speed / BallR * 22) : 27; turn = Mat.Mul(Spin(axis.Unit, w), turn); if (now % 120 == 0) turn = Tidy(turn); }
            for (int i = past.Length - 1; i > 0; i--) past[i] = past[i - 1]; past[0] = p; if (pasts < past.Length) pasts++;
            if (seenNow)
            {
                if (contact) Contact(p);
                if (field && was && wasField) { double up = p.Y - lastBall.Y; if (move.Y < -.09 && up > -.02 && h - floor < 3 && now - impGone > 6 && !impNear) Bounce(new Vec(p.X, floor, p.Z), Math.Min(1.1, .35 - move.Y * .8)); }
            }
            move = d; lastBall = p; lastH = h; was = true; wasField = field; Ball = p; ballField = field;
        }
        /// <summary>Is a fielder close enough to have caught the ball there?</summary>
        static bool Hands(SpriteTap tap, Vec p) { foreach (Figure f in tap.Shown) if (f.Kind == SpriteKind.Fielder && (Sight.FromField(f.X, f.Y, 0) - new Vec(p.X, 0, p.Z)).Length < 9 && p.Y < 16) return true; return false; }
        static double Smooth(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
        static float[] Spin(Vec a, double deg) { double w = deg * Math.PI / 180, c = Math.Cos(w), s = Math.Sin(w), t = 1 - c; return new float[] { (float)(t * a.X * a.X + c), (float)(t * a.X * a.Y - s * a.Z), (float)(t * a.X * a.Z + s * a.Y), 0, (float)(t * a.X * a.Y + s * a.Z), (float)(t * a.Y * a.Y + c), (float)(t * a.Y * a.Z - s * a.X), 0, (float)(t * a.X * a.Z - s * a.Y), (float)(t * a.Y * a.Z + s * a.X), (float)(t * a.Z * a.Z + c), 0, 0, 0, 0, 1 }; }
        static float[] Tidy(float[] r) { Vec x = new Vec(r[0], r[4], r[8]).Unit, y = new Vec(r[1], r[5], r[9]); y = (y - x * Vec.Dot(x, y)).Unit; return Mat.Frame(x, y, Vec.Cross(x, y), new Vec()); }

        /// <summary>The console draws the pitched ball over everybody. Near the plate it is therefore shown on the same line of sight, but in front of the catcher: same place and size on the screen.</summary>
        static double Near(Vec p) { return p.Z > 4 ? 1 : (BatCam.Back - 14.5) / (p.Z + BatCam.Back); }
        /// <summary>Field view: the console draws the ball over men, walls and stands. It is therefore shown on the same line of sight, just behind the near plane: this is its share of the way from the camera.</summary>
        double Ahead(Lens l, Vec p) { return Own ? 1 : Math.Min(1, (Front > 0 ? Front : Sight.FieldFar - 320) / Vec.Dot(p - l.Eye, l.Look)); }
        static Vec Toward(Vec p, double k) { Vec e = new Vec(0, BatCam.High, -BatCam.Back); return e + (p - e) * k; }

        void Contact(Vec p)
        {
            p = Toward(p, Near(p));
            Flash(p, 2.0, 0xFFE9A8, .85, 8, 3, .5f); Flash(p, 1.05, 0xFFF8E0, .75, 6, 0, .5f); Bit r = Make(p, new Vec(), .5, 13, 0xFFFFFF, .45, 11); r.Kind = 4; Put(ref r);
            for (int i = 0; i < 16; i++) { double w = R(0, 2 * Math.PI), s = R(9, 24); Bit b = Make(p, new Vec(Math.Cos(w) * s, Math.Sin(w) * s * .8 + 3, R(2, 12)), R(.10, .2), 0, i % 3 == 0 ? 0xFFFFFF : 0xFFD76A, 1, R(9, 18)); b.Drag = .90f; b.Fall = .3f; b.Kind = 0; b.Add = .7f; b.Tail = true; Put(ref b); }
        }
        void Pop(Vec p, double k) { Bit r = Make(p, new Vec(), .35 * k, 9 * k, 0xFFF8E8, .42, 9); r.Kind = 4; Put(ref r); if (k > 1) for (int i = 0; i < 5; i++) { Bit b = Make(p, Out(3 * k, R(.4, 2.2) * k), R(.25, .45) * k, 1.5 * k, 0xEBD9BC, .32, R(12, 20)); b.Kind = 1; b.Drag = .9f; b.Turn = (float)R(0, 6); Put(ref b); } }
        void Bounce(Vec p, double k) { int g = Ground(p); if (p.Y > 1) g = Grass; Cloud(p, k * 1.35, g, g == Grass ? 4 : 8); Crumbs(p, k * 1.3, g, g == Grass ? 7 : 8); }

        void Impacts(Figure f, bool seenNow)
        {
            impNear = f != null; if (f == null) { if (impOn) impGone = now; impOn = false; return; }
            Vec p; if (f.Field) p = Sight.FromField(f.X, f.Y, f.H); else { double x, z; BatCam.Ground(f.X, f.Y, out x, out z); p = new Vec(x, 0, z); }
            bool fresh = !impOn || (p - impAt).Length > 1.5f; impOn = true; impAt = p; if (!fresh || !seenNow) return;
            if (f.Field) { int g = Ground(p); Cloud(p, 1.65, g, 11); Crumbs(p, 1.4, g, 14); } else { Cloud(p, .8, Dirt, 12); Crumbs(p, .8, Dirt, 12); }
        }

        /// <summary>The ground under a man. The cartridge's dirt ends a little earlier than the park's, so grass this close to it counts as dirt.</summary>
        int Under(Vec p) { return Ground(p); }

        /// <summary>Dust at running feet, slides and dives. Works from the cartridge's own places, so it also serves men outside the old picture.</summary>
        void Runners(SpriteTap tap, bool seenNow)
        {
            foreach (Figure f in tap.Shown)
            {
                if (f.Fixed || f.Obj < 0x400 || f.Kind != SpriteKind.Runner && f.Kind != SpriteKind.Fielder) continue; int i = f.Obj - 0x400 >> 4; if (i >= at.Length) continue; Vec p = Sight.FromField(f.X, f.Y, 0); if (!seen[i]) { seen[i] = true; at[i] = p; pace[i] = 0; continue; }
                Vec d = p - at[i]; at[i] = p; double v = d.Length; if (v > 4) { pace[i] = 0; continue; } pace[i] += (v - pace[i]) * .25; if (!seenNow) continue; int g = Under(p); bool low = f.Pic.Width >= 14 && f.Pic.Height <= 15 && f.Pic.Height > 0 && (f.Kind == SpriteKind.Runner ? f.Pic.Width >= 15 : f.Pic.Height <= 11);
                if (low && v > .15)
                {   // on the ground and still moving: a slide or a dive
                    Vec back = d.Unit; for (int k = 0; k < 4; k++) { Bit b = Make(p + new Vec(R(-1.2, 1.2), .3, R(-1.2, 1.2)) - back * 1.4, new Vec(-back.X * 2 + R(-3, 3), R(1.5, 5), -back.Z * 2 + R(-3, 3)), R(.8, 1.3), R(2.4, 4), DustOf(p, g), g == Grass ? .24 : .60, R(24, 42)); b.Kind = 1; b.Drag = .92f; b.Fall = .03f; b.Turn = (float)R(0, 6); b.Spin = (float)R(-.03, .03); b.Floor = true; Put(ref b); }
                    if ((now & 1) == 0) Crumbs(p, .9, g, 1); continue;
                }
                if (pace[i] < .18 || (feet[i]++) % 9 != 0) continue; { Vec back = d.Unit; Bit b = Make(p + new Vec(R(-.4, .4), .2, R(-.3, .3)) - back * .5, new Vec(-back.X * 2 + R(-1, 1), R(.8, 2), -back.Z * 2 + R(-1, 1)), .45, 1.7, DustOf(p, g), g == Grass ? .13 : .42, R(16, 26)); b.Kind = 1; b.Drag = .9f; b.Turn = (float)R(0, 6); b.Floor = true; Put(ref b); }
            }
        }

        /// <summary>The pitcher's landing foot and the batter's stride.</summary>
        void Mound(SpriteTap tap, bool seenNow)
        {
            foreach (Figure f in tap.Shown) if (f.Kind == SpriteKind.Pitcher && f.Obj >= 0x400) { int i = f.Obj - 0x400 >> 4; if (i >= feet.Length) continue; if (feet[i] != f.State && f.State == 0x0E && seenNow) { double x, z; BatCam.Ground(f.SX, f.SY + 4, out x, out z); Cloud(new Vec(x, 0, z - 1), .45, Dirt, 5); } feet[i] = f.State; }
        }

        // ------------------------------------------------------------------ fireworks

        static readonly int[] FireRgb = { 0xFFC21A, 0xFF3B2E, 0x3FB4FF, 0xB6FF3A, 0xFF4FD0, 0xFFF0B0 }; int lastFire = -999;
        /// <summary>True while the console shows fireworks (and shortly after).</summary>
        public bool Burning { get { return now - lastFire < 40; } }
        void Fires(SpriteTap tap, Figure f, bool seenNow, Lens lens)
        {
            if (f == null || lens == null) { fireW = 0; return; } lastFire = now; bool fresh = fireW == 0 || f.SX != fireX || f.SY != fireY || f.Pic.Width < fireW; fireW = f.Pic.Width; fireX = f.SX; fireY = f.SY; if (!fresh) return; Boom = 1; if (!seenNow) return;
            // The console draws them on the glass; here they hang between the camera and the stands, at the same place of the picture. More of them light up beside the old picture.
            Burst(Glass(lens, tap, f.SX, f.SY), FireRgb[rnd.Next(FireRgb.Length)], 1); for (int k = 0; k < 2; k++) { Later l = new Later(); l.At = now + 5 + rnd.Next(14); l.P = Glass(lens, tap, 128 + (k == 0 ? -1 : 1) * R(95, 190), R(28, 88)); l.Rgb = FireRgb[rnd.Next(FireRgb.Length)]; l.Size = R(.7, 1); if (later.Count < 12) later.Add(l); }
        }
        /// <summary>A place in front of the field camera that is seen at a point of the console's picture.</summary>
        static Vec Glass(Lens l, SpriteTap t, double sx, double sy) { Vec ground = Sight.FromField(t.CamX + sx, t.CamY + 240 - sy, 0); return ground + (l.Eye - ground).Unit * (ground.Z > 150 ? 210 : 150); }
        void Burst(Vec c, int rgb, double k)
        {
            Flash(c, 26 * k, rgb, .50, 20, 0, .5f); Flash(c, 9 * k, 0xFFFFFF, 1, 9, 3, .6f); int n = 84, second = FireRgb[rnd.Next(FireRgb.Length)];
            for (int i = 0; i < n; i++) { double y = 1 - 2 * (i + .5) / n, r = Math.Sqrt(1 - y * y), w = i * 2.39996 + R(-.1, .1), s = (i % 3 == 0 ? 44 : 74) * k * R(.92, 1.08); Bit b = Make(c, new Vec(Math.Cos(w) * r * s, y * s, Math.Sin(w) * r * s), 1.15 * k, -.35, i % 3 == 0 ? second : rgb, 1, R(50, 78)); b.Drag = .955f; b.Fall = .10f; b.Add = .3f; b.Tail = true; Put(ref b); }
        }
        /// <summary>Paper flakes over the infield, in two colours and white. Place: middle of the shower.</summary>
        public void Confetti(Vec c, int a, int b2, int n) { for (int i = 0; i < n; i++) { Bit b = Make(c + new Vec(R(-90, 90), R(20, 75), R(-45, 45)), new Vec(R(-3, 3), R(-9, -5), R(-2, 2)), R(.5, .85), 0, i % 3 == 0 ? a : i % 3 == 1 ? b2 : 0xFFFFFF, 1, R(170, 330)); b.Kind = 5; b.Turn = (float)R(0, 6); b.Spin = (float)R(-.12, .12); b.Drag = .995f; b.Fall = .02f; b.Flutter = true; Put(ref b); } }

        // ------------------------------------------------------------------ tears

        readonly Tears tears = new Tears();
        /// <summary>Once per console frame: the tears of men who are out. on: the field is shown; seenNow: this frame will be on the screen; held: the console shows nothing, drops in the air fall down.</summary>
        public void Weep(List<Man> men, bool on, bool seenNow, bool held) { foreach (Man q in men) if (q.Kind == SpriteKind.Pitcher && q.Ball) { hand = Body.HeldAt(q); handAt = now; } if (!on && !held) tears.Clear(); else tears.Step(men, on && seenNow); }

        // ------------------------------------------------------------------ into the picture

        /// <summary>men: for the stars round a stunned player's head.</summary>
        public void Add(Shot s, List<Man> men)
        {
            if (ShadowOn) { Puff q = new Puff(); q.At = Shadow + new Vec(0, .24, 0); q.Size = (float)(ShadowR * 1.12); q.Kind = 6; q.Flat = true; q.A = .62f; q.R = .02f; q.G = .05f; q.B = .03f; s.Puffs.Add(q); }
            if (BallOn)
            {
                bool ballField = this.ballField || Front > 0; double near = ballField ? Ahead(s.Lens, Ball) : Near(Ball); float r = (float)(BallR * near); ballItem.World = Mat.Mul(Mat.Move(ballField ? s.Lens.Eye + (Ball - s.Lens.Eye) * near : Toward(Ball, near)), Mat.Mul(turn, Mat.Scale(r, r, r))); s.Items.Add(ballItem); double v = move.Length; if (pasts > 2 && v > (ballField ? .9 : .5))
                {   // a short veil behind a fast ball
                    double a0 = Math.Min(ballField ? .26 : .20, (v - .4) * .16); int n = Math.Min(pasts - 1, ballField ? 7 : 5); for (int i = 1; i <= n; i++) for (int h = 0; h < 2; h++) { Puff q = new Puff(); double t = i - h * .5; q.At = Vec.Mix(past[i], past[i - 1], h * .5); q.At = ballField ? s.Lens.Eye + (q.At - s.Lens.Eye) * Ahead(s.Lens, q.At) : Toward(q.At, near); q.Size = (float)(BallR * near * (1.05 - t / n * .55)); q.R = q.G = q.B = 1; q.A = (float)(a0 * (1 - t / (n + 1))); s.Puffs.Add(q); }
                }
            }
            for (int i = 0; i < many; i++)
            {
                Bit b = bits[i]; float t = b.Age / b.Life; Puff q = new Puff(); q.At = b.P; q.Size = Math.Max(.02f, b.Size); q.R = b.R; q.G = b.G; q.B = b.B; q.Kind = b.Kind; q.Turn = b.Turn; q.Add = b.Add; q.Flat = b.Flat; q.A = b.A * (b.Kind == 2 || b.Kind == 5 ? Math.Min(1, (1 - t) * 5) : b.Tail ? Math.Min(1, (1 - t) * 1.8f) : (1 - t) * (b.Kind == 1 ? Math.Min(1, b.Age / 3 + .4f) : 1));
                if (b.Kind == 5) q.Size *= (float)(.35 + .65 * Math.Abs(Math.Cos(now * .16 + b.Turn * 3))); if (b.Tail && t > .55f && (now + i) % 5 == 0) q.A *= .45f; s.Puffs.Add(q); if (b.Tail && b.Size > .5f) { Puff c = q; c.Size *= .45f; c.R = c.G = c.B = 1; c.A *= .8f; s.Puffs.Add(c); }
                if (b.Tail) for (int k = 1; k <= 2; k++) { q.At = b.P - b.V * (k * .028); q.Size = b.Size * (1 - k * .25f); q.A *= .5f; s.Puffs.Add(q); }
            }
            Scraps(s); tears.Add(s); int z = 0; foreach (Man a in men) if (a.Stars) for (int k = 0; k < 4; k++)
                    {
                        if (stars.Count <= z) stars.Add(new Item(starModel)); Item e = stars[z++]; e.Shadow = false; double w = now * .11 + k * Math.PI / 2, big = .42 * a.Scale; Vec p = a.At + new Vec(Math.Cos(w) * 1.5 * a.Scale, (a.Pose.Hip.Y + 4.55 + Math.Sin(now * .17 + k) * .12) * Rig.Size * a.Scale, Math.Sin(w) * 1.5 * a.Scale); e.World = Mat.Mul(Mat.Move(p), Mat.Mul(Mat.Yaw(180 + Math.Sin(now * .1 + k) * 40), Mat.Mul(Mat.Roll(now * 5 + k * 20), Mat.Scale(big, big, big)))); s.Items.Add(e);
                    }
        }
        public int Count { get { return many; } }
        public void Clear() { many = scrapCount = 0; tears.Clear(); later.Clear(); was = false; BallOn = ShadowOn = false; pasts = 0; Array.Clear(seen, 0, seen.Length); }
    }
}

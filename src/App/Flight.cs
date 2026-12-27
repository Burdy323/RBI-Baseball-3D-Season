using System;
using System.Collections.Generic;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>The ball in one frame of the field view. R: its radius; H: feet above the grass; Floor: height of what lies under it.</summary>
    struct Spot { public Vec P, Shadow; public double R, ShadowR, H, Floor; public bool Shade; }

    /// <summary>
    /// Looks ahead: a second, silent console that is given the state of the real one and runs some frames further. It tells where the ball will fly and where everybody will stand while the real one still loads the field.
    /// The real console never notices. 0.3 ms per frame.
    /// </summary>
    sealed class Scout
    {
        /// <summary>One coming frame. Lit: the field is shown; Ball: the ball too; Nine: where fielders and runners are.</summary>
        public struct Glimpse { public bool Lit, Ball; public double CamX, CamY; public Spot At; public List<Post> Nine; }
        /// <summary>Place of a man: his object and what he is (1 to 4 runners, 5 the pitcher, 6 the catcher, 7 to 13 the others).</summary>
        public struct Post { public int Obj, Type; public Vec At; }
        readonly Machine real, m; readonly SpriteTap tap; readonly CartGame game; Moves moves; readonly List<Glimpse> seen = new List<Glimpse>(); int lit;
        /// <summary>The frames seen so far; the first one is the frame after Start.</summary>
        public List<Glimpse> Seen { get { return seen; } }
        /// <summary>Number of the first frame that shows the field, -1 when not yet found.</summary>
        public int Lit { get { return lit; } }
        /// <summary>Everybody in the field view, two frames after it begins (the first frames come without runners), and the object types that go with them.</summary>
        public readonly List<Man> Men = new List<Man>(); public readonly Dictionary<int, int> Type = new Dictionary<int, int>();

        public Scout(Machine r, CartGame g)
        {
            real = r; game = g; int p = r.Cart.Prg.Length, c = r.Cart.Chr.Length; byte[] file = new byte[16 + p + c]; file[0] = (byte)'N'; file[1] = (byte)'E'; file[2] = (byte)'S'; file[3] = 0x1A; file[4] = (byte)(p / 16384); file[5] = (byte)(c / 8192); file[6] = (byte)((r.Cart.Mapper & 15) << 4 | (r.Cart.VerticalMirroring ? 1 : 0)); file[7] = (byte)(r.Cart.Mapper & 0xF0);
            m = new Machine(new Cart(file)); m.Hooks[Launch] = 1; m.OnExec = Hook; if (r.Park != null) Grounds.Open(m, (Grounds)r.Park); tap = new SpriteTap(m); Start(new Moves(real, tap)); Run(3);       // a first run, so that the first hit does not have to wait for the compiler
        }
        const int Launch = 0x0C8C6;
        /// <summary>The one change our games make to the flight of a ball: the hitters of the cartridge's own computer lose less strength off the bat's sweet spot (see CartGame).</summary>
        void Hook(int at) { if (m.Park != null) Grounds.Rule(m, at); if (at == Launch && game != null && game.Set.Control[m.Ram[0x115] != 0 ? 1 : 0] < 0) m.Cpu.X = (byte)Math.Max(0, m.Cpu.X - game.Weaker); }

        /// <summary>Begins at the present frame of the real console. now: the men of that frame.</summary>
        public void Start(Moves now)
        {
            Buffer.BlockCopy(real.Cart.Prg, 0, m.Cart.Prg, 0, m.Cart.Prg.Length); Buffer.BlockCopy(real.Cart.Chr, 0, m.Cart.Chr, 0, m.Cart.Chr.Length); m.LoadState(real.SaveState()); m.Jammed = false; m.Pad1 = real.Pad1; m.Pad2 = real.Pad2; m.Mute = true; m.Ppu.NoDraw = true; early = false; tap.Reset(); seen.Clear(); Men.Clear(); Type.Clear(); lit = -1; moves = new Moves(m, tap); moves.Like(now);
        }
        readonly byte[] first = new byte[2048]; bool early;
        /// <summary>The bat has met the ball, and the field comes with the next frame of the console: a part of the work can be done now. Right: is the real console where the scout has seen it one frame before? Otherwise everything is done again.</summary>
        public void Early(Moves now) { Start(now); Run(1); Buffer.BlockCopy(m.Ram, 0, first, 0, first.Length); Run(8); early = seen.Count == 9 && lit < 0; }
        public bool Right() { if (!early) return false; early = false; for (int i = 0; i < first.Length; i++) if (real.Ram[i] != first[i]) return false; seen.RemoveAt(0); return true; }
        /// <summary>Made-up frames, to try everything out before the first hit.</summary>
        public void Pretend(Man b) { seen.Clear(); Men.Clear(); Men.Add(b); Type[b.Obj] = 1; lit = 11; for (int i = 0; i < 60; i++) { Glimpse g = new Glimpse(); g.Lit = g.Ball = i >= lit; g.Nine = new List<Post>(); g.At.P = g.At.Shadow = new Vec(i, 3, i * 2); g.At.R = g.At.ShadowR = 1; seen.Add(g); } }
        public void Run(int frames)
        {
            for (int i = 0; i < frames && !m.Jammed; i++)
            {
                if (game != null && seen.Count > 0) { if (game.Set.Control[0] < 0) m.Pad1 &= Pad.Down; if (game.Set.Control[1] < 0) m.Pad2 &= Pad.Down; if (lit >= 0) { if (game.Set.Control[0] < 0) m.Pad1 = Pad.None; if (game.Set.Control[1] < 0) m.Pad2 = Pad.None; } }       // the computer's buttons are not known here, except for the one that lifts the ball
                m.RunFrame(); Glimpse g = new Glimpse(); Figure ball = null, shade = null; if (tap.Visible && tap.View == 2) foreach (Figure f in tap.Shown) { if (!f.Fixed) g.Lit = true; if (f.Kind == SpriteKind.Ball) ball = f; else if (f.Kind == SpriteKind.BallShadow) shade = f; }
                if (g.Lit)
                {
                    if (lit < 0) lit = seen.Count; g.CamX = tap.CamX; g.CamY = tap.CamY; int k = seen.Count - lit; if (k < 3) { moves.Step(); if (k == 2) { Men.AddRange(moves.Now); foreach (Figure f in tap.Shown) if (!f.Fixed && f.Obj >= 0) Type[f.Obj] = f.Type; } }
                    if (ball != null) { g.Ball = true; g.At = Fx.Field(ball, shade); } g.Nine = new List<Post>(13); foreach (Figure f in tap.Shown) if ((f.Kind == SpriteKind.Fielder || f.Kind == SpriteKind.Runner) && !f.Fixed) { Post q = new Post(); q.Obj = f.Obj; q.Type = f.Type; q.At = Sight.FromField(f.X, f.Y, 0); g.Nine.Add(q); }
                }
                seen.Add(g);
            }
        }
    }

    /// <summary>
    /// The way from the hitting view into the field view as one continuous shot. When the bat meets the ball the console goes dark for eleven frames and loads the field; the modern view uses them: the ball flies on along the path that the scout has seen,
    /// the camera backs away on its line of sight until it is the field camera, and everybody glides from his place, size and pose into his figure of the field view.
    /// The shown ball is ahead of the console's at first. It flies a little slower than the real one, until both are the same; it never waits for the real one and never goes back.
    /// Step once per console frame, after men and ball have been worked out; everything else only looks at what Step has prepared.
    /// </summary>
    sealed class Flight
    {
        /// <summary>One man on his way: how he is in the hitting view (A), how he is in the field view (B). Either can be missing. From: frame in which he came; Turn: degrees from A to B, always the same way round. Bow: how far he leaves the straight way in frame Peak, to go around a runner.</summary>
        sealed class Pair { public Man A, B; public int From, Peak; public double Turn; public Vec Bow, Spot, Go, Off; public bool Runs; public readonly Worn Worn = new Worn(); }

        readonly Machine m; readonly Moves moves; readonly Fx fx; readonly Scout scout; readonly List<Pair> pairs = new List<Pair>(); int lastState, k, lit, end, tick;        // k: frames since the hit; lit: first frame of the field view; end: the camera has arrived; tick: never starts again, for the gloves
        /// <summary>Camera and men are on their way.</summary>
        public bool On;
        /// <summary>Everybody as he is to be drawn; and those who are still seen in the base windows.</summary>
        public readonly List<Man> Men = new List<Man>(); public readonly List<Man>[] Windows = { new List<Man>(), new List<Man>() };
        /// <summary>How far the camera is: 0 hitting view, 1 field view.</summary>
        public double Way;
        /// <summary>Strength of the hitting view's display and windows, and of the field view's display.</summary>
        public float Old = 1, New = 1;
        public int Frame { get { return k; } }

        public Flight(Machine machine, Moves mv, Fx f, CartGame g) { m = machine; moves = mv; fx = f; scout = new Scout(m, g); Rehearse(); }
        /// <summary>Goes through everything once, so that the first hit does not have to wait for the compiler.</summary>
        void Rehearse()
        {
            Man a = new Man(), b = new Man(); a.Kind = SpriteKind.Batter; b.Kind = SpriteKind.Runner; a.Pose.Bat = new Vec(0, 1, 0); a.Worn = new Worn(); b.Worn = new Worn(); scout.Pretend(b); moves.Now.Add(a); fx.BallOn = On = true; Plan(new List<Man>()); for (k = 1; k < 16; k += 7) { Learn(); Ball(false); Rest(false); People(false); } Bend(3); Soon(true);
            double front; Lens l = Between(Sight.Batting(72, 8, 184, 232), Sight.Field(256, 0, 1.8, 1), .5, out front); Ease(5, 28); fx.Add(new Shot { Lens = l }, Men); Stop(); fx.Clear(); moves.Now.Clear(); pairs.Clear(); path.Clear(); index.Clear(); scout.Seen.Clear(); Men.Clear(); k = 0;
        }

        // ------------------------------------------------------------------ console frames

        /// <summary>batting, field: the view that the console shows in this frame (none while it is dark). was: the hitting view was the last picture. nine: the fielding side of the hitting view.</summary>
        public void Step(bool batting, bool field, bool was, List<Man> nine)
        {
            if (broken) return; int st = m.Ram[0x22]; bool start = st == 0x0A && lastState != 0x0A && was; lastState = st; if (start && !m.Mute) { Begin(); return; } bool hit = st == 9 && Met(); if (hit && !met && was && !m.Mute) scout.Early(moves); met = hit;
            if (!On && !fx.Led && bat == null) return; k++; tick++;
            if (On && k == 1 && !Plan(nine)) { Stop(); return; }
            if (On)
            {
                if (field && k < lit) lit = k; if (!field && k > lit + 8 || batting && k > lit) { Stop(); return; } if (!field) moves.GoOn = true; Way = Ease(k, end); Old = 1 - (float)Smooth(k / 8.0); New = (float)Smooth((k - lit + 1) / 12.0); if (k >= end) { On = false; Way = Old = New = 1; }
            }
            if (fx.Led && k > 1 && scout.Seen.Count < scout.Lit + Lead + 8) scout.Run(5); Ball(field); Rest(field); if (On) People(field); if (bat != null && ++batAge > 95) bat = null;
        }
        /// <summary>Something went wrong here: no more flights in this game; the picture then simply changes to the field.</summary>
        public void Fail() { broken = true; try { Stop(); } catch (Exception) { } }
        bool broken;
        void Stop() { On = false; Way = Old = New = 1; if (fx.Led) fx.Resume(!m.Ppu.NoDraw); bat = null; }

        /// <summary>The console has just found out that the bat meets the ball (or the ball the batter).</summary>
        bool met; bool Met() { for (int i = 0x400; i < 0x500; i += 16) if (m.Ram[i] == 0 && m.Ram[i + 1] == 4) return true; return false; }
        /// <summary>The scout's work is spread over three frames: the first picture after the hit is still the hitting view and needs nothing of it.</summary>
        void Begin()
        {
            Stop(); if (scout.Right()) scout.Run(7); else { scout.Start(moves); scout.Run(9); } On = moves.GoOn = true; k = 0; Way = 0; lit = end = 99; }
        bool Plan(List<Man> nine)
        {
            for (int i = 0; i < 24 && scout.Men.Count == 0; i++) scout.Run(1); if (scout.Men.Count == 0) return false; scout.Run(Join); lit = scout.Lit + 1; end = lit + 16; Match(nine); Part(); path.Clear(); index.Clear(); known = 0; rests = !fx.BallOn && scout.Seen[scout.Lit].Ball; if (rests) rest = scout.Seen[scout.Lit].At.P; else if (fx.BallOn) Aim(); return true;
        }
        /// <summary>Where the console's field camera will stand, as long as the console has not shown it.</summary>
        public bool Camera(out double x, out double y) { x = y = 0; if (!On || k < 1 || k >= lit) return false; x = scout.Seen[scout.Lit].CamX; y = scout.Seen[scout.Lit].CamY; return true; }

        static double Smooth(double t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
        /// <summary>The camera's way: a soft start, fastest just after the hit, then slower and slower, as the ball's distance from the plate grows. So the ball goes on across the picture although the picture gets wider.</summary>
        static double Ease(double k, double end)
        {
            if (k <= 0) return 0; if (k >= end) return 1; double x = k / end, way = 0, all = 0; for (int i = 1; i < When.Length; i++) { double w = When[i] - When[i - 1], t = Math.Max(0, Math.Min(1, (x - When[i - 1]) / w)); all += w * (Rate[i - 1] + Rate[i]) / 2; way += w * t * (Rate[i - 1] + (Rate[i] - Rate[i - 1]) * t / 2); } return way / all;
        }
        // speed of the camera at these parts of its time: chosen with 95 hits so that the ball's speed on the screen falls evenly in the first ten frames, without a hard brake right after the bat and without a crawl behind it
        static readonly double[] When = { 0, .036, .0715, .107, .143, .18, .215, .27, .36, .5, .72, 1 }, Rate = { .5, .9, 1, .9, .78, .68, .6, .505, .345, .205, .129, 0 };

        // ------------------------------------------------------------------ the camera

        /// <summary>A camera that looks along the yz plane without tilt to the side, seen from home plate: downward angle, distance and half the picture's height there, direction from the camera to the plate, place of the plate in the picture (-1 .. 1).</summary>
        struct Stand
        {
            public double Angle, Far, Half, SideX, SideY, X, Y, Aspect;
            public Stand(Lens l)
            {
                float[] c = l.Clip; double n = Math.Sqrt(c[12] * c[12] + c[13] * c[13] + c[14] * c[14]), dy = c[13] / n, dz = c[14] / n, uy = dz, uz = -dy; Angle = Math.Atan2(-dy, dz); Far = c[15] / n; X = c[3] / c[15]; Y = c[7] / c[15];
                double up = (c[5] * uy + c[6] * uz) / n, across = c[0] / n, sx = (c[1] * dy + c[2] * dz) / n, sy = (c[5] * dy + c[6] * dz) / n; Half = Far / up; Aspect = up / across; SideX = (X - sx) / across; SideY = (Y - sy) / up;
            }
        }
        const double Deep = 300;
        /// <summary>
        /// The camera between two others. The size of things at the plate and at the outfield wall changes evenly (in ratio, not in feet), and the distance follows from both: a camera that backs away while it zooms in. Nothing grows and shrinks again on the way.
        /// The plate stays where it is in the picture. front: depth at which the ball is drawn, just behind the near plane.
        /// </summary>
        public static Lens Between(Lens a, Lens b, double e, out double front)
        {
            Stand s = new Stand(a), t = new Stand(b); double g = s.Angle + (t.Angle - s.Angle) * e, ra = s.Far / (s.Far + Deep * Math.Cos(s.Angle)), rb = t.Far / (t.Far + Deep * Math.Cos(t.Angle)), r = Math.Exp(Math.Log(ra) + (Math.Log(rb) - Math.Log(ra)) * e), far = Deep * Math.Cos(g) * r / (1 - r), half = Math.Exp(Math.Log(s.Half) + (Math.Log(t.Half) - Math.Log(s.Half)) * e);
            double pa = Math.Atan(-s.SideY) + s.Angle, pb = Math.Atan(-t.SideY) + t.Angle, sy = -Math.Tan(pa + (pb - pa) * e - g), sx = s.SideX + (t.SideX - s.SideX) * e, x = s.X + (t.X - s.X) * e, y = s.Y + (t.Y - s.Y) * e, tan = half / far, up = 1 / tan, across = up / (s.Aspect + (t.Aspect - s.Aspect) * e);
            Vec d = new Vec(0, -Math.Sin(g), Math.Cos(g)), u = new Vec(0, Math.Cos(g), Math.Sin(g)); double cx = x - sx * across, cy = y - sy * up, room = 39 + 215 * e, near = Math.Max(Math.Min(6, far * .5), far - room), beyond = far + 1355 - 860 * e, p = (beyond + near) / (beyond - near), q = -2 * beyond * near / (beyond - near);
            Lens l = new Lens(); l.Eye = new Vec(-sx * far, 0, 0) - d * far - u * (sy * far); l.Look = d; l.Focus = Vec.Mix(a.Focus, b.Focus, e); l.Reach = (float)(a.Reach + (b.Reach - a.Reach) * e); front = near + Math.Min(10, near * .2);
            l.Clip = new float[] { (float)across, (float)(cx * d.Y), (float)(cx * d.Z), (float)(x * far), 0, (float)(up * u.Y + cy * d.Y), (float)(up * u.Z + cy * d.Z), (float)(y * far), 0, (float)(p * d.Y), (float)(p * d.Z), (float)(p * far + q), 0, d.Y, d.Z, (float)far }; return l;
        }

        // ------------------------------------------------------------------ the ball

        readonly List<Spot> path = new List<Spot>(); readonly List<int> index = new List<int>(); Vec from; double fromR, shown, run, pace, joint, leave; int bend; readonly double[] arc = new double[33]; const int Join = 6, Lead = 62;       // path: the ball's places in the field, each once; index: console frame -> place; from: where it was hit; shown: place that is shown, counted from the bat; run: so many places lie between the bat and the beginning of the path; pace: places per frame;
        // bend: place at which the curve from the bat ends in the path (down: there it comes to the ground); joint: the same, counted from the bat; arc: length of the curve in steps; leave: speed at its beginning, 1 = the average of the curve; Lead: so many frames of the field view, and eight more, are seen by the scout

        /// <summary>A curve leads from the bat into the console's path, which begins some feet in front of the plate. The ball needs as much time for it as at the mean of the speeds it has at both ends.</summary>
        void Aim()
        {
            ended = own = home = false; men.Clear(); Learn(); if (path.Count < 2) return; from = fx.Ball; fromR = fx.BallR; fx.Led = true; shown = 0; Extend(); bend = Landing(); Vec last = from; for (int i = 1; i < arc.Length; i++) { Vec p = Curve(i / (arc.Length - 1.0)); arc[i] = arc[i - 1] + (p - last).Length; last = p; }
            double v1 = Math.Max(.2, Speed(bend)), v0 = Math.Max(v1 * .6, Math.Min(v1 * 1.8, Speed(0))); joint = Math.Max(1, arc[arc.Length - 1] * 2 / (v0 + v1)); leave = v0 * 2 / (v0 + v1); run = joint - bend; still = 0; while (still + 1 < index.Count && index[still + 1] == 0) still++; real = even = run - lit - still; rate = 1; pace = 1 - Loss; off = new Vec(); soon = 99;
        }
        /// <summary>Where the curve from the bat meets the console's path: a few places behind its beginning; for a ball that is hit down, where it comes to the ground. The console lets such a ball begin high and fall steeply; seen from behind and above it would hang in the air for some frames.</summary>
        int Landing()
        {
            int a = Math.Min(Join, path.Count - 2); down = false; for (int i = Join + 1; i < path.Count - 1 && i <= 24; i++) if (path[i].P.Y - path[i].Floor < path[i].R * .9 + .35 || path[i].P.Y < path[i - 1].P.Y && path[i + 1].P.Y > path[i].P.Y) { down = path[i].P.Y < from.Y + 1; return down ? i : a; } return a;
        }
        bool down;
        double Speed(int i) { int a = Math.Max(0, i - 1); return (path[i + 1].P - path[a].P).Length / (i + 1 - a); }
        Vec Curve(double y)
        {
            Vec e = path[bend].P, m0 = e - from, m1 = path[down ? bend : bend + 1].P - path[Math.Max(0, bend - 1)].P; if (down) m1.Y = m0.Y * m1.Length / Math.Max(1, m0.Length); m1 = m1.Unit * m0.Length; double y2 = y * y, y3 = y2 * y; return from * (2 * y3 - 3 * y2 + 1) + m0 * (y3 - 2 * y2 + y) + e * (3 * y2 - 2 * y3) + m1 * (y3 - y2);
        }
        /// <summary>Takes over what the scout has seen since the last time, until the ball is gone.</summary>
        void Learn()
        {
            if (ended || own || scout.Lit + index.Count >= scout.Seen.Count) return; if (path.Count > known) path.RemoveRange(known, path.Count - known); for (int i = scout.Lit + index.Count; i < scout.Seen.Count; i++) { known = path.Count; Scout.Glimpse g = scout.Seen[i]; if (!g.Ball || path.Count > 0 && (g.At.P - path[path.Count - 1].P).Length > 9) { ended = true; return; } if (path.Count == 0 || (g.At.P - path[path.Count - 1].P).Length > 1e-4f) path.Add(g.At); index.Add(path.Count - 1); } known = path.Count;
        }
        // real: place of the console's ball, counted from the bat; even, rate: the same without the console's hiccups (it needs two frames for one when there is much to do), and its places per frame; known: so many places of the path are certain, the others are guessed;
        // ended: the scout's ball is gone, somebody caught it there; own: the ball does not go the scout's way; off: what the shown ball is still beside its path; soon: frames until a man has the ball
        // still: so many frames the console's ball stands at the first place of its path; men: where every fielder was in the frame before, and his way per frame
        double real, even, rate = 1, soon = 99; int known, still; bool ended, own; Vec off; readonly Dictionary<int, Vec[]> men = new Dictionary<int, Vec[]>(); const double Loss = .2;

        /// <summary>Finds the console's ball on the path. Only the time differs from what the scout has seen, as long as nobody touches the ball: the console is slower or faster when the player sends his men other ways.</summary>
        void Track(bool field)
        {
            double was = real; int f = k - lit; if (f <= still) real = run + f - still;
            else if (field && fx.RealOn)
            {
                int last = Math.Max(0, (int)Math.Round(real - run)), at = -1; double near = .05; for (int i = Math.Max(0, last - 1); i < known && i < last + 6; i++) { double d = (path[i].P - fx.Real.P).Length; if (d < near) { near = d; at = i; } } real = run + (at < 0 ? Bend(last) : at);
            }
            if (field && f > still) rate += (Math.Max(0, Math.Min(1.5, real - was)) - rate) * .08; even += rate; even += (real - even) * .25; Extend();
        }
        /// <summary>The console's ball is not where the scout saw it: from its place there (last) it goes on as it does now. The shown ball does not jump, it comes over bit by bit (off).</summary>
        int Bend(int last)
        {
            Vec a = Place(shown).P; last = Math.Min(last, path.Count - 1); path.RemoveRange(last + 1, path.Count - last - 1); path.Add(fx.Real); known = path.Count; own = true; Extend(); off = off + (a - Place(shown).P); return known - 1;
        }
        /// <summary>Some places more, with the cartridge's gravity: the ball flies on although the scout saw somebody catch it.</summary>
        void Extend()
        {
            while (path.Count < known + 20 && path.Count > 1) { Spot s = path[path.Count - 1]; Vec v = s.P - path[path.Count - 2].P; if (v.Length > 9) v = new Vec(); v.Y -= (float)(4 / 256.0 * Sight.FeetUp); float low = (float)(s.Floor + s.R * .9); if (s.P.Y + v.Y < low) v.Y = low - s.P.Y; s.P = s.P + v; s.Shadow = s.Shadow + new Vec(v.X, 0, v.Z); s.H = s.P.Y - s.R * .9; path.Add(s); }
        }
        /// <summary>In how many frames will a man have the ball, if everybody goes on as he does now? The cartridge gives it to one who has it within seven pixels to his side and as far as eight behind his feet. The catcher stands beside every ball in its first moments.</summary>
        double Soon(bool field)
        {
            double t0 = 99; if (!field) return t0; foreach (Man q in moves.Now)
            {
                if (q.Kind != SpriteKind.Fielder || q.Obj < 0x400 || q.Obj > 0x7F0) continue; byte[] r = m.Ram; int o = q.Obj; Vec p = Sight.FromField((r[o + 4] | r[o + 5] << 8) + r[o + 7] / 256.0, (r[o + 2] | r[o + 3] << 8) + r[o + 6] / 256.0, 0); Vec[] w; if (!men.TryGetValue(o, out w)) { w = new Vec[] { p, new Vec() }; men[o] = w; }
                Vec d = p - w[0]; if (d.Length < 4) w[1] = w[1] + (d - w[1]) * .3; w[0] = p; if (r[o] == 6 && k <= lit + 10) continue;
                for (int t = 1; t < t0 && t <= 14; t++) { Spot b = Place(even + rate * t); if (b.H > 14) continue; Vec e = b.P - p - w[1] * t; if (Math.Abs(e.X) < 4.6 + .12 * t && Math.Abs(e.Z - 4) < 7 + .12 * t) t0 = t; }
            }
            return t0;
        }
        /// <summary>Place number u, with fractions.</summary>
        Spot Place(double u)
        {
            double x = Math.Max(0, Math.Min(path.Count - 1.0001, u - run)); int i = (int)x; double t = x - i; Spot a = path[i], b = path[Math.Min(path.Count - 1, i + 1)], s = a; s.P = Vec.Mix(a.P, b.P, t); s.Shadow = Vec.Mix(a.Shadow, b.Shadow, t); s.R += (b.R - a.R) * t; s.ShadowR += (b.ShadowR - a.ShadowR) * t; s.H += (b.H - a.H) * t;
            if (u >= joint) return s; int n = arc.Length - 1, j = 0; double g = u / joint, way = (leave + (1 - leave) * g) * g * arc[n]; g = Smooth(g); while (j < n - 1 && arc[j + 1] < way) j++; Spot e = path[bend];
            s.P = Curve((j + (way - arc[j]) / Math.Max(1e-6, arc[j + 1] - arc[j])) / n); s.R = fromR + (e.R - fromR) * g; s.P.Y = (float)Math.Max(s.P.Y, s.R * .9); s.ShadowR = fromR * 1.25 + (e.ShadowR - fromR * 1.25) * g; s.Shadow = new Vec(s.P.X, 0, s.P.Z); s.Shade = true; s.Floor = 0; s.H = s.P.Y - s.R * .9; return s;
        }

        /// <summary>The shown ball leaves the bat at once, the console's eight to twelve frames later. It loses this lead by flying a fifth slower than the console's, always, until it is nearly beside it; then it takes up its speed bit by bit. What the men do changes nothing in that, for the player at the pad sends them where he likes:
        /// only when one of them is about to have the ball within the next frames does it hurry a little more, and what is left then goes into the catch.</summary>
        void Ball(bool field)
        {
            if (!fx.Led) return; if (home) { Home(); return; } Learn(); Extend(); int f = k - lit; if (f > 3 && !field) { fx.Resume(!m.Ppu.NoDraw); return; }
            Track(field); soon = Soon(field); double lead = shown + rate - even, most = Loss, end = Math.Max(1, soon); if (ended && !own) end = Math.Min(end, Math.Max(1, run + known - 1 - even)); if (end < 60) most = Math.Max(most, Math.Min(.28, lead / end));
            double less = lead < 0 ? Math.Max(-.25, lead * .12) : lead < .7 ? lead * .12 : Math.Sqrt(.02 * (lead - .35)); if (soon < 15) less = Math.Max(less, lead / soon); double next = Math.Max(rate - Math.Min(less, most), Math.Min(.72, rate * .935)), turn = soon < 15 ? .05 : .03; next = Math.Max(pace - turn, Math.Min(pace + turn, next));
            shown += k > 1 ? (pace + next) / 2 : next; pace = next; off = off * .84; Spot s = Place(shown); s.P = s.P + off; s.Shadow = s.Shadow + new Vec(off.X, 0, off.Z);
            fx.Fly(s, !m.Ppu.NoDraw); if (field && fx.RealOn && own && f > 24 && Math.Abs(shown - even) < .5) { gap = s.P - fx.Real.P; home = gap.Length < 3 || f > 110; }
        }
        /// <summary>The lead is used up, and the scout knows nothing more: from here on the picture shows the console's own ball. The last small distance to it goes away bit by bit.</summary>
        void Home()
        {
            gap = gap * .8; if (!fx.RealOn || gap.Length < .03) { fx.Resume(!m.Ppu.NoDraw); return; } Spot s = fx.Real; s.P = s.P + gap; s.P.Y = (float)Math.Max(s.P.Y, s.Floor + s.R * .9); s.Shadow = s.Shadow + new Vec(gap.X, 0, gap.Z); s.H = s.P.Y - s.R * .9; fx.Fly(s, !m.Ppu.NoDraw);
        }
        bool home; Vec gap;

        /// <summary>A pick-off throw, a steal: the console first shows the ball in front of the man who has it. Here he has it in his hand.</summary>
        void Rest(bool field) { if (rests && fx.BallOn && k == lit) rest = fx.Real.P; if (rests && field && (!On || !fx.RealOn || (fx.Real.P - rest).Length > .5f)) rests = false; if (rests) fx.Hide(); }
        bool rests; Vec rest;

        // ------------------------------------------------------------------ the men

        void Match(List<Man> nine)
        {
            pairs.Clear(); List<Man> left = new List<Man>(scout.Men); foreach (Man q in moves.Now) { Pair p = new Pair(); p.A = q; pairs.Add(p); if (q.Worn != null) { p.Worn.Y = q.Worn.Y; p.Worn.N = q.Worn.N; p.Worn.Tick = tick - 1; } } foreach (Man q in nine) { Pair p = new Pair(); p.A = q; pairs.Add(p); }
            foreach (Pair p in pairs) { int t, type = p.A.Kind == SpriteKind.Pitcher ? 5 : p.A.Kind == SpriteKind.Catcher ? 6 : p.A.Kind == SpriteKind.Batter ? 1 : 0; if (type > 0) foreach (Man q in left) if (q.Kind != SpriteKind.Umpire && scout.Type.TryGetValue(q.Obj, out t) && t == type) { p.B = q; left.Remove(q); break; } }
            // the others: whoever stands nearest
            while (true)
            {
                Pair best = null; Man who = null; double near = 45; foreach (Pair p in pairs) if (p.B == null && (p.A.Kind == SpriteKind.Runner || p.A.Kind == SpriteKind.Fielder || p.A.Kind == SpriteKind.Umpire)) foreach (Man q in left) if (q.Kind == p.A.Kind) { double d = (q.At - p.A.At).Length; if (d < near) { near = d; best = p; who = q; } }
                if (best == null) break; best.B = who; left.Remove(who);
            }
            foreach (Man q in left) { Pair p = new Pair(); p.B = q; pairs.Add(p); }
        }
        /// <summary>Where a man will be in frame j of the flight, as far as the scout knows.</summary>
        Vec Ahead(Pair p, int j)
        {
            Vec a = p.A.At; if (Runs(p.A)) a = a + Pace(p.A) * j; return Vec.Mix(a, Later(p.B, j), Path(j));
        }
        static bool Runs(Man q) { return q.Kind == SpriteKind.Runner && q.Speed > 3; }
        static Vec Pace(Man q) { return Mat.Dir(Mat.Yaw(q.Yaw), new Vec(0, 0, q.Speed / 60)); }
        /// <summary>Where the scout saw this man in frame j of the flight; straight on, if the scout is not there yet.</summary>
        Vec Later(Man q, int j)
        {
            int want = Math.Max(j, lit + 2) - 1, last = Math.Min(want, scout.Seen.Count - 1); Vec now, before; if (!Find(last, q.Obj, out now)) return q.At; return want > last && last - 4 > scout.Lit && Find(last - 4, q.Obj, out before) ? now + (now - before) * ((want - last) / 4.0) : now;
        }
        /// <summary>A stealing runner is already on his way, and the console lets him wait while its picture is dark: he runs on evenly to the place that he will have at the end of the flight.</summary>
        Vec Glide(Pair p, bool field)
        {
            Man a = p.A, b = p.B; if (k <= 1 || !p.Runs) { p.Runs = true; p.Spot = a.At; p.Go = Pace(a); return p.Spot; } int n = end - k; if (n < 1) return b.At; Vec to = Later(b, end - 1), then = (to - Later(b, end - 5)) * .25; if (field && k >= lit + 2) { Vec d = b.At - Later(b, k); p.Off = p.Off + (d - p.Off) * .3; } to = to + p.Off;
            Vec sag = ((to - p.Spot) * (1.0 / n) - (p.Go + then) * .5) * 6, next = p.Go + (then - p.Go + sag) * (1.0 / n) - sag * (1.0 / (n * n)); p.Spot = p.Spot + (p.Go + next) * .5; p.Go = next; return Vec.Mix(p.Spot, b.At, Smooth((k - end + 7) / 6.0));
        }
        bool Find(int seen, int obj, out Vec at) { at = new Vec(); if (scout.Seen[seen].Nine != null) foreach (Scout.Post q in scout.Seen[seen].Nine) if (q.Obj == obj) { at = q.At; return true; } return false; }
        double Path(double j) { return Smooth((j - 1.0) / (end - 3)); }
        double Bent(Pair p, int j) { return j < p.Peak ? Smooth(j / (double)p.Peak) : Smooth((end - j) / (double)(end - p.Peak)); }
        /// <summary>A runner and a fielder on straight ways would walk through each other now and then (a man with a lead and the first baseman who goes to the bag): the fielder goes around him, behind his back.</summary>
        void Part()
        {
            foreach (Pair r in pairs) if (r.A != null && r.B != null && r.A.Kind == SpriteKind.Runner) foreach (Pair f in pairs)
                    {   // the gaps are measured in figure sizes: everybody grows on the way
                        if (f.A == null || f.B == null || f.B.Kind != SpriteKind.Fielder || f.Peak > 0 || (f.A.At - r.A.At).Length > 40) continue; int at = 0; double least = 99; for (int j = 1; j < end; j++) { double d = (Ahead(f, j) - Ahead(r, j)).Length / (1 + .5 * Path(j)); if (d < least) { least = d; at = j; } } if (least > 3) continue;
                        Vec run = r.B.At - r.A.At, go = (Ahead(f, end - 1) - Ahead(r, end - 1)) - (Ahead(f, 1) - Ahead(r, 1)), gap = Ahead(f, at) - Ahead(r, at), side = new Vec(go.Z, 0, -go.X).Unit; if (go.Length < .5f) continue; double to = gap.Length > 1.2 ? Vec.Dot(side, gap) : -Vec.Dot(side, run); if (to < 0) side = -side;
                        f.Peak = Math.Max(6, Math.Min(end - 7, at)); for (double much = .5; much <= 6; much += .5) { f.Bow = side * much; bool free = true; for (int j = 3; j < end - 2 && free; j++) free = (Ahead(f, j) + f.Bow * Bent(f, j) - Ahead(r, j)).Length > 3.4 * (1 + .5 * Path(j)) || j < 6 && (Ahead(f, j) - Ahead(r, j)).Length < 4; if (free) break; }
                    }
        }
        static bool Same(Man a, Man b) { return a != null && a.Kind == b.Kind && a.Obj == b.Obj && a.Sub == b.Sub; }

        void People(bool field)
        {
            if (!field) { if (k > 0) foreach (Man q in moves.Now) foreach (Pair p in pairs) if (Same(p.A, q)) p.A = q; }
            else if (k >= lit + 2) foreach (Man q in moves.Now) { Pair w = null; foreach (Pair p in pairs) if (Same(p.B, q)) w = p; if (w == null) { w = new Pair(); w.From = k; pairs.Add(w); } w.B = q; }
            Men.Clear(); Windows[0].Clear(); Windows[1].Clear(); double g = Path(k); foreach (Pair p in pairs)
            {
                Man a = p.A, b = p.B, n = new Man(), o = b ?? a; if (a != null && a.Pane != BatCam.Pane.Centre && Old > 0) Windows[a.Pane == BatCam.Pane.Left ? 0 : 1].Add(a);
                n.Kind = o.Kind; n.Who = a != null && a.Who > 0 ? a.Who : o.Who; n.Obj = o.Obj; n.Sub = o.Sub; n.Team = o.Team; n.Worn = p.Worn; n.Tick = tick; bool late = b != null && (a == null || g > .5); Man f = late ? b : a; n.Helmet = f.Helmet; n.Glove = f.Glove; n.GloveRight = f.GloveRight; n.Gear = f.Gear; n.Mask = f.Mask; n.Stars = f.Stars; n.Speed = f.Speed; if (b != null && (a == null || k >= lit)) f = b; else f = a; n.Ball = f.Ball; n.BallInGlove = f.BallInGlove;
                if (a == null) { n.At = b.At; n.Yaw = b.Yaw; n.Pose = b.Pose; n.Scale = 1 + (b.Scale - 1) * g; }       // an umpire whom the hitting view does not have: he has been there all the time
                else if (b == null) { n.At = a.At; n.Yaw = a.Yaw; n.Pose = a.Pose; n.Scale = a.Scale * (1 - Smooth((g - .3) / .5)); if (n.Scale < .02) continue; }
                else { double turn = b.Yaw - a.Yaw; turn += 360 * Math.Round((p.Turn - turn) / 360); p.Turn = turn; n.At = Vec.Mix(a.At, b.At, g); n.Yaw = a.Yaw + turn * g; n.Scale = a.Scale + (b.Scale - a.Scale) * g; n.Pose = Pose.Mix(a.Pose, b.Pose, g); }
                if (a != null && b != null && g > 0 && a.Kind == SpriteKind.Batter && b.Pose.Bat.Length < .01f) Arms(a.Pose, b.Pose, n.Pose, Smooth((k - Drop) / (end - 3.0 - Drop)));
                if (a != null && b != null && g > 0 && g < 1 && a.Pose.Bat.Length > .01f && b.Pose.Bat.Length > .01f) n.Pose.Bat = (n.Pose.Bat + new Vec(0, 0, Math.Sin(g * Math.PI))).Unit;       // from one shoulder to the other in front of his face
                if (a != null && b != null && (p.Runs || k <= 1 && Runs(a))) n.At = Glide(p, field); if (p.Peak > 0) n.At = n.At + p.Bow * Bent(p, k);
                if (rests && b != null && (b.At - rest).Length < 9 && b.Kind == SpriteKind.Fielder) n.Ball = true;
                if (a != null && b != null && a.Kind == SpriteKind.Batter && (b.Pose.Bat.Length < .01f || bat != null)) { if (k == Drop && n.Pose.Bat.Length > .01f) { bat = n; batAge = 0; n = Copy(n); } if (k >= Drop) { if (n.Pose == a.Pose) n.Pose = n.Pose.Clone(); n.Pose.Bat = new Vec(); } }
                if (b != null && b.Worn != null) { b.Worn.Y = p.Worn.Y; b.Worn.N = p.Worn.N; b.Worn.Tick = b.Tick; } Men.Add(n);
            }
        }
        /// <summary>The batter begins to run: both hands stay on the bat until he lets go of it, then each of them goes around him on its own side. The straight way would lead through his belly.</summary>
        static void Arms(Pose a, Pose b, Pose p, double t)
        {
            p.HandL = Around(a.HandL - a.Hip, b.HandL - b.Hip, t, -1) + p.Hip; p.HandR = Around(a.HandR - a.Hip, b.HandR - b.Hip, t, 1) + p.Hip; p.ElbowL = Vec.Mix(a.ElbowL, b.ElbowL, t); p.ElbowR = Vec.Mix(a.ElbowR, b.ElbowR, t);
        }
        static Vec Around(Vec a, Vec b, double t, int side)
        {
            double u = Math.Atan2(side * a.X, a.Z), v = Math.Atan2(side * b.X, b.Z), ra = Math.Sqrt(a.X * a.X + a.Z * a.Z), rb = Math.Sqrt(b.X * b.X + b.Z * b.Z), r = ra + (rb - ra) * t; if (v < -Math.PI / 2) v += Math.PI * 2; u += (v - u) * t; return new Vec(side * Math.Sin(u) * r, a.Y + (b.Y - a.Y) * t, Math.Cos(u) * r);
        }
        static Man Copy(Man o) { Man n = new Man(); n.Who = o.Who; n.Kind = o.Kind; n.Obj = o.Obj; n.Sub = o.Sub; n.Pose = o.Pose.Clone(); n.At = o.At; n.Yaw = o.Yaw; n.Scale = o.Scale; n.Team = o.Team; n.Helmet = o.Helmet; n.Worn = o.Worn; n.Tick = o.Tick; return n; }

        // ------------------------------------------------------------------ the bat

        /// <summary>Turns the y axis into this direction; x stays level.</summary>
        static float[] Rod(Vec way) { Vec x = new Vec(way.Z, 0, -way.X); x = x.Length < .01f ? new Vec(1, 0, 0) : x.Unit; return Mat.Frame(x, way, Vec.Cross(x, way), new Vec()); }
        const int Drop = 9; Man bat; int batAge;       // the batter lets go of the bat in frame Drop, when he has none in the field view; bat: how he held it then
        /// <summary>The bat falls beside the plate, lies there for a moment and is gone.</summary>
        public void Bat(Shot s, Body body)
        {
            if (bat == null) return; Shot t = new Shot(); body.Add(t, bat, 0, 0, 0); Actor o = t.Actors[t.Actors.Count - 1]; float[] w = Mat.One(); Array.Copy(o.Bones, 15 * 12, w, 0, 12); double sec = batAge / 60.0; Vec c = Mat.Point(w, new Vec(0, 1.75, 0)), dir = Mat.Dir(w, new Vec(0, 1, 0)).Unit;
            // it flies on the way the swing has turned: sideways away from him and back, the barrel around behind him, and lands with the barrel first. A left-hander runs after it and must throw it farther
            const double fall = 44, up = 1.5; bool left = c.X > bat.At.X; double side = left ? 1 : -1, big = 1 + (Sight.FieldMan / bat.Scale - 1) * Path(Math.Min(k, end)), half = 1.75 * bat.Scale * big, high = Math.Max(.1, c.Y - .2), land = (up + Math.Sqrt(up * up + 2 * fall * high)) / fall, small = 1 - Smooth((batAge - 80) / 14.0); if (small < .02) return;
            double q = Math.Min(1, sec / land), after = Math.Max(0, sec - land), roll = Math.Min(sec, land) + .11 * (1 - Math.Exp(-after / .11)), e0 = Math.Asin(Math.Max(-1, Math.Min(1, dir.Y))), tilt = (e0 + (-.3 - e0) * Math.Pow(q, 1.3)) * (after > 0 ? Math.Max(0, 1 - after / .07) : 1) + (after > .07 ? .1 * Math.Max(0, Math.Sin(Math.Min(1, (after - .07) / .13) * Math.PI)) : 0), turn = Math.Atan2(dir.X, dir.Z) + side * (left ? 5.5 : 3.6) * roll;
            Vec way = new Vec(Math.Sin(turn) * Math.Cos(tilt), Math.Sin(tilt), Math.Cos(turn) * Math.Cos(tilt)), to = new Vec(c.X + (left ? 14 * roll : -8 * roll), Math.Max(.16 * big + half * Math.Abs(Math.Sin(tilt)), after > 0 ? 0 : c.Y + up * sec - fall / 2 * sec * sec), c.Z - (left ? 13 : 5) * roll);
            float[] r = Mat.Mul(Mat.Move(to), Mat.Mul(Rod(way), Mat.Mul(Mat.Scale(small * big, small * big, small * big), Mat.Mul(Mat.Inverse(Rod(dir)), Mat.Move(-c))))); w = Mat.Mul(r, w); Actor n = new Actor(); n.Parts = new Skin[] { o.Parts[o.Parts.Length - 1] }; n.Bones = (float[])o.Bones.Clone(); for (int i = 0; i < n.Bones.Length; i += 12) Array.Copy(w, 0, n.Bones, i, 12); Array.Copy(o.Look, n.Look, o.Look.Length); s.Actors.Add(n);
        }
    }
}

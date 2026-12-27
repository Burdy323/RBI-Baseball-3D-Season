using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// Turns the cartridge's figures into people. The picture a figure shows (by its tiles), its object's state and the way it really moves decide what a man is doing; Poses says how that looks.
    /// The cartridge changes pictures every few frames, here every console frame has its own pose. Release, contact, catch and throw stay on the cartridge's frame. No clock and no chance: the same frames give the same people.
    /// </summary>
    sealed class Moves
    {
        enum Do { Stand, Ready, Run, Stretch, Hold, Under, High, Scoop, Squat, Leap, Dive, Stunned, Throw, Sad, Glee, Head, Feet, Lead, Admire, Judge, Hail, Fair, Safe, Crouch, Punch, Wave, Set, Pitch, Catch, Stance, Swing, Back, Wait, Hurt }

        /// <summary>What is remembered about one man from frame to frame.</summary>
        sealed class Act
        {
            public int Id, Seen, Code, State = -1, InState, Type; public bool Flip, New = true, Lefty; public Do Now; public int T; public double Clip;      // T: frames since he began this; Clip: place in a motion
            public Sidestep Step;           // the pitcher's feet when he shifts along his plate
            public Vec At, Raw, Vel; public double Yaw, YawTo, Turning, Lock, Phase, Pace, HeadY, HeadP, Shift, Aim, Grab, Gap, Fast, Spin, Loose; public double PlateX, PlateY; public Vec See; public double Watch; public Pose Shown, From; public int Blend, Long; public Man Man; public Vec Reach; public Worn Worn; public int Who, Turn;
            public double Tap, Rock, Lead, Aside, Slip; public int Kept;      // Tap: how much of the knock into the glove is shown; Rock: of the swaying of a runner with a lead; Lead: feet he has walked from his bag; Aside, Slip: how far he runs beside his way to the bench, and how fast that changes; Kept: his own number when the cartridge has forgotten him
        }

        readonly Machine m; readonly SpriteTap tap; public readonly List<Man> Now = new List<Man>(); readonly Dictionary<int, Act> acts = new Dictionary<int, Act>(); readonly List<int> gone = new List<int>();
        int tick, view, holder, dark; bool lefty, sidearm, ballOut, contact, inMitt; double pitch = -99; Vec ball, next, look; int ballState; bool stretch, back;      // lefty: the pitcher throws left-handed; holder: object that has the ball; pitch: place in the motion of class Pitching
        /// <summary>True while the console shows a black picture after the bat met the ball and Now goes on moving: the follow-through may be shown until the field appears.</summary>
        public bool Coasting;
        public Moves(Machine machine, SpriteTap t) { m = machine; tap = t; }
        /// <summary>True while the console shows a black picture instead of the field and somebody is still on his way to the bench: Now goes on, only he moves.</summary>
        public bool Homing; int kept = 0x10000;
        /// <summary>For the Flight. GoOn: everybody goes on moving although the console shows nothing. Like: knows the same pitcher as the other one.</summary>
        public bool GoOn; public void Like(Moves o) { lefty = o.lefty; sidearm = o.sidearm; Roll = o.Roll; } public Roll Roll;      // Roll: knows who everybody is

        /// <summary>After every console frame.</summary>
        public void Step()
        {
            Now.Clear(); Homing = false; if (view == 2 && (!tap.Visible || tap.View == 0)) { if (Depart() || !tap.Visible) return; } else if (!tap.Visible) { Coast(); return; } dark = 0; Coasting = GoOn = false; tick++; if (tap.View != view) { view = tap.View; acts.Clear(); holder = 0; pitch = -99; inMitt = false; look = new Vec(0, 4, view == 1 ? 60 : 45); } Ball();
            foreach (Figure f in tap.Shown)
            {
                if (f.Fixed || f.Obj < 0 || f.Pieces.Length == 0 || f.Kind == SpriteKind.Ball || f.Kind == SpriteKind.BallShadow || f.Kind == SpriteKind.Impact || f.Kind == SpriteKind.Other) continue;
                int id = f.Obj * 8 + (f.Kind == SpriteKind.Umpire ? f.Sub : 0); Act a; if (acts.TryGetValue(id, out a) && Leaves(a) && !Same(a, f)) Forget(a, id); if (!acts.TryGetValue(id, out a) || a.Man.Kind != f.Kind) { a = new Act(); a.Id = id; acts[id] = a; } if (a.Seen == tick) continue; a.Seen = tick; if (f.Field) Field(f, a); else Batting(f, a); Now.Add(a.Man);
            }
            // The cartridge leaves a man out for a frame now and then: he stays where he was.
            gone.Clear(); foreach (KeyValuePair<int, Act> k in acts) if (k.Value.Seen < tick) { if (Onward(k.Value) || Homeward(k.Value)) Now.Add(k.Value.Man); else if (tick - k.Value.Seen > 2 || Leaves(k.Value)) gone.Add(k.Key); else if (k.Value.Man != null) Now.Add(k.Value.Man); } foreach (int k in gone) acts.Remove(k); if (view == 2) Dodge();
        }

        /// <summary>The console goes black for a few frames when the bat has met the ball, before it shows the field. The men finish what they were doing.</summary>
        void Coast()
        {
            if (view != 1 || ++dark > 30) return; bool hit = GoOn; foreach (Act a in acts.Values) if (a.Now == Do.Swing && a.Clip < 40) hit = true; if (!hit) return; Coasting = true; tick++; ballOut = contact = false; inMitt = false;
            foreach (Act a in acts.Values) { if (a.Man == null) continue; a.Seen = tick; a.T++; if (a.Blend < a.Long) a.Blend++; if (a.Now == Do.Swing) { if (a.InState < 5 || a.Clip > 9) a.Clip += a.Clip < 14 ? 1.1 : 1; /* a bunt: he holds the bat where it is */ } else if (a.Now == Do.Pitch) a.Clip = pitch += .5; else if (a.Now == Do.Run) { a.At = a.At + a.Vel; a.Phase += a.Vel.Length / Cycle(a.Pace, a.Fast); a.Man.At = a.At; } Man o = a.Man, n = new Man(); n.Who = o.Who; n.Kind = o.Kind; n.Obj = o.Obj; n.Sub = o.Sub; n.At = o.At; n.Yaw = o.Yaw; n.Scale = o.Scale; n.Pane = o.Pane; n.Team = o.Team; n.Helmet = o.Helmet; n.Glove = o.Glove; n.GloveRight = o.GloveRight; n.Gear = o.Gear; n.Mask = o.Mask; n.Worn = o.Worn; n.Speed = o.Speed; n.Tick = tick; a.Man = n; Finish(a, n, a.See, a.Watch); Now.Add(n); }
        }

        // ------------------------------------------------------------------ the ball

        void Ball()
        {
            Vec was = ball; bool wasOut = ballOut; ballOut = contact = false; next = ball; foreach (Figure f in tap.Shown)
            {
                if (f.Kind != SpriteKind.Ball || f.Fixed) continue; ballOut = true; ballState = f.State; holder = 0; if (f.Field) ball = Sight.FromField(f.X, f.Y, Math.Max(0, f.H));
                else { BatCam.Spot s = new BatCam.Spot(); BatCam.Ball(f.X, f.Y, f.H, 6, ref s); ball = new Vec(s.X, s.Height, s.Z); contact = f.State == 4; if (ball.Z < 3) inMitt = true; if (contact && ball.Z > 1) inMitt = false; if (ball.Z > 30) inMitt = false; }
                look = ball; next = wasOut && (ball - was).Length < 8 ? ball + (ball - was) : ball; break;
            }
            if (view == 2 && !ballOut) foreach (Figure f in tap.Shown) if (f.Kind == SpriteKind.Fielder && HasBall(f)) { holder = f.Obj; Vec h = Sight.FromField(f.X, f.Y, 0); look = Vec.Mix(look, new Vec(h.X, 6, h.Z), .3); }
            if (view == 1 && !ballOut) look = Vec.Mix(look, new Vec(0, 5, 62), .1);
        }
        /// <summary>The cartridge draws the white ball into the picture of the man who caught it.</summary>
        static bool HasBall(Figure f) { foreach (Piece p in f.Pieces) if (p.Chr == 0x3880) return true; return false; }
        static int Code(Figure f, out bool flip, out int last)
        {
            int c = int.MaxValue; flip = false; last = 0; foreach (Piece p in f.Pieces) { if (p.Chr == 0x3880 || p.Chr == 0x6150) continue; if (p.Chr < c) { c = p.Chr; flip = p.FlipX; } if (p.Chr > last) last = p.Chr; } return c;
        }

        // ------------------------------------------------------------------ field view

        void Field(Figure f, Act a)
        {
            bool flip; int last, code = Code(f, out flip, out last), dir = m.Ram[f.Obj + 8]; Vec at = Sight.FromField(f.X, f.Y, 0); bool runner = f.Kind == SpriteKind.Runner, umpire = f.Kind == SpriteKind.Umpire; Place(a, f, at, 13, .55); if (a.New && runner && (f.State & 3) == 2 && !AtBag(at)) { double w = RunnerWay(code, flip) * Math.PI / 180; a.Vel = new Vec(Math.Sin(w), 0, Math.Cos(w)) * .37; a.Pace = .8; a.Fast = .25; } double go = a.Vel.Length, way = go > .03 ? Way(a.Vel) : runner ? RunnerWay(code, flip) : 180 - dir * 2.8125;
            Do d; double yaw = 180; switch (code)
            {
                case 0x33C0: case 0x3680: case 0x36C0: case 0x3700: case 0x3740: case 0x3780: d = go > .03 || a.Pace > .1 || a.T < 5 && a.Now == Do.Run ? Do.Run : Do.Ready; yaw = d == Do.Run ? way : ToBall(at, 180, 70); break;
                case 0x3800: d = Do.Ready; yaw = ToBall(at, 180, 55); break;
                case 0x37C0: d = f.State == 15 && Far(at) ? Do.Stand : Do.Ready; yaw = ToBall(at, 0, 65); break;
                case 0x34C0: d = Do.Stretch; yaw = (ball - at).Length < 6 ? a.Yaw : ToBall(at, f.X > 384 ? -95 : 95, 32); break;
                case 0x39C0: d = Do.Under; yaw = ToBall(at, 180, 60); break;
                case 0x3400: d = Do.Hold; yaw = Near(a.Yaw, 180, 65); break;
                case 0x3D80: d = f.State == 7 ? Do.Throw : Do.Hold; yaw = d == Do.Throw ? 180 - dir * 2.8125 : Near(a.Yaw, 0, 75); break;
                case 0x3AC0: d = Do.High; yaw = Near(a.Yaw, 180, 60); break;
                case 0x3440: d = Do.Scoop; yaw = Near(a.Yaw, 180, 65); break;
                case 0x3500: d = Do.Leap; yaw = Side(dir) >= 0 ? 165 : 20; break;
                case 0x3D40: d = Do.Dive; yaw = Side(dir) >= 0 ? Near(180 - dir * 2.8125, 90, 35) : Near(180 - dir * 2.8125, -90, 35); break;
                case 0x3840: d = Do.Stunned; yaw = Near(a.Yaw, 180, 50); break;
                case 0x3900: case 0x3940: case 0x3DC0: case 0x3480: case 0x3540: d = Do.Throw; yaw = 180 - dir * 2.8125; break;
                case 0x3600: case 0x3640: case 0x3580: case 0x35C0: d = go > .03 || a.Now == Do.Run && a.T < 4 ? Do.Run : AtBag(at) ? Do.Stand : Do.Lead; yaw = d == Do.Run ? way : at.Z < 20 ? RunnerWay(code, flip) : Way(Mound - at); break;
                case 0x3BC0: case 0x3B80: d = Do.Head; yaw = Slide(code, flip); break;
                case 0x3B00: case 0x3B40: d = Do.Feet; yaw = Slide(code, flip); break;
                case 0x3F80: case 0x3FC0: d = Do.Sad; yaw = flip ? Bench : -Bench; break;
                case 0x3F00: case 0x3F40: d = Do.Glee; yaw = flip ? Bench : -Bench; break;
                case 0x3980: d = Do.Admire; yaw = flip ? 150 : -150; break;
                case 0x3C00: case 0x3280: d = Do.Judge; yaw = ToBall(at, code == 0x3280 ? 0 : 180, 40); break;
                case 0x3D00: d = Do.Fair; break;
                case 0x32C0: case 0x3290: d = Do.Hail; yaw = code == 0x3290 ? 0 : 180; break;
                case 0x3340: case 0x3380: d = Do.Wave; break;
                case 0x3300: d = last >= 0x3C90 ? Do.Safe : Do.Crouch; yaw = 0; break;
                case 0x3310: d = Do.Punch; yaw = 0; break;
                case 0x3C80: d = Do.Safe; break;
                case 0x3CC0: d = Do.Punch; break;
                case 0x3C40: d = Do.Crouch; break;
                default: d = umpire ? Do.Judge : go > .05 ? Do.Run : runner ? Do.Stand : Do.Ready; yaw = go > .05 ? way : umpire && f.Sub == 3 ? 0 : 180; break;
            }
            a.Lefty = f.Type == 5 && lefty; if (d == Do.Fair) a.Lefty = flip; if (umpire && f.Sub == 3 && d != Do.Fair && d != Do.Wave) a.Lefty = true;
            // A throw goes where the cartridge aims it; the ball leaves the hand when the second picture comes.
            if (d == Do.Throw)
            {
                bool off = code == 0x3480 || code == 0x3540 || code == 0x3D80; if (a.Now != Do.Throw || !off && a.Clip >= 7) { a.Lock = yaw; a.Clip = off ? 6 : -1; } a.Clip = off ? Math.Max(7, a.Clip + 1) : Math.Min(6, a.Clip + 1); yaw = a.Lock;
            }
            else if (d == Do.Dive || d == Do.Leap) { if (a.Now != d) a.Lock = yaw; yaw = a.Lock; }
            else if (d == Do.Head || d == Do.Feet) { if (a.Now != d) a.Lock = go > .08 && Math.Abs(Turn(way - yaw)) < 60 ? way : yaw; yaw = a.Lock; }
            Begin(a, d, d == Do.Run ? 5 : d == Do.Throw && (a.Now == Do.Dive || a.Now == Do.Stunned || a.Now == Do.Leap) ? 7 : d == Do.Throw ? 6 : d == Do.High || d == Do.Leap || d == Do.Scoop ? 3 : d == Do.Hold || d == Do.Dive || d == Do.Stunned ? 4 : d == Do.Head || d == Do.Feet ? 6 : d == Do.Safe || d == Do.Punch || d == Do.Crouch ? 7 : 10);
            double rate = d == Do.Throw || d == Do.Dive || d == Do.Leap || d == Do.Head || d == Do.Feet ? .45 : d == Do.Run || d == Do.Sad || d == Do.Glee ? .24 : .16; Face(a, yaw, rate);
            bool slide = d == Do.Head || d == Do.Feet; double shift = d == Do.Head ? -1.9 : d == Do.Feet ? -1.6 : 0; a.Shift = a.New ? shift : a.Shift + (shift - a.Shift) * (slide ? .16 : .3);
            Man n = Make(f, a, runner ? 0 : umpire ? 2 : 1); n.Scale = Sight.FieldMan; n.At = a.At + Mat.Dir(Mat.Yaw(a.Yaw), new Vec(0, 0, a.Shift * n.Scale)); n.Helmet = runner; n.Glove = !runner && !umpire; n.GloveRight = n.Glove && a.Lefty; n.Gear = n.Mask = umpire && f.Sub == 3; if (f.Type == 6 && !umpire) n.Gear = true; n.Stars = d == Do.Stunned; n.Speed = go * 60;
            // On the way to the bench the cartridge has two pairs of pictures: 3F80 and 3FC0 for a man who is out (he cries), 3F00 and 3F40 for one who has scored (both arms up).
            if (d == Do.Sad) Cry(a, n, code == 0x3F80);
            if (n.Glove && !ballOut && (HasBall(f) || holder == f.Obj)) { if (d == Do.Throw && a.Clip < 7.5) n.Ball = true; else if (d != Do.Throw) { n.Ball = n.BallInGlove = true; } }
            Vec to = look - n.At; Finish(a, n, new Vec(to.X, look.Y - 5 * n.Scale, to.Z), d == Do.Ready || d == Do.Judge || d == Do.Stand || d == Do.Lead || d == Do.Stretch ? 1 : d == Do.Under ? .8 : d == Do.Run ? .55 : 0);
        }
        bool Far(Vec at) { return (ball - at).Length > 60; }
        static int Side(int dir) { double s = Math.Sin(dir * Math.PI / 64); return s >= 0 ? 1 : -1; }
        /// <summary>Which way a runner looks in his picture when he does not move: tiles with the face to the camera run towards it, the mirrored ones to the right.</summary>
        static double RunnerWay(int code, bool flip) { bool front = code == 0x3580 || code == 0x35C0; return front ? (flip ? 135 : -135) : flip ? 45 : -45; }
        static double Slide(int code, bool flip) { bool down = code == 0x3BC0 || code == 0x3B40; return down ? (flip ? 135 : -135) : flip ? 45 : -45; }
        double ToBall(Vec at, double middle, double limit) { Vec d = look - at; d.Y = 0; return d.Length < 2 ? middle : Near(Way(d), middle, limit); }

        // ------------------------------------------------------------------ batting view

        static readonly int[] PitchAt = { 0, 11, 12, 23, 24, 43, 44, 59, 60, 69, 70, 85, 86, 9999 }, SwingAt = { 0, 1, 3, 4, 6, 7, 9, 10, 12, 13, 14, 9999 };      // first frame of states 6, 7, 8 ...
        static double Ease(double x, double a, double b) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }

        void Batting(Figure f, Act a)
        {
            bool flip; int last, code = Code(f, out flip, out last); double x, z; if (a.State != f.State) { a.State = f.State; a.InState = 0; } else a.InState++; int st = f.State;
            if (f.Kind == SpriteKind.Pitcher)
            {
                // He stands at his plate as far as the cartridge knows; the way he strides and comes back is part of the movement (Pitching), so that a foot on the ground stays where it is.
                bool waits = (code & 0xFFF) == 0x780; lefty = a.Lefty = flip; sidearm = (code & 0xF000) == 0x2000 || (m.Ram[0x607 + ((m.Ram[0x115] ^ 0x10) & 0x10)] & 2) != 0; bool wind = st >= 6 && st <= 0x12 && !(st == 9 && waits), after = st == 3 && !waits; if (wind) pitch = Math.Min(PitchAt[st - 6] + a.InState, PitchAt[st - 5] - .5); else if (after) pitch = pitch < 0 ? Pitching.End : Math.Min(Pitching.End, pitch + 1); else pitch = -99;
                BatCam.Ground(f.SX, f.SY, out x, out z); Place(a, f, new Vec(x, 0, z), 9, .5); int play = m.Ram[0x22]; back = pitch > 60 && !waits && !a.New && (back || pitch > Pitching.End + 1 && play >= 0x0B && play <= 0x0E); Do does = (wind || after) && !back ? Do.Pitch : Do.Set;       // back: the ball is in the catcher's glove, he walks back before the cartridge waits for the next pitch
                // 0607, 0617: the pitchers of both clubs, the one of the club that does not bat (0115: 00 or 10) stands here; bit 1: he throws from the side
                bool begins = a.New || a.Now != does; if (does == Do.Pitch) { if (begins) stretch = pitch > 22; Begin(a, does, a.Clip >= Pitching.Back ? 1 : 14); a.Clip = pitch; } else { Begin(a, does, a.Clip >= Pitching.End ? 1 : 12); a.Clip = a.New ? 99 : begins ? 0 : a.Clip + 1; } Face(a, 180, 1); if (a.New || a.Step == null) a.Step = new Sidestep(x); a.Step.Go(x, does == Do.Pitch, does == Do.Set ? a.Clip : 99); a.At.X = (float)a.Step.X;
                Man n = Make(f, a, 1); n.Glove = true; n.GloveRight = a.Lefty; n.Ball = !ballOut && pitch > 26 && pitch < 71; Finish(a, n, new Vec(0, -1.5, -60), a.Now == Do.Set ? .6 : 0); return;
            }
            if (f.Kind == SpriteKind.Batter)
            {
                // The cartridge's foot line is the edge of the shoe that is nearer to the camera; his middle is 1.4 feet behind it.
                a.Lefty = flip; double side = flip ? 1 : -1; BatCam.Ground(f.SX + side * Stands, f.SY, out x, out z); x *= (z + 1.4 + BatCam.Back) / (z + BatCam.Back); Place(a, f, new Vec(x, 0, z + 1.4), 6, .4); a.PlateX = f.SX; a.PlateY = f.SY; Do d;
                if (st >= 6 && st <= 0x10) { d = Do.Swing; a.Clip = Math.Min(SwingAt[st - 6] + a.InState, SwingAt[st - 5] - (st == 0x10 ? 0 : .01)); if (a.InState > 2 && st < 0x10) a.Clip += Math.Min(.5, (a.InState - 2) * .05); }
                // The cartridge shows the pictures of the swing backwards when it is over (state 11). In three dimensions that would be a second swing without the button: he takes the bat back upright in front of him instead, or straight up if he has only begun to swing.
                else if (st == 0x12) d = Do.Hurt; else d = a.Now == Do.Swing && a.Clip > 7 || a.Now == Do.Back && a.T < Poses.BackLong ? Do.Back : code == 0x6870 && st != 0x11 ? Do.Wait : Do.Stance;
                Begin(a, d, d == Do.Swing ? 3 : d == Do.Hurt ? 3 : d == Do.Back ? 7 : a.Now == Do.Swing ? 18 : 8); Face(a, -side * 90, 1); if (d == Do.Swing) { bool comes = ballOut && ball.Z < 45; if (a.Clip < 1 || a.Aim <= 0) a.Aim = comes ? Math.Max(.4, ball.Y) : 2.2; else if (comes && !contact) a.Aim += (Math.Max(.4, ball.Y) - a.Aim) * .3; } Man n = Make(f, a, 0); n.Helmet = true; Vec to2 = look - a.At; Finish(a, n, new Vec(to2.X, look.Y - 5, to2.Z), d == Do.Stance || d == Do.Wait ? 1 : d == Do.Back || d == Do.Swing && a.Clip < 9 ? .5 : 0); return;
            }
            if (f.Kind == SpriteKind.Catcher)
            {
                Place(a, f, new Vec(BatCam.CatcherX(f.SX), 0, BatCam.CatcherZ), 6, .4); Begin(a, Do.Catch, 8); Face(a, 0, 1); Man n = Make(f, a, 1); n.Glove = n.Gear = n.Mask = true; n.Scale = Squat; if (ballOut && pitch < 60) inMitt = false; n.Ball = n.BallInGlove = inMitt && !ballOut && !contact && pitch > 70; Vec to = look - a.At; Finish(a, n, new Vec(to.X, look.Y - 3.5, to.Z), .8); return;
            }
            // runners: two in the windows on the bases, one behind the pitcher
            BatCam.Pane p = f.Type == 2 ? BatCam.Pane.Right : f.Type == 4 ? BatCam.Pane.Left : BatCam.Pane.Centre; a.Type = f.Type - 1; Vec line = Line(a.Type);
            // Between two pitches the cartridge puts a runner some feet back towards his bag, from one frame to the next, and lets him take his lead again. Here he walks back until the two meet.
            bool steal = st == 5; double off = Off(f, p, line); a.Lead = a.New || steal || Math.Abs(off - a.Lead) > 12 ? off : a.Lead + Math.Max(-.16, Math.Min(.16, off - a.Lead)); Place(a, f, OnLine(a.Type, a.Lead), 9, .3); Begin(a, steal ? Do.Run : Do.Lead, steal ? 7 : 12); Face(a, steal ? Way(a.Vel.Length > .04 ? a.Vel : line) : Watching(a.At, a.Type), .2);
            Man r = Make(f, a, 0); r.Pane = p; r.Helmet = true; r.Speed = a.Vel.Length * 60; Vec see = !ballOut && (tick + a.Type * 97) % 330 < 26 ? line * 60 : look + new Vec(0, 0, a.Type == 2 ? 0 : -13) - a.At; Finish(a, r, new Vec(see.X, 0, see.Z), steal ? 0 : .8);
        }

        // ------------------------------------------------------------------ runners on the base lines

        static readonly Vec Mound = new Vec(0, 0, 60.5);
        /// <summary>Which way a runner with a lead turns his chest: to the pitcher, on first and third a little further round to the plate, so that his face is seen too.</summary>
        static double Watching(Vec at, int bag) { return Way(Mound - at) + (bag == 1 ? -16 : bag == 3 ? 20 : 0); }
        /// <summary>Direction from a base (1 first, 2 second, 3 third) to the next one.</summary>
        static Vec Line(int bag) { return (Ballpark.Bags[(bag + 1) % 4] - Ballpark.Bags[bag]).Unit; }
        /// <summary>So many feet from a base towards the next one. From third he keeps just outside the foul line.</summary>
        static Vec OnLine(int bag, double feet) { Vec d = Line(bag); return Ballpark.Bags[bag] + d * feet + new Vec(d.Z, 0, -d.X) * (bag == 3 ? 1.6 : .3); }
        /// <summary>How far the cartridge has him from his base. In the windows both are drawn to scale. In the middle panel second base is painted on line 37 and he walks away from it a little too steeply: there the columns between them count.</summary>
        static double Off(Figure f, BatCam.Pane p, Vec line)
        {
            if (p == BatCam.Pane.Centre) return Math.Max(1.8, (BatCam.Middle - f.SX) * BatCam.Depth(37.4) / BatCam.Focal / -line.X); double x, z; BatCam.WindowGround(p, f.SX, f.SY, out x, out z); return Math.Max(1.8, Vec.Dot(new Vec(x, 0, z) - Ballpark.Bags[f.Type - 1], line));
        }
        /// <summary>The cartridge stops drawing a stealing runner at the edge of his window, while the pitch is still on its way. Here he is still in the picture and runs on, as fast as it takes him to the place where the field view shows him first.</summary>
        bool Onward(Act a)
        {
            if (view != 1 || a.Man == null || a.Man.Kind != SpriteKind.Runner || a.Now != Do.Run || a.State != 5 || tick - a.Seen > 100) return false; Vec line = Line(a.Type); double go = Vec.Dot(a.Vel, line); if (go < .1) return false;
            Figure f = new Figure(); f.Kind = SpriteKind.Runner; f.Obj = a.Man.Obj; Place(a, f, a.Raw + line * Math.Min(.25, go + .012), 9, .3); Begin(a, Do.Run, 7); Face(a, Way(line), .2); BatCam.Pane p = a.Man.Pane; Man r = Make(f, a, 0); r.Pane = p; r.Helmet = true; r.Speed = a.Vel.Length * 60; Finish(a, r, new Vec(0, 0, 60), 0); return true;
        }

        // ------------------------------------------------------------------ out, or he has scored: the way to the bench

        static bool Leaves(Act a) { return a.Man != null && (a.Now == Do.Sad || a.Now == Do.Glee); }
        /// <summary>Is this figure still the man who leaves, or has the cartridge given his object to a new one?</summary>
        static bool Same(Act a, Figure f) { bool flip; int last, code = Code(f, out flip, out last); return code >= 0x3F00 && code < 0x4000 && (Sight.FromField(f.X, f.Y, 0) - a.Raw).Length < 8; }
        /// <summary>From now on he is a man of his own, whatever the cartridge does with his object.</summary>
        void Forget(Act a, int id) { acts.Remove(id); a.Kept = ++kept; acts[a.Kept * 8] = a; }
        /// <summary>The cartridge takes a man who is out or has scored away after 64 frames, wherever he is then. Here he runs on, as fast as before, until he is down in the dugout or behind the wall, or until the view changes.</summary>
        bool Homeward(Act a)
        {
            if (view != 2 || !Leaves(a) || a.T > 260 || Ballpark.Behind(a.Man.At) > 4.5) return false; double side = Math.Abs(a.Vel.X) > .05 ? Math.Sign(a.Vel.X) : Math.Sin(a.Yaw * Math.PI / 180) < 0 ? -1 : 1;
            Figure f = new Figure(); f.Kind = SpriteKind.Runner; f.Obj = a.Kept > 0 ? a.Kept : a.Man.Obj; f.Field = true; Place(a, f, a.Raw + new Vec(side * Sight.FeetX, 0, -Sight.FeetZ), 13, .55); Begin(a, a.Now, 10); Face(a, side * Bench, .24); a.Shift *= .7;
            Man n = Make(f, a, 0); n.Scale = Sight.FieldMan; n.At = a.At + Mat.Dir(Mat.Yaw(a.Yaw), new Vec(0, 0, a.Shift * n.Scale)); n.Helmet = true; n.Speed = a.Vel.Length * 60; if (a.Now == Do.Sad) Cry(a, n, a.T % 4 < 2); Finish(a, n, new Vec(0, 0, 60), 0); return true;
        }
        static void Cry(Act a, Man n, bool drops) { n.Cry = Math.Min(1, a.T / 6.0) * (.78 + .22 * Math.Sin(a.T * Math.PI / 8)); n.Sob = a.T > 4 && drops; }
        /// <summary>The console is black after the play: the others stand as they stood, he runs on.</summary>
        bool Depart()
        {
            if (++dark > 90) return false; foreach (Act a in acts.Values) if (Leaves(a)) Homing = true; if (!Homing) return false; tick++; gone.Clear();
            foreach (KeyValuePair<int, Act> k in acts) { Act a = k.Value; if (Homeward(a)) Now.Add(a.Man); else if (Leaves(a)) gone.Add(k.Key); else { a.Seen++; if (a.Man != null) Now.Add(a.Man); } } foreach (int k in gone) acts.Remove(k); Dodge(); return true;
        }
        /// <summary>On his way he makes room for everybody who stands there: softly to the side with the shorter way round, and back again. Then he goes down the steps.</summary>
        void Dodge()
        {
            foreach (Act a in acts.Values)
            {
                if (!Leaves(a) || !Now.Contains(a.Man)) continue; Man n = a.Man; Vec go = a.Vel; go.Y = 0; if (go.Length > .3f)
                {
                    go = go.Unit; Vec beside = new Vec(go.Z, 0, -go.X); double best = 0, least = 1e9; for (int i = -36; i <= 36; i++)
                    {
                        double o = i * .25, cost = Math.Abs(o) * .3 + Math.Abs(o - a.Aside) * .2; foreach (Man q in Now) { if (q == n) continue; Vec d = q.At - n.At; double along = Vec.Dot(d, go), miss = Room - Math.Abs(Vec.Dot(d, beside) - o); if (miss > 0 && along > -3 && along < 20) cost += miss * 3 * (along < 0 ? 1 + along / 3 : 1 - Ease(along, 9, 20)); }
                        if (cost < least) { least = cost; best = o; }
                    }
                    best *= Ease(a.T, 3, 12); a.Slip += Math.Max(-.09, Math.Min(.09, Math.Max(-.75, Math.Min(.75, (best - a.Aside) * .22)) - a.Slip)); a.Aside += a.Slip; n.At = n.At + beside * a.Aside; n.Yaw = Turn(n.Yaw + Math.Atan2(a.Slip, a.Vel.Length) * 40);
                }
                Down(n);
            }
        }
        const double Room = 5.4;       // feet from the middle of one man to the middle of another one in the field view, where they are half as large again
        /// <summary>Does he stand on one of the bases (field view)?</summary>
        static bool AtBag(Vec at) { foreach (Vec b in Ballpark.Bags) if ((at - b).Length < 5) return true; return at.Z < 20; }
        /// <summary>The lead: he stands still, or steps sideways along the line, one foot after the other and never crossing them.</summary>
        Pose Sidle(Act a)
        {
            // d: the way to his right; when he goes back, the clock of his steps runs backwards
            Pose p = Poses.Lead.Clone(); double go = a.Vel.Length / (view == 2 ? Sight.FieldMan : 1), k = Math.Min(1, a.Pace * 1.6), r = (Way(a.Vel) - a.Yaw) * Math.PI / 180; Vec d = new Vec(Math.Sin(r), 0, Math.Cos(r)); if (go < .01) d = new Vec(1, 0, 0); else if (d.X < 0) { d = -d; go = -go; } a.Clip += go / 1.9; a.Clip -= Math.Floor(a.Clip); if (k < .02) return p;
            for (int s = 0; s < 2; s++) { double u = (a.Clip + s * .5) % 1, at, up = 0; if (u < .6) at = .57 - 1.14 * u / .6; else { double e = (u - .6) / .4; at = -.57 + 1.14 * e * e * (3 - 2 * e); up = Math.Sin(e * Math.PI) * .24; } Vec m = d * (at * k) + new Vec(0, up * k, 0); if (s == 0) p.FootR = p.FootR + m; else p.FootL = p.FootL + m; }
            p.Hip.Y += (float)(Math.Cos(a.Clip * 4 * Math.PI) * .05 * k); p.HipRoll += Math.Sin(a.Clip * 2 * Math.PI) * 2.5 * k; return p;
        }

        // ------------------------------------------------------------------ what all of them share

        static double Turn(double d) { d %= 360; return d > 180 ? d - 360 : d < -180 ? d + 360 : d; }
        static double Way(Vec d) { return Math.Atan2(d.X, d.Z) * 180 / Math.PI; }
        static double Near(double yaw, double middle, double limit) { return middle + Math.Max(-limit, Math.Min(limit, Turn(yaw - middle))); }

        /// <summary>Follows the cartridge's place. Whole-pixel steps are evened out, never by more than 'slack' feet; a hop of a few pixels is spread over four frames; a jump is a cut.</summary>
        void Place(Act a, Figure f, Vec at, double jump, double slack)
        {
            Vec step = at - a.Raw; if (a.New || step.Length > jump) { a.New = true; a.At = a.Raw = at; a.Vel = new Vec(); a.Pace = 0; return; }
            bool hop = step.Length > a.Vel.Length * 1.5 + 1.1; if (hop) { a.Loose = f.Field && step.Length < 3.2 ? step.Length * .7 : 0; step = a.Vel; } a.Loose *= .7; a.Raw = at; a.Vel = a.Vel + (step - a.Vel) * (a.Pace < .85 && step.Length > a.Vel.Length ? .3 : .16); if (a.Vel.Length < .008f) a.Vel = new Vec(); Vec p = a.At + a.Vel; p = p + (at - p) * .22; Vec off = p - at; double most = Math.Max(slack, a.Loose); if (off.Length > most) p = at + off * (most / off.Length); Vec moved = p - a.At; a.At = p;
            double go = moved.Length / (f.Field ? Sight.FieldMan : 1); a.Pace += (Math.Min(1, a.Vel.Length / (f.Field ? Sight.FieldMan : 1) / .19) - a.Pace) * .25; a.Fast += (a.Vel.Length / (f.Field ? Sight.FieldMan : 1) - a.Fast) * .25; a.Phase += Math.Min(.09, go / Cycle(a.Pace, a.Fast));
        }
        static double Cycle(double pace, double speed) { return Math.Max(2.5 + 2.4 * pace, speed / .058); }        // feet covered by two steps; very fast ones get longer, not quicker

        void Begin(Act a, Do d, int blend)
        {
            if (a.New) { a.Now = d; a.T = 0; a.From = null; a.Shown = null; return; } if (a.Now == d) { a.T++; if (a.Blend < a.Long) a.Blend++; return; } a.Now = d; a.T = 0; a.From = a.Shown; a.Blend = 1; a.Long = blend;
        }
        void Face(Act a, double yaw, double rate) { if (a.New) { a.Yaw = yaw; a.Turning = a.Spin = 0; return; } double most = rate > .4 ? 30 : 19, d = Math.Max(-most, Math.Min(most, Turn(yaw - a.Yaw) * rate)); if (Math.Abs(d) > Math.Abs(a.Spin) || d * a.Spin < 0) d = a.Spin + Math.Max(-9, Math.Min(9, d - a.Spin)); a.Spin = d; a.Turning += (d - a.Turning) * .3; a.Yaw = Turn(a.Yaw + d); }
        Man Make(Figure f, Act a, int team) { Man n = new Man(); if (a.New || a.Worn == null) a.Worn = new Worn(); n.Worn = a.Worn; n.Tick = tick; n.Kind = f.Kind; n.Obj = f.Obj; n.Sub = f.Sub; n.Team = team; n.At = a.At; n.Yaw = a.Yaw; n.Who = Named(f, a); a.Man = n; return n; }
        /// <summary>Who he is stays with him from the moment he is first seen until he is gone, also when the cartridge has forgotten him on his way to the bench. Only in the hitting view, where the same figure can be the next man, it is asked again when somebody new comes up.</summary>
        int Named(Figure f, Act a) { if (Roll == null || f.Kind == SpriteKind.Umpire) return 0; if (a.Turn == 0 || a.Who == 0 && a.Kept == 0 || !f.Field && a.Turn != Roll.Turn) { a.Turn = Roll.Turn; a.Who = Roll.Who(f); } return a.Who; }

        /// <summary>Pose of this frame: the motion he is in, blended out of the one before, with breath, looks and a last check of hands and feet. to: from his eyes to what he watches; watch: how much he does.</summary>
        void Finish(Act a, Man n, Vec to, double watch)
        {
            a.See = to; a.Watch = watch; Pose g = Goal(a); if (a.From != null && a.Blend < a.Long) { double x = a.Blend / (double)a.Long; x = a.Long >= 5 ? x * x * (3 - 2 * x) : 1 - Math.Pow(1 - x, 1.7); g = Pose.Mix(a.From, g, x); } a.Shown = g; Pose p = g.Clone(); double life = tick * .0174532925, own = (a.Id * 37 % 97) / 97.0;
            // heads
            double hy = 0, hp = 0; if (watch > 0) { hy = Near(Way(to) - a.Yaw, 0, 62); if (a.Lefty) hy = -hy; hp = Math.Max(-26, Math.Min(16, -Math.Atan2(to.Y, Math.Max(3, Math.Sqrt(to.X * to.X + to.Z * to.Z))) * 57.3)); hy = (hy - p.HeadYaw) * watch; hp *= watch; }
            if (a.New) { a.HeadY = hy; a.HeadP = hp; } else { a.HeadY += (hy - a.HeadY) * .16; a.HeadP += (hp - a.HeadP) * .16; } p.HeadYaw += a.HeadY; p.HeadPitch += a.HeadP;
            if (view == 2 && a.Now != Do.Under && a.Now != Do.Sad) p.HeadPitch -= Math.Max(0, -Math.Cos((a.Yaw + p.HeadYaw) * .0174532925)) * 9;       // chin up towards the high camera, so that the brim does not hide the face
            // breath, weight from foot to foot, blinking
            bool calm = a.Now == Do.Ready || a.Now == Do.Stand || a.Now == Do.Stance || a.Now == Do.Lead || a.Now == Do.Judge || a.Now == Do.Catch || a.Now == Do.Wait || a.Now == Do.Stretch || a.Now == Do.Under || a.Now == Do.Admire; if (calm)
            {
                double b = Math.Sin(life * 2.1 + own * 6.3), w = Math.Sin(life * .83 + own * 9), q = a.Now == Do.Ready || a.Now == Do.Lead ? 1.5 : 1; p.ChestPitch += b * 1.2; p.Hip.Y += (float)(b * .022 * q); p.Hip.X += (float)(w * .055 * q); p.HipRoll += w * 1.4 * q; p.ChestRoll -= w * 1.1 * q; Vec up = new Vec(w * .05 * q, b * .045 * q, 0); p.HandL = p.HandL + up; p.HandR = p.HandR + up;
                if (a.Now == Do.Stance && a.Clip < .5) { double c = life * 4.3; Vec v = new Vec(Math.Sin(c) * .07, Math.Cos(c * .5) * .05, Math.Cos(c) * .06); p.HandL = p.HandL + v; p.HandR = p.HandR + v; p.Bat = (p.Bat + new Vec(Math.Sin(c + .8) * .13, 0, Math.Cos(c + .8) * .13)).Unit; }
                if (a.Now == Do.Lead || a.Now == Do.Ready) { double c = Math.Sin(life * 3.3 + own * 11) * .05; p.HandL.Z += (float)c; p.HandR.Z -= (float)c; }
            }
            Pass(a, p, own);
            int blink = (tick + (int)(own * 500)) % (150 + (int)(own * 70)); if (p.Eyes > .5 && blink < 6) p.Eyes = blink < 2 || blink > 4 ? .4 : 0;
            // small steps when he shifts his place without running
            if ((a.Now == Do.Stance || a.Now == Do.Ready || a.Now == Do.Stretch || a.Now == Do.Judge) && a.Pace > .06) { double s = Math.Sin(a.Phase * 2 * Math.PI), k = Math.Min(1, a.Pace * 4) * .2; p.FootL.Y += (float)(Math.Max(0, s) * k); p.FootR.Y += (float)(Math.Max(0, -s) * k); p.Hip.Y += (float)(Math.Abs(s) * k * .25); p.HipRoll += s * 2; }
            if (a.Now == Do.Run) p.HipRoll += Math.Max(-11, Math.Min(11, a.Turning * 1.5));
            if (n.Glove && a.Now != Do.Catch && a.Now != Do.Set && a.Now != Do.Pitch) Meet(a, p, n);
            if (p.Bat.Length > .01f) Grip(a, p, n); if (a.Now == Do.Catch) Mitt(a, p, n); bool free = a.Now == Do.Dive || a.Now == Do.Head || a.Now == Do.Feet || a.Now == Do.Leap || a.Now == Do.Stunned, pitches = a.Now == Do.Set || a.Now == Do.Pitch; if (pitches) { Pitching.Breathe(p, a.Now == Do.Set, a.Clip, stretch, life, own); a.Step.Feet(p, a.Lefty); } else { Legs(p, free); if (a.Now == Do.Swing) p.Arms = Math.Max(p.Arms, 1 + .16 * Ease(a.Clip, 6, 9) * (1 - Ease(a.Clip, 11, 14))); Clear(p, p.Bat.Length > .01f); if (a.Now == Do.Swing) Through(a, p, n, false); }
            if (a.Lefty) p = p.Mirror(); n.Pose = p; a.New = false; if (pitches) Pitching.Carry(n, a.At);
        }
        /// <summary>How a man passes the time: a fielder who has nothing to do knocks his fist into the glove now and then, a runner with a lead rocks from foot to foot. Whatever happens, it fades out and does not stop in one frame.</summary>
        void Pass(Act a, Pose p, double own)
        {
            if (a.New) a.Tap = a.Rock = 0; double c = (tick + (int)(own * Idle.Every)) % Idle.Every; bool may = a.Now == Do.Ready && a.T > 14 && a.Pace < .1 && a.Grab <= 0; if (c < 1) a.Tap = may ? 1 : 0; else if (c >= Idle.KnockLong(2)) a.Tap = 0; if (a.Tap > 0) { if (!may || a.Tap < 1) a.Tap = Math.Max(0, a.Tap - .07); Idle.Knock(p, c, 2, Ease(a.Tap, 0, 1)); }
            double want = a.Now != Do.Lead ? 0 : (1 - .55 * Math.Min(1, a.Pace * 3)) * (view == 1 && pitch >= 0 ? .4 : 1); a.Rock += Math.Max(-.05, Math.Min(.03, want - a.Rock)); Idle.Rock(p, tick + own * 90, a.Rock);
        }
        Pose Goal(Act a)
        {
            switch (a.Now)
            {
                case Do.Run: return Run(a.Phase, a.Pace, Cycle(a.Pace, a.Fast), null); case Do.Sad: return Weep(a.T, a.Phase, a.Pace, Cycle(a.Pace, a.Fast)); case Do.Glee: return Glee(a.T, a.Phase, a.Pace, Cycle(a.Pace, a.Fast));
                case Do.Ready: return Poses.Ready; case Do.Stretch: return Poses.Stretch; case Do.Hold: return Poses.Hold; case Do.Under: return Poses.Under; case Do.High: return Poses.High; case Do.Scoop: return a.T > 8 ? Pose.Mix(Poses.Scoop, Poses.Hold, Ease(a.T, 8, 22)) : Poses.Scoop; case Do.Squat: return Poses.Squat;
                case Do.Leap: { Pose p = Poses.Leap.Clone(); float h = (float)(Math.Max(0, 1 - Math.Pow((a.T - 3) / 13.0, 2)) - 1); if (a.T > 3) { p.Hip.Y += h * 1.25f; p.HandL.Y += h * 1.25f; p.HandR.Y += h * .7f; p.FootL.Y = Math.Max(0, p.FootL.Y + h * 1.25f); p.FootR.Y = Math.Max(0, p.FootR.Y + h * 1.3f); } return a.T > 14 ? Pose.Mix(p, Poses.High, Ease(a.T, 14, 24)) : p; }
                case Do.Dive: { if (a.T > 6) return Poses.Dive; Pose p = Poses.Dive.Clone(); float h = (float)Math.Sin(Math.Min(1, a.T / 6.0) * Math.PI) * .35f; p.Hip.Y += h; p.HandL.Y += h; p.HandR.Y += h; p.FootL.Y += h; p.FootR.Y += h; return p; }
                case Do.Stunned: { Pose p = Poses.Stunned.Clone(); double w = Math.Sin(tick * .11); p.ChestRoll += w * 5; p.HeadRoll += Math.Sin(tick * .11 - .6) * 12; p.HeadPitch += Math.Cos(tick * .11) * 5; return p; }
                case Do.Throw: return Poses.Throw.At(a.Clip); case Do.Head: return Poses.Head1; case Do.Feet: return Poses.Feet1; case Do.Lead: return Sidle(a); case Do.Admire: return Poses.Admire;
                case Do.Judge: return Poses.Judge; case Do.Hail: return Poses.Hail; case Do.Fair: return Poses.Fair; case Do.Safe: { Pose p = Poses.Safe.Clone(); double w = a.T < 26 ? Math.Sin(a.T / 26.0 * Math.PI * 2) * .55 * (1 - a.T / 26.0) : 0; p.HandL.X += (float)w; p.HandR.X -= (float)w; return p; }
                case Do.Crouch: return Poses.Crouch; case Do.Punch: return Poses.Punch.At(a.T); case Do.Wave: { Pose p = Poses.Judge.Clone(); double w = tick * .26; p.HandR = new Vec(1.45 + Math.Cos(w) * .55, 5.0 + Math.Sin(w * 2) * .06, .45 + Math.Sin(w) * .6); p.ElbowR = new Vec(1, -.5, 0); p.ChestRoll = -3; p.HeadPitch = -10; return p; }
                case Do.Set: return Pitching.Home.At(a.Clip); case Do.Pitch: return Pitching.Of(sidearm, stretch).At(a.Clip); case Do.Catch: return Poses.Catch;
                case Do.Stance: return Poses.Stance; case Do.Swing: return Poses.Swing.At(a.Clip); case Do.Back: return Poses.Back.At(a.T); case Do.Wait: return Poses.Wait; case Do.Hurt: { Pose p = Poses.Hurt.Clone(); double w = Math.Sin(a.T * .42) * Math.Exp(-a.T / 16.0); p.ChestRoll += w * 7; p.HipPitch += w * 5; p.Hip.Y += (float)(Math.Abs(w) * .08); return a.T > 50 ? Pose.Mix(p, Poses.Wait, Ease(a.T, 50, 72)) : p; }
                default: return Poses.Stand;
            }
        }
        /// <summary>Running: phase counts double steps by the ground covered, so a foot on the ground stays where it is. pace: 0 walking, 1 flat out. top: pose whose upper half replaces the swinging arms.</summary>
        static Pose Run(double phase, double pace, double len, Pose top)
        {
            Pose p = new Pose(); double c = phase - Math.Floor(phase), duty = Math.Min(.58 - .24 * pace, 1.72 / len), half = duty * len / 2; Foot(c, duty, half, pace, true, p); Foot((c + .5) % 1, duty, half, pace, false, p);
            double a = Math.Cos(2 * Math.PI * c), mid = Math.Cos(4 * Math.PI * (c - duty / 2)), s = Math.Sin(2 * Math.PI * (c - duty / 2 + .25)); p.Hip = new Vec(-s * .13, 1.94 - mid * (.04 + .1 * pace), -.08 - .1 * pace); p.HipYaw = a * (6 + 8 * pace); p.HipPitch = 3 + 9 * pace; p.HipRoll = -s * (3 + 2 * pace); p.ChestYaw = -a * (10 + 14 * pace); p.ChestPitch = 2 + 4 * pace; p.ChestRoll = s * (3 + 2 * pace); p.HeadPitch = -2 + mid * 2;
            p.HandR = Arm(a, pace); Vec l = Arm(a > 0 ? -a : -a * .75, pace); p.HandL = new Vec(-l.X, l.Y, l.Z); p.ElbowR = new Vec(1, .05, -.8); p.ElbowL = new Vec(-1, .05, -.8); p.KneeL = new Vec(-.15, .2, 1); p.KneeR = new Vec(.15, .2, 1); p.GloveOpen = .35; p.Loose = 1;
            if (top != null) { p.HandL = top.HandL + new Vec(0, 0, a * .22); p.HandR = top.HandR - new Vec(0, 0, a * .22); p.ElbowL = top.ElbowL; p.ElbowR = top.ElbowR; p.ChestPitch = top.ChestPitch; p.HipPitch = top.HipPitch; p.HeadPitch = top.HeadPitch + mid * 2; p.ChestYaw *= .5; p.Mouth = top.Mouth; p.Eyes = top.Eyes; } return p;
        }
        /// <summary>The way to the bench: the cartridge moves a man who is out one pixel to the side and one down in every frame.</summary>
        static readonly double Bench = 180 - Math.Atan2(Sight.FeetX, Sight.FeetZ) * 180 / Math.PI;
        /// <summary>He goes down the steps of the dugout and does not wade through its roof; no new tears from under it.</summary>
        static void Down(Man n) { double u = (Ballpark.Behind(n.At) + 4.4) / 7.6; if (u <= 0) return; n.At.Y -= (float)(4.5 * n.Scale * Math.Pow(Math.Min(1, u), 1.35)); if (u > .7) n.Sob = false; }
        /// <summary>Out: he runs to the bench and bawls. t: frames since he began. A sob takes four of the cartridge's double pictures (16 frames): head thrown back, mouth wide, then a gasp; the shoulders shake with every picture; one fist after the other rubs an eye.</summary>
        static Pose Weep(double t, double phase, double pace, double len)
        {
            Pose p = Run(phase, pace, len, Poses.Sad); double sob = Math.Sin(t * Math.PI / 8), u = t % 56, r = 0, l = 0; p.HeadPitch -= sob * 6; p.ChestPitch -= sob * 2.5; p.Mouth -= sob * .18; p.Hip.Y += (float)(Math.Sin(t * Math.PI / 2 + .8) * .035);
            r = Ease(u, 18, 24) * (1 - Ease(u, 32, 38)); l = u < 28 ? (t < 28 ? 0 : 1 - Ease(u, 2, 8)) : Ease(u, 44, 50); p.HeadYaw += 13 * (r - l); p.HeadRoll += 8 * (r - l); p.ChestRoll += 4 * (r - l);
            // where the head is now: fists at its eyes move with it
            float[] h = Mat.Mul(Mat.Move(p.Hip), Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll)), c = Mat.Mul(h, Mat.Mul(Mat.Move(Rig.ChestAt - Rig.HipAt), Mat.Turn(p.ChestYaw, p.ChestPitch, p.ChestRoll))), n = Mat.Mul(Mat.Move(Mat.Point(c, Rig.HeadAt - Rig.ChestAt)), Mat.Turn(p.HeadYaw, p.HeadPitch, p.HeadRoll));
            Pose free = Run(phase, pace, len, null); double beat = Math.Sin(t * Math.PI / 8 + 1) * .38, w = t * Math.PI / 5; Vec rub = new Vec(.63 + Math.Cos(w) * .09, 1.06 + Math.Sin(w) * .09, 1.38); p.HandL = Vec.Mix(p.HandL, free.HandL, .35) + new Vec(0, beat, 0); p.HandR = Vec.Mix(p.HandR, free.HandR, .35) - new Vec(0, beat, 0);
            p.HandR = Vec.Mix(p.HandR, Mat.Point(n, rub), r); rub.X = -rub.X; p.HandL = Vec.Mix(p.HandL, Mat.Point(n, rub), l); p.ElbowR = Vec.Mix(p.ElbowR, new Vec(1, -.3, .2), r); p.ElbowL = Vec.Mix(p.ElbowL, new Vec(-1, -.3, .2), l); return p;
        }
        /// <summary>He has scored: beaming, both arms up, he runs to the bench; the fists pump in turn and he bounces with every step. t: frames since he began.</summary>
        static Pose Glee(double t, double phase, double pace, double len)
        {
            Pose p = Run(phase, pace, len, Poses.Glee); double e = Math.Sin(t * Math.PI / 9), b = Math.Abs(Math.Sin(t * Math.PI / 18)); p.HandL += new Vec(-e * .10, e * .34, 0); p.HandR += new Vec(-e * .10, -e * .34, 0); p.HeadRoll += e * 6; p.ChestRoll += e * 3; p.HeadPitch -= b * 5; p.Hip.Y += (float)(b * .05); return p;
        }
        static Vec Arm(double a, double pace) { Vec f = new Vec(1.34, 2.66, 1.58), n = new Vec(1.84, 2.2, .35), b = new Vec(1.82, 2.34, -1.0); Vec r = n + (f - b) * (.5 * a) + ((f + b) * .5 - n) * (a * a); return Vec.Mix(new Vec(1.82, 2.25, .35 + a * .5), r, .25 + .75 * pace); }
        static void Foot(double c, double duty, double half, double pace, bool left, Pose p)
        {
            double z, y = 0, heel; if (c < duty) { double u = c / duty; z = half - 2 * half * u; heel = u < .2 ? -14 * (1 - u / .2) : u > .6 ? 38 * (u - .6) / .4 : 0; y = 0; z += Tip(heel); }
            else { double u = (c - duty) / (1 - duty), e = u * u * (3 - 2 * u); z = -half + 2 * half * e - .3 * pace * Math.Sin(Math.PI * u) * (1 - u); heel = 38 + (30 * pace) * Math.Sin(Math.PI * Math.Min(1, u * 1.6)) - 52 * e; z += Tip(heel) * (1 - e); y = Lift(heel) + (.12 + .42 * pace) * Math.Sin(Math.PI * Math.Pow(u, .8)); }
            Vec at = new Vec(left ? -.6 : .6, y, z); if (left) { p.FootL = at; p.ToeL = -14; p.HeelL = heel; } else { p.FootR = at; p.ToeR = 14; p.HeelR = heel; }
        }

        /// <summary>A shoe turns about its ball when the heel comes up and about its heel when the toe does: how far its middle moves forward and up.</summary>
        static double Tip(double heel) { double h = heel * Math.PI / 180; return heel > 0 ? Ball0 * (1 - Math.Cos(h)) : -Heel0 * (1 - Math.Cos(h)); }
        static double Lift(double heel) { double h = heel * Math.PI / 180; return heel > 0 ? Ball0 * Math.Sin(h) : -Heel0 * Math.Sin(h); }
        const double Ball0 = .9, Heel0 = .72;

        /// <summary>Both fists on the handle. On its way through the zone the bat comes down to the height of the pitch (Aim, feet) and up again behind it, evenly, as a part of the swing: it never jumps to the ball.</summary>
        void Grip(Act a, Pose p, Man n)
        {
            Vec g = (p.HandL + p.HandR) * .5, d = p.Bat; if (a.Now == Do.Hurt) { p.Bat = d; return; }
            if (a.Now == Do.Swing)
            {
                double w = Ease(a.Clip, 2, 7) * (1 - Ease(a.Clip, 8.5, 13.5)), flat = Math.Sqrt(d.X * d.X + d.Z * d.Z); if (w > 0 && flat > .05) { double low = Rig.Goal(p, new Vec(0, a.Aim, 0)).Y - g.Y, e0 = Math.Atan2(d.Y, flat), e1 = Math.Max(-.75, Math.Min(.2, Math.Atan2(low, 2.1))), e = e0 + (e1 - e0) * w; d = new Vec(d.X / flat * Math.Cos(e), Math.Sin(e), d.Z / flat * Math.Cos(e)); }
            }
            p.Bat = d; p.HandL = g - d * .4; p.HandR = g + d * .4; if (a.Now == Do.Swing) Through(a, p, n, true);
        }
        // Where the cartridge's bat hits ($C0 and $BF of its contact test): 16 columns, from 12 left of the batter's column for a right-hander and 4 left of it for a left-hander, with full power in the middle four;
        // and 16 lines, which move up the screen by 4 a frame, from 4 * step + his line - 48. The ball is struck in the first frame in which it is inside, so it is then near the upper edge.
        /// <summary>Columns from the cartridge's place of the batter: Stands: to his middle; Sweet: to the middle of the bat's full power.</summary>
        const double Stands = 38, Sweet = 4;
        /// <summary>Carries the middle of the barrel along the cartridge's own contact zone, so that the bat hits where it is seen. reach: the fists move as well (at most half a foot), otherwise the bat only turns in them.</summary>
        void Through(Act a, Pose p, Man n, bool reach)
        {
            double w = Ease(a.Clip, 2, 5) * (1 - Ease(a.Clip, 11, 14)); if (w <= 0) return; double x, z, line = a.PlateY - 48 + (11 - Math.Max(3, Math.Min(12, a.Clip))) * 4 + 2.5; BatCam.Ground(a.PlateX + .5 + (a.Lefty ? Sweet : -Sweet), line + 20, out x, out z);
            Vec b = new Vec(x, a.Aim, z) - n.At; float[] y = Mat.Yaw(n.Yaw); b = new Vec(b.X * y[0] + b.Z * y[8], b.Y, b.X * y[2] + b.Z * y[10]); if (a.Lefty) b.X = -b.X; b = Rig.Goal(p, b);
            Vec g = (p.HandL + p.HandR) * .5, d = (b - g).Unit; if (reach) { Vec s = b - d * ((Rig.BatSweet - Rig.BatGrip) / Rig.Wide) - g; g = g + s * (w * Math.Min(1, .5 / Math.Max(.01, s.Length))); d = (b - g).Unit; }
            d = Vec.Mix(p.Bat, d, w).Unit; p.Bat = d; p.HandL = g - d * .4; p.HandR = g + d * .4;
        }
        /// <summary>A fielder stretches his glove towards a ball that comes near, so that it is there when the cartridge lets him catch it.</summary>
        void Meet(Act a, Pose p, Man n)
        {
            double k = 0; Vec b = new Vec(); if (ballOut && a.Now != Do.Throw && a.Now != Do.Stunned) { b = (ball - n.At) * (1 / n.Scale); float[] y = Mat.Yaw(n.Yaw); b = new Vec(b.X * y[0] + b.Z * y[8], b.Y, b.X * y[2] + b.Z * y[10]); if (a.Lefty) b.X = -b.X; b = Rig.Goal(p, b); double gap = (b - new Vec(0, 2.5, 0)).Length; if (gap < a.Gap + .02 && b.Z > -1.5) k = Ease(-gap, -13, -4.5); a.Gap = gap; } else a.Gap = 99;
            a.Grab += Math.Max(-.25, Math.Min(.2, k - a.Grab)); if (a.Grab < .01) { a.Grab = 0; return; } p.Held *= 1 - a.Grab; p.Loose *= 1 - a.Grab; if (k <= 0) { p.GloveOpen = Math.Max(p.GloveOpen, a.Grab); p.HandL = Vec.Mix(p.HandL, a.Reach, a.Grab); return; }
            Vec s = p.Hip + new Vec(-.9, 1.35, .2), d = b - s; d = d * (Math.Min(1.95f, d.Length) / Math.Max(.01f, d.Length)); Vec to = s + d; to.Y = Math.Max(.6f, to.Y); double across = Ease(to.X, -1.9, -.8); if (to.Z < 1.95f) to.Z += (float)((1.95 - to.Z) * across); if (a.Grab > .21) to = Vec.Mix(a.Reach, to, .45); a.Reach = to; p.HandL = Vec.Mix(p.HandL, to, a.Grab); p.ElbowL = Vec.Mix(p.ElbowL, new Vec(-1, -.3, 0), a.Grab); p.GloveOpen = Math.Max(p.GloveOpen, a.Grab); if (to.Y < 1.6f) { double low = (1.6 - to.Y) * a.Grab; p.HipPitch += low * 16; p.Hip.Z -= (float)(low * .35); p.Hip.Y -= (float)(low * .35); }
        }
        /// <summary>The catcher's mitt goes to meet the pitch.</summary>
        void Mitt(Act a, Pose p, Man n)
        {
            Vec want = p.HandL; if (ballOut && pitch > 70 && ball.Z < 34 || n.Ball) { double k = n.Ball ? 1 : Ease(-ball.Z, -34, -8); Vec b = new Vec(ball.X - a.At.X, ball.Y, 0); b = Rig.Goal(p, b * (1 / Squat)); want = Vec.Mix(want, new Vec(Math.Max(-1.55, Math.Min(1.1, b.X)), Math.Max(.75, Math.Min(3.4, b.Y)), 1.05), k); p.GloveOpen = n.Ball ? .1 : 1; }
            a.Reach = a.New ? want : a.Reach + (want - a.Reach) * .3; Vec d = a.Reach - p.HandL; p.HandL = a.Reach; p.Hip.X += d.X * .14f; p.ChestRoll += d.X * 3; p.HandR = p.HandR + new Vec(d.X * .3, 0, 0);
        }

        // ------------------------------------------------------------------ what a round body allows

        const double Squat = .88;           // the catcher is nearest to the camera and would look like a giant beside the cartridge's
        const float Leg = 1.63f, Long = 2.04f;
        /// <summary>Nobody's legs grow: the pelvis comes down until both feet reach the ground they stand on; a foot too far away is drawn in.</summary>
        static void Legs(Pose p, bool free)
        {
            p.FootL.Y = Math.Max(p.FootL.Y, (float)Lift(Math.Min(60, p.HeelL))); p.FootR.Y = Math.Max(p.FootR.Y, (float)Lift(Math.Min(60, p.HeelR)));
            float[] h = Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll); Vec jl = p.Hip + Mat.Dir(h, Rig.HipL - Rig.HipAt), jr = p.Hip + Mat.Dir(h, Rig.HipR - Rig.HipAt), al = p.FootL + Mat.Dir(Mat.Turn(p.ToeL, p.HeelL, 0), new Vec(0, Rig.Ankle, 0)), ar = p.FootR + Mat.Dir(Mat.Turn(p.ToeR, p.HeelR, 0), new Vec(0, Rig.Ankle, 0));
            if (!free) { double low = Math.Max(Over(jl, al), Over(jr, ar)); if (low > 0) { low = Math.Min(low, .55); p.Hip.Y -= (float)low; jl.Y -= (float)low; jr.Y -= (float)low; } } p.FootL = p.FootL + In(jl, al); p.FootR = p.FootR + In(jr, ar);
        }
        static double Over(Vec j, Vec a) { double x = j.X - a.X, z = j.Z - a.Z, f = Math.Min(x * x + z * z, 1.9); return j.Y - a.Y - Math.Sqrt(Leg * Leg - f); }
        static Vec In(Vec j, Vec a) { Vec d = a - j; float l = d.Length, max = Leg * 1.03f; return l <= max ? new Vec() : d * (max / l - 1); }

        /// <summary>Fists stay outside the belly and the head, above the ground and within reach of the shoulders; two fists on a bat move together.</summary>
        static void Clear(Pose p, bool pair)
        {
            float[] h = Mat.Mul(Mat.Move(p.Hip), Mat.Turn(p.HipYaw, p.HipPitch, p.HipRoll)), c = Mat.Mul(h, Mat.Mul(Mat.Move(Rig.ChestAt - Rig.HipAt), Mat.Turn(p.ChestYaw, p.ChestPitch, p.ChestRoll))); Vec o = Mat.Point(c, new Vec(0, -.05, 0)), neck = Mat.Point(c, Rig.HeadAt - Rig.ChestAt), head = neck + Mat.Dir(Mat.Turn(p.HeadYaw, p.HeadPitch, p.HeadRoll), new Vec(0, 1.08, 0)), sl = Mat.Point(c, Rig.ShoulderL + p.ShrugL - Rig.ChestAt), sr = Mat.Point(c, Rig.ShoulderR + p.ShrugR - Rig.ChestAt);
            for (int i = 0; i < 3; i++)
            {
                Vec l = Out(c, o, head, p.HandL), r = Out(c, o, head, p.HandR); if (pair) { Vec d = l.Length > r.Length ? l : r; p.HandL = p.HandL + d; p.HandR = p.HandR + d; } else { p.HandL = p.HandL + l; p.HandR = p.HandR + r; }
                l = Pull(sl, p.HandL, pair ? p.Arms : 1); r = Pull(sr, p.HandR, pair ? p.Arms : 1); if (pair) { Vec d = l + r; p.HandL = p.HandL + d; p.HandR = p.HandR + d; } else { p.HandL = p.HandL + l; p.HandR = p.HandR + r; }
            }
            if (p.HandL.Y < .5f) p.HandL.Y = .5f; if (p.HandR.Y < .5f) p.HandR.Y = .5f;
        }
        static Vec Pull(Vec s, Vec at, double arms) { Vec d = at - s; float l = d.Length, far = (float)(Long * arms); return l <= far ? new Vec() : d * (far / l - 1); }
        static Vec Out(float[] c, Vec o, Vec head, Vec at)
        {
            Vec d = at - o, q = new Vec(d.X * c[0] + d.Y * c[4] + d.Z * c[8], d.X * c[1] + d.Y * c[5] + d.Z * c[9], d.X * c[2] + d.Y * c[6] + d.Z * c[10]), push = new Vec(); double k = Math.Sqrt(q.X * q.X / 3.39 + q.Y * q.Y / 3.39 + q.Z * q.Z / 3.17); if (k < 1) push = k < .05 ? Mat.Dir(c, new Vec(0, 0, 1.8)) : d * (1 / k - 1);
            Vec e = at + push - head; if (e.Length < 1.45f) push = push + e.Unit * (1.45f - e.Length); return push;
        }
    }
}

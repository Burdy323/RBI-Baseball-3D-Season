using System;
using System.Collections.Generic;
using System.Reflection;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// The modern 3D view of a running cartridge: chooses the camera the console uses, puts park, men, ball and effects into the picture, lays the two base windows over it and calls the score display.
    /// After() follows the game frame by frame, Draw() shows it; nothing here has any influence on the game.
    /// </summary>
    sealed class Modern
    {
        internal static readonly Lens TestLook0 = null;      // only the test version looks at the field from other places
        enum Look { None, Bat, Field, Board, Other }
        readonly App app; readonly Machine m; readonly View3D v; readonly CartGame game; readonly Moves moves; readonly GameState state; readonly Fx fx; readonly Defence nine; readonly Bullpen pens = new Bullpen();
        Look look = Look.None; long frames; int dark, since, waiting; double dim;                  // dark: console frames without a picture; since: frames since the last cut; dim: how far the held picture has faded
        double camX, camY, velX, velY; bool camOn; Lens lens; double aspect = 16 / 9.0;            // field camera, smoothed
        readonly Roll roll;                                                                       // who everybody is, for the backs
        readonly Flight flight;                                                                   // from the hitting view into the field view
        readonly Shot main = new Shot(), left = new Shot(), right = new Shot(); bool built; bool partied; double dusk;       // dusk: the light goes down a little while fireworks burn

        public Modern(App a, Machine machine, View3D view, CartGame g) { app = a; m = machine; v = view; game = g; moves = new Moves(m, v.Tap); moves.Roll = roll = new Roll(m, g); state = new GameState(m, v, g); fx = new Fx(m, a.Park.Map); nine = new Defence(); flight = new Flight(m, moves, fx, g); left.Small = right.Small = wallShot.Small = true; }

        // ------------------------------------------------------------------ console frames

        public void After()
        {
            Ballpark.Fen = (m.Park is FenwayGround); Ballpark.Now = ParkModel.Here(m.Park as Grounds); v.Bat.Update(); moves.Step(); state.Read(); frames++; bool shown = !m.Ppu.NoDraw; BatView.Scene s = v.Bat.Now; Look want = Look.None; int view = v.Tap.View;
            // The first picture or two after a cut come without figures; the console's own figures decide when the new view begins.
            if (s == BatView.Scene.Batting) want = view == 1 && v.Tap.Visible || look == Look.Bat && dark == 0 || ++waiting > 12 ? Look.Bat : Look.None; else if (s == BatView.Scene.Field) want = view == 2 || ++waiting > 12 ? Look.Field : Look.None; else if (s == BatView.Scene.Board) want = Look.Board; else if (s == BatView.Scene.Other) want = Look.Other;
            if (want == Look.None) dark++; else { waiting = 0; if (want != look || dark > 60) { look = want; since = 0; camOn = false; } else since++; dark = 0; }
            dim = dark > 40 ? Math.Min(1, dim + .03) : dark > 4 ? Math.Min(.30, dim + .045) : dark > 0 ? dim : Math.Max(0, dim - .10);
            bool live = dark == 0; if (live && look == Look.Field) Follow(); nine.Step(live && look == Look.Bat, m.Ram[0x22] == 8 || m.Ram[0x22] == 9, state.On[0]); if (live && look == Look.Bat) nine.Name(roll);
            fx.Step(v.Tap, live && look == Look.Bat, live && look == Look.Field, shown, look == Look.Field ? lens : null, !live); fx.Weep(moves.Now, (live || moves.Homing) && look == Look.Field, shown, !live && look == Look.Field);
            Uncover(live && look == Look.Bat);
            double goalX, goalY; try { flight.Step(live && look == Look.Bat, live && look == Look.Field, look == Look.Bat && dark < 3, nine.Men); } catch (Exception) { flight.Fail(); } if (flight.On) dim = 0; if (flight.Camera(out goalX, out goalY)) { camX = goalX; camY = goalY; }
            dusk += ((look == Look.Field && fx.Burning ? 1 : 0) - dusk) * .06; if (state.HomeRun && !partied && look == Look.Field && shown && lens != null) { partied = true; fx.Confetti(lens.Focus + new Vec(0, 10, 0), Crowd.Cloth(Rgb(1)), Crowd.Cloth(Rgb(3)), 150); } if (!state.HomeRun) partied = false; fx.Celebrate(live && look == Look.Field && state.HomeRun, live && look != Look.Field, shown, state.Party, state.PartyFor, Rgb(1), Rgb(3), lens);
#if TEST
            if (TestEach != null) TestEach();
#endif
        }
#if TEST
        public static Action TestEach;       // after every console frame
#endif

        /// <summary>The console moves its camera in whole pixels; ours glides through the same places (a filter that follows steady motion without falling behind).</summary>
        void Follow()
        {
            double x = v.Tap.CamX, y = v.Tap.CamY; if (!camOn || Math.Abs(x - camX) > 40 || Math.Abs(y - camY) > 40) { camOn = true; camX = x; camY = y; velX = velY = 0; }
            else { camX += velX; camY += velY; double ex = x - camX, ey = y - camY; camX += ex * .28; camY += ey * .28; velX += ex * .045; velY += ey * .045; camX = Math.Max(x - 7, Math.Min(x + 7, camX)); camY = Math.Max(y - 7, Math.Min(y + 7, camY)); }
            lens = FieldLens(aspect, 0, 0);
        }
        /// <summary>The console's picture is always whole inside ours. The room at its sides is used towards the middle of the park: near the foul lines the picture shows more of the field instead of the back of the stands.</summary>
        Lens FieldLens(double a, double dx, double dy) { const double zoom = 1.05; double room = Math.Max(0, 112 * zoom * a - 128 - 6); return Sight.Field(camX + Math.Max(-room, Math.Min(room, (FieldMap.BetweenX - camX) * .42)) + dx, camY + dy, a, zoom); }

        // ------------------------------------------------------------------ pictures

        int Rgb(int i) { return Ppu.Rgb[v.Tap.Colours[i] & 63]; }

        public void Draw(int w, int h)
        {
            Ballpark.Fen = (m.Park is FenwayGround); Kit3 k = app.Kit; Ballpark.Now = ParkModel.Of(k.Draw, m.Park as Grounds); Emblems.Ready(app, game, state, k.Draw); Jersey.Ready(app, game, state, k.Draw, roll, m); app.BindOut(w, h); Gl.glDisable(Gl.SCISSOR_TEST); Gl.glClearColor(0, 0, 0, 1); Gl.glClear(Gl.COLOR); if (w < 16 || h < 16) return; k.Draw.Time = (float)(frames % 216000 / Machine.Fps); aspect = w / (double)h;
            if (look == Look.None) return; bool live = dark == 0;
            bool way = flight.On && flight.Frame > 0; if (way) Flying(k, w, h); else if (look == Look.Bat) Batting(k, w, h, live || !built); else if (look == Look.Field) Field(k, w, h, live || !built); else if (look == Look.Board) Board(k, w, h); else Stage(k, w, h); built = true;
            k.Over.Vignette(w, h, .16f); if (way ? flight.Old > 0 : look == Look.Bat) Windows(k, w, h); if (look == Look.Other) Console(k, w, h);
            if (dim > .004) k.Over.Fill(w, h, 0x05070C, (float)dim);
            BatView.Scene was = state.Scene; state.Scene = look == Look.Bat ? BatView.Scene.Batting : look == Look.Field ? BatView.Scene.Field : look == Look.Board ? BatView.Scene.Board : BatView.Scene.Other; k.Hud.Busy = look == Look.Field ? behind ?? (behind = Behind) : null; k.Hud.Still = dark > 0; k.Hud.Fade = !way ? 1 : look == Look.Bat ? flight.Old : flight.New; k.Hud.Draw(state, w, h); state.Scene = was;       // while a picture is held its display stays too
        }

        /// <summary>Does the console show this man too? Outfielders who stand only in the wider part of our picture need no glassy panel.</summary>
        bool Onscreen(Man q) { foreach (Figure f in v.Tap.Shown) if (f.Obj == q.Obj && f.Kind == q.Kind) return f.OnScreen; return false; }
        Func<float, float, float, float, bool> behind;
        bool Behind(float x, float y, float pw, float ph)
        {
            double a, b, r = main.H * .012;
            if (fx.BallOn && Sight.ToScreen(main.Lens, fx.Ball, main.W, main.H, out a, out b) && a > x - r && a < x + pw + r && b > y - r && b < y + ph + r) return true;
            foreach (Man q in moves.Now) if ((q.Kind == SpriteKind.Fielder || q.Kind == SpriteKind.Runner) && Onscreen(q) && Sight.ToScreen(main.Lens, q.At + new Vec(0, 4.2, 0), main.W, main.H, out a, out b) && a > x && a < x + pw && b > y - r && b < y + ph + r) return true;
            return false;
        }

        void Begin(Shot s, Lens l, float x, float y, float w, float h) { s.Lens = l; s.X = x; s.Y = y; s.W = w; s.H = h; s.Items.Clear(); s.Actors.Clear(); s.Puffs.Clear(); s.SunLevel = 1; s.SkyLevel = .52f; s.Sun = (m.Park is FenwayGround) ? FenwayPark.SunAt : Ballpark.SunAt; ParkModel.Shine(s); }
        /// <summary>Does this park have bullpens that can be seen?</summary>
        bool Bullpens { get { ParkModel p = Ballpark.Now as ParkModel; return m.Park is FenwayGround || p != null && p.PenSeats.Count > 0; } }
        void People(Kit3 k, Shot s, List<Man> men, Shot l, Shot r)
        {
            foreach (Man q in men)
            {
                int a = s.Actors.Count, i = s.Items.Count; bool ump = q.Team == 2; int c = (q.Team & 1) * 4; k.Body.Add(s, q, ump ? 0x101010 : Rgb(c + 1), Rgb(ump ? 10 : c + 2), ump ? 0x202024 : Rgb(c + 3)); if (!ump) Emblems.Wear(s, a, state, q.Team, Rgb(c + 1), Rgb(c + 3));
                Shot p = q.Pane == BatCam.Pane.Left ? l : q.Pane == BatCam.Pane.Right ? r : null; if (p == null) continue; for (; a < s.Actors.Count; a++) p.Actors.Add(s.Actors[a]); for (; i < s.Items.Count; i++) p.Items.Add(s.Items[i]);
            }
            if (Bullpens && s == main && men != nine.Men) { pens.Place(m.Park, Ballpark.Now as ParkModel); bool way = flight.On && flight.Frame > 0; pens.Name(roll); pens.Add(k.Body, s, state, way ? 1 + (Sight.FieldMan - 1) * flight.Way : look == Look.Bat ? 1 : Sight.FieldMan, (int)(frames % 1000000)); }
        }

        // The near hitting view shows nothing of the park. So in every park but the cartridge's own, when a new man comes up, it begins as the wide one and glides to its own place, before the first pitch can come.
        const int Holds = 34, Glides = 28; int opened = 999; string upNow = ""; double wallOn; readonly Shot wallShot = new Shot();       // opened: frames since a new man came up; wallOn: how much of the scoreboard on the wall the left window shows
        /// <summary>How near the hitting camera is: 0 the wide view, 1 the near one.</summary>
        double Nearness { get { if (app.Cfg.Int("batcam", 0) != 1) return 0; double t = Math.Max(0, Math.Min(1, (opened - Holds) / (double)Glides)); return t * t * (3 - 2 * t); } }
        double[] Rect() { double n = Nearness; double[] a = Sight.BatRect(aspect, n >= 1); if (n <= 0 || n >= 1) return a; double[] b = Sight.BatRect(aspect, true); for (int i = 0; i < 4; i++) a[i] += (b[i] - a[i]) * n; return a; }
        /// <summary>Once per frame of the hitting view. The left window goes away where the wide view shows the scoreboard behind it; in the near view it shows that scoreboard. Only while nobody is on second or third.</summary>
        bool Opening()
        {
            if (since == 0) { string who = state.Half + "." + state.BatterNo; opened = m.Park != null && who != upNow ? 0 : 999; upNow = who; } else if (opened < 999) opened += m.Ram[0x22] == 8 || m.Ram[0x22] == 9 ? 6 : 1;
            bool fen = m.Park is FenwayGround, empty = m.Park != null && !state.On[1] && !state.On[2]; if (empty) foreach (Man q in moves.Now) if (q.Kind == SpriteKind.Runner && q.Pane == BatCam.Pane.Left) empty = false; bool near = app.Cfg.Int("batcam", 0) == 1; double want = fen && empty && near ? 1 : 0; wallOn = since == 0 ? want : Math.Max(0, Math.Min(1, wallOn + Math.Max(-.08, Math.Min(.06, want - wallOn))));
            bool away = empty && (fen && !near || near && opened < Holds + Glides / 2); if (since == 0) veil[0] = away ? 1 : 0; return away;
        }

        void Batting(Kit3 k, int w, int h, bool live)
        {
            double[] q = Rect(); Lens l = Sight.Batting(q[0], q[1], q[2], q[3]); if (live) { Begin(main, l, 0, 0, w, h); for (int i = 0; i < 2; i++) { float x, y, pw, ph; WindowAt(i, w, h, out x, out y, out pw, out ph); Shot p = i == 0 ? left : right; Begin(p, WindowLens(i, pw, ph), x, y, pw, ph); } k.Park.Add(main, state); Base(k, left); Base(k, right); if (wallOn > 0) { Begin(wallShot, FenwayPark.WallLens(left.W / left.H), left.X, left.Y, left.W, left.H); Base(k, wallShot); } People(k, main, moves.Now, left, right); People(k, main, nine.Men, null, null); fixedItems = main.Items.Count; }
            else
            {
                main.Lens = l; main.W = w; main.H = h; main.Puffs.Clear(); if (main.Items.Count > fixedItems) main.Items.RemoveRange(fixedItems, main.Items.Count - fixedItems);
                // The console is black for a moment after the bat has met the ball: the men finish their movement.
                if (moves.Coasting) { main.Actors.Clear(); left.Actors.Clear(); right.Actors.Clear(); People(k, main, moves.Now, left, right); People(k, main, nine.Men, null, null); }
            } fx.Add(main, moves.Now); k.Draw.Draw(main, w, h);
        }
        int fixedItems;

        /// <summary>After a hit: the camera is on its way from the hitting view to the field view, and so is everybody.</summary>
        void Flying(Kit3 k, int w, int h)
        {
            double[] q = Rect(); double front; Lens l = Flight.Between(Sight.Batting(q[0], q[1], q[2], q[3]), FieldLens(aspect, 0, 0), flight.Way, out front); Begin(main, l, 0, 0, w, h); k.Park.Add(main, state); People(k, main, flight.Men, null, null); flight.Bat(main, k.Body);
            if (flight.Old > 0) for (int i = 0; i < 2; i++) { float x, y, pw, ph; WindowAt(i, w, h, out x, out y, out pw, out ph); Shot p = i == 0 ? left : right; Begin(p, WindowLens(i, pw, ph), x, y, pw, ph); Base(k, p); People(k, p, flight.Windows[i], null, null); }
            fixedItems = main.Items.Count; fx.Front = front; fx.Add(main, flight.Men); fx.Front = 0; k.Draw.Draw(main, w, h);
        }
        void Base(Kit3 k, Shot s) { k.Park.Add(s, state); for (int i = s.Items.Count - 1; i >= 0; i--) if (s.Items[i].Model.Many > 0) s.Items.RemoveAt(i); }

        /// <summary>Place of a base window in a picture of w x h pixels: side 0 third base (left), 1 first base (right). For the score display, which must leave it free.</summary>
        public static void WindowAt(int side, int w, int h, out float x, out float y, out float pw, out float ph)
        {
            float u = Math.Min(h, w * .72f); ph = (float)Math.Round(u * .262f); pw = (float)Math.Round(Math.Min(ph * 1.30f, w * .30f)); float gap = (float)Math.Round(u * .022f); x = side == 0 ? gap : w - gap - pw; y = gap;
        }
        static Lens WindowLens(int side, float pw, float ph) { return Sight.Window(side == 0 ? BatCam.Pane.Left : BatCam.Pane.Right, pw / ph); }
        readonly double[] veil = new double[2];       // how far each window has faded away: 0 there, 1 gone
        /// <summary>A runner who steals leaves his window long before the pitch is over. Then the empty window goes away softly, so that he can be seen in the big picture behind it; it comes back when he does.</summary>
        void Uncover(bool live)
        {
            if (look != Look.Bat && !flight.On) { veil[0] = veil[1] = 0; return; } if (!live) return; bool open = Opening();
            for (int i = 0; i < 2; i++)
            {
                bool away = i == 0 && open; double a, b; Lens l = WindowLens(i, 1.3f, 1); foreach (Man q in moves.Now) if (q.Kind == SpriteKind.Runner && q.Pane == (i == 0 ? BatCam.Pane.Left : BatCam.Pane.Right) && (!Sight.ToScreen(l, q.At + new Vec(0, 3, 0), 1.3, 1, out a, out b) || a < 0 || a > 1.3 || b < 0 || b > 1)) away = true;
                veil[i] = Math.Max(0, Math.Min(1, veil[i] + (away ? .08 : -.05)));
            }
        }
        void Windows(Kit3 k, int w, int h)
        {
            for (int i = 0; i < 2; i++)
            {
                Shot p = i == 0 ? left : right; float x, y, pw, ph; WindowAt(i, w, h, out x, out y, out pw, out ph); p.X = x; p.Y = y; p.W = pw; p.H = ph; p.Lens = WindowLens(i, pw, ph); p.Round = ph * .085f; p.Frame = Math.Max(1.5f, h / 360f); p.FrameRgb = 0xF6F1E2; p.Alpha = (flight.On ? flight.Old : 1) * (float)(1 - veil[i] * veil[i] * (3 - 2 * veil[i]));
                k.Over.Box(w, h, x, y + ph * .02f, pw, ph, p.Round, ph * .07f, 0x000000, .42f * p.Alpha); if (i == 1 || wallOn < 1) k.Draw.Draw(p, w, h); if (i == 0 && wallOn > 0) { Shot b = wallShot; b.X = x; b.Y = y; b.W = pw; b.H = ph; b.Lens = FenwayPark.WallLens(pw / ph); b.Round = p.Round; b.Frame = p.Frame; b.FrameRgb = p.FrameRgb; b.Alpha = (float)(p.Alpha * wallOn); k.Draw.Draw(b, w, h); }
            }
        }

        void Field(Kit3 k, int w, int h, bool live)
        {
            if (lens == null) { camOn = false; Follow(); } lens = FieldLens(aspect, 0, 0); Lens l = lens; if (fx.Boom > .05) { double z = fx.Boom * .35; l = FieldLens(aspect, Math.Sin(frames * 1.9) * z, Math.Sin(frames * 2.7 + 1) * z); }
            if (live) { Begin(main, l, 0, 0, w, h); k.Park.Add(main, state); main.SunLevel *= 1 - .45f * (float)dusk; main.SkyLevel *= 1 - .30f * (float)dusk; People(k, main, moves.Now, null, null); flight.Bat(main, k.Body); fixedItems = main.Items.Count; }
            else { main.Lens = l; main.W = w; main.H = h; main.Puffs.Clear(); if (main.Items.Count > fixedItems) main.Items.RemoveRange(fixedItems, main.Items.Count - fixedItems); if (moves.Homing) { main.Actors.Clear(); People(k, main, moves.Now, null, null); flight.Bat(main, k.Body); } } fx.Add(main, moves.Now); k.Draw.Draw(main, w, h);
        }

        /// <summary>Between the innings: slowly closer to the stadium's scoreboard.</summary>
        void Board(Kit3 k, int w, int h)
        {
            double t = Math.Min(1, since / 420.0), e = t * t * (3 - 2 * t), bw = Math.Max(k.BoardW, k.BoardH * 1.2); Vec b = k.BoardAt; double tan = .30, dist = Math.Max(k.BoardH * 1.12 / tan, bw * .72 / (tan * aspect)) * (1.32 - .22 * e), room = b.Z + 60; if (dist > room) { tan *= dist / room; dist = room; } Vec eye = b + new Vec(-26 + 20 * e, -b.Y * .42, -dist), to = b + new Vec(0, -k.BoardH * .24, 0);
            Begin(main, Ballpark.Now != null ? Ballpark.Now.BoardLens(e, aspect) : (m.Park is FenwayGround) ? FenwayPark.BoardLens(e, aspect) : k.BoardLook != null ? k.BoardLook : Sight.From(eye, to, tan, aspect, new Vec(0, 0, b.Z - 40), 130), 0, 0, w, h); k.Park.Add(main, state); fx.Add(main, none); k.Draw.Draw(main, w, h);
        }
        static readonly List<Man> none = new List<Man>();

        /// <summary>The cartridge's own title, team choice and menus: its picture, whole and crisp, in front of the quiet stadium.</summary>
        void Stage(Kit3 k, int w, int h)
        {
            double t = frames / 60.0 * .06; Vec eye = new Vec(Math.Sin(t) * 46, 30 + Math.Sin(t * .7) * 5, -34); Begin(main, Sight.From(eye, new Vec(Math.Sin(t) * -30, 14, 240), .34, aspect, new Vec(0, 0, 60), 150), 0, 0, w, h); k.Park.Add(main, state); k.Draw.Draw(main, w, h); k.Over.Fill(w, h, 0x0A1024, .58f);
        }
        void Console(Kit3 k, int w, int h)
        {
            double ar = app.Cfg.Bool("square", false) ? 256 / 224.0 : 4 / 3.0; float[] b = Canvas.Fit(w, h, 224 * ar / .86, 224 / .86); float bw = b[2] * .86f, bh = b[3] * .86f, x = (float)Math.Round((w - bw) / 2), y = (float)Math.Round((h - bh) / 2), f = Math.Max(2, h / 270f);
            k.Over.Box(w, h, x - f, y - f + bh * .012f, bw + 2 * f, bh + 2 * f, f * 2, bh * .05f, 0x000000, .6f); k.Over.Box(w, h, x - f, y - f, bw + 2 * f, bh + 2 * f, f, 1, 0xF6F1E2, 1); app.NesPicture(m.Ppu); Gl.glDisable(Gl.BLEND); app.Ui.Crop(app.NesTex, x, y, bw, bh, w, h, 256, 240, 0, 8 / 240f, 1, 232 / 240f, 0);
        }

        /// <summary>For tests: the lens of the main picture, and the field camera error against the console.</summary>
        public Lens TestLens { get { return main.Lens; } } public Fx TestFx { get { return fx; } } public List<Man> TestMen { get { return moves.Now; } } public double TestCamX { get { return camX; } } public double TestCamY { get { return camY; } } public string TestLook { get { return look + (dark > 0 ? " held " + dark : ""); } }
    }

    /// <summary>
    /// The fielding side in the hitting view. The console's narrow panel never showed them and keeps no figures for them, so they wait at the places where the cartridge puts them when the ball is hit.
    /// They are scenery of the main picture only and never appear in the base windows.
    /// </summary>
    sealed class Defence
    {
        static readonly int[] Place = { 480, 160, 432, 216, 288, 160, 336, 216, 208, 280, 384, 336, 560, 280, 512, 136, 256, 136 };       // first, second, third, short, left, centre, right; umpires at first and third (the one at second would stand right behind the pitcher's hand)
        public readonly List<Man> Men = new List<Man>(); readonly Man[] all = new Man[Place.Length / 2]; double ready, back; int n; bool was; readonly double[] tap = new double[4];       // tap: how much of the knock into the glove each infielder shows
        public Defence() { for (int i = 0; i < all.Length; i++) { Man a = all[i] = new Man(); a.Kind = i < 7 ? SpriteKind.Fielder : SpriteKind.Umpire; a.Obj = -1; a.Sub = i; a.Team = i < 7 ? 1 : 2; a.Glove = i < 7; a.At = At(i); a.Yaw = Math.Atan2(-a.At.X, -a.At.Z) * 180 / Math.PI; Men.Add(a); } }
        int turn; public void Name(Roll r) { if (turn == r.Turn) return; turn = r.Turn; for (int i = 0; i < 7; i++) all[i].Who = r.Fielder(Roll.Order[i]); }
        static Vec At(int i) { return Sight.FromField(Place[i * 2], i == 4 && Ballpark.Fen ? 262 : Place[i * 2 + 1], 0); }       // 262: Fenway.Open moves the left fielder in from the wall
        public void Step(bool on, bool pitch, bool holdFirst)
        {
            if (!on) { ready = 0; was = false; return; } n++; ready = Math.Max(0, Math.Min(1, ready + (pitch ? .06 : -.03))); double e = ready * ready * (3 - 2 * ready);
            // The first baseman's place lies on the runner's way to second: with a man on first he plays five feet behind it.
            if (!was) { all[4].At = At(4); foreach (Man a in all) a.Worn = new Worn(); }
            double want = holdFirst ? 5 : 0; back = was ? back + Math.Max(-.12, Math.Min(.12, want - back)) : want; was = true; all[0].At = At(0) + new Vec(.70711, 0, .70711) * back;
            for (int i = 0; i < all.Length; i++) { all[i].Pose = Wait(i, e, pitch); all[i].Tick = n; }
        }
        /// <summary>A man who waits: he breathes, moves his weight from one foot to the other and looks about; an infielder knocks his fist into the glove now and then. e: 0 between the pitches, 1 while the ball is on its way.</summary>
        Pose Wait(int i, double e, bool pitch)
        {
            bool ump = i >= 7, far = i >= 4 && !ump; Pose p = Pose.Mix(ump ? Poses.Judge : Poses.Stand, ump ? Poses.Eye : far ? Poses.Easy : Poses.Ready, (ump || far ? 0 : .35) + (ump || far ? 1 : .65) * e); double calm = 1 - .7 * e, s = Math.Sin(n * .035 + i * 1.7) * calm, b = Math.Sin(n * .07 + i);
            p.Hip.X += (float)(s * .07); p.HipRoll += s * 1.3; p.ChestRoll -= s * 1.2; p.ChestPitch += b * 1.1; p.Hip.Y += (float)(b * .02); Vec sway = new Vec(s * .06, b * .03, 0), swing = new Vec(0, 0, Math.Sin(n * .043 + i * 2.3) * .05 * calm); p.HandL = p.HandL + sway + swing; p.HandR = p.HandR + sway - swing;
            if (!ump && !far)
            {   // never two of them at the same time; when the pitch begins he lets it be
                int own = n + 100 + i * Idle.Every / 4, turn = own / Idle.Every, times = 2 + (turn + i) % 2; double c = own % Idle.Every - (turn * 5 + i * 3) % 8 * 18; if (c <= 0 || c >= Idle.KnockLong(times)) tap[i] = pitch ? 0 : 1; else { if (pitch || tap[i] < 1) tap[i] = Math.Max(0, tap[i] - .055); Idle.Knock(p, c, times, tap[i] * tap[i] * (3 - 2 * tap[i])); }
            }
            double look = Math.Sin(n * .013 + i * 2.1); p.HeadYaw += look * look * look * 16 * calm + s * 3; p.Eyes = (n + i * 37) % 190 < 6 ? 0 : 1; return p;
        }
    }

    /// <summary>Flat things over the finished picture: darkening, soft corners, rounded boxes and their shadows.</summary>
    sealed class Overlay
    {
        readonly App app; readonly Gl.Mesh full = new Gl.Mesh(2); readonly Gl.Shader sh;
        public Overlay(App a)
        {
            app = a; full.Upload(new float[] { -1, -1, 3, -1, -1, 3 }, 6, false); sh = new Gl.Shader("overlay", "in vec2 p; void main(){ gl_Position=vec4(p,0,1); }",
                "uniform vec2 win; uniform vec4 box,c; uniform vec2 rs; uniform float kind; out vec4 o; void main(){ vec2 f=vec2(gl_FragCoord.x,win.y-gl_FragCoord.y); if(kind<.5){ o=c; return; } if(kind<1.5){ vec2 q=(f/win-.5)*vec2(1.25,1.); o=vec4(c.rgb,c.a*smoothstep(.40,.95,length(q))); return; } vec2 b=box.zw*.5,p=f-box.xy-b,d=abs(p)-b+rs.x; float e=length(max(d,0.))+min(max(d.x,d.y),0.)-rs.x; float a=clamp(.5-e/rs.y,0.,1.); o=vec4(c.rgb,c.a*a*a*(3.-2.*a)); }", "p");
        }
        void Go(int w, int h, float kind, float x, float y, float bw, float bh, float round, float soft, int rgb, float a)
        {
            app.BindOut(w, h); Gl.glDisable(Gl.DEPTH_TEST); Gl.glEnable(Gl.BLEND); Gl.glBlendFunc(Gl.SRC_ALPHA, Gl.ONE_MINUS_SRC_ALPHA); sh.Use().Set("win", (float)w, (float)h).Set("kind", kind).Set("box", x, y, bw, bh).Set("rs", round, Math.Max(1, soft)).Set("c", (rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a); full.Draw(); Gl.glDisable(Gl.BLEND);
        }
        public void Fill(int w, int h, int rgb, float a) { Go(w, h, 0, 0, 0, 0, 0, 0, 1, rgb, a); }
        public void Vignette(int w, int h, float a) { Go(w, h, 1, 0, 0, 0, 0, 0, 1, 0x081018, a); }
        /// <summary>Rounded box; soft: width in pixels over which its edge fades (a shadow when large).</summary>
        public void Box(int w, int h, float x, float y, float bw, float bh, float round, float soft, int rgb, float a) { Go(w, h, 2, x, y, bw, bh, round, soft, rgb, a); }
    }

    /// <summary>The parts of the modern view that all games share; made when first needed.</summary>
    sealed class Kit3
    {
        public readonly Render Draw; public readonly Body Body; public readonly Ballpark Park; public readonly Hud Hud; public readonly Overlay Over;
        /// <summary>The stadium's scoreboard: middle, width and height in feet (from the ballpark when it says so).</summary>
        public readonly Vec BoardAt = new Vec(0, 53, 331); public readonly double BoardW = 73, BoardH = 32; public readonly Lens BoardLook;
        public Kit3(App a)
        {
            Draw = new Render(a); Body = new Body(Draw); Park = new Ballpark(Draw); Hud = new Hud(a); Hud.Warm(); Over = new Overlay(a); object v;
            if ((v = Ask("BoardAt")) is Vec) BoardAt = (Vec)v; v = Ask("BoardW"); if (v is float || v is double || v is int) BoardW = Convert.ToDouble(v); v = Ask("BoardH"); if (v is float || v is double || v is int) BoardH = Convert.ToDouble(v); BoardLook = Ask("BoardLook") as Lens;
        }
        object Ask(string name) { const BindingFlags f = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance; Type t = typeof(Ballpark); FieldInfo i = t.GetField(name, f); if (i != null) return i.GetValue(i.IsStatic ? null : Park); PropertyInfo p = t.GetProperty(name, f); return p == null ? null : p.GetValue(Park, null); }
    }
}

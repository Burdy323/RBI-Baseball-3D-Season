using System;

namespace RbiSeason.App
{
    /// <summary>
    /// The score display of the modern view. It keeps the order of the cartridge's own picture: score, count and batter stand on the side of the team at bat
    /// (visitors left, home side right), the pitcher opposite, calls and pitch speed in the middle at the place where the console writes them, and the change
    /// lists open on their own side over the score. Everything is measured in parts of the picture's height. Movements count console frames and only decorate:
    /// a new number or word is there in the first picture.
    /// </summary>
    sealed class Hud
    {
        const uint White = 0xFFFFFFFF, Soft = 0xFFA9B8D6, Gold = 0xFFFFC93C, Green = 0xFF4BD67F, Yellow = 0xFFFFCB37, Red = 0xFFFF5C4D, Ground = 0xF4131D36, Deep = 0xF40A1021, Line = 0x26FFFFFF;
        readonly App app; Pen pen; float h, u, w; GameState now; int frame;

        public Hud(App a) { app = a; }
        /// <summary>Is the ball, a fielder or a runner behind this part of the picture? Then the panel there turns glassy, so that nobody is lost behind it.</summary>
        public Func<float, float, float, float, bool> Busy; public bool Still;
        /// <summary>Strength of the whole display, for soft changes.</summary>
        public float Fade = 1; float stripA = 1, tallyA = 1; int fadeAt;
        float Glass(ref float a, float x, float y, float pw, float ph) { if (Still) return a; float want = Busy != null && Busy(x, y, pw, ph) ? .28f : 1, step = Math.Max(0, Math.Min(8, frame - fadeAt)) * .09f; a = a < want ? Math.Min(want, a + step) : Math.Max(want, a - step); return a; }
        /// <summary>Rectangles in the last picture (two triangles each).</summary>
        public int Quads { get { return pen == null ? 0 : pen.Quads; } }

        /// <summary>A word that comes and goes: remembers since when it is there, or since when it is gone.</summary>
        struct Cue
        {
            public string Text; public int From, Gone; public bool On;
            public void Set(string s, int frame) { bool on = !string.IsNullOrEmpty(s); if (on && (!On || !(s == Text))) { Text = s; From = frame; } if (!on && On) Gone = frame; On = on; }
            public float In(int frame, int n) { return Math.Max(0, Math.Min(1, (frame - From + 1) / (float)n)); }
            public float Out(int frame, int n) { return On ? 1 : Text == null ? 0 : Math.Max(0, 1 - (frame - Gone) / (float)n); }
        }
        Cue call, speed, batter, pitcher, scene; readonly int[] runs = new int[2], runAt = new int[2], count = new int[3], countAt = new int[3]; readonly string[] digits = new string[200]; string score = "", scoreKey = ""; BatView.Scene stood; int menuAt = -1, menuFrom, menuRows; string head = ""; int headKey = -1;

        /// <summary>Lays score, count, names, calls and the cartridge's change lists over the finished picture (w x h pixels), as g.Scene and the values ask for.</summary>
        public void Draw(GameState g, int width, int height)
        {
            if (pen == null) pen = new Pen(); w = width; h = height; u = Math.Min(h, w * .77f); frame = g.Frame; if (g != now) { now = g; menuAt = -1; menuRows = menuFrom = 0; fadeAt = frame; stripA = tallyA = 1; call = speed = batter = pitcher = scene = new Cue(); for (int t = 0; t < 2; t++) { runs[t] = g.Runs[t]; runAt[t] = -999; } for (int i = 0; i < 3; i++) countAt[i] = -999; stood = BatView.Scene.Other; }
            BatView.Scene s = g.Scene == BatView.Scene.Dark && g.DarkFor < 40 ? g.Lit : g.Scene; if (s != stood) { stood = s; scene.From = frame < 2 ? -99 : frame; if (s != BatView.Scene.Batting) speed = new Cue(); call = new Cue(); } if (s != BatView.Scene.Batting && s != BatView.Scene.Field && s != BatView.Scene.Board) return;
            call.Set(g.Call, frame); speed.Set(g.Speed, frame); batter.Set(g.Batter, frame); pitcher.Set(g.Pitcher, frame); for (int t = 0; t < 2; t++) if (g.Runs[t] != runs[t]) { if (g.Runs[t] > runs[t]) runAt[t] = frame; runs[t] = g.Runs[t]; }
            Lamp(0, g.Balls); Lamp(1, g.Strikes); Lamp(2, g.Outs); pen.Begin(width, height); pen.Whole = Fade; float come = scene.In(frame, 6); pen.Alpha = .35f + .65f * come;
            if (s == BatView.Scene.Batting) Batting(g, come); else if (s == BatView.Scene.Field) Field(g, come); else Board(g, come); pen.End(); Emblems.Show(width, height);
        }
        void Lamp(int i, int n) { if (n > count[i]) countAt[i] = frame; count[i] = n; }

        // ------------------------------------------------------------------ parts

        static uint Rgb(int c) { return 0xFF000000 | (uint)c; }
        static float Light(int c) { return ((c >> 16 & 255) * .30f + (c >> 8 & 255) * .59f + (c & 255) * .11f) / 255; }
        /// <summary>Lettering on a team's colour: its other colour when that can be read, otherwise white or black.</summary>
        static uint Ink(int ground, int other) { float a = Light(ground), b = Light(other); return Math.Abs(a - b) > .42f ? Rgb(other) : a > .55f ? 0xFF10141E : White; }
        static uint Shaded(uint c, float k) { return c & 0xFF000000 | (uint)Math.Min(255, (c >> 16 & 255) * k) << 16 | (uint)Math.Min(255, (c >> 8 & 255) * k) << 8 | (uint)Math.Min(255, (c & 255) * k); }
        string Num(int n) { if (n < 0 || n >= digits.Length) return n.ToString(); return digits[n] ?? (digits[n] = n.ToString()); }
        static float Ease(float t) { return 1 - (1 - t) * (1 - t) * (1 - t); }

        void Panel(float x, float y, float pw, float ph) { float r = u * .011f; pen.Shade(x, y + u * .004f, pw, ph, r, u * .022f, 0x70000000); pen.Grad(x, y, pw, ph, r, Ground, Deep); pen.Box(x + r, y, pw - 2 * r, Math.Max(1, u * .0013f), 0, 0x40FFFFFF); }

        /// <summary>A field in the team's first colour with a stripe of the second along one edge. A dark colour gets a fine light rim so that it stands off the panel.</summary>
        void Team(GameState g, int t, float x, float y, float pw, float ph, float r, bool stripeRight)
        {
            uint a = Rgb(g.Rgb1[t]), b = Rgb(g.Rgb2[t]); float e = Math.Max(1, u * .0015f), s = u * .0065f; if (Light(g.Rgb1[t]) < .16f) pen.Box(x - e, y - e, pw + 2 * e, ph + 2 * e, r + e, 0x60FFFFFF);
            pen.Grad(x, y, pw, ph, r, b, Shaded(b, .82f)); pen.Grad(stripeRight ? x : x + s, y, pw - s, ph, r, Shaded(a, 1.06f), Shaded(a, .84f)); if (r > 0) pen.Grad(stripeRight ? x + pw - s - r : x + s, y, r, ph, 0, Shaded(a, 1.06f), Shaded(a, .84f));
        }

        void Lamps(float x, float y, float step, float r, int n, int max, uint c, int at) { for (int i = 0; i < Math.Max(n, max); i++) { float cx = x + i * step; if (i < n) { float k = i == n - 1 ? Math.Max(0, 1 - (frame - at) / 10f) : 0; pen.Glow(cx, y, r * (1.2f + k * .8f), r * (1.3f + k * 2), Pen.Fade(c, .45f + .4f * k)); pen.Dot(cx, y, r * (1 + .25f * k), c); pen.Glow(cx - r * .25f, y - r * .3f, r * .25f, r * .7f, 0x90FFFFFF); } else { pen.Dot(cx, y, r, 0x3CFFFFFF); pen.Dot(cx, y, r - Math.Max(1, u * .0016f), 0xFF0B1226); } } }

        /// <summary>Three bases seen from home plate; those with a runner on them are lit; men between two bases are not shown.</summary>
        void Bases(GameState g, float cx, float cy, float size, float gap) { for (int i = 0; i < 3; i++) { float bx = cx + (i == 0 ? gap : i == 2 ? -gap : 0), by = cy + (i == 1 ? -gap * .5f : gap * .5f); if (g.On[i]) { pen.Glow(bx, by, size * .5f, size * .9f, 0x70FFC93C); pen.Turned(bx, by, size, size * .12f, 45, Gold); } else { pen.Turned(bx, by, size, size * .12f, 45, 0x66FFFFFF); pen.Turned(bx, by, size - Math.Max(2, u * .0042f), size * .08f, 45, 0xFF101930); } } }

        static string Th(int n) { return n % 100 >= 11 && n % 100 <= 13 ? "TH" : n % 10 == 1 ? "ST" : n % 10 == 2 ? "ND" : n % 10 == 3 ? "RD" : "TH"; }
        float Inning(GameState g, float x, float y, float size) { float a = pen.Text(g.Half == 0 ? UpS : DownS, x, y, size, Face.Text, Gold, 0); a += size * .25f; a += pen.Text(g.Half == 0 ? "TOP " : "BOT ", x + a, y, size, Face.Text, White, 0); a += pen.Text(Num(g.Inning), x + a, y, size, Face.Text, White, 0); return a; }
        static readonly string UpS = Pen.Up.ToString(), DownS = Pen.Down.ToString(), RightS = Pen.Right.ToString();

        // ------------------------------------------------------------------ batting view

        /// <summary>Outer margin, width and lower edge of the runners' windows of the stage; the panels below keep their edges.</summary>
        /// <summary>Prepares the lettering, so that the first pitch does not have to wait for it.</summary>
        public void Warm() { if (pen == null) pen = new Pen(); }
        void Edges(out float m, out float cw, out float y) { float top, ph; Modern.WindowAt(0, (int)w, (int)h, out m, out top, out cw, out ph); y = top + ph + m; }

        void Batting(GameState g, float come)
        {
            float m, cw, y; Edges(out m, out cw, out y); bool left = g.Half == 0; float slide = (1 - Ease(come)) * u * .03f, x = left ? m - slide : w - m - cw + slide; bool menu = g.Menu.Length > 0; bool covered = menu && (g.MenuSide == 0) == left;
            if (!covered) { Panel(x, y, cw, u * .2445f); pen.Box(x + u * .013f, y + u * .137f, cw - u * .026f, Math.Max(1, u * .0014f), 0, Line); Score(g, x, y, cw); Count(g, x, y + u * .138f, cw); }
            Card(g, g.Half, left, slide, batter, g.BatterNo > 0 ? Num(g.BatterNo) : "", g.Batter, g.BatterFirst, g.BatterPos, "AVG", g.BatterAvg, "HR", g.BatterHr, g.BatterMarks); Card(g, 1 - g.Half, !left, slide, pitcher, "P", g.Pitcher, g.PitcherFirst, -1, "ERA", g.PitcherEra, null, null, g.PitcherMarks);
            if (menu) List(g); else { menuAt = -1; menuRows = 0; }
            float mid = w / 2, vis = speed.Out(frame, 8); if (vis > 0 && !(call.On && call.Text.IndexOf('-') > 0)) { pen.Alpha = vis * (.5f + .5f * speed.In(frame, 4)); Mph(speed.Text, mid, h * .532f); }
            Word(call, mid, h * .600f, u * .052f); pen.Alpha = 1;
        }

        void Score(GameState g, float x, float y, float cw)
        {
            float hh = u * .036f, rh = u * .046f, ph = hh + rh * 2 + u * .008f; Inning(g, x + u * .013f, y + hh * .52f, u * .0155f);
            for (int t = 0; t < 2; t++)
            {
                float ry = y + hh + t * rh, my = ry + rh / 2, mark = Emblems.On(g, 0) || Emblems.On(g, 1) ? u * .046f : 0, chip = u * .086f + mark; bool bats = t == g.Half; float e = u * .0025f; if (bats) pen.Side(x + u * .007f, ry + e, cw - u * .014f, rh - 2 * e, u * .006f, 0x40FFFFFF, 0x16FFFFFF);
                Team(g, t, x + u * .007f, ry + e, chip, rh - 2 * e, u * .006f, true); Emblems.Put(g, t, x + u * .0095f + mark / 2, my, u * .0345f, pen.Alpha * Fade); pen.Fit(g.Club[t], x + u * .007f + mark * .96f + (chip - mark - u * .0065f) / 2, my, u * .0205f, Face.Heavy, Ink(g.Rgb1[t], g.Rgb2[t]), 1, chip - mark - u * .018f);
                pen.Fit(g.Nick[t], x + chip + u * .018f, my, u * .0145f, Face.Narrow, bats ? White : Soft, 0, cw - chip - u * .085f); Runs(t, g.Runs[t], x + cw - u * .036f, my, u * .026f);
            }
        }
        /// <summary>Runs; a new one glows gold for half a second.</summary>
        void Runs(int t, int n, float cx, float y, float size) { float k = Math.Max(0, 1 - (frame - runAt[t]) / 40f); if (k > 0) pen.Glow(cx, y, size * .8f, size * 2.2f, Pen.Fade(Gold, .65f * k)); pen.Text(Num(n), cx, y, size * (1 + .25f * k * k), Face.Heavy, Pen.Mix(White, Gold, k), 1); }

        void Count(GameState g, float x, float y, float cw)
        {
            float rh = u * .0315f, ph = rh * 3 + u * .012f; float ty = y + u * .006f + rh / 2, lx = x + u * .02f, r = u * .0098f, step = u * .0275f;
            for (int i = 0; i < 3; i++) { uint c = i == 0 ? Green : i == 1 ? Yellow : Red; pen.Text(i == 0 ? "B" : i == 1 ? "S" : "O", lx + u * .006f, ty + i * rh, u * .0165f, Face.Heavy, White, 1); Lamps(lx + u * .034f, ty + i * rh, step, r, i == 0 ? g.Balls : i == 1 ? g.Strikes : g.Outs, i == 0 ? 3 : 2, c, countAt[i]); }
            pen.Box(x + cw * .53f, y + ph * .16f, Math.Max(1, u * .0014f), ph * .68f, 0, Line); Bases(g, x + cw * .77f, y + ph * .51f, u * .0285f, u * .0275f);
        }

        /// <summary>Name plate at the foot of the picture: number field at the outer edge, names and figures beside it.</summary>
        void Card(GameState g, int team, bool left, float slide, Cue who, string tag, string last, string first, int pos, string l1, string v1, string l2, string v2, string[] marks)
        {
            if (!who.On) return; float m, wide, top; Edges(out m, out wide, out top); float cw = Math.Min(u * .37f, (w - h * .60f) / 2 - m), ch0 = u * .112f, ch = ch0 + (marks != null ? u * .027f : 0), block = u * .062f, fresh = (1 - Ease(who.In(frame, 8))) * u * .02f, x = left ? m - slide - fresh : w - m - cw + slide + fresh, y = h - m - ch; if (cw < wide) cw = wide; if (!left) x = w - m - cw + slide + fresh; int d = left ? 1 : -1; float r = u * .011f;
            Panel(x, y, cw, ch); Team(g, team, left ? x : x + cw - block, y, block, ch, r, left); float bx = (left ? x : x + cw) + d * (block - u * .0065f) / 2; pen.Text(tag, bx, y + ch * .5f, u * .036f, Face.Heavy, Ink(g.Rgb1[team], g.Rgb2[team]), 1);
            float tx = (left ? x + block : x + cw - block) + d * u * .014f, room = cw - block - u * .028f; int al = left ? 0 : 2; bool two = first != ""; float ly = two ? y + ch0 * .47f : y + ch0 * .34f;
            if (two) pen.Fit(first, tx, y + ch0 * .185f, u * .0135f, Face.Narrow, Soft, al, room * .75f); string p = pos >= 0 && pos < Places.Length ? Places[pos] : null; if (p != null && two) pen.Text(p, left ? x + cw - u * .014f : x + u * .014f, y + ch0 * .185f, u * .0135f, Face.Narrow, Gold, left ? 2 : 0);
            pen.Fit(last, tx, ly, u * .0265f, Face.Text, White, al, room); float fy = y + ch0 * .79f, s1 = u * .0125f, s2 = u * .0175f, g1 = u * .007f, g2 = u * .02f; if (marks != null) { float my = y + ch0 + u * .009f, at = left ? x + block + u * .014f : x + u * .014f, third = room / 3; for (int i = 0; i < 3; i++) { float q = at + i * third; q += pen.Text(marks[i], q, my + (s2 - s1) / 2, s1, Face.Narrow, Gold, 0) + g1; pen.Text(marks[i + 3], q, my, s2, Face.Text, White, 0); } }
            if (left) { if (v1 != "") { tx += pen.Text(l1, tx, fy + (s2 - s1) / 2, s1, Face.Narrow, Soft, 0) + g1; tx += pen.Text(v1, tx, fy, s2, Face.Text, White, 0) + g2; } if (!string.IsNullOrEmpty(v2)) { tx += pen.Text(l2, tx, fy + (s2 - s1) / 2, s1, Face.Narrow, Soft, 0) + g1; pen.Text(v2, tx, fy, s2, Face.Text, White, 0); } }
            else { if (!string.IsNullOrEmpty(v2)) { tx -= pen.Text(v2, tx, fy, s2, Face.Text, White, 2) + g1; tx -= pen.Text(l2, tx, fy + (s2 - s1) / 2, s1, Face.Narrow, Soft, 2) + g2; } if (v1 != "") { tx -= pen.Text(v1, tx, fy, s2, Face.Text, White, 2) + g1; pen.Text(l1, tx, fy + (s2 - s1) / 2, s1, Face.Narrow, Soft, 2); } }
        }
        static readonly string[] Places = { "P", "C", "1B", "2B", "3B", "SS", "LF", "CF", "RF", "DH" };

        void Mph(string s, float cx, float y)
        {
            float size = u * .026f, a = pen.Width(s, size, Face.Heavy), b = pen.Width("MPH", u * .0135f, Face.Narrow), pw = a + b + u * .04f, ph = u * .048f; Panel(cx - pw / 2, y - ph / 2, pw, ph); float x = cx - pw / 2 + u * .016f; pen.Text(s, x, y, size, Face.Heavy, White, 0); pen.Text("MPH", x + a + u * .008f, y + (size - u * .0135f) / 2, u * .0135f, Face.Narrow, Gold, 0);
        }

        /// <summary>The cartridge's list for a pinch hitter or a new pitcher: same side, same order, same cursor.</summary>
        void List(GameState g)
        {
            int n = g.Menu.Length; if (menuAt < 0 && menuRows == 0 || menuRows != n) menuFrom = frame; menuRows = n; menuAt = g.MenuAt; float t = Ease(Math.Min(1, (frame - menuFrom + 2) / 7f)); bool left = g.MenuSide == 0, arms = g.MenuTitle == "RELIEF"; int team = left ? 0 : 1;
            float m, cw, y; Edges(out m, out cw, out y); cw = Math.Min(u * .40f, w * .33f); float th = u * .052f, rh = u * .047f, ph = th + rh * n + u * .012f, x = left ? m : w - m - cw; x += (left ? -1 : 1) * (1 - t) * u * .04f; Panel(x, y, cw, ph); Team(g, team, x, y, cw, th, u * .011f, left); uint ink = Ink(g.Rgb1[team], g.Rgb2[team]);
            pen.Fit(arms ? "RELIEF PITCHER" : "PINCH HITTER", x + u * .018f, y + th / 2, u * .0185f, Face.Heavy, ink, 0, cw * .66f); pen.Text(g.Club[team], x + cw - u * .02f, y + th / 2, u * .0165f, Face.Heavy, ink, 2);
            for (int i = 0; i < n; i++)
            {
                float ry = y + th + u * .006f + i * rh, my = ry + rh / 2; bool on = i == g.MenuAt; float e = u * .002f; if (on) { pen.Side(x + u * .007f, ry + e, cw - u * .014f, rh - 2 * e, u * .007f, 0xFFFFD257, 0xFFFFB92B); float beat = (float)Math.Sin(frame * .16) * u * .0018f; pen.Text(RightS, x + u * .013f + beat, my, u * .017f, Face.Text, 0xFF1A1405, 0); }
                bool cancel = g.MenuNote[i] == ""; uint c = on ? 0xFF1A1405 : cancel ? Soft : White, c2 = on ? 0xFF4A3A10 : Soft; string tail = g.MenuTail(i); float tx = x + u * .037f, rx = x + cw - u * .018f, tw = 0; if (tail != "") tw = pen.Text(tail, rx, my, u * .014f, Face.Narrow, c2, 2) + u * .012f;
                if (!cancel) { float cx = rx - tw - u * .009f; pen.Text(g.MenuNote[i], cx, my, u * .0155f, Face.Heavy, on ? 0xFF1A1405 : Gold, 1); tw += u * .03f; } pen.Fit(g.Menu[i], tx, my, u * .019f, Face.Text, c, 0, rx - tw - tx);
            }
        }

        // ------------------------------------------------------------------ calls

        /// <summary>The words the cartridge writes. They spring in over five frames and fade over eight after the console has taken them away.</summary>
        void Word(Cue c, float x, float y, float size)
        {
            float a = c.Out(frame, 8); if (a <= 0) return; string s = c.Text; int age = frame - c.From; float t = Ease(Math.Min(1, (age + 1) / 6f)), k = 1.45f - .45f * t; uint top = White, low = 0xFFFFE08A, line = 0xFF14213F; GameState g = now;
            switch (s) { case "STRIKE": low = 0xFFFFC21F; line = 0xFF5A2C00; break; case "BALL": low = 0xFF8FF0B0; line = 0xFF0C5A30; break; case "OUT": low = 0xFFFFB4A6; line = 0xFFB3141F; break; case "WALK": low = 0xFFA8DBFF; line = 0xFF124A92; break; case "SAFE": low = 0xFFA6F5C2; line = 0xFF0B7A3E; break; case "FOUL": low = 0xFFFFC890; line = 0xFFA8480A; break; case "BEANBALL": low = 0xFFFF9C84; line = 0xFF7A1010; break; case "TIME": low = 0xFFD7E2F5; line = 0xFF22335C; break; case "HOMERUN": s = "HOME RUN!"; low = 0xFFFFC21F; break; }
            pen.Alpha = a * (.6f + .4f * t); pen.Zoom(x, y, k); pen.Slant = .14f; if (c.Text.Length > 2 && c.Text.IndexOf('-') > 0) { pen.Slant = 0; Tally(c.Text, x, y, size); } else pen.Word(s, x, y, size, Face.Heavy, top, low, line, size * .085f, 1); pen.Zoom(0, 0, 1); pen.Slant = 0; pen.Alpha = 1;
        }
        /// <summary>The score after runs, visitors first, between the colours of the two teams.</summary>
        void Tally(string s, float x, float y, float size)
        {
            GameState g = now; if (scoreKey != s) { scoreKey = s; score = s.Replace("-", "  -  "); } float cw = size * 2.1f, ch = size * 1.75f, tw = Math.Max(size * 3.1f, pen.Width(score, size, Face.Heavy) + size * .9f); if (call.From == frame) fadeAt = frame - 99; float glass = g.Scene == BatView.Scene.Field ? Glass(ref tallyA, x - tw / 2 - cw, y - ch / 2, tw + 2 * cw, ch) : 1, ink = pen.Alpha * (.7f + .3f * glass), back = pen.Alpha * glass; pen.Alpha = back; Panel(x - tw / 2 - cw, y - ch / 2, tw + 2 * cw, ch);
            for (int t = 0; t < 2; t++) { float cx = t == 0 ? x - tw / 2 - cw : x + tw / 2; pen.Alpha = back; Team(g, t, cx, y - ch / 2, cw, ch, u * .011f, t == 0); pen.Alpha = ink; pen.Fit(g.Club[t], cx + cw / 2 + (t == 0 ? -1 : 1) * u * .003f, y, size * .62f, Face.Heavy, Pen.Mix(White, Ink(g.Rgb1[t], g.Rgb2[t]), (glass - .28f) / .72f), 1, cw * .8f); } pen.Text(score, x, y, size, Face.Heavy, White, 1);
        }

        // ------------------------------------------------------------------ field view

        void Field(GameState g, float come)
        {
            float mark = Emblems.On(g, 0) || Emblems.On(g, 1) ? u * .046f : 0, x = h * .025f - (1 - Ease(come)) * u * .03f, y = h * .025f, ph = u * .054f, chip = u * .066f + mark, num = u * (Math.Max(g.Runs[0], g.Runs[1]) > 9 ? .058f : .044f), e = u * .006f, my = y + ph / 2, inn = u * (g.Inning > 9 ? .117f : .101f), outs = u * .084f, dia = u * .064f, pw = 2 * (chip + num) + inn + outs + dia + e, whole = pen.Alpha, glass = Glass(ref stripA, x, y, pw, ph), back = whole * glass, ink = whole * (.8f + .2f * glass); pen.Alpha = back; Panel(x, y, pw, ph); float cx = x + e;
            for (int t = 0; t < 2; t++) { pen.Alpha = back; Team(g, t, cx, y + e, chip, ph - 2 * e, u * .006f, true); pen.Alpha = ink; Emblems.Put(g, t, cx + u * .0025f + mark / 2, my, u * .0345f, whole * (.35f + .65f * (glass - .28f) / .72f) * Fade); pen.Fit(g.Club[t], cx + mark * .96f + (chip - mark - u * .0065f) / 2, my, u * .0185f, Face.Heavy, Pen.Mix(White, Ink(g.Rgb1[t], g.Rgb2[t]), (glass - .28f) / .72f), 1, chip - mark - u * .016f); if (t == g.Half) pen.Box(cx, y + ph - e + u * .0012f, chip, u * .0032f, u * .0016f, Gold); Runs(t, g.Runs[t], cx + chip + num * .48f, my, u * .024f); cx += chip + num; }
            pen.Box(cx, y + ph * .2f, Math.Max(1, u * .0014f), ph * .6f, 0, Line); Inning(g, cx + u * .010f, my, u * .0148f); cx += inn; pen.Box(cx, y + ph * .2f, Math.Max(1, u * .0014f), ph * .6f, 0, Line);
            pen.Text("O", cx + u * .014f, my, u * .0155f, Face.Heavy, White, 1); Lamps(cx + u * .034f, my, u * .0188f, u * .0072f, Math.Min(3, g.Outs), 2, Red, countAt[2]); cx += outs; Bases(g, cx + dia * .5f, my + u * .001f, u * .0185f, u * .0175f); pen.Alpha = whole;
            if (g.BigDiamond) Diamond(g, w / 2, h * .868f, u * .050f);
            bool homer = call.Text == "HOMERUN"; Word(call, w / 2, homer ? h * .64f : h * .165f, u * (homer ? .100f : .066f)); fadeAt = frame;
        }

        /// <summary>The base diamond at the foot of the picture, with every runner on his base or on one half of the way: the same twelve places as on the console. Its ground is see-through, since ball and fielders pass behind it.</summary>
        void Diamond(GameState g, float cx, float cy, float s)
        {
            float a = s * 1.45f; pen.Box(cx - a * 1.32f, cy - s * 1.38f, a * 2.64f, s * 2.76f, u * .011f, 0x500A1021); bx[1] = a; bx[3] = -a; by[0] = s; by[2] = -s; float th = Math.Max(1.5f, u * .0035f), len = (float)Math.Sqrt(a * a + s * s), ang = (float)(Math.Atan2(s, a) * 180 / Math.PI);
            for (int i = 0; i < 4; i++) { int j = (i + 1) & 3; float mx = (bx[i] + bx[j]) / 2, my = (by[i] + by[j]) / 2; Leg(cx + mx, cy + my, len, th, (bx[j] - bx[i]) * (by[j] - by[i]) > 0 ? ang : -ang); }
            for (int i = 0; i < 4; i++) { bool on = i > 0 && g.On[i - 1]; Kite(cx + bx[i], cy + by[i], s * .36f, on ? Gold : 0xFFE9EEF8); if (on) Man(cx + bx[i], cy + by[i], s * .2f); }
            for (int i = 0; i < 4; i++) if (g.Way[i] > 0) { int j = (i + 1) & 3; float t = g.Way[i] == 1 ? .34f : .67f; Man(cx + bx[i] + (bx[j] - bx[i]) * t, cy + by[i] + (by[j] - by[i]) * t, s * .2f); }
        }
        readonly float[] bx = new float[4], by = new float[4];      // home, first, second, third around the middle of the diamond
        void Leg(float x, float y, float len, float th, float turn) { pen.Bar(x, y, len, th * 2.4f, turn, 0x900A1021); pen.Bar(x, y, len, th, turn, 0xD8FFFFFF); }
        void Kite(float x, float y, float s, uint c) { pen.Turned(x, y, s + u * .006f, s * .2f, 45, 0xD00A1021); pen.Turned(x, y, s, s * .14f, 45, c); }
        void Man(float x, float y, float r) { pen.Dot(x, y, r + u * .0025f, 0xD00A1021); pen.Dot(x, y, r, White); pen.Dot(x, y, r * .76f, Red); }

        // ------------------------------------------------------------------ between innings

        /// <summary>Line score of the whole game over the table of the cartridge's own totals.</summary>
        void Board(GameState g, float come)
        {
            if (g.Finished) return; int played = Math.Max(g.Line[0].Length, g.Line[1].Length), cols = Math.Max(9, Math.Min(12, played)), first = Math.Max(0, played - cols); float mark = Emblems.On(g, 0) || Emblems.On(g, 1) ? .050f : 0, pw = Math.Min(w * .94f, u * (1.18f + mark + (cols - 9) * .062f)), k = pw / (u * (1.18f + mark + (cols - 9) * .062f)), v = u * k, th = v * .052f, lh = v * .034f, rh = v * .058f, gap = v * .014f, t2 = v * .03f, r2 = v * .036f, ph = th + lh + rh * 2 + gap + t2 + r2 * 2 + v * .014f;
            float x = (w - pw) / 2, y = h - h * .045f - ph + (1 - Ease(come)) * u * .03f; Panel(x, y, pw, ph); pen.Grad(x, y, pw, ph, u * .011f, 0xC0131D36, 0xC00A1021); int key = g.Inning * 4 + g.Half * 2 + (g.GameOver ? 1 : 0); if (key != headKey) { headKey = key; head = g.GameOver ? "GAME OVER" : g.Half == 1 ? "MIDDLE OF THE " + g.Inning + Th(g.Inning) : g.Inning <= 1 ? "PLAY BALL" : "END OF THE " + (g.Inning - 1) + Th(g.Inning - 1); }
            pen.Side(x + v * .007f, y + v * .007f, pw - v * .014f, th - v * .008f, v * .007f, 0x50FFFFFF, 0x14FFFFFF); pen.Text(head, x + v * .022f, y + th * .5f, v * .0195f, Face.Heavy, g.GameOver ? Gold : White, 0); if (g.Clock != "") { float cw = pen.Text(g.Clock, x + pw - v * .022f, y + th * .5f, v * .0175f, Face.Text, White, 2); pen.Text("TIME", x + pw - v * .03f - cw, y + th * .5f + v * .002f, v * .0125f, Face.Narrow, Soft, 2); }
            float name = v * (.30f + mark), rhe = v * .072f, right = x + pw - v * .014f, ix = x + name, iw = (right - rhe * 3 - v * .012f - ix) / cols, ly = y + th + lh * .55f, ty = y + th + lh; pen.Box(right - rhe * 3, ty - lh + v * .006f, rhe * 3, lh + rh * 2 - v * .008f, v * .007f, 0x1CFFFFFF);
            for (int i = 0; i < cols; i++) { int n = first + i + 1; bool next = !g.GameOver && n == g.Inning; pen.Text(Num(n), ix + iw * (i + .5f), ly, v * .0145f, Face.Narrow, next ? Gold : Soft, 1); } for (int i = 0; i < 3; i++) pen.Text(i == 0 ? "R" : i == 1 ? "H" : "E", right - rhe * (2.5f - i), ly, v * .0155f, Face.Heavy, i == 0 ? White : Soft, 1);
            for (int t = 0; t < 2; t++)
            {
                float ry = ty + t * rh, my = ry + rh / 2; bool won = g.GameOver && g.Runs[t] > g.Runs[1 - t]; pen.Box(x + v * .014f, ry, pw - v * .028f, Math.Max(1, v * .0013f), 0, Line); Team(g, t, x + v * .014f, ry + v * .007f, v * (.088f + mark), rh - v * .014f, v * .006f, true); Emblems.Put(g, t, x + v * (.0165f + mark / 2), my, v * .0385f, pen.Alpha * Fade); pen.Fit(g.Club[t], x + v * (.0545f + mark * .97f), my, v * .0215f, Face.Heavy, Ink(g.Rgb1[t], g.Rgb2[t]), 1, v * .07f); pen.Fit(g.Nick[t], x + v * (.115f + mark), my, v * .0185f, Face.Text, won ? Gold : White, 0, name - v * (.13f + mark));
                for (int i = 0; i < cols; i++) { int n = first + i; if (n >= g.Line[t].Length) continue; int q = g.Line[t][n]; pen.Text(q < 0 ? "X" : Num(q), ix + iw * (i + .5f), my, v * .021f, Face.Text, q > 0 ? White : 0xFFB9C5DE, 1); }
                pen.Text(Num(g.Runs[t]), right - rhe * 2.5f, my, v * .0265f, Face.Heavy, won ? Gold : White, 1); pen.Text(Num(g.Hits[t]), right - rhe * 1.5f, my, v * .021f, Face.Text, White, 1); pen.Text(Num(g.Errors[t]), right - rhe * .5f, my, v * .021f, Face.Text, White, 1);
            }
            float sy = ty + rh * 2 + gap, sx = x + v * .12f, sw = (right - sx) / 9; pen.Box(x + v * .007f, sy - gap * .3f, pw - v * .014f, t2 + r2 * 2 + v * .01f, v * .007f, 0x38000000);
            for (int i = 0; i < 9; i++) pen.Text(Heads[i], sx + sw * (i + .5f), sy + t2 * .55f, v * .0135f, Face.Narrow, Soft, 1); for (int t = 0; t < 2; t++) { float my = sy + t2 + r2 * (t + .45f); pen.Text(g.Club[t], x + v * .058f, my, v * .016f, Face.Heavy, White, 1); for (int i = 0; i < 9; i++) pen.Text(Num(g.Total[t][i]), sx + sw * (i + .5f), my, v * .0165f, Face.Text, White, 1); }
        }
        static readonly string[] Heads = { "AB", "H", "2B", "3B", "HR", "SO", "BB", "SB", "E" };
    }
}

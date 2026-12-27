using System;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>What can happen for the people in the stands. They are for the home club: "Our" is the home club's.</summary>
    enum Fan
    {
        PlayBall, StrikeGood, StrikeBad, TwoStrikes, Strikeout, OurStrikeout, BallGood, BallBad, Walk, WalkBad, HitByPitch, TheyAreHit, Crack, FoulHope, Foul, Single, MoreBases, HitAgainst, Homer, HomerAgainst,
        Caught, OurFlyOut, GreatCatch, Robbed, GroundOut, OurGroundOut, DoublePlay, OurDoublePlay, Safe, SafeAgainst, OutAtBase, Steal, StealAgainst, CaughtStealing, OurCaughtStealing, OurError, TheirError,
        Run, RunAgainst, Lead, LeadAgainst, Relief, ReliefBooed, TheirRelief, SideRetired, Rally, Seventh, WalkOff, Win, Loss
    }

    /// <summary>What lies in the air of the park, each 0..1 (from the game thread to the sound thread): Talk how much they chat, Heat how tense or loud it is, Joy and Sorrow what is left of the last great moment, Hush the shock after a blow,
    /// Beat they clap in time, Rise a ball is flying far, Thin many have gone or lost interest, Rest nothing is being played, Duck the bat or the umpire has the word, Bat the home club is at bat, Pitch from the pitch until the umpire or the scorer has decided: nobody sells anything then.</summary>
    static class Air { public const int Talk = 0, Heat = 1, Joy = 2, Sorrow = 3, Hush = 4, Beat = 5, Rise = 6, Thin = 7, Rest = 8, Duck = 9, Bat = 10, Pitch = 11, Count = 12; }

    /// <summary>
    /// What the people in the stands make of the game: reads the score display's GameState once per console frame, says what has just happened (Cues) and what lies in the air (Now). CrowdSound lets it be heard.
    /// Its clock is the console, so what happens during fast-forward has died away as far as the game has gone on. It never writes to the console.
    /// </summary>
    sealed class CrowdMood
    {
        public struct Cue { public Fan What; public float Much; }
        public readonly float[] Now = new float[Air.Count]; public readonly Cue[] Cues = new Cue[24]; public int Fresh;       // Fresh: how many cues this frame has brought
        void Tell(Fan what, double much) { if (Fresh < Cues.Length) { Cues[Fresh].What = what; Cues[Fresh].Much = (float)Clamp(much); Fresh++; } }

        readonly Machine m; readonly View3D v; readonly GameState s; readonly CartGame game; readonly Random rnd = new Random(); const double Dt = 1 / Machine.Fps;
        // the last frame
        int st, outs, strikes, inning, half; readonly int[] runs = new int[2], hits = new int[2], errors = new int[2], ks = new int[2], steals = new int[2], arm = { -1, -1 }; string call = ""; bool homer, won, lost, ended, opened, pitched, sung, first = true; double lastK = -99, time, lastOut = -99, quiet, lately; readonly bool[] on = new bool[3];
        // the ball in play
        double top, deep, playFor; bool play, ground, through, foul, told, flew, hopes; int playOuts, reached;
        // the air
        double talk, heat, joy, sorrow, hush, hushFor, beat, rise, thin, rest, duck;

        public CrowdMood(Machine machine, View3D view, CartGame g) { m = machine; v = view; game = g; s = new GameState(machine, view, g); }

        /// <summary>The game is somewhere else than a frame ago (a saved one was loaded, the console was reset): nobody cheers for that.</summary>
        void Settle() { joy = sorrow = hush = hushFor = beat = rise = duck = 0; Keep(); play = false; won = lost = ended = false; homer = s.HomeRun; Fresh = 0; }
        void Keep()
        {
            for (int t = 0; t < 2; t++) { int o = t * 16; runs[t] = s.Runs[t]; hits[t] = m.Ram[0x661 + o]; errors[t] = m.Ram[0x668 + o]; ks[t] = m.Ram[0x665 + o]; steals[t] = m.Ram[0x667 + o]; arm[t] = game != null ? game.CurPitcher[t] : -1; }
            outs = s.Outs; strikes = s.Strikes; inning = s.Inning; half = s.Half; call = s.Call; st = m.Ram[0x22]; homer = s.HomeRun;
        }
        bool Jumped()
        {
            if (first) return true; int a = inning * 2 + half, b = s.Inning * 2 + s.Half; if (b < a || b > a + 1 && a > 1) return true;
            for (int t = 0; t < 2; t++) if (m.Ram[0x661 + t * 16] < hits[t] || m.Ram[0x661 + t * 16] > hits[t] + 1 || s.Runs[t] < runs[t] || s.Runs[t] > runs[t] + 4) return true; return false;
        }

        public void Step()
        {
            Fresh = 0; s.Read(); time += Dt; duck = Math.Max(0, duck - Dt * 3); int now = m.Ram[0x22]; BatView.Scene c = s.Scene == BatView.Scene.Dark ? s.Lit : s.Scene;
            if (c == BatView.Scene.Other || c == BatView.Scene.Dark || s.Demo) { Settle(); first = true; quiet = Math.Max(0, quiet - Dt * 1.5); pitch = false; Put(); return; }       // the cartridge's own title and menus
            quiet = Math.Min(1, quiet + Dt); if (Jumped()) { Settle(); if (first) { opened = true; pitched = false; sung = s.Inning != 7; thin = 0; } first = false; }
            if (!pitched && c == BatView.Scene.Board && s.Inning <= 1 && s.Half == 0 && s.Runs[0] + s.Hits[0] + s.Outs == 0) opened = false; if (now == 8) pitched = true;
            bool paused = s.Call == "TIME", home = s.Half == 1; int lead = s.Runs[1] - s.Runs[0]; double late = Clamp((s.Inning - 4) / 4.5), close = Clamp(1.2 - Math.Abs(lead) / 4.0), hot = late * close; if (c == BatView.Scene.Batting) for (int i = 0; i < 3; i++) on[i] = s.On[i];
            bool risp = on[1] || on[2], full = risp && on[0] && on[1] && on[2], wait = c == BatView.Scene.Batting && now >= 5 && now <= 9 && !paused;

            Calls(home, hot, risp, lead); Plays(now, c, home, hot, risp, lead); Score(home, hot, lead); Changes(home, lead, c);

            // what is in the air while they wait for the pitch
            double air = 0, clap = 0; if (c == BatView.Scene.Batting)
            {
                if (home) { air = .06 + (on[0] ? .06 : 0) + (risp ? .20 : 0) + (full ? .16 : 0) + .40 * hot + (s.Balls == 3 && s.Strikes == 2 ? .10 : 0) + (s.Outs == 2 && risp ? .05 : 0); if (lead > 6 || lead < -7) air *= .5; clap = eager && (risp && air > .34 || air > .62) ? 1 : 0; }
                else { air = .05 + .16 * hot + (risp ? .05 : 0) + (s.Strikes == 2 ? .20 + (s.Outs == 2 ? .10 : 0) + .26 * hot : 0); if (s.Inning >= 9 && s.Outs == 2 && lead > 0) air += .24; clap = s.Strikes == 2 && eager && (hot > .30 || s.Outs == 2 && (hot > .12 || risp) || s.Balls == 3 || lucky && risp) ? 1 : 0; }
                air = Clamp(air); if (paused) { air *= .4; clap = 0; }
                if (!opened && now == 7) { opened = true; Tell(Fan.PlayBall, .5); joy = Math.Max(joy, .4); }
                bool big = home && (risp && hot > .30 || full); if (big && !rally && now == 7) { rally = true; Tell(Fan.Rally, .4 + .5 * hot); } if (!home || !risp) rally = false;
            }
            else if (c == BatView.Scene.Board) { air = opened ? .06 : .24; if (!sung && s.Inning == 7 && s.Half == 1) { sung = true; stretch = 7; Tell(Fan.Seventh, .5); } } else if (c == BatView.Scene.Field) air = heat;
            if (stretch > 0) { stretch -= Dt; if (c == BatView.Scene.Board && stretch < 5.8) clap = 1; }
            heat += (Math.Max(air, .5 * joy) - heat) * Dt * (air > heat ? .8 : .45);
            // they clap while he gets ready and stop dead when the pitch is on its way
            bool ready = now == 6 || now == 7, thrown = false; if (c == BatView.Scene.Batting && (now == 8 || now == 9)) foreach (Figure f in v.Tap.Shown) if (f.Kind == SpriteKind.Ball) thrown = true; if (ready && !readied || s.Strikes < 2) lucky = Chance(.5); if (ready && !readied) eager = Chance(.45); readied = ready; pitch = now >= 8 && now <= 0x0C;
            bool go = clap > 0 && !thrown && now != 9 && (time - lastK > 2.6 || c == BatView.Scene.Board) && (c == BatView.Scene.Board || wait || now >= 11 && now <= 14 && s.Call != "WALK" && (s.Strikes == 2 || home)); clapFor = go && !won ? clapFor + Dt : 0; beat = clapFor > .1 ? 1 : 0;

            double most = c == BatView.Scene.Board ? 1 : paused ? .92 : now == 8 || now == 9 ? .52 : now >= 11 && now <= 14 ? .80 : c == BatView.Scene.Field ? .60 : .72; if (time - lately < 5) most = Math.Max(most, .86); talk += (most - talk) * Dt * (most < talk ? 2.6 : 1.5);
            rest += ((c == BatView.Scene.Board || paused ? 1 : 0) - rest) * Dt * 2; joy *= 1 - Dt / 8; sorrow *= 1 - Dt / 7; if (hushFor > 0) hushFor -= Dt; else hush *= 1 - Dt / 1.6; double bored = Clamp((Math.Abs(lead) - 5) / 5.0) * Clamp((s.Inning - 4) / 4.0) + (lead < -3 ? .35 * Clamp((s.Inning - 6) / 3.0) : 0); if (!ended && !lost) thin += (Clamp(bored) - thin) * Dt / 12;
            Put();
        }
        bool rally, lucky, eager, readied, pitch;       // eager: this time they feel like clapping
        double stretch;

        /// <summary>Real seconds after the last frame of the game: the joy goes on for a while, then the stands empty.</summary>
        public void After(double dt) { dt = Math.Min(.1, dt); Fresh = 0; joy *= 1 - dt / 12; sorrow *= 1 - dt / 9; hush *= 1 - dt; rise = beat = duck = 0; heat += (.6 * joy - heat) * dt * .4; pitch = false; thin = Math.Min(1, thin + dt * (won ? .010 : .022)); talk += (.9 - talk) * dt; rest = 1; Put(); }

        void Put()
        {
            Now[Air.Talk] = (float)(talk * quiet); Now[Air.Heat] = (float)(heat * quiet); Now[Air.Joy] = (float)(joy * quiet); Now[Air.Sorrow] = (float)(sorrow * quiet); Now[Air.Hush] = (float)hush; Now[Air.Beat] = (float)(beat * quiet); Now[Air.Rise] = (float)(Clamp(rise) * quiet);
            Now[Air.Thin] = (float)Clamp(thin); Now[Air.Rest] = (float)rest; Now[Air.Duck] = (float)duck; Now[Air.Bat] = s.Half == 1 ? 1 : 0; Now[Air.Pitch] = pitch ? 1 : 0;
        }

        static double Clamp(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        static double Ease(double x) { x = Clamp(x); return x * x * (3 - 2 * x); }
        bool Chance(double p) { return rnd.NextDouble() < p; }
        void Glad(double x) { joy = Math.Max(joy, Clamp(x)); sorrow *= .3; hush = 0; hushFor = 0; lately = time; }
        void Sad(double x) { sorrow = Math.Max(sorrow, Clamp(x)); joy *= .25; lately = time; }

        /// <summary>The umpire speaks.</summary>
        void Calls(bool home, double hot, bool risp, int lead)
        {
            string c = s.Call; if (c != call && c != "") { duck = 1; Voice(c, home, hot, risp); } call = c;
            for (int t = 0; t < 2; t++) { int k = m.Ram[0x665 + t * 16]; if (k > ks[t] && time - lastK > 2.5) StruckOut(t == 1, hot, risp); ks[t] = k; } if (s.Scene == BatView.Scene.Batting) strikes = s.Strikes;
        }
        void Voice(string c, bool home, double hot, bool risp)
        {
            if (s.Scene == BatView.Scene.Field)
            {
                if (c == "SAFE" && !s.HomeRun && !homer) { if (home) { Tell(Fan.Safe, .22 + .35 * hot); Glad(.25); } else Tell(Fan.SafeAgainst, .15 + .35 * hot); }
                else if (c == "FOUL") { foul = true; Tell(home && rise > .25 ? Fan.FoulHope : Fan.Foul, Math.Max(.15, rise)); }
                return;
            }
            if (c == "STRIKE")
            {
                if (strikes == 2 && s.Strikes == 2) StruckOut(home, hot, risp); else if (home) Tell(Fan.StrikeBad, .08 + .20 * hot + (s.Strikes == 2 ? .08 : 0)); else { Tell(Fan.StrikeGood, .12 + .22 * hot + (s.Strikes == 2 ? .10 : 0)); if (s.Strikes == 2) Tell(Fan.TwoStrikes, .3 + .5 * hot); }
            }
            else if (c == "BALL") { if (home) Tell(Fan.BallGood, (s.Balls == 3 ? .22 : .08) + .15 * hot); else Tell(Fan.BallBad, (s.Balls == 3 ? .18 : .06) + .2 * hot); }
            else if (c == "WALK") { if (home) { Tell(Fan.Walk, .32 + .25 * hot + (risp ? .10 : 0)); Glad(.3); } else { Tell(Fan.WalkBad, .28 + .3 * hot + (risp ? .1 : 0)); Sad(.25); } }
            else if (c == "BEANBALL") { if (home) { Tell(Fan.HitByPitch, .7); Sad(.3); } else Tell(Fan.TheyAreHit, .35); }
        }
        void StruckOut(bool home, double hot, bool risp)
        {
            lastK = time; bool third = s.Outs >= 2; if (home) { double k = .28 + .25 * hot + (risp ? .16 : 0) + (third && risp ? .1 : 0); Tell(Fan.OurStrikeout, k); Sad(k); return; }
            double g = .42 + .28 * hot + (risp ? .10 : 0) + (third ? .10 : 0); Tell(Fan.Strikeout, g); Glad(g * .9);
        }

        /// <summary>The ball is in play: who sees it fly holds his breath, and what becomes of it decides.</summary>
        void Plays(int now, BatView.Scene c, bool home, double hot, bool risp, int lead)
        {
            if (now == 0x0A && st != 0x0A && c != BatView.Scene.Board) { play = true; ground = through = told = foul = flew = hopes = false; top = deep = playFor = groundFor = 0; seen = 0; playOuts = reached = 0; duck = 1; Tell(Fan.Crack, home ? .30 : .12); }
            if (now != 0x0A && play && now != 0x0F) play = false; st = now; double want = 0; if (s.Scene == BatView.Scene.Field && play)
            {
                playFor += Dt; Figure b = null; foreach (Figure f in v.Tap.Shown) if (f.Kind == SpriteKind.Ball && f.Field) b = f; if (b != null)
                {
                    double h = b.H, y = b.Y; bool fair = Math.Abs(b.X - 384) <= (y - 96) * 1.947 + 10; if (h > top) top = h; if (!ground && playFor > .25 && h < 4) ground = true; if (ground) groundFor += Dt; if (!ground) deep = Depth(b.X, y); if (h > 26) flew = true;
                    if (!ground && !s.HomeRun) want = Follow(b.X, y, h) * (home ? 1 : .72); if (want > .5) hopes = true;
                    if (groundFor > .05 && !s.HomeRun && !homer && !through && !foul && fair && y > 242 && playOuts == 0 && s.Outs == outs) { through = true; double k = .40 + .22 * Ease((y - 260) / 110) + (risp ? .14 : 0) + .15 * hot; if (home) { Tell(Fan.Single, k); Glad(k * .8); } else { Tell(Fan.HitAgainst, k * .7); Sad(k * .5); } told = true; }
                }
                // a man further on, while the ball is still out there
                int far = 0; for (int i = 1; i < 3; i++) if (s.On[i]) far = i; if (through && far > reached && !s.HomeRun && !homer) { if (reached > 0 || !(risp && playFor < 1.5)) { if (home) { Tell(Fan.MoreBases, .38 + .14 * far + .15 * hot); Glad(.5); } else Tell(Fan.SafeAgainst, .2 + .2 * hot); } reached = far; }
            }
            rise += (want - rise) * (want > rise ? .09 : s.HomeRun ? .06 : .14);
            if (s.HomeRun && !homer)
            {
                int men = 1 + (on[0] ? 1 : 0) + (on[1] ? 1 : 0) + (on[2] ? 1 : 0); if (home) { bool ends = s.Inning >= 9 && lead <= 0 && lead + men > 0; Tell(ends ? Fan.WalkOff : Fan.Homer, ends ? 1 : .84 + .16 * hot + (men == 4 ? .1 : 0)); Glad(1); if (ends) won = true; }
                else { Tell(Fan.HomerAgainst, .72 + .2 * hot + (men == 4 ? .1 : 0)); Sad(.85); hush = 1; hushFor = 3.4; }
                told = true;
            }
            homer = s.HomeRun;
            if (s.Outs > outs && s.Scene == BatView.Scene.Field)
            {
                int more = s.Outs - outs; playOuts += more; bool caught = play && !ground && top > 12; double far = Ease((deep - .62) / .34); bool two = playOuts > 1; lastOut = time; if (!play) { if (home) { Tell(Fan.OurCaughtStealing, .4 + .2 * hot); Sad(.4); } else { Tell(Fan.CaughtStealing, .5 + .2 * hot); Glad(.5); } }
                else if (home)
                {
                    if (two) { Tell(Fan.OurDoublePlay, .55 + .2 * hot + (risp ? .1 : 0)); Sad(.6); } else if (caught) { double k = .12 + .50 * far + (risp ? .12 : 0) + .16 * hot + (hopes ? .15 : 0); if (far > .72 && Chance(.4)) Tell(Fan.Robbed, k); else Tell(Fan.OurFlyOut, k); Sad(k * .8); } else { double k = .12 + (risp ? .16 : 0) + .18 * hot + (s.Outs == 3 && risp ? .1 : 0); Tell(playFor > 2.6 && Chance(.25) ? Fan.OutAtBase : Fan.OurGroundOut, k); Sad(k * .7); }
                }
                else
                {
                    if (two) { Tell(Fan.DoublePlay, .66 + .2 * hot); Glad(.7); } else if (caught) { double k = .22 + .36 * far * (flew ? 1 : .8) + (risp ? .10 : 0) + .20 * hot; Tell(far > .80 ? Fan.GreatCatch : Fan.Caught, k); Glad(k * .8); } else { double k = .24 + (risp ? .10 : 0) + .20 * hot; Tell(Fan.GroundOut, k); Glad(k * .7); }
                }
            }
            if (s.Outs == 3 && outs == 2 && !home) Tell(Fan.SideRetired, .30 + .3 * hot + (risp ? .15 : 0));
            outs = s.Outs;
        }

        // Where will it come down? People see that from the way it rises. The cartridge moves its ball evenly over the ground and in a parabola above it.
        int seen; double x0, y0, x1, y1, h1, up0;
        /// <summary>How deep a place of the field is: 1 at the fence, 0 at home. The field's picture is 1.947 times as wide as deep.</summary>
        static double Depth(double x, double y) { double a = (x - 384) / 1.947, b = y - 96, turn = Math.Min(1, Math.Abs(Math.Atan2(a, Math.Max(1, b))) / .7854); return Math.Sqrt(a * a + b * b) / (288 - 46 * turn); }
        /// <summary>How much the flight of this ball lifts people from their seats, 0..1, growing while it flies.</summary>
        double Follow(double x, double y, double h)
        {
            double t = seen * Dt, up = h - h1; if (seen++ == 0) { x0 = x; y0 = y; h1 = h; up0 = 0; return 0; } h1 = h; if (seen <= 7) { up0 += up / 6; x1 = x; y1 = y; return 0; } if (t < .3) return 0; double pull = (up0 - up) / (t - .055); slope += (up - slope) * .3; if (seen < 22) slope = up; if (pull < .5) return 0;       // up: how much it rises in a frame, pull: how much less that becomes in a second
            double per = 1 / Dt, vh = slope * per, g = pull * per, left = (vh + Math.Sqrt(Math.Max(0, vh * vh + 2 * g * h))) / g; left = Math.Max(0, Math.Min(6, left)); double xe = x + (x - x0) / t * left, ye = y + (y - y0) / t * left; bool fair = Math.Abs(xe - 384) <= (ye - 96) * 1.947 + 14; return Ease((Depth(xe, ye) - .60) / .40) * (.22 + .78 * Ease(t / (t + left))) * (fair ? 1 : .45);
        }
        double slope, hitFor, groundFor, clapFor;

        /// <summary>Runs, hits, errors, stolen bases, the end.</summary>
        void Score(bool home, double hot, int lead)
        {
            for (int t = 0; t < 2; t++)
            {
                int o = t * 16, r = s.Runs[t], h = m.Ram[0x661 + o], e = m.Ram[0x668 + o], b = m.Ram[0x667 + o]; if (r > runs[t])
                {
                    int was = t == 1 ? lead - (r - runs[1]) : lead + (r - runs[0]); bool turns = t == 1 ? was <= 0 && lead > 0 : was >= 0 && lead < 0, ties = lead == 0;
                    if (t == 1) { if (lead > 0 && was <= 0 && s.Inning >= 9 && s.Half == 1) { if (!won) Tell(Fan.WalkOff, 1); won = true; Glad(1); } else if (!s.HomeRun) { double k = .56 + .07 * (r - runs[1]) + .18 * hot + (turns ? .16 : ties ? .12 : 0); Tell(turns || ties ? Fan.Lead : Fan.Run, k); Glad(k); } else if (turns) Glad(1); }
                    else if (!s.HomeRun) { double k = .34 + .24 * hot + (turns ? .20 : 0); Tell(turns ? Fan.LeadAgainst : Fan.RunAgainst, k); Sad(k); }
                }
                if (h > hits[t] && !told) { told = true; hitFor = .12; }
                if (e > errors[t]) { if (t == 1) { Tell(Fan.OurError, .50 + .22 * hot); Sad(.5); } else { Tell(Fan.TheirError, .40 + .2 * hot); Glad(.4); } }
                if (b == steals[t] + 1) { if (t == 1) { Tell(Fan.Steal, .46 + .2 * hot); Glad(.5); } else { Tell(Fan.StealAgainst, .28 + .2 * hot); Sad(.3); } }
                runs[t] = r; hits[t] = h; errors[t] = e; steals[t] = b;
            }
            if (hitFor > 0) { hitFor -= Dt; if (s.HomeRun) hitFor = 0; else if (hitFor <= 0) { hitFor = 0; if (home) { Tell(Fan.Single, .38 + .12 * hot); Glad(.4); } else Tell(Fan.HitAgainst, .22); } }       // whether it is a home run shows one picture later
            inning = s.Inning; half = s.Half; bool over = s.GameOver || m.Ram[0x8E] != 0 || s.Half == 0 && s.Outs == 3 && s.Inning >= 9 && lead > 0; if (!over || won || lost) { if (!over && s.Half == 0) won = lost = false; if (won && !ended && over) { ended = true; Glad(1); if (time - lastOut < 4) Tell(Fan.Win, .7); } return; }
            if (lead > 0) { won = ended = true; Tell(Fan.Win, .80 + .2 * hot); Glad(1); } else { lost = true; Tell(Fan.Loss, .35 + .35 * hot); Sad(.7); }
        }

        /// <summary>Another man goes to the mound.</summary>
        void Changes(bool home, int lead, BatView.Scene c)
        {
            if (game == null) return; for (int t = 0; t < 2; t++)
            {
                int w = game.CurPitcher[t]; if (w == arm[t]) continue; bool begins = arm[t] < 0; arm[t] = w; if (begins || c == BatView.Scene.Other || time < 3) continue; if (t == 1) Tell(lead < -2 || sorrow > .35 ? Fan.ReliefBooed : Fan.Relief, .35 + .1 * Clamp(-lead / 5.0)); else Tell(Fan.TheirRelief, .35);
            }
        }
    }
}

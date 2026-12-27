using System;
using System.Collections.Generic;

namespace RbiSeason.Game
{
    /// <summary>The computer manager at bat: the swing, pinch hitters, steals, and the men on the bases.</summary>
    public sealed partial class Brain
    {
        // ------------------------------------------------------------------ the swing

        // The ball while it is pitched: depth and column, what they change a frame.
        struct Toss { public int St, Drop; public double D, X, VD, VX; }
        Toss Pitched() { Toss t; int b = Ptr(0); t.St = Rd(b + 1); t.D = Rd(b + 2) + Rd(b + 3) / 256.0; t.X = Rd(b + 4) + Rd(b + 5) / 256.0; t.VD = W16(b + 6) / 256.0; t.VX = S16(b + 8) / 256.0; t.Drop = Rd(b + 15); return t; }
        static Toss Later(Toss t, int k) { t.D += t.VD * k; t.X += t.VX * k; return t; }

        int swinging, target = 4, timeOff; bool swingAway, decided, judged, fooled, asleep, armed; double misread, aim;

        /// <summary>
        /// The timing of a swing that starts now: the bat's step at contact (8 early ... 0 late), -1 if it misses. The bat covers depth step * 4 + batter's depth - 30h, 16 deep and 16 wide.
        /// </summary>
        static int Contact(Toss b, int depth, int c0) { for (int i = 6; i <= 14; i++) { int c1 = 14 - i, dd = (int)Math.Floor(b.D + b.VD * i) - (c1 * 4 + depth - 0x30); if (dd < 0) continue; int xo = (int)Math.Floor(b.X + b.VX * i) - c0; return dd >= 16 || xo < 0 || xo >= 16 ? -1 : c1; } return -1; }
        /// <summary>Column in which the ball reaches the plate, if it is not steered any more; n: frames until then.</summary>
        static double Plate(Toss b, out double n) { n = b.VD <= 0 ? 0 : Math.Max(0, (0xC2 - b.D) / b.VD); return b.X + b.VX * n; }

        /// <summary>Step 4 sends the ball up the middle, 3 a little to the pull side, both with full power. Tries both and leans to the one that finds more holes in this defence.</summary>
        int ChooseTiming() { double a = (timing[4].C + .54 * 4) / (timing[4].N + 4), b = (timing[3].C + .41 * 4) / (timing[3].N + 4); bool pull = b > a; if (Rand(100) < 15) pull = !pull; return pull ? 3 : 4; }

        // Where on the bat (0-15, full power 6-9), and whether Down is held at contact: it turns a quarter of the balls, those that would stay low, into flies.
        int spot = 8; bool lift;
        /// <summary>
        /// The bat's spot decides the direction within a timing. Up the middle the ball goes to somebody; the gap that the shortstop (or for left-handers the second baseman) has just left opens at 7 (8). A left-hander who pulls the ball at 8 hits it along the foul line.
        /// With a man on third and less than two out a long fly is as good as a hit.
        /// </summary>
        void PlanHit(int s, int hand)
        {
            int power = W16(0x62B + BatOff); spot = target == 3 ? hand == 1 ? 7 : 8 : hand == 1 || s < 2 ? 8 : 7; lift = s >= 2 && Rd(0xB5) != 0 && Outs < 2 && power >= 0x2E0 || s == 3 && power >= 0x360;
        }

        // What he acts on is some frames old, as with everybody who has eyes and thumbs: he sees the ball as it was and reckons on from there. A ball that bends or drops late fools him.
        public static int[] Lag = { 16, 15, 14, 13 }; public static int WLag = 10; readonly Toss[] film = new Toss[64]; readonly bool[] filmDrop = new bool[64]; int filmed; bool sawDrop;
        Toss Seen(int st)
        {
            Toss t = Pitched(); sawDrop = false; if (st != 8 || t.St != 3) { filmed = 0; return t; } film[filmed & 63] = t; filmDrop[filmed & 63] = Rd(0x134) != 0; filmed++;
            int lag = Watched ? WLag : Lag[Skill], i = filmed - 1 - lag; if (i < 0) { t.St = 1; return t; } sawDrop = filmDrop[i & 63]; return Later(film[i & 63], lag);
        }

        void Bat(int st)
        {
            if (st == 7 && !pinch) PinchHit(); int steal = Steal(st); Swing(st); press |= steal;
        }

        void Swing(int st)
        {
            int man = Ptr(1), bx = Rd(man + 4), depth = Rd(man + 2), hand = Rd(0x627 + BatOff) & 1, reach = hand == 1 ? 4 : 0x0C; Toss ball = Seen(st);
            if (st != 8) swinging = 0; if (swinging > 0) { swinging--; press |= BA; }          // held to the end: a button let go early makes a weak half swing
            if (st == 8 && ball.St == 1 && filmed > 0) { Status = "bat: looks"; return; }
            if (st != 8 || ball.St != 3)
            {
                decided = judged = armed = false; if (st == 7 && swinging == 0) { if (bx < 0x80) press |= BR; else if (bx > 0x81) press |= BL; } Status = "bat: wait"; return;
            }
            if (decided || swinging > 0) return; int s = Skill; double n, px = Plate(ball, out n); int strikes = Rd(0x11C);
            if (!judged)
            {   // one judgement for each pitch: where it goes, how well he times it, whether a drop takes him in
                judged = true; swingAway = VRand(100) < 20; bool w = Watched; misread = Bell(w ? WEye : Eye[s]); fooled = VRand(100) < (w ? WFool : Fooled[s]); asleep = VRand(100) < (w ? WTake : Asleep[s]) && strikes < 2; target = ChooseTiming(); PlanHit(s, hand); timeOff = VRand(100) < (w ? WTime : TimingMiss[s]) ? VRand(2) == 0 ? -1 : 1 : 0; aim = Bell(w ? WAim : AimMiss[s]); wide = TimingWide[s] == 0 ? 0 : VRand(2 * TimingWide[s] + 1) - TimingWide[s];
            }
            double seen = px + misread; int want = Math.Max(0x78, Math.Min(0x89, (int)Math.Floor(seen + aim + .5) + reach - spot)); if (bx < want) press |= BR; else if (bx > want) press |= BL;
            if (armed) { Go(); return; }
            if (stealBase > 0 && strikes < 2 && !swingAway) { decided = true; Status = "bat: take, he runs"; return; }
            if (sawDrop && !fooled) { decided = true; Status = "bat: drop, take"; return; }
            double margin = (strikes == 2 ? 3 : 0) + (s < 2 ? 2 : 0); int c0 = bx - reach, c1 = Contact(ball, depth, c0); Status = "bat: " + (int)px;
            if (asleep) { decided = true; return; }
            if (seen < 0x75 - margin || seen > 0x8B + margin) { if (ball.D > 0xC4) decided = true; return; }
            // When to press? Try every delay up to 12 frames and take the one whose timing comes closest to the wish. A slow ball that may still drop is waited for if there is time.
            int wish = target + wide, min = ball.Drop == 1 && ball.D < 0xA0 ? (int)Math.Ceiling((0xA0 - ball.D) / ball.VD) : 0, at = -1, got = 0;
            for (int k = 0; k <= 12; k++) { int c = Contact(Later(ball, k), depth, c0); if (c >= 3 && c <= 6 && k >= min && (at < 0 || Math.Abs(c - wish) < Math.Abs(got - wish))) { at = k; got = c; } }
            if (at < 0) for (int k = 0; k <= 12; k++) { int c = Contact(Later(ball, k), depth, c0); if (c >= 3 && c <= 6) { at = k; got = c; break; } }
            // Step 2 is nearly always a foul: a swing aimed at 3 can only come late, one at 5 or more only early.
            if (at >= 0) { if (timeOff < 0 && got - 1 < 3) timeOff = 1; else if (timeOff > 0 && got + 1 > 5) timeOff = -1; if (timeOff < 0) at = Math.Max(0, at - 1); }
            if (at == 0 && timeOff > 0) { armed = true; return; }                                             // a frame late
            if (at == 0 || at < 0 && c1 >= 2 && c1 <= 6 && strikes == 2) Go();                                // with two strikes he spoils what he can still reach
        }
        void Go() { swinging = 16; decided = true; armed = false; press |= BA; }
        int wide;
    }
}

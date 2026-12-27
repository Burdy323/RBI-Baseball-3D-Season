using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.Game
{
    /// <summary>
    /// The computer manager: plays one side of a cartridge game the way a person does. It reads the console's memory once a frame and answers with the buttons of a controller.
    /// A port of the Lua script "rbi_ai.lua" (folder RBI Baseball AI), whose rules and numbers were read out of the cartridge's program and measured on it, made ready for this version: either side or both,
    /// every ballpark with its walls, the DH, 26 clubs and four levels of skill. The cartridge's own computer player (flags C5/C6 = 80) is not used then.
    /// This part: what it knows, its settings, menus, and what it learns. BrainBat.cs: hitting, running. BrainField.cs: pitching, fielding.
    /// </summary>
    public sealed partial class Brain
    {
        // ------------------------------------------------------------------ settings by skill: ROOKIE, PRO, ALL-STAR, HALL OF FAME

        static readonly int[] TimingMiss = { 60, 48, 37, 27 };              // % of swings one frame early or late
        static readonly double[] AimMiss = { 3.5, 2.7, 2.1, 1.7 };          // how far the bat is off the ball, standard deviation in pixels (the sweet spot is 4 wide)
        static readonly double[] Eye = { 6.5, 5.5, 4.8, 4.2 };              // misjudges where a pitch will cross, standard deviation in pixels
        static readonly int[] Fooled = { 45, 38, 32, 25 };                  // % of dropping pitches it swings through
        static readonly int[] Asleep = { 25, 12, 0, 0 };                    // % of good pitches it lets go by
        static readonly int[] TimingWide = { 2, 1, 0, 0 };                  // further error of the swing's timing, in steps of the bat
        static readonly int[] Soft = { 6, 3, 0, 0 };                        // its pitches drift towards the middle of the plate by so many pixels
        static readonly int[] React = { 24, 18, 12, 6 };                    // fielders start up to so many frames late
        static readonly double[] Route = { 14, 11, 8, 5 };                  // error of a fielder's route early in the chase
        static readonly int[] Jitter = { 12, 8, 5, 3 };                     // misjudges a runner's chance by up to so many frames

        /// <summary>Nobody plays, both sides are computers: hitters who hardly ever miss would strike out once a game and hit three homers. So in games that are only watched they err like big leaguers and the fielders are those of a PRO, whatever the skill is set to.</summary>
        bool Watched { get { return set.Control[0] < 0 && set.Control[1] < 0; } }
        // off the ball, misread, % badly timed, % fooled by drops, % good pitches let go by (open to the test program, which measures them: about 4 runs a club)
        public static double WAim = 4.2, WEye = 4.5; public static int WTime = 15, WFool = 35, WTake = 33, WSkill = 1;
        int Skill { get { return Watched ? WSkill : Math.Max(0, Math.Min(3, set.Difficulty)); } }

        // ------------------------------------------------------------------ the console

        // buttons as the cartridge counts them
        const int BR = 1, BL = 2, BD = 4, BU = 8, BB = 0x40, BA = 0x80;
        readonly Machine m; readonly byte[] ram, prg; readonly CartSetup set; readonly int side, off;
        int frame, press; uint seed, vseed;
        /// <summary>What it is doing, for tests.</summary>
        public string Status = ""; public Action<string> Log;

        public Brain(Machine machine, CartSetup s, int whichSide, int start) { m = machine; ram = m.Ram; prg = m.Cart.Prg; set = s; side = whichSide; off = side * 16; seed = (uint)start * 2654435761u + 1; vseed = seed * 7 + 3; }

        int Rd(int a) { return ram[a & 0x7FF]; }
        int W16(int a) { return Rd(a) | Rd(a + 1) << 8; }
        int S16(int a) { return (short)W16(a); }
        int Ptr(int t) { return W16(0x64 + 2 * t); }                        // object of kind t: 0 ball, 1 batter, 2-4 runners, 5 pitcher, 6 catcher ... 13 right fielder
        /// <summary>A byte of a man's card. team: 0 or 16 as in the console's team blocks.</summary>
        int Card(int team, int slot, int at) { return prg[team * 16 + (slot & 15) * 16 + at]; }
        int Rand(int n) { seed = seed * 1103515245 + 12345; return (int)((seed >> 8) % (uint)n); }
        // its mistakes have dice of their own, so that they never change its choices
        int VRand(int n) { vseed = vseed * 1103515245 + 12345; return (int)((vseed >> 8) % (uint)n); }
        double Bell(double sd) { return ((VRand(1001) + VRand(1001) + VRand(1001)) / 1500.0 - 1) * sd * 3; }

        bool Batting { get { return (Rd(0x115) != 0 ? 1 : 0) == side; } }
        int BatOff { get { return Rd(0x115) & 0x10; } }
        int FldOff { get { return BatOff ^ 0x10; } }
        int Inning { get { return Rd(0x114); } }
        int Outs { get { return Rd(0x11E); } }
        int Lead { get { return Rd(0x118 + side) - Rd(0x119 - side); } }
        int Others { get { return 1 - side; } }

        static double Dist(double y1, double x1, double y2, double x2) { double dy = 2 * (y2 - y1), dx = x2 - x1; return Math.Sqrt(dy * dy + dx * dx); }

        // ------------------------------------------------------------------ the frame

        /// <summary>The buttons for the coming frame.</summary>
        public Pad Frame()
        {
            frame++; press = 0; if (Rd(0xC5 + side) != 0 || Rd(0x21) != 0x10) { Status = "off"; Forget(); return Pad.None; }
            int st = Rd(0x22); Learn(st); StealResult(st);
            if (st == 0x11) { Menu(); return Buttons(); }
            if (inMenu) { inMenu = false; relief = pinch = false; menuT = 0; }
            if ((relief || pinch) && frame - askedAt > 180) relief = pinch = false;
            // Somebody pressed Start: the list belongs to whoever presses A first, so hands off until he has chosen.
            if (Rd(0x198) != 0 && !relief && !pinch) { Status = "time-out"; return Pad.None; }
            if (st == 7 || st == 8) { if (Batting) Bat(st); else Pitch(st); }
            else
            {
                plan = null; if (st == 0x0A) { if (Batting) Run(); else Field(); }
                else { if (st == 9 && Batting && lift) press |= BD; seq = null; runSeq = null; throws = 0; late = snapped = false; running = false; }
            }
            return Buttons();
        }
        /// <summary>Somebody else has played this side in the meantime.</summary>
        void Forget() { relief = pinch = inMenu = late = running = pitchOn = ownBall = decided = judged = armed = false; plan = null; seq = runSeq = null; swinging = taps = stealBase = menuT = throws = 0; holdBy = startArm = -1; lastSt = -1; }
        Pad Buttons() { Pad p = Pad.None; if ((press & BA) != 0) p |= Pad.A; if ((press & BB) != 0) p |= Pad.B; if ((press & BU) != 0) p |= Pad.Up; if ((press & BD) != 0) p |= Pad.Down; if ((press & BL) != 0) p |= Pad.Left; if ((press & BR) != 0) p |= Pad.Right; return p; }

        // ------------------------------------------------------------------ changes: the TIME menu

        bool relief, pinch, inMenu; int askedAt, menuT, pinchSlot, wantArm = -1;

        /// <summary>Asks for time the way the cartridge's own computer does; a second controller has no other way.</summary>
        void AskTime() { ram[0xE0 + side] = 1; askedAt = frame; }
        bool MayAsk { get { return Rd(0xE0) + Rd(0xE1) + Rd(0x198) == 0; } }

        /// <summary>The list on the screen. Entries: 08-0B bench, 0C-0F pitchers, FE cancel, FF end. After a pinch hitter for the pitcher the next half inning opens one without cancel.</summary>
        void Menu()
        {
            inMenu = true; Status = "time-out"; if (Rd(0x197) != side || Rd(0x14) != 0 || Rd(side == 1 ? 0x18F : 0x187) != 1) return;       // the other side's, or not written yet
            int at = side == 1 ? 0x190 : 0x188, cur = Rd(at), cancel = 0, want = 0, best = -1, n = 0; int[] item = new int[6];
            for (int i = 1; i <= 5; i++) { int v = Rd(at + i); if (v == 0xFF) break; item[n = i] = v; if (v == 0xFE) cancel = i; }
            if (cancel == 0 || relief) { for (int i = 1; i <= n; i++) if (item[i] >= 0x0C && item[i] <= 0x0F) { int v = item[i] == NextArm ? 999 : 0; if (v > best) { best = v; want = i; } } }
            else if (pinch) for (int i = 1; i <= n; i++) if (item[i] == pinchSlot) want = i;
            if (want == 0) want = cancel > 0 ? cancel : 1;
            if (++menuT > 80 && menuT % 8 < 4) press |= cur + 1 == want ? BA : BD; Status = "menu " + (cur + 1) + ">" + want;       // not at once, so that everybody can read who comes
        }

        /// <summary>A starter who helps out in a crucial game is kept for a close one, as long as another arm is left.</summary>
        bool Kept(int i) { int h = set.Helper[side]; if (h < 0 || i != 13 + Array.IndexOf(set.Pen[side], h) || Math.Abs(Lead) < 4) return false; int sum; return Fresh(off, out sum) > 1; }
        /// <summary>Place of the pitcher who comes next: the one he has asked for, else the one with the longest breath.</summary>
        public int NextArm { get { if (relief && wantArm >= 0) return wantArm; int best = 12; for (int i = 12; i < 16; i++) if (Rd(0x640 + off + i) == 0 && !Kept(i) && (Rd(0x640 + off + best) != 0 || Card(off, i, 13) > Card(off, best, 13))) best = i; return best; } }
        /// <summary>Relievers still in the bullpen, and what they have in their arms together.</summary>
        int Fresh(int team, out int stamina) { int n = 0; stamina = 0; for (int i = 0x0C; i <= 0x0F; i++) if (Rd(0x640 + team + i) == 0) { n++; stamina += Card(team, i, 13); } return n; }

        // ------------------------------------------------------------------ what it learns about the other side, in this game only

        sealed class Rate { public int N, C; public double Of { get { return N > 0 ? (double)C / N : 0; } } }
        int outN, outSwung;                                                 // pitches outside the zone, and swings at them
        readonly Rate[] half = { new Rate(), new Rate(), new Rate(), new Rate() };   // hand * 2 + right half of the plate: pitches, contacts
        readonly Rate[] speed = { new Rate(), new Rate(), new Rate() };              // slow, medium, fast: pitches, contacts
        readonly Rate[] timing = { new Rate(), new Rate(), new Rate(), new Rate(), new Rate(), new Rate(), new Rate(), new Rate(), new Rate() };   // own balls in play by the timing aimed at: number, hits
        /// <summary>The game it plays in, to know who is on base and who pitches; null in a test without one.</summary>
        public CartGame Host;
        readonly List<int> snaps = new List<int>();                         // frames the other catcher held the ball before he threw after a runner
        readonly List<int> delays = new List<int>(); readonly List<int> drain = new List<int>();        // his fielders' frames from catch to throw; own pitchers' stamina used in a half inning
        int thefts, stealOk, stealFail, catcherArm = -1, pitches, halves;
        // running notes
        int lastHalf = -1, lastSt = -1, startArm = -1, startSlot, holdBy = -1, holdAt; bool ownBall, ownFoul; int ownTarget, ownOuts, ownHalf;
        bool pitchOn, pitchRun, pitchSwung, pitchDrop; int pitchSpeed, pitchHand, pitchX;

        void Learn(int st)
        {
            int now = Inning * 2 + (Rd(0x115) != 0 ? 1 : 0); bool bat = Batting;
            if (ownBall && (st == 7 || now != ownHalf)) { if (!ownFoul) { timing[ownTarget].N++; if (now == ownHalf && Outs == ownOuts) timing[ownTarget].C++; } ownBall = false; }
            if (bat && st == 9 && lastSt == 8) { ownBall = true; ownFoul = false; ownTarget = target; ownOuts = Outs; ownHalf = now; }
            if (ownBall && st == 0x0A && Rd(0x17B) != 0) ownFoul = true;
            if (now != lastHalf)
            {
                if (startArm >= 0) { halves++; if (Rd(0x600 + off) == startSlot) { int d = startArm - Rd(0x60D + off); if (d > 0) drain.Add(d); } }
                startArm = -1; if (!bat) { startArm = Rd(0x60D + off); startSlot = Rd(0x600 + off); } lastHalf = now;
            }
            if (bat) Note(st); else noting = false;
            if (!bat)
            {
                if (st == 8)
                {
                    int b = Ptr(0); if (Rd(b + 1) == 3)
                    {
                        if (!pitchOn) { pitchOn = true; pitchRun = false; pitchSwung = pitchDrop = false; pitchX = -1; pitchSpeed = Rd(0x112); pitchHand = Rd(0x627 + BatOff) & 1; }
                        if (pitchX < 0 && Rd(b + 2) >= 0xC2) pitchX = Rd(b + 4); int bs = Rd(Ptr(1) + 1); if (bs >= 6 && bs < 0x0F) pitchSwung = true; if (Rd(0x134) != 0) pitchDrop = true; if (!pitchRun && Rd(0xBC) + Rd(0xBD) + Rd(0xBE) != 0) { pitchRun = true; thefts++; }
                    }
                }
                else if (lastSt == 8 && pitchOn && st >= 9 && st <= 0x0E)
                {
                    bool hit = st == 9; if (hit) pitchSwung = true;
                    if (pitchDrop || pitchX < 0x75 || pitchX > 0x8B) { outN++; if (pitchSwung) outSwung++; }
                    if (pitchX >= 0) { Rate h = half[pitchHand * 2 + (pitchX >= 0x80 ? 1 : 0)]; h.N++; if (hit) h.C++; }
                    if (pitchSpeed < 3) { speed[pitchSpeed].N++; if (hit) speed[pitchSpeed].C++; } pitches++; pitchOn = false;
                }
                if (st != 8 && st != 9 && !(st >= 0x0B && st <= 0x0E)) pitchOn = false;
            }
            else if (st == 0x0A)
            {
                int bst = Rd(Ptr(0) + 1); catcherArm = Rd(Ptr(6) + 10);
                if (Rd(0x149) != 0 && (bst == 8 || bst == 9)) { int hp = W16(0x62); if (holdBy != hp) { holdBy = hp; holdAt = frame; } }
                else if (bst == 0x0D && holdBy >= 0) { if (frame - holdAt <= 120) { delays.Add(frame - holdAt); if (stealBase > 0 && Rd(holdBy) == 6) snaps.Add(Math.Min(45, frame - holdAt)); } holdBy = -1; }
            }
            else holdBy = -1;
            lastSt = st;
        }
        /// <summary>How quickly the other side throws after a catch: the lower quarter of what was seen, 0 before the third throw.</summary>
        int Delay() { if (delays.Count < 3) return 0; List<int> t = new List<int>(delays); t.Sort(); return t[Math.Max(0, t.Count / 4 - 1)]; }
        /// <summary>Stamina one of its pitchers uses in a half inning, 0: not known yet.</summary>
        double Drain() { if (drain.Count == 0) return 0; double s = 0; foreach (int d in drain) s += d; return s / drain.Count; }
    }
}

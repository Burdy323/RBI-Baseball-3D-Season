using System;
using System.Collections.Generic;
using System.IO;
using RbiSeason.Nes;

namespace RbiSeason.Game
{
    /// <summary>Everything the cartridge needs to know before the first pitch.</summary>
    public sealed class CartSetup
    {
        public League Lg; public readonly int[] Team = new int[2];
        public readonly Lineup[] Nine = new Lineup[2]; public readonly int[] Starter = new int[2];
        public readonly int[][] Bench = new int[2][], Pen = new int[2][];     // at most 4 bats (3 with the DH) and 3 arms
        public bool DH, Mercy = true, Post, Season; public Grounds Park; /// <summary>Played under the lights: only the modern 3D view shows it, the game itself does not know.</summary>
        public bool Night; public int Difficulty = 1;
        /// <summary>The computer manager of Brain.cs plays the computer's sides; false: the cartridge's own computer. Seed: 0 a different game every time.</summary>
        public bool Smart = true; public int Seed;
        /// <summary>A starter who sits in the bullpen because the game is crucial, -1: none. He is not spent on a game that is as good as decided.</summary>
        public readonly int[] Helper = { -1, -1 };
        /// <summary>-1 computer, 0 first controller, 1 second controller.</summary>
        public readonly int[] Control = { -1, -1 };
        public Func<int, BatLine> SeasonBat; public Func<int, PitLine> SeasonPit;    // null: show the real-life numbers
    }

    /// <summary>
    /// Runs one game on the original cartridge code. Rosters, uniforms and abbreviations are written into the copy of the ROM
    /// held in memory, the game is started past its menus, and execution hooks on the scoring routines keep a full box score.
    /// </summary>
    public sealed class CartGame
    {
        public readonly Machine M; public readonly CartSetup Set; public readonly BoxScore Box = new BoxScore();
        public bool Finished; public int Frames; public string Trouble;
        readonly int[,] slotPlayer = new int[2, 16];
        readonly byte[] ram; readonly League lg;
        /// <summary>The player who sits in this place (0-15) of a side's list on the cartridge, -1: nobody.</summary>
        public int PlayerAt(int side, int place) { return slotPlayer[side, place]; }
        public readonly int[] CurPitcher = { -1, -1 }, CurBatter = { -1, -1 };
        public readonly int[] BaseWho = { -1, -1, -1 };
        readonly int[] basePit = new int[3]; readonly bool[] baseEarned = new bool[3];
        int lastHalf = -1, forced = -1; bool playError, contact; readonly List<int> playRuns = new List<int>();
        int playOuts;
        public int EventCount; public string LastEvent = "";      // short play-by-play text for the 3D view

        static readonly int[] HookAt = { 0x0B34C, 0x0B3D4, 0x0B383, 0x0AE89, 0x020A4, 0x0B5A5, 0x0B5AF, 0x0AC10, 0x0D6B8, 0x0AB43, 0x0AB9B, 0x0D78E,
            0x0ACC4, 0x0ACD0, 0x0ACDC, 0x0B5BD, 0x0B5C7, 0x0B5E8, 0x0B5ED, 0x0B5F2, 0x0B5F5, 0x0B5F8, 0x0AD20, 0x0B1A7, 0x0B1E1, 0x0B110, 0x0C8C6, 0x0AC55, 0x0ADA5, 0x0AA79 };
        static readonly int[] DiffStep = { 0, 2, 5, 8 };
        /// <summary>By how many steps the computer's hitters are weaker in this game (see the hook at C8C6).</summary>
        public int Weaker { get { return Set.Smart ? 0 : DiffStep[Set.Difficulty] / 2; } }
        public static readonly string[] DiffName = { "ROOKIE", "PRO", "ALL-STAR", "HALL OF FAME" };

        public CartGame(byte[] rom, CartSetup s)
        {
            Set = s; lg = s.Lg; Cart cart = new Cart(rom); byte[] prg = cart.Prg;
            Box.Away = s.Team[0]; Box.Home = s.Team[1]; Box.DH = s.DH; Box.Arcade = true;
            int[] shirts = Uniform.Shirts(lg.Teams[s.Team[0]], lg.Teams[s.Team[1]]);
            for (int t = 0; t < 2; t++)
            {
                for (int i = 0; i < 16; i++) slotPlayer[t, i] = -1;
                for (int i = 0; i < 8; i++) slotPlayer[t, i] = s.Nine[t].Who[i];
                int b = 8; if (s.DH) slotPlayer[t, b++] = s.Nine[t].Who[8];
                foreach (int p in s.Bench[t]) if (b < 12 && p >= 0) slotPlayer[t, b++] = p;
                b = 12; slotPlayer[t, b++] = s.Starter[t]; foreach (int p in s.Pen[t]) if (b < 16 && p >= 0) slotPlayer[t, b++] = p;
                for (int i = 0; i < 16; i++)
                {
                    byte[] card = new byte[16]; if (slotPlayer[t, i] >= 0) Buffer.BlockCopy(lg.Players[slotPlayer[t, i]].Card, 0, card, 0, 16); else for (int k = 1; k < 7; k++) card[k] = 0x24;
                    if (i == 12 && slotPlayer[t, i] >= 0 && (s.Control[0] < 0 || s.Control[1] < 0)) card[13] = Math.Max(card[13], Ratings.StartArm(lg.Players[slotPlayer[t, i]]));       // live games between two people stay as they were
                    card[0] = (byte)i; Buffer.BlockCopy(card, 0, prg, t * 256 + i * 16, 16);
                }
                Team tm = lg.Teams[s.Team[t]]; int pal = 0x9EA8 + t * 3; prg[pal] = (byte)tm.Trim; prg[pal + 1] = Uniform.Skin; prg[pal + 2] = (byte)shirts[t];
                byte[] left, right; MiniFont.Tiles(tm.Abbr, out left, out right);
                // scoreboard tiles draw colour 1 on 3, the batting panel colour 2 on 0
                PutTile(cart.Chr, 0x5000 + (0x0A + t) * 16, left, 1, 3); PutTile(cart.Chr, 0x5000 + (0x0C + t) * 16, right, 1, 3);
                PutTile(cart.Chr, 0x7000 + (0x4C + t) * 16, left, 2, 0); PutTile(cart.Chr, 0x7000 + (0x4E + t) * 16, right, 2, 0);
            }
            // Two computer teams on the cartridge score about 12 runs each, with hardly a strikeout. In a season those numbers would drown
            // everybody else's, so there the computer batter's timing is spread a little wider: about 5 runs a team. Exhibitions stay as they were.
            if (s.Season && s.Control[0] < 0 && s.Control[1] < 0) { prg[0x0217C] = 0x0F; prg[0x0217F] = 0x0A; }
            code = prg; runs10a = prg[0x0B551]; runs10b = prg[0x0B591]; Mercy(s.Mercy);
            M = new Machine(cart); ram = M.Ram; M.Mute = true;
            for (int i = 0; i < 200; i++) M.RunFrame();
            // Skip the menus: two-player mode with a computer flag for each side.
            ram[0x90] = 1; ram[0x116] = 0; ram[0x117] = 1; ram[0xC5] = Flag(0); ram[0xC6] = Flag(1); ram[0xE2] = 0; ram[0xEC] = 0;
            for (int t = 0; t < 2; t++) for (int i = 0; i < 16; i++)
                {
                    byte v = i < 8 ? (byte)(i + 1) : (byte)0; if (i == 8 && s.DH) v = 0xFE; if (i == 12) v = 9; if (slotPlayer[t, i] < 0) v = 0xFF;
                    ram[0x640 + t * 16 + i] = v;
                }
            ram[0x6F] = 0; ram[0x16F] = 0; ram[0x170] = 0; ram[0x21] = 0x0F; ram[0xC2] = 1;
            foreach (int h in HookAt) M.Hooks[h] = 1; if (s.Park != null) Grounds.Open(M, s.Park);
            int seed = s.Seed != 0 ? s.Seed : Guid.NewGuid().GetHashCode(); for (int t = 0; t < 2; t++) Brains[t] = s.Control[t] < 0 ? new Brain(M, s, t, seed + t * 7919) { Host = this } : null;
            M.OnExec = Hook; M.Mute = false; M.Apu.Reset(); M.Apu.Tail = M.Apu.Head;
        }

        static void PutTile(byte[] chr, int at, byte[] rows, int ink, int paper)
        {
            for (int y = 0; y < 8; y++) { int b = rows[y]; chr[at + y] = (byte)(((ink & 1) != 0 ? b : 0) | ((paper & 1) != 0 ? ~b & 255 : 0)); chr[at + y + 8] = (byte)(((ink & 2) != 0 ? b : 0) | ((paper & 2) != 0 ? ~b & 255 : 0)); }
        }

        byte[] code; byte runs10a, runs10b;
        /// <summary>The ten-run rule, also in the middle of a game.</summary>
        public void Mercy(bool on) { Set.Mercy = on; code[0x0B551] = on ? runs10a : (byte)0xFF; code[0x0B591] = on ? runs10b : (byte)0xFF; }

        /// <summary>The computer managers, null where a person plays. They stand still while the cartridge's own computer has the side (flag C5 or C6 set).</summary>
        public readonly Brain[] Brains = new Brain[2];
        byte Flag(int side) { return (byte)(Set.Control[side] < 0 && !Set.Smart ? 0x80 : 0); }
        /// <summary>Changes the kind of computer player, also in the middle of a game.</summary>
        public void Smart(bool on) { if (Set.Smart == on) return; Set.Smart = on; ram[0xC5] = Flag(0); ram[0xC6] = Flag(1); }

#if TEST
        public static bool Late = Environment.GetEnvironmentVariable("RBI_LATE") == "1";
#endif
        /// <summary>Advance one frame. Controllers are routed to whichever side each one manages.</summary>
        public void Frame(Pad first, Pad second)
        {
            Pad[] src = { first, second }; Pad a = Pad.None, b = Pad.None, start = (first | second) & Pad.Start;
            if (Set.Control[0] >= 0) a = src[Set.Control[0]]; if (Set.Control[1] >= 0) b = src[Set.Control[1]];
            if (Brains[0] != null) a = Brains[0].Frame(); if (Brains[1] != null) b = Brains[1].Frame(); if (start != 0 && ram[0x22] == 7) { if (Brains[0] != null) a = Pad.None; if (Brains[1] != null) b = Pad.None; }      // whoever presses A now gets the list
            M.Pad1 = (a & ~Pad.Start) | start; M.Pad2 = (b & ~Pad.Start) | start;
#if TEST
            if (Late && ram[0x22] == 7 && ram[0x114] == 1) { ram[0x114] = 9; ram[0x119] = 3; ram[0x11E] = 2; ram[0x11C] = 2; }
#endif
            Unstick(); Free(); bool was = Thrown; M.RunFrame(); Frames++;
            if (!was && Thrown && CurBatter[Bat] >= 0 && CurPitcher[1 - Bat] >= 0) { Box.Batter(Bat, CurBatter[Bat], ram[0x120 + Bat] - 1, Pos.DH).Pitches++; Box.Pitcher(1 - Bat, CurPitcher[1 - Bat]).Pitches++; }
            if (M.Jammed) { Trouble = "The cartridge program stopped."; Finished = true; }
            if (ram[0x22] >= 0x12 && !Finished) { Finished = true; Box.Finish(); }
        }

        /// <summary>A pitch is on its way to the plate. Read from the console alone, so a snapshot does not have to say it.</summary>
        bool Thrown { get { return ram[0x22] == 8 && ram[(Ptr(0x64) & 0x7FF) + 1] == 3; } }
        /// <summary>Somebody has pressed START: the console shows TIME and waits.</summary>
        public bool Paused { get { return ram[0x22] == 7 && (ram[0x198] & 1) != 0; } }

        // With the computer on both sides the cartridge can leave a runner between bases with nobody throwing, forever.
        // After 25 seconds of one play, take the fielding side's controller for a moment and throw to a base.
        int playFrames; static readonly Pad[] Throws = { Pad.Up, Pad.Right, Pad.Left, Pad.Down };
        void Unstick()
        {
            if (ram[0x22] != 0x0A || Set.Control[0] >= 0 || Set.Control[1] >= 0) { if (playFrames > 1500) { ram[0xC5] = Flag(0); ram[0xC6] = Flag(1); } playFrames = 0; return; }
            if (++playFrames <= 1500) return; int t = (playFrames - 1500) % 300, side = 1 - Half; ram[0xC5 + side] = t < 40 ? (byte)0 : Flag(side);
            if (t < 40) { Pad p = Pad.A | Throws[(playFrames - 1500) / 300 % 4]; if (side == 0) M.Pad1 = p; else M.Pad2 = p; }
        }

        int lying, lieY, lieX;
        /// <summary>A ball can come to rest in front of the side seats where no fielder may go, and the play would never end. After two seconds it rolls back within reach.</summary>
        void Free()
        {
            int o = Ptr(0x64) & 0x7FF, y = Ptr(o + 2), x = Ptr(o + 4); if (ram[0x22] != 0x0A || ram[o + 1] != 5 || ram[0x149] != 0 || y != lieY || x != lieX) { lying = 0; lieY = y; lieX = x; return; }
            if (++lying < 120) return; int back, front; BallPath.Limits(M.Cart.Prg, M.Park as Grounds, x, out back, out front); if (y <= front + 2) { y = front + 8; ram[o + 2] = (byte)y; ram[o + 3] = (byte)(y >> 8); } lying = 0;
        }

        public int Inning { get { return ram[0x114]; } }
        public int Half { get { return ram[0x115] != 0 ? 1 : 0; } }
        public int Outs { get { return ram[0x11E]; } }
        public int Balls { get { return ram[0x11D]; } }
        public int Strikes { get { return ram[0x11C]; } }
        public bool InPlay { get { return ram[0x22] == 0x0A; } }
        public bool PlayerIsHuman(int side) { return Set.Control[side] >= 0; }
        /// <summary>The reliever whom the computer will bring in when its list is open, -1: not known.</summary>
        public int NextArm(int side) { return Set.Smart && Brains[side] != null ? PlayerAt(side, Brains[side].NextArm) : -1; }
        int Bat { get { return Half; } }
        Player P(int i) { return lg.Players[i]; }

        BatLine B(int side, int who) { return Box.Batter(side, who, ram[0x120 + side] - 1, Pos.DH).Line; }
        PitLine Q(int side) { return Box.Pitcher(side, CurPitcher[side]).Line; }
        int Ptr(int zp) { return ram[zp] | ram[zp + 1] << 8; }
        void Say(string s) { LastEvent = s; EventCount++; }

        /// <summary>
        /// Puts the batter on his proper side of the plate. The cartridge bats every switch hitter left-handed, has a few men on the wrong side,
        /// and on a pitcher's card the same bit is his throwing arm.
        /// </summary>
        void Stance(int side, int pitcher)
        {
            if (CurBatter[side] < 0 || pitcher < 0) return; char hand = P(CurBatter[side]).Bats; bool left = hand == 'S' ? P(pitcher).Throws != 'L' : hand == 'L';
            int a = 0x627 + side * 16; ram[a] = (byte)(ram[a] & 0xFE | (left ? 1 : 0));
        }

        void Hook(int o)
        {
            int bat = Bat, fld = 1 - bat; if (M.Park != null) Grounds.Rule(M, o);
            switch (o)
            {
                case 0x0B34C:   // a pitcher's record was loaded; the side flag is flipped to the fielding team here
                    {
                        int side = bat, slot = ram[0x600 + side * 16] & 15, who = slotPlayer[side, slot]; if (who < 0) { Trouble = "empty pitcher slot"; return; }
                        if (Set.Control[side] < 0 && !Set.Smart) { int v = ram[0x600 + side * 16 + 13] + DiffStep[Set.Difficulty] * 8; ram[0x600 + side * 16 + 13] = (byte)Math.Min(255, v); }
                        Stance(1 - side, who); if (CurPitcher[side] == who) return;
                        bool first = CurPitcher[side] < 0; CurPitcher[side] = who; Box.Pitcher(side, who); Box.NotePitcherIn(side, who);
                        if (first) for (int i = 0; i < 9; i++) { int w = Set.Nine[side].Who[i]; if (Set.Nine[side].At[i] == Pos.P) w = who; Box.Batter(side, w, i, Set.Nine[side].At[i]); }
                        else { if (!Set.DH) Box.Batter(side, who, 8, Pos.P); Say("NOW PITCHING: " + P(who).Name.ToUpperInvariant()); }
                    }
                    break;
                case 0x0B3D4:   // a batter's record was loaded
                    {
                        int h = Inning * 2 + bat; if (h != lastHalf) { lastHalf = h; BaseWho[0] = BaseWho[1] = BaseWho[2] = -1; Box.NoteHalf(bat, Math.Max(1, Inning)); }
                        int slot = ram[0x620 + bat * 16] & 15, who = slotPlayer[bat, slot]; if (who < 0) { Trouble = "empty batter slot"; return; }
                        CurBatter[bat] = who; Stance(bat, CurPitcher[fld]); B(bat, who); playRuns.Clear(); playError = false; contact = false; playOuts = 0;
                    }
                    break;
                case 0x0B383: case 0x0AE89: if (Set.DH && M.Cpu.A == 9) M.Cpu.A = 0xFE; break;     // the ninth hitter is the DH, not the pitcher
                case 0x020A4: if (Set.DH && M.Cpu.A == 9) M.Cpu.A = 1; break;                       // so the computer has no reason to hit for him
                case 0x0C8C6: if (Set.Control[bat] < 0) M.Cpu.X = (byte)Math.Max(0, M.Cpu.X - Weaker); break;
                case 0x0AC55: playRuns.Clear(); playError = false; playOuts = 0; contact = ram[0xB9] != 0; break;
                case 0x0B5A5: { BatLine l = B(bat, CurBatter[bat]); l.AB++; l.SO++; PitLine q = Q(fld); q.SO++; q.BF++; Say("STRUCK OUT"); } break;
                case 0x0B5AF:
                    {
                        bool hbp = ram[0x11F] == 3; BatLine l = B(bat, CurBatter[bat]); PitLine q = Q(fld); q.BF++; if (hbp) { l.HBP++; q.HBP++; } else { l.BB++; q.BB++; }
                        forced = -1; Say(hbp ? "HIT BY PITCH" : "WALK");
                        if (BaseWho[0] >= 0) { if (BaseWho[1] >= 0) { if (BaseWho[2] >= 0) { forced = BaseWho[2]; forcedPit = basePit[2]; forcedEarned = baseEarned[2]; } Move(1, 2); } Move(0, 1); }
                        BaseWho[0] = CurBatter[bat]; basePit[0] = CurPitcher[fld]; baseEarned[0] = true;
                    }
                    break;
                case 0x0AC10: if (forced >= 0) { Run(forced, forcedPit, forcedEarned); B(bat, CurBatter[bat]).RBI++; } else Trouble = "walked-in run without a runner"; forced = -1; break;
                case 0x0D6B8:
                    {
                        int obj = Ptr(0x36);
                        if (obj == Ptr(0x66)) Run(CurBatter[bat], CurPitcher[fld], !playError);
                        else { int b = obj == Ptr(0x68) ? 0 : obj == Ptr(0x6A) ? 1 : 2; if (BaseWho[b] < 0) { Trouble = "run by an unknown runner"; Run(CurBatter[bat], CurPitcher[fld], true); } else Run(BaseWho[b], basePit[b], baseEarned[b] && !playError); }
                        playRuns.Add(obj);
                    }
                    break;
                case 0x0AB43: case 0x0AB9B: Q(fld).Outs++; break;
                case 0x0D78E:
                    {
                        Q(fld).Outs++; playOuts++;
                        if (!contact) { int obj = Ptr(0x36); for (int b = 0; b < 3; b++) if (obj == Ptr(0x68 + b * 2) && BaseWho[b] >= 0) { B(bat, BaseWho[b]).CS++; Say("CAUGHT STEALING"); } }
                    }
                    break;
                case 0x0ACC4: case 0x0ACD0: case 0x0ACDC: { int b = o == 0x0ACC4 ? 0 : o == 0x0ACD0 ? 1 : 2; if (BaseWho[b] >= 0) { B(bat, BaseWho[b]).SB++; Say("STOLEN BASE"); } } break;
                case 0x0B5BD: Box.Errors[fld]++; playError = true; Say("ERROR"); break;
                case 0x0B5C7:
                    {
                        BatLine l = B(bat, CurBatter[bat]); Q(fld).BF++;
                        if (playOuts < 2) l.RBI += playRuns.Count; else l.GDP++;
                        if (playOuts >= 2) Say(playOuts == 2 ? "DOUBLE PLAY" : "TRIPLE PLAY"); else if (playOuts == 1) Say("OUT");
                    }
                    break;
                case 0x0B5E8: B(bat, CurBatter[bat]).D++; Say("DOUBLE"); break;
                case 0x0B5ED: B(bat, CurBatter[bat]).T++; Say("TRIPLE"); break;
                case 0x0B5F2: B(bat, CurBatter[bat]).HR++; Q(fld).HR++; Say(playRuns.Count >= 4 ? "GRAND SLAM" : "HOME RUN"); break;
                case 0x0B5F5: { BatLine l = B(bat, CurBatter[bat]); l.H++; Q(fld).H++; Box.Hits[bat]++; if (LastEvent != "DOUBLE" && LastEvent != "TRIPLE" && LastEvent != "HOME RUN" && LastEvent != "GRAND SLAM") Say("BASE HIT"); } break;
                case 0x0B5F8: B(bat, CurBatter[bat]).AB++; break;
                case 0x0AD20: Rebase(); break;
                case 0x0AA79: for (int t = 0; t < 2; t++) if (Set.Smart && Brains[t] != null && ram[0xE0 + t] != 0) M.Cpu.A = t; break;      // the computer asked for time: the list is his, even if somebody presses A in this very frame
                case 0x0ADA5: LastSafe = Frames; break;
                case 0x0B1A7: if (CurBatter[bat] >= 0) { BatLine l = Now(bat, CurBatter[bat]); int v = l.AB == 0 ? 0 : Math.Min(999, (int)Math.Round(l.H * 1000.0 / l.AB)); ram[0x40] = (byte)(v / 100); ram[0x41] = (byte)(v / 10 % 10); ram[0x42] = (byte)(v % 10); } break;
                case 0x0B1E1: if (CurBatter[bat] >= 0) { int v = Now(bat, CurBatter[bat]).HR; if (v >= 10) { ram[0x40] = (byte)(v / 10 % 10); ram[0x41] = (byte)(v % 10); } else { ram[0x40] = (byte)v; ram[0x41] = 0x24; } } break;
                case 0x0B110:
                    if (CurPitcher[fld] >= 0)
                    {
                        double era; if (Set.SeasonPit != null) { PitLine l = Set.SeasonPit(CurPitcher[fld]), g = Q(fld); double outs = l.Outs + g.Outs, er = l.ER + g.ER; era = outs == 0 ? 0 : er * 27 / outs; } else era = P(CurPitcher[fld]).RealPit.Era;
                        if (era < 9.995) { int v = (int)Math.Round(era * 100); ram[0x40] = (byte)(v / 100); ram[0x41] = 0x25; ram[0x42] = (byte)(v / 10 % 10); ram[0x43] = (byte)(v % 10); }
                        else { int v = Math.Min(999, (int)Math.Round(era * 10)); ram[0x40] = (byte)(v / 100); ram[0x41] = (byte)(v / 10 % 10); ram[0x42] = 0x25; ram[0x43] = (byte)(v % 10); }
                    }
                    break;
            }
        }
        int forcedPit; bool forcedEarned; public int LastSafe;

        /// <summary>The numbers shown at the plate: this season with this game, or real life.</summary>
        BatLine Now(int side, int who) { if (Set.SeasonBat == null) return P(who).RealBat; BatLine l = new BatLine(); l.Add(Set.SeasonBat(who)); foreach (BatEntry e in Box.Bat[side]) if (e.Player == who) l.Add(e.Line); return l; }
        void Move(int from, int to) { BaseWho[to] = BaseWho[from]; basePit[to] = basePit[from]; baseEarned[to] = baseEarned[from]; BaseWho[from] = -1; }

        void Run(int who, int pit, bool earned)
        {
            int bat = Bat, fld = 1 - bat; B(bat, who).R++; PitLine q = Box.Pitcher(fld, pit).Line; q.R++; if (earned) q.ER++;
            Box.NoteRun(bat, Math.Max(1, Inning), pit, CurPitcher[bat]);
        }

        /// <summary>After a play, read from the runner objects who stands where (the same test the cartridge makes).</summary>
        void Rebase()
        {
            int[] who = { -1, -1, -1 }, pit = new int[3]; bool[] er = new bool[3]; int bat = Bat, fld = 1 - bat;
            for (int k = 0; k < 4; k++)
            {
                int obj = Ptr(0x66 + k * 2), st = ram[(obj + 1) & 0x7FF]; if (st >= 0x0F) continue; int b = st < 7 ? 0 : st < 0x0B ? 1 : 2;
                if (k == 0) { who[b] = CurBatter[bat]; pit[b] = CurPitcher[fld]; er[b] = !playError; }
                else if (BaseWho[k - 1] >= 0) { who[b] = BaseWho[k - 1]; pit[b] = basePit[k - 1]; er[b] = baseEarned[k - 1]; }
            }
            for (int b = 0; b < 3; b++) { BaseWho[b] = who[b]; basePit[b] = pit[b]; baseEarned[b] = er[b]; }
        }

        // ------------------------------------------------------------------ snapshots

        /// <summary>The whole running game: the console and everything the record keeper remembers. Belongs to the same CartSetup; take it between two frames. For games of two persons (NetPlay): what the
        /// computer manager has in mind (Brain) is not in it, so a computer side may decide otherwise afterwards.</summary>
        public byte[] SaveGame()
        {
            MemoryStream ms = new MemoryStream(); BinaryWriter w = new BinaryWriter(ms); byte[] c = M.SaveState(); w.Write((byte)2); w.Write((byte)Set.Team[0]); w.Write((byte)Set.Team[1]); w.Write(c.Length); w.Write(c); w.Write((byte)M.Pad1); w.Write((byte)M.Pad2); w.Write(M.Jammed);
            w.Write(Set.Mercy); w.Write((byte)Set.Difficulty); w.Write(Set.Smart); w.Write((byte)lying); w.Write(lieY); w.Write(lieX); w.Write(Frames); w.Write(Finished); w.Write(Trouble ?? ""); for (int i = 0; i < 2; i++) { w.Write(CurPitcher[i]); w.Write(CurBatter[i]); } for (int i = 0; i < 3; i++) { w.Write(BaseWho[i]); w.Write(BaseWho[i] >= 0 ? basePit[i] : -1); w.Write(baseEarned[i]); }
            w.Write(lastHalf); w.Write(forced); w.Write(forced >= 0 ? forcedPit : -1); w.Write(forcedEarned); w.Write(playError); w.Write(contact); w.Write(playOuts); w.Write(playFrames); w.Write(LastSafe); w.Write(EventCount); w.Write(LastEvent); w.Write((byte)playRuns.Count); foreach (int o in playRuns) w.Write(o); Box.SaveRunning(w); w.Flush(); return ms.ToArray();
        }

        /// <summary>
        /// Takes up a snapshot, on this or another computer. A damaged or foreign one is refused with InvalidDataException, and the game is as it was before. Who watches the console (views, sound, announcer) sees a jump:
        /// a game that is on the screen gets a new CartGame instead, with new views (LiveScreen does so).
        /// </summary>
        public void LoadGame(byte[] s)
        {
            byte[] was = SaveGame(); try { Load(s); } catch (Exception e) { if (!(e is InvalidDataException || e is EndOfStreamException || e is ArgumentException || e is FormatException)) throw; Load(was); throw new InvalidDataException("This snapshot does not belong to this game."); }
        }
        void Load(byte[] s)
        {
            BinaryReader r = new BinaryReader(new MemoryStream(s)); if (r.ReadByte() != 2 || r.ReadByte() != Set.Team[0] || r.ReadByte() != Set.Team[1]) throw new InvalidDataException(); int n = r.ReadInt32(); if (n < 0 || n > 65536) throw new InvalidDataException(); byte[] c = r.ReadBytes(n); Pad p1 = (Pad)r.ReadByte(), p2 = (Pad)r.ReadByte(); bool jam = r.ReadBoolean(), mercy = r.ReadBoolean(); int dif = r.ReadByte(); bool smart = r.ReadBoolean(); int still = r.ReadByte(), ly = r.ReadInt32(), lx = r.ReadInt32(); if (dif >= DiffStep.Length || still >= 120) throw new InvalidDataException();
            int frames = r.ReadInt32(); bool fin = r.ReadBoolean(); string trouble = r.ReadString(); int[] v = new int[16]; bool[] be = new bool[3]; int k = 0; for (int i = 0; i < 2; i++) { v[k++] = Man(r, i); v[k++] = Man(r, i); } for (int i = 0; i < 3; i++) { v[k++] = Man(r, -1); v[k++] = Man(r, -1); be[i] = r.ReadBoolean(); }
            int half = r.ReadInt32(), force = Man(r, -1), forcePit = Man(r, -1); bool fe = r.ReadBoolean(), pe = r.ReadBoolean(), co = r.ReadBoolean(); int po = r.ReadInt32(), pf = r.ReadInt32(), safe = r.ReadInt32(), ec = r.ReadInt32(); string ev = r.ReadString(); int[] runs = new int[r.ReadByte()]; for (int i = 0; i < runs.Length; i++) runs[i] = r.ReadInt32();
            BoxScore b = BoxScore.LoadRunning(r); if (frames < 0 || !b.Sane(lg.Players.Count) || b.Away != Set.Team[0] || b.Home != Set.Team[1] || b.DH != Set.DH) throw new InvalidDataException();
            for (int t = 0; t < 2; t++) { foreach (BatEntry e in b.Bat[t]) Dressed(e.Player, t); foreach (PitEntry e in b.Pit[t]) Dressed(e.Player, t); }
            M.LoadState(c); M.Pad1 = p1; M.Pad2 = p2; M.Jammed = jam; Mercy(mercy); Set.Difficulty = dif; Set.Smart = smart; lying = still; lieY = ly; lieX = lx; Frames = frames; Finished = fin; Trouble = trouble == "" ? null : trouble; k = 0; for (int i = 0; i < 2; i++) { CurPitcher[i] = v[k++]; CurBatter[i] = v[k++]; } for (int i = 0; i < 3; i++) { BaseWho[i] = v[k++]; basePit[i] = v[k++]; baseEarned[i] = be[i]; }
            lastHalf = half; forced = force; forcedPit = forcePit; forcedEarned = fe; playError = pe; contact = co; playOuts = po; playFrames = pf; LastSafe = safe; EventCount = ec; LastEvent = ev; playRuns.Clear(); playRuns.AddRange(runs); Box.Take(b);
        }
        /// <summary>The number of a dressed man of this side (-1: of either), or -1 for nobody.</summary>
        int Man(BinaryReader r, int side) { int v = r.ReadInt32(); if (v != -1) Dressed(v, side); return v; }
        void Dressed(int who, int side) { if (who >= 0) for (int t = 0; t < 2; t++) for (int i = 0; i < 16; i++) if ((side < 0 || side == t) && slotPlayer[t, i] == who) return; throw new InvalidDataException(); }

        /// <summary>A check number of the console: its memory and its clock.</summary>
        public uint Sum() { uint h = 2166136261; for (int i = 0; i < ram.Length; i++) h = unchecked((h ^ ram[i]) * 16777619); long c = M.Cycles; for (int i = 0; i < 8; i++) { h = unchecked((h ^ (byte)c) * 16777619); c >>= 8; } return h; }
        /// <summary>A check number of what the game is played with: program and pictures of the cartridge with rosters, uniforms and ballpark written in, and the rules. Both sides of a live game must have the same.</summary>
        public uint Finger()
        {
            uint h = 2166136261; foreach (byte v in code) h = unchecked((h ^ v) * 16777619); foreach (byte v in M.Cart.Chr) h = unchecked((h ^ v) * 16777619); foreach (int v in new int[] { Set.DH ? 1 : 0, Set.Mercy ? 1 : 0, Set.Difficulty, Set.Smart ? 1 : 0, Set.Seed, Set.Control[0], Set.Control[1], Set.SeasonBat == null ? 0 : 1, Set.Team[0], Set.Team[1] }) h = unchecked((h ^ (uint)v) * 16777619);
            if (M.Park != null) foreach (char q in ((Grounds)M.Park).Code) h = unchecked((h ^ q) * 16777619); foreach (int w in slotPlayer) h = unchecked((h ^ (uint)w) * 16777619); return h;
        }

        /// <summary>True between pitches, when the game can be handed to the simulator.</summary>
        public bool Quiet { get { int s = ram[0x22]; return Box.Bat[0].Count > 0 && CurBatter[Bat] >= 0 && (s == 0x11 || (s == 6 || s == 7) && ram[0x21] >= 0x10 | s == 7); } }

        public SimGame.Handoff ToHandoff()
        {
            SimGame.Handoff h = new SimGame.Handoff(); h.Inning = Math.Max(1, Inning); h.Half = Bat; h.Outs = Math.Min(2, Outs);
            for (int t = 0; t < 2; t++)
            {
                h.Pitcher[t] = CurPitcher[t]; h.Slot[t] = (ram[0x120 + t] - 1) % 9; Lineup l = Set.Nine[t].Clone(); bool mound = false;
                for (int s = 0; s < 16; s++)
                {
                    int v = ram[0x640 + t * 16 + s]; if (v == 0xFE && Set.DH) v = 9; else if (v == 9 && Set.DH) continue;
                    if (v >= 1 && v <= 9 && slotPlayer[t, s] >= 0) { l.Who[v - 1] = slotPlayer[t, s]; if (v == 9 && !Set.DH && slotPlayer[t, s] == CurPitcher[t]) mound = true; }
                }
                if (mound) l.Who[8] = CurPitcher[t]; h.Nine[t] = l;      // after a return to an earlier relief pitcher the cartridge lists two men for the ninth place
            }
            for (int i = 0; i < 3; i++) { h.Bases[i] = BaseWho[i]; if (BaseWho[i] >= 0) { h.BasePit[i] = basePit[i]; h.BaseEarned[i] = baseEarned[i]; } }
            return h;
        }
    }

    /// <summary>Three-letter club abbreviations squeezed into the 16x8 pixels the cartridge reserves for its two-letter ones.</summary>
    static class MiniFont
    {
        static readonly Dictionary<char, string> G = new Dictionary<char, string> {
            {'A',".##.#..##..######..##..##..#"},{'B',"###.#..##..####.#..##..####."},{'C',".####...#...#...#...#....###"},{'D',"###.#..##..##..##..##..####."},{'E',"#####...#...###.#...#...####"},
            {'F',"#####...#...###.#...#...#..."},{'H',"#..##..##..######..##..##..#"},{'I',"#######"},{'K',"#..##.#.##..#...##..#.#.#..#"},{'L',"#...#...#...#...#...#...####"},
            {'M',"#...###.###.#.##.#.##...##...##...#"},{'N',"#..###.###.##.###.###..##..#"},{'O',".##.#..##..##..##..##..#.##."},{'P',"###.#..##..####.#...#...#..."},{'R',"###.#..##..####.##..#.#.#..#"},
            {'S',".####...#....##....#...####."},{'T',"####.#...#...#...#...#...#.."},{'W',"#...##...##...##.#.##.#.###.###...#"},{'X',"#..##..#.##..##..##.#..##..#"},{'Y',"#...##...#.#.#...#....#....#....#.."},{'G',".####...#...#.###..##..#.###"},{'U',"#..##..##..##..##..##..#.##."},{'V',"#..##..##..##..##..#.##..##."} };
        public static void Tiles(string abbr, out byte[] left, out byte[] right)
        {
            left = new byte[8]; right = new byte[8]; int total = abbr.Length - 1; foreach (char c in abbr) total += Width(c); int x = Math.Max(0, (16 - total) / 2);
            if (total > 16) x = 0;
            foreach (char c in abbr)
            {
                string g; if (!G.TryGetValue(c, out g)) continue; int w = Width(c);
                for (int y = 0; y < 7; y++) for (int i = 0; i < w; i++) if (y * w + i < g.Length && g[y * w + i] == '#') { int px = x + i; if (px < 8) left[y] |= (byte)(0x80 >> px); else if (px < 16) right[y] |= (byte)(0x80 >> (px - 8)); }
                x += w + (total > 16 ? 0 : 1);
            }
        }
        static int Width(char c) { return c == 'I' ? 1 : c == 'M' || c == 'W' || c == 'Y' ? 5 : 4; }
    }
}

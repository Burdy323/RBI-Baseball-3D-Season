// Follows one saved play: BrainLab ROM DATA state frames every
using System; using System.IO; using System.Text; using RbiSeason.Game; using RbiSeason.Nes;
static class BrainLab
{
    static int W(byte[] r, int a) { return r[a & 2047] | r[a + 1 & 2047] << 8; }
    public static string Line(CartGame g)
    {
        byte[] r = g.M.Ram; StringBuilder s = new StringBuilder(); s.AppendFormat("{0,6} st{1:X2} o{2} held{3} base{4} DC{5} by{6:X}", g.Frames, r[0x22], r[0x11E], r[0x149], r[0x184], r[0xDC], r[W(r, 0x62) & 2047]);
        for (int t = 0; t < 14; t++) { int p = W(r, 0x64 + 2 * t); if (t > 0 && t < 5 && r[p + 1 & 2047] >= 0x11) continue; s.AppendFormat(" {0:X}:{1:X}({2:X},{3:X}{4})", t, r[p + 1 & 2047], W(r, p + 2), W(r, p + 4), t == 0 ? " h" + r[p + 9 & 2047] : t < 5 ? " r" + r[p + 10 & 2047].ToString("X") + "v" + r[p + 9 & 2047] + "t" + r[p + 12 & 2047] : ""); }
        return s + " [" + (g.Brains[0] != null ? g.Brains[0].Status : "") + " | " + g.Brains[1].Status + "]";
    }

    // A person bats (side 0, buttons made up here), the computer manager fields. trick: men on first and third, the one on first steals, the other goes home when the ball is thrown to second.
    // rundown: man on first steals, then runs to and fro between two columns. double: man on first, ground balls (the hit is written into memory). go: man on first and second both run with the pitch.
    static string Scene(byte[] rom, League lg, string what, int seed, int lo, int hi, bool talk)
    {
        Season s = new Season(lg, 3); CartSetup c = s.Dress(s.Pending()[0]); c.Seed = seed; c.Difficulty = 3; c.Control[0] = 0; CartGame g = new CartGame(rom, c); g.M.Mute = g.M.Ppu.NoDraw = true; byte[] r = g.M.Ram; StringBuilder o = new StringBuilder(); int n = 0;
        while (r[0x22] != 6 && n++ < 6000) g.Frame(Pad.None, Pad.None); r[0xB3] = 1; r[0xB6] = 0x80; if (what == "steal") { r[0xB6] = (byte)(0x80 | lo); } if (what == "trick") { r[0xB5] = 1; r[0xB8] = 0x80; } if (what == "go") { r[0xB4] = 1; r[0xB7] = 0x80; } if (what != "double") r[0x11E] = (byte)(seed % 2);
        for (int b = 0; b < 3; b++) g.BaseWho[b] = r[0xB3 + b] != 0 ? c.Nine[0].Who[6 + b] : -1; bool back = false, away = false, hit = false; int eight = 0, throws = 0, last = -1, outs = r[0x11E], start = -1; g.Brains[1].Log = delegate(string q) { o.AppendLine("     " + g.Frames + " " + q); };
        for (int f = 0; f < 4000; f++)
        {
            int st = r[0x22], ball = W(r, 0x64), bst = r[ball + 1 & 2047], run = W(r, 0x68), rx = W(r, run + 4); Pad p = Pad.None;
            if (what == "double") { if (st == 0x0A && !hit && bst == 3) { hit = true; int[] vx = { -330, -200, 200, 330 }; Put(r, 0x13C, 250); Put(r, 0x13E, vx[seed & 3]); Put(r, 0x140, 120); } if (st == 8 && bst == 3 && r[ball + 2 & 2047] > 0x84) p = Pad.A; if (st == 0x0A) p = Pad.None; }
            else
            {
                if (st == 8) p = Pad.B | Pad.Up; if (what == "steal") { p = st == 8 && eight++ < 4 ? Pad.B | Pad.Up : Pad.None; } if (what == "go" && st == 8) p = f / 6 % 2 == 0 ? Pad.B | Pad.Up : Pad.B | Pad.Left;
                if (st == 0x0A) { if ((bst == 0x0B || bst == 0x0D) && r[0xDC] == 2) away = true; p = what == "trick" ? away ? Pad.B | Pad.Down : Pad.B | Pad.Up : what == "go" ? f / 6 % 2 == 0 ? Pad.B | Pad.Up : Pad.B | Pad.Left : Pad.None; if (what == "steal") p = Pad.None; if (what == "rundown") { if (!back && rx < lo) back = true; else if (back && rx > hi) back = false; p = !back ? Pad.B | Pad.Up : f % 8 < 3 ? Pad.A | Pad.Right : Pad.Right; } }
            }
            if (st == 0x0A && start < 0) start = f; if (st == 0x0A && bst == 0x0D && last != 0x0D) throws++; last = st == 0x0A ? bst : -1; if (talk && (st == 0x0A || what == "steal" && st >= 8) && f % (what == "steal" ? 6 : 15) == 0) o.AppendLine(Line(g)); g.Frame(p, Pad.None);
            if (start >= 0 && r[0x22] != 0x0A && r[0x22] != 9) return string.Format("{0} seed {1}: outs {2}->{3} runs {4} bases {5}{6}{7} throws {8} frames {9}\n{10}", what, seed, outs, r[0x11E], r[0x118], r[0xB3], r[0xB4], r[0xB5], throws, f - start, o);
        }
        return what + " seed " + seed + ": NO END\n" + o;
    }
    // Two people: one steals (base 2 or 3), the other pitches down the middle and throws to that base "wait" frames after the catch. Gives safe or out, and the frames between runner and ball.
    static string Duel(byte[] rom, League lg, int to, int speed, int pitch, int wait, int seed, byte[] park)
    {
        Season s = new Season(lg, 3); CartSetup c = s.Dress(s.Pending()[0]); c.Seed = seed; c.Control[0] = 0; c.Control[1] = 1; CartGame g = new CartGame(rom, c); g.M.Mute = g.M.Ppu.NoDraw = true; byte[] r = g.M.Ram; int n = 0, held = -1, safe = -1; while (r[0x22] != 6 && n++ < 6000) g.Frame(Pad.None, Pad.None);
        int b = to - 2; r[0xB3] = r[0xB4] = 0; r[0xB3 + b] = 1; r[0xB6 + b] = (byte)speed; g.BaseWho[0] = g.BaseWho[1] = -1; g.BaseWho[b] = c.Nine[0].Who[6]; int outs = r[0x11E], go = 0; Pad way = to == 2 ? Pad.Up : Pad.Left, sp = pitch == 0 ? Pad.Up : pitch == 2 ? Pad.Down : Pad.None;
        for (int f = 0; f < 1500; f++)
        {
            int st = r[0x22]; Pad p1 = Pad.None, p2 = Pad.None; if (st == 7 && f > 40 + seed * 7) p2 = sp | (f % 8 < 4 ? Pad.A : Pad.None); if (st == 8) { p2 = sp; if (go++ < 4) p1 = Pad.B | way; }
            if (st == 9 && r[0xB9] != 0) return "hit"; if (st == 0x0A)
            {
                if (r[0x149] != 0 && held < 0) held = f; if (held >= 0 && f >= held + wait && r[0x149] != 0 && r[0x184] != to) p2 = (f - held - wait) % 8 < 2 ? Pad.None : way | Pad.A;
                if (r[0x11E] > outs) return "OUT at " + (f - held); int o = W(r, 0x64 + 2 * (to)); int run = r[o + 1 & 2047]; if (safe < 0 && run == 4 * to) { safe = f - held; } if (safe >= 0 && r[0x184] == to) return "safe " + safe + " ball " + (f - held);
            }
            if (go > 0 && st == 7) return "over, safe " + safe; g.Frame(p1, p2);
        }
        return "long safe " + safe;
    }
    static void Put(byte[] r, int a, int v) { r[a] = (byte)v; r[a + 1] = (byte)(v >> 8); }
    static void Main(string[] a)
    {
        byte[] rom = File.ReadAllBytes(a[0]), prg = new byte[65536]; Buffer.BlockCopy(rom, 16, prg, 0, 65536); Season.TestSeed = 77; League lg = League.Load(Path.Combine(a[1], "1987.txt"), prg);
        if (a[2] == "duel") { foreach (int to in new int[] { 2, 3 }) for (int pitch = 0; pitch < 3; pitch++) foreach (int sp in new int[] { 120, 135, 150, 165 }) { string o = "to " + to + " pitch " + pitch + " speed " + sp + ":"; for (int k = 0; k < 3; k++) o += "  [" + Duel(rom, lg, to, sp, pitch, int.Parse(a[3]), k, null) + "]"; Console.WriteLine(o); } return; }
        if (a[2] == "scene") { for (int i = 0; i < int.Parse(a[4]); i++) if (a[3] == "rundown") Console.Write(Scene(rom, lg, a[3], i, 0x1B0 - i % 4 * 12, 0x1DC - i % 3 * 10, a.Length > 5)); else Console.Write(Scene(rom, lg, a[3], i, 0, 0, a.Length > 5)); return; }
        Season s = new Season(lg, 3); CartSetup c = s.Dress(s.Pending()[0]); c.Seed = 5; CartGame g = new CartGame(rom, c); g.M.LoadState(File.ReadAllBytes(a[2])); g.M.Mute = g.M.Ppu.NoDraw = true;
        int n = int.Parse(a[3]), e = int.Parse(a[4]); for (int i = 0; i < n; i++) { if (i % e == 0) Console.WriteLine(Line(g)); g.Frame(Pad.None, Pad.None); }
    }
}

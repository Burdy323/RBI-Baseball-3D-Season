// Plays whole games on the cartridge code and compares our box score with the cartridge's own counters.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices; using System.Text; using System.Threading; using RbiSeason.Game; using RbiSeason.Nes;
static class BridgeTest
{
    static byte[] rom, prg; static string dir, shots; static int fails; static bool fast = true;
    static string Unstick(string st)
    {
        League lg = League.Load(Path.Combine(dir, "1987.txt"), prg); Season s = new Season(lg, 3); CartGame g = new CartGame(rom, s.Dress(s.Pending()[0])); g.M.LoadState(File.ReadAllBytes(st)); g.M.Mute = g.M.Ppu.NoDraw = true; int n = 0;
        while (g.M.Ram[0x22] == 0x0A && n < 6000) { g.Frame(Pad.None, Pad.None); n++; } int c = n; while (n < c + 3000) { g.Frame(Pad.None, Pad.None); n++; }
        if (c >= 6000) fails++; return "frozen play released after " + c + " frames, computer flags " + g.M.Ram[0xC5].ToString("X2") + g.M.Ram[0xC6].ToString("X2") + ", then outs " + g.Outs + " inning " + g.Inning;
    }
    // The no-draw path must not change the game: same RAM every 500 frames for the first few innings.
    static string Same()
    {
        League lg = League.Load(Path.Combine(dir, "1987.txt"), prg); Season s = new Season(lg, 3); Matchup m = s.Pending()[0]; CartSetup c = s.Dress(m); c.Seed = 1; CartGame a = new CartGame(rom, c), b = new CartGame(rom, c); a.M.Mute = b.M.Mute = true; b.M.Ppu.NoDraw = true;
        for (int f = 0; f < 15000; f++) { a.Frame(Pad.None, Pad.None); b.Frame(Pad.None, Pad.None); if (f % 500 == 499) for (int i = 0; i < 2048; i++) if (a.M.Ram[i] != b.M.Ram[i]) { Interlocked.Increment(ref fails); return "NO-DRAW DIFFERS at frame " + f + " ram " + i.ToString("X3"); } }
        return "no-draw run identical over 15000 frames";
    }
    static void Shot(CartGame g, string name)
    {
        using (Bitmap b = new Bitmap(256, 240, PixelFormat.Format32bppRgb)) { BitmapData d = b.LockBits(new Rectangle(0, 0, 256, 240), ImageLockMode.WriteOnly, b.PixelFormat); int[] px = new int[61440]; for (int i = 0; i < px.Length; i++) px[i] = Ppu.Rgb[g.M.Ppu.Frame[i]]; Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); b.Save(Path.Combine(shots, name + ".png"), ImageFormat.Png); }
    }
    static string Play(int year, int idx, bool shoot, bool leave)
    {
        StringBuilder sb = new StringBuilder(); League lg = League.Load(Path.Combine(dir, year + ".txt"), prg); Season s = new Season(lg, 3); int skip = idx * 137 % 1500; Matchup m = null;
        for (int d = 0; d < 6 + idx; d++) s.FinishDay();
        List<Matchup> pend = s.Pending(); while (pend.Count == 0) { s.FinishDay(); pend = s.Pending(); } m = pend[skip % pend.Count];
        CartSetup c = s.Dress(m); c.Seed = idx + 1; CartGame g = new CartGame(rom, c); g.M.Mute = true; int n = 0; bool sb1 = false, b1 = false; string bad = ""; int inPlay = 0, longest = 0;
        while (!g.Finished && g.Frames < 140000)
        {
            g.M.Ppu.NoDraw = fast && !(shoot && g.Frames < 900); g.Frame(Pad.None, Pad.None); n++;
            if (shoot && !sb1 && g.M.Ram[0x22] == 3 && g.Frames > 60) { sb1 = true; Shot(g, "br" + idx + "a"); }
            if (shoot && !b1 && g.M.Ram[0x22] == 7 && g.Frames > 700) { b1 = true; Shot(g, "br" + idx + "b"); }
            if (g.M.Ram[0x22] == 7 && g.M.Ram[0x11F] == 0) for (int b = 0; b < 3; b++) if ((g.BaseWho[b] >= 0) != (g.M.Ram[0xB3 + b] != 0) && bad.Length < 60) bad += " base" + b + "@" + g.Frames;
            if (g.M.Ram[0x22] == 0x0A) { if (++inPlay == 4000) { g.M.Ppu.NoDraw = false; g.Frame(Pad.None, Pad.None); Shot(g, "stuck" + idx); File.WriteAllBytes(Path.Combine(shots, "stuck" + idx + ".st"), g.M.SaveState()); bad += " STUCK@" + g.Frames; break; } if (inPlay > longest) longest = inPlay; } else inPlay = 0;
            if (g.Trouble != null) { bad += " TROUBLE:" + g.Trouble + "@" + g.Frames; g.Trouble = null; if (bad.Length > 300) break; }
            if (leave && g.Inning == 5 && g.Quiet) { SimGame.Resume(s, m, g.Box, g.ToHandoff()); break; }
        }
        BoxScore x = g.Box; byte[] r = g.M.Ram; sb.AppendFormat("{0} {1}{2} {3} f{4} inn{5} {6}-{7} ", year, lg.Teams[x.Away].Abbr, "@" + lg.Teams[x.Home].Abbr, m.DH ? "DH" : "  ", g.Frames, g.Inning, x.Runs[0], x.Runs[1]);
        if (!g.Finished && !leave) bad += " NOT FINISHED state " + r[0x22].ToString("X2") + " mode " + r[0x21].ToString("X2");
        for (int t = 0; t < 2; t++)
        {
            BatLine a = new BatLine(); PitLine p = new PitLine(); foreach (BatEntry e in x.Bat[t]) a.Add(e.Line); foreach (PitEntry e in x.Pit[1 - t]) p.Add(e.Line);
            int k = 0x660 + t * 16; if (!leave) { int[] want = { r[k], r[k + 1], r[k + 2], r[k + 3], r[k + 4], r[k + 5], r[k + 6], r[k + 7], r[0x118 + t] }, have = { a.AB, a.H, a.D, a.T, a.HR, a.SO, a.BB + a.HBP, a.SB, x.Runs[t] }; string[] nm = { "AB", "H", "2B", "3B", "HR", "SO", "BB", "SB", "R" }; for (int i = 0; i < 9; i++) if (want[i] != have[i]) bad += " " + nm[i] + t + ":" + have[i] + "/" + want[i]; if (x.Errors[t] != r[k + 8]) bad += " E" + t; }
            if (a.R != x.Runs[t] || p.R != x.Runs[t] || p.H != a.H || p.SO != a.SO) bad += " sums" + t; int li = 0; foreach (int v in x.Line[t]) if (v > 0) li += v; if (li != x.Runs[t]) bad += " line" + t;
            if (t == 0) sb.AppendFormat("longest play {0} ", longest);
            sb.AppendFormat("[{0}: {1}/{2} hr{3} k{4} bb{5} sb{6} cs{7} e{8} outs{9} arms{10} bats{11}] ", t, a.H, a.AB, a.HR, a.SO, a.BB, a.SB, a.CS, x.Errors[t], p.Outs, x.Pit[t].Count, x.Bat[t].Count);
        }
        if (bad != "") { Interlocked.Increment(ref fails); sb.Append(" ***").Append(bad); }
        if (idx == 0) { foreach (int t in new int[] { 0, 1 }) { sb.AppendLine(); foreach (BatEntry e in x.Bat[t]) sb.AppendFormat("  {0}{1} {2} {3}-{4} r{5} rbi{6}", e.Order + 1, lg.Players[e.Player].Last, League.PosName(e.At), e.Line.H, e.Line.AB, e.Line.R, e.Line.RBI); sb.AppendLine(); foreach (PitEntry e in x.Pit[t]) sb.AppendFormat("  {0}{1} {2}ip {3}h {4}r {5}er {6}bb {7}k", e.Dec, lg.Players[e.Player].Last, e.Line.IpText, e.Line.H, e.Line.R, e.Line.ER, e.Line.BB, e.Line.SO); } }
        s.Apply(m, x); return sb.ToString();
    }
    static int Main(string[] a)
    {
        rom = File.ReadAllBytes(a[0]); prg = new byte[65536]; Buffer.BlockCopy(rom, 16, prg, 0, 65536); dir = a[1]; shots = a[2]; int n = int.Parse(a[3]); bool leave = a.Length > 4 && a[4] == "leave"; int from = a.Length > 4 && !leave ? int.Parse(a[4]) : 0;
        string[] o = new string[n]; Thread[] th = new Thread[n]; System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < n; i++) { int k = i; th[i] = new Thread(delegate() { try { o[k] = Play(1986 + (k & 1), k + from, k + from < 2 && !leave, leave); } catch (Exception e) { o[k] = "EXC " + e; Interlocked.Increment(ref fails); } }); th[i].Start(); }
        foreach (string f in Directory.GetFiles(shots, "stuck*.st")) Console.WriteLine(Unstick(f));
        string same = leave ? "" : Same();
        foreach (Thread t in th) t.Join(); Console.WriteLine(same); foreach (string s in o) Console.WriteLine(s); Console.WriteLine("{0:F0}s, {1} failed", sw.Elapsed.TotalSeconds, fails); return fails;
    }
}

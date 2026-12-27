// Calibration and consistency checks for the season simulator.
using System; using System.Collections.Generic; using System.IO; using RbiSeason.Game;
static class SimTest
{
    static byte[] prg;
    static League Open(int y) { return League.Load(Path.Combine(dir, y + ".txt"), prg); } static string dir;
    static int fails; static void Check(bool ok, string what) { if (!ok) { fails++; Console.WriteLine("FAIL " + what); } }
    static int Main(string[] a)
    {
        byte[] rom = File.ReadAllBytes(a[0]); prg = new byte[65536]; Buffer.BlockCopy(rom, 16, prg, 0, 65536); dir = a[1]; int year = int.Parse(a[2]), n = int.Parse(a[3]);
        double[] wsum = new double[26]; BatLine tb = new BatLine(); PitLine tp = new PitLine(); int games = 0; double homeW = 0; League lg = Open(year); List<double> top = new List<double>(); int cg = 0, sv = 0; double err = 0, topW = 0, lowW = 0;
        Season s = null; System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
        for (int k = 0; k < n; k++)
        {
            s = new Season(Open(year), 3); lg = s.Lg; int guard = 0;
            while (!s.SeasonOver && guard++ < 400) s.FinishDay();
            Check(s.SeasonOver, "season finished"); int tw = 0, tl = 0, mx = 0, mn = 162;
            foreach (Team t in lg.Teams) { Record r = s.Rec[t.Index]; wsum[t.Index] += r.W; tw += r.W; tl += r.L; mx = Math.Max(mx, r.W); mn = Math.Min(mn, r.W); Check(r.G >= 162 && r.G <= 163, "162 games " + t.Code + " " + r.G); }
            topW += mx; lowW += mn; Check(tw == tl, "wins equal losses");
            foreach (BoxScore b in s.Results)
            {
                Check(b != null, "all games played"); if (b == null) continue; games++; if (b.WinnerSide == 1) homeW++; err += b.Errors[0] + b.Errors[1]; Check(b.Runs[0] != b.Runs[1], "no ties");
                for (int q = 0; q < 2; q++)
                {
                    int r = 0, h = 0, pr = 0, li = 0, w = 0, l = 0, o = 0; foreach (BatEntry e in b.Bat[q]) { r += e.Line.R; h += e.Line.H; } foreach (PitEntry e in b.Pit[1 - q]) { pr += e.Line.R; o += e.Line.Outs; } foreach (int v in b.Line[q]) if (v > 0) li += v; foreach (PitEntry e in b.Pit[q]) { w += e.Line.W; l += e.Line.L; cg += e.Line.CG; sv += e.Line.SV; }
                    Check(r == b.Runs[q] && pr == b.Runs[q] && li == b.Runs[q], "runs add up"); Check(h == b.Hits[q], "hits add up"); Check(w + l == 1 && w == (b.WinnerSide == q ? 1 : 0), "one decision per side");
                    Check(q == 1 || o % 3 == 0, "road half innings complete");
                }
            }
            for (int i = 0; i < lg.Players.Count; i++) { tb.Add(s.Bat[i]); tp.Add(s.Pit[i]); }
        }
        Console.WriteLine("{0} seasons in {1:F1}s", n, sw.Elapsed.TotalSeconds);
        BatLine rb = new BatLine(); PitLine rp = new PitLine(); foreach (Player p in lg.Players) { rb.Add(p.RealBat); rp.Add(p.RealPit); }
        double g2 = games * 2.0, rg = 26 * 162.0;
        Console.WriteLine("            sim    real(data)"); Action<string, double, double> row = delegate(string t, double x, double y) { Console.WriteLine("{0,-8}{1,8:F3}{2,8:F3}", t, x, y); };
        row("R/G", tb.R / g2, rb.R / rg); row("AVG", tb.Avg, rb.Avg); row("OBP", tb.Obp, rb.Obp); row("SLG", tb.Slg, rb.Slg); row("HR/G", tb.HR / g2, rb.HR / rg); row("SO/G", tb.SO / g2, rb.SO / rg); row("BB/G", tb.BB / g2, rb.BB / rg); row("SB/G", tb.SB / g2, rb.SB / rg); row("CS/G", tb.CS / g2, rb.CS / rg); row("GDP/G", tb.GDP / g2, rb.GDP / rg); row("SF/G", tb.SF / g2, rb.SF / rg); row("SH/G", tb.SH / g2, rb.SH / rg); row("ERA", tp.Era, rp.Era); row("CG%", cg / g2, rp.CG / rg); row("SV%", sv / g2, rp.SV / rg);
        Console.WriteLine("home win {0:F3}  err/team-game {1:F2}  best {2:F1} worst {3:F1}", homeW / games, err / g2, topW / n, lowW / n);
        double mx1 = 0, my = 0, sxy = 0, sxx = 0, syy = 0; for (int i = 0; i < 26; i++) { double x = wsum[i] / n - 81, y = lg.Teams[i].RealW - 81; sxy += x * y; sxx += x * x; syy += y * y; mx1 += Math.Abs(x - y); my++; }
        Console.WriteLine("win correlation with reality {0:F2}, mean abs error {1:F1}", sxy / Math.Sqrt(sxx * syy), mx1 / my);
        foreach (Team t in lg.Teams) Console.Write("{0} {1:F0}({2})  ", t.Abbr, wsum[t.Index] / n, t.RealW); Console.WriteLine();
        List<Player> pl = new List<Player>(lg.Players); pl.Sort(delegate(Player x, Player y) { return s.Bat[y.Index].HR.CompareTo(s.Bat[x.Index].HR); });
        for (int i = 0; i < 8; i++) { BatLine b = s.Bat[pl[i].Index], r = pl[i].RealBat; Console.WriteLine("{0,-18} G{1} .{2:000} HR{3} RBI{4} R{5} SB{6} | real G{7} .{8:000} HR{9} RBI{10} R{11} SB{12}", pl[i].Name, b.G, b.Avg * 1000, b.HR, b.RBI, b.R, b.SB, r.G, r.Avg * 1000, r.HR, r.RBI, r.R, r.SB); }
        pl.Sort(delegate(Player x, Player y) { return s.Pit[y.Index].W.CompareTo(s.Pit[x.Index].W); });
        for (int i = 0; i < 6; i++) { PitLine b = s.Pit[pl[i].Index], r = pl[i].RealPit; Console.WriteLine("{0,-18} {1}-{2} {3:F2} GS{4} IP{5} K{6} CG{7} | real {8}-{9} {10:F2} GS{11} IP{12} K{13} CG{14}", pl[i].Name, b.W, b.L, b.Era, b.GS, b.IpText, b.SO, b.CG, r.W, r.L, r.Era, r.GS, r.IpText, r.SO, r.CG); }
        pl.Sort(delegate(Player x, Player y) { return s.Pit[y.Index].SV.CompareTo(s.Pit[x.Index].SV); }); for (int i = 0; i < 4; i++) { PitLine b = s.Pit[pl[i].Index], r = pl[i].RealPit; Console.WriteLine("{0,-18} SV{1} G{2} IP{3} {4:F2} | real SV{5} G{6} IP{7}", pl[i].Name, b.SV, b.G, b.IpText, b.Era, r.SV, r.G, r.IpText); }
        foreach (Series q in s.Post) Console.WriteLine("{0}: {1} {2} - {3} {4}", q.Name, lg.Teams[q.High].Abbr, q.HighW, q.LowW, lg.Teams[q.Low].Abbr);
        string tmp = Path.Combine(Path.GetTempPath(), "rbi_test" + year + ".sav"); s.Save(tmp); Season z = Season.Load(tmp, Open); bool same = z.Today == s.Today && z.Post.Count == s.Post.Count;
        for (int i = 0; i < lg.Players.Count; i++) if (z.Bat[i].H != s.Bat[i].H || z.Pit[i].Outs != s.Pit[i].Outs || z.P(i).TeamCode != s.P(i).TeamCode) same = false; for (int i = 0; i < 26; i++) if (z.Rec[i].W != s.Rec[i].W || z.Plan[i].Rotation[2] != s.Plan[i].Rotation[2]) same = false; Check(same, "save and load round trip");
        Console.WriteLine("save size {0} KB; news: {1}", new FileInfo(tmp).Length / 1024, s.News.Count > 0 ? s.News[0] : ""); File.Delete(tmp);
        Lineup L = s.Plan[3].Lineups[0]; for (int i = 0; i < 9; i++) Console.Write("{0} {1}, ", League.PosName(L.At[i]), L.Who[i] < 0 ? "P" : s.P(L.Who[i]).Last); Console.WriteLine();
        Console.WriteLine(fails == 0 ? "ALL CHECKS PASSED" : fails + " CHECKS FAILED"); return fails == 0 ? 0 : 1;
    }
}

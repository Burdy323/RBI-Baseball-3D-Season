using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace RbiSeason.Game
{
    /// <summary>Batting totals. Index with the constants so saving, adding and sorting stay simple.</summary>
    public sealed class BatLine
    {
        public int G, AB, R, H, D, T, HR, RBI, SB, CS, BB, SO, HBP, SH, SF, GDP;
        public int PA { get { return AB + BB + HBP + SH + SF; } }
        public int TB { get { return H + D + 2 * T + 3 * HR; } }
        public double Avg { get { return AB == 0 ? 0 : (double)H / AB; } }
        public double Obp { get { int n = AB + BB + HBP + SF; return n == 0 ? 0 : (double)(H + BB + HBP) / n; } }
        public double Slg { get { return AB == 0 ? 0 : (double)TB / AB; } }
        public double Ops { get { return Obp + Slg; } }
        public void Add(BatLine o)
        {
            G += o.G; AB += o.AB; R += o.R; H += o.H; D += o.D; T += o.T; HR += o.HR; RBI += o.RBI; SB += o.SB; CS += o.CS; BB += o.BB; SO += o.SO; HBP += o.HBP; SH += o.SH; SF += o.SF; GDP += o.GDP;
        }
        public void Save(BinaryWriter w) { foreach (int v in new int[] { G, AB, R, H, D, T, HR, RBI, SB, CS, BB, SO, HBP, SH, SF, GDP }) w.Write((short)v); }
        public static BatLine Load(BinaryReader r)
        {
            BatLine b = new BatLine();
            b.G = r.ReadInt16(); b.AB = r.ReadInt16(); b.R = r.ReadInt16(); b.H = r.ReadInt16(); b.D = r.ReadInt16(); b.T = r.ReadInt16(); b.HR = r.ReadInt16(); b.RBI = r.ReadInt16();
            b.SB = r.ReadInt16(); b.CS = r.ReadInt16(); b.BB = r.ReadInt16(); b.SO = r.ReadInt16(); b.HBP = r.ReadInt16(); b.SH = r.ReadInt16(); b.SF = r.ReadInt16(); b.GDP = r.ReadInt16();
            return b;
        }
    }

    public sealed class PitLine
    {
        public int G, GS, CG, SHO, W, L, SV, Outs, H, R, ER, HR, BB, SO, HBP, BF;
        public double Ip { get { return Outs / 3.0; } }
        public double Era { get { return Outs == 0 ? (ER > 0 ? 99.99 : 0) : 27.0 * ER / Outs; } }
        public double Whip { get { return Outs == 0 ? 0 : 3.0 * (H + BB) / Outs; } }
        public string IpText { get { return (Outs / 3) + "." + (Outs % 3); } }
        public void Add(PitLine o)
        {
            G += o.G; GS += o.GS; CG += o.CG; SHO += o.SHO; W += o.W; L += o.L; SV += o.SV; Outs += o.Outs; H += o.H; R += o.R; ER += o.ER; HR += o.HR; BB += o.BB; SO += o.SO; HBP += o.HBP; BF += o.BF;
        }
        public void Save(BinaryWriter w) { foreach (int v in new int[] { G, GS, CG, SHO, W, L, SV, Outs, H, R, ER, HR, BB, SO, HBP, BF }) w.Write((short)v); }
        public static PitLine Load(BinaryReader r)
        {
            PitLine p = new PitLine();
            p.G = r.ReadInt16(); p.GS = r.ReadInt16(); p.CG = r.ReadInt16(); p.SHO = r.ReadInt16(); p.W = r.ReadInt16(); p.L = r.ReadInt16(); p.SV = r.ReadInt16(); p.Outs = r.ReadInt16();
            p.H = r.ReadInt16(); p.R = r.ReadInt16(); p.ER = r.ReadInt16(); p.HR = r.ReadInt16(); p.BB = r.ReadInt16(); p.SO = r.ReadInt16(); p.HBP = r.ReadInt16(); p.BF = r.ReadInt16();
            return p;
        }
    }

    public enum Pos { P = 0, C = 1, B1 = 2, B2 = 3, B3 = 4, SS = 5, LF = 6, CF = 7, RF = 8, DH = 9 }

    public sealed class Player
    {
        public int Index;             // position in League.Players
        public string Id, First, Last, TeamCode;
        public bool IsPitcher;
        public char Bats, Throws;     // Bats: L, R or S
        public int Age, CartOffset;   // CartOffset: this player's record on the cartridge, or -1
        public BatLine RealBat = new BatLine();
        public PitLine RealPit = new PitLine();
        /// <summary>Real games at each position, indexed by Pos (P unused).</summary>
        public readonly int[] GamesAt = new int[10];
        public int RealStarts;
        public Pos Primary;
        public bool MadeUp;           // a man of a custom cartridge: only what is on his card is known about him
        public double Fielding = 1;   // error multiplier: 1 = average, lower = better glove

        // per-plate-appearance rates used by the simulator (already regressed toward the league)
        public double[] BatRate;      // K, BB, HBP, HR, 3B, 2B, 1B, Out
        public double[] PitRate;
        public double Speed, Steal, StealOk;
        public double StartOuts, ReliefOuts;    // typical length of an outing
        public byte[] Card;           // 16-byte in-game record
        public string Name { get { return First + " " + Last; } }
        public string ShortName { get { return (First.Length > 0 ? First.Substring(0, 1) + ". " : "") + Last; } }
        public string PosText { get { return IsPitcher ? (RealPit.GS * 2 >= RealPit.G ? "SP" : "RP") : League.PosName(Primary); } }
        public bool CanPlay(Pos p) { return p == Pos.DH || GamesAt[(int)p] > 0; }
        /// <summary>How natural a position is, 1 = regular, .5 = never played there.</summary>
        public double Fit(Pos p)
        {
            if (p == Pos.DH) return 1;
            if (IsPitcher) return p == Pos.P ? 1 : 0.2;
            int g = GamesAt[(int)p];
            if (p == Primary || g >= 20) return 1;
            if (g >= 5) return p == Pos.C ? 0.9 : 0.95;
            if (g > 0) return p == Pos.C ? 0.55 : p == Pos.SS || p == Pos.B2 || p == Pos.CF ? 0.8 : 0.9;      // an inning or two in an emergency does not make a catcher
            bool of = p >= Pos.LF && p <= Pos.RF, myOf = Primary >= Pos.LF && Primary <= Pos.RF;
            if (of && myOf) return p == Pos.CF ? 0.85 : 0.92;
            if (p == Pos.B1) return 0.8;
            return 0.5;
        }
    }

    public sealed class Team
    {
        public int Index;
        public string Code, City, Nick, Abbr, League, Div, Park;
        public double ParkFactor;
        public int RealW, RealL;
        public int Trim, Shirt;             // uniform, as NES colour numbers: cap, sleeves and shoes; shirt and trousers
        public bool Turf;
        /// <summary>Team colours for the menus: exactly the two uniform colours, the more colourful one first.</summary>
        public int Rgb1 { get { return RbiSeason.Nes.Ppu.Rgb[Trim == Uniform.Black ? Shirt : Trim]; } }
        public int Rgb2 { get { return RbiSeason.Nes.Ppu.Rgb[Trim == Uniform.Black ? Trim : Shirt]; } }
        public readonly List<Player> Roster = new List<Player>();
        public string FullName { get { return (City + " " + Nick).Trim(); } }
    }

    public struct SchedGame { public int Day; public DateTime Date; public int Away, Home; }

    /// <summary>One real season: 26 clubs, their players and the official schedule.</summary>
    public sealed class League
    {
        public int Year;
        /// <summary>The ten clubs of another cartridge, null: a real season.</summary>
        public Custom Custom;
        /// <summary>The year, or the number of the custom cartridge: what App.OpenLeague needs to make the same league again.</summary>
        public int Key { get { return Custom != null ? Custom.Id : Year; } }
        /// <summary>Whose numbers the players have before a season.</summary>
        public string From { get { return Custom != null ? "CARD" : Year.ToString(); } }
        internal void Put(Team t) { t.Index = Teams.Count; Teams.Add(t); byCode[t.Code] = t; }
        internal void Put(Player p) { p.Index = Players.Count; Players.Add(p); byCode[p.TeamCode].Roster.Add(p); }
        internal void Ready(byte[] prg) { Prepare(prg); }
        public readonly List<Team> Teams = new List<Team>();
        public readonly List<Player> Players = new List<Player>();
        public readonly List<SchedGame> Schedule = new List<SchedGame>();
        public readonly double[][] LgRate = new double[2][];      // per league (AL=0, NL=1): K,BB,HBP,HR,3B,2B,1B,Out for non-pitchers
        public double[] AllRate, PitcherBatRate;
        readonly Dictionary<string, Team> byCode = new Dictionary<string, Team>();

        public static readonly string[] PosNames = { "P", "C", "1B", "2B", "3B", "SS", "LF", "CF", "RF", "DH" };
        public static string PosName(Pos p) { return PosNames[(int)p]; }
        public Team Find(string code) { Team t; byCode.TryGetValue(code, out t); return t; }

        static int I(string s) { return int.Parse(s, CultureInfo.InvariantCulture); }

        public static League Load(string path, byte[] prg)
        {
            League lg = new League();
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                string[] f = line.Split('\t');
                if (f[0].StartsWith("#")) lg.Year = I(f[1]);
                else if (f[0] == "T")
                {
                    Team t = new Team();
                    t.Index = lg.Teams.Count; t.Code = f[1]; t.City = f[2]; t.Nick = f[3]; t.Abbr = f[4]; t.League = f[5]; t.Div = f[6]; t.Park = f[7];
                    t.ParkFactor = I(f[8]) / 100.0; t.RealW = I(f[9]); t.RealL = I(f[10]); t.Turf = f[11] == "1"; t.Trim = I(f[12]); t.Shirt = I(f[13]);
                    lg.Teams.Add(t); lg.byCode[t.Code] = t;
                }
                else if (f[0] == "P")
                {
                    Player p = new Player();
                    p.Index = lg.Players.Count; p.Id = f[1]; p.First = f[2]; p.Last = f[3]; p.TeamCode = f[4]; p.IsPitcher = f[5] == "P"; p.Bats = f[6][0]; p.Throws = f[7][0]; p.Age = I(f[8]); p.CartOffset = I(f[9]);
                    int k = 10; BatLine b = p.RealBat;
                    b.G = I(f[k++]); b.AB = I(f[k++]); b.R = I(f[k++]); b.H = I(f[k++]); b.D = I(f[k++]); b.T = I(f[k++]); b.HR = I(f[k++]); b.RBI = I(f[k++]); b.SB = I(f[k++]); b.CS = I(f[k++]); b.BB = I(f[k++]); b.SO = I(f[k++]); b.HBP = I(f[k++]); b.SH = I(f[k++]); b.SF = I(f[k++]); b.GDP = I(f[k++]);
                    for (int i = 1; i <= 9; i++) p.GamesAt[i] = I(f[k++]);
                    p.RealStarts = I(f[k++]);
                    int po = I(f[k++]), a = I(f[k++]), e = I(f[k++]);
                    PitLine q = p.RealPit;
                    q.W = I(f[k++]); q.L = I(f[k++]); q.G = I(f[k++]); q.GS = I(f[k++]); q.CG = I(f[k++]); q.SHO = I(f[k++]); q.SV = I(f[k++]); q.Outs = I(f[k++]); q.H = I(f[k++]); q.ER = I(f[k++]); q.R = I(f[k++]); q.HR = I(f[k++]); q.BB = I(f[k++]); q.SO = I(f[k++]); q.HBP = I(f[k++]); q.BF = I(f[k++]);
                    int best = 0; for (int i = 1; i <= 9; i++) if (p.GamesAt[i] > (best == 0 ? 0 : p.GamesAt[best])) best = i;
                    p.Primary = p.IsPitcher ? Pos.P : best == 0 ? Pos.DH : (Pos)best;
                    // glove: errors per chance against a position-typical rate
                    double[] typ = { .04, .013, .008, .018, .045, .032, .02, .015, .02, .02 };
                    double ch = po + a + e, exp = typ[(int)p.Primary];
                    p.Fielding = Math.Max(.4, Math.Min(2.2, ((e + exp * 120) / (ch + 120)) / exp));
                    lg.Players.Add(p); Team t = lg.byCode[p.TeamCode]; t.Roster.Add(p);
                }
                else if (f[0] == "G")
                {
                    SchedGame g = new SchedGame();
                    g.Date = DateTime.ParseExact(f[1], "yyyyMMdd", CultureInfo.InvariantCulture); g.Away = lg.byCode[f[3]].Index; g.Home = lg.byCode[f[4]].Index;
                    lg.Schedule.Add(g);
                }
            }
            lg.Schedule.Sort(delegate(SchedGame x, SchedGame y) { return x.Date.CompareTo(y.Date); });
            DateTime last = DateTime.MinValue; int day = -1;
            for (int i = 0; i < lg.Schedule.Count; i++) { SchedGame g = lg.Schedule[i]; if (g.Date != last) { day++; last = g.Date; } g.Day = day; lg.Schedule[i] = g; }
            lg.Prepare(prg);
            return lg;
        }

        static double[] Rates(BatLine b)
        {
            int pa = Math.Max(1, b.AB + b.BB + b.HBP + b.SF);
            double k = b.SO, one = b.H - b.D - b.T - b.HR;
            return new double[] { k / pa, (double)b.BB / pa, (double)b.HBP / pa, (double)b.HR / pa, (double)b.T / pa, (double)b.D / pa, one / pa, (double)(b.AB + b.SF - b.H - b.SO) / pa };
        }

        static double[] Blend(double[] own, double n, double[] prior, double m)
        {
            double[] r = new double[8]; double s = 0;
            for (int i = 0; i < 8; i++) { r[i] = Math.Max(1e-5, (own[i] * n + prior[i] * m) / (n + m)); s += r[i]; }
            for (int i = 0; i < 8; i++) r[i] /= s;
            return r;
        }

        void Prepare(byte[] prg)
        {
            BatLine[] lt = { new BatLine(), new BatLine() }; BatLine pt = new BatLine(); BatLine all = new BatLine();
            foreach (Player p in Players) { if (p.IsPitcher) pt.Add(p.RealBat); else { lt[Find(p.TeamCode).League == "AL" ? 0 : 1].Add(p.RealBat); all.Add(p.RealBat); } }
            LgRate[0] = Rates(lt[0]); LgRate[1] = Rates(lt[1]); AllRate = Rates(all); PitcherBatRate = Rates(pt);
            // What pitchers allowed, league wide (includes pitchers batting in the NL)
            double bf = 0, k = 0, bb = 0, hbp = 0, hr = 0, h = 0;
            foreach (Player p in Players) if (p.IsPitcher) { PitLine q = p.RealPit; bf += q.BF; k += q.SO; bb += q.BB; hbp += q.HBP; hr += q.HR; h += q.H; }
            foreach (Player p in Players)
            {
                double[] prior = p.IsPitcher ? PitcherBatRate : LgRate[Find(p.TeamCode).League == "AL" ? 0 : 1];
                double[] own = Rates(p.RealBat);
                if (!p.IsPitcher)
                {
                    // Small samples lean toward a slightly below-average hitter.
                    double[] sub = (double[])prior.Clone(); sub[3] *= .7; sub[5] *= .92; sub[6] *= .95; sub[1] *= .9;
                    p.BatRate = Blend(own, p.RealBat.PA, sub, 70);
                }
                else p.BatRate = Blend(own, p.RealBat.PA, prior, 60);

                double pa600 = p.RealBat.PA < 1 ? 0 : 600.0 / Math.Max(150, p.RealBat.PA);
                double sb = p.RealBat.SB * pa600, cs = p.RealBat.CS * pa600;
                p.Speed = Math.Max(0, Math.Min(1, .22 + .115 * Math.Sqrt(sb) + 6 * (double)p.RealBat.T / Math.Max(150, p.RealBat.AB) - (p.Primary == Pos.C ? .08 : 0)));
                double onFirst = p.RealBat.H - p.RealBat.D - p.RealBat.T - p.RealBat.HR + p.RealBat.BB + p.RealBat.HBP;
                p.Steal = p.IsPitcher ? 0 : Math.Min(.7, (p.RealBat.SB + p.RealBat.CS) / (Math.Max(25, onFirst) * .72));
                p.StealOk = (p.RealBat.SB + 7.0) / (p.RealBat.SB + p.RealBat.CS + 10.0);

                if (p.IsPitcher)
                {
                    PitLine q = p.RealPit; double n = q.BF, hitOther = q.H - q.HR;
                    double lgOther = (h - hr) / bf, share2 = AllRate[5] / (AllRate[4] + AllRate[5] + AllRate[6]), share3 = AllRate[4] / (AllRate[4] + AllRate[5] + AllRate[6]);
                    double m = 110;
                    double rk = (q.SO + k / bf * m) / (n + m), rb = (q.BB + bb / bf * m) / (n + m), rx = (q.HBP + hbp / bf * m) / (n + m), rh = (q.HR + hr / bf * 260) / (n + 260);
                    double rs = (hitOther + lgOther * 420) / (n + 420);      // hits in play mostly reflect luck and defence
                    p.PitRate = new double[] { rk, rb, rx, rh, rs * share3, rs * share2, rs * (1 - share2 - share3), 0 };
                    double sum = 0; for (int i = 0; i < 7; i++) sum += p.PitRate[i]; p.PitRate[7] = 1 - sum;
                    double relG = q.G - q.GS;
                    // outs per start: assume relief outings average about 4.5 outs
                    double relOutsGuess = relG * 4.5;
                    p.StartOuts = q.GS == 0 ? 14 : Math.Max(12, Math.Min(25, (Math.Max(0, q.Outs - relOutsGuess) + 18.5 * 4) / (q.GS + 4)));
                    p.ReliefOuts = relG < 1 ? 5 : Math.Max(2.2, Math.Min(9, (Math.Max(0, q.Outs - q.GS * 18.5) + 4 * 6) / (relG + 6)));
                }
                p.Card = Ratings.MakeCard(p, prg);
            }
            // league-average pitcher, used as the odds-ratio baseline
            PitBase = new double[8];
            double lo = (h - hr) / bf, s2 = AllRate[5] / (AllRate[4] + AllRate[5] + AllRate[6]), s3 = AllRate[4] / (AllRate[4] + AllRate[5] + AllRate[6]);
            PitBase[0] = k / bf; PitBase[1] = bb / bf; PitBase[2] = hbp / bf; PitBase[3] = hr / bf; PitBase[4] = lo * s3; PitBase[5] = lo * s2; PitBase[6] = lo * (1 - s2 - s3);
            double t2 = 0; for (int i = 0; i < 7; i++) t2 += PitBase[i]; PitBase[7] = 1 - t2;
        }
        public double[] PitBase;
    }
}

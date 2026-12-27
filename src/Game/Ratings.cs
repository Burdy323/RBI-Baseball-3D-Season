using System;
using System.Collections.Generic;
using System.Text;

namespace RbiSeason.Game
{
    /// <summary>
    /// Turns real statistics into the cartridge's 16-byte player records.
    /// The formulas and examples come from the 160 players the original designers rated, so newcomers land on the same scale: similar numbers, similar attributes.
    /// Record: 0 slot, 1-6 name, 7 hand/drop, 8 average-150 or ERA-100, 9.. contact, power, speed / pitch speeds, curves, stamina.
    /// </summary>
    public static class Ratings
    {
        public static byte Glyph(char c)
        {
            if (c >= '0' && c <= '9') return (byte)(c - '0');
            if (c >= 'A' && c <= 'Z') return (byte)(c - 'A' + 0x0A);
            if (c >= 'a' && c <= 'z') return (byte)(c - 'a' + 0x28);
            if (c == '.') return 0x25;
            return 0x24;
        }

        /// <summary>Six-letter name in the cartridge's own style: drop vowels from the right until it fits.</summary>
        public static string SixLetters(string last)
        {
            StringBuilder s = new StringBuilder();
            foreach (char ch in last.Normalize(NormalizationForm.FormD)) if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z')) s.Append(ch);
            for (int i = s.Length - 2; i > 0 && s.Length > 6; i--) if ("aeiou".IndexOf(s[i]) >= 0) s.Remove(i, 1);
            for (int i = s.Length - 2; i > 1 && s.Length > 6; i--) if (s[i] == s[i - 1]) s.Remove(i, 1);
            if (s.Length > 6) { char end = s[s.Length - 1]; s.Length = 5; s.Append(end); }
            return s.ToString().PadRight(6);
        }

        static int Clamp(double v, int lo, int hi) { int i = (int)Math.Round(v); return i < lo ? lo : i > hi ? hi : i; }

        public static byte[] MakeCard(Player p, byte[] prg)
        {
            byte[] c = new byte[16];
            if (p.CartOffset >= 0 && prg != null && p.CartOffset + 16 <= 0xA00) { Buffer.BlockCopy(prg, p.CartOffset, c, 0, 16); return c; }
            string n = SixLetters(p.Last);
            for (int i = 0; i < 6; i++) c[1 + i] = Glyph(n[i]);
            if (!p.IsPitcher)
            {
                BatLine b = p.RealBat; double[] q = Bat(b.Avg, b.HR, b.AB, b.SO, 600.0 * b.SB / Math.Max(200, b.PA), p.Primary == Pos.C ? 1 : 0), v = Rate(q, Contacts, Powers, Speeds), o = Like(q, BatMen(prg), BatScale, 3);
                c[7] = (byte)(p.Bats == 'R' ? 0 : 1);             // the cartridge bats switch hitters from the left
                c[8] = (byte)Clamp(b.Avg * 1000 - 150, 0, 255);
                c[9] = (byte)Clamp(b.HR, 0, 99);
                c[10] = (byte)Clamp(v[0] + o[0], 4, 40);
                int pw = Clamp(v[1] + o[1], 700, 960);
                c[11] = (byte)(pw & 255); c[12] = (byte)(pw >> 8);
                c[13] = (byte)(Clamp(v[2] + o[2] + .5, 116, 149) & 0xFE);
            }
            else
            {
                PitLine l = p.RealPit; bool starts = l.G > 0 && l.GS * 2 > l.G; double[] q = Arm(l.Outs, l.H, l.ER, l.HR, l.BB, l.SO, starts ? 1 : 0), v = Rate(q, Slow, Medium, Fast, Drop, ArmSide, GloveSide, Stamina_), o = Like(q, PitMen(prg), PitScale, 7);
                double worse = Math.Max(0, q[2] - 4.5); v[3] -= 1.5 * worse; v[4] -= worse; v[5] -= .7 * worse;       // the cartridge has nobody with an earned run average over 4.9: behind that the curves get weaker
                c[7] = (byte)(Clamp(v[3] + o[3], 1, 14) << 4 | (p.Throws == 'L' ? 1 : 0));
                c[8] = (byte)Clamp(l.Era * 100 - 100, 0, 255);
                c[9] = (byte)Clamp(v[0] + o[0], 130, 176); c[10] = (byte)Clamp(v[1] + o[1], 155, 186); c[11] = (byte)Clamp(v[2] + o[2], 171, 216);
                int arm = Clamp(v[4] + o[4], 3, 12), glove = Clamp(v[5] + o[5], 2, 12); c[12] = (byte)(p.Throws == 'L' ? glove << 4 | arm : arm << 4 | glove);
                c[13] = (byte)(starts ? Clamp(v[6] + o[6], StarterArm, 54) : Clamp(v[6] + o[6], 12, 16));
                c[14] = 113; c[15] = 142;
            }
            return c;
        }

        // ------------------------------------------------------------------ the original designers' scale
        // What the 160 men of the cartridge got for their real numbers. Contact follows the average alone, power the home runs and a low average, speed the steals; a pitcher's speeds follow
        // strikeouts, walks and earned runs, his curves whether he starts. Every formula was chosen by how well it foretells men it has not seen. A newcomer also gets half of what sets
        // the three men of the cartridge with the most similar numbers apart from the formulas, so that similar numbers mean similar attributes. Nothing is left to chance.

        static readonly double[] Contacts = { 147.8, -660.2, 723.1 }, Powers = { 966, -771.8, 0, 4.515 }, Speeds = { 122.9, 0, 0, 0, 0, 0.2157, 1.173, -3.945 }, BatScale = { .03, 0, 11, .05, 15, 0, 0, 170 };
        static readonly double[] Slow = { 128.2, 5.049, -4.075 }, Medium = { 162.7, 1.882, 0, -1.132 }, Fast = { 175.7, 3.606, 0, -1.599, -4.062 }, Drop = { 5.8, 0, 0, 0, 1.25 }, ArmSide = { 9.462, -0.4622, 0, 0, 2.668 }, GloveSide = { 3.9, 0, 0, 0, 1.95 }, Stamina_ = { 14.3, 0, 0, 0, 24.5, .0275 }, PitScale = { 2, .9, .8, .3, 75, 1.3, .3 };
        const int StarterArm = 40;       // no starter of the cartridge has less

        /// <summary>A hitter's numbers as the formulas take them: average (few at-bats lean to an ordinary one), its square, homers, strikeouts per at-bat, steals in 600 trips, their root, catcher, at-bats.</summary>
        static double[] Bat(double avg, double hr, double ab, double so, double sb, double catcher) { double a = (avg * ab + .245 * 30) / (ab + 30); return new double[] { a, a * a, hr, (so + .17 * 30) / (ab + 30), sb, Math.Sqrt(sb), catcher, ab }; }
        /// <summary>A pitcher's: strikeouts, walks and earned runs in nine innings, starter, innings, hits and homers in nine innings.</summary>
        static double[] Arm(double outs, double h, double er, double hr, double bb, double so, double starter) { double ip = Math.Max(1, outs / 3), m = 15, n = 9 / (ip + m); return new double[] { (so + 5.9 * m / 9) * n, (bb + 3.3 * m / 9) * n, (er + 4.1 * m / 9) * n, starter, ip, (h + 8.8 * m / 9) * n, (hr + .95 * m / 9) * n }; }
        static double[] Rate(double[] q, params double[][] by) { double[] r = new double[by.Length]; for (int i = 0; i < r.Length; i++) { r[i] = by[i][0]; for (int k = 1; k < by[i].Length; k++) r[i] += by[i][k] * q[k - 1]; } return r; }

        sealed class Man { public double[] Q, Off; }
        static readonly object gate = new object(); static byte[] knownBat, knownPit; static List<Man> batMen, pitMen;
        static List<Man> BatMen(byte[] prg)
        {
            lock (gate)
            {
                if (prg == null) return new List<Man>(); if (knownBat == prg) return batMen; List<Man> r = new List<Man>();
                foreach (string s in Hitters.Split(';')) { int[] n = Array.ConvertAll(s.Split(','), int.Parse); Man m = new Man(); m.Q = Bat(n[1] / 1000.0, n[2], n[3], n[4], n[5] / 10.0, n[6]); double[] v = Rate(m.Q, Contacts, Powers, Speeds); int a = n[0]; m.Off = new double[] { prg[a + 10] - v[0], (prg[a + 11] | prg[a + 12] << 8) - v[1], prg[a + 13] - v[2] }; r.Add(m); }
                knownBat = prg; return batMen = r;
            }
        }
        static List<Man> PitMen(byte[] prg)
        {
            lock (gate)
            {
                if (prg == null) return new List<Man>(); if (knownPit == prg) return pitMen; List<Man> r = new List<Man>();
                foreach (string s in Pitchers.Split(';'))
                {
                    int[] n = Array.ConvertAll(s.Split(','), int.Parse); Man m = new Man(); m.Q = Arm(n[1], n[2], n[3], n[4], n[5], n[6], n[7]); double[] v = Rate(m.Q, Slow, Medium, Fast, Drop, ArmSide, GloveSide, Stamina_); int a = n[0], hi = prg[a + 12] >> 4, lo = prg[a + 12] & 15; bool left = (prg[a + 7] & 1) != 0;
                    m.Off = new double[] { prg[a + 9] - v[0], prg[a + 10] - v[1], prg[a + 11] - v[2], (prg[a + 7] >> 4) - v[3], (left ? lo : hi) - v[4], (left ? hi : lo) - v[5], prg[a + 13] - v[6] }; r.Add(m);
                }
                knownPit = prg; return pitMen = r;
            }
        }
        /// <summary>Half of what sets the three most similar men apart, the nearest counting most; less for somebody unlike all of them.</summary>
        static double[] Like(double[] q, List<Man> men, double[] scale, int count)
        {
            double[] r = new double[count]; if (men.Count == 0) return r; double[] d = new double[men.Count]; int[] at = new int[men.Count];
            for (int i = 0; i < d.Length; i++) { at[i] = i; for (int k = 0; k < scale.Length; k++) if (scale[k] > 0) { double x = (q[k] - men[i].Q[k]) / scale[k]; d[i] += x * x; } }
            Array.Sort(d, at); double sum = .1; for (int i = 0; i < 3; i++) { double w = 1 / (.15 + d[i]); sum += w; for (int k = 0; k < count; k++) r[k] += w * men[at[i]].Off[k]; } for (int k = 0; k < count; k++) r[k] *= .5 / sum; return r;
        }

        // Their real numbers. Hitters: place of the record, average and homers as printed there, at-bats, strikeouts, steals in 600 trips x 10, catcher. Two men with the homers of another year are left out.
        const string Hitters = "0,258,5,539,132,478,0;16,256,26,512,74,21,0;32,290,22,593,58,45,0;64,267,20,513,84,38,0;80,268,9,313,54,16,0;96,249,13,458,55,261,0;112,251,7,442,30,12,1;128,284,5,271,32,19,0;" +
            "144,272,14,283,41,19,0;160,249,3,288,34,19,0;176,250,17,393,87,128,0;256,286,4,625,31,126,0;272,292,18,629,25,53,0;288,357,8,580,44,0,0;304,324,20,618,78,0,0;320,263,31,585,111,26,0;" +
            "336,259,26,529,117,28,0;352,274,16,462,61,12,1;368,231,1,528,51,40,0;384,265,15,388,110,28,0;400,272,20,558,98,267,0;432,193,1,119,32,0,1;512,343,28,597,47,189,0;528,277,24,487,117,275,0;" +
            "544,257,34,499,84,59,0;560,289,32,461,70,24,1;576,324,9,225,35,24,0;592,277,20,470,82,0,0;608,281,16,604,108,114,0;624,241,13,444,63,86,0;640,259,6,421,90,228,0;656,281,8,270,42,20,1;" +
            "672,307,14,387,50,54,0;688,273,6,172,23,0,0;768,281,8,438,72,311,0;784,257,31,584,92,96,0;800,332,28,624,91,108,0;816,285,34,477,60,53,0;832,259,32,532,104,107,0;848,265,10,437,84,75,0;" +
            "864,225,16,288,80,19,1;880,238,8,432,66,63,0;896,275,8,309,52,35,0;912,267,1,150,26,270,0;928,253,11,293,49,172,0;944,266,4,233,31,23,0;1024,258,6,419,52,503,0;1040,287,10,479,86,34,0;" +
            "1056,312,13,382,31,14,0;1072,265,31,574,72,28,0;1088,311,20,591,72,206,0;1104,276,6,550,57,393,0;1120,249,6,313,31,55,0;1136,257,7,315,56,17,1;1152,275,7,255,25,493,0;" +
            "1168,265,9,313,45,207,0;1184,248,3,278,49,117,0;1200,281,3,172,24,90,0;1280,295,8,431,55,373,0;1296,289,9,381,72,361,0;1312,310,13,551,69,18,0;1328,271,24,490,63,10,1;" +
            "1344,259,27,475,141,299,0;1360,320,1,387,32,177,0;1376,298,11,486,63,22,0;1392,245,1,394,43,0,0;1408,282,5,195,31,26,0;1424,261,10,279,42,19,0;1440,245,10,220,64,190,0;" +
            "1456,247,3,151,36,120,0;1536,298,3,623,126,932,0;1552,303,0,600,36,365,0;1568,282,2,510,62,191,0;1584,286,35,419,139,11,0;1600,285,11,620,90,147,0;1616,296,12,583,74,171,0;" +
            "1632,285,3,228,32,267,0;1648,286,10,384,54,85,1;1664,286,1,248,29,77,0;1680,261,3,157,22,150,0;1696,208,8,207,56,79,0;1712,251,2,179,18,0,1;1792,291,5,309,35,212,0;1808,280,22,464,88,105,0;" +
            "1824,280,19,503,68,181,0;1840,292,20,442,78,98,0;1856,308,35,529,98,51,0;1872,267,18,375,85,138,1;1888,250,24,500,109,166,0;1904,262,10,420,91,203,0;1920,267,1,90,20,30,0;" +
            "1936,249,11,317,51,66,0;1952,325,9,357,50,89,0;1968,268,3,91,13,30,0;2048,305,7,449,25,122,0;2064,327,30,569,38,10,0;2080,308,47,610,75,45,0;2096,257,31,630,157,130,0;" +
            "2112,289,27,624,77,25,0;2128,293,20,505,82,0,0;2144,316,22,427,47,71,0;2160,332,14,250,56,111,1;2176,289,49,557,131,9,0;2192,323,15,641,85,99,0;2208,353,16,465,67,498,0;" +
            "2224,319,9,495,56,343,0;2304,330,20,530,52,478,0;2320,294,16,523,79,215,0;2336,300,18,546,112,220,1;2352,287,49,621,103,100,0;2368,293,37,474,134,534,0;2384,293,35,522,80,20,0;" +
            "2400,305,13,551,127,69,0;2416,294,1,252,29,107,0;2432,338,27,545,85,86,0;2448,295,44,566,136,139,0;2464,370,7,589,35,494,0;2480,313,20,447,93,205,0";
        // Pitchers: place of the record, outs, hits, earned runs, homers, walks, strikeouts, starter.
        const string Pitchers = "192,807,218,85,22,73,208,1;208,621,192,86,31,49,116,1;224,236,66,32,11,22,36,0;240,218,60,24,10,22,53,0;448,762,179,70,21,67,238,1;464,523,169,58,18,50,167,1;480,153,36,8,5,15,55,0;" +
            "496,247,109,40,9,22,54,0;704,618,178,69,24,53,108,1;720,798,227,100,39,93,208,1;736,147,53,20,8,20,30,0;752,348,111,63,15,60,89,0;960,755,230,81,29,66,197,1;976,801,249,119,46,101,196,1;" +
            "992,336,100,49,10,47,110,0;1008,241,70,40,14,28,83,0;1216,534,119,66,14,82,194,1;1232,826,182,68,17,72,306,1;1248,281,71,27,5,42,77,0;1264,168,39,17,5,22,46,0;1472,750,197,79,17,80,200,1;" +
            "1488,652,185,62,15,52,148,1;1504,243,64,21,6,35,62,0;1520,384,107,43,4,42,65,0;1728,288,100,41,11,32,54,1;1744,598,224,86,17,71,101,1;1760,183,52,18,2,33,63,0;1776,284,86,28,8,34,92,0;" +
            "1984,489,182,87,24,46,104,1;2000,681,207,78,13,42,107,1;2016,319,70,38,10,55,127,0;2032,370,89,39,11,54,101,0;2240,783,210,80,24,66,161,1;2256,771,246,96,27,53,163,1;" +
            "2272,285,95,37,9,44,77,0;2288,282,62,26,10,25,128,0;2496,753,254,111,25,124,190,1;2512,712,223,97,24,106,174,1;2528,246,76,23,6,27,61,0;2544,267,79,28,11,28,74,0";

        public static int StableHash(string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h & 0x7FFFFFFF; }

        /// <summary>0-99 scouting numbers for the menus, derived from the in-game record.</summary>
        public static int Contact(Player p) { return Math.Max(20, Math.Min(99, 99 - (int)((p.Card[10] - 4) * 2.1))); }
        public static int Power(Player p) { return Math.Max(20, Math.Min(99, 30 + (int)(((p.Card[11] | p.Card[12] << 8) - 710) * .28))); }
        public static int SpeedNo(Player p) { return Math.Max(20, Math.Min(99, 30 + (int)((p.Card[13] - 116) * 2.05))); }
        public static int Velocity(Player p) { return Math.Max(20, Math.Min(99, 40 + (int)((p.Card[11] - 172) * 1.3))); }
        public static int Break(Player p) { return Math.Max(20, Math.Min(99, 28 + (int)(((p.Card[12] >> 4) + (p.Card[12] & 15) + (p.Card[7] >> 4)) * 2.3))); }
        /// <summary>What a man has in his arm when he starts. Many who mostly relieve start now and then; with the arm of a reliever they would be spent after an inning.</summary>
        public static byte StartArm(Player p) { return Math.Max(p.Card[13], (byte)StarterArm); }
        public static int Stamina(Player p) { return Math.Max(15, Math.Min(99, (int)(p.Card[13] * 1.75))); }
        public static int Overall(Player p)
        {
            if (!p.IsPitcher)
            {
                double ops = p.BatRate[1] + p.BatRate[2] + (p.BatRate[3] + p.BatRate[4] + p.BatRate[5] + p.BatRate[6]);
                double ab = 1 - p.BatRate[1] - p.BatRate[2]; ops += (p.BatRate[6] + 2 * p.BatRate[5] + 3 * p.BatRate[4] + 4 * p.BatRate[3]) / ab;
                return Math.Max(35, Math.Min(99, (int)(66 + (ops - .735) * 105 + (p.Speed - .4) * 9)));
            }
            double[] r = p.PitRate; double runs = 13 * r[3] + 3 * (r[1] + r[2]) - 2 * r[0] + 2.2 * (r[4] + r[5] + r[6]);
            return Math.Max(35, Math.Min(99, (int)(70 - (runs - .75) * 85)));
        }
    }
}

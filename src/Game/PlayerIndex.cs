using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace RbiSeason.Game
{
    /// <summary>The seasons of all major league players from 1901 on (data\players.dat, made by tools\build_players.py from the Lahman database). Only custom cartridges need it: by it their men are recognised.</summary>
    public sealed class PlayerIndex
    {
        public sealed class Year { public int No; public bool Arm; public BatLine Bat; public PitLine Pit; public int[] At; }
        public sealed class Man
        {
            public string Id, First, Last, F, L; public char Bats, Throws; public int Born; public int[] Career; public readonly List<Year> Years = new List<Year>();
            public Year In(int year, bool arm) { foreach (Year y in Years) if (y.No == year && y.Arm == arm) return y; return null; }
            /// <summary>As a player of our kind, in one of his seasons. Places where he often stood in other years count a little.</summary>
            public Player Of(Year y)
            {
                Player p = new Player(); p.Id = Id; p.First = First; p.Last = Last; p.Bats = Bats == 'L' || Bats == 'R' ? Bats : 'S'; p.Throws = Throws == 'L' ? 'L' : 'R'; p.Age = Born > 0 ? y.No - Born : 27; p.Fielding = 1; p.IsPitcher = y.Arm; if (y.Arm) p.RealPit.Add(y.Pit); else { p.RealBat.Add(y.Bat); for (int i = 0; i < 9; i++) p.GamesAt[i + 1] = y.At[i] + (i < 8 ? Math.Min(9, Career[i] / 30) : 0); } return p;
            }
        }
        public readonly List<Man> Men = new List<Man>();
        public static string Path = ""; static PlayerIndex open; static string from;
        /// <summary>null: the file is not there or cannot be read.</summary>
        public static PlayerIndex Get() { if (from == Path) return open; from = Path; open = null; try { if (File.Exists(Path)) open = Read(Path); } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (InvalidDataException) { } catch (FormatException) { } catch (IndexOutOfRangeException) { } return open; }
        public static string Capitals(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.ToUpperInvariant()) if (c >= 'A' && c <= 'Z') b.Append(c); return b.ToString(); }
        static int[] Numbers(string s, int n) { string[] f = s.Split(','); int[] v = new int[n]; for (int i = 0; i < n; i++) v[i] = int.Parse(f[i], CultureInfo.InvariantCulture); return v; }
        static PlayerIndex Read(string path)
        {
            PlayerIndex k = new PlayerIndex(); Man m = null; using (StreamReader r = new StreamReader(new GZipStream(File.OpenRead(path), CompressionMode.Decompress), Encoding.ASCII))
            {
                string l; while ((l = r.ReadLine()) != null)
                {
                    if (l == "") continue; string[] f = l.Substring(1).Split('|'); if (l[0] == 'P') { m = new Man { Id = f[0], First = f[1], Last = f[2], F = Capitals(f[1]), L = Capitals(f[2]), Bats = f[3][0], Throws = f[4][0], Born = int.Parse(f[5]), Career = Numbers(f[6], 9) }; k.Men.Add(m); continue; }
                    Year y = new Year { No = int.Parse(f[0]), Arm = l[0] == 'A' }; int[] v = Numbers(f[1], 16); if (y.Arm) y.Pit = new PitLine { G = v[0], GS = v[1], CG = v[2], SHO = v[3], W = v[4], L = v[5], SV = v[6], Outs = v[7], H = v[8], R = v[9], ER = v[10], HR = v[11], BB = v[12], SO = v[13], HBP = v[14], BF = v[15] };
                    else { y.Bat = new BatLine { G = v[0], AB = v[1], R = v[2], H = v[3], D = v[4], T = v[5], HR = v[6], RBI = v[7], SB = v[8], CS = v[9], BB = v[10], SO = v[11], HBP = v[12], SH = v[13], SF = v[14], GDP = v[15] }; y.At = Numbers(f[2], 9); } m.Years.Add(y);
                }
            }
            return k;
        }

        // ------------------------------------------------------------------ whom a card means

        static bool Inside(string name, string want) { int i = 0; foreach (char c in name) if (i < want.Length && c == want[i]) i++; return want != "" && name != "" && i == want.Length && name[0] == want[0] && want.Length >= Math.Min(3, name.Length); }
        static readonly string[] Nick = { "PAPI", "ortizda01", "BIGPAP", "ortizda01", "MIGGY", "cabremi01", "BHURT", "thomafr04", "BUNIT", "johnsra05", "IZZY", "isrinja01", "KROD", "rodrifr03", "PUDGE", "rodriiv01", "CHIPPER", "jonesch06", "CHIPPR", "jonesch06" };
        /// <summary>How well a man goes by the name on the card: 0 not at all, 1 perhaps (first letters of both names run together), 2 his name shortened, 3 exactly.</summary>
        static int Goes(Man m, string card, string want)
        {
            for (int i = 0; i < Nick.Length; i += 2) if (Nick[i] == want && Nick[i + 1] == m.Id) return 3; int dot = card.IndexOf('.'); if (dot > 0 && dot < card.Length - 1) { string a = Capitals(card.Substring(0, dot)), b = Capitals(card.Substring(dot + 1)); return a != "" && m.F.StartsWith(a) && Inside(m.L, b) ? 2 : 0; }
            if (m.L == want) return 3; if (want.Length > 5 && want.EndsWith("JR") && m.L == want.Substring(0, want.Length - 2)) return 2; if (Inside(m.L, want) || want.Length > 3 && Inside(m.F, want)) return 2; for (int k = 1; k < 4 && k < want.Length - 1 && k <= m.F.Length; k++) if (m.F.StartsWith(want.Substring(0, k)) && Inside(m.L, want.Substring(k))) return k == want.Length ? 0 : 1;
            if (want.Length > 4 && m.L != "" && m.L[0] == want[0]) for (int k = 1; k + 1 < want.Length; k++) if (want[k] != want[k + 1] && Inside(m.L, want.Substring(0, k) + want[k + 1] + want[k] + want.Substring(k + 2))) return 1; return 0;       // two letters the wrong way round
        }
        /// <summary>card: average in thousandths and homers, or 100 times the earned run average (cartridges end at 1.00 and 3.55).</summary>
        static bool Same(Year y, bool arm, int mark, int homers) { if (!arm) return Math.Abs(y.Bat.Avg * 1000 - mark) < 1.3 && y.Bat.HR == homers; double e = Math.Max(100, Math.Min(355, y.Pit.Era * 100)); return Math.Abs(e - mark) < 1.3; }

        /// <summary>
        /// The 160 men of a cartridge. First the season it shows is found: the one in which most cards agree with a man of that name. Then everybody is looked up in it, also by his numbers alone (nicknames).
        /// Gives the season, 0 if there is none. exact: the numbers on the card are those of the man.
        /// </summary>
        public int Find(string[] cards, int[] mark, int[] homers, bool[] left, Player[] men, bool[] exact)
        {
            Dictionary<int, int> votes = new Dictionary<int, int>(); List<KeyValuePair<Man, int>>[] may = new List<KeyValuePair<Man, int>>[160]; Man[] alone = new Man[160]; Year[] when = new Year[160];
            for (int s = 0; s < 160; s++)
            {
                bool arm = s % 16 > 11; string want = Capitals(cards[s]); may[s] = new List<KeyValuePair<Man, int>>(); HashSet<int> years = new HashSet<int>(); int best = 0; if (want == "") continue;
                foreach (Man m in Men) { int g = Goes(m, cards[s], want); if (g == 0) continue; may[s].Add(new KeyValuePair<Man, int>(m, g)); if (g < 2 || arm && mark[s] >= 355) continue; foreach (Year y in m.Years) if (y.Arm == arm && Same(y, arm, mark[s], homers[s])) { years.Add(y.No); if (g > best) { best = g; alone[s] = m; when[s] = y; } } }
                foreach (int y in years) { int v; votes.TryGetValue(y, out v); votes[y] = v + 1; }
            }
            int year = 0, most = 0; foreach (KeyValuePair<int, int> v in votes) if (v.Value > most || v.Value == most && v.Key > year) { most = v.Value; year = v.Key; }
            if (most < 40) { int n = 0; foreach (Man m in alone) if (m != null) n++; if (n < 60) return 0; for (int s = 0; s < 160; s++) if (alone[s] != null) { men[s] = alone[s].Of(when[s]); exact[s] = true; } return -1; }       // men of many seasons
            for (int s = 0; s < 160; s++)
            {
                bool arm = s % 16 > 11; Man who = null; Year at = null; int name = 0; double top = double.MinValue; bool right = false; foreach (KeyValuePair<Man, int> k in may[s])
                {
                    Year y = k.Key.In(year, arm); if (y == null) continue; bool same = Same(y, arm, mark[s], homers[s]); double far = arm ? Math.Abs(Math.Max(100, Math.Min(355, y.Pit.Era * 100)) - mark[s]) / 3 : Math.Abs(y.Bat.Avg * 1000 - mark[s]) + 3 * Math.Abs(y.Bat.HR - homers[s]);
                    char hand = arm ? k.Key.Throws : k.Key.Bats; bool hands = hand != 'L' && hand != 'R' || hand == 'L' == left[s]; double v = (same ? 200 : 0) + k.Value * 100 + (hands ? 120 : 0) - Math.Min(90, far) + (arm ? Math.Min(9, y.Pit.Outs / 60.0) : Math.Min(9, y.Bat.AB / 60.0)); if (k.Value == 1 && !same && !hands) continue; if (v > top) { top = v; name = k.Value; who = k.Key; at = y; right = same; }
                }
                if (!arm && homers[s] >= 10 && !right && name < 2) { Man lone = null; Year ly = null; int n = 0; foreach (Man m in Men) { Year y = m.In(year, false); if (y != null && Same(y, false, mark[s], homers[s])) { n++; lone = m; ly = y; } } if (n == 1) { who = lone; at = ly; right = true; } }       // a nickname
                men[s] = who == null ? null : who.Of(at); exact[s] = right;
            }
            return year;
        }
    }
}

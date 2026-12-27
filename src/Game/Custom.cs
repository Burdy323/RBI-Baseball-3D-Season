using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RbiSeason.Game
{
    /// <summary>
    /// Another R.B.I. Baseball cartridge with teams of its own. Its ten clubs become a small league for exhibitions, which are played on the usual cartridge with their cards and colours; or it runs as it is (OriginalScreen).
    /// Clubs that are those of 1986 or 1987 are recognised by their men. A text file with the same name beside the ROM says what the clubs are called; it is made when there is none, and may be changed.
    /// </summary>
    public sealed class Custom
    {
        public const int Clubs = 10; const int Colours = 0x9EA8;
        public string File, Name, Problem = ""; public byte[] Rom, Prg; public uint Crc;
        /// <summary>Takes the place of the year wherever a league is named: made from rosters and club names, so two PCs with the same number have the same teams.</summary>
        public int Id; public readonly string[][] Club = new string[Clubs][];       // city, nick, short name, ballpark's club
        readonly Player[] men = new Player[160]; readonly bool[] sure = new bool[160]; readonly string[] side = new string[Clubs];
        /// <summary>The cartridge that runs as it is at the moment, null: the usual one.</summary>
        public static Custom Running;

        static string Letters(byte[] p, int at) { StringBuilder s = new StringBuilder(); for (int i = 1; i < 7; i++) { int g = p[at + i]; s.Append(g < 10 ? (char)('0' + g) : g < 0x24 ? (char)('A' + g - 10) : g == 0x25 ? '.' : g >= 0x28 && g < 0x42 ? (char)('a' + g - 0x28) : g == 0x24 ? ' ' : '?'); } return s.ToString().Trim(); }
        static string Capitals(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.Normalize(NormalizationForm.FormD).ToUpperInvariant()) if (c >= 'A' && c <= 'Z') b.Append(c); return b.ToString(); }
        static bool Within(string name, string want) { int i = 0; foreach (char c in name) if (i < want.Length && c == want[i]) i++; return i == want.Length && want != "" && name[0] == want[0] && want.Length >= Math.Min(3, name.Length); }
        static bool Called(Player p, string want) { string l = Capitals(p.Last), f = Capitals(p.First); if (l == "") return false; for (int k = 0; k < 3 && k < want.Length && k <= f.Length; k++) if (want.Substring(0, k) == f.Substring(0, k) && Within(l, want.Substring(k))) return true; return false; }

        /// <summary>What a man's card says: average and homers, or earned run average.</summary>
        static double Mark(byte[] p, int at, bool arm) { if (!arm) return (p[at + 8] + 150) / 1000.0; double era = (p[at + 8] + 100) / 100.0; return era < 1.75 ? era + 2.56 : era; }       // one byte: earned run averages from 3.56 on begin again at 1.00

        /// <summary>known: the leagues of 1986 and 1987. Problem says why its teams cannot be used; it may still run as it is.</summary>
        public static Custom Read(string file, League[] known) { return Read(file, known, false); }
        /// <summary>look: only to see whether it is one; writes nothing.</summary>
        public static Custom Read(string file, League[] known, bool look)
        {
            Custom u = new Custom(); u.File = file; u.Name = Path.GetFileNameWithoutExtension(file); u.Rom = System.IO.File.ReadAllBytes(file); RbiSeason.Nes.Cart c = new RbiSeason.Nes.Cart(u.Rom); u.Prg = c.Prg; u.Crc = RbiSeason.Nes.Ns7.Crc(c.Prg);
            if (c.Mapper != 206 && c.Mapper != 4) throw new InvalidDataException("This cartridge needs mapper " + c.Mapper + ". R.B.I. Baseball has 206 or 4."); if (c.Prg.Length < 65536 || c.Chr.Length < 32768) throw new InvalidDataException("This is not an R.B.I. Baseball cartridge.");
            for (int i = 0; i < 160 && u.Problem == ""; i++) { string n = Letters(c.Prg, i * 16); if (n.Length < 2 || n.IndexOf('?') >= 0) u.Problem = "Its rosters are not where the original cartridge has them."; else if (i % 16 < 12 && (c.Prg[i * 16 + 12] < 1 || c.Prg[i * 16 + 12] > 5)) u.Problem = "Its players' cards are not like those of the original cartridge."; }
            if (look || u.Problem != "") return u; u.Recognise(known); u.Everybody(); u.Board(); u.Names(known); uint h = 2166136261; for (int i = 0; i < 0xA00; i++) h = unchecked((h ^ c.Prg[i]) * 16777619); for (int i = 0; i < 30; i++) h = unchecked((h ^ c.Prg[Colours + i]) * 16777619); foreach (Pos p in u.stands) h = unchecked((h ^ (uint)p) * 16777619); foreach (Player p in u.men) foreach (char q in p == null ? "-" : p.Id) h = unchecked((h ^ q) * 16777619); foreach (string[] k in u.Club) foreach (char q in string.Join("|", k)) h = unchecked((h ^ q) * 16777619); u.Id = 2000 + (int)(h % 30000); return u;
        }

        /// <summary>The season that the men on the cartridge are from, where it is neither 1986 nor 1987; -1: from many; 0: not known.</summary>
        public int Season;
        void Everybody()
        {
            int known = 0; foreach (bool b in sure) if (b) known++; if (known > 100) return;       // it is the original with a few changes
            PlayerIndex k = PlayerIndex.Get(); if (k == null) return; string[] cards = new string[160]; int[] mark = new int[160], homers = new int[160]; bool[] left = new bool[160], exact = new bool[160]; Player[] who = new Player[160];
            for (int i = 0; i < 160; i++) { int at = i * 16; bool arm = i % 16 > 11; cards[i] = Letters(Prg, at); mark[i] = Prg[at + 8] + (arm ? 100 : 150); homers[i] = Prg[at + 9]; left[i] = (Prg[at + 7] & 1) != 0; }
            int y = k.Find(cards, mark, homers, left, who, exact); if (y == 0 || y == 1986 || y == 1987) return; Season = y; for (int i = 0; i < 160; i++) if (y > 0 || who[i] != null) { men[i] = who[i]; sure[i] = exact[i]; }
        }

        void Recognise(League[] known)
        {
            for (int t = 0; t < Clubs; t++)
            {
                Dictionary<string, int> votes = new Dictionary<string, int>(); List<Player>[] may = new List<Player>[16];
                for (int s = 0; s < 16; s++)
                {
                    int at = t * 256 + s * 16; bool arm = s > 11; string want = Capitals(Letters(Prg, at)); double mark = Mark(Prg, at, arm); List<Player> l = may[s] = new List<Player>(); foreach (League g in known) foreach (Player p in g.Players) if (p.IsPitcher == arm && Called(p, want)) l.Add(p);
                    HashSet<string> once = new HashSet<string>(); foreach (Player p in l) if (once.Add(p.TeamCode)) { int v; votes.TryGetValue(p.TeamCode, out v); votes[p.TeamCode] = v + 1; }
                    foreach (Player p in l) if (Exact(p, at, arm, mark)) { men[t * 16 + s] = p; sure[t * 16 + s] = true; break; }
                }
                string club = ""; int most = 7; foreach (KeyValuePair<string, int> v in votes) if (v.Value > most) { most = v.Value; club = v.Key; } Club[t] = new string[] { "", "", "", club };
                if (club != "") for (int s = 0; s < 16; s++) if (men[t * 16 + s] == null) foreach (Player p in may[s]) if (p.TeamCode == club && (men[t * 16 + s] == null || Much(p) > Much(men[t * 16 + s]))) men[t * 16 + s] = p;
            }
        }
        static int Much(Player p) { return p.IsPitcher ? p.RealPit.Outs : p.RealBat.AB; }
        bool Exact(Player p, int at, bool arm, double mark) { return arm ? Math.Abs(p.RealPit.Era - mark) < .02 && p.RealPit.Outs > 0 : Math.Abs(p.RealBat.Avg - mark) < .0021 && p.RealBat.HR == Prg[at + 9]; }

        void Names(League[] known)
        {
            HashSet<string> used = new HashSet<string>(); for (int t = 0; t < Clubs; t++)
            {
                string said = Said(Prg, t); Team m = Called(said, Club[t][3], t, known[1]); if (m != null && used.Add(m.Code)) { Club[t] = new string[] { m.City, m.Nick, m.Abbr, m.Code }; side[t] = m.League; continue; }
                string[] later = null; foreach (string[] k in Later) if (Capitals(k[1]) == Capitals(said) || Capitals(k[0]) == Capitals(said)) later = k; if (later != null && used.Add(later[2])) { Club[t] = new string[] { later[0], later[1], later[2], "" }; continue; }
                bool stars = t > 7 && Stars(t); Club[t] = stars ? new string[] { t == 8 ? "American" : "National", "All-Stars", t == 8 ? "AL" : "NL", "" } : Capitals(said).Length > 1 && used.Add(Capitals(said)) ? new string[] { "", said.Length > 12 ? said.Substring(0, 12).Trim() : said, Capitals(said).Substring(0, Math.Min(3, Capitals(said).Length)), "" } : new string[] { "Team", (t + 1).ToString(), "T" + (t + 1), "" };
            }
            string f = Path.ChangeExtension(File, ".txt"); bool stale = false; try
            {
                if (System.IO.File.Exists(f)) foreach (string line in System.IO.File.ReadAllLines(f, Encoding.UTF8))
                    {
                        Stand(line); string[] p = line.Split(';'); int t; if (line.StartsWith("#") || p.Length < 4 || !int.TryParse(p[0].Trim(), out t) || t < 1 || t > Clubs) continue; string[] n = new string[4]; int[] most = { 14, 12, 3, 3 }; for (int i = 0; i < 4; i++) { string v = p.Length > i + 1 ? Ascii(p[i + 1].Trim()) : ""; n[i] = v.Length > most[i] ? v.Substring(0, most[i]) : v; } n[2] = n[2].ToUpperInvariant(); n[3] = n[3].ToUpperInvariant(); if (n[1] == "" || n[2] == "") continue; if (n[0] == "Team" && n[1] == p[0].Trim() && n[2] == "T" + p[0].Trim()) { stale |= Club[t - 1][0] != "Team"; continue; } if (known[1].Find(n[3]) == null) n[3] = ""; Club[t - 1] = n;
                    }
                if (stale || !System.IO.File.Exists(f)) { StringBuilder b = new StringBuilder("# The ten teams of this cartridge: number; city; nickname; short name (2 or 3 letters); club of 1986/87 whose ballpark they use (may be empty)\r\n# Change the names if you like. For online games both players need the same .nes file and the same names here.\r\n# To move a hitter, add a line: club.man; place. 7.2; LF puts the second hitter of club 7 in left field (C 1B 2B 3B SS LF CF RF).\r\n"); for (int t = 0; t < Clubs; t++) b.Append((t + 1) + "; " + string.Join("; ", Club[t]) + "\r\n"); System.IO.File.WriteAllText(f, b.ToString(), new UTF8Encoding(true)); }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        /// <summary>
        /// The name that the cartridge itself writes on the page before the game: a city on the original, on others often a nickname. The program there chooses among five pages, two clubs each, by the number in $23;
        /// its branches and jumps are followed, because cartridges with longer names have moved some of the pages.
        /// </summary>
        static string Said(byte[] p, int club)
        {
            int at = -1; for (int i = 0xE000; i + 40 < 0x10000; i++) if (p[i] == 0xA5 && p[i + 1] == 0x23 && p[i + 2] == 0xF0 && p[i + 4] == 0xC9 && p[i + 5] == 4) { at = i + 2; break; } if (at < 0) return ""; int v = club / 2 * 2; bool zero = v == 0, carry = false;
            for (int n = 0; n < 40; n++)
            {
                if (at < 0xE000 || at > 0xFFC0) return ""; int q = p[at], a = p[at + 1], to = at + 2 + (sbyte)p[at + 1];
                if (q == 0xC9) { zero = v == a; carry = v >= a; at += 2; } else if (q == 0xF0) at = zero ? to : at + 2; else if (q == 0xD0) at = zero ? at + 2 : to; else if (q == 0x90) at = carry ? at + 2 : to; else if (q == 0xB0) at = carry ? to : at + 2; else if (q == 0x4C) at = a | p[at + 2] << 8; else if (q == 0xEA) at++;
                else if (q == 0x20)
                {   // the words follow the call: place on the screen, letters, FE and the next place, letters, FF
                    at += 5; for (int line = 0; line < 2; line++) { StringBuilder s = new StringBuilder(); for (; at < 0xFFF0 && p[at] < 0xFE && s.Length < 30; at++) s.Append(Glyph(p[at])); if (line == club % 2) { string r = s.ToString().Trim(); while (r.Contains("  ")) r = r.Replace("  ", " "); return r.IndexOf('?') >= 0 ? "" : r; } if (p[at] != 0xFE) return ""; at += 3; } return "";
                }
                else return "";
            }
            return "";
        }
        static char Glyph(int g) { return g < 10 ? (char)('0' + g) : g < 0x24 ? (char)('A' + g - 10) : g == 0x24 ? ' ' : g == 0x25 ? '.' : g >= 0x28 && g < 0x42 ? (char)('a' + g - 0x28) : '?'; }
        static readonly string[] First = { "California", "Boston", "Detroit", "Minnesota", "Houston", "New York", "St.Louis", "San Francisco", "American", "National" };
        /// <summary>Clubs that came after 1987.</summary>
        static readonly string[][] Later = { new string[] { "Colorado", "Rockies", "COL" }, new string[] { "Florida", "Marlins", "FLA" }, new string[] { "Arizona", "Diamondbacks", "ARI" }, new string[] { "Arizona", "D.Backs", "ARI" }, new string[] { "Tampa Bay", "Devil Rays", "TB" }, new string[] { "Tampa Bay", "Rays", "TB" }, new string[] { "Washington", "Nationals", "WAS" } };
        /// <summary>The club of 1987: what the cartridge says counts, unless it still has the original's word there and the men belong to another club.</summary>
        static Team Called(string said, string byMen, int t, League lg)
        {
            Team men = byMen == "" ? null : lg.Find(byMen), city = null; if (said == "" || said == First[t] && men != null) return men; string w = Capitals(said); int n = 0; if (w == "") return men;
            foreach (Team c in lg.Teams) { if (Capitals(c.Nick) == w || Capitals(c.City + c.Nick) == w) return c; if (Capitals(c.City) == w) { n++; city = c; if (c == men) return c; } } return n == 1 ? city : men;
        }
        /// <summary>Where men stand whom their real games do not tell: by the check number of the 160 names, then club.man and place. From the board of the league that drafted them.</summary>
        static readonly string[] Boards = { "F91DCB1A", "5.1;CF 5.2;LF 5.9;1B 8.1;RF 8.4;LF" };       // R.B.I. Draft League, season 16
        readonly Pos[] stands = new Pos[160];
        void Stand(string line) { string[] p = line.Split(';'), n = p[0].Split('.'); int t, s; if (p.Length < 2 || n.Length != 2 || !int.TryParse(n[0].Trim(), out t) || !int.TryParse(n[1].Trim(), out s) || t < 1 || t > Clubs || s < 1 || s > 12) return; string w = p[1].Trim().ToUpperInvariant(); for (int i = 1; i < 9; i++) if (League.PosName((Pos)i) == w) stands[(t - 1) * 16 + s - 1] = (Pos)i; }
        void Board() { uint h = 2166136261; for (int i = 0; i < 160; i++) for (int j = 1; j < 7; j++) h = unchecked((h ^ Prg[i * 16 + j]) * 16777619); for (int i = 0; i < Boards.Length; i += 2) if (Boards[i] == h.ToString("X8")) foreach (string l in Boards[i + 1].Split(' ')) Stand(l); }
        static string Ascii(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.Normalize(NormalizationForm.FormD)) if (c >= ' ' && c < 127 && c != '|') b.Append(c); return b.ToString(); }
        /// <summary>The all-star teams of the original: sure men of many clubs.</summary>
        bool Stars(int t) { HashSet<string> from = new HashSet<string>(); int n = 0; for (int s = 0; s < 16; s++) if (men[t * 16 + s] != null) { n++; from.Add(men[t * 16 + s].TeamCode); } return n > 8 && from.Count > 5; }

        /// <summary>The ten clubs as a league. A new one every time: whoever gets it may change it.</summary>
        public League Open()
        {
            League lg = new League(); lg.Year = 1987; lg.Custom = this; HashSet<string> codes = new HashSet<string>();
            for (int t = 0; t < Clubs; t++)
            {
                Team c = new Team(); c.City = Club[t][0]; c.Nick = Club[t][1]; c.Abbr = Club[t][2]; string code = Club[t][3]; c.Code = code != "" && codes.Add(code) ? code : "C" + t; c.League = side[t] != null ? side[t] : c.Abbr == "AL" ? "AL" : c.Abbr == "NL" ? "NL" : (t & 1) == 0 ? "AL" : "NL"; c.Div = "E"; c.Park = code == "" ? "Original park" : "Ballpark"; c.ParkFactor = 1; c.Trim = Prg[Colours + t * 3] & 63; c.Shirt = Prg[Colours + t * 3 + 2] & 63; lg.Put(c);
                for (int s = 0; s < 16; s++) lg.Put(Man(t, s, c.Code));
            }
            lg.Schedule.Add(new SchedGame { Date = new DateTime(1987, 4, 6), Away = 0, Home = 1 }); lg.Ready(Prg); return lg;
        }

        Player Man(int t, int s, string code)
        {
            int at = t * 256 + s * 16; bool arm = s > 11; Player m = men[t * 16 + s], p = new Player(); string card = Letters(Prg, at); p.TeamCode = code; p.IsPitcher = arm; p.CartOffset = at; p.Age = m == null ? 27 : m.Age; p.Id = m == null ? "rom" + at.ToString("x3") : m.Id; p.First = m == null ? "" : m.First; p.Last = m == null ? card : m.Last; bool left = (Prg[at + 7] & 1) != 0;
            p.Throws = arm ? left ? 'L' : 'R' : m == null ? 'R' : m.Throws; p.Bats = !arm ? m != null && m.Bats == 'S' ? 'S' : left ? 'L' : 'R' : m == null ? p.Throws : m.Bats; p.Fielding = m == null ? 1 : m.Fielding; double mark = Season != 0 && arm ? (Prg[at + 8] + 100) / 100.0 : Mark(Prg, at, arm);
            if (m != null) { p.RealBat.Add(m.RealBat); p.RealPit.Add(m.RealPit); for (int i = 1; i < 10; i++) p.GamesAt[i] = m.GamesAt[i]; p.RealStarts = m.RealStarts; }
            if (!sure[t * 16 + s] && !arm)
            {   // numbers of his own: average and homers are on the card, the rest is what such a hitter usually has
                BatLine b = p.RealBat = new BatLine(); b.G = 140; b.AB = 500; b.H = (int)Math.Round(mark * 500); b.HR = Math.Min(b.H, (int)Prg[at + 9]); int left2 = b.H - b.HR; b.D = left2 / 5; b.T = left2 / 40; b.BB = 48; b.SO = 70; b.HBP = 3; b.SF = 4; b.SB = Math.Max(0, (Prg[at + 13] - 130) * 2); b.CS = b.SB / 3; b.R = 65; b.RBI = 35 + b.HR * 2;
            }
            if (!sure[t * 16 + s] && arm) { PitLine q = p.RealPit = new PitLine(); bool st = s < 14; q.G = st ? 33 : 55; q.GS = st ? 33 : 0; q.Outs = st ? 660 : 270; q.ER = (int)Math.Round(mark * q.Outs / 27); q.R = q.ER + q.ER / 10; q.H = q.Outs / 3 - 5 + q.ER / 6; q.HR = q.ER / 4; q.BB = q.Outs / 9; q.SO = q.Outs / 5; q.BF = q.Outs + q.H + q.BB; q.W = st ? 13 : 6; q.L = st ? 10 : 5; q.SV = st ? 0 : 15; }
            Pos own = stands[t * 16 + s]; if (!arm && m == null && own == Pos.P) p.GamesAt[1 + s % 8] = 100; if (own != Pos.P) p.GamesAt[(int)own] += 400; int best = 0; for (int i = 1; i < 10; i++) if (p.GamesAt[i] > (best == 0 ? 0 : p.GamesAt[best])) best = i; p.Primary = arm ? Pos.P : best == 0 ? Pos.DH : (Pos)best; if (p.Primary == Pos.DH) for (int i = 1; i < 9; i++) if (p.GamesAt[i] > 9 && (p.Primary == Pos.DH || p.GamesAt[i] > p.GamesAt[(int)p.Primary])) p.Primary = (Pos)i; p.MadeUp = !sure[t * 16 + s]; return p;
        }

        /// <summary>The batting order of the cartridge: its first eight men, each where he played most, all eight places taken; with the DH the ninth.</summary>
        public static Lineup Order(League lg, int team, bool dh)
        {
            List<Player> r = lg.Teams[team].Roster; double[] best = new double[256]; int[] how = new int[256]; for (int i = 1; i < 256; i++) best[i] = -1;
            for (int set = 0; set < 255; set++) { if (best[set] < 0) continue; int man = 0; for (int i = 0; i < 8; i++) if ((set >> i & 1) != 0) man++; for (int at = 0; at < 8; at++) if ((set >> at & 1) == 0) { double v = best[set] + Math.Sqrt(r[man].GamesAt[at + 1]) + .1; int to = set | 1 << at; if (v > best[to]) { best[to] = v; how[to] = at; } } }
            Lineup l = new Lineup(); for (int set = 255, man = 7; man >= 0; man--) { int at = how[set]; l.Who[man] = r[man].Index; l.At[man] = (Pos)(at + 1); set &= ~(1 << at); } l.Who[8] = dh ? r[8].Index : -1; l.At[8] = dh ? Pos.DH : Pos.P; return l;
        }
    }
}

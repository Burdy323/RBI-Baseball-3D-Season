using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// The numbers of 1986 and 1987, from the file numbers.txt beside the player data: year, club, player, number (kept as text: 0 and 00 are two numbers).
    /// Nobody is ever without one: who is not in the file gets a free one of his club, always the same.
    /// </summary>
    sealed class Numbers
    {
        readonly Dictionary<string, string> worn = new Dictionary<string, string>(); readonly Dictionary<string, string> elsewhere = new Dictionary<string, string>();       // elsewhere: any club of that year, for a man who was traded in our season
        public Numbers(string path)
        {
            try
            {
                if (File.Exists(path)) foreach (string l in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        string[] f = l.Split('\t'); if (f.Length < 4) continue; string n = f[3].Trim(); if (n.Length < 1 || n.Length > 2 || !char.IsDigit(n[0]) || !char.IsDigit(n[n.Length - 1])) continue; worn[f[0] + f[1] + f[2]] = n; if (!elsewhere.ContainsKey(f[0] + f[2])) elsewhere[f[0] + f[2]] = n;
                    }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        /// <summary>The number a man really wore for this club in this year; null: the file does not know.</summary>
        public string Real(int year, string club, string id) { string n; return worn.TryGetValue(year + club + id, out n) ? n : null; }
        public string Anywhere(int year, string id) { string n; return elsewhere.TryGetValue(year + id, out n) ? n : null; }

        // Numbers that these clubs had put away for a great man of old, as far as known. They are only kept from being given to somebody who has none here; what the file says always counts.
        const string Away = "ATL 21 35 41 44|BAL 4 5 20 22|BOS 4 8 9|CAL 26 29|CHA 2 3 4 9 11 19|CHN 14 26|CIN 1 5|CLE 3 5 19|DET 2 5 6|HOU 32 40|KCA 10|LAN 1 2 4 19 24 39 42 53|MIL 44|MIN 3 29|NYA 1 3 4 5 7 8 9 10 15 16 32 37 44|NYN 14 37|PHI 1 32 36|PIT 1 4 8 20 21 33 40|SFN 3 4 11 24 27 44|SLN 6 14 17 20 45";
        /// <summary>What nobody may be given in this club: its old heroes' numbers and those that are worn.</summary>
        public static HashSet<string> Gone(string club, IEnumerable<string> now) { HashSet<string> h = new HashSet<string>(now); foreach (string l in Away.Split('|')) if (l.StartsWith(club, StringComparison.Ordinal)) foreach (string n in l.Substring(4).Split(' ')) h.Add(n); return h; }

        static int Hash(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return (int)(h % 9973); }
        /// <summary>A number that nobody of the club wears: high ones for pitchers, low ones for the others. It depends only on the man and on what is taken.</summary>
        public static string Free(string id, bool pitcher, HashSet<string> taken)
        {
            int from = pitcher ? 31 : 2, many = pitcher ? 28 : 33, h = Hash(id); for (int i = 0; i < many; i++) { string n = (from + (h + i) % many).ToString(); if (!taken.Contains(n)) return n; } for (int i = 1; i < 99; i++) if (!taken.Contains(i.ToString())) return i.ToString(); return "99";
        }

        /// <summary>The numbers of a whole club as it is today. A man who came by a trade keeps his number when nobody here wears it.</summary>
        public Dictionary<int, string> Club(int year, Team t)
        {
            Dictionary<int, string> r = new Dictionary<int, string>(); HashSet<string> taken = Gone(t.Code, new string[0]); List<Player> rest = new List<Player>(); foreach (Player p in t.Roster) { string n = Real(year, t.Code, p.Id); if (n != null) { r[p.Index] = n; taken.Add(n); } else rest.Add(p); }
            rest.Sort(delegate(Player a, Player b) { return string.CompareOrdinal(a.Id, b.Id); }); List<Player> none = new List<Player>(); foreach (Player p in rest) { string n = Anywhere(year, p.Id); if (n != null && taken.Add(n)) r[p.Index] = n; else none.Add(p); }
            foreach (Player p in none) { string n = Free(p.Id, p.IsPitcher, taken); taken.Add(n); r[p.Index] = n; } return r;
        }
    }

    /// <summary>
    /// Who is who on the field. The cartridge knows its men only by places in a list of sixteen for each side; batter, pitcher and the men in the field can be read from its memory at any time, but it forgets who a runner is.
    /// So this follows them from the plate, at the same points of its program where our own box score does. It only listens. A man's number here: 1 + 16 * side + place, side 0 visitors; 0 nobody.
    /// </summary>
    sealed class Roll
    {
        const int BatterIn = 0x0B3D4, PitcherIn = 0x0B34C, Walk = 0x0B5AF, After = 0x0AD20; static readonly int[] HookAt = { BatterIn, PitcherIn, Walk, After };
        readonly Machine m; readonly CartGame game; readonly byte[] ram; readonly Action<int> next; readonly int[] on = { -1, -1, -1 }; int lastHalf = -1; readonly int[] threw = new int[2];       // threw: who has pitched already, one bit for each place
        /// <summary>Goes on by one whenever somebody else may stand in the hitting view.</summary>
        public int Turn = 1;
        /// <summary>For the untouched cartridge: which place in the order plays where (side, Pos), worked out by Jersey from real games.</summary>
        public int[,] Plays;

        public Roll(Machine machine, CartGame g)
        {
            m = machine; game = g; ram = m.Ram; if (g != null) { for (int b = 0; b < 3; b++) if (g.BaseWho[b] >= 0) for (int s = 0; s < 16; s++) if (g.PlayerAt(g.Half, s) == g.BaseWho[b]) on[b] = s; lastHalf = Half; } next = m.OnExec; foreach (int h in HookAt) m.Hooks[h] = 1; m.OnExec = Hear;
        }
        int Bat { get { return ram[0x115] != 0 ? 1 : 0; } }
        int Half { get { return ram[0x114] * 2 + Bat; } }
        void Hear(int o)
        {
            if (next != null) next(o); int bat = Bat; switch (o)
            {
                case BatterIn: if (Half != lastHalf) { lastHalf = Half; on[0] = on[1] = on[2] = -1; } Turn++; break;
                case PitcherIn: Turn++; for (int t = 0; t < 2; t++) threw[t] |= 1 << (ram[0x600 + t * 16] & 15); break;
                case Walk: if (on[0] >= 0) { if (on[1] >= 0) on[2] = on[1]; on[1] = on[0]; } on[0] = ram[0x620 + bat * 16] & 15; break;
                case After:
                    {   // the runner objects say who stands where
                        int[] r = { -1, -1, -1 }; for (int k = 0; k < 4; k++) { int obj = ram[0x66 + k * 2] | ram[0x67 + k * 2] << 8, st = ram[(obj + 1) & 0x7FF], who = k == 0 ? ram[0x620 + bat * 16] & 15 : on[k - 1]; if (st < 0x0F && who >= 0) r[st < 7 ? 0 : st < 0x0B ? 1 : 2] = who; } for (int b = 0; b < 3; b++) on[b] = r[b];
                    }
                    break;
            }
        }

        static int Id(int side, int place) { return place < 0 || place > 15 ? 0 : 1 + side * 16 + place; }
        public int Batter { get { return Id(Bat, ram[0x620 + Bat * 16] & 15); } }
        public int Pitcher { get { return Id(1 - Bat, ram[0x600 + (1 - Bat) * 16] & 15); } }
        /// <summary>The men who sit in this side's bullpen (k: 0, 1): never the one on the mound, and those who have not pitched yet before the others.</summary>
        public int Pen(int side, int k) { int now = ram[0x600 + side * 16] & 15; for (int late = 0; late < 2; late++) for (int s = 13; s < 17; s++) { int p = s == 16 ? 12 : s; if (p == now || (threw[side] >> p & 1) != late || game != null && game.PlayerAt(side, p) < 0) continue; if (k-- == 0) return Id(side, p); } return 0; }
        public int Runner(int b)
        {
            if (on[b] >= 0) return Id(Bat, on[b]); int ahead = 1; for (int i = 0; i < b; i++) if (ram[0x122 + i] != 0) ahead++;       // we began to listen when he was on base already: most likely the man who batted before this one
            int order = ram[0x120 + Bat]; if (order < 1 || order > 9) return 0; return InOrder(Bat, (order - 1 - ahead + 9) % 9 + 1);
        }
        int InOrder(int side, int order)
        {
            for (int s = 0; s < 16; s++) { int v = ram[0x640 + side * 16 + s]; if (v == order && !(order == 9 && game != null && game.Set.DH) || v == 0xFE && order == 9) return Id(side, s); } return order <= 8 ? Id(side, order - 1) : 0;
        }
        /// <summary>Who plays at this place of the fielding side now. A pinch-hitter stays in the game at the place of the man he hit for.</summary>
        public int Fielder(Pos at)
        {
            if (at == Pos.P) return Pitcher; int f = 1 - Bat; if (game != null) { for (int i = 0; i < 9; i++) if (game.Set.Nine[f].At[i] == at) return InOrder(f, i + 1); return 0; }
            int[,] p = Plays; return p == null || p[f, (int)at] == 0 ? 0 : InOrder(f, p[f, (int)at]);
        }
        /// <summary>First, second, third, short, left, centre, right: the order in which the cartridge keeps its fielders.</summary>
        public static readonly Pos[] Order = { Pos.B1, Pos.B2, Pos.B3, Pos.SS, Pos.LF, Pos.CF, Pos.RF };
        public int Who(Figure f)
        {
            switch (f.Kind)
            {
                case SpriteKind.Batter: return Batter;
                case SpriteKind.Pitcher: return Pitcher;
                case SpriteKind.Catcher: return Fielder(Pos.C);
                case SpriteKind.Runner: return f.Field && f.Type == 1 ? Batter : f.Type >= 2 && f.Type <= 4 ? Runner(f.Type - 2) : 0;
                case SpriteKind.Fielder: return f.Type == 5 ? Pitcher : f.Type == 6 ? Fielder(Pos.C) : f.Type >= 7 && f.Type <= 13 ? Fielder(Order[f.Type - 7]) : 0;
            }
            return 0;
        }
    }

    /// <summary>
    /// Name and number on every player's back in the modern view. One picture holds the backs of all men who are dressed for this game, sixteen for each side; they are painted aside when the game begins
    /// (Lettering), so nothing has to be made when a new man comes up. The figure says with one number which piece of the picture is his; the shirt's material lays it on as sewn cloth.
    /// </summary>
    static class Jersey
    {
        /// <summary>true: the options page has the line JERSEY NAMES, and the setting jerseynames counts (0 as in 1986/87, 1 names for every club). false: no line, no setting: the backs are always as they were in 1986/87.</summary>
        public static readonly bool Option = false;
        public static bool Always(Settings c) { return Option && c.Int("jerseynames", 1) != 0; }

        const int W = 512, H = 344, Cols = 4, Rows = 8, Men = 32;
        sealed class Job { public string[] Club = new string[2]; public int Year; public readonly int[] ClubYear = new int[2]; public readonly int[] Shirt = new int[2], Cap = new int[2]; public bool Names; public readonly string[] Name = new string[Men], Number = new string[Men]; public readonly bool[] There = new bool[Men]; public readonly Queue<KeyValuePair<int, int[]>> Done = new Queue<KeyValuePair<int, int[]>>(); public bool End; public readonly int[] Tone = new int[Men]; }
        static Job job, shown; static int[] tones = new int[Men]; static int tex; static Numbers file; static string from; static readonly object gate = new object(); static League[] real;

        // ------------------------------------------------------------------ before every picture

        static readonly string[] Two = { "CAL", "BOS", "DET", "MIN", "HOU", "NYN", "SLN", "SFN", "AL", "NL" };       // the untouched cartridge's own teams, in its order
        /// <summary>Before every picture: are the backs of these men there? Otherwise they are painted now, aside, and appear when all of them are ready, long before the first pitch.</summary>
        public static void Ready(App app, CartGame game, GameState g, Render r, Roll roll, Machine m)
        {
            r.Tex[8] = shown != null ? tex : 0; int a = m.Ram[0x116] & 15, b = m.Ram[0x117] & 15; if (game == null && (a > 9 || b > 9 || g.Inning == 0 || g.Scene == BatView.Scene.Other)) return; bool names = Always(app.Cfg);
            if (job == null || job.Names != names || job.Shirt[0] != g.Rgb2[0] || job.Shirt[1] != g.Rgb2[1] || job.Cap[0] != g.Rgb1[0] || job.Cap[1] != g.Rgb1[1] || !ReferenceEquals(of, m) || game == null && (slots != a * 16 + b))
            {
                Job j = new Job(); j.Names = names; for (int t = 0; t < 2; t++) { j.Shirt[t] = g.Rgb2[t]; j.Cap[t] = g.Rgb1[t]; } of = m; slots = a * 16 + b; job = j; shown = null; r.Tex[8] = 0; string path = Path.Combine(Path.Combine(app.Root, "data"), "numbers.txt");
#if TEST
                path = Environment.GetEnvironmentVariable("RBI_NUMBERS") ?? path;
#endif
#if TEST
                TestJobs++; System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
#endif
                Thread aside = new Thread(delegate() { try { if (game != null) Ours(j, game, path); else Cartridge(j, app, m.Cart.Prg, a, b, path, roll); if (j == job) tones = j.Tone; Paint(j); } catch (Exception e) { Trouble(e); } }); aside.IsBackground = true; aside.Priority = ThreadPriority.BelowNormal; aside.Start(); if (app.In.Scripted) aside.Join();
#if TEST
                TestMs = w.Elapsed.TotalMilliseconds;
#endif
            }
            if (shown == job) return; if (tex == 0) tex = Gl.Texture(W * Cols, H * Rows, null, true, false, true);
            for (int n = 0; n < (app.In.Scripted ? Men : 3); n++)
            {   // a few pieces for each picture: nobody notices the upload
                KeyValuePair<int, int[]> q; lock (job.Done) { if (job.Done.Count == 0) break; q = job.Done.Dequeue(); } Put(q.Key, q.Value);
            }
            bool end; lock (job.Done) end = job.End && job.Done.Count == 0; if (end) { Gl.Refill(tex, 1, 1, new int[1]); shown = job; r.Tex[8] = tex; roll.Turn++; }       // Refill: makes the small copies; the first point of the picture is empty anyway
        }
        static Machine of; static int slots;
        static unsafe void Put(int i, int[] pix) { Gl.glBindTexture(Gl.TEX2D, tex); fixed (int* p = pix) Gl.glTexSubImage2D(Gl.TEX2D, 0, i % Cols * W, i / Cols * H, W, H, Gl.BGRA, Gl.UBYTE, (IntPtr)p); }
        static void Trouble(Exception e)
        {
#if TEST
            Console.WriteLine("JERSEY ERROR " + e);
#endif
        }
        /// <summary>For the figure's material: 1 + the piece of the picture with this man's back, 0: a plain back.</summary>
        public static float Back(Man a) { int w = a.Who; return w < 1 || w > Men || a.Team == 2 || shown == null || !shown.There[w - 1] ? 0 : w; }

        /// <summary>This man's skin tone (see Tones). It is known a moment after the game begins, before the backs are painted, and stays when a club changes its shirts.</summary>
        public static int Tone(Man a) { int w = a.Who; return w < 1 || w > Men || a.Team == 2 ? Tones.Fair : Math.Max(Tones.Fair, tones[w - 1]); }
        static string Skins(string numbers) { return Path.Combine(Path.GetDirectoryName(numbers), "skins.txt"); }       // lies beside numbers.txt

        // ------------------------------------------------------------------ who wears what

        static Numbers Open(string path) { lock (gate) { if (file == null || from != path) { file = new Numbers(path); from = path; } return file; } }
        static int Much(Player p) { return p == null ? -1 : p.IsPitcher ? p.RealPit.G * 3 : p.RealBat.G; }
        /// <summary>Two men of one club wore the same number in the course of the year now and then. When both are dressed today, the one who played less takes a free one (first: the one who comes later in the list, for the cartridge's own teams).</summary>
        static void Apart(Job j, int side, Player[] p, HashSet<string> taken, bool first)
        {
            for (int i = 0; i < 16; i++) for (int k = i + 1; k < 16; k++) { int a = side * 16 + i, b = side * 16 + k; if (!j.There[a] || !j.There[b] || j.Number[a] != j.Number[b]) continue; int less = !first && Much(p[i]) < Much(p[k]) ? i : k; j.Number[side * 16 + less] = Numbers.Free(p[less] != null ? p[less].Id : j.Name[side * 16 + less], less > 11, taken); taken.Add(j.Number[side * 16 + less]); }
        }
        static void Ours(Job j, CartGame game, string path)
        {
            League lg = game.Set.Lg; j.Year = lg.Year; Numbers n = Open(path); for (int t = 0; t < 2; t++)
            {
                Team c = lg.Teams[game.Set.Team[t]]; j.Club[t] = c.Code; Dictionary<int, string> no = n.Club(lg.Year, c); Player[] p = new Player[16]; for (int s = 0; s < 16; s++) { int w = game.PlayerAt(t, s); if (w < 0) continue; Player q = p[s] = lg.Players[w]; int i = t * 16 + s; j.There[i] = true; j.Tone[i] = Tones.Of(Skins(path), q.Id); j.Name[i] = Sewn(q, c.Code, c.Roster); string v; j.Number[i] = no.TryGetValue(w, out v) ? v : Numbers.Free(q.Id, q.IsPitcher, Numbers.Gone(c.Code, no.Values)); }
                Apart(j, t, p, Numbers.Gone(c.Code, no.Values), false);
            }
        }
        /// <summary>Kansas City put a first initial before a name that two men had: D. JACKSON. In St. Louis Ozzie Smith wore O. SMITH.</summary>
        static string Sewn(Player q, string club, List<Player> all) { string s = Lettering.Capitals(q.Last); if (club == "SLN" && s == "SMITH" && q.First.StartsWith("O", StringComparison.Ordinal)) return "O. " + s; if (club == "KCA" && all != null) foreach (Player o in all) if (o != q && o.Last == q.Last) return char.ToUpperInvariant(q.First[0]) + ". " + s; return s; }

        /// <summary>
        /// The untouched cartridge: its cards have names of six letters at most, but they are real men of 1986 and 1987. Most of them are marked in the player data; the others (the all-stars, who often are on their own club's card too) are found by name and by the rest of the card.
        /// Where somebody plays is not on the card: the eight men of the line-up get the places at which they really played most.
        /// </summary>
        static void Cartridge(Job j, App app, byte[] prg, int a, int b, string path, Roll roll)
        {
            Custom u = Custom.Running; if (u != null && u.Problem == "") { Theirs(j, u.Open(), a, b, path, roll); return; }
            if (real == null) real = new League[] { app.OpenLeague(1986), app.OpenLeague(1987) }; Numbers n = Open(path); int[,] plays = new int[2, 10]; int[] team = { a, b }; for (int t = 0; t < 2; t++)
            {
                string code = Two[team[t]]; j.Club[t] = code; int year = team[t] < 2 || team[t] == 4 || team[t] == 5 ? 1986 : 1987; if (t == 1 || j.Year == 0) j.Year = year; j.ClubYear[t] = year; Player[] p = new Player[16]; HashSet<string> taken = Numbers.Gone(code, new string[0]); for (int s = 0; s < 16; s++)
                {
                    int at = team[t] * 256 + s * 16, i = t * 16 + s; string card = Card(prg, at); if (card == "") continue; int y; Player q = p[s] = Real(prg, at, card, code, year, s > 11, out y); j.There[i] = true; j.Tone[i] = Tones.Of(Skins(path), q != null ? q.Id : null); j.Name[i] = q != null ? Sewn(q, code, null) : card; string v = q != null ? n.Real(y, q.TeamCode, q.Id) ?? n.Anywhere(y, q.Id) : null; j.Number[i] = v; if (v != null) taken.Add(v);
                }
                for (int s = 0; s < 16; s++) if (j.There[t * 16 + s] && j.Number[t * 16 + s] == null) { string v = Numbers.Free(p[s] != null ? p[s].Id : j.Name[t * 16 + s], s > 11, taken); taken.Add(v); j.Number[t * 16 + s] = v; }
                Apart(j, t, p, taken, true); Places(p, plays, t);
            }
            roll.Plays = plays;
        }
        /// <summary>A custom cartridge that runs as it is: its teams are known as a league.</summary>
        static void Theirs(Job j, League lg, int a, int b, string path, Roll roll)
        {
            Numbers n = Open(path); int[,] plays = new int[2, 10]; int[] team = { a, b }; j.Year = lg.Year; for (int t = 0; t < 2; t++)
            {
                Team c = lg.Teams[team[t]]; j.Club[t] = c.Code; j.ClubYear[t] = lg.Year; Dictionary<int, string> no = n.Club(lg.Year, c); Player[] p = c.Roster.ToArray(); HashSet<string> taken = Numbers.Gone(c.Code, no.Values);
                for (int s = 0; s < 16; s++) { int i = t * 16 + s; string v; j.There[i] = true; j.Tone[i] = Tones.Of(Skins(path), p[s].Id); j.Name[i] = Sewn(p[s], c.Code, c.Roster); j.Number[i] = no.TryGetValue(p[s].Index, out v) ? v : Numbers.Free(p[s].Id, s > 11, taken); taken.Add(j.Number[i]); } Apart(j, t, p, taken, true); Places(p, plays, t);
            }
            roll.Plays = plays;
        }
        static string Card(byte[] prg, int at) { string s = ""; for (int k = 1; k < 7; k++) { int c = prg[at + k]; s += c >= 0x0A && c < 0x24 ? (char)('A' + c - 0x0A) : c >= 0x28 && c < 0x42 ? (char)('A' + c - 0x28) : c == 0x25 ? '.' : ' '; } return s.Trim(); }
        static string Plain(string s) { string r = ""; foreach (char c in Lettering.Capitals(s).ToUpperInvariant()) if (c >= 'A' && c <= 'Z') r += c; else if (c == 'Ñ') r += 'N'; return r; }
        static Player Real(byte[] prg, int at, string card, string club, int year, bool pitcher, out int y)
        {
            for (int k = 0; k < 2; k++) foreach (Player p in real[k].Players) if (p.CartOffset == at) { y = real[k].Year; return p; }
            Player best = null; double most = 0; y = year; string want = Plain(card); for (int k = 0; k < 2; k++) foreach (Player p in real[k].Players)
                {
                    if (p.IsPitcher != pitcher) continue; string name = Plain(p.Last), full = Plain(p.First).Substring(0, 1) + name; if (!name.StartsWith(want, StringComparison.Ordinal) && !full.StartsWith(want, StringComparison.Ordinal) && !(want.Length >= 4 && Short(name, want))) continue; Team t = real[k].Find(p.TeamCode); bool star = club == "AL" || club == "NL"; if (star ? t.League != club : t.Code != club) continue;
                    double v = Much(p) + (real[k].Year == year ? 60 : 0) + (name.Length <= 6 == (name == want) ? 80 : 0); if (p.CartOffset >= 0 && p.CartOffset + 16 <= prg.Length) { int same = 0; for (int i = 1; i < 16; i++) if (prg[at + i] == prg[p.CartOffset + i]) same++; v += same * 40; } if (v > most) { most = v; best = p; y = real[k].Year; }
                }
            return best;
        }
        /// <summary>Are these the letters of the name with some left out?</summary>
        static bool Short(string name, string want) { int i = 0; foreach (char c in name) if (i < want.Length && c == want[i]) i++; return i == want.Length && name[0] == want[0]; }
        static void Places(Player[] p, int[,] plays, int side)
        {
            // the best sum over all ways to give eight men eight places
            double[] best = new double[256]; int[] how = new int[256]; for (int i = 1; i < 256; i++) best[i] = -1; for (int set = 0; set < 255; set++) { if (best[set] < 0) continue; int man = 0; for (int i = 0; i < 8; i++) if ((set >> i & 1) != 0) man++; for (int at = 0; at < 8; at++) if ((set >> at & 1) == 0) { double v = best[set] + (p[man] == null ? .1 : Math.Sqrt(p[man].GamesAt[at + 1]) + .1); int to = set | 1 << at; if (v > best[to]) { best[to] = v; how[to] = at; } } }
            for (int set = 255, man = 7; man >= 0; man--) { int at = how[set]; plays[side, at + 1] = man + 1; set &= ~(1 << at); }
        }

        // ------------------------------------------------------------------ painting

        static void Paint(Job j)
        {
            using (Bitmap p = new Bitmap(W, H, PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(p)) for (int i = 0; i < Men; i++)
                {
                    int t = i / 16; int[] pix = new int[W * H]; if (j.There[i])
                    {
                        g.Clear(Color.Transparent); int year = j.ClubYear[t] != 0 ? j.ClubYear[t] : j.Year; Lettering.Style s = Lettering.Find(j.Club[t], t == 0, year, j.Cap[t], j.Shirt[t]); Lettering.Paint(g, W / (2 * Lettering.Half), s, s.Named || j.Names ? j.Name[i] : "", j.Number[i], j.Shirt[t]); g.Flush();
                        BitmapData d = p.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); System.Runtime.InteropServices.Marshal.Copy(d.Scan0, pix, 0, pix.Length); p.UnlockBits(d);
                    }
                    lock (j.Done) j.Done.Enqueue(new KeyValuePair<int, int[]>(i, pix)); if (j != job) return;
                }
            lock (j.Done) j.End = true;
        }

#if TEST
        /// <summary>For the picture of all clubs (lab:backs): fills the picture with these backs, "CLUB:h or r:86 or 87:SHIRT:CAP:NAME:NUMBER" each; NAME with ! in front: also where the club wore none.</summary>
        public static void Test(string[] item)
        {
            if (tex == 0) tex = Gl.Texture(W * Cols, H * Rows, null, true, false, true); Job j = new Job(); for (int i = 0; i < item.Length && i < Men; i++) using (Bitmap p = new Bitmap(W, H, PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(p))
                    {
                        string[] q = item[i].Split(':'); int shirt = Convert.ToInt32(q[3], 16); Lettering.Style s = Lettering.Find(q[0], q[1] == "r", 1900 + int.Parse(q[2]), Convert.ToInt32(q[4], 16), shirt); bool all = q[5].StartsWith("!"); Lettering.Paint(g, W / (2 * Lettering.Half), s, all || s.Named ? Lettering.Capitals(q[5].TrimStart('!')) : "", q[6], shirt); int[] pix = new int[W * H]; BitmapData d = p.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); System.Runtime.InteropServices.Marshal.Copy(d.Scan0, pix, 0, pix.Length); p.UnlockBits(d); Put(i, pix); j.There[i] = true;
                    }
            Gl.Refill(tex, 1, 1, new int[1]); shown = job = j;
        }
        public static void TestTones(params int[] t) { t.CopyTo(tones, 0); }
        public static int TestTex { get { return tex; } } public static int TestJobs; public static double TestMs;      // how often the backs were painted, and how long the last time took
        /// <summary>backlist: everybody of the untouched cartridge's ten teams, and for both seasons every club's roster is checked for men without a number and for two men with the same.</summary>
        public static void TestList(App app, string path)
        {
            byte[] prg = app.Prg; for (int t = 0; t < 10; t += 2)
            {
                Job j = new Job(); Roll r = new Roll(new Machine(new Cart(app.Rom)), null); Cartridge(j, app, prg, t, t + 1, path, r); for (int s = 0; s < 2; s++) { StringBuilder o = new StringBuilder(j.Club[s] + " " + j.ClubYear[s] + ":"); for (int i = 0; i < 16; i++) { string at = ""; for (int p = 1; p < 9; p++) if (r.Plays[s, p] == i + 1) at = " " + (Pos)p; o.Append(" " + Card(prg, (t + s) * 256 + i * 16) + "=" + j.Name[s * 16 + i] + " " + j.Number[s * 16 + i] + " tone " + j.Tone[s * 16 + i] + at + ","); } Console.WriteLine(o); }
            }
            foreach (string deal in "1987 BOS NYA Boggs|1987 NYA BOS Mattingly|1986 PHI NYA Schmidt|1986 KCA CHN Brett|1987 CHN SLN Dawson|1987 MIN SDN Puckett".Split('|'))
            {
                string[] q = deal.Split(' '); foreach (League lg in real) if (lg.Year.ToString() == q[0]) { Numbers n = Open(path); Team a = lg.Find(q[1]), b = lg.Find(q[2]); Player m = null; foreach (Player p in a.Roster) if (p.Last == q[3] && (m == null || p.RealBat.G > m.RealBat.G)) m = p; Dictionary<int, string> was = n.Club(lg.Year, a), before = n.Club(lg.Year, b); a.Roster.Remove(m); b.Roster.Add(m); Dictionary<int, string> now = n.Club(lg.Year, b); string holds = "nobody"; foreach (Player p in b.Roster) if (p != m && now[p.Index] == was[m.Index]) holds = p.Last; bool same = true; foreach (KeyValuePair<int, string> k in before) if (now[k.Key] != k.Value) same = false; Console.WriteLine("trade " + deal + ": had " + was[m.Index] + ", worn there by " + holds + ", gets " + now[m.Index] + ", twice the same " + (n.Club(lg.Year, b)[m.Index] == now[m.Index]) + ", the others keep theirs " + same); b.Roster.Remove(m); a.Roster.Add(m); }
            }
            foreach (League lg in real) { int men = 0, file = 0, same = 0; Numbers n = Open(path); foreach (Team c in lg.Teams) { Dictionary<int, string> d = n.Club(lg.Year, c); Dictionary<string, string> who = new Dictionary<string, string>(); foreach (Player p in c.Roster) { men++; if (n.Real(lg.Year, c.Code, p.Id) != null) file++; else Console.WriteLine("  " + lg.Year + " " + c.Code + " not in the file: " + p.First + " " + p.Last + " gets " + d[p.Index]); string o; if (who.TryGetValue(d[p.Index], out o)) { same++; Console.WriteLine("  " + lg.Year + " " + c.Code + " " + d[p.Index] + ": " + o + " and " + p.Last); } else who[d[p.Index]] = p.Last; } } Console.WriteLine(lg.Year + ": " + men + " men, " + file + " in the file, " + same + " pairs with one number"); }
        }
        public static string TestName(int who) { return who == 0 ? "nobody" : job == null || !job.There[who - 1] ? "?" + who : job.Club[(who - 1) / 16] + " " + job.Name[who - 1] + " " + job.Number[who - 1]; }
#endif

        // ------------------------------------------------------------------ on the cloth

        /// <summary>
        /// sewn: name and number on the back of the shirt (a: angle round the trunk, y: height, R: radius there). They follow the round of the body: a foot along the cloth stays a foot. Seen from behind, his right is on the right, so nothing is ever mirrored.
        /// Cloth on cloth: the same weave, folds and light as the shirt (the caller goes on with them), an edge that is raised by a thread, and a breath of shade beside it; both are gone where they would only shimmer.
        /// </summary>
        public const string Glsl = @"vec3 tame(vec3 c);
void sewn(float a,float y,float R,inout Surf s,inout float h){ if(face.w<.5) return; vec2 q=vec2(sign(a)*(3.14159265-abs(a))*R/2.56+.5,(3.99-y)/1.72),dx=dFdx(q),dy=dFdy(q); if(cos(a)>-.1||max(abs(q.x-.5),abs(q.y-.5))>.498) return;
 float i=floor(face.w-.5); vec2 k=vec2(.25,.125),o=vec2(mod(i,4.),floor(i*.25)); vec4 c=textureGrad(wearT,(o+q)*k,dx*k*.8,dy*k*.8); float w=max(length(dx),length(dy)),n=1.-smoothstep(.002,.006,w);
 if(n>0.){ float e=textureGrad(wearT,(o+q)*k,vec2(.020,0.)*k,vec2(0.,.030)*k).a; s.c*=1.-.20*n*e*(1.-c.a); h+=.0075*n*smoothstep(.1,.9,c.a); }
 s.c=mix(s.c,tame(lin(c.rgb/max(c.a,.004))),c.a); }
";
    }
}

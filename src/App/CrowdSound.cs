using System;
using System.Threading;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    sealed partial class App { /// <summary>What one hears from the stands in the 3D views.</summary>
        public readonly CrowdSound Fans = new CrowdSound((uint)Environment.TickCount | 1); internal static void Readied(params Type[] all) { Ready(all); } }

    /// <summary>
    /// The sound of the people in the stands, put together from recordings of real crowds (CrowdPack): beds of talk that go on at three places round the listener, over them single people, hawkers, and what everybody
    /// makes of the game. CrowdMood says what happens and what lies in the air, CrowdSoundStage.cs decides who opens his mouth; this half plays the pieces, puts them at their places and lets the bowl answer.
    /// The game thread calls Frame once per console frame; when it stops calling (menu, pause of the program, end of the game) the sound fades away by itself and nothing old comes back. Add runs on the sound
    /// thread: it takes no memory, waits for nobody and never touches the file.
    /// </summary>
    sealed partial class CrowdSound : ISoundPart
    {
        const int Rate = 48000, Block = 240;       // 5 ms
        /// <summary>0..1, the setting CROWD NOISE.</summary>
        public volatile float Volume = .7f;
        /// <summary>From the announcer. Speaker, 0..1: he is speaking, the stands step back; Hold: he has something to say. In both cases no hawker begins.</summary>
        public volatile float Speaker; public volatile bool Hold;
        /// <summary>The beds of an average park lie at about -27 LUFS in the file; this makes them fit the cartridge's music.</summary>
        const float Loud = 1.15f;

        // ------------------------------------------------------------------ from the game thread

        readonly float[] want = new float[Air.Count]; volatile int beats, state; volatile bool ready; volatile int room; CrowdMood mood; Machine heard;       // want: what lies in the air now; beats: frames told so far
        struct Word { public Fan What; public float Much; public int Beat; } readonly Word[] words = new Word[64]; volatile int said; int listened;       // a ring: one writes, one reads
        static bool asked;
        /// <summary>The recordings are read when the first 3D picture is shown, not before.</summary>
        public void Load(string root) { if (asked) return; asked = true; CrowdPack.Want(System.IO.Path.Combine(System.IO.Path.Combine(root, "data"), "crowd.dat")); }
        /// <summary>After every console frame while a game is shown in 3D. loud: false during fast-forward, then only the mood is kept.</summary>
        public void Frame(Machine m, View3D v, CartGame g, double seats, bool loud)
        {
            if (cast == null) Cast(); if (mood == null || heard != m) { heard = m; mood = new CrowdMood(m, v, g); chip = m.Apu; Room(m.Park as Grounds, seats); }
            mood.Step(); for (int i = 0; i < Air.Count; i++) want[i] = mood.Now[i]; if (loud) for (int i = 0; i < mood.Fresh; i++) Say(mood.Cues[i].What, mood.Cues[i].Much); state = loud ? 1 : 0; beats++;
        }
        /// <summary>Something has happened; for tests too.</summary>
        public void Say(Fan what, float much) { int n = said; words[n & 63].What = what; words[n & 63].Much = much; words[n & 63].Beat = beats; Thread.MemoryBarrier(); said = n + 1; }
        /// <summary>The game is over and its picture stands still: the crowd calms down in real time.</summary>
        public void After(double seconds) { if (mood == null) return; mood.After(seconds); for (int i = 0; i < Air.Count; i++) want[i] = mood.Now[i]; state = 1; beats++; }
        /// <summary>The classic view, another game: what was heard so far is forgotten.</summary>
        public void Forget() { mood = null; heard = null; chip = null; state = 0; }
        /// <summary>For tests: the air set by hand.</summary>
        public void Feels(float[] f) { if (cast == null) Cast(); for (int i = 0; i < Air.Count; i++) want[i] = f[i]; state = 1; beats++; }

        // Bowls: how long the park rings (seconds), how much of that is heard, and how full it was on an average day of 1986 (thousands, rounded). Domes ring longest, bowls with a second deck all round more than open ones.
        static readonly string[] Codes = { "", "ATL", "BAL", "BOS", "CAL", "CHA", "CHN", "CIN", "CLE", "DET", "HOU", "KCA", "LAN", "MIL", "MIN", "MON", "NYA", "NYN", "OAK", "PHI", "PIT", "SDN", "SEA", "SFN", "SLN", "TEX", "TOR" };
        static readonly float[] Rings = { 1.5f, 1.7f, 1.4f, 1.2f, 1.7f, 1.5f, 1.2f, 1.8f, 1.8f, 1.6f, 3.4f, 1.3f, 1.4f, 1.4f, 3.6f, 2.0f, 1.7f, 1.6f, 1.7f, 1.9f, 1.8f, 1.6f, 3.9f, 1.6f, 1.8f, 1.3f, 1.3f };
        static readonly float[] Full = { 26, 17, 25, 27, 32, 18, 23, 21, 18, 23, 21, 29, 37, 16, 20, 14, 28, 34, 16, 24, 13, 22, 13, 19, 30, 21, 30 };
        /// <summary>seats: how much of a usual day's crowd has come: 1 as always, 2 for a World Series.</summary>
        public void Room(Grounds g, double seats) { int k = g == null ? 0 : Math.Max(0, Array.IndexOf(Codes, g.Code)); people = (float)Math.Max(8, Math.Min(60, Full[k] * seats)); room = k; }
        volatile float people = 26; public bool Dome { get { return Rings[room] > 3; } }

        /// <summary>How many have come for this game, for Room: weekends draw more than weekdays, a winner more than a loser, opening day and the postseason most of all.</summary>
        public static double House(Matchup m, Season s)
        {
            if (m == null || s == null) return 1; if (m.Series != null) return m.Series.Name == "WORLD SERIES" ? 3 : 2.5; Record r = s.Rec[m.Home]; int n = r.W + r.L; if (n == 0 && s.LiveStats) return 1.7;
            DayOfWeek d = s.TodayDate.DayOfWeek; double k = d == DayOfWeek.Friday || d == DayOfWeek.Saturday || d == DayOfWeek.Sunday ? 1.22 : .86; return n < 10 ? k : k * (1 + 1.8 * ((double)r.W / n - .5));
        }

        uint seed; float Rnd() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) * (1f / 16777216); }
        float R(float a, float b) { return a + (b - a) * Rnd(); }
        bool Luck(float p) { return Rnd() < p; }
        static float Db(double d) { return (float)Math.Pow(10, d / 20); }
        static float Clamp(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        long clock;       // samples since the program began

        public CrowdSound(uint start) { seed = start == 0 ? 1 : start; Tune(); Thread t = new Thread(delegate() { App.Readied(typeof(CrowdSound), typeof(CrowdMood), typeof(GameState), typeof(CrowdPack), typeof(CrowdCode), typeof(Mdct)); ready = true; }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start(); }
        public bool Ready { get { return ready; } } public CrowdMood Mood { get { return mood; } }

        // ------------------------------------------------------------------ one piece being played

        const int Voices = 64, Bed = 0, Hot = 1, Crowd = 2, Flight = 3, Hands = 4, One = 5, Sell = 6, Groups = 7;
        struct Voice
        {
            public bool On, Loop, Turned; public int Piece, Group, Wait, In, Out, Age; public double Pos, Step; public float Vol, Last, Dying, Left, Right, Wide, Send, Air, Slide, L1, L2, R1, R2; public long Stop;      // Wait: samples until it begins; In, Out: samples of its fades; Stop: length in samples of the sound that goes out; Dying: the rest of a voice that has been sent away; Air: how much of the treble comes through; Slide: how it walks from left to right; Turned: a stereo piece with left and right exchanged
        }
        readonly Voice[] who = new Voice[Voices]; readonly float[] gain = new float[Groups], gainTo = new float[Groups], glide = new float[Groups]; CrowdPack pack;
        readonly float[] dryL = new float[Block], dryR = new float[Block], sendL = new float[Block], sendR = new float[Block], wide = new float[Block];

        /// <summary>A place for one more; -1 when the stage is full (that piece is left out).</summary>
        int Free() { for (int i = 0; i < Voices; i++) if (!who[i].On) return i; return -1; }

        /// <summary>
        /// Begins a piece. db over its own loudness; pan -1 left .. 1 right; width 0 from one place .. 1 all round; far 0 close .. 1 at the other end of the park; wait: seconds; speed: 1 as recorded;
        /// skip: seconds of the piece left out at its start; most: seconds after which it has ended, 0: as long as it is. Gives the number of the voice.
        /// </summary>
        int Play(int piece, int group, float db, float pan, float width, float far, float wait, float speed, float skip, float most, float fadeIn, float fadeOut)
        {
            if (piece < 0) return -1; CrowdPack.Piece q = pack.All[piece]; if (q.Len == 0) return -1; int i = Free(); if (i < 0) return -1; Voice v = new Voice(); v.On = true; v.Piece = piece; v.Group = group; v.Wait = (int)(Math.Max(0, wait) * Rate); v.Step = speed * q.Rate / Rate; v.Pos = Math.Max(0, skip * q.Rate); v.Loop = false;
            double all = (q.Len - 4 - v.Pos) / v.Step; if (all < Rate / 20) return -1; if (most > 0) all = Math.Min(all, most * Rate); v.Stop = (long)all; v.In = Math.Max(1, (int)(fadeIn * Rate)); v.Out = Math.Max(1, (int)(Math.Min(fadeOut * Rate, all * .7))); v.Dying = 1; v.Vol = Db(db - 7 * far); if (q.Ways == 2) width = 0; Place(ref v, pan, width, far); who[i] = v; if (Heard != null) Heard(piece, group, wait, db - 7 * far, pan, far); return i;
        }
        void Place(ref Voice v, float pan, float width, float far)
        {
            float p = (Math.Max(-1, Math.Min(1, pan)) + 1) * .7853982f, d = (float)Math.Sqrt(1 - width) * 1.41421356f; if (pack.All[v.Piece].Ways == 2) { v.Left = Math.Min(1, 1 - pan * .8f); v.Right = Math.Min(1, 1 + pan * .8f); } else { v.Left = d * (float)Math.Cos(p); v.Right = d * (float)Math.Sin(p); }
            v.Wide = (float)Math.Sqrt(width); v.Send = .10f + .60f * far + .12f * width; v.Air = far < .05f ? 1 : 1 - .72f * (float)Math.Sqrt(far);
        }
        /// <summary>For tests: who begins (piece, group, seconds from now, loudness, place, distance). Empty in the game.</summary>
        public Action<int, int, float, float, float, float> Heard; public string Name(int piece) { return pack != null ? pack.All[piece].Name : ""; }
        /// <summary>Everybody of a group falls silent within some seconds.</summary>
        void Drop(int group, float seconds) { for (int i = 0; i < Voices; i++) if (who[i].On && who[i].Group == group) Send(i, seconds); }
        void Send(int i, float seconds) { if (who[i].Wait > 0) { who[i].On = false; return; } int n = Math.Max(Block, (int)(seconds * Rate)); if (who[i].Stop - who[i].Age > n) { who[i].Stop = who[i].Age + n; who[i].Out = n; who[i].Dying = Math.Max(.0001f, Shape(ref who[i], who[i].Age - Block)); } }
        /// <summary>The fades of a voice at this moment.</summary>
        static float Shape(ref Voice v, long age) { if (age < 0) age = 0; float a = age >= v.In ? 1 : (float)age / v.In, left = v.Stop - age, b = left >= v.Out ? 1 : left <= 0 ? 0 : left / v.Out; return (a >= 1 ? 1 : (float)Math.Sin(a * 1.5707963f)) * (b >= 1 ? 1 : (float)Math.Sin(b * 1.5707963f)) * v.Dying; }

        unsafe void Speak(ref Voice v, short* pcm)
        {
            int from = 0; if (v.Wait > 0) { if (v.Wait >= Block) { v.Wait -= Block; return; } from = v.Wait; v.Wait = 0; } CrowdPack.Piece q = pack.All[v.Piece]; int n = Block - from; float g1 = Shape(ref v, v.Age + n) * v.Vol * gain[v.Group], g = v.Last, gs = (g1 - g) / n; v.Last = g1; double pos = v.Pos, step = v.Step; int len = q.Len, a = q.LoopA, b = q.LoopB, span = b - a, mix = span > 0 && !Ring(v.Group) ? q.Rate / 70 : 0; bool loop = v.Loop && span > 0;
            bool turned = v.Turned; float gl = v.Left, gr = v.Right, gw = v.Wide, gx = v.Send, c = v.Air, l1 = v.L1, l2 = v.L2, r1 = v.R1, r2 = v.R2; if (v.Slide != 0) { float s = v.Slide * n / Rate, l = gl - s, r = gr + s; if (l > .12f && l < 1.4f && r > .12f && r < 1.4f) { v.Left = gl = l; v.Right = gr = r; } }
            short* w = pcm + q.At; fixed (float* dl = dryL, dr = dryR, sl = sendL, sr = sendR, wd = wide)
            {
                if (q.Ways == 1) for (int i = from; i < Block; i++)
                    {
                        int k = (int)pos; float f = (float)(pos - k), p0, p1, p2, p3; if (k > 0 && k + 2 < len) { p0 = w[k - 1]; p1 = w[k]; p2 = w[k + 1]; p3 = w[k + 2]; } else { p0 = w[Round(k - 1, len)]; p1 = w[Round(k, len)]; p2 = w[Round(k + 1, len)]; p3 = w[Round(k + 2, len)]; }
                        float x = (((.5f * (p3 - p0) + 1.5f * (p1 - p2)) * f + p0 - 2.5f * p1 + 2 * p2 - .5f * p3) * f + .5f * (p2 - p0)) * f + p1; if (loop && mix > 0 && pos > b - mix) { float u = (float)((pos - b + mix) / mix); x += (w[Math.Max(0, k - span)] - x) * u; }
                        if (c < 1) { l1 += (x - l1) * c; l2 += (l1 - l2) * c; x = l2; } g += gs; x *= g; dl[i] += x * gl; dr[i] += x * gr; wd[i] += x * gw; x *= gx; sl[i] += x * gl; sr[i] += x * gr; pos += step; if (loop && pos >= b) pos -= span;
                    }
                else for (int i = from; i < Block; i++)
                    {
                        int k = (int)pos; float f = (float)(pos - k), x, y; if (k > 0 && k + 2 < len) { short* z = w + 2 * k; x = Bend(z[-2], z[0], z[2], z[4], f); y = Bend(z[-1], z[1], z[3], z[5], f); } else { int e = 2 * Round(k, len), h = 2 * Round(k + 1, len); x = w[e] + (w[h] - w[e]) * f; y = w[e + 1] + (w[h + 1] - w[e + 1]) * f; }
                        if (loop && mix > 0 && pos > b - mix) { float u = (float)((pos - b + mix) / mix); int e = 2 * Math.Max(0, k - span); x += (w[e] - x) * u; y += (w[e + 1] - y) * u; } if (c < 1) { l1 += (x - l1) * c; l2 += (l1 - l2) * c; x = l2; r1 += (y - r1) * c; r2 += (r1 - r2) * c; y = r2; }
                        if (turned) { float u = x; x = y; y = u; } g += gs; x *= g * gl; y *= g * gr; dl[i] += x; dr[i] += y; sl[i] += x * gx; sr[i] += y * gx; pos += step; if (loop && pos >= b) pos -= span;
                    }
            }
            v.Pos = pos; v.L1 = l1; v.L2 = l2; v.R1 = r1; v.R2 = r2; v.Age += n; if (v.Age >= v.Stop || !loop && pos >= len - 3) v.On = false;
        }
        /// <summary>A bed is a ring that was closed in the workshop; other loops are blended here.</summary>
        static bool Ring(int group) { return group <= Hot; }
        static int Round(int k, int len) { return k < 0 ? k + len : k >= len ? k - len : k; }
        static float Bend(float a, float b, float c, float d, float f) { return (((.5f * (d - a) + 1.5f * (b - c)) * f + a - 2.5f * b + 2 * c - .5f * d) * f + .5f * (c - a)) * f + b; }

        // ------------------------------------------------------------------ five milliseconds of the stands

        unsafe void Make()
        {
            for (int i = 0; i < Block; i++) dryL[i] = dryR[i] = sendL[i] = sendR[i] = wide[i] = 0; Direct(); for (int i = 0; i < Groups; i++) gain[i] += (gainTo[i] - gain[i]) * glide[i];
            fixed (short* p = pack.Pcm) for (int i = 0; i < Voices; i++) if (who[i].On && who[i].Group != Sell) Speak(ref who[i], p); Around(); Bowl(); Meter(); Ears(); Weigh();
#if TEST
            for (int i = 0; i < Block; i++) { testL[i] = dryL[i]; testR[i] = dryR[i]; }
#endif
            fixed (short* p = pack.Pcm) for (int i = 0; i < Voices; i++) if (who[i].On && who[i].Group == Sell) Speak(ref who[i], p);       // the hawkers come last: their echo is in their recordings, and they must not hear themselves
        }
#if TEST
        /// <summary>For tests: the hawkers alone, as loud as they are heard; as many samples as the last call of Add.</summary>
        public float[] TestSell; readonly float[] testL = new float[Block], testR = new float[Block]; public double TestGain { get { return 20 * Math.Log10(ampNext + 1e-9); } } public double TestMusic { get { return Lufs(music); } } public double TestCrowd { get { return Lufs(crowd); } } public double TestUsual { get { return usual; } } public double TestNow { get { return 10 * Math.Log10(crowdNow + 1e-9); } }
#endif
        /// <summary>How loud it is out there, for those who wait for a quiet moment.</summary>
        void Meter() { float s = 0; for (int i = 0; i < Voices; i++) if (who[i].On && who[i].Wait == 0 && (who[i].Group == Crowd || who[i].Group == Flight || who[i].Group == Hands)) s += who[i].Last * who[i].Last; loudNow += (s - loudNow) * (s > loudNow ? .2f : .01f); }
        float loudNow;

        // How loud the people are where a voice has its words (900 to 3300 Hz, both sides together), in dB below full scale: now (over a second or so) and usually (their middle level, followed slowly). The hawkers go by that.
        readonly double[] ear = new double[8]; static readonly double[] EarLow = Edge(900, true), EarHigh = Edge(3300, false); double crowdSoon, crowdNow, usual = -36; int earFor;
        static double[] Edge(double hz, bool above) { double w = 2 * Math.PI * hz / Rate, c = Math.Cos(w), a = Math.Sin(w) / 1.41421356, b = above ? (1 + c) / 2 : (1 - c) / 2; return new double[] { b / (1 + a), (above ? -2 : 2) * b / (1 + a), -2 * c / (1 + a), (1 - a) / (1 + a) }; }
        void Ears()
        {
            double sum = 0, b0 = EarLow[0], b1 = EarLow[1], a1 = EarLow[2], a2 = EarLow[3], d0 = EarHigh[0], d1 = EarHigh[1], c1 = EarHigh[2], c2 = EarHigh[3]; for (int c = 0; c < 2; c++)
            {
                float[] x = c == 0 ? dryL : dryR; double p = ear[c * 4], q = ear[c * 4 + 1], r = ear[c * 4 + 2], s = ear[c * 4 + 3]; for (int i = 0; i < Block; i++) { double v = x[i] * (1 / 32768.0) + 1e-12, y = b0 * v + p; p = b1 * v - a1 * y + q; q = b0 * v - a2 * y; double z = d0 * y + r; r = d1 * y - c1 * z + s; s = d0 * y - c2 * z; sum += z * z; } ear[c * 4] = p; ear[c * 4 + 1] = q; ear[c * 4 + 2] = r; ear[c * 4 + 3] = s;
            }
            sum /= 2 * Block; crowdSoon += (sum - crowdSoon) * .1; crowdNow += (sum - crowdNow) * (earFor < 200 ? .02 : .005); double now = 10 * Math.Log10(crowdSoon + 1e-9), step = earFor < 600 ? .05 : .0015; if (earFor < 600) earFor++; usual = earFor < 40 ? now : now > usual ? usual + step : usual - step;
        }
        // A recording with one microphone, but a crowd that sits all round: two different ways through short echoes make two ears of it.
        static readonly int[] WayL = { 211, 373, 617, 977 }, WayR = { 257, 331, 709, 877 }; readonly float[] aroundL = new float[4 * 1024], aroundR = new float[4 * 1024]; int aroundAt;
        unsafe void Around()
        {
            fixed (float* wd = wide, l = dryL, r = dryR, sl = sendL, sr = sendR, a = aroundL, b = aroundR) for (int i = 0; i < Block; i++)
                {
                    float x = wd[i], y = x; int p = aroundAt; for (int k = 0; k < 4; k++) { float* q = a + k * 1024; float o = q[(p - WayL[k]) & 1023], z = x - .52f * o + 1e-9f; q[p] = z; x = o + .52f * z; q = b + k * 1024; o = q[(p - WayR[k]) & 1023]; z = y - .52f * o + 1e-9f; q[p] = z; y = o + .52f * z; } aroundAt = (p + 1) & 1023; l[i] += x; r[i] += y; sl[i] += x * .2f; sr[i] += y * .2f;
                }
        }

        // ------------------------------------------------------------------ the bowl

        // First the other stands answer one by one, then all of them together: eight ways round the park that feed each other.
        const int RingLong = 32768, Ways = 8, WayLong = 8192; readonly float[] ring = new float[RingLong * 2], lines = new float[Ways * WayLong], damp = new float[Ways], turn = new float[Ways]; int ringAt; float swing; readonly float[] sway = new float[Ways]; static readonly int[] Way = { 2503, 2903, 3307, 3793, 4289, 4793, 5399, 6007 };
        static readonly int[] TapL = { 1610, 2470, 3530, 4910, 6890, 9130, 12010, 15370 }, TapR = { 1870, 2750, 3910, 5470, 6310, 9970, 11150, 16490 }; static readonly float[] TapG = { .34f, -.30f, .27f, .24f, -.20f, .17f, -.13f, .10f };
        float air1, air2, deep1, deep2, wet = .3f, wetTo = .3f; int roomNow = -1;
        void Tune() { roomNow = room; float ringing = Rings[roomNow]; for (int i = 0; i < Ways; i++) turn[i] = (float)Math.Pow(10, -3.0 * Way[i] / Rate / ringing); wetTo = ringing > 3 ? 1.05f : .26f + .22f * (ringing - 1.2f);       // the open parks are rather dry: a tail over everything makes a carpet of the voices
            }
        unsafe void Bowl()
        {
            if (roomNow != room) Tune(); wet += (wetTo - wet) * .02f; float soft = Rings[roomNow] > 3 ? .42f : .34f, w = wet; fixed (float* l = dryL, r = dryR, sl = sendL, sr = sendR, q = ring, z = lines, g = turn, dm = damp)
            {
                float* y = stackalloc float[Ways], off = stackalloc float[Ways], move = stackalloc float[Ways]; swing += .009f; if (swing > 6.2831853f) swing -= 6.2831853f; for (int i = 0; i < Ways; i++) { float to = 26 + 24 * (float)Math.Sin(swing + i * 2.4f); off[i] = sway[i]; move[i] = (to - sway[i]) / Block; sway[i] = to; }       // the ways lengthen and shorten a little all the time, else some tones would ring longer than the others
                for (int n = 0; n < Block; n++)
                {
                    float a = sl[n], b = sr[n]; air1 += (a - air1) * .42f; air2 += (b - air2) * .42f; deep1 += (air1 - deep1) * .032f; deep2 += (air2 - deep2) * .032f; float ha = air1 - deep1, hb = air2 - deep2; int p = ringAt; q[p * 2] = ha + 1e-9f; q[p * 2 + 1] = hb + 1e-9f; float ea = 0, eb = 0; for (int i = 0; i < 8; i++) { ea += TapG[i] * q[((p - TapL[i]) & (RingLong - 1)) * 2 + (i & 1)]; eb += TapG[i] * q[((p - TapR[i]) & (RingLong - 1)) * 2 + (~i & 1)]; }       // the walls answer the voices, not their lowest tones: below 250 Hz so few echoes would hum
                    int at = p & (WayLong - 1); float sum = 0; for (int i = 0; i < Ways; i++) { float o = off[i] += move[i]; int whole = (int)o; float part = o - whole, x = z[i * WayLong + ((at - Way[i] - whole) & (WayLong - 1))]; x += (z[i * WayLong + ((at - Way[i] - whole - 1) & (WayLong - 1))] - x) * part; dm[i] += (x - dm[i]) * soft; y[i] = dm[i] * g[i]; sum += y[i]; } sum *= -2f / Ways; for (int i = 0; i < Ways; i++) z[i * WayLong + at] = y[i] + sum + ((i & 1) == 0 ? ha : hb) * .35f + 1e-9f;
                    float la = y[0] - y[2] + y[4] - y[6] + .4f * (y[1] - y[5]), lb = y[1] - y[3] + y[5] - y[7] + .4f * (y[2] - y[6]); ringAt = (p + 1) & (RingLong - 1); l[n] += (ea * 1.1f + la) * w * 1.6f; r[n] += (eb * 1.1f + lb) * w * 1.6f;
                }
            }
        }

        // ------------------------------------------------------------------ under the music

        /// <summary>Loudness as people hear it (ITU-R BS.1770): the filter of one channel, and the sum of the squares behind it.</summary>
        sealed class Weight
        {
            double a, b, c, d; public void Clear() { a = b = c = d = 0; }
            public double Run(float x) { double v = x + 1e-12, y = 1.53512485958697 * v + a; a = -2.69169618940638 * v + 1.69065929318241 * y + b; b = 1.19839281085285 * v - .73248077421585 * y; double z = y + c; c = -2 * y + 1.99004745483398 * z + d; d = y - .99007225036621 * z; return z * z; }
        }
        sealed class Two { public readonly Weight L = new Weight(), R = new Weight(); public void Clear() { L.Clear(); R.Clear(); } }
        static double Lufs(double power) { return -.691 + 10 * Math.Log10(power + 1e-12); }

        // The music leads, the people sit behind it. music: how loud band and cartridge have been over the last seconds; crowd: how loud the people would be at 100 %, now.
        readonly Two musicEar = new Two(), crowdEar = new Two(); double music = .005, crowd;
        void Music(float[] lr, int n)
        {
            Apu a = chip; double s = 0; for (int i = 0; i < n; i++) { float x = a != null && i < played ? a.Rest[(playedFrom + i) & 16383] * (1 / 32768f) : 0; s += musicEar.L.Run(lr[2 * i] + x) + musicEar.R.Run(lr[2 * i + 1] + x); }
            s /= n; if (s > 1e-4 && speaking < .05f && Speaker < .05f) music += (s - music) * Math.Min(1, n / (3.0 * Rate));       // not in the rests of the music, and the announcer is not part of it
        }
        void Weigh()
        {
            double s = 0, k = AtFull * Scale(people) / 32768.0; for (int i = 0; i < Block; i++) s += crowdEar.L.Run(dryL[i]) + crowdEar.R.Run(dryR[i]); s *= k * k / Block; crowd += (s - crowd) * (s > crowd ? .08 : .012);
        }
        const float AtFull = .7f * Loud;
        /// <summary>
        /// How much of the stands is let through for this setting. At 70 % the usual talk lies 9 dB under the music, a cheer 3 to 5, and the greatest moment about level with it: a crowd that is 4 dB louder is heard 3 dB louder, and at the
        /// top hardly louder at all. At 100 % nothing is held back; below 70 % everything gets softer together. While the announcer speaks the people step back as the band does.
        /// </summary>
        float Under(float v)
        {
            double c = Lufs(crowd), to = .72 * (c + 26.5) - 8.1; to = -1.5 * Math.Log(Math.Exp(-to / 1.5) + Math.Exp(-2 / 1.5)); double less = Math.Min(0, Lufs(music) - 1 + to - c); less = v > .7f ? less * (1 - v) / .3 : less + 40 * Math.Log10(Math.Max(.01f, v) / .7); return .7f * Db(less - 5 * speaking);
        }

        // ------------------------------------------------------------------ the sound thread

        float gate, level = -1, cutL, cutR, amp, ampNext; int beatsWas, since = 1 << 20, have; bool empty = true;       // gate: 0 silence .. 1 the game is on; since: samples of sound since the game was heard last
        /// <summary>How open the gate is; for tests.</summary>
        public float Gate { get { return gate; } } public double Pulse { get { return beatSure ? beatLong / Rate : 0; } } public float InTime { get { return feel[Air.Beat]; } } public int Busy { get { int n = 0; for (int i = 0; i < Voices; i++) if (who[i].On) n++; return n; } }

        /// <summary>Something went wrong while the sound was made: the stands stay silent from then on, the game goes on.</summary>
        public volatile Exception Trouble;
        public void Add(float[] lr, int frames)
        {
            if (!ready) return; Listen(chip, frames); int b = beats; if (b != beatsWas) { beatsWas = b; since = 0; } else if (since < 1 << 20) since += frames; float vol = Volume; bool on = state == 1 && since < Rate * 3 / 20 && vol > 0; if (level < 0) level = vol; if (cast == null || pack.Done < 3) { clock += frames; listened = said; return; }
            if (!on && gate <= .0005f) { if (!empty) Empty(); gate = 0; level = vol; listened = said; clock += frames; return; }       // nobody hears us: no work, and what happens now is not told later
            // Comes in within a second, goes out in a third of one. Louder and softer without a step.
            empty = false; Music(lr, frames); float up = on ? 1.8f / Rate : 0, down = on ? 0 : -3.4f / Rate, strong = Loud * Scale(people) * (1f / 32768); for (int i = 0; i < frames; )
            {
                if (have == 0) { try { Make(); } catch (Exception e) { Trouble = e; ready = false; return; } have = Block; level += (vol - level) * .09f; amp = ampNext; ampNext = Under(level); } int n = Math.Min(have, frames - i), o = Block - have; for (int k = 0; k < n; k++)
                {
                    gate += up + down; if (gate > 1) gate = 1; else if (gate < 0) gate = 0; float g = gate * gate * (3 - 2 * gate) * strong * (amp + (ampNext - amp) * (o + k) / Block), x = dryL[o + k], y = dryR[o + k];
#if TEST
                    if (TestSell != null) { TestSell[2 * (i + k)] = (x - testL[o + k]) * g; TestSell[2 * (i + k) + 1] = (y - testR[o + k]) * g; }
#endif
                    cutL += (x - cutL) * .010f; cutR += (y - cutR) * .010f; x = (x - cutL) * g; y = (y - cutR) * g; lr[2 * (i + k)] += Soft(x); lr[2 * (i + k) + 1] += Soft(y);       // no rumble below the voices
                }
                i += n; have -= n; clock += n;
            }
        }
        /// <summary>Silence, and nothing left over from what was before.</summary>
        void Empty()
        {
            empty = true; for (int i = 0; i < Voices; i++) who[i].On = false; Array.Clear(ring, 0, ring.Length); Array.Clear(lines, 0, lines.Length); Array.Clear(damp, 0, damp.Length); Array.Clear(aroundL, 0, aroundL.Length); Array.Clear(aroundR, 0, aroundR.Length); Array.Clear(ear, 0, ear.Length); crowdEar.Clear(); amp = ampNext = 0; crowd = 0; crowdSoon = crowdNow = 0; earFor = 0; have = 0; cutL = cutR = air1 = air2 = deep1 = deep2 = loudNow = 0; Again();
        }
        /// <summary>A full house is a little louder than an empty one, a roof keeps the sound in.</summary>
        float Scale(float people) { return (float)Math.Pow(people / 26, .33) * (Rings[room] > 3 ? 1.3f : 1); }
        /// <summary>Rare high peaks are rounded off.</summary>
        static float Soft(float x) { float a = x < 0 ? -x : x; if (a < .42f) return x; float y = .42f + (a - .42f) / (1 + (a - .42f) * 2.4f); return x < 0 ? -y : y; }
    }
}

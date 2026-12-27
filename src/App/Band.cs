using System;

namespace RbiSeason.App
{
    /// <summary>
    /// The modern soundtrack: plays every note that the running cartridge plays, at the same moment, with a band. Style 1 is the ballpark's organist with electric
    /// bass, drums and clapping hands, style 2 a television band with brass, synthesizer, strings and hard drums. What the band adds follows the sheet
    /// (App/Score.cs): the drums the beat, chords and second voices only tones that really sound in the tune at that place.
    /// </summary>
    sealed class Band : ISoundPart
    {
        const float Frame = 48000 / 60.0988f; const int Chunk = 32;
        public SongTap Tap; public int Style; public long At; public int Runs;     // set by the mixer before every Add: sample of the chip that sounds first in this block, and how many follow
        public int TestMute;                                                       // checks: bits of the groups to leave out (1 melody, 2 bass, 4 drums, 8 chords, 16 room, 32 glue, 64 all second voices, 128 the first)
        public static readonly float[] Level = { 0, .556f, .431f }; public Action<int, int, int, long> TestHeard;

        readonly Drums[] kits = new Drums[3]; readonly Organ organ = new Organ(); readonly Rotor rotor = new Rotor(); readonly StringBass strings = new StringBass(); readonly PowerBass power = new PowerBass(); readonly Brass brass = new Brass(); readonly Strings pads = new Strings(); readonly Synth synth = new Synth();
        readonly Hall park = new Hall(1.32, 1.9, .032, 4200, .5f), studio = new Hall(1, 1.35, .014, 6500, .35f); readonly Glue glue = new Glue(); Luck luck = new Luck(4711);
        readonly float[] mono = new float[Chunk], low = new float[Chunk], bl = new float[Chunk], br = new float[Chunk], cl = new float[Chunk], cr = new float[Chunk], sl = new float[Chunk], sr = new float[Chunk], dl = new float[Chunk], dr = new float[Chunk]; Svf airL = new Svf(), airR = new Svf(), bodyL = new Svf(), bodyR = new Svf(), rumL = new Svf(), rumR = new Svf(), lowCut = new Svf(), chestL = new Svf(), chestR = new Svf();
        SongTap heard; float duck, aside, gain, trim = 1, now; int calm = 1 << 30, playing;

        // ---- things to do a little later: ends of notes, strokes that are not quite on the beat
        const int KeyUp = 0, BrassUp = 1, SynthUp = 2, BassUp = 3, Stroke = 4, KeyDown = 5, BrassDown = 6, SynthDown = 7, BassDown = 8, Slow = 9, HornDown = 10, PluckDown = 11;
        struct Later { public int In, What, A, B; public float V, Len; } readonly Later[] later = new Later[96]; int waiting;
        void After(float samples, int what, int a, int b, float v, float len) { if (waiting == later.Length) return; Later q = new Later(); q.In = Math.Max(0, (int)samples); q.What = what; q.A = a; q.B = b; q.V = v; q.Len = len; later[waiting++] = q; }

        public Band() { airL.Set(7200, .6f); airR.Set(7200, .6f); bodyL.Set(1250, .8f); bodyR.Set(1250, .8f); chestL.Set(330, .8f); chestR.Set(330, .8f); rumL.Set(32, .7f); rumR.Set(32, .7f); lowCut.Set(120, .7f); }
        /// <summary>Works the drums out (takes a moment; not on the sound thread).</summary>
        public void Prepare(int style) { if (style > 0 && kits[style] == null) kits[style] = new Drums(style - 1); }

        // ================================================================ the sound thread
        public void Add(float[] lr, int frames)
        {
            int style = Style; if (style > 0 && kits[style] == null) style = 0; if (Tap != heard) { heard = Tap; Hush(.03f); Release(); s = null; }      // another console
            if (style > 0 && style != last && calm < 240000 && now > .002f) { style = 0; gain = 0; }      // from one band to the other: the first one leaves with its room, a moment later the second begins
            if (style != playing) { Hush(.03f); Release(); lastMask = -1; if (style > 0) { playing = style; gain = Level[style]; } else playing = 0; }
            int done = 0; SongTap.Ev e; if (Tap != null) while (Tap.Take(At + Runs, out e)) { int until = (int)Math.Max(done, Math.Min(frames, e.T - At)); Play(lr, done, until - done); done = until; Hear(ref e); } Play(lr, done, frames - done);
        }
        void Play(float[] lr, int from, int n)
        {
            while (n > 0)
            {
                int m = Math.Min(n, Chunk); for (int i = 0; i < waiting; i++) if (later[i].In > 0 && later[i].In < m) m = later[i].In;
                for (int i = 0; i < waiting; ) if (later[i].In == 0) { Later q = later[i]; later[i] = later[--waiting]; Now(ref q); } else i++;
                for (int i = 0; i < waiting; i++) if (later[i].In > 0 && later[i].In < m) m = later[i].In;
                Render(lr, from, m); for (int i = 0; i < waiting; i++) later[i].In -= m; from += m; n -= m;
            }
        }
        void Now(ref Later q)
        {
            switch (q.What)
            {
                case KeyUp: organ.Release(q.A); break; case BrassUp: brass.Off(q.A); break; case SynthUp: synth.Off(q.A); break; case BassUp: if (q.A == bassNo) { strings.Off(.045f); power.Off(); } break; case Slow: rotor.Fast = false; break;
                case Stroke: { int k = q.A; if (k == Drums.Kick) duck = Math.Max(duck, q.V * .4f); if (TestHeard != null) TestHeard(10 + k, (int)(q.V * 100), 0, At); if ((TestMute & 4) == 0) kits[playing].Play(k, q.V * Loud(k)); break; }
                case KeyDown: { if (TestHeard != null) TestHeard(30 + (q.A > 2 ? 0 : q.A), q.B, (int)(q.Len / 48), At); int id = organ.Press(q.A, q.B, q.V); After(q.Len, KeyUp, id, 0, 0, 0); break; }
                case BrassDown: case HornDown: { if (TestHeard != null) TestHeard(q.What == HornDown ? 34 : 33, q.B, (int)(q.Len / 48), At); int id = brass.On(q.B, q.V, q.What == HornDown); After(q.Len, BrassUp, id, 0, 0, 0); break; }
                case SynthDown: case PluckDown: { if (TestHeard != null) TestHeard(q.What == PluckDown ? 36 : 35, q.B, (int)(q.Len / 48), At); int id = synth.On(q.B, q.V, q.What == PluckDown, q.A * .01f); After(q.Len, SynthUp, id, 0, 0, 0); break; }
                case BassDown: if (TestHeard != null) TestHeard(37, q.B, (int)(q.Len / 48), At); bassNo++; if (playing == 1) strings.On(q.B, q.V, false); else { power.On(q.B, q.V); strings.On(q.B, q.V * .7f, true); } After(q.Len, BassUp, bassNo, 0, 0, 0); break;
            }
        }
        int bassNo;
        /// <summary>How loud the strokes stand in the band.</summary>
        float Loud(int k)
        {
            // far back: they only keep time
            if (playing == 1) switch (k) { case Drums.Kick: return .12f; case Drums.Snare: return .09f; case Drums.Soft: return .08f; case Drums.Hat: return .04f; default: return .08f; }
            switch (k) { case Drums.Kick: return .16f; case Drums.Snare: return .11f; case Drums.Soft: return .08f; case Drums.Hat: return .04f; case Drums.Shake: return .05f; default: return .09f; }
        }

        void Render(float[] lr, int from, int n)
        {
            if (playing == 0 && calm > 0 && calm >= 240000) return; bool busy = organ.Busy || strings.Busy || power.Busy || brass.Busy || pads.Busy || synth.Busy; for (int i = 1; i < 3; i++) if (kits[i] != null && kits[i].Busy) busy = true; if (busy) calm = 0; else { if (calm >= 240000) return; calm += n; }
            for (int s = 0; s < n; s++) mono[s] = low[s] = bl[s] = br[s] = cl[s] = cr[s] = sl[s] = sr[s] = dl[s] = dr[s] = 0; int style = playing > 0 ? playing : last; last = style;
            // the kick drum pushes the bass aside for a moment: two low sounds at once would be mud
            if (strings.Busy) strings.Run(low, n); if (power.Busy) { if (style == 2) for (int s = 0; s < n; s++) low[s] *= .5f; power.Run(low, n); } for (int s = 0; s < n; s++) { duck *= .99978f; aside += (duck - aside) * .012f; low[s] *= 1 - .5f * aside; }
            if (style == 1)
            {
                if (organ.Busy || calm < 3000) { organ.Run(mono, n); for (int s = 0; s < n; s++) { float x = mono[s] * .34f; mono[s] = Dsp.Soft(x + .06f * x * x); } rotor.Run(mono, bl, br, n); }
                for (int s = 0; s < n; s++) { float x = lowCut.High(0); sl[s] += bl[s] * .3f; sr[s] += br[s] * .3f; bl[s] = bl[s] * .62f + x; br[s] *= .62f; }
            }
            if (brass.Busy || style == 2 && calm < 6000) { brass.Run(cl, cr, n); for (int s = 0; s < n; s++) { float a = chestL.Bell(bodyL.Bell(cl[s], .5f), -.3f), b = chestR.Bell(bodyR.Bell(cr[s], .5f), -.3f); a = Dsp.Soft(a * .8f) * .42f; b = Dsp.Soft(b * .8f) * .42f; bl[s] += a; br[s] += b; sl[s] += a * .34f; sr[s] += b * .34f; cl[s] = cr[s] = 0; } }
            if (pads.Busy) { pads.Run(cl, cr, n); for (int s = 0; s < n; s++) { bl[s] += cl[s]; br[s] += cr[s]; sl[s] += cl[s] * .35f; sr[s] += cr[s] * .35f; cl[s] = cr[s] = 0; } }
            if (style == 2) { synth.Run(cl, cr, n); for (int s = 0; s < n; s++) { bl[s] += cl[s]; br[s] += cr[s]; sl[s] += cl[s] * .2f; sr[s] += cr[s] * .2f; } }
            for (int i = 1; i < 3; i++) if (kits[i] != null && kits[i].Busy) kits[i].Run(dl, dr, sl, sr, n, i == 1 ? .2f : .16f);
            for (int s = 0; s < n; s++) { bl[s] += dl[s] + low[s] * BassLevel(style); br[s] += dr[s] + low[s] * BassLevel(style); }
            if ((TestMute & 16) == 0) (style == 1 ? park : studio).Run(sl, sr, bl, br, n, style == 1 ? .5f : .42f);
            for (int s = 0; s < n; s++) { bl[s] = rumL.High(bl[s] + Dsp.Tiny); br[s] = rumR.High(br[s] + Dsp.Tiny); } if ((TestMute & 32) == 0) glue.Run(bl, br, n);
            for (int s = 0; s < n; s++) { now += (gain * trim - now) * .0015f; lr[(from + s) * 2] += Dsp.Soft(bl[s] * .8f) * now; lr[(from + s) * 2 + 1] += Dsp.Soft(br[s] * .8f) * now; }
        }
        int last = 1; static float BassLevel(int style) { return style == 1 ? .28f : .24f; }
        /// <summary>Everything that sounds dies away in this time; the room rings on by itself.</summary>
        void Hush(float seconds) { waiting = 0; for (int i = 1; i < 3; i++) if (kits[i] != null) kits[i].Damp(seconds); strings.Off(seconds); }
        void Release() { organ.Release(); brass.Off(); synth.Off(); power.Off(); pads.Hold(tones, 0, 0); rotor.Fast = false; }

        // ================================================================ the musicians
        Score s; int pos, turns, bassDown, phrase, final; bool bassLine, ownDrums, short_; readonly int[] tones = new int[8]; int lastMask = -1, trill; readonly bool[] was = new bool[4];

        void Hear(ref SongTap.Ev e)
        {
            switch (e.Kind)
            {
                case SongTap.Sheet: { Score n = Tap.Scores[e.A]; bool same = n == s; if (!same || e.B == 0) turns = 0; Hush(.05f); Release(); s = n; pos = e.B; Study(); break; }
                case SongTap.Step: if (s == null) break; if (e.A < pos) turns++; pos = e.A; if (playing > 0 && e.T > At - 4800) Conduct(); break;       // what happened while nothing was to be heard is only counted
                case SongTap.Note: if (s != null && playing > 0 && e.T > At - 4800) Sing(e.A, e.B, e.C, e.D); break;
                case SongTap.End: if (e.A == 1) { Hush(.09f); Release(); } s = null; pads.Hold(tones, 0, 0); break;
                case SongTap.Hush: Hush(.04f); Release(); break;
            }
        }

        /// <summary>A look at the whole sheet before the first note.</summary>
        void Study()
        {
            // the chip plays its fanfares louder than the tunes that go round for minutes: the band follows, so that changing the soundtrack does not change the loudness
            trim = (float)Math.Pow(10, Math.Max(-3, Math.Min(4, 1.1 * (s.Loudness() - 16.1) + (s.Loop < 0 && s.Beats <= 12 ? .7 : 0))) / 20);
            lastMask = -1; int n = s.Count[2], mid = 0, c = 0; for (int i = 0; i < n; i++) if (s.Key[2][i] > 0) { mid += s.Key[2][i]; c++; } mid = c > 0 ? mid / c : 0; bassLine = c > 0 && mid <= 62; bassDown = 0; while (mid - bassDown > 47) bassDown += 12;      // the triangle plays its basses an octave or two higher than a bass guitar
            ownDrums = s.Count[3] > 0; short_ = s.Loop < 0 && s.Beats <= 12; int bar = s.Beat * 4; phrase = s.End;
            if (s.Loop >= 0) foreach (int bars in Halves) { int p = bars * bar; if (p * 2 > s.End || s.End % p != 0) continue; bool same = true; int m = s.Count[0], k = 0; while (k < m && s.At[0][k] < p) k++; for (int i = k; i < m && same; i++) if (s.At[0][i - k] + p != s.At[0][i] || s.Key[0][i - k] != s.Key[0][i]) same = false; if (same) { phrase = p; break; } }
            final = -1; if (s.Loop < 0) { int m = s.Count[0]; while (m > 0 && s.Key[0][m - 1] < 0) m--; if (m > 0) final = s.At[0][m - 1]; }
        }
        static readonly int[] Halves = { 2, 4, 8 };

        /// <summary>How much is going on, 0 to 3. A tune that goes round grows from turn to turn, takes a breath and comes back, so that it does not tire.</summary>
        int Lift(out int round) { if (s.Loop < 0) { round = 0; return 3; } round = (turns * (s.End - s.Loop) + pos) / Math.Max(1, phrase); int r = round; bool four = phrase <= s.Beat * 16; if (four) r = r < 8 ? r / 2 : 2 + (r / 2 - 2) % 4; if (r < 3) return r == 0 ? 1 : r + 1; int q = (r - 3) % 4; return q == 0 ? 0 : q; }

        void Hit(int drum, float v, float late) { After((late + .8f + .8f * luck.Next()) * 48, Stroke, drum, 0, v * (1 + .07f * luck.Next()), 0); }

        /// <summary>Called on every frame of the tune: drums, chords and strings.</summary>
        void Conduct()
        {
            int beat = pos / s.Beat, off = pos % s.Beat; if (beat >= s.Beats) return; if (off == 0) Chords(beat); if (off % s.Part != 0) return;
            int sub = off / s.Part, parts = s.Beat / s.Part, count = beat - s.Pickup / s.Beat, place = count & 3, bar = count >> 2, round, lift = Lift(out round); int bars = Math.Max(1, phrase / (s.Beat * 4)), inPhrase = bar >= 0 ? bar % bars : 0; bool three = parts == 3, half = !three && sub == 2, end = inPhrase == bars - 1, last = final >= 0 && pos >= final, run = s.Mask[beat] == 0 && Busy(0, beat) >= 3;
            if (playing == 1) Ballpark(beat, sub, place, bar, inPhrase, end, three, half, lift, round, last, run); else Broadcast(beat, sub, place, bar, inPhrase, end, three, half, lift, round, last, run);
        }
        int Busy(int v, int beat) { int n = 0, a = beat * s.Beat; for (int i = 0; i < s.Count[v] && s.At[v][i] < a + s.Beat; i++) if (s.At[v][i] >= a && s.Key[v][i] >= 0) n++; return n; }

        /// <summary>The cartridge's tunes have no drums, or hardly any, and an organist in a ballpark plays alone: nothing is added here. What a tune strikes itself is heard softly (Drum).</summary>
        void Ballpark(int beat, int sub, int place, int bar, int inPhrase, bool end, bool three, bool half, int lift, int round, bool last, bool run) { }

        /// <summary>The television band keeps time with a soft pulse only: a quiet foot on one and three and a shaker. No snare, no fills, no cymbals: the owner found a whole drum kit too much.</summary>
        void Broadcast(int beat, int sub, int place, int bar, int inPhrase, bool end, bool three, bool half, int lift, int round, bool last, bool run)
        {
            bool on = sub == 0, up = three ? sub == 2 : half; if (last && !ownDrums || run) return; if (lift == 0 || lift > 1 || inPhrase >= 4) Arp(beat, sub, three, lift == 3 ? 1 : .8f); if (ownDrums) return;
            if (on && (place & 1) == 0 && lift > 0) Hit(Drums.Kick, place == 0 ? 1 : .85f, 0); if (on || up) Hit(Drums.Shake, on ? .8f : .5f, 0);
        }

        /// <summary>The tones of the chord on this beat, each once, between lo and lo + 11.</summary>
        int Voicing(int mask, int lo) { int n = 0; for (int k = lo; k < lo + 12; k++) if ((mask >> k % 12 & 1) != 0 && n < 4) tones[n++] = k; if (n == 2 && tones[1] - tones[0] < 3) { int t = tones[0]; tones[0] = tones[1] - 12; tones[1] = t; } return n; }      // two tones side by side sound better as a seventh
        static int Bits(int m) { int n = 0; while (m != 0) { n += m & 1; m >>= 1; } return n; }

        /// <summary>The left hand of the organist, or strings and horns.</summary>
        void Chords(int beat)
        {
            if ((TestMute & 8) != 0) return; int m = s.Mask[beat], round, lift = Lift(out round), place = beat - s.Pickup / s.Beat & 3; bool three = s.Beat / s.Part == 3, last = final >= 0 && pos >= final;
            if (playing == 1)
            {
                if (Bits(m) < 2) return; int n = Voicing(m, 52); float beatLen = s.Beat * Frame, v = .38f;
                if (last || final >= 0 && pos + s.Beat > final && false) { if (pos - final < s.Beat) for (int i = 0; i < n; i++) After(60 * i, KeyDown, 2, tones[i], v, Math.Max(beatLen, (s.End - pos) * Frame * .9f)); return; }
                if (lift == 1 && round == 0 && pos < phrase / 2) return;
                float upbeat = (three ? s.Part * 2 : s.Beat / 2) * Frame, stab = Math.Min(s.Part * 1.5f, 11) * Frame; if (lift == 0) { for (int i = 0; i < n; i++) After(30 * i, KeyDown, 2, tones[i], v * .8f, beatLen * .97f); return; }
                bool second = (place & 1) == 1; for (int i = 0; i < n; i++) { if (second || lift == 3) After((second ? 0 : upbeat) + 40 * i + 60, KeyDown, 2, tones[i], v, stab); if (lift >= 2 && second) After(upbeat + 40 * i + 60, KeyDown, 2, tones[i], v * .8f, stab * .8f); }
                return;
            }
            if (Bits(m) >= 1) { int n = Voicing(m, 57); if (m != lastMask) pads.Hold(tones, n, lift == 0 ? .05f : .036f); lastMask = m; } else if (lastMask != 0) { lastMask = 0; pads.Hold(tones, 0, 0); }
            if (Bits(m) >= 2 && (place == 0 && (beat == 0 || s.Mask[beat - 1] != m || lift == 3) && lift > 0 || last && pos - final < s.Beat)) { int n = Voicing(m, 47); for (int i = 0; i < n; i++) After(150 * i * luck.Next() * luck.Next() + 100, HornDown, 0, tones[i], .3f, last ? (s.End - pos) * Frame * .8f : s.Beat * Frame * .55f); }
        }
        /// <summary>Short notes that run up and down through the chord.</summary>
        void Arp(int beat, int sub, bool three, float v)
        {
            int m = s.Mask[beat]; if (Bits(m) < 2 || (TestMute & 8) != 0) return; int n = Voicing(m, 64), step = beat * (three ? 3 : 4) + sub, k = step % (2 * n), i = k < n ? k : 2 * n - 1 - k; After(40 + 40 * luck.Next(), PluckDown, (step & 1) == 0 ? 45 : -45, tones[i] + (k == n || k == n - 1 ? 0 : 0), .055f * v * (sub == 0 ? 1.15f : .9f), s.Part * Frame * .8f);
        }

        /// <summary>A note of the cartridge: voice 0 melody, 1 second voice, 2 bass, 3 drums.</summary>
        void Sing(int v, int key, int len, int ctl)
        {
            if (key < 0) return; int beat = Math.Min(s.Beats - 1, pos / s.Beat), off = pos % s.Beat, place = beat - s.Pickup / s.Beat & 3, round, lift = Lift(out round); float strong = off == 0 ? (place == 0 ? 1 : place == 2 ? .95f : .92f) : off * 2 == s.Beat ? .86f : .82f; strong *= 1 + .04f * luck.Next(); float late = 40 + 40 * luck.Next();
            if (TestHeard != null) TestHeard(v, key, len, At);
            if (v == 3) { Drum(key, off, place); return; } if (v < 2 && (TestMute & (v == 0 ? 129 : 65)) != 0 || v == 2 && (TestMute & 2) != 0) return;
            if (v == 2 && bassLine)
            {
                int k = key - bassDown; while (k < 28) k += 12; float hold = len <= s.Part ? .82f : len <= s.Beat / 2 ? .8f : .74f; if (playing == 2) hold += .1f; After(late * .5f, BassDown, 0, k, .82f * strong, len * hold * Frame); return;
            }
            // how long the chip lets a note ring compared with its place in the bar tells how it is meant: short or held
            float ring = (ctl & 16) != 0 ? len : 4 * ((ctl & 15) + 1), gate = v == 2 ? len * .8f : ring >= len * .45f ? len * .92f : ring * .85f; if (len <= s.Part) gate = Math.Min(gate, len * .9f); gate = Math.Max(3.2f, gate); bool longOne = gate * Frame > 24000; if (len >= s.Beat) strong *= 1.04f;
            float vel = v == 0 ? 1 : .72f; int other = 0; if (v == 0 && s.Count[1] == 0 && (TestMute & 64) == 0) other = Below(key, beat, 3);
            if (playing == 1)
            {
                After(late, KeyDown, v > 0 ? 1 : s.Loop < 0 ? 0 : lift == 3 ? 3 : lift == 0 ? 4 : 0, key, .5f * strong * vel, gate * Frame); if (other > 0 && lift >= 2) After(late + 30, KeyDown, 1, other, .3f * strong, gate * Frame);
                if (v == 0) { if (longOne || lift == 3 && s.Loop >= 0 && longOne) { rotor.Fast = true; for (int i = 0; i < waiting; i++) if (later[i].What == Slow) later[i--] = later[--waiting]; After(gate * Frame + 9000, Slow, 0, 0, 0, 0); } } return;
            }
            float b = .5f * strong * vel; if (lift > 0 || v > 0) After(late, BrassDown, 0, key, b * (lift == 1 ? .9f : 1), gate * Frame); if (v == 0) After(late * .5f, SynthDown, 0, key, (lift == 0 ? .2f : .09f) * strong, gate * Frame); if (v == 0 && lift == 3 && s.Loop >= 0) After(late * .5f + 20, SynthDown, 0, key + 12, .045f * strong, gate * Frame);
            if (v == 0 && lift != 1 && key - 12 >= 40 && !(s.Count[2] > 0 && !bassLine)) After(late + 90, HornDown, 0, key - 12, .36f * strong, gate * Frame);
            if (other > 0 && lift >= 2) { After(late + 60, BrassDown, 0, other, .34f * strong, gate * Frame); int third = Below(other, beat, 3); if (third > 0) After(late + 110, HornDown, 0, third, .3f * strong, gate * Frame); }
        }
        /// <summary>The next tone of the chord at least so far below; 0: the note itself does not belong to the chord, then it is better left alone.</summary>
        int Below(int key, int beat, int least) { int m = s.Mask[beat]; if ((m >> key % 12 & 1) == 0) return 0; for (int k = key - least; k >= key - 9; k--) if ((m >> k % 12 & 1) != 0) return k; return 0; }

        /// <summary>A stroke of the tune's own drums.</summary>
        void Drum(int key, int off, int place)
        {
            int k = key & 15; float v = off == 0 ? 1 : .75f; if (key == s.Light) { Hit(Drums.Hat, v, .3f); return; } if (s.Back >= 0 && key >= s.Back) { Hit(Drums.Snare, .95f, .8f); return; }
            if (key < s.Light) { trill = off == 0 ? 0 : trill + 1; Hit(trill == 0 ? Drums.Snare : trill == 1 ? Drums.Tom1 : Drums.Tom2, .85f, .4f); } else { trill = off == 0 ? 0 : trill + 1; Hit(trill == 0 ? Drums.Tom2 : Drums.Tom3, .85f, .4f); }
        }
    }
}

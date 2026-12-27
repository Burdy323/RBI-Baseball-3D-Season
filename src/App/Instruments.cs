using System;

namespace RbiSeason.App
{
    /// <summary>
    /// An organ with tone wheels: 91 sine tones run all the time, a key only connects nine of them, each as loud as its drawbar is pulled. The contacts do not
    /// close all at once, which makes the little click of a real one. Manual 0 plays the melody, 1 the second voice, 2 the chords of the left hand;
    /// 3 and 4 are the melody with more and with fewer drawbars pulled.
    /// </summary>
    sealed class Organ
    {
        const int Wheels = 91, Low = 24; readonly float[] now = new float[Wheels], want = new float[Wheels], quick = new float[Wheels]; readonly uint[] at = new uint[Wheels], step = new uint[Wheels];
        struct Key { public int Note, Manual, Id; public float Vel; } readonly Key[] keys = new Key[16]; int ids; float knock, knockFall = Dsp.Fall(.07); uint knockAt, knockStep;
        static readonly int[] Above = { -12, 7, 0, 12, 19, 24, 28, 31, 36 }; static readonly int[][] Bars = { new int[] { 4, 3, 8, 8, 5, 7, 4, 3, 5 }, new int[] { 2, 2, 8, 5, 3, 2, 0, 0, 0 }, new int[] { 0, 0, 7, 5, 2, 1, 0, 0, 0 }, new int[] { 6, 4, 8, 7, 5, 6, 5, 5, 7 }, new int[] { 0, 0, 8, 6, 2, 4, 0, 0, 2 } }; public float Brightness = 1;
        public Organ() { Luck k = new Luck(9); for (int w = 0; w < Wheels; w++) { step[w] = Dsp.Turn(Dsp.Hz(Low + w)); at[w] = (uint)((k.Next() + 1) * 2147483000.0); quick[w] = 1 - Dsp.Fall(.0021 * (1 + .45 * k.Next())); } }
        public int Press(int manual, int note, float vel)
        {
            int free = 0; for (int i = 0; i < keys.Length; i++) { if (keys[i].Id == 0) { free = i; break; } if (keys[i].Id < keys[free].Id) free = i; } keys[free].Note = note; keys[free].Manual = manual; keys[free].Vel = vel; keys[free].Id = ++ids;
            if (manual == 0 || manual > 2) { knock = .34f * vel; knockStep = Dsp.Turn(Dsp.Hz(note + 19 > 105 ? note + 12 : note + 19)); } Pull(); return ids;
        }
        public void Release(int id) { for (int i = 0; i < keys.Length; i++) if (keys[i].Id == id) { keys[i].Id = 0; Pull(); return; } }
        public void Release() { for (int i = 0; i < keys.Length; i++) keys[i].Id = 0; Pull(); }
        void Pull()
        {
            Array.Clear(want, 0, Wheels); for (int i = 0; i < keys.Length; i++) if (keys[i].Id != 0) { int[] b = Bars[keys[i].Manual]; for (int d = 0; d < 9; d++) if (b[d] > 0) { int w = keys[i].Note + Above[d] - Low; while (w >= Wheels) w -= 12; if (w >= 0) want[w] += keys[i].Vel * (float)Math.Pow(10, (b[d] - 8) * .15) * (d > 3 ? Brightness : 1); } }
        }
        public bool Busy { get { if (knock > 1e-4f) return true; for (int i = 0; i < keys.Length; i++) if (keys[i].Id != 0) return true; for (int w = 0; w < Wheels; w++) if (now[w] > 1e-5f) return true; return false; } }
        public void Run(float[] o, int n)
        {
            for (int w = 0; w < Wheels; w++)
            {
                float t = want[w], g = now[w]; uint p = at[w], d = step[w]; if (t == 0 && g < 1e-6f) { now[w] = 0; at[w] = p + d * (uint)n; continue; } float q = t >= g ? quick[w] : quick[w] * .35f;
                for (int s = 0; s < n; s++) { g += (t - g) * q; o[s] += g * Dsp.Sin(p); p += d; } now[w] = g; at[w] = p;
            }
            if (knock > 1e-5f) for (int s = 0; s < n; s++) { o[s] += knock * Dsp.Sin(knockAt); knockAt += knockStep; knock *= knockFall; }
        }
    }

    /// <summary>An electric bass: every string is the sum of its own overtones, the high ones dying first, as strong as finger and pickup leave them at their places on the string.</summary>
    sealed class StringBass
    {
        const int Tones = 26; sealed class Wire { public readonly float[] X = new float[Tones], Y = new float[Tones], C = new float[Tones], S = new float[Tones]; public int N; public float Level, Lose = 1, Rise, RiseBy; public bool Live; } readonly Wire[] wire = { new Wire(), new Wire(), new Wire() }; int turn; Luck luck = new Luck(31); float thump, thumpFall = Dsp.Fall(.006); Svf wood = new Svf(), body = new Svf();
        public StringBass() { wood.Set(620, .9f); body.Set(3400, .6f); }
        public void On(int note, float vel, bool pick)
        {
            Off(.006f); turn = (turn + 1) % wire.Length; Wire w = wire[turn]; double f = Dsp.Hz(note); w.N = Math.Min(Tones, (int)(4800 / f)); double finger = pick ? .11 : .2, pickup = .145, sum = 0; for (int i = 0; i < w.N; i++)
            {
                int k = i + 1; double hz = f * k * Math.Sqrt(1 + 4e-5 * k * k), a = Math.Abs(Math.Sin(k * Math.PI * finger)) * (.25 + Math.Abs(Math.Sin(k * Math.PI * pickup))) / k * Math.Exp(-hz / (pick ? 3800 : 2600) / (.6 + .6 * vel)), fall = Math.Exp(-(1.3 + .5 * Math.Pow(k, 1.25)) / Dsp.Rate), t = 2 * Math.PI * hz / Dsp.Rate, p = (k & 1) == 0 ? Math.PI : 0;
                w.C[i] = (float)(Math.Cos(t) * fall); w.S[i] = (float)(Math.Sin(t) * fall); w.X[i] = (float)(a * Math.Cos(p)); w.Y[i] = (float)(a * Math.Sin(p)); sum += a;
            }
            w.Level = (float)(1.5 / sum) * vel; w.Lose = 1; w.Rise = 0; w.RiseBy = pick ? 1 / 70f : 1 / 170f; w.Live = true; thump = (pick ? .5f : .34f) * vel;
        }
        public void Off(float seconds) { foreach (Wire w in wire) if (w.Live) w.Lose = Dsp.Fall(seconds); }
        public bool Busy { get { foreach (Wire w in wire) if (w.Live) return true; return false; } }
        public void Run(float[] o, int n)
        {
            foreach (Wire w in wire)
            {
                if (!w.Live) continue; float lv = w.Level, lose = w.Lose, rise = w.Rise, by = w.RiseBy; float[] X = w.X, Y = w.Y, C = w.C, S = w.S; int m = w.N;
                for (int s = 0; s < n; s++) { float sum = 0; for (int i = 0; i < m; i++) { float x = X[i], y = Y[i]; sum += y; X[i] = x * C[i] - y * S[i]; Y[i] = x * S[i] + y * C[i]; } rise += by; if (rise > 1) rise = 1; o[s] += sum * lv * rise; lv *= lose; }
                w.Level = lv; w.Rise = rise; float left = Math.Abs(X[0]) + Math.Abs(Y[0]); if (lv * left < 2e-5f) w.Live = false;
            }
            for (int s = 0; s < n; s++) { float k = 0; if (thump > 1e-5f) { k = wood.Band(luck.Next() * thump); thump *= thumpFall; } o[s] = body.Low(o[s] + k + Dsp.Tiny); }
        }
    }

    /// <summary>The bass of the broadcast band: two saws and a sine below them behind a filter that opens with every note.</summary>
    sealed class PowerBass
    {
        Saw a, b; uint sub, subStep; float amp, want, bright, hz, glide; Svf f1 = new Svf(), f2 = new Svf(); float vel, next; public bool Busy { get { return want > 0 || amp > 1e-4f || next > 0; } }
        // Every note begins with all waves in step (the sound before it fades first, within 4 ms): waves that run on from note to note would now and then cancel the deepest tone.
        public void On(int key, float v) { hz = (float)Dsp.Hz(key); next = v; want = 0; }
        public void Off() { want = 0; next = 0; }
        public void Run(float[] o, int n)
        {
            for (int k = 0; k < n; k += 16)
            {
                int e = Math.Min(n, k + 16); if (next > 0 && amp < .02f) { glide = hz; a.P = b.P = .5f; sub = 0; want = vel = next; next = 0; bright = 1; } glide += (hz - glide) * .35f; a.D = glide * 1.0024f / Dsp.Rate; b.D = glide * .9967f / Dsp.Rate; subStep = Dsp.Turn(glide); float c = 170 + glide * 2.2f + (900 + 1900 * vel) * bright; f1.Move(c, .8f); f2.Move(c * 1.15f, .62f); bright *= .9972f - .004f * bright; float up = want > amp ? .012f : want == 0 ? (next > 0 ? .02f : .0011f) : .004f;
                for (int s = k; s < e; s++) { amp += (want - amp) * up; float x = f2.Low(f1.Low((a.Next() * .58f + b.Next() * .42f) * amp + Dsp.Tiny)); o[s] += Dsp.Soft(x * 1.9f) * .55f + Dsp.Sin(sub) * amp * .5f; sub += subStep; }
            }
        }
    }

    /// <summary>
    /// Brass: every note is blown by three players who are not quite together and not quite in tune. As on a real horn the sound gets brighter the harder it is
    /// blown: the filter follows the attack a little late, every note starts a shade flat, and long ones begin to vibrate.
    /// </summary>
    sealed class Brass
    {
        struct Tone { public int Id; public bool On, Horn; public float Hz, Vel, Amp, Bright, Time, Gap1, Gap2, Fall; public Saw A, B, C; public float Da, Db, Dc; public Svf L1, L2, R1, R2; public uint Vib; }
        readonly Tone[] t = new Tone[18]; int ids; Luck luck = new Luck(12); readonly uint vibStep = Dsp.Turn(5.4 * 16);
        /// <summary>horn: the rounder sound of trombones and horns, for low and accompanying notes.</summary>
        public int On(int key, float vel, bool horn)
        {
            int f = 0; for (int i = 0; i < t.Length; i++) { if (t[i].Id == 0) { f = i; break; } if (t[i].Amp < t[f].Amp) f = i; } Tone n = new Tone(); n.Id = ++ids; n.On = true; n.Horn = horn; n.Hz = (float)Dsp.Hz(key); n.Vel = vel; n.Amp = 0;
            n.A.P = luck.Next() * .5f + .5f; n.B.P = luck.Next() * .5f + .5f; n.C.P = luck.Next() * .5f + .5f; n.Da = 1 + .0012f * luck.Next(); n.Db = 1.0036f + .0014f * luck.Next(); n.Dc = .9962f + .0014f * luck.Next(); n.Gap1 = 130 + 110 * luck.Next(); n.Gap2 = 260 + 200 * luck.Next(); n.Fall = Dsp.Fall(.045); t[f] = n; return ids;
        }
        public void Off(int id) { for (int i = 0; i < t.Length; i++) if (t[i].Id == id) t[i].On = false; }
        public void Off() { for (int i = 0; i < t.Length; i++) t[i].On = false; }
        public bool Busy { get { for (int i = 0; i < t.Length; i++) if (t[i].Id != 0) return true; return false; } }
        public void Run(float[] l, float[] r, int n)
        {
            for (int i = 0; i < t.Length; i++)
            {
                if (t[i].Id == 0) continue;
                for (int k = 0; k < n; k += 16)
                {
                    int e = Math.Min(n, k + 16); float time = t[i].Time, sec = time / Dsp.Rate, v = t[i].Vel; t[i].Vib += vibStep; float sway = sec > .28f ? Math.Min(1, (sec - .28f) * 3) * .0062f * Dsp.Sin(t[i].Vib) : 0, bend = 1 - .021f * (float)Math.Exp(-sec / .018f) + sway, d = t[i].Hz * bend / Dsp.Rate; t[i].A.D = d * t[i].Da; t[i].B.D = d * t[i].Db; t[i].C.D = d * t[i].Dc;
                    // brightness: over the top at the attack, then back to what the player holds
                    float aim = !t[i].On ? .15f : sec < .055f ? 1.12f : .62f + .3f * (float)Math.Exp(-(sec - .055f) / .16f); t[i].Bright += (aim - t[i].Bright) * (sec < .055f ? .024f : .012f); float b = t[i].Bright * (.45f + .55f * v), fc = t[i].Horn ? 260 + t[i].Hz * 1.1f + 1900 * b * b : 420 + t[i].Hz * 1.3f + 5400 * b * b; t[i].L1.Move(fc, .72f); t[i].L2.Move(fc * 1.2f, .62f); t[i].R1.Move(fc * .97f, .72f); t[i].R2.Move(fc * 1.17f, .62f);
                    float amp = t[i].Amp, to = t[i].On ? v * (.8f + .2f * (float)Math.Exp(-sec / .11f)) : 0, by = t[i].On ? (sec < .06f ? .0031f : .0009f) : .0007f, wB = time > t[i].Gap1 ? 1 : 0, wC = time > t[i].Gap2 ? 1 : 0;
                    // the first player is louder than the other two together: three equal ones slowly drifting against each other would now and then cancel the note
                    for (int s = k; s < e; s++) { amp += (to - amp) * by; float a = t[i].A.Next(), p = t[i].B.Next() * wB, q = t[i].C.Next() * wC; l[s] += t[i].L2.Low(t[i].L1.Low((a * 1.06f + p * .56f + q * .2f) * amp + Dsp.Tiny)); r[s] += t[i].R2.Low(t[i].R1.Low((a * 1.06f + p * .2f + q * .56f) * amp + Dsp.Tiny)); }
                    t[i].Amp = amp; t[i].Time = time + (e - k);
                }
                if (!t[i].On && t[i].Amp < 3e-4f) t[i].Id = 0;
            }
        }
    }

    /// <summary>Wide strings that follow the harmony: tones that stay in the next chord sound on, the others change slowly.</summary>
    sealed class Strings
    {
        struct Tone { public int Note; public float Amp, Want; public Saw A, B, C, D; } readonly Tone[] t = new Tone[10]; Svf l1 = new Svf(), r1 = new Svf(), lh = new Svf(), rh = new Svf(); uint slow; readonly uint slowStep = Dsp.Turn(.21); Luck luck = new Luck(55); public float Rise = .13f, Fall = .3f, Bright = 1;
        /// <summary>notes: the tones to hold from now on, n of them; none: silence.</summary>
        public void Hold(int[] notes, int n, float level)
        {
            for (int i = 0; i < t.Length; i++) { bool stay = false; for (int k = 0; k < n; k++) if (t[i].Note == notes[k]) stay = true; if (!stay) t[i].Want = 0; }
            for (int k = 0; k < n; k++) { int f = -1; for (int i = 0; i < t.Length; i++) if (t[i].Note == notes[k]) f = i; if (f < 0) { for (int i = 0; i < t.Length; i++) if (t[i].Note == 0) { f = i; break; } if (f < 0) continue; Tone q = new Tone(); q.Note = notes[k]; float d = (float)(Dsp.Hz(q.Note) / Dsp.Rate); q.A.D = d * 1.0022f; q.B.D = d * .9973f; q.C.D = d * .9984f; q.D.D = d * 1.0031f; q.A.P = luck.Next() * .5f + .5f; q.B.P = luck.Next() * .5f + .5f; q.C.P = luck.Next() * .5f + .5f; q.D.P = luck.Next() * .5f + .5f; t[f] = q; } t[f].Want = level; }
        }
        public bool Busy { get { for (int i = 0; i < t.Length; i++) if (t[i].Note != 0) return true; return false; } }
        public void Run(float[] l, float[] r, int n)
        {
            slow += slowStep * (uint)n; float c = (1700 + 500 * Dsp.Sin(slow)) * Bright, up = 1 - Dsp.Fall(Rise), down = 1 - Dsp.Fall(Fall); l1.Move(c, .7f); r1.Move(c * 1.06f, .7f); lh.Move(230, .7f); rh.Move(230, .7f); bool any = false;
            for (int s = 0; s < n; s++) bl[s] = br[s] = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (t[i].Note == 0) continue; any = true; float a = t[i].Amp, w = t[i].Want, by = w > a ? up : down; for (int s = 0; s < n; s++) { a += (w - a) * by; bl[s] += (t[i].A.Next() + t[i].B.Next()) * a; br[s] += (t[i].C.Next() + t[i].D.Next()) * a; } t[i].Amp = a; if (w == 0 && a < 1e-4f) t[i].Note = 0;
            }
            if (any) for (int s = 0; s < n; s++) { l[s] += lh.High(l1.Low(bl[s] + Dsp.Tiny)); r[s] += rh.High(r1.Low(br[s] + Dsp.Tiny)); }
        }
        readonly float[] bl = new float[64], br = new float[64];
    }

    /// <summary>A synthesizer for single notes: the lead that doubles the brass, and the short plucked notes that keep the broadcast tune running.</summary>
    sealed class Synth
    {
        struct Tone { public int Id; public bool On, Pluck; public float Vel, Amp, Env, Pan; public Saw A, B, C; public Svf L, R; public float Hz; } readonly Tone[] t = new Tone[14]; int ids; Luck luck = new Luck(3); readonly float[] echoL = new float[32768], echoR = new float[32768]; int at; public int Echo = 14400; public float EchoLevel = .2f; float el, er;
        public int On(int key, float vel, bool pluck, float pan)
        {
            int f = 0; for (int i = 0; i < t.Length; i++) { if (t[i].Id == 0) { f = i; break; } if (t[i].Amp < t[f].Amp) f = i; } Tone n = new Tone(); n.Id = ++ids; n.On = true; n.Pluck = pluck; n.Vel = vel; n.Pan = pan; n.Env = 1; n.Hz = (float)Dsp.Hz(key); float d = n.Hz / Dsp.Rate; n.A.D = d; n.B.D = d * 1.0049f; n.C.D = d * .9953f; n.A.P = luck.Next() * .5f + .5f; n.B.P = luck.Next() * .5f + .5f; n.C.P = luck.Next() * .5f + .5f; t[f] = n; return ids;
        }
        public void Off(int id) { for (int i = 0; i < t.Length; i++) if (t[i].Id == id) t[i].On = false; }
        public void Off() { for (int i = 0; i < t.Length; i++) t[i].On = false; }
        public bool Busy { get { for (int i = 0; i < t.Length; i++) if (t[i].Id != 0) return true; return false; } }
        public void Run(float[] l, float[] r, int n)
        {
            for (int s = 0; s < n; s++) bl[s] = br[s] = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (t[i].Id == 0) continue; for (int k = 0; k < n; k += 16)
                {
                    int e = Math.Min(n, k + 16); float v = t[i].Vel, env = t[i].Env, amp = t[i].Amp, c = t[i].Pluck ? 500 + t[i].Hz * 1.2f + 3600 * v * env * env : 900 + t[i].Hz * 1.6f + 2600 * v * (.45f + .55f * env); t[i].L.Move(c, t[i].Pluck ? 1.1f : .9f); t[i].R.Move(c * 1.03f, t[i].Pluck ? 1.1f : .9f); env *= t[i].Pluck ? .9962f : .9988f; t[i].Env = env;
                    float to = t[i].On ? (t[i].Pluck ? v * env : v) : 0, by = t[i].On && to > amp ? .009f : t[i].On ? .004f : .0016f, gl = t[i].Pan > 0 ? 1 - t[i].Pan : 1, gr = t[i].Pan < 0 ? 1 + t[i].Pan : 1;
                    for (int s = k; s < e; s++) { amp += (to - amp) * by; float a = t[i].A.Next(), b = t[i].B.Next(), q = t[i].C.Next(); bl[s] += t[i].L.Low((a + b * .8f) * amp * gl + Dsp.Tiny); br[s] += t[i].R.Low((a + q * .8f) * amp * gr + Dsp.Tiny); }
                    t[i].Amp = amp;
                }
                if ((!t[i].On || t[i].Pluck && t[i].Env < .02f) && t[i].Amp < 2e-3f) t[i].Id = 0;
            }
            for (int s = 0; s < n; s++) { at = (at + 1) & 32767; float a = echoL[(at - Echo) & 32767], b = echoR[(at - Echo) & 32767]; el += (a - el) * .3f; er += (b - er) * .3f; echoL[at] = br[s] + er * .34f + Dsp.Tiny; echoR[at] = bl[s] + el * .34f + Dsp.Tiny; l[s] += bl[s] + el * EchoLevel; r[s] += br[s] + er * EchoLevel; }
        }
        readonly float[] bl = new float[64], br = new float[64];
    }
}

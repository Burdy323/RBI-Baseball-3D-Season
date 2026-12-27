using System;

namespace RbiSeason.App
{
    /// <summary>The small parts from which the band's instruments are built. All at 48000 Hz; nothing here allocates while it sounds.</summary>
    static class Dsp
    {
        public const float Rate = 48000; public const float Tiny = 1e-15f;       // Tiny keeps dying filters away from denormal numbers, which are very slow
        static readonly float[] sine = new float[4097]; static Dsp() { for (int i = 0; i <= 4096; i++) sine[i] = (float)Math.Sin(i * Math.PI / 2048); }
        /// <summary>Sine of a phase that runs from 0 to 2^32.</summary>
        public static float Sin(uint p) { int i = (int)(p >> 20); float f = (p & 0xFFFFF) * (1 / 1048576f); return sine[i] + (sine[i + 1] - sine[i]) * f; }
        public static uint Turn(double hz) { return (uint)(hz / Rate * 4294967296.0); }
        public static double Hz(double key) { return 440 * Math.Pow(2, (key - 69) / 12); }
        /// <summary>Soft saturation: straight for small values, never above 1.</summary>
        public static float Soft(float x) { if (x > 3) return 1; if (x < -3) return -1; float q = x * x; return x * (27 + q) / (27 + 9 * q); }
        public static float Fall(double seconds) { return (float)Math.Exp(-1 / (seconds * Rate)); }         // factor per sample of a decay to 1/e in this time
    }

    /// <summary>Noise and small irregularities, the same in every run.</summary>
    struct Luck { uint s; public Luck(uint seed) { s = seed * 2654435761u | 1; } public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (int)s * (1 / 2147483648f); } /* -1..1 */ public float Bell() { return (Next() + Next() + Next()) * .58f; } }

    /// <summary>State-variable filter (trapezoidal, stays stable while it is swept).</summary>
    struct Svf
    {
        float a, b, g, k, a1, a2, a3;
        public void Set(float hz, float q) { if (hz > 20000) hz = 20000; g = (float)Math.Tan(Math.PI * hz / Dsp.Rate); k = 1 / q; a1 = 1 / (1 + g * (g + k)); a2 = g * a1; a3 = g * a2; }
        /// <summary>For filters that move all the time: a cheap tangent, exact enough up to 14 kHz.</summary>
        public void Move(float hz, float q) { if (hz > 14000) hz = 14000; float w = hz * (float)(Math.PI / Dsp.Rate), s = w * w; g = w * (15 - s) / (15 - 6 * s); k = 1 / q; a1 = 1 / (1 + g * (g + k)); a2 = g * a1; a3 = g * a2; }
        public float Low(float x) { float v3 = x - b, v1 = a1 * a + a2 * v3, v2 = b + a2 * a + a3 * v3; a = 2 * v1 - a; b = 2 * v2 - b; return v2; }
        public float Band(float x) { float v3 = x - b, v1 = a1 * a + a2 * v3, v2 = b + a2 * a + a3 * v3; a = 2 * v1 - a; b = 2 * v2 - b; return v1 * k; }
        public float High(float x) { float v3 = x - b, v1 = a1 * a + a2 * v3, v2 = b + a2 * a + a3 * v3; a = 2 * v1 - a; b = 2 * v2 - b; return x - k * v1 - v2; }
        /// <summary>The input with the band around the frequency raised (gain above 0) or lowered (below 0).</summary>
        public float Bell(float x, float gain) { float v3 = x - b, v1 = a1 * a + a2 * v3, v2 = b + a2 * a + a3 * v3; a = 2 * v1 - a; b = 2 * v2 - b; return x + gain * k * v1; }
        public void Clear() { a = b = 0; }
    }

    /// <summary>A saw wave whose corner is rounded off just as much as the sampling rate needs, so that no false tones appear.</summary>
    struct Saw
    {
        public float P, D;
        public float Next() { P += D; if (P >= 1) P -= 1; float y = 2 * P - 1; if (P < D) { float t = P / D; y -= t + t - t * t - 1; } else if (P > 1 - D) { float t = (P - 1) / D; y -= t * t + t + t + 1; } return y; }
        /// <summary>A pulse of half width from two saws.</summary>
        public float Square() { float y = Next(), q = P + .5f; if (q >= 1) q -= 1; float z = 2 * q - 1; if (q < D) { float t = q / D; z -= t + t - t * t - 1; } else if (q > 1 - D) { float t = (q - 1) / D; z -= t * t + t + t + 1; } return (y - z) * .5f; }
    }

    /// <summary>A hall: eight delays that feed each other, with early reflections in front.</summary>
    sealed class Hall
    {
        const int N = 8, Size = 8192, Mask = Size - 1; readonly float[][] line = new float[N][]; readonly int[] len = new int[N]; readonly float[] gain = new float[N], damp = new float[N], y = new float[N]; int at;
        readonly float[] pre = new float[Size], preR = new float[Size]; readonly int first; readonly float tone, bass; float ll, lr, hl, hr; uint slow; readonly uint slowStep; readonly float[] ap = new float[2048], ap2 = new float[2048];
        static readonly int[] Prime = { 1433, 1601, 1867, 2053, 2251, 2399, 2617, 2797 }; static readonly int[] EarlyL = { 311, 743, 1187, 1823 }, EarlyR = { 419, 877, 1051, 2011 }; readonly float early;
        public Hall(double size, double seconds, double before, float brightness, float early)
        {
            for (int i = 0; i < N; i++) { line[i] = new float[Size]; len[i] = (int)(Prime[i] * size) | 1; gain[i] = (float)Math.Pow(10, -3 * len[i] / (seconds * Dsp.Rate)); } first = (int)(before * Dsp.Rate); tone = 1 - (float)Math.Exp(-2 * Math.PI * brightness / Dsp.Rate); bass = (float)Math.Exp(-2 * Math.PI * 190 / Dsp.Rate); slowStep = Dsp.Turn(.37); this.early = early;
        }
        public void Clear() { for (int i = 0; i < N; i++) { Array.Clear(line[i], 0, Size); damp[i] = 0; } Array.Clear(pre, 0, Size); Array.Clear(preR, 0, Size); Array.Clear(ap, 0, 2048); Array.Clear(ap2, 0, 2048); ll = lr = hl = hr = 0; }
        /// <summary>Takes the send buses and adds the room to the outputs.</summary>
        public void Run(float[] inL, float[] inR, float[] outL, float[] outR, int n, float level)
        {
            for (int s = 0; s < n; s++)
            {
                at = (at + 1) & Mask; float a = inL[s] + Dsp.Tiny, b = inR[s] + Dsp.Tiny; hl = a + bass * (hl - a); hr = b + bass * (hr - b); a -= hl; b -= hr;      // no low notes into the room: they would only blur
                pre[at] = a; preR[at] = b; float eL = 0, eR = 0; for (int i = 0; i < 4; i++) { eL += pre[(at - EarlyL[i]) & Mask] * (.8f - .15f * i); eR += preR[(at - EarlyR[i]) & Mask] * (.8f - .15f * i); }
                float x = pre[(at - first) & Mask], z = preR[(at - first) & Mask]; float d1 = ap[(at - 347) & 2047], d2 = ap2[(at - 521) & 2047]; float v = x - .62f * d1; ap[at & 2047] = v; x = d1 + .62f * v; v = z - .62f * d2; ap2[at & 2047] = v; z = d2 + .62f * v;
                slow += slowStep; float wob = Dsp.Sin(slow) * 9 + 10; int w0 = (int)wob; float wf = wob - w0; float sum = 0;
                for (int i = 0; i < N; i++) { float q; if (i < 2) { int r = at - len[i] + (i == 0 ? w0 : 20 - w0); float u = line[i][r & Mask], u2 = line[i][(r + (i == 0 ? 1 : -1)) & Mask]; q = u + (u2 - u) * wf; } else q = line[i][(at - len[i]) & Mask]; damp[i] += tone * (q - damp[i]); y[i] = damp[i] * gain[i]; sum += y[i]; }
                sum *= .25f; for (int i = 0; i < N; i++) line[i][at] = y[i] - sum + ((i & 1) == 0 ? x : z) * .35f;
                float oL = y[0] - y[2] + y[4] - y[6] + .5f * (y[1] - y[5]), oR = y[1] - y[3] + y[5] - y[7] + .5f * (y[2] - y[6]); outL[s] += (oL + eL * early) * level; outR[s] += (oR + eR * early) * level;
            }
        }
    }

    /// <summary>The turning loudspeaker of an organ: the horn for the upper half and the drum for the lower, each heard by two microphones. It needs its time to get faster and slower.</summary>
    sealed class Rotor
    {
        readonly float[] d = new float[512]; int at; Svf cut, cut2, dark; double horn, drum, hornHz = .8, drumHz = .7; public bool Fast;
        public void Run(float[] x, float[] outL, float[] outR, int n)
        {
            double toH = Fast ? 6.6 : .82, toD = Fast ? 5.7 : .66, k = n / Dsp.Rate; hornHz += (toH - hornHz) * (1 - Math.Exp(-k / (Fast ? .45 : .8))); drumHz += (toD - drumHz) * (1 - Math.Exp(-k / (Fast ? 1.6 : 1.9)));
            // positions at both ends of the block, straight lines between: at 32 samples the horn turns by a hundredth of a turn at most
            double h0 = horn, h1 = horn + hornHz * k, b0 = drum, b1 = drum + drumHz * k; float cL0 = Cos(h0 - .17), cL1 = Cos(h1 - .17), cR0 = Cos(h0 + .17), cR1 = Cos(h1 + .17), eL0 = Cos(b0 - .2), eL1 = Cos(b1 - .2), eR0 = Cos(b0 + .2), eR1 = Cos(b1 + .2); horn = h1 % 1; drum = b1 % 1;
            cut.Set(780, .6f); cut2.Set(780, .6f); dark.Set(6200, .6f);
            for (int s = 0; s < n; s++)
            {
                float f = s / (float)n, lo = cut.Low(x[s] + Dsp.Tiny), hi = dark.Low(cut2.High(x[s])); at = (at + 1) & 511; d[at] = hi; float cl = cL0 + (cL1 - cL0) * f, cr = cR0 + (cR1 - cR0) * f, el = eL0 + (eL1 - eL0) * f, er = eR0 + (eR1 - eR0) * f;
                outL[s] += Tap(12 - 8.5f * cl) * (.74f + .26f * cl) + lo * (.9f + .1f * el); outR[s] += Tap(12 - 8.5f * cr) * (.74f + .26f * cr) + lo * (.9f + .1f * er);
            }
        }
        static float Cos(double turn) { return (float)Math.Cos(turn * 2 * Math.PI); }
        float Tap(float back) { int i = (int)back; float f = back - i; float a = d[(at - i + 1) & 511], b = d[(at - i) & 511], c = d[(at - i - 1) & 511], e = d[(at - i - 2) & 511]; float c1 = .5f * (c - a), c2 = a - 2.5f * b + 2 * c - .5f * e, c3 = .5f * (e - a) + 1.5f * (b - c); return ((c3 * f + c2) * f + c1) * f + b; }
    }

    /// <summary>Holds the band together: a slow compressor on the sum of everything.</summary>
    sealed class Glue
    {
        float level, gain = 1; public float Threshold = .16f, Ratio = .5f; public float Least = 1;
        public void Run(float[] l, float[] r, int n)
        {
            float up = 1 - Dsp.Fall(.012), down = 1 - Dsp.Fall(.18); for (int s = 0; s < n; s++) { float p = (l[s] * l[s] + r[s] * r[s]) * .5f; level += (p - level) * .002f; }
            float loud = (float)Math.Sqrt(level + 1e-12f), want = loud > Threshold ? (float)Math.Pow(Threshold / loud, Ratio) : 1; for (int s = 0; s < n; s++) { gain += (want - gain) * (want < gain ? up : down); l[s] *= gain; r[s] *= gain; } if (gain < Least) Least = gain;
        }
    }
}

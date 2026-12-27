using System;
using System.IO;
using System.Text;
using System.Threading;

namespace RbiSeason.App
{
    /// <summary>
    /// The recordings of the stands in data\crowd.dat: beds, cheers, groans, single people, hawkers. They are unpacked once, on a thread of their own, when the first game in 3D begins, and stay in memory
    /// (some 60 MB, 16 bits a sample). A piece may be played as soon as its number is below Done. A missing or damaged file: Now stays null; a damaged piece has the length 0 and is never chosen.
    ///   "RBICR02\n", number of pieces, samples of all, length of the list, sum of the list; list: name (length, ASCII), rate, ways, hop, frames, attack, loop from, loop to, bytes, sum; then the pieces.
    /// </summary>
    sealed class CrowdPack
    {
        public struct Piece { public string Name; public int At, Len, Rate, Ways, Hop, On, LoopA, LoopB, Bytes; public uint Sum; }       // At: place in Pcm; Len, On (where the piece has got going) and the loop in frames of its own rate
        public Piece[] All; public short[] Pcm; public volatile int Done; public const string Mark = "RBICR02\n";

        static volatile CrowdPack now; static int asked; public static CrowdPack Now { get { return now; } } public static volatile bool Finished;
        /// <summary>Called as often as one likes; the first call begins to read.</summary>
        public static void Want(string file)
        {
            if (asked != 0 || Interlocked.Exchange(ref asked, 1) != 0) return; Thread t = new Thread(delegate() { try { Read(file); } catch (Exception) { } Finished = true; }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();       // whatever is wrong with the file: the stands are silent then
        }
        static void Read(string file)
        {
            if (!File.Exists(file)) return; using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16)) using (BinaryReader r = new BinaryReader(f, Encoding.ASCII))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(8)) != Mark) return; int n = r.ReadInt32(), all = r.ReadInt32(), len = r.ReadInt32(); uint sum = r.ReadUInt32(); if (n < 1 || n > 2000 || all < 1 || all > 48000000 || len < 1 || len > 1 << 20) return; byte[] list = r.ReadBytes(len); if (list.Length != len || Sum(list, len) != sum) return;
                CrowdPack p = new CrowdPack(); p.All = new Piece[n]; long at = 0, most = 0; using (BinaryReader l = new BinaryReader(new MemoryStream(list), Encoding.ASCII)) for (int i = 0; i < n; i++)
                    {
                        Piece q = new Piece(); q.Name = Encoding.ASCII.GetString(l.ReadBytes(l.ReadByte())); q.Rate = l.ReadInt32(); q.Ways = l.ReadByte(); q.Hop = l.ReadInt32(); q.Len = l.ReadInt32(); q.On = l.ReadInt32(); q.LoopA = l.ReadInt32(); q.LoopB = l.ReadInt32(); q.Bytes = l.ReadInt32(); q.Sum = l.ReadUInt32(); q.At = (int)at; at += (long)q.Len * q.Ways; most = Math.Max(most, q.Bytes);
                        if (q.Rate < 8000 || q.Rate > 48000 || q.Ways < 1 || q.Ways > 2 || q.Hop != 256 && q.Hop != 512 && q.Hop != 1024 || q.Len < 64 || q.On < 0 || q.On >= q.Len || q.LoopA < 0 || q.LoopB > q.Len || q.LoopA > q.LoopB || q.Bytes < 1 || at > all || most > 1 << 24) return; p.All[i] = q;
                    }
                p.Pcm = new short[at]; byte[] b = new byte[most]; CrowdCode c = new CrowdCode(); now = p; for (int i = 0; i < n; i++)
                {
                    int want = p.All[i].Bytes, got = 0; while (got < want) { int k = f.Read(b, got, want - got); if (k <= 0) break; got += k; } bool good = got == want && Sum(b, want) == p.All[i].Sum; if (good) try { c.Unpack(b, want, p.All[i], p.Pcm); } catch (Exception) { good = false; } if (!good) p.All[i].Len = 0; Thread.MemoryBarrier(); p.Done = i + 1;
                }
            }
        }
        public static uint Sum(byte[] b, int n) { uint h = 2166136261; for (int i = 0; i < n; i++) h = (h ^ b[i]) * 16777619; return h; }
        /// <summary>For tests: begin again with another file.</summary>
        internal static void Again() { asked = 0; now = null; Finished = false; }
    }

    /// <summary>
    /// How the pieces are packed: about 1.6 bits a sample. Overlapping stretches are taken apart into their tones (MDCT, sine window); each of some twenty bands is rounded to steps that follow its own loudness, so
    /// that the error always lies well below the crowd in the same band and never becomes a hiss of its own, as it would with 4 bits a sample; the steps and the rounded tones go through an adaptive range coder.
    /// The packing half is in Tools\PackLab.cs, workshop only.
    /// </summary>
    sealed class CrowdCode
    {
        // ------------------------------------------------------------------ bands

        static readonly int[] Edges = { 100, 200, 300, 400, 510, 630, 770, 920, 1080, 1270, 1480, 1720, 2000, 2320, 2700, 3150, 3700, 4400, 5300, 6400, 7700, 9500, 12000, 16000, 24000 };
        /// <summary>First tone of each band, the last entry is the number of tones.</summary>
        public static int[] Bands(int rate, int hop) { int[] o = new int[Edges.Length + 2]; int n = 1; foreach (int e in Edges) { int k = Math.Min(hop, (int)Math.Round(e * 2.0 * hop / rate)); if (k - o[n - 1] < 4 && k < hop) continue; if (k <= o[n - 1]) break; o[n++] = k; if (k == hop) break; } if (o[n - 1] < hop) o[n++] = hop; Array.Resize(ref o, n); return o; }
        /// <summary>Size of the rounding step number s, in units of a 16 bit sample: 1.5 dB from one to the next.</summary>
        public static readonly float[] Steps = Ladder(); static float[] Ladder() { float[] s = new float[64]; for (int i = 0; i < 64; i++) s[i] = (float)Math.Pow(10, i * 1.5 / 20); return s; }

        // ------------------------------------------------------------------ the range coder's memory: how likely is a 0 here

        public const int Near = 14, Most = 14; public readonly ushort[] Slow = new ushort[4096], Fast = new ushort[4096];
        public void Fresh() { for (int i = 0; i < Slow.Length; i++) Slow[i] = Fast[i] = 32768; Array.Clear(was, 0, was.Length); Array.Clear(cur, 0, cur.Length); for (int i = 0; i < stepWas.Length; i++) stepWas[i] = 20; }
        public int[] was = new int[2 * 1028], cur = new int[1028], stepWas = new int[64];
        static readonly byte[] Class = Classes(); static byte[] Classes() { byte[] c = new byte[256]; for (int i = 0; i < 256; i++) c[i] = (byte)(i < 7 ? i : i < 9 ? 7 : i < 12 ? 8 : i < 16 ? 9 : i < 21 ? 10 : i < 28 ? 11 : i < 40 ? 12 : 13); return c; }
        /// <summary>What the neighbours below and those a moment ago let expect. a: this moment, w: the last one, both with two empty places in front.</summary>
        public static unsafe int Expect(int* a, int* w, int k) { int t = 2 * a[k - 1] + a[k - 2] + 2 * w[k] + w[k - 1] + w[k + 1]; return Class[t > 255 ? 255 : t]; }
        public static int ToneAt(int expect, int high, int i) { return (high * Near + expect) * 16 + i; }
        public static int StepAt(int lean, int i) { return 1024 + lean * 32 + i; }

        // ------------------------------------------------------------------ unpacking

        byte[] src; int pos, end; uint range, code;
        int Byte() { return pos < end ? src[pos++] : 0; }
        int Bit(int at) { uint p = (uint)(Slow[at] + Fast[at]) >> 5, bound = (range >> 12) * (p < 32 ? 32 : p > 4064 ? 4064 : p); int b; if (code < bound) { range = bound; Slow[at] += (ushort)((65535 - Slow[at]) >> 7); Fast[at] += (ushort)((65535 - Fast[at]) >> 4); b = 0; } else { code -= bound; range -= bound; Slow[at] -= (ushort)(Slow[at] >> 7); Fast[at] -= (ushort)(Fast[at] >> 4); b = 1; } while (range < 1u << 24) { range <<= 8; code = code << 8 | (uint)Byte(); } return b; }
        int Even() { range >>= 1; int b = 0; if (code >= range) { code -= range; b = 1; } while (range < 1u << 24) { range <<= 8; code = code << 8 | (uint)Byte(); } return b; }
        int Rest() { int n = 0; while (n < 20 && Even() == 1) n++; int v = 1; for (int i = 0; i < n; i++) v = v * 2 + Even(); return v - 1; }

        uint luck; readonly float[] tones = new float[1024], half = new float[2048], other = new float[1024]; readonly float[][] tail = { new float[1024], new float[1024] };
        public unsafe void Unpack(byte[] b, int bytes, CrowdPack.Piece q, short[] pcm)
        {
            Fresh(); src = b; pos = 0; end = bytes; range = 0xFFFFFFFF; code = 0; for (int i = 0; i < 4; i++) code = code << 8 | (uint)Byte(); luck = 12345; int hop = q.Hop, frames = q.Len / hop + 2; int[] band = Bands(q.Rate, hop); int nb = band.Length - 1; Mdct m = Mdct.Of(hop); for (int c = 0; c < 2; c++) Array.Clear(tail[c], 0, 1024); float[] first = new float[hop]; int fill = (int)(2000.0 * 2 * hop / q.Rate);
            for (int t = 0; t < frames; t++)
            {
                for (int c = 0; c < q.Ways; c++)
                {
                    int lean = 2; Array.Clear(tones, 0, hop); fixed (int* w0 = was, a0 = cur) fixed (float* x = tones)
                    {
                        int* w = w0 + c * 1028 + 2, a = a0 + 2; for (int k = 0; k < hop + 2; k++) a[k] = 0; for (int n = 0; n < nb; n++)
                        {
                            int d = 0; if (Bit(StepAt(lean, 0)) == 1) { bool down = Bit(StepAt(lean, 1)) == 1; int i = 2; d = 1; while (d < 28 && Bit(StepAt(lean, i)) == 1) { d++; if (i < 30) i++; } if (down) d = -d; } int s = stepWas[c * 32 + n] + d; if (s < 0) s = 0; else if (s > 63) s = 63; stepWas[c * 32 + n] = s; lean = 2 + (d < -1 ? -2 : d > 1 ? 2 : d); float step = Steps[s], air = step * .36f; if (s == 0) { for (int k = band[n]; k < band[n + 1]; k++) a[k] = 0; continue; }       // step 0: nothing there
                            for (int k = band[n]; k < band[n + 1]; k++)
                            {
                                int e = Expect(a, w, k), h = n < 8 ? 0 : n < 16 ? 1 : 2, v = 0; while (v < Most && Bit(ToneAt(e, h, v)) == 1) v++; if (v == Most) v += Rest(); a[k] = v; if (v != 0) x[k] = Even() == 1 ? -v * step : v * step; else if (k > fill) { luck = luck * 1664525 + 1013904223; x[k] = ((int)luck) * (1f / 2147483648f) * air; }
                            }
                        }
                        for (int k = 0; k < hop + 2; k++) w[k] = a[k];
                    }
                    m.Back(tones, half); float[] tl = tail[c]; if (c == 0) { for (int i = 0; i < hop; i++) { first[i] = half[i] + tl[i]; tl[i] = half[hop + i]; } } else for (int i = 0; i < hop; i++) { other[i] = half[i] + tl[i]; tl[i] = half[hop + i]; }
                }
                int o = (t - 1) * hop; if (t == 0) continue; int many = Math.Min(hop, q.Len - o); for (int i = 0; i < many; i++) { float l = first[i]; if (q.Ways == 1) pcm[q.At + o + i] = Whole(l); else { float r = other[i]; pcm[q.At + (o + i) * 2] = Whole((l + r) * .70710678f); pcm[q.At + (o + i) * 2 + 1] = Whole((l - r) * .70710678f); } }
            }
        }
        static short Whole(float x) { return x > 32767 ? (short)32767 : x < -32768 ? (short)-32768 : (short)(x < 0 ? x - .5f : x + .5f); }
    }

    /// <summary>The overlapped cosine transform of N tones, by a complex FFT of N/2 points. Scaled so that a sample and a tone are equally large; there and back gives the same again.</summary>
    sealed class Mdct
    {
        public readonly int N; readonly float[] win, cr, ci, re, im, wr, wi, u; readonly int[] turn;
        static Mdct a256, a512, a1024; public static Mdct Of(int n) { if (n == 256) return a256 ?? (a256 = new Mdct(256)); if (n == 512) return a512 ?? (a512 = new Mdct(512)); return a1024 ?? (a1024 = new Mdct(1024)); }
        Mdct(int n)
        {
            N = n; int h = n / 2; win = new float[2 * n]; for (int i = 0; i < 2 * n; i++) win[i] = (float)Math.Sin(Math.PI * (i + .5) / (2 * n)); cr = new float[h]; ci = new float[h]; re = new float[h]; im = new float[h]; wr = new float[h]; wi = new float[h]; u = new float[n]; turn = new int[h];
            for (int i = 0; i < h; i++) { double a = -Math.PI * (4 * i + 1) / (4 * n); cr[i] = (float)Math.Cos(a); ci[i] = (float)Math.Sin(a); a = -2 * Math.PI * i / h; wr[i] = (float)Math.Cos(a); wi[i] = (float)Math.Sin(a); } int bits = 0; while (1 << bits < h) bits++; for (int i = 0; i < h; i++) { int r = 0; for (int b = 0; b < bits; b++) if ((i >> b & 1) != 0) r |= 1 << bits - 1 - b; turn[i] = r; }
        }
        /// <summary>The cosine transform of type 4 in place; twice gives the same again.</summary>
        void Four(float[] x)
        {
            int h = N / 2; for (int i = 0; i < h; i++) { float a = x[2 * i], b = x[N - 1 - 2 * i]; int j = turn[i]; re[j] = a * cr[i] - b * ci[i]; im[j] = a * ci[i] + b * cr[i]; }
            for (int l = 2; l <= h; l <<= 1) { int q = l / 2, s = h / l; for (int i = 0; i < h; i += l) for (int k = 0, t = 0; k < q; k++, t += s) { int a = i + k, b = a + q; float c = re[b] * wr[t] - im[b] * wi[t], d = re[b] * wi[t] + im[b] * wr[t]; re[b] = re[a] - c; im[b] = im[a] - d; re[a] += c; im[a] += d; } }
            float g = (float)Math.Sqrt(2.0 / N); for (int i = 0; i < h; i++) { x[2 * i] = (re[i] * cr[i] - im[i] * ci[i]) * g; x[N - 1 - 2 * i] = -(re[i] * ci[i] + im[i] * cr[i]) * g; }
        }
        /// <summary>2N samples to N tones.</summary>
        public void There(float[] x, float[] tones) { int h = N / 2; for (int i = 0; i < h; i++) { u[i] = -x[N + h - 1 - i] * win[N + h - 1 - i] - x[N + h + i] * win[N + h + i]; u[h + i] = x[i] * win[i] - x[N - 1 - i] * win[N - 1 - i]; } Four(u); Array.Copy(u, tones, N); }
        /// <summary>N tones to 2N samples; the second half of one stretch and the first of the next are added.</summary>
        public void Back(float[] tones, float[] x) { Array.Copy(tones, u, N); Four(u); int h = N / 2; for (int i = 0; i < h; i++) { x[i] = u[h + i] * win[i]; x[N - 1 - i] = -u[h + i] * win[N - 1 - i]; x[N + h - 1 - i] = -u[i] * win[N + h - 1 - i]; x[N + h + i] = -u[i] * win[N + h + i]; } }
    }
}

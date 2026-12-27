using System;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// The sheet of the tune that the cartridge has just begun: read ahead in the running cartridge exactly as its own sound program reads it, so that
    /// the band knows beat, bars, harmony and the length of every note like musicians who look at their sheet. Nothing of it is kept in the program.
    /// Times are the cartridge's frames since the tune began.
    /// </summary>
    sealed class Score
    {
        public const int Max = 1500, MaxBeats = 512, Voices = 4;        // voices by the chip's channels: 0 lead, 1 second, 2 bass, 3 drums
        public readonly int[][] At = new int[Voices][], Len = new int[Voices][], Key = new int[Voices][], Ctl = new int[Voices][], Pos = new int[Voices][];   // Pos: how far the sound program had read then
        public readonly int[] Count = new int[Voices], Seq = new int[Voices];
        public int End, Loop, Beat, Part, Pickup, Beats;                // Loop: where it goes on from End, -1: it is over; Part: smallest step of the beat; Pickup: frames before the first full bar (bars have four beats)
        public readonly int[] Root = new int[MaxBeats], Mask = new int[MaxBeats];   // for every beat: root of its chord (0-11, 0 = C) or -1, and those tones of the chord that really sound there (bits)
        public int Light, Back;                                         // of the tune's own drums: the byte of the light stroke and of the back beat, -1: none

        const int Table = 0xA3FA, Pitches = 0xA38B;                     // the sound program's lists: where the sequences begin, the lengths of the waves
        readonly int[] turns = new int[16], when = new int[256], end = new int[Voices], loop = new int[Voices];
        public Score() { for (int v = 0; v < Voices; v++) { At[v] = new int[Max]; Len[v] = new int[Max]; Key[v] = new int[Max]; Ctl[v] = new int[Max]; Pos[v] = new int[Max]; } }

        static int Rom(Cart c, int a) { return c.Prg[0x4000 + (a & 0x1FFF)]; }
        static int Begin(Cart c, int seq) { return Rom(c, Table + seq * 2) | Rom(c, Table + seq * 2 + 1) << 8; }
        public static int Channel(Cart c, int seq) { return Rom(c, Begin(c, seq)) & 3; }
        /// <summary>The note (69 = 440 Hz) that a byte of a sequence means on this channel; the triangle sounds an octave lower than the pulses. On the noise channel the byte itself.</summary>
        public static int Pitch(Cart c, int b, int channel) { if (channel == 3) return b; int y = b >> 3 & 15, p = (Rom(c, Pitches + y * 2) << 8 | Rom(c, Pitches + y * 2 + 1)) >> (b & 7); return p < 2 ? 0 : (int)Math.Round(69 + 12 * Math.Log(1789772.727 / ((channel == 2 ? 32 : 16) * (p + 1)) / 440) / Math.Log(2)); }

        /// <summary>Reads the sequences seqs[0..n) from their beginning. False: nothing to play in them.</summary>
        public bool Read(Cart c, int[] seqs, int n)
        {
            End = 0; Loop = -1; for (int v = 0; v < Voices; v++) { Count[v] = 0; Seq[v] = -1; end[v] = 0; loop[v] = -1; }
            for (int i = 0; i < n; i++) { int v = Channel(c, seqs[i]); if (Seq[v] >= 0) continue; Seq[v] = seqs[i]; One(c, v); End = Math.Max(End, end[v]); }
            if (End <= 0) return false; bool round = false;
            for (int v = 0; v < Voices; v++) if (loop[v] >= 0 && end[v] > loop[v]) { round = true; Loop = Math.Max(Loop, loop[v]); }
            if (round) for (int v = 0; v < Voices; v++) Again(v);
            Metre(); Harmony(); Kit(); return true;
        }

        /// <summary>One sequence, as the sound program would play it, until it ends or goes back.</summary>
        void One(Cart c, int v)
        {
            int org = Begin(c, Seq[v]), p = 1, len = 0, ctl = 0, t = 0, n = 0, guard = 6000; Array.Clear(turns, 0, 16); for (int i = 0; i < 256; i++) when[i] = -1;
            while (guard-- > 0 && n < Max)
            {
                p &= 255; if (when[p] < 0) when[p] = t; int b = Rom(c, org + p++), q = Rom(c, org + (p & 255)), k = b & 15;
                if (b >= 0x80) len = b & 127; else if (b >= 0x70) continue;
                else if (b <= 0x60) { At[v][n] = t; Len[v][n] = len; Key[v][n] = b == 0x60 ? -1 : Pitch(c, b, v); Ctl[v][n] = ctl; Pos[v][n] = p & 255; n++; t += len; }
                else if (k == 2) { ctl = q; p++; } else if (k == 3 || k == 4) p++; else if (k == 5) { turns[q & 15] = 0; p++; } else if (k == 9) { ctl &= 0xDF; p++; } else if (k == 10) ctl |= 0x20;
                else if (k == 6 || k == 7) { bool full = ++turns[q & 15] == q >> 4; p++; if (full == (k == 7)) p = Rom(c, org + (p & 255)); else p++; }
                else { if (k == 8 && when[q] >= 0) loop[v] = when[q]; break; }
            }
            Count[v] = n; end[v] = t;
        }
        /// <summary>A voice that goes round earlier than the others is written out to their end.</summary>
        void Again(int v)
        {
            int turn = end[v] - loop[v]; if (loop[v] < 0 || turn <= 0) return; int n = Count[v], from = 0; while (from < n && At[v][from] < loop[v]) from++; int k = n;
            for (int i = from; from < n && k < Max; i++) { int j = i; int t = At[v][j] + turn; if (t >= End) break; At[v][k] = t; Len[v][k] = Len[v][j]; Key[v][k] = Key[v][j]; Ctl[v][k] = Ctl[v][j]; Pos[v][k] = Pos[v][j]; k++; } Count[v] = k;
        }

        static int Gcd(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a; }
        /// <summary>The beat: the length into which the notes divide best, at a pace at which people clap.</summary>
        void Metre()
        {
            int g = 0; for (int v = 0; v < Voices; v++) for (int i = 0; i < Count[v] - 1; i++) g = Gcd(Len[v][i], g);      // (the last note may be cut short)
             if (g < 3) g = 6; double best = -1; Beat = 24;
            for (int m = 2; m <= 8; m++)
            {
                int b = g * m; if (b < 16 || b > 44) continue; double fit = 0, all = 0; for (int v = 0; v < 3; v++) for (int i = 0; i < Count[v]; i++) { int l = Len[v][i]; if (l <= 0) continue; all += l; if (l % b == 0 || b % l == 0) fit += l; if (l >= b) fit += At[v][i] % b == 0 ? l : -l; }
                double pace = Math.Log(b / 25.0) / Math.Log(2) / .75; fit = fit / Math.Max(1, all) * Math.Exp(-pace * pace) * (m == 3 || m == 4 ? 1 : .8); if (fit > best) { best = fit; Beat = b; }
            }
            Part = Beat / g % 3 == 0 ? Beat / 3 : Beat / 4; Pickup = End % (Beat * 4); if (Pickup > Beat || Loop >= 0) Pickup = 0; Beats = Math.Min(MaxBeats, (End + Beat - 1) / Beat);
        }

        // ---- harmony: which chord do the notes of all voices together mean on every beat? The likeliest way through the tune (a chord rather stays than changes, and rather changes on a strong beat).
        const int Kinds = 3; static readonly int[] Shape = { 1 | 1 << 4 | 1 << 7, 1 | 1 << 3 | 1 << 7, 1 | 1 << 4 | 1 << 7 | 1 << 10 };      // major, minor, dominant seventh
        static int Turn(int shape, int root) { shape <<= root; return (shape | shape >> 12) & 4095; }
        readonly double[][] w = new double[MaxBeats][]; readonly double[] cost = new double[12 * Kinds], was = new double[12 * Kinds]; readonly byte[][] came = new byte[MaxBeats][]; readonly int[] low = new int[MaxBeats];
        void Harmony()
        {
            const int N = 12 * Kinds; double[] sum = new double[12]; double total = 0;
            for (int b = 0; b < Beats; b++) { if (w[b] == null) { w[b] = new double[12]; came[b] = new byte[N]; } Array.Clear(w[b], 0, 12); low[b] = -1; }
            for (int v = 0; v < 3; v++) for (int i = 0; i < Count[v]; i++)
                {
                    int k = Key[v][i], a = At[v][i], e = a + Len[v][i]; if (k <= 0) continue; for (int b = a / Beat; b < Beats && b * Beat < e; b++) { double part = (Math.Min(e, (b + 1) * Beat) - Math.Max(a, b * Beat)) / (double)Beat, q = part * (v == 2 ? 1.2 : 1) + (a == b * Beat ? .25 : 0); w[b][k % 12] += q; sum[k % 12] += q; total += q; }
                    if (v == 2 && a % Beat == 0 && a / Beat < Beats) low[a / Beat] = k % 12;
                }
            for (int b = 0; b < Beats; b++)
            {
                double all = 0; for (int p = 0; p < 12; p++) all += w[b][p]; int place = (b - Pickup / Beat) & 3; double change = place == 0 ? .35 : place == 2 ? .55 : 1.7;
                int top = 0; if (b > 0) for (int j = 1; j < N; j++) if (was[j] > was[top]) top = j;
                for (int j = 0; j < N; j++)
                {
                    int root = j % 12, m = Turn(Shape[j / 12], root); double s = 0; for (int p = 0; p < 12; p++) { bool inside = (m >> p & 1) != 0; s += inside ? w[b][p] : -1.3 * w[b][p]; if (inside && sum[p] < total * .012) s -= .35 * Math.Min(1, all); }
                    if (low[b] == root) s += .3; if (j >= 24) s -= .12; if (all <= 0) s = 0; double stay = b > 0 ? was[j] : 0, go = b > 0 ? was[top] - change : 0; bool keep = stay >= go; came[b][j] = (byte)(keep ? j : top); cost[j] = s + (keep ? stay : go);
                }
                Array.Copy(cost, was, N);
            }
            int at = 0; for (int j = 1; j < N; j++) if (was[j] > was[at]) at = j;
            for (int b = Beats - 1; b >= 0; b--) { Root[b] = at; at = came[b][at]; }
            for (int b = 0; b < Beats; )
            {
                // A chord that stays gets all its tones that sound anywhere in it; a short one only those of the beat itself, and one that does not explain the notes (a chromatic run) none: a thin chord is better than a wrong one.
                int e = b, all = 0, shape = Turn(Shape[Root[b] / 12], Root[b] % 12), root = Root[b] % 12, id = Root[b]; while (e < Beats && Root[e] == id) { for (int p = 0; p < 12; p++) if (w[e][p] >= .24) all |= 1 << p; e++; } bool longOne = e - b > 2;
                for (; b < e; b++)
                {
                    double good = 0, sums = 0; int now = 0, m = 0, many = 0; for (int p = 0; p < 12; p++) { double q = w[b][p]; sums += q; if ((shape >> p & 1) != 0) good += q; if (q >= .24) { now |= 1 << p; many++; } }
                    if (sums <= 0 || good >= sums * (longOne ? .35 : .62) && many < 5) m = (longOne ? all : now) & shape;
                    int beside = now & ~shape; m &= ~((beside << 1 | beside >> 11 | beside >> 1 | beside << 11) & 4095);      // nothing a half tone away from a passing note
                    Mask[b] = m; Root[b] = (m >> root & 1) != 0 ? root : -1;
                }
            }
        }

        /// <summary>About how loud (dB, only the differences between tunes count) the chip plays this tune: from the length of its notes and the volumes and envelopes they carry.</summary>
        public double Loudness()
        {
            double sum = 0; for (int v = 0; v < Voices; v++) for (int i = 0; i < Count[v]; i++)
                {
                    if (Key[v][i] < 0) continue; int c = Ctl[v][i], n = Len[v][i]; if (v == 2) { sum += n * 26.0; continue; } double duty = v == 3 ? .5 : (c >> 6) == 0 ? .125 : (c >> 6) == 2 ? .5 : .25, q = 0;
                    if ((c & 16) != 0) q = n * (double)(c & 15) * (c & 15); else for (int f = 0; f < n; f++) { double l = 15 - f * 4.0 / ((c & 15) + 1); if (l <= 0) break; q += l * l; } sum += q * duty * (1 - duty) * (v == 3 ? .45 : 1);
                }
            return 10 * Math.Log10(Math.Max(1e-3, sum / Math.Max(1, End)));
        }

        /// <summary>The tune's own drums: the stroke it plays most is the light one, the next deeper one the back beat.</summary>
        void Kit()
        {
            Light = Back = -1; int n = Count[3], most = 0; for (int i = 0; i < n; i++) { int k = Key[3][i], c = 0; if (k < 0) continue; for (int j = 0; j < n; j++) if (Key[3][j] == k) c++; if (c > most) { most = c; Light = k; } }
            most = 0; for (int i = 0; i < n; i++) { int k = Key[3][i], c = 0; if (k <= Light) continue; for (int j = 0; j < n; j++) if (Key[3][j] == k) c++; if (c > most) { most = c; Back = k; } }
        }
    }
}

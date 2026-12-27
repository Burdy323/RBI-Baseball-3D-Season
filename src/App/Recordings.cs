using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RbiSeason.App
{
    /// <summary>
    /// The spoken pieces in data\announcer.dat: 12 kHz mono, 4 bits a sample (IMA ADPCM), all equally loud. The list of what there is stays in memory (some 100 kB), the sound itself is read from the file piece by piece when it is wanted.
    /// Every piece has its own sum of control: a damaged one counts as missing. A missing or damaged file: Open gives null.
    ///   "RBIPA01\n", rate, number of pieces, length of the list, sum of the list; list: name (length, UTF-8), place, samples, sum; then the sound.
    /// </summary>
    sealed class Recordings
    {
        public const int Rate = 12000; const int Head = 24; struct Piece { public int At, Samples; public uint Sum; } readonly Dictionary<string, Piece> all = new Dictionary<string, Piece>(StringComparer.Ordinal); string path; long sound; byte[] raw = new byte[16384];
        public int Count { get { return all.Count; } } public IEnumerable<string> Names { get { return all.Keys; } }
        public bool Has(string name) { return all.ContainsKey(name); }
        /// <summary>Length of a piece in samples; 0: not there.</summary>
        public int Samples(string name) { Piece p; return all.TryGetValue(name, out p) ? p.Samples : 0; }

        public static Recordings Open(string path)
        {
            try
            {
                using (FileStream f = Reading(path)) using (BinaryReader r = new BinaryReader(f, Encoding.UTF8))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(8)) != "RBIPA01\n" || r.ReadInt32() != Rate) return null; int n = r.ReadInt32(), len = r.ReadInt32() ; uint sum = r.ReadUInt32(); if (n < 1 || n > 100000 || len < 1 || len > 1 << 24 || len > f.Length - Head) return null;
                    byte[] list = r.ReadBytes(len); if (list.Length != len || Sum(list, 0, len) != sum) return null; Recordings o = new Recordings(); o.path = path; o.sound = Head + len; int at = 0; for (int i = 0; i < n; i++)
                    {
                        int k = list[at++]; string name = Encoding.UTF8.GetString(list, at, k); at += k; Piece p = new Piece(); p.At = BitConverter.ToInt32(list, at); p.Samples = BitConverter.ToInt32(list, at + 4); p.Sum = BitConverter.ToUInt32(list, at + 8); at += 12; if (p.At < 0 || p.Samples < 1 || o.sound + p.At + Bytes(p.Samples) > f.Length) return null; o.all[name] = p;
                    }
                    return o;
                }
            }
            catch (Exception) { return null; }       // whatever is wrong with the file: there is no announcer then
        }
        static FileStream Reading(string path) { return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096); }
        /// <summary>Opens the file for the pieces of one line.</summary>
        public FileStream Begin() { return Reading(path); }
        /// <summary>One piece, -1..1, into a place that is long enough; gives the number of samples, 0 when it is not there or damaged.</summary>
        public int Read(FileStream f, string name, float[] into)
        {
            Piece p; if (!all.TryGetValue(name, out p) || p.Samples > into.Length) return 0; int n = Bytes(p.Samples), got = 0; if (raw.Length < n) raw = new byte[n]; f.Position = sound + p.At; while (got < n) { int k = f.Read(raw, got, n - got); if (k <= 0) return 0; got += k; } if (Sum(raw, 0, n) != p.Sum) return 0; Decode(raw, p.Samples, into); return p.Samples;
        }

        public static uint Sum(byte[] b, int at, int n) { uint h = 2166136261; for (int i = 0; i < n; i++) h = (h ^ b[at + i]) * 16777619; return h; }

        // ------------------------------------------------------------------ 4 bits a sample: a piece begins with its first step, then two samples in each byte, the lower half first

        public static int Bytes(int samples) { return 1 + (samples + 1) / 2; }
        public static readonly int[] Step = { 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767 };
        public static readonly int[] Turn = { -1, -1, -1, -1, 2, 4, 6, 8 };
        /// <summary>What a code adds to the last sample at this step.</summary>
        public static int Move(int step, int code) { int s = Step[step], d = s >> 3; if ((code & 4) != 0) d += s; if ((code & 2) != 0) d += s >> 1; if ((code & 1) != 0) d += s >> 2; return (code & 8) != 0 ? -d : d; }
        public static void Decode(byte[] b, int samples, float[] into)
        {
            int step = Math.Min(88, (int)b[0]), v = 0; for (int i = 0; i < samples; i++) { int c = (i & 1) == 0 ? b[1 + i / 2] & 15 : b[1 + i / 2] >> 4; v += Move(step, c); if (v > 32767) v = 32767; else if (v < -32768) v = -32768; step += Turn[c & 7]; if (step < 0) step = 0; else if (step > 88) step = 88; into[i] = v * (1f / 32768); }
        }
    }
}

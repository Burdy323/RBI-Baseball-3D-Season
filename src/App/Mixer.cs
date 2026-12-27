using System;
using System.Collections.Generic;
using System.Threading;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// Puts everything that sounds together, 48 kHz stereo: the cartridge (all of it, or without its music while the band plays that), the parts of the 3D game
    /// and the menu's blips. As long as nothing but the cartridge and the blips sounds, the result is sample for sample what the program has always played.
    /// </summary>
    sealed class Mixer
    {
        public volatile Apu Source; public float Volume = .8f; double held; int primed; public readonly Band Band = new Band(); SongTap tap;
        sealed class Blip { public double F0, F1, Phase; public int T, Len; public float Vol; public int Delay; } readonly List<Blip> blips = new List<Blip>();
        volatile ISoundPart[] parts = new ISoundPart[0]; readonly short[] mono; readonly float[] mix, side; float modern, limit = 1, fx, own = 1; volatile int style;
        public Mixer(int block) { mono = new short[block]; mix = new float[block * 2]; side = new float[block]; }

        /// <summary>Another source for the 3D game. It is called for every block from now on and has to be silent itself when nothing is to be heard.</summary>
        public void Join(ISoundPart p) { lock (blips) { if (Array.IndexOf(parts, p) >= 0 || failed.Contains(p)) return; ISoundPart[] n = new ISoundPart[parts.Length + 1]; parts.CopyTo(n, 0); n[parts.Length] = p; parts = n; } }
        public void Leave(ISoundPart p) { lock (blips) { int i = Array.IndexOf(parts, p); if (i < 0) return; List<ISoundPart> n = new List<ISoundPart>(parts); n.RemoveAt(i); parts = n.ToArray(); } }

        readonly List<ISoundPart> failed = new List<ISoundPart>(); volatile bool noBand;       // what has broken stays silent for good; the game and the rest of its sound go on

        /// <summary>Which music from now on: 0 the cartridge's own, 1 ballpark, 2 broadcast. Called by the game thread as often as it likes.</summary>
        public void Music(Machine m, int which)
        {
            Prepare(which); if (which > 0 && (noBand || !ready[which])) which = 0; if (which == 0) { style = 0; if (tap != null) tap.Chip.Split = false; return; }
            if (tap == null || tap.Of != m) tap = new SongTap(m); m.Apu.Split = true; style = which;
        }
        /// <summary>Works out the drums of this soundtrack on a thread of its own and has all its code compiled: half a second that would else be missing at the start of the first game.</summary>
        public void Prepare(int which)
        {
            if (which < 1 || which > 2 || drums[which]) return; drums[which] = true; Thread t = new Thread(delegate() { Band.Prepare(which); App.Readied(typeof(Band), typeof(Organ), typeof(StringBass), typeof(PowerBass), typeof(Brass), typeof(Strings), typeof(Synth), typeof(Drums), typeof(Hall), typeof(Rotor), typeof(Glue), typeof(Svf), typeof(Saw), typeof(Dsp), typeof(Luck), typeof(Score), typeof(SongTap)); ready[which] = true; }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }
        readonly bool[] drums = new bool[3]; readonly bool[] ready = new bool[3]; public bool Ready(int which) { return ready[which]; }

        /// <summary>The sound was away for a while (another device): begin again as at the start.</summary>
        public void Late() { primed = 0; }
        /// <summary>The next block, stereo.</summary>
        public void Fill(short[] lr)
        {
            int n = mono.Length; Apu a = Source; float v = Volume; int want = style; SongTap t = tap; Array.Clear(mix, 0, mix.Length);
            if (a == null) primed = 0; else if (primed == 0 && a.Available > 1600) primed = 1; else if (primed == 1 && a.Available < 32) primed = 0;
            long at = a != null ? a.Made - a.Available : 0; int took = 0; float to = a == null ? modern : want > 0 && t != null && a == t.Chip ? 1 : 0, step = 1 / 480f;
            for (int i = 0; i < n; i++)
            {
                double s = held *= .999; side[i] = 0; if (modern != to) modern = to > modern ? Math.Min(to, modern + step) : Math.Max(to, modern - step);
                if (a != null && primed == 1 && a.Available > 0) { s = a.Buf[a.Tail]; if (modern > 0) { side[i] = Math.Abs((int)a.Rest[a.Tail]) * modern / 32768; s += (a.Rest[a.Tail] - s) * modern; } held = s; a.Tail = (a.Tail + 1) & 16383; took++; }
                mono[i] = (short)Math.Max(-32000, Math.Min(32000, s * v));
            }
            if (t != null) { Band.Tap = t; Band.Style = took > 0 && a == t.Chip ? want : 0; Band.At = a == t.Chip ? at : long.MinValue / 2; Band.Runs = a == t.Chip ? took : 0; if (!noBand) try { Band.Add(mix, n); } catch (Exception) { noBand = true; style = 0; Array.Clear(mix, 0, mix.Length); } }
            // An effect of the cartridge has the word: the band steps back by up to 4 dB as long as it sounds. Its drums and cymbals would cover the soft ones, which the chip's own thin music never did.
            for (int i = 0; i < n; i++) { fx += (side[i] - fx) * (side[i] > fx ? .006f : .00016f); float g = 1 - .37f * Math.Min(1, fx * 40); mix[i * 2] *= g; mix[i * 2 + 1] *= g; }
            ISoundPart[] p = parts; float own0 = own, own1 = 1; for (int i = 0; i < p.Length; i++) try { p[i].Add(mix, n); Announcer s = p[i] as Announcer; if (s != null && want == 0) own1 = 1 - s.Back; } catch (Exception) { lock (blips) failed.Add(p[i]); Leave(p[i]); } own = own1;       // the cartridge's own music steps back for the announcer as the band does
            lock (blips)
            {
                for (int k = blips.Count - 1; k >= 0; k--)
                {
                    Blip b = blips[k];
                    for (int i = 0; i < n && b.T < b.Len; i++) { if (b.Delay > 0) { b.Delay--; continue; } double u = (double)b.T / b.Len, f = b.F0 + (b.F1 - b.F0) * u; b.Phase += f / 48000; double sq = (b.Phase % 1) < .25 ? 1 : -1; mono[i] = (short)Math.Max(-32000, Math.Min(32000, mono[i] + sq * 5200 * b.Vol * v * (1 - u))); b.T++; }
                    if (b.T >= b.Len) blips.RemoveAt(k);
                }
            }
            // The limiter only ever turns down what the parts have made too loud together with the chip; it turns at once and comes back slowly. (1.5e-5 is half a step of 16 bits: what is softer than that is nothing.)
            bool alone = true; for (int i = 0; i < mix.Length; i++) if (mix[i] > 1.5e-5f || mix[i] < -1.5e-5f) { alone = false; break; } if (alone && limit >= 1 && own0 == 1 && own1 == 1) { for (int i = 0; i < n; i++) lr[i * 2] = lr[i * 2 + 1] = mono[i]; return; }
            for (int i = 0; i < n; i++)
            {
                float q = mono[i] * (own0 + (own1 - own0) * i / n), l = q + mix[i * 2] * 32768 * v, r = q + mix[i * 2 + 1] * 32768 * v, top = Math.Max(Math.Abs(l), Math.Abs(r)); limit = Math.Min(1, limit + (1.00001f - limit) * .0002f); if (top * limit > 29000) limit += (29000 / top - limit) * .3f; l *= limit; r *= limit;
                lr[i * 2] = (short)Math.Max(-32000, Math.Min(32000, l)); lr[i * 2 + 1] = (short)Math.Max(-32000, Math.Min(32000, r));
            }
        }
        public void Beep(double f0, double f1, int ms, float vol, int delayMs) { lock (blips) if (blips.Count < 12) blips.Add(new Blip { F0 = f0, F1 = f1, Len = ms * 48, Vol = vol, Delay = delayMs * 48 }); }
    }
}

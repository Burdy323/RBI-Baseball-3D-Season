using System;

namespace RbiSeason.App
{
    /// <summary>
    /// The drums and the clapping hands. Every stroke is worked out once at the start (vibrating skins and plates as sums of their own tones, wires, sticks
    /// and hands as shaped noise), in several slightly different versions, and only played back later. Set 0 is the ballpark's, set 1 the broadcast band's.
    /// </summary>
    sealed class Drums
    {
        public const int Kick = 0, Snare = 1, Soft = 2, Hat = 3, Open = 4, Crash = 5, Tom1 = 6, Tom2 = 7, Tom3 = 8, Clap = 9, Stick = 10, Ride = 11, Shake = 12, Kinds = 13; const int Takes = 4;
        sealed class Take { public float[] L, R; }
        readonly Take[][] kit = new Take[Kinds][]; readonly int[] turn = new int[Kinds]; Luck luck = new Luck(77);
        struct Hit { public Take T; public int At; public float L, R, Fade, Lose; public int Kind; } readonly Hit[] hits = new Hit[40]; int nextHit;

        static float[] New(double seconds) { return new float[(int)(seconds * 48000)]; }
        /// <summary>One tone of a struck body: slides from hz * (1 + slide) to hz and dies away.</summary>
        static void Tone(float[] o, double hz, double slide, double slideTime, double level, double fall, double phase, double at) { double p = phase; int from = (int)(at * 48000); for (int i = from; i < o.Length; i++) { double t = (i - from) / 48000.0, e = Math.Exp(-t / fall); if (e < 1e-4) break; o[i] += (float)(Math.Sin(p) * e * level * Math.Min(1, t * 2500)); p += 2 * Math.PI * hz * (1 + slide * Math.Exp(-t / slideTime)) / 48000; } }
        /// <summary>A burst of noise between two frequencies.</summary>
        static void Burst(float[] o, ref Luck k, double lo, double hi, double level, double rise, double fall, double at) { Svf h = new Svf(), l = new Svf(); h.Set((float)lo, .7f); l.Set((float)hi, .7f); int from = Math.Max(0, (int)(at * 48000)); for (int i = from; i < o.Length; i++) { double t = (i - from) / 48000.0, e = Math.Exp(-t / fall); if (e < 1e-4) break; o[i] += l.Low(h.High(k.Next())) * (float)(e * level * (rise > 0 ? 1 - Math.Exp(-t / rise) : 1)); } }
        /// <summary>A thin plate: many tones without a common root, high ones dying sooner.</summary>
        static void Plate(float[] o, ref Luck k, int tones, double lo, double hi, double level, double fallLo, double fallHi, double centre, double width, double rise)
        {
            for (int n = 0; n < tones; n++)
            {
                double u = (n + .5 + .95 * k.Next()) / tones, hz = lo * Math.Pow(hi / lo, u), away = Math.Log(hz / centre) / Math.Log(2) / width, a = level * Math.Exp(-away * away) * (.6 + .4 * k.Next()) / Math.Sqrt(tones), fall = fallLo * Math.Pow(fallHi / fallLo, u) * (1 + .25 * k.Next()), p = Math.PI * k.Next();
                double w = 2 * Math.PI * hz / 48000, c = 2 * Math.Cos(w), y1 = Math.Sin(p - w), y2 = Math.Sin(p - 2 * w), e = a, f = Math.Exp(-1 / (fall * 48000)); int end = Math.Min(o.Length, (int)(fall * 48000 * 8)); double r = rise > 0 ? 1 - Math.Exp(-1 / (rise * 48000)) : 1, on = rise > 0 ? 0 : 1;
                for (int i = 0; i < end; i++) { double y = c * y1 - y2; y2 = y1; y1 = y; e *= f; on += (1 - on) * r; o[i] += (float)(y * e * on); }
            }
        }
        static void Shape(float[] o, double drive, double level, double low) { Svf h = new Svf(); h.Set((float)low, .7f); for (int i = 0; i < o.Length; i++) o[i] = h.High(Dsp.Soft((float)(o[i] * drive))) * (float)(level / Dsp.Soft((float)drive)); int n = Math.Min(o.Length, 700); for (int i = 0; i < n; i++) o[o.Length - 1 - i] *= i / (float)n; }
        static float[] Mix(params float[][] p) { float[] o = new float[p[0].Length]; foreach (float[] q in p) for (int i = 0; i < o.Length && i < q.Length; i++) o[i] += q[i]; return o; }

        public Drums(int set)
        {
            bool big = set == 1; Luck k = new Luck((uint)(set * 1000 + 5));
            for (int kind = 0; kind < Kinds; kind++)
            {
                kit[kind] = new Take[kind == Crash ? 2 : Takes]; for (int v = 0; v < kit[kind].Length; v++)
                {
                    Take t = new Take(); kit[kind][v] = t; double j = 1 + .012 * k.Next(), g = 1 + .05 * k.Next(); float[] o;
                    switch (kind)
                    {
                        case Kick:
                            o = New(big ? .55 : .5); if (big) { Tone(o, 49 * j, 3.6, .017, 1, .19, 0, 0); Tone(o, 98 * j, .9, .02, .22, .06, 0, 0); Burst(o, ref k, 1800, 7000, .5, 0, .0035, 0); Tone(o, 3100, 0, 1, .16, .003, 0, 0); Shape(o, 2.1, .95 * g, 30); }
                            else { Tone(o, 54 * j, 1.7, .013, .9, .15, 0, 0); Tone(o, 104 * j, .3, .02, .3, .055, 1, 0); Tone(o, 171 * j, .1, .02, .1, .03, 2, 0); Burst(o, ref k, 700, 4200, .42, 0, .0045, 0); Shape(o, 1.5, .9 * g, 34); } break;
                        case Snare: case Soft:
                            {
                                double q = kind == Soft ? .5 : 1; o = New(big ? .55 : .42); Tone(o, (big ? 178 : 196) * j, .35, .012, .37 * q, big ? .1 : .075, 0, 0); Tone(o, (big ? 286 : 331) * j, .2, .01, .29 * q, big ? .07 : .05, .7, 0); Tone(o, 437 * j, .1, .01, .3 * q, .045, 2, 0); Tone(o, 633 * j, 0, 1, .25 * q, .036, 1, 0); Tone(o, 868 * j, 0, 1, .2 * q, .028, 2.4, 0);
                                Burst(o, ref k, 1500, kind == Soft ? 5000 : 7800, .8 * q, .0012, big ? .115 : .078, .0008); Burst(o, ref k, 420, 2600, .95 * q, .001, big ? .075 : .055, 0); Burst(o, ref k, 2600, 11000, .4 * q, 0, .03, 0); if (kind == Snare) Burst(o, ref k, 500, 4000, .7, 0, .006, 0); if (big) Burst(o, ref k, 900, 5200, .2, .004, .2, .006); Shape(o, big ? 1.9 : 1.35, .8 * g * q, 110); break;
                            }
                        case Hat: o = New(.16); Plate(o, ref k, 34, 3300, 14500, 1.1, .05, .022, 7600, 1.2, 0); Burst(o, ref k, 6000, 15000, .7, 0, big ? .026 : .032, 0); Burst(o, ref k, 3500, 9000, .3, 0, .004, 0); Shape(o, .8, .42 * g, 3000); break;
                        case Open: o = New(.62); Plate(o, ref k, 44, 2900, 14500, 1.5, .3, .13, 7600, 1.2, 0); Burst(o, ref k, 6500, 15000, .4, 0, .16, 0); Burst(o, ref k, 3500, 9000, .3, 0, .005, 0); Shape(o, .8, .42 * g, 2600); break;
                        case Ride: o = New(1.1); Plate(o, ref k, 46, 700, 12500, 1.1, .7, .18, 4200, 1.5, 0); Tone(o, 3370 * j, 0, 1, .34, .05, 0, 0); Burst(o, ref k, 5000, 12000, .3, 0, .006, 0); Shape(o, .7, .3 * g, 700); break;
                        case Shake: o = New(.12); Burst(o, ref k, 5200, 12500, .8, .012, .02, 0); Shape(o, .7, .3 * g, 3500); break;
                        case Tom1: case Tom2: case Tom3: { double f = (kind == Tom1 ? 168 : kind == Tom2 ? 124 : 88) * j * (big ? .94 : 1); o = New(.7); Tone(o, f, .4, .03, .9, big ? .2 : .16, 0, 0); Tone(o, f * 1.593, .2, .03, .28, .07, .5, 0); Tone(o, f * 2.13, .1, .02, .14, .045, 1, 0); Burst(o, ref k, 500, 4500, .5, 0, .007, 0); Burst(o, ref k, 250, 1800, .12, .002, .06, 0); Shape(o, 1.5, .8 * g, 55); break; }
                        case Stick: o = New(.09); Tone(o, 1720 * j, .05, .004, .7, .011, 0, 0); Tone(o, 2650 * j, 0, 1, .3, .007, 1, 0); Burst(o, ref k, 1500, 8000, .4, 0, .0025, 0); Shape(o, 1, .5 * g, 500); break;
                        case Crash:
                            {
                                float[] b = New(3); o = New(3); foreach (float[] c in new float[][] { o, b }) { Plate(c, ref k, 110, 320, 13500, 1.7, 1.15, .42, 4600, 1.7, .004); Burst(c, ref k, 4200, 14000, .5, .002, .4, 0); Burst(c, ref k, 1500, 9000, .5, 0, .012, 0); Shape(c, .9, .5, 330); } t.L = o; t.R = b; continue;
                            }
                        default:       // many pairs of hands, never quite together, spread over the stands
                            {
                                t.L = New(.5); t.R = New(.5); int people = big ? 12 : 22; for (int m = 0; m < people; m++)
                                {
                                    float[] c = New(.1); double hz = 1150 * Math.Pow(2, .55 * k.Next()), at = Math.Max(0, .014 + (big ? .006 : .0095) * k.Bell()); Svf f = new Svf(); f.Set((float)hz, 1.9f); Svf f2 = new Svf(); f2.Set((float)(hz * 2.3), 1.2f); Svf l = new Svf(); l.Set(4200, .7f); int n = (int)(at * 48000); double fall = .0045 + .0015 * k.Next();
                                    for (int i = n; i < c.Length; i++) { double u = (i - n) / 48000.0; float w = k.Next() * (float)(Math.Exp(-u / fall) + .07 * Math.Exp(-u / .024)); c[i] = l.Low(f.Band(w) + .3f * f2.Band(w)); }
                                    double pan = .5 + .42 * k.Next(), lv = (.75 + .25 * k.Next()) * 2.6 / Math.Sqrt(people); float pl = (float)(Math.Cos(pan * Math.PI / 2) * lv), pr = (float)(Math.Sin(pan * Math.PI / 2) * lv); int late = (int)(20 * k.Next()); for (int i = 0; i < c.Length; i++) { t.L[i] += c[i] * pl; int z = i + 20 + late; if (z < t.R.Length) t.R[z] += c[i] * pr; }
                                }
                                Burst(t.L, ref k, 800, 3200, .05, .004, .07, .016); Burst(t.R, ref k, 800, 3200, .05, .004, .07, .018); Shape(t.L, 1, .8, 450); Shape(t.R, 1, .8, 450); continue;
                            }
                    }
                    t.L = t.R = o;
                }
            }
            // everything to the same height, so that the arrangement alone decides how loud a stroke is
            for (int kind = 0; kind < Kinds; kind++) foreach (Take t in kit[kind]) { float top = 0; foreach (float x in t.L) top = Math.Max(top, Math.Abs(x)); foreach (float x in t.R) top = Math.Max(top, Math.Abs(x)); float f = 1 / Math.Max(.01f, top); for (int i = 0; i < t.L.Length; i++) t.L[i] *= f; if (t.R != t.L) for (int i = 0; i < t.R.Length; i++) t.R[i] *= f; }
        }

        //                                  kick snare soft  hat  open crash toms                clap stick ride shaker
        static readonly float[] pan = { 0, .02f, .02f, .3f, .3f, -.22f, .32f, -.02f, -.38f, 0, .1f, -.42f, -.35f };
        /// <summary>A stroke, 0 to 1. A closed hat shuts the open one.</summary>
        public void Play(int kind, float level)
        {
            if (kind == Hat || kind == Open) for (int i = 0; i < hits.Length; i++) if (hits[i].T != null && hits[i].Kind == Open) hits[i].Lose = Dsp.Fall(.012);
            int n = kit[kind].Length, v = turn[kind] = (turn[kind] + 1 + (luck.Next() > .3f && n > 2 ? 1 : 0)) % n; int at = -1; for (int i = 0; i < hits.Length; i++) if (hits[i].T == null) { at = i; break; } if (at < 0) { at = nextHit; nextHit = (nextHit + 1) % hits.Length; }
            float p = pan[kind] * .5f + .5f; hits[at].T = kit[kind][v]; hits[at].Kind = kind; hits[at].At = 0; hits[at].Fade = 1; hits[at].Lose = 1; hits[at].L = level * (float)Math.Cos(p * Math.PI / 2) * 1.414f; hits[at].R = level * (float)Math.Sin(p * Math.PI / 2) * 1.414f;
        }
        /// <summary>All strokes die away quickly, cymbals as if held by the hand.</summary>
        public void Damp(double seconds) { for (int i = 0; i < hits.Length; i++) if (hits[i].T != null) hits[i].Lose = Dsp.Fall(seconds); }
        public bool Busy { get { for (int i = 0; i < hits.Length; i++) if (hits[i].T != null) return true; return false; } }
        /// <summary>Adds the strokes; the kick alone goes to its own bus (it stays out of the room), room gets what the hall shall hear.</summary>
        public void Run(float[] l, float[] r, float[] roomL, float[] roomR, int n, float room)
        {
            for (int h = 0; h < hits.Length; h++)
            {
                Take t = hits[h].T; if (t == null) continue; int m = Math.Min(n, t.L.Length - hits[h].At), a = hits[h].At; float f = hits[h].Fade, k = hits[h].Lose, gl = hits[h].L, gr = hits[h].R, send = hits[h].Kind == Kick ? room * .12f : hits[h].Kind == Clap ? room * 1.6f : hits[h].Kind == Hat || hits[h].Kind == Shake ? room * .3f : room;
                for (int s = 0; s < m; s++) { float x = t.L[a + s] * gl * f, y = t.R[a + s] * gr * f; l[s] += x; r[s] += y; roomL[s] += x * send; roomR[s] += y * send; f *= k; }
                hits[h].Fade = f; hits[h].At = a + m; if (hits[h].At >= t.L.Length || f < 1e-4f) hits[h].T = null;
            }
        }
    }
}

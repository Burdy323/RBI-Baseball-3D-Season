using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>
    /// What flies out of the stands at a home run: paper from poppers, streamers that unroll over the front rows, the lightning of cameras. Every piece knows only when and where it was thrown;
    /// its place follows from its age, so a pause holds it in the air.
    /// </summary>
    sealed partial class Fx
    {
        struct Scrap { public int Born, Life, Rgb, Kind; public Vec P, V; public float Turn, Size; }      // Kind: 0 paper, 1 streamer, 2 camera
        const int ScrapMost = 460, Links = 32; readonly Scrap[] scraps = new Scrap[ScrapMost]; int scrapCount; readonly Random crowdRnd = new Random(23);
        double C(double a, double b) { return a + (b - a) * crowdRnd.NextDouble(); }

        /// <summary>After every console frame. on: the field view of a home run is shown; gone: another view is shown, nothing flies there; party: how wild the stands are (0..1), since how many frames; a, b: colours of the club that hit it.</summary>
        public void Celebrate(bool on, bool gone, bool seenNow, float party, int since, int a, int b, Lens lens)
        {
            int k = 0; for (int i = 0; i < scrapCount; i++) if (now - scraps[i].Born < scraps[i].Life) scraps[k++] = scraps[i]; scrapCount = gone ? 0 : k; if (!on || lens == null) return; if (!seenNow || party < .25f) return;
            a = Crowd.Cloth(a); b = Crowd.Cloth(b); int[] rgb = { a, b, 0xF7F4EA, a, b, 0xF2C53A }; double mid = lens.Focus.X; Vec p;
            // poppers: a first salvo, then one here and there
            if (since < 60 ? since % 4 == 0 : since < 380 && since % 11 == 0) if (Crowd.Seat(mid + C(-115, 115), C(.05, .9), out p)) for (int i = 0; i < 15; i++) Throw(0, p, new Vec(C(-15, 15), C(26, 52), C(-14, 6)), rgb[crowdRnd.Next(6)], C(.42, .74), (int)C(130, 230));
            if (since > 14 && (since < 70 ? since % 6 == 0 : since < 360 && since % 19 == 0)) if (Crowd.Seat(mid + C(-115, 115), C(.0, .6), out p)) Throw(1, p, new Vec(C(-24, 24), C(38, 58), C(-34, -12)), rgb[crowdRnd.Next(6)], .34, (int)C(120, 170));
            if (since % 3 == 0 && crowdRnd.NextDouble() < .85) if (Crowd.Seat(mid + C(-130, 130), C(0, 1), out p)) Throw(2, p + new Vec(0, 1.2, 0), new Vec(), 0xFFFFFF, C(1.5, 2.4), 7);
        }
        void Throw(int kind, Vec p, Vec v, int rgb, double size, int life) { if (scrapCount >= ScrapMost) return; Scrap s = new Scrap(); s.Kind = kind; s.Born = now; s.P = p; s.V = v; s.Rgb = rgb; s.Size = (float)size; s.Life = life; s.Turn = (float)C(0, 6.28); scraps[scrapCount++] = s; }

        /// <summary>Where a piece is so many seconds after the throw: the air soon takes its speed, then it sinks.</summary>
        static Vec Flight(ref Scrap s, double t) { double drag = s.Kind == 1 ? 1.5 : 1.9, way = (1 - Math.Exp(-drag * t)) / drag, sink = s.Kind == 1 ? 9 : 7.5; return s.P + s.V * way + new Vec(0, -sink * (t - way), 0); }

        void Scraps(Shot shot)
        {
            for (int i = 0; i < scrapCount; i++)
            {
                Scrap s = scraps[i]; double age = (now - s.Born) / 60.0, left = Math.Min(1, (s.Life - (now - s.Born)) / 25.0); Puff q = new Puff(); q.R = (s.Rgb >> 16 & 255) / 255f; q.G = (s.Rgb >> 8 & 255) / 255f; q.B = (s.Rgb & 255) / 255f;
                if (s.Kind == 2) { q.At = s.P; q.Kind = 3; q.Add = .6f; q.Turn = s.Turn; q.Size = s.Size * (now - s.Born < 2 ? 1.25f : 1); q.A = (float)Math.Max(0, 1 - (now - s.Born) / 7.0); shot.Puffs.Add(q); q.Kind = 0; q.Size *= 1.5f; q.A *= .5f; shot.Puffs.Add(q); continue; }
                q.Kind = 5; q.A = (float)left; if (s.Kind == 0) { Vec p = Flight(ref s, age); double loose = Math.Min(1, age * 1.2); q.At = p + new Vec(Math.Sin(age * 3.1 + s.Turn) * 1.6 * loose, 0, Math.Cos(age * 2.7 + s.Turn * 2) * 1.2 * loose); q.Turn = s.Turn + (float)(age * 2.4 * (i % 2 == 0 ? 1 : -1)); q.Size = s.Size * (float)(.35 + .65 * Math.Abs(Math.Cos(age * 8 + s.Turn * 3))); shot.Puffs.Add(q); continue; }
                q.Kind = 2; double t = age; for (int n = 0; n < Links && t >= 0; n++) { Vec p = Flight(ref s, t); double w = n * .42 + s.Turn - age * 5, r = .75 * Math.Min(1, n / 9.0); q.At = p + new Vec(Math.Sin(w) * r, Math.Cos(w) * r * .4, 0); q.Size = s.Size * (1 - n * .010f); shot.Puffs.Add(q); t -= .40 / (s.V.Length * Math.Exp(-1.5 * t) + 9); }
            }
        }
    }
}

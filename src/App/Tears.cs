using System;
using System.Collections.Generic;

namespace RbiSeason.App
{
    /// <summary>
    /// The tears of a man who is out and runs back to the bench: big cartoon drops that spring from both eyes, fly off behind him and splash on the ground.
    /// The cartridge shows two drops behind his head in every other picture (two frames with, two without); here new ones are born in exactly those frames.
    /// Fx calls Step once per console frame, so a pause freezes them; the same frames give the same drops.
    /// </summary>
    sealed class Tears
    {
        struct Drop { public Vec P, V, Go; public float R; public int Age; }       // Go: what it has of his own speed
        struct Wet { public Vec P; public float R; public int Age; }
        const int Most = 220; const double Dt = 1 / 60.0, Pull = 82, Floor = .26; const int Dry = 15;
        readonly Drop[] drops = new Drop[Most]; readonly Wet[] wets = new Wet[Most]; int many, wet; readonly Random rnd = new Random(11); readonly Dictionary<int, Man> last = new Dictionary<int, Man>();

        double R(double a, double b) { return a + (b - a) * rnd.NextDouble(); }
        public int Count { get { return many; } }
        public void Clear() { many = wet = 0; last.Clear(); }

        /// <summary>One console frame. born: this frame will be on the screen, new tears may be made.</summary>
        public void Step(List<Man> men, bool born)
        {
            int k = 0; for (int i = 0; i < wet; i++) if (++wets[i].Age < Dry) wets[k++] = wets[i]; wet = k; k = 0;
            for (int i = 0; i < many; i++)
            {
                Drop d = drops[i]; d.Age++; d.V.Y -= (float)(Pull * Dt); d.P = d.P + d.V * Dt;
                if (d.P.Y > Floor) { drops[k++] = d; continue; } if (wet < Most) { Wet w = new Wet(); w.P = new Vec(d.P.X, Floor, d.P.Z); w.R = d.R; wets[wet++] = w; }
            }
            many = k; if (!born) { last.Clear(); return; }
            foreach (Man a in men)
            {
                if (a.Cry <= 0) { last.Remove(a.Obj); continue; } Man b; last.TryGetValue(a.Obj, out b); last[a.Obj] = a; if (b == null || a.Tick == b.Tick || !a.Sob) continue; Vec go = (a.At - b.At) * (60.0 / Math.Max(1, a.Tick - b.Tick)); if (go.Length > 200) continue;
                // the jets go more across the picture than along it, so that both are seen
                float[] y = Mat.Yaw(a.Yaw); Vec right = Mat.Dir(y, new Vec(1, 0, 0)), back = Mat.Dir(y, new Vec(0, 0, -1)); right = (right + new Vec(right.X * 1.6, 0, 0)).Unit; double s = a.Scale / 1.5; for (int side = -1; side <= 1; side += 2)
                {
                    if (many >= Most) break; Drop d = new Drop(); bool big = !b.Sob; d.R = (float)((big ? R(.56, .70) : R(.30, .42)) * s * (.45 + .55 * a.Cry)); d.Go = new Vec(go.X, 0, go.Z) * .84; d.V = d.Go + right * (side * R(11, 15) * s) + back * (R(0, 3) * s) + new Vec(0, R(12, 16) * s * (.55 + .7 * a.Cry), 0); if (d.Go.X * right.X * side > 0) d.V.X += d.Go.X * .30f * Math.Abs(right.X); d.P = Body.EyeAt(a, side > 0); drops[many++] = d;
                }
            }
        }

        static void Spot(List<Puff> to, Vec at, double r, int rgb, double a, int kind, bool flat) { Puff q = new Puff(); q.At = at; q.Size = (float)r; q.R = (rgb >> 16 & 255) / 255f; q.G = (rgb >> 8 & 255) / 255f; q.B = (rgb & 255) / 255f; q.A = (float)a; q.Kind = kind; q.Flat = flat; to.Add(q); }
        /// <summary>Puts them into a picture: a drop is a round head with a tail that points back along its flight, dark blue at the edge, light inside, with a white shine.</summary>
        public void Add(Shot s)
        {
            for (int i = 0; i < wet; i++) { double t = wets[i].Age / (double)Dry; double r = wets[i].R; Vec p = wets[i].P; Spot(s.Puffs, p, r * (.9 + 1.8 * t), 0xDDF3FF, .95 * (1 - t), 4, true); if (r > .5) for (int k = -1; k <= 1; k += 2) { Vec q = p + new Vec(k * r * 3.0 * t, r * 9 * t * (1 - t), 0); Spot(s.Puffs, q, r * .34, 0x2B78C8, .8, 6, false); Spot(s.Puffs, q, r * .25, 0xD8F2FF, 1, 6, false); } }
            for (int i = 0; i < many; i++)
            {
                Drop d = drops[i]; double r = d.R * Math.Min(1, .30 + d.Age * .14); Vec tail = (d.Go * .55 - d.V).Unit * (r * 1.9);
                for (int k = 0; k < 2; k++) for (int j = 4; j >= 0; j--) { double t = j * .25, w = r * Math.Pow(1 - t * .96, .8); Spot(s.Puffs, d.P + tail * t, k == 0 ? w + r * .20 : w * .86, k == 0 ? 0x2B78C8 : 0xBFE8FF, 1, 6, false); }
                Spot(s.Puffs, d.P + new Vec(-r * .24, r * .28, 0), r * .42, 0xFFFFFF, 1, 6, false);
            }
        }
    }
}

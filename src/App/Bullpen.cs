using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>The relievers in the bullpens: real players in their club's full uniform. In Fenway one of each club sits on the bench and one stands on the mound with his glove on; in the other parks three sit on each bench. They only wait; no home run gets them on their feet.</summary>
    sealed class Bullpen
    {
        static readonly Pose Sits = Poses.Of(null, "hip 0 1.0 -.25 h 0 3 0 c 0 9 0 head 0 -10 0 arm 1.2 hl -.78 1.42 1.12 hr .78 1.42 1.12 el -1 .1 -.2 er 1 .1 -.2 fl -.74 -.56 .62 -14 0 fr .74 -.56 .62 14 0 kl -.25 .7 1 kr .25 .7 1");
        readonly List<Man> men = new List<Man>(); readonly List<int> places = new List<int>(); object park; int turn = -1;
        /// <summary>Sets everybody in his place when another park is played in. model: null in Fenway.</summary>
        public void Place(object where, ParkModel model)
        {
            if (where == park) return; park = where; turn = -1; men.Clear(); places.Clear();
            if (model == null) for (int i = 0; i < 4; i++) { Vec look, at = FenwayPark.PenAt(i / 2, i % 2, out look); Put(at + new Vec(0, i % 2 == 1 ? 0 : .78, 0), look, i / 2, i % 2, i % 2 == 1); }
            else foreach (ParkModel.PenSeat q in model.PenSeats) Put(q.At, q.Look, q.Side, q.Place, false);
        }
        void Put(Vec at, Vec look, int side, int place, bool stands) { Man a = new Man(); a.Kind = SpriteKind.Fielder; a.Obj = -2 - men.Count; a.Sub = men.Count; a.Team = side; a.Glove = stands; a.Worn = new Worn(); a.At = at; a.Yaw = Math.Atan2(look.X, look.Z) * 180 / Math.PI; men.Add(a); places.Add(place); }
        public void Name(Roll r) { if (turn == r.Turn) return; turn = r.Turn; for (int i = 0; i < men.Count; i++) men[i].Who = r.Pen(men[i].Team, places[i]); }       // whose name and number they wear
        /// <summary>big: size of the men in this picture, as that of the players. now: console frames.</summary>
        public void Add(Body body, Shot s, GameState g, double big, int now)
        {
            double x, y; for (int i = 0; i < men.Count; i++)
            {
                Man a = men[i]; if (!Sight.ToScreen(s.Lens, a.At, 1, 1, out x, out y) || x < -.06 || x > 1.06 || y < -.06 || y > 1.12) continue; int c = a.Team; bool sits = !a.Glove; Pose p = (sits ? Sits : Poses.Stand).Clone(); double t = Math.Sin(now * .031 + i * 1.9), b = Math.Sin(now * .067 + i), look = Math.Sin(now * .011 + i * 2.3);
                p.ChestPitch += b * (sits ? .8 : 1.1); p.HeadYaw += look * look * look * 20 + t * 2; p.Eyes = (now + i * 53) % 210 < 6 ? 0 : 1; if (!sits) { p.Hip.X += (float)(t * .06); p.HipRoll += t * 1.2; p.ChestRoll -= t * 1.1; } a.Scale = big; a.Pose = p; a.Tick = now; int from = s.Actors.Count; body.Add(s, a, g.Rgb1[c], Ppu.Rgb[RbiSeason.Game.Uniform.Skin], g.Rgb2[c]); Emblems.Wear(s, from, g, c);
            }
        }
    }
}

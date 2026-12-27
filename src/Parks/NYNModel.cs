using System;
using System.Collections.Generic;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Shea Stadium, New York, 1986: a tall round horseshoe of four steep decks, each in its own colour, that stops at the orange foul poles; the outfield is open, with the giant board, the apple in its top hat, the video screen, a huge car park and the jets from the airport.</summary>
    sealed class NYNModel : OpenModel
    {
        const int Blue = 0x1F459C, Orange = 0xF0782A, Loge = 0x2C62BE, Green = 0x2F9150, Red = 0xCB3A33, Cream = 0xECEBE3, Deep = 0x1C3A80, Night = 0x161C26, Lamp0 = 0xFFC65A;
        public NYNModel(Render r) : base(r) { }
        Model apple, jet; Vec hat; double rise;

        protected override void Build()
        {
            // a clear day with a big sky; nothing but asphalt outside
            Weather(Day.Clear); Clouds = .42; HazeThick = .20; Land = 0x74787C; Mower = Mow.Chequer; MowWide = 21; Track = 0xA9693F;

            // the plain deep blue fence with white numbers all round; clear panels in front of both bullpens
            Wall(-60, 60, White, Of(Stuff.Boards, Blue)); foreach (int s in new int[] { -1, 1 }) Wall(s < 0 ? -42.5 : 37.4, s < 0 ? -37.4 : 42.5, White, Of(Stuff.Boards, Blue, 2.6), Of(Stuff.Panes, 0xC9DCE6)); FoulWall(White, Of(Stuff.Boards, Blue));
            foreach (int s in new int[] { -1, 1 }) { Sign(s * 43.8, 2.3, 4, "338", White); Sign(s * 34.6, 2.3, 4, "358", White); Sign(s * 28, 2.3, 4, "371", White); Sign(s * 13.6, 2.3, 4, "396", White); } Sign(0, 2.3, 4, "410", White);
            Sign(-9.6, 2.6, 3.4, "37", Blue, White); Sign(-7.2, 2.6, 3.4, "14", Blue, White); Poles(Orange, 86, true); Dugouts(Blue, Cream, 0x1B2430);

            // bullpens behind the fence, grass strip and a low wire fence before the car park
            Coat wood = Of(Stuff.Boards, Blue); Pens(-45, -30, 1, wood, White); Pens(36, 45, 2, wood, White); Bank(Walls, -30, 36, .6, .1, 19, .3, 0x4F8F3C, 81); WallAt(Walls, -30, 36, 19.6, 0, 7, -1, Of(Stuff.Fence, 0xC8CECF));

            // four decks, four colours: orange, blue, green, red
            Edge low = FoulSeats(45, new Tier { Rows = 14, Seats = new int[] { Orange }, People = .42, Shell = -1 }); Line ring = Horseshoe(17);
            Tier t1 = new Tier { Rows = 6, Rise = 1.7, Seats = new int[] { Loge }, People = .38, Face = Cream, Shell = -1 }, t2 = new Tier { Rows = 8, Rise = 1.9, Seats = new int[] { Green }, People = .36, Face = Cream, Shell = -1 }, t3 = new Tier { Rows = 17, Rise = 2.3, Seats = new int[] { Red }, People = .34, Face = Cream, Shell = 0x3E68AE, ShellOf = Stuff.Cast, BackRgb = Cream };
            Tier[] decks = { t1, t2, t3 }; int[] bands = { Loge, Green, Red }; double[] at = { 30, 0, 0 }, up = { low.Y + 11, 0, 0 }; Edge rim = new Edge(38, low.Y); for (int i = 0; i < 3; i++) { at[i] = rim.D - 8; up[i] = rim.Y + 11; rim = Deck(i == 2 ? Horseshoe(17) : ring, 1, 359, at[i], up[i], decks[i]); Band(ring, 1, 359, at[i], up[i], 4, bands[i], Cream, null); } Columns(ring, decks, at, up); LampRow(ring, 1, 359, rim.D + .8, rim.Y + 2.5, 52, 9, 2, 1.5); Doors(Horseshoe(17), 1, 359, rim.D + 1.2, low.Y + 1.5, 27, 13, 8, 0x16285A, 0x6F92CC, Orange); Outer(Horseshoe(17), 1, 359, rim.D, rim.Y, 3, 30, 21, 7, 0x24427F, 0x7C9BCB, 20, 42, 64, 86);

            // left: low metal bleachers behind the visitors' pen; the colour video screen on posts
            Deck(Walls, -42, -31, PenBack + 5, 7, new Tier { Rows = 11, Kind = Sit.Benches, Seats = new int[] { 0xAFC0CC }, People = .55, Ground = true, Face = 0x8FA0AA, Shell = 0x8FA0AA, ShellOf = Stuff.Metal });
            // the giant board first: it is the one between the innings
            Giant(Beyond(24.2, 46, 59)); Vec v = Beyond(-23.5, 44, 52), n = Home(v); Still.Ink(Night, 55); Slab(Still, v - n * 2.4, RightOf(n) * 25, Up * 13.4, n * 2.2); Live(v, n, 44, -1); Legs(v - n * 2.4, n, 36, 0, 39, 3, .9, 0xD9DDDD);

            // black batter's eye, and the apple in the top hat beside it
            Vec e = Beyond(-.6, 29, 0); Plate(Still, e, Home(e), 2, 0x1D252B, 87, Box(-31, 0, 31, 31)); Plate(Still, e + Home(e) * .1, Home(e), 2.2, White, 47, Box(-31.8, 30.9, 31.8, 32)); hat = Beyond(8.6, 15, 0); Hat(hat);

            // the open gap: flags, light towers, and beyond the cars workshops, trees and a thin spire
            Fly(Beyond(-10.4, 33, 0), 66, 18, Flag.Stars); Fly(Beyond(-12.7, 33, 0), 56, 13, Flag.Home); Fly(Beyond(-8.1, 33, 0), 56, 13, Flag.Plain, Orange, Loge);
            Tower(Beyond(-15.8, 58, 0), 122, 6, 6, Mast.Lattice, 0x6F9AD4, 9); Tower(Beyond(38, 74, 0), 122, 6, 6, Mast.Lattice, 0x6F9AD4, 9);
            Func<Vec, bool> clear = delegate(Vec p) { double a = Math.Atan2(p.X, p.Z) * 180 / Math.PI, b = Behind0(p); return b > (a > 12 && a < 35.5 ? 62 : a < -30 && a > -44 ? 74 : a < -6 && a > -14 ? 44 : 34) && (Math.Abs(a) < 44 && b < 400 || b > 0) && (p - Beyond(-15.8, 58, 0)).Length > 13 && (p - Beyond(38, 74, 0)).Length > 13 && !(a < -18 && a > -29 && b < 56) && !(Math.Abs(a + .6) < 7.5 && b < 74); };
            Lot(-520, 232, 520, 760, .62, 0x74787C, -.3, clear); LensBack = 4.3; LensRight = -8; LensHigh = 20;
            House(At(-13, 830, 0), 90, 50, 30, Front.Plain, 0x5D86BE, Top.Flat, 0x8D959A); House(At(-5.5, 840, 0), 64, 40, 36, Front.Brick, 0xA8674F, Top.Flat, 0x7C7F80); Factory(At(7, 850, 0), 110, 50, 24, 0xB07A5E, 1, 74); Town(-56, 56, 560, 690, new Homes { Share = .55, Gap = 10, High0 = 18, High1 = 30, Street = 62 }); Spire(At(-9.5, 900, 0), 250);
            Trees(-70, 70, 470, 545, 150, 8, Leaf.Round); Trees(60, 300, 330, 560, 170, 8, Leaf.Round);
            foreach (int s in new int[] { -1, 1 }) Lot(s < 0 ? -760 : 330, -330, s < 0 ? -330 : 760, 225, .5, 0x74787C, -.3, delegate(Vec p) { return true; });
            Shape g = new Shape(); Apple(g); apple = g.Done(); g = new Shape(); Jet(g); jet = g.Done();
        }

        /// <summary>The line of the upper decks: along the foul walls, bowed outwards, and a little way round both poles.</summary>
        Line Horseshoe(double bow)
        {
            List<Vec> p = new List<Vec>(); const int N = 9; foreach (int s in new int[] { 1, -1 }) for (int j = 0; j <= N + 2; j++) { int k = s > 0 ? N + 2 - j : j; Vec q; if (k > N) q = Side(s, 1) + (SideWay(s) - SideBack(s) * (.16 * (k - N))) * (11.0 * (k - N)); else { double t = k / (double)N; q = Side(s, t) + SideBack(s) * (bow * Math.Pow(Math.Sin(Math.PI * Math.Min(1, t + .0)), .8)); } p.Add(q); if (s > 0 && k == 0) p.Add(new Vec(0, 0, SideZ)); } return Through(p.ToArray());
        }

        /// <summary>Concrete columns that carry the decks at both open ends.</summary>
        void Columns(Line ring, Tier[] deck, double[] at, double[] up)
        {
            int[] k = { 0, 1, 2, 2 }; double[] d = { at[1] - 3, at[2] - 3, at[2] + 16, at[2] + 45 }; foreach (bool last in new bool[] { false, true }) { int n = ring.P.Count; Vec w = (ring.At(last ? n - 2 : 1, 60) - ring.At(last ? n - 1 : 0, 60)).Unit * 1.6; for (int i = 0; i < d.Length; i++) { Vec p = End(ring, last, d[i], 0) + w; Still.Ink(Cream, 47); Beam(Still, p, p + Up * (up[k[i]] + (d[i] - at[k[i]]) / 3.3 * deck[k[i]].Rise - 2.2), .95, 8); } }
        }

        /// <summary>The scoreboard of 1964: a dark blue box 130 feet wide with both line-ups in lamps left and right of the game, other games below and a plain panel with a clock on top.</summary>
        void Giant(Vec m)
        {
            Vec n = Home(m), x = RightOf(n); Vec b = m - n * .6; Plate(Still, b, n, 5, Deep, 87, Box(-66, -35, 66, 35)); Plate(Still, b + n * .1, n, 5.2, White, 47, Box(-67, 34.9, 67, 36.2)); Plate(Still, b, n, 5, Loge, 87, Box(-13, 36, 13, 60)); Clock(m + Up * 48, 8.4, White, Night); Legs(b - n * 2.5, n, 118, 0, m.Y - 35, 6, 1.1, White);
            Still.Ink(Night, 55); foreach (int s in new int[] { -1, 1 }) Slab(Still, m + x * (s * 48.6) - n * .4, x * 15.6, Up * 32.4, n * .5); Slab(Still, m + Up * 14.6 - n * .4, x * 31.4, Up * 17.8, n * .5); Slab(Still, m - Up * 18.6 - n * .4, x * 31.4, Up * 13.8, n * .5);
            Live(m + Up * 14.6 + n * .3, n, 60, Lamp0);
            LampBoard(m - Up * 18.6 + n * .3, 59, 25, "OTHER GAMES\nCHN 3|LAN 2|SLN 0\nPIT 1|SDN 2|PHI 5", Lamp0, 0, 0, -1, 0, 0, n); LampBoard(m - x * 48.6 + n * .3, 30, 62, "~VISITORS|AVG\n1 LF|20|.273\n2 2B|6|.288\n3 1B|24|.301\n4 RF|8|.296\n5 3B|11|.267\n6 CF|33|.254\n7 SS|2|.231\n8 C|15|.240", Lamp0, 0, 0, -1, 0, 0, n); LampBoard(m + x * 48.6 + n * .3, 30, 62, "~NEW YORK|AVG\n1 CF|4|.295\n2 2B|6|.320\n3 1B|17|.310\n4 C|8|.255\n5 RF|18|.259\n6 LF|25|.277\n7 3B|20|.298\n8 SS|3|.218", Lamp0, 0, 0, -1, 0, 0, n);
        }

        /// <summary>A black top hat, 10 feet high, standing on its crown; the apple comes out of it.</summary>
        void Hat(Vec p)
        {
            Still.Ink(0x20262C, 47); Drum(Still, p, 0, 11, 5.2, 5.9, 20); Drum(Still, p, 10.6, 11.4, 9.2, 9.2, 24); Still.Ink(Red, 47); Drum(Still, p, 8.6, 10.6, 6.0, 6.02, 20);
        }
        static void Apple(Shape g)
        {
            g.Ink(0xD8322C, 47); g.Ball(new Vec(-1.1, 0, 0), 4.2, 4.5, 4.4, 9); g.Ball(new Vec(1.1, 0, 0), 4.2, 4.5, 4.4, 9); g.Ink(0x6B4326, 47); g.Tube(new Vec[] { new Vec(0, 3.6, 0), new Vec(.2, 5.4, 0), new Vec(.9, 6.8, 0) }, new double[] { .5, .38, .42 }, 7); g.Ink(0x3F9A3C, 47); g.Ball(new Vec(2.5, 6, 0), 1.9, .75, 1.1, 6);
        }
        /// <summary>A thin white needle with rings, far beyond centre field.</summary>
        void Spire(Vec p, double high) { Far.Ink(0xF1F1EB, 47); Drum(Far, p, 0, high * .3, 5, 3.2, 8); Drum(Far, p, high * .3, high * .34, 7, 7, 10); Drum(Far, p, high * .34, high * .66, 2.4, 1.4, 8); Drum(Far, p, high * .66, high, 1.1, .3, 7); }
        /// <summary>A passenger jet, nose towards +z, 120 feet long.</summary>
        static void Jet(Shape g)
        {
            g.Ink(0xF3F4F2, 47); g.Tube(new Vec[] { new Vec(0, 1.4, -62), new Vec(0, .6, -40), new Vec(0, 0, -20), new Vec(0, 0, 44), new Vec(0, -.6, 55), new Vec(0, -1.2, 60) }, new double[] { .5, 4, 6.4, 6.4, 4.4, .5 }, 14); g.Ink(0x2F62B0, 47); foreach (int s in new int[] { -1, 1 }) { Slab(g, new Vec(s * 6.1, .8, 8), new Vec(.5, 0, 0), Up * .8, new Vec(0, 0, 44)); g.Ink(0xD5DADC, 47); Vec a = new Vec(s * 5, -2, 14), b = new Vec(s * 5, -2, -8), c = new Vec(s * 56, 1.4, -22), d = new Vec(s * 56, 1.4, -14); foreach (int k in new int[] { -1, 1 }) g.Quad(a + Up * (k * .8), b + Up * (k * .8), c + Up * (k * .3), d + Up * (k * .3), Up * k); g.Quad(a - Up * .8, a + Up * .8, d + Up * .3, d - Up * .3, new Vec(0, 0, 1)); a = new Vec(s * 2, 2, -46); b = new Vec(s * 2, 2, -58); c = new Vec(s * 20, 3.4, -65); d = new Vec(s * 20, 3.4, -59); foreach (int k in new int[] { -1, 1 }) g.Quad(a + Up * (k * .5), b + Up * (k * .5), c + Up * (k * .2), d + Up * (k * .2), Up * k); g.Ink(0x9AA6AE, 47); g.Tube(new Vec[] { new Vec(s * 20, -4, 4), new Vec(s * 20, -4, 16), new Vec(s * 20, -4, 17) }, new double[] { 2.2, 2.9, 2.2 }, 10); g.Ink(0x2F62B0, 47); }
            g.Ink(0xD8322C, 47); Vec p = new Vec(0, 4, -40), q = new Vec(0, 4, -58), t = new Vec(0, 25, -66), w = new Vec(0, 25, -57); foreach (int k in new int[] { -1, 1 }) { Vec o = new Vec(k * .5, 0, 0); g.Quad(p + o, q + o, t + o * .4, w + o * .4, new Vec(k, 0, 0)); }
        }

        /// <summary>The apple comes up when the home club hits one out; every half minute a jet crosses low over the car park.</summary>
        public override void Add(Shot s, GameState g)
        {
            base.Add(s, g); Lens l = s.Lens; if (apple == null || l.Parallel || l.Reach < 50) return; double want = g.Party > .05f && g.PartyClub == 1 ? 1 : 0; rise += Math.Max(-.02, Math.Min(.03, want - rise)); Show(s, apple, hat + Up * (10.6 + 8.6 * rise * rise * (3 - 2 * rise)), 180, 1);
            double t = r.Time % 48 / 30; if (t < 1 && l.Look.Unit.Y > -.3f) Show(s, jet, new Vec(-900 + 1900 * t, 205 + 150 * t, 860 - 120 * t), 94, 1);
        }
    }
}

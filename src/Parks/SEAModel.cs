using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Kingdome, Seattle, 1986: a vault of ribbed grey concrete with loudspeakers on wires; bright blue walls, in right field twice as high as the rest; the third deck with the standings on its red front is missing over left field, where the long black board with the colour screen stands; behind the fence in left-centre lies a little yellow ship.</summary>
    sealed class SEAModel : HallModel
    {
        const int Wall0 = 0x3D7DCE, Navy = 0x1E2F55, Seat = 0x7A3B36, Seat2 = 0x8A463D, Bench = 0x7D5138, Yel = 0xF3CF45, Grey = 0xB4B5B1, Red = 0xC23B30, Amber = 0xFFB13B;
        const double Eye = 8, Ship0 = -17.8, Third0 = 9, Third1 = -47;        // the navy panel; the ship's berth; the third deck begins right of centre, runs behind home and ends at the left field pole
        public SEAModel(Render r) : base(r) { }

        protected override void Stand()
        {
            Carpet(0x4A8E52, 0x559B5C, 0x9A5540); Seam = 0x41804A; TrackWide = 11; Dirt0 = 0xA06A48;

            // bright blue walls with a yellow line on top; white pennants, all alike, in left field
            Wall(-60, 60, Yel, Of(Stuff.Boards, Wall0)); FoulWall(Pale, Of(Stuff.Pads, 0x2B5DA3));
            Sign(-43.4, 2, 4.8, "316", White); Sign(-24, 2, 4.8, "357", White); Sign(0, 2, 4.8, "405", White); Sign(24, 4, 6.4, "357", White); Sign(43, 4, 6.4, "316", White); foreach (double a in new double[] { -40.2, -37, -33.8, -28.2, -20.8, -18, -15.4 }) Pennant(a);
            Poles(Yel, 88, true); Dugouts(0x2B5DA3, Pale, 0x1B2230); FoulPens(150, 0x2B5DA3);

            // first deck: red-brown seats; the ship's berth, then the navy panel in the middle
            Tier low = new Tier { Rows = 14, Seats = new int[] { Seat, Seat2 }, Bands = Pattern.Mixed, People = .62, Face = Pale }; FoulSeats(69, 315, low); foreach (int[] s in new int[][] { new int[] { 45, 57, 7 }, new int[] { 57, 59, 8 }, new int[] { 59, 61, 9 }, new int[] { 61, 63, 10 }, new int[] { 63, 65, 11 }, new int[] { 65, 67, 12 }, new int[] { 67, 69, 13 } }) { Tier under = low.Copy(); under.Rows = s[2]; if (s[2] == 7) under.Back = 5; FoulSeats(s[0], s[1], under); } Tier left = low.Copy(); left.Ground = true; left.Rows = 13; Deck(Walls, -45, Ship0, 1.6, HighAt(0), left); double high = HighAt(On(Walls, 30, 0, 0).X);
            Tier cloth = new Tier { Rows = 9, EyeFrom = Ship0 - 1, EyeTo = Eye + 1, EyeRgb = Navy, People = 0, Ground = true, Face = Navy, Back = 0, Shell = -1 }; Edge eye = Deck(Walls, Ship0, Eye, 1.6, HighAt(0), cloth); WallAt(Walls, Ship0 + .3, Eye - .3, eye.D + 1.5, 0, 44, -1, Of(Stuff.Canvas, Navy));
            Tier mid = low.Copy(); mid.Ground = true; mid.Rows = 13; Deck(Walls, Eye, 14.2, 1.6, HighAt(0), mid); Tier right = low.Copy(); right.Ground = true; right.Rows = 8; Deck(Walls, 14.2, 45, 1.6, high, right); Ship(Beyond(-12.6, 15, HighAt(0) + 11));

            // second deck with its blue front all the way round; the third one, quite empty, with a red front, is missing over left field: there a grey shelf carries the board
            Edge two = Deck(Walls, -180, 180, 30, 48, new Tier { Rows = 9, Rise = 1.75, Seats = new int[] { Seat, Bench, Seat2 }, Bands = Pattern.Mixed, People = .4, Face = Wall0, FaceHigh = 5, Stripe = 0x5F93D6, Shell = Grey });
            Edge three = Deck(Walls, Third0, 360 + Third1, two.D - 9, two.Y + 11, new Tier { Rows = 12, Rise = 2.1, Kind = Sit.Benches, Seats = new int[] { Bench, 0x8D5E42 }, Bands = Pattern.Mixed, People = .07, Face = Red, FaceHigh = 7, Shell = Grey, Back = 4 });
            Boxes(Walls, 69, 314.6, 50.8, 27, 39, 15, 0xA6A7A3, 0x3A3E43); Boxes(Walls, -44.6, Ship0 - .4, 47, 33.5, 44, 15, 0xA6A7A3, 0x3A3E43);       // passages to the seats between the decks
            const double Top = 224; double foot = three.Y + 4; Bank(Walls, Third1 - 1, Third0 + 1, two.D + 1.4, two.Y + 2.85, three.D, two.Y + 2.85, Grey, 44); WallAt(Walls, Third1 - 1, Third0 + 1, three.D - .2, two.Y + 2, foot + 1, -1, Of(Stuff.Cast, 0xA8AAA7));
            Hall(Walls, three.D, foot, Top, Shell.Ribs, 0xB2B4B3, 44, .42, 17); LampRow(Walls, Third0 + 4, 360 + Third1 - 4, three.D - 4, three.Y + 1, 52, 4, 2, 3); LampRow(Walls, Third1 + 2, -40, two.D + 3, two.Y + 3, 40, 4, 2, 3);

            // the standings: white name boards on the red front, one beside the other
            string[] towns = { "BOSTON", "NEW YORK", "DETROIT", "TORONTO", "CLEVELAND", "MILWAUKEE", "BALTIMORE" }; for (int i = 0; i < 7; i++) Plaque(Walls, 15.5 + i * 4.1, two.D - 9.9, two.Y + 8.2, 8.6, 2.6, towns[i], 0xF1EFE6, 0x23262B);

            // the long black board: figures and a clock, the colour screen, the innings in amber lamps
            Vec m = Beyond(-26.5, 62, two.Y + 22.5), n = new Vec(.66, 0, -.75).Unit, x = RightOf(n); Still.Ink(0x16181B, 55); Slab(Still, m - n * 2.4, x * 62, Up * 15.5, n * 2.2); Still.Ink(0xE8E6DE, 47); foreach (int s in new int[] { -1, 1 }) Slab(Still, m + Up * (s * 15.8) - n * 2.3, x * 62.3, Up * .5, n * 2.5); Legs(m - n * 2.4, n, 104, two.Y + 2.5, m.Y - 15, 6, .9, 0xC9CBC8);
            Live(m, n, 50, -1); LampBoard(m - x * 43.5 + Up * 5.5, 34, 16, "~{batter}|{avg}\nBALL {balls}   STRIKE {strikes}   OUT {outs}", Amber, 0, 0, -1, 0, 0, n); Clock(m - x * 55 - Up * 8.6, 5, 0xF3F0E4, 0xE3B93A); LampBoard(m - x * 38 - Up * 8.6, 23, 8, "{inning}\nTIME {time}", Amber, 0, 0, -1, 0, 0, n);
            LampBoard(m + x * 43.5, 34, 24, "{inning}|R|H|E\n{away}|{awayruns}|{awayhits}|{awayerrors}\n{home}|{homeruns}|{homehits}|{homeerrors}", Amber, 0, 0, -1, 0, 0, n); LensRight = 4;

            foreach (int k in new int[] { -37, -23, -8, 8, 23, 37 }) Speaker(At(k, 296 - Math.Abs(k) * 1.6, 114 - (Math.Abs(k) == 23 ? 8 : 0)), 5.4, Top); foreach (int k in new int[] { -130, -100, 100, 130, 180 }) Speaker(At(k, 80, 128), 5.4, Top);
        }
        const int Pale = 0xD9DAD4;

        /// <summary>The camera between the innings: the board at the upper edge, below it the ship, both above the table.</summary>
        public override Lens BoardLens(double e, double aspect)
        {
            const double tan = .30; double d = BoardWide * 4.7 * (1.06 - .12 * e), up = Math.Atan2(BoardMid.Y - LensHigh, d) - tan * .66; Vec m = new Vec(BoardMid.X, 0, BoardMid.Z), eye = m + BoardFace * d + RightOf(BoardFace) * (LensRight * (1.5 - e)); eye.Y = (float)LensHigh; Vec to = eye + ((m + RightOf(BoardFace) * 14 - new Vec(eye.X, 0, eye.Z)).Unit + Up * Math.Tan(up)) * 100; return Sight.From(eye, to, tan, aspect, new Vec((eye.X + m.X) / 2, 0, (eye.Z + m.Z) / 2), 170);
        }

        /// <summary>A plain white pennant that hangs on the wall with its tip down.</summary>
        void Pennant(double angle) { Vec d, p = Foot(angle, out d); Vec n = new Vec(d.Z, 0, -d.X); double h = HighAt(p.X); Still.Ink(0xF4F3EC, 53); Vec a = p + n * .35 + Up * (h - 1.5); Still.Tri(a - d * 4.2, a + d * 4.2, a - Up * 7.6, n); Still.Ink(0xD8D6CC, 47); Still.Quad(a - d * 4.3 + n * .05, a + d * 4.3 + n * .05, a + d * 4.3 + n * .05 + Up * .5, a - d * 4.3 + n * .05 + Up * .5, n); }

        /// <summary>The ship: a yellow hull with a white rail and gun ports, two masts like bats, square sails and strings of white pennants; it stands on white trestles and shows us its side.</summary>
        void Ship(Vec p)
        {
            Vec n = Home(p), x = RightOf(n); const double L = 17; const int N = 14; Shape g = Still; Func<double, double> wide = s => 4.6 * Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(s), 2.6)), .6) + .15, keel = s => 1.6 * s * s + 4.4 * Math.Pow(Math.Max(0, s), 4), rail = s => 8 + 2.6 * s * s + (s < -.55 ? 2 : 0);
            Func<double, double, double, Vec> at = (s, u, side) => { double b = keel(s), t = rail(s), w = wide(s) * Math.Min(1, .25 + 1.15 * Math.Pow(u, .55)); return p + x * (s * L * (1 + .06 * u)) + Up * (b + (t - b) * u) + n * (side * w); };
            double[] cut = { 0, .22, .45, .60, .74, 1 }; int[] rgb = { 0xD9A91E, 0xF0C433, 0xF0C433, 0xF4F1E4, 0xF0C433 }; for (int i = 0; i < N; i++) for (int k = 0; k < 5; k++) foreach (int side in new int[] { -1, 1 }) { double s0 = -1 + 2.0 * i / N, s1 = -1 + 2.0 * (i + 1) / N; Vec a = at(s0, cut[k], side), b = at(s1, cut[k], side), c = at(s1, cut[k + 1], side), e = at(s0, cut[k + 1], side); Vec o = Vec.Cross(b - a, e - a).Unit; if (Vec.Dot(o, n * side) < 0) o = -o; g.Ink(rgb[k], 47); g.Quad(a, b, c, e, o); }
            for (int i = 0; i < N; i++) { double s0 = -1 + 2.0 * i / N, s1 = -1 + 2.0 * (i + 1) / N; g.Ink(0xB98A55, 47); g.Quad(at(s0, .9, 1), at(s1, .9, 1), at(s1, .9, -1), at(s0, .9, -1), Up); g.Ink(0xF7F4E8, 47); foreach (int side in new int[] { -1, 1 }) { Beam(g, at(s0, 1, side) + Up * 1.5, at(s1, 1, side) + Up * 1.5, .22, 5); Beam(g, at(s0, 1, side), at(s0, 1, side) + Up * 1.5, .16, 4); } }
            foreach (double s in new double[] { -.62, -.36, -.1, .16, .42 }) { Vec q = at(s, .52, 1); g.Ink(0x2A2320, 47); Slab(g, q + n * .02, x * .95, Up * .85, n * .2); g.Ink(0x3A3D40, 47); g.Tube(new Vec[] { q, q + n * 2.6 }, new double[] { .5, .42 }, 7); }
            g.Ink(0x6B4A30, 47); Beam(g, at(1, 1, 0), at(1, 1, 0) + x * 6 + Up * 2.6, .3, 5); Vec[] tops = new Vec[2]; for (int m = 0; m < 2; m++)
            {
                Vec f = p + x * (m == 0 ? -7 : 5.4) + Up * 7.5; g.Ink(0xC98F55, 47); g.Tube(new Vec[] { f, f + Up * 12, f + Up * 22, f + Up * 25 }, new double[] { .38, .55, .95, .7 }, 8); g.Ball(f + Up * 25, .7, .5, .7, 5); tops[m] = f + Up * 25.4; Thin.Ink(0xF0C433, 53); Beam(Thin, tops[m], tops[m] + Up * 5, .14, 4); Thin.Tri(tops[m] + Up * 5, tops[m] + Up * 2, tops[m] + Up * 3.5 + x * 5, n);
                foreach (double[] v in new double[][] { new double[] { 1.8, 9.2, 7.4 }, new double[] { 11, 17.4, 5.8 } }) { g.Ink(0x6B4A30, 47); Beam(g, f + Up * v[1] - x * (v[2] - .3) + n * .9, f + Up * v[1] + x * (v[2] - .3) + n * .9, .22, 5); const int K = 6; g.Ink(0xF6F3E8, 67); for (int i = 0; i < K; i++) for (int j = 0; j < 4; j++) { Vec a = Sail(f, x, n, v, i, j, K), b = Sail(f, x, n, v, i + 1, j, K), c = Sail(f, x, n, v, i + 1, j + 1, K), e = Sail(f, x, n, v, i, j + 1, K); Vec o = Vec.Cross(b - a, e - a).Unit; if (Vec.Dot(o, n) < 0) o = -o; g.Quad(a, b, c, e, o); } }
            }
            Vec[] rope = { at(-1, 1, 0) + Up * 2, tops[0], tops[1], at(1, 1, 0) + x * 6 + Up * 2.6 }; for (int k = 0; k < 3; k++) { Thin.Ink(0x8A8578, 47); Beam(Thin, rope[k], rope[k + 1], .08, 3); int c = k == 1 ? 6 : 9; Vec d = (rope[k + 1] - rope[k]) * (1.0 / c); Thin.Ink(0xF4F3EC, 53); for (int i = 0; i < c; i++) Thin.Tri(rope[k] + d * (i + .2), rope[k] + d * (i + .8), rope[k] + d * (i + .5) - Up * 1.7, n); }
            double y0 = HighAt(p.X); for (int i = -2; i <= 2; i++) foreach (int side in new int[] { -1, 1 }) { Vec q = p + x * (i * 5.6) + n * (side * 2.2); g.Ink(0xEFEDE4, 47); Beam(g, new Vec(q.X, y0, q.Z), new Vec(q.X, p.Y + 1.6, q.Z), .42, 6); } g.Ink(0xEFEDE4, 47); foreach (int side in new int[] { -1, 1 }) Beam(g, p - x * 12 + n * (side * 2.2) + Up * 1.2, p + x * 12 + n * (side * 2.2) + Up * 1.2, .34, 5);
        }
        /// <summary>A sail full of wind: v: lower edge, upper edge, half its width.</summary>
        static Vec Sail(Vec f, Vec x, Vec n, double[] v, int i, int j, int k) { double u = i / (double)k * 2 - 1, t = j / 4.0; return f + x * (u * v[2] * (1 + .10 * (1 - t))) + Up * (v[0] + (v[1] - v[0]) * t) + n * (1 + 2.6 * (1 - u * u) * Math.Sin(Math.PI * (.12 + .82 * (1 - t)))); }
    }
}

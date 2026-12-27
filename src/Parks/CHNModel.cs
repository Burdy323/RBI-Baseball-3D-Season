using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Wrigley Field, Chicago, 1986: ivy on bricks with a wire basket along the edge, wells in both corners, low bleachers that climb to the hand-worked green board with its round clock, brick houses with people on the flat roofs across the street; no lights, always sunshine.</summary>
    sealed class CHNModel : OldPark
    {
        const int Ply = 0x2F6B4A, Seat = 0x2F6B4A, Red = 0xB0634A, BoardRgb = 0x23573C, Cream = 0xECE8DB, Carpet0 = 0x2F7F4E, Gold = 0xF7D136, Bench = 0x7F9C96, Wire = 0xD5DAD4, Roof0 = 0x6F8C7E;
        const double IvyTop = 12.7, EyeL = -7, EyeR = 9;
        public CHNModel(Render r) : base(r) { }

        protected override void Build()
        {
            // an afternoon in summer, the wind blows out to the lake
            Weather(Day.Clear); Clouds = .62; Mower = Mow.Diagonal; MowWide = 19; Land = 0x7A9A62;

            // ivy on bricks; plywood on top in both corners, where the wall steps back into the wells; yellow figures in gaps of the ivy
            Wall(-60, 60, -1, Of(Stuff.Concrete, 0x2C5A28)); Wall(-37, -31, -1, Of(Stuff.Concrete, 0x2C5A28, IvyTop - .2), Of(Stuff.Boards, Ply)); foreach (int s in new int[] { -1, 1 }) Wall(s < 0 ? -60 : 37, s < 0 ? -37 : 60, Cream, Of(Stuff.Concrete, 0x2C5A28, IvyTop - .2), Of(Stuff.Boards, Ply)); FoulWall(Cream, Of(Stuff.Brick, Red));
            double[] at = { -16.6, 5.4, 22.6 }; string[] t = { "368", "400", "368" }; for (int i = 0; i < 3; i++) { Wall(at[i] - 1.15, at[i] + 1.15, -1, Of(Stuff.Brick, 0x7E3D2C)); Sign(at[i], 4, 5.6, t[i], 0xFFE04A); } Sign(-43, 13.1, 3.2, "355", Gold); Sign(43, 13.1, 3.2, "353", Gold);
            Ivy(at); Basket(-36.6, 36.6); Poles(0xF4C428, 80, true); Verge(); Dugouts(Ply, Cream, 0x1B2620); FoulPens(150, Ply);

            // the grandstand: two decks under a flat roof with small dormers, from pole to pole round behind home
            Edge low = FoulSeats(45, 315, new Tier { Rows = 15, Seats = new int[] { Seat }, People = .8, Shell = 0xD9D4C6 }); Tier up = new Tier { Rows = 10, Rise = 1.9, Seats = new int[] { Seat }, People = .8, Face = Cream, FaceHigh = 4, Posts = 26, PostRgb = Ply, Shell = 0xD9D4C6, Lift = a => Dip(a, 5.5, 62, 98) };
            double d = low.D - 14, y = 38; Edge u = Deck(Walls, 49, 311, d, y, up); Cheek(49, -1, d, y, up); Cheek(-49, 1, d, y, up); double y1 = u.Y + 11; Cover(Walls, 49, 311, d + 3, u.D + 4, y1, y1 + 3, Roof0, Ply, 0xA9BDB0); Props(Walls, 49.5, 310.5, d + 5, a => y + 1.9 + Dip(a, 5.5, 62, 98), y1, 26, .4, Ply); Outer = u.Y + 3; foreach (double h in new double[] { 5, 19.5, 34 }) { Slots(Walls, 49, 311, u.D, h, h + 10, 16, 11.4, 0x6B7A73, 47); Band(Walls, 49, 311, u.D, h - 1.7, h - .5, 0x3F7458, 47); Band(Walls, 49, 311, u.D, h + 10.4, h + 11.2, 0x3F7458, 47); } Line rl = Walls.Part(52, 308).Even(u.D - 8, 34); for (int i = 0; i < rl.P.Count; i++) Dormer(rl.At(i, u.D - 11, y1 + 2), -rl.Out[i].Unit);

            // a few rows on top of the high corners; low bleachers that rise towards the board, with a wire fence behind the last row; in the middle the empty slope under a green carpet
            Tier box = new Tier { Rows = 3, Seats = new int[] { Seat }, Ground = true, Face = Ply, FaceOf = Stuff.Boards, Shell = Ply, ShellOf = Stuff.Boards, Back = 3.4, BackRgb = Ply }; Deck(Walls, -45, -37.2, 1.5, HighAt(Beyond(-42, 0, 0).X), box); Deck(Walls, 37.2, 45, 1.5, HighAt(Beyond(42, 0, 0).X), box);
            double[] a0 = { -37, -29, -22, -15 }; int[] rows = { 9, 11, 13, 15 }; double wall = HighAt(0); for (int i = 0; i < 4; i++) foreach (int s in new int[] { -1, 1 })
                {
                    double a = s < 0 ? a0[i] : i == 3 ? EyeR : -a0[i + 1], b = s < 0 ? i == 3 ? EyeL : a0[i + 1] : -a0[i]; Edge e = Deck(Walls, a, b, 1.5, wall, new Tier { Rows = rows[i], Kind = Sit.Benches, Seats = new int[] { Bench }, People = .92, Ground = true, Back = 1.2, BackRgb = Ply, Shell = Red, ShellOf = Stuff.Brick }); Cheek(s < 0 ? a : b, s, 1.5, wall, new Tier { Rows = rows[i], Ground = true, Back = 1.2 }); WallAt(Walls, a, b, e.D + .4, e.Y + .4, e.Y + 6.5, -1, Of(Stuff.Fence, Wire));
                }
            Edge mid = Deck(Walls, EyeL, EyeR, 1.5, wall, new Tier { Rows = 17, Kind = Sit.Cover, Seats = new int[] { Carpet0 }, People = 0, Ground = true, Concrete = Carpet0, Back = 2, BackRgb = BoardRgb, Shell = Red, ShellOf = Stuff.Brick });

            HandBoard(Beyond(1.6, mid.D * 1.3 + 8, mid.Y + 24), mid.Y);
            Fly(Beyond(-45, 0, 78), 10, 9, Flag.Word, 0xF6F4EC, 0, "14");

            // across the street
            foreach (int s in new int[] { -1, 1 }) { Bank(Walls, s < 0 ? -60 : 6, s < 0 ? -6 : 60, 13, .24, 68, .24, 0xB4B0A5, 44); Bank(Walls, s < 0 ? -60 : 6, s < 0 ? -6 : 60, 68, .1, 88, .1, 0x74777A, 75); Bank(Walls, s < 0 ? -60 : 6, s < 0 ? -6 : 60, 88, .27, 100, .27, 0xBDB9AE, 44); { double a = s < 0 ? 180 : 60, b = s < 0 ? 300 : 180; Bank(Walls, a, b, 71, .1, 88, .1, 0x74777A, 75); Bank(Walls, a, b, 88, .27, 100, .27, 0xBDB9AE, 44); } Row(s); Yard(s); Trees(s < 0 ? -50 : 8, s < 0 ? -8 : 50, 90, 92, 14, 3.4, Leaf.Round); Trees(s < 0 ? -60 : 5, s < 0 ? -5 : 60, 190, 420, 90, 7.5, Leaf.Round); }
            Town(-60, 60, 260, 420, new Homes { Wide0 = 24, Wide1 = 32, Deep = 40, High0 = 26, High1 = 40, Gap = 6, Street = 78, Top = Top.Flat }); Town(75, 285, 170, 260, new Homes { Wide0 = 24, Wide1 = 32, Deep = 40, High0 = 26, High1 = 36, Gap = 8, Street = 84, Top = Top.Flat, Share = .85 }); Trees(70, 290, 130, 300, 90, 7, Leaf.Round); Steeple(Beyond(-15.5, 300, 0));
        }

        /// <summary>The leaves on the wall: round tufts in several greens, side by side and over each other; bricks show through here and there and round the figures.</summary>
        void Ivy(double[] signs)
        {
            int[] greens = { 0x3F7F30, 0x4B9136, 0x35702B, 0x5AA03E, 0x437F3A }; Line l = Walls.Part(-45, 45).Even(0, 2.35); for (int i = 0; i < l.P.Count; i++)
            {
                double deg = l.A[i], top = Math.Min(IvyTop, HighAt(l.P[i].X)) - 1.5; Vec n = -l.Out[i].Unit, x = RightOf(n); int rows = (int)Math.Ceiling(top / 2.05); bool sign = false; foreach (double s in signs) if (Math.Abs(deg - s) < 1.18) sign = true; if (Math.Abs(Math.Abs(deg) - 45) < .3) continue; for (int j = 0; j < rows; j++)
                {
                    double q0 = Chance(i, j, 1), q1 = Chance(i, j, 2), q2 = Chance(i, j, 3), y = .7 + j * 2.05 + (q0 - .5) * 1.2, r0 = 1.5 + .75 * q1; if (sign && y > 2.6 && y < 10.6 || q2 > (j == rows - 1 ? .80 : .965)) continue; Vec c = l.P[i] + x * ((q1 - .5) * 1.5 + (j % 2) * 1.1) + Up * y; Still.Ink(greens[(int)(q2 * 97) % 5], 51); double w0 = q0 * 3; Vec[] rim = new Vec[6], rn = new Vec[6]; for (int k = 0; k < 6; k++) { double w = w0 + k * Math.PI / 3, rr = r0 * (.86 + .28 * Chance(i * 7 + k, j, 4)); Vec o = x * Math.Cos(w) + Up * Math.Sin(w); rim[k] = c + o * rr + n * .16; if (rim[k].Y < .05f) rim[k].Y = .05f; rn[k] = (o * .85 + n * .55).Unit; }
                    Vec m = c + n * (.85 + .5 * q0); for (int k = 0; k < 6; k++) { int e = (k + 1) % 6; Still.Vertex(m, (n + Up * .35).Unit, 0, 0); Still.Vertex(rim[k], rn[k], 0, 0); Still.Vertex(rim[e], rn[e], 0, 0); }
                }
            }
        }
        /// <summary>A number between 0 and 1 that is always the same for the same three.</summary>
        static double Chance(int a, int b, int c) { uint h = (uint)(a * 73856093 ^ b * 19349663 ^ c * 83492791); h = (h ^ h >> 13) * 1274126177u; return (h >> 8 & 0xFFFF) / 65535.0; }

        /// <summary>The basket of wire that leans out over the field along the top of the wall.</summary>
        void Basket(double from, double to)
        {
            Line l = Walls.Part(from, to); double run = 0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.P[i], b = l.P[i + 1]; double len = (b - a).Length; if (len < .05) continue; double h = HighAt(0); Vec o0 = -l.Out[i].Unit, o1 = -l.Out[i + 1].Unit, a0 = a + o0 * .1 + Up * (h - 1.5), b0 = b + o1 * .1 + Up * (h - 1.5), a1 = a + o0 * 3.6 + Up * (h - .6), b1 = b + o1 * 3.6 + Up * (h - .6), n = (Up * 3.5 - o0 * .9).Unit;
                Glass.Ink(Wire, 83); Glass.Vertex(a0, n, run, 0); Glass.Vertex(b0, n, run + len, 0); Glass.Vertex(b1, n, run + len, 4.2); Glass.Vertex(a0, n, run, 0); Glass.Vertex(b1, n, run + len, 4.2); Glass.Vertex(a1, n, run, 4.2); Thin.Ink(Wire, 47); Beam(Thin, a1, b1, .16, 5); Beam(Thin, Vec.Mix(a0, a1, .5), Vec.Mix(b0, b1, .5), .1, 4); int k = Math.Max(1, (int)Math.Round(len / 3.5)); for (int j = 0; j < k; j++) Beam(Thin, Vec.Mix(a0, b0, j / (double)k), Vec.Mix(a1, b1, j / (double)k), .11, 4); run += len;
            }
        }

        /// <summary>A small dormer with a round top on the roof of the grandstand.</summary>
        void Dormer(Vec p, Vec n) { Shape g = Own(p + Up * 6); double[] o = new double[18]; for (int i = 0; i < 9; i++) { double w = i * Math.PI / 8; o[i * 2] = Math.Cos(w) * 3.4; o[i * 2 + 1] = Math.Sin(w) * 3.4 + 1; } Plate(g, p + n * 5, n, 10, Roof0, 47, o); for (int i = 0; i < 18; i++) o[i] *= .66; Plate(g, p + n * 5.1 + Up * .5, n, .2, Ply, 47, o); }

        /// <summary>The green board of sheet steel: the running game in white figures in the middle, the other games of the day on both wings, the strip with the news below, the round clock and the mast with the pennants above.</summary>
        void HandBoard(Vec m, double foot)
        {
            Vec n = Home(m), x = RightOf(n); Panel(m - n * 5, n, 0, 0, 92, 34, 5, BoardRgb, 47); foreach (int s in new int[] { -1, 1 }) { Panel(m, n, 0, s * 16.7, 92.4, .7, .4, White, 47); Panel(m, n, s * 45.9, 0, .7, 34, .4, White, 47); Panel(m, n, s * 25.6, 2, .5, 27, .3, Mul(BoardRgb, 1.5), 47); }
            Panel(m, n, 0, 3, 50, 24.6, .3, 0x16201B, 55); Live(m + n * .45 + Up * 3, n, 48.6, 0xF1F3E6); LampBoard(m + n * .3 - Up * 13.4, 90, 4.6, "NORTH SIDE BASEBALL - TODAY 1:20 PM IN THE SUN", 0xFFD98A, 0x16201B, 0, .4, 0, 0, n);
            string[] l = { "NY   0 2 0 1", "PIT  1 0 0", "STL  0 0 3", "MON  0 2 0", "ATL  0 0 1", "SF   0 0 0 0" }, q = { "BOS  2 1 0", "DET  0 0 1", "CLE  0 4 0", "MIL  0 0 0", "TEX  1 0 2", "KC   0 0 3 0" }; for (int i = 0; i < 6; i++) foreach (int s in new int[] { -1, 1 }) { double yy = 13 - i * 4 - (i / 2) * .9; Letters(m + n * .3 + x * (s * 35.6) + Up * yy, n, 2.5, s < 0 ? l[i] : q[i], i == 2 ? 0xF7D136 : 0xF1F3E6); if (i % 2 == 1 && i < 5) Panel(m, n, s * 35.6, yy - 2.4, 18, .25, .15, Mul(BoardRgb, 1.5), 47); }
            Panel(m - n * 4.4, n, 0, -16.6 - (m.Y - 16.6 - foot) / 2, 62, m.Y - 16.6 - foot, 3, Mul(BoardRgb, .92), 104); Legs(m - n * 4, n, 82, foot - 12, m.Y - 16, 6, .8, Ply);
            Vec c = m + Up * 23 + n * .4; Clock(c, 5, 0xF7F3E4, BoardRgb); double top = m.Y + 28; Vec p = new Vec(m.X, top - 1, m.Z) - n * 2; Thin.Ink(0xF1F1EA, 47); Beam(Thin, p, p + Up * 11, .4, 7); Vec e = p + Up * 10.5; Beam(Thin, e - x * 25, e + x * 25, .28, 6); Fly(e, 11.2, 11, Flag.Stars); Line yard = Through(e - x * 24, e + x * 24); Pennants(yard, -180, 180, 0, e.Y - 1.4, 4.36, 2, 4.2, 0x2F5AB4, 0xF1EEE2, 0xD14A34, 0xF2C62E, 0x3E8F56); LensBack = 5.05; LensRight = 14;
        }

        /// <summary>Three-storey houses of brick and grey stone along the street, shoulder to shoulder, with people on folding chairs on their flat roofs.</summary>
        void Row(int s)
        {
            int k = s < 0 ? 0 : 3; double a = s < 0 ? -52.3 : 7.5, end = s < 0 ? -9 : 50; while (a < end)
            {
                double w = k % 3 == 0 ? 33 : k % 3 == 1 ? 25.5 : 28, high = 53 + k * 5 % 9, dist = Beyond(a, 120, 0).Length, step = (w + .6) / dist * 180 / Math.PI; Vec p = Beyond(a + step / 2, 121, 0); Greystone(p, w, high, k); Vec n = Home(p), x = RightOf(n), f = p + n * 21;
                int seats = 3 + k % 3; for (int i = 0; i < seats; i++) { Vec q = f - n * (4 + (i * 7 + k) % 4 * 2.2) + x * ((i + .5) / seats - .5) * (w * .8) + Up * high; Still.Ink(i % 2 == 0 ? 0xE9E4D6 : 0x3F78C0, 47); Slab(Still, q + Up * 1.1 - n * .2, x * .9, Up * .12, n * .8); Slab(Still, q + Up * 2 - n * 1, x * .9, Up * 1, n * .12); if ((i + k) % 4 != 3) Fan(q - Up * .1, n, 1.22, 9100 + (s > 0 ? 20 : 0) + k / 3, n); }
                a += step; k++;
            }
            for (int i = 0; i < 9; i++) { double at = (s < 0 ? -54 : 10) + i * 5.1; Put(Leaf.Car, Beyond(at, 86, .1), 1, new int[] { 0xC8433B, 0xE9E6DA, 0x3F6FB0, 0x4C5258, 0xE0B84A }[(i * 3 + k) % 5], 90 - at); }
        }
        /// <summary>The open corner between the bleachers and the grandstand: a stall under an umbrella, trees in tubs, boxes, a low fence along the pavement.</summary>
        void Yard(int s)
        {
            Vec p = new Vec(s * 193, .2, 252), n = Home(p), x = RightOf(n); Still.Ink(0xC23A30, 47); Slab(Still, p + Up * 1.45, x * 2.6, Up * 1.6, n * 1.4); Still.Ink(0xF4F1E6, 47); Slab(Still, p + Up * 3.1, x * 2.8, Up * .15, n * 1.6); Beam(Still, p + Up * 3, p + Up * 9, .16, 5); for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5, b = a + Math.PI / 5; Vec top = p + Up * 9.4, u = top - Up * 1.7 + (x * Math.Cos(a) + n * Math.Sin(a)) * 5, v = top - Up * 1.7 + (x * Math.Cos(b) + n * Math.Sin(b)) * 5; Still.Ink(i % 2 == 0 ? 0xF0C62A : 0xC23A30, 53); Still.Tri(top, u, v, Up); Still.Tri(top - Up * .1, v - Up * .1, u - Up * .1, -Up); }
            foreach (double[] q in new double[][] { new double[] { 178, 274, 3.4 }, new double[] { 207, 268, 3 }, new double[] { 214, 243, 3.2 } }) { Vec t = new Vec(s * q[0], .24, q[1]); Still.Ink(0x7E3D2C, 85); Slab(Still, t + Up * .75, x * 2, Up * .85, n * 2); Put(Leaf.Round, t + Up * 1.2, q[2], 0x4B9136, q[0]); }
            for (int i = 0; i < 6; i++) { Vec q = new Vec(s * (199 + i % 3 * 3.4), .24, 233 + i / 3 * 3.6); Still.Ink(i % 3 == 1 ? 0x3F7458 : 0x9A8A6C, 47); Slab(Still, q + Up * 1.3, new Vec(1.4, 0, 0), Up * 1.5, new Vec(0, 0, 1.4)); }
        }
        /// <summary>One of these houses: windows with stone sills on three floors, on every other house two round bays, a cornice, a door with steps.</summary>
        void Greystone(Vec p, double w, double high, int k)
        {
            int[] stone = { 0xA8553F, 0x9A4B3A, 0xCFC8B8, 0xB4694D, 0x8F4A3C, 0xA8553F, 0xC9C3B4, 0x9C5B49 }; int rgb = stone[k % 8], mat = k % 8 == 2 || k % 8 == 6 ? 103 : 85; bool bays = k % 2 == 0; Vec n = Home(p), x = RightOf(n), f = new Vec(p.X, 0, p.Z) + n * 21, a = f - x * (w / 2), b = f + x * (w / 2), back = n * -42; Far.Ink(rgb, mat); Fence(Far, a, b, -.4, high, high, n, 0); Fence(Far, b, b + back, -.4, high, high, x, 0); Fence(Far, a + back, a, -.4, high, high, -x, 0); Fence(Far, b + back, a + back, -.4, high, high, -n, 0); Vec t = Up * (high - .1); Far.Ink(0x7B7F80, 75); Far.Quad(a + t, b + t, b + back + t, a + back + t, Up);
            int trim = k % 3 == 1 ? 0x4F6B5C : 0xDCD5C4; Far.Ink(trim, 47); Slab(Far, f + Up * (high - .9) + n * .5, x * (w / 2 + .3), Up * .9, n * 1); Slab(Far, f + Up * (high - 3.4) + n * .2, x * (w / 2 + .1), Up * .3, n * .5); double floor = (high - 8) / 3; for (int j = 0; j < 3; j++)
            {
                double y = 4.5 + j * floor; if (bays) foreach (int s in new int[] { -1, 1 }) { Vec m = f + x * (s * w * .25), q0 = m - x * 5.6, q1 = m - x * 2.9 + n * 3.4, q2 = m + x * 2.9 + n * 3.4, q3 = m + x * 5.6; Vec[] q = { q0, q1, q2, q3 }; for (int i = 0; i < 3; i++) { Vec u = Norm(q[i], q[i + 1]); if (j == 0) { Far.Ink(Mul(rgb, 1.06), mat); Fence(Far, q[i], q[i + 1], -.4, high - 5, high - 5, u, i * 5); } Pane0((q[i] + q[i + 1]) * .5, u, y, i == 1 ? 3.4 : 2.2, floor * .58, trim); } if (j == 0) { Far.Ink(trim, 47); Vec v = Up * (high - 5); Far.Quad(q0 + v, q1 + v, q2 + v, q3 + v, Up); Far.Quad(q1 + v - Up * 1.2 + n * .1, q2 + v - Up * 1.2 + n * .1, q2 + v + n * .1, q1 + v + n * .1, n); } }
                else { int c = Math.Max(2, (int)Math.Round((w - 3) / 7.6)); for (int i = 0; i < c; i++) if (j > 0 || i != c / 2) Pane0(f + x * (((i + .5) / c - .5) * (w - 2.4)), n, y, 3.8, floor * .58, trim); }
            }
            Vec d = bays ? f : f + x * ((((w > 30 ? 4 : 3) / 2 + .5) / (w > 30 ? 4 : 3) - .5) * (w - 2.4)); Far.Ink(trim, 47); Slab(Far, d + Up * 6 + n * .1, x * 2.4, Up * 5, n * .3); Far.Ink(0x3E5A4A, 47); Slab(Far, d + Up * 5.6 + n * .25, x * 1.6, Up * 4.2, n * .3); Far.Ink(0xC9C4B6, 44); for (int i = 0; i < 3; i++) Slab(Far, d + Up * (.25 + i * .45) + n * (3.4 - i * 1), x * 2.6, Up * (.3 + i * .1), n * .6);
        }
        /// <summary>A window with its frame.</summary>
        void Pane0(Vec m, Vec n, double y, double w, double h, int trim) { Vec x = RightOf(n) * (w / 2), a = m + Up * y + n * .08; Far.Ink(trim, 47); Vec e = RightOf(n) * .5, u = Up * .7; Far.Quad(a - x - e - u, a + x + e - u, a + x + e + Up * h + u, a - x - e + Up * h + u, n); a = a + n * .08; Far.Ink(0x3A4A56, 47); Far.Quad(a - x, a + x, a + x + Up * h, a - x + Up * h, n); a = a + n * .06 + Up * (h * .52); Far.Ink(0xEDE9DC, 47); Far.Quad(a - x, a + x, a + x + Up * .5, a - x + Up * .5, n); }

        /// <summary>The slender church tower behind the houses of left centre.</summary>
        void Steeple(Vec p) { House(p, 21, 21, 62, Front.Cast, 0xC9C3B4); Far.Ink(0x4E5B63, 75); Drum(Far, p, 62, 128, 11, .3, 8); Far.Ink(0xE3B93A, 47); Far.Ball(p + Up * 129, 1.1, 1.1, 1.1, 5); }
    }
}

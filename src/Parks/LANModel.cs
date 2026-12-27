using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Dodger Stadium, 1986: steep decks in stripes of yellow, orange, turquoise and blue as far as the poles; then two low pavilions with zigzag roofs, a six-cornered board over the right one and a video screen over the left one, palms, dry hills and mountains behind the open outfield.</summary>
    sealed class LANModel : WestModel
    {
        const int Blue = 0x3F6DB5, Pale = 0xDDE7EF, Sun = 0xF2C230, Orange = 0xEE7F2D, Turquoise = 0x86CBC9, Azure = 0x2F6FC0, Scrub = 0x97934F, Rock = 0x9AA2AE, Shade = 0x2B4640;
        const double Pav = 36, Gap = 4.8;       // the pavilions reach from here to here
        public LANModel(Render r) : base(r) { }

        static readonly int[] Paint = { 0xB63A32, 0x2F5E9E, 0xE8E4D6, 0x7A8B8F, 0x3E7D5C, 0xD3A23A, 0xC9CDD0, 0x274060, 0x9C6B45 };
        static double Dry(double a) { return 88 + 9 * Math.Sin(a * .11 + 1) + 5 * Math.Sin(a * .31) - 12 * Math.Exp(-a * a / 160); }
        static readonly double[] Peaks = { -72, 170, -58, 188, -46, 214, -34, 182, -22, 204, -10, 236, 4, 206, 16, 190, 28, 226, 40, 186, 52, 216, 66, 180 };
        static double Range(double a) { double h = 120; for (int i = 0; i < Peaks.Length; i += 2) h = Math.Max(h, Peaks[i + 1] - Math.Abs(a - Peaks[i]) * 8); return h; }

        protected override void Build()
        {
            // a clear Californian afternoon, golden haze over the mountains; pale sand on the infield, crushed brick on the track
            Weather(Day.Clear); SkyTop = 0x3A7CCF; SkyMid = 0x7FB5E3; SkyLow = 0xF1E3C6; Clouds = .16; Haze = 0xE6DCC6; HazeThick = .24; Track = 0xB4503A; Dirt0 = 0xBE8557; Mower = Mow.Squares; MowWide = 20; Land = 0x8C9150;

            // the plain blue wall with small white figures; under four feet in both corners
            Wall(-60, 60, White, Of(Stuff.Boards, Blue)); FoulWall(White, Of(Stuff.Pads, Blue));
            foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.4, .7, 2.5, "330", White); Sign(s * 33.2, 2.1, 4, "360", White); Sign(s * 23.4, 2.1, 4, "370", White); Sign(s * 12.4, 2.1, 4, "385", White); Sign(s * 3.6, 2.1, 4, "395", White); }
            Poles(0xF7CB2B, 72, true); Dugouts(0x2F5F9E, White, 0x1B2630);

            // five decks in bright stripes with white fronts; they end one after the other behind the poles, a narrow turned-up sunshade over the last row
            Edge low = FoulSeats(37.3, new Tier { Rows = 10, Seats = new int[] { Sun }, People = .5, Shell = Pale });
            Edge loge = Deck(Walls, 46, 314, low.D - 9, low.Y + 8.5, new Tier { Rows = 5, Rise = 1.6, Seats = new int[] { Orange }, People = .46, Face = Pale, Stripe = 0x9CC3DC, Shell = Pale });
            Edge wide = Deck(Walls, 48, 312, loge.D - 7, loge.Y + 10.5, new Tier { Rows = 9, Rise = 1.75, Seats = new int[] { Turquoise }, People = .42, Face = Pale, Stripe = 0x9CC3DC, Shell = Pale });
            Edge top = Deck(Walls, 50, 310, wide.D - 9, wide.Y + 10.5, new Tier { Rows = 8, Rise = 1.95, Seats = new int[] { Azure }, People = .4, Face = Pale, Stripe = 0x9CC3DC, Shell = Pale });
            Roof(Walls, 124, 236, top.D - 4, top.D + 2.5, top.Y + 11.5, top.Y + 9, 0xE4E4DC, White);
            // the park is cut into a hill: terraces with parked cars and bushes behind the stands
            double d0 = top.D + 1.7, y0 = top.Y - 6; const double In = 118 * 3 / 9.0, Out = 118 * 5 / 9.0; Mound(Walls, 62, 298, new double[] { d0, y0, d0 + In, 40, d0 + Out, 40, d0 + 118, -.5 }, new int[] { Scrub, 81, 0x7A7C7A, 81, Scrub, 81 });       // the bends lie on ninths of the width: there the round ends of the hill have their corners, otherwise a gap stays open between them
            { int no = 0; Vec last = new Vec(0, 0, -9999); for (double a = 63; a < 297; a += .1) { Vec p = Low(On(Walls, a, d0 + 55, 40)), q = Low(On(Walls, a, d0 + 45, 40)) - p; if ((new Vec(p.X, 0, p.Z) - new Vec(last.X, 0, last.Z)).Length < 9.6) continue; last = p; no++; if (no * 7 % 9 > 1) Put(Leaf.Car, p, 1, Paint[(no * 31 / 7 + no * no / 5) % Paint.Length], Math.Atan2(q.X, q.Z) * 180 / Math.PI + (no / 3 % 2) * 180); } }        // side by side in marked places, however near the terrace comes to home plate
            for (double a = 63; a < 297; a += 2.1) { int k = (int)(a * 10); Put(k % 3 == 0 ? Leaf.Round : Leaf.Bush, Low(On(Walls, a + .8, d0 + 10 + k % 13, y0 - (10 + k % 13) * (y0 - 40) / In - .4)), k % 3 == 0 ? 3.6 : 2.6, k % 2 == 0 ? 0x5E8A3C : 0x7A9448, k * 9); if (k % 2 == 0) Put(Leaf.Round, Low(On(Walls, a, d0 + 78 + k % 17, 40 - (78 - Out + k % 17) * 40.5 / (118 - Out) - .6)), 5.4, k % 4 == 0 ? 0x4C9A3F : 0x5E8A3C, k * 11); }

            // the pavilions: red benches in front, grey-blue ones behind, under a roof of folded metal
            foreach (int s in new int[] { -1, 1 })
            {
                double a = s < 0 ? -Pav : Gap, b = s < 0 ? -Gap : Pav; Edge e = Deck(Walls, a, b, 1.5, 8.8, new Tier { Rows = 12, Kind = Sit.Benches, Seats = new int[] { 0xD9583A, 0x7E97B4 }, People = .5, Ground = true, Face = Blue, BackRgb = 0x5C86BC, Shell = Pale });
                Zigzag(Walls, a, b, e.D - 17, e.D + 4, e.Y + 11, e.Y + 13, 17, 5.5, 0x4E86C6, White, e.D + 1, e.Y);
                // the boards on white posts, a tall mast with a row of lamps right behind each
                Vec m = Beyond(s < 0 ? -23 : 24, 74, 80), n = Home(m); Legs(m - n * 3, n, 46, 0, 66, 3, 1.2, White); Tower(Beyond(s < 0 ? -23 : 24, 96, 0), 148, 12, 2, Mast.Single, 0xE8E8E2);
                Fly(Beyond(s * 4.5, 4.5, 0), 98, 18, s < 0 ? Flag.Stars : Flag.Plain, Azure, White);
            }
            Hexagon(Beyond(24, 74, 80)); Screen(Beyond(-23, 74, 78));

            // dead centre: dark screens set back behind the fence, grass and trees
            Bank(Walls, -Gap, Gap, 1.2, .5, 9.9, 1, 0x6A9A48, 81); Bank(Walls, -Gap, Gap, 9.8, 19.3, 34, 19.8, 0x6A9A48, 81); Bank(Walls, -Gap, Gap, 34, 19.8, 76, -.3, 0x6A9A48, 81); const double Dark1 = 4.2; WallAt(Walls, -Dark1, Dark1, 8.7, 0, 20, 0x3B5A52, Of(Stuff.Boards, Shade)); for (int i = 0; i < 4; i++) { Vec p = Beyond(-Dark1 + i * Dark1 * 2 / 3, 11.2, 0); Still.Ink(0x3B5A52, 47); Beam(Still, p, p + Up * 20.4, .55, 6); }
            Trees(-4.2, 4.2, 20, 44, 14, 3.4, Leaf.Bush, 0x4C9A3F, 0x5E8A3C, 0x6FA24A); Trees(-7, 7, 62, 116, 16, 7.5, Leaf.Round);

            // the planted slope behind the yellow corner seats
            Bank(Walls, 36.2, 45, 39.4, 11, 92, -.3, 0x7C9A4A, 81, 14); Bank(Walls, -45, -36.2, 39.4, 11, 92, -.3, 0x7C9A4A, 81, 14);

            // palms, trees, parking terraces, the dry hills of the park and the mountains far behind them
            foreach (int s in new int[] { -1, 1 })
            {
                TallPalm(Beyond(s * 9.6, 92, 0), 96, 7.5); TallPalm(Beyond(s * 11.4, 104, 0), 108, 7.5); TallPalm(Beyond(s * 13.2, 94, 0), 90, 7);
                double[] at = { 38.2, 78, 74, 39.6, 98, 88, 41, 74, 70, 42.4, 108, 94, 43.8, 86, 80, 45, 120, 90, 37, 118, 84 }; for (int i = 0; i < at.Length; i += 3) TallPalm(Beyond(s * at[i], at[i + 1], 0), at[i + 2], 7);
                CarPark(At(s * 25, 478, 0), 200, 62, .5, s * -25);
            }
            Trees(-45, 45, 74, 130, 70, 7, Leaf.Round); Trees(74, 286, 215, 330, 80, 8, Leaf.Round); Trees(-60, 60, 330, 480, 90, 6.5, Leaf.Round, 0x5E8A3C, 0x6F9444, 0x7A9A4C, 0x507D3A);
            Rolling(-112, 112, 520, 210, Dry, Scrub, 81, 0, 18); Rolling(-112, 112, 790, 220, Range, Rock, 97, .16, 18);
        }
        protected override double LandAt(Vec p) { return Math.Max(base.LandAt(p), Roll(p, 520, 210, Dry) - .7); }

        /// <summary>The electronic board: upright sides, a point above and below its middle, a thin light frame.</summary>
        void Hexagon(Vec m) { Vec n = Home(m); double[] o = { -46, 17, -46, -17, 0, -29, 46, -17, 46, 17, 0, 29 }, i = new double[12]; for (int k = 0; k < 12; k++) i[k] = o[k] * (k % 2 == 0 ? .972 : .955); Plate(Still, m - n * .5, n, 3, White, 47, o); Plate(Still, m, n, .4, Board0, 55, i); Live(m + n * .35, n, 72, Amber); }
        /// <summary>The colour screen in a wide dark board with round corners and a light frame.</summary>
        void Screen(Vec m) { Vec n = Home(m); Plate(Still, m - n * .5, n, 3, White, 47, Rounded(41, 21, 7)); Plate(Still, m, n, .4, Board0, 55, Rounded(39.8, 19.8, 6.2)); Live(m + n * .35, n, 56, -1); }
        static double[] Rounded(double w, double h, double r) { double[] o = new double[48]; for (int i = 0; i < 24; i++) { int c = i / 6; double a = (i % 6 / 5.0 + c) * Math.PI / 2; o[i * 2] = (c == 0 || c == 3 ? 1 : -1) * (w - r) + Math.Cos(a) * r; o[i * 2 + 1] = (c < 2 ? 1 : -1) * (h - r) + Math.Sin(a) * r; } return o; }
    }
}

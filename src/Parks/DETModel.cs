using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Tiger Stadium, Detroit, 1986: a closed box of two decks close to the grass, blue seats with orange front rows, light blue posts and deck fronts; in right field the upper deck hangs ten feet over the track; the flagpole stands in play in deep centre under the black board on the upper bleachers.</summary>
    sealed class DETModel : OldPark
    {
        const int Pad = 0x2F55A4, Azure = 0x86BCE8, Seat = 0x3468B8, Orange = 0xEB6A34, Roof0 = 0x3A5688, Bench = 0x6A93CC, Amber = 0xFFB13B, Sheet = 0xE9ECEB, Night = 0x191C20;
        const double L = -15, R = 12, Pads = 6;        // between these directions the bleachers have no roof; height of the pads under the screen
        public DETModel(Render r) : base(r) { }

        protected override void Build()
        {
            Weather(Day.Clear); Mower = Mow.Squares; MowWide = 20; Track = 0xB8683C; Land = 0x8A8F86;

            // blue pads, on top of them the screen with its light blue rail, white figures
            Wall(-60, 60, Azure, Of(Stuff.Pads, Pad, Pads), Of(Stuff.Fence, 0xB6CADB)); FoulWall(White, Of(Stuff.Pads, Pad));
            string[] t = { "340", "365", "440", "415", "370", "325" }; double[] at = { -42.6, -22.4, 0, 7.8, 17.9, 42.8 }; for (int i = 0; i < t.Length; i++) Sign(at[i], .9, 4.2, t[i], White);
            Poles(0xF4BE28, 92, true); Verge(); Dugouts(Pad, White, 0x1B2620); FoulPens(152, Pad);

            // lower deck: right behind the screen, all the way round
            Tier seats = new Tier { Rows = 13, Seats = new int[] { Orange, Seat, Seat, Seat, Seat }, People = .74, Ground = true, Face = Pad, Shell = Sheet, ShellOf = Stuff.Metal }, bench = seats.Copy(); bench.Kind = Sit.Benches; bench.Seats = new int[] { Bench }; bench.People = .85;
            double y0 = Pads - .6, d0 = 1.7; Deck(Walls, -45, L, d0, y0, seats); Deck(Walls, L, R, d0, y0, bench); Edge low = Deck(Walls, R, 45, d0, y0, seats); Tier foul = seats.Copy(); foul.Rows = 12; foul.Face = 0xD9D6CD; foul.FaceOf = Stuff.Plain; FoulSeats(45, foul);

            // upper deck with orange front rows and a light blue front; over right field it comes forward over the track, with lamps under its edge
            const double y = 29, set = 20, hang = -7.6; Tier up = new Tier { Rows = 3, Rise = 1.9, Seats = new int[] { Orange }, People = .34, Back = 0, Face = Azure, FaceHigh = 5, Posts = 25, PostRgb = Azure, Shell = -1, Lift = a => Dip(a, 6, 52, 100) }, rest = up.Copy(); rest.Rows = 11; rest.Seats = new int[] { Seat }; rest.People = .74; rest.Back = 3; rest.FaceHigh = 2; rest.Posts = 0; rest.Shell = Sheet; rest.ShellOf = Stuff.Metal;
            Tier first = up.Copy(); first.People = .5; Deck(Walls, 45, 54, set, y, first); Edge box = Deck(Walls, 54, 360 + L, set, y, up), u = Deck(Walls, 45, 360 + L, box.D, box.Y, rest); Tier over = rest.Copy(); over.Rows = 16; over.Rise = 1.4; over.Lift = null; double lip = Brim(R, 45, hang, y, 1.4, 3); Edge v = Deck(Walls, R, 45, lip, y + 4.2, over); Parting(lip - 9, y + 1.6, v.D + 1.4, v.Y + 3.6); Cheek(R, -1, lip, y + 4.2, over); Props(Walls, R + .5, 44.5, d0 + 1.4, a => y0, y - 1.6, 25, .55, Azure);
            Line edge = Walls.Part(R, 45).Even(hang, 10.5); for (int i = 0; i < edge.P.Count; i++) { Vec p = edge.At(i, hang + 1.1, y - 5.6); Still.Ink(0xDDE6EC, 47); Drum(Still, p, p.Y - .1, p.Y + .7, .95, .5, 8); Still.Ink(0xFFF8E2, 52); Still.Ball(p - Up * .25, .75, .55, .75, 4); }
            double y1 = u.Y + 11.5; Cover(Walls, 45, 360 + L, set + 3, u.D + 3, y1, y1 + 2, Roof0, White, 0xA9BCD2); Cover(Walls, R, 45, hang + 9, v.D + 3, y1, y1 + 2, Roof0, White, 0xA9BCD2); Props(Walls, 45, 360 + L, set + 5, a => y + 1.9 + Dip(a, 6, 52, 100), y1, 25, .42, Azure); Props(Walls, R + .4, 44.6, hang + 11, a => y + 4.6, y1, 25, .42, Azure);

            Outer = u.Y + 3; Band(Walls, 45, 315, u.D, -.5, 15, 0x3F68B0, 104); Band(Walls, 45, 315, u.D, 15, 16, 0xF4F5F2, 47); Band(Walls, 45, 315, u.D, 34, 38, Azure, 104); Slots(Walls, 45, 315, u.D, 0, 11, 31, 11, 0x27406E, 104); Slots(Walls, 45, 315, u.D, 21, 28.5, 15.5, 9, 0x5C6E80, 55);

            // centre: two decks of bleachers without a roof, the black board on top of the upper one, a plain blue panel on each side
            Tier high = bench.Copy(); high.Ground = false; high.Rows = 11; high.Rise = 1.6; high.Face = Pad; high.FaceHigh = 5; high.Posts = 25; high.PostRgb = Azure; Edge top = Deck(Walls, L, R, set, y, high);
            Vec m = Beyond(.4, top.D * 1.3 + 7, top.Y + 25), n = Home(m), x = RightOf(n); Panel(m - n * 4, n, 0, 0, 102, 38, 4, Night, 55); foreach (int s in new int[] { -1, 1 }) { Panel(m, n, 0, s * 18.7, 102, .8, .4, White, 47); Panel(m, n, s * 50.7, 0, .8, 38, .4, White, 47); Panel(m - n * 4, n, s * 61.5, -4.5, 20, 29, 3.4, Pad, 47); Panel(m - n * .6, n, s * 61.5, 9.6, 20, .8, .4, White, 47); Panel(m - n * .6, n, s * 71.1, -4.5, .8, 29, .4, White, 47); }
            Live(m + n * .4 - x * 11.5, n, 74, Amber); LampBoard(m + n * .4 + x * 38.5, 20, 34, "NY 2\nBOS 5\nBAL 0\nTOR 3\nCLE 1\nMIL 4", Amber, 0, 0, -1, 0, 0, n); Legs(m - n * 4, n, 122, top.Y - 12, m.Y - 18, 7, 1, Azure); LensBack = 2.7; LensAim = 11;

            // light towers of every width on the roof; the flagpole on the grass
            double[] ta = { -38, -22, 18.5, 32, 62, 96, -62, -96 }; int[] cols = { 7, 4, 4, 9, 6, 8, 8, 6 }; for (int i = 0; i < ta.Length; i++) { double d = ta[i] > R && ta[i] < 45 ? v.D : u.D; foreach (int k in cols[i] > 6 ? new int[] { -1, 1 } : new int[] { 0 }) if (k != 0) { Vec p = On(Walls, ta[i], d - 9, y1 + 1.5); Vec q = RightOf(Home(p)) * (k * cols[i] * 1.15); Shape g = Own(p); g.Ink(0xD5DDE2, 47); Beam(g, p + q, p + q + Up * 38, .5, 6); } Tower(On(Walls, ta[i], d - 9, y1 + 1.5), y1 + 42, cols[i], 4, Mast.Lattice, 0xD5DDE2, 6.5); }
            Vec pole = Beyond(-6.5, -7.5, 0); Fly(pole, 132, 24, Flag.Stars); Thin.Ink(0x2C4C94, 47); Drum(Thin, pole, 0, 11, .8, .75, 10); Thin.Ink(White, 47); Drum(Thin, pole, 11, 60, .72, .55, 10);

            // outside, only seen from high above: brick blocks and car parks of the old quarter
            Town(-180, 180, 150, 250, new Homes { Wide0 = 34, Wide1 = 60, Deep = 40, High0 = 24, High1 = 46, Gap = 16, Street = 96, Top = Top.Flat, Share = .8 }); Trees(-180, 180, 120, 330, 90, 6.5, Leaf.Round);
        }

        /// <summary>As in OldPark, but the pieces share their upright edges at the bends of the wall; otherwise a white line of the wall behind them shows at every bend.</summary>
        new void Band(Line line, double from, double to, double d, double y0, double y1, int rgb, int material)
        {
            Line l = line.Part(from, to); double run = 0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, 0) + l.Out[i].Unit * 1.65, b = l.At(i + 1, d, 0) + l.Out[i + 1].Unit * 1.65, x = (b - a).Unit, m = (l.At(i, d, 0) + l.At(i + 1, d, 0)) * .5 + Up * Outer; double len = (b - a).Length; if (len < .05) continue;
                Shape g = Still; foreach (int k in new int[] { -1, 0, 1 }) if (InTheWay(m + x * (k * 36))) g = Own(m + x * (k * 36)); g.Ink(rgb, material); Fence(g, a, b, y0, y1, y1, (l.Out[i] + l.Out[i + 1]).Unit, run); run += len;
            }
        }

        /// <summary>A low concrete wall that goes up through the seats where the upper deck of right field and the one beside the foul line meet: from depth d0 and height y0 to d1 and y1. It closes the crack between their ends.</summary>
        void Parting(double d0, double y0, double d1, double y1)
        {
            Line l = Walls.Part(R, 45), m = Walls.Part(45, 60); int n = l.P.Count - 1; Vec a0 = l.At(n, d0, y0), a1 = l.At(n, d1, y1), b0 = m.At(0, d0, y0), b1 = m.At(0, d1, y1), o = new Vec(a1.X - a0.X, 0, a1.Z - a0.Z).Unit, w = new Vec(o.Z, 0, -o.X) * .5, dn = Up * 6; if (Vec.Dot(b1 - a1, w) < 0) { b0 = a0; b1 = a1; } a0 = a0 - w; a1 = a1 - w; b0 = b0 + w; b1 = b1 + w;
            Still.Ink(0xCFCCC3, 47); Still.Quad(a0, b0, b1, a1, Up); Still.Ink(0xA9A69E, 44); Still.Quad(a0 - dn, a1 - dn, a1, a0, -w.Unit); Still.Quad(b0 - dn, b1 - dn, b1, b0, w.Unit); Still.Quad(a0 - dn, b0 - dn, b0, a0, -o); Still.Quad(a1 - Up * 30, b1 - Up * 30, b1, a1, o);
        }

        /// <summary>The front rows of the upper deck in right field, which hang over the track: orange boxes behind a light blue front. (The kit's Deck takes a deck in front of the wall for a mistake, however high it hangs.) Gives back the depth at which the rest begins.</summary>
        double Brim(double from, double to, double d, double y, double rise, int rows)
        {
            Line l = Walls.Part(from, to); double run = 0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec o = (l.Out[i] + l.Out[i + 1]).Unit, n = -o; double len = (l.At(i + 1, d) - l.At(i, d)).Length; if (len < .05) continue; for (int k = 0; k < rows; k++)
                {
                    double d0 = d + k * 3.3, h = y + k * rise; Vec a = l.At(i, d0, h), b = l.At(i + 1, d0, h), c = l.At(i + 1, d0 + 3.3, h), e = l.At(i, d0 + 3.3, h), dy = Up * (k == 0 ? .4 : rise); Still.Ink(0xC4C1B8, 44); Still.Quad(a - dy, b - dy, b, a, n); Fl(Still, a, b, c, e, run, len); double t = k == 0 ? .5 : .34; Vec m0 = Vec.Mix(a, e, t), m1 = Vec.Mix(b, c, t), k0 = Vec.Mix(a, e, t + .28), k1 = Vec.Mix(b, c, t + .28); Still.Ink(Orange, 48); Strip(Still, m0 + Up * 1.15, m1 + Up * 1.15, k1 + Up * 1.15, k0 + Up * 1.15, Up, run, len); Strip(Still, k0 + Up * 1.15, k1 + Up * 1.15, k1 + Up * 2.35 - n * .25, k0 + Up * 2.35 - n * .25, n, run, len);
                    int seats = (int)(len / 2.45); for (int j = 0; j < seats; j++) if (((int)run + j * 7 + k * 5 + i * 3) % 11 < 5) { Vec p = Vec.Mix(Vec.Mix(a, b, (j + .5) / seats), Vec.Mix(e, c, (j + .5) / seats), t + .1); Fan(p, new Vec(0, 0, 90) - p, 1.22, 9000 + (int)(run / 58), n); }
                }
                Vec f = l.At(i, d, y), g = l.At(i + 1, d, y), z = l.At(i, d + rows * 3.3, y + rows * rise - 1), z1 = l.At(i + 1, d + rows * 3.3, y + rows * rise - 1); Still.Ink(Azure, 47); Fence(Still, f + n * .3, g + n * .3, y - 5, y + 1.2, y + 1.2, n, run); Still.Ink(Mul(Azure, 1.1), 47); Still.Quad(f + n * .35 + Up * 1.2, g + n * .35 + Up * 1.2, g + o * .5 + Up * 1.2, f + o * .5 + Up * 1.2, Up); Still.Quad(f + o * .5, g + o * .5, g + o * .5 + Up * 1.2, f + o * .5 + Up * 1.2, o); Still.Ink(0xD5DDE2, 47); Still.Quad(f - Up * 5, g - Up * 5, z1, z, -Up); run += len;
                if (i == 0 || i == l.P.Count - 2) { Vec p = i == 0 ? f : g, q = i == 0 ? z : z1; Still.Ink(Azure, 47); Still.Quad(p - Up * 5, q - Up * .5, q + Up * 1.8, p + Up * 1.2, (f - g).Unit * (i == 0 ? 1 : -1)); }
            }
            return d + rows * 3.3;
        }
    }
}

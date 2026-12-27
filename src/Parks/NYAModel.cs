using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Yankee Stadium, New York, 1986: three steep decks of blue seats without a post, an unbroken row of lamps along the rim, deep left centre with bullpens and monuments behind the royal blue wall, black empty blocks in dead centre, and behind the bleachers one long wall of boards that carries the white frieze.</summary>
    sealed class NYAModel : OldPark
    {
        const int Royal = 0x2650A8, Seat = 0x3868AE, Stone = 0xDAD5C7, Pale = 0xEDEBE1, Bench = 0x8FB0D6, Night = 0x1B1E23, Amber = 0xFFB13B, Red = 0xC93A33, Screen0 = 0x2F6F4C, Lawn0 = 0x5E9A3C;
        const double End = 33, Top0 = 35, Court = 31, CourtTop = 17.4, Depth = 69, Low0 = 39, High0 = 65;      // where the decks and the upper deck end; depth of the low court behind the wall in left centre, height of its rear wall; the wall of boards: depth, lower and upper edge
        public NYAModel(Render r) : base(r) { }

        /// <summary>Would a lamp head here, turned to the middle of the field, look at the field camera? The roof is left out of that picture, so the lamps on it must be too.</summary>
        bool Fronts(double a, double d) { Vec p = On(Walls, a, d, 0); return new Vec(-p.X, 0, 90 - p.Z).Unit.Z < -.17; }

        protected override void Build()
        {
            // hazy summer over a big city
            Weather(Day.Hazy); SkyTop = 0x4680C8; SkyMid = 0x8DB9DF; SkyLow = 0xE4E6DC; Clouds = .4; HazeThick = .26; Mower = Mow.Chequer; Track = 0xA8603E; Land = 0x7F8478;

            Wall(-60, 60, White, Of(Stuff.Pads, Royal)); FoulWall(White, Of(Stuff.Pads, Royal)); string[] t = { "312", "379", "411", "410", "385", "353", "310" }; double[] at = { -42.5, -29.6, -16.6, 0, 15.6, 28.6, 42.5 }; for (int i = 0; i < t.Length; i++) Sign(at[i], 1.9, 3.9, t[i], White);
            Poles(0xF4B51E, 88, true); Verge(); Dugouts(0xD9DBD8, White, 0x1B2620);

            // three decks from pole to pole: they go round both corners and end in the outfield; no posts, a narrow roof only over the last rows, lamps along the whole rim
            Tier low = new Tier { Rows = 13, Seats = new int[] { Seat }, People = .74, Shell = -1 }, mid = new Tier { Rows = 6, Rise = 1.6, Seats = new int[] { Seat }, People = .74, Face = Pale, FaceHigh = 5, Shell = -1, Lift = a => Dip(a, 7, 52, 100) }, up = new Tier { Rows = 16, Rise = 2.2, Seats = new int[] { Seat }, People = .6, Face = Pale, FaceHigh = 5, Shell = Stone, Lift = a => Dip(a, 7, 52, 100) };
            Edge e = FoulSeats(End, 360 - End, low), m = Deck(Walls, End, 360 - End, e.D - 9, e.Y + 9, mid), u = Deck(Walls, Top0, 360 - Top0, m.D - 9, m.Y + 9.5, up); Rears(e, m); double y1 = u.Y + 12; Cover(Walls, 45, 315, u.D - 25, u.D + 4, y1 + 1.5, y1, 0xDFE0DB, Royal, 0xAEB8C0); Outer = u.Y + 3; Slots(Walls, 45, 315, u.D, 9, 62, 12.6, 3.4, 0x8C8677, 47); Band(Walls, 45, 315, u.D, 65.5, 67, 0xEDE9DC, 47); Band(Walls, 45, 315, u.D, -.5, 6, 0xB9B3A3, 44); double l0 = 45, l1 = 315; while (l0 < 70 && Fronts(l0, u.D - 24)) l0 += .25; while (l1 > 290 && Fronts(l1, u.D - 24)) l1 -= .25; LampRow(Walls, l0, l1, u.D - 24, y1 + 1.5, 14.8, 4, 1, 1.4);

            // left: bleachers, then the low court with bullpens, lawn, monuments and the tall flagpole, bleachers behind it
            Tier wood = new Tier { Rows = 20, Kind = Sit.Benches, Seats = new int[] { Bench }, People = .88, Ground = true, Face = Stone, Shell = -1 }; Deck(Walls, -End, -28, 1.5, HighAt(Beyond(-30, 0, 0).X), wood); Cheek(-28, 1, 1.5, HighAt(Beyond(-30, 0, 0).X), wood); Cheek(-End, 1, e.D - 9, e.Y + 9, mid); Cheek(End, -1, e.D - 9, e.Y + 9, mid); Cheek(-Top0, 1, m.D - 9, m.Y + 9.5, up); Cheek(Top0, -1, m.D - 9, m.Y + 9.5, up);
            Pens(-28, -22.5, 1, Of(Stuff.Boards, Screen0), White); Pens(-22.5, -17, 2, Of(Stuff.Boards, Screen0), White); Bank(Walls, -28, -17, PenBack + .8, .4, Court + .5, .4, 0xC2A78A, 44); Bank(Walls, -17, -9, .5, .5, Court + .5, .5, Lawn0, 81); Bank(Walls, -28, -9, Court + .8, CourtTop - .5, Court + 1.7, CourtTop - .5, 0xB9B5AB, 44); WallAt(Walls, -28, -9, Court, 0, CourtTop, White, Of(Stuff.Cast, 0xE8E4D7)); WallAt(Walls, -17, -9, Court - .5, 0, 9, -1, Of(Stuff.Boards, Screen0)); Tier far = wood.Copy(); far.Rows = 11; far.Rise = 1.5; Deck(Walls, -28, -9, Court + 1.55, CourtTop, far);
            Monuments(); Fly(Beyond(-15.6, 30, 0), 122, 26, Flag.Stars);

            // dead centre: three empty black blocks between white rails; right: bleachers down to the wall
            double c = HighAt(0); Tier eye = wood.Copy(); eye.People = 0; eye.Seats = new int[] { 0x31363D }; eye.Concrete = 0x3A4048; eye.BackRgb = 0x3A4048; Edge b = Deck(Walls, -9, 8, 1.5, c, eye); Cheek(-9, -1, 1.5, c, eye); foreach (double a in new double[] { -8.9, -3.3, 2.3, 7.9 }) Rail(Walls, a, 1.7, c + .2, b.D, b.Y, 3.2, White); Deck(Walls, 8, 17, 1.5, c, wood); Deck(Walls, 17, End, 1.5, HighAt(Beyond(20, 0, 0).X), wood); Cheek(17, -1, 1.5, HighAt(Beyond(20, 0, 0).X), wood);

            Boards0(); Behind();
        }

        /// <summary>The walls behind the last rows of the two lower decks, up to the deck above: without them one sees the street between the decks beside the foul poles. They sink with the decks.</summary>
        void Rears(Edge low, Edge mid)
        {
            foreach (int s in new int[] { -1, 1 }) for (double a = End; a < 75; a += 6) { double b = a + 6, y = Dip(b, 7, 52, 100); WallAt(Walls, s < 0 ? -b : a, s < 0 ? -a : b, low.D + .75, low.Y + .5, low.Y + 11.5 + y, -1, Of(Stuff.Cast, Stone)); double c = Math.Max(a, Top0); WallAt(Walls, s < 0 ? -b : c, s < 0 ? -c : b, mid.D + .75, mid.Y + .5 + y, mid.Y + 12.5 + y, -1, Of(Stuff.Cast, Stone)); }
        }

        /// <summary>Three upright stones without names between a path and the hedge.</summary>
        void Monuments()
        {
            foreach (double a in new double[] { -13.4, -12, -10.6 }) { Vec p = Beyond(a, 26, .4), n = Home(p), x = RightOf(n); Still.Ink(0xC9BDB0, 44); Slab(Still, p + Up * .5, x * 3.1, Up * .5, n * 1.7); Slab(Still, p + Up * 4.6, x * 2.3, Up * 3.7, n * .9); Disc(p + Up * 8.3 + n * .9, n, 2.3, 1.8, 0xC9BDB0, 16); Panel(p + n * .9, n, 0, 5.3, 2.9, 3.6, .2, 0x7E6238, 47); }
            Bank(Walls, -17, -9.4, 13, .56, 17, .56, 0xC98A62, 85); Hedge(Walls, -17, -9.2, Court - 3.4, .4, 2.6, 2, 0x3C7F3E);
        }

        double Wide(double a, double b) { return (On(Walls, b, Depth, 0) - On(Walls, a, Depth, 0)).Length; }
        void Field0(double a, double b, int rgb) { WallAt(Walls, a, b, Depth, Low0, High0, -1, Of(Stuff.Plain, rgb)); }
        /// <summary>The long wall behind the bleachers: plain panels and black boards side by side, the white frieze with small flags on top, in dead centre the taller black box with the running game.</summary>
        void Boards0()
        {
            const double B0 = -4.6, B1 = 4.6; double d = Depth; WallAt(Walls, -End, End, d + .6, 0, Low0, -1, Of(Stuff.Cast, Stone)); int[] c = { Royal, 0xF1EEE4, Night, 0xF1EEE4, Night, Red, Night, Red, Royal, 0xF1EEE4, Royal }; double[] a = { -End, -29.4, -25.8, -20.4, -17.8, 0, 7.4, 19.4, 22.8, 26.6, 28, End }; a[5] = B0; int j = 0; for (int i = 0; i < c.Length; i++, j++) { double p = i == 5 ? B1 : a[i], q = a[i + 1]; Field0(p, q, c[i]); }
            Arches(Walls, -End, B0, d - .4, High0, 11, 12, 1.6, 1.3, Pale); Arches(Walls, B1, End, d - .4, High0, 11, 12, 1.6, 1.3, Pale); foreach (int s in new int[] { -1, 1 }) { double p = s < 0 ? -End : B1, q = s < 0 ? B0 : End; WallAt(Walls, p, q, d - .9, High0 + 11.6, High0 + 13, White, Of(Stuff.Plain, Pale)); WallAt(Walls, p, q, d - .9, High0 - .6, High0 + .6, White, Of(Stuff.Plain, Pale)); Slats(p, q); Pennants(Walls, p + 2, q - 2, d + .4, High0 + 12.8, 28, 8, 6.5); }
            // black boards: other games; the line score and the clock; the video board
            Vec m = Front0(-23.1, 33, 52), n = Home(m); LampBoard(m, 31, 21, "BOS 3|TOR 1\nDET 5|CLE 2\nMIL 0|BAL 4\nCHI 2|MIN 2", Amber, 0x23272D, 0, 1); m = Front0(-12, 42, 52); LampBoard(m, 40, 15, "~|{innings}|R|H\n~{away}|{awayline}|{awayruns}|{awayhits}\n~{home}|{homeline}|{homeruns}|{homehits}", Amber, 0x23272D, 0, 1.6); m = Front0(-6.9, 13, 52); Clock(m, 5.8, 0xF7F3E4, White);
            m = Front0(13.4, 55, 52); n = Home(m); Panel(m - n * 3, n, 0, 0, 55, 25.4, 3, 0x23272D, 55);
            Vec k = On(Walls, 0, d - 13, Low0 + 22); Board(k, 72, Night, 0, 3.4, Amber); Live(m + n * .3, n, 50, -1); Vec h = Home(k); Panel(k - h * 4.9, h, 0, 0, 80, 45, 4, White, 47); Panel(k - h * 2, h, 0, -29, 77, 15, 3, 0x2A2E35, 47); LensBack = 3.5; LensRight = 0;
        }
        /// <summary>A place in front of the wall of boards for a flat board so wide: near enough to home that the wall, which bends, does not come through it.</summary>
        Vec Front0(double angle, double wide, double y) { Vec m = On(Walls, angle, Depth, y), n = Home(m); double most = 0, half = Math.Atan2(wide / 2, m.Length) * 180 / Math.PI; for (int i = -4; i <= 4; i++) { Vec q = On(Walls, angle + half * i / 4, Depth, y) - m; most = Math.Max(most, q.X * n.X + q.Z * n.Z); } return m + n * (most + 3.4); }
        /// <summary>The upright slats over the arches of the frieze.</summary>
        void Slats(double from, double to) { Line l = Walls.Part(from, to).Even(Depth - .5, 11); Still.Ink(Pale, 47); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, Depth - .7, High0 + 12), b = l.At(i + 1, Depth - .7, High0 + 12), x = (b - a).Unit, n = Norm(a, b); Slab(Still, a - Up * 4 + n * .3, x * .9, Up * 5.6, n * .5); Still.Ball(a + Up * 2.2, .8, 1.2, .8, 4); double w = (b - a).Length; for (int j = 0; j < 6; j++) { double u = (j + 1) / 7.0, low = 5.2 - 3.4 * Math.Sin(u * Math.PI); Vec q = Vec.Mix(a, b, u) - n * .5; Slab(Still, q - Up * (12 - 12 + low / 2 + 1.2 + 1.6 * (1 - Math.Abs(u * 2 - 1))), x * .22, Up * (low / 2 + 1.4), n * .25); } } }

        /// <summary>The Bronx: the court house of light stone with its upright strips of windows, the round chimney, flats, and the elevated railway behind right field.</summary>
        void Behind()
        {
            Vec p = Beyond(15.5, 330, 0), n = Home(p), x = RightOf(n); const double W = 170, H = 176, D = 90; Vec f = p + n * (D / 2); Far.Ink(0xE2D2AE, 103); Slab(Far, p + Up * (H / 2), x * (W / 2), Up * (H / 2), n * (D / 2)); Slab(Far, p + Up * (H * .45), x * (W / 2 + 13), Up * (H * .45), n * (D / 2 - 14)); Far.Ink(0x5C5648, 47); for (int i = 0; i < 13; i++) Slab(Far, f + x * ((i - 6) * 11.6) + Up * (H * .5), x * 2.7, Up * (H * .37), n * .4); Far.Ink(0xF0E4C6, 47); Slab(Far, p + Up * (H - 4), x * (W / 2 + 1.4), Up * 2.6, n * (D / 2 + 1.4)); Slab(Far, p + Up * (H + 1.4), x * (W / 2 - 6), Up * 2, n * (D / 2 - 6));
            Vec c = Beyond(.4, 150, 0); Far.Ink(0x6B5348, 47); Drum(Far, c, 0, 158, 9, 7.4, 16); Far.Ink(0xD9D2C2, 47); foreach (double y in new double[] { 118, 124, 130 }) Drum(Far, c, y, y + 2, 7.95, 7.9, 16); Far.Ink(0xE4DFD2, 47); Drum(Far, c, 155, 159, 8.1, 8.1, 16);
            Homes flats = new Homes { Wide0 = 50.4, Wide1 = 75.6, Deep = 50, High0 = 66, High1 = 118, Gap = 14, Street = 110, Top = Top.Flat, Walls = new int[] { 0xA4543F, 0xB4694D, 0xC29A74, 0x9C5B49 } }; Town(-60, -5, 240, 480, flats); Town(24, 62, 330, 560, flats); Town(66, 294, 200, 330, flats);
            Road(30, 28, true, 6, 0x6E8294, At(8, 720, 0), At(24, 560, 0), At(44, 470, 0), At(66, 470, 0), At(88, 560, 0)); Trees(-60, 60, 140, 230, 50, 6.5, Leaf.Round); Trees(60, 300, 150, 200, 40, 6.5, Leaf.Round);
        }
    }
}

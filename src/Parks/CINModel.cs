using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>Riverfront Stadium, Cincinnati, 1986: a closed round bowl in four colours, blue, green, yellow and a steep red upper deck in two tiers; a low, very dark green wooden wall with yellow metres above the feet and an empty recess behind it, dark red turf as track, a long lamp board under the roof ring.</summary>
    sealed class CINModel : RoundModel
    {
        const int Wood = 0x2C5C48, Blue = 0x2F62B4, Green = 0x35955A, Gold = 0xE8C838, Red = 0xC9362F, White1 = 0xECEBE4, Rust = 0x93403A, Shade = 0x5B6A66, Black1 = 0x1B1F21, Amber = 0xFFB13B, Grey = 0xD4D3CC;
        const double Gap = 15.5;        // so far to both sides of centre the long board takes the place of the last rows
        public CINModel(Render r) : base(r) { }

        protected override void Build()
        {
            // a hot, hazy day on the Ohio; carpet with a wide dark red track beside the foul lines, narrow along the outfield wall
            Weather(Day.Hazy); SkyTop = 0x4F8ACB; SkyMid = 0x92BEE2; Carpet(0x3A8052, 0x46935E, Rust); TrackWide = 5; TrackSide = 15; FoulPens(150, 0x7A5A3C); Mounds(150, 0xB5683F);

            // the plywood wall with its yellow line; metres above feet
            Wall(-60, 60, Yellow, Of(Stuff.Boards, Wood)); FoulWall(White1, Of(Stuff.Boards, Wood)); string[] m = { "100.58", "114.30", "123.13", "114.30", "100.58" }, f = { "330", "375", "404", "375", "330" }; double[] at = { -42.6, -22.6, 0, 22.6, 42.6 }; for (int i = 0; i < 5; i++) if (i == 2) { Centre(f[2], .7, 3.9, Yellow); Centre(m[2], 5.2, 2.4, Yellow); } else { Sign(at[i], .7, 3.9, f[i], Yellow); Sign(at[i], 5.2, 2.4, m[i], Yellow); }
            Poles(0xF7CB2B, 74, true); Dugouts(Red, White1, 0x232B2E);

            // where hit number 4,192 fell
            Vec hit = At(-15.5, 226, .12); Spot(hit, 11, 3); Letters(hit, new Vec(0, 1, -.02), 7.5, "4192", White);

            double cut; Line ring = RimAt(Ring(12.6, 181, 181, 189, 216, 233, 239), 58.6, out cut);
            // behind the wall the empty recess under the stands, its lower part a plain grey-green; in right field a block of seats fills it
            Bank(Walls, -45, 45, .8, .4, 22, .4, 0x74827C, 44); WallAt(ring, -180, 180, 2.6, 0, 15, -1, Of(Stuff.Cast, 0x7F8C86)); Deck(Walls, 22, 45, 1.5, HighAt(0), new Tier { Rows = 3, Seats = new int[] { Green }, Ground = true, Shell = -1, Back = 0, People = .75 });
            WallAt(ring, -8, 8, -2, 0, 17.2, 0x35664F, Of(Stuff.Canvas, 0x2E5A48));

            // the rings: blue from pole to pole round behind home, green, a shaded open level with a few yellow rows, the red upper deck in two tiers
            LowerBowl(ring, new Tier { Rise = .9, Seats = new int[] { Blue }, People = .5, Shell = -1 }, 15, 0x8D9893);
            Edge g = Deck(ring, -180, 180, 0, 18, new Tier { Rows = 8, Seats = new int[] { Green }, People = .4, Face = White1, FaceHigh = 5, Shell = -1, Back = 2, EyeFrom = -8, EyeTo = 8, EyeRgb = 0x2E5A48 });
            Edge y = Deck(ring, -180, 180, 16, 38, new Tier { Rows = 4, Rise = 1.3, Seats = new int[] { Gold }, People = 0, Face = White1, FaceHigh = 3.6, Shell = -1, Back = 5, BackRgb = 0xA9A8A0 });
            Edge a = Deck(ring, -180, 180, 21, 53, new Tier { Rows = 8, Rise = 2, Seats = new int[] { Red }, People = .4, Face = White1, FaceHigh = 5, Shell = -1, Back = 2 });
            Edge b = Deck(ring, Gap, 360 - Gap, a.D + 1.2, a.Y + 3, new Tier { Rows = 7, Rise = 2.2, Seats = new int[] { Red, 0xB92F2A }, People = .3, Face = White1, FaceHigh = 3, Shell = Grey, Back = 5, BackRgb = 0xC8C6BE }); Exits(ring, Gap + 3, 60, a.D + 7.8, a.Y + 7.4, 60); Exits(ring, -60, -Gap - 3, a.D + 7.8, a.Y + 7.4, 60);

            // the light roof ring with two rows of lamps on its edge all the way round, red flags, the biggest one in centre
            double top = b.Y + 19; Under(ring, 0xA9A8A0); LensHigh = 46; Lay(ring, cut, -180, 180, b.D - 13, b.D + 1, top, top - 2, 0xC6C4BA, White1, 2.3, new Edge(b.D + .5, b.Y + 5), Gap); Facade(ring, b.D + 1.45, b.Y + 4.7, 25, 4.4, 2.4, 0xDAD8CF, 0x6B7779, 0, 15, 30, 43, 58, 70); Ribs(ring, cut, b.D - 9.8, b.D + 1, top - .45, top - 2, 26, 0xB2B0A6); Band(ring, cut, b.D - 11.5, top + .2, top + 8.4, Housing); Lamps(ring, cut, b.D - 11.6, top + 2.4, 4.6, 1.5); Lamps(ring, cut, b.D - 11.6, top + 6.2, 4.6, 1.5);
            foreach (double w in new double[] { -40, -30, -20, -10, 10, 20, 30, 40 }) Fly(On(ring, w, b.D - 8, top - 1), 22, 13, Flag.Plain, Red, Red); Fly(On(ring, -1.05, b.D - 8, top - 1), 24.5, 15, Flag.Stars);

            // the long black board at the back of the red deck, right under the roof; blank green panels at both ends
            WallAt(ring, -Gap - .5, Gap + .5, b.D + .3, 0, top - 3, -1, Of(Stuff.Cast, Grey)); Vec c = On(ring, 0, a.D + 14, a.Y + 20.5), n = new Vec(0, 0, -1); Plinth(c, n, 128, a.Y, c.Y - 12.8, 0xBDBBB2); Box(c, n, 134, 25, 4, Black1, White1); Live(c + n * .3, n, 48, -1);
            LampBoard(c + n * .2 - RightOf(n) * 45, 40, 20, "<AT BAT  {batter}\n<PITCHER  {pitcher}\n{inning}\nTIME {time}", Amber, 0, 0, -1, 0, 0, n); LampBoard(c + n * .2 + RightOf(n) * 45, 40, 20, "RUNS\n{away}|{awayruns}\n{home}|{homeruns}", Amber, 0, 0, -1, 0, 0, n);
            foreach (int s in new int[] { -1, 1 }) foreach (Facet q in Facets(ring, s < 0 ? -Gap + .6 : 10.6, s < 0 ? -10.6 : Gap - .6, 1, a.D + 5, a.Y + 17)) Panel(q.Mid, q.N, q.Wide, 21, 0x3A7D5C, White1);

            Outside(ring);
        }

        /// <summary>The exits among the red seats: concrete boxes with a dark opening, wide and high enough that no seat and no head comes out of them.</summary>
        void Exits(Line line, double from, double to, double d, double y, double step)
        {
            Line l = line.Part(from, to).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), m = (a + b) * .5, x = (b - a).Unit, n = -((l.Out[i] + l.Out[i + 1]).Unit); if (Blocks(m + Up * 7)) continue; Still.Ink(0xC4C1B8, 44); Slab(Still, m - n * 3.3 + Up * 3.8, x * 5.2, Up * 4.4, n * 3.3); Still.Ink(0x4A5054, 47); Vec q = m + n * .08; Still.Quad(q - x * 2.7 + Up * .2, q + x * 2.7 + Up * .2, q + x * 2.7 + Up * 5.6, q - x * 2.7 + Up * 5.6, n); }
        }

        /// <summary>The river behind the stadium with its blue hanging bridge, the green hills of the other bank, the towers of the city behind home.</summary>
        void Outside(Line ring)
        {
            Land = 0x6E9A54; Field(-75, 75, 560, 900, 0x5E8FA8, 94); Hills(-80, 80, 960, 170, w => 70 + 16 * Math.Sin(w * .11 + 1) + 8 * Math.Sin(w * .31), 0x6B9A5C); Grove(ring, -70, 70, 92, 170, 130, 7.5); Grove(ring, 70, 290, 95, 190, 90, 8);
            Vec x = new Vec(.42, 0, .91), s = new Vec(.91, 0, -.42), a = new Vec(-430, 14, 470); Far.Ink(0x7C878B, 75); Slab(Far, a + x * 230, x * 260, Up * 1.4, s * 13); Far.Ink(0x3F7FB8, 47); foreach (int k in new int[] { -1, 1 })
            {
                foreach (double t in new double[] { 90, 370 }) { Far.Ink(0xC9B595, 85); Slab(Far, a + x * t + s * (k * 14) + Up * 38, x * 7, Up * 54, s * 5); if (k == 1) Slab(Far, a + x * t + Up * 84, x * 7, Up * 8, s * 14); }
                Far.Ink(0x3F7FB8, 47); Vec last = new Vec(); for (int i = 0; i <= 26; i++) { double t = -30 + i * 20, u = t < 90 ? (t + 30) / 120 : t > 370 ? (490 - t) / 120 : Math.Abs(t - 230) / 140, h = t < 90 || t > 370 ? 78 * u * u : 8 + 70 * u * u; Vec p = a + x * t + s * (k * 14) + Up * (h + 4); if (i > 0) Beam(Far, last, p, 1.3, 5); if (i % 2 == 0) Beam(Far, p, a + x * t + s * (k * 14), .5, 4); last = p; }
            }
            CarPark(At(100, 470, 0), 200, 372, .5, 90); CarPark(At(-100, 470, 0), 200, 372, .5, 90); Town(150, 210, 210, 420, new Homes { Front = Front.Office, Top = Top.Flat, High0 = 60, High1 = 170, Wide0 = 40, Wide1 = 70, Deep = 45, Gap = 26, Street = 90, Walls = new int[] { 0xCFC4AC, 0xB9A58C, 0x8FA3B4, 0xD8D3C6 } });
        }
    }
}

using System;
using RbiSeason.App;

namespace RbiSeason.Parks
{
    /// <summary>San Diego Jack Murphy Stadium, 1986: a tall concrete horseshoe with orange and brown seats closed round left field, open in right: there one low block of brown benches, the scoreboard tower between two concrete pillars and the dry slopes of the valley. All round, the old green concrete wall stands right behind the low dark fence.</summary>
    sealed class SDNModel : WestModel
    {
        const int Fence0 = 0x2C5540, Old = 0x5C9468, Gold = 0xF2CB2E, Field0 = 0xDB5A34, Brown = 0x7E4F30, Orange = 0xE88436, Dark0 = 0x5E3630, Stone = 0xBDB9AE, Dry = 0xA9905C, Bush0 = 0x7C8F4A;
        const double Hole = 7.5, Low1 = 39.6, Foot0 = 34, Old0 = 19.4;        // left end of the bleachers, where the horseshoe begins again; depth of the old wall beside the lines, its height
        public SDNModel(Render r) : base(r) { }

        static double Valley(double a) { return 104 + 30 * Math.Exp(-(a - 34) * (a - 34) / 500) + 7 * Math.Sin(a * .17) + 4 * Math.Sin(a * .43 + 1); }
        static double Green(double a) { return 34 + 8 * Math.Sin(a * .21 + 2) + 5 * Math.Sin(a * .5); }

        /// <summary>Where the old concrete wall stands: 3 feet behind the fence at the poles, 14 in centre, and behind the field seats along the lines.</summary>
        double Behind0(double a, Vec p, Vec o)
        {
            double half = 145, u = Math.Abs(p.X) / half, near = (3.35 + 11.2 * Math.Max(0, Math.Cos(Math.Min(1, u) * Math.PI / 2))) * o.Unit.Z / o.Length; if (Math.Abs(a) <= 46) return Math.Max(2.4, near); Vec[] c = Corners(); double t = Math.Min(1, (p - (a < 0 ? c[0] : c[c.Length - 1])).Length / 120); return 2.4 + (Foot0 - 2.4) * t * t * (3 - 2 * t);
        }

        protected override void Build()
        {
            // mild sea air, dry slopes, the grass mown in squares
            Weather(Day.Clear); SkyTop = 0x3F83D2; SkyMid = 0x86BCE8; SkyLow = 0xE9EADF; Clouds = .3; Haze = 0xE0E0D4; HazeThick = .2; Track = 0xB08357; Dirt0 = 0xB5794C; Mower = Mow.Chequer; Land = 0x9A9A58;

            // the low fence with its yellow line and figures
            Wall(-60, 60, Gold, Of(Stuff.Canvas, Fence0)); FoulWall(Gold, Of(Stuff.Pads, Fence0)); foreach (int s in new int[] { -1, 1 }) { Sign(s * 42.6, 2.2, 4.2, "327", Gold); Sign(s * 25.6, 2.2, 4.2, "370", Gold); } Sign(0, 2.2, 4.2, "405", Gold);
            Poles(0xF7CB2B, 66, true); Dugouts(0x3C6B4B, Stone, 0x1F2A22); FoulPens(168, 0x6B4A30);

            // field seats beside the lines; they grow narrow towards the poles, where the old wall comes forward
            Bank(Walls, -46, 46, .7, .15, 16, .15, 0xA67E56, 81); Line old = Shifted(Behind0); FoulSeats(46, new Tier { Rows = 9, Seats = new int[] { Field0 }, People = .5, Shell = -1, Back = 0 });
            // the horseshoe on the old green wall: brown seats, two orange decks, bare concrete in front of them
            Tier plaza = new Tier { Rows = 9, Seats = new int[] { Brown }, People = .46, Ground = true, Face = Old, FaceOf = Stuff.Cast, Shell = Stone };
            Edge e = Deck(old, Low1, 352, 0, Old0, plaza); Edge club = Deck(old, Low1, 364.6, e.D - 7, e.Y + 10.5, new Tier { Rows = 5, Rise = 1.7, Seats = new int[] { Orange }, People = .44, Face = Stone, FaceOf = Stuff.Cast, FaceHigh = 5, Shell = Stone });
            Edge top = Deck(old, 41, 353, club.D - 7, club.Y + 10.5, new Tier { Rows = 11, Rise = 2.05, Seats = new int[] { Orange }, People = .38, Face = Stone, FaceOf = Stuff.Cast, FaceHigh = 5, Shell = Stone });
            foreach (int k in new int[] { 0, 1 }) { int n0 = Still.N; double a = k == 0 ? 52 : 312, b = k == 0 ? 312 : 353; Roof(old, a, b, top.D - 11, top.D + 2, top.Y + 13, top.Y + 13, 0xCFCBC0, Stone); LampRow(old, a + 1, b - .5, top.D - 9, top.Y + 13.2, 27, 3, 1, 1.2); Raise(n0); }

            // dead centre: covered seats and a dark sheet over the old wall; the stair block where the club deck ends, with the flagpole
            Deck(old, -8, Hole, 0, Old0, new Tier { Rows = 9, Kind = Sit.Cover, Seats = new int[] { 0x34503F }, People = 0, Ground = true, Face = Old, FaceOf = Stuff.Cast, Shell = Stone }); WallAt(old, -3.4, 3.4, -.35, 0, 21, -1, Of(Stuff.Canvas, 0x2A4436)); foreach (double a in new double[] { -8, Hole }) WallAt(old, a - .13, a + .13, -.12, 0, Old0, -1, Of(Stuff.Cast, Old));       // battens over the joints of the old wall
            Vec st = On(old, 5.95, 37, 0); House(st, 19, 28, 68, Front.Cast, Stone, Top.Flat, 0xA9A59A); Fly(new Vec(st.X, 68, st.Z), 44, 19, Flag.Stars);

            // right field: one low block of dark brown benches, the only thing between the fence and the valley
            Edge low = Deck(old, Hole, Low1, 0, Old0, new Tier { Rows = 12, Kind = Sit.Benches, Seats = new int[] { Dark0, 0x7A4436 }, People = .5, Ground = true, Face = Old, FaceOf = Stuff.Cast, Shell = Stone, BackRgb = Stone });
            Bank(old, Hole + .6, Low1, low.D + 1, 9, low.D + 24, -.3, 0x8F9A54, 81, 8); Tower0(Beyond(24, 86, 0), low.Y);

            // spiral ramps of concrete outside
            int ramps = Still.N; foreach (double a in new double[] { -64, -27, 64, 104, 256 }) Ramp(On(old, a, top.D + 24, 0), 23, 72); Stay(ramps);

            // Mission Valley: bush at the foot, dry slopes with houses, a road, car parks round the stadium
            Rolling(-112, 112, 560, 220, Valley, Dry, 81, .1, 18); Rolling(-112, 112, 440, 110, Green, Bush0, 81, 0, 18);
            Town(30, 52, 300, 420, new Homes { Front = Front.Wood, Wide0 = 26, Wide1 = 34, Deep = 26, High0 = 13, High1 = 17, Gap = 34, Street = 58, Share = .7, Walls = new int[] { 0xF0EADA, 0xE7DCC2, 0xEFE3D0 }, Roofs = new int[] { 0xB5563A, 0xA84E38 } });
            Town(8, 18, 330, 400, new Homes { Front = Front.Wood, Wide0 = 26, Wide1 = 34, Deep = 26, High0 = 13, High1 = 17, Gap = 44, Street = 66, Share = .6, Walls = new int[] { 0xF0EADA, 0xE7DCC2 }, Roofs = new int[] { 0xB5563A } });
            CarPark(At(100, 408, 0), 380, 66, .4, 90); CarPark(At(-100, 408, 0), 380, 66, .4, 90); CarPark(At(28, 424, 0), 150, 62, .5, -27); CarPark(At(-48, 406, 0), 260, 62, .5, 48); Trees(4, 60, 120, 300, 80, 5.6, Leaf.Round, 0x6C8F42, 0x7C9A4C, 0x5D8440); Trees(8, 60, 240, 420, 90, 3, Leaf.Bush, 0x77904A, 0x8A9A52, 0x9C9A58); Trees(55, 305, 150, 260, 90, 7, Leaf.Round);
        }
        protected override double LandAt(Vec p) { return Math.Max(base.LandAt(p), Math.Max(Roll(p, 560, 220, Valley, .1), Roll(p, 440, 110, Green)) - .5); }

        /// <summary>A round ramp outside the stand: floors with a parapet about a thick core.</summary>
        void Ramp(Vec foot, double r, double high) { Still.Ink(Mul(Stone, .82), 44); Drum(Still, foot, 0, high - 4, r * .8, r * .8, 18); Still.Ink(Stone, 44); for (double y = 0; y < high; y += 10) { Drum(Still, foot, y, y + 4.6, r, r, 24); } }

        /// <summary>The scoreboard: one tall dark box between two concrete pillars, floodlights on top, the line score, below it the colour screen between two message boards, a loudspeaker on either side.</summary>
        void Tower0(Vec foot, double rim)
        {
            Vec n = Home(foot), x = RightOf(n); double y0 = rim + 10, y1 = y0 + 72, y = (y0 + y1) / 2; foreach (int s in new int[] { -1, 1 }) { Vec p = foot + x * (s * 45.5); Still.Ink(Stone, 44); Slab(Still, p + Up * ((y1 + 6) / 2), x * 4.5, Up * ((y1 + 6) / 2), n * 5); Vec d = foot + x * (s * 35) + Up * (y0 + 26) + n * 3.6; Still.Ink(0x3A4147, 55); Still.Tube(new Vec[] { d - n * 2, d + n * 1.6 }, new double[] { 3.9, 4.5 }, 14); Still.Ink(0x596168, 47); Still.Tube(new Vec[] { d + n * 1.6, d + n * .8 }, new double[] { 4.5, .05 }, 14); }
            Still.Ink(Board0, 55); Slab(Still, foot + Up * y, x * 41.4, Up * ((y1 - y0) / 2), n * 3); Still.Ink(0xC9C6BC, 47); foreach (double q in new double[] { y0, y1 }) Slab(Still, foot + Up * q + n * .3, x * 41.4, Up * .8, n * 3.2);
            Vec f = n * 3.4; Live(foot + f + Up * (y1 - 20), n, 70, 0xFFE6B0); Live(foot + f + Up * (y0 + 13.5), n, 40, -1); LampBoard(foot + f - x * 30.5 + Up * (y0 + 12), 17, 15, "BALL {balls}\nSTRIKE {strikes}\nOUT {outs}", Amber, 0, 0, -1, 0, 0, n); LampBoard(foot + f + x * 30.5 + Up * (y0 + 12), 17, 15, "{inning}\n{time}", Amber, 0, 0, -1, 0, 0, n);
            Tower(foot + Up * y1, y1 + 9, 21, 2, Mast.None); BoardMid = foot + Up * y; BoardFace = n; BoardWide = 92; LensBack = 2.75; LensHigh = 30;
        }
    }
}

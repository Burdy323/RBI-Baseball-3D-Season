using RbiSeason.App;
using RbiSeason.Game;

namespace RbiSeason.Parks
{
    /// <summary>Anaheim Stadium, 1986: three decks closed all the way round for football, warm colours and many empty seats far away, low orange-red rails in both corners, a raised bank of bleachers in right, an amber scoreboard over the top deck and nothing but a huge car park outside.</summary>
    sealed class CALModel : ParkModel
    {
        const int Teal = 0x1D5F57, Red = 0xD9531E, Brick0 = 0xA5382B, Tan = 0xD8A377, Cream = 0xE6DCC6, Brown = 0x8C4A2F, Amber = 0xFFB13B, Stone = 0x9A958A, Gap = 0x55514C, Canvas = 0x23503F;
        const double Gate = 38.5, Pen = 33, Eye = 11;        // where the low corner rails, the bullpens and the canvas in dead centre end
        public CALModel(Render r) : base(r) { }

        protected override void Build()
        {
            // a warm, hazy afternoon in Southern California
            Weather(Day.Hazy); SkyTop = 0x3F7FC9; SkyMid = 0x7FB4E0; SkyLow = 0xEDE3CF; Land = Asphalt;

            // the fence: blue-green pads, low orange-red rails in front of the corner seats
            Wall(-Gate, Gate, -1, Of(Stuff.Pads, Teal)); Wall(-60, -Gate, Cream, Of(Stuff.Plain, Red)); Wall(Gate, 60, Cream, Of(Stuff.Plain, Red)); FoulWall(Red, Of(Stuff.Pads, Teal));
            foreach (int s in new int[] { -1, 1 }) { Sign(s * 43.6, .9, 3.2, "333", White); Sign(s * 34, 2, 4.6, "362", White); Sign(s * 21, 2, 4.6, "370", White); Sign(s * 11, 2, 4.6, "386", White); } Sign(0, 2, 4.6, "404", White);
            Poles(0xF7CB2B, 66, true); Dugouts(Teal, Cream, 0x1B2620); Pens(-Gate, -Pen, 2, Of(Stuff.Cast, Stone), Cream); Pens(Pen, Gate, 1, Of(Stuff.Cast, Stone), Cream);

            // field level: red-brown seats round to the bullpens and on behind them
            Tier low = new Tier { Rows = 12, Seats = new int[] { Brick0 } }; FoulSeats(Gate, low); Tier wing = low.Copy(); wing.Rows = 10; wing.Ground = true; wing.Face = Stone; Deck(Walls, -Gate, -Pen, PenBack + 1.4, PenTop - 1, wing); Deck(Walls, Pen, Gate, PenBack + 1.4, PenTop - 1, wing);
            // left: bleachers right behind the fence; right: a raised bank with a few folded football seats in the gap below it; dark canvas in dead centre
            Tier bank = new Tier { Rows = 12, Kind = Sit.Benches, Seats = new int[] { 0xC98A62 }, People = .8, Ground = true, Face = Red, Shell = Stone }; Deck(Walls, -Pen, -Eye, 1.6, 9.7, bank);
            Tier high = bank.Copy(); high.Rows = 9; high.Face = Gap; Deck(Walls, Eye, Pen, 1.6, 8.4, new Tier { Rows = 3, Seats = new int[] { Brick0 }, People = 0, Ground = true, Shell = -1, Back = 0, Concrete = Gap, Face = Gap }); Deck(Walls, Eye, Pen, 12, 15, high);
            Deck(Walls, -Eye, Eye, 1.6, 9.7, new Tier { Rows = 12, Kind = Sit.Cover, Seats = new int[] { Canvas }, People = 0, Ground = true, Face = Canvas, Shell = Stone });

            // mezzanine and top deck run all round
            Tier mid = new Tier { Rows = 7, Rise = 1.6, Seats = new int[] { 0xE0451F }, People = .7, Face = Cream, FaceHigh = 5, Stripe = Red, Shell = -1, Posts = 40 };
            Tier top = new Tier { Rows = 15, Rise = 2.0, Seats = new int[] { Tan, Tan, 0xC78D60 }, Bands = Pattern.Mixed, People = .28, Face = Cream, FaceHigh = 4, Shell = 0xD9CFBC };
            Edge rim = Bowl(Walls, -180, 180, 46, 32, 6, 11, mid, top);
            Roof(Walls, 62, 298, rim.D - 20, rim.D + 5, rim.Y + 15, rim.Y + 12, 0xD6CAB0, Brown);
            LampRow(Walls, 70, 290, rim.D - 18, rim.Y + 15, 78, 8, 3);

            // black and amber boards on posts behind the top deck
            Board(Beyond(-27, rim.D + 8, rim.Y + 32), 78, 0x17191B, 4, 2.4, Amber, rim.Y - 10); LampBoard(Beyond(19, rim.D + 8, rim.Y + 17), 104, 12, "{away} {awayruns}|{home} {homeruns}|{inning}|{time}", Amber, 0x17191B, 5, 1.6, rim.Y - 10);
            LampRow(Walls, -50, 50, rim.D + 3, rim.Y, 92, 7, 3, 16);        // after the boards: it leaves their places out
            // strips of amber lamps on the front of the mezzanine round the infield; the picture of the field, which leaves the mezzanine out there, leaves them out, too
            foreach (int s in new int[] { -1, 1 }) foreach (double a in new double[] { 76, 128 }) { double w = s * a; if (w < 0) w += 360; Vec at = On(Walls, w, 45, 30.4), n = Facing(Walls, w); Raised.Ink(0x17191B, 55); Slab(Raised, at - n * 1.6, RightOf(n) * 23.5, Up * 2.1, n * 1.5); int k = Glass.N; Letters(at + n * .04, n, 2.5, a < 100 ? "WELCOME TO ANAHEIM" : "ENJOY THE GAME", Amber); int m = Glass.N - k; if (strips.V.Length < strips.N + m) System.Array.Resize(ref strips.V, (strips.N + m) * 2); System.Array.Copy(Glass.V, k, strips.V, strips.N, m); strips.N += m; Glass.N = k; }

            // outside: the car park, a motorway, and the tall white frame with its golden ring
            CarPark(At(0, 720, 0), 1100, 372, .42); CarPark(At(100, 460, 0), 310, 620, .35, 90); CarPark(At(-100, 460, 0), 310, 620, .35, 90); Road(9, 44, false, 26, 0x8D8F90, At(70, 700, 0), At(45, 830, 0), At(0, 960, 0), At(-40, 1010, 0)); Frame(Beyond(-12, 330, 0), 250);
            Trees(-60, 60, 430, 560, 60, 6, Leaf.Palm); Trees(-55, 55, 600, 640, 60, 8, Leaf.Poplar);
        }

        readonly Shape strips = new Shape(); Model letters;
        public override void Add(Shot s, GameState g)
        {
            base.Add(s, g); if (s.Lens.Parallel || s.Lens.Reach < 50 || !SeesAll(s.Lens)) return; if (letters == null) { letters = strips.Done(); Mine.Add(letters); } Item n = new Item(letters); n.Net = true; n.Shadow = false; s.Items.Add(n);
        }

        /// <summary>Three white lattice legs that lean together, with a plain golden ring round the top.</summary>
        void Frame(Vec foot, double high)
        {
            Vec tip = foot + Up * high; Far.Ink(0xF4F2EA, 47); for (int i = 0; i < 3; i++)
            {
                double w = i * 2.0944 + .5; Vec o = new Vec(System.Math.Cos(w), 0, System.Math.Sin(w)), s = new Vec(-o.Z, 0, o.X), a = foot + o * 44; const int N = 11;
                for (int k = 0; k < N; k++) { double t0 = k / (double)N, t1 = (k + 1.0) / N, w0 = 5 * (1 - t0) + 1, w1 = 5 * (1 - t1) + 1; Vec p = Vec.Mix(a, tip, t0), q = Vec.Mix(a, tip, t1); foreach (int j in new int[] { -1, 1 }) { Beam(Far, p + s * (j * w0), q + s * (j * w1), 1.1, 5); Beam(Far, p + s * (j * w0), q - s * (j * w1), .6, 4); } }
            }
            Far.Ink(0xE2B33C, 47); Vec c = foot + Up * (high * .86); System.Collections.Generic.List<Vec> r = new System.Collections.Generic.List<Vec>(); System.Collections.Generic.List<double> d = new System.Collections.Generic.List<double>(); for (int i = 0; i <= 28; i++) { double w = i * 2 * System.Math.PI / 28; r.Add(c + new Vec(System.Math.Cos(w) * 21, 0, System.Math.Sin(w) * 21)); d.Add(2.2); } Far.Tube(r.ToArray(), d.ToArray(), 8);
        }
    }
}

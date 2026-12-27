using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Threading;
using RbiSeason.Game;

namespace RbiSeason.App
{
    /// <summary>
    /// The kit for the modern view of any ballpark. Shape and heights of the outfield wall come from the park's Grounds (where balls bounce and land); a class RbiSeason.Parks.XXXModel says in Build what stands there.
    /// Feet, tip of home plate = origin, x to the first base side, y up, z to centre field. Places round the field are given by their direction from home plate in degrees: 0 centre field, -45 left field pole, 45 right field pole,
    /// 90 first base dugout, 180 behind home, 270 third base dugout (315 = the left pole again). Heights: one real foot is 1.1 feet here (Ft). The guide with examples: parks/KIT.md.
    /// This file: measures, ground, walls, stands, roofs. ParkScene.cs: boards, signs, lights, flags, sky, domes and everything beyond the park. KitGlsl.cs: what the surfaces look like.
    /// </summary>
    abstract partial class ParkModel : Ballpark
    {
        // ------------------------------------------------------------------ which park

        static ParkModel kept; static Grounds opening;
        /// <summary>The model of the park a console plays in; null for the cartridge's own and for Fenway. A model is built when it is first needed and stays until another park is played in.</summary>
        public static ParkModel Of(Render r, Grounds g)
        {
            if (Here(g) != null) return kept; if (kept != null) { kept.Free(); kept = null; } if (g == null || g is FenwayGround) return null;
            opening = g; Type t = Type.GetType("RbiSeason.Parks." + g.Code + "Model"); ParkModel p = t == null ? new PlainModel(r) : (ParkModel)Activator.CreateInstance(t, r); p.Make(); return kept = p;
        }

        /// <summary>The model that is ready for this park, if there is one.</summary>
        public static ParkModel Here(Grounds g) { return g != null && kept != null && kept.G.GetType() == g.GetType() ? kept : null; }

        /// <summary>The shape of this park.</summary>
        protected internal readonly Grounds G;
        protected ParkModel(Render render) : base(render, true) { G = opening; }
        /// <summary>Everything that stands in this park. Called once.</summary>
        protected abstract void Build();

        /// <summary>Takes away the cars and trees that stand under a deck (a car park may be laid over everything), and says so when it was a tree.</summary>
        void Sweep()
        {
            List<Vec[]> plates = new List<Vec[]>(); foreach (Rim r in rims) { Line l = r.On.Part(r.From, r.To); for (int i = 0; i + 1 < l.P.Count; i++) if ((l.At(i + 1, r.D) - l.At(i, r.D)).Length > .05) plates.Add(new Vec[] { l.At(i, r.D0 - 2), l.At(i + 1, r.D0 - 2), l.At(i + 1, r.D + 6), l.At(i, r.D + 6), new Vec(0, r.Y + Raise(r, l.A[i]), 0) }); }
            int trees = 0; foreach (Block b in crowd.Values) if (b.Tree)
                {
                    List<float> keep = new List<float>(); for (int i = 0; i + 11 < b.At.Count; i += 12)
                    {
                        Vec p = new Vec(b.At[i], b.At[i + 1], b.At[i + 2]); bool under = false; foreach (Vec[] q in plates) if (p.Y < q[4].Y - 3 && Within(p, q)) { under = true; break; }
                        if (!under) for (int k = 0; k < 12; k++) keep.Add(b.At[i + k]); else if (b.Holders != (int)Leaf.Car) trees++;
                    }
                    b.At.Clear(); b.At.AddRange(keep);
                }
            List<int> none = new List<int>(); foreach (KeyValuePair<int, Block> q in crowd) if (q.Value.Tree && q.Value.At.Count == 0) none.Add(q.Key); foreach (int k in none) crowd.Remove(k); if (trees > 0) Note(trees + " trees or bushes would stand inside a deck and were left out: choose a greater `near`");
        }
        /// <summary>Is a place inside this plate (its first four corners), seen from above?</summary>
        static bool Within(Vec p, Vec[] q) { int side0 = 0, n = Math.Min(4, q.Length); for (int i = 0; i < n; i++) { Vec a = q[i], b = q[(i + 1) % n]; double c = (b.X - a.X) * (p.Z - a.Z) - (b.Z - a.Z) * (p.X - a.X); if (Math.Abs(c) < 1e-6) continue; int s = c > 0 ? 1 : -1; if (side0 == 0) side0 = s; else if (s != side0) return false; } return side0 != 0; }

        /// <summary>One real foot of height, and feet of height per pixel of the field.</summary>
        protected const double Ft = Grounds.PerFoot * High; const double FX = Sight.FeetX, FZ = Sight.FeetZ, High = .6682, Rise = .5 * High / FZ;
        protected static readonly Vec Up = new Vec(0, 1, 0);
        /// <summary>A few colours that every park needs.</summary>
        protected const int White = 0xEDEEE6, Black = 0x15181A, Steel = 0x9AA3A6, Brick = 0xA85A44, Asphalt = 0x5C5F63, Lawn = 0x5F8F45;

        // solid things; things without a shadow; far things; what would hide the field from the field camera and is left out there; ceilings; see-through things and paint; the electronic board
        /// <summary>Shapes for a park's own things: Still throws shadows, Thin (poles, ropes) and Far (beyond the park) do not, Glass is see-through (materials 72, 74, 83, 84, 95, 105).</summary>
        protected new readonly Shape Still = new Shape(); protected readonly Shape Thin = new Shape(), Far = new Shape(), Glass = new Shape(); readonly Shape rear = new Shape(), front = new Shape(), over = new Shape(), skirt = new Shape(), screen = new Shape();
        /// <summary>For a park's own things that the field camera leaves out, as the kit does with its own roofs, lamps and decks there: what would hide the field, or people beside the foul lines and behind home. See ShapeAt.</summary>
        protected Shape Raised { get { return rear; } }
        /// <summary>Models that a park draws by itself in Add: put them in here and they are released together with the park.</summary>
        protected readonly List<Model> Mine = new List<Model>();
        /// <summary>Called when another park is played in, before the park's own meshes and pictures go.</summary>
        protected virtual void Leave() { }
        /// <summary>Does this camera see everything? False for the field camera, which looks down from far behind home and leaves out what is in Raised.</summary>
        protected static bool SeesAll(Lens l)
        {
#if TEST
            if (Modern.TestLook0 != null && l.Eye.Length < 2000) return true;
#endif
            return l.Eye.Z > SideZ + 1;
        }
        Model ground, bases, still, thin, far, glass, back, tail, ceiling, apron, screens, sky, flags; int map, signs; readonly Shape cloth = new Shape(); readonly float[] pack = new float[21 * 4]; double ceilingLow = 1e9; int deckNo; const int Rear = 1 << 20;

        void Make()
        {
#if TEST
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
#endif
            walls = Round(); Build(); ClubFlags(); Finish(); int sides = rear.N; Flanks(); Keep(sides); Tails(); Sweep(); map = MakeMap(); ground = Ground(); bases = Bases(); still = Turn(); thin = Thin.Done(); far = Far.Done(); glass = Glass.Done(); if (rear.N > 0) back = rear.Done(); if (front.N > 0) tail = front.Done(); if (over.N > 0) { ceiling = over.Done(); apron = skirt.Done(); } screens = screen.Done(); if (ceiling == null) sky = Dome0(); flags = new Model(cloth); signs = PaintWords(); Pack();
            foreach (Block q in crowd.Values) if (q.Tree) q.Near = q.Far = leaves[q.Holders].Done().At(q.At.ToArray()); if (chairs.Count < 60) chairs.AddRange(places); chairs.Sort(delegate(Vec a, Vec b) { return a.Z.CompareTo(b.Z); });
#if TEST
            int men = 0, trees = 0; foreach (Block q in crowd.Values) if (q.Tree) trees += q.At.Count / 12; else men += q.Who.Count; int f = Still.N + Thin.N + Far.N + Glass.N + rear.N + over.N; Console.WriteLine(G.Code + ": " + men + " people, " + trees + " trees, " + f / 36000 + " thousand triangles, " + crowd.Count + " blocks, built in " + w.ElapsedMilliseconds + " ms"); SelfCheck(); foreach (string s in notes) Console.WriteLine("  NOTE " + s);
#endif
            laps.Clear(); spans.Clear(); flanks.Clear(); TurnPeople(); Still.V = Thin.V = Far.V = Glass.V = rear.V = front.V = over.V = skirt.V = screen.V = new float[0];
        }
        readonly HashSet<string> notes = new HashSet<string>();
        /// <summary>Test build: something that is probably a mistake; printed once when the park is built.</summary>
        void Note(string s) { notes.Add(s); }

        void Free()
        {
            Leave(); foreach (Model m in new Model[] { ground, bases, still, thin, far, glass, back, tail, ceiling, apron, screens, sky, flags, whole, turned, town }) if (m != null) m.Mesh.Dispose(); foreach (Model m in Mine) if (m != null) m.Mesh.Dispose(); Mine.Clear(); foreach (Block b in crowd.Values) { if (b.Near != null) b.Near.Mesh.Dispose(); if (b.Far != null && b.Far != b.Near) b.Far.Mesh.Dispose(); if (b.Things != null) b.Things.Mesh.Dispose(); } crowd.Clear();
            for (int i = 0; i < r.Tex.Length; i++) if (r.Tex[i] != 0 && (r.Tex[i] == map || r.Tex[i] == signs || r.Tex[i] == sign.Tex || r.Tex[i] == lamps.Tex)) r.Tex[i] = 0;
            Gl.glDeleteTextures(1, ref map); Gl.glDeleteTextures(1, ref signs); if (sign.Tex != 0) Gl.glDeleteTextures(1, ref sign.Tex); if (lamps.Tex != 0) Gl.glDeleteTextures(1, ref lamps.Tex);
        }

        public override void Add(Shot s, GameState g)
        {
            r.Tex[4] = map; r.Tex[5] = signs; r.Park = pack; Lens l = s.Lens; Still(s, ground, false); Still(s, bases, true); if (l.Parallel || l.Reach < 50) return;
            sign.Update(g); r.Tex[6] = sign.Tex; if (lamps.Used) { lamps.Update(g); r.Tex[9] = lamps.Tex; } Colours(g); Crowd.Mood(s, g); bool fromAbove = l.Look.Unit.Y < -.3f, home = SeesAll(l);
            Still(s, still, true); Still(s, thin, false); Still(s, far, false); if (town != null && home) Still(s, town, false); Still(s, screens, false); if (home && back != null) Still(s, back, true); if (!home && tail != null) Still(s, tail, true); if (whole != null && home) Still(s, whole, true); if (turned != null && !home) Still(s, turned, true); if (ceiling != null) Still(s, l.Eye.Y < ceilingLow ? ceiling : apron, false); if (!fromAbove && sky != null) Still(s, sky, false); if (banners.Count > 0) { Wave(g); Still(s, flags, true); }
            Item n = new Item(glass); n.Net = true; n.Shadow = false; s.Items.Add(n);
            foreach (KeyValuePair<int, Block> q in crowd)
            {
                Block b = q.Value; if ((q.Key & Rear) != 0 && !home || (q.Key & Only) != 0 && home || !Seen(l.Clip, b.Lo, b.Hi)) continue; Vec c = (b.Lo + b.Hi) * .5; bool close = fromAbove || (c - l.Eye).Length < 190; Item i = new Item(b.Tree || close ? b.Near : b.Far); i.Shadow = fromAbove; i.Cast = b.Far; s.Items.Add(i); if (!b.Tree && g.Party > 0 && b.Holders > 0) { i = new Item(b.Things); i.Shadow = fromAbove; s.Items.Add(i); }
            }
        }
        const int Guest = 1 << 24, Host = 1 << 25;       // relievers: they wear their club's colours
        /// <summary>The home club's people are at home here: one in sixteen is for the visitors.</summary>
        protected override int Side(Block b, int i) { int w = b.Who[i]; return (w & Guest) != 0 ? 0 : (w & Host) != 0 ? 1 : (w >> 20 & 15) == 0 ? 0 : 1; }

        // ------------------------------------------------------------------ measures, asked by crowd, dust and players

        static Vec World(double x, double y) { return new Vec((x - Sight.HomeX) * FX, 0, (y - Sight.HomeY) * FZ); }
        static double Px(double x) { return x / FX + Sight.HomeX; }
        public double BackAt(double x) { return (G.Back(Px(x)) - Sight.HomeY) * FZ; }
        double FrontAt(double x) { return (G.Front(Px(x)) - Sight.HomeY) * FZ; }
        public double HighAt(double x) { return G.High(Px(x)) * High; }
        /// <summary>Height of the outfield wall in this direction (degrees; a deck behind the wall begins here). HighAt takes feet to the right of centre instead.</summary>
        protected double WallHigh(double angle) { Vec d; return HighAt(Foot(Math.Max(Turn0 + .05, Math.Min(Turn1 - .05, angle)), out d).X); }
        /// <summary>Colour of the dust that a ball or a foot raises here: the earth, the track in its own colour, a pale breath on a carpet.</summary>
        public int DustAt(Vec p, bool earth) { return earth ? Pale(OnTrack(p) && !OnSkin(p) ? Track : Dirt0) : Smooth(p) ? 0xDDE0D8 : 0xB9C48A; }
        /// <summary>A carpet or a smooth track: nothing there that could fly up as crumbs.</summary>
        public bool Smooth(Vec p) { return Turf || TrackSmooth && OnTrack(p); }
        /// <summary>The two colours of the crumbs that fly from the bare ground here.</summary>
        public int CrumbAt(Vec p, bool dark) { return Mul(OnTrack(p) && !OnSkin(p) ? Track : Dirt0, dark ? .86 : 1.08); }
        static int Pale(int rgb) { return ((rgb >> 16 & 255) * 55 + 250 * 45) / 100 << 16 | ((rgb >> 8 & 255) * 55 + 232 * 45) / 100 << 8 | ((rgb & 255) * 55 + 205 * 45) / 100; }
        /// <summary>Is the ground brown earth here? The same plan as in ktGround.</summary>
        public bool DirtAt(Vec p) { return OnSkin(p) || !TrackSmooth && OnTrack(p); }
        /// <summary>Infield, home plate, mound, deck circles and the dirt spots of a park.</summary>
        bool OnSkin(Vec p)
        {
            double x = Math.Abs(p.X), z = p.Z, u = (x + z) * .70711, v = (z - x) * .70711; const double B = 63.64; if (Dist(x, z, 0, -.4) < 12.9 || Dist(x, z, 0, 63) < 9.5 || Dist(x, z, 43.6, -42.4) < 3.3) return true; foreach (double[] q in spots) if (q[3] == 1 && Dist(p.X, z, q[0], q[1]) < q[2]) return true;
            if (Cutouts) { if (Dist(x, z, B, B) < 13 && v > -4.5 && u < 95.5 || Dist(x, z, 0, 2 * B) < 13 && u < 95.5) return true; } else if (Dist(x, z, 0, 60.5) < 94 && v > -3.6 && !(v > 3 && u < 87 && Dist(x, z, B, B) > 13 && Dist(x, z, 0, 2 * B) > 13)) return true;
            return false;
        }
        bool OnTrack(Vec p)
        {
            double x = Math.Abs(p.X), z = p.Z; Vec[] w = Corners(); for (int i = 0; i + 1 < w.Length; i++) if (Off(p.X, z, w[i].X, w[i].Z, w[i + 1].X, w[i + 1].Z) < TrackWide) return true; Vec e = p.X < 0 ? w[0] : w[w.Length - 1]; return Off(x, z, Math.Abs(e.X), e.Z, SideX, SideZ) < TrackSide || Off(x, z, SideX, SideZ, 0, SideZ) < TrackSide;
        }
        Vec[] corners;
        /// <summary>Corners of the outfield wall, from the end of the left foul wall to that of the right one.</summary>
        protected Vec[] Corners() { if (corners == null) { corners = new Vec[G.Wall.Length]; for (int i = 0; i < corners.Length; i++) corners[i] = World(G.Wall[i].X, G.Wall[i].Y); } return corners; }
        readonly List<Vec> chairs = new List<Vec>(), places = new List<Vec>(); List<Vec>[] rows;      // seats of the outfield that are taken, and all
        /// <summary>A place among the people of the outfield, x feet to the right of centre and so far (0..1) towards the last row.</summary>
        public virtual bool SeatAt(double x, double back, out Vec p)
        {
            const int N = 80; if (rows == null) { rows = new List<Vec>[N]; for (int i = 0; i < N; i++) rows[i] = new List<Vec>(); foreach (Vec c in chairs) { int k = (int)((c.X + 320) / 8); if (k >= 0 && k < N) rows[k].Add(c); } } int at = (int)((x + 320) / 8); p = new Vec(); if (at < 0 || at >= N || rows[at].Count == 0) return false;
            p = rows[at][(int)(Math.Max(0, Math.Min(1, back)) * (rows[at].Count - 1))]; p.Y += 4.6f; return true;
        }

        // ------------------------------------------------------------------ places and lines

        /// <summary>A place seen from home plate: direction in degrees, feet from home in this world, height.</summary>
        protected static Vec At(double angle, double feet, double y) { double a = angle * Math.PI / 180; return new Vec(Math.Sin(a) * feet, y, Math.Cos(a) * feet); }
        /// <summary>A place of the real park: direction and real feet from home plate as the books say.</summary>
        protected static Vec Real(double angle, double feet, double y) { double px, py; Grounds.Spot(angle, feet, out px, out py); Vec v = World(px, py); v.Y = (float)y; return v; }
        /// <summary>A place so many feet behind the outfield wall in this direction (less than 0: in front of it).</summary>
        protected Vec Beyond(double angle, double feet, double y) { Vec d, p = Foot(angle, out d); Vec u = At(angle, 1, 0); p = p + u * feet; p.Y = (float)y; return p; }
        /// <summary>Foot of the outfield wall in this direction; along: the way the wall runs there, to the right for somebody on the field.</summary>
        protected Vec Foot(double angle, out Vec along)
        {
            Vec[] w = Corners(); Vec u = At(angle, 1, 0); if (angle > -90 && angle < 90) for (int i = 0; i + 1 < w.Length; i++) { double c0 = w[i].X * u.Z - w[i].Z * u.X, c1 = w[i + 1].X * u.Z - w[i + 1].Z * u.X; if (c0 <= 0 && c1 >= 0 && c1 - c0 > 1e-9) { along = (w[i + 1] - w[i]).Unit; return Vec.Mix(w[i], w[i + 1], c0 / (c0 - c1)); } }
            if (walls != null) { Line one = walls.Part(angle, angle + .12); if (one.P.Count > 1 && (one.P[one.P.Count - 1] - one.P[0]).Length > .01) { along = (one.P[one.P.Count - 1] - one.P[0]).Unit; return one.P[0]; } } bool left = angle < 0; along = left ? (w[1] - w[0]).Unit : (w[w.Length - 1] - w[w.Length - 2]).Unit; return left ? w[0] : w[w.Length - 1];
        }
        static double Angle(Vec p) { return Math.Atan2(p.X, p.Z) * 180 / Math.PI; }

        /// <summary>
        /// A line round the field along which walls, stands and roofs are built. Its points run clockwise as seen from above; every point knows the way outwards, so that a second line can be drawn at any depth d behind it.
        /// </summary>
        protected sealed class Line
        {
            public readonly List<Vec> P = new List<Vec>(), Out = new List<Vec>(); public readonly List<double> A = new List<double>(); public bool Closed;
            public void Add(Vec p, Vec o) { double a = Angle(p); if (A.Count > 0) { double b = A[A.Count - 1]; while (a < b - 180) a += 360; while (a > b + 180) a -= 360; if (a < b) a = b; if ((p - P[P.Count - 1]).Length < .01 && (o - Out[Out.Count - 1]).Length < .001) return; } P.Add(p); Out.Add(o); A.Add(a); }
            public Vec At(int i, double d) { return P[i] + Out[i] * d; }
            public Vec At(int i, double d, double y) { Vec v = P[i] + Out[i] * d; v.Y = (float)y; return v; }
            void Mid(Line from, int i, double t, double a) { P.Add(Vec.Mix(from.P[i], from.P[i + 1], t)); Out.Add(Vec.Mix(from.Out[i], from.Out[i + 1], t)); A.Add(a); }
            static double Hit(Vec p, Vec q, double angle) { double a = angle * Math.PI / 180, sx = Math.Sin(a), cx = Math.Cos(a), c0 = p.X * cx - p.Z * sx, c1 = q.X * cx - q.Z * sx; return Math.Abs(c0 - c1) < 1e-9 ? 0 : Math.Max(0, Math.Min(1, c0 / (c0 - c1))); }
            /// <summary>The piece between two directions. Beyond 180 a closed line goes on: 45 to 315 is the way from the right field pole round behind home to the left field pole.</summary>
            public Line Part(double from, double to)
            {
                if (Closed && to - from >= 359.9) return this; if (to - from > 1) { from = Corner(from); to = Corner(to); } from = Snap(from); { double e = Snap(to); if (e - from > .04) to = e; } bool own0 = Right(from), own1 = !Right(to); Line l = new Line(); for (int turn = Closed ? -1 : 0; turn <= (Closed ? 1 : 0); turn++) for (int i = 0; i + 1 < P.Count; i++)
                    {
                        double a = A[i] + 360 * turn, b = A[i + 1] + 360 * turn; if (b < from || a > to || b <= a && (a <= from && !own0 || a >= to && !own1)) continue; if (l.P.Count == 0) { if (a >= from) { l.P.Add(P[i]); l.Out.Add(Out[i]); l.A.Add(a); } else if (from < b) l.Mid(this, i, Hit(P[i], P[i + 1], from), from); else continue; }
                        if (b <= to) { l.P.Add(P[i + 1]); l.Out.Add(Out[i + 1]); l.A.Add(b); } else if (to > a) l.Mid(this, i, Hit(P[i], P[i + 1], to), to);
                    }
                return l;
            }
            // Where the line turns a corner, the round between the two walls belongs to the piece that comes from behind home, on both sides alike: so two pieces that meet at a corner leave no gap there and do not lie in each other.
            public double Left = double.NaN, End = double.NaN;      // the line of the walls: directions of the corners between outfield wall and foul walls
            double Corner(double a) { return double.IsNaN(Left) ? a : a == -45 ? Left : a == 315 ? Left + 360 : a == 45 ? End : a; }
            double Snap(double a) { for (int turn = Closed ? -1 : 0; turn <= (Closed ? 1 : 0); turn++) foreach (double q in A) if (Math.Abs(q + 360 * turn - a) < .03) return q + 360 * turn; return a; }
            static bool Right(double a) { while (a > 180) a -= 360; while (a < -180) a += 360; return a > 0; }
            /// <summary>The same line with a point in this direction.</summary>
            public Line Cut(double angle) { if (P.Count < 2 || angle <= A[0] || angle >= A[A.Count - 1]) return this; Line l = new Line(); l.Closed = Closed; for (int i = 0; i < P.Count; i++) { l.P.Add(P[i]); l.Out.Add(Out[i]); l.A.Add(A[i]); if (i + 1 < P.Count && angle > A[i] + 1e-6 && angle < A[i + 1] - 1e-6) l.Mid(this, i, Hit(P[i], P[i + 1], angle), angle); } return l; }
            /// <summary>The same line in equal steps of about so many feet, measured at depth d.</summary>
            public Line Even(double d, double step)
            {
                double all = 0; for (int i = 0; i + 1 < P.Count; i++) all += (At(i + 1, d) - At(i, d)).Length; int n = Math.Max(1, (int)Math.Round(all / step)); Line l = new Line(); l.Closed = Closed; double pos = 0; int k = 0; double left = 0; for (int i = 0; i + 1 < P.Count && k <= n; i++) { left = (At(i + 1, d) - At(i, d)).Length; while (k <= n && k * all / n <= pos + left + 1e-6) { double t = left < 1e-9 ? 0 : (k * all / n - pos) / left; l.Mid(this, i, Math.Min(1, t), A[i] + (A[i + 1] - A[i]) * t); k++; } pos += left; }
                return l;
            }
        }

        Line walls;
        /// <summary>The line of all walls: round the outfield, along the foul lines and behind home. d counts in feet, in the outfield drawn out or together by up to a third so that a stand whose rows are 3.3 deep and 1.35 high begins on top of the wall and lies exactly where the balls land.</summary>
        protected Line Walls { get { return walls; } }
        /// <summary>Depth (on the line Walls) of the wall behind a bullpen, and its height: there the ground of a stretch marked Pen ends and the seats begin.</summary>
        protected const double PenBack = Grounds.PenDeep * FZ * Rise / .40909, PenTop = 14 * High;

        Line Round()
        {
            List<Vec> v = new List<Vec>(); List<double> len = new List<double>(); Vec[] w = Corners(); v.Add(new Vec(0, 0, SideZ)); v.Add(new Vec(-SideX, 0, SideZ)); v.AddRange(w); v.Add(new Vec(SideX, 0, SideZ)); v.Add(new Vec(0, 0, SideZ)); int n = v.Count; Vec[] o = new Vec[n - 1]; for (int i = 0; i + 1 < n; i++) { Vec d = (v[i + 1] - v[i]).Unit; o[i] = new Vec(-d.Z, 0, d.X); if (i >= 2 && i < n - 3) o[i] = o[i] * Math.Max(.85, Math.Min(1.3, .40909 / Rise * o[i].Z)); }
            Line l = Offsets(v, o, true); l.Left = Angle(w[0]); l.End = Angle(w[w.Length - 1]); return l;
        }
        /// <summary>A line through these places (clockwise as seen from above, that is from left to right in the outfield), its way outwards square to it.</summary>
        protected static Line Through(params Vec[] p) { List<Vec> v = new List<Vec>(); foreach (Vec q in p) v.Add(new Vec(q.X, 0, q.Z)); Vec[] o = new Vec[v.Count - 1]; for (int i = 0; i < o.Length; i++) { Vec d = (v[i + 1] - v[i]).Unit; o[i] = new Vec(-d.Z, 0, d.X); } return Offsets(v, o, false); }
        static Line Offsets(List<Vec> v, Vec[] o, bool closed)
        {
            Line l = new Line(); l.Closed = closed; int n = v.Count; Vec last = o[0]; l.Add(v[0], last); for (int i = 0; i + 1 < n; i++)
            {
                List<Vec> turn = new List<Vec>(); Vec a = o[i], b = i + 2 < n ? o[i + 1] : o[i]; double dot = Vec.Dot(a.Unit, b.Unit), ang = Math.Acos(Math.Max(-1, Math.Min(1, dot))) * 180 / Math.PI; bool wide = a.X * b.Z - a.Z * b.X < 0;
                if (i + 2 >= n) turn.Add(a); else if (wide && ang > 14) { int k = (int)Math.Ceiling(ang / 16); double w0 = Math.Atan2(a.X, a.Z), w1 = Math.Atan2(b.X, b.Z); while (w1 < w0) w1 += 2 * Math.PI; for (int j = 0; j <= k; j++) { double t = j / (double)k, w = w0 + (w1 - w0) * t, len = a.Length + (b.Length - a.Length) * t; turn.Add(new Vec(Math.Sin(w) * len, 0, Math.Cos(w) * len)); } }
                else turn.Add((a.Unit + b.Unit).Unit * ((a.Length + b.Length) * .5 / Math.Max(.6, Math.Cos(ang * Math.PI / 360)))); double far = (v[i + 1] - v[i]).Length; int cuts = Math.Max(1, (int)Math.Ceiling(far / 34)); for (int j = 1; j < cuts; j++) l.Add(Vec.Mix(v[i], v[i + 1], j / (double)cuts), Vec.Mix(last, turn[0], j / (double)cuts)); foreach (Vec q in turn) l.Add(v[i + 1], q); last = turn[turn.Count - 1];
            }
            return l;
        }
        /// <summary>A closed ring round the whole field: its middle lies z feet in front of home, it reaches across feet to both sides and deep feet to front and back. square: 2 a circle or oval, 3 a square with well rounded corners. The field fits into z 118, across 222, deep 218.</summary>
        protected static Line Oval(double z, double across, double deep, double square)
        {
            Line l = new Line(); l.Closed = true; const int N = 80; for (int i = 0; i <= N; i++)
            {
                double w = -Math.PI + 2 * Math.PI * i / N, s = Math.Sin(w), c = Math.Cos(w), k = 2 / square; if (i == 0 || i == N) { s = 0; c = -1; } double x = Math.Sign(s) * Math.Pow(Math.Abs(s), k), y = Math.Sign(c) * Math.Pow(Math.Abs(c), k); Vec n = new Vec(Math.Sign(x) * Math.Pow(Math.Abs(x), square - 1) / across, 0, Math.Sign(y) * Math.Pow(Math.Abs(y), square - 1) / deep).Unit; Vec p = new Vec(x * across, 0, z + y * deep); if (i == 0) { l.P.Add(p); l.Out.Add(n); l.A.Add(-180); } else if (i == N) { l.P.Add(p); l.Out.Add(n); l.A.Add(180); } else l.Add(p, n);
            }
            return l;
        }

        /// <summary>Would this place hide a part of the field from the field camera, which looks down from far behind home?</summary>
        protected bool HidesField(Vec p) { return Hides(p); }
        bool Hides(Vec p) { Vec[] w = Corners(); if (p.X < w[0].X || p.X > w[w.Length - 1].X) return false; double front = FrontAt(p.X); if (p.Y > 24 && p.Z < front && Math.Abs(p.X) < 112) return true; return p.Z < front && p.Z + p.Y * Sight.Cos / Sight.Sin > front + 7; }
        Shape On(Vec a, Vec b, double up) { return Hides(a + Up * up) || Hides(b + Up * up) ? rear : Still; }
        /// <summary>The shape for something of the park's own between two places, up feet above them: Raised when it would hide the field from the field camera, or (roof: true) when it covers people beside the foul lines or behind home as a roof does; otherwise Still.</summary>
        protected Shape ShapeAt(Vec a, Vec b, double up, bool roof) { return roof && Beside((a + b) * .5) ? rear : On(a, b, up); }
        /// <summary>Beside the foul lines or behind home? See ShapeAt.</summary>
        protected bool BesideField(Vec p) { return Beside(p); }
        /// <summary>Beside the foul lines or behind home? Roofs, lamps and light towers there turn their backs to the field camera: it leaves them out, so that the people below them are seen.</summary>
        bool Beside(Vec p) { double a = Angle(p); return a < Turn0 - .5 || a > Turn1 + .5; }

        // ------------------------------------------------------------------ ground

        /// <summary>Artificial turf; dirt only round the bases; an arc painted where the grass would begin; a track without grains (coloured turf, asphalt).</summary>
        protected bool Turf, Cutouts, Arc, TrackSmooth;
        protected enum Mow { Plain, Chequer, Squares, Stripes, Rings, Diagonal }
        /// <summary>Pattern of the mower and its width in feet. Chequer: diagonal like the cartridge's park; Squares: along the axis to centre field; Stripes: to centre field; Rings: round the mound; Diagonal: stripes at 45 degrees.</summary>
        protected Mow Mower = Mow.Chequer; protected double MowWide = 21;
        /// <summary>Colours of the ground: the two shades of the grass (or turf), infield dirt, warning track, seams of the turf (less than 0: none seen) and their distance.</summary>
        protected int GrassDark = 0x408829, GrassLight = 0x509A30, Dirt0 = 0xB46F44, Track = 0xB46F44, Seam = 0x2F6B45; protected double SeamStep = 15;
        /// <summary>Width of the track in front of the outfield wall and beside the foul walls.</summary>
        protected double TrackWide = 13, TrackSide = 8.5;
        readonly List<double[]> spots = new List<double[]>();
        /// <summary>One more round spot on the ground (eight at most): 1 dirt (mounds and plates of bullpens on the field), 2 a painted disc, 3 a white ring.</summary>
        protected void Spot(Vec at, double radius, int kind) { if (spots.Count < 8) spots.Add(new double[] { at.X, at.Z, radius, kind }); }
        /// <summary>Artificial turf: bluer, flatter green, coloured track, dirt only round the bases. track: colour of the track, less than 0: brown earth.</summary>
        protected void Carpet(int dark, int light, int track) { Turf = Cutouts = true; Arc = true; GrassDark = dark; GrassLight = light; Mower = Mow.Plain; if (track >= 0) { Track = track; TrackSmooth = true; } }
        /// <summary>Bullpens on the field beside both foul lines: mounds, plates and a bench with relievers. t: how far from the corner behind home, in feet along the foul wall (the dugouts end at 114).</summary>
        protected void FoulPens(double t, int bench)
        {
            for (int s = -1; s <= 1; s += 2) { Vec dir = new Vec(s * SideDir.X, 0, SideDir.Z), o = new Vec(s * SideOut.X, 0, SideOut.Z), a = new Vec(s * SideX, 0, SideZ) + dir * t - o * 13; Spot(a, 4.2, 1); Spot(a + dir * 46, 3.6, 1); Slab(Still.Ink(White, 47), a + Up * .08, dir * .25, Up * .05, o); Slab(Still, a + dir * 46 + Up * .06, dir * .7, Up * .04, o * .7); Bench(a + dir * 16 + o * 10.6, dir * -s, -o, bench, s < 0 ? Host : Guest, 0); }
        }
        /// <summary>A bench for men of one club who wait for their call; Bullpen sets the players themselves on it. n: the way they look.</summary>
        void Bench(Vec p, Vec d, Vec n, int rgb, int club, double y)
        {
            Slab(Still.Ink(rgb, 47), p + Up * (y + 1.35), d * 9, Up * .14, n * .75); foreach (int k in new int[] { -1, 1 }) Slab(Still, p + d * (k * 7.5) + Up * (y + .65), d * .2, Up * .65, n * .6);
            for (int k = 0; k < 3; k++) { PenSeat q = new PenSeat(); q.At = p + d * (-5.2 + k * 5 + (k == 2 ? .5 : 0)) + n * .1 + Up * (y + .78); q.Look = n; q.Side = club == Guest ? 0 : 1; q.Place = k; PenSeats.Add(q); }
        }
        /// <summary>A place on a bullpen bench: Side 0 the visitors, 1 the home club; Place: which of the club's relievers sits there.</summary>
        public sealed class PenSeat { public Vec At, Look; public int Side, Place; }
        public readonly List<PenSeat> PenSeats = new List<PenSeat>();

        /// <summary>Front edge of the ground: the line of the flat picture or, where that lies nearer, the straight foul wall.</summary>
        double Edge0(double x) { Vec[] w = Corners(); Vec c = x < 0 ? w[0] : w[w.Length - 1]; double k = (Math.Abs(x) - SideX) / Math.Max(.01, Math.Abs(c.X) - SideX); return Math.Min(FrontAt(x), k <= 0 ? SideZ : SideZ + (c.Z - SideZ) * Math.Min(1, k)); }
        Model Ground()
        {
            Shape g = new Shape(); g.Ink(0xFFFFFF, 80); List<double> x = new List<double>(); foreach (Vec v in Corners()) x.Add(v.X); x.Add(-SideX); x.Add(SideX); x.Add(0); x.Sort(); const int N = 6;
            for (int i = 0; i + 1 < x.Count; i++) { double x0 = x[i], x1 = x[i + 1]; if (x1 - x0 < .01) continue; Vec a = new Vec(x0, 0, Edge0(x0) - .3), b = new Vec(x1, 0, Edge0(x1) - .3), c = new Vec(x1, 0, BackAt(x1 - 1e-6) + .3), d = new Vec(x0, 0, BackAt(x0 + 1e-6) + .3); for (int k = 0; k < N; k++) g.Quad(Vec.Mix(a, d, k / (double)N), Vec.Mix(b, c, k / (double)N), Vec.Mix(b, c, (k + 1) / (double)N), Vec.Mix(a, d, (k + 1) / (double)N), Up); }
            return g.Done();
        }
        /// <summary>Plan of the ground: red distance to the nearest wall (48 ft = 255), green worn grass, blue footprints, alpha outfield (255) or foul wall (0).</summary>
        int MakeMap()
        {
            const int N = 512; int[] t = new int[N * N]; Vec[] c = Corners(); List<Vec> p = new List<Vec>(c); p.Add(new Vec(SideX, 0, SideZ)); p.Add(new Vec(-SideX, 0, SideZ)); p.Add(c[0]); double cf = BackAt(0) - 60, lf = Beyond(-27, -58, 0).Length;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    double wx = x + .5 - 256, wz = y + .5 - 128, ax = Math.Abs(wx), wall = 1e9, side = 1e9; for (int i = 0; i + 1 < p.Count; i++) { double bx = p[i + 1].X - p[i].X, bz = p[i + 1].Z - p[i].Z, k = ((wx - p[i].X) * bx + (wz - p[i].Z) * bz) / (bx * bx + bz * bz); k = k < 0 ? 0 : k > 1 ? 1 : k; double ex = wx - p[i].X - bx * k, ez = wz - p[i].Z - bz * k, e = ex * ex + ez * ez; if (i < c.Length - 1) wall = Math.Min(wall, e); else side = Math.Min(side, e); }
                    wall = Math.Sqrt(wall); side = Math.Sqrt(side); double best = Math.Min(wall, side), of = .5 + (side - wall) / 24, worn = 0, feet = 0;
                    if (best < 90 || wz < 330) { worn = Spot(wx, wz, 0, cf, 15, 11) * .7 + Spot(ax, wz, lf * .454, lf * .891, 14, 11) * .7 + Spot(ax, wz, 0, 52, 7, 5) * .8 + Spot(ax, wz, 74, -8, 9, 16) * .8 + Spot(ax, wz, 30, 165, 13, 6) * .35 + Spot(ax, wz, 90, 118, 12, 7) * .35 + Spot(ax, wz, 0, 15, 9, 4) * .5; feet = Spot(ax, wz, 63.64, 63.64, 9, 9) + Spot(ax, wz, 0, 127.28, 9, 9) + Spot(ax, wz, 3.6, -.5, 5, 7) + Spot(ax, wz, 0, -9, 5, 6) + Spot(ax, wz, 0, 61, 5, 6) + Spot(ax, wz, 38, 128, 12, 9) * .8 + Spot(ax, wz, 76, 88, 10, 10) * .8; }
                    t[y * N + x] = By(of) << 24 | By(best / 48) << 16 | By(worn) << 8 | By(feet);
                }
            return Gl.Texture(N, N, t, true, false, true);
        }

        // ------------------------------------------------------------------ walls

        /// <summary>What a wall is made of. Fence (wire mesh) and Panes (clear panels) are see-through.</summary>
        protected enum Stuff { Pads, Plain, Concrete, Cast, Brick, Ivy, Sheet, Boards, Canvas, Metal, Seats, Fence, Panes, Lattice }
        static readonly int[] Mat = { 45, 47, 44, 103, 85, 86, 71, 87, 88, 104, 48, 83, 84, 105 };
        /// <summary>One layer of a wall: what it is made of, its colour and its upper edge in feet of this world (0: up to the top of the wall).</summary>
        protected sealed class Coat { public Stuff Of; public int Rgb; public double To; }
        protected static Coat Of(Stuff s, int rgb) { return Of(s, rgb, 0); }
        protected static Coat Of(Stuff s, int rgb, double to) { Coat c = new Coat(); c.Of = s; c.Rgb = rgb; c.To = to; return c; }
        sealed class Style { public double From, To; public int Cap; public Coat[] Coats; } readonly List<Style> styles = new List<Style>(); Style side;

        /// <summary>The outfield wall between two directions (it stands where Grounds says and is as high as Grounds says). cap: colour of its upper edge, less than 0: none. Layers from below to above. Later calls paint over earlier ones: first the whole wall from -60 to 60, then its special pieces.</summary>
        protected void Wall(double from, double to, int cap, params Coat[] coats) { Style s = new Style(); s.From = from; s.To = to; s.Cap = cap; s.Coats = coats; styles.Add(s); }
        /// <summary>The low walls beside the foul lines and behind home. They rise to the outfield wall in both corners.</summary>
        protected void FoulWall(int cap, params Coat[] coats) { side = new Style(); side.Cap = cap; side.Coats = coats; }
        /// <summary>Height of the foul walls (2.67 is low enough to look over; the seats behind begin higher when it is more), and over how many feet they rise to the outfield wall in both corners.</summary>
        protected double SideHigh = 2.67, SideSlope = 46;
        /// <summary>Height of the wall at a point of the line Walls; below 45 feet from the outfield corner the foul wall is low.</summary>
        double WallTop(Vec p, bool outfield) { if (outfield) return HighAt(p.X); Vec[] c = Corners(); Vec e = p.X < 0 ? c[0] : c[c.Length - 1]; double h = HighAt(e.X * .999), k = Math.Max(0, 1 - (p - e).Length / SideSlope); return SideHigh + (h - SideHigh) * k * k * (3 - 2 * k); }
        double Turn0 { get { return Angle(Corners()[0]); } } double Turn1 { get { return Angle(Corners()[G.Wall.Length - 1]); } }

        void Finish()
        {
            Far.Ink(Land, 81); const double E = 1300; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { double x0 = -E + i * E / 2, z0 = -E + j * E / 2; Far.Quad(new Vec(x0, -.5, z0), new Vec(x0 + E / 2, -.5, z0), new Vec(x0 + E / 2, -.5, z0 + E / 2), new Vec(x0, -.5, z0 + E / 2), Up); }
            if (styles.Count == 0) Wall(-60, 60, Yellow, Of(Stuff.Pads, 0x1C4585)); if (side == null) FoulWall(0xF1EEE4, styles[0].Coats[0].Of >= Stuff.Fence ? Of(Stuff.Pads, 0x1C4585) : Of(styles[0].Coats[0].Of, styles[0].Coats[0].Rgb));
            double a0 = Turn0, a1 = Turn1; Line l = walls.Part(a0, a1), far = walls.Part(a1, 360 + a0); foreach (Style s in styles) l = l.Cut(s.From).Cut(s.To); List<Vec> p = new List<Vec>(); foreach (Vec q in l.P) if (p.Count == 0 || (q - p[p.Count - 1]).Length > .02) p.Add(q); int outer = p.Count - 1;
            for (int i = 0; i + 1 < far.P.Count; i++) { Vec a = far.P[i], b = far.P[i + 1]; if ((b - a).Length < .02) continue; int cuts = (a - p[0]).Length < 100 || (a - p[outer]).Length < 100 ? 3 : 1; for (int k = 1; k <= cuts; k++) { Vec q = Vec.Mix(a, b, k / (double)cuts); if ((q - p[0]).Length > .02) p.Add(q); } }
            Vec[] way = Joints(p, true); double run = 0, hl = 0; Style last = side; for (int i = 0; i < p.Count; i++)
            {
                int i1 = (i + 1) % p.Count; Vec a = p[i], b = p[i1]; if (i == outer) { run = 0; Close(a, way[i], last, hl, side, WallTop(a, false), (b - a).Unit); } if (i >= outer) { Upright(a, b, way[i], way[i1], 0, WallTop(a, false), WallTop(b, false), side.Coats, side.Cap, .8, run); run += (b - a).Length; continue; }
                double mid = (Angle(a) + Angle(b)) / 2, h = HighAt((a.X + b.X) / 2); Style s = styles[0]; foreach (Style q in styles) if (mid >= q.From && mid <= q.To) s = q; Upright(a, b, way[i], way[i1], 0, h, h, s.Coats, s.Cap, 1.2, run);
                if (i == 0) hl = WallTop(a, false); if (s != last || Math.Abs(h - hl) > .01) Close(a, way[i], last, hl, s, h, (b - a).Unit); last = s; hl = h; run += (b - a).Length;
            }
        }
        /// <summary>Where two pieces of wall of a different make or height meet: closes what stands open there, the end of a solid piece beside wire or a lower one, and the step between fronts that do not lie in one plane. x: the way the wall runs.</summary>
        void Close(Vec p, Vec way, Style a, double ha, Style b, double hb, Vec x)
        {
            List<double> y = new List<double>(); y.Add(0); for (int k = 0; k < 2; k++) { double h = k == 0 ? ha : hb; y.Add(h); foreach (Coat c in (k == 0 ? a : b).Coats) if (c.To > 0 && c.To < h) y.Add(c.To); } y.Sort(); for (int i = 0; i + 1 < y.Count; i++)
            {
                if (y[i + 1] - y[i] < .02) continue; double fa, fb; int ca, cb; double m = (y[i] + y[i + 1]) / 2; bool sa = Full(a, ha, m, out fa, out ca), sb = Full(b, hb, m, out fb, out cb); if (!sa && !sb || sa && sb && Math.Abs(fa - fb) < .01) continue; double d0 = sa && sb ? -Math.Max(fa, fb) : sa ? -fa : -fb, d1 = sa && sb ? -Math.Min(fa, fb) : (sa ? a : b) == side ? .8 : 1.2; bool left = sa && (!sb || fa > fb);
                Still.Ink(Mul(left ? ca : cb, .92), 47); Still.Quad(p + way * d0 + Up * y[i], p + way * d1 + Up * y[i], p + way * d1 + Up * y[i + 1], p + way * d0 + Up * y[i + 1], x * (left ? 1 : -1));
            }
        }
        /// <summary>Is this wall solid at height y? f: so far its front stands before the line of the wall there.</summary>
        static bool Full(Style s, double h, double y, out double f, out int rgb) { f = 0; rgb = 0; double at = 0; for (int i = 0; i < s.Coats.Length; i++) { Coat c = s.Coats[i]; double top = c.To > 0 ? Math.Min(c.To, h) : h; if (y >= at && y < top) { if (c.Of >= Stuff.Fence) return false; f = s.Coats.Length > 1 ? (s.Coats.Length - 1 - i) * .12 : 0; rgb = c.Rgb; return true; } at = Math.Max(at, top); } return false; }
        /// <summary>For every point of a row of upright walls the way outwards along which the two walls that meet there share one edge (a mitre): point + way * thickness.</summary>
        static Vec[] Joints(List<Vec> p, bool closed)
        {
            int n = p.Count; Vec[] j = new Vec[n]; for (int i = 0; i < n; i++)
            {
                Vec a = i > 0 ? -Norm(p[i - 1], p[i]) : closed ? -Norm(p[n - 1], p[0]) : -Norm(p[0], p[1]), b = i + 1 < n ? -Norm(p[i], p[i + 1]) : closed ? -Norm(p[n - 1], p[0]) : a; Vec m = (a + b).Unit; j[i] = m * (1 / Math.Max(.45, Vec.Dot(m, a)));
            }
            return j;
        }
        /// <summary>A piece of wall from a to b (left to right for somebody on the field) between two heights, in layers, with its cap and back. ja, jb: the ways outwards at both ends, see Joints.</summary>
        void Upright(Vec a, Vec b, Vec ja, Vec jb, double low, double ha, double hb, Coat[] coats, int cap, double thick, double run)
        {
            Vec n = Norm(a, b), ka = ja * thick, kb = jb * thick; double at = low, l = (b - a).Length; bool solid = false; for (int i = 0; i < coats.Length; i++)
            {
                Coat c = coats[i]; bool clear = c.Of >= Stuff.Fence; double lid = cap >= 0 && i == coats.Length - 1 && !clear ? .5 : 0, ta = c.To > 0 ? Math.Min(low + c.To, ha) : ha, tb = c.To > 0 ? Math.Min(low + c.To, hb) : hb; if (ta <= at + .01 && tb <= at + .01) continue; Shape g = clear ? Glass : Still; g.Ink(c.Rgb, Mat[(int)c.Of]); double f = coats.Length > 1 && !clear ? (coats.Length - 1 - i) * .12 : 0; Vec oa = ja * -f, ob = jb * -f; Fence(g, a + oa, b + ob, at, ta - lid, tb - lid, n, run);
                if (!clear)
                {
                    Still.Ink(Mul(c.Rgb, .8), 47); Still.Quad(a + ka + Up * at, b + kb + Up * at, b + kb + Up * tb, a + ka + Up * ta, -n); solid = true;
                    if (i + 1 < coats.Length && (ta < ha - .01 || tb < hb - .01)) { bool open = coats[i + 1].Of >= Stuff.Fence; Still.Ink(Mul(c.Rgb, 1.08), 47); Still.Quad(a + oa + Up * ta, b + ob + Up * tb, b + (open ? kb : jb * (.12 - f)) + Up * tb, a + (open ? ka : ja * (.12 - f)) + Up * ta, Up); }      // the ledge on which the next layer stands
                }
                else { int posts = Math.Max(1, (int)Math.Round(l / 10)); Shape t = Still; for (int m = 0; m <= posts; m++) { Vec p = Vec.Mix(a, b, m / (double)posts) - n * .2; double top = ta + (tb - ta) * m / posts; t.Ink(c.Of == Stuff.Panes ? Steel : Mul(c.Rgb, .8), 47); Beam(t, p + Up * at, p + Up * top, .12, 5); } Beam(t, a + Up * (ta - .03) - n * .2, b + Up * (tb - .03) - n * .2, .13, 5); solid = false; }
                at = Math.Max(ta, tb);
            }
            if (cap >= 0) { Vec p = a + Up * ha, q = b + Up * hb, d = Up * .5, oa = ja * -.2, ob = jb * -.2; if (!solid) { ka = ja * .35; kb = jb * .35; } Still.Ink(cap, 47); Still.Quad(p - d + oa, q - d + ob, q + ob, p + oa, n); Still.Quad(p + oa, q + ob, q + kb, p + ka, Up); Still.Quad(p - d, q - d, q - d + ob, p - d + oa, -Up); if (!solid) Still.Quad(p - d + ka, q - d + kb, q + kb, p + ka, -n); }
            else if (solid) { Vec p = a + Up * ha, q = b + Up * hb; Still.Ink(Mul(coats[coats.Length - 1].Rgb, 1.12), 47); Still.Quad(p, q, q + kb, p + ka, Up); }
        }
        /// <summary>A second wall anywhere: along a line at depth d, from height y0 to y1 (the wall behind a fence, a billboard wall, the back of a bank, the backstop).</summary>
        protected void WallAt(Line line, double from, double to, double d, double y0, double y1, int cap, params Coat[] coats)
        {
            Line l = line.Part(from, to); List<Vec> p = new List<Vec>(); for (int i = 0; i < l.P.Count; i++) { Vec q = l.At(i, d); if (p.Count == 0 || (q - p[p.Count - 1]).Length > .02) p.Add(q); } if (p.Count < 2) return; bool closed = to - from >= 359.9; if (closed) p.RemoveAt(p.Count - 1); Vec[] j = Joints(p, closed); double run = 0; if (!closed) foreach (int e in new int[] { 0, p.Count - 1 }) { Vec n = e == 0 ? -Norm(p[0], p[1]) : -Norm(p[e - 1], p[e]), o = l.Out[e == 0 ? 0 : l.Out.Count - 1].Unit; double c = Vec.Dot(n, o); if (c > .8 && c < .99999) j[e] = o * (1 / c); }       // the ends run along the line's own way outwards, so that the next wall which begins there fits without a slit
            for (int i = 0; i + (closed ? 0 : 1) < p.Count; i++) { int k = (i + 1) % p.Count; Upright(p[i], p[k], j[i], j[k], y0, y1, y1, coats, cap, 1, run); run += (p[k] - p[i]).Length; }
            if (!closed && coats[0].Of < Stuff.Fence) foreach (int i in new int[] { 0, p.Count - 1 }) { double top = coats[coats.Length - 1].Of < Stuff.Fence || coats[0].To <= 0 ? y1 : y0 + coats[0].To; Still.Ink(Mul(coats[0].Rgb, .9), 47); Still.Quad(p[i] + Up * y0, p[i] + j[i] + Up * y0, p[i] + j[i] + Up * top, p[i] + Up * top, (i == 0 ? p[0] - p[1] : p[i] - p[i - 1]).Unit); }       // its ends
        }
        /// <summary>A strip of ground, a bank or a sloping cover between two depths: from height y0 in front to y1 behind. material: 81 land in its colour, 44 concrete, 47 paint, 67 canvas, 94 water, 97 rough hillside, 102 see Pens. side: so many feet wide it slopes down to the land at both ends (0: open ends, which must lie inside or behind a stand).</summary>
        protected void Bank(Line line, double from, double to, double d0, double y0, double d1, double y1, int rgb, int material, double side = 0)
        {
            Line l = line.Part(from, to); double run = 0; if (l.P.Count < 2) return; banks.Add(new Rim { On = line, From = from, To = to, D0 = d0, D = d1, Y0 = y0, Y = y1, Back = side }); Still.Ink(rgb, material); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d0, y0), b = l.At(i + 1, d0, y0), c = l.At(i + 1, d1, y1), e = l.At(i, d1, y1); double len = (l.At(i + 1, d1) - l.At(i, d1)).Length; Vec o = (l.Out[i] + l.Out[i + 1]).Unit, n = (Up * (d1 - d0) - o * (y1 - y0)).Unit; Strip(Still, a, b, c, e, n, run, len); run += len; }
            if (side > 0) foreach (int i in new int[] { 0, l.P.Count - 1 }) { Vec w = (l.At(i, d0) - l.At(i == 0 ? 1 : i - 1, d0)).Unit * side, a = l.At(i, d0, y0), b = l.At(i, d1, y1), c = l.At(i, d1, -.6) + w * ((y1 + .6) / Math.Max(1, Math.Max(y0, y1))), e = l.At(i, d0, -.6) + w * ((y0 + .6) / Math.Max(1, Math.Max(y0, y1))); Vec n = Vec.Cross(b - a, e - a).Unit; if (n.Y < 0) n = -n; Still.Quad(a, b, c, e, n); }
        }

        /// <summary>Foul poles: colour, height, with the ladder on the fair side or a bare pole.</summary>
        protected void Poles(int rgb, double high, bool ladder)
        {
            Shape g = Thin.Ink(rgb, 47); for (int s = -1; s <= 1; s += 2) { double px = s < 0 ? G.LeftPole : G.RightPole; Vec f = World(px, G.Back(px)), w = new Vec(-s * .72, 0, .69); if (Math.Abs(Vec.Dot(w, Way0(s))) < .3) w = Way0(s) * -s; Beam(g, f, f + Up * high, .46, 8); g.Ball(f + Up * high, .7, .7, .7, 5); if (!ladder) continue; Beam(g, f + Up * 18 + w * 2.9, f + Up * (high - 2) + w * 2.9, .16, 6); for (double y = 18; y < high - 1; y += 5.6) Beam(g, f + Up * y, f + Up * y + w * 2.9, .14, 5); }
        }
        Vec Way0(int s) { Vec d; Foot(s * 44.5, out d); return d; }

        /// <summary>Two dugouts: colours of the roof, of its edge and of the dark inside.</summary>
        protected void Dugouts(int roof, int edge, int inside)
        {
            Shape g = Still; for (int s = -1; s <= 1; s += 2)
            {
                Vec a = new Vec(s * SideX, 0, SideZ), dir = new Vec(s * SideDir.X, 0, SideDir.Z), o = new Vec(s * SideOut.X, 0, SideOut.Z), c = a + dir * 62 + o * 1.2, e = a + dir * 114 + o * 1.2, back = o * 9.5, h = new Vec(0, 2.95, 0), t = new Vec(0, .5, 0); g.Ink(roof, 55); g.Quad(c + h + t, e + h + t, e + h + t + back, c + h + t + back, Up); g.Ink(edge, 47); g.Quad(c + h, e + h, e + h + t, c + h + t, -o); g.Quad(c + h, c + h + back, c + h + t + back, c + h + t, -dir); g.Quad(e + h, e + h + back, e + h + t + back, e + h + t, dir); g.Ink(inside, 55); g.Quad(c - o * 1.1, e - o * 1.1, e - o * 1.1 + h, c - o * 1.1 + h, -o); g.Quad(c - o * 1.1 + h, e - o * 1.1 + h, e + h, c + h, Up); g.Ink(Mul(roof, .75), 55); g.Quad(c, c + back, c + back + h, c + h, -dir); g.Quad(e, e + back, e + back + h, e + h, dir);
                for (int k = 0; k <= 6; k++) { Vec q = c + dir * (k * 8.66) + h + t + Up * .08; g.Ink(Mul(roof, 1.2), 55); g.Quad(q - dir * .2, q + dir * .2, q + dir * .2 + back, q - dir * .2 + back, Up); }
            }
        }

        /// <summary>Bullpens between the fence and a second wall, for stretches that Grounds marks as Pen: grass (or turf) with mounds and plates, a bench with relievers, the wall behind it. club: 1 the visitors', 2 the home club's.</summary>
        protected void Pens(double from, double to, int club, Coat wall, int cap)
        {
            Line l = walls.Part(from, to); double all = 0; for (int i = 0; i + 1 < l.P.Count; i++) all += (l.At(i + 1, 0) - l.At(i, 0)).Length; double run = 0; Still.Ink((int)Math.Min(255, all) << 16 | (int)(PenBack / 64 * 256) << 8 | (Turf ? 255 : 0), 102); int[] k = { 0, 1, 2, 0, 2, 3 };
            for (int i = 0; i + 1 < l.P.Count; i++) { double len = (l.At(i + 1, 0) - l.At(i, 0)).Length; foreach (int z in new int[] { 0, 1 }) { double d0 = z == 0 ? 0 : 1.2, d1 = z == 0 ? 1.2 : PenBack, y0 = z == 0 ? .02 : .45; Vec[] c = { l.At(i, d0, y0), l.At(i + 1, d0, y0), l.At(i + 1, d1, .45), l.At(i, d1, .45) }; double[] u = { run, run + len, run + len, run }, v = { d0, d0, d1, d1 }; foreach (int q in k) Still.Vertex(c[q], Up, u[q], v[q]); } run += len; }
            WallAt(walls, from, to, PenBack, 0, PenTop, cap, wall); foreach (int e in new int[] { 0, l.P.Count - 1 })
            {   // the partitions at both ends, half a foot thick: two pens that lie side by side make one of a foot
                Vec w = (l.At(e == 0 ? 1 : e - 1, 5) - l.At(e, 5)).Unit, p = l.At(e, .2, 0), q = l.At(e, PenBack, 0), t = w * .5, h0 = Up * Math.Min(PenTop, HighAt(p.X)), h1 = Up * PenTop; Still.Ink(Mul(wall.Rgb, .92), 47); Still.Quad(p, q, q + h1, p + h0, -w); Still.Quad(p + t, q + t, q + t + h1, p + t + h0, w); Still.Ink(cap >= 0 ? cap : Mul(wall.Rgb, 1.08), 47); Still.Quad(p + h0, q + h1, q + t + h1, p + t + h0, Up);
            }
            Vec b0 = new Vec(), b1 = new Vec(); for (int i = 0; i + 1 < l.P.Count; i++) { int k1 = i + 1; Vec u = (l.At(k1, PenBack) - l.At(i, PenBack)).Unit; while (k1 + 1 < l.P.Count && Vec.Dot((l.At(k1 + 1, PenBack) - l.At(k1, PenBack)).Unit, u) > .998) k1++; if ((l.At(k1, PenBack) - l.At(i, PenBack)).Length > (b1 - b0).Length) { b0 = l.At(i, PenBack); b1 = l.At(k1, PenBack); } }
            if ((b1 - b0).Length > 4) { Vec d = (b1 - b0).Unit, n = new Vec(d.Z, 0, -d.X); Bench((b0 + b1) * .5 + n * 1.9, d, n, 0x7A5A3C, club == 1 ? Guest : Host, .45); }       // on the longest straight piece
        }

        // ------------------------------------------------------------------ stands

        /// <summary>Seats: Chairs and Benches (without a back), Bare steps, Cover: canvas or paint over the rows. Colours: Rows: bands of rows from front to back; Blocks: from section to section in turn; Mixed: sections at random.</summary>
        protected enum Sit { Chairs, Benches, Bare, Cover } protected enum Pattern { Rows, Blocks, Mixed }
        /// <summary>What a deck is like. All that is not said has a sensible value.</summary>
        protected sealed class Tier
        {
            public int Rows = 10; public double Pitch = 3.3, Rise = 1.35;                    // a row's depth and height in feet
            public int[] Seats = { 0x2D5FA6 }; public Pattern Bands = Pattern.Rows; public Sit Kind = Sit.Chairs;
            public double People = .9, Section = 34;                                         // share of the seats that are taken; feet from aisle to aisle
            public bool Ground;                                                              // stands on the ground: its front and its sides reach down to it
            public int Face = 0xE8E6DE; public double FaceHigh = 4; public int Stripe = -1; public Stuff FaceOf = Stuff.Plain;       // front edge: colour, height, a stripe along its middle (Glow: a band of lamps)
            public int Concrete = 0xC4C1B8;
            public double Back = 3; public int BackRgb = 0xB9B5AB; public int Shell = 0xC9C6BE; public Stuff ShellOf = Stuff.Cast;       // wall behind the last row: height over it, colour; the outer wall down to the ground, less than 0: none
            public double Posts; public int PostRgb = 0xD8D5CC;                                 // posts under the front edge, every so many feet; 0: none
            public double EyeFrom, EyeTo; public int EyeRgb = 0x1E4A2C;                         // hitters' background: between these directions the rows are covered (colour) and empty
            internal List<double> Steps;                                                     // directions in which the height jumps (FoulSeats)
            public Func<double, double> Lift;                                                // more height by direction (-180..180), for a deck that rises or dips
            public Tier Copy() { return (Tier)MemberwiseClone(); }
        }
        protected const int Glow = -2;
        /// <summary>The upper rear edge of a deck: where the next one, a roof or lamps can begin.</summary>
        protected struct Edge { public double D, Y; public Edge(double d, double y) { D = d; Y = y; } }
        const double Man = 1.22, SeatWide = 2.45, Aisle = 3.2;

        /// <summary>
        /// A deck of seats along a line, between two directions: d: depth of its front edge behind the line, y: height of its lowest step. Gives back its upper rear edge. Rows that would hide the field from the field camera are left out of that picture by themselves.
        /// Behind the outfield wall on the line Walls a deck with d 0..4, y = height of the wall and the usual rows lies exactly where the balls come down.
        /// </summary>
        protected Edge Deck(Line line, double from, double to, double d, double y, Tier t) { int n = rear.N; Edge e = Deck0(line, from, to, d, y, t); Keep(n); return e; }
        Edge Deck0(Line line, double from, double to, double d, double y, Tier t)
        {
            int no = deckNo++; Line l = line.Part(from, to); bool eye = t.EyeTo > t.EyeFrom, sheet = t.Kind == Sit.Cover; if (eye) l = l.Cut(t.EyeFrom).Cut(t.EyeTo); if (t.Steps != null) foreach (double q in t.Steps) l = l.Cut(q); foreach (Rim r in rims) if (r.On == line && r.D < d - .15 && r.D > d - 20) foreach (double q in new double[] { r.From, r.To }) foreach (double turn in new double[] { -360, 0, 360 }) if (q + turn > l.A[0] + .05 && q + turn < l.A[l.A.Count - 1] - .05) l = l.Cut(q + turn); int n = l.P.Count; double deep = t.Rows * t.Pitch, d1 = d + deep, yb = y + t.Rows * t.Rise; if (n < 2) return new Edge(d1, yb); bool closed = to - from >= 359.9;
            double[] s = new double[n], h = new double[n]; for (int i = 0; i < n; i++) { if (i > 0) s[i] = s[i - 1] + (l.At(i, d + deep / 2) - l.At(i - 1, d + deep / 2)).Length; double a = l.A[i]; while (a > 180) a -= 360; h[i] = y + (t.Lift == null ? 0 : t.Lift(a)); } int parts = Math.Max(1, (int)Math.Round(s[n - 1] / t.Section)); double part = s[n - 1] / parts;
            Check(l, d, no, t.Ground ? 0 : y - t.FaceHigh); Rim[] under = rims.ToArray(); rims.Add(new Rim { On = line, From = l.A[0], To = l.A[n - 1], D0 = d, D = d1, Y0 = y, Y = yb + t.Back, Back = t.Back, Lift = t.Lift });
            for (int i = 0; i + 1 < n; i++)
            {
                double s0 = s[i], s1 = s[i + 1], ang = (l.A[i] + l.A[i + 1]) / 2; if (s1 - s0 < .02) continue; while (ang > 180) ang -= 360; bool cover = eye && ang > t.EyeFrom && ang < t.EyeTo; Vec o = (l.Out[i] + l.Out[i + 1]).Unit, nn = -o; if (sheet || cover) Canvas(t, l, i, d, d1, h, s, part, cover); Join(under, line, ang, l, i, d, h, t);
                for (int row = 0; row < t.Rows && !sheet && !cover; row++)
                {
                    double q0 = d + row * t.Pitch, up = row * t.Rise; Vec a = l.At(i, q0, h[i] + up), b = l.At(i + 1, q0, h[i + 1] + up), c = l.At(i + 1, q0 + t.Pitch, h[i + 1] + up), e = l.At(i, q0 + t.Pitch, h[i] + up); double len = (b - a).Length; Shape g = On(a, b, 3); Vec drop = Up * (row == 0 ? .4 : t.Rise);
                    g.Ink(t.Concrete, 44); if (row > 0 || !t.Ground || d <= 1.3 && line == walls) g.Quad(a - drop, b - drop, b, a, nn); Fl(g, a, b, c, e, s0, s1 - s0); if (t.Kind == Sit.Bare) continue;       // the first step of a deck on the ground has its front wall there
                    double knee = row == 0 ? .24 : 0; Vec m0 = Vec.Mix(a, e, .34 + knee), m1 = Vec.Mix(b, c, .34 + knee), k0 = Vec.Mix(a, e, .62 + knee), k1 = Vec.Mix(b, c, .62 + knee), u = Up * 1.15, w = Up * 2.35; bool hidden = g == rear;
                    for (int k = (int)Math.Floor(s0 / part); k * part < s1; k++)
                    {   // from aisle to aisle
                        double lo = Math.Max(s0, k * part + (k == 0 && !closed ? .4 : Aisle / 2)), hi = Math.Min(s1, (k + 1) * part - (k == parts - 1 && !closed ? .4 : Aisle / 2)); if (hi - lo < .3) continue; double x0 = (lo - s0) / (s1 - s0), x1 = (hi - s0) / (s1 - s0), run = lo; int rgb = t.Seats[t.Bands == Pattern.Rows ? row * t.Seats.Length / t.Rows : t.Bands == Pattern.Blocks ? k % t.Seats.Length : (int)((uint)(k * 7919 + no * 31 + 5) * 2654435761u >> 24) % t.Seats.Length];
                        Vec f0 = Vec.Mix(m0, m1, x0), f1 = Vec.Mix(m0, m1, x1), r0 = Vec.Mix(k0, k1, x0), r1 = Vec.Mix(k0, k1, x1);
                        if (t.Kind == Sit.Benches) { g.Ink(rgb, 47); g.Quad(f0 + u, f1 + u, r1 + u, r0 + u, Up); g.Quad(f0 + u - Up * .35, f1 + u - Up * .35, f1 + u, f0 + u, nn); } else { g.Ink(rgb, 48); Strip(g, f0 + u, f1 + u, r1 + u, r0 + u, Up, run, hi - lo); Strip(g, r0 + u, r1 + u, r1 + w - nn * .25, r0 + w - nn * .25, nn, run, hi - lo); }
                        double real = len * (x1 - x0); int seats = (int)(real / SeatWide); double fill = t.People * (t.People > .75 ? 1 : 1.35 - .7 * row / t.Rows); for (int j = 0; j < seats; j++)
                        {
                            Vec p = Vec.Mix(Vec.Mix(a, b, x0), Vec.Mix(a, b, x1), (j + .5) / seats) + Vec.Mix(e - a, c - b, x0 + (x1 - x0) * (j + .5) / seats) * (.45 + knee); bool out0 = p.Z > 100 && Math.Abs(ang) < 62; if (out0) places.Add(p); if (rnd.NextDouble() > fill || row < 3 && d < 14 && InDugout(p)) continue; if (out0) chairs.Add(p); Fan(p, new Vec(0, 0, 90) - p, Man, 1000 + no * 100 + (int)(s0 / 58) + (hidden ? Rear : 0), nn);
                        }
                    }
                }
                // front edge, underside, wall behind the last row, outer wall
                Vec f = l.At(i, d, h[i]), f2 = l.At(i + 1, d, h[i + 1]), z = l.At(i, d1, h[i] + t.Rows * t.Rise), z2 = l.At(i + 1, d1, h[i + 1] + t.Rows * t.Rise), fa = l.At(i, d - .3, h[i]), fb = l.At(i + 1, d - .3, h[i + 1]); double low = t.FaceHigh, hang = Math.Max(low, t.Rise + .5), lip = t.Ground && d < 14 && line == walls ? 0 : 1.2; Shape v = On(f, f2, lip), bk = On(z, z2, t.Back);
                if (t.Ground) { if (d > 1.3 || line != walls) { v.Ink(t.Face, Mat[(int)t.FaceOf]); Fence(v, new Vec(f.X, 0, f.Z), new Vec(f2.X, 0, f2.Z), 0, h[i] + lip, h[i + 1] + lip, nn, s0); } }
                else { v.Ink(t.Face, Mat[(int)t.FaceOf]); Fence2(v, fa, fb, -low, lip, nn, s0); v.Ink(Ceil(t.Concrete), 108); v.Quad(fa - Up * hang, fb - Up * hang, z2 - Up * (t.Rise + .4), z - Up * (t.Rise + .4), -Up); if (hang > low) Fence2(v, fa, fb, -hang, -low, nn, s0); if (t.Stripe != -1) { if (t.Stripe == Glow) v.Ink(0x20242C, 57); else v.Ink(t.Stripe, 47); Fence2(v, l.At(i, d - .42, h[i]), l.At(i + 1, d - .42, h[i + 1]), -low * .78, -low * .22, nn, s0); } }       // measured along the line's own way outwards, so that two pieces share their edge at a bend
                if (lip > 0) { v.Ink(Mul(t.Face, 1.1), 47); Vec i0 = l.At(i, d + .5, h[i]), i1 = l.At(i + 1, d + .5, h[i + 1]), l0 = l.At(i, d - .35, h[i] + lip), l1 = l.At(i + 1, d - .35, h[i + 1] + lip); v.Quad(l0, l1, i1 + Up * lip, i0 + Up * lip, Up); v.Quad(i0, i1, i1 + Up * lip, i0 + Up * lip, o); }
                Vec top = Up * t.Back, back = l.Out[i].Unit * 1.4, back2 = l.Out[i + 1].Unit * 1.4; if (t.Back > 0) { bk.Ink(t.BackRgb, 47); bk.Quad(z - Up * t.Rise, z2 - Up * t.Rise, z2 + top, z + top, nn); bk.Quad(z + top, z2 + top, z2 + top + back2, z + top + back, Up); } else { bk.Ink(t.Concrete, 44); Vec dip = Up * .05, r0 = Up * t.Rise, w0 = l.Out[i].Unit * .06, w1 = l.Out[i + 1].Unit * .06; bk.Quad(z - r0, z2 - r0, z2 - r0 + w1, z - r0 + w0, Up); bk.Quad(z - r0 + w0, z2 - r0 + w1, z2 - dip + w1, z - dip + w0, nn); if (t.Shell >= 0) bk.Quad(z - dip + w0, z2 - dip + w1, z2 + back2 - dip, z + back - dip, Up); } if (t.Ground && t.Shell < 0) { Vec w0 = l.Out[i].Unit * -1.7, w1 = l.Out[i + 1].Unit * -1.7; bk.Ink(Mul(t.Concrete, .95), 44); bk.Quad(new Vec(z.X, 0, z.Z) + w0, new Vec(z2.X, 0, z2.Z) + w1, z2 + w1 - Up * (t.Rise + .03), z + w0 - Up * (t.Rise + .03), o); }       // nobody looks in under the rows from behind
                if (t.Shell >= 0) { bk.Ink(t.Shell, Mat[(int)t.ShellOf]); Vec g0 = new Vec(z.X, 0, z.Z) + back, g1 = new Vec(z2.X, 0, z2.Z) + back2; Fence(bk, g0, g1, -1, z.Y + t.Back, z2.Y + t.Back, o, s0); } else if (t.Back > 0) { bk.Ink(Mul(t.BackRgb, .85), 47); Vec dn = Up * (t.Ground ? t.Rise * 2 : t.Rise + .4); bk.Quad(z + back - dn, z2 + back2 - dn, z2 + top + back2, z + top + back, o); if (!t.Ground) { bk.Ink(Ceil(t.Concrete), 108); bk.Quad(z - dn, z2 - dn, z2 + back2 - dn, z + back - dn, -Up); } }
            }
            if (!closed) foreach (int i in new int[] { 0, n - 1 }) { double a = l.A[i], w = a; while (w > 180) w -= 360; Vec x = l.At(i == 0 ? 1 : n - 2, d) - l.At(i, d); flanks.Add(new Flank { On = line, A = a, First = i == 0, P = l.P[i], Out = l.Out[i], Way = new Vec(x.X, 0, x.Z).Unit, D = d, H = y + (t.Lift == null ? 0 : t.Lift(a > 180 && t.Steps == null ? w : a > 180 ? a - 360 : a)), Rows = t.Rows, T = t }); }       // its sides: see Flanks
            if (t.Posts > 0) { Line m = l.Even(d + 2.4, t.Posts); Still.Ink(t.PostRgb, 47); for (int i = 0; i < m.P.Count; i++) { double a = m.A[i]; while (a > 180) a -= 360; Vec p = m.At(i, d + 2.4, 0), q = p; q.Y = (float)(y + (t.Lift == null ? 0 : t.Lift(a)) - t.FaceHigh * .7); if (closed && i == m.P.Count - 1) break; Beam(Hides(q) ? rear : Still, p, q, .55, 7); } }
            return new Edge(d1, yb);
        }
        sealed class Flank { public Line On; public double A, D, H; public bool First; public Vec P, Out, Way; public int Rows; public Tier T; public Vec At(double d, double y) { Vec v = P + Out * d; v.Y = (float)y; return v; } } readonly List<Flank> flanks = new List<Flank>();
        /// <summary>
        /// The sides of all decks: a low wall of concrete with a top of its own, outside the ends of the steps. Where another deck of the same line goes on at the same height there is none, only the ends of the steps are closed; so rows run on from one deck to the next. Done when everything is built.
        /// </summary>
        void Flanks()
        {
            foreach (Flank f in flanks)
            {
                Tier t = f.T; List<Flank> next = new List<Flank>(); foreach (Flank q in flanks) if (q.First != f.First && q.On.Closed == f.On.Closed && Same(q.On, f.On)) { double w = Math.Abs(q.A - f.A) % 360; if (w < .12 || w > 359.88) next.Add(q); }
                Vec o = -f.Way; bool[] goes = new bool[f.Rows + 1]; double hang = Math.Max(t.FaceHigh, t.Rise + .5); double deep = f.Rows * t.Pitch, d1 = f.D + deep, topY = f.H + f.Rows * t.Rise; for (int r = 0; r < f.Rows; r++)
                {
                    bool step = false; double x = f.D + (r + .5) * t.Pitch, y = f.H + r * t.Rise; foreach (Flank q in next) { double k = (x - q.D) / q.T.Pitch, off = Math.Abs(q.H + (k - .5) * q.T.Rise - y); if (k > -.6 && k < q.Rows + .1 && off < 1.2 && (q.T.Kind == Sit.Cover) == (t.Kind == Sit.Cover)) { goes[r] = true; if (off > .03 || Math.Abs(k - .5 - Math.Round(k - .5)) > .02) step = true; } }
                    if (goes[r] && step && f.First) { Vec a = f.At(f.D + r * t.Pitch, y), b = f.At(f.D + (r + 1) * t.Pitch, y), h = Up * t.Rise; Shape g = On(a, b, 1); g.Ink(Mul(t.Concrete, .95), 44); g.Quad(a - h, b - h, b, a, o); }
                }
                Func<double, double> top = x => f.H + 1.2 + (x - f.D) / deep * (f.Rows * t.Rise + t.Back - 1.2), foot = x => t.Ground ? 0 : f.H - hang + (x - f.D) / deep * (f.Rows * t.Rise - t.Rise - .4 + hang); for (int r = 0; r < f.Rows; r++)
                {
                    if (goes[r]) continue; int e = r; while (e < f.Rows && !goes[e]) e++; double x0 = r == 0 ? f.D - (t.Ground ? 0 : .3) : f.D + r * t.Pitch, x1 = f.D + e * t.Pitch, y0 = top(Math.Max(f.D, x0)), y1 = top(x1); Vec a = f.At(x0, foot(Math.Max(f.D, x0))), b = f.At(x1, foot(x1)), c = f.At(x1, y1), u = f.At(x0, y0), w = o * .1, v = o * -.3; Shape g = On(u, c, 0);
                    g.Ink(Mul(t.Concrete, .95), 44); g.Quad(a + w, b + w, c + w, u + w, o); g.Quad(a + v, b + v, c + v, u + v, -o); g.Quad(a + w, a + v, u + v, u + w, -f.Out); if (e < f.Rows) g.Quad(b + w, b + v, c + v, c + w, f.Out); g.Ink(Mul(t.Concrete, 1.03), 47); g.Quad(u + w, c + w, c + v, u + v, Up);
                    if (e == f.Rows && (t.Back > 0 || t.Shell >= 0)) { Vec k = f.Out.Unit * 1.4, m = f.At(d1, t.Ground || t.Shell >= 0 ? 0 : foot(d1)), z = f.At(d1, topY + t.Back); g.Ink(Mul(t.Concrete, .95), 44); g.Quad(m + w, m + k + w, z + k + w, z + w, o); g.Ink(Mul(t.Concrete, 1.03), 47); g.Quad(z + w, z + k + w, z + k, z, Up); }       // the end of the wall behind the last row
                    r = e;
                }
            }
        }
        /// <summary>Do both describe the same line? (Parks make copies.)</summary>
        static bool Same(Line a, Line b) { if (a == b) return true; int n = a.P.Count - 1, m = b.P.Count - 1; return n > 0 && m > 0 && a.Closed == b.Closed && (a.P[0] - b.P[0]).Length < .02 && (a.P[n] - b.P[m]).Length < .02 && (a.Out[0] - b.Out[0]).Length < .01 && (a.Out[n] - b.Out[m]).Length < .01 && (a.Closed || Math.Abs(a.A[0] - b.A[0]) < .02); }
        /// <summary>Canvas over the rows, tied down at its edges: one sloping sheet in lanes, a little above the steps.</summary>
        void Canvas(Tier t, Line l, int i, double d, double d1, double[] h, double[] s, double lane, bool eye)
        {
            int rgb = eye ? t.EyeRgb : t.Seats[0]; double top = t.Rows * t.Rise, len = s[i + 1] - s[i]; const double Over = 1.05; Vec nn = -(l.Out[i] + l.Out[i + 1]).Unit; Shape g = On(l.At(i, d, h[i]), l.At(i + 1, d1, h[i + 1] + top), 1); lane *= .5;
            for (int k = (int)Math.Floor(s[i] / lane + 1e-6); k * lane < s[i + 1] - 1e-3; k++)
            {
                double x0 = Math.Max(0, (k * lane - s[i]) / len), x1 = Math.Min(1, ((k + 1) * lane - s[i]) / len); if (x1 - x0 < 1e-4) continue; Vec a = Vec.Mix(l.At(i, d, h[i]), l.At(i + 1, d, h[i + 1]), x0), b = Vec.Mix(l.At(i, d, h[i]), l.At(i + 1, d, h[i + 1]), x1), c = Vec.Mix(l.At(i, d1, h[i] + top), l.At(i + 1, d1, h[i + 1] + top), x1), e = Vec.Mix(l.At(i, d1, h[i] + top), l.At(i + 1, d1, h[i + 1] + top), x0), u = Up * Over;
                g.Ink(Mul(rgb, k % 2 == 0 ? 1 : .93), 67); g.Quad(a + u, b + u, c + u, e + u, Vec.Cross(e - a, b - a).Unit); g.Quad(a - Up * .4 + nn * .04, b - Up * .4 + nn * .04, b + u + nn * .04, a + u + nn * .04, nn);
            }
            if (!eye) return; foreach (int k in new int[] { 0, 1 }) { double q = l.A[i + k]; while (q > 180) q -= 360; if (Math.Abs(q - (k == 0 ? t.EyeFrom : t.EyeTo)) > .02) continue; Vec a = l.At(i + k, d, h[i + k]), b = l.At(i + k, d1, h[i + k] + top), w = (l.At(i + 1 - k, d) - l.At(i + k, d)).Unit * -.05; g.Ink(Mul(rgb, .85), 67); g.Quad(a - Up * .4 + w, b - Up * t.Rise + w, b + Up * Over + w, a + Up * Over + w, w.Unit); }
        }
        /// <summary>Closes the gap between the rear wall of a deck and the front of the next one behind or above it with a walk of concrete, so that nobody looks down through it.</summary>
        void Join(Rim[] under, Line line, double ang, Line l, int i, double d, double[] h, Tier t)
        {
            Rim best = null; double at = 0; foreach (Rim r in under)
            {
                if (r.On != line || r.D > d - .15 || r.D < d - 20) continue; double a = ang; while (a > r.To + .01) a -= 360; while (a < r.From - .01) a += 360; if (a > r.To + .01) continue; double y = r.Y + (r.Lift == null ? 0 : r.Lift(ang)); if (y > (h[i] + h[i + 1]) / 2 + .5 || best != null && r.D <= best.D) continue; best = r; at = y;
            }
            if (best == null)
            {   // the crack between the outfield wall and the stand right behind it
                if (line == walls && t.Ground && d > 1.05 && d < 4.2 && !Beside((l.P[i] + l.P[i + 1]) * .5)) { double w = HighAt((l.P[i].X + l.P[i + 1].X) / 2) - .3, wa = Math.Min(Math.Min(w, h[i]), Math.Min(HighAt(l.P[i].X - 1.5), HighAt(l.P[i].X + 1.5)) - .3), wb = Math.Min(Math.Min(w, h[i + 1]), Math.Min(HighAt(l.P[i + 1].X - 1.5), HighAt(l.P[i + 1].X + 1.5)) - .3); Still.Ink(Mul(t.Concrete, .9), 44); Still.Quad(l.At(i, .9, wa), l.At(i + 1, .9, wb), l.At(i + 1, d, wb), l.At(i, d, wa), Up); } return;
            }
            foreach (Rim r in under) if (r.On == line && r.D > d - .15 && r.D0 < d - .5) { double a = ang; while (a > r.To + .01) a -= 360; while (a < r.From - .01) a += 360; if (a > r.To + .01) continue; double y = r.Y + Raise(r, ang) - r.Back; if (y > at - 4 && y < (h[i] + h[i + 1]) / 2 + 4) return; }       // rows of another deck fill the place
            double d0 = best.D + (best.Back > 0 ? .9 : -.05); if (d - d0 < .1) return; double e0 = best.Y + Raise(best, l.A[i]) - .12, e1 = best.Y + Raise(best, l.A[i + 1]) - .12; Shape g = On(l.At(i, d0, e0), l.At(i + 1, d, e1), 0); Vec j0 = l.At(i, d0, e0), j1 = l.At(i + 1, d0, e1), j2 = l.At(i + 1, d, e1), j3 = l.At(i, d, e0), th = Up * 1.2; g.Ink(Mul(t.Concrete, .96), 44); g.Quad(j0, j1, j2, j3, Up); if (t.Ground) return;
            if (e0 - 1.2 < h[i] - Math.Max(t.FaceHigh, t.Rise + .5)) g.Quad(j3 - th, j2 - th, j2, j3, l.Out[i].Unit); if (!l.Closed && i == 0) g.Quad(j0 - th, j3 - th, j3, j0, (j0 - j1).Unit); if (!l.Closed && i + 2 == l.P.Count) g.Quad(j1 - th, j2 - th, j2, j1, (j1 - j0).Unit); g.Ink(Ceil(t.Concrete), 108); g.Quad(j0 - th, j1 - th, j2 - th, j3 - th, -Up);       // a floor of its own thickness, also where its end stands open
        }
        static double Raise(Rim r, double a) { if (r.Lift == null) return 0; while (a > 180) a -= 360; while (a < -180) a += 360; return r.Lift(a); }
        static void Fence2(Shape g, Vec a, Vec b, double low, double high, Vec n, double run) { double l = (b - a).Length; Vec p = a + Up * low, q = b + Up * low, q1 = b + Up * high, p1 = a + Up * high; g.Vertex(p, n, run, low); g.Vertex(q, n, run + l, low); g.Vertex(q1, n, run + l, high); g.Vertex(p, n, run, low); g.Vertex(q1, n, run + l, high); g.Vertex(p1, n, run, high); }
        /// <summary>Test build: does the front of a deck stand on the field?</summary>
        void Check(Line l, double d, int no, double under) { if (under > 12) return; for (int i = 0; i < l.P.Count; i++) { Vec p = l.At(i, d); if (p.X > Corners()[0].X && p.X < Corners()[G.Wall.Length - 1].X && p.Z < BackAt(p.X) - 1 && p.Z > FrontAt(p.X) + 1) { Note("deck number " + (no + 1) + " stands on the field near direction " + l.A[i].ToString("0", CultureInfo.InvariantCulture) + ": choose a greater depth"); return; } } }

        /// <summary>The seats beside the foul lines and behind home, from the low wall upwards: a walk behind the wall, then the rows. corner: direction up to which they go round both poles (45: to the poles, 38: seven degrees round the corner on top of the wall).</summary>
        protected Edge FoulSeats(double corner, Tier t) { return FoulSeats(corner, 360 - corner, t); }
        /// <summary>The same for a part of the way from the right field corner (45 or less) round behind home (180) to the left field corner (315 or more). The upper rear edge that comes back has the height it has at the beginning (from).</summary>
        protected Edge FoulSeats(double from, double to, Tier t)
        {
            t = t.Copy(); t.Ground = true; t.Face = Mul(t.Concrete, .92); t.FaceOf = Stuff.Concrete; if (from == 45) from = Turn1; if (to == 315) to = 360 + Turn0; double over = Math.Max(0, SideHigh - 2.67); Func<double, double> own = t.Lift, inside = delegate(double a) { for (int i = 0; i < 2; i++) { double e = i == 0 ? from : to, q = a - e; while (q > 180) q -= 360; while (q < -180) q += 360; if (Math.Abs(q) < .05) { double k0, h0, k1, h1; WallAt(e - .05, out k0, out h0); WallAt(e + .05, out k1, out h1); return Math.Abs(k0 * h0 - k1 * h1) < .12 ? a : a - q + (i == 0 ? .05 : -.05); } } return a; };       // only where the wall makes a step there
            t.Lift = delegate(double a) { double k, h; WallAt(inside(a), out k, out h); return k * (h + .9) + (1 - k) * over + (own == null ? 0 : own(a)); }; t.Steps = new List<double>(); Vec[] c = Corners(); for (int i = 1; i + 1 < c.Length; i++) if (Math.Abs(HighAt((c[i - 1].X + c[i].X) / 2) - HighAt((c[i].X + c[i + 1].X) / 2)) > .05) foreach (double turn in new double[] { 0, 360 }) { double a = Angle(c[i]) + turn; if (a > from + .1 && a < to - .1) { t.Steps.Add(a - .04); t.Steps.Add(a + .04); } }
            Line l = walls.Part(from, to); foreach (double q in t.Steps) l = l.Cut(q); Still.Ink(0xB9B5AB, 44); for (int i = 0; i + 1 < l.P.Count; i++) { double k0, h0, k1, h1; WallAt(inside(l.A[i]), out k0, out h0); WallAt(inside(l.A[i + 1]), out k1, out h1); Still.Quad(l.At(i, .5, (.1 + over) * (1 - k0) + (h0 - .5) * k0), l.At(i + 1, .5, (.1 + over) * (1 - k1) + (h1 - .5) * k1), l.At(i + 1, 5.5, .1 + k1 * (h1 + .9) + (1 - k1) * over), l.At(i, 5.5, .1 + k0 * (h0 + .9) + (1 - k0) * over), Up); } Edge e1 = Deck(walls, from, to, 5.4, .4, t); return new Edge(e1.D, e1.Y + t.Lift(from));
        }
        /// <summary>How much of the way up to the outfield wall the foul wall has gone in this direction (0..1), and the height of the outfield wall there or at its end.</summary>
        void WallAt(double a, out double k, out double high) { while (a > 180) a -= 360; Vec d; if (a >= Turn0 && a <= Turn1) { k = 1; high = HighAt(Foot(a, out d).X); return; } Vec[] c = Corners(); high = HighAt(c[a < 0 ? 0 : c.Length - 1].X * .999); k = Math.Max(0, Math.Min(1, (WallTop(Foot(a, out d), false) - SideHigh) / Math.Max(.01, high - SideHigh))); }
        /// <summary>A place on a line round the field: direction, depth behind the line, height.</summary>
        protected static Vec On(Line line, double angle, double d, double y) { Line l = line.Part(angle, angle + .05); return l.P.Count == 0 ? At(angle, 300, y) : l.At(0, d, y); }
        /// <summary>Height at which the balls come down at a place behind the outfield wall: there people, grass or roofs should be.</summary>
        protected double LandsAt(Vec p) { double x = Px(p.X); return G.Floor(x, Math.Max(0, (p.Z - BackAt(p.X)) / FZ)) * High; }
        /// <summary>Several decks above each other along one ring, as in the round stadiums of the sixties and seventies: each begins over feet in front of the rear edge of the one below, head feet above its last row. Gives back the upper rear edge.</summary>
        protected Edge Bowl(Line ring, double from, double to, double d, double y, double over, double head, params Tier[] decks) { Edge e = new Edge(d + over, y - head); foreach (Tier t in decks) e = Deck(ring, from, to, e.D - over, e.Y + head, t); return e; }

        // ------------------------------------------------------------------ roofs and arches

        /// <summary>Flat, Folds: plates folded to a zigzag, Waves.</summary>
        protected enum Lid { Flat, Folds, Waves }
        sealed class Rim { public Line On; public double From, To, D0, D, Y0, Y, Back; public Func<double, double> Lift; } readonly List<Rim> rims = new List<Rim>(), banks = new List<Rim>();
        /// <summary>A roof along a line from depth d0 to d1, height y0 in front and y1 behind. edge: colour and height of its front edge. step, wave: length and height of a fold or wave. It gets posts by itself where the rear edge of a deck of the same line lies below it.</summary>
        protected void Roof(Line line, double from, double to, double d0, double d1, double y0, double y1, Lid kind, int rgb, int edge, double high, double step, double wave)
        {
            int own = spans.Count, mark = Still.N; Line l = line.Part(from, to); Cross(line, l, d0, d1, Math.Min(y0, y1) - high, Math.Max(y0, y1)); if (kind != Lid.Flat) l = l.Even((d0 + d1) / 2, step / (kind == Lid.Folds ? 2 : 8)); double run = 0; for (int i = 0; i + 1 < l.P.Count; i++)
            {
                double u0 = kind == Lid.Flat ? 0 : kind == Lid.Folds ? i % 2 * wave : wave * (.5 - .5 * Math.Cos(i * Math.PI / 4)), u1 = kind == Lid.Flat ? 0 : kind == Lid.Folds ? (i + 1) % 2 * wave : wave * (.5 - .5 * Math.Cos((i + 1) * Math.PI / 4)); Vec a = l.At(i, d0, y0 + u0), b = l.At(i + 1, d0, y0 + u1), c = l.At(i + 1, d1, y1 + u1), e = l.At(i, d1, y1 + u0), o = (l.Out[i] + l.Out[i + 1]).Unit, th = Up * high; double len = (c - e).Length; if (len < .02) continue; bool hid = RoofRear(l, i, d0, d1, y0, y1); Shape g = hid ? rear : Still;
                Plank(g, a, b, c, e, o, high, kind, rgb, edge, run); if (hid && Beside((a + b + c + e) * .25)) laps.Add(new Lap { On = line, D0 = d0, D1 = d1, Y0 = Math.Min(y0, y1), Y1 = Math.Max(y0, y1), Plate = new Vec[] { a, b, c, e }, Out = o, High = high, Kind = kind, Rgb = rgb, Edge = edge, Run = run }); run += len;
                foreach (int k in new int[] { 0, 1 }) { int next = k == 0 ? i - 1 : i + 1; if (next >= 0 && next < l.P.Count - 1 && (hid || !RoofRear(l, next, d0, d1, y0, y1))) continue; Vec p = k == 0 ? a : b, q = k == 0 ? e : c; g.Ink(edge, 47); g.Quad(p - th, q - Up * .6, q, p, (a - b).Unit * (k == 0 ? 1 : -1)); }
            }
            Mark(own, mark, l, d0, y0);
            Line m = kind == Lid.Flat ? line.Part(from, to).Even(d1, 28) : l; for (int i = 0; i < m.P.Count; i += kind == Lid.Flat ? 1 : kind == Lid.Folds ? 2 : 8)
            {
                double best = -1, at = 0; foreach (Rim r in rims) if (r.On == line && r.D > d0 - 2 && r.D < d1 + 4) { double a = m.A[i]; while (a > r.To + .5) a -= 360; while (a < r.From - .5) a += 360; if (a > r.To + .5) continue; double w = a; while (w > 180) w -= 360; double y = r.Y + (r.Lift == null ? 0 : r.Lift(w)); if (y > best && y < Math.Max(y0, y1)) { best = y; at = Math.Min(r.D + .7, d1 - .5); } }
                if (best < 0) continue; Vec foot = m.At(i, at, best), top = m.At(i, at, y0 + (y1 - y0) * (at - d0) / (d1 - d0) - .5); if (top.Y <= foot.Y) continue; bool hid = Beside(top) || Hides(top) || Hides(m.At(i, d0, y0)) || Hides(m.At(i, d1, y1)); Action<Shape> draw = q => { q.Ink(edge, 47); Beam(q, foot, top, .5, 6); }; draw(hid ? rear : Still); if (hid && Beside(top)) laps.Add(new Lap { On = line, D0 = at, D1 = at, Y0 = foot.Y, Y1 = top.Y, Mid = top, Draw = draw });
            }
        }
        /// <summary>One plate of a roof: front edge a b, rear edge e c, o the way outwards, high the height of its front edge.</summary>
        static void Plank(Shape g, Vec a, Vec b, Vec c, Vec e, Vec o, double high, Lid kind, int rgb, int edge, double run)
        {
            Vec th = Up * high, lo = Up * .6, n = Vec.Cross(e - a, b - a).Unit; if (n.Y < 0) n = -n; g.Ink(rgb, kind == Lid.Flat ? 75 : 47); Strip(g, a, b, c, e, n, run, (c - e).Length); g.Ink(Ceil(rgb), 108); g.Quad(a - th, b - th, c - lo, e - lo, -Up); g.Ink(edge, 47); g.Quad(a - th, b - th, b, a, -o); g.Quad(e - lo, c - lo, c, e, o);
        }
        /// <summary>Colour of the underside of a roof or deck: that of its top, dustier and a shade darker.</summary>
        static int Ceil(int rgb) { int r = 0; for (int k = 0; k < 24; k += 8) r |= (int)Math.Min(255, ((rgb >> k & 255) * .55 + (0xC2BBAA >> k & 255) * .45) * .80) << k; return r; }

        // Roofs, rims, arches and lamps in the picture of the field camera. In the outfield they stand as they are. Beside the foul lines and behind home they would cover the people below them and at last the field, so they are left out there; but a roof that comes from the outfield must not end at the corner like something sawn off.
        // It goes on round the corner up to the place where the stand is widest (in a closed bowl that is at the edge of the picture) and from there it sinks and narrows over some ninety feet into the wall behind the last row, together with everything that belongs to it. A roof that begins beside the lines is not shown at all, nor are its lamps.
        sealed class Lap { public Line On; public double D0, D1, Y0, Y1, High, Run; public Lid Kind; public int Rgb, Edge; public Vec[] Plate; public Vec Out, Mid; public Action<Shape> Draw; public bool Whole; } readonly List<Lap> laps = new List<Lap>();
        sealed class Span { public Line On; public bool Right, Begins; public Vec Begin; public double D0, D1, Y0, Y1; public int At = -1; public Vec Seen; } readonly List<Span> spans = new List<Span>();
        sealed class Rest { public Line On; public bool Right; public double D, Y, From, Long; public List<Vec> Q = new List<Vec>(); public List<double> S = new List<double>(); }
        /// <summary>Does a piece begin (right) or end (left) exactly where a closed ring is widest? Then the park has drawn the part in the outfield itself, and here it goes on.</summary>
        static bool Widest(Line line, Line l, bool right, double d) { if (!line.Closed) return false; int i = right ? 0 : l.P.Count - 1; double x = l.At(i, d).X * (right ? 1 : -1); if (x < 100) return false; for (int k = 0; k < line.P.Count; k++) if (line.At(k, d).X * (right ? 1 : -1) > x + .5) return false; return true; }
        /// <summary>Takes note of a roof that reaches a corner of the outfield from the inside.</summary>
        void Cross(Line line, Line l, double d0, double d1, double y0, double y1) { int n = l.P.Count; if (n < 2) return; foreach (bool right in new bool[] { false, true }) { double w = right ? Turn1 - 1 : Turn0 + 1; bool over = false; for (int t = -360; t <= 360; t += 360) if (l.A[0] + t <= w && l.A[n - 1] + t >= w) over = true; bool starts = !over && Widest(line, l, right, d0); if (over || starts) spans.Add(new Span { Begins = starts, Begin = l.At(right ? 0 : n - 1, (d0 + d1) / 2), On = line, Right = right, D0 = d0, D1 = d1, Y0 = y0, Y1 = y1 }); } }
        /// <summary>The part of a roof beside the foul lines on which something stands; null when there is no roof below this place or it lies in the outfield.</summary>
        Lap LapAt(Vec p) { if (p.Y < 15 || !Beside(p)) return null; foreach (Lap q in laps) if (q.Plate != null && (q.Plate[1] - q.Plate[0]).Length > 6 && Math.Abs(p.Y - (q.Y0 + q.Y1) / 2) < 9 && Within(p, q.Plate)) return q; return null; }
        /// <summary>Something that stands on such a roof (a light tower, lamps): it shares its fate.</summary>
        void OnLap(Lap roof, Vec p, Action<Shape> draw) { draw(rear); laps.Add(new Lap { On = roof.On, D0 = roof.D0, D1 = roof.D1, Y0 = roof.Y0, Y1 = roof.Y1, Mid = p, Draw = draw, Whole = true }); }
        Rest Anchor(Span p, Rim r)
        {
            double w = p.Right ? Turn1 : Turn0; if (!p.On.Closed) { while (w < p.On.A[0] - .5) w += 360; while (w > p.On.A[p.On.A.Count - 1] + .5) w -= 360; } Line l = p.On.Part(p.Right ? w : w - 118, p.Right ? w + 118 : w); int n = l.P.Count; if (n < 2) return null; Rest e = new Rest { On = p.On, Right = p.Right, D = r == null ? p.D1 : r.D, Y = r == null ? p.Y0 - 7 : r.Y + Raise(r, w), Long = 90 }; double far = 0; for (int k = 0; k < n; k++)
            {
                int i = p.Right ? k : n - 1 - k; Vec q = l.At(i, e.D, e.Y + (r == null ? 0 : Raise(r, l.A[i]) - Raise(r, w))); if (k > 0) { double s = (new Vec(q.X, 0, q.Z) - new Vec(e.Q[e.Q.Count - 1].X, 0, e.Q[e.Q.Count - 1].Z)).Length; if (s < .02) continue; e.S.Add(e.S[e.S.Count - 1] + s); } else e.S.Add(0); e.Q.Add(q); if (Math.Abs(q.X) > far + .4) { far = Math.Abs(q.X); e.From = e.S[e.S.Count - 1]; }
            }
            if (e.Q.Count < 2) return null; if (p.Begins) { Vec z = p.Begin; double best = 1e18, at = 0; for (double s = 0; s <= e.S[e.S.Count - 1]; s += 1) { Vec q = Way(e, s); double x = (q.X - z.X) * (q.X - z.X) + (q.Z - z.Z) * (q.Z - z.Z); if (x < best) { best = x; at = s; } } e.From = Math.Max(e.From, at + 1); } for (double s = e.From; s < e.From + 94 && s < e.S[e.S.Count - 1]; s += 4) { Vec q = Way(e, s); if (Hides(q + Up * 5)) { e.Long = Math.Min(e.Long, s - e.From - 5); break; } } if (e.Long < 30) { e.From = Math.Max(0, e.From - (30 - e.Long)); e.Long = 30; } return e;
        }
        static Vec Way(Rest e, double s) { int i = 0; while (i + 2 < e.Q.Count && e.S[i + 1] < s) i++; return Vec.Mix(e.Q[i], e.Q[i + 1], Math.Max(0, Math.Min(1, (s - e.S[i]) / (e.S[i + 1] - e.S[i])))); }
        /// <summary>How much of a roof is left at this place, 1 all .. 0 nothing, and the point on the wall behind the last row into which it sinks there.</summary>
        static double Share(Rest e, Vec p, out Vec to)
        {
            double best = 1e18, at = 0; to = p; for (int i = 0; i + 1 < e.Q.Count; i++) { Vec a = e.Q[i], b = e.Q[i + 1]; double x = b.X - a.X, z = b.Z - a.Z, k = ((p.X - a.X) * x + (p.Z - a.Z) * z) / (x * x + z * z); k = k < 0 ? 0 : k > 1 ? 1 : k; double u = p.X - a.X - x * k, v = p.Z - a.Z - z * k, d = u * u + v * v; if (d < best) { best = d; to = Vec.Mix(a, b, k); at = e.S[i] + (e.S[i + 1] - e.S[i]) * k; } }
            double t = (at - e.From) / e.Long; return t <= 0 ? 1 : t >= 1 ? 0 : 1 - t * t * (3 - 2 * t);
        }
        static Vec Sink(Rest e, Vec p) { Vec to; double k = Share(e, p, out to); return k >= 1 ? p : to + (p - to) * k; }
        /// <summary>Remembers of which roof in the outfield a continuation is the end: a point of the visible part, or, when all of this piece lies beside the lines, its end towards the outfield.</summary>
        void Mark(int own, int mark, Line l, double d, double y) { for (int i = own; i < spans.Count; i++) if (!spans[i].Begins && Still.N > mark) { spans[i].At = mark; spans[i].Seen = new Vec(Still.V[mark], Still.V[mark + 1], Still.V[mark + 2]); } else spans[i].Seen = l.At(spans[i].Right ? 0 : l.P.Count - 1, d, y); }
        /// <summary>Does something visible go on from here in the outfield at the same height?</summary>
        bool Stands(Vec p) { for (int i = 0; i + 11 < Still.N; i += 12) if (Math.Abs(Still.V[i + 1] - p.Y) < .3 && Math.Abs(Still.V[i] - p.X) < 30 && Math.Abs(Still.V[i + 2] - p.Z) < 30) return true; return false; }
        void Tails()
        {
            spans.RemoveAll(p => p.At < 0 ? !Stands(p.Seen) : Still.N <= p.At || (new Vec(Still.V[p.At], Still.V[p.At + 1], Still.V[p.At + 2]) - p.Seen).Length > .001);       // the park has taken the part in the outfield out of Still: then this camera sees nothing of the roof
            if (spans.Count == 0 || laps.Count == 0) return; List<Rest> rests = new List<Rest>(); for (int pass = 0; pass < 2; pass++) foreach (Span p in spans)
                {
                    Rim best = null; double w = p.Right ? Turn1 + 1 : Turn0 - 1; foreach (Rim r in rims) { if (r.D < p.D0 - 3 || r.D > p.D1 + 12 || !Same(r.On, p.On)) continue; bool over = false; for (int t = -360; t <= 360; t += 360) if (r.From + t <= w && r.To + t >= w) over = true; if (over && r.Y - r.Back + Raise(r, w) < p.Y1 - .4 && (best == null || r.Y > best.Y)) best = r; }
                    if (best == null != (pass == 1)) continue; bool have = false; foreach (Rest q in rests) if (q.Right == p.Right && Same(q.On, p.On) && (pass == 1 ? p.D1 > q.D - 24 && p.D0 < q.D + 8 && p.Y0 < q.Y + 30 && p.Y1 > q.Y : Math.Abs(q.D - best.D) < 4 && Math.Abs(q.Y - best.Y - Raise(best, w)) < 8)) have = true; if (have) continue; Rest e = Anchor(p, best); if (e != null) { rests.Add(e); }
                }
            Shape one = new Shape(); foreach (Lap q in laps)
            {
                Vec mid = q.Plate != null ? (q.Plate[0] + q.Plate[1] + q.Plate[2] + q.Plate[3]) * .25 : q.Mid; bool right = mid.X > 0, joins = false; foreach (Span p in spans) if (p.Right == right && q.D0 < p.D1 + 4 && q.D1 > p.D0 - 4 && q.Y0 < p.Y1 + 10 && q.Y1 > p.Y0 - 10 && Same(p.On, q.On)) { joins = true; break; } if (!joins) continue;
                Rest e = null; double far = 1e9; foreach (Rest r in rests) if (r.Right == right && Same(r.On, q.On)) { double w = Math.Abs((q.D0 + q.D1) / 2 - r.D) + Math.Abs(q.Y0 - r.Y); if (w < far) { far = w; e = r; } } if (e == null) continue; Vec to; double k = Share(e, mid, out to); if (q.Whole) { if (k > .97 && !Hides(mid)) q.Draw(front); continue; }
                if (q.Plate == null) { if (k <= .02) continue; one.N = 0; q.Draw(one); Lower(one, e); continue; }
                Vec a = q.Plate[0], b = q.Plate[1], c = q.Plate[2], d = q.Plate[3]; double k0 = Share(e, (a + d) * .5, out to), k1 = Share(e, (b + c) * .5, out to); if (k0 <= 0 && k1 <= 0) continue; double len = (c - d).Length; int n = k0 >= 1 && k1 >= 1 ? 1 : Math.Max(1, (int)Math.Ceiling(len / 6)); for (int i = 0; i < n; i++)
                {
                    double t0 = i / (double)n, t1 = (i + 1) / (double)n; Vec p0 = Vec.Mix(a, b, t0), p1 = Vec.Mix(a, b, t1), p2 = Vec.Mix(d, c, t1), p3 = Vec.Mix(d, c, t0); if (Share(e, (p0 + p3) * .5, out to) <= 0 || Hides(Sink(e, p0)) || Hides(Sink(e, p1)) || Hides(Sink(e, p2)) || Hides(Sink(e, p3))) continue; one.N = 0; Plank(one, p0, p1, p2, p3, q.Out, q.High, q.Kind, q.Rgb, q.Edge, q.Run + len * t0); Lower(one, e);
                }
            }
        }
        /// <summary>Takes a finished piece over into the picture of the field camera, sunk as far as the place asks for.</summary>
        void Lower(Shape one, Rest e) { for (int i = 0; i + 11 < one.N; i += 12) { Vec p = Sink(e, new Vec(one.V[i], one.V[i + 1], one.V[i + 2])); front.Ink((int)(one.V[i + 8] * 255 + .5f) << 16 | (int)(one.V[i + 9] * 255 + .5f) << 8 | (int)(one.V[i + 10] * 255 + .5f), (int)(one.V[i + 11] + .5f)); front.Vertex(p, new Vec(one.V[i + 3], one.V[i + 4], one.V[i + 5]), one.V[i + 6], one.V[i + 7]); } }
        bool RoofRear(Line l, int i, double d0, double d1, double y0, double y1) { return Beside((l.At(i, (d0 + d1) / 2) + l.At(i + 1, (d0 + d1) / 2)) * .5) || On(l.At(i, d0, y0), l.At(i + 1, d0, y0), 0) == rear || On(l.At(i, d1, y1), l.At(i + 1, d1, y1), 0) == rear; }
        /// <summary>A flat roof with an edge 2.3 feet high.</summary>
        protected void Roof(Line line, double from, double to, double d0, double d1, double y0, double y1, int rgb, int edge) { Roof(line, from, to, d0, d1, y0, y1, Lid.Flat, rgb, edge, 2.3, 0, 0); }
        /// <summary>A row of open round arches along a line (a rim like the one of St. Louis, or a frieze): each bay feet wide, high feet high from y upwards, deep feet thick; post: width of the pillars.</summary>
        protected void Arches(Line line, double from, double to, double d, double y, double bay, double high, double deep, double post, int rgb)
        {
            int own = spans.Count, mark = Still.N; Line part = line.Part(from, to), l = part.Even(d, bay); Cross(line, part, d, d + deep, y, y + high); for (int i = 0; i + 1 < l.P.Count; i++)
            {
                Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), o = (l.Out[i] + l.Out[i + 1]).Unit; Action<Shape> draw = g => Bay(g, a, b, o, high, deep, post, rgb); if (!Beside((a + b) * .5)) { draw(On(a, b, high)); continue; }
                draw(rear); laps.Add(new Lap { On = line, D0 = d, D1 = d + deep, Y0 = y, Y1 = y + high, Mid = (a + b) * .5 + Up * high, Draw = draw });
            }
            Mark(own, mark, part, d, y);
        }
        /// <summary>One arch from pillar to pillar.</summary>
        static void Bay(Shape g, Vec a, Vec b, Vec o, double high, double deep, double post, int rgb)
        {
            const int N = 10; Vec x = (b - a).Unit; double y = a.Y, w = (b - a).Length, rad = (w - post) / 2, spring = high - rad * 1.0 - Math.Max(.6, post * .6); Vec back = o * deep; if (spring < 0) spring = 0; Vec c = a + x * (w / 2) + Up * spring; g.Ink(rgb, 47);
            foreach (int k in new int[] { 0, 1 }) { Vec z = k == 0 ? new Vec() : back, m = k == 0 ? -o : o; for (int j = 0; j < N; j++) { Vec p = Ark(c, x, rad, high - spring, j, N), q = Ark(c, x, rad, high - spring, j + 1, N); Vec p1 = new Vec(p.X, y + high, p.Z), q1 = new Vec(q.X, y + high, q.Z); g.Quad(p + z, q + z, q1 + z, p1 + z, m); } g.Quad(a + z, a + x * (post / 2) + z, a + x * (post / 2) + Up * high + z, a + Up * high + z, m); g.Quad(b - x * (post / 2) + z, b + z, b + Up * high + z, b - x * (post / 2) + Up * high + z, m); }
            g.Quad(a + Up * high, b + Up * high, b + Up * high + back, a + Up * high + back, Up); g.Ink(Mul(rgb, .86), 47); for (int j = 0; j < N; j++) { Vec p = Ark(c, x, rad, high - spring, j, N), q = Ark(c, x, rad, high - spring, j + 1, N); g.Quad(p, q, q + back, p + back, (c - (p + q) * .5).Unit); } foreach (int k in new int[] { 0, 1 }) { Vec p = k == 0 ? a + x * (post / 2) : b - x * (post / 2); g.Quad(p, p + back, p + back + Up * spring, p + Up * spring, x * (k == 0 ? 1 : -1)); }
        }
        static Vec Ark(Vec c, Vec x, double r, double most, int j, int n) { double w = Math.PI * j / n; return c - x * (Math.Cos(w) * r) + Up * Math.Min(most - .3, Math.Sin(w) * r); }
    }

    /// <summary>For a park whose model is not there yet: its own shape with the usual walls, a double-decked stand and bleachers.</summary>
    sealed class PlainModel : ParkModel
    {
        public PlainModel(Render r) : base(r) { }
        protected override void Build()
        {
            double top = 0; foreach (Vec c in Corners()) top = Math.Max(top, HighAt(c.X)); Wall(-60, 60, Yellow, Of(Stuff.Pads, 0x2B5D45)); Poles(0xF7CB2B, 60, true); Dugouts(0x24513D, 0xDCDDD2, 0x1B2620); Edge e = FoulSeats(45, new Tier { Rows = 14, Seats = new int[] { 0x2F6DA8 } }); Deck(Walls, 50, 310, e.D - 10, e.Y + 11, new Tier { Rows = 10, Rise = 1.8, Seats = new int[] { 0x2F6DA8 }, Posts = 30 }); Deck(Walls, -45, 45, 1.5, top, new Tier { Rows = 13, Kind = Sit.Benches, Seats = new int[] { 0x6E8F9C }, Ground = true, EyeFrom = -4, EyeTo = 4 });
            Board(Beyond(0, 70, 52), 62, Dark, 2); foreach (double a in new double[] { -30, 30 }) Tower(Beyond(a, 80, 0), 95, 8, 5, Mast.Lattice); Trees(-60, 60, 110, 260, 260, 7, Leaf.Round);
        }
    }
}

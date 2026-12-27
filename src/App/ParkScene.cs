using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Threading;

namespace RbiSeason.App
{
    /// <summary>Second part of the kit for ballparks: sky and light, painted signs, boards, lights, flags, domes, water, and all that lies beyond the park. See ParkModel.cs.</summary>
    abstract partial class ParkModel
    {
        // ------------------------------------------------------------------ sky and light

        /// <summary>Clear blue with small clouds; Hazy: pale and warm, far things fade; Overcast; Evening: low warm sun; Inside: under a closed roof.</summary>
        protected enum Day { Clear, Hazy, Overcast, Evening, Inside }
        /// <summary>Colours of the sky from overhead to the horizon, share of clouds (0..1), two ridges of far hills in the sky itself (their height, 1 = a few degrees, 0 none; colours).</summary>
        protected int SkyTop = 0x3373D1, SkyMid = 0x5CA1EB, SkyLow = 0xCCE6F7, FarRidge = 0x9DB7C4, NearRidge = 0x7FA089; protected double Clouds = .5, Ridges;
        /// <summary>Colour of the haze and how much of it lies over things a quarter of a mile away (0..1).</summary>
        protected int Haze = 0xCFE2EE; protected double HazeThick = .15;
        /// <summary>Way to the sun; strength of sun and sky light; their colours; colour of the light that comes back from the ground.</summary>
        protected Vec SunFrom = SunAt; protected double SunLight = 1, SkyLight = .52; protected int SunRgb = 0xFFF3D8, SkyShade = 0xBFD9FF, GroundShade = 0xA09C7E;
        /// <summary>Sets all of the above at once; single values can be changed afterwards.</summary>
        protected void Weather(Day d)
        {
            if (d == Day.Hazy) { SkyTop = 0x5E93CF; SkyMid = 0x9CC3E2; SkyLow = 0xE8E6DA; Clouds = .22; Haze = 0xDDE0DC; HazeThick = .42; SunRgb = 0xFFEFCB; SkyShade = 0xCFDDF2; }
            else if (d == Day.Overcast) { SkyTop = 0xA9B8C6; SkyMid = 0xBCC8D2; SkyLow = 0xDCE2E6; Clouds = .95; Haze = 0xD0D8DD; HazeThick = .40; SunLight = .55; SkyLight = .80; SunRgb = 0xF6F3EA; SkyShade = 0xD8E0EA; }
            else if (d == Day.Evening) { SkyTop = 0x3B67AE; SkyMid = 0x8FA9CE; SkyLow = 0xF6D3A6; Clouds = .45; Haze = 0xEBCFAE; HazeThick = .32; SunFrom = new Vec(-.66, .60, -.46); SunLight = .96; SkyLight = .50; SunRgb = 0xFFDDA8; SkyShade = 0xC2CBEE; }
            else if (d == Day.Inside) { SunFrom = new Vec(-.10, 1, -.14); SunLight = .62; SkyLight = .74; SunRgb = 0xFFF6E4; SkyShade = 0xEDF1F6; GroundShade = 0xB2AE98; HazeThick = 0; }
            else { SkyTop = 0x3373D1; SkyMid = 0x5CA1EB; SkyLow = 0xCCE6F7; Clouds = .5; Haze = 0xCFE2EE; HazeThick = .15; }
        }
        /// <summary>For Modern: gives a picture the light of the running park.</summary>
        public static void Shine(Shot s) { ParkModel p = Now; s.SunRgb = p == null ? 0xFFF3D8 : p.SunRgb; s.SkyRgb = p == null ? 0xBFD9FF : p.SkyShade; s.GroundRgb = p == null ? 0x8FA36A : p.GroundShade; if (p != null) { s.Sun = p.SunFrom; s.SunLevel = (float)p.SunLight; s.SkyLevel = (float)p.SkyLight; } s.Clear = 0x7DB9EE; if (!Floodlit) return;
            // the floodlights: white, from high up behind home plate; the light that comes from everywhere is that of all the other towers and of the lit grass
            s.Sun = new Vec(-.30, .88, -.34); s.SunRgb = 0xF6F8FF; s.SunLevel = .84f; s.SkyRgb = 0xC4CEE6; s.SkyLevel = .40f; s.Clear = 0x080B16; }
        /// <summary>A night game under the open sky (a closed roof keeps its own light).</summary>
        public static bool Floodlit { get { return AtNight && (Now == null || Now.roofed == null); } }

        void Pack()
        {
            Put(0, Turf ? 1 : 0, Cutouts ? 1 : 0, (int)Mower, MowWide); Tint(1, GrassDark, Arc ? 1 : 0); Tint(2, GrassLight, TrackSmooth ? 1 : 0); Tint(3, Dirt0, TrackWide); Tint(4, Track, TrackSide); double l = G.LeftPole, q = G.RightPole; Vec a = World(l, G.Back(l)), b = World(q, G.Back(q)); Put(5, a.X, a.Z, b.X, b.Z);
            Tint(6, Haze, -Math.Log(1 - Math.Min(.95, Math.Max(0, HazeThick))) / 420); Tint(7, SkyTop, Clouds); Tint(8, SkyMid, roofLight); Tint(9, SkyLow, Ridges); Tint(10, FarRidge, 0); Tint(11, NearRidge, 0); for (int i = 0; i < 8; i++) if (i < spots.Count) Put(12 + i, spots[i][0], spots[i][1], spots[i][2], spots[i][3]); Tint(20, Seam < 0 ? 0 : Seam, Seam < 0 ? 0 : SeamStep);
        }
        void Put(int i, double x, double y, double z, double w) { pack[i * 4] = (float)x; pack[i * 4 + 1] = (float)y; pack[i * 4 + 2] = (float)z; pack[i * 4 + 3] = (float)w; }
        void Tint(int i, int rgb, double w) { Put(i, (rgb >> 16 & 255) / 255.0, (rgb >> 8 & 255) / 255.0, (rgb & 255) / 255.0, w); }
        static Model Dome0()
        {
            Shape g = new Shape(); g.Ink(0xFFFFFF, 96); const double R = 1100; Vec c = new Vec(0, -40, 60); for (int i = 0; i < 8; i++) for (int j = 0; j < 28; j++) { double t0 = i * Math.PI / 16, t1 = (i + 1) * Math.PI / 16, p0 = j * Math.PI / 14, p1 = (j + 1) * Math.PI / 14; g.Quad(Bow(c, R, t0, p0), Bow(c, R, t0, p1), Bow(c, R, t1, p1), Bow(c, R, t1, p0), Up); } return g.Done();
        }
        static Vec Bow(Vec c, double r, double t, double p) { return c + new Vec(Math.Cos(t) * Math.Sin(p) * r, Math.Sin(t) * r, Math.Cos(t) * Math.Cos(p) * r); }

        // ------------------------------------------------------------------ helpers for a park's own things

        /// <summary>Darker (k below 1) or lighter colour.</summary>
        protected static int Mul(int rgb, double k) { int r = (int)Math.Min(255, (rgb >> 16 & 255) * k), g = (int)Math.Min(255, (rgb >> 8 & 255) * k), b = (int)Math.Min(255, (rgb & 255) * k); return r << 16 | g << 8 | b; }
        /// <summary>A block round its middle: x, y, z are half its edges.</summary>
        protected static void Slab(Shape g, Vec c, Vec x, Vec y, Vec z)
        {
            Vec nx = x.Unit, ny = y.Unit, nz = z.Unit; g.Quad(c - x - y + z, c + x - y + z, c + x + y + z, c - x + y + z, nz); g.Quad(c - x - y - z, c + x - y - z, c + x + y - z, c - x + y - z, -nz); g.Quad(c + x - y - z, c + x - y + z, c + x + y + z, c + x + y - z, nx); g.Quad(c - x - y - z, c - x - y + z, c - x + y + z, c - x + y - z, -nx); g.Quad(c - x + y - z, c + x + y - z, c + x + y + z, c - x + y + z, ny); g.Quad(c - x - y - z, c + x - y - z, c + x - y + z, c - x - y + z, -ny);
        }
        /// <summary>A round body on its foot: from height y0 to y1, radius at both ends, closed on top.</summary>
        protected static void Drum(Shape g, Vec foot, double y0, double y1, double r0, double r1, int seg) { Vec a = new Vec(foot.X, y0, foot.Z), b = new Vec(foot.X, y1, foot.Z); g.Tube(new Vec[] { a, b }, new double[] { r0, r1 }, seg); if (r1 > .05) for (int i = 0; i < seg; i++) { double p = 2 * Math.PI * i / seg, q = 2 * Math.PI * (i + 1) / seg; g.Tri(b, b + new Vec(Math.Cos(p) * r1, 0, Math.Sin(p) * r1), b + new Vec(Math.Cos(q) * r1, 0, Math.Sin(q) * r1), Up); } }
        /// <summary>The way to home plate from a place, level: what faces the field looks that way.</summary>
        protected static Vec Home(Vec p) { return new Vec(-p.X, 0, 20 - p.Z).Unit; }
        /// <summary>To the right for somebody on the field who looks at a thing that faces the way n.</summary>
        protected static Vec RightOf(Vec n) { return new Vec(-n.Z, 0, n.X).Unit; }
        /// <summary>A plate of any outline that faces the way n: corners in feet as x0, y0, x1, y1 ... (x to the right, y up, seen from the front, round the edge without hollows).</summary>
        protected static void Plate(Shape g, Vec mid, Vec n, double thick, int rgb, int material, params double[] xy)
        {
            Vec x = RightOf(n), k = n * -thick; int m = xy.Length / 2; Vec[] p = new Vec[m]; for (int i = 0; i < m; i++) p[i] = mid + x * xy[i * 2] + Up * xy[i * 2 + 1]; g.Ink(rgb, material); for (int i = 1; i + 1 < m; i++) { g.Tri(p[0], p[i], p[i + 1], n); g.Tri(p[0] + k, p[i] + k, p[i + 1] + k, -n); } g.Ink(Mul(rgb, .85), 47); Vec c = new Vec(); foreach (Vec q in p) c = c + q * (1.0 / m); for (int i = 0; i < m; i++) { Vec a = p[i], b = p[(i + 1) % m], o = Vec.Cross(b - a, n).Unit; if (Vec.Dot(o, a - c) < 0) o = -o; g.Quad(a, b, b + k, a + k, o); }
        }
        /// <summary>Posts from the ground (height y0) up to height y1, evenly over the width of a thing that faces the way n.</summary>
        protected void Legs(Vec mid, Vec n, double wide, double y0, double y1, int count, double thick, int rgb) { Vec x = RightOf(n); Still.Ink(rgb, 47); for (int i = 0; i < count; i++) { Vec p = mid + x * (count == 1 ? 0 : wide * (i / (count - 1.0) - .5)); Slab(Still, new Vec(p.X, (y0 + y1) / 2, p.Z), x * thick, Up * ((y1 - y0) / 2), n * thick); } }

        // ------------------------------------------------------------------ painted signs

        const int AW = 2048, AH = 1024, Cell = 128, Cap = 84; static float[] glyph; readonly List<string> words = new List<string>();
        static float Wide(char c) { if (glyph == null) { float[] w = new float[96]; using (Bitmap b = new Bitmap(8, 8)) using (Graphics g = Graphics.FromImage(b)) using (Font f = ParkBoard.Face(118, true)) using (StringFormat s = new StringFormat(StringFormat.GenericTypographic)) { s.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces; for (int i = 0; i < 96; i++) w[i] = g.MeasureString(((char)(32 + i)).ToString(), f, 1000, s).Width; } glyph = w; } return glyph[Math.Max(0, Math.Min(95, c - 32))]; }
        static void Word(Graphics g, Font f, string s, float x, float y) { using (StringFormat m = new StringFormat(StringFormat.GenericTypographic)) { m.FormatFlags |= StringFormatFlags.NoClip | StringFormatFlags.NoWrap; float up = f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style); g.DrawString(s, f, Brushes.White, x, y - up, m); } }
        int PaintWords()
        {
            using (Bitmap b = new Bitmap(AW, AH, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(b)) using (Font f = ParkBoard.Face(118, true)) { g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; for (int i = 0; i < 96; i++) Word(g, f, ((char)(32 + i)).ToString(), i % 16 * Cell + 10, i / 16 * Cell + 104); for (int i = 0; i < words.Count && i < 8; i++) { float w = 0; foreach (char c in words[i]) w += Wide(c); float px = 118 * Math.Min(1, 470 / w); using (Font h = ParkBoard.Face(px, true)) Word(g, h, words[i], i % 4 * 512 + (512 - w * px / 118) / 2, 768 + i / 4 * Cell + 64 + px * .355f); } } return Gl.Texture(AW, AH, ParkBoard.Pixels(b), true, false, true); }
        }
        /// <summary>Letters and digits anywhere: middle of the line, the way they face, height of a capital in feet. Gives back the width.</summary>
        protected double Letters(Vec mid, Vec n, double high, string text, int rgb)
        {
            Vec x = RightOf(n), y = Vec.Cross(n, x).Unit; if (y.Y < 0) y = -y; double k = high / Cap, all = 0; foreach (char c in text) all += Wide(c) * k; Vec p = mid - x * (all / 2) - y * (high / 2); Glass.Ink(rgb, 72); foreach (char c in text)
            {
                int i = Math.Max(0, Math.Min(95, c - 32)); double w = Wide(c), x0 = i % 16 * Cell + 10 - 5, x1 = x0 + w + 10, y0 = i / 16 * Cell + 104 + 8, y1 = i / 16 * Cell + 104 - Cap - 8; Vec a = p - x * (5 * k) - y * (8 * k), b = a + x * ((w + 10) * k), t = y * ((Cap + 16) * k); if (c != ' ') { Glass.Vertex(a, n, x0 / AW, y0 / AH); Glass.Vertex(b, n, x1 / AW, y0 / AH); Glass.Vertex(b + t, n, x1 / AW, y1 / AH); Glass.Vertex(a, n, x0 / AW, y0 / AH); Glass.Vertex(b + t, n, x1 / AW, y1 / AH); Glass.Vertex(a + t, n, x0 / AW, y1 / AH); } p = p + x * (w * k);
            }
            return all;
        }
        /// <summary>Numbers or words on the outfield wall: direction, height of their lower edge, height of a letter, colour; plate: a board behind them in this colour (less than 0: painted on the wall itself).</summary>
        protected void Sign(double angle, double up, double high, string text, int rgb, int plate)
        {
            double w = 0, at = 0; foreach (char c in text) w += Wide(c) * high / Cap; angle = OffCorner(angle, w / 2 + high * .35, text); Vec p, n; if (plate >= 0) { const int N = 8; double half = w / 2 + high * .22; Still.Ink(plate, 47); Vec a, b; Along(angle, -half, out a, out n); for (int i = 1; i <= N; i++) { Along(angle, -half + 2 * half * i / N, out b, out n); Vec q = Norm(a, b) * .32 + Up * (up - high * .16), t = Up * (high * 1.32); Still.Quad(a + q, b + q, b + q + t, a + q + t, Norm(a, b)); a = b; } }
            foreach (char c in text) { double k = Wide(c) * high / Cap; Vec a, b; Along(angle, at + k / 2 - w / 2, out p, out n); Along(angle, at - w / 2, out a, out n); Along(angle, at + k - w / 2, out b, out n); n = Norm(a, b); Vec m = (a + b) * .5; Letters(m + n * (.45 + Math.Max(0, Vec.Dot(p - m, n))) + Up * (up + high / 2), n, high, c.ToString(), rgb); at += k; }
        }
        /// <summary>A word that would lie over a corner or a step of the wall moves to the longer way round it, as far as it must: numbers stand on a plain piece of wall.</summary>
        double OffCorner(double angle, double half, string text)
        {
            Vec[] w = Corners(); Vec d, p = Foot(angle, out d); int i = 0; while (i < w.Length - 2 && w[i + 1].X <= p.X + 1e-4) i++; double l = (w[i + 1] - w[i]).Length, at = (p - w[i]).Length, best = 1e9; Vec to = p; if (Math.Abs(angle) < .8) for (int k = Math.Max(1, i - 1); k <= Math.Min(w.Length - 2, i + 1); k++) if (Math.Abs(w[k].X) < 6) { if (Vec.Dot((w[k] - w[k - 1]).Unit, (w[k + 1] - w[k]).Unit) > .5 && Math.Abs(HighAt(w[k].X - .5) - HighAt(w[k].X + .5)) < .05 && (w[k] - w[k - 1]).Length > half && (w[k + 1] - w[k]).Length > half) return Angle(w[k]); }       // dead centre: the number goes round the bend there, every figure for itself
            for (int k = Math.Max(0, i - 1); k <= Math.Min(w.Length - 2, i + 1); k++)
            {   // the neighbours of the piece on which it stands; pieces that go straight on count as one
                int a = k, b = k + 1; while (a > 0 && Even(w, a)) a--; while (b < w.Length - 1 && Even(w, b)) b++; Vec u = (w[b] - w[a]).Unit; double all = (w[b] - w[a]).Length; if (all < 2 * half) continue; double x = Vec.Dot(p - w[a], u), y = Math.Max(half, Math.Min(all - half, x)); Vec q = w[a] + u * y; double far = (q - p).Length + (HighAt((w[k].X + w[k + 1].X) / 2) > HighAt(p.X) ? -.01 : 0); if (far < best) { best = far; to = q; }
            }
            if (best > 1e8) { Note("the wall has no straight piece for the sign " + text + " near direction " + angle.ToString("0.0", CultureInfo.InvariantCulture)); return angle; } return best < .05 ? angle : Angle(to);
        }
        bool Even(Vec[] w, int i) { return Vec.Dot((w[i] - w[i - 1]).Unit, (w[i + 1] - w[i]).Unit) > .9997 && Math.Abs(HighAt((w[i - 1].X + w[i].X) / 2) - HighAt((w[i].X + w[i + 1].X) / 2)) < .05; }
        /// <summary>The place on the foot of the wall so many feet to the right of a direction.</summary>
        void Along(double angle, double feet, out Vec p, out Vec n)
        {
            Vec d; p = Foot(angle, out d); Vec[] w = Corners(); int i = 0; while (i < w.Length - 2 && w[i + 1].X <= p.X + 1e-4) i++; if (feet < 0) { while (true) { double l = (p - w[i]).Length; if (l >= -feet || i == 0) break; feet += l; p = w[i--]; } } else while (true) { double l = (w[i + 1] - p).Length; if (l >= feet || i == w.Length - 2) break; feet -= l; p = w[++i]; }
            d = (w[i + 1] - w[i]).Unit; p = p + d * feet; n = Norm(w[i], w[i + 1]);
        }
        protected void Sign(double angle, double up, double high, string text, int rgb) { Sign(angle, up, high, text, rgb, -1); }

        // ------------------------------------------------------------------ boards

        /// <summary>The electronic board with the running game: middle, width of its picture, the way it looks.</summary>
        protected Vec BoardMid = new Vec(0, 42, 380), BoardFace = new Vec(0, 0, -1); protected double BoardWide = 80; bool boarded; const double Shape0 = 731.0 / 1536;
        /// <summary>
        /// The live scoreboard (a picture 2.1 times as wide as high). mid: its middle; frame: colour of the frame, rim: its width; posts: how many posts (0 none) down to height foot. tint: the whole board in lamps of one colour, less than 0: in colours. It looks at home plate, or the way n0 (Facing: along the stand on which it hangs).
        /// More live boards may be put up; the first one is shown between the innings.
        /// </summary>
        protected void Board(Vec mid, double wide, int frame, int posts, double rim = 2, int tint = -1, double foot = 0, int postRgb = Steel, Vec? n0 = null)
        {
            Vec n = n0.HasValue ? n0.Value.Unit : Home(mid), x = RightOf(n); double w = wide / 2, h = w * Shape0; Room(mid, n, w + rim, h + rim); if (!boarded) { boarded = true; BoardMid = mid; BoardFace = n; BoardWide = wide; } Still.Ink(frame, 55); Slab(Still, mid - n * 2.4, x * (w + rim), Up * (h + rim), n * 2.2); if (posts > 0) Legs(mid - n * 2.4, n, wide * .72, foot, mid.Y - h, posts, .9, postRgb); Live(mid, n, wide, tint);
        }
        /// <summary>The way a line faces the field in a direction: n0 of a board or n of a lamp board that hangs flat along a stand instead of looking at home plate.</summary>
        protected static Vec Facing(Line line, double angle) { Line l = line.Part(angle, angle + .05); return l.Out.Count == 0 ? -At(angle, 1, 0) : -l.Out[0].Unit; }
        /// <summary>Takes note of the place of a board: LampRow leaves it out, and under a roof it must fit.</summary>
        void Room(Vec mid, Vec n, double w, double h) { boards.Add(new Vec[] { mid, n, new Vec(w, h, 0) }); foreach (int s in new int[] { -1, 1 }) { Vec p = mid + RightOf(n) * (s * w) + Up * h; if (p.Y > RoofAt(p) - .5) { Note("a board goes through the roof at height " + p.Y.ToString("0", CultureInfo.InvariantCulture) + ", the roof is at " + RoofAt(p).ToString("0", CultureInfo.InvariantCulture) + " there: hang it lower or nearer to the field"); return; } } }
        readonly List<Vec[]> boards = new List<Vec[]>();
        /// <summary>Only the picture of the live board, for a frame of the park's own (see Plate).</summary>
        protected void Live(Vec mid, Vec n, double wide, int tint) { if (!boarded) { boarded = true; BoardMid = mid; BoardFace = n; BoardWide = wide; } double w = wide / 2, h = w * Shape0; if (tint >= 0) { LampBoard(mid, wide, wide * Shape0, Lines, tint, 0, 0, -1, 0, 0, n); return; } screen.Ink(0xFFFFFF, 54); Pane(screen, mid, n, w, h, 0, 0, 1, 1); }
        /// <summary>The whole game in lamps of one colour: what a live board with a tint says.</summary>
        protected const string Lines = "~|{innings}|R|H|E\n~{away}|{awayline}|{awayruns}|{awayhits}|{awayerrors}\n~{home}|{homeline}|{homeruns}|{homehits}|{homeerrors}\n<AT BAT  {batter}|{avg}\n<PITCHER  {pitcher}|{era}\nBALL {balls}   STRIKE {strikes}   OUT {outs}";
        static void Pane(Shape g, Vec mid, Vec n, double w, double h, double u0, double v0, double u1, double v1) { Vec x = RightOf(n), a = mid - x * w - Up * h, b = mid + x * w - Up * h, t = Up * (2 * h); g.Vertex(a, n, u0, v1); g.Vertex(b, n, u1, v1); g.Vertex(b + t, n, u1, v0); g.Vertex(a, n, u0, v1); g.Vertex(b + t, n, u1, v0); g.Vertex(a + t, n, u0, v0); }

        readonly LampText lamps = new LampText();
        /// <summary>
        /// A dark board with lamps that says something. text: lines divided by \n, cells of a line by | (a cell that begins with ~ is twice as wide, one with < three times and written from the left); words in braces are filled in by the running game:
        /// {away} {home} {awayruns} {homeruns} {awayhits} {homehits} {awayerrors} {homeerrors} {inning} {innings} {awayline} {homeline} (ten cells each) {balls} {strikes} {outs} {batter} {avg} {hr} {pitcher} {era} {time}. At a home run boards of three lines or more say so.
        /// lamp: colour of the lamps; frame, rim, posts, foot as in Board. All lamp boards of a park have room for sixteen lines together (narrow ones share a line). n: the way it looks (null: at home plate).
        /// </summary>
        protected void LampBoard(Vec mid, double wide, double high, string text, int lamp, int frame, int posts, double rim = 1.2, double foot = 0, int postRgb = Steel, Vec? n = null)
        {
            Vec m = n.HasValue ? n.Value : Home(mid), x = RightOf(m); if (rim >= 0) { Room(mid, m, wide / 2 + rim, high / 2 + rim); Still.Ink(frame, 55); Slab(Still, mid - m * 1.6, x * (wide / 2 + rim), Up * (high / 2 + rim), m * 1.5); } if (posts > 0) Legs(mid - m * 1.6, m, wide * .72, foot, mid.Y - high / 2, posts, .7, postRgb); RectangleF q = lamps.Place(text, wide / high); if (q.Width <= 0) { Note("no more room for the lamp board that says " + text.Replace('\n', '/')); return; } screen.Ink(lamp, 89); Pane(screen, mid, m, wide / 2, high / 2, q.Left, q.Top, q.Right, q.Bottom);
        }
        /// <summary>A clock with hands: colour of its face and of its rim.</summary>
        protected void Clock(Vec mid, double radius, int face, int rim) { Vec n = Home(mid), x = RightOf(n); double[] o = new double[64]; for (int i = 0; i < 32; i++) { o[i * 2] = Math.Cos(i * Math.PI / 16) * radius * 1.13; o[i * 2 + 1] = Math.Sin(i * Math.PI / 16) * radius * 1.13; } Plate(Still, mid - n * .25, n, 1.6, rim, 47, o); Still.Ink(face, 98); Vec p = mid, u = Up; Vec[] c = { p - x * radius - u * radius, p + x * radius - u * radius, p + x * radius + u * radius, p - x * radius + u * radius }; double[] a = { -1, 1, 1, -1 }, b = { -1, -1, 1, 1 }; foreach (int i in new int[] { 0, 1, 2, 0, 2, 3 }) Still.Vertex(c[i], n, a[i], b[i]); }
        /// <summary>A round board, or one with so many corners (6: standing on a side), without writing; put Letters or a LampBoard with rim -1 on it.</summary>
        protected void Round(Vec mid, double radius, int corners, int face, int rim) { Vec n = Home(mid); double[] a = new double[corners * 2], b = new double[corners * 2]; for (int i = 0; i < corners; i++) { double w = 2 * Math.PI * i / corners + (corners % 2 == 0 && corners < 9 ? 0 : Math.PI / 2); a[i * 2] = Math.Cos(w) * radius * 1.07; a[i * 2 + 1] = Math.Sin(w) * radius * 1.07; b[i * 2] = Math.Cos(w) * radius; b[i * 2 + 1] = Math.Sin(w) * radius; } Plate(Still, mid - n * .2, n, 2, rim, 47, a); Plate(Still, mid, n, .1, face, 55, b); }

        /// <summary>Where the camera stands between the innings: so many times the board's width in front of it, feet to the right, height.</summary>
        protected double LensBack = 2.2, LensRight = 10, LensHigh = 25;
        /// <summary>How many feet to the right of the board's middle the camera looks (less than 0: to the left), so that something beside the board comes into the picture.</summary>
        protected double LensAim;
        /// <summary>The camera between the innings (never nearer than 45 feet to the wall in front of the board); e runs from 0 to 1. The board stands in the upper part of the picture, because the lower part belongs to the table of the innings.</summary>
        public virtual Lens BoardLens(double e, double aspect)
        {
            const double tan = .30; double d = Math.Max(Math.Max(BoardWide * LensBack * 1.78 / Math.Min(1.78, aspect), BoardWide * 1.15), (BoardMid.Y - LensHigh) / .42) * (1.06 - .12 * e); { Vec w; double a = Angle(BoardMid); if (a > Turn0 && a < Turn1) d = Math.Max(d, new Vec(BoardMid.X, 0, BoardMid.Z).Length - Foot(a, out w).Length + 48 - 3 * e); } Vec eye = new Vec(BoardMid.X, 0, BoardMid.Z) + BoardFace * d + RightOf(BoardFace) * (LensRight * (1.5 - e)); eye.Y = (float)LensHigh; double up = Math.Atan2(BoardMid.Y - LensHigh, d) - tan * BoardUp(d, tan); Vec to = eye + ((new Vec(BoardMid.X, 0, BoardMid.Z) + RightOf(BoardFace) * LensAim - new Vec(eye.X, 0, eye.Z)).Unit + Up * Math.Tan(up)) * 100; return Sight.From(eye, to, tan, aspect, new Vec((eye.X + BoardMid.X) / 2, 0, (eye.Z + BoardMid.Z) / 2), 150);
        }

        // ------------------------------------------------------------------ lights and flags

        /// <summary>Lattice: a steel mast of four legs; Single: one round post; Twin: two; None: only the bank of lamps itself; what holds it is up to the park.</summary>
        protected enum Mast { Lattice, Single, Twin, None }
        /// <summary>A light tower: its foot (on a roof: with the height of the roof), height of its upper edge, lamps side by side and above each other. Lamps look at the infield.</summary>
        protected void Tower(Vec foot, double top, int cols, int rows, Mast kind, int rgb = 0xA9B4B2, double wide = 7)
        {
            Vec n = new Vec(-foot.X, 0, 90 - foot.Z).Unit; Lap roof = LapAt(foot); if (roof != null) { OnLap(roof, foot, g => TowerIn(g, foot, n, top, cols, rows, kind, rgb, wide)); return; }       // on a roof that the field camera leaves out
            TowerIn(Away(n) || Hides(new Vec(foot.X, top - 6, foot.Z)) ? rear : Still, foot, n, top, cols, rows, kind, rgb, wide);
        }
        static void TowerIn(Shape g, Vec foot, Vec n, double top, int cols, int rows, Mast kind, int rgb, double wide)
        {
            Vec x = RightOf(n); double w = wide / 2, y0 = foot.Y, s = 3.7; g.Ink(rgb, 47); if (kind == Mast.Lattice)
            {
                Vec[] leg = { foot - x * w - n * w, foot + x * w - n * w, foot + x * w + n * w, foot - x * w + n * w }; foreach (Vec q in leg) Beam(g, q, new Vec(q.X, top, q.Z), .36, 5); int steps = Math.Max(1, (int)Math.Round((top - y0) / (wide * 1.25))); for (int k = 0; k < steps; k++) for (int j = 0; j < 4; j++) { Vec a = leg[j], b = leg[(j + 1) % 4]; double u = y0 + (top - y0) * k / steps, v = y0 + (top - y0) * (k + 1) / steps; Beam(g, new Vec(a.X, u, a.Z), new Vec(b.X, v, b.Z), .18, 4); Beam(g, new Vec(b.X, u, b.Z), new Vec(a.X, v, a.Z), .18, 4); Beam(g, new Vec(a.X, v, a.Z), new Vec(b.X, v, b.Z), .18, 4); }
            }
            else if (kind == Mast.None) w = .4;
            else { double m = kind == Mast.Single ? 0 : cols * s * .3, t = top > 60 ? 1.25 : .7; foreach (int k in m == 0 ? new int[] { 0 } : new int[] { -1, 1 }) g.Tube(new Vec[] { foot + x * (k * m), new Vec(foot.X, top, foot.Z) + x * (k * m) }, new double[] { t, t * .62 }, 8); w = .4; }
            Vec c = new Vec(foot.X, top - rows * s / 2 + 1.5, foot.Z) + n * (w + .8), tilt = (Up + n * .22).Unit, face = Vec.Cross(tilt, x).Unit; if (Vec.Dot(face, n) < 0) face = -face; g.Ink(0x3A4349, 55); Slab(g, c, x * (cols * s / 2 + .4), tilt * (rows * s / 2 + .4), face * .5); for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++) Lamp(g, c + x * ((i - (cols - 1) / 2.0) * s) + tilt * ((j - (rows - 1) / 2.0) * s) + face * .5, face, 1.35);
        }
        /// <summary>Lamps that turn their backs to the field camera (beside the lines and behind home) are left out of its picture.</summary>
        static bool Away(Vec n) { return n.Z > -.2; }
        static void Lamp(Shape g, Vec p, Vec n, double r)
        {
            g.Ink(0x2A2F33, 55); g.Tube(new Vec[] { p, p + n * (r * .7) }, new double[] { r, r * 1.3 }, 8); g.Ink(0xFFF8E2, 52); Vec x = Math.Abs(n.Y) > .9 ? new Vec(1, 0, 0) : RightOf(n), y = Vec.Cross(n, x).Unit, m = p + n * (r * 1.25), q = p + n * (r * .55); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4, b = a + Math.PI / 4; Vec d = x * Math.Cos(a) + y * Math.Sin(a), e = x * Math.Cos(b) + y * Math.Sin(b); Vec d1 = d * (r * .75) + p + n * (r * 1.05), e1 = e * (r * .75) + p + n * (r * 1.05); g.Tri(m, d1, e1, n); g.Quad(d1, e1, q + e * (r * 1.15), q + d * (r * 1.15), (d + e + n).Unit); }
        }
        /// <summary>Lamps in rows along a roof edge or rim: every step feet a group of cols by rows, on short posts of height up. They look at the field. Boards that were put up before keep their place free of lamps.</summary>
        protected void LampRow(Line line, double from, double to, double d, double y, double step, int cols, int rows, double up = 3) { Line l = line.Part(from, to).Even(d, step); for (int i = 0; i + 1 < l.P.Count; i++) { Vec p = (l.At(i, d) + l.At(i + 1, d)) * .5; p.Y = (float)y; Vec q = p + Up * (up + rows * 3.7); bool taken = false; foreach (Vec[] b in boards) { Vec e = p - b[0]; if (Math.Abs(Vec.Dot(e, RightOf(b[1]))) < b[2].X + cols * 1.85 + 2 && Math.Abs(Vec.Dot(e, b[1])) < 26) taken = true; } if (taken) continue; if (q.Y > RoofAt(p) - .3) Note("lamps go through the roof near direction " + Angle(p).ToString("0", CultureInfo.InvariantCulture) + ": the roof is at " + RoofAt(p).ToString("0", CultureInfo.InvariantCulture) + " there, their upper edge at " + q.Y.ToString("0", CultureInfo.InvariantCulture)); Tower2(p, q.Y, cols, rows); } }
        void Tower2(Vec p, double top, int cols, int rows) { Vec n = new Vec(-p.X, 0, 90 - p.Z).Unit, x = RightOf(n); double s = 3.7; Vec c = new Vec(p.X, top - rows * s / 2, p.Z), tilt = (Up + n * .2).Unit, face = (n - Up * .2).Unit; Lap roof = LapAt(p); Action<Shape> draw = g => { g.Ink(0x3A4349, 55); foreach (int k in new int[] { -1, 1 }) Slab(g, new Vec(p.X, (p.Y + top) / 2, p.Z) + x * (k * cols * s * .3), x * .22, Up * ((top - p.Y) / 2), n * .22); Slab(g, c, x * (cols * s / 2 + .2), tilt * (rows * s / 2), face * .3); for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++) Lamp(g, c + x * ((i - (cols - 1) / 2.0) * s) + tilt * ((j - (rows - 1) / 2.0) * s) + face * .3, face, 1.35); }; if (roof != null) OnLap(roof, p, draw); else draw(Away(n) || Hides(c) ? rear : Still); }

        /// <summary>What a flag shows. Stars: the flag of the United States; Leaf: Canada; Cross: white cross on the first colour; Plain: first colour, band in the second; Home, Away: the clubs' colours of the running game; Word: letters on the first colour, turned so that they can be read from the infield (the others blow to the right).</summary>
        protected enum Flag { Stars, Leaf, Cross, Plain, Home, Away, Word }
        sealed class Banner { public Vec At, Way; public double W, H, Phase; public Flag Kind; public int A, B, Word; public bool Tip; } readonly List<Banner> banners = new List<Banner>();
        /// <summary>A flag on its pole: foot of the pole, height of the pole, width of the cloth.</summary>
        protected void Fly(Vec foot, double high, double wide, Flag kind, int rgb = White, int rgb2 = 0xC8433B, string word = null)
        {
            Thin.Ink(0xF1F1EA, 47); Beam(Thin, foot, foot + Up * high, high > 45 ? .4 : .22, 7); Thin.Ink(0xE3B93A, 47); Thin.Ball(foot + Up * (high + .3), high > 45 ? .8 : .45, high > 45 ? .8 : .45, high > 45 ? .8 : .45, 4); Banner b = new Banner(); b.Way = kind == Flag.Word ? RightOf(Home(foot)) : new Vec(1, 0, 0); b.At = foot + b.Way * .3 + Up * (high - .8); b.W = wide; b.H = wide * (kind == Flag.Word ? .5 : .56); b.Kind = kind; b.A = rgb; b.B = rgb2; b.Phase = banners.Count * 1.7; if (kind == Flag.Word) { b.Word = words.IndexOf(word); if (b.Word < 0) { b.Word = words.Count; words.Add(word); } } banners.Add(b);
        }
        /// <summary>Pennants on small poles along a line, every step feet, in these colours in turn (none given: the two clubs' colours).</summary>
        protected void Pennants(Line line, double from, double to, double d, double y, double step, double high, double wide, params int[] rgb) { Line l = line.Part(from, to).Even(d, step); for (int i = 0; i < l.P.Count; i++) { Vec p = l.At(i, d, y); if (l.Closed && i == l.P.Count - 1 || Hides(p + Up * high)) continue; Fly(p, high, wide, rgb.Length == 0 ? i % 2 == 0 ? Flag.Home : Flag.Away : Flag.Plain, rgb.Length == 0 ? 0 : rgb[i % rgb.Length], rgb.Length == 0 ? 0 : rgb[i % rgb.Length]); banners[banners.Count - 1].Tip = true; banners[banners.Count - 1].H = wide * .42; } }

        double waved = -1;
        void Wave(GameState g)
        {
            if (waved == r.Time) return; waved = r.Time; cloth.N = 0; foreach (Banner b in banners)
            {
                if (b.Kind == Flag.Home || b.Kind == Flag.Away) { Emblems.Fly(cloth, g, b.Kind == Flag.Home ? 1 : 0, b.At, b.Way, b.W, b.H, r.Time, b.Phase, b.Tip); continue; }
                int c0 = b.A, c1 = b.B, n = b.Tip || b.W < 7 ? 6 : 12, m = b.Tip ? 2 : 3, mat = b.Kind == Flag.Stars ? 78 : b.Kind == Flag.Leaf ? 100 : b.Kind == Flag.Word ? 101 : 53; if (b.Kind == Flag.Stars || b.Kind == Flag.Leaf) m = 5; if (b.Kind == Flag.Cross) { n = 10; m = 5; } if (b.Kind == Flag.Home || b.Kind == Flag.Away) { int k = b.Kind == Flag.Home ? 1 : 0; c0 = g.Rgb1[k]; c1 = g.Rgb2[k]; if ((c0 | c1) == 0) { c0 = k == 1 ? 0x26477F : 0xC8433B; c1 = 0xF4F2EC; } }
                for (int i = 0; i < n; i++) for (int j = 0; j < m; j++)
                    {
                        int c = b.Kind == Flag.Cross ? i == 4 || i == 5 || j == 2 ? White : c0 : b.Tip ? j == 0 ? c0 : c1 : j == 1 && mat == 53 ? c1 : c0; cloth.Ink(mat == 78 || mat == 100 ? 0xFFFFFF : c, mat); Vec p = Wind(b, i, j, n, m), q = Wind(b, i + 1, j, n, m), s = Wind(b, i + 1, j + 1, n, m), t = Wind(b, i, j + 1, n, m), o = Vec.Cross(q - p, t - p).Unit; if (o.Z > 0 && b.Way.X > .5 || b.Way.X <= .5 && Vec.Dot(o, b.At) > 0) o = -o; double u0 = i / (double)n, u1 = (i + 1) / (double)n, v0 = j / (double)m, v1 = (j + 1) / (double)m; if (mat == 101) { double x = (b.Word % 4) / 4.0, y = .75 + b.Word / 4 * .125; u0 = x + u0 / 4; u1 = x + u1 / 4; v0 = y + v0 * .125; v1 = y + v1 * .125; }
                        cloth.Vertex(p, o, u0, v0); cloth.Vertex(q, o, u1, v0); cloth.Vertex(s, o, u1, v1); cloth.Vertex(p, o, u0, v0); cloth.Vertex(s, o, u1, v1); cloth.Vertex(t, o, u0, v1);
                    }
            }
            flags.Mesh.Upload(cloth.V, cloth.N, true);
        }
        Vec Wind(Banner b, int i, int j, int n, int m) { double u = i / (double)n, v = j / (double)m, t = r.Time * 5 + b.Phase; if (b.Tip) v = .5 + (v - .5) * (1 - .92 * u); Vec w = b.Way; return b.At + w * (u * b.W * .96) + Up * (-v * b.H - u * u * b.H * .16 + Math.Sin(t - u * 7) * b.H * .045 * u) + new Vec(-w.Z, 0, w.X) * (Math.Sin(t - u * 8 + v * .5) * b.W * .085 * u); }

        // ------------------------------------------------------------------ closed roofs

        /// <summary>Ribs: a smooth shell with ribs and rings; Skylights: girders with panes of glass between them; Cloth: white panels held up by the air.</summary>
        protected enum Shell { Ribs, Skylights, Cloth } double roofLight = .5;
        /// <summary>A closed roof over the whole park: it begins on a closed line at depth d and height y and rises to height top over the middle. ribs: how many round the ring; light: how bright it shines by itself (0..1). Sets the light of Day.Inside; there is no sky then.</summary>
        protected void Dome(Line ring, double d, double y, double top, Shell kind, int rgb, int ribs, double light)
        {
            Weather(Day.Inside); if (Land == Lawn) Land = 0x85888B; roofLight = light; ceilingLow = y; const int N = 9; int n = ring.P.Count; Vec mid = new Vec(); for (int i = 0; i + 1 < n; i++) mid = mid + ring.At(i, d) * (1.0 / (n - 1)); mid.Y = 0; double[] run = new double[n]; for (int i = 1; i < n; i++) run[i] = run[i - 1] + (ring.At(i, d) - ring.At(i - 1, d)).Length; over.Ink(rgb, kind == Shell.Ribs ? 91 : kind == Shell.Skylights ? 92 : 93);
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k < N; k++) { double t0 = k / (double)N, t1 = (k + 1) / (double)N; Vec a = Vault(ring.At(i, d), mid, y, top, t0), b = Vault(ring.At(i + 1, d), mid, y, top, t0), c = Vault(ring.At(i + 1, d), mid, y, top, t1), e = Vault(ring.At(i, d), mid, y, top, t1), o = Vec.Cross(b - a, e - a).Unit; if (o.Y > 0) o = -o; double u0 = run[i] / run[n - 1] * ribs, u1 = run[i + 1] / run[n - 1] * ribs; over.Vertex(a, o, u0, t0); over.Vertex(b, o, u1, t0); over.Vertex(c, o, u1, t1); over.Vertex(a, o, u0, t0); over.Vertex(c, o, u1, t1); over.Vertex(e, o, u0, t1); }
            // for the field camera, which looks in from above, the cloth is folded outwards: no empty land shows beyond the last row
            // Behind home it begins only behind the last row that can be seen from there, so that it does not lie over the plate and over pop flies.
            double[] from = new double[n]; for (int i = 0; i < n; i++) { from[i] = d; while (from[i] < d + 200 && Veils(ring.At(i, from[i], y))) from[i] += 3; }
            skirt.Ink(Mul(rgb, .96), kind == Shell.Ribs ? 91 : kind == Shell.Skylights ? 92 : 93); for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 4; k++) { double f0 = y - k * k * 1.6, f1 = y - (k + 1) * (k + 1) * 1.6; Vec a = ring.At(i, from[i] + k * 32, f0), b = ring.At(i + 1, from[i + 1] + k * 32, f0), c = ring.At(i + 1, from[i + 1] + k * 32 + 32, f1), e = ring.At(i, from[i] + k * 32 + 32, f1), o = (Up * 3 + ring.Out[i]).Unit; double u0 = run[i] / run[n - 1] * ribs, u1 = run[i + 1] / run[n - 1] * ribs, t0 = k / 6.0, t1 = (k + 1) / 6.0; skirt.Vertex(a, o, u0, t0); skirt.Vertex(b, o, u1, t0); skirt.Vertex(c, o, u1, t1); skirt.Vertex(a, o, u0, t0); skirt.Vertex(c, o, u1, t1); skirt.Vertex(e, o, u0, t1); }
            roofed = new Rim { On = ring, D = d, Y0 = y, Y = top }; roofMid = mid;
        }
        Rim roofed; Vec roofMid;
        /// <summary>Does this place, seen by the field camera, lie before the field or before the low rows beside and behind home?</summary>
        bool Veils(Vec p) { Vec[] w = Corners(); if (p.X < w[0].X || p.X > w[w.Length - 1].X) return false; double edge = Edge0(p.X); return p.Z < edge && p.Z + p.Y * Sight.Cos / Sight.Sin > edge - 17; }
        /// <summary>Under a Dome: height of the roof over a place (very high when there is none). Boards and lamps must stay a foot or more below it.</summary>
        protected double RoofAt(Vec p)
        {
            if (roofed == null) return 1e9; Vec q = new Vec(p.X, 0, p.Z) - roofMid; double r = q.Length, edge = 1; if (r < .1) return roofed.Y; Vec w = q.Unit; Line l = roofed.On; for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, roofed.D) - roofMid, b = l.At(i + 1, roofed.D) - roofMid; double c0 = a.X * w.Z - a.Z * w.X, c1 = b.X * w.Z - b.Z * w.X; if (c0 > 0 != c1 > 0 && Vec.Dot(a + b, w) > 0) edge = Vec.Dot(Vec.Mix(a, b, c0 / (c0 - c1)), w); }
            double k = r / edge; if (k >= 1) return roofed.Y0; double t = Math.Acos(Math.Pow(k, 1.25)); return roofed.Y0 + (roofed.Y - roofed.Y0) * Math.Pow(Math.Sin(t), .9);
        }
        static Vec Vault(Vec p, Vec mid, double y, double top, double t) { double a = t * Math.PI / 2, k = Math.Pow(Math.Cos(a), .8); Vec q = mid + (new Vec(p.X, 0, p.Z) - mid) * (t >= 1 ? 0 : k); q.Y = (float)(y + (top - y) * Math.Pow(Math.Sin(a), .9)); return q; }

        // ------------------------------------------------------------------ beyond the park

        /// <summary>Colour of the land round the park.</summary>
        protected int Land = Lawn;
        /// <summary>Round and conifer trees, palms, poplars, low bushes; Car: a parked car (used by CarPark and Road).</summary>
        protected enum Leaf { Round, Conifer, Palm, Poplar, Bush, Car } readonly Shape[] leaves = new Shape[6];
        static readonly int[] Greens = { 0x3F8A3A, 0x4C9A3F, 0x357A38, 0x5BA648, 0x2F6E37 }, Darks = { 0x24593A, 0x2B6640, 0x1F4F35, 0x33704A }, Paints = { 0xB63A32, 0x2F5E9E, 0xE8E4D6, 0x7A8B8F, 0x3E7D5C, 0xD3A23A, 0x5A3B32, 0xC9CDD0, 0x274060, 0x9C6B45, 0xF1EDE2, 0x8C2F36 };
        Shape Plant(Leaf k)
        {
            Shape g = leaves[(int)k]; if (g != null) return g; if (k == Leaf.Round) return leaves[0] = tree; g = leaves[(int)k] = new Shape(); g.Ink(0x6B4A30, 47); if (k == Leaf.Conifer) { g.Tube(new Vec[] { new Vec(), new Vec(0, .9, 0) }, new double[] { .22, .2 }, 5); g.Ink(0xFFFFFF, 61); double[] y = { .5, 1.6, 2.7 }, rad = { 1.35, 1.05, .72 }, h = { 2.1, 2.0, 2.0 }; for (int i = 0; i < 3; i++) g.Tube(new Vec[] { new Vec(0, y[i], 0), new Vec(0, y[i] + .12, 0), new Vec(0, y[i] + h[i], 0) }, new double[] { rad[i] * .4, rad[i], .03 }, 9); }
            else if (k == Leaf.Palm)
            {
                g.Tube(new Vec[] { new Vec(), new Vec(.10, 2.2, 0), new Vec(.05, 4.6, 0) }, new double[] { .17, .12, .11 }, 6); g.Ink(0xFFFFFF, 61); g.Ball(new Vec(.05, 4.6, 0), .28, .26, .28, 4); for (int i = 0; i < 9; i++) { double a = i * 2 * Math.PI / 9; Vec d = new Vec(Math.Cos(a), 0, Math.Sin(a)), s = new Vec(-d.Z, 0, d.X), o = new Vec(.05, 4.65, 0); Vec[] p = { o, o + d * .75 + Up * .42, o + d * 1.4 + Up * .10, o + d * 1.75 - Up * .62 }; double[] w = { .08, .30, .26, .02 }; for (int j = 0; j < 3; j++) foreach (int q in new int[] { -1, 1 }) g.Quad(p[j], p[j + 1], p[j + 1] + s * (q * w[j + 1]) - Up * (w[j + 1] * .5), p[j] + s * (q * w[j]) - Up * (w[j] * .5), (Up + s * (q * .5)).Unit); }
            }
            else if (k == Leaf.Poplar) { g.Tube(new Vec[] { new Vec(), new Vec(0, .8, 0) }, new double[] { .16, .14 }, 5); g.Ink(0xFFFFFF, 61); Egg(g, new Vec(0, 2.9, 0), .75, 2.4, .75, 7, 8, 0, Math.PI); }
            else if (k == Leaf.Bush) { g.Ink(0xFFFFFF, 61); Egg(g, new Vec(0, .4, 0), .9, .75, .9, 4, 8, 0, 2.2); Egg(g, new Vec(.8, .3, .2), .7, .6, .7, 4, 7, 0, 2.2); Egg(g, new Vec(-.7, .3, -.1), .75, .6, .7, 4, 7, 0, 2.2); }
            else { Vec x = new Vec(1, 0, 0), z = new Vec(0, 0, 1); g.Ink(0xFFFFFF, 61); Slab(g, Up * 1.9, x * 2.7, Up * .95, z * 7.2); Slab(g, Up * 4.3 - z * .8, x * 2.1, Up * .16, z * 3.1); g.Ink(0x26323A, 47); Slab(g, Up * 3.5 - z * .8, x * 2.25, Up * .72, z * 3.6); g.Ink(0x1B1D1F, 47); foreach (int i in new int[] { -1, 1 }) foreach (int j in new int[] { -1, 1 }) g.Tube(new Vec[] { new Vec(i * 2.1, 1.05, j * 4.5), new Vec(i * 2.85, 1.05, j * 4.5), new Vec(i * 2.86, 1.05, j * 4.5) }, new double[] { 1.1, 1.1, .02 }, 7); }
            return g;
        }
        /// <summary>One tree, bush or car: place, size (Round: 6 is a tree 26 feet high; cars: 1), the way it stands in degrees.</summary>
        protected void Put(Leaf kind, Vec p, double size, int rgb, double turn) { if (kind != Leaf.Car && Hides(p + Up * (size * 3))) return; Plant(kind); int id = 500000 + (int)kind * 4000 + (int)((p.X + 1200) / 160) * 40 + (int)((p.Z + 1200) / 160); Block b; if (!crowd.TryGetValue(id, out b)) { crowd[id] = b = new Block(); b.Tree = true; b.Holders = (int)kind; } b.At.AddRange(new float[] { p.X, p.Y, p.Z, (float)size, 1, 1, 1, kind == Leaf.Car ? 4 : 5 + (float)rnd.NextDouble(), (rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, (float)turn }); Grow(b, p, (float)(kind == Leaf.Car ? 9 : size * 2.2)); Grow(b, p + Up * (kind == Leaf.Car ? 6 : size * 5.4), 1); }
        /// <summary>Trees strewn between two directions and two distances behind the wall (at the sides: behind the low foul wall). size: 5-9; colours: none given: natural greens.</summary>
        protected void Trees(double from, double to, double near, double far, int count, double size, Leaf kind, params int[] rgb)
        {
            Random q = new Random((int)(from * 7 + near * 3 + count)); if (rgb.Length == 0) rgb = kind == Leaf.Conifer ? Darks : Greens; List<Vec> done = new List<Vec>(); double gap = kind == Leaf.Bush ? size * 1.0 : kind == Leaf.Palm ? size * 1.8 : size * 1.35; for (int i = 0, bad = 0; i < count && bad < count * 6; ) { double a = from + (to - from) * q.NextDouble(), d = near + (far - near) * Math.Sqrt(q.NextDouble()); Vec p = Beyond(a, d, 0); p.Y = (float)LandAt(p); bool near0 = false; foreach (Vec o in done) if ((o - p).Length < gap) near0 = true; if (near0 || Built(p, size * .7)) { bad++; continue; } done.Add(p); i++; Put(kind, p, size * (.78 + .44 * q.NextDouble()), rgb[q.Next(rgb.Length)], q.NextDouble() * 360); }
        }
        /// <summary>Height of the land under trees and houses; a park with a hill beside it can say otherwise.</summary>
        protected virtual double LandAt(Vec p)
        {
            double best = -.4; foreach (Rim r in banks)
            {
                Line l = r.On.Part(r.From, r.To); int n = l.P.Count; for (int i = 0; i + 1 < n; i++)
                {
                    if ((l.P[i + 1] - l.P[i]).Length < .02)
                    {   // the round behind a corner
                        double far = (new Vec(p.X, 0, p.Z) - l.P[i]).Length / l.Out[i].Length; if (far >= r.D0 && far <= r.D && Within(p, new Vec[] { l.P[i], l.At(i, r.D * 1.2), l.At(i + 1, r.D * 1.2) })) best = Math.Max(best, r.Y0 + (r.Y - r.Y0) * (far - r.D0) / (r.D - r.D0)); continue;
                    }
                    Vec u = (l.P[i + 1] - l.P[i]).Unit, o = new Vec(-u.Z, 0, u.X); if (Vec.Dot(o, l.Out[i]) < 0) o = -o; double d = Vec.Dot(new Vec(p.X, 0, p.Z) - l.P[i], o) / Math.Max(.5, Vec.Dot(l.Out[i], o)); if (d < r.D0 || d > r.D) continue; Vec a = l.At(i, d), b = l.At(i + 1, d); double all = (b - a).Length, x = Vec.Dot(new Vec(p.X, 0, p.Z) - a, u), y = r.Y0 + (r.Y - r.Y0) * (d - r.D0) / (r.D - r.D0);
                    if (x < 0 && i == 0) y = -.4 + (y + .4) * (1 + x / Math.Max(.01, r.Back)); else if (x > all && i == n - 2) y = -.4 + (y + .4) * (1 - (x - all) / Math.Max(.01, r.Back)); else if (x < -.01 || x > all + .01) continue; best = Math.Max(best, y);
                }
            }
            return best;
        }
        readonly List<double[]> built = new List<double[]>(); bool Built(Vec p, double r) { foreach (double[] b in built) if (Dist(p.X, p.Z, b[0], b[1]) < b[2] + r) return true; return false; }

        /// <summary>A hedge along a line at depth d: height of its foot, height, thickness.</summary>
        protected void Hedge(Line line, double from, double to, double d, double y, double high, double deep, int rgb) { Line l = line.Part(from, to).Even(d, 9); Still.Ink(rgb, 51); for (int i = 0; i + 1 < l.P.Count; i++) { Vec a = l.At(i, d, y), b = l.At(i + 1, d, y), o = (l.Out[i] + l.Out[i + 1]).Unit, s = Up * (high * .16); double w0 = .97 + .035 * Math.Sin(i * 1.7) + .02 * Math.Sin(i * .6), w1 = .97 + .035 * Math.Sin(i * 1.7 + 1.7) + .02 * Math.Sin(i * .6 + .6); Vec h0 = Up * (high * w0), h1 = Up * (high * w1), k0 = l.Out[i].Unit * deep, k1 = l.Out[i + 1].Unit * deep, t0 = k0 * .16, t1 = k1 * .16; Still.Quad(a, b, b + h1 - s, a + h0 - s, -o); Still.Quad(a + h0 - s, b + h1 - s, b + h1 + t1, a + h0 + t0, (Up - o).Unit); Still.Quad(a + h0 + t0, b + h1 + t1, b + h1 + k1, a + h0 + k0, Up); Still.Quad(b + k1, a + k0, a + k0 + h0, b + k1 + h1, o); if (i == 0 || i == l.P.Count - 2) { Vec p = i == 0 ? a : b, k = i == 0 ? k0 : k1, h = i == 0 ? h0 : h1; Still.Quad(p, p + k, p + k + h, p + h, (a - b).Unit * (i == 0 ? 1 : -1)); } } }

        /// <summary>Fronts: Brick with windows, Office: a grid of windows in the wall's colour (a bluish colour: glass), Plain, Cast concrete, Wood. Tops: Flat, Gable with the ridge along the front, Side: the gable looks at us, Saw: roof of a factory hall.</summary>
        protected enum Front { Brick, Office, Plain, Cast, Wood } protected enum Top { Flat, Gable, Side, Saw }
        /// <summary>A house: middle of its foot, width, depth, height of its walls; it faces home plate, turned by so many degrees.</summary>
        protected void House(Vec foot, double wide, double deep, double high, Front front, int rgb, Top top = Top.Flat, int roof = 0x6A6E70, double turn = 0)
        {
            Shape g = Far; double w0 = turn * Math.PI / 180; Vec m = Home(foot), n = new Vec(m.X * Math.Cos(w0) - m.Z * Math.Sin(w0), 0, m.X * Math.Sin(w0) + m.Z * Math.Cos(w0)), x = RightOf(n), f = new Vec(foot.X, 0, foot.Z) + n * (deep / 2), a = f - x * (wide / 2), b = f + x * (wide / 2), k = n * -deep; double y = foot.Y - .6, t = foot.Y + high; built.Add(new double[] { foot.X, foot.Z, Math.Max(wide, deep) * .6 }); Lot(foot, (wide + deep) * .5 + 6, Far.N); int mat = front == Front.Brick ? 107 : front == Front.Office ? 77 : front == Front.Cast ? 103 : front == Front.Wood ? 106 : 47;
            g.Ink(rgb, mat); double u = Math.Floor(Math.Abs(foot.X) * 1.7) % 7; if (mat == 107) { Bays(g, a, b, y, foot.Y, t, n); Bays(g, b, b + k, y, foot.Y, t, x); Bays(g, a + k, a, y, foot.Y, t, -x); Bays(g, b + k, a + k, y, foot.Y, t, -n); } else { Fence(g, a, b, y, t, t, n, u); Fence(g, b, b + k, y, t, t, x, u); Fence(g, a + k, a, y, t, t, -x, u); Fence(g, b + k, a + k, y, t, t, -n, u); } Vec h = Up * t, p = a + h, q = b + h, r1 = b + k + h, s = a + k + h;
            if (top == Top.Flat) { if (front == Front.Brick) { g.Ink(0xD8CFBC, 47); Slab(g, f + Up * (t - .6) + n * .3, x * (wide / 2 + .3), Up * .6, n * .5); } g.Ink(roof, 75); g.Quad(p - Up * .1, q - Up * .1, r1 - Up * .1, s - Up * .1, Up); if (front == Front.Office && high > 40) { g.Ink(Mul(rgb, .7), 47); Slab(g, new Vec(foot.X, t + 3, foot.Z), x * (wide * .25), Up * 3, n * (deep * .25)); } }
            else if (top == Top.Saw) { int c = Math.Max(2, (int)Math.Round(wide / 16)); double step = wide / c; for (int i = 0; i < c; i++) { Vec e = p + x * (i * step), o = x * step, z = Up * 6; g.Ink(roof, 75); g.Quad(e, e + o + z, e + o + z + k, e + k, (Up * step - x * 6).Unit); g.Ink(0xBFD3DC, 77); g.Quad(e + o, e + o + z, e + o + z + k, e + o + k, x); g.Ink(rgb, 47); g.Tri(e, e + o, e + o + z, n); } }
            else
            {
                double e = 1.4, rise = (top == Top.Gable ? deep : wide) * .36; Vec z = Up * rise, o = Up * .1; if (top == Top.Gable) { Vec c0 = (p + s) * .5 + z, c1 = (q + r1) * .5 + z, over0 = x * e, d = (n - Up * .72) * e; g.Ink(rgb, mat == 107 ? 85 : mat == 77 ? 47 : mat); Peak(g, p, s, c0, -x); Peak(g, q, r1, c1, x); g.Ink(roof, 75); g.Quad(p - over0 + d, q + over0 + d, c1 + over0 + o, c0 - over0 + o, (n * rise + Up * (deep / 2)).Unit); Vec d2 = (-n - Up * .72) * e; g.Quad(s - over0 + d2, r1 + over0 + d2, c1 + over0 + o, c0 - over0 + o, (-n * rise + Up * (deep / 2)).Unit); }
                else { Vec c0 = (p + q) * .5 + z, c1 = (s + r1) * .5 + z, ov = n * e, d = (x + Up * .72) * -e, d2 = (x - Up * .72) * e; g.Ink(rgb, mat == 107 ? 85 : mat == 77 ? 47 : mat); Peak(g, p, q, c0, n); Peak(g, s, r1, c1, -n); g.Ink(roof, 75); g.Quad(p + ov + d, s - ov + d, c1 - ov + o, c0 + ov + o, (-x * rise + Up * (wide / 2)).Unit); g.Quad(q + ov + d2, r1 - ov + d2, c1 - ov + o, c0 + ov + o, (x * rise + Up * (wide / 2)).Unit); }
                if (front != Front.Office) { g.Ink(0x8E4E3E, 47); Slab(g, (p + q) * .5 + k * .3 + x * (wide * .27) + Up * (rise * .75), x * 1.1, Up * (rise * .5 + 1.6), n * 1.1); }
            }
        }
        /// <summary>A brick front with whole windows: uv = windows from its left edge, storeys above the ground.</summary>
        static void Bays(Shape g, Vec a, Vec b, double low, double ground, double high, Vec n) { double w = (b - a).Length, m = Math.Max(1, Math.Round(w / 8.6)), s = Math.Max(1, Math.Round((high - ground) / 10)), v0 = (low - ground) / (high - ground) * s; Vec p = new Vec(a.X, low, a.Z), q = new Vec(b.X, low, b.Z), q1 = new Vec(b.X, high, b.Z), p1 = new Vec(a.X, high, a.Z); g.Vertex(p, n, 0, v0); g.Vertex(q, n, m, v0); g.Vertex(q1, n, m, s); g.Vertex(p, n, 0, v0); g.Vertex(q1, n, m, s); g.Vertex(p1, n, 0, s); }
        static void Peak(Shape g, Vec a, Vec b, Vec c, Vec n) { double w = (b - a).Length; g.Vertex(a, n, 0, a.Y); g.Vertex(b, n, w, b.Y); g.Vertex(c, n, w / 2, c.Y); }
        /// <summary>What the houses of a quarter are like: sizes from-to, Gap between neighbours (0: a terrace), Street: from one row to the next.</summary>
        protected sealed class Homes { public double Wide0 = 18, Wide1 = 26, Deep = 22, High0 = 17, High1 = 22, Gap = 0, Street = 60, Turn = 0, Share = 1; public Front Front = Front.Brick; public Top Top = Top.Gable; public int[] Walls = { 0xA4543F, 0x8F4A3C, 0xB4694D, 0x9C5B49 }, Roofs = { 0x5F6468, 0x6E5A50, 0x54585C }; public bool Porch; }
        /// <summary>Rows of houses between two directions and two distances behind the wall: suburbs, terraces, or (Front.Office, High 50-150, Gap 12, Street 90) a skyline.</summary>
        protected void Town(double from, double to, double near, double far, Homes h)
        {
            Random q = new Random((int)(from * 5 + near)); int row = 0; for (double d = near; d <= far; d += h.Street, row++) for (double a = from; a < to; )
                {
                    double w = h.Wide0 + (h.Wide1 - h.Wide0) * q.NextDouble(), high = h.High0 + (h.High1 - h.High0) * q.NextDouble() * (h.High1 > 60 ? q.NextDouble() : 1); Vec p = Beyond(a, d, 0); double feet = p.Length, step = (w + h.Gap) / feet * 180 / Math.PI; Vec c = Beyond(a + step / 2, d + (h.Gap > 0 ? q.NextDouble() * 6 : 0), 0); c.Y = (float)LandAt(c); a += step; int rgb = h.Walls[q.Next(h.Walls.Length)], roof = h.Roofs[q.Next(h.Roofs.Length)]; if (q.NextDouble() > h.Share) continue; House(c, w - (h.Gap > 0 ? 0 : .3), h.Deep, high, h.Front, rgb, h.Top, roof, h.Turn + (h.Gap > 0 ? q.NextDouble() * 8 - 4 : 0));
                    if (h.Porch) { Vec n = Home(c), x = RightOf(n), f = c + n * (h.Deep / 2 + 2.5) + Up * 8.6; Far.Ink(Mul(roof, .9), 75); Slab(Far, f, x * (w / 2 - .4), Up * .35, n * 2.6); 
                        // the porch stands on a stone base behind a low brick wall with an opening for the steps; short wooden posts carry its roof
                        Vec e = f - Up * 8.6; double half = w / 2 - .5, door = 2.2, side = (half - door) / 2; Far.Ink(0x8E877C, 47); Slab(Far, e + Up * .6, x * half, Up * 1.2, n * 2.7); Slab(Far, e + n * 3.4, x * door, Up * .6, n * .9);
                        Far.Ink(Mul(rgb, .92), 85); foreach (double k in new double[] { -1, 1 }) { Slab(Far, e + n * 2.2 + x * (k * (door + side - .1)) + Up * 3.1, x * side, Up * 1.3, n * .3); Slab(Far, e + x * (k * (half - .42)) + Up * 3.1, x * .3, Up * 1.28, n * 2.2); }
                        Far.Ink(0xB9A88C, 47); foreach (double k in new double[] { -1, -.36, .36, 1 }) Slab(Far, e + n * 2.2 + x * (k * (half - .45)) + Up * 6.3, x * .32, Up * 2.05, n * .32);
                    }
                }
        }
        /// <summary>A factory: hall with a saw-tooth roof and chimneys with a light band.</summary>
        protected void Factory(Vec foot, double wide, double deep, double high, int rgb, int chimneys, double tall) { House(foot, wide, deep, high, Front.Brick, rgb, Top.Saw, 0x71777A); Vec x = RightOf(Home(foot)); for (int i = 0; i < chimneys; i++) { Vec p = foot + x * (wide * ((i + .5) / chimneys - .5)) - Home(foot) * (deep * .3); Far.Ink(Mul(rgb, .9), 85); Drum(Far, p, 0, tall, 3.6, 2.5, 10); Far.Ink(0xE4DFD2, 47); Drum(Far, p, tall * .84, tall * .92, 2.9, 2.8, 10); } }

        /// <summary>Hills or mountains between two directions: foot so many feet from home plate, depth to the ridge, height of the ridge by direction. Rock colours give mountains.</summary>
        protected void Hills(double from, double to, double feet, double deep, Func<double, double> ridge, int rgb)
        {
            Shape g = Far; int n = (int)Math.Ceiling((to - from) / 2); const int K = 5; double[] y = { 0, .30, .62, .88, 1, .2 }, f = { 0, .30, .58, .82, 1, 1.5 }; g.Ink(rgb, 97); for (int i = 0; i < n; i++) for (int k = 0; k < K; k++)
                {
                    double a = from + (to - from) * i / n, b = from + (to - from) * (i + 1) / n, ha = Math.Max(0, ridge(a)), hb = Math.Max(0, ridge(b)), wa = 1 + .10 * Math.Sin(a * .9 + k), wb = 1 + .10 * Math.Sin(b * .9 + k); Vec p = At(a, feet + deep * f[k], ha * y[k] * (k > 0 && k < 4 ? wa : 1) - 1), q = At(b, feet + deep * f[k], hb * y[k] * (k > 0 && k < 4 ? wb : 1) - 1), r1 = At(b, feet + deep * f[k + 1], hb * y[k + 1] * (k < 3 ? 1 + .10 * Math.Sin(b * .9 + k + 1) : 1) - 1), s = At(a, feet + deep * f[k + 1], ha * y[k + 1] * (k < 3 ? 1 + .10 * Math.Sin(a * .9 + k + 1) : 1) - 1), o = Vec.Cross(s - p, q - p).Unit; if (o.Y < 0) o = -o; g.Quad(p, q, r1, s, o);
                }
        }
        /// <summary>A surface on the land between two directions and two distances from home plate: water (94), asphalt (75), other land (81).</summary>
        protected void Field(double from, double to, double near, double far, int rgb, int material, double y = -.25) { Far.Ink(rgb, material); int n = Math.Max(1, (int)Math.Ceiling((to - from) / 4)); for (int i = 0; i < n; i++) { double a = from + (to - from) * i / n, b = from + (to - from) * (i + 1) / n; Far.Quad(At(a, near, y), At(b, near, y), At(b, far, y), At(a, far, y), Up); } }
        /// <summary>A car park: middle, width, depth, share of its places that are taken (0..1), turned by so many degrees.</summary>
        protected void CarPark(Vec mid, double wide, double deep, double full, double turn = 0, int rgb = 0x74777A)
        {
            double a = turn * Math.PI / 180; Vec x = new Vec(Math.Cos(a), 0, Math.Sin(a)), z = new Vec(-Math.Sin(a), 0, Math.Cos(a)), o = new Vec(mid.X, -.3, mid.Z) - x * (wide / 2) - z * (deep / 2); Far.Ink(rgb, 82); Vec[] c = { o, o + x * wide, o + x * wide + z * deep, o + z * deep }; double[] u = { 0, wide, wide, 0 }, v = { 0, 0, deep, deep }; foreach (int i in new int[] { 0, 1, 2, 0, 2, 3 }) Far.Vertex(c[i], Up, u[i], v[i]); Random q = new Random((int)(mid.X + mid.Z * 3 + wide)); for (double y = 0; y + 21 <= deep; y += 62) foreach (double at in new double[] { 12, 50 }) if (y + at + 9 <= deep) for (double s = 4.5; s < wide; s += 9) if (q.NextDouble() < full) { Vec p = o + x * s + z * (y + at + q.NextDouble() * 1.4 - .7); if (!Built(p, 6)) Put(Leaf.Car, p, 1, Paints[q.Next(Paints.Length)], (q.Next(2) == 0 ? 0 : 180) - turn); }       // a positive turn is to the left here, to the right for a car
        }
        /// <summary>A road, or with rail an elevated railway, through these places; y: its height over the land (more than 4: on pillars), cars: how many (rail: carriages of one train in the middle).</summary>
        protected void Road(double y, double wide, bool rail, int cars, int rgb, params Vec[] path)
        {
            Shape g = Far; Random q = new Random(path.Length + cars); double all = 0; for (int i = 0; i + 1 < path.Length; i++) all += (path[i + 1] - path[i]).Length; double run = 0, next = all / Math.Max(1, cars) * .5; for (int i = 0; i + 1 < path.Length; i++)
            {
                Vec a = path[i], b = path[i + 1]; a.Y = b.Y = (float)y; Vec d = (b - a).Unit, x = new Vec(-d.Z, 0, d.X) * (wide / 2); double l = (b - a).Length; a = a - d * 1.5; b = b + d * 1.5; g.Ink(rgb, rail ? 47 : 75); g.Quad(a - x, b - x, b + x, a + x, Up); if (y > 4) { Vec t = Up * 2.6; g.Ink(rail ? Mul(rgb, .8) : 0xB9B6AD, 47); g.Quad(a - x - t, b - x - t, b - x + Up * 1.8, a - x + Up * 1.8, -x.Unit); g.Quad(a + x - t, b + x - t, b + x + Up * 1.8, a + x + Up * 1.8, x.Unit); g.Quad(a - x - t, b - x - t, b + x - t, a + x - t, -Up); for (double s = 12; s < l; s += 44) foreach (int k in new int[] { -1, 1 }) { Vec p = a + d * s + x * (k * .7); Beam(g, new Vec(p.X, -.5, p.Z), p - t, rail ? .7 : 1.5, 6); } }
                if (!rail) { g.Ink(0xE6E2D4, 47); for (double s = 4; s + 10 < l; s += 26) g.Quad(a + d * s - x * .02 + Up * .06, a + d * (s + 10) - x * .02 + Up * .06, a + d * (s + 10) + x * .02 + Up * .06, a + d * s + x * .02 + Up * .06, Up); } else { g.Ink(0x8D6A4C, 47); foreach (double k in new double[] { -.5, .5 }) foreach (double r0 in new double[] { -2.3, 2.3 }) Slab(g, (a + b) * .5 + x * k + x.Unit * r0 + Up * .3, d * (l / 2), Up * .25, x.Unit * .2); }
                while (next < run + l && cars > 0 && !rail) { bool back = q.Next(2) == 0; Vec p = a + d * (next - run) + x * (back ? -.5 : .5) + Up * .1; Put(Leaf.Car, p, 1, Paints[q.Next(Paints.Length)], Math.Atan2(d.X, d.Z) * 180 / Math.PI + (back ? 180 : 0)); next += all / cars * (.6 + .8 * q.NextDouble()); }
                if (rail && i == (path.Length - 1) / 2) for (int k = 0; k < cars; k++) { Vec p = (a + b) * .5 + d * ((k - (cars - 1) / 2.0) * 47) + x * .5 + Up * 6.4; g.Ink(0xC7CDD0, 47); Slab(g, p, d * 22.5, Up * 5, x.Unit * 4.6); g.Ink(0x2B3A45, 47); Slab(g, p + Up * 1.6, d * 21.5, Up * 1.5, x.Unit * 4.7); g.Ink(0xA83A34, 47); Slab(g, p - Up * 1.4, d * 22.6, Up * .7, x.Unit * 4.72); }
                run += l;
            }
        }

        // ------------------------------------------------------------------ water

        /// <summary>Falling water: from the edge a-b (left to right for somebody on the field) at height y1 down to y0.</summary>
        protected void Falls(Vec a, Vec b, double y0, double y1) { Vec n = Norm(a, b), o = n * 1.6; Glass.Ink(0xFFFFFF, 95); Vec p = new Vec(a.X, y1, a.Z), q = new Vec(b.X, y1, b.Z), r1 = new Vec(b.X, y0, b.Z) + o, s = new Vec(a.X, y0, a.Z) + o; double l = (b - a).Length; Glass.Vertex(p, n, 0, y1); Glass.Vertex(q, n, l, y1); Glass.Vertex(r1, n, l, y0); Glass.Vertex(p, n, 0, y1); Glass.Vertex(r1, n, l, y0); Glass.Vertex(s, n, 0, y0); }
        /// <summary>Fountains in a row from a to b: count jets, high feet high.</summary>
        protected void Jets(Vec a, Vec b, int count, double high, double wide = 2.6)
        {
            for (int i = 0; i < count; i++) { Vec p = Vec.Mix(a, b, count == 1 ? .5 : i / (count - 1.0)); double h = high * (.9 + .2 * (i % 2)); foreach (double w in new double[] { .3, 1.35, 2.4 }) { Vec x = new Vec(Math.Cos(w), 0, Math.Sin(w)), n = new Vec(-x.Z, 0, x.X); if (n.Z > 0) n = -n; const int N = 8; double u = i * 7 + w * 3; for (int k = 0; k < N; k++) for (int s = -1; s <= 1; s += 2) { double t0 = k / (double)N, t1 = (k + 1) / (double)N, w0 = Plume(t0) * wide * s, w1 = Plume(t1) * wide * s; Vec c = p + Up * (h * t0), e = p + Up * (h * t1); Drop(c, n, u, -h * t0, 1 - t0 * .6); Drop(c + x * w0, n, u + w0, -h * t0, 0); Drop(e + x * w1, n, u + w1, -h * t1, 0); Drop(c, n, u, -h * t0, 1 - t0 * .6); Drop(e + x * w1, n, u + w1, -h * t1, 0); Drop(e, n, u, -h * t1, t1 > .99 ? 0 : 1 - t1 * .6); } } }
        }
        static double Plume(double t) { return (.35 + 1.2 * t) * Math.Sqrt(Math.Max(0, 1 - Math.Pow(t, 4))); }
        /// <summary>One corner of a jet; thick: 0 mist that is not seen, 1 white water.</summary>
        void Drop(Vec p, Vec n, double u, double v, double thick) { Glass.Ink((int)(thick * 255) << 16 | 0xFFFF, 95); Glass.Vertex(p, n, u, v); }
    }

    /// <summary>The writing of all lamp boards of a park in one picture: white on black, the material gives it its colour. Painted aside; only when a word has changed.</summary>
    sealed class LampText
    {
        const int W = 1024, H = 1024, Line = 64; sealed class Slot { public string Text; public Rectangle At; } readonly List<Slot> slots = new List<Slot>(); int x, y, tall; public int Tex; string shown = "", busy; volatile int[] done; public bool Used { get { return slots.Count > 0; } }
        /// <summary>A place for a text on a board of this shape (width / height).</summary>
        public RectangleF Place(string text, double shape)
        {
            foreach (Slot q in slots) if (q.Text == text) return Uv(q.At); int h = text.Split('\n').Length * Line, w = (int)Math.Min(W, Math.Max(64, Math.Round(h * shape / 8) * 8)); if (x + w > W) { x = 0; y += tall; tall = 0; } if (y + h > H) return new RectangleF(); Slot s = new Slot(); s.Text = text; s.At = new Rectangle(x, y, w, h); x += w; tall = Math.Max(tall, h); slots.Add(s); return Uv(s.At);
        }
        static RectangleF Uv(Rectangle r) { return new RectangleF(r.X / (float)W, r.Y / (float)H, r.Width / (float)W, r.Height / (float)H); }
        string Fill(string s, GameState g)
        {
            if (s.IndexOf('{') < 0) return s; CultureInfo f = CultureInfo.InvariantCulture; string late = g.Inning > 0 ? (g.Half == 0 ? "TOP " : "BOT ") + g.Inning.ToString(f) : ""; int min = 65 + g.Inning * 19 + g.Outs * 4 + g.Half * 10;
            if (g.HomeRun && s.Split('\n').Length > 2) return "HOME RUN!"; if (string.IsNullOrEmpty(g.Batter) && s.IndexOf("{batter}") >= 0 && s.IndexOf('\n') > 0) { List<string> keep = new List<string>(); foreach (string l in s.Split('\n')) if (l.IndexOf("{batter}") < 0 && l.IndexOf("{pitcher}") < 0) keep.Add(l); s = string.Join("\n", keep.ToArray()); } int n = Math.Max(g.Line[0] == null ? 0 : g.Line[0].Length, g.Inning), first = Math.Max(0, n - 10); string[] c = { "", "", "" }; for (int i = 0; i < 10; i++) { string d = i < 9 ? "|" : ""; c[0] += (first + i + 1).ToString(f) + d; c[1] += ParkBoard.At(g.Line[0], first + i) + d; c[2] += ParkBoard.At(g.Line[1], first + i) + d; }
            return s.Replace("{innings}", c[0]).Replace("{awayline}", c[1]).Replace("{homeline}", c[2]).Replace("{awayhits}", g.Hits[0].ToString(f)).Replace("{homehits}", g.Hits[1].ToString(f)).Replace("{awayerrors}", g.Errors[0].ToString(f)).Replace("{homeerrors}", g.Errors[1].ToString(f)).Replace("{away}", ParkBoard.Or(g.Club[0], "VISITORS")).Replace("{home}", ParkBoard.Or(g.Club[1], "HOME")).Replace("{awayruns}", g.Runs[0].ToString(f)).Replace("{homeruns}", g.Runs[1].ToString(f)).Replace("{inning}", late).Replace("{balls}", g.Balls.ToString(f)).Replace("{strikes}", g.Strikes.ToString(f)).Replace("{outs}", g.Outs.ToString(f)).Replace("{batter}", ParkBoard.Or(g.Batter, "")).Replace("{avg}", ParkBoard.Or(g.BatterAvg, "")).Replace("{hr}", ParkBoard.Or(g.BatterHr, "")).Replace("{pitcher}", ParkBoard.Or(g.Pitcher, "")).Replace("{era}", ParkBoard.Or(g.PitcherEra, "")).Replace("{time}", (min / 60 % 12 == 0 ? 12 : min / 60 % 12).ToString(f) + ":" + (min % 60).ToString("00", f));
        }
        public void Update(GameState g)
        {
            if (done != null) { int[] p = done; done = null; if (Tex == 0) Tex = Gl.Texture(W, H, p, true, false, true); else Gl.Refill(Tex, W, H, p); shown = busy; busy = null; }
            if (busy != null) return; string[] t = new string[slots.Count]; for (int i = 0; i < t.Length; i++) t[i] = Fill(slots[i].Text, g).ToUpperInvariant(); string k = string.Join("\u0001", t); if (k == shown) return; busy = k; if (Tex == 0) { Draw(t); Update(g); return; } ThreadPool.QueueUserWorkItem(delegate { Draw(t); });
        }
        static float Part(string s) { return s.StartsWith("~") ? 2.45f : s.StartsWith("<") ? 3 : 1; }
        void Draw(string[] t)
        {
            try
            {
                using (Bitmap b = new Bitmap(W, H, PixelFormat.Format32bppArgb)) { using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAlias; for (int i = 0; i < t.Length; i++) { Rectangle r = slots[i].At; g.SetClip(r); string[] l = t[i].Split('\n'); for (int j = 0; j < l.Length; j++) { string[] c = l[j].Split('|'); float high = r.Height / (float)l.Length, all = 0, x0 = r.X + 8; foreach (string q in c) all += Part(q); float w = (r.Width - 16f) / all; foreach (string q in c) { float e = w * Part(q), gap = c.Length > 1 && q.StartsWith("~") ? 6 + e * .11f : 6; ParkBoard.Say(g, q.TrimStart('~', '<'), high * .94f, true, Color.White, x0 + 3, r.Y + j * high, e - gap, high, q.StartsWith("<") ? StringAlignment.Near : StringAlignment.Center); x0 += e; } } } } done = ParkBoard.Pixels(b); }
            }
            catch (Exception) { done = new int[W * H]; }
        }
    }
}

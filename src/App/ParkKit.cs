using System;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// The things ballparks are made of, for the console's picture. A park of Parks/*.cs derives from this class, says what is special in its virtual methods (how a piece of wall looks, how high the seats go) and adds its landmarks in Scenery.
    /// Columns are field x (0..767), rows count downwards (0..719); home plate is far below at (384, 624). Everything behind the wall is painted from the back to the front.
    /// What the player sees: between the innings columns 256-511, rows 208-431; following a ball any piece 256 x 224 from row 176 downwards. The electronic board's digits always stand in columns 320-447, rows 224-271 (BoardFrame); keep the seats below row 272 there.
    /// </summary>
    abstract class ParkKit : ParkPicture
    {
        protected ParkKit(Machine machine, FieldMap ground, CartGame g, byte[] inks) : base(machine, ground, g, inks) { }

        // ------------------------------------------------------------------ what a park may say about itself

        /// <summary>Depth of the warning track in pixels; its colour is ink B (or Track()).</summary>
        protected virtual int TrackDeep { get { return 10; } }
        protected virtual byte Track(int x) { return B; }
        /// <summary>Ink of the wall at a column, so many pixels over its foot (0 .. high-1); i: number of the stretch. Leave: what is behind shows through (a fence).</summary>
        protected virtual byte Face(int x, int up, int high, int i) { return up >= high - 2 ? Wh : E; }
        /// <summary>True: all stands are built with Tier and Edge and go round the field; SeatsTop and SideTop are not asked, and what is not covered beside the field is the world outside.</summary>
        protected virtual bool Round { get { return false; } }
        /// <summary>Row of the uppermost bench behind the outfield wall at this column; the seats reach from there down to the wall. A value below the top of the wall: no seats.</summary>
        protected virtual int SeatsTop(int x) { return 272; }
        /// <summary>Row of the uppermost bench beside the field, left of the left corner and right of the right one.</summary>
        protected virtual int SideTop(int x) { return 336; }
        /// <summary>Everything that stands behind the seats: painted before the walls and seats. Then the landmarks in front of them.</summary>
        protected virtual void Backdrop() { }
        protected abstract void Scenery();

        // ------------------------------------------------------------------ the bowl

        protected int Left { get { return (int)Math.Ceiling(park.Wall[0].X); } }
        protected int Right { get { return (int)Math.Floor(park.Wall[park.Wall.Length - 1].X); } }
        protected sealed override void Paint()
        {
            for (int x = 0; x < W; x++) { int foot = Foot(x); for (int y = 0; y < foot; y++) Dot(x, y, N, Z.Far); }
            if (Round) for (int i = 0; i < art.Length; i++) if (zone[i] == (byte)Z.Crowd || (zone[i] == (byte)Z.Side || zone[i] == (byte)Z.Flat) && (i % W < Left || i % W > Right)) { zone[i] = (byte)Z.Far; art[i] = N; }
            Backdrop(); for (int x = 0; x < W; x++) if (x >= Left && x <= Right) Column(x); else if (!Round) Beside(x);
            Chalk(); Scenery(); Poles();
        }
        /// <summary>The foul lines go on from where the cartridge ends them to the poles.</summary>
        void Chalk() { for (int s = 0; s < 2; s++) for (int k = (int)(s == 0 ? park.LeftPole : W - park.RightPole); k < 98; k++) { int x = s == 0 ? k : W - 1 - k, row = (int)Math.Round(H - 96 - (384 - k) * .501); if (zone[row * W + x] == (byte)Z.Flat) Dot(x, row, Wh, Z.Flat); } }
        void Beside(int x)
        {
            int foot = Foot(x); for (int y = SideTop(x); y < foot + 8 && y < H; y++) if (zone[y * W + x] == (byte)Z.Far || y >= foot - 40 && zone[y * W + x] != (byte)Z.Side) Dot(x, y, Fan(x, y), Z.Crowd);
        }
        void Column(int x)
        {
            int foot = Foot(x), i = park.Stretch(x), front = (int)Math.Round(H - park.Front(x)), high = park.High(x), top = foot - high; Grounds.Behind back = park.Wall[i].Back;
            for (int y = foot; y < front; y++) if (zone[y * W + x] != (byte)Z.Flat) Dot(x, y, G, Z.Flat);
            byte t = Track(x); if (t != G) for (int y = foot; y < foot + TrackDeep; y++) if (zone[y * W + x] == (byte)Z.Flat && art[y * W + x] != Wh && y < front) Dot(x, y, t, Z.Flat);
            int seats = top; if (back == Grounds.Behind.Pen) { seats = foot - Grounds.PenDeep; PenGround(x, seats, top); int wall = seats - PenWall; for (int y = wall; y < seats; y++) Dot(x, y, y == wall ? Wh : PenInk, Z.Wall); seats = wall; }
            if (back != Grounds.Behind.Open && !Round) Seats(x, SeatsTop(x), seats);
            // where the wall climbs steeply its upper line has to reach the next column's, or it falls into dots
            int next = x < 384 ? x - 1 : x + 1, low = next < Left || next > Right ? top : Foot(next) - park.High(next), line = Math.Min(foot, Math.Max(top + 2, Math.Min(low, top + 14)));
            for (int y = top; y < foot; y++) { byte c = Face(x, y < line ? high - 1 : foot - 1 - y, high, i); if (c != Leave) Dot(x, y, c, y < top + 2 ? Z.Top : Z.Wall); }
        }
        /// <summary>Height of the wall between a bullpen and the seats behind it.</summary>
        protected virtual int PenWall { get { return 12; } }
        /// <summary>Its ink; N where the crowd above has to stay clean.</summary>
        protected virtual byte PenInk { get { return E; } }
        /// <summary>The bullpen between the fence and the seats: grass with two mounds.</summary>
        protected virtual void PenGround(int x, int row0, int row1) { int u = x % 64; for (int y = row0; y < row1; y++) Dot(x, y, u > 8 && u < 18 ? B : G, Z.Flat); }
        /// <summary>People from the uppermost bench down to a row, with the edge of the stand over their heads.</summary>
        protected virtual void Seats(int x, int row0, int row1) { if (row0 >= row1) return; People(x, row0, row1); Dot(x, row0 - 1, E, Z.Crowd); Dot(x, row0 - 2, E, Z.Crowd); }

        /// <summary>Foul poles in an ink, so high over the ground.</summary>
        protected virtual void Poles() { Pole(park.LeftPole, 90, Wh); Pole(park.RightPole, 90, Wh); }
        protected void Pole(double at, int high, byte ink) { int x = (int)Math.Round(at), foot = Foot(at); for (int y = foot - high; y < foot; y++) { Dot(x - 1, y, ink, Z.Pole); Dot(x, y, ink, Z.Pole); } }

        // ------------------------------------------------------------------ parts of stands

        /// <summary>Front edge of an upper deck across the seats, its row given by a function: light strip, colour, shadow under it. Among people only the inks Wh, N and R stay clean.</summary>
        protected void Deck(int x0, int x1, Func<int, int> at, int high, byte ink) { for (int x = x0; x < x1; x++) { int row = at(x); for (int y = row; y < row + high; y++) if (zone[y * W + x] != (byte)Z.Flat && zone[y * W + x] != (byte)Z.Wall) Dot(x, y, y == row ? Wh : ink, Z.Top); for (int y = row + high; y < row + high + 5; y++) if (zone[y * W + x] == (byte)Z.Crowd) Dot(x, y, N, Z.Crowd); } }
        /// <summary>The rim over the last row, in white and an ink.</summary>
        protected void Rim(int x0, int x1, Func<int, int> at, int high, byte ink) { for (int x = x0; x < x1; x++) { int row = at(x); for (int y = row - high; y < row; y++) Dot(x, y, y == row - high ? Wh : ink, Z.Top); } }
        /// <summary>Two posts from something that stands over the stands down to them.</summary>
        protected void Posts(int x0, int x1, int row, int foot, byte ink) { for (int y = row; y < foot; y++) foreach (int x in new int[] { x0, x0 + 1, x1 - 2, x1 - 1 }) Behind(x, y, ink); }
        /// <summary>Row of a line that runs along the outfield wall and the side walls, so many pixels over the ground: for stands that follow the wall.</summary>
        protected int Along(int x, int up) { return Foot(x) - up; }
        /// <summary>The front edge of a roof, its posts between the seats (every so many pixels, 0: none), and the roof behind it. at: row of the edge's top.</summary>
        protected void Roof(int x0, int x1, Func<int, int> at, int high, int posts)
        {
            for (int x = x0; x < x1; x++) { int row = at(x); for (int y = row - 10; y < row; y++) Dot(x, y, (y - row & 3) == 0 ? N : E, Z.Far); for (int y = row; y < row + high; y++) Dot(x, y, y == row || y == row + high - 1 ? Wh : E, Z.Top); if (posts > 0 && (x - x0) % posts == posts / 2) for (int y = row + high; y < row + high + 48; y++) if (zone[y * W + x] == (byte)Z.Crowd) Dot(x, y, Wh, Z.Crowd); }
        }
        /// <summary>Empty dark seats behind the pitcher, so that the hitters see the ball.</summary>
        protected void HittersEye(int x0, int x1, int row) { for (int x = x0; x < x1; x++) for (int y = row; y < Foot(x) - park.High(x); y++) Dot(x, y, y % 6 == 0 ? N : E, Z.Wall); }
        /// <summary>Empty benches: rows of an ink on the colour of the walls.</summary>
        protected void Benches(int x0, int x1, int row0, int row1, byte ink, byte gap) { for (int x = x0; x < x1; x++) for (int y = row0; y < row1; y++) if (zone[y * W + x] == (byte)Z.Crowd || zone[y * W + x] == (byte)Z.Far) Dot(x, y, y % 4 == 0 ? gap : ink, Z.Crowd); }
        /// <summary>An aisle down through the seats.</summary>
        protected void Aisle(int x, int row0, int row1, byte ink) { for (int y = row0; y < row1; y++) if (zone[y * W + x] == (byte)Z.Crowd) Dot(x, y, ink, Z.Crowd); }

        // ------------------------------------------------------------------ stands that go round the field

        // Every place outside the field knows how far it is from the wall (pixels), its direction from home plate (degrees, -45 the left foul line, 0 centre, 45 the right one, +-180 behind home) and where along the wall it lies (pixels; -1 round a corner). So a deck is a band at some distance and height, and it bends round the corners by itself.
        const int Below = 200; float[] off, dir, run; bool[] keep;
        void Survey()
        {
            if (off != null) return; int rows = H + Below; off = new float[W * rows]; dir = new float[W * rows]; run = new float[W * rows]; keep = new bool[W * H]; for (int i = 0; i < keep.Length; i++) { Z z = (Z)zone[i]; keep[i] = z == Z.Flat || z == Z.Side || z == Z.Wall || z == Z.Top; }
            int n = park.Wall.Length + 6; double[] px = new double[n], py = new double[n], at = new double[n]; px[0] = 384; py[0] = 16; px[1] = 304; py[1] = 16; px[2] = park.Wall[0].X; py[2] = 320 - px[2]; for (int i = 0; i < park.Wall.Length; i++) { px[i + 3] = park.Wall[i].X; py[i + 3] = park.Wall[i].Y; } px[n - 3] = park.Wall[park.Wall.Length - 1].X; py[n - 3] = px[n - 3] - 448; px[n - 2] = 464; py[n - 2] = 16; px[n - 1] = 384; py[n - 1] = 16;
            for (int i = 0; i < n; i++) { if (i > 0) at[i] = at[i - 1] + Math.Sqrt((px[i] - px[i - 1]) * (px[i] - px[i - 1]) + (py[i] - py[i - 1]) * (py[i] - py[i - 1])); }
            for (int x = 0; x < W; x++)
            {
                int back = H - Foot(x), front = (int)Math.Ceiling(park.Front(x)); for (int r = 0; r < rows; r++)
                {
                    int y = r - Below, q = r * W + x; double X = x, Y = y, best = 1e9, where = 0; dir[q] = (float)(Math.Atan2((X - Grounds.HomeX) * Grounds.FeetX, (Y - Grounds.HomeY) * Grounds.FeetZ) * 180 / Math.PI);
                    if (y >= front && y < back && x > 79 && x < 689) { off[q] = -1; continue; }
                    for (int i = 1; i < n; i++) { double ex = px[i] - px[i - 1], ey = py[i] - py[i - 1], l = ex * ex + ey * ey; if (l < 1e-6) continue; double u = Math.Max(0, Math.Min(1, ((X - px[i - 1]) * ex + (Y - py[i - 1]) * ey) / l)), dx = X - px[i - 1] - u * ex, dy = Y - py[i - 1] - u * ey, d = dx * dx + dy * dy; if (d < best) { best = d; where = u <= 0 || u >= 1 ? -1 : at[i - 1] + u * (at[i] - at[i - 1]); } }
                    off[q] = (float)Math.Sqrt(best); run[q] = (float)where;
                }
            }
        }
        void Put(int x, int row, byte c, Z z) { if (row >= 0 && row < H && !keep[row * W + x]) Dot(x, row, c, z); }
        /// <summary>Rows of people round the field between two directions (degrees, see above), from d0 to d1 pixels behind the wall, rising from h0 to h1 pixels over the ground. aisle: every so many pixels a stairway (0: none). The field, the wall and the bullpens are never covered. A place d behind the wall at height h is seen: in centre d + h over the wall's foot, at the poles d beside it and h over it, along the foul lines d - .7 h beside the low wall there. seats: their colour between the white shirts; so h about half of d keeps all rows in sight all the way round.</summary>
        protected void Tier(double a0, double a1, double d0, double d1, double h0, double h1, int aisle, byte seats = R)
        {
            Survey(); for (int r = H + Below - 1; r >= 0; r--) for (int x = 0; x < W; x++) { int q = r * W + x; double d = off[q]; if (d < d0 || d > d1 || dir[q] < a0 || dir[q] > a1) continue; int row = H - (r - Below) - (int)Math.Round(h0 + (h1 - h0) * (d - d0) / (d1 - d0)); bool step = aisle > 0 && run[q] >= 0 && run[q] % aisle < 1.1; for (int k = 0; k < 4; k++) if (row + k >= 0 && row + k < H) { byte f = Fan(x, row + k); Put(x, row + k, step ? N : f == R ? seats : f, Z.Crowd); } }
        }
        /// <summary>Ink of the shadow under a deck.</summary>
        protected virtual byte Shade { get { return N; } }
        /// <summary>Column at which the outfield wall is seen in a direction (degrees from dead centre): for the distances, as the facts give their places.</summary>
        protected int Col(double angle) { int best = 384; double e = 1e9; for (int x = Left; x <= Right; x++) { double d = Math.Abs(Math.Atan2((x - Grounds.HomeX) * Grounds.FeetX, (park.Back(x) - Grounds.HomeY) * Grounds.FeetZ) * 180 / Math.PI - angle); if (d < e) { e = d; best = x; } } return best; }
        /// <summary>The front edge of a deck or the rim round a stand: a line in white and a band in an ink, wide pixels across, d pixels behind the wall and h pixels over the ground; shade: so many pixels of shadow under it where it looks at us.</summary>
        protected void Edge(double a0, double a1, double d, double h, double wide, int face, byte ink, int shade)
        {
            Survey(); for (int pass = 0; pass < 3; pass++) for (int r = H + Below - 1; r > 2; r--) for (int x = 0; x < W; x++)
                    {
                        int q = r * W + x; double o = off[q]; if (o < d || o > d + wide + 1.1 || dir[q] < a0 || dir[q] > a1) continue; int row = H - (r - Below) - (int)Math.Round(h); bool line = o > d + wide, seen = off[q - 2 * W] < o;
                        if (pass == 0) { if (seen && !line) for (int k = 0; k < face + shade; k++) Put(x, row + k, Shade, Z.Top); } else if (pass == 1) { if (!line) for (int k = 0; k < (seen ? face : 1); k++) Put(x, row + k, ink, Z.Top); } else if (line) Put(x, row, Wh, Z.Top);
                    }
        }
        /// <summary>A flat roof round the field: its front edge d pixels behind the wall and h over the ground, wide pixels deep, in an ink with fine lines in another; posts: every so many pixels a white post from its edge, drop pixels long.</summary>
        protected void Canopy(double a0, double a1, double d, double h, double wide, byte ink, byte lines, int posts, int drop)
        {
            Survey(); if (posts > 0) { System.Collections.Generic.HashSet<int> done = new System.Collections.Generic.HashSet<int>(); for (int r = 3; r < H + Below; r++) for (int x = 1; x < W; x++) { int q = r * W + x; if (off[q] < d || off[q] >= d + 1.4 || dir[q] < a0 || dir[q] > a1 || run[q] < 0 || run[q] % posts >= 1.2 || !done.Add((int)(run[q] / posts))) continue; int row = H - (r - Below) - (int)Math.Round(h); for (int k = 0; k < drop; k++) Put(x, row + k, Wh, Z.Top); } }
            for (int r = H + Below - 1; r > 2; r--) for (int x = 0; x < W; x++) { int q = r * W + x; double o = off[q]; if (o < d || o > d + wide || dir[q] < a0 || dir[q] > a1) continue; int row = H - (r - Below) - (int)Math.Round(h); byte c = o < d + 1.1 || o > d + wide - 1.1 ? Wh : o > d + 9 && (int)(o - d) % 5 == 0 ? lines : ink; for (int k = 0; k < 2; k++) Put(x, row + k, c, Z.Top); }
        }
        /// <summary>Where a place d behind the wall and h over the ground is seen in this direction: for lamps, boards and flags that stand on a rim or a roof.</summary>
        protected void Seen(double a, double d, double h, out int x, out int row)
        {
            Survey(); double best = 1e9; x = 0; row = 0; for (int r = 0; r < H + Below; r++) for (int i = 0; i < W; i++) { int q = r * W + i; if (off[q] < 0) continue; double e = Math.Abs(off[q] - d) + 2 * Math.Abs(dir[q] - a); if (e < best) { best = e; x = i; row = H - (r - Below) - (int)Math.Round(h); } }
        }
        /// <summary>The side of a stand that ends: a white line across its rows at a direction.</summary>
        protected void EndOf(double a, double d0, double d1, double h0, double h1) { Survey(); for (int r = 1; r < H + Below; r++) for (int x = 1; x < W - 1; x++) { int q = r * W + x; double d = off[q]; if (d >= d0 && d <= d1 && (dir[q] - a) * (dir[q - 1] - a) <= 0 | (dir[q] - a) * (dir[q - W] - a) <= 0) { int row = H - (r - Below) - (int)Math.Round(h0 + (h1 - h0) * (d - d0) / (d1 - d0)); Put(x, row, Wh, Z.Top); Put(x, row + 1, Wh, Z.Top); } } }

        // ------------------------------------------------------------------ boards

        /// <summary>The frame round the electronic board with the cartridge's digits. It always stands in the same place; margin and height of the top beam may vary. flags: the cartridge's three flags on it.</summary>
        protected void BoardFrame(int side, int beam, byte frame, bool flags)
        {
            int x0 = 320 - side, x1 = 448 + side, y0 = 224 - beam; Fill(x0, y0, x1, 272, frame, Z.Far); Fill(x0, y0, x1, y0 + 1, Wh, Z.Far); Fill(x0, y0, x0 + 1, 272, Wh, Z.Far); Fill(x1 - 1, y0, x1, 272, Wh, Z.Far); Fill(320, 224, 448, 272, K, Z.Far);
            for (int tx = 40; tx < 56; tx++) { for (int ty = 28; ty < 34; ty++) cellKind[ty * TX + tx] = Board; for (int ty = 25; ty < 27; ty++) cellKind[ty * TX + tx] = flags && beam <= 8 ? Flags : Own; }
        }
        /// <summary>A dark board with rows of little lamps that look like writing.</summary>
        protected void LampBoard(int x0, int row0, int x1, int row1, byte frame, byte lamps) { Fill(x0, row0, x1, row1, frame, Z.Far); Fill(x0 + 2, row0 + 2, x1 - 2, row1 - 2, K, Z.Far); for (int y = row0 + 5; y < row1 - 4; y += 6) for (int x = x0 + 5; x < x1 - 4; x++) for (int k = 0; k < 3; k++) if ((x * 7 + y * 13 + k * 5 + x * k) % 5 < 2 && x % 4 != 0) Dot(x, y + k, lamps, Z.Far); }
        /// <summary>A wheel of coloured wedges, as big as you like.</summary>
        protected void Wheel(int cx, int cy, int r, int wedges, byte a, byte b) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r + r / 2) Dot(cx + x, cy + y, x * x + y * y < 2 ? N : ((int)Math.Floor((Math.Atan2(y, x) / Math.PI + 1) * wedges) & 1) == 0 ? a : b, Z.Far); }
        /// <summary>A round clock.</summary>
        protected void Clock(int cx, int cy, int r, byte rim) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) { int d = x * x + y * y; if (d <= r * r + 1) Dot(cx + x, cy + y, d > (r - 1) * (r - 1) ? rim : x == 0 && y <= 0 && y > -r + 2 || y == 0 && x >= 0 && x < r - 2 ? K : Wh, Z.Far); } }

        // ------------------------------------------------------------------ beyond the park (they only cover the sky)

        protected void Behind(int x, int row, byte ink) { if (x >= 0 && x < W && row >= 0 && row < H && zone[row * W + x] == (byte)Z.Far) Dot(x, row, ink, Z.Far); }
        /// <summary>A light tower: cols by rows lamps on one or two masts down to a row.</summary>
        protected void Tower(int x0, int row, int cols, int rows, int masts, int foot)
        {
            int w = cols * 8; for (int y = row + rows * 8; y < foot; y++) for (int s = 0; s < masts; s++) { int a = masts == 1 ? x0 + w / 2 - 4 : x0 + w / 5 + s * (w * 3 / 5 - 8); for (int k = 0; k < 8; k++) Behind(a + k, y, k == 0 || k == 7 || k == (y & 7) || k == 7 - (y & 7) ? Wh : N); }
            for (int y = 0; y < rows * 8; y++) for (int x = 0; x < w; x++) { int u = (x & 7) - 3, v = (y & 7) - 3; bool lamp = u >= -2 && u <= 3 && v >= -2 && v <= 3 && !((u == -2 || u == 3) && (v == -2 || v == 3)); Dot(x0 + x, row + y, lamp ? Wh : K, Z.Far); }
        }
        /// <summary>A row of lamps on the edge of a roof.</summary>
        protected void Lamps(int x0, int x1, int row, int rows) { x1 = x0 + (x1 - x0 >> 3 << 3); for (int y = 0; y < rows * 8; y++) for (int x = x0; x < x1; x++) { int u = (x - x0 & 7) - 3, v = (y & 7) - 3; bool lamp = u >= -2 && u <= 3 && v >= -2 && v <= 3 && !((u == -2 || u == 3) && (v == -2 || v == 3)); Dot(x, row + y, lamp ? Wh : K, Z.Far); } }
        /// <summary>Trees: rows of round crowns with a dark outline, the front ones before the others, along a line and down to a row.</summary>
        protected void Trees(int x0, int x1, Func<int, int> row, int foot, byte ink, byte shade)
        {
            for (int k = 0; k < 40; k++) for (int c = x0 - 20 + (k & 1) * 8; c < x1 + 20; c += 16)
                {
                    int seed = c * 7 + k * 13 & 7, r = 8 + (seed & 3), at = Math.Max(0, Math.Min(W - 1, c)), cy = row(at) + r + k * 12 + (seed >> 1); if (cy - r > foot) continue;
                    for (int y = -r; y <= 14; y++) for (int u = -r; u <= r; u++) { int d = u * u + y * y, x = c + u; if (x < x0 || x >= x1 || cy + y >= foot || y <= 0 && d > r * r + r / 2 || y > 0 && Math.Abs(u) > r - 1) continue; Behind(x, cy + y, y <= 0 && d > (r - 1) * (r - 1) - 1 && y < -r / 3 ? shade : ink); }
                }
        }
        /// <summary>Hills or mountains: a plain body under a ridge given by a function, with a line in the second ink along the ridge.</summary>
        protected void Hills(int x0, int x1, Func<int, int> ridge, int foot, byte ink, byte shade) { for (int x = x0; x < x1; x++) { int t = ridge(x); for (int y = t; y < foot; y++) Behind(x, y, y == t ? shade : ink); } }
        /// <summary>A house with windows.</summary>
        protected void House(int x0, int x1, int row, int foot, byte wall, byte window) { for (int x = x0; x < x1; x++) for (int y = row; y < foot; y++) { int u = (x - x0) & 7, v = (y - row) & 15; Behind(x, y, y < row + 2 ? Wh : u > 1 && u < 5 && v > 5 && v < 12 ? (((x >> 3) * 5 + (y >> 4) * 3) % 4 == 0 ? Wh : window) : wall); } }
        /// <summary>A little house with a gable.</summary>
        protected void Gable(int x0, int x1, int row, int foot, byte wall, byte roof) { int w = x1 - x0; for (int x = x0; x < x1; x++) { int e = Math.Min(x - x0, x1 - 1 - x), t = row + w / 2 - e; for (int y = row; y < foot; y++) if (y >= t) Behind(x, y, y < row + w / 2 && y < t + 3 ? Wh : y < row + w / 2 ? roof : (x - x0) % 8 > 2 && (x - x0) % 8 < 6 && (y - row - w / 2) % 12 > 3 && (y - row - w / 2) % 12 < 8 ? K : wall); } }
        /// <summary>A far tower or slab of a skyline with lit windows.</summary>
        protected void Block(int x0, int x1, int row, int foot, int sx, int sy) { for (int x = x0; x < x1; x++) for (int y = row; y < foot; y++) Behind(x, y, y > row + 1 && x > x0 && x < x1 - 1 && (x - x0) % sx == 1 && (y - row) % sy == 2 ? Wh : K); }
        /// <summary>A flag on a mast; the cloth hangs to the left or right. Stripes of two inks, or plain if they are the same.</summary>
        protected void Flag(int x, int row, int foot, bool left, int w, int h, byte a, byte b, bool stars) { for (int y = row; y < foot; y++) { Dot(x, y, Wh, Z.Far); Dot(x + 1, y, Wh, Z.Far); } for (int y = 0; y < h; y++) for (int i = 0; i < w; i++) { int r = row + 2 + y + (i > w / 3 && i < w * 2 / 3 ? 1 : 0); Dot(left ? x - 1 - i : x + 2 + i, r, stars && i < w * 2 / 5 && y < h / 2 ? ((i + y) % 3 == 0 ? Wh : N) : (y >> 1 & 1) == 0 ? a : b, Z.Far); } }
        /// <summary>The ceiling of a dome: ribs that run together over centre field and rings between them. The sky's ink is its colour.</summary>
        protected void Dome(int row, byte rib, int ribs, int ring) { for (int x = 0; x < W; x++) for (int y = 0; y < row; y++) { double dx = x - 383.5, dy = y + 420, a = Math.Atan2(dx, dy) * ribs, r = Math.Sqrt(dx * dx + dy * dy); bool on = Math.Abs(a - Math.Round(a)) * r / ribs < .75 || ring > 0 && r % ring < 1.2; Behind(x, y, on ? rib : N); } }

        // ------------------------------------------------------------------ writing

        /// <summary>A distance on the wall: middle of the number at a column, so many pixels over the ground; every digit follows the slope of the wall. Only on ink 'on'.</summary>
        protected void Sign(string s, int x, int up, byte ink, byte on) { x -= s.Length * 3; foreach (char c in s) { int row = Foot(x + 2.5) - up - 7; for (int y = 0; y < 7; y++) for (int i = 0; i < 5; i++) if (Big[c - '0'][y * 5 + i] == '#' && x + i >= 0 && x + i < W && (art[(row + y) * W + x + i] == on || on == Leave)) Dot(x + i, row + y, ink, Z.Wall); x += 6; } }
        /// <summary>A distance on a small plate in the colour of the wall, level, for the steep corners: left upper corner of the plate.</summary>
        protected void Plate(string s, int x, int row) { Plate(s, x, row, E); }
        /// <summary>The same on another ink; on N the people round it stay clean.</summary>
        protected void Plate(string s, int x, int row, byte on) { Fill(x, row, x + s.Length * 6 + 3, row + 9, on, Z.Side); for (int k = 0; k < s.Length; k++) for (int y = 0; y < 7; y++) for (int i = 0; i < 5; i++) if (Big[s[k] - '0'][y * 5 + i] == '#') Dot(x + 2 + k * 6 + i, row + 1 + y, Wh, Z.Side); }
        /// <summary>A number of twice that size anywhere.</summary>
        protected void Digit(int d, int x, int row, byte ink, Z z) { for (int y = 0; y < 7; y++) for (int i = 0; i < 5; i++) if (Big[d][y * 5 + i] == '#') Fill(x + i * 2, row + y * 2, x + 2 + i * 2, row + 2 + y * 2, ink, z); }
        /// <summary>Small level writing, letters 3 x 5 (0-9 A-Z without J, Q and Z, and -).</summary>
        protected void Write(string s, int x, int row, byte ink, Z z) { foreach (char c in s) { int k = Letters.IndexOf(c); if (k >= 0) for (int y = 0; y < 5; y++) for (int i = 0; i < 3; i++) if (Small[k][y * 3 + i] == '#') Dot(x + i, row + y, ink, z); x += 4; } }
        /// <summary>A plate with a retired number.</summary>
        protected void Retired(int number, int x, int row, byte plate, byte ink) { string s = number.ToString(); int w = s.Length * 12 + 4; Fill(x, row, x + w, row + 18, plate, Z.Top); for (int i = 0; i < s.Length; i++) Digit(s[i] - '0', x + 3 + i * 12, row + 2, ink, Z.Top); }
    }
}

using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>What a pixel of the ballpark picture belongs to.</summary>
    public enum Zone : byte
    {
        Ground = 0,      // grass, dirt, chalk, bases, on-deck circles: lies flat
        Wall = 1,        // face of the outfield wall
        WallTop = 2,     // white line along the top of the outfield wall
        Crowd = 3,       // spectators, outfield and sides
        Pole = 4,        // foul poles
        Dugout = 5,      // the two blue strips cut into the side stands
        SideWall = 6,    // low wall in front of the side stands and behind home plate
        SideTop = 7,     // white line along its top
        Rail = 8,        // green edge along the top of the outfield stands
        Sky = 9,         // also the gaps on both sides of the batter's eye
        Board = 10,      // scoreboard panel
        Eye = 11,        // black batter's eye under the scoreboard
        Light = 12,      // light towers
        Flag = 13,       // flag poles and flags on the scoreboard
        Outside = 14     // filler columns the camera never shows
    }

    /// <summary>
    /// One corner of the wall that surrounds the field. X and Y are field coordinates; the heights are picture pixels straight up from (X,Y).
    /// Between two corners everything runs in straight lines.
    /// </summary>
    public struct WallPoint
    {
        public double X, Y;       // foot of the wall, field coordinates (home plate = 384,96)
        public double Top;        // outfield: pixels from the foot to the upper edge of the white line. Sides and backstop: 0, see SideStrip
        public double Rail;       // outfield: pixels from the foot to the upper edge of the green rail on top of the stands. Sides: 0
        public int Part;          // 0 behind home, 1 along a foul line (side stands), 2 outfield. A stretch between two points belongs to the larger Part of the two
        public WallPoint(double x, double y, double top, double rail, int part) { X = x; Y = y; Top = top; Rail = rail; Part = part; }
    }

    /// <summary>An upright cut-out: pixels X0..X1-1, Y0..Y1-1 of the picture, standing on field point (FootX, FootY).</summary>
    public struct Cutout
    {
        public Zone Zone; public int X0, Y0, X1, Y1;
        public double FootX, FootY;      // field point it stands over: the foot of the wall below it (poles: their own foot)
        public double Lift;              // pixels between that foot and the lower edge of the cut-out
    }

    /// <summary>
    /// The ballpark of the field view, decoded at run time from the cartridge: 768 x 720 pixels of palette entries (palette*4+colour, 0-15).
    /// Picture column = field x. Picture row = 720 - field y (row r covers field y from 720-r-1 to 720-r).
    /// Screen pixel (sx,sy) shows picture (camX+sx, 480-camY+sy); the whole 256x240 screen is playfield, there is no status bar.
    /// </summary>
    public sealed class FieldMap
    {
        public const int W = 768, H = 720, TilesX = 96, TilesY = 90;
        public const int SeenX0 = 32, SeenX1 = 736;                // the camera is clamped to x 32..480, so only these columns are ever shown
        public const int HomeX = 384, HomeY = 96;                  // field coordinates of home plate
        // places in the program ROM (offsets) and RAM
        const int AtBlocks = 0x08000, AtColours = 0x08240, AtCells = 0x08480, AtBanks = 0x0C53A, AtBoardBank = 0x0C485; public const int AtPalette = 0x09EC6;
        const int AtWallBack = 0x09F41, AtWallFront = 0x09F5F, AtBoxTop = 0x09C65, AtBoxEnd = 0x09C80, AtBoxMid = 0x09C9B, AtBoxHead = 0x09CB6, AtTeamTile = 0x0B52C, AtGameOver = 0x0B624;
        const int RamDigits = 0x14A, FirstFixedTile = 0x1E, FlagTile = 0x2E, ClockDigit = 0x1C;     // map tiles below 1E stand for RAM $014A on: 00-1B the line score (tiles 00-0D, 1E blank), 1C-1D the clock (tiles 20-29)

        /// <summary>The picture: palette*4+colour for every pixel, digits and flags as last given to Update.</summary>
        public readonly byte[] Pix = new byte[W * H];
        /// <summary>A Zone for every pixel. Update keeps it in step with the flags.</summary>
        public readonly byte[] Zones = new byte[W * H];
        /// <summary>The picture with everything upright taken away and grass continued under it.</summary>
        public readonly byte[] Ground = new byte[W * H];
        /// <summary>The 32 palette bytes the cartridge loads for this view (16 background, 16 sprites; the two shirt palettes are filled in later by the game).</summary>
        public readonly byte[] Palette = new byte[32];
        /// <summary>Foot of the wall all the way round, clockwise from above, starting behind home plate on the third-base side. Not repeated at the end.</summary>
        public WallPoint[] Wall;
        /// <summary>
        /// The outfield wall where it runs on beyond the corner, from the edge of the picture to the corner of Wall (left, then right). The side stands cover its foot:
        /// first their flat end at field y 240, then their front edge, which runs on from the corner in a straight line.
        /// </summary>
        public WallPoint[] WingLeft, WingRight;
        /// <summary>The repeating crowd tile, 8x8 palette entries, aligned to picture coordinates: crowd at (x,y) = CrowdTile[(y&amp;7)*8+(x&amp;7)].</summary>
        public readonly byte[] CrowdTile = new byte[64];
        public int CrowdTileId;
        /// <summary>Scoreboard, batter's eye, flags, light towers, foul poles and dugouts as rectangles of the picture (use Zones as the mask).</summary>
        public Cutout[] Cutouts;
        /// <summary>
        /// Along the foul lines and behind home the picture shows no wall face, only a strip below the edge of the ground (towards the viewer):
        /// SideStrip pixels tall, the last one white. Behind it the crowd starts at once.
        /// </summary>
        public int SideStrip;
        /// <summary>The stands are open around the batter's eye: they end at column GapTop0 on the rail and GapFoot0 on the wall line, and start again at GapFoot1 / GapTop1.</summary>
        public int GapTop0, GapFoot0, GapFoot1, GapTop1;
        // measured per picture column (rows are picture rows, -1 = none)
        public readonly int[] WallFoot = new int[W];     // first row under the outfield wall: ground, or beyond the corners the side stands that cover its foot
        public readonly int[] WallLine = new int[W];     // first row of the white line on top of the outfield wall
        public readonly int[] StandTop = new int[W];     // first row of the green rail on top of the outfield stands
        public readonly int[] SideFoot = new int[W];     // first row below the ground: the low wall of the side stands / behind home. It runs on for 14 columns beyond each corner, with no ground above it
        /// <summary>Area of the picture that can change (digits, clock, flags).</summary>
        public int LiveX0, LiveY0, LiveX1, LiveY1;

        readonly byte[] tiles = new byte[TilesX * TilesY], pals = new byte[TilesX * TilesY];
        readonly byte[] prg, chr; readonly int bank0, bank1, bank1Board;
        readonly byte[] live = new byte[30]; int flag = -1;
        readonly List<int> digitCells = new List<int>(), flagCells = new List<int>();

        public FieldMap(Cart cart)
        {
            prg = cart.Prg; chr = cart.Chr;
            bank0 = Bank(prg[AtBanks]); bank1 = Bank(prg[AtBanks + 1]); bank1Board = Bank(prg[AtBoardBank]);
            Buffer.BlockCopy(prg, AtPalette, Palette, 0, 32);
            for (int ty = 0; ty < TilesY; ty++) for (int tx = 0; tx < TilesX; tx++)
                {
                    // 24 x 24 blocks of 32x32 pixels; three screens of 30 tile rows, so every eighth block row is only half used
                    int row = ty / 30 * 8 + ty % 30 / 4, sub = ty % 30 % 4, block = row * 24 + tx / 4;
                    int at = ty * TilesX + tx;
                    tiles[at] = prg[AtCells + prg[AtBlocks + block] * 16 + sub * 4 + (tx & 3)];
                    pals[at] = (byte)(prg[AtColours + block] >> (sub / 2 * 4 + (tx & 2)) & 3);
                    if (tiles[at] < FirstFixedTile) digitCells.Add(at);
                    else if (tiles[at] >= FlagTile && tiles[at] < FlagTile + 4) flagCells.Add(at);
                }
            for (int i = 0; i < live.Length; i++) live[i] = FirstFixedTile;
            for (int at = 0; at < tiles.Length; at++) Draw(at, tiles[at], Pix, bank1);
            LiveBox(); FindCrowdTile(); Measure(); Classify(); MakeWall();
        }

        /// <summary>The tile the map has in a cell (row * TilesX + column).</summary>
        public int TileOf(int cell) { return tiles[cell]; }
        int Bank(int reg) { return (reg & 0x3E) * 1024 % chr.Length; }
        int TileAt(int id, int hi) { return id < 128 ? bank0 + id * 16 : hi + (id - 128) * 16; }

        void Draw(int at, int id, byte[] to, int hi)
        {
            Raw(at, id < FirstFixedTile ? live[id] : id, to, hi);
        }
        void Raw(int at, int id, byte[] to, int hi)
        {
            int src = TileAt(id, hi), dst = at / TilesX * 8 * W + at % TilesX * 8, p = pals[at] << 2;
            for (int y = 0; y < 8; y++, dst += W)
            {
                int a = chr[src + y], b = chr[src + y + 8];
                for (int x = 0; x < 8; x++) to[dst + x] = (byte)(p | (a >> (7 - x) & 1) | (b >> (7 - x) & 1) << 1);
            }
        }

        // ------------------------------------------------------------------ live parts

        void LiveBox()
        {
            LiveX0 = W; LiveY0 = H; LiveX1 = LiveY1 = 0;
            for (int k = 0; k < 2; k++) foreach (int at in k == 0 ? digitCells : flagCells)
                { int x = at % TilesX * 8, y = at / TilesX * 8; LiveX0 = Math.Min(LiveX0, x); LiveY0 = Math.Min(LiveY0, y); LiveX1 = Math.Max(LiveX1, x + 8); LiveY1 = Math.Max(LiveY1, y + 8); }
        }

        /// <summary>
        /// Bring the scoreboard digits, clock and flags up to date from the console's RAM. True when Pix changed (only inside LiveX0..LiveY1).
        /// Digits come from $014A-$0167, the flag picture from the frame counter $01 (four pictures, eight frames each). Update(Machine) is exact, this one can be ahead of the screen.
        /// </summary>
        public bool Update(byte[] ram)
        {
            bool ch = false; int f = ram[1] >> 3 & 3;
            for (int i = 0; i < live.Length; i++) { byte v = ram[RamDigits + i]; if (v != live[i]) { live[i] = v; ch = true; } }
            if (ch) foreach (int at in digitCells) Draw(at, tiles[at], Pix, bank1);
            if (f != flag) { flag = f; ch = true; foreach (int at in flagCells) DrawFlag(at, FlagTile + f); }
            return ch;
        }

        /// <summary>
        /// The same, but exactly as the console shows it. The cartridge writes a new score or flag picture into screen memory later than into RAM, or not at all while the board
        /// is in view, so everything on screen is taken from screen memory. Call it after Machine.RunFrame for the picture that has just been finished. Only during the field view.
        /// </summary>
        public bool Update(Machine m)
        {
            bool ch = Update(m.Ram); int cx, cy; if (!Camera(m, out cx, out cy)) return ch; int y0 = 480 - cy;
            for (int k = 0; k < 2; k++) foreach (int at in k == 0 ? digitCells : flagCells)
                {
                    int tx = at % TilesX, ty = at / TilesX; if (tx * 8 + 8 <= cx || tx * 8 >= cx + 256 || ty * 8 + 8 <= y0 || ty * 8 >= y0 + 240) { if (shown.Remove(at)) { ch = true; Restore(at, k == 1); } continue; }
                    int id = m.Ppu.Vram[ty % 30 * 32 + (tx & 31) + (tx >> 5 & 1) * 1024], now = k == 0 ? live[tiles[at]] : FlagTile + flag, old;
                    bool there = k == 1 ? id >= FlagTile && id < FlagTile + 4 : tiles[at] >= ClockDigit ? id >= 0x20 && id < 0x2A : id <= FirstFixedTile; if (!there) id = now;       // not loaded yet
                    if (shown.TryGetValue(at, out old) ? old != id : id != now) ch = true;
                    shown[at] = id; if (k == 0) Raw(at, id, Pix, bank1); else DrawFlag(at, id);
                }
            return ch;
        }
        readonly Dictionary<int, int> shown = new Dictionary<int, int>();     // cells last drawn from screen memory
        void Restore(int at, bool isFlag) { if (isFlag) DrawFlag(at, FlagTile + flag); else Draw(at, tiles[at], Pix, bank1); }
        void DrawFlag(int at, int id)
        {
            Raw(at, id, Pix, bank1); int p = at / TilesX * 8 * W + at % TilesX * 8;
            for (int y = 0; y < 8; y++, p += W) for (int x = 0; x < 8; x++) Zones[p + x] = (byte)(Blue(Pix[p + x]) ? Zone.Sky : Zone.Flag);
        }

        /// <summary>
        /// The camera of the picture the console has just finished, read from its scroll register (call after Machine.RunFrame). The camera in RAM (CamX, CamY) is already the next one
        /// and is wrong by a step whenever the cartridge program needs more than one frame. False while the picture is switched off.
        /// </summary>
        public static bool Camera(Machine m, out int x, out int y)
        {
            int t = m.Ppu.T, row = (t >> 5 & 31) * 8 + (t >> 12 & 7) + (t >> 11 & 1) * 240; x = (t & 31) * 8 + m.Ppu.FineX + (t >> 10 & 1) * 256;
            y = row == 0 && CamY(m.Ram) < 240 ? 0 : 480 - row; return (m.Ppu.Mask & 8) != 0;
        }

        /// <summary>RGB (0xRRGGBB) for the 16 background entries. Pass 32 palette bytes: Palette (the cartridge's own for this view) or the live Ppu.Pal during phase 0A.</summary>
        public static int[] Colours(byte[] pal)
        {
            int[] c = new int[16]; for (int i = 0; i < 16; i++) c[i] = Ppu.Rgb[pal[(i & 3) == 0 ? 0 : i] & 63];
            return c;
        }

        /// <summary>
        /// While a home run is on ($8F) or the "runs in" sign is up, the cartridge blinks the crowd: entry 3 alternates between its normal colour and
        /// black ($0F) every four frames. Returns the NES colour entry 3 has this frame (its palette copy is kept at $0300).
        /// </summary>
        public byte CrowdColour(byte[] ram) { return ram[0x300] == Palette[0] && ram[0x303] == 0x0F ? (byte)0x0F : Palette[3]; }

        // ------------------------------------------------------------------ coordinates

        public static double FieldX(double px) { return px; }
        public static double FieldY(double row) { return H - row; }
        public static double Row(double fieldY) { return H - fieldY; }
        public byte At(int x, int row) { return x < 0 || row < 0 || x >= W || row >= H ? (byte)0 : Pix[row * W + x]; }
        public Zone ZoneAt(int x, int row) { return x < 0 || row < 0 || x >= W || row >= H ? Zone.Outside : (Zone)Zones[row * W + x]; }
        /// <summary>The camera the cartridge uses: $012E/$012F and $012C/$012D.</summary>
        public static int CamX(byte[] ram) { return ram[0x12E] | ram[0x12F] << 8; }
        public static int CamY(byte[] ram) { return ram[0x12C] | ram[0x12D] << 8; }

        /// <summary>
        /// Field y at which the cartridge itself turns balls back and stops fielders at the outfield wall, for a field x. Its table has one value for every eight columns, so it is a
        /// staircase: equal to the drawn foot (within two pixels) at the outer end of each step and up to 7 pixels nearer to home at the inner end, 11 beside the poles.
        /// </summary>
        public int GameWall(int x)
        {
            int m = (x < 384 ? x : 768 - x) >> 3; if (m < 12) return 0xC0; if (m >= 42) return 0x188;
            int v = prg[AtWallBack + m - 12]; return v >= 0xC0 ? v : v + 256;
        }
        /// <summary>Field y of the side stands / backstop as the cartridge tests it, in the same steps: 0 to 8 pixels above the drawn line.</summary>
        public int GameFront(int x) { int m = (x < 384 ? x : 768 - x) >> 3; return m < 10 ? 0xF0 : m >= 38 ? 0x10 : prg[AtWallFront + m - 10]; }
        /// <summary>Ball height (same units and scale as picture pixels) needed to clear the wall in the cartridge's rules: 20 in the middle, 28 at the poles.</summary>
        public int GameWallHeight(int x) { int m = x < 384 ? x : 768 - x; return m >= 0xA0 ? 0x14 : 0x28 - (m >> 3); }

        // ------------------------------------------------------------------ measuring

        // the dark blue of sky, walls and dugouts is colour 2 of palettes 0, 1 and 3; colour 2 of palette 2 is dirt
        static bool Blue(int e) { return (e & 3) == 2 && e >> 2 != 2; }
        static bool Chalk(int e) { return (e & 3) == 1; }
        static bool Grass(int e) { return (e & 3) == 0; }

        void FindCrowdTile()
        {
            int[] n = new int[256]; for (int i = 0; i < tiles.Length; i++) if (pals[i] == 0) n[tiles[i]]++;
            int best = -1;
            for (int t = FirstFixedTile; t < 256; t++)
            {
                int seen = 0, s = TileAt(t, bank1); for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) seen |= 1 << ((chr[s + y] >> x & 1) | (chr[s + y + 8] >> x & 1) << 1);
                if (seen == 14 && (best < 0 || n[t] > n[best])) best = t;          // uses exactly colours 1, 2 and 3
            }
            CrowdTileId = best; int src = TileAt(best, bank1);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) CrowdTile[y * 8 + x] = (byte)((chr[src + y] >> (7 - x) & 1) | (chr[src + y + 8] >> (7 - x) & 1) << 1);
        }

        int poleL, poleR, poleTop, poleFoot;       // left columns of the two-pixel poles, rows
        bool[] ground;

        void Measure()
        {
            // foul poles: the longest upright run of chalk in each half
            int best = 0; for (int x = SeenX0; x < W / 2; x++) for (int y = 0; y < H; y++)
                { int n = 0; while (y + n < H && Chalk(Pix[(y + n) * W + x])) n++; if (n > best) { best = n; poleL = x; poleTop = y; poleFoot = y + n; } y += n; }
            poleR = W - 2 - poleL; if (Chalk(Pix[poleFoot * W + poleL + 2])) poleFoot--;     // the lowest row is where the foul line starts
            // the ground: everything joined to home plate without crossing blue or a pole
            ground = new bool[W * H]; Stack<int> todo = new Stack<int>(); int home = (H - HomeY) * W + HomeX; todo.Push(home); ground[home] = true; int[] step = { 1, -1, W, -W };
            while (todo.Count > 0)
            {
                int p = todo.Pop();
                foreach (int d in step) { int q = p + d; if (q < 0 || q >= W * H || ground[q] || Blue(Pix[q]) || IsPole(q % W, q / W)) continue; ground[q] = true; todo.Push(q); }
            }
            for (int x = 0; x < W; x++) { WallFoot[x] = WallLine[x] = StandTop[x] = SideFoot[x] = -1; }
            for (int x = SeenX0; x < SeenX1; x++)
            {
                int first = -1, last = -1; for (int y = 0; y < H; y++) if (ground[y * W + x]) { if (first < 0) first = y; last = y; }
                if (first >= 0) { WallFoot[x] = first; SideFoot[x] = last + 1; }
            }
            // the low wall in front of the side stands: some blue rows and one white row
            SideStrip = 1; while (Blue(Pix[(SideFoot[W / 2] + SideStrip - 1) * W + W / 2])) SideStrip++;
            // columns outside the corners: the wall runs on, its foot covered by the front edge of the side stands (which runs on from the corner) and then by their flat end
            int tip = SeenX0; while (SideFoot[tip] < 0) tip++;
            for (int x = tip - 1, y = SideFoot[tip] - 1; x >= SeenX0; x--, y--) { if (y + SideStrip > poleFoot) SideFoot[x] = SideFoot[W - 1 - x] = Math.Max(y, poleFoot); WallFoot[x] = WallFoot[W - 1 - x] = Math.Max(y, poleFoot); }
            for (int x = SeenX0; x < SeenX1; x++)
            {
                if (NearPole(x)) continue;
                int y = WallFoot[x] - 1; while (y > 0 && !Chalk(Pix[y * W + x])) y--;                      // up the blue face to the line
                while (y > 0 && Chalk(Pix[(y - 1) * W + x]) && WallTopRun(x, y)) y--; WallLine[x] = y;
            }
            Bridge(WallLine);
            // a white face in the crowd right above the line cannot be told from it column by column: use the straight lines the wall is drawn from
            lineTop = Bends(WallLine, SeenX0);
            for (int x = SeenX0; x < W / 2; x++) { int y = H - (int)Math.Floor(On(lineTop, x) + 1e-6); if (NearPole(x) || Chalk(Pix[y * W + x])) WallLine[x] = y; int q = W - 1 - x; if (NearPole(q) || Chalk(Pix[y * W + q])) WallLine[q] = y; }
            for (int x = SeenX0; x < SeenX1; x++)
            {
                if (NearPole(x)) continue; int y = WallLine[x]; while (y > 0 && !(Grass(Pix[y * W + x]) && Grass(Pix[(y - 1) * W + x]))) y--;
                while (y > 0 && Grass(Pix[(y - 1) * W + x])) y--; StandTop[x] = y > 0 ? y : -1;
            }
            Bridge(StandTop);
        }
        // the white line is one or two pixels thick; a third chalk pixel above it is a face in the crowd
        bool WallTopRun(int x, int y) { return !(Chalk(Pix[(y + 1) * W + x])); }
        bool NearPole(int x) { return x >= poleL && x <= poleL + 2 || x >= poleR - 1 && x <= poleR + 1; }
        bool IsPole(int x, int y) { return y >= poleTop && y < poleFoot && (x == poleL || x == poleL + 1 || x == poleR || x == poleR + 1) && Chalk(Pix[y * W + x]); }
        void Bridge(int[] a)
        {
            foreach (int x0 in new int[] { poleL, poleR - 1 }) { int l = a[x0 - 1], r = a[x0 + 3]; for (int k = 0; k < 3; k++) a[x0 + k] = l < 0 || r < 0 ? -1 : (int)Math.Round(l + (r - l) * (k + 1) / 4.0); }
        }

        void Set(int x, int y, Zone z) { Zones[y * W + x] = (byte)z; }

        void Classify()
        {
            int bx0 = W, bx1 = 0, by0 = H, by1 = 0;                                       // the scoreboard: the black panel around the digit cells
            { int at = digitCells[0], cx = at % TilesX * 8, cy = at / TilesX * 8; int l = cx, r = cx, t = cy, b = cy; while (!Blue(Pix[cy * W + l - 1])) l--; while (!Blue(Pix[cy * W + r])) r++; while (Solid(l, r, t - 1)) t--; while (Solid(l, r, b)) b++; bx0 = l; bx1 = r; by0 = t; by1 = b; }
            int tip = 0; for (int x = W - 1; x >= SeenX0; x--) if (SideFoot[x] >= 0) tip = x;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int p = y * W + x, e = Pix[p]; if (x < SeenX0 || x >= SeenX1) { Set(x, y, Zone.Outside); continue; }
                    if (IsPole(x, y)) { Set(x, y, Zone.Pole); continue; }
                    if (ground[p]) { Set(x, y, Zone.Ground); continue; }
                    if (y >= WallFoot[x]) { Set(x, y, Zone.Crowd); continue; }          // side stands, refined below
                    if (y >= WallLine[x]) { Set(x, y, y > WallLine[x] + 1 || Blue(e) ? Zone.Wall : Zone.WallTop); continue; }
                    if (StandTop[x] >= 0 && y >= StandTop[x]) { Set(x, y, y < StandTop[x] + 2 && Grass(e) ? Zone.Rail : Zone.Crowd); continue; }
                    if (x >= bx0 && x < bx1 && y >= by0) { Set(x, y, y < by1 ? Zone.Board : Blue(e) ? Zone.Sky : (e & 3) == 3 && e >> 2 == 3 ? Zone.Eye : Zone.Crowd); continue; }
                    if (Blue(e)) { Set(x, y, Zone.Sky); continue; }
                    Set(x, y, x >= bx0 && x < bx1 ? Zone.Flag : Zone.Light);
                }
            // the gaps beside the batter's eye are framed by crowd that ends in a slope: blue there is crowd only inside the slope
            for (int y = by1; y < WallLine[W / 2]; y++)
            {
                int l = W / 2; while (l > 0 && Zones[y * W + l] == (byte)Zone.Eye) l--; while (l > 0 && Blue(Pix[y * W + l])) l--;
                int r = W / 2; while (Zones[y * W + r] == (byte)Zone.Eye) r++; while (Blue(Pix[y * W + r])) r++;
                for (int x = StandEdge(-1); x <= l; x++) if (Grass(Pix[y * W + x])) Set(x, y, Zone.Rail); else if (StandTop[x] < 0 || y >= StandTop[x]) Set(x, y, Zone.Crowd);
                for (int x = r; x <= StandEdge(1); x++) if (Grass(Pix[y * W + x])) Set(x, y, Zone.Rail); else if (StandTop[x] < 0 || y >= StandTop[x]) Set(x, y, Zone.Crowd);
                for (int x = l + 1; x < r; x++) if (Zones[y * W + x] != (byte)Zone.Eye) Set(x, y, Zone.Sky);
            }
            // the low wall along the side stands and behind home: three blue pixels and a white one, then crowd; long blue runs are the dugouts
            for (int x = tip; x < W - tip; x++)
            {
                int y = SideFoot[x]; while (y < H && Blue(Pix[y * W + x])) Set(x, y++, Zone.SideWall); int n = 0; while (y < H && n < 2 && Chalk(Pix[y * W + x]) && (n == 0 || !IsCrowd(x, y))) { Set(x, y++, Zone.SideTop); n++; }
            }
            for (int side = 0; side < 2; side++) for (int y = poleFoot; y < H; y++)
                {
                    // along a row, everything between the first pixel that breaks the crowd pattern and the white line is dugout
                    int from = -1, to = -1; for (int k = 0; k < W / 2; k++) { int x = side == 0 ? k : W - 1 - k; byte z = Zones[y * W + x]; if (z == (byte)Zone.SideTop || z == (byte)Zone.SideWall) { to = k; break; } if (z == (byte)Zone.Crowd && Blue(Pix[y * W + x]) && !IsCrowd(x, y) && from < 0) from = k; }
                    if (from >= 0 && to >= from + 8) for (int k = from; k < to; k++) Set(side == 0 ? k : W - 1 - k, y, Zone.Dugout);
                }
            for (int p = 0; p < Ground.Length; p++) Ground[p] = ground[p] ? Pix[p] : (byte)0;
            List<Cutout> cut = new List<Cutout>(); int half = W / 2;
            cut.Add(Box(Zone.Board, 0, W)); cut.Add(Box(Zone.Eye, 0, W)); cut.Add(Box(Zone.Flag, 0, W)); cut.Add(Box(Zone.Light, 0, half)); cut.Add(Box(Zone.Light, half, W));
            cut.Add(Box(Zone.Pole, 0, half)); cut.Add(Box(Zone.Pole, half, W)); cut.Add(Box(Zone.Dugout, 0, half)); cut.Add(Box(Zone.Dugout, half, W));
            for (int i = 0; i < cut.Count; i++)
            {
                Cutout c = cut[i]; c.FootX = i < 3 ? half : (c.X0 + c.X1) / 2.0; int col = (int)(c.FootX < half ? c.FootX : c.FootX - 1);
                int foot = c.Zone == Zone.Pole ? poleFoot : c.Zone == Zone.Dugout ? SideFoot[col] : WallFoot[col]; c.FootY = H - foot; c.Lift = c.Zone == Zone.Dugout ? 0 : foot - c.Y1; cut[i] = c;
            }
            int mid = WallLine[half] - 1, top = StandTop[StandEdge(-1)] + 2;
            GapFoot0 = half; while (Zones[mid * W + GapFoot0 - 1] != (byte)Zone.Crowd) GapFoot0--; GapFoot1 = half; while (Zones[mid * W + GapFoot1] != (byte)Zone.Crowd) GapFoot1++;
            GapTop0 = half; while (Zones[top * W + GapTop0 - 1] != (byte)Zone.Crowd) GapTop0--; GapTop1 = half; while (Zones[top * W + GapTop1] != (byte)Zone.Crowd) GapTop1++;
            Cutouts = cut.ToArray();
        }
        int StandEdge(int dir) { int x = W / 2; while (StandTop[x] < 0 || Zones[(StandTop[x]) * W + x] != (byte)Zone.Rail) x += dir; return x; }
        bool Solid(int l, int r, int y) { for (int x = l; x < r; x++) if (Blue(Pix[y * W + x])) return false; return true; }
        bool IsCrowd(int x, int y) { return Pix[y * W + x] == CrowdTile[(y & 7) * 8 + (x & 7)]; }
        Cutout Box(Zone z, int x0, int x1)
        {
            Cutout c = new Cutout(); c.Zone = z; c.X0 = W; c.Y0 = H;
            for (int y = 0; y < H; y++) for (int x = x0; x < x1; x++) if (Zones[y * W + x] == (byte)z) { c.X0 = Math.Min(c.X0, x); c.Y0 = Math.Min(c.Y0, y); c.X1 = Math.Max(c.X1, x + 1); c.Y1 = Math.Max(c.Y1, y + 1); }
            return c;
        }

        // ------------------------------------------------------------------ outlines

        struct Pt { public double X, Y; public Pt(double x, double y) { X = x; Y = y; } }
        Pt[] lineTop, railTop;         // upper edge of the white line / of the rail, left half, field coordinates

        void MakeWall()
        {
            Pt[] foot = Bends(WallFoot, poleL); railTop = Bends(StandTop, SeenX0);
            Pt a = foot[0], b = foot[1]; double k = (b.Y - a.Y) / (b.X - a.X), back = GameFront(W / 2 - 1), sum = GameFront(200) + 200; // side wall: y = sum - x
            double tx = (sum - a.Y + k * a.X) / (1 + k); Pt tip = new Pt(tx, sum - tx); foot[0] = tip;
            SortedSet<double> xs = new SortedSet<double>(); foreach (Pt p in foot) if (p.X < W / 2) xs.Add(p.X); foreach (Pt p in lineTop) if (p.X > tip.X && p.X < W / 2) xs.Add(p.X); foreach (Pt p in railTop) if (p.X > tip.X && p.X < W / 2 - 64) xs.Add(p.X);
            List<WallPoint> w = new List<WallPoint>(); w.Add(new WallPoint(sum - back, back, 0, 0, 0)); w.Add(new WallPoint(tip.X, tip.Y, 0, 0, 1));
            foreach (double x in xs) { double y = On(foot, x); w.Add(new WallPoint(x, y, On(lineTop, x) - y, On(railTop, x) - y, 2)); }
            int half = w.Count; Wall = new WallPoint[half * 2]; for (int i = 0; i < half; i++) { Wall[i] = w[i]; WallPoint m = w[i]; m.X = W - m.X; Wall[half * 2 - 1 - i] = m; }
            List<WallPoint> g = new List<WallPoint>(); double fy = H - poleFoot; xs.Clear(); xs.Add(SeenX0); xs.Add(sum - fy); xs.Add(tip.X); foreach (Pt p in lineTop) if (p.X > SeenX0 && p.X < tip.X) xs.Add(p.X);
            foreach (double x in xs) { double y = Math.Min(fy, sum - x); g.Add(new WallPoint(x, y, On(lineTop, x) - y, On(railTop, x) - y, 2)); }
            WingLeft = g.ToArray(); WingRight = new WallPoint[g.Count]; for (int i = 0; i < g.Count; i++) { WallPoint m = g[i]; m.X = W - m.X; WingRight[i] = m; }
        }
        static double On(Pt[] p, double x)
        {
            for (int i = 1; i < p.Length; i++) if (x <= p[i].X || i == p.Length - 1) return p[i - 1].Y + (p[i].Y - p[i - 1].Y) * (x - p[i - 1].X) / (p[i].X - p[i - 1].X);
            return p[0].Y;
        }

        // Turn a per-column row list (left half) into the straight lines it was drawn from. The artwork runs from one point of the 8-pixel tile grid to another and every
        // column shows the line rounded down. Pick the chain of grid points with the least misfit, every point costing as much as six columns that are off by one pixel.
        Pt[] Bends(int[] a, int x0)
        {
            int end = W / 2; while (a[end - 1] < 0) end--; int n = (end - x0) / 8 + 1; double[] cost = new double[n], v = new double[n]; int[] from = new int[n];
            for (int j = 0; j < n; j++) { int c = x0 + j * 8; v[j] = H - (c < end ? a[c] : a[c - 1]); cost[j] = j == 0 ? 0 : 1e9; }
            for (int j = 1; j < n; j++) for (int i = 0; i < j; i++)
                {
                    double k = (v[j] - v[i]) / (8.0 * (j - i)), e = cost[i] + 6; int l = x0 + i * 8;
                    for (int c = l; c < x0 + j * 8; c++) if (!NearPole(c)) { double d = v[i] + k * (c - l) - (H - a[c]); e += d < 0 ? -d : d > 1 ? d - 1 : 0; }
                    if (e < cost[j]) { cost[j] = e; from[j] = i; }
                }
            List<Pt> o = new List<Pt>(); for (int j = n - 1; ; j = from[j]) { o.Insert(0, new Pt(x0 + j * 8, v[j])); if (j == 0) return o.ToArray(); }
        }

        /// <summary>
        /// Stand a pixel of the outfield wall or stands up in space: field y and height (both in pixels) for picture point (x,row). The wall face is upright over its foot;
        /// the stands climb behind it one pixel of height per two of depth, which is the slope the cartridge itself uses for balls landing there (code at $CB23).
        /// Seen in the cartridge's own projection (row = 720 - y - height) the result is the original picture.
        /// </summary>
        public void Stand(int x, double row, out double fieldY, out double height)
        {
            x = Math.Max(SeenX0, Math.Min(SeenX1 - 1, x)); double up = WallFoot[x] - row, wall = WallFoot[x] - WallLine[x], y = H - WallFoot[x];
            if (up <= wall) { fieldY = y; height = up; return; }
            double d = (up - wall) / 1.5; fieldY = y + d; height = wall + d / 2;
        }
        /// <summary>
        /// Height of whatever lies under a ball at field point (x,y), the byte the cartridge keeps in the ball object at +$0B: 0 on the field, a 45 degree ramp up the outfield wall,
        /// stands beyond, 16 in the side stands. Like the cartridge it starts again at 0 more than 255 behind the wall, far outside the park.
        /// The first 16 pixels beyond the side line give 0, yet the cartridge already lets a ball land in the side stands there once it is lower than 16.
        /// </summary>
        public int GameHeight(int x, int y)
        {
            int d = y - GameWall(x), h = GameWallHeight(x); if (d >= 0) { d &= 255; return d < h ? d : h + (d - h) / 2; }
            d = GameFront(x) - y; return d > 16 ? 16 : 0;
        }

        /// <summary>Drawn height of the outfield wall (white line included) at a field x, in picture pixels.</summary>
        public int WallPixels(int x) { x = Math.Max(SeenX0, Math.Min(SeenX1 - 1, x)); return WallFoot[x] - WallLine[x]; }

        // ------------------------------------------------------------------ between innings

        public const int BetweenX = 256, BetweenRow = 184;

        /// <summary>
        /// The 256x240 screen between innings (phases 2 and 3) as palette entries: the same map seen from camera x 256, y 296 (picture rows 184-423) with the letter tiles
        /// switched in, and the box "AB H 2B 3B HR SO BB SB ER" written over the outfield grass; once the game is decided ($8E) "GAME OVER" on the batter's eye. Colours are the same field palette.
        /// </summary>
        public byte[] Between(byte[] ram)
        {
            byte[] big = new byte[W * H];
            for (int at = 0; at < tiles.Length; at++) { int r = at / TilesX * 8, c = at % TilesX * 8; if (r < BetweenRow - 8 || r >= BetweenRow + 240 || c < BetweenX || c >= BetweenX + 256) continue; int id = tiles[at]; if (id < FirstFixedTile) id = ram[RamDigits + id]; else if (id >= FlagTile && id < FlagTile + 4) id = FlagTile + (ram[1] >> 3 & 3); Raw(at, id, big, bank1Board); }
            Text(big, prg, AtBoxTop, 0); Text(big, prg, AtBoxEnd, 0); for (int i = 0; i < 4; i++) Text(big, prg, AtBoxMid, i * 32); Text(big, prg, AtBoxHead, 0); if (ram[0x8E] != 0) Text(big, prg, AtGameOver, 0);
            for (int t = 0; t < 2; t++)
            {
                int side = t * 16, addr = 0x2E25 + t * 32, name = prg[AtTeamTile + ram[0x116 + t]]; byte[] b = new byte[32]; int n = 0; b[n++] = (byte)addr; b[n++] = (byte)(addr >> 8); b[n++] = (byte)name; b[n++] = (byte)(name + 2); b[n++] = 0x1E;
                for (int i = 0; i < 9; i++) { int v = ram[0x660 + side + i], tens = v / 10; b[n++] = (byte)(tens != 0 ? tens : 0x1E); b[n++] = (byte)(v % 10); if (i == 0) b[n++] = 0x1E; }
                b[n] = 0xFF; Text(big, b, 0, 0);
            }
            byte[] s = new byte[256 * 240]; for (int y = 0; y < 240; y++) Buffer.BlockCopy(big, (BetweenRow + y) * W + BetweenX, s, y * 256, 256);
            return s;
        }
        // a string as the cartridge stores it: screen-memory address, tiles, FE = another address follows, FF = end
        void Text(byte[] big, byte[] d, int p, int add)
        {
            for (; ; )
            {
                int a = (d[p] | d[p + 1] << 8) + add; p += 2;
                for (; d[p] < 0xFE; p++, a++) { int r = (a >> 5 & 31) * 8, c = (a & 31) * 8; while (r < BetweenRow) r += 240; Raw((r / 8) * TilesX + (BetweenX + c) / 8, d[p], big, bank1Board); }
                if (d[p++] == 0xFF) return;
            }
        }
    }
}

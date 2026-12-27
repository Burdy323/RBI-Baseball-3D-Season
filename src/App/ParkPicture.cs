using System;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// A real ballpark for the console's own picture. The cartridge draws its park from a map of 96 x 90 tiles; this is another map of the same size, made here in the same manner: tiles of 8 x 8 pixels, each with grass and
    /// three colours of one of four palettes, seen from the same slope. It is laid over the console's picture where the console shows its own ballpark, tile by tile; everything else (figures, letters, the electronic scoreboard's
    /// digits, the table between innings) is still what the cartridge draws.
    /// Picture column = field x, picture row = 720 - field y - height, as in FieldMap.
    /// </summary>
    abstract class ParkPicture
    {
        protected const int W = FieldMap.W, H = FieldMap.H, TX = FieldMap.TilesX, TY = FieldMap.TilesY;
        /// <summary>The inks: grass, white, sky, the second colour of the crowd (red; also flags and signs), earth (track, brick), black, colour of the walls.</summary>
        protected const byte G = 0, Wh = 1, N = 2, R = 3, B = 4, K = 5, E = 6, X1 = 7, X2 = 8, X3 = 9, X4 = 10;       // X1-X4: four more for a park that needs them
        protected const byte Leave = 0xFF, Board = 0x80 | 2 << 2, Flags = 0x80 | 0 << 2, Own = 1;        // a line's entries above 15: the console's own pixel as it is, or in another palette. Own: always our picture, whatever the console shows there
        /// <summary>What a tile of each palette can show besides grass. Palette 0 is the crowd's, as in the cartridge; palette 2 the electronic board's.</summary>
        static readonly byte[][] Inks = { new byte[] { G, Wh, N, R }, new byte[] { G, Wh, E, B }, new byte[] { G, Wh, B, K }, new byte[] { G, Wh, E, N } };

        protected readonly Machine m; protected readonly CartGame game; protected readonly FieldMap old; protected readonly Grounds park; protected readonly byte[] art = new byte[W * H], zone = new byte[W * H], cellKind = new byte[TX * TY]; readonly int[] tile = new int[TX * TY]; readonly byte accent;
        /// <summary>The finished map: palette * 4 + colour.</summary>
        public readonly byte[] Pix = new byte[W * H];
        /// <summary>For the 8-bit 3D view: how far each pixel of the last picture stands out. Only valid while Shown.</summary>
        public readonly byte[] Raised = new byte[256 * 240]; public bool Shown; readonly byte[] line = new byte[256]; int camX, camRow; bool on, blink;
        const int Normal = 0x0EC50, Blink = 0x0EC56;        // the crowd's last colour in the cartridge's program: always, and in turns with black at a home run. Here only the people blink, not the flags, so both are the same and the bit above says which

        /// <summary>Hangs the park behind the console's figures. ground: the cartridge's own ballpark; inks: the console's numbers of the seven colours.</summary>
        protected ParkPicture(Machine machine, FieldMap ground, CartGame g, byte[] inks)
        {
            m = machine; game = g; old = ground; park = (Grounds)m.Park; accent = inks[R]; byte[] prg = m.Cart.Prg; for (int i = 0; i < 16; i++) prg[FieldMap.AtPalette + i] = inks[Inks[i >> 2][i & 3]]; for (int i = 7; i < inks.Length; i++) prg[FieldMap.AtPalette + Place[i]] = inks[i]; prg[Normal] = accent; prg[Blink] = (byte)(accent | 0x40); for (int i = 0; i < tile.Length; i++) tile[i] = old.TileOf(i);
        }
        /// <summary>To be called by the park's own constructor when it is ready to paint.</summary>
        protected void Open() { Ground(); Paint(); Score(true); Tiles(0, 0, TX, TY); m.Ppu.Scenery = Line; }
        /// <summary>Paints everything that does not change.</summary>
        protected abstract void Paint();
        /// <summary>Paints what changes during a game, if it has changed (first: in any case), and calls Tiles for that part of the map. Called for every picture of the console.</summary>
        protected virtual void Score(bool first) { }

        // ------------------------------------------------------------------ over the console's picture

        /// <summary>One line of the picture, 256 entries; null: leave the console's. Called by the picture unit when it begins the line.</summary>
        byte[] Line(int y)
        {
            if (y == 0) { int cx, cy; int st = m.Ram[0x22]; on = FieldMap.Camera(m, out cx, out cy) && (st == 0x0A || st == 2 || st == 3 || st == 0x10 || st == 0x11 || st == 0x0F) && cx >= 0 && cx <= W - 256 && cy <= 480; Shown = false; blink = m.Ram[0x303] == (accent | 0x40); if (on) { camX = cx; camRow = 480 - cy; Score(false); int hit = 0, all = 0; for (int ty = camRow + 7 >> 3; ty < camRow + 232 >> 3; ty += 2) for (int tx = camX + 7 >> 3; tx < camX + 248 >> 3; tx++) { all++; if (Same(tx, ty)) hit++; } on = Shown = hit * 100 > all * 55; } }
            if (!on) return null; int row = camRow + y, tr = row >> 3; if (row >= H) return null; for (int x = 0; x < 256; )
            {
                int wx = camX + x, tx = wx >> 3, n = Math.Min(8 - (wx & 7), 256 - x), at = tr * TX + tx, p = row * W + wx, q = y * 256 + x; byte kind = cellKind[at];
                if (kind > Own) for (int i = 0; i < n; i++) { line[x + i] = kind; Raised[q + i] = Diorama.Text; }
                else if (kind == Own || Same(tx, tr)) for (int i = 0; i < n; i++) { line[x + i] = blink && zone[p + i] == (byte)Z.Crowd && (Pix[p + i] == 3 || Pix[p + i] == 5 || Pix[p + i] > 12) ? (byte)2 : Pix[p + i]; Raised[q + i] = Height[zone[p + i]]; }
                else for (int i = 0; i < n; i++) { line[x + i] = Board; Raised[q + i] = Diorama.Text; }
                x += n;
            }
            return line;
        }
        /// <summary>Does the console show its own ballpark in this tile (and not a letter over it)?</summary>
        bool Same(int tx, int ty) { int at = ty * TX + tx; return at < tile.Length && m.Ppu.Vram[ty % 30 * 32 + (tx & 31) + (tx >> 5 & 1) * 1024] == tile[at]; }

        // ------------------------------------------------------------------ painting

        protected enum Z : byte { Flat, Wall, Top, Crowd, Side, Far, Pole }
        static readonly byte[] Height = { 0, 28, 32, 22, 24, Diorama.Text, 30 };
        protected void Dot(int x, int row, byte c, Z z) { if (x < 0 || x >= W || row < 0 || row >= H) return; art[row * W + x] = c; zone[row * W + x] = (byte)z; }
        protected void Fill(int x0, int row0, int x1, int row1, byte c, Z z) { for (int y = row0; y < row1; y++) for (int x = x0; x < x1; x++) Dot(x, y, c, z); }
        protected byte Fan(int x, int row) { return old.CrowdTile[(row & 7) * 8 + (x & 7)]; }         // 1, 2, 3 = white, navy, red: the cartridge's own pattern
        protected void People(int x, int row0, int row1) { for (int y = row0; y < row1; y++) Dot(x, y, Fan(x, y), Z.Crowd); }
        /// <summary>First row under the outfield wall.</summary>
        protected int Foot(double x) { return (int)Math.Round(H - park.Back(x)); }
        protected bool Sky(int x, int row) { return art[row * W + x] == N && zone[row * W + x] == (byte)Z.Far; }

        /// <summary>The ground, the infield and the stands along the foul lines are the cartridge's; the strip in front of the seats takes the colour of the walls.</summary>
        void Ground()
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int p = y * W + x; int e = old.Pix[p], c = e & 3; Zone z = (Zone)old.Zones[p]; byte v = G; Z k = Z.Flat;
                    if (z == Zone.Ground) v = c == 1 ? Wh : e == 10 ? B : G; else if (z == Zone.SideWall) { v = E; k = Z.Side; } else if (z == Zone.SideTop) { v = Wh; k = Z.Side; } else if (z == Zone.Dugout) { v = c == 1 ? Wh : N; k = Z.Side; } else if (y >= H - 240) { v = c == 0 ? Fan(x, y) : (byte)c; k = Z.Crowd; } else { v = N; k = Z.Far; }
                    art[p] = v; zone[p] = (byte)k;
                }
        }

        // ------------------------------------------------------------------ writing

        protected static readonly string[] Big = { ".###.#...##...##...##...##...#.###.", "..#...##....#....#....#....#...###.", ".###.#...#....#...#...#...#...#####", "####.....#....#.###.....#....#####.", "...#...##..#.#.#..#.#####...#....#.", "######....####.....#....##...#.###.", ".###.#....#....####.#...##...#.###.", "#####....#...#...#...#....#....#...", ".###.#...##...#.###.#...##...#.###.", ".###.#...##...#.####....#....#.###." };
        protected const string Letters = "0123456789ABCDEFGHIKLMNOPRSTUVWXY-"; protected static readonly string[] Small = { "####.##.##.####", ".#.##..#..#.###", "###..#####..###", "###..#.##..####", "#.##.####..#..#", "####..###..####", "####..####.####", "###..#..#.#..#.", "####.#####.####", "####.####..####", ".#.#.#####.##.#", "##.#.###.#.###.", ".###..#..#...##", "##.#.##.##.###.", "####..##.#..###", "####..##.#..#..", ".###..#.##.#.##", "#.##.#####.##.#", "###.#..#..#.###", "#.##.###.#.##.#", "#..#..#..#..###", "#.########.##.#", "##.#.##.##.##.#", ".#.#.##.##.#.#.", "##.#.###.#..#..", "##.#.###.#.##.#", ".###...#...###.", "###.#..#..#..#.", "#.##.##.##.####", "#.##.##.##.#.#.", "#.##.########.#", "#.##.#.#.#.##.#", "#.##.#.#..#..#.", "......###......" };
        /// <summary>A number of digits 5 x 7, standing on the wall, every digit a little higher than the last where the wall runs away from us.</summary>
        protected void Number(string s, int x, int up) { foreach (char c in s) { int row = Foot(x + 2.5) - up - 7; for (int y = 0; y < 7; y++) for (int i = 0; i < 5; i++) if (Big[c - '0'][y * 5 + i] == '#' && art[(row + y) * W + x + i] == E) Dot(x + i, row + y, Wh, Z.Wall); x += 6; } }
        protected void Letter(char c, int x, int up, byte ink) { int k = Letters.IndexOf(c); if (k < 0) return; string g = Small[k]; int row = Foot(x + 1.5) - up - 5; for (int y = 0; y < 5; y++) for (int i = 0; i < 3; i++) if (y * 3 + i < g.Length && g[y * 3 + i] == '#') Dot(x + i, row + y, ink, Z.Wall); }

        // ------------------------------------------------------------------ into tiles

        /// <summary>Where each ink stands among the console's sixteen background colours. The console itself could show only three of them besides grass in one tile of 8 x 8; that made specks of wrong colours along walls and stands, so here every pixel has its own.</summary>
        static readonly byte[] Place = { 0, 0 << 2 | 1, 0 << 2 | 2, 0 << 2 | 3, 1 << 2 | 3, 2 << 2 | 3, 1 << 2 | 2, 1 << 2 | 1, 3 << 2 | 1, 3 << 2 | 2, 3 << 2 | 3 };
        protected void Tiles(int tx0, int ty0, int tx1, int ty1) { for (int y = Math.Max(0, ty0) * 8; y < Math.Min(TY, ty1) * 8; y++) for (int x = tx0 * 8; x < tx1 * 8; x++) Pix[y * W + x] = Place[art[y * W + x]]; }
    }
}

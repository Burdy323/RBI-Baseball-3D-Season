using System;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// Takes the live background of the console apart. Call Update once after every Machine.RunFrame: it then describes the picture that was just finished,
    /// without sprites. All rectangles are pixels of the 256x240 picture (x right, y down), all of them multiples of 8 except the edges of the three windows.
    /// Pixels are background palette entries 0-15 (the same numbers as Ppu.Under); turn them into colours with Bgra or with Pal. Nothing here holds
    /// graphics: tiles, colours and the empty playing field are read from the cartridge while it runs.
    /// </summary>
    public sealed class BatView
    {
        public enum Scene { Dark, Batting, Board, Field, Other }

        public sealed class Layer
        {
            public readonly string Name; public int X, Y, W, H; public bool Shown;
            public byte[] Px = new byte[0];      // W*H palette entries
            public int Stamp;                    // goes up whenever place, size, visibility or pixels change (not for colour changes: see PalStamp)
            readonly bool text; public bool Text { get { return text; } }
            internal Layer(string n, bool t, int x, int y, int w, int h) { Name = n; text = t; X = x; Y = y; W = w; H = h; }
            internal Layer(string n, bool t) { Name = n; text = t; }
        }

        // scenery of the batting view, with nothing written on it
        public readonly Layer Centre = new Layer("centre", false, 72, 0, 112, 232), Left = new Layer("left", false, 0, 0, 70, 184), Right = new Layer("right", false, 186, 0, 70, 184);
        /// <summary>The black mask around the three windows, as a 256x240 picture: entry 0 where the mask is, 255 where a window looks through.</summary>
        public readonly Layer Mask = new Layer("mask", false, 0, 0, 256, 240);
        // boxes of the batting view; they stand on the side of the team at bat (Score, Count, Batter) or on the other side (Pitcher)
        public readonly Layer Score = new Layer("score", true), Count = new Layer("count", true), Batter = new Layer("batter", true), Pitcher = new Layer("pitcher", true);
        // pop-ups of the batting view. Call: STRIKE, BALL, OUT, WALK, BEANBALL, TIME. Hitters and Relief: the substitution menus, 11 tiles wide and 5 to 13 tiles high,
        // over the score and count boxes of the same side. The visitors' menu opens on the left and the home team's on the right, whichever of the two it is.
        public readonly Layer Call = new Layer("call", true), Speed = new Layer("speed", true), Hitters = new Layer("hitters", true), Relief = new Layer("relief", true);
        /// <summary>Anything written on the batting view that no other box covers. Never used by the cartridge as far as we have seen; here so that Compose is exact by construction.</summary>
        public readonly Layer Extra = new Layer("extra", true);
        // the scoreboard scene between innings and at the end of the game. Lines: clock and line score; Screen: black, at the end GAME OVER; Totals: the box with both teams' numbers
        public readonly Layer Board = new Layer("board", false, 0, 0, 256, 240), Lines = new Layer("lines", true, 64, 40, 128, 48), Screen = new Layer("screen", true, 96, 88, 64, 32), Totals = new Layer("totals", true, 32, 168, 192, 48);

        public readonly Layer[] All, Batting, Scoreboard;
        public Scene Now { get { return now; } } Scene now = Scene.Dark;
        /// <summary>The 16 background palette entries (NES colours 0-63), entry 0 repeated in 4, 8 and 12 as the console shows it.</summary>
        public readonly byte[] Pal = new byte[16]; public int PalStamp;
        /// <summary>True when the visiting team bats: score, count and batter stand on the left.</summary>
        public bool AwayBats { get { return awayBats; } } bool awayBats = true;
        /// <summary>
        /// True for the first picture after dark ones. After a play the cartridge switches the picture on part-way down, so for this one frame the console shows
        /// a displaced picture; the layers already hold the proper one.
        /// </summary>
        public bool JustLit { get { return justLit; } } bool justLit;

        readonly Machine nes; readonly Ppu ppu; readonly byte[] seen = new byte[1024], pic = new byte[256 * 240], empty = new byte[256 * 240], work = new byte[256 * 240]; readonly int[] bank = new int[4]; bool have, haveEmpty; int emptyBank = -1;

        const int EmptyMap = 0x1000;        // cartridge program offset of the 32x30 tile map of the empty batting view (copied to $2000 at B7C2)
        const int BoardScroll = 0x06E0;     // scroll of the scoreboard scene: second name table, tile row 23 at the top

        public BatView(Machine m)
        {
            nes = m; ppu = m.Ppu; Batting = new Layer[] { Mask, Centre, Left, Right, Score, Count, Batter, Pitcher, Speed, Call, Extra, Hitters, Relief }; Scoreboard = new Layer[] { Board, Screen, Lines, Totals };
            All = new Layer[Batting.Length + Scoreboard.Length]; Batting.CopyTo(All, 0); Scoreboard.CopyTo(All, Batting.Length);
        }

        /// <summary>Layers of the scene now on screen, back to front. Empty for the field view, which carries no text.</summary>
        public Layer[] Current { get { return now == Scene.Batting ? Batting : now == Scene.Board ? Scoreboard : none; } } static readonly Layer[] none = new Layer[0];

        /// <summary>Look at the finished frame. Returns true when any layer or the palette changed.</summary>
        public bool Update()
        {
            bool pal = false; for (int i = 0; i < 16; i++) { byte c = ppu.Pal[(i & 3) == 0 ? 0 : i]; if (Pal[i] != c) { Pal[i] = c; pal = true; } } if (pal) PalStamp++;
            Scene s = Look(); justLit = now == Scene.Dark && s != Scene.Dark; if (s != Scene.Batting && s != Scene.Board) { bool ch = s != now; now = s; if (ch) { foreach (Layer l in All) Hide(l); have = false; } return ch || pal; }
            int nt = s == Scene.Board ? 1 : 0, table = (ppu.Ctrl & 0x10) != 0 ? 4 : 0; bool same = have && s == now;
            if (same) { for (int i = 0; i < 4; i++) if (bank[i] != nes.Cart.ChrMap[table + i]) { same = false; break; } }
            if (same) { byte[] v = ppu.Vram; int o = nt * 1024; for (int i = 0; i < 1024; i++) if (seen[i] != v[o + i]) { same = false; break; } }
            if (same) return pal;
            if (s != now) foreach (Layer l in All) Hide(l);
            now = s; have = true; for (int i = 0; i < 4; i++) bank[i] = nes.Cart.ChrMap[table + i]; Buffer.BlockCopy(ppu.Vram, nt * 1024, seen, 0, 1024);
            if (s == Scene.Batting) SplitBatting(); else SplitBoard(); return true;
        }

        Scene Look()
        {
            if ((ppu.Mask & 8) == 0) return Scene.Dark; if (nes.Ram[0x21] < 0x10 && nes.Ram[0x21] != 7 /* the demo game */) return Scene.Other; int scroll = ppu.T & 0x7FFF | (ppu.Ctrl & 3) << 10;
            if (scroll == BoardScroll && ppu.FineX == 0 && ppu.Vram[0x400 + 14 * 32 + 4] == 0x84 && ppu.Vram[0x400 + 19 * 32 + 27] == 0x87) return Scene.Board;      // corners of the totals box
            if (scroll == 0 && ppu.FineX == 0) { bool ok = true; for (int i = 0; i < 9 * 32; i++) if (ppu.Vram[i] != nes.Cart.Prg[EmptyMap + i]) { ok = false; break; } if (ok) return Scene.Batting; }
            return nes.Ram[0x22] == 0x13 ? Scene.Other : Scene.Field;      // 0x13: the newspaper after a decided game
        }

        void Tile(byte[] dst, int cx, int cy, int tile, int attr)
        {
            byte[] chr = nes.Cart.Chr; int a = bank[tile >> 6] + (tile & 63) * 16, o = cy * 2048 + cx * 8, hi = attr << 2;
            for (int y = 0; y < 8; y++, o += 256) { int l = chr[a + y], h = chr[a + y + 8]; for (int x = 0; x < 8; x++) { int c = l >> (7 - x) & 1 | (h >> (7 - x) & 1) << 1; dst[o + x] = (byte)(c == 0 ? 0 : c | hi); } }
        }

        static int Attr(byte[] nt, int cx, int cy) { return nt[960 + (cy >> 2) * 8 + (cx >> 2)] >> ((cy & 2) * 2 + (cx & 2)) & 3; }

        bool Written(int cx, int cy) { return seen[cy * 32 + cx] != nes.Cart.Prg[EmptyMap + cy * 32 + cx]; }

        void SplitBatting()
        {
            // the empty view is redrawn only when the tile bank changes; its tiles all use colour group 0
            if (!haveEmpty || emptyBank != bank[0]) { for (int y = 0; y < 30; y++) for (int x = 0; x < 32; x++) Tile(empty, x, y, nes.Cart.Prg[EmptyMap + y * 32 + x], 0); haveEmpty = true; emptyBank = bank[0]; }
            for (int y = 0; y < 30; y++) for (int x = 0; x < 32; x++) Tile(pic, x, y, seen[y * 32 + x], Attr(seen, x, y));
            Cut(Centre, empty, 72, 0, 112, 232); Cut(Left, empty, 0, 0, 70, 184); Cut(Right, empty, 186, 0, 70, 184);
            for (int y = 0; y < 240; y++) for (int x = 0; x < 256; x++) work[y * 256 + x] = (byte)(x >= 72 && x < 184 && y < 232 || y < 184 && (x < 70 || x >= 186) ? 255 : 0); Cut(Mask, work, 0, 0, 256, 240);
            // which side the batting team's boxes stand on: the four tiles of "Top"/"Bot" or, when a menu hides them, the line over the batter's name
            awayBats = Written(1, 23); int b = awayBats ? 0 : 192, p = awayBats ? 192 : 0;
            Box(Score, b + 16, 112, 32, 24); Box(Count, b + 16, 144, 32, 24); Box(Batter, b + (awayBats ? 8 : 0), 184, 56, 40); Box(Pitcher, p + (awayBats ? 0 : 8), 192, 56, 24);
            Tight(Speed, 14, 12, 5, 1); Tight(Call, 12, 14, 8, 1); Menu(Hitters, awayBats ? 1 : 20); Menu(Relief, awayBats ? 20 : 1);       // the visitors' menu opens on the left, the home team's on the right
            // whatever is left
            int x0 = 99, y0 = 99, x1 = -1, y1 = -1; for (int y = 0; y < 30; y++) for (int x = 0; x < 32; x++) if (Written(x, y) && !Covered(x * 8, y * 8)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            if (x1 < 0) Hide(Extra); else Cut(Extra, pic, x0 * 8, y0 * 8, (x1 - x0 + 1) * 8, (y1 - y0 + 1) * 8);
        }

        void SplitBoard()
        {
            for (int y = 0; y < 30; y++) { int r = (y + 23) % 30; for (int x = 0; x < 32; x++) Tile(pic, x, y, seen[r * 32 + x], Attr(seen, x, r)); }
            Cut(Board, pic, 0, 0, 256, 240); Cut(Lines, pic, Lines.X, Lines.Y, Lines.W, Lines.H); Cut(Screen, pic, Screen.X, Screen.Y, Screen.W, Screen.H); Cut(Totals, pic, Totals.X, Totals.Y, Totals.W, Totals.H);
        }

        bool Covered(int x, int y) { for (int i = 4; i < Batting.Length; i++) { Layer l = Batting[i]; if (l != Extra && l.Shown && x >= l.X && x < l.X + l.W && y >= l.Y && y < l.Y + l.H) return true; } return false; }

        void Box(Layer l, int x, int y, int w, int h) { bool any = false; for (int cy = y / 8; cy < (y + h) / 8 && !any; cy++) for (int cx = x / 8; cx < (x + w) / 8; cx++) if (Written(cx, cy)) { any = true; break; } if (any) Cut(l, pic, x, y, w, h); else Hide(l); }

        /// <summary>The written part of a stretch of tiles.</summary>
        void Tight(Layer l, int cx, int cy, int w, int h)
        {
            int x0 = 99, x1 = -1; for (int x = cx; x < cx + w; x++) for (int y = cy; y < cy + h; y++) if (Written(x, y)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); }
            if (x1 < 0) Hide(l); else Cut(l, pic, x0 * 8, cy * 8, (x1 - x0 + 1) * 8, h * 8);
        }

        /// <summary>A substitution menu: a frame 11 tiles wide whose corner is tile 5C at row 10; its height follows from the lower left corner 5D.</summary>
        void Menu(Layer l, int cx)
        {
            int end = -1; if (seen[10 * 32 + cx] == 0x5C) for (int y = 11; y < 24; y++) if (seen[y * 32 + cx] == 0x5D) { end = y; break; }
            if (end < 0) Hide(l); else Cut(l, pic, cx * 8, 80, 88, (end - 9) * 8);
        }

        static void Hide(Layer l) { if (l.Shown) { l.Shown = false; l.Stamp++; } }

        static void Cut(Layer l, byte[] src, int x, int y, int w, int h)
        {
            bool ch = !l.Shown || l.X != x || l.Y != y || l.W != w || l.H != h || l.Px.Length != w * h; if (l.Px.Length != w * h) l.Px = new byte[w * h]; l.X = x; l.Y = y; l.W = w; l.H = h; l.Shown = true;
            for (int r = 0; r < h; r++) { int s = (y + r) * 256 + x, d = r * w; if (!ch) for (int i = 0; i < w; i++) if (l.Px[d + i] != src[s + i]) { ch = true; break; } if (ch) Buffer.BlockCopy(src, s, l.Px, d, w); }
            if (ch) l.Stamp++;
        }

        /// <summary>Put the layers of the current scene back together as a 256x240 picture of palette entries. False when the scene is not one of ours.</summary>
        public bool Compose(byte[] dst)
        {
            Layer[] ls = Current; if (ls.Length == 0) return false;
            foreach (Layer l in ls) if (l.Shown) for (int y = 0; y < l.H; y++) for (int x = 0; x < l.W; x++) { byte c = l.Px[y * l.W + x]; if (c != 255) dst[(l.Y + y) * 256 + l.X + x] = c; } return true;
        }

        /// <summary>Colours of a layer as 0xAARRGGBB, ready for a texture. Entry 255 becomes fully transparent.</summary>
        public void Bgra(Layer l, int[] dst) { for (int i = 0; i < l.Px.Length; i++) dst[i] = l.Px[i] == 255 ? 0 : Ppu.Rgb[Pal[l.Px[i]] & 63] | unchecked((int)0xFF000000); }
    }
}

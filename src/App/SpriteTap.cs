using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>What a figure is. Field-view types 1-4 are Runner, 5-13 are Fielder; the batting view has its own pitcher, catcher and batter.</summary>
    public enum SpriteKind { Ball, BallShadow, Impact, Batter, Runner, Pitcher, Catcher, Fielder, Umpire, Word, Diamond, Fireworks, Other }

    /// <summary>One 8x8 tile of a figure. The tile's top-left pixel is at screen column SX + DX, screen row SY - DY.</summary>
    public struct Piece
    {
        public int Chr;                 // byte offset of the 16-byte tile in Cart.Chr
        public byte Tile;               // the cartridge's tile number (sprite pattern table)
        public bool FlipX, FlipY;
        public bool Behind;             // OAM attribute bit 5 (never set by the in-game routines)
        public int DX, DY;              // pixels from the figure's anchor: x right, y up
        public int Pal;                 // sprite palette 0-3
    }

    /// <summary>
    /// A figure's picture, cropped to its non-transparent pixels. Immutable and cached: figures that look alike share one instance.
    /// The picture's top-left pixel is at screen column SX - AnchorX, screen row SY - AnchorY.
    /// </summary>
    public sealed class Picture
    {
        public Piece[] Pieces;          // in OAM order: the first piece wins where two overlap
        public int Width, Height, AnchorX, AnchorY;
        public byte[] Pix;              // row by row from the top; 0 transparent, else 1 + palette * 4 + colour index (1-3)
        public ulong Key;               // same pixels and same anchor give the same key; does not depend on the palettes' colours
        public int PalMask;             // bit n set when sprite palette n is used
    }

    public sealed class Figure
    {
        public SpriteKind Kind;
        public int Obj;                 // RAM address of the object (0x400-0x57F), -1 when there is none
        public int Sub;                 // the one umpire object draws six figures: 0-5; otherwise 0
        public int Type, State;         // object bytes 0 and 1 when it was drawn; -1 when there is no object
        public bool Field;              // true: field view, X/Y are field pixels; false: batting view, X/Y are screen pixels
        public bool Fixed;              // lettering, base diamond and fireworks: placed on the screen, not in the world
        public double X, Y, H;          // Position with fractions.
                                        // Field view: X, Y = point on the ground (y grows toward the outfield). H = height above the ground: of the ball;
                                        // for the ball's shadow the height of the surface it lies on (0 grass, more on the outfield wall and in the stands).
                                        // (From 128 up the routine's 8-bit sums can put the shadow elsewhere or leave it out: SY and OnScreen say what it did.)
                                        // Batting view: X, Y = where it is on the screen (y grows downward). Ball: Y is the ball itself, H = how many
                                        // pixels further down its shadow lies; the shadow figure's own Y is the ground point (its H is 0).
        public int SX, SY;              // screen column and row of the anchor; may lie outside 0-255 / 0-239
        public bool OnScreen;           // false: the cartridge clipped the whole figure because it is outside the 2D picture
        public int Slot;                // OAM slot of the first piece it drew (0 = in front of everything), -1 when nothing was drawn
        public Picture Pic;             // what the figure is meant to look like: tiles taken from the CHR banks in force when it was drawn
        public Picture Raw;             // what the 2D picture really showed. Same object as Pic, except for the rare frames in which the
                                        // cartridge had already switched a CHR bank away and the television showed scrambled tiles.
        public Piece[] Pieces { get { return Pic.Pieces; } }
        // Working data: dy, tile, attribute, dx per piece as the cartridge has them, and the OAM slot the routine started at.
        internal int[] raw; internal int off, n, start, banks, lift, camX, camY; internal bool mirrored, cut;
        internal Figure Clone() { return (Figure)MemberwiseClone(); }
    }

    /// <summary>
    /// Listens to the cartridge's sprite routines and gives, for the frame now in Ppu.Frame, every figure they drew or clipped.
    /// Use: tap = new SpriteTap(machine) (after CartGame, whose hooks it keeps and calls), then read Shown after each RunFrame.
    /// </summary>
    public sealed class SpriteTap
    {
        // PRG offsets of the hooked instructions.
        const int Clear = 0x0F14C, FieldDraw = 0x0C5D1, BatDraw = 0x0B812, BatDrawMirrored = 0x0B856,
                  WordDraw = 0x0E2C7, DiamondDraw = 0x0E3D8, FireDraw = 0x0E4EF, Latch = 0x0F082;
        const int DiamondTable = 0x9767, FireBank = 0x24, PlayerBank = 0x2E;
        static readonly int[] HookAt = { Clear, FieldDraw, BatDraw, BatDrawMirrored, WordDraw, DiamondDraw, FireDraw, Latch };

        readonly Machine m; readonly byte[] ram; Action<int> next; bool attached;
        readonly List<Figure> build = new List<Figure>();
        readonly Dictionary<ulong, Picture> cache = new Dictionary<ulong, Picture>();
        readonly byte[] sim = new byte[256]; readonly int[] own = new int[8];
        static readonly Figure[] None = new Figure[0];

        /// <summary>False: the hooks return at once and Shown keeps its last value. When switched on again the first pictures may be made of single tiles
        /// (SpriteKind.Other) until the cartridge draws and shows its figures anew: normally one frame, up to four seen. Leaving it on costs about 0.01 ms per frame.</summary>
        public bool Enabled { get { return on; } set { if (value && !on) Reset(); on = value; } }
        /// <summary>The figures of the frame that Ppu.Frame shows, front to back. A new array is made for every new picture and never changed later.</summary>
        public Figure[] Shown = None;
        /// <summary>Which view Shown belongs to: 0 nothing drawn, 1 batting view, 2 field view. Use this, not RAM $22, which changes some frames before the picture does.</summary>
        public int View;
        /// <summary>Sprite palettes of that frame as NES colour numbers: Colours[palette * 4 + index]. Index 0 is transparent.</summary>
        public readonly byte[] Colours = new byte[16];
        /// <summary>Field view: the camera the figures of this picture were drawn with: SX = floor(X) - CamX, row of the ground point = 240 - (floor(Y) - CamY).</summary>
        public int CamX, CamY;
        /// <summary>Field view: the camera of the background in the same picture. While the camera moves it is one step (0-3 pixels, rarely up to 14) ahead of
        /// CamX / CamY: the cartridge draws its figures first and scrolls afterwards. Equal when the camera stands still.</summary>
        public int BackX, BackY;
        /// <summary>Object-attribute copies so far; unchanged after RunFrame means the cartridge showed the same sprites again.</summary>
        public int Updates;
        /// <summary>Diagnostics: OAM entries that no hooked routine explains (they are returned as SpriteKind.Other), and predicted entries that were missing.</summary>
        public int Unexplained, Missing;
        /// <summary>How often the list was thrown away because it did not belong to the machine's state (LoadState without Reset, Machine.Reset).</summary>
        public int Resyncs;
        bool on = true, whole;          // whole: build holds everything that is in the sprite shadow $0200-$02FF
        long clock;                     // Machine.Cycles at the last hook; it only runs backwards when a state was loaded

        /// <summary>Attaches itself. May be created in the middle of a game; the first picture is then made of single tiles.</summary>
        public SpriteTap(Machine machine) { m = machine; ram = m.Ram; Attach(); Reset(); }

        public void Attach()
        {
            if (attached) return; attached = true;
            foreach (int h in HookAt) m.Hooks[h] = 1;
            next = m.OnExec; m.OnExec = OnExec;
        }

        /// <summary>Forget everything seen so far and describe the sprites now in the PPU tile by tile; call after Machine.LoadState or Machine.Reset.
        /// (Forgetting to call it is repaired by the next hook or picture; in rare cases Shown is out of date for one frame.)</summary>
        public void Reset() { Forget(); Loose((m.Ppu.Ctrl & 8) << 9); Buffer.BlockCopy(m.Ppu.Pal, 16, Colours, 0, 16); }

        void Forget() { build.Clear(); whole = false; clock = m.Cycles; }

        /// <summary>True when the PPU drew sprites in the frame that just finished.</summary>
        public bool Visible { get { return (m.Ppu.Mask & 0x10) != 0; } }

        /// <summary>RGB (0xRRGGBB) of a Picture.Pix value, 1-15.</summary>
        public int Rgb(int pix) { return Ppu.Rgb[Colours[(pix - 1) & 15] & 63]; }

        void OnExec(int o)
        {
            if (on)
            {
                if (m.Cycles < clock) { Reset(); Resyncs++; } clock = m.Cycles;
                switch (o)
                {
                    case Clear: build.Clear(); whole = true; break;
                    case FieldDraw: AddField(); break;
                    case BatDraw: AddBatting(false); break;
                    case BatDrawMirrored: AddBatting(true); break;
                    case WordDraw: AddWord(); break;
                    case DiamondDraw: AddDiamond(); break;
                    case FireDraw: AddFireworks(); break;
                    case Latch: Take(); break;
                }
            }
            if (next != null) next(o);
        }

        int Word(int zp) { return ram[zp] | ram[zp + 1] << 8; }
        static int S8(int v) { return (sbyte)v; }

        Figure New(SpriteKind k, bool field, int pieces)
        {
            Figure f = new Figure(); f.Kind = k; f.Field = field; f.Obj = Word(0x36) & 0x7FF; f.Type = ram[f.Obj]; f.State = ram[f.Obj + 1]; f.start = ram[0x35] >> 2; f.n = pieces;
            // While fireworks burn their tiles replace the bank of tiles 80-BF, which off-screen players still use: give those their own bank back.
            f.banks = ram[0x1B] | ram[0x1C] << 8 | (ram[0x1D] == FireBank && k != SpriteKind.Fireworks ? PlayerBank : ram[0x1D]) << 16 | ram[0x1E] << 24; return f;
        }

        // The descriptor at ($38): a count, then dy, tile, attribute, dx for each piece.
        int[] Descriptor(out int n)
        {
            int p = Word(0x38); n = m.Read(p); if (n > 64) n = 64; int[] r = new int[n * 4];
            for (int i = 0; i < r.Length; i++) r[i] = m.Read(p + 1 + i);
            return r;
        }

        void AddField()
        {
            int n; int[] r = Descriptor(out n); if (n == 0) return; int t = ram[Word(0x36) & 0x7FF];
            Figure f = New(t == 0 ? (r[1] == 0x89 ? SpriteKind.BallShadow : SpriteKind.Ball) : t <= 4 ? SpriteKind.Runner : t <= 13 ? SpriteKind.Fielder : t == 14 ? SpriteKind.Umpire : t == 15 ? SpriteKind.Impact : SpriteKind.Other, true, n);
            f.raw = r; int o = f.Obj;
            int y = ram[o + 2] | ram[o + 3] << 8, x = ram[o + 4] | ram[o + 5] << 8;
            f.camY = ram[0x12C] | ram[0x12D] << 8; f.camX = ram[0x12E] | ram[0x12F] << 8; int ry = (short)(y - f.camY), rx = (short)(x - f.camX);
            f.X = x; f.Y = y; f.SX = rx; f.SY = 240 - ry;
            if (t == 14) f.Sub = ram[0x2F];
            else if (t < 14) { f.X += ram[o + 7] / 256.0; f.Y += ram[o + 6] / 256.0; }      // (the impact star keeps a timer in [6])
            if (t == 0)
            {
                // The ball is drawn with its height added to y; the shadow with the height [0B] of the surface below it (piece 0's dy).
                if (f.Kind == SpriteKind.Ball) { int h = ram[o + 9] | ram[o + 10] << 8; f.H = h + ram[o + 8] / 256.0; f.Y -= h; }
                else { f.H = r[0]; f.lift = Lift(ry, rx, r[0], out f.cut); f.SY -= f.lift; r[0] = 0; }
            }
            build.Add(f);
        }

        // The shadow's surface height as the routine really applies it. The height is a number from 0 to 255, but near the edges of the picture the routine
        // takes 128 and more for a negative one, and elsewhere it adds without a carry: high up in the stands the shadow can then vanish or turn up lower down.
        static int Lift(int r, int c, int h, out bool cut)
        {
            cut = false; if (Inside(r, c)) return (r + 4 + h & 255) - r - 4;
            int y = r + 4 + S8(h); if (y >= 0 && y < 0xE8) return S8(h); cut = true; return h;
        }

        // Well inside the picture: the routine then leaves out all its tests.
        static bool Inside(int r, int c) { return r >= 0x10 && r < 0xE0 && c >= 0x10 && c < 0xF0; }

        void AddBatting(bool mirrored)
        {
            int n; int[] r = Descriptor(out n); if (n == 0) return; int t = ram[Word(0x36) & 0x7FF];
            SpriteKind k = t == 0 ? SpriteKind.Ball : t == 1 ? SpriteKind.Batter : t <= 4 ? SpriteKind.Runner : t == 5 ? SpriteKind.Pitcher : t == 6 ? SpriteKind.Catcher : t == 7 ? SpriteKind.Impact : SpriteKind.Other;
            Figure f = New(k, false, n); f.raw = r; f.mirrored = mirrored; int o = f.Obj; f.SY = ram[o + 2]; f.SX = ram[o + 4];
            f.Y = f.SY; f.X = f.SX; if (t == 0) { f.Y += ram[o + 3] / 256.0; f.X += ram[o + 5] / 256.0; }     // the others move in whole pixels; [3] and [5] are leftovers
            if (t != 0 || n != 2) { build.Add(f); return; }
            // One descriptor holds the ball and, [0B] pixels lower, its shadow: two figures. The sideways flutter goes into the position.
            Figure s = New(SpriteKind.BallShadow, false, 1); s.start = f.start + 1; s.raw = r; s.off = 1; f.n = 1;
            int bx = S8(r[3]), by = S8(r[0]), sx = S8(r[7]), sy = S8(r[4]); s.SX = f.SX + sx; s.SY = f.SY + sy; s.X = f.X + sx; s.Y = f.Y + sy;
            f.SX += bx; f.X += bx; f.SY += by; f.Y += by; f.H = ram[o + 11]; r[3] = r[0] = r[7] = r[4] = 0;
            build.Add(f); build.Add(s);
        }

        void AddWord()
        {
            int p = Word(0x23), x = m.Read(p), n = 0; while (n < 32 && m.Read(p + 1 + n) != 0xFF) n++;
            int[] r = new int[n * 4]; for (int i = 0; i < n; i++) { r[i * 4] = 0x68; r[i * 4 + 1] = m.Read(p + 1 + i); r[i * 4 + 2] = 2; r[i * 4 + 3] = x + i * 8 & 255; }
            AddFixed(SpriteKind.Word, r, 128, 0x69, 0, 0);
        }

        void AddDiamond()
        {
            int n = m.Read(DiamondTable); int[] r = new int[n * 4];
            for (int i = 0; i < r.Length; i++) r[i] = m.Read(DiamondTable + 1 + i);
            for (int i = 0; i < n; i++) r[i * 4 + 1] = r[i * 4 + 1] + ram[0x3C + i] & 255;      // the lit variant of each piece is the next tile
            AddFixed(SpriteKind.Diamond, r, 128, 224, 0, 0);
        }

        void AddFireworks()
        {
            int p = Word(0x23), n = m.Read(p); int[] r = new int[n * 4]; for (int i = 0; i < r.Length; i++) r[i] = m.Read(p + 1 + i);
            AddFixed(SpriteKind.Fireworks, r, ram[0x26], ram[0x25], ram[0x25], ram[0x26]);
        }

        // Pieces are kept with their absolute OAM y and x here.
        void AddFixed(SpriteKind k, int[] r, int sx, int sy, int addY, int addX)
        {
            for (int i = 0; i < r.Length; i += 4) { r[i] = r[i] + addY & 255; r[i + 3] = r[i + 3] + addX & 255; }
            Figure f = New(k, true, r.Length / 4); f.Fixed = true; f.raw = r; f.SX = sx; f.SY = sy; f.X = sx; f.Y = sy; build.Add(f);
        }

        // OAM y and x of one raw piece exactly as the routine works them out; false when it leaves the piece out.
        static bool Place(Figure f, int i, out int oy, out int ox)
        {
            i += f.off; int dy = f.raw[i * 4], dx = f.raw[i * 4 + 3];
            if (f.Fixed) { oy = dy; ox = dx; return true; }
            if (!f.Field)
            {
                if (f.mirrored) { oy = f.SY + dy - 4 & 255; ox = f.SX - dx - 4 & 255; } else { oy = f.SY + dy - 5 & 255; ox = f.SX + dx - 4 & 255; }
                return true;
            }
            int r = 240 - f.SY - f.lift, c = f.SX, y = r + 4 + f.lift + S8(dy), x = c - 4 + S8(dx); oy = 240 - y & 255; ox = x & 255;
            if (f.cut || r < -16 || r > 255 || c < -16 || c > 0x10F) return false;
            if (Inside(r, c)) return true;
            return y >= 0 && y < 0xE8 && x >= 0 && x < 0xF8;
        }

        /// <summary>True when the cartridge put this piece into OAM (it leaves out pieces that would cross the edge of the 2D picture).</summary>
        public static bool Drawn(Figure f, int piece) { int y, x; return Place(f, piece, out y, out x) && y < 0xEF; }

        // Runs inside the vertical-blank handler, right after it copied $0200-$02FF to the PPU and set the CHR banks for the coming frame.
        void Take()
        {
            Updates++; int[] map = m.Cart.ChrMap; int table = (ram[3] & 8) << 9; byte[] oam = m.Ppu.Oam;
            for (int i = 0; i < 256; i += 4) sim[i] = 0xEF;
            Figure[] list = new Figure[build.Count]; build.CopyTo(list); int view = list.Length == 0 ? 0 : list[0].Field ? 2 : 1;
            for (int j = 0; j < list.Length; j++)
            {
                Figure f = list[j]; if (f.Pic != null) list[j] = f = f.Clone();             // the same shadow copied again
                f.OnScreen = false; int k = 0;
                for (int i = 0; i < f.n; i++)
                {
                    int oy, ox; if (!Place(f, i, out oy, out ox)) continue;
                    int a = (f.start + k++ & 63) * 4, q = (i + f.off) * 4; sim[a] = (byte)oy; sim[a + 1] = (byte)f.raw[q + 1]; sim[a + 2] = (byte)(f.raw[q + 2] ^ (f.mirrored ? 0x40 : 0)); sim[a + 3] = (byte)ox;
                    if (oy < 0xEF) f.OnScreen = true;
                }
                f.Slot = k == 0 ? -1 : f.start; for (int i = 0; i < 4; i++) own[4 + i] = ((f.banks >> i * 8 & 0x3F) << 10) % m.Cart.Chr.Length;
                f.Pic = Look(f, own, table); f.Raw = Look(f, map, table);
            }
            // A figure we expected but the PPU did not get: the list belongs to another moment (a state was loaded). None of it can be trusted.
            int miss = 0; for (int a = 0; a < 256; a += 4) if (sim[a] < 0xEF && !Same(oam, a)) miss++;
            if (miss > 0) { Missing += miss; Resyncs++; Forget(); Loose(table); return; }
            // Anything else in OAM is handed over as it is, so the list always covers the whole 2D picture.
            if (list.Length == 0) { Loose(table); return; }
            List<Figure> extra = null;
            for (int a = 0; a < 256; a += 4)
                if (oam[a] < 0xEF && sim[a] >= 0xEF) { if (extra == null) extra = new List<Figure>(list); extra.Add(Tile(a, view == 2, map, table)); if (whole) Unexplained++; }
            Publish(extra == null ? list : extra.ToArray(), view);
        }

        bool Same(byte[] oam, int a) { return oam[a] == sim[a] && oam[a + 1] == sim[a + 1] && oam[a + 2] == sim[a + 2] && oam[a + 3] == sim[a + 3]; }

        // One OAM entry as a figure of its own.
        Figure Tile(int a, bool field, int[] map, int table)
        {
            byte[] oam = m.Ppu.Oam; Figure f = new Figure(); f.Kind = SpriteKind.Other; f.Obj = -1; f.Type = f.State = -1; f.Fixed = true; f.Field = field; f.Slot = a >> 2; f.OnScreen = true; f.n = 1;
            f.raw = new int[] { oam[a], oam[a + 1], oam[a + 2], oam[a + 3] }; f.SX = oam[a + 3]; f.SY = oam[a] + 1; f.X = f.SX; f.Y = f.SY; f.Pic = f.Raw = Look(f, map, table); return f;
        }

        // The whole of OAM as single tiles: no hooked routine drew it, or we were not listening when it was drawn.
        void Loose(int table)
        {
            byte[] oam = m.Ppu.Oam; int[] map = m.Cart.ChrMap; List<Figure> l = null; bool game = ram[0x21] >= 0x10, field = game && ram[0x22] == 0x0A;
            for (int a = 0; a < 256; a += 4) if (oam[a] < 0xEF) { if (l == null) l = new List<Figure>(); l.Add(Tile(a, field, map, table)); if (whole) Unexplained++; }
            Publish(l == null ? None : l.ToArray(), l == null || !game ? 0 : field ? 2 : 1);
        }

        void Publish(Figure[] list, int view)
        {
            Shown = list; View = view; for (int i = 0; i < 16; i++) Colours[i] = (byte)(ram[0x310 + i] & 63);
            if (view != 2) return; BackX = CamX = ram[0x12E] | ram[0x12F] << 8; BackY = CamY = ram[0x12C] | ram[0x12D] << 8;
            foreach (Figure f in list) if (!f.Fixed) { CamX = f.camX; CamY = f.camY; break; }
        }

        Piece Make(Figure f, int i, int[] map, int table)
        {
            int q = (i + f.off) * 4, dy = f.raw[q], at = f.raw[q + 2] ^ (f.mirrored ? 0x40 : 0), dx = f.raw[q + 3]; Piece p = new Piece();
            p.Tile = (byte)f.raw[q + 1]; int a = table | p.Tile << 4; p.Chr = map[a >> 10] + (a & 0x3FF);
            p.FlipX = (at & 0x40) != 0; p.FlipY = (at & 0x80) != 0; p.Behind = (at & 0x20) != 0; p.Pal = at & 3;
            if (f.Fixed) { p.DX = dx - f.SX; p.DY = f.SY - dy - 1; }
            else if (f.Field) { p.DX = S8(dx) - 4; p.DY = S8(dy) + 3; }
            else if (f.mirrored) { p.DX = -S8(dx) - 4; p.DY = 3 - S8(dy); }
            else { p.DX = S8(dx) - 4; p.DY = 4 - S8(dy); }
            return p;
        }

        const ulong Seed = 14695981039346656037UL, Prime = 1099511628211UL;
        static ulong Mix(ulong h, int v) { h = (h ^ (uint)v) * Prime; return h ^ h >> 29; }

        Picture Look(Figure f, int[] map, int table)
        {
            ulong h = Mix(Seed, f.n);
            for (int i = 0; i < f.n; i++) { Piece p = Make(f, i, map, table); h = Mix(Mix(Mix(Mix(h, p.Chr), (p.FlipX ? 1 : 0) | (p.FlipY ? 2 : 0) | (p.Behind ? 4 : 0) | p.Pal << 3), p.DX), p.DY); }
            Picture pic; if (cache.TryGetValue(h, out pic)) return pic;
            Piece[] ps = new Piece[f.n]; for (int i = 0; i < f.n; i++) ps[i] = Make(f, i, map, table);
            pic = Compose(m.Cart.Chr, ps); cache[h] = pic; return pic;
        }

        /// <summary>Draw pieces into a tight picture. Works for any list of pieces, front piece first.</summary>
        public static Picture Compose(byte[] chr, Piece[] ps)
        {
            Picture g = new Picture(); g.Pieces = ps; g.Pix = new byte[0]; if (ps.Length == 0) return g;
            int l = int.MaxValue, r = int.MinValue, t = int.MinValue, b = int.MaxValue;
            foreach (Piece p in ps) { l = Math.Min(l, p.DX); r = Math.Max(r, p.DX + 8); t = Math.Max(t, p.DY); b = Math.Min(b, p.DY - 8); }
            int w = r - l, h = t - b; byte[] big = new byte[w * h]; int x0 = w, x1 = -1, y0 = h, y1 = -1;
            foreach (Piece p in ps)
                for (int y = 0; y < 8; y++)
                {
                    int row = p.FlipY ? 7 - y : y, lo = chr[p.Chr + row], hi = chr[p.Chr + row + 8], py = t - p.DY + y;
                    for (int x = 0; x < 8; x++)
                    {
                        int s = p.FlipX ? x : 7 - x, c = lo >> s & 1 | (hi >> s & 1) << 1; if (c == 0) continue;
                        int px = p.DX - l + x, at = py * w + px; if (big[at] != 0) continue;
                        big[at] = (byte)(1 + p.Pal * 4 + c); g.PalMask |= 1 << p.Pal;
                        if (px < x0) x0 = px; if (px > x1) x1 = px; if (py < y0) y0 = py; if (py > y1) y1 = py;
                    }
                }
            if (x1 < 0) return g;
            g.Width = x1 - x0 + 1; g.Height = y1 - y0 + 1; g.AnchorX = -(l + x0); g.AnchorY = t - y0; g.Pix = new byte[g.Width * g.Height];
            for (int y = 0; y < g.Height; y++) Buffer.BlockCopy(big, (y0 + y) * w + x0, g.Pix, y * g.Width, g.Width);
            ulong k = Mix(Mix(Mix(Mix(Seed, g.Width), g.Height), g.AnchorX), g.AnchorY); foreach (byte v in g.Pix) k = Mix(k, v); g.Key = k;
            return g;
        }
    }
}

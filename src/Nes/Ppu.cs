using System;
using System.IO;

namespace RbiSeason.Nes
{
    /// <summary>Dot-stepped 2C02 PPU. Output is 256x240 palette indices (0-63).</summary>
    public sealed class Ppu
    {
        readonly Machine nes;
        public readonly byte[] Vram = new byte[2048];
        public readonly byte[] Pal = new byte[32];
        public readonly byte[] Oam = new byte[256];
        byte[] back = new byte[256 * 240];
        public byte[] Frame = new byte[256 * 240];
        /// <summary>The same picture without sprites, as palette entries 0-15. The 3D view builds its scenery from it.</summary>
        public bool NoLimit;   // tests only: draw more than eight sprites on a line, which the real console cannot
        public byte[] Under = new byte[256 * 240]; byte[] underBack = new byte[256 * 240];
        /// <summary>The 32 palette entries in force in the middle of the finished picture.</summary>
        public readonly byte[] ShownPal = new byte[32];
        public int Scanline, Dot;
        public long FrameCount;
        public int Ctrl, Mask, Status, OamAddr;
        public int V, T, FineX; bool w;
        int readBuf; bool odd;
        int nt, at, lo, hi, shLo, shHi, atLo, atHi;
        // per-line sprite buffer
        readonly byte[] sprCol = new byte[256];   // palette index 16..31 low bits, 0 = transparent
        readonly byte[] sprFlag = new byte[256];  // bit0 = behind bg, bit1 = sprite zero
        bool lineHasSprites;
        /// <summary>
        /// Other scenery behind the figures. Asked at the start of every drawn line; answers null (the console's own) or 256 entries: 0-15 a colour of the background palettes, 0x80 + palette * 4: the console's own dot in that palette.
        /// Only what is seen changes: the console's program cannot notice it.
        /// </summary>
        public Func<int, byte[]> Scenery; byte[] other;
        /// <summary>Fast-forward: keep timing, scrolling and sprite-zero hits exact but do not produce pixels.</summary>
        public bool NoDraw; bool hot;

        /// <summary>The next write to $2005 or $2006 is the second one.</summary>
        public bool Second { get { return w; } }
        public Ppu(Machine m) { nes = m; }

        public void Reset() { Ctrl = Mask = Status = OamAddr = V = T = FineX = 0; w = false; Scanline = 241; Dot = 0; odd = false; }

        int NtAddr(int a) { return nes.Cart.VerticalMirroring ? a & 0x7FF : ((a & 0x3FF) | ((a >> 1) & 0x400)); }

        public byte VRead(int a)
        {
            a &= 0x3FFF;
            if (a < 0x2000) return nes.Cart.Chr[nes.Cart.ChrMap[a >> 10] + (a & 0x3FF)];
            if (a < 0x3F00) return Vram[NtAddr(a)];
            a &= 0x1F; if ((a & 0x13) == 0x10) a &= 0x0F;
            return Pal[a];
        }
        void VWrite(int a, byte v)
        {
            a &= 0x3FFF;
            if (a < 0x2000) return;
            if (a < 0x3F00) { Vram[NtAddr(a)] = v; return; }
            a &= 0x1F; if ((a & 0x13) == 0x10) a &= 0x0F;
            Pal[a] = (byte)(v & 0x3F);
        }

        public byte ReadReg(int r)
        {
            switch (r)
            {
                case 2: { int s = Status; Status &= 0x7F; w = false; return (byte)s; }
                case 4: return Oam[OamAddr];
                case 7:
                    {
                        int a = V & 0x3FFF, res;
                        if (a >= 0x3F00) { res = VRead(a); readBuf = Vram[NtAddr(a)]; }
                        else { res = readBuf; readBuf = VRead(a); }
                        V = (V + ((Ctrl & 4) != 0 ? 32 : 1)) & 0x7FFF;
                        return (byte)res;
                    }
            }
            return 0;
        }

        public void WriteReg(int r, byte v)
        {
            switch (r)
            {
                case 0:
                    if ((Ctrl & 0x80) == 0 && (v & 0x80) != 0 && (Status & 0x80) != 0) nes.Cpu.NmiPending = true;
                    Ctrl = v; T = (T & 0x73FF) | (v & 3) << 10; break;
                case 1: Mask = v; break;
                case 3: OamAddr = v; break;
                case 4: Oam[OamAddr] = v; OamAddr = (OamAddr + 1) & 0xFF; break;
                case 5:
                    if (!w) { T = (T & 0x7FE0) | v >> 3; FineX = v & 7; }
                    else T = (T & 0x0C1F) | (v & 7) << 12 | (v & 0xF8) << 2;
                    w = !w; break;
                case 6:
                    if (!w) T = (T & 0xFF) | (v & 0x3F) << 8;
                    else { T = (T & 0x7F00) | v; V = T; }
                    w = !w; break;
                case 7: VWrite(V, v); V = (V + ((Ctrl & 4) != 0 ? 32 : 1)) & 0x7FFF; break;
            }
        }

        void EvalSprites(int line)
        {
            // sprites for the *next* line (line = scanline to draw)
            if (lineHasSprites) { Array.Clear(sprCol, 0, 256); lineHasSprites = false; }
            int h = (Ctrl & 0x20) != 0 ? 16 : 8, n = 0;
            for (int i = 0; i < 64; i++)
            {
                int y = line - 1 - Oam[i * 4];
                if (y < 0 || y >= h) continue;
                if (n >= 8) { Status |= 0x20; if (!NoLimit || n > 60) break; }
                n++;
                int tile = Oam[i * 4 + 1], attr = Oam[i * 4 + 2], x = Oam[i * 4 + 3];
                if ((attr & 0x80) != 0) y = h - 1 - y;
                int addr;
                if (h == 16) addr = ((tile & 1) << 12) | (((tile & 0xFE) + (y >> 3)) << 4) | (y & 7);
                else addr = ((Ctrl & 8) << 9) | tile << 4 | y;
                int l = VRead(addr), g = VRead(addr + 8);
                if ((l | g) == 0) continue;
                lineHasSprites = true;
                int fl = ((attr & 0x20) != 0 ? 1 : 0) | (i == 0 ? 2 : 0);
                for (int b = 0; b < 8 && x + b < 256; b++)
                {
                    int s = (attr & 0x40) != 0 ? b : 7 - b;
                    int c = ((l >> s) & 1) | ((g >> s) & 1) << 1;
                    if (c != 0 && sprCol[x + b] == 0) { sprCol[x + b] = (byte)(0x10 | (attr & 3) << 2 | c); sprFlag[x + b] = (byte)fl; }
                }
            }
        }

        void IncX() { if ((V & 0x1F) == 31) V = (V & ~0x1F) ^ 0x400; else V++; }
        void IncY()
        {
            if ((V & 0x7000) != 0x7000) { V += 0x1000; return; }
            V &= ~0x7000; int y = (V >> 5) & 31;
            if (y == 29) { y = 0; V ^= 0x800; } else if (y == 31) y = 0; else y++;
            V = (V & ~0x3E0) | y << 5;
        }

        public void Run(int dots)
        {
            while (dots > 0)
            {
                bool vis = Scanline < 240, pre = Scanline == 261;
                bool ren = (Mask & 0x18) != 0;
                if (NoDraw && vis && !(ren && hot))
                {
                    if (ren && Dot == 256) { IncY(); Dot = 257; dots--; continue; }
                    if (ren && Dot == 257) { V = (V & ~0x41F) | (T & 0x41F); Next(); Dot = 258; dots--; continue; }
                    int stop = ren && Dot < 256 ? 256 : 341, n = Math.Min(dots, stop - Dot);
                    Dot += n; dots -= n; if (Dot == 341) { Dot = 0; Scanline++; }
                    continue;
                }
                if (!vis && !pre)
                {
                    // idle lines: jump
                    if (Scanline == 241 && Dot <= 1 && Dot + dots > 1)
                    {
                        dots -= 1 - Dot + 1; Dot = 2;
                        Status |= 0x80; FrameCount++;
                        byte[] t = Frame; Frame = back; back = t; t = Under; Under = underBack; underBack = t;
                        nes.FrameDone = true;
                        if ((Ctrl & 0x80) != 0) nes.Cpu.NmiPending = true;
                        continue;
                    }
                    int left = 341 - Dot;
                    if (dots < left) { Dot += dots; return; }
                    dots -= left; Dot = 0; Scanline++;
                    continue;
                }
                dots--;
                int d = Dot;
                if (pre && d == 1) { Status &= 0x1F; }
                if (ren)
                {
                    bool fetch = (d >= 1 && d <= 256) || (d >= 321 && d <= 336);
                    if (vis && d >= 1 && d <= 256) Pixel(d - 1);
                    if (fetch)
                    {
                        shLo <<= 1; shHi <<= 1; atLo <<= 1; atHi <<= 1;
                        switch (d & 7)
                        {
                            case 2: nt = Vram[NtAddr(0x2000 | (V & 0xFFF))]; break;
                            case 4: { int b = Vram[NtAddr(0x23C0 | (V & 0xC00) | ((V >> 4) & 0x38) | ((V >> 2) & 7))]; at = (b >> (((V >> 4) & 4) | (V & 2))) & 3; } break;
                            case 6: lo = VRead((Ctrl & 0x10) << 8 | nt << 4 | V >> 12); break;
                            case 0:
                                hi = VRead((Ctrl & 0x10) << 8 | nt << 4 | V >> 12 | 8);
                                shLo = (shLo & ~0xFF) | lo; shHi = (shHi & ~0xFF) | hi;
                                atLo = (atLo & ~0xFF) | ((at & 1) != 0 ? 0xFF : 0); atHi = (atHi & ~0xFF) | ((at & 2) != 0 ? 0xFF : 0);
                                IncX(); break;
                        }
                        if (d == 256) IncY();
                    }
                    else if (d == 257)
                    {
                        V = (V & ~0x41F) | (T & 0x41F);
                        if (NoDraw) Next();
                        else if (vis && Scanline < 239) EvalSprites(Scanline + 1);
                        else if (lineHasSprites) { Array.Clear(sprCol, 0, 256); lineHasSprites = false; }
                    }
                    else if (pre && d >= 280 && d <= 304) V = (V & ~0x7BE0) | (T & 0x7BE0);
                }
                else if (vis && d >= 1 && d <= 256) { back[Scanline * 256 + d - 1] = Pal[0]; underBack[Scanline * 256 + d - 1] = 0; if (d == 1 && Scanline == 120) Buffer.BlockCopy(Pal, 0, ShownPal, 0, 32); }

                Dot++;
                if (Dot == 341 || (pre && Dot == 340 && odd && ren))
                {
                    Dot = 0;
                    if (pre) { Scanline = 0; odd = !odd; } else Scanline++;
                }
            }
        }

        // Fast-forward only needs full dots on lines where sprite zero can still hit the background.
        void Next()
        {
            int y = Scanline - Oam[0]; hot = Scanline < 239 && (Status & 0x40) == 0 && y >= 0 && y < ((Ctrl & 0x20) != 0 ? 16 : 8);
            if (hot) EvalSprites(Scanline + 1); else if (lineHasSprites) { Array.Clear(sprCol, 0, 256); lineHasSprites = false; }
        }

        void Pixel(int x)
        {
            int bg = 0, shown;
            if ((Mask & 8) != 0 && (x >= 8 || (Mask & 2) != 0))
            {
                int s = 15 - FineX;
                int c = ((shLo >> s) & 1) | ((shHi >> s) & 1) << 1;
                if (c != 0) bg = c | ((atLo >> s) & 1) << 2 | ((atHi >> s) & 1) << 3;
            }
            if (Scenery != null) { if (x == 0) other = Scenery(Scanline); if (other != null) { int e = other[x]; shown = e < 16 ? ((e & 3) == 0 ? 0 : e) : (e & 0x80) != 0 && (bg & 3) != 0 ? e & 12 | bg & 3 : 0; } else shown = bg; } else shown = bg;
            int o = shown;
            if (lineHasSprites && (Mask & 16) != 0 && (x >= 8 || (Mask & 4) != 0))
            {
                int sp = sprCol[x];
                if (sp != 0)
                {
                    int f = sprFlag[x];
                    if (bg != 0 && (f & 2) != 0 && x != 255) Status |= 0x40;
                    if (shown == 0 || (f & 1) == 0) o = sp;
                }
            }
            back[Scanline * 256 + x] = Pal[o]; underBack[Scanline * 256 + x] = (byte)shown; if (x == 0 && Scanline == 120) Buffer.BlockCopy(Pal, 0, ShownPal, 0, 32);
        }

        public void Save(BinaryWriter b)
        {
            b.Write(Vram); b.Write(Pal); b.Write(Oam);
            int[] s = { Scanline, Dot, Ctrl, Mask, Status, OamAddr, V, T, FineX, w ? 1 : 0, readBuf, odd ? 1 : 0, nt, at, lo, hi, shLo, shHi, atLo, atHi };
            foreach (int i in s) b.Write(i);
        }
        public void Load(BinaryReader r)
        {
            r.Read(Vram, 0, 2048); r.Read(Pal, 0, 32); r.Read(Oam, 0, 256); for (int i = 0; i < 32; i++) Pal[i] &= 0x3F;
            Scanline = Machine.Num(r, 0, 261); Dot = Machine.Num(r, 0, 340); Ctrl = Machine.Num(r, 0, 255); Mask = Machine.Num(r, 0, 255); Status = Machine.Num(r, 0, 255); OamAddr = Machine.Num(r, 0, 255);
            V = Machine.Num(r, 0, 0x7FFF); T = Machine.Num(r, 0, 0x7FFF); FineX = Machine.Num(r, 0, 7); w = r.ReadInt32() != 0; readBuf = Machine.Num(r, 0, 255); odd = r.ReadInt32() != 0;
            nt = Machine.Num(r, 0, 255); at = Machine.Num(r, 0, 3); lo = Machine.Num(r, 0, 255); hi = Machine.Num(r, 0, 255); shLo = r.ReadInt32(); shHi = r.ReadInt32(); atLo = r.ReadInt32(); atHi = r.ReadInt32();
        }

        /// <summary>RGB values for the 64 NES colours (0xRRGGBB).</summary>
        public static readonly int[] Rgb = {
            0x626262,0x001FB2,0x2404C8,0x5200B2,0x730076,0x800024,0x730B00,0x522800,0x244400,0x005700,0x005C00,0x005324,0x003C76,0x000000,0x000000,0x000000,
            0xABABAB,0x0D57FF,0x4B30FF,0x8A13FF,0xBC08D6,0xD21269,0xC72E00,0x9D5400,0x607B00,0x209800,0x00A300,0x009942,0x007DB4,0x000000,0x000000,0x000000,
            0xFFFFFF,0x53AEFF,0x9085FF,0xD365FF,0xFF57FF,0xFF5DCF,0xFF7757,0xFA9E00,0xBDC700,0x7AE700,0x43F611,0x26EF7E,0x2CD5F6,0x4E4E4E,0x000000,0x000000,
            0xFFFFFF,0xB6E1FF,0xCED1FF,0xE9C3FF,0xFFBCFF,0xFFBDF4,0xFFC6C3,0xFFD59A,0xE9E681,0xCEF481,0xB6FB9A,0xA9FAC3,0xA9F0F4,0xB8B8B8,0x000000,0x000000 };
    }
}

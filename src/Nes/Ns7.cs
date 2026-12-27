using System;
using System.IO;
using System.Text;

namespace RbiSeason.Nes
{
    /// <summary>
    /// Writes the state of a console as a Nestopia save state (.nst, .ns1 to .ns9; .ns7 is the one of slot 7). Pieces of four letters, a length and data; larger ones contain others.
    /// Memory, picture, processor and banks are those of our console. The sound chip is written at rest: the next note sets it up again.
    /// </summary>
    public static class Ns7
    {
        static byte[] Piece(string tag, params byte[][] data) { MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); int n = 0; foreach (byte[] d in data) n += d.Length; byte[] t = new byte[4]; Encoding.ASCII.GetBytes(tag, 0, tag.Length, t, 0); w.Write(t); w.Write(n); foreach (byte[] d in data) w.Write(d); w.Flush(); return m.ToArray(); }
        static byte[] B(params int[] v) { byte[] b = new byte[v.Length]; for (int i = 0; i < b.Length; i++) b[i] = (byte)v[i]; return b; }
        static readonly byte[] Plain = { 0 };       // before a piece of memory: not packed

        static uint[] table;
        /// <summary>The usual CRC-32, by which a cartridge's program is known.</summary>
        public static uint Crc(byte[] d) { if (table == null) { uint[] t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; t[i] = c; } table = t; } uint r = 0xFFFFFFFF; foreach (byte b in d) r = table[(r ^ b) & 255] ^ r >> 8; return ~r; }

        /// <summary>m: a console that nobody needs any more; it is run on to the moment at which such files are written, the first step of a frame's interrupt. crc: of the program of the cartridge that the file is for.</summary>
        public static byte[] Write(Machine m, uint crc)
        {
            m.RunFrame(); for (int i = 0; i < 8 && m.Cpu.NmiPending; i++) m.StepInstruction(); Cpu c = m.Cpu; Ppu p = m.Ppu; Cart k = m.Cart; byte[] r = k.Registers();
            int flags = (c.C ? 1 : 0) | (c.Z ? 2 : 0) | (c.I ? 4 : 0) | (c.D ? 8 : 0) | 32 | (c.V ? 64 : 0) | (c.N ? 128 : 0);
            byte[] info = Piece("NFO", BitConverter.GetBytes(crc), BitConverter.GetBytes((uint)p.FrameCount));
            byte[] cpu = Piece("CPU", Piece("REG", B(c.PC & 255, c.PC >> 8, c.S, c.A, c.X, c.Y, flags)), Piece("RAM", Plain, m.Ram), Piece("FRM", B(0x80, 0x74, 0, 0, 0)), Piece("CLK", BitConverter.GetBytes(m.Cycles * 12)));
            byte[] len = Piece("LEN", B(255)), env = Piece("ENV", B(0, 0, 0)), square = B(0, 0, 0, 8);
            byte[] apu = Piece("APU", Piece("FRM", B(0xC0, 0x82, 2, 2)), Piece("SQ0", Piece("REG", square), len, env), Piece("SQ1", Piece("REG", square), len, env), Piece("TRI", Piece("REG", B(0, 0, 0, 0)), len), Piece("NOI", Piece("REG", B(0)), len, env), Piece("DMC", Piece("REG", B(0, 0, 0, 0, 0, 0x40, 0, 0, 1, 0, 0, 0))));
            byte[] ppu = Piece("PPU", Piece("REG", B(p.Ctrl, p.Mask, p.Status, p.V & 255, p.V >> 8, p.T & 255, p.T >> 8, p.FineX | (p.Second ? 8 : 0), p.OamAddr, 0, 0)), Piece("PAL", Plain, p.Pal), Piece("OAM", Plain, p.Oam), Piece("NMT", Plain, p.Vram), Piece("FRM", B(1)));
            byte[] prg = new byte[12], chr = new byte[24], nmt = new byte[12]; for (int i = 0; i < 4; i++) { int b = k.PrgMap[i] / 8192; prg[i * 3 + 1] = (byte)b; prg[i * 3 + 2] = (byte)(b >> 8); nmt[i * 3 + 1] = (byte)(k.VerticalMirroring ? i & 1 : i >> 1); } for (int i = 0; i < 8; i++) { int b = k.ChrMap[i] / 1024; chr[i * 3 + 1] = (byte)b; chr[i * 3 + 2] = (byte)(b >> 8); }
            byte[] img = Piece("IMG", Piece("MPR", Piece("PRG", Piece("ACC", B(1, 1)), Piece("BNK", prg)), Piece("CHR", Piece("ACC", B(1, 1)), Piece("BNK", chr)), Piece("NMT", Piece("ACC", B(3, 1)), Piece("BNK", nmt)), Piece("WRK", Piece("ACC", B(0, 1)), Piece("BNK", B(0, 0, 0))),
                Piece("MM3", Piece("REG", B(r[0], 0, r[7], r[8], 0x3E, 0x3F, r[1] >> 1, r[2] >> 1, r[3], r[4], r[5], r[6])), Piece("IRQ", B(0, 0, 0)))));
            return Piece("NST\x1A", info, cpu, apu, ppu, img, Piece("PRT", Piece("PD0", B(0, 255)), Piece("PD1", B(0, 0))));
        }

        /// <summary>A second console in the same state, without anybody who listens or draws.</summary>
        public static Machine Copy(Machine r)
        {
            int p = r.Cart.Prg.Length, c = r.Cart.Chr.Length; byte[] f = new byte[16 + p + c]; f[0] = (byte)'N'; f[1] = (byte)'E'; f[2] = (byte)'S'; f[3] = 0x1A; f[4] = (byte)(p / 16384); f[5] = (byte)(c / 8192); f[6] = (byte)((r.Cart.Mapper & 15) << 4 | (r.Cart.VerticalMirroring ? 1 : 0)); f[7] = (byte)(r.Cart.Mapper & 0xF0);
            Buffer.BlockCopy(r.Cart.Prg, 0, f, 16, p); Buffer.BlockCopy(r.Cart.Chr, 0, f, 16 + p, c); Machine m = new Machine(new Cart(f)); m.LoadState(r.SaveState()); m.Mute = true; return m;
        }
    }
}

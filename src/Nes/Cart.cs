using System;
using System.IO;

namespace RbiSeason.Nes
{
    /// <summary>iNES loader + mapper 206 (Namco 108 / DxROM), which is what R.B.I. Baseball uses.</summary>
    public sealed class Cart
    {
        public readonly byte[] Prg;
        public readonly byte[] Chr;
        public readonly bool VerticalMirroring;
        public readonly int Mapper;

        int select;
        readonly int[] reg = new int[8];
        public readonly int[] PrgMap = new int[4];  // offsets of each 8K window from $8000
        public readonly int[] ChrMap = new int[8];  // offsets of each 1K window

        public Cart(byte[] file)
        {
            if (file.Length < 16 || file[0] != 'N' || file[1] != 'E' || file[2] != 'S' || file[3] != 0x1A)
                throw new InvalidDataException("Not an iNES (.nes) ROM file.");
            int prg = file[4] * 16384, chr = file[5] * 8192;
            Mapper = (file[6] >> 4) | (file[7] & 0xF0);
            VerticalMirroring = (file[6] & 1) != 0;
            int off = 16 + ((file[6] & 4) != 0 ? 512 : 0);
            if (file.Length < off + prg + chr) throw new InvalidDataException("The ROM file is truncated.");
            Prg = new byte[prg]; Chr = new byte[chr];
            Buffer.BlockCopy(file, off, Prg, 0, prg);
            Buffer.BlockCopy(file, off + prg, Chr, 0, chr);
            Reset();
        }

        public void Reset()
        {
            select = 0;
            int[] init = { 0, 2, 4, 5, 6, 7, 0, 1 };
            Array.Copy(init, reg, 8);
            Remap();
        }

        void Remap()
        {
            int pb = Prg.Length / 8192, cb = Chr.Length / 1024;
            PrgMap[0] = (reg[6] % pb) * 8192;
            PrgMap[1] = (reg[7] % pb) * 8192;
            PrgMap[2] = (pb - 2) * 8192;
            PrgMap[3] = (pb - 1) * 8192;
            ChrMap[0] = ((reg[0] & 0x3E) % cb) * 1024; ChrMap[1] = ChrMap[0] + 1024;
            ChrMap[2] = ((reg[1] & 0x3E) % cb) * 1024; ChrMap[3] = ChrMap[2] + 1024;
            for (int i = 0; i < 4; i++) ChrMap[4 + i] = ((reg[2 + i] & 0x3F) % cb) * 1024;
        }

        public byte ReadPrg(int addr)
        {
            return Prg[PrgMap[(addr >> 13) & 3] + (addr & 0x1FFF)];
        }

        public void Write(int addr, byte v)
        {
            if (addr >= 0xA000) return;            // mapper 206 only decodes $8000-$9FFF
            if ((addr & 1) == 0) select = v & 7;
            else { reg[select] = v & 0x3F; Remap(); }
        }

        /// <summary>PRG file offset currently mapped at a CPU address.</summary>
        public int PrgOffset(int addr) { return PrgMap[(addr >> 13) & 3] + (addr & 0x1FFF); }

        /// <summary>The mapper's select register, then its eight bank registers as they were written.</summary>
        public byte[] Registers() { byte[] b = new byte[9]; b[0] = (byte)select; for (int i = 0; i < 8; i++) b[1 + i] = (byte)reg[i]; return b; }
        public void Save(BinaryWriter w) { w.Write(select); for (int i = 0; i < 8; i++) w.Write(reg[i]); }
        public void Load(BinaryReader r) { select = Machine.Num(r, 0, 7); for (int i = 0; i < 8; i++) reg[i] = Machine.Num(r, 0, 63); Remap(); }
    }
}

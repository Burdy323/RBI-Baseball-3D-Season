using System;
using System.IO;

namespace RbiSeason.Nes
{
    [Flags]
    public enum Pad : byte { None = 0, A = 1, B = 2, Select = 4, Start = 8, Up = 16, Down = 32, Left = 64, Right = 128 }

    /// <summary>The whole console: CPU bus, controllers, execution hooks and save states.</summary>
    public sealed class Machine
    {
        public const double Fps = 60.0988;
        public readonly byte[] Ram = new byte[2048];
        public readonly Cart Cart;
        public readonly Cpu Cpu;
        public readonly Ppu Ppu;
        public readonly Apu Apu;
        public bool FrameDone, Jammed;
        public object Park;       // the ballpark in which this console plays (Game/Grounds.cs); null: the cartridge's own
        public int StallCycles;
        public Pad Pad1, Pad2;
        public bool Mute;            // skip APU work when fast-forwarding
        int sh1, sh2; bool strobe;
        int caughtUp;
        public long Cycles;

        /// <summary>Per-PRG-byte hook flags: non-zero runs OnExec before the instruction at that ROM offset.</summary>
        public readonly byte[] Hooks;
        public Action<int> OnExec;               // argument: PRG offset
        public byte[] Coverage;                  // optional: code/data log for reverse engineering
        public Action<int, byte> OnRamWrite;     // optional: debug watch

        public Machine(Cart cart)
        {
            Cart = cart; Cpu = new Cpu(this); Ppu = new Ppu(this); Apu = new Apu(this);
            Hooks = new byte[cart.Prg.Length];
            Reset();
        }

        public void Reset()
        {
            Array.Clear(Ram, 0, Ram.Length);
            Cart.Reset(); Ppu.Reset(); Apu.Reset(); Cpu.Reset(); Jammed = false; Cycles = 0;
        }

        void CatchUp()
        {
            // The register access happens on the last cycle of the instruction.
            int due = (Cpu.OpCycles - 1) * 3 - caughtUp;
            if (due > 0) { caughtUp += due; Ppu.Run(due); }
        }

        public byte Read(int a)
        {
            if (a >= 0x8000) return Cart.ReadPrg(a);
            if (a < 0x2000) return Ram[a & 0x7FF];
            if (a < 0x4000) { CatchUp(); return Ppu.ReadReg(a & 7); }
            if (a == 0x4015) return Apu.ReadStatus();
            if (a == 0x4016) { if (strobe) sh1 = (int)Pad1; int b = sh1 & 1; sh1 = sh1 >> 1 | 0x80; return (byte)(0x40 | b); }
            if (a == 0x4017) { if (strobe) sh2 = (int)Pad2; int b = sh2 & 1; sh2 = sh2 >> 1 | 0x80; return (byte)(0x40 | b); }
            return (byte)(a >> 8);
        }

        public void Write(int a, byte v)
        {
            if (a < 0x2000) { if (OnRamWrite != null) OnRamWrite(a & 0x7FF, v); Ram[a & 0x7FF] = v; return; }
            if (a >= 0x8000) { CatchUp(); Cart.Write(a, v); return; }
            if (a < 0x4000) { CatchUp(); Ppu.WriteReg(a & 7, v); return; }
            if (a == 0x4014)
            {
                int p = v << 8;
                for (int i = 0; i < 256; i++) Ppu.Oam[(Ppu.OamAddr + i) & 0xFF] = Read(p + i);
                StallCycles += 513; return;
            }
            if (a == 0x4016)
            {
                strobe = (v & 1) != 0;
                if (strobe) { sh1 = (int)Pad1; sh2 = (int)Pad2; }
                return;
            }
            if (a < 0x4018) Apu.Write(a, v);
        }

        public void StepInstruction()
        {
            int pc = Cpu.PC;
            if (pc >= 0x8000)
            {
                int o = Cart.PrgOffset(pc);
                if (Coverage != null && !Cpu.NmiPending) Coverage[o] |= 1;
                if (Hooks[o] != 0 && !Cpu.NmiPending && OnExec != null) OnExec(o);
            }
            caughtUp = 0;
            Cpu.IrqLine = Apu.Irq;
            int c = Cpu.Step();
            int extra = StallCycles; StallCycles = 0;
            int dots = (c + extra) * 3 - caughtUp;
            Ppu.Run(dots);
            if (!Mute) Apu.Run(c + extra);
            Cycles += c + extra;
        }

        /// <summary>Run until the PPU finishes the current frame.</summary>
        public void RunFrame()
        {
            FrameDone = false;
            while (!FrameDone && !Jammed) StepInstruction();
        }

        public byte[] SaveState()
        {
            MemoryStream ms = new MemoryStream(); BinaryWriter w = new BinaryWriter(ms);
            w.Write(Ram); w.Write(sh1); w.Write(sh2); w.Write(strobe); w.Write(Cycles);
            Cart.Save(w); Cpu.Save(w); Ppu.Save(w); Apu.Save(w); w.Flush();
            return ms.ToArray();
        }
        /// <summary>Takes up a saved state. A damaged one is refused with an exception (the console is then half loaded and must not be used any more).</summary>
        public void LoadState(byte[] s)
        {
            BinaryReader r = new BinaryReader(new MemoryStream(s));
            if (s.Length < 2048) throw new InvalidDataException("saved state"); r.Read(Ram, 0, 2048); sh1 = r.ReadInt32(); sh2 = r.ReadInt32(); strobe = r.ReadBoolean(); Cycles = r.ReadInt64();
            Cart.Load(r); Cpu.Load(r); Ppu.Load(r); Apu.Load(r);
        }
        /// <summary>The next number of a saved state, which must lie between these two: a state may come from another computer.</summary>
        internal static int Num(BinaryReader r, int lo, int hi) { int v = r.ReadInt32(); if (v < lo || v > hi) throw new InvalidDataException("saved state"); return v; }
    }
}

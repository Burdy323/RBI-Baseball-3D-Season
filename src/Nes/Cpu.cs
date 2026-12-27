using System;
using System.IO;

namespace RbiSeason.Nes
{
    /// <summary>Ricoh 2A03 (6502 without decimal mode).</summary>
    public sealed class Cpu
    {
        readonly Machine bus;
        public int A, X, Y, S, PC;
        public bool C, Z, I, D, V, N;
        public bool NmiPending, IrqLine;
        public int OpCycles;       // cycles of the instruction being executed (for mid-instruction catch-up)

        public Cpu(Machine m) { bus = m; }

        static readonly byte[] Cyc = {
            7,6,2,8,3,3,5,5,3,2,2,2,4,4,6,6, 2,5,2,8,4,4,6,6,2,4,2,7,4,4,7,7,
            6,6,2,8,3,3,5,5,4,2,2,2,4,4,6,6, 2,5,2,8,4,4,6,6,2,4,2,7,4,4,7,7,
            6,6,2,8,3,3,5,5,3,2,2,2,3,4,6,6, 2,5,2,8,4,4,6,6,2,4,2,7,4,4,7,7,
            6,6,2,8,3,3,5,5,4,2,2,2,5,4,6,6, 2,5,2,8,4,4,6,6,2,4,2,7,4,4,7,7,
            2,6,2,6,3,3,3,3,2,2,2,2,4,4,4,4, 2,6,2,6,4,4,4,4,2,5,2,5,5,5,5,5,
            2,6,2,6,3,3,3,3,2,2,2,2,4,4,4,4, 2,5,2,5,4,4,4,4,2,4,2,4,4,4,4,4,
            2,6,2,8,3,3,5,5,2,2,2,2,4,4,6,6, 2,5,2,8,4,4,6,6,2,4,2,7,4,4,7,7,
            2,6,2,8,3,3,5,5,2,2,2,2,4,4,6,6, 2,5,2,8,4,4,6,6,2,4,2,7,4,4,7,7 };

        public void Reset()
        {
            A = X = Y = 0; S = 0xFD; I = true; C = Z = D = V = N = false;
            PC = bus.Read(0xFFFC) | bus.Read(0xFFFD) << 8;
            NmiPending = false; IrqLine = false;
        }

        int Rd(int a) { return bus.Read(a & 0xFFFF); }
        void Wr(int a, int v) { bus.Write(a & 0xFFFF, (byte)v); }
        void Push(int v) { bus.Ram[0x100 | S] = (byte)v; S = (S - 1) & 0xFF; }
        int Pop() { S = (S + 1) & 0xFF; return bus.Ram[0x100 | S]; }
        int Flags(bool b) { return (C ? 1 : 0) | (Z ? 2 : 0) | (I ? 4 : 0) | (D ? 8 : 0) | (b ? 16 : 0) | 32 | (V ? 64 : 0) | (N ? 128 : 0); }
        void SetFlags(int p) { C = (p & 1) != 0; Z = (p & 2) != 0; I = (p & 4) != 0; D = (p & 8) != 0; V = (p & 64) != 0; N = (p & 128) != 0; }
        void NZ(int v) { Z = (v & 0xFF) == 0; N = (v & 0x80) != 0; }

        void Interrupt(int vec, bool brk)
        {
            Push(PC >> 8); Push(PC & 0xFF); Push(Flags(brk)); I = true;
            PC = Rd(vec) | Rd(vec + 1) << 8;
        }

        int Imm() { int a = PC; PC = (PC + 1) & 0xFFFF; return a; }
        int Zp() { return Rd(Imm()); }
        int Zpx() { return (Rd(Imm()) + X) & 0xFF; }
        int Zpy() { return (Rd(Imm()) + Y) & 0xFF; }
        int Abs() { int l = Rd(Imm()); return l | Rd(Imm()) << 8; }
        int AbsI(int i, bool pen) { int b = Abs(); int a = (b + i) & 0xFFFF; if (pen && ((a ^ b) & 0xFF00) != 0) OpCycles++; return a; }
        int Izx() { int z = (Rd(Imm()) + X) & 0xFF; return Rd(z) | Rd((z + 1) & 0xFF) << 8; }
        int Izy(bool pen) { int z = Rd(Imm()); int b = Rd(z) | Rd((z + 1) & 0xFF) << 8; int a = (b + Y) & 0xFFFF; if (pen && ((a ^ b) & 0xFF00) != 0) OpCycles++; return a; }

        void Adc(int m) { int r = A + m + (C ? 1 : 0); V = ((A ^ r) & (m ^ r) & 0x80) != 0; C = r > 0xFF; A = r & 0xFF; NZ(A); }
        void Cmp(int r, int m) { int d = r - m; C = d >= 0; NZ(d); }
        int Asl(int v) { C = (v & 0x80) != 0; v = (v << 1) & 0xFF; NZ(v); return v; }
        int Lsr(int v) { C = (v & 1) != 0; v >>= 1; NZ(v); return v; }
        int Rol(int v) { int c = C ? 1 : 0; C = (v & 0x80) != 0; v = ((v << 1) | c) & 0xFF; NZ(v); return v; }
        int Ror(int v) { int c = C ? 0x80 : 0; C = (v & 1) != 0; v = (v >> 1) | c; NZ(v); return v; }
        void Bra(bool t) { int o = (sbyte)Rd(Imm()); if (t) { int n = (PC + o) & 0xFFFF; OpCycles += ((n ^ PC) & 0xFF00) != 0 ? 2 : 1; PC = n; } }

        // address for the regular "group one" column layout
        int Addr1(int op, bool pen)
        {
            switch (op & 0x1C)
            {
                case 0x00: return Izx();
                case 0x04: return Zp();
                case 0x08: return Imm();
                case 0x0C: return Abs();
                case 0x10: return Izy(pen);
                case 0x14: return Zpx();
                case 0x18: return AbsI(Y, pen);
                default: return AbsI(X, pen);
            }
        }
        int AddrRmw(int op)
        {
            switch (op & 0x1C)
            {
                case 0x04: return Zp();
                case 0x0C: return Abs();
                case 0x14: return Zpx();
                default: return AbsI(X, false);
            }
        }

        /// <summary>Execute one instruction (or interrupt entry). Returns CPU cycles used.</summary>
        public int Step()
        {
            if (NmiPending) { NmiPending = false; OpCycles = 7; Interrupt(0xFFFA, false); return 7; }
            if (IrqLine && !I) { OpCycles = 7; Interrupt(0xFFFE, false); return 7; }

            int op = Rd(PC); PC = (PC + 1) & 0xFFFF;
            OpCycles = Cyc[op];
            int a, v;
            switch (op)
            {
                // ---- loads / stores
                case 0xA9: case 0xA5: case 0xB5: case 0xAD: case 0xBD: case 0xB9: case 0xA1: case 0xB1: A = Rd(Addr1(op, true)); NZ(A); break;
                case 0xA2: X = Rd(Imm()); NZ(X); break;
                case 0xA6: X = Rd(Zp()); NZ(X); break;
                case 0xB6: X = Rd(Zpy()); NZ(X); break;
                case 0xAE: X = Rd(Abs()); NZ(X); break;
                case 0xBE: X = Rd(AbsI(Y, true)); NZ(X); break;
                case 0xA0: Y = Rd(Imm()); NZ(Y); break;
                case 0xA4: Y = Rd(Zp()); NZ(Y); break;
                case 0xB4: Y = Rd(Zpx()); NZ(Y); break;
                case 0xAC: Y = Rd(Abs()); NZ(Y); break;
                case 0xBC: Y = Rd(AbsI(X, true)); NZ(Y); break;
                case 0x85: case 0x95: case 0x8D: case 0x9D: case 0x99: case 0x81: case 0x91: Wr(Addr1(op, false), A); break;
                case 0x86: Wr(Zp(), X); break;
                case 0x96: Wr(Zpy(), X); break;
                case 0x8E: Wr(Abs(), X); break;
                case 0x84: Wr(Zp(), Y); break;
                case 0x94: Wr(Zpx(), Y); break;
                case 0x8C: Wr(Abs(), Y); break;
                // ---- transfers / stack
                case 0xAA: X = A; NZ(X); break;
                case 0xA8: Y = A; NZ(Y); break;
                case 0x8A: A = X; NZ(A); break;
                case 0x98: A = Y; NZ(A); break;
                case 0xBA: X = S; NZ(X); break;
                case 0x9A: S = X; break;
                case 0x48: Push(A); break;
                case 0x68: A = Pop(); NZ(A); break;
                case 0x08: Push(Flags(true)); break;
                case 0x28: SetFlags(Pop()); break;
                // ---- ALU
                case 0x09: case 0x05: case 0x15: case 0x0D: case 0x1D: case 0x19: case 0x01: case 0x11: A |= Rd(Addr1(op, true)); NZ(A); break;
                case 0x29: case 0x25: case 0x35: case 0x2D: case 0x3D: case 0x39: case 0x21: case 0x31: A &= Rd(Addr1(op, true)); NZ(A); break;
                case 0x49: case 0x45: case 0x55: case 0x4D: case 0x5D: case 0x59: case 0x41: case 0x51: A ^= Rd(Addr1(op, true)); NZ(A); break;
                case 0x69: case 0x65: case 0x75: case 0x6D: case 0x7D: case 0x79: case 0x61: case 0x71: Adc(Rd(Addr1(op, true))); break;
                case 0xE9: case 0xE5: case 0xF5: case 0xED: case 0xFD: case 0xF9: case 0xE1: case 0xF1: case 0xEB:
                    Adc(Rd(op == 0xEB ? Imm() : Addr1(op, true)) ^ 0xFF); break;
                case 0xC9: case 0xC5: case 0xD5: case 0xCD: case 0xDD: case 0xD9: case 0xC1: case 0xD1: Cmp(A, Rd(Addr1(op, true))); break;
                case 0xE0: Cmp(X, Rd(Imm())); break;
                case 0xE4: Cmp(X, Rd(Zp())); break;
                case 0xEC: Cmp(X, Rd(Abs())); break;
                case 0xC0: Cmp(Y, Rd(Imm())); break;
                case 0xC4: Cmp(Y, Rd(Zp())); break;
                case 0xCC: Cmp(Y, Rd(Abs())); break;
                case 0x24: v = Rd(Zp()); Z = (A & v) == 0; N = (v & 128) != 0; V = (v & 64) != 0; break;
                case 0x2C: v = Rd(Abs()); Z = (A & v) == 0; N = (v & 128) != 0; V = (v & 64) != 0; break;
                // ---- read-modify-write
                case 0x0A: A = Asl(A); break;
                case 0x4A: A = Lsr(A); break;
                case 0x2A: A = Rol(A); break;
                case 0x6A: A = Ror(A); break;
                case 0x06: case 0x16: case 0x0E: case 0x1E: a = AddrRmw(op); Wr(a, Asl(Rd(a))); break;
                case 0x46: case 0x56: case 0x4E: case 0x5E: a = AddrRmw(op); Wr(a, Lsr(Rd(a))); break;
                case 0x26: case 0x36: case 0x2E: case 0x3E: a = AddrRmw(op); Wr(a, Rol(Rd(a))); break;
                case 0x66: case 0x76: case 0x6E: case 0x7E: a = AddrRmw(op); Wr(a, Ror(Rd(a))); break;
                case 0xE6: case 0xF6: case 0xEE: case 0xFE: a = AddrRmw(op); v = (Rd(a) + 1) & 0xFF; NZ(v); Wr(a, v); break;
                case 0xC6: case 0xD6: case 0xCE: case 0xDE: a = AddrRmw(op); v = (Rd(a) - 1) & 0xFF; NZ(v); Wr(a, v); break;
                case 0xE8: X = (X + 1) & 0xFF; NZ(X); break;
                case 0xC8: Y = (Y + 1) & 0xFF; NZ(Y); break;
                case 0xCA: X = (X - 1) & 0xFF; NZ(X); break;
                case 0x88: Y = (Y - 1) & 0xFF; NZ(Y); break;
                // ---- flow
                case 0x10: Bra(!N); break;
                case 0x30: Bra(N); break;
                case 0x50: Bra(!V); break;
                case 0x70: Bra(V); break;
                case 0x90: Bra(!C); break;
                case 0xB0: Bra(C); break;
                case 0xD0: Bra(!Z); break;
                case 0xF0: Bra(Z); break;
                case 0x4C: PC = Abs(); break;
                case 0x6C: a = Abs(); PC = Rd(a) | Rd((a & 0xFF00) | ((a + 1) & 0xFF)) << 8; break;
                case 0x20: a = Abs(); v = (PC - 1) & 0xFFFF; Push(v >> 8); Push(v & 0xFF); PC = a; break;
                case 0x60: v = Pop(); PC = ((v | Pop() << 8) + 1) & 0xFFFF; break;
                case 0x40: SetFlags(Pop()); v = Pop(); PC = v | Pop() << 8; break;
                case 0x00: PC = (PC + 1) & 0xFFFF; Interrupt(0xFFFE, true); break;
                // ---- flags
                case 0x18: C = false; break;
                case 0x38: C = true; break;
                case 0x58: I = false; break;
                case 0x78: I = true; break;
                case 0xB8: V = false; break;
                case 0xD8: D = false; break;
                case 0xF8: D = true; break;
                // ---- NOPs (official and not)
                case 0xEA: case 0x1A: case 0x3A: case 0x5A: case 0x7A: case 0xDA: case 0xFA: break;
                case 0x80: case 0x82: case 0x89: case 0xC2: case 0xE2: case 0x04: case 0x44: case 0x64:
                case 0x14: case 0x34: case 0x54: case 0x74: case 0xD4: case 0xF4: Imm(); break;
                case 0x0C: Abs(); break;
                case 0x1C: case 0x3C: case 0x5C: case 0x7C: case 0xDC: case 0xFC: AbsI(X, true); break;
                default:
                    bus.Jammed = true; PC = (PC - 1) & 0xFFFF; break;
            }
            return OpCycles;
        }

        public void Save(BinaryWriter w)
        {
            w.Write(A); w.Write(X); w.Write(Y); w.Write(S); w.Write(PC); w.Write(Flags(false)); w.Write(NmiPending); w.Write(IrqLine);
        }
        public void Load(BinaryReader r)
        {
            A = Machine.Num(r, 0, 255); X = Machine.Num(r, 0, 255); Y = Machine.Num(r, 0, 255); S = Machine.Num(r, 0, 255); PC = Machine.Num(r, 0, 0xFFFF); SetFlags(r.ReadInt32()); NmiPending = r.ReadBoolean(); IrqLine = r.ReadBoolean();
        }
    }
}

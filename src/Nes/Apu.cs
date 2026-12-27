using System;
using System.IO;
using System.Threading;

namespace RbiSeason.Nes
{
    /// <summary>2A03 sound: two pulses, triangle, noise and DMC, mixed down to signed 16-bit mono.</summary>
    public sealed class Apu
    {
        readonly Machine nes;
        static readonly byte[] LenT = { 10,254,20,2,40,4,80,6,160,8,60,10,14,12,26,14,12,16,24,18,48,20,96,22,192,24,72,26,16,28,32,30 };
        static readonly byte[] Duty = { 0x02, 0x06, 0x1E, 0xF9 };
        static readonly int[] NoiseP = { 4,8,16,32,64,96,128,160,202,254,380,508,762,1016,2034,4068 };
        static readonly int[] DmcP = { 428,380,340,320,286,254,226,214,190,160,142,128,106,84,72,54 };

        struct Env { public bool Start, Loop, Const; public int Vol, Div, Decay; 
            public void Clock() { if (Start) { Start = false; Decay = 15; Div = Vol; } else if (Div > 0) Div--; else { Div = Vol; if (Decay > 0) Decay--; else if (Loop) Decay = 15; } }
            public int Out { get { return Const ? Vol : Decay; } } }
        struct Pulse { public Env E; public int Duty, Seq, Timer, Period, Len, SwP, SwDiv, SwSh; public bool SwOn, SwNeg, SwReload, On, One;
            public int Target { get { int c = Period >> SwSh; return SwNeg ? Period - c - (One ? 1 : 0) : Period + c; } }
            public void Sweep() { if (SwDiv == 0 && SwOn && SwSh > 0 && Period >= 8 && Target <= 0x7FF) Period = Math.Max(0, Target); if (SwDiv == 0 || SwReload) { SwDiv = SwP; SwReload = false; } else SwDiv--; }
            public int Out { get { return Len == 0 || Period < 8 || (!SwNeg && Target > 0x7FF) || ((Apu.Duty[Duty] >> Seq) & 1) == 0 ? 0 : E.Out; } } }

        Pulse p1, p2; Env ne;
        int triP, triT, triSeq, triLen, triLin, triLinR; bool triOn, triCtl, triReload;
        int nP, nT, nLen, nSh = 1; bool nOn, nMode;
        int dP = 428, dT, dAddr, dLen, dCur, dLeft, dShift, dBits = 8, dBuf, dOut; bool dIrqEn, dLoop, dHas, dSil = true, dIrq;
        int fc; bool five, fInhibit, fIrq;
        bool evenCycle;

        public int SampleRate = 48000;
        double acc, step; float sum; int cnt; float hp, hpPrev;
        public readonly short[] Buf = new short[16384]; public int Head, Tail;   // ring buffer
        // For the modern soundtrack: the same sound without the channels that play music at the moment, sample for sample beside Buf.
        public readonly short[] Rest = new short[16384]; public int Music;      // Music: channels (bits) whose next note belongs to a tune; counts from the moment the note begins
        public long Made { get { return Interlocked.Read(ref made); } } long made; int without, triRest; bool triWait, split; float restSum, rhp, rhpPrev;
        public bool Split { get { return split; } set { if (value && !split) { triRest = triSeq < 16 ? 15 - triSeq : triSeq - 16; triWait = false; } split = value; } }
        static readonly float[] PT = new float[31], TT = new float[203];
        static Apu() { for (int i = 1; i < 31; i++) PT[i] = 95.52f / (8128f / i + 100f); for (int i = 1; i < 203; i++) TT[i] = 163.67f / (24329f / i + 100f); }

        public Apu(Machine m) { nes = m; p1.One = true; step = 1789772.727 / SampleRate; }
        public void SetRate(double r) { step = 1789772.727 / r; }
        public int Available { get { return (Head - Tail) & 16383; } }

        public void Reset() { for (int i = 0x4000; i <= 0x4013; i++) if (i != 0x4009 && i != 0x400D) Write(i, 0); Write(0x4015, 0); fc = 0; five = false; fInhibit = false; fIrq = false; dIrq = false; }

        public void Write(int a, byte v)
        {
            switch (a)
            {
                case 0x4000: PulseCtl(ref p1, v); break;
                case 0x4001: PulseSw(ref p1, v); break;
                case 0x4002: p1.Period = (p1.Period & 0x700) | v; break;
                case 0x4003: p1.Period = (p1.Period & 0xFF) | (v & 7) << 8; if (p1.On) p1.Len = LenT[v >> 3]; p1.Seq = 0; p1.E.Start = true; Whose(1); break;
                case 0x4004: PulseCtl(ref p2, v); break;
                case 0x4005: PulseSw(ref p2, v); break;
                case 0x4006: p2.Period = (p2.Period & 0x700) | v; break;
                case 0x4007: p2.Period = (p2.Period & 0xFF) | (v & 7) << 8; if (p2.On) p2.Len = LenT[v >> 3]; p2.Seq = 0; p2.E.Start = true; Whose(2); break;
                case 0x4008: triCtl = (v & 0x80) != 0; triLinR = v & 0x7F; break;
                case 0x400A: triP = (triP & 0x700) | v; break;
                case 0x400B: triP = (triP & 0xFF) | (v & 7) << 8; if (triOn) triLen = LenT[v >> 3]; triReload = true; Whose(4); break;
                case 0x400C: ne.Loop = (v & 32) != 0; ne.Const = (v & 16) != 0; ne.Vol = v & 15; break;
                case 0x400E: nMode = (v & 0x80) != 0; nP = NoiseP[v & 15]; break;
                case 0x400F: if (nOn) nLen = LenT[v >> 3]; ne.Start = true; Whose(8); break;
                case 0x4010: dIrqEn = (v & 0x80) != 0; if (!dIrqEn) dIrq = false; dLoop = (v & 0x40) != 0; dP = DmcP[v & 15]; break;
                case 0x4011: dOut = v & 0x7F; break;
                case 0x4012: dAddr = 0xC000 | v << 6; break;
                case 0x4013: dLen = v * 16 + 1; break;
                case 0x4015:
                    p1.On = (v & 1) != 0; if (!p1.On) p1.Len = 0;
                    p2.On = (v & 2) != 0; if (!p2.On) p2.Len = 0;
                    triOn = (v & 4) != 0; if (!triOn) triLen = 0;
                    nOn = (v & 8) != 0; if (!nOn) nLen = 0;
                    dIrq = false; if ((v & 16) == 0) dLeft = 0; else if (dLeft == 0) { dCur = dAddr; dLeft = dLen; }
                    break;
                case 0x4017: five = (v & 0x80) != 0; fInhibit = (v & 0x40) != 0; if (fInhibit) fIrq = false; fc = 0; if (five) { Quarter(); Half(); } break;
            }
        }
        // The triangle never falls silent, it stands still at some height: coming back from the music it is held until the wave passes that height, so that nothing clicks.
        void Whose(int bit) { if (bit == 4 && (without & 4) != 0 && (Music & 4) == 0) triWait = true; without = without & ~bit | Music & bit; }
        static void PulseCtl(ref Pulse p, byte v) { p.Duty = v >> 6; p.E.Loop = (v & 32) != 0; p.E.Const = (v & 16) != 0; p.E.Vol = v & 15; }
        static void PulseSw(ref Pulse p, byte v) { p.SwOn = (v & 0x80) != 0; p.SwP = (v >> 4) & 7; p.SwNeg = (v & 8) != 0; p.SwSh = v & 7; p.SwReload = true; }

        public byte ReadStatus()
        {
            int s = (p1.Len > 0 ? 1 : 0) | (p2.Len > 0 ? 2 : 0) | (triLen > 0 ? 4 : 0) | (nLen > 0 ? 8 : 0) | (dLeft > 0 ? 16 : 0) | (fIrq ? 64 : 0) | (dIrq ? 128 : 0);
            fIrq = false; return (byte)s;
        }
        public bool Irq { get { return fIrq || dIrq; } }

        void Quarter() { p1.E.Clock(); p2.E.Clock(); ne.Clock(); if (triReload) triLin = triLinR; else if (triLin > 0) triLin--; if (!triCtl) triReload = false; }
        void Half()
        {
            if (p1.Len > 0 && !p1.E.Loop) p1.Len--; if (p2.Len > 0 && !p2.E.Loop) p2.Len--;
            if (triLen > 0 && !triCtl) triLen--; if (nLen > 0 && !ne.Loop) nLen--;
            p1.Sweep(); p2.Sweep();
        }

        public void Run(int cycles)
        {
            while (cycles-- > 0)
            {
                fc++;
                if (fc == 7457 || fc == 22371) Quarter();
                else if (fc == 14913) { Quarter(); Half(); }
                else if (!five && fc == 29829) { Quarter(); Half(); if (!fInhibit) fIrq = true; fc = -1; }
                else if (five && fc == 37281) { Quarter(); Half(); fc = -1; }

                if (triT == 0) { triT = triP; if (triLen > 0 && triLin > 0 && triP >= 2) triSeq = (triSeq + 1) & 31; } else triT--;
                evenCycle = !evenCycle;
                if (evenCycle)
                {
                    if (p1.Timer == 0) { p1.Timer = p1.Period; p1.Seq = (p1.Seq - 1) & 7; } else p1.Timer--;
                    if (p2.Timer == 0) { p2.Timer = p2.Period; p2.Seq = (p2.Seq - 1) & 7; } else p2.Timer--;
                }
                if (nT == 0) { nT = nP; int b = (nSh ^ (nSh >> (nMode ? 6 : 1))) & 1; nSh = nSh >> 1 | b << 14; } else nT--;
                if (dLeft > 0 && !dHas) { dBuf = nes.Read(dCur); dHas = true; dCur = dCur == 0xFFFF ? 0x8000 : dCur + 1; nes.StallCycles += 4; if (--dLeft == 0) { if (dLoop) { dCur = dAddr; dLeft = dLen; } else if (dIrqEn) dIrq = true; } }
                if (dT == 0)
                {
                    dT = dP - 1;
                    if (!dSil) { if ((dShift & 1) != 0) { if (dOut <= 125) dOut += 2; } else if (dOut >= 2) dOut -= 2; }
                    dShift >>= 1;
                    if (--dBits == 0) { dBits = 8; if (dHas) { dShift = dBuf; dHas = false; dSil = false; } else dSil = true; }
                }
                else dT--;

                int tri = triSeq < 16 ? 15 - triSeq : triSeq - 16;
                int noi = (nSh & 1) != 0 || nLen == 0 ? 0 : ne.Out;
                int o1 = p1.Out, o2 = p2.Out; float all = PT[o1 + o2] + TT[3 * tri + 2 * noi + dOut]; sum += all; cnt++;
                if (split)
                {
                    if (triWait && tri == triRest) triWait = false; if ((without & 4) == 0 && !triWait) triRest = tri;
                    if (without != 0 || triWait) all = PT[((without & 1) != 0 ? 0 : o1) + ((without & 2) != 0 ? 0 : o2)] + TT[3 * triRest + 2 * ((without & 8) != 0 ? 0 : noi) + dOut]; restSum += all;
                }
                acc += 1.0;
                if (acc >= step)
                {
                    acc -= step; float s = sum / cnt, q = split ? restSum / cnt : s; sum = restSum = 0; cnt = 0; rhp = 0.996f * (rhp + q - rhpPrev); rhpPrev = q;
                    hp = 0.996f * (hp + s - hpPrev); hpPrev = s;
                    int o = (int)(hp * 26000f); if (o > 32767) o = 32767; if (o < -32768) o = -32768;
                    if (Available < 16000) { Buf[Head] = (short)o; Rest[Head] = (short)Math.Max(-32768, Math.Min(32767, (int)(rhp * 26000f))); Head = (Head + 1) & 16383; Interlocked.Increment(ref made); }
                }
            }
        }

        public void Save(BinaryWriter w)
        {
            SaveP(w, p1); SaveP(w, p2); SaveE(w, ne);
            int[] s = { triP, triT, triSeq, triLen, triLin, triLinR, B(triOn), B(triCtl), B(triReload), nP, nT, nLen, nSh, B(nOn), B(nMode),
                dP, dT, dAddr, dLen, dCur, dLeft, dShift, dBits, dBuf, dOut, B(dIrqEn), B(dLoop), B(dHas), B(dSil), B(dIrq), fc, B(five), B(fInhibit), B(fIrq), B(evenCycle) };
            foreach (int i in s) w.Write(i);
        }
        static int B(bool b) { return b ? 1 : 0; }
        static void SaveE(BinaryWriter w, Env e) { w.Write(e.Start); w.Write(e.Loop); w.Write(e.Const); w.Write(e.Vol); w.Write(e.Div); w.Write(e.Decay); }
        static Env LoadE(BinaryReader r) { Env e = new Env(); e.Start = r.ReadBoolean(); e.Loop = r.ReadBoolean(); e.Const = r.ReadBoolean(); e.Vol = Machine.Num(r, 0, 15); e.Div = Machine.Num(r, 0, 15); e.Decay = Machine.Num(r, 0, 15); return e; }
        static void SaveP(BinaryWriter w, Pulse p) { SaveE(w, p.E); w.Write(p.Duty); w.Write(p.Seq); w.Write(p.Timer); w.Write(p.Period); w.Write(p.Len); w.Write(p.SwP); w.Write(p.SwDiv); w.Write(p.SwSh); w.Write(p.SwOn); w.Write(p.SwNeg); w.Write(p.SwReload); w.Write(p.On); w.Write(p.One); }
        static Pulse LoadP(BinaryReader r) { Pulse p = new Pulse(); p.E = LoadE(r); p.Duty = Machine.Num(r, 0, 3); p.Seq = Machine.Num(r, 0, 7); p.Timer = Machine.Num(r, 0, 0xFFF); p.Period = Machine.Num(r, 0, 0xFFF); p.Len = Machine.Num(r, 0, 255); p.SwP = Machine.Num(r, 0, 7); p.SwDiv = Machine.Num(r, 0, 7); p.SwSh = Machine.Num(r, 0, 7); p.SwOn = r.ReadBoolean(); p.SwNeg = r.ReadBoolean(); p.SwReload = r.ReadBoolean(); p.On = r.ReadBoolean(); p.One = r.ReadBoolean(); return p; }
        public void Load(BinaryReader r)
        {
            p1 = LoadP(r); p2 = LoadP(r); ne = LoadE(r);
            triP = Machine.Num(r, 0, 0x7FF); triT = Machine.Num(r, 0, 0x7FF); triSeq = Machine.Num(r, 0, 31); triLen = r.ReadInt32(); triLin = r.ReadInt32(); triLinR = r.ReadInt32(); triOn = r.ReadInt32() != 0; triCtl = r.ReadInt32() != 0; triReload = r.ReadInt32() != 0;
            nP = Machine.Num(r, 0, 4068); nT = Machine.Num(r, 0, 4068); nLen = r.ReadInt32(); nSh = r.ReadInt32(); nOn = r.ReadInt32() != 0; nMode = r.ReadInt32() != 0;
            dP = Machine.Num(r, 1, 428); dT = Machine.Num(r, 0, 428); dAddr = Machine.Num(r, 0, 0xFFFF); dLen = Machine.Num(r, 0, 4081); dCur = Machine.Num(r, 0, 0xFFFF); dLeft = Machine.Num(r, 0, 4081); dShift = Machine.Num(r, 0, 255); dBits = Machine.Num(r, 1, 8); dBuf = Machine.Num(r, 0, 255); dOut = Machine.Num(r, 0, 127);
            dIrqEn = r.ReadInt32() != 0; dLoop = r.ReadInt32() != 0; dHas = r.ReadInt32() != 0; dSil = r.ReadInt32() != 0; dIrq = r.ReadInt32() != 0;
            fc = r.ReadInt32(); five = r.ReadInt32() != 0; fInhibit = r.ReadInt32() != 0; fIrq = r.ReadInt32() != 0; evenCycle = r.ReadInt32() != 0;
        }
    }
}

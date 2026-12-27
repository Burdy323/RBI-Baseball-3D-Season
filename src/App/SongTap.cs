using System;
using System.Threading;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// Listens to the cartridge's sound program while it runs and tells the band what it plays, stamped with the sample at which the chip begins it.
    /// The program (called once a frame) first hands the registers of the frame before to the chip, then goes through its 37 sequences: 00-10 are effects
    /// (bat, glove, calls, crowd), 11-24 the voices of the tunes. Where two want the same channel the lower number is heard and the other one goes on counting
    /// silently; here its notes are seen all the same, so the band plays on while the chip gives a channel to an effect.
    /// </summary>
    sealed class SongTap
    {
        public const int Step = 0, Note = 1, Rest = 2, Sheet = 3, End = 4, Hush = 5;
        /// <summary>Step: A frame of the tune. Note: A voice, B note (69 = 440 Hz; drums: the byte), C frames, D the chip's envelope byte. Rest: A voice. Sheet: a tune begins or goes on: A which of Scores, B frame. End: A 1 cut off, 0 over. Hush: pause or fast forward.</summary>
        public struct Ev { public long T; public int Kind, A, B, C, D; }

        const int Flush = 0x04129, Begin = 0x04209, Play = 0x04247, Quiet = 0x04262, Glide = 0x04198;      // places in the sound program: registers to the chip, a sequence begins, a note, a rest or the end, the whistle of a flying ball
        const int State = 0x710, Slot = 0x735, Place = 0x745, Ctl = 0x755, Length = 0x765, Left = 0x775, First = 0x11, Seqs = 0x25;
        readonly Machine m; readonly byte[] ram; readonly Action<int> next; readonly Ev[] ring = new Ev[4096]; volatile int head, tail;
        public readonly Score[] Scores = { new Score(), new Score(), new Score(), new Score() }; int sheet; Score now;
        readonly int[] starts = new int[Seqs], voice = new int[Seqs], at = new int[Score.Voices]; int fresh, pos, owner; long clock; readonly bool[] over = new bool[Score.Voices]; bool hushed; readonly Ev[] wait = new Ev[64]; int waiting;
        public int TestWrong, TestNotes, TestLost;                      // for the checks: notes that were not where the sheet has them

        public Machine Of { get { return m; } } public Apu Chip { get { return m.Apu; } }
        public SongTap(Machine machine) { m = machine; ram = m.Ram; next = m.OnExec; m.Hooks[Flush] |= 2; m.Hooks[Begin] |= 2; m.Hooks[Play] |= 2; m.Hooks[Quiet] |= 2; m.Hooks[Glide] |= 2; m.OnExec = OnExec; }

        // ---- sound thread
        /// <summary>The next thing that happens before this sample, oldest first.</summary>
        public bool Take(long before, out Ev e) { int t = tail; if (t == head || ring[t].T >= before) { e = new Ev(); return false; } e = ring[t]; tail = (t + 1) & 4095; return true; }

        // ---- game thread
        void Put(int kind, int a, int b, int c, int d) { int h = head, n = (h + 1) & 4095; if (n == tail) { TestLost++; return; } ring[h].T = m.Apu.Made; ring[h].Kind = kind; ring[h].A = a; ring[h].B = b; ring[h].C = c; ring[h].D = d; head = n; }
        void Keep(int kind, int a, int b, int c, int d) { if (waiting == wait.Length) return; Ev e = new Ev(); e.Kind = kind; e.A = a; e.B = b; e.C = c; e.D = d; wait[waiting++] = e; }

        void OnExec(int o)
        {
            switch (o)
            {
                case Flush: Hand(); break;
                case Begin: { int s = ram[0xFC]; if (s >= First && s < Seqs && fresh < Seqs) starts[fresh++] = s; break; }
                case Glide: owner &= ~4; break;
                case Play:
                    {
                        int s = ram[0xFC], bit = ram[0xFB], x = m.Cpu.X; if ((ram[0xF2] & bit) == 0) owner = s >= First ? owner | bit : owner & ~bit;
                        if (s >= First && s < Seqs) { int v = Score.Channel(m.Cart, s); Keep(Note, s, Score.Pitch(m.Cart, m.Cpu.A, v), ram[Length + x] & 127, ram[Ctl + x]); } break;
                    }
                case Quiet: { int s = ram[0xFC]; if (s >= First && s < Seqs) Keep(Rest, s, ram[State + s] == 0 ? 1 : 0, 0, 0); break; }
            }
            if (next != null) next(o);
        }

        /// <summary>The registers go to the chip now: everything seen since the last time begins to sound.</summary>
        void Hand()
        {
            m.Apu.Music = owner; if (m.Cycles < clock) now = null; clock = m.Cycles; if (ram[0xF0] != 0 || m.Mute) { if (!hushed) { hushed = true; Put(Hush, 0, 0, 0, 0); } if (ram[0xF0] != 0) { waiting = 0; return; } }
            bool back = hushed && ram[0xF0] == 0 && !m.Mute; if (back) hushed = false;
            if (fresh > 0) { Open(fresh, false); fresh = 0; } else if (now != null) { pos++; if (pos >= now.End && now.Loop >= 0) { pos = now.Loop; for (int v = 0; v < Score.Voices; v++) Seek(v); } if (back) Put(Sheet, sheet, pos, 0, 0); }
            if (now == null) Adopt(); if (now == null) { waiting = 0; return; }
            if (!m.Mute) Put(Step, pos, 0, 0, 0); bool alive = false, astray = false;
            for (int i = 0; i < waiting; i++)
            {
                Ev e = wait[i]; int v = voice[e.A]; if (v < 0) continue; if (e.Kind == Rest) { if (e.B == 1) over[v] = true; if (!m.Mute) Put(Rest, v, 0, 0, 0); continue; }
                TestNotes++; int k = at[v]; while (k < now.Count[v] && now.At[v][k] < pos) k++; if (k >= now.Count[v] || now.At[v][k] != pos || now.Key[v][k] != e.B) { TestWrong++; astray = true; } if (!m.Mute) Put(Note, v, e.B, e.C, e.D);
            }
            waiting = 0; if (astray) { pos = Find(); for (int v = 0; v < Score.Voices; v++) Seek(v); Put(Sheet, sheet, pos, 0, 0); }        // another state of the machine was loaded
            for (int v = 0; v < Score.Voices; v++) if (now.Seq[v] >= 0 && ram[State + now.Seq[v]] != 0) alive = true;
            for (int v = 0; v < Score.Voices; v++)
            {
                // An effect can throw a voice out for good while the others go on (it takes the voice's place in the memory): the band then plays that voice from the sheet.
                int s = now.Seq[v]; bool lost = alive && s >= 0 && ram[State + s] == 0 && !over[v];
                for (int k = at[v]; k < now.Count[v] && now.At[v][k] <= pos; k++) { at[v] = k + 1; if (lost && now.At[v][k] == pos && !m.Mute) if (now.Key[v][k] >= 0) Put(Note, v, now.Key[v][k], now.Len[v][k], now.Ctl[v][k]); else Put(Rest, v, 0, 0, 0); }
            }
            if (alive) return; bool done = true; for (int v = 0; v < Score.Voices; v++) if (now.Seq[v] >= 0 && !over[v]) done = false; Put(End, done ? 0 : 1, 0, 0, 0); now = null;
        }

        void Seek(int v) { at[v] = 0; while (at[v] < now.Count[v] && now.At[v][at[v]] < pos) at[v]++; }
        /// <summary>A tune made of the sequences in starts begins.</summary>
        void Open(int n, bool middle)
        {
            sheet = (sheet + 1) % Scores.Length; now = Scores[sheet]; for (int i = 0; i < Seqs; i++) voice[i] = -1; if (!now.Read(m.Cart, starts, n)) { now = null; return; }
            for (int v = 0; v < Score.Voices; v++) { if (now.Seq[v] >= 0) voice[now.Seq[v]] = v; over[v] = false; } pos = 0; if (middle) pos = Find(); for (int v = 0; v < Score.Voices; v++) Seek(v); Put(Sheet, sheet, pos, 0, 0);
        }
        /// <summary>Music is playing that was not seen beginning (a saved state was loaded): find the place on the sheet.</summary>
        void Adopt() { int n = 0; for (int s = First; s < Seqs; s++) if (ram[State + s] >= 2) starts[n++] = s; if (n > 0) Open(n, true); }
        int Find()
        {
            for (int v = 0; v < Score.Voices; v++)
            {
                int s = now.Seq[v]; if (s < 0 || ram[State + s] == 0) continue; int x = -1; for (int i = 0; i < 16; i++) if (ram[Slot + i] == s) x = i; if (x < 0) continue; int len = ram[Length + x] & 127, left = ram[Left + x];
                for (int k = 0; k < now.Count[v]; k++) if (now.Pos[v][k] == ram[Place + x] && now.Len[v][k] == len) return now.At[v][k] + Math.Max(0, len - left);
            } return 0;
        }
    }
}

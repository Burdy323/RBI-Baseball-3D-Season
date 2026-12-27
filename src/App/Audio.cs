using System;
using System.Runtime.InteropServices;
using System.Threading;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>48 kHz stereo output through waveOut. What sounds is put together in Mixer.cs: the console, in the 3D game the modern band and other parts, and little menu blips.</summary>
    sealed class Audio : IDisposable
    {
        const int Block = 480, Blocks = 6; IntPtr dev; readonly IntPtr[] hdr = new IntPtr[Blocks]; readonly IntPtr[] mem = new IntPtr[Blocks]; readonly AutoResetEvent ready = new AutoResetEvent(false); Thread th; volatile bool quit;
        public bool Works; readonly short[] buf = new short[Block * 2]; readonly Mixer mixer = new Mixer(Block);
        public Apu Source { get { return mixer.Source; } set { mixer.Source = value; } } public float Volume { get { return mixer.Volume; } set { mixer.Volume = value; } }
        /// <summary>Another source of sound (see SoundPart.cs), called on the sound thread for every block until it leaves.</summary>
        public void Join(ISoundPart p) { mixer.Join(p); } public void Leave(ISoundPart p) { mixer.Leave(p); }
        /// <summary>The soundtrack of the running game: 0 the cartridge's own, 1 ballpark organ, 2 broadcast band. May be called on every frame.</summary>
        public void Music(Machine m, int which) { mixer.Music(m, which); } public void Prepare(int which) { mixer.Prepare(which); }

        public Audio()
        {
            for (int i = 0; i < Blocks; i++) { mem[i] = Marshal.AllocHGlobal(Block * 4); hdr[i] = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Native.WaveHdr))); }
            Works = Open(); if (!Works) return;     // no sound card: run silently
            th = new Thread(Loop); th.IsBackground = true; th.Priority = ThreadPriority.Highest; th.Start();
        }

        bool Open()
        {
            if (Environment.GetEnvironmentVariable("RBI_SILENT") != null) return false;
            Native.WaveFormat f = new Native.WaveFormat(); f.Tag = 1; f.Channels = 2; f.Rate = 48000; f.Bits = 16; f.Align = 4; f.Bytes = 192000; int hs = Marshal.SizeOf(typeof(Native.WaveHdr));
            if (Native.waveOutOpen(out dev, -1, ref f, ready.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000) != 0) { dev = IntPtr.Zero; return false; }
            for (int i = 0; i < Blocks; i++) { Native.WaveHdr h = new Native.WaveHdr(); h.Data = mem[i]; h.Length = Block * 4; Marshal.StructureToPtr(h, hdr[i], false); Native.waveOutPrepareHeader(dev, hdr[i], hs); } return true;
        }
        void Shut() { if (dev == IntPtr.Zero) return; Native.waveOutReset(dev); for (int i = 0; i < Blocks; i++) Native.waveOutUnprepareHeader(dev, hdr[i], Marshal.SizeOf(typeof(Native.WaveHdr))); Native.waveOutClose(dev); dev = IntPtr.Zero; }

        void Loop()
        {
            int bad = 0, hs = Marshal.SizeOf(typeof(Native.WaveHdr)), flagsAt = (int)Marshal.OffsetOf(typeof(Native.WaveHdr), "Flags"); bool[] used = new bool[Blocks]; int next = 0;
            while (!quit)
            {
                while (!quit && (!used[next] || (Marshal.ReadInt32(hdr[next], flagsAt) & 1) != 0)) { mixer.Fill(buf); Marshal.Copy(buf, 0, mem[next], Block * 2); if (Native.waveOutWrite(dev, hdr[next], hs) != 0) { used[next] = false; bad++; break; } bad = 0; used[next] = true; next = (next + 1) % Blocks; }
                ready.WaitOne(50); if (bad < 20 || quit) continue;
                bad = 0; Shut(); Array.Clear(used, 0, Blocks); next = 0; while (!quit && !Open()) Thread.Sleep(200);       // the headset or screen with the sound went away: take what Windows offers now
                Apu late = Source; if (late != null) late.Tail = late.Head; mixer.Late();       // and start with the present, not with what piled up
            }
        }

        public void Beep(double f0, double f1, int ms, float vol, int delayMs) { if (Works) mixer.Beep(f0, f1, ms, vol, delayMs); }
        public void Move() { Beep(660, 660, 28, .5f, 0); }
        public void Ok() { Beep(660, 660, 40, .6f, 0); Beep(990, 990, 70, .6f, 40); }
        public void Back() { Beep(520, 330, 70, .55f, 0); }
        public void Bad() { Beep(180, 150, 130, .7f, 0); }

        public void Dispose() { quit = true; ready.Set(); if (th != null) th.Join(500); Shut(); }
    }
}

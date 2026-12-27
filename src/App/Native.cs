using System;
using System.Runtime.InteropServices;
using System.Text;

namespace RbiSeason.App
{
    /// <summary>The handful of Windows functions the app needs. No third-party libraries.</summary>
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct PixelFormatDescriptor
        {
            public ushort Size, Version; public uint Flags; public byte PixelType, ColorBits, R, Rs, G, Gs, B, Bs, A, As, Accum, Ar, Ag, Ab, Aa, Depth, Stencil, Aux, Layer, Reserved; public uint LayerMask, VisibleMask, DamageMask;
        }
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr w);
        [DllImport("gdi32.dll")] public static extern int ChoosePixelFormat(IntPtr dc, ref PixelFormatDescriptor p);
        [DllImport("gdi32.dll")] public static extern bool SetPixelFormat(IntPtr dc, int f, ref PixelFormatDescriptor p);
        [DllImport("gdi32.dll")] public static extern bool SwapBuffers(IntPtr dc);
        [DllImport("opengl32.dll")] public static extern IntPtr wglCreateContext(IntPtr dc);
        [DllImport("opengl32.dll")] public static extern bool wglMakeCurrent(IntPtr dc, IntPtr rc);
        [DllImport("opengl32.dll")] public static extern bool wglDeleteContext(IntPtr rc);
        [DllImport("opengl32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr wglGetProcAddress(string n);
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr LoadLibrary(string n);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr GetProcAddress(IntPtr m, string n);

        // ---- sound output
        [StructLayout(LayoutKind.Sequential)] public struct WaveFormat { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra; }
        [StructLayout(LayoutKind.Sequential)] public struct WaveHdr { public IntPtr Data; public uint Length, Recorded; public IntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved; }
        [DllImport("winmm.dll")] public static extern int waveOutOpen(out IntPtr h, int dev, ref WaveFormat f, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] public static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveOutClose(IntPtr h);

        // ---- controllers
        [StructLayout(LayoutKind.Sequential)] public struct XState { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate int XInputGetStateFn(int user, out XState s);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct JoyCaps
        {
            public ushort Mid, Pid; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            public uint Xmin, Xmax, Ymin, Ymax, Zmin, Zmax, NumButtons, PeriodMin, PeriodMax, Rmin, Rmax, Umin, Umax, Vmin, Vmax, Caps, MaxAxes, NumAxes, MaxButtons;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string RegKey; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string OemVxd;
        }
        [StructLayout(LayoutKind.Sequential)] public struct JoyInfoEx { public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Res1, Res2; }
        [DllImport("winmm.dll")] public static extern uint joyGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] public static extern uint joyGetDevCapsW(IntPtr id, out JoyCaps c, int size);
        [DllImport("winmm.dll")] public static extern uint joyGetPosEx(uint id, ref JoyInfoEx i);
        [DllImport("winmm.dll")] public static extern uint joyConfigChanged(uint flags);

        // raw input is only used to recognise which joysticks are really XInput pads, so none shows up twice
        [StructLayout(LayoutKind.Sequential)] public struct RawDevice { public IntPtr Handle; public uint Type; }
        [DllImport("user32.dll")] public static extern uint GetRawInputDeviceList([Out] RawDevice[] list, ref uint count, uint size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint GetRawInputDeviceInfoW(IntPtr h, uint cmd, StringBuilder data, ref uint size);
    }
}

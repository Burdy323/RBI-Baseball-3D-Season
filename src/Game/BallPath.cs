using System;
using RbiSeason.Nes;

namespace RbiSeason.Game
{
    /// <summary>
    /// A batted ball that nobody has touched, moved on the way the cartridge does it ($C99A-$CD60): the same whole numbers, bounces, walls and seats, in the cartridge's own park and in ours. Read takes it over from the console, Step makes the next frame.
    /// </summary>
    sealed class BallPath
    {
        /// <summary>Position and height in 1/256 pixels; speeds a frame. State: 3 flies or rolls, 4 has struck a wall, 5 rolls out after a wall, 6 in the seats.</summary>
        public int Y, X, H, VY, VX, VZ, State, Curl; public bool Bounced, Foul; bool low; int clock; Grounds park; byte[] prg;
        public double Row { get { return Y / 256.0; } } public double Column { get { return X / 256.0; } } public double Height { get { return H / 256.0; } }
        public bool Rests { get { return State == 5 && VY == 0 && Math.Abs(VX) <= 1 && Math.Abs(VZ) < 8 && H < 256; } }

        public void Read(Machine m)
        {
            byte[] r = m.Ram; int b = (r[0x64] | r[0x65] << 8) & 0x7FF; prg = m.Cart.Prg; park = m.Park as Grounds; State = r[b + 1]; Y = (r[b + 2] | r[b + 3] << 8) << 8 | r[b + 6]; X = (r[b + 4] | r[b + 5] << 8) << 8 | r[b + 7]; H = (r[b + 9] | r[b + 10] << 8) << 8 | r[b + 8];
            VY = (short)(r[0x13C] | r[0x13D] << 8); VX = (short)(r[0x13E] | r[0x13F] << 8); VZ = (short)(r[0x140] | r[0x141] << 8); Curl = r[0x17E]; Bounced = r[0x17C] != 0; Foul = r[0x17B] != 0; low = r[0x9F] == 0; clock = r[1];
        }

        /// <summary>The first row behind the outfield wall and the lowest row in front of the side seats, at a column.</summary>
        public static void Limits(byte[] prg, Grounds park, int x, out int back, out int front)
        {
            if (park != null) { back = (int)Math.Ceiling(park.Back(x)); front = (int)Math.Ceiling(park.Front(x)); return; }
            int c = (x < 0x180 ? x : 0x300 - x) >> 3; if (c < 0) c = 0; back = c < 0x0C ? 0xC0 : c >= 0x2A ? 0x188 : prg[0x9F41 + c - 0x0C]; if (c >= 0x0C && back < 0xC0) back += 256; front = c < 0x0A ? 0xF0 : c >= 0x26 ? 0x10 : prg[0x9F5F + c - 0x0A];
        }

        public void Step()
        {
            clock = clock + 1 & 255; if (State == 4)
            {
                Fair(); State = 5; Bounced = true; double x = VX / 256.0, y = VY / 256.0; if (park != null && park.Reflect(Column, Row, ref x, ref y)) { VX = (short)Math.Round(x * 256); VY = (short)Math.Round(y * 256); } else { VY = -VY >> 1; VX = -VX >> 1; }
            }
            if (State == 5) { int back, front; if ((clock & 15) == 0) { VY >>= 1; if (VY == -1) VY = 0; VX >>= 2; if (VX == -1) VX = 0; } Limits(prg, park, X >> 8, out back, out front); if (Y >> 8 >= back) Y -= 256; }
            if (State != 3 && State != 5) return; int y0 = Y, x0 = X; Y = Within(Y + VY); X = Within(X + VX); H += VZ; if (H < 0) H &= 255; Meet(y0, x0); if ((clock & 3) == 0) { if (VY < 0) Curl = 0; else VY -= Curl; } VZ -= 4;
        }
        static int Within(int v) { return v < 0 ? v & 255 : v >= 0x30000 ? 0x30000 | v & 255 : v; }

        void Meet(int y0, int x0)
        {
            if (State == 5) { Ground(); return; } int y = Y >> 8, x = X >> 8, h = H >> 8, back, front; Limits(prg, park, x, out back, out front);
            if (park != null)
            {
                int what = park.Meets(x, y, Row, Column, y0 / 256.0, x0 / 256.0, Height, Bounced); if (what == 1 || what == 2) { if (what == 1) { Y = y0; X = x0; } Wall(); return; } if (what >= 256) { Fair(); if (h < what - 256) State = 6; return; }
            }
            else if (y >= back) { int m = x < 0x180 ? x : 0x300 - x, ramp = m >= 0xA0 ? 0x14 : 0x28 - (m >> 3), d = y - back & 255; if (d < ramp) { if (h < d) Wall(); } else if (Bounced) Wall(); else { Fair(); if (h < ramp + (d - ramp >> 1)) State = 6; } return; }
            int e = y - front; if (e < 0) { if (Bounced) Wall(); else { Fair(); if (h < 0x10) State = 6; } return; } if (e >= 8) Ground();
        }
        void Ground()
        {
            int y = Y >> 8; if (Bounced && (y == 0x96 || y == 0x97)) Fair(); if (H >> 8 > 0) return; Bounced = true; Fair(); low = true; VZ = Math.Abs(VZ) >> 1; int cap = State == 3 ? 0xC0 : 0x80; if (VZ >= cap) VZ = cap; else if (VZ < 8) VZ = 0;
        }
        void Fair() { if (State != 3 || Foul || low && Y >> 8 >= 0x98) return; if (2 * ((Y >> 8) - 0x60) < Math.Abs((X >> 8) - 0x180)) Foul = true; }
        void Wall() { Fair(); State = 4; }
    }
}

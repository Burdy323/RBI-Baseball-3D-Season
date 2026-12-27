using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace RbiSeason.Net
{
    /// <summary>The relay's language (protocol 1): room codes, limits, message numbers. The game, the server in the house (RoomServer) and the relay on the internet (relay/worker.js) must agree on every word of this.</summary>
    public static class Wire
    {
        public const int Protocol = 1, MaxEntry = 4096, MaxSend = 65536, MaxMessage = 131072, MaxMembers = 26, MaxEntries = 6000, MaxRoom = 8 << 20, MaxName = 16, MaxStatus = 40, Port = 19860, LanPort = 19861;
        public const int HELLO = 1, HAVE = 2, PUSH = 3, SEND = 4, STATUS = 5, ADMIN = 6, WELCOME = 65, ENTRIES = 66, ACK = 67, FROM = 68, MEMBER = 69, ERROR = 70, CLOSED = 71;
        public const int Join = 0, Create = 1, Return = 2;       // HELLO's mode; Return: only if I am a member already, never as a new one
        public const string Letters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        /// <summary>Tests: servers and searches stay inside this PC (127.0.0.1), so that no firewall asks and nothing leaves it.</summary>
        public static bool Inside = Environment.GetEnvironmentVariable("RBI_INSIDE") == "1";
        /// <summary>The last thing that went wrong inside the network code although it never should; null normally. The game goes on; tests look here.</summary>
        public static volatile string Trouble;

        /// <summary>The last letter of a code follows from the others: a mistyped or swapped letter is noticed before anybody is asked.</summary>
        static char Check(string s, int n) { int c = n; for (int i = 0; i < n; i++) c += (i + 2) * Letters.IndexOf(s[i]); return Letters[c % 31]; }
        public static string NewCode(bool league)
        {
            int n = league ? 7 : 5; StringBuilder s = new StringBuilder(8); byte[] b = new byte[1];
            using (RNGCryptoServiceProvider r = new RNGCryptoServiceProvider()) while (s.Length < n) { r.GetBytes(b); if (b[0] < 248) s.Append(Letters[b[0] % 31]); }
            return s.Append(Check(s.ToString(), n)).ToString();
        }
        /// <summary>What somebody typed, in upper case and without everything that is in no code (dash, blanks).</summary>
        public static string Tidy(string typed) { StringBuilder s = new StringBuilder(); if (typed != null) foreach (char k in typed) { char c = k >= 'a' && k <= 'z' ? (char)(k - 32) : k; if (Letters.IndexOf(c) >= 0 && s.Length < 16) s.Append(c); } return s.ToString(); }
        public static bool Good(string code) { if (code == null || code.Length != 6 && code.Length != 8) return false; foreach (char c in code) if (Letters.IndexOf(c) < 0) return false; return Check(code, code.Length - 1) == code[code.Length - 1]; }
        /// <summary>BKQ7-2MRD: easier to read out.</summary>
        public static string Show(string code) { return code == null || code.Length < 6 ? code ?? "" : code.Substring(0, code.Length / 2) + "-" + code.Substring(code.Length / 2); }
        public static bool IsLeague(string code) { return code != null && code.Length == 8; }
        public static byte[] NewSecret() { byte[] b = new byte[16]; using (RNGCryptoServiceProvider r = new RNGCryptoServiceProvider()) r.GetBytes(b); return b; }

        /// <summary>A player's name as the relay keeps it: A-Z 0-9 space . - ' and at most 16 of them. PLAYER if nothing is left.</summary>
        public static string Name(string s) { s = Clean(s, MaxName, true); return s.Length == 0 ? "PLAYER" : s; }
        public static string Status(string s) { return Clean(s, MaxStatus, false); }
        static string Clean(string s, int max, bool name)
        {
            StringBuilder t = new StringBuilder(); if (s != null) foreach (char k in s) { char c = k >= 'a' && k <= 'z' ? (char)(k - 32) : k; if (c < ' ' || c > '~' || name && !(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || " .-'".IndexOf(c) >= 0) || c == ' ' && (t.Length == 0 || t[t.Length - 1] == ' ')) continue; if (t.Length < max) t.Append(c); }
            return t.ToString().TrimEnd(' ');
        }
        /// <summary>Running check number over the entries of a log, in order. The relay sends the one of my log along with WELCOME: two PCs that wrote different things into one log are noticed for certain.</summary>
        public static uint Chain(uint h, byte[] e) { unchecked { h = (h ^ (uint)(e.Length & 255)) * 16777619u; h = (h ^ (uint)(e.Length >> 8)) * 16777619u; for (int i = 0; i < e.Length; i++) h = (h ^ e[i]) * 16777619u; return h; } }
        public const uint Chain0 = 2166136261;
        public static bool Same(byte[] a, byte[] b) { if (a == null || b == null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }

        /// <summary>What a player reads when the relay says no (upper case, at most 70 characters).</summary>
        public static string Says(int code)
        {
            switch (code)
            {
                case 1: return "THERE IS NO ROOM WITH THIS CODE"; case 2: return "THIS CODE IS ALREADY TAKEN"; case 3: return "THE ROOM IS FULL"; case 4: return "THE ROOM IS CLOSED TO NEW PLAYERS";
                case 5: return "ANOTHER PC HAS WRITTEN IN YOUR NAME, PUTTING IT TOGETHER"; case 6: return "A MESSAGE WAS TOO BIG FOR THE RELAY"; case 7: return "THE RELAY NEEDS ANOTHER VERSION OF THE GAME";
                case 8: return "A LIMIT OF THIS ROOM IS REACHED"; case 9: return "THE RELAY DOES NOT ALLOW THIS"; case 10: return "YOU ARE CONNECTED FROM ANOTHER PC OR WINDOW"; case CLOSED: return "THIS ROOM HAS BEEN DELETED"; default: return code == 0 ? "" : "THE RELAY REPORTS ERROR " + code;
            }
        }
    }

    /// <summary>Puts a message together: little endian, text = u16 length and UTF-8, blob = u32 length and bytes.</summary>
    public sealed class Pack
    {
        byte[] d; int n; public Pack() { d = new byte[64]; } public Pack(int type) : this() { U8(type); } public Pack(int type, int room) { d = new byte[Math.Max(16, room)]; U8(type); }
        public int Length { get { return n; } }
        void Room(int k) { if (n + k > d.Length) Array.Resize(ref d, Math.Max(n + k, d.Length * 2)); }
        public Pack U8(int v) { Room(1); d[n++] = (byte)v; return this; }
        public Pack U16(int v) { Room(2); d[n++] = (byte)v; d[n++] = (byte)(v >> 8); return this; }
        public Pack U32(uint v) { Room(4); for (int i = 0; i < 32; i += 8) d[n++] = (byte)(v >> i); return this; }
        public Pack U32(int v) { return U32((uint)v); }
        public Pack U64(ulong v) { return U32((uint)v).U32((uint)(v >> 32)); }
        public Pack Raw(byte[] b) { return Raw(b, 0, b.Length); }
        public Pack Raw(byte[] b, int from, int count) { Room(count); Buffer.BlockCopy(b, from, d, n, count); n += count; return this; }
        public Pack Blob(byte[] b) { b = b ?? new byte[0]; return U32(b.Length).Raw(b); }
        public Pack Str(string s) { byte[] b = Encoding.UTF8.GetBytes(s ?? ""); if (b.Length > 65535) throw new ArgumentException("text too long"); return U16(b.Length).Raw(b); }
        public byte[] Done() { byte[] r = new byte[n]; Buffer.BlockCopy(d, 0, r, 0, n); return r; }
    }

    /// <summary>
    /// Takes a message apart. Never throws and never reads or reserves more than there is: after the first thing that does not fit, Ok is false and everything reads as 0 or empty.
    /// Look at Ok (or End: all well and nothing left over) before believing any of it.
    /// </summary>
    public sealed class Unpack
    {
        readonly byte[] d; readonly int end; int p; static readonly byte[] None = new byte[0];
        public bool Ok = true; public bool End { get { return Ok && p == end; } } public int Left { get { return Ok ? end - p : 0; } }
        public Unpack(byte[] b) : this(b, 0, b == null ? 0 : b.Length) { }
        public Unpack(byte[] b, int from, int count) { d = b ?? None; p = from; end = from + count; if (from < 0 || count < 0 || end > d.Length) { Ok = false; p = end = 0; } }
        bool Has(int k) { if (!Ok || k < 0 || k > end - p) { Ok = false; return false; } return true; }
        public int U8() { return Has(1) ? d[p++] : 0; }
        public int U16() { if (!Has(2)) return 0; p += 2; return d[p - 2] | d[p - 1] << 8; }
        public uint U32() { if (!Has(4)) return 0; p += 4; return (uint)(d[p - 4] | d[p - 3] << 8 | d[p - 2] << 16 | d[p - 1] << 24); }
        public ulong U64() { ulong a = U32(); return a | (ulong)U32() << 32; }
        /// <summary>A number that counts something: more than max is an error, not a big loop.</summary>
        public int Count(int max) { uint v = U32(); if (v > (uint)max) { Ok = false; return 0; } return Ok ? (int)v : 0; }
        public byte[] Raw(int k) { if (!Has(k)) return None; byte[] r = new byte[k]; Buffer.BlockCopy(d, p, r, 0, k); p += k; return r; }
        public byte[] Rest() { return Raw(Left); }
        public byte[] Blob(int max) { int k = Count(max); return Ok ? Raw(k) : None; }
        /// <summary>Text of at most max characters.</summary>
        public string Str(int max) { int k = U16(); if (k > max * 4) Ok = false; if (!Has(k)) return ""; string s = Encoding.UTF8.GetString(d, p, k); p += k; if (s.Length > max) { Ok = false; return ""; } return s; }
    }
}

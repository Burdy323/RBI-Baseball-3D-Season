using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace RbiSeason.Net
{
    /// <summary>Asks a public server how this computer looks from outside (RFC 5389, only the one question that is needed here), and lists this computer's own addresses.</summary>
    public static class Stun
    {
        /// <summary>The only hosts that are ever asked. The test build asks nobody unless a test names a server of its own.</summary>
#if TEST
        public static string[] Hosts = { };
#else
        public static readonly string[] Hosts = { "stun.cloudflare.com:3478", "stun.l.google.com:19302" };
#endif
        const uint Cookie = 0x2112A442;

        /// <summary>The question. id: 12 random bytes, the answer has the same.</summary>
        public static byte[] Request(byte[] id) { byte[] p = new byte[20]; p[1] = 1; Put(p, 4, Cookie); Buffer.BlockCopy(id, 0, p, 8, 12); return p; }
        static void Put(byte[] p, int at, uint v) { p[at] = (byte)(v >> 24); p[at + 1] = (byte)(v >> 16); p[at + 2] = (byte)(v >> 8); p[at + 3] = (byte)v; }
        static int Two(byte[] p, int at) { return p[at] << 8 | p[at + 1]; }

        /// <summary>Reads an answer to the question with this id: the address outside. False for anything else, however broken.</summary>
        public static bool Answer(byte[] p, int n, byte[] id, out IPEndPoint seen)
        {
            seen = null; if (p == null || n > p.Length || n < 20 || Two(p, 0) != 0x0101 || p[4] != 0x21 || p[5] != 0x12 || p[6] != 0xA4 || p[7] != 0x42) return false; int len = Two(p, 2); if ((len & 3) != 0 || 20 + len > n) return false; for (int i = 0; i < 12; i++) if (p[8 + i] != id[i]) return false;
            IPEndPoint plain = null; for (int at = 20, end = 20 + len; at + 4 <= end; )
            {
                int kind = Two(p, at), size = Two(p, at + 2), v = at + 4; if (v + size > end) return false;
                if (kind == 0x0020 || kind == 0x0001)
                {   // XOR-MAPPED-ADDRESS, or MAPPED-ADDRESS from old servers: a zero, the family, the port, the address
                    int many = size >= 8 && p[v + 1] == 1 ? 4 : size >= 20 && p[v + 1] == 2 ? 16 : 0; if (many > 0)
                    {
                        int port = Two(p, v + 2); byte[] a = new byte[many]; Buffer.BlockCopy(p, v + 4, a, 0, many); if (kind == 0x0020) { port ^= 0x2112; for (int i = 0; i < many; i++) a[i] ^= p[4 + i]; }
                        IPEndPoint e = new IPEndPoint(new IPAddress(a), port); if (kind == 0x0020) { if (port != 0) seen = e; } else if (port != 0) plain = e;
                    }
                }
                at = v + (size + 3 & ~3);
            }
            if (seen == null) seen = plain; return seen != null;
        }

        /// <summary>Finds the hosts' addresses; takes its time, so only on a thread of its own.</summary>
        public static List<IPEndPoint> Find(AddressFamily family)
        {
            List<IPEndPoint> l = new List<IPEndPoint>(); foreach (string h in Hosts)
            {
                int c = h.LastIndexOf(':'), port; if (c < 1 || !int.TryParse(h.Substring(c + 1), out port)) continue;
                try { foreach (IPAddress a in Dns.GetHostAddresses(h.Substring(0, c))) if (a.AddressFamily == family) { l.Add(new IPEndPoint(a, port)); break; } } catch (SocketException) { } catch (ArgumentException) { }
            }
            return l;
        }

        /// <summary>This computer's addresses in the house (and its public ones of the new kind, IPv6). Takes its time as well.</summary>
        public static List<IPAddress> Mine()
        {
            List<IPAddress> four = new List<IPAddress>(), six = new List<IPAddress>(); try
            {
                foreach (NetworkInterface f in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (f.OperationalStatus != OperationalStatus.Up || f.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue; IPInterfaceProperties q = f.GetIPProperties(); bool gate = q.GatewayAddresses.Count > 0;
                    foreach (UnicastIPAddressInformation u in q.UnicastAddresses)
                    {
                        IPAddress a = u.Address; byte[] b = a.GetAddressBytes(); if (a.AddressFamily == AddressFamily.InterNetwork) { if (b[0] == 169 && b[1] == 254 || b[0] == 127) continue; if (gate) four.Insert(0, a); else four.Add(a); }
                        else if (a.AddressFamily == AddressFamily.InterNetworkV6 && gate && (b[0] & 0xE0) == 0x20 && u.DuplicateAddressDetectionState == DuplicateAddressDetectionState.Preferred) six.Add(a);
                    }
                }
            }
            catch (NetworkInformationException) { } catch (SocketException) { }
            List<IPAddress> l = new List<IPAddress>(); for (int i = 0; i < four.Count && i < 4; i++) l.Add(four[i]); for (int i = 0; i < six.Count && i < 2; i++) l.Add(six[i]); return l;
        }

        /// <summary>May a packet be sent there? The address comes from the other player's computer: no groups, no whole networks, nothing without a port; this computer itself only in tests.</summary>
        public static bool Fair(IPEndPoint e, bool here)
        {
            if (e == null || e.Port < 1) return false; byte[] b = e.Address.GetAddressBytes(); if (IPAddress.IsLoopback(e.Address)) return here; if (here) return false;
            if (b.Length == 4) return b[0] != 0 && b[0] != 127 && b[0] < 224 && !(b[0] == 169 && b[1] == 254); return (b[0] & 0xE0) == 0x20 || (b[0] & 0xFE) == 0xFC;
        }
    }

    /// <summary>Something that sends and receives single packets without any promise. The real one is below; the tests have one with a bad line.</summary>
    public interface IDatagrams : IDisposable
    {
        void Send(IPEndPoint to, byte[] data, int count);
        /// <summary>The next packet that has come, without waiting.</summary>
        bool Receive(out IPEndPoint from, out byte[] data);
        /// <summary>Addresses under which this computer may be reached from the house; null: not known yet.</summary>
        List<IPEndPoint> Near { get; }
        /// <summary>Servers that can tell the address outside; null: not known yet.</summary>
        List<IPEndPoint> Servers { get; }
    }

    /// <summary>UDP: one socket for the old addresses and one for the new ones where Windows has them. Nothing here ever waits; a socket that fails is given up quietly.</summary>
    public sealed class Datagrams : IDatagrams
    {
        /// <summary>Tests stay on this computer.</summary>
        public static bool OnlyHere = Wire.Inside;
        Socket four, six; readonly byte[] buf = new byte[2048]; volatile List<IPEndPoint> near, servers; volatile bool shut;

        public Datagrams()
        {
            four = Make(AddressFamily.InterNetwork, OnlyHere ? IPAddress.Loopback : IPAddress.Any); if (!OnlyHere && Socket.OSSupportsIPv6) six = Make(AddressFamily.InterNetworkV6, IPAddress.IPv6Any);
            int p4 = four == null ? 0 : ((IPEndPoint)four.LocalEndPoint).Port, p6 = six == null ? 0 : ((IPEndPoint)six.LocalEndPoint).Port; bool here = OnlyHere;
            Thread t = new Thread(delegate()
            {
                List<IPEndPoint> l = new List<IPEndPoint>(); try { if (here) { if (p4 != 0) l.Add(new IPEndPoint(IPAddress.Loopback, p4)); } else foreach (IPAddress a in Stun.Mine()) { int p = a.AddressFamily == AddressFamily.InterNetwork ? p4 : p6; if (p != 0) l.Add(new IPEndPoint(a, p)); } } catch (Exception) { }
                near = l; if (shut) return; List<IPEndPoint> s = new List<IPEndPoint>(); try { if (p4 != 0) s = Stun.Find(AddressFamily.InterNetwork); } catch (Exception) { } servers = s;
            }); t.IsBackground = true; t.Name = "addresses"; t.Start();
        }
        static Socket Make(AddressFamily f, IPAddress at)
        {
            Socket s = null; try { s = new Socket(f, SocketType.Dgram, ProtocolType.Udp); s.Blocking = false; s.Bind(new IPEndPoint(at, 0)); s.ReceiveBufferSize = 65536; try { s.IOControl(-1744830452, new byte[4], null); } catch (SocketException) { } return s; }       // the control code: a port that is closed at the other end must not become an error of ours
            catch (SocketException) { if (s != null) s.Close(); return null; }
        }
        public List<IPEndPoint> Near { get { return near; } } public List<IPEndPoint> Servers { get { return servers; } }

        public void Send(IPEndPoint to, byte[] data, int count)
        {
            Socket s = to.AddressFamily == AddressFamily.InterNetwork ? four : six; if (s == null || shut) return; try { s.SendTo(data, 0, count, SocketFlags.None, to); } catch (SocketException) { } catch (ObjectDisposedException) { }
        }
        public bool Receive(out IPEndPoint from, out byte[] data) { return Take(four, out from, out data) || Take(six, out from, out data); }
        bool Take(Socket s, out IPEndPoint from, out byte[] data)
        {
            from = null; data = null; if (s == null || shut) return false; EndPoint e = new IPEndPoint(s.AddressFamily == AddressFamily.InterNetwork ? IPAddress.Any : IPAddress.IPv6Any, 0);
            for (int k = 0; k < 8; k++) try { if (s.Available <= 0) return false; int n = s.ReceiveFrom(buf, ref e); from = (IPEndPoint)e; data = new byte[n]; Buffer.BlockCopy(buf, 0, data, 0, n); return true; } catch (SocketException x) { if (x.SocketErrorCode == SocketError.WouldBlock) return false; } catch (ObjectDisposedException) { return false; }       // too large: thrown away, on to the next one
            return false;
        }
        public void Dispose() { shut = true; try { if (four != null) four.Close(); if (six != null) six.Close(); } catch (SocketException) { } }
    }
}

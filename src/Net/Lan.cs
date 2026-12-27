using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;

namespace RbiSeason.Net
{
    /// <summary>Finds the games that other PCs in the house offer: a short question to everybody in the network (UDP port 19861), answered by every RoomServer that has announced a room.</summary>
    public static class Lan
    {
        /// <summary>A room somebody in the house has announced. Address and Code are what Room needs; Host: the PC's or player's name.</summary>
        public sealed class Found { public string Address = "", Code = "", Name = "", Kind = "", Host = ""; internal int Round; }
        static readonly object gate = new object(); static readonly List<Found> seen = new List<Found>(); static bool busy; static int round;

        /// <summary>Starts one search (a second and a half), or does nothing while one is running. Call it every few seconds as long as the list is on the screen.</summary>
        public static void Look()
        {
            lock (gate) { if (busy) return; busy = true; round++; }
            Thread t = new Thread(delegate() { try { Search(); } catch (Exception e) { Wire.Trouble = e.ToString(); } lock (gate) { busy = false; seen.RemoveAll(delegate(Found f) { return f.Round < round - 1; }); } }, 262144); t.IsBackground = true; t.Name = "look for rooms"; t.Start();
        }
        public static bool Looking { get { lock (gate) return busy; } }
        /// <summary>What has been found so far. A room that did not answer twice in a row is gone.</summary>
        public static List<Found> Seen() { lock (gate) return new List<Found>(seen); }

        static void Search()
        {
            byte[] r = new byte[4]; using (RNGCryptoServiceProvider g = new RNGCryptoServiceProvider()) g.GetBytes(r); uint ask = BitConverter.ToUInt32(r, 0); byte[] q = new Pack().U32(Question).U8(1).U32(ask).Raw(new byte[7]).Done();
            List<Socket> ears = new List<Socket>(); List<IPAddress> to = new List<IPAddress>();
            try
            {
                Open(ears, to, IPAddress.Loopback, IPAddress.Loopback); if (!Wire.Inside) foreach (IPAddress[] n in Nets()) Open(ears, to, n[0], n[1]);          // one socket for each network card, so that the question goes out on all of them
                Stopwatch w = Stopwatch.StartNew(); int asked = 0; byte[] b = new byte[2048];
                while (w.ElapsedMilliseconds < 1500 && ears.Count > 0)
                {
                    if (w.ElapsedMilliseconds >= asked * 400 && asked < 3) { asked++; for (int i = 0; i < ears.Count; i++) try { ears[i].SendTo(q, new IPEndPoint(to[i], Wire.LanPort)); } catch (SocketException) { } }
                    List<Socket> l = new List<Socket>(ears); Socket.Select(l, null, null, 50000);
                    foreach (Socket s in l) { EndPoint who = new IPEndPoint(IPAddress.Any, 0); int n; try { n = s.ReceiveFrom(b, ref who); } catch (SocketException) { continue; } Heard(new Unpack(b, 0, n), ask, ((IPEndPoint)who).Address); }
                }
            }
            finally { foreach (Socket s in ears) s.Close(); }
        }
        static void Open(List<Socket> ears, List<IPAddress> to, IPAddress mine, IPAddress all) { Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); try { s.EnableBroadcast = true; Calm(s); s.Bind(new IPEndPoint(mine, 0)); ears.Add(s); to.Add(all); } catch (SocketException) { s.Close(); } }
        static void Heard(Unpack u, uint ask, IPAddress who)
        {
            if (u.U32() != Reply0 || u.U8() != 1 || u.U32() != ask) return; int port = u.U16(); string host = Wire.Name(u.Str(64)); if (!u.Ok || port == 0) return;
            while (u.Left > 0)
            {
                Found f = new Found(); f.Code = u.Str(8); f.Name = Wire.Status(u.Str(64)); f.Kind = Wire.Status(u.Str(64)); f.Host = host; f.Address = "ws://" + who + ":" + port; if (!u.Ok || !Wire.Good(f.Code)) return;
                lock (gate) { f.Round = round; int i = seen.FindIndex(delegate(Found o) { return o.Code == f.Code; }); if (i < 0) { if (seen.Count < 50) seen.Add(f); } else if (seen[i].Round < round || !IPAddress.IsLoopback(who)) seen[i] = f; }
            }
        }

        const uint Question = 0x53494252, Reply0 = 0x52494252;      // "RBIS", "RBIR"
        internal static bool Asks(byte[] b, int n, out uint ask) { Unpack u = new Unpack(b, 0, n); bool mine = u.U32() == Question && u.U8() == 1; ask = u.U32(); return mine && u.Ok; }
        internal static Pack Reply(uint ask, int port, string host) { return new Pack().U32(Reply0).U8(1).U32(ask).U16(port).Str(host); }
        /// <summary>Windows reports "nobody listens there" as an error of the next receive; we do not want to know.</summary>
        internal static void Calm(Socket s) { try { s.IOControl(-1744830452, new byte[4], null); } catch (SocketException) { } }
        /// <summary>An address inside a house (or this PC): only those get an answer.</summary>
        public static bool Near(IPAddress a) { byte[] b = a.GetAddressBytes(); return b.Length == 4 && (b[0] == 127 || b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 169 && b[1] == 254 || b[0] == 100 && b[1] >= 64 && b[1] < 128); }

        /// <summary>This PC's own IPv4 addresses, each with the address that reaches everybody in that network; the card that leads to the internet comes first.</summary>
        public static List<IPAddress[]> Nets()
        {
            List<IPAddress[]> l = new List<IPAddress[]>(), rest = new List<IPAddress[]>();
            try
            {
                foreach (NetworkInterface c in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (c.OperationalStatus != OperationalStatus.Up || c.NetworkInterfaceType == NetworkInterfaceType.Loopback || c.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    IPInterfaceProperties p = c.GetIPProperties(); bool way = false; foreach (GatewayIPAddressInformation g in p.GatewayAddresses) if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) way = true;
                    foreach (UnicastIPAddressInformation u in p.UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue; byte[] a = u.Address.GetAddressBytes(), m = u.IPv4Mask == null ? new byte[4] : u.IPv4Mask.GetAddressBytes(), b = new byte[4]; bool none = m[0] == 0; for (int i = 0; i < 4; i++) b[i] = none ? (byte)255 : (byte)(a[i] | ~m[i]);
                        (way && a[0] != 169 ? l : rest).Add(new IPAddress[] { u.Address, new IPAddress(b) });
                    }
                }
            }
            catch (NetworkInformationException) { }
            l.AddRange(rest); try { using (Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)) { s.Connect(IPAddress.Parse("192.0.2.1"), 9); IPAddress best = ((IPEndPoint)s.LocalEndPoint).Address; int k = l.FindIndex(delegate(IPAddress[] a) { return a[0].Equals(best); }); if (k > 0) { IPAddress[] a = l[k]; l.RemoveAt(k); l.Insert(0, a); } } } catch (SocketException) { }          // asks Windows which card leads outside; nothing is sent
            return l;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;

namespace RbiSeason.Net
{
    /// <summary>
    /// The line between the two players of one live game. Small packets go straight from PC to PC as soon as that works, otherwise through the room; a packet may be lost, come late or come twice. Letters (Reliable) always go through the room
    /// and are repeated until the other side has them, also over a break of the connection. Everything happens in Poll, on the thread that calls it, and nothing ever waits; only Hear may be called from any thread.
    /// Whoever does not know the session number and the number this side has given to its partner through the room gets no answer and is not listened to.
    /// </summary>
    public sealed class PeerLink : IDisposable
    {
        // Through the room, first byte of the message, then the session: 1 a packet, 2 a letter, 3 my addresses, 4 letters received. 5 to 15 are free.
        const byte RoomPacket = 1, RoomLetter = 2, RoomPlaces = 3, RoomReceipt = 4;
        // From PC to PC: a mark, the kind, the session, the receiver's own number, time stamps (6 bytes), then the packet.
        const byte Mark = 0xB7, Probe = 1, Packet = 2, Reply = 3; const int Head = 16; const ushort Never = 0xFFFF;
        public const int MostLetter = 60000, MostPacket = 1100; const double Dead = 1.0;

        /// <summary>Seconds; tests run it faster than the world does. Open: where the packets go out.</summary>
        public static Func<double> Clock = Watch(); public static Func<IDatagrams> Open = delegate { return new Datagrams(); };
        static Func<double> Watch() { Stopwatch w = Stopwatch.StartNew(); return delegate { return w.Elapsed.TotalSeconds; }; }

        /// <summary>One way to the other computer: an address of his, or the room (At null).</summary>
        sealed class Path
        {
            public IPEndPoint At; public ushort Theirs; public double Came = -99, Proven = -99, Sent = -99, Answered = -99, Rtt, Dev; public bool Known; int samples;        // Theirs: his last time stamp, Came: when; Proven: he has heard me then
            public void Took(double now, ushort stamp, ushort echo, ushort hold)
            {
                Theirs = stamp; Came = now; if (hold == Never || hold > 4000) return; double took = (ushort)(Ms(now) - echo - hold) / 1000.0; if (took > 5) return; Proven = Math.Max(Proven, now - hold / 1000.0 - took / 2);
                if (samples < 9) { samples++; if (!Known || took < Rtt) { Known = true; Rtt = took; Dev = took / 8; } }       // the first answers may have waited for the other program to begin
                else { Dev += (Math.Abs(took - Rtt) - Dev) * .1; Rtt += (took - Rtt) * .1; }
            }
            public void Stamp(byte[] p, int at, double now) { double held = (now - Came) * 1000; Two(p, at, Ms(now)); Two(p, at + 2, Theirs); Two(p, at + 4, held > 60000 ? Never : (ushort)held); }
        }
        static ushort Ms(double t) { return (ushort)(long)(t * 1000); }
        static void Two(byte[] p, int at, int v) { p[at] = (byte)v; p[at + 1] = (byte)(v >> 8); } static ushort Two(byte[] p, int at) { return (ushort)(p[at] | p[at + 1] << 8); }
        static void Four(byte[] p, int at, uint v) { p[at] = (byte)v; p[at + 1] = (byte)(v >> 8); p[at + 2] = (byte)(v >> 16); p[at + 3] = (byte)(v >> 24); } static uint Four(byte[] p, int at) { return (uint)(p[at] | p[at + 1] << 8 | p[at + 2] << 16 | p[at + 3] << 24); }
        static uint Chance() { byte[] b = new byte[4]; using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(b); uint v = Four(b, 0); return v == 0 ? 1 : v; }

        readonly IRoom room; readonly int other; readonly uint session, tag = Chance(), life = Chance(); readonly bool direct; IDatagrams net; bool shut;
        readonly object gate = new object(); readonly Queue<byte[]> heard = new Queue<byte[]>(); readonly Queue<byte[]> packets = new Queue<byte[]>(), letters = new Queue<byte[]>();
        readonly Path relay = new Path(); readonly List<Path> paths = new List<Path>(); Path best; double born, lastHeard, news = -99, lastDirect = -99, reopened; bool online;

        public PeerLink(IRoom room, int other, uint session, bool direct) { this.room = room; this.other = other; this.session = session; this.direct = direct; born = lastHeard = reopened = Clock(); online = RoomUp; if (direct) Socket(); }
        void Socket() { try { net = Open(); } catch (Exception) { net = null; } asked.Clear(); mine.Clear(); version++; }

        bool RoomUp { get { return room.State == RoomState.Online; } }
        /// <summary>Is the way through the room open: am I there, and is he?</summary>
        public bool There { get { if (!RoomUp) return false; Member m = room.Find(other); return m == null || m.Online; } }
        /// <summary>DIRECT from PC to PC, RELAY through the room, or empty: at the moment there is no way.</summary>
        public string Route { get { return best != null ? "DIRECT" : There ? "RELAY" : ""; } }
        public bool Direct { get { return best != null; } }
        /// <summary>Seconds there and back on the way in use, and how much that varies; 0 as long as it is not known. Silent: since he was heard last.</summary>
        public double Rtt { get { return (best ?? relay).Rtt; } } public double Jitter { get { return (best ?? relay).Dev; } } public double Silent { get { return Clock() - lastHeard; } }
        public bool Timed { get { return (best ?? relay).Known; } }
        /// <summary>Letters of mine that have not been confirmed yet.</summary>
        public int Pending { get { return outbox.Count; } }
#if TEST
        public string State() { string t = Route + " tag " + (hisTag & 255) + " v" + version + " told " + told + " his " + his1 + " mine " + mine.Count; foreach (Path p in paths) t += " | " + p.At + (p.Known ? " known" : "") + " came " + (Clock() - p.Came).ToString("0") + " proven " + (Clock() - p.Proven).ToString("0"); return t; }
#endif
        public int SentDirect, SentRelay, Strangers;       // for tests and for the curious

        // ------------------------------------------------------------------ the room's messages

        /// <summary>A message from the room whose first byte is 1 to 15. From any thread.</summary>
        public void Hear(int from, byte[] data) { if (from != other || data == null || data.Length < 5 || data.Length > 65536 || data[0] < RoomPacket || data[0] > RoomReceipt || Four(data, 1) != session) return; lock (gate) { if (heard.Count < 600) heard.Enqueue(data); } }

        void Listen(double now)
        {
            for (int k = 0; k < 600; k++)
            {
                byte[] d; lock (gate) { if (heard.Count == 0) return; d = heard.Dequeue(); } lastHeard = now; switch (d[0])
                {
                    case RoomPacket: if (d.Length < 11) break; relay.Took(now, Two(d, 5), Two(d, 7), Two(d, 9)); if (d.Length > 11) Give(d, 11); break;
                    case RoomLetter: Letter(d); break;
                    case RoomPlaces: Places(d, now); break;
                    case RoomReceipt: if (d.Length >= 13 && Four(d, 5) == life) { uint next = Four(d, 9); while (outbox.Count > 0 && outbox[0].No < next) outbox.RemoveAt(0); } break;
                }
            }
        }
        void Give(byte[] d, int at) { if (d.Length - at > MostPacket) return; byte[] p = new byte[d.Length - at]; Buffer.BlockCopy(d, at, p, 0, p.Length); if (packets.Count >= 600) packets.Dequeue(); packets.Enqueue(p); }

        public void Send(byte[] packet)
        {
            if (shut || packet.Length > MostPacket) return; double now = Clock(); if (best != null) { Out(best, Packet, packet, now); if (now - best.Came < .25 || now - relay.Sent < .032) return; }       // he has not been heard for a quarter of a second: through the room as well (at most 30 a second), until it is clear which way is open
            Relay(packet, now);
        }
        void Relay(byte[] packet, double now) { if (!There) return; byte[] d = new byte[11 + packet.Length]; d[0] = RoomPacket; Four(d, 1, session); relay.Stamp(d, 5, now); Buffer.BlockCopy(packet, 0, d, 11, packet.Length); relay.Sent = now; SentRelay++; room.Send(other, d); }
        public bool Receive(out byte[] packet) { packet = packets.Count > 0 ? packets.Dequeue() : null; return packet != null; }

        // ------------------------------------------------------------------ letters

        struct Post { public uint No; public byte[] Data; public double Sent; } readonly List<Post> outbox = new List<Post>(); uint next, expect, his; bool met;

        /// <summary>Through the room, in order, each exactly once, and again and again until it has arrived.</summary>
        public void Reliable(byte[] data) { if (shut || data.Length > MostLetter || outbox.Count >= 64) return; Post p = new Post(); p.No = next++; p.Data = data; p.Sent = -99; outbox.Add(p); Mail(Clock(), false); }
        /// <summary>The next letter of the other side.</summary>
        public bool Letter(out byte[] data) { data = letters.Count > 0 ? letters.Dequeue() : null; return data != null; }

        void Mail(double now, bool all)
        {
            if (!There) return; for (int i = 0; i < outbox.Count; i++)
            {
                Post p = outbox[i]; if (!all && now - p.Sent < 3 + relay.Rtt * 2) continue; byte[] d = new byte[17 + p.Data.Length]; d[0] = RoomLetter; Four(d, 1, session); Four(d, 5, life); Four(d, 9, outbox[0].No); Four(d, 13, p.No); Buffer.BlockCopy(p.Data, 0, d, 17, p.Data.Length); room.Send(other, d); p.Sent = now; outbox[i] = p;
            }
        }
        void Letter(byte[] d)
        {
            if (d.Length < 17) return; uint life = Four(d, 5), first = Four(d, 9), no = Four(d, 13); if (!met || life != his) { met = true; his = life; expect = first; } if (first > expect) expect = first;
            if (no == expect && letters.Count < 64) { byte[] p = new byte[d.Length - 17]; Buffer.BlockCopy(d, 17, p, 0, p.Length); letters.Enqueue(p); expect++; }
            if (There) { byte[] r = new byte[13]; r[0] = RoomReceipt; Four(r, 1, session); Four(r, 5, his); Four(r, 9, expect); room.Send(other, r); }
        }

        // ------------------------------------------------------------------ addresses

        sealed class Question { public IPEndPoint To; public byte[] Id = new byte[12]; public double At = -99; public int Times; public bool Done; }
        readonly List<Question> asked = new List<Question>(); readonly List<IPEndPoint> mine = new List<IPEndPoint>(); List<IPEndPoint> places = new List<IPEndPoint>(); byte version, sent, told, his1; uint hisTag; double lastPlaces = -99; bool owe;       // version: of my list, sent: the one that went out last, told: the one he has; his1: the version of his that I have; owe: he does not know that yet

        /// <summary>My addresses change hands through the room; the list goes out again until he confirms that he has this version.</summary>
        void Tell(double now)
        {
            if (!There || net.Near == null || told == version && !owe || now - lastPlaces < (owe || sent != version ? .2 : now - born < 60 ? 2 : 10)) return; lastPlaces = now; sent = version; owe = false;
            List<byte> d = new List<byte>(); d.Add(RoomPlaces); byte[] q = new byte[4]; Four(q, 0, session); d.AddRange(q); Four(q, 0, tag); d.AddRange(q); d.Add(version); d.Add(his1); d.Add((byte)(mine.Count | (told != version ? 128 : 0))); foreach (IPEndPoint e in mine) { byte[] a = e.Address.GetAddressBytes(); d.Add((byte)a.Length); d.AddRange(a); d.Add((byte)e.Port); d.Add((byte)(e.Port >> 8)); } room.Send(other, d.ToArray());
        }

        void Places(byte[] d, double now)
        {
            if (!direct || d.Length < 12) return; uint t = Four(d, 5); byte v = d[9], has = d[10]; int n = d[11] & 15, at = 12; bool ask = (d[11] & 128) != 0; if (n > 12) return; List<IPEndPoint> l = new List<IPEndPoint>();
            for (int i = 0; i < n; i++)
            {
                if (at >= d.Length) return; int size = d[at++]; if (size != 4 && size != 16 || at + size + 2 > d.Length) return; byte[] a = new byte[size]; Buffer.BlockCopy(d, at, a, 0, size); at += size; IPEndPoint e = new IPEndPoint(new IPAddress(a), Two(d, at)); at += 2; if (Stun.Fair(e, Datagrams.OnlyHere)) l.Add(e);
            }
            if (t != hisTag || v != his1) { if (t != hisTag) { paths.Clear(); best = null; } news = now; places = l; foreach (IPEndPoint e in l) Way(e, true); } hisTag = t; his1 = v; told = has; owe = ask;
        }
        Path Way(IPEndPoint e, bool make) { foreach (Path p in paths) if (p.At.Equals(e)) return p; if (!make) return null; if (paths.Count >= 16) { int k = -1; for (int i = 0; i < paths.Count; i++) if (paths[i] != best && !paths[i].Known && (k < 0 || paths[i].Came < paths[k].Came)) k = i; if (k < 0) return null; paths.RemoveAt(k); } Path q = new Path(); q.At = e; paths.Add(q); return q; }

        void Ask(double now)
        {
            List<IPEndPoint> near = net.Near, s = net.Servers; if (near != null && mine.Count == 0 && near.Count > 0) { foreach (IPEndPoint e in near) if (mine.Count < 8) mine.Add(e); version++; }
            if (s != null && asked.Count == 0) foreach (IPEndPoint e in s) { if (asked.Count == 4) break; Question q = new Question(); q.To = e; using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(q.Id); asked.Add(q); }
            foreach (Question q in asked) { bool again = q.Done && best == null && now - reopened < 180 && now - q.At > 20; if (!again && (q.Done || q.Times >= 7 || now - q.At < .5)) continue; q.At = now; q.Times++; byte[] p = Stun.Request(q.Id); net.Send(q.To, p, p.Length); }
        }

        void Arrivals(double now)
        {
            for (int k = 0; k < 400; k++)
            {
                IPEndPoint from; byte[] d; if (!net.Receive(out from, out d)) return; if (d.Length >= 20 && d[0] == 1 && d[1] == 1) { foreach (Question q in asked) { IPEndPoint seen; if (!q.To.Equals(from) || !Stun.Answer(d, d.Length, q.Id, out seen)) continue; q.Done = true; if (!mine.Contains(seen) && mine.Count < 12) { mine.Add(seen); version++; } } continue; }
                if (d.Length < Head || d[0] != Mark || Four(d, 2) != session || Four(d, 6) != tag || d[1] < Probe || d[1] > Reply) { Strangers++; continue; }
                Path p = Way(from, true); if (p == null) continue; lastHeard = now; p.Took(now, Two(d, 10), Two(d, 12), Two(d, 14)); if (d[1] == Probe && now - p.Answered > .015) { p.Answered = now; Out(p, Reply, null, now); } if (d[1] == Packet && d.Length > Head) Give(d, Head);
            }
        }
        void Out(Path p, byte kind, byte[] data, double now)
        {
            if (net == null || hisTag == 0) return; int n = data == null ? 0 : data.Length; byte[] d = new byte[Head + n]; d[0] = Mark; d[1] = kind; Four(d, 2, session); Four(d, 6, hisTag); p.Stamp(d, 10, now); if (n > 0) Buffer.BlockCopy(data, 0, d, Head, n); p.Sent = now; if (kind == Packet) SentDirect++; net.Send(p.At, d, d.Length);
        }

        /// <summary>Knocks at all his addresses at once, so that both routers let the other side in; keeps the ways that work awake.</summary>
        void Knock(double now)
        {
            if (hisTag == 0) return; double since = now - news; foreach (Path p in paths)
            {
                bool good = now - p.Proven < Dead * 3; double gap = p == best ? .25 : good ? .9 : since < 8 ? .15 : since < 40 ? 1 : 8; if (now - p.Sent >= gap) Out(p, Probe, null, now);
            }
        }

        void Choose(double now)
        {
            if (best != null && now - best.Proven > Dead) best = null; foreach (Path p in paths) if (p.Known && now - p.Proven < Dead * .6 && (best == null || p != best && p.Rtt < best.Rtt * .6 - .002)) best = p; if (best != null) lastDirect = now;
        }

        // ------------------------------------------------------------------

        /// <summary>Once a picture, also while the window is away.</summary>
        public void Poll()
        {
            if (shut) return; double now = Clock(); Listen(now); bool up = There; if (up && !online) { Mail(now, true); lastPlaces = -99; } online = up;
            if (direct)
            {   // the net has changed under us (another network, a computer that has slept): new sockets, new addresses
                if (best == null && lastDirect > 0 && now - lastDirect > 4 && now - reopened > 20 || net == null && now - reopened > 20) { reopened = now; if (net != null) net.Dispose(); paths.Clear(); foreach (IPEndPoint e in places) Way(e, true); lastDirect = -99; Socket(); news = now; }
                if (net != null) { Ask(now); Arrivals(now); Tell(now); Knock(now); } Choose(now);
            }
            Mail(now, false);
        }
        public void Dispose() { if (shut) return; shut = true; if (net != null) net.Dispose(); net = null; best = null; }
    }
}

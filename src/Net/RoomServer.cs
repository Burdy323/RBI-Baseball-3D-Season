using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace RbiSeason.Net
{
    /// <summary>
    /// The relay inside the game, for players in one house (or with a forwarded port): the same rooms, the same protocol and the same answers as the relay on the internet (relay/worker.js); whoever changes one changes the other.
    /// Rooms are kept in the folder, one small file each. An entry is on the disk before it is acknowledged; a file that was cut off by a crash is good again up to the last whole record.
    /// Locks, always taken in this order: halls (list of rooms, coming and going), Hall.Disk (writing), Hall.Gate (who is here, the logs), Conn.q (what still has to go out). Nothing waits for a network while it holds one.
    /// </summary>
    public sealed class RoomServer : IDisposable
    {
        const int MaxSockets = 100, MaxRooms = 500, Batch = 60000, Helping = 524288, MaxQueue = 4 << 20, HelloTime = 10000, Silent = 75000;
        readonly string folder; readonly int wanted; readonly Dictionary<string, Hall> halls = new Dictionary<string, Hall>(); readonly List<Conn> conns = new List<Conn>(); readonly Dictionary<string, string[]> announced = new Dictionary<string, string[]>();
        TcpListener ear; Timer broom; Socket voice; volatile bool closed; string host = "";
        public RoomServer(int port, string folder) { wanted = port; this.folder = folder; HostName = Environment.MachineName; }
        /// <summary>The port it really has: the wanted one, or one of the next ones if another program has taken that. 0 before Start.</summary>
        public int Port { get; private set; }
        /// <summary>Shown to others in the house who look for games.</summary>
        public string HostName { get { return host; } set { host = Wire.Name(value); } }
        /// <summary>For the program itself, whatever the network does.</summary>
        public string LocalAddress { get { return "ws://127.0.0.1:" + Port; } }
        public int Connections { get { lock (conns) return conns.Count; } }
        static long Now { get { return Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency; } }

        /// <summary>Addresses of this PC in the house, the likeliest first.</summary>
        public string[] Addresses { get { string[] k = known; if (k != null && Now - knownAt < 5000) return k; List<string> l = new List<string>(); if (!Wire.Inside) foreach (IPAddress[] a in Lan.Nets()) l.Add("ws://" + a[0] + ":" + Port); if (l.Count == 0) l.Add(LocalAddress); knownAt = Now; return known = l.ToArray(); } } string[] known; long knownAt;

        /// <summary>Begins to listen. False: problem says why, for the player.</summary>
        public bool Start(out string problem)
        {
            problem = ""; if (ear != null) return true;
            try { Directory.CreateDirectory(folder); } catch (Exception e) { if (!Ill(e)) throw; problem = "THE FOLDER FOR ROOMS CANNOT BE WRITTEN"; return false; }
            for (int i = 0; i < 6 && ear == null; i++)
            {
                TcpListener t = new TcpListener(Wire.Inside ? IPAddress.Loopback : IPAddress.Any, wanted == 0 ? 0 : wanted + i); t.ExclusiveAddressUse = true;
                try { t.Start(32); ear = t; Port = ((IPEndPoint)t.LocalEndpoint).Port; } catch (SocketException) { t.Stop(); }
            }
            if (ear == null) { problem = "NO FREE PORT NEAR " + wanted + " ON THIS PC"; return false; }
            Go(Accept, "rooms"); broom = new Timer(delegate { try { Sweep(); } catch (Exception e) { Wire.Trouble = Ill(e) ? Wire.Trouble : e.ToString(); } }, null, 0, 1800000);
            try { voice = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); voice.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); Lan.Calm(voice); voice.Bind(new IPEndPoint(Wire.Inside ? IPAddress.Loopback : IPAddress.Any, Wire.LanPort)); Go(Answer, "rooms lan"); }
            catch (SocketException) { if (voice != null) voice.Close(); voice = null; }          // nobody finds us by himself then; the address still works
            return true;
        }
        static void Go(ThreadStart f, string name) { Thread t = new Thread(f, 262144); t.IsBackground = true; t.Name = name; t.Start(); }
        /// <summary>Something is wrong with the disk, not with the program.</summary>
        static bool Ill(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException || e is NotSupportedException || e is ArgumentException; }

        /// <summary>Others in the house see this room when they look for games; Hush takes it off the list.</summary>
        public void Announce(string code, string name, string kind) { lock (announced) announced[code] = new string[] { Wire.Status(name), Wire.Status(kind) }; }
        public void Hush(string code) { lock (announced) announced.Remove(code); }
        void Answer()
        {
            byte[] b = new byte[512]; long at = 0; int few = 0;
            while (!closed)
            {
                EndPoint who = new IPEndPoint(IPAddress.Any, 0); int n; try { n = voice.ReceiveFrom(b, ref who); } catch (SocketException) { if (closed) return; Thread.Sleep(20); continue; } catch (ObjectDisposedException) { return; }
                uint ask; if (!Lan.Asks(b, n, out ask) || !Lan.Near(((IPEndPoint)who).Address)) continue; long now = Now; if (now - at > 1000) { at = now; few = 0; } if (++few > 50) continue;
                Pack p = Lan.Reply(ask, Port, host); int count = 0; List<KeyValuePair<string, string[]>> l; lock (announced) l = new List<KeyValuePair<string, string[]>>(announced); foreach (KeyValuePair<string, string[]> a in l) if (count < 10) { p.Str(a.Key).Str(a.Value[0]).Str(a.Value[1]); count++; }
                if (count > 0) { byte[] d = p.Done(); try { voice.SendTo(d, who); } catch (SocketException) { } catch (ObjectDisposedException) { return; } }
            }
        }

        void Accept()
        {
            while (!closed)
            {
                Socket s; try { s = ear.AcceptSocket(); } catch (SocketException) { if (closed) return; Thread.Sleep(50); continue; } catch (ObjectDisposedException) { return; } catch (InvalidOperationException) { return; }
                Conn c = new Conn(this, s); bool room; lock (conns) { room = conns.Count < MaxSockets && !closed; if (room) conns.Add(c); }
                if (!room) { c.Cut(); continue; } try { Go(c.Work, "room guest"); } catch (OutOfMemoryException) { lock (conns) conns.Remove(c); c.Cut(); }
            }
        }

        /// <summary>Deletes exhibition rooms a day after the last visit and leagues after 400 days. The date of the file is the last visit.</summary>
        void Sweep()
        {
            foreach (string f in Directory.GetFiles(folder, "*.room"))
            {
                string code = Path.GetFileNameWithoutExtension(f); if (!Wire.Good(code) || DateTime.UtcNow - File.GetLastWriteTimeUtc(f) < TimeSpan.FromDays(Wire.IsLeague(code) ? 400 : 1)) continue;
                lock (halls) if (!halls.ContainsKey(code)) { File.Delete(f); File.Delete(f + ".bad"); }
            }
        }

        public void Dispose()
        {
            if (closed) return; closed = true; if (ear != null) ear.Stop(); if (broom != null) broom.Dispose(); if (voice != null) voice.Close();
            Conn[] l; lock (conns) l = conns.ToArray(); foreach (Conn c in l) c.Close(1001);
            long end = Now + 500; while (Connections > 0 && Now < end) Thread.Sleep(5); lock (conns) l = conns.ToArray(); foreach (Conn c in l) c.Cut();
            lock (halls) { foreach (Hall h in halls.Values) lock (h.Disk) { h.Gone = true; h.File.Dispose(); } halls.Clear(); }
        }

        /// <summary>A member's place in a room; C: his connection, null when he is away.</summary>
        sealed class Seat { public int Id; public byte[] Hash; public string Name, Status = ""; public bool Free; public readonly List<byte[]> Log = new List<byte[]>(); public int Size; public uint Check = Wire.Chain0; public Conn C; public void Add(byte[] e) { Log.Add(e); Size += e.Length; Check = Wire.Chain(Check, e); } }

        /// <summary>A room that somebody is in, with its file: records of u32 length, content, u32 check number. Content: 1 member (id, hash, name, free; a later one counts), 2 locked, 3 entry (member, bytes).</summary>
        sealed class Hall
        {
            public string Code, Path; public bool League, Locked, Gone; public readonly object Disk = new object(), Gate = new object(); public readonly List<Seat> Seats = new List<Seat>(); public FileStream File;
            static readonly byte[] Head = Encoding.ASCII.GetBytes("RBIROOM1");
            Hall(string path, string code) { Path = path; Code = code; League = Wire.IsLeague(code); }
            public int Size { get { int n = 0; foreach (Seat s in Seats) n += s.Size; return n; } }
            public bool Empty { get { foreach (Seat s in Seats) if (s.C != null) return false; return true; } }
            static uint Sum(byte[] d, int from, int n) { unchecked { uint h = Wire.Chain0; for (int i = 0; i < n; i++) h = (h ^ d[from + i]) * 16777619u; return h ^ (uint)n * 2654435761u; } }
            /// <summary>All of them reach the disk, or none is left behind and the exception goes on.</summary>
            public void Write(params byte[][] records)
            {
                int k = 0; foreach (byte[] r in records) k += r.Length + 8; Pack p = new Pack(0, k + 1); foreach (byte[] r in records) p.U32(r.Length).Raw(r).U32(Sum(r, 0, r.Length)); byte[] d = p.Done(); long was = File.Length;
                try { File.Position = was; File.Write(d, 1, d.Length - 1); File.Flush(true); } catch (IOException) { try { File.SetLength(was); File.Flush(true); } catch (IOException) { } throw; }
            }
            public void Note(Seat s) { Write(new Pack(1).U8(s.Id).Raw(s.Hash).Str(s.Name).U8(s.Free ? 1 : 0).Done()); }
            public void Lock(bool on) { Write(new byte[] { 2, (byte)(on ? 1 : 0) }); Locked = on; }
            public static byte[] EntryRecord(int member, byte[] e) { byte[] r = new byte[e.Length + 2]; r[0] = 3; r[1] = (byte)member; Buffer.BlockCopy(e, 0, r, 2, e.Length); return r; }

            public static Hall Create(string path, string code) { Hall h = new Hall(path, code); h.File = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read, 1); h.File.Write(Head, 0, 8); return h; }
            /// <summary>Null: there is no such room, or nothing of it can be read.</summary>
            public static Hall Load(string path, string code)
            {
                if (!System.IO.File.Exists(path)) return null; System.IO.File.SetLastWriteTimeUtc(path, DateTime.UtcNow); byte[] d; Hall h = new Hall(path, code);
                FileStream f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, 1); try { d = new byte[Math.Min(f.Length, 64 << 20)]; int got = 0, k; while (got < d.Length && (k = f.Read(d, got, d.Length - got)) > 0) got += k; } catch (Exception) { f.Dispose(); throw; }
                bool good = d.Length >= 8; for (int i = 0; i < 8 && good; i++) good = d[i] == Head[i]; int p = good ? 8 : 0, n;
                while (good && p + 8 <= d.Length) { n = BitConverter.ToInt32(d, p); if (n < 2 || n > Wire.MaxEntry + 64 || n > d.Length - p - 8 || BitConverter.ToUInt32(d, p + 4 + n) != Sum(d, p + 4, n) || !h.Take(d, p + 4, n)) break; p += n + 8; }
                if (p < d.Length) try { System.IO.File.WriteAllBytes(path + ".bad", d); } catch (IOException) { } catch (UnauthorizedAccessException) { }      // the end was never finished (or the disk is ill): keep a copy, go on with what is whole; every member still has his own log and sends what is missing
                if (h.Seats.Count == 0) { f.Dispose(); System.IO.File.Delete(path); return null; }
                if (p < d.Length) try { f.SetLength(p); f.Flush(true); } catch (IOException) { f.Dispose(); throw; } h.File = f; return h;
            }
            bool Take(byte[] d, int from, int n)
            {
                Unpack u = new Unpack(d, from, n); int type = u.U8();
                if (type == 1) { Seat s = new Seat(); s.Id = u.U8(); s.Hash = u.Raw(32); s.Name = u.Str(Wire.MaxName); s.Free = u.U8() == 1; if (!u.End || s.Id > Seats.Count || s.Id >= Wire.MaxMembers) return false; if (s.Id == Seats.Count) Seats.Add(s); else { Seat o = Seats[s.Id]; o.Hash = s.Hash; o.Name = s.Name; o.Free = s.Free; } return true; }
                if (type == 2) { Locked = u.U8() == 1; return u.End; }
                if (type == 3) { int m = u.U8(); if (!u.Ok || m >= Seats.Count || u.Left == 0) return false; Seats[m].Add(u.Rest()); return true; } return false;
            }
            /// <summary>Two with the same name: BOB and BOB 2.</summary>
            public string Unique(string wish, int id) { for (int k = 1; ; k++) { string n = k == 1 ? wish : wish.Substring(0, Math.Min(wish.Length, k < 10 ? 14 : 13)).TrimEnd() + " " + k; bool taken = false; foreach (Seat s in Seats) if (s.Id != id && s.Name == n) taken = true; if (!taken) return n; } }
        }

        // ---- the protocol
        static byte[] Error(int code, string text) { return new Pack(Wire.ERROR).U8(code).Str(text).Done(); }
        static byte[] Mate(Seat s, bool on) { return new Pack(Wire.MEMBER).U8(s.Id).Str(s.Name).U8(on ? 1 : 0).Str(on ? s.Status : "").Done(); }
        static void Tell(Hall h, byte[] m, Conn but) { foreach (Seat s in h.Seats) if (s.C != null && s.C != but) s.C.Put(m); }
        static byte[] Packed(int author, int first, List<byte[]> l, int from, int n) { int k = 16; for (int i = 0; i < n; i++) k += 4 + l[from + i].Length; Pack p = new Pack(Wire.ENTRIES, k).U8(author).U32(first).U16(n); for (int i = 0; i < n; i++) p.Blob(l[from + i]); return p.Done(); }

        /// <summary>One message from a connection. Runs on that connection's own thread.</summary>
        void Hear(Conn c, byte[] m)
        {
            Unpack u = new Unpack(m); int type = u.U8(); Hall h = c.Hall; Seat me = c.Seat;
            if (me == null) { if (type == Wire.HELLO) Hello(c, u); else c.Refuse(9, "NO HELLO YET"); return; }
            switch (type)
            {
                case Wire.SEND:
                    int to = u.U8(); byte[] data = u.Blob(Wire.MaxMessage); if (!u.End) break; if (data.Length > Wire.MaxSend) { c.Put(Error(6, "SEND TOO BIG")); return; }
                    byte[] f = new Pack(Wire.FROM, data.Length + 8).U8(me.Id).Blob(data).Done(); Conn[] l; lock (h.Gate) { if (me.C != c) return; l = new Conn[h.Seats.Count]; for (int i = 0; i < l.Length; i++) if (i != me.Id && (to == 255 || to == i)) l[i] = h.Seats[i].C; } foreach (Conn o in l) if (o != null) o.Put(f); return;
                case Wire.STATUS: string s = u.Str(160); if (!u.End) break; lock (h.Gate) { if (me.C != c) return; me.Status = Wire.Status(s); Tell(h, Mate(me, true), c); } return;
                case Wire.HAVE:
                    int n = u.U8(); int[] has = new int[Wire.MaxMembers]; for (int i = 0; i < n && u.Ok; i++) { int a = u.U8(); uint k = u.U32(); if (a >= has.Length) u.Ok = false; else has[a] = (int)Math.Min(k, 65535); } if (!u.End) break; Have(c, h, has); return;
                case Wire.PUSH:
                    uint first = u.U32(); int many = u.U16(); List<byte[]> e = new List<byte[]>(); bool big = false; for (int i = 0; i < many && u.Ok; i++) { byte[] b = u.Blob(Wire.MaxMessage); if (b.Length == 0) u.Ok = false; if (b.Length > Wire.MaxEntry) big = true; e.Add(b); } if (!u.End) break;
                    if (!h.League) c.Put(Error(9, "NOTHING IS STORED HERE")); else if (big) c.Put(Error(6, "ENTRY TOO BIG")); else Push(c, h, me, first, e); return;
                case Wire.ADMIN: int op = u.U8(), id = u.U8(); if (!u.End) break; Admin(c, h, me, op, id); return;
            }
            c.Refuse(9, type >= Wire.HAVE && type <= Wire.ADMIN ? "BROKEN MESSAGE" : "UNKNOWN MESSAGE");
        }

        string Where(string code) { return Path.Combine(folder, code + ".room"); }
        void Hello(Conn c, Unpack u)
        {
            if (u.U8() != Wire.Protocol) { c.Refuse(7, "PROTOCOL 1 IS SPOKEN HERE"); return; }
            int mode = u.U8(), kind = u.U8(); byte[] secret = u.Blob(16); string wish = Wire.Name(u.Str(64)); u.Str(64); u.Str(64); if (!u.End || mode > 2 || kind > 1 || secret.Length != 16 || kind == 1 != Wire.IsLeague(c.Code)) { c.Refuse(9, "WRONG HELLO"); return; }
            byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(secret); int no = 0; string why = "";
            lock (halls)
            {
                Hall h = null; Seat me = null; if (closed) return;
                try
                {
                    if (!halls.TryGetValue(c.Code, out h)) h = Hall.Load(Where(c.Code), c.Code);
                    if (h == null)
                    {
                        if (mode != Wire.Create) { no = 1; why = "NO SUCH ROOM"; return; } if (Directory.GetFiles(folder, "*.room").Length >= MaxRooms) { no = 8; why = "TOO MANY ROOMS ON THIS PC"; return; }
                        me = new Seat(); me.Hash = hash; me.Name = wish; h = Hall.Create(Where(c.Code), c.Code); try { h.Note(me); } catch (IOException) { h.File.Dispose(); File.Delete(h.Path); h = null; throw; } h.Seats.Add(me);
                    }
                    lock (h.Disk) lock (h.Gate)
                    {
                        foreach (Seat s in h.Seats) if (Wire.Same(s.Hash, hash)) me = s; bool add = false; Seat t = null;
                        if (mode == Wire.Create && (me == null || me.Id != 0)) { no = 2; why = "ROOM EXISTS"; return; }
                        if (me == null)
                        {
                            if (mode == Wire.Return) { no = 9; why = "YOU ARE NOT A MEMBER ANY MORE"; return; }
                            foreach (Seat s in h.Seats) if (t == null && s.Free && s.Name == wish) t = s;              // released by the creator: whoever comes with the name has the place
                            if (t == null && h.Locked) { no = 4; why = "LOCKED"; return; }
                            if (t == null && !h.League && h.Seats.Count == 2 && h.Seats[1].C == null) t = h.Seats[1];  // a guest who has gone makes room for the next one
                            if (t == null) { if (h.Seats.Count >= (h.League ? Wire.MaxMembers : 2)) { no = 3; why = "FULL"; return; } t = new Seat(); t.Id = h.Seats.Count; add = true; }
                        }
                        Seat now = new Seat(); now.Id = (me ?? t).Id; now.Hash = hash; now.Free = me != null && me.Free; now.Name = h.Unique(wish, now.Id); if (me == null || now.Name != me.Name) h.Note(now);
                        me = me ?? t; me.Hash = hash; me.Free = now.Free; me.Name = now.Name; if (add) h.Seats.Add(me);
                        Conn old = me.C; me.C = c; me.Status = ""; c.Seat = me; c.Hall = h; halls[c.Code] = h; if (old != null) { old.Put(Error(10, "CONNECTED FROM ANOTHER PLACE")); old.Close(1008); }
                        Pack w = new Pack(Wire.WELCOME, 1024).U8(me.Id).U8((me.Id == 0 ? 1 : 0) | (h.Locked ? 2 : 0)).U8(h.Seats.Count); int logs = 0;
                        foreach (Seat s in h.Seats) { w.U8(s.Id).Str(s.Name).U8(s.C != null ? 1 : 0).Str(s.C != null ? s.Status : ""); if (s.Log.Count > 0) logs++; }
                        w.U8(logs); foreach (Seat s in h.Seats) if (s.Log.Count > 0) w.U8(s.Id).U32(s.Log.Count); c.Put(w.Str(c.From).U32(me.Check).Done()); Tell(h, Mate(me, true), c);
                    }
                }
                catch (Exception e) { if (!Ill(e)) throw; no = 8; why = "THE DISK OF THIS PC CANNOT BE WRITTEN"; }
                finally { if (h != null && !halls.ContainsKey(c.Code)) h.File.Dispose(); if (no != 0) c.Refuse(no, why); }
            }
        }

        /// <summary>The connection has ended, however it did. The last one closes the room's file.</summary>
        void Leave(Conn c)
        {
            lock (conns) conns.Remove(c); Hall h = c.Hall; if (h == null) return;
            lock (halls)
            {
                bool last; lock (h.Gate) { if (c.Seat.C == c) { c.Seat.C = null; c.Seat.Status = ""; Tell(h, Mate(c.Seat, false), null); } last = h.Empty; }
                if (last && !h.Gone) { h.Gone = true; lock (h.Disk) h.File.Dispose(); halls.Remove(h.Code); try { File.SetLastWriteTimeUtc(h.Path, DateTime.UtcNow); } catch (Exception e) { if (!Ill(e)) throw; } }
            }
        }

        void Have(Conn c, Hall h, int[] has)
        {
            int left = Helping, seats; lock (h.Gate) seats = h.Seats.Count;
            for (int a = 0; a < seats && left > 0; a++)
            {
                List<byte[]> l = new List<byte[]>(); lock (h.Gate) { List<byte[]> log = h.Seats[a].Log; for (int i = has[a]; i < log.Count && left > 0; i++) { l.Add(log[i]); left -= log[i].Length + 4; } }
                for (int i = 0; i < l.Count; ) { int n = 0, size = 0; while (i + n < l.Count && (n == 0 || size + l[i + n].Length + 4 <= Batch)) size += l[i + n++].Length + 4; c.Put(Packed(a, has[a] + i, l, i, n)); i += n; }
            }
            c.Put(new Pack(Wire.ENTRIES).U8(255).U32(0).U16(0).Done());                          // "ask again if something is missing"
        }

        void Push(Conn c, Hall h, Seat me, uint first, List<byte[]> l)
        {
            lock (h.Disk)
            {
                if (h.Gone || me.C != c) return; int have = me.Log.Count; if (first > have) { c.Put(Error(5, "ENTRIES ARE MISSING BEFORE THESE")); return; }
                int known = Math.Min(l.Count, have - (int)first), fresh = l.Count - known, size = 0; for (int i = 0; i < known; i++) if (!Wire.Same(l[i], me.Log[(int)first + i])) { c.Put(Error(5, "ANOTHER ENTRY IS STORED HERE")); return; }
                if (fresh > 0)
                {
                    byte[][] r = new byte[fresh][]; for (int i = 0; i < fresh; i++) { size += l[known + i].Length; r[i] = Hall.EntryRecord(me.Id, l[known + i]); }
                    if (have + fresh > Wire.MaxEntries || h.Size + size > Wire.MaxRoom) { c.Put(Error(8, "THE ROOM IS FULL OF ENTRIES")); return; }
                    try { h.Write(r); } catch (Exception e) { if (!Ill(e)) throw; c.Refuse(8, "THE DISK OF THIS PC CANNOT BE WRITTEN"); return; }
                    lock (h.Gate) { for (int i = known; i < l.Count; i++) me.Add(l[i]); Tell(h, Packed(me.Id, have, l, known, fresh), c); }
                }
                c.Put(new Pack(Wire.ACK).U32(me.Log.Count).Done());
            }
        }

        void Admin(Conn c, Hall h, Seat me, int op, int id)
        {
            int no = 0; List<Conn> all = null;
            lock (halls) lock (h.Disk)
            {
                if (h.Gone || me.C != c) return;
                if (me.Id != 0 || op > 3 || op == 2 && (id == 0 || id >= h.Seats.Count)) no = 9;
                else try
                {
                    if (op < 2) { if (h.Locked != (op == 0)) h.Lock(op == 0); }
                    else if (op == 2) { Seat s = h.Seats[id]; if (!s.Free) { s.Free = true; try { h.Note(s); } catch (IOException) { s.Free = false; throw; } } }
                    else { h.Gone = true; h.File.Dispose(); halls.Remove(h.Code); Hush(h.Code); all = new List<Conn>(); lock (h.Gate) foreach (Seat s in h.Seats) if (s.C != null) { all.Add(s.C); s.C = null; } File.Delete(h.Path); File.Delete(h.Path + ".bad"); }
                }
                catch (Exception e) { if (!Ill(e)) throw; no = 8; }
            }
            if (no != 0) c.Put(Error(no, no == 9 ? "NOT ALLOWED" : "THE DISK OF THIS PC CANNOT BE WRITTEN")); if (all != null) foreach (Conn o in all) { o.Put(new byte[] { Wire.CLOSED }); o.Close(1000); }
        }

        /// <summary>One connection: a small HTTP request, then WebSocket frames (RFC 6455, only what the game needs, strictly checked). Its thread reads; whoever has something for it leaves it in the queue, which empties itself.</summary>
        sealed class Conn
        {
            readonly RoomServer own; readonly Socket s; readonly byte[] b = new byte[8192]; int at, have; long due, paced; double tokens = 400; volatile bool greeted;
            readonly Queue<byte[]> q = new Queue<byte[]>(); int waiting; bool sending, ending, cut; byte[] now; int sent;
            public string Code = "", From = ""; public Hall Hall; public Seat Seat;
            public Conn(RoomServer o, Socket socket) { own = o; s = socket; }
            /// <summary>The connection cannot go on. Status: WebSocket close code, 0 nothing to say.</summary>
            sealed class Over : Exception { public readonly int Status; public Over(int status) { Status = status; } }
            bool Ending { get { lock (q) return ending; } }

            public void Work()
            {
                try { s.NoDelay = true; IPEndPoint e = s.RemoteEndPoint as IPEndPoint; From = e == null ? "" : e.Address.ToString(); due = Now + HelloTime; if (Greet()) { greeted = true; while (!own.closed && !Ending) { byte[] m = Next(); if (m == null) break; own.Hear(this, m); if (Seat != null) due = 0; } } }
                catch (Over e) { if (e.Status != 0) Close(e.Status); }
                catch (SocketException) { } catch (ObjectDisposedException) { } catch (IOException) { }
                catch (Exception e) { Wire.Trouble = e.ToString(); }                             // a mistake in here must never end the game that is running
                try { own.Leave(this); } catch (Exception e) { Wire.Trouble = e.ToString(); }
                Close(1000); long end = Now + 1500; lock (q) while (sending && !cut && Now < end) Monitor.Wait(q, 200);
                try { while (Now < end) { s.ReceiveTimeout = 500; if (s.Receive(b) <= 0) break; } } catch (SocketException) { } catch (ObjectDisposedException) { } Cut();       // closing at once with something unread would throw away our last words
            }

            void Late() { if (greeted && due != 0) Refuse(9, "NO HELLO"); throw new Over(greeted ? 1001 : 0); }
            /// <summary>Waits for more bytes: until HELLO there are ten seconds for everything together; after it a connection without a word (three pings missing) counts as dead.</summary>
            void Fill()
            {
                long left = due == 0 ? Silent : due - Now; if (left <= 0) Late(); s.ReceiveTimeout = (int)left; int n = 0;
                try { n = s.Receive(b, 0, b.Length, SocketFlags.None); } catch (SocketException e) { if (e.SocketErrorCode != SocketError.TimedOut) throw; Late(); } if (n <= 0) throw new Over(0); at = 0; have = n;
            }
            int Byte() { if (at == have) Fill(); return b[at++]; }
            void Bytes(byte[] d, int from, int n) { while (n > 0) { if (at == have) Fill(); int k = Math.Min(n, have - at); Buffer.BlockCopy(b, at, d, from, k); at += k; from += k; n -= k; } }

            static string Reason(int n) { return n == 200 ? "OK" : n == 403 ? "Forbidden" : n == 404 ? "Not Found" : n == 426 ? "Upgrade Required" : "Bad Request"; }
            bool Answer(int code, string text) { Raw(Encoding.ASCII.GetBytes("HTTP/1.1 " + code + " " + Reason(code) + "\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: " + (text.Length + 1) + "\r\nConnection: close\r\n\r\n" + text + "\n"), false); return false; }
            bool Greet()
            {
                StringBuilder l = new StringBuilder(); List<string> lines = new List<string>(); int size = 0;
                for (;;) { int k = Byte(); if (++size > 8192) return Answer(400, "Too long."); if (k == '\n') { if (l.Length == 0) break; lines.Add(l.ToString()); l.Length = 0; if (lines.Count > 64) return Answer(400, "Too long."); } else if (k != '\r') l.Append(k < 128 ? (char)k : '?'); }
                if (lines.Count == 0) return Answer(400, "This is no request."); string[] first = lines[0].Split(' '); if (first.Length != 3 || first[2] != "HTTP/1.1") return Answer(400, "This is no request.");
                Dictionary<string, string> h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); for (int i = 1; i < lines.Count; i++) { int k = lines[i].IndexOf(':'); if (k <= 0) return Answer(400, "This is no request."); h[lines[i].Substring(0, k)] = lines[i].Substring(k + 1).Trim(); }
                string path = first[1], v; int ask = path.IndexOf('?'); if (ask >= 0) path = path.Substring(0, ask); if (path == "/") return Answer(200, "R.B.I. Baseball relay, protocol 1: it is running.");
                if (!path.StartsWith("/room/", StringComparison.Ordinal) || !Wire.Good(path.Substring(6))) return Answer(404, "There is nothing here."); if (first[0] != "GET" || !h.TryGetValue("Upgrade", out v) || !v.Equals("websocket", StringComparison.OrdinalIgnoreCase)) return Answer(426, "This address is for the game.");
                if (h.ContainsKey("Origin")) return Answer(403, "This address is for the game, not for web pages.");          // a web page must not be able to use the player's own server
                string key; byte[] raw = null; if (h.TryGetValue("Sec-WebSocket-Key", out key)) try { raw = Convert.FromBase64String(key); } catch (FormatException) { }
                if (raw == null || raw.Length != 16 || !h.TryGetValue("Sec-WebSocket-Version", out v) || v != "13" || !h.TryGetValue("Connection", out v) || v.IndexOf("upgrade", StringComparison.OrdinalIgnoreCase) < 0) return Answer(400, "This is no WebSocket.");
                Code = path.Substring(6); string accept; using (SHA1 sha = SHA1.Create()) accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                Raw(Encoding.ASCII.GetBytes("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n"), false); return true;
            }

            /// <summary>200 messages a second, with some room for a burst. A piece of a message counts a little too.</summary>
            void Pace(double cost) { long t = Now; tokens = Math.Min(400, tokens + (paced == 0 ? 0 : t - paced) * 0.2); paced = t; tokens -= cost; if (tokens < 0) { Refuse(8, "TOO MANY MESSAGES"); throw new Over(1008); } }
            /// <summary>The next whole binary message; null: the other side says goodbye.</summary>
            byte[] Next()
            {
                byte[] m = null, mask = new byte[4]; int kind = 0, len = 0;
                for (;;)
                {
                    int x = Byte(), y = Byte(), op = x & 15; bool fin = (x & 128) != 0; if ((x & 112) != 0 || (y & 128) == 0) throw new Over(1002); long n = y & 127;
                    if (n == 126) { n = Byte() * 256; n += Byte(); if (n < 126) throw new Over(1002); }
                    else if (n == 127) { n = 0; for (int i = 0; i < 8; i++) { int k = Byte(); if (i == 0 && k > 127) throw new Over(1002); n = n * 256 + k; } if (n < 65536) throw new Over(1002); }
                    if (op >= 8) { if (!fin || n > 125 || op > 10) throw new Over(1002); } else if (op > 2 || op == 0 == (m == null)) throw new Over(1002); else if (n > Wire.MaxMessage - len) { Refuse(6, "MESSAGE TOO BIG"); throw new Over(1009); }
                    Pace(fin ? 1 : 0.05); Bytes(mask, 0, 4);
                    if (op >= 8) { byte[] d = new byte[(int)n]; Bytes(d, 0, d.Length); for (int i = 0; i < d.Length; i++) d[i] ^= mask[i & 3]; if (op == 8) return null; if (op == 9) Put(d, 10); continue; }
                    if (op != 0) { kind = op; m = new byte[(int)n]; } else if (len + n > m.Length) Array.Resize(ref m, Math.Min(Wire.MaxMessage, Math.Max(len + (int)n, m.Length * 2)));
                    Bytes(m, len, (int)n); for (int i = 0; i < n; i++) m[len + i] ^= mask[i & 3]; len += (int)n; if (!fin) continue; if (len != m.Length) Array.Resize(ref m, len);
                    if (kind == 2) return m; if (len != 4 || m[0] != 'p' || m[1] != 'i' || m[2] != 'n' || m[3] != 'g') { Refuse(9, "TEXT MESSAGE"); throw new Over(1008); }
                    m[1] = (byte)'o'; Put(m, 1); m = null; len = 0;
                }
            }

            public void Put(byte[] m) { Put(m, 2); }
            void Put(byte[] m, int op)
            {
                int n = m.Length, h = n < 126 ? 2 : n < 65536 ? 4 : 10; byte[] f = new byte[h + n]; f[0] = (byte)(128 | op); if (h == 2) f[1] = (byte)n; else { f[1] = (byte)(h == 4 ? 126 : 127); for (int i = 0; i < h - 2; i++) f[h - 1 - i] = i < 4 ? (byte)(n >> 8 * i) : (byte)0; } Buffer.BlockCopy(m, 0, f, h, n); Raw(f, op == 8);
            }
            /// <summary>Says goodbye after everything that is already waiting; nothing can be added afterwards.</summary>
            public void Close(int status) { if (greeted) Put(new byte[] { (byte)(status >> 8), (byte)status }, 8); lock (q) { if (ending) return; ending = true; if (!sending) Down(); } }
            void Down() { try { s.Shutdown(SocketShutdown.Send); } catch (SocketException) { } catch (ObjectDisposedException) { } }
            public void Refuse(int code, string text) { Put(Error(code, text)); Close(1008); }
            public void Cut() { lock (q) { cut = true; q.Clear(); Monitor.PulseAll(q); } s.Close(); }
            void Raw(byte[] f, bool last)
            {
                bool start = false, full = false; lock (q) { if (ending || cut) return; if (waiting + f.Length > MaxQueue) full = true; else { q.Enqueue(f); waiting += f.Length; ending = last; if (!sending) { sending = true; start = true; } } }
                if (full) { Cut(); return; } if (start) Pump();                                    // somebody who does not take what he asks for is let go; he comes back and asks again
            }
            /// <summary>Sends one after the other, without ever waiting itself: the end of one sending starts the next.</summary>
            void Pump()
            {
                try
                {
                    for (;;)
                    {
                        if (now == null || sent == now.Length) lock (q) { if (now != null) waiting -= now.Length; now = null; sent = 0; if (q.Count == 0 || cut) { sending = false; Monitor.PulseAll(q); if (ending) Down(); return; } now = q.Dequeue(); }
                        IAsyncResult r = s.BeginSend(now, sent, now.Length - sent, SocketFlags.None, Sent, null); if (!r.CompletedSynchronously) return; sent += s.EndSend(r);
                    }
                }
                catch (SocketException) { Stuck(); } catch (ObjectDisposedException) { Stuck(); }
            }
            void Sent(IAsyncResult r) { if (r.CompletedSynchronously) return; try { sent += s.EndSend(r); } catch (SocketException) { Stuck(); return; } catch (ObjectDisposedException) { Stuck(); return; } Pump(); }
            void Stuck() { lock (q) { now = null; sending = false; } Cut(); }
        }
    }
}

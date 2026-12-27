using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace RbiSeason.Net
{
    /// <summary>
    /// My place in a room, on the relay on the internet or on a RoomServer in the house. One thread connects, listens and connects again (after 1 s, 2 s ... 30 s, never exactly the same), a second one sends and listens for the heartbeat.
    /// What they hear waits until Poll hands it over on the program's own thread; only Send, Receive and Wrote may be called from anywhere. All calls into the league's logs are made in Poll (and one in Open).
    /// </summary>
    public sealed class Room : IRoom
    {
        const int MaxOut = 4 << 20, MaxIn = 32 << 20, MaxBox = 8 << 20, Batch = 60000, Window = 256000;
        readonly byte[] secret; readonly string name, key; readonly Func<string> build; readonly bool league; readonly ILog log; readonly object gate = new object();
        readonly Queue<Event> events = new Queue<Event>(); int eventBytes; readonly Queue<KeyValuePair<int, byte[]>> box = new Queue<KeyValuePair<int, byte[]>>(); int boxBytes;
        volatile Session cur; volatile bool closed, busy; int life; readonly AutoResetEvent nudge = new AutoResetEvent(false); string status = "", said; readonly NetworkAddressChangedEventHandler moved;
        // as of the last Poll
        List<Member> members = new List<Member>(); RoomState state = RoomState.Offline; string problem = ""; int errorCode, me = -1; bool creator, locked; double rtt;

        /// <summary>address: wss://name.workers.dev or ws://192.168.1.5:19860. log: null for an exhibition. build: asked on the room's own thread before it connects, so it may take its time.</summary>
        public Room(string address, string code, byte[] secret, string name, string build, string key, bool league, ILog log) : this(address, code, secret, name, delegate { return build; }, key, league, log) { }
        public Room(string address, string code, byte[] secret, string name, Func<string> build, string key, bool league, ILog log)
        {
            Address = (address ?? "").Trim().TrimEnd('/'); Code = code ?? ""; this.secret = secret; this.name = Wire.Name(name); this.build = build; this.key = Cut(key); this.league = league; this.log = log;
            moved = delegate { Session s = cur; if (s != null) s.Hurry = true; nudge.Set(); }; NetworkChange.NetworkAddressChanged += moved;       // the cable is in again, or the laptop is awake: do not sit out the pause
        }
        static string Cut(string s) { s = s ?? ""; return s.Length > 64 ? s.Substring(0, 64) : s; }

        volatile string address; public string Address { get { return address; } private set { address = value; } } public string Code { get; private set; }
        /// <summary>The same room at another address (the PC that keeps it has got a new one): connects there. Whoever holds this object keeps it, also a running game.</summary>
        public void Move(string to) { Address = (to ?? "").Trim().TrimEnd('/'); Open(false); }
        public RoomState State { get { return state; } } public string Problem { get { return problem; } } public int ErrorCode { get { return errorCode; } }
        public int Me { get { return me; } } public bool Creator { get { return creator; } } public bool Locked { get { return locked; } }
        /// <summary>A new list each time something changes: whoever holds an old one can go on reading it.</summary>
        public List<Member> Members { get { return members; } }
        public Member Find(int id) { foreach (Member m in members) if (m.Id == id) return m; return null; }
        public double Rtt { get { return rtt; } }
        /// <summary>My address as the relay sees it ("" not known).</summary>
        public string SeenAs { get; private set; }
        /// <summary>Entries of my own log that the room has; -1 before the first welcome.</summary>
        public int Stored { get; private set; }
        /// <summary>Everything this PC and the room know of each other's logs has arrived.</summary>
        public bool Synced { get { return state == RoomState.Online && (log == null || sure && !Missing() && log.Count(me) == Stored); } }
        public bool Busy { set { busy = value; Session s = cur; if (s != null) lock (s.Out) Monitor.Pulse(s.Out); } }

        /// <summary>Begins to connect and goes on trying. create: make the room (it is no mistake if I have made it before). After a refusal (State Refused) it may be called again.</summary>
        public void Open(bool create)
        {
            if (closed) return; int mode = create ? Wire.Create : me >= 0 || log != null && log.Count(0) > 0 ? Wire.Return : Wire.Join; int mine; Session old; lock (gate) { mine = ++life; old = cur; cur = null; } if (old != null) old.Kill(); nudge.Reset();
            problem = ""; errorCode = 0; state = RoomState.Connecting; Stored = -1; Thread t = new Thread(delegate() { try { Run(mine, mode); } catch (Exception e) { Wire.Trouble = e.ToString(); Raise(mine, RoomState.Refused, 0, "THE CONNECTION HAS STOPPED WORKING"); } }, 262144); t.IsBackground = true; t.Name = "room"; t.Start();
        }
        public void Dispose()
        {
            if (closed) return; closed = true; NetworkChange.NetworkAddressChanged -= moved; Session s; lock (gate) { life++; s = cur; cur = null; } if (s != null) { s.Bye(); lock (parting) { parting.RemoveAll(delegate(Session q) { return q.Dead || q.Said; }); parting.Add(s); } } nudge.Set(); state = RoomState.Offline;       // what still waits goes out in the background, for a second at most
        }
        static readonly List<Session> parting = new List<Session>();
        /// <summary>Waits until the rooms that were closed have sent their last words, for so many milliseconds at most: before the program ends, or its own server.</summary>
        public static void Flush(int most) { long end = Now + most; for (;;) { lock (parting) { parting.RemoveAll(delegate(Session q) { return q.Dead || q.Said; }); if (parting.Count == 0) return; } if (Now >= end) return; Thread.Sleep(3); } }

        // ---- the program's side
        public void Say(string text) { status = Wire.Status(text); Session s = cur; if (state == RoomState.Online && s != null && status != said) { said = status; s.Put(new Pack(Wire.STATUS).Str(status).Done()); } }
        public void Send(int to, byte[] data)
        {
            if (data == null || data.Length > Wire.MaxSend) throw new ArgumentException("At most " + Wire.MaxSend + " bytes in one message."); Session s = cur; if (s == null || !s.Welcomed) return;
            s.Put(new Pack(Wire.SEND, data.Length + 8).U8(to).Blob(data).Done());
        }
        public bool Receive(out int from, out byte[] data) { lock (gate) { if (box.Count == 0) { from = -1; data = null; return false; } KeyValuePair<int, byte[]> k = box.Dequeue(); from = k.Key; data = k.Value; boxBytes -= data.Length; return true; } }
        public void Admin(int op, int member) { Session s = cur; if (!creator || s == null || !s.Welcomed) return; s.Put(new Pack(Wire.ADMIN).U8(op).U8(member).Done()); if (op < 2) locked = op == 0; }
        /// <summary>My log has grown. (Poll sees it by itself; this only makes a sleeping connection hurry.)</summary>
        public void Wrote() { nudge.Set(); }

        sealed class Event { public Session S; public int Life, Code; public RoomState State; public string Text; public byte[] M; }
        void Raise(int mine, RoomState st, int code, string text) { Event e = new Event(); e.Life = mine; e.State = st; e.Code = code; e.Text = text; lock (gate) events.Enqueue(e); }

        /// <summary>Hands over what has come in: once a picture. A few thousandths of a second at most, the rest waits for the next one.</summary>
        public void Poll()
        {
            long end = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 200;
            do
            {
                Event e; lock (gate) { if (events.Count == 0) break; e = events.Dequeue(); if (e.M != null) eventBytes -= e.M.Length; if (e.Life != life) continue; }
                bool was = state == RoomState.Online; try { if (e.M == null) Turn(e); else Hear(e.S, e.M); } catch (Exception x) { Wire.Trouble = x.ToString(); if (e.S != null) e.S.Kill(); }                   // the league's logs could not digest it: a new connection begins cleanly
                if (was && state != RoomState.Online) break;       // whoever polls sees every break of the line, also one that is over already
            }
            while (Stopwatch.GetTimestamp() < end);
            Session s = cur; if (state != RoomState.Online) { rtt = 0; return; } if (s == null || s != with) return; rtt = s.Rtt; if (log != null) try { Share(s); } catch (Exception x) { Wire.Trouble = x.ToString(); s.Kill(); }
        }
        void Turn(Event e)
        {
            if (e.State == RoomState.Connecting && state != RoomState.Online) { state = e.State; return; } if (e.State == RoomState.Connecting) return;
            state = e.State; problem = e.Text; errorCode = e.Code; List<Member> l = new List<Member>(); foreach (Member m in members) { Member n = new Member(); n.Id = m.Id; n.Name = m.Name; l.Add(n); } members = l;
        }

        Session with; int[] there = new int[Wire.MaxMembers];       // how many entries of each member the room has, as far as I have heard
        bool sure, asking, halt, forked; int sent, asked; uint chain; long again;      // sure: my log begins with what the room has of it
        void Hear(Session s, byte[] m)
        {
            Unpack u = new Unpack(m); int type = u.U8();
            if (type == Wire.WELCOME)
            {
                int id = u.U8(), flags = u.U8(), n = u.U8(); List<Member> l = new List<Member>(); for (int i = 0; i < n && u.Ok; i++) l.Add(Mate(u)); int[] c = new int[Wire.MaxMembers]; n = u.U8(); for (int i = 0; i < n && u.Ok; i++) { int a = u.U8(); int k = u.Count(65535); if (a < c.Length) c[a] = k; }
                string from = u.Str(64); bool check = u.Left >= 4; uint sum = check ? u.U32() : 0; if (!u.Ok || id >= Wire.MaxMembers) { s.Kill(); return; }
                with = s; me = id; creator = (flags & 1) != 0; locked = (flags & 2) != 0; members = l; SeenAs = from; there = c; chain = sum; Stored = c[id]; sent = c[id]; sure = asking = halt = forked = false; again = 0; state = RoomState.Online; problem = ""; errorCode = 0; said = "";
                if (status != "") { said = status; s.Put(new Pack(Wire.STATUS).Str(status).Done()); } if (log != null) log.Welcome(me, members); return;
            }
            if (s != with) return;
            if (type == Wire.MEMBER)
            {
                Member m1 = Mate(u); if (!u.Ok) { s.Kill(); return; } List<Member> l = new List<Member>(members); int i = l.FindIndex(delegate(Member o) { return o.Id == m1.Id; }); bool news = i < 0 || l[i].Name != m1.Name; if (i < 0) l.Add(m1); else l[i] = m1; l.Sort(delegate(Member a, Member b) { return a.Id - b.Id; }); members = l; if (news && log != null) log.Welcome(me, members);
            }
            else if (type == Wire.ENTRIES && log != null)
            {
                int a = u.U8(), first = u.Count(65535), n = u.U16(); List<byte[]> l = new List<byte[]>(); for (int i = 0; i < n && u.Ok; i++) l.Add(u.Blob(Wire.MaxEntry)); if (!u.End) { s.Kill(); return; }
                if (a == 255) { asking = false; int sum = 0; for (int i = 0; i < there.Length; i++) sum += log.Count(i); if (sum == asked) again = Now + 10000; return; }
                if (a >= there.Length) return; there[a] = Math.Max(there[a], first + n); int has = log.Count(a); if (n > 0 && first <= has && first + n > has) { if (first < has) { l.RemoveRange(0, has - first); first = has; } log.Take(a, first, l); }
            }
            else if (type == Wire.ACK && log != null) { int k = u.Count(65535); if (u.Ok && sure) { Stored = k; there[me] = Math.Max(there[me], k); if (!halt) { problem = ""; errorCode = 0; } log.Stored(k); } }
            else if (type == Wire.ERROR) { int c = u.U8(); if (c == 5) { s.Kill(); return; } if (c == 6 || c == 8 || c == 9) { if (sent > Stored) halt = true; errorCode = c; problem = Wire.Says(c); } }       // 5: our picture of my log is wrong; a new welcome puts it right
        }
        static Member Mate(Unpack u) { Member m = new Member(); m.Id = u.U8(); m.Name = Wire.Name(u.Str(64)); m.Online = u.U8() == 1; m.Status = Wire.Status(u.Str(160)); if (m.Id >= Wire.MaxMembers) u.Ok = false; return m; }
        static long Now { get { return Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency; } }
        bool Missing() { for (int i = 0; i < there.Length; i++) if (log.Count(i) < there[i]) return true; return false; }
        uint Chain(int n) { uint h = Wire.Chain0; for (int i = 0; i < n; i++) h = Wire.Chain(h, log.Get(me, i)); return h; }

        /// <summary>Brings the logs together: asks for what is missing here, sends what is missing there, and makes sure first that my log begins with exactly what the room has of it.</summary>
        void Share(Session s)
        {
            if (!sure && !halt && log.Count(me) >= Stored)
            {
                if (Chain(Stored) == chain) { sure = true; sent = Stored; if (problem != "") { problem = ""; errorCode = 0; } log.Stored(Stored); }
                else if (!forked) { forked = true; errorCode = 5; problem = Wire.Says(5); log.Forked(Stored); if (log.Count(me) >= Stored && Chain(Stored) != chain) { halt = true; Wire.Trouble = "Forked() left the wrong entries in the log"; } }
                else { halt = true; Wire.Trouble = "the room's version of my log does not fit its check number"; }
            }
            if (!asking && Missing() && Now >= again)
            {
                asking = true; asked = 0; Pack p = new Pack(Wire.HAVE).U8(there.Length); for (int i = 0; i < there.Length; i++) { int k = log.Count(i); asked += k; p.U8(i).U32(k); } s.Put(p.Done());
            }
            if (!sure || halt) return; int n = log.Count(me); if (sent >= n) return; int open = 0, wait = 0; for (int i = Stored; i < sent; i++) open += log.Get(me, i).Length;
            if (open > 0) { for (int i = sent; i < n && wait < Batch; i++) wait += log.Get(me, i).Length + 4; if (wait < Batch) return; }                    // the acknowledgement of the last ones is still on its way: what comes meanwhile goes together, in one message
            while (sent < n && open < Window)
            {
                int k = 0, size = 0; Pack p = new Pack(Wire.PUSH, 1024).U32(sent).U16(0); List<byte[]> l = new List<byte[]>(); while (sent + k < n && k < 1000) { byte[] e = log.Get(me, sent + k); if (e == null || e.Length == 0 || e.Length > Wire.MaxEntry) { if (k == 0) { halt = true; errorCode = 6; problem = Wire.Says(6); return; } break; } if (k > 0 && size + e.Length + 4 > Batch) break; l.Add(e); size += e.Length + 4; k++; }
                p = new Pack(Wire.PUSH, size + 16).U32(sent).U16(k); foreach (byte[] e in l) p.Blob(e); s.Put(p.Done()); sent += k; open += size;
            }
        }

        // ---- the connection's side
        /// <summary>One connection, from HELLO to its end.</summary>
        sealed class Session
        {
            public readonly ClientWebSocket Ws = new ClientWebSocket(); public readonly CancellationTokenSource Stop = new CancellationTokenSource(); public readonly Queue<byte[]> Out = new Queue<byte[]>(); int bytes; bool bye; long byeAt;
            public volatile bool Welcomed, Dead, Hurry, Said; public double Rtt; public long Heard, PingAt, Tick; public string Why = "", Said9 = ""; public volatile bool Full; int ended;
            readonly double[] trips = { 9, 9, 9, 9 }; public int Trips;
            /// <summary>The best of the last four: one answer that had to wait behind a big message says nothing.</summary>
            public void Trip(double t) { trips[Trips++ & 3] = t; Rtt = Math.Min(Math.Min(trips[0], trips[1]), Math.Min(trips[2], trips[3])); }
            public void Put(byte[] m) { bool full = false; lock (Out) { if (Dead || bye) return; if (bytes + m.Length > MaxOut) full = true; else { Out.Enqueue(m); bytes += m.Length; Monitor.Pulse(Out); } } if (full) { Why = "THE CONNECTION IS TOO SLOW"; Kill(); } }
            /// <summary>The next message to send; null: none within the time.</summary>
            public byte[] Next(int wait, out bool leave) { lock (Out) { if (Out.Count == 0 && !bye && !Dead && wait > 0) Monitor.Wait(Out, wait); leave = Dead || bye && (Out.Count == 0 || Now > byeAt); if (leave || Out.Count == 0) return null; byte[] m = Out.Dequeue(); bytes -= m.Length; return m; } }
            /// <summary>Sends what waits, says goodbye, ends. Returns at once.</summary>
            public void Bye() { bool now; lock (Out) { bye = true; byeAt = Now + 1000; now = !Welcomed; Monitor.PulseAll(Out); } if (now) Kill(); }
            public bool Leaving { get { lock (Out) return bye; } }
            /// <summary>Ends it now. Never waits: the rest happens on another thread.</summary>
            public void Kill() { Dead = true; lock (Out) Monitor.PulseAll(Out); if (Interlocked.Exchange(ref ended, 1) == 0) ThreadPool.QueueUserWorkItem(delegate { try { Stop.Cancel(); } catch (ObjectDisposedException) { } catch (AggregateException) { } try { Ws.Abort(); Ws.Dispose(); } catch (Exception) { } }); }
        }

        void Run(int mine, int mode)
        {
            Random r = new Random(Guid.NewGuid().GetHashCode()); int fails = 0; bool house = Address.StartsWith("ws://");       // a PC in the house costs nobody anything: ask more often
            while (!closed && mine == life)
            {
                Raise(mine, RoomState.Connecting, 0, ""); Session s = new Session(); lock (gate) { if (mine != life) return; cur = s; } long t = Now; int code = 0, least = 0; bool good = false;
                try { good = Talk(s, mine, mode, out code, out least); } catch (Exception e) { if (s.Why == "") s.Why = Reason(e, out least); } s.Kill(); if (closed || mine != life) return; if (good && s.Full && code == 0) code = 8; if (good) { mode = Wire.Return; fails = Now - t > 5000 ? 0 : fails + 1; } else fails++;
                if (code == 9 && !good && mode == Wire.Return && !league) { mode = Wire.Join; continue; }       // the relay had forgotten the room and the host has made it anew: the guest comes in like the first time
                if (code == 1 || code == 2 || code == 3 || code == 4 || code == 7 || code == 9 || code == 10 || code == Wire.CLOSED) { Raise(mine, RoomState.Refused, code, code != 9 ? Wire.Says(code) : s.Said9.Contains("KEY") ? "THIS RELAY NEEDS A KEY: ASK ITS OWNER FOR THE FILE RELAY.TXT" : s.Said9.Contains("MEMBER") ? "YOUR PLACE HERE HAS BEEN GIVEN TO SOMEBODY ELSE" : Wire.Says(9)); return; }
                if (code == 8) least = 60; Raise(mine, RoomState.Offline, code, code != 0 ? Wire.Says(code) : s.Why == "" ? "THE CONNECTION WAS LOST, TRYING AGAIN" : s.Why); double wait = Math.Max(least, Math.Min(house ? 4 : 30, 1 << Math.Min(5, Math.Max(0, fails - 1)))) * (0.75 + 0.5 * r.NextDouble()); nudge.Reset(); if (nudge.WaitOne((int)(wait * 1000))) Thread.Sleep(200 + r.Next(300));
            }
        }

        /// <summary>What went wrong, for the player. least: do not try again for so many seconds.</summary>
        static string Reason(Exception e, out int least)
        {
            least = 0;
            for (Exception x = e; x != null; x = x.InnerException)
            {
                WebException w = x as WebException; if (w == null) { SocketException k = x as SocketException; if (k != null && k.SocketErrorCode == SocketError.ConnectionRefused) return "NOBODY ANSWERS AT THIS ADDRESS"; continue; }
                HttpWebResponse h = w.Response as HttpWebResponse; if (h != null) { int c = (int)h.StatusCode; h.Close(); if (c == 429 || c == 503) { least = 60; return "THE RELAY HAS REACHED ITS LIMIT, TRYING AGAIN LATER"; } if (c >= 500) return "THE RELAY HAS A PROBLEM, TRYING AGAIN"; if (c == 407) { least = 30; return "THE PROXY OF THIS NETWORK ASKS FOR A PASSWORD"; } least = 30; return "THIS ADDRESS IS NOT A RELAY (" + c + ")"; }
                if (w.Status == WebExceptionStatus.NameResolutionFailure) return "THE RELAY WAS NOT FOUND. IS THIS PC ONLINE?"; if (w.Status == WebExceptionStatus.TrustFailure || w.Status == WebExceptionStatus.SecureChannelFailure) { least = 15; return "NO SAFE CONNECTION TO THE RELAY"; }
            }
            return "NO CONNECTION, TRYING AGAIN";
        }

        /// <summary>Connects and listens until the connection ends. True: the room had let me in. code: the relay's reason for ending it.</summary>
        bool Talk(Session s, int mine, int mode, out int code, out int least)
        {
            code = 0; least = 0; string own = Cut(build()); Uri u; if (!Uri.TryCreate(Address + "/room/" + Code, UriKind.Absolute, out u) || u.Scheme != "ws" && u.Scheme != "wss") { s.Why = "THIS IS NOT THE ADDRESS OF A RELAY"; least = 30; return false; }
            bool safe = u.Scheme == "wss"; if (safe) ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;                             // TLS 1.2, which .NET does not use by itself in a program built like this one
            ServicePoint p = ServicePointManager.FindServicePoint(new Uri((safe ? "https://" : "http://") + u.Authority + "/")); p.UseNagleAlgorithm = false; if (p.ConnectionLimit < 64) p.ConnectionLimit = 64; p.Expect100Continue = false;      // Nagle's waiting would cost a live game 40 ms and more
            s.Ws.Options.KeepAliveInterval = Timeout.InfiniteTimeSpan; if (!safe) s.Ws.Options.Proxy = null; Task c = s.Ws.ConnectAsync(u, s.Stop.Token); if (!c.Wait(15000)) { s.Why = "THE RELAY DOES NOT ANSWER, TRYING AGAIN"; return false; }
            s.Put(new Pack(Wire.HELLO).U8(Wire.Protocol).U8(mode).U8(league ? 1 : 0).Blob(secret).Str(name).Str(own).Str(key).Done()); s.Heard = Now;
            Thread t = new Thread(delegate() { try { Speak(s); } catch (Exception) { } s.Kill(); }, 262144); t.IsBackground = true; t.Name = "room sends"; t.Start();
            byte[] b = new byte[16384], m = new byte[4096]; int n = 0;
            for (;;)
            {
                WebSocketReceiveResult r; try { Task<WebSocketReceiveResult> k = s.Ws.ReceiveAsync(new ArraySegment<byte>(b), s.Stop.Token); k.Wait(); r = k.Result; } catch (Exception) { return s.Welcomed; }
                s.Heard = Now; if (r.MessageType == WebSocketMessageType.Close) { try { s.Ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", s.Stop.Token).Wait(500); } catch (Exception) { } return s.Welcomed; }
                if (n + r.Count > Wire.MaxMessage * 2) { s.Why = "THE RELAY SENDS NONSENSE"; return s.Welcomed; } if (n + r.Count > m.Length) Array.Resize(ref m, Math.Max(n + r.Count, m.Length * 2)); Buffer.BlockCopy(b, 0, m, n, r.Count); n += r.Count; if (!r.EndOfMessage) continue;
                byte[] d = new byte[n]; Buffer.BlockCopy(m, 0, d, 0, n); n = 0;
                if (r.MessageType == WebSocketMessageType.Text) { if (d.Length == 4 && d[1] == 'o' && s.PingAt != 0) { s.Trip((Stopwatch.GetTimestamp() - s.Tick) / (double)Stopwatch.Frequency); s.PingAt = 0; } continue; } if (d.Length == 0) continue;
                if (d[0] == Wire.FROM) { Unpack x = new Unpack(d); x.U8(); int from = x.U8(); byte[] y = x.Blob(Wire.MaxSend); if (x.End && from < Wire.MaxMembers) lock (gate) if (mine == life) { box.Enqueue(new KeyValuePair<int, byte[]>(from, y)); boxBytes += y.Length; while (boxBytes > MaxBox || box.Count > 20000) boxBytes -= box.Dequeue().Value.Length; } continue; }
                if (d[0] == Wire.CLOSED) { code = Wire.CLOSED; return s.Welcomed; }
                if (d[0] == Wire.ERROR) { Unpack x = new Unpack(d, 1, d.Length - 1); code = x.U8(); s.Said9 = x.Str(160); if (s.Welcomed && code != 7 && code != 10) { if (code == 8) s.Full = true; Pass(s, mine, d); code = 0; continue; } if (code == 9 && s.Said9 == "NO HELLO") { code = 0; s.Why = "THE CONNECTION WAS LOST, TRYING AGAIN"; } return s.Welcomed; }
                Pass(s, mine, d); if (d[0] == Wire.WELCOME) s.Welcomed = true;
            }
        }
        void Pass(Session s, int mine, byte[] d) { Event e = new Event(); e.S = s; e.Life = mine; e.M = d; bool full; lock (gate) { events.Enqueue(e); eventBytes += d.Length; full = eventBytes > MaxIn; } if (full) s.Kill(); }

        /// <summary>Sends what is waiting, one after the other, and "ping" every 25 seconds (5 in a live game). No sign of life within 10 seconds after a ping (6 in a live game): the connection is dead, even if Windows does not know it yet.</summary>
        void Speak(Session s)
        {
            long next = 0, seen = Now, began = Now; bool leave; ArraySegment<byte> ping = new ArraySegment<byte>(new byte[] { (byte)'p', (byte)'i', (byte)'n', (byte)'g' });
            for (;;)
            {
                long now = Now; int every = busy ? 5000 : 25000; if (now - seen > 5000 || s.Hurry) { next = 0; s.Hurry = false; } seen = now; if (next > now + every) next = now + every;       // the PC has slept, or the network is another one: ask at once
                if (!s.Welcomed) { if (now - began > 15000) { s.Why = "THE RELAY DOES NOT ANSWER, TRYING AGAIN"; return; } }
                else if (s.PingAt == 0 && now >= next) { s.Tick = Stopwatch.GetTimestamp(); s.PingAt = now; next = now + (s.Trips < 3 ? 1000 : every); if (!s.Ws.SendAsync(ping, WebSocketMessageType.Text, true, s.Stop.Token).Wait(15000)) return; }
                else if (s.PingAt != 0 && now - Math.Max(s.PingAt, s.Heard) > (busy ? 6000 : 10000)) { s.Why = "THE CONNECTION WAS LOST, TRYING AGAIN"; return; }
                byte[] m = s.Next(s.Welcomed ? 500 : 100, out leave);
                if (m != null) { if (!s.Ws.SendAsync(new ArraySegment<byte>(m), WebSocketMessageType.Binary, true, s.Stop.Token).Wait(15000)) return; }
                else if (leave) { s.Said = true; if (s.Leaving && !s.Dead) try { s.Ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", s.Stop.Token).Wait(500); Thread.Sleep(100); } catch (Exception) { } return; }
            }
        }
    }
}

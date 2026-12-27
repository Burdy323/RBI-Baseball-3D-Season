using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using RbiSeason.Game;
using RbiSeason.Net;

namespace RbiSeason.App
{
    /// <summary>
    /// Everything about playing with others that is not a page: the room, the table where a live game is agreed on, invitations, the open league with its file. Poll is called once a picture and never waits for anything.
    /// All of it runs on the program's own thread; room and server have their own ones behind their classes.
    /// </summary>
    sealed class Online : IDisposable
    {
        /// <summary>To be raised whenever the console core, the game or the simulation gives other results than before: only equal programs can play live.</summary>
        public const string Version = "3";
#if TEST
        public static readonly int Port = int.Parse(Environment.GetEnvironmentVariable("RBI_PORT") ?? "19860");
#else
        public const int Port = 19860;
#endif
        readonly App A; public Room Room { get; private set; } public RoomServer Server { get; private set; } public SharedLeague League { get; private set; } public Meet Table { get; private set; } public LiveScreen Live { get; private set; }
        public Online(App a) { A = a; }
        double Now { get { return A.Time; } }

        // ------------------------------------------------------------------ name, addresses, files
        public string Name { get { return TidyName(A.Cfg.Get("mpname", "")).Trim(); } set { A.Cfg.Set("mpname", TidyName(value).Trim()); A.Cfg.Save(); } }
        public const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        public const string NameLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-' ";
        public static string TidyName(string s) { StringBuilder b = new StringBuilder(); foreach (char c in s.ToUpperInvariant()) if (NameLetters.IndexOf(c) >= 0 && b.Length < 16 && !(c == ' ' && b.Length == 0)) b.Append(c); return b.ToString(); }
        /// <summary>The connection may go straight from PC to PC (the players' programs then see each other's address).</summary>
        public bool Direct { get { return A.Cfg.Bool("direct", true); } set { A.Cfg.Set("direct", value); A.Cfg.Save(); } }
        /// <summary>New games and leagues are kept by this PC, not by the relay.</summary>
        public bool HostHere { get { return A.Cfg.Bool("hosthere", false); } set { A.Cfg.Set("hosthere", value); A.Cfg.Save(); } }
        public string Dir { get { return Path.Combine(A.SaveDir, "online"); } } public string FileOf(string code) { return Path.Combine(Dir, code + ".rbl"); }

        string relay, key; string RelayFile { get { return Path.Combine(Path.Combine(A.Root, "data"), "relay.txt"); } }
        /// <summary>Address of the relay, "" none: one line in data\relay.txt, the address and, after a space, the key if the relay wants one.</summary>
        public string Relay { get { if (relay == null) ReadRelay(); return relay; } }
        public string Key { get { if (relay == null) ReadRelay(); return key; } }
        /// <summary>The setup script may have written the file while the program was running: it is read again on the page MULTIPLAYER and before the relay is tried.</summary>
        public void Reread() { if (League == null && Table == null) relay = null; }
        void ReadRelay()
        {
            string t = A.Cfg.Get("relay", ""); if (t == "") try { if (File.Exists(RelayFile)) foreach (string l in File.ReadAllLines(RelayFile)) if (l.Trim() != "" && l.Trim()[0] != '#') { t = l; break; } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            string[] p = t.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); relay = p.Length == 0 ? "" : TidyAddress(p[0]); key = p.Length > 1 && relay != "" ? p[1] : "";
        }
        /// <summary>From the CONNECTION page. The file goes along when the game folder is handed on; if Windows does not let us write it, the settings keep the address.</summary>
        public void SetRelay(string typed)
        {
            string k, a = Parted(typed, out k); if (a != "" && a == Relay && (k == "" || k == Key)) return; relay = a; key = k; string line = (a + " " + k).Trim(); try { File.WriteAllText(RelayFile, line + "\r\n"); A.Cfg.Remove("relay"); } catch (IOException) { A.Cfg.Set("relay", line); } catch (UnauthorizedAccessException) { A.Cfg.Set("relay", line); } A.Cfg.Save();
        }
        /// <summary>The address and, after a blank, the key.</summary>
        public static string Parted(string s, out string key) { string[] p = s.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); string a = p.Length == 0 ? "" : TidyAddress(p[0].ToLowerInvariant()); key = p.Length > 1 && a != "" ? p[1] : ""; return a; }
        /// <summary>wss://name.workers.dev or ws://192.168.1.5:19860 from whatever somebody types or pastes; "" when it cannot be an address.</summary>
        public static string TidyAddress(string s)
        {
            s = s.Trim().TrimEnd('/'); if (s.Length < 3 || s.Length > 120) return ""; int k = s.IndexOf("://"); string how = k < 0 ? "" : s.Substring(0, k).ToLowerInvariant(), rest = k < 0 ? s : s.Substring(k + 3); if (how == "https") how = "wss"; if (how == "http") how = "ws"; if (how != "" && how != "ws" && how != "wss") return "";
            string host = rest.Split('/')[0]; int colon = host.LastIndexOf(':'); int port = 0; if (colon >= 0 && (!int.TryParse(host.Substring(colon + 1), out port) || port < 1 || port > 65535)) return ""; if (colon >= 0) host = host.Substring(0, colon); if (host == "" || Uri.CheckHostName(host) == UriHostNameType.Unknown) return "";
            System.Net.IPAddress ip; bool number = System.Net.IPAddress.TryParse(host, out ip); bool self = host.ToLowerInvariant() == "localhost"; if (number && host.Split('.').Length != 4 || !number && host.Trim("0123456789.".ToCharArray()) == "" || !number && host.IndexOf('.') < 0 && !self && how == "") return ""; if (how == "") how = number || self || port == Port ? "ws" : "wss"; if (how == "ws" && port == 0 && number) rest = host + ":" + Port + rest.Substring(host.Length); Uri u; string all = how + "://" + rest; return Uri.TryCreate(all, UriKind.Absolute, out u) ? all : "";
        }
        /// <summary>The room is kept by the server in this program.</summary>
        bool Own(string address) { return address.StartsWith("ws://127.0.0.1:") && address != Relay; }
        /// <summary>This PC keeps the room: it was made here and at its own address. A second copy of the program on the same PC has the same address, but not the room.</summary>
        bool Keeps(Seat s) { return s.Host && Own(s.Address); } bool Keeps(SharedLeague l) { return l.Me == 0 && Own(l.Address); }
        /// <summary>An address inside a house, which may be another one tomorrow.</summary>
        static bool House(string address) { return address.StartsWith("ws://"); }

        volatile string build; readonly ManualResetEvent built = new ManualResetEvent(false); bool building;
        /// <summary>
        /// Program version and a check number of the cartridge's program, of the player data, and of the seasons this program makes of them (SharedLeague.Check): two PCs with the same one play the same game and work out the same season.
        /// "" until it is ready: it is worked out once, beside the program (Prepare). Rooms wait for it on their own threads before they connect, so it is there before anybody asks for it; no page ever waits.
        /// </summary>
        public string Build { get { Prepare(); return build ?? ""; } }
        /// <summary>Called when MULTIPLAYER is opened for the first time, or a league.</summary>
        public void Prepare()
        {
            if (building) return; building = true; Thread t = new Thread(delegate()
            {
                uint h = 2166136261; Action<byte[]> add = delegate(byte[] d) { foreach (byte b in d) h = unchecked((h ^ b) * 16777619); }; try { add(A.Prg); foreach (int y in new int[] { 1986, 1987 }) { add(File.ReadAllBytes(Path.Combine(Path.Combine(A.Root, "data"), y + ".txt"))); add(BitConverter.GetBytes(SharedLeague.Check(A.OpenLeague(y)))); } } catch (Exception) { h ^= 1; }
                build = Version + "-" + h.ToString("X8"); built.Set();
            }); t.IsBackground = true; t.Name = "check number"; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }
        /// <summary>For threads that may wait.</summary>
        internal string BuildWait() { built.WaitOne(); return build; }

        // ------------------------------------------------------------------ this PC as the meeting place
        /// <summary>The others know this PC by its port. Windows may hold it for a moment after a server has gone: it is asked for again before another one is taken.</summary>
        public bool StartServer()
        {
            if (Server != null) { if (port == null) Mark(); return true; } string why = ""; try { Directory.CreateDirectory(Path.Combine(Dir, "rooms")); for (int k = 0; k < 9; k++) { RoomServer s = new RoomServer(Port, Path.Combine(Dir, "rooms")); if (s.Start(out why) && (s.Port == Port || k == 8)) { s.HostName = Name; Server = s; Mark(); return true; } s.Dispose(); if (why != "") break; System.Threading.Thread.Sleep(60); } } catch (IOException e) { why = e.Message; } catch (UnauthorizedAccessException e) { why = e.Message; } catch (System.Net.Sockets.SocketException e) { why = e.Message; }
            A.Note(why == "" ? "THIS PC CANNOT BE THE HOST" : why); return false;
        }
        public void StopServer() { if (Server == null) return; Room.Flush(400); Server.Dispose(); Server = null; if (port != null) port.Dispose(); port = null; }
        FileStream port; string PortFile { get { return Path.Combine(Path.Combine(Dir, "rooms"), "port"); } }
        /// <summary>Tells a second window with the same saves that this one keeps the rooms, and at which port: two servers cannot have the same room open. The file is there as long as the server runs; Windows removes it when a program dies.</summary>
        void Mark() { try { port = new FileStream(PortFile, FileMode.Create, FileAccess.ReadWrite, FileShare.Read, 1, FileOptions.DeleteOnClose); port.Write(BitConverter.GetBytes(Server.Port), 0, 4); port.Flush(); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        /// <summary>The port at which another window keeps the rooms of these saves, 0: none does. A file that nobody holds open was left behind when the power went off.</summary>
        int Beside()
        {
            if (port != null || !File.Exists(PortFile)) return 0; try { using (new FileStream(PortFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return 0; } catch (IOException) { } catch (UnauthorizedAccessException) { return 0; }
            try { using (FileStream f = new FileStream(PortFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { byte[] b = new byte[4]; return f.Read(b, 0, 4) == 4 ? BitConverter.ToInt32(b, 0) : 0; } } catch (IOException) { return 0; } catch (UnauthorizedAccessException) { return 0; }
        }
        /// <summary>A league that lies on this PC has been opened since the program began: from then on the others may reach it for as long as the program is open, whatever page is in front, also in a season of one's own.</summary>
        bool keeping;
        /// <summary>Something was closed: the server ends if nobody can need it any more.</summary>
        public void Idle() { if (!HostHere && !keeping && League == null && Table == null) StopServer(); }
        /// <summary>Where a new game or league is kept: this PC if that was chosen or if there is no relay. "": not possible (a note says why).</summary>
        string NewAddress() { if (!HostHere && Relay != "") return Relay; return StartServer() ? "ws://127.0.0.1:" + Server.Port : ""; }
        /// <summary>Where the room with this code is: in this house if somebody here announces it, else on the relay; "" unknown.</summary>
        /// <summary>A room that this program keeps itself.</summary>
        public bool Own(Lan.Found f) { return Server != null && (f.Address == Server.LocalAddress || Array.IndexOf(Server.Addresses, f.Address) >= 0); }
        public string AddressOf(string code) { foreach (Lan.Found f in Lan.Seen()) if (f.Code == code) return f.Address; return Relay; }
        /// <summary>The server in this program may have another port than the last time.</summary>
        string Local(string address, bool keeps) { return Server != null && keeps ? "ws://127.0.0.1:" + Server.Port : address; }
        Room NewRoom(string address, string code, byte[] secret, string name, SharedLeague l) { Prepare(); return new Room(address, code, secret, name, BuildWait, address == Relay ? Key : "", l != null, l); }

        // ------------------------------------------------------------------ a place belongs to one PC
        static string pc;
        /// <summary>
        /// A mark of this PC, made from Windows' own number for it. Whoever has the secret of a place in a room is that man, so a friend who got a copy of the folder "saves" would come in as its owner and throw him out.
        /// So places carry the mark of the PC they were made on. It never leaves this PC except in such a copy, and the number cannot be worked out from it.
        /// </summary>
        static string Pc
        {
            get
            {
#if TEST
                if (pc == null) pc = Environment.GetEnvironmentVariable("RBI_PC");
#endif
                if (pc != null) return pc; string t = ""; try { t = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", "") as string; } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (System.Security.SecurityException) { }
                if (string.IsNullOrEmpty(t)) t = Environment.MachineName; using (System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create()) return pc = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes("RBI place " + t)), 0, 8).Replace("-", "");
            }
        }
        /// <summary>Made on another PC. Places from before there were marks count as made here.</summary>
        static bool Foreign(string mark) { return !string.IsNullOrEmpty(mark) && mark != Pc; }

        // ------------------------------------------------------------------ exhibition rooms
        /// <summary>A room of the last hours: whoever comes back to it with the same secret is the same man.</summary>
        public sealed class Seat { public string Code = "", Address = ""; public bool Host; public byte[] Secret; public DateTime When; public Kept Game; }
        string SeatFile(string code) { return Path.Combine(Dir, code + ".seat"); } Seat seat; double seatAt;
        void SaveSeat()
        {
            if (seat == null) return; MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m)) { w.Write("SEAT1"); w.Write(seat.Code); w.Write(seat.Address); w.Write(seat.Host); w.Write(seat.Secret); byte[] g = seat.Game == null ? new byte[0] : seat.Game.Pack(); w.Write(g.Length); w.Write(g); w.Write(Pc); }
            try { Directory.CreateDirectory(Dir); string f = SeatFile(seat.Code), t = f + ".tmp"; File.WriteAllBytes(t, m.ToArray()); if (File.Exists(f)) File.Replace(t, f, null); else File.Move(t, f); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        /// <summary>The rooms of the last day, newest first. Older ones are thrown away: the relay has forgotten them as well.</summary>
        public List<Seat> Seats()
        {
            List<Seat> l = new List<Seat>(); if (!Directory.Exists(Dir)) return l; try { foreach (string f in Directory.GetFiles(Dir, "*.seat")) { DateTime t = File.GetLastWriteTime(f); if ((DateTime.Now - t).TotalHours > 24) { File.Delete(f); continue; } string mark; Seat s = OpenSeat(f, out mark); if (s == null || Foreign(mark)) continue; if (mark == "") Stamp(f, t); s.When = t; l.Add(s); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            l.Sort(delegate(Seat a, Seat b) { return b.When.CompareTo(a.When); }); return l;
        }
        /// <summary>A seat from before there were marks gets the one of this PC; its age stays.</summary>
        static void Stamp(string f, DateTime t) { try { using (BinaryWriter w = new BinaryWriter(new FileStream(f, FileMode.Append))) w.Write(Pc); File.SetLastWriteTime(f, t); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        /// <summary>mark: of the PC it was made on, "" in an old file.</summary>
        static Seat OpenSeat(string f, out string mark)
        {
            mark = "";
            try { using (BinaryReader r = new BinaryReader(new MemoryStream(File.ReadAllBytes(f)))) { if (r.ReadString() != "SEAT1") return null; Seat s = new Seat(); s.Code = r.ReadString(); s.Address = r.ReadString(); s.Host = r.ReadBoolean(); s.Secret = r.ReadBytes(16); int n = r.ReadInt32(); if (n > 0 && n < 1 << 20) s.Game = Kept.Open(r.ReadBytes(n)); if (r.BaseStream.Position < r.BaseStream.Length) mark = r.ReadString(); return Wire.Good(s.Code) && s.Secret.Length == 16 && TidyAddress(s.Address) != "" ? s : null; } } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
        }
        public void HostGame() { string at = NewAddress(); if (at == "") return; Sit(new Seat { Code = Wire.NewCode(false), Address = at, Host = true, Secret = Wire.NewSecret() }, true); }
        /// <summary>Goes to a game or league with this code. False: there is no way to it (the page explains).</summary>
        public bool Enter(string code, string address)
        {
            if (code.Length == 8)
            {
                if (!File.Exists(FileOf(code))) Shift(code, Gone, Dir); if (File.Exists(FileOf(code))) return OpenLeague(FileOf(code)); if (address == "") return false; SharedLeague l = SharedLeague.Join(address, code, Wire.NewSecret(), Name, A.OpenLeague); Begin(l); return true;
            }
            foreach (Seat s in Seats()) if (s.Code == code) { if (address != "") s.Address = Keeps(s) ? s.Address : address; Sit(s, false); return true; } if (address == "") return false; Sit(new Seat { Code = code, Address = address, Secret = Wire.NewSecret() }, false); return true;
        }
        /// <summary>Takes a seat in an exhibition room and opens its page. fresh: the room is made now.</summary>
        public void Sit(Seat s, bool fresh)
        {
            if (Keeps(s) && !StartServer()) return; CloseLeague(); CloseRoom(); if (Keeps(s) && !StartServer()) return; seat = s; SaveSeat(); Room = NewRoom(Local(s.Address, Keeps(s)), s.Code, s.Secret, Name, null); Room.Open(fresh); if (Server != null && Keeps(s)) Server.Announce(s.Code, Name, "EXHIBITION");
            Table = new Meet(Room, s.Host, false, -1, Build); Hook(Table); desk = null; Table.Year = A.Cfg.Int("year", 1987) == 1986 ? 1986 : 1987; Table.Mercy = A.Cfg.Bool("mercy", true); Table.Park = A.Cfg.Get("ballpark", Sites.Auto); Table.HostSide = A.Cfg.Int("mphome", 1) & 1; if (s.Game != null) Table.Keep(s.Game); A.Push(new LobbyScreen(s.Game != null));
        }

        // ------------------------------------------------------------------ the table: one live game is agreed on
        Season desk; Meet dressedFor; uint dressedAt; int dressedIn; Season dressedOf; CartSetup dressed; Matchup dressedGame;
        /// <summary>The clubs that one chooses from at the table.</summary>
        public Season Clubs { get { if (Table != null && Table.League) return A.Season; int y = Table == null || Lacking ? 1987 : Table.Year; if (desk == null || desk.Lg.Key != y) { desk = new Season(A.OpenLeague(y), 0); desk.LiveStats = false; } return desk; } }
        /// <summary>The host plays with the teams of a custom cartridge that this PC does not have, or with other names in its text file.</summary>
        public bool Lacking { get { return Table != null && !Table.League && Table.Year != 1986 && Table.Year != 1987 && (A.Custom == null || A.Custom.Id != Table.Year || A.Custom.Problem != ""); } }
        public int MySide { get { return Table.Host ? Table.HostSide : 1 - Table.HostSide; } }
        public string HisName { get { Member m = Room == null || Table == null || Table.Other < 0 ? null : Room.Find(Table.Other); return m == null || m.Name == "" ? "YOUR FRIEND" : m.Name; } }
        /// <summary>The game at the table with both sides' men as they will be dressed. While the other one has no club yet, somebody stands in for him.</summary>
        public CartSetup Dressed(out Matchup m)
        {
            Season s = Clubs; if (dressed != null && dressedFor == Table && dressedAt == Table.Stamp && dressedIn == Round && dressedOf == s) { m = dressedGame; return dressed; }
            int all = s.Lg.Teams.Count, mine = Math.Max(0, Table.Mine.Club) % all, his = Table.His == null || Table.His.Club < 0 || Table.His.Club >= all || Table.His.Club == mine ? (mine + 1) % all : Table.His.Club; m = null; if (Table.League) m = Game(s, Table.Kind, Table.A, Table.B);
            if (m == null) { m = new Matchup(); m.Home = MySide == 1 ? mine : his; m.Away = MySide == 1 ? his : mine; m.DH = Table.DH; } Staff he = Table.His; CartSetup c = Dressing.Dress(s, m, MySide == 0 ? Table.Mine : he, MySide == 1 ? Table.Mine : he);
            dressedFor = Table; dressedAt = Table.Stamp; dressedIn = Round; dressedOf = s; dressedGame = m; return dressed = c;
        }
        void Hook(Meet t) { t.Make = Make; t.Go = Go; t.Newest = Newest; t.Given = Given; t.Ended = Ended; }
        League LeagueOf(int year) { return Table != null && Table.League && A.Season != null && A.Season.Lg.Year == year ? A.Season.Lg : A.OpenLeague(year); }

        byte[] Make(uint session, Kept from)
        {
            LiveSetup s; if (from != null) { try { s = LiveSetup.FromBytes(from.Setup, LeagueOf); } catch (InvalidDataException) { return null; } s.Resume = from.Shot; s.ResumeFrame = from.Frame; s.HostSide = from.Side; }
            else
            {
                Matchup m; CartSetup c = Dressed(out m); dressed = null; Season q = Clubs; if (m.Away == m.Home || Table.Mine.Club >= q.Lg.Teams.Count || Table.His != null && Table.His.Club >= q.Lg.Teams.Count) return null; c.Mercy = Table.Mercy; c.Season = Table.League; c.Difficulty = Table.League ? q.Difficulty : A.Cfg.Int("difficulty", 1) & 3; c.Smart = Table.League ? League.Smart : A.Cfg.Bool("brain", true); c.Seed = session == 0 ? 1 : unchecked((int)session); c.Park = Sites.Choose(Table.Park, q.Lg.Teams[m.Home].Code);
                s = new LiveSetup(); s.Cart = c; s.HostSide = Table.HostSide; s.ParkCode = c.Park == null ? "" : c.Park.Code; s.Title = !Table.League ? "EXHIBITION" : m.Series != null ? m.Series.Name + " GAME " + (Table.B + 1) : Fmt.Date(q.DateOf(m.Day)); }
            s.Year = s.Cart.Lg.Key; s.Session = session; s.Cart.Control[s.HostSide] = 0; s.Cart.Control[1 - s.HostSide] = 1; return Bytes(s);
        }
        static byte[] Bytes(LiveSetup s) { MemoryStream m = new MemoryStream(); using (BinaryWriter w = new BinaryWriter(m)) s.Save(w); return m.ToArray(); }

        uint liveId; byte[] liveBase; int liveSide; readonly List<KeyValuePair<int, byte[]>> early = new List<KeyValuePair<int, byte[]>>();
        bool Go(byte[] packed, uint session, uint id)
        {
            LiveScreen was = Live; try
            {
                LiveSetup s = LiveSetup.FromBytes(packed, LeagueOf); if (s.Session != session || s.HostSide < 0 || s.HostSide > 1) return false; int side = Table.Host ? s.HostSide : 1 - s.HostSide; if (Table.League && s.Cart.Team[side] != A.Season.UserTeam) return false;
                byte[] shot = s.Resume; s.Resume = null; byte[] plain = Bytes(s); s.Resume = shot; Screen lobby = Lobby; if (lobby == null) return false; A.Cfg.Save(); Live = null; A.Down(lobby); if (Table == null || Room == null) return false; LiveScreen l = new LiveScreen(s, Room, Table.Other, HisName, Table.Host, Done); l.Keep = KeepShot; l.Lines = Table.League ? A.Season : null; l.Of = Table.League ? Game(A.Season, Table.Kind, Table.A, Table.B) : null;
                liveId = id; liveBase = plain; liveSide = side; Live = l; A.Push(l); Room.Busy = true; foreach (KeyValuePair<int, byte[]> k in early) l.Hear(k.Key, k.Value); early.Clear(); return true;
            }
            catch (InvalidDataException) { } catch (IOException) { } if (Live != null && Live != was) Live = null; return false;
        }
        Screen Lobby { get { foreach (Screen q in A.Pages) { LobbyScreen l = q as LobbyScreen; if (l != null && l.Table == Table) return q; } return null; } }

        // ---- the snapshots of a game that is not over
        Kept Snap(byte[] shot, int frame)
        {
            Kept k = new Kept { Id = liveId, Other = Table.Other, Name = HisName, Kind = Table.Kind, A = Table.A, B = Table.B, Side = liveSide, Frame = frame, Setup = liveBase, Shot = shot }; BoxScore b = Live.Box; int inning = Math.Max(1, Math.Max(b.Line[0].Count, b.Line[1].Count)); k.Text = b.Runs[liveSide] + "-" + b.Runs[1 - liveSide] + " IN THE " + Nth(inning); return k;
        }
        public static string Nth(int n) { return n + (n % 100 > 10 && n % 100 < 14 ? "TH" : n % 10 == 1 ? "ST" : n % 10 == 2 ? "ND" : n % 10 == 3 ? "RD" : "TH"); }
        void KeepShot(byte[] shot, int frame) { if (Live == null || shot == null) return; Store(Snap(shot, frame)); }
        Kept Newest() { if (Live != null) { byte[] d = Live.Snapshot(); if (d != null) return Snap(d, Live.FrameNo); } if (!Table.League) return seat == null ? null : seat.Game; return Shelved(Table.Kind, Table.A, Table.B); }
        /// <summary>The snapshot of a league game that was put away, null: none.</summary>
        public Kept Shelved(int kind, int a, int b) { if (League != null) foreach (Kept k in Shelf) if (k.Same(kind, a, b)) return k; return null; }
        byte[] shelfOf; List<Kept> shelf = new List<Kept>(); public List<Kept> Shelf { get { if (League == null) return new List<Kept>(); if (League.Suspended != shelfOf) { shelfOf = League.Suspended; shelf = Kept.Shelf(shelfOf); } return shelf; } }
        /// <summary>The games that wait for the two managers: first those that have been begun, which may also lie ahead of my calendar.</summary>
        public List<OpenGame> Waiting()
        {
            List<OpenGame> l = new List<OpenGame>(); if (League == null || League.View == null || League.MyClub < 0) return l; List<OpenGame> open = new List<OpenGame>(League.Open);
            foreach (Kept k in Shelf) { Matchup m = Played3(League.View, k.Kind, k.A, k.B) ? null : Game(League.View, k.Kind, k.A, k.B); if (m == null) continue; int code = League.KeyOf(m).Code, i = open.FindIndex(delegate(OpenGame g) { return g.Key.Code == code; }); if (i >= 0) { l.Add(open[i]); open.RemoveAt(i); } else l.Add(new OpenGame { Matchup = m, Other = League.Other(m), Key = League.KeyOf(m) }); } l.AddRange(open); return l;
        }
        /// <summary>A begun game on a console of its own, up to the next pitch: there the simulator goes on. null: this PC has none of it, or it does not run any more.</summary>
        CartGame Begun(Matchup m)
        {
            int k, a, b; Key3(League.View, m, out k, out a, out b); Kept q = Shelved(k, a, b); if (q == null) return null; try { LiveSetup s = LiveSetup.FromBytes(q.Setup, delegate { return League.View.Lg; }); CartGame g = LiveScreen.Console(A, s); return LivePack.Load(g, q.Shot) && NetPlay.ToPitch(g) ? g : null; } catch (InvalidDataException) { return null; }
        }
        void Given(Kept k) { k.Other = Table.Other; k.Kind = Table.Kind; k.A = Table.A; k.B = Table.B; k.Name = HisName; k.Text = Kept.Flip(k.Text); Store(k); }
        void Store(Kept k) { if (Table != null && !Table.League) { if (seat != null) { seat.Game = k; SaveSeat(); } return; } if (League == null) return; List<Kept> l = new List<Kept>(Shelf); l.RemoveAll(delegate(Kept x) { return x.Same(k.Kind, k.A, k.B); }); l.Insert(0, k); if (l.Count > Kept.Room) { A.Note("TOO MANY BEGUN GAMES: THE OLDEST ONE WILL START ANEW"); l.RemoveRange(Kept.Room, l.Count - Kept.Room); } Shelve(l); if (Live != null) SaveShelf(); else SaveLeague(); }
        /// <summary>While a live game runs only the begun games are written, into a small file of their own: writing the whole league would stop the play of both sides for a moment. The next SaveLeague makes it superfluous.</summary>
        string ShelfFile { get { return FileOf(League.Code) + ".live"; } }
        void SaveShelf() { try { Directory.CreateDirectory(Dir); string f = ShelfFile, t = f + ".tmp"; File.WriteAllBytes(t, League.Suspended ?? new byte[0]); if (File.Exists(f)) File.Replace(t, f, null); else File.Move(t, f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        /// <summary>The program ended in the middle of a live game without saying goodbye: its last snapshot is in the small file.</summary>
        void FindShelf() { try { string f = ShelfFile; if (!File.Exists(f)) return; byte[] d = File.ReadAllBytes(f); if (Kept.Shelf(d).Count > 0) League.Suspended = d; } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        /// <summary>Several games are in Suspended, and Renew looks after them; League.LiveOther stays -1, so that the league itself never throws them away.</summary>
        void Shelve(List<Kept> l) { League.Suspended = l.Count == 0 ? null : Kept.Pack(l); unsaved = true; }
        void Forget() { if (Table != null && !Table.League) { if (seat != null && seat.Game != null) { seat.Game = null; SaveSeat(); } return; } if (League == null || Table == null) return; List<Kept> l = new List<Kept>(Shelf); if (l.RemoveAll(delegate(Kept x) { return x.Same(Table.Kind, Table.A, Table.B); }) > 0) Shelve(l); }

        /// <summary>Called by the game's page when it is over, whatever the reason.</summary>
        void Done(LiveScreen l, LiveEnd e)
        {
            if (l != Live || Table == null) return; bool there = A.Pages.Contains(l), league = Table.League; BoxScore b = l.Box; string he = HisName; if (!there && e == LiveEnd.Left) e = LiveEnd.Suspended;          // not left through the menu: the window is being closed, and that must not lose a game
            if (e == LiveEnd.Suspended || e == LiveEnd.Broken) { byte[] d = l.Snapshot(); if (d != null) Store(Snap(d, l.FrameNo)); }
            Live = null; early.Clear(); if (Room != null) Room.Busy = false; if (e == LiveEnd.Finished) { b.Final = true; if (Table.Host) { if (b.WinnerSide == Table.HostSide) Table.HostWins++; else Table.GuestWins++; } Forget(); } else if (e == LiveEnd.Left) Forget();
            Table.Over(e == LiveEnd.Finished ? Meet.Finished : e == LiveEnd.Left ? Meet.Left : Meet.PutAway); if (e == LiveEnd.Suspended || e == LiveEnd.Broken) Table.Keep(Newest());
            if (e == LiveEnd.Finished && league) { Matchup m = Game(A.Season, Table.Kind, Table.A, Table.B); if (m != null) Count(m, b, 2); played = true; }
            if (!there) return; A.Down(l); if (e == LiveEnd.Finished) { BoxScreen x = league ? new BoxScreen(new List<BoxScore>(new BoxScore[] { b }), 0) : new BoxScreen(b, l.Setup.Cart.Lg, l.Played); if (A.Top == l) A.Swap(x); else A.Push(x); return; }
            A.Pop(); bool his = l.Why == "LEFT"; A.Note(e == LiveEnd.Left ? his ? he + " HAS ENDED THE GAME" : "THE GAME WAS ENDED" : e == LiveEnd.Suspended ? his ? he + " HAS LEFT. YOU TWO CAN CONTINUE ANY TIME" : "THE GAME IS PUT AWAY. YOU TWO CAN CONTINUE ANY TIME" : "THE GAME STOPPED. CONTINUE WITH " + he + " FROM THE LAST PICTURE");
        }
        /// <summary>The other one has closed the game and his last words did not reach us.</summary>
        void Ended(int how) { LiveScreen l = Live; if (l == null || l.Box.Final) return; Done(l, (how == Meet.Left || how == Meet.Finished) && !Table.League ? LiveEnd.Left : LiveEnd.Suspended); }
        bool played; /// <summary>The league game of this table is finished: its page closes itself.</summary>
        public bool Played { get { return played; } }

        /// <summary>The page of the table is closed.</summary>
        public void LeaveTable()
        {
            if (Table == null) return; Meet t = Table; Table = null; dressed = null; played = false; t.Phase = Meet.Gone; if (t.League) { bye.Add(new Farewell { Table = t, Until = Now + 8 }); return; }
            if (Server != null && seat != null) Server.Hush(seat.Code); bye.Add(new Farewell { Table = t, Room = Room, Until = Now + 2 }); Room = null; seat = null;
        }
        /// <summary>A table that was left: the other one is still told so for a moment.</summary>
        sealed class Farewell { public Meet Table; public Room Room; public double Until; } readonly List<Farewell> bye = new List<Farewell>();

        // ---- league games
        /// <summary>A league game from its numbers; the season's own Matchup of the same game may belong to an older picture of the season.</summary>
        public static Matchup Game(Season s, int kind, int a, int b)
        {
            if (s == null || s.Shared == null || (kind == 0 ? a < 0 || a >= s.Lg.Schedule.Count : kind != 1 || a < 0 || a >= GameKey.SeriesName.Length || b < 0 || b > 6)) return null; return s.Shared.Of(kind == 0 ? GameKey.Regular(a) : GameKey.Post(a, b));
        }
        public static void Key3(Season s, Matchup m, out int kind, out int a, out int b) { GameKey k = s.Shared.KeyOf(m); kind = k.Kind; a = kind == 0 ? k.Index : k.Series; b = k.Number; }
        /// <summary>The calendar day of a game; Matchup.Day is the day on which it is played when it is made up.</summary>
        public static string DayText(Season s, Matchup m) { return s.DateOf(m.SchedIndex >= 0 ? s.DayOf[m.SchedIndex] : m.Day).ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant(); }
        public static string Title(Season s, Matchup m) { return m.Title(s.Lg) + ", " + (m.Series != null ? m.Series.Name + " GAME " + (s.Shared.KeyOf(m).Number + 1) : DayText(s, m)); }
        /// <summary>Has this game a result?</summary>
        public static bool Played3(Season s, int kind, int a, int b) { if (kind == 0) return a >= 0 && a < s.Results.Length && s.Results[a] != null || s.Post.Count > 0; foreach (Series q in s.Post) if (a >= 0 && a < GameKey.SeriesName.Length && q.Name == GameKey.SeriesName[a]) return q.Games.Count > b || q.Done; return false; }
        /// <summary>The same game in the season as it is now, null: it is over or not there any more.</summary>
        public Matchup Again(Matchup m) { int k, a, b; Key3(A.Season, m, out k, out a, out b); return Played3(A.Season, k, a, b) ? null : Game(A.Season, k, a, b); }

        /// <summary>Asks another manager to play this game now.</summary>
        public void Invite(int other, Matchup m)
        {
            Member o = Room == null || Room.State != RoomState.Online ? null : Room.Find(other); if (o == null || !o.Online) { A.Snd.Bad(); A.Note(NameOf(other) + " IS NOT ONLINE NOW"); return; } A.SaveSeason(); int k, a, b; Key3(A.Season, m, out k, out a, out b);
            foreach (Meet c in Calls.ToArray()) if (c.Other == other && c.Kind == k && c.A == a && c.B == b) { Accept(c); return; }      // he has asked already
            Meet t = new Meet(Room, true, true, other, Build); Hook(t); t.Kind = k; t.A = a; t.B = b; t.Year = A.Season.Lg.Year; t.DH = m.DH; t.Mercy = A.Season.MercyRule; t.Park = A.Cfg.Get("ballpark", Sites.Auto); t.HostSide = m.Home == A.Season.UserTeam ? 1 : 0; Open(t, false);
        }
        void Open(Meet t, bool ready) { LeaveTable(); Table = t; played = false; dressed = null; Kept k = Shelved(t.Kind, t.A, t.B); if (k != null) t.Keep(k); A.Push(new LobbyScreen(ready)); }
        /// <summary>Invitations that wait for an answer.</summary>
        public readonly List<Meet> Calls = new List<Meet>(); readonly List<uint> refused = new List<uint>();
        public void Accept(Meet c) { Calls.Remove(c); if (Table != null || League == null) { c.Phase = Meet.Busy; return; } A.SaveSeason(); Hook(c); c.Phase = Meet.Here; Open(c, c.HisLive); }
        public void Refuse(Meet c) { Calls.Remove(c); refused.Add(c.Table); if (refused.Count > 40) refused.RemoveAt(0); c.Phase = Meet.NotNow; bye.Add(new Farewell { Table = c, Until = Now + 8 }); }
        public string CallText(Meet c) { Matchup m = A.Season == null ? null : Game(A.Season, c.Kind, c.A, c.B); return m == null ? "A GAME" : Title(A.Season, m); }

        // ------------------------------------------------------------------ messages
        void Hear(int from, byte[] d)
        {
            if (d.Length == 0) return; if (d[0] == CheckSays) { if (League != null && d.Length == 13) { theirs[from] = new KeyValuePair<uint, ulong>(BitConverter.ToUInt32(d, 1), BitConverter.ToUInt64(d, 5)); Differ(from); } return; } if (d[0] < 16) { if (Live != null) Live.Hear(from, d); else if (Table != null && early.Count < 200) early.Add(new KeyValuePair<int, byte[]>(from, d)); return; }
            if (Table != null && Table.Hear(from, d, Now)) return; foreach (Farewell f in bye) if (f.Room == null && f.Table.Hear(from, d, Now)) return; foreach (Meet c in Calls) if (c.Hear(from, d, Now)) return; if (League == null || A.Season == null || League.MyClub < 0) return;
            if (d[0] == Meet.HostSays)
            {
                Meet c = Meet.Called(Room, from, d, Build, Now); if (c == null || refused.Contains(c.Table)) return; Matchup m = Game(A.Season, c.Kind, c.A, c.B); if (m == null || m.Away != League.MyClub && m.Home != League.MyClub) return;
                if (Table != null && Table.Other == from && Table.Kind == c.Kind && Table.A == c.A && Table.B == c.B)
                {   // both have asked at the same moment, or his program was started again: the member with the smaller number is the host
                    if (Live != null || Table.Host && Room.Me < from && !c.HisLive) return; Hook(c); c.Mine.Set(Table.Mine); c.Phase = Meet.Here; Kept k = Newest(); if (k != null) c.Keep(k); Table = c; dressed = null; return;      // while my game still runs, my own words call him back to it
                }
                Calls.RemoveAll(delegate(Meet x) { return x.Other == from; }); if (Calls.Count >= 26) return; if (Playing || Table != null) { c.Phase = Meet.Busy; A.Note(NameOf(from) + " WANTS TO PLAY " + CallText(c)); } else Flash(); Calls.Add(c); return;
            }
            int kind, a, b; if (d[0] != Meet.GuestSays || !Meet.Waits(d, out kind, out a, out b) || Table != null) return; Matchup g = Game(A.Season, kind, a, b); if (g == null || League.Other(g) != from || Playing || Now < askedBack || !Quiet) return;
            askedBack = Now + 30; int o = from; A.Push(new Ask(NameOf(o) + " IS WAITING", "Your game continues: " + Title(A.Season, g) + ".", new string[] { "CONTINUE", "NOT NOW" }, delegate(int r) { if (r == 0) { Matchup x = Game(A.Season, kind, a, b); if (x != null) Invite(o, x); if (Table != null) Table.Ready = true; } }));
        }
        double askedBack;
        /// <summary>A game is on the screen, ours or any other.</summary>
        public bool Playing { get { foreach (Screen s in A.Pages) if (s is PlayScreen) return true; return false; } }
        /// <summary>No game, no text being typed, no question open: something may come up.</summary>
        bool Quiet { get { if (Playing) return false; Screen t = A.Top; return !(t is Ask) && !(t is TextScreen) && !(t is LobbyScreen) && !(t is AheadScreen) && !(t is InviteScreen) && !(t is ControlsScreen); } }

        // ------------------------------------------------------------------ leagues
        bool unsaved; int written; double saveAt, deriveAt, sayAt; /// <summary>Many entries follow each other (SIM AHEAD): the file is written twice a second, not after each one.</summary>
        public bool Batch;
        void Wrote() { unsaved = true; if (!Batch) SaveLeague(); if (Room != null && League != null) Room.Wrote(); }
        /// <summary>All entries that are here.</summary>
        int Entries { get { int n = 0; for (int i = 0; i < Wire.MaxMembers; i++) n += League.Count(i); return n; } }
        /// <summary>Notes the lineups and writes the file of the open league.</summary>
        public bool Save() { if (League == null) return false; if (League.Known && League.MyClub >= 0) League.NotePlan(); return SaveLeague(); }
        bool SaveLeague()
        {
            if (League == null || !League.Known) return true; saveAt = Now + .5; string why; try { Directory.CreateDirectory(Dir); League.Save(FileOf(League.Code)); unsaved = false; written = Entries; if (League.MyClub >= 0 && A.Cfg.Get("last", "") != "online:" + League.Code) { A.Cfg.Set("last", "online:" + League.Code); A.Cfg.Save(); } if (File.Exists(ShelfFile)) File.Delete(ShelfFile); WriteCard(); return true; } catch (IOException e) { why = e.Message; } catch (UnauthorizedAccessException e) { why = e.Message; }
            unsaved = true; saveAt = Now + 10; A.Note("COULD NOT SAVE: " + why); return false;
        }

        /// <summary>What the list of leagues shows: a small text file beside each league, so that the list need not open the leagues themselves.</summary>
        public sealed class Card { public string Code = "", Name = "", Club = "", Day = "", Others = "", File = "", Pc = ""; public int Year; public DateTime When, Synced, Look; public readonly Dictionary<int, DateTime> Seen = new Dictionary<int, DateTime>(), Heard = new Dictionary<int, DateTime>(); public readonly Dictionary<int, long> Gap = new Dictionary<int, long>(); }      // Heard: when something new of his came in. Look: when this program was last in the room; Gap: its longest pause since it last saw him, in hours
        Card card; string cardText = "";
        void WriteCard()
        {
            if (card == null) card = new Card(); if (Room != null && Room.State == RoomState.Online && League.Unsent == 0) card.Synced = DateTime.UtcNow; StringBuilder b = new StringBuilder(); List<string> o = new List<string>(); foreach (Manager m in League.Managers) if (m.Member != League.Me) o.Add(m.Name);
            Season v = League.View; b.Append("name=" + League.Name + "\r\nyear=" + League.Year + "\r\nclub=" + (v != null && League.MyClub >= 0 ? v.Lg.Teams[League.MyClub].FullName.ToUpperInvariant() : "") + "\r\nday=" + (v != null && League.MyClub >= 0 ? Where(v) : "") + "\r\nothers=" + string.Join(", ", o.ToArray()) + "\r\npc=" + Pc + "\r\n");
            foreach (KeyValuePair<int, DateTime> s in card.Seen) b.Append("seen" + s.Key + "=" + s.Value.Ticks / 600000000 * 600000000 + "\r\n"); foreach (KeyValuePair<int, DateTime> s in card.Heard) b.Append("heard" + s.Key + "=" + s.Value.Ticks / 600000000 * 600000000 + "\r\n"); foreach (KeyValuePair<int, long> s in card.Gap) b.Append("gap" + s.Key + "=" + s.Value + "\r\n"); b.Append("look=" + card.Look.Ticks / 600000000 * 600000000 + "\r\n"); b.Append("synced=" + card.Synced.Ticks / 600000000 * 600000000 + "\r\n"); if (b.ToString() == cardText) return; try { File.WriteAllText(Path.Combine(Dir, League.Code + ".card"), b.ToString()); cardText = b.ToString(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        /// <summary>How far my season is, for the list of leagues.</summary>
        string Where(Season v)
        {
            if (v.SeasonOver) return "SEASON OVER"; if (!League.Weekly) return v.Post.Count > 0 ? "POSTSEASON" : Fmt.Date(v.TodayDate); int comp, men; League.CanAdvance(out comp, out men); int left = comp + men; return "WEEK " + (League.Week + 1) + ", " + (League.Ready(League.Me) ? "ADVANCED" : left == 0 ? "READY TO ADVANCE" : left + (left == 1 ? " GAME LEFT" : " GAMES LEFT"));
        }
        static Card ReadCard(string rbl)
        {
            Card c = new Card(); c.File = rbl; c.Code = Path.GetFileNameWithoutExtension(rbl).ToUpperInvariant(); try { c.When = System.IO.File.GetLastWriteTime(rbl); foreach (string l in System.IO.File.ReadAllLines(Path.ChangeExtension(rbl, ".card"))) { int i = l.IndexOf('='); if (i < 1) continue; string k = l.Substring(0, i), v = l.Substring(i + 1); long t; int n; if (k == "name") c.Name = v; else if (k == "year") int.TryParse(v, out c.Year); else if (k == "club") c.Club = v; else if (k == "day") c.Day = v; else if (k == "others") c.Others = v; else if (k == "pc") c.Pc = v; else if (k == "synced" && long.TryParse(v, out t) && t > 0 && t < DateTime.MaxValue.Ticks) c.Synced = new DateTime(t, DateTimeKind.Utc); else if (k == "look" && long.TryParse(v, out t) && t > 0 && t < DateTime.MaxValue.Ticks) c.Look = new DateTime(t, DateTimeKind.Utc); else if (k.StartsWith("gap") && int.TryParse(k.Substring(3), out n) && long.TryParse(v, out t) && t > 0) c.Gap[n] = t; else if ((k.StartsWith("seen") || k.StartsWith("heard")) && int.TryParse(k.Substring(k[0] == 's' ? 4 : 5), out n) && long.TryParse(v, out t) && t > 0 && t < DateTime.MaxValue.Ticks) (k[0] == 's' ? c.Seen : c.Heard)[n] = new DateTime(t, DateTimeKind.Utc); } } catch (IOException) { } catch (UnauthorizedAccessException) { } return c;
        }
        /// <summary>All leagues on this PC, the one played last first.</summary>
        public List<Card> Leagues()
        {
            List<Card> l = new List<Card>(); try { if (Directory.Exists(Dir)) foreach (string f in Directory.GetFiles(Dir, "*.rbl")) { Card c = ReadCard(f); if (c.Name == "") { LeagueCard k = SharedLeague.Peek(f); if (k == null) c.Name = "FILE CANNOT BE READ"; else { c.Name = k.Name; c.Year = k.Year; c.Synced = k.Synced; c.Others = k.Others; if (k.Club >= 0) c.Day = Fmt.Date(k.Day); } } l.Add(c); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            l.Sort(delegate(Card a, Card b) { return b.When.CompareTo(a.When); }); return l;
        }
        /// <summary>Takes a league off the list. Its files only move to online\removed; whoever joins with its code again gets them back, and with them his place.</summary>
        public void Remove(Card c) { if (!Hold(c.Code)) return; Free(); Shift(c.Code, Dir, Gone); }
        string Gone { get { return Path.Combine(Dir, "removed"); } }
        void Shift(string code, string from, string to)
        {
            try { if (!Directory.Exists(from)) return; Directory.CreateDirectory(to); foreach (string e in new string[] { ".rbl", ".rbl.bak", ".rbl.live", ".card" }) { string f = Path.Combine(from, code + e), t = Path.Combine(to, code + e); if (!File.Exists(f)) continue; if (File.Exists(t)) File.Delete(t); File.Move(f, t); } } catch (IOException e) { A.Note(e.Message); } catch (UnauthorizedAccessException) { A.Note("WINDOWS DOES NOT ALLOW MOVING THIS FILE."); }
        }
        /// <summary>The name of the league to go on with, for the title page.</summary>
        public static string Label(string path) { Card c = ReadCard(path); return c.Name + (c.Club != "" && c.Day != "" ? ", " + c.Day : ""); }

        FileStream hold;
        /// <summary>Only one window at a time has a league open: two would write over each other's file. Windows gives the mark free by itself when a program dies.</summary>
        bool Hold(string code)
        {
            Free(); string f = FileOf(code) + ".open"; try { Directory.CreateDirectory(Dir); hold = new FileStream(f, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); return true; } catch (IOException) { } catch (UnauthorizedAccessException) { } if (!File.Exists(f)) return true;       // a folder that cannot be written: saving will say so
            A.Note("THIS LEAGUE IS OPEN IN ANOTHER WINDOW OF THE PROGRAM"); return false;
        }
        void Free() { if (hold != null) hold.Dispose(); hold = null; }
        public bool OpenLeague(string path)
        {
            Card c = ReadCard(path); if (!Foreign(c.Pc)) return OpenMine(path);
            A.Push(new Ask("THIS LEAGUE COMES FROM ANOTHER PC", "The file of " + (c.Name == "" ? c.Code : c.Name) + " was copied. Whoever opens it plays\nas the manager who made it" + (c.Club == "" ? "." : ": " + c.Club + "."), new string[] { "GO BACK", "I AM SOMEBODY ELSE: JOIN WITH MY OWN CLUB", "IT IS MINE, I HAVE A NEW PC" }, delegate(int r)
            {
                if (r == 2) OpenMine(path); if (r != 1) return; if (!Hold(c.Code)) return; Free(); Shift(c.Code, Dir, Path.Combine(Dir, "copied")); if (File.Exists(path)) return;
                OnlineScreen.AskName(A, delegate { if (!Enter(c.Code, AddressOf(c.Code))) A.Note("JOIN WITH THE CODE " + Wire.Show(c.Code) + " WHEN THERE IS A RELAY"); });
            })); return true;
        }
        bool OpenMine(string path)
        {
            if (League != null) A.Home(); if (!Hold(Path.GetFileNameWithoutExtension(path))) return true; bool open = false; try { return Load(path, out open); } finally { if (!open) Free(); }
        }
        bool Load(string path, out bool open)
        {
            open = false; SharedLeague l; try { try { l = SharedLeague.Load(path, A.OpenLeague); } catch (InvalidDataException e) { if (!e.Message.Contains("damaged") && !e.Message.Contains("not a league")) throw; l = Second(path); if (l == null) throw; } catch (EndOfStreamException) { l = Second(path); if (l == null) throw; } }
            catch (InvalidDataException e) { A.Note(e.Message); return true; } catch (EndOfStreamException) { A.Note("THIS LEAGUE FILE IS DAMAGED."); return true; } catch (IOException e) { A.Note("COULD NOT OPEN THE LEAGUE: " + e.Message); return true; } catch (UnauthorizedAccessException) { A.Note("WINDOWS DOES NOT ALLOW OPENING THIS FILE."); return true; } catch (Exception) { A.Note("THIS LEAGUE FILE IS DAMAGED."); return true; }
            FileStream mark = hold; hold = null; Begin(l, mark); open = true; return true;
        }
        /// <summary>The league file is damaged: the one before it takes its place, and the room adds what is missing. null: that one is no good either.</summary>
        SharedLeague Second(string path)
        {
            string old = path + ".bak", bad = path + ".damaged"; try { if (!File.Exists(old)) return null; SharedLeague l = SharedLeague.Load(old, A.OpenLeague); if (File.Exists(bad)) File.Delete(bad); File.Move(path, bad); File.Copy(old, path); l.FileName = path; A.Note("THE LEAGUE FILE WAS DAMAGED: THE COPY FROM JUST BEFORE IS USED"); return l; } catch (IOException) { return null; } catch (InvalidDataException) { return null; } catch (UnauthorizedAccessException) { return null; }
        }
        /// <summary>A new league of mine; the club is chosen on the next page.</summary>
        public bool NewLeague(string name, int year, Rules rules) { string at = NewAddress(); if (at == "") return false; string code; do code = Wire.NewCode(true); while (File.Exists(FileOf(code))); Begin(SharedLeague.Create(at, code, Wire.NewSecret(), Name, name, year, rules, A.OpenLeague)); return true; }
        /// <summary>Opens the pages of a league over the title page.</summary>
        void Begin(SharedLeague l) { Begin(l, null); }
        void Begin(SharedLeague l, FileStream mark)
        {
            A.Home(); CloseAll(); if (mark != null) hold = mark; else Hold(l.Code); League = l; if (l.Known) FindShelf(); l.Wrote = Wrote; l.Begun = Begun; l.Unseen = Unseen; trial = null; tried = false; offers.Clear(); questions.Clear(); written = 0; card = ReadCard(FileOf(l.Code)); cardText = ""; for (int i = 0; i < had.Length; i++) had[i] = l.Count(i); noted.Clear(); first = true; weekWas = -1; ahead.Clear(); odd.Clear(); told = 0; toldTo = 0; if (l.MyClub >= 0) A.Cfg.Set("last", "online:" + l.Code); A.Cfg.Save(); if (!Connect()) A.Note("THIS PC CANNOT HOST THE LEAGUE NOW: OFFLINE"); if (l.Known) { SaveLeague(); Renew(); } if (!l.Known) A.Push(new JoinScreen()); else if (l.MyClub < 0) A.Push(new ClubScreen()); else { A.Season = l.View; A.Push(new HubScreen()); }
        }
        /// <summary>The room of the open league. One that has nothing of its maker's log yet is made now.</summary>
        double openedAt = -99; string trial; bool tried;
        /// <summary>trial: the league is looked for at the relay's present address, because the one it was begun with does not answer. The league takes it over once it has been found there.</summary>
        bool Elsewhere { get { return League.Known && Relay != "" && Relay != League.Address && !Keeps(League); } }
        bool Connect()
        {
            openedAt = Now; if (Elsewhere && League.Me <= 0 && League.MyClub < 0 && League.Synced == DateTime.MinValue) { League.Address = Relay; unsaved = true; }       // begun with a wrong address and never been anywhere: no harm in another one
            string at = Place(); if (at == "") return false; Room = NewRoom(at, League.Code, League.Secret, League.MyName, League); Room.Open(League.Me == 0 && League.Unsent >= League.Count(0)); return true;
        }
        /// <summary>Where the room of the open league is. A league of this PC: at the server of another window, if that keeps the rooms already, else at our own one. "": this PC cannot keep it now.</summary>
        string Place()
        {
            if (!Keeps(League)) return trial ?? League.Address; int other = Beside(); if (other > 0) return "ws://127.0.0.1:" + other; if (!StartServer()) return ""; keeping = true; Server.Announce(League.Code, League.Name, "LEAGUE"); return "ws://127.0.0.1:" + Server.Port;
        }
        /// <summary>Connects again, after an answer that ended the attempts; at the relay's present address and at the league's own one by turns, if they are not the same.</summary>
        public void Retry() { if (League == null) return; if (Room != null) Room.Dispose(); Room = null; trial = trial == null && Elsewhere ? Relay : null; Connect(); }
        /// <summary>True: another room is being asked now.</summary>
        bool Follow()
        {
            if (trial != null) { if (Room.State == RoomState.Online) { League.Address = trial; trial = null; unsaved = true; } else if (Room.State == RoomState.Refused && Room.ErrorCode == 1 || Room.State == RoomState.Offline && Room.Problem != "" && Now > openedAt + 30) { Retry(); return true; } return false; }
            if (tried || !Elsewhere || Room.State != RoomState.Offline || Room.Problem == "" || Now < openedAt + 8) return false; tried = true; Retry(); return true;
        }

        /// <summary>A probe: joins a room that does not exist. The answer NO SUCH GAME says that the relay works.</summary>
        public Room Probe() { Room r = NewRoom(Relay, Wire.NewCode(false), Wire.NewSecret(), Name == "" ? "PLAYER" : Name, null); r.Open(false); return r; }
        /// <summary>The room of the table is announced in this house.</summary>
        public bool InHouse { get { return Server != null && Room != null && (League != null ? Keeps(League) : seat != null && Keeps(seat)); } }
        /// <summary>A league or a room is open.</summary>
        public bool InUse { get { return League != null || Room != null; } }
        /// <summary>Connected, and everything of mine has gone out.</summary>
        public bool Synced { get { return League != null && Room != null && Room.State == RoomState.Online; } }
        /// <summary>The date of a day in the calendar of a year.</summary>
        public DateTime DateOf(int year, int day) { if (League != null && League.View != null) return League.View.DateOf(day); return new Season(A.OpenLeague(year), 0).DateOf(day); }
        /// <summary>A.Season is the league's newest picture; nothing is worked out for that.</summary>
        public void Fresh() { if (League != null && League.View != null && League.MyClub >= 0 && A.Season != League.View) { A.Season = League.View; Round++; } }

        /// <summary>Goes up whenever the season was worked out anew: a page that holds something of it (a setup, a game) looks here whether that still counts. The Season object itself stays the same.</summary>
        public int Round;
        /// <summary>The season as it is with everything that has come in. Pages take it from A.Season at every picture.</summary>
        public void Renew()
        {
            if (League == null) return; if (League.Known && League.MyClub >= 0) League.NotePlan(); System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); if (League.Dirty) League.Derive(); deriveAt = Now + Math.Max(.3, w.Elapsed.TotalSeconds * 6); if (!League.Known) return; Round++;       // a league that is joined is known only after its first entries were worked out
            Season n = League.View; if (n != null && League.MyClub >= 0) A.Season = n; if (Shelf.Count > 0 && n != null && League.MyClub >= 0) { List<Kept> l = new List<Kept>(Shelf); if (l.RemoveAll(delegate(Kept k) { return Played3(n, k.Kind, k.A, k.B); }) > 0) Shelve(l); }
            News(); if (League.MyClub < 0) foreach (Screen s in A.Pages) if (s is HubScreen) { A.Down(s); A.Swap(new ClubScreen()); A.Note("YOU HAVE NO CLUB NOW. CHOOSE ONE"); break; }
        }
        /// <summary>A game of mine is over: into the league with it. how: 0 against the computer, 2 live.</summary>
        public void Count(Matchup m, BoxScore b, int how)
        {
            int had = League.Count(League.Me); try
            {
#if TEST
                if (App.Boom == "Count") { App.Boom = ""; League.Boom = 1; }
#endif
                League.Report(m, b, how); Renew();
            }
            catch (Exception e) { Trouble(e, "a result", League.Count(League.Me) > had ? "THE RESULT IS KEPT" : "YOUR LEAGUE IS SAFE"); } if (unsaved) SaveLeague();       // the entry itself is in the log before anything is worked out from it
        }

        /// <summary>My game of today, null: none (also in a season of one's own).</summary>
        public Matchup Today { get { return A.Season.UserGame(); } }
        /// <summary>Everybody who has a club.</summary>
        public int Heads { get { int n = 0; if (League != null) foreach (Manager m in League.Managers) if (m.Club >= 0) n++; return n; } }
        public string NameOf(int member) { if (League != null) foreach (Manager m in League.Everybody) if (m.Member == member && m.Name != "") return m.Name; Member q = Room == null ? null : Room.Find(member); return q == null || q.Name == "" ? "THE OTHER MANAGER" : q.Name; }
        public Manager ManagerOf(int club) { if (League != null) foreach (Manager m in League.Managers) if (m.Club == club) return m; return null; }
        /// <summary>For whom the season waits. Somebody who is here only needs a few seconds to say that he is through.</summary>
        public string WaitText { get { string w = League == null ? "" : League.Waiting; if (w.EndsWith(" TO CONNECT")) foreach (Manager m in League.Managers) if (w == "WAITING FOR " + m.Name + " TO CONNECT" && IsOnline(m.Member)) return "ONE MOMENT: THE " + (League.Weekly ? "WEEK" : "REGULAR SEASON") + " IS BEING CLOSED"; return w; } }
        public bool IsOnline(int member) { Member m = Room == null || Room.State != RoomState.Online ? null : Room.Find(member); return m != null && m.Online; }
        public DateTime LastSeen(int member) { DateTime t; return card != null && card.Seen.TryGetValue(member, out t) ? t : DateTime.MinValue; }
        /// <summary>For how many days this program has neither seen him in the room nor got anything new from him, -1: not known. A long pause of this program itself does not count, only its first two days do: whoever comes back from a holiday must not take the others for gone, who may have been here every day.</summary>
        int Unseen(int member)
        {
            if (IsOnline(member)) return 0; DateTime a = LastSeen(member), b; if (card != null && card.Heard.TryGetValue(member, out b) && b > a) a = b; if (a == DateTime.MinValue) return -1;
            long gap; double d = (DateTime.UtcNow - a).TotalDays; if (card.Gap.TryGetValue(member, out gap) && gap > 48) d -= (gap - 48) / 24.0; return Math.Max(0, (int)Math.Min(9999, d));
        }
        readonly int[] had = new int[Wire.MaxMembers];
        /// <summary>Notes who is here, and who has sent something.</summary>
        void Watch()
        {
            if (card == null || Room.State != RoomState.Online) return; DateTime t = DateTime.UtcNow; double away = card.Look == DateTime.MinValue ? 0 : (t - card.Look).TotalHours; card.Look = t; long old; if (away > 48) for (int i = 0; i < had.Length; i++) if ((card.Seen.ContainsKey(i) || card.Heard.ContainsKey(i)) && (!card.Gap.TryGetValue(i, out old) || old < away)) card.Gap[i] = (long)Math.Min(away, 1e6);
            foreach (Member m in Room.Members) if (m.Online && m.Id != Room.Me) { card.Seen[m.Id] = t; card.Gap.Remove(m.Id); } for (int i = 0; i < had.Length; i++) { int n = League.Count(i); if (n > had[i]) { card.Heard[i] = t; card.Gap.Remove(i); } had[i] = n; }
        }
#if TEST
        /// <summary>For tests: the last time this program was in the room, and saw a member there, was so many days ago; what is given for "looked" is a pause of its own in between.</summary>
        internal void TestGone(int member, double days, double pause) { DateTime t = DateTime.UtcNow.AddDays(-days); card.Seen[member] = t; card.Heard.Remove(member); card.Gap.Remove(member); if (pause > 0) card.Look = DateTime.UtcNow.AddDays(-pause); }
        internal int TestUnseen(int member) { return Unseen(member); }
#endif

        /// <summary>What others want from me, for the season page and the title of the page MANAGERS.</summary>
        public List<string> Wishes()
        {
            List<string> l = new List<string>(); if (League == null || League.MyClub < 0) return l; foreach (Meet c in Calls) l.Add(NameOf(c.Other) + " WANTS TO PLAY " + CallText(c)); foreach (Deal d in League.Deals) if (d.To == League.Me) l.Add(NameOf(d.From) + " OFFERS A TRADE"); foreach (OpenGame g in League.Open) if (AskedByHim(g)) l.Add(NameOf(g.Other) + " ASKS TO SIMULATE " + Title(A.Season, g.Matchup)); string v = Votes(); if (v != "") l.Add(v); return l;
        }
        public static bool AskedByHim(OpenGame g) { return g.Asked == Ask3.Him; } public static bool AskedByMe(OpenGame g) { return g.Asked == Ask3.Me; }
        readonly HashSet<string> noted = new HashSet<string>(); bool first;
        readonly List<Deal> offers = new List<Deal>(); readonly List<OpenGame> questions = new List<OpenGame>();       // mine that had no answer the last time
        public void TakenBack(Deal d) { offers.RemoveAll(delegate(Deal x) { return x.Seq == d.Seq; }); }
        /// <summary>What became of my offers and questions since the last time.</summary>
        List<string> Answers()
        {
            List<string> l = new List<string>(); if (League.MyClub < 0) { offers.Clear(); questions.Clear(); return l; } Season s = League.View;
            foreach (Deal d in offers) if (!League.Deals.Exists(delegate(Deal x) { return x.From == d.From && x.Seq == d.Seq; })) l.Add(s.P(d.Get).TeamCode == s.Lg.Teams[League.MyClub].Code && s.P(d.Give).TeamCode != s.P(d.Get).TeamCode ? NameOf(d.To) + " TAKES YOUR TRADE: " + s.P(d.Get).Last.ToUpperInvariant() + " IS YOURS" : "YOUR OFFER TO " + NameOf(d.To) + " IS OFF: REFUSED OR NOT POSSIBLE ANY MORE");
            foreach (OpenGame g in questions) if (g.Matchup != null && !League.Open.Exists(delegate(OpenGame x) { return x.Key.Code == g.Key.Code && x.Asked != Ask3.No; })) if (League.How(g.Key) == 3) l.Add(NameOf(g.Other) + " AGREES: " + Title(s, g.Matchup) + " IS SIMULATED"); else if (League.Score(g.Key) == null && League.ManagerOf(g.Matchup.Home == League.MyClub ? g.Matchup.Away : g.Matchup.Home) == g.Other) l.Add(NameOf(g.Other) + " WOULD RATHER PLAY " + Title(s, g.Matchup));
            offers.Clear(); questions.Clear(); foreach (Deal d in League.Deals) if (d.From == League.Me) offers.Add(d); foreach (OpenGame g in League.Open) if (AskedByMe(g)) questions.Add(g); return l;
        }
        void News()
        {
            int n = 0; string last = "", moved = Moved(); if (noted.Count > 500) noted.Clear(); foreach (string s in Wishes()) if (noted.Add(s)) { n++; last = s; } List<string> l = Answers(); if (n > 0) l.Add(n == 1 ? last : n + " NEW MESSAGES UNDER MANAGERS"); if (first) l.Clear(); if (moved != "") l.Add(moved); string lost = ""; int votes = 0; for (int i = 0; i < Wire.MaxMembers; i++) if ((League.Lost >> i & 1) != 0) { votes++; lost += (votes > 1 ? ", " : "") + NameOf(i); } if (votes > 0) l.Insert(0, votes == 1 ? "YOUR VOTE ABOUT " + lost + " DID NOT GET THROUGH. YOU CAN SAY IT AGAIN" : "YOUR VOTES DID NOT GET THROUGH. YOU CAN SAY THEM AGAIN: " + lost); League.Lost = 0; if (l.Count > 0) A.Note(string.Join(" / ", l.ToArray())); first = false;
        }
        /// <summary>Somebody wants to go on without a man, or to give his club to the computer, and I have not said anything about it: one line for the page MANAGERS and the news, "" nothing.</summary>
        public string Votes()
        {
            if (League == null || League.MyClub < 0) return ""; int have, need; foreach (Manager m in League.Managers) { if (m.Member == League.Me) continue; if (League.Weekly && League.WithoutOk(m.Member, out have, out need) && have > 0) return Want(have) + "TO CONTINUE WITHOUT " + m.Name + " THIS WEEK" + (need > 1 ? " (" + have + " OF " + need + ")" : ""); if (League.FireOk(m.Member, out have, out need) && have > 0) return Want(have) + "TO GIVE " + m.Name + "'S CLUB TO THE COMPUTER" + (need > 1 ? " (" + have + " OF " + need + ")" : ""); } return "";
        }
        static string Want(int have) { return have + (have == 1 ? " MANAGER WANTS " : " MANAGERS WANT "); }
        int weekWas = -1; readonly HashSet<int> ahead = new HashSet<int>();
        /// <summary>What has changed since the last look in a league that goes on week by week: WEEK 4 BEGINS, BOB HAS ADVANCED. "": nothing.</summary>
        string Moved()
        {
            if (!Wk.Kind(League) || League.MyClub < 0) return ""; string t = "", who = ""; int w = League.Weekly ? League.Week : League.Weeks, n = 0; if (w != weekWas) ahead.Clear(); if (League.Weekly) foreach (Manager m in League.Managers) if (m.Member != League.Me && League.Ready(m.Member) && ahead.Add(m.Member)) { n++; who = m.Name; }
            if (!first && weekWas >= 0 && w > weekWas) { t = !(A.Top is HubScreen) ? League.Weekly ? "WEEK " + (w + 1) + " BEGINS" : "THE POSTSEASON BEGINS" : ""; Flash(); } else if (!first && n > 0) { t = n == 1 ? who + " HAS ADVANCED" : n + " MANAGERS HAVE ADVANCED"; if (!League.Ready(League.Me) && Wk.Missing(League) == 0) t += ": ALL WAIT FOR YOU"; } if (League.Passed(League.Me) && !League.Ready(League.Me) && ahead.Add(League.Me)) t = "THE OTHERS CONTINUE WITHOUT YOU THIS WEEK. ADVANCE IF YOU CAN"; weekWas = w; return t;
        }


        /// <summary>The connection in a few words.</summary>
        public string Line(out uint ink)
        {
            ink = Ink.Dim; if (League == null) return ""; int n = League.Unsent; string wait = n > 0 ? ", " + n + (n == 1 ? " CHANGE WAITING" : " CHANGES WAITING") : ""; if (Room == null) return "OFFLINE" + wait; switch (Room.State) { case RoomState.Online: ink = n > 0 ? Ink.Gold : Ink.Green; return n > 0 ? "SENDING " + n : "SYNCED"; case RoomState.Connecting: if (Now > openedAt + 5) break; ink = Ink.Gold; return "CONNECTING..."; case RoomState.Refused: ink = Ink.Red; return Room.ErrorCode == 1 ? "THE MEETING PLACE DOES NOT KNOW THIS LEAGUE" : Room.Problem; } string why = Room.Problem; return (why.StartsWith("THE RELAY") || why.StartsWith("NO SAFE") || why.StartsWith("THE PROXY") || why.StartsWith("THIS ADDRESS") ? why : "OFFLINE") + wait;
        }

        // ------------------------------------------------------------------ once a picture
        double againAt, troubleAt = -99, failedAt = -99; int fails;
        public void Poll()
        {
#if TEST
            A.PollFriends();
#endif
            try
            {
#if TEST
                if (App.Boom == "Poll") { App.Boom = ""; throw new InvalidOperationException("test"); }
#endif
                Work();
            }
            catch (Exception e) { deriveAt = Now + 5; if (Now > troubleAt + 30) { troubleAt = Now; Trouble(e, "in the background", Playing ? "THE GAME CONTINUES" : League != null ? "YOUR LEAGUE IS SAFE" : ""); } }       // the rest of it goes on, and working out the season is tried again after a while
        }
        /// <summary>Something has failed that should never fail, while a league or an online game is open: it is written down where the program's last words would go, and the player reads that nothing is lost.</summary>
        void Trouble(Exception e, string where, string calm)
        {
#if TEST
            Troubles++; Console.WriteLine("TROUBLE " + where + ": " + e.Message); string f = Path.Combine(A.SaveDir, "error.txt");
#else
            string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.txt");
#endif
            try { File.WriteAllText(f, DateTime.Now + "\r\nMultiplayer, " + where + "\r\n" + e); } catch (IOException) { } catch (UnauthorizedAccessException) { } A.Note("SOMETHING WENT WRONG (SEE ERROR.TXT). " + calm);
        }
#if TEST
        public int Troubles;
#endif
        /// <summary>
        /// A page has failed while a league or an online game is open. The league and the live game are written; then the running game, or else the season page, comes to the front again. When that fails again within seconds: the title page.
        /// False: nothing of ours is open, or not even that has helped; then the program ends as it always did.
        /// </summary>
        public bool Survive(Exception e, Screen s)
        {
            if (League == null && Room == null) return false; fails = Now < failedAt + 5 ? fails + 1 : 0; failedAt = Now; if (fails > 2) return false; unsaved = League != null; Rescue(); Screen to = null;
            if (fails == 0) foreach (Screen q in A.Pages) { LiveScreen l = q as LiveScreen; if (q is HubScreen && to == null || q is PlayScreen && (l == null || !l.Told)) to = q; } Trouble(e, s.GetType().Name, to is PlayScreen ? "THE GAME CONTINUES" : League != null ? "YOUR LEAGUE IS SAFE" : "YOU CAN COME BACK TO THE GAME"); try { if (to != null) A.Down(to); else A.Home(); return true; } catch (Exception) { return false; }
        }
        void Work()
        {
            for (int i = bye.Count - 1; i >= 0; i--) { Farewell f = bye[i]; if (f.Room != null) { f.Room.Poll(); int w; byte[] q; for (int k = 0; k < 50 && f.Room.Receive(out w, out q); k++) f.Table.Hear(w, q, Now); } f.Table.Poll(Now); if (f.Table.Told || !f.Table.Online || Now > f.Until) { if (f.Room != null) f.Room.Dispose(); bye.RemoveAt(i); } }
            if (League != null && League.Connected && (Room == null || Room.State != RoomState.Online)) League.Connected = false; if (Room == null) { if (League != null && unsaved && Now >= saveAt) SaveLeague(); return; } Room.Poll(); int from; byte[] d; for (int i = 0; i < 400 && Room != null && Room.Receive(out from, out d); i++) Hear(from, d); if (Room == null) return;
            if (Table != null) { if (build != null) Table.MyBuild = build; Table.Poll(Now); } if (Room == null) return; for (int i = Calls.Count - 1; i >= 0; i--) { Meet c = Calls[i]; c.Poll(Now); if (c.Phase == Meet.Busy && Quiet) c.Phase = Meet.Ringing; if (c.HisPhase == Meet.Gone || !c.Online) Calls.RemoveAt(i); }
            if (Room.State == RoomState.Refused && Room.ErrorCode == 2 && seat != null && seat.Host && Table != null && !Table.Met && seat.Game == null) { try { File.Delete(SeatFile(seat.Code)); } catch (IOException) { } catch (UnauthorizedAccessException) { } Seat s = new Seat { Code = Wire.NewCode(false), Address = seat.Address, Host = true, Secret = Wire.NewSecret() }; Screen lobby = Lobby; if (lobby != null) { A.Down(lobby); A.Pop(); Sit(s, true); return; } }      // this code is taken: another one
            if (Room.State == RoomState.Refused && Room.ErrorCode == 1 && seat != null && (seat.Host || Table != null && Table.Met) && Now > againAt) { againAt = Now + 5; Room.Open(seat.Host); }      // the PC that keeps the room was started again: the host makes it anew, the guest waits for that
            if (seat != null && Now > seatAt) { seatAt = Now + 600; if (Room.State == RoomState.Online) SaveSeat(); } if (League == null) return;
            if (Follow()) return; if (port == null && Keeps(League) && Room.State == RoomState.Offline && Room.Problem != "" && Now > openedAt + 3) { openedAt = Now; string at = Place(); if (at != "") Room.Move(at); return; }       // the window that kept the rooms has been closed: now this one does
            Watch(); if (!unsaved && !Playing && Entries != written) unsaved = true;
            if (League.Dirty && Now >= deriveAt && !Playing) { bool hold = false; foreach (Screen s in A.Pages) if (s.Keeps) hold = true; if (!hold) Renew(); }
            // in a game nothing is written that can wait: a whole league takes several pictures' time
            if (unsaved && Now >= saveAt && !Playing) SaveLeague(); if (Now >= sayAt) { sayAt = Now + 1; Say(); if (!Playing) Compare(); if (House(League.Address) && !Keeps(League) && Room.State != RoomState.Online) Find(); }
            if (Calls.Count > 0 && Quiet && League.MyClub >= 0) A.Push(new InviteScreen(Calls[0]));
        }
        // ---- do all programs work out the same season? A message of its own: CheckSays, which entries (their numbers), the league's check number
        const byte CheckSays = 32; uint told; int toldTo; double calmAt; ulong finger; readonly Dictionary<int, KeyValuePair<uint, ulong>> theirs = new Dictionary<int, KeyValuePair<uint, ulong>>(); readonly HashSet<int> odd = new HashSet<int>();
        uint Logs { get { uint h = 2166136261; for (int i = 0; i < Wire.MaxMembers; i++) h = unchecked((h ^ (uint)League.Count(i)) * 16777619); return h == 0 ? 1 : h; } }
        /// <summary>Once a second: when everything has been calm for a while, the others are told what this program has worked out from the entries that all of us have. With the same entries and another result somebody has other data or another version.</summary>
        void Compare()
        {
            if (!League.Known || League.Dirty || !Room.Synced || League.Unsent > 0) { calmAt = Now + 2; return; } int who = 0; foreach (Member m in Room.Members) if (m.Online && m.Id != Room.Me) who |= 1 << m.Id; uint logs = Logs; if (who == 0) { toldTo = 0; return; } if (logs == told && (who & ~toldTo) == 0 || Now < calmAt) { toldTo &= who; return; }
            if (logs != told) finger = League.Finger(); told = logs; toldTo = who; byte[] d = new byte[13]; d[0] = CheckSays; BitConverter.GetBytes(logs).CopyTo(d, 1); BitConverter.GetBytes(finger).CopyTo(d, 5); Room.Send(255, d); foreach (int m in new List<int>(theirs.Keys)) Differ(m);
        }
        void Differ(int m) { KeyValuePair<uint, ulong> k; if (!theirs.TryGetValue(m, out k) || k.Key != told) return; if (k.Value == finger) odd.Remove(m); else if (odd.Add(m)) A.Note(NameOf(m) + "'S PROGRAM SHOWS ANOTHER SEASON: YOU NEED THE SAME VERSION"); }
#if TEST
        public int Compared { get { int n = 0; foreach (KeyValuePair<uint, ulong> k in theirs.Values) if (k.Key == told) n++; return n; } } public int AllEntries { get { return Entries; } }
#endif
        /// <summary>His program works out another season than mine from the same results.</summary>
        public bool Odd(int member) { return odd.Contains(member); }

        string said = "";
        /// <summary>What the others read beside my name.</summary>
        void Say() { string t = Live != null ? "PLAYING " + HisName : Table != null ? "AT THE TABLE WITH " + HisName : Playing ? "IN A GAME" : A.Season != null && League.MyClub >= 0 ? "IN THE OFFICE" : ""; if (t.Length > 40) t = t.Substring(0, 40); if (t == said || Room.State != RoomState.Online) return; said = t; Room.Say(t); }
        double lookAt;
        /// <summary>The PC that keeps this league may have got another address since the last time.</summary>
        void Find() { if (Now > lookAt) { lookAt = Now + 6; Lan.Look(); } foreach (Lan.Found f in Lan.Seen()) if (f.Code == League.Code && f.Address != League.Address) { League.Address = f.Address; trial = null; unsaved = true; openedAt = Now; Room.Move(f.Address); return; } }

        /// <summary>A blinking button in the task bar when something waits and the window is not in front.</summary>
        void Flash() { try { if (System.Windows.Forms.Form.ActiveForm == null) FlashWindow(A.Win.Handle, true); } catch (EntryPointNotFoundException) { } } [DllImport("user32.dll")] static extern bool FlashWindow(IntPtr w, bool invert);

        // ------------------------------------------------------------------ the end
        void CloseRoom() { if (Room != null) Room.Dispose(); Room = null; Table = null; Live = null; seat = null; early.Clear(); said = ""; }
        void CloseLeague() { if (League == null) return; Save(); if (Room != null) Room.Poll(); if (unsaved) SaveLeague(); League.Wrote = null; League = null; card = null; theirs.Clear(); Calls.Clear(); bye.RemoveAll(delegate(Farewell f) { return f.Room == null; }); shelfOf = null; shelf = new List<Kept>(); Batch = false; unsaved = false; Free(); CloseRoom(); Idle(); }
        /// <summary>The title page is in front: no league is open and no room.</summary>
        public void CloseAll() { CloseLeague(); CloseRoom(); }
        /// <summary>The window is being closed, or the program has failed: whatever is played now is kept, then the league is written.</summary>
        public void Rescue() { try { if (Live != null && Table != null && !Live.Box.Final) { byte[] d = Live.Snapshot(); if (d != null) Store(Snap(d, Live.FrameNo)); } } catch (Exception) { } try { if (League != null && unsaved) SaveLeague(); } catch (Exception) { } }
        public void Dispose() { CloseAll(); foreach (Farewell f in bye) { f.Table.Poll(Now); if (f.Room != null) f.Room.Dispose(); } bye.Clear(); Room.Flush(1200); StopServer(); }
    }
}

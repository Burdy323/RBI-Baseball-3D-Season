using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace RbiSeason.App
{
    /// <summary>What a release consists of: signed text from the relay. First line the signature (base64), then "RBI-UPDATE 1", "number 20", "date ...", "note ..." and "file sha256 size path".</summary>
    sealed class ReleaseList
    {
        public sealed class Item { public string Hash, Path; public long Size; }
        public int Number; public string Date = ""; public readonly List<string> Notes = new List<string>(); public readonly List<Item> Files = new List<Item>(); public byte[] Raw;
        public const string Exe = "RBI Season.exe";

        /// <summary>Throws when anything about it is not right.</summary>
        public static ReleaseList Read(byte[] raw)
        {
            int k = Array.IndexOf(raw, (byte)'\n'); if (k < 0 || raw.Length > 65536) throw new InvalidDataException("no release"); byte[] body = new byte[raw.Length - k - 1]; Buffer.BlockCopy(raw, k + 1, body, 0, body.Length);
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false; RSAParameters p = new RSAParameters(); p.Modulus = Convert.FromBase64String(UpdateKey.Modulus); p.Exponent = new byte[] { 1, 0, 1 }; rsa.ImportParameters(p);
                if (!rsa.VerifyData(body, "SHA256", Convert.FromBase64String(Encoding.ASCII.GetString(raw, 0, k).Trim()))) throw new InvalidDataException("the signature is wrong");
            }
            string[] l = Encoding.UTF8.GetString(body).Split('\n'); if (l[0] != "RBI-UPDATE 1") throw new InvalidDataException("another kind of release"); ReleaseList r = new ReleaseList(); r.Raw = raw; long all = 0;
            foreach (string s in l)
            {
                if (s.StartsWith("number ")) r.Number = int.Parse(s.Substring(7)); else if (s.StartsWith("date ")) r.Date = s.Substring(5); else if (s.StartsWith("note ")) r.Notes.Add(s.Substring(5));
                else if (s.StartsWith("file ")) { string[] q = s.Split(new char[] { ' ' }, 4); Item i = new Item { Hash = q[1], Size = long.Parse(q[2]), Path = q[3] }; if (!Allowed(i.Path) || i.Hash.Length != 64 || i.Hash.Trim("0123456789abcdef".ToCharArray()) != "") throw new InvalidDataException("a file that does not belong here: " + i.Path); all += i.Size; r.Files.Add(i); }
            }
            if (r.Number < 1 || r.Files.Count == 0 || all > 200 << 20) throw new InvalidDataException("no release"); return r;
        }
        /// <summary>Only the program's own files. Never the cartridge, the saves, the settings or the relay's address.</summary>
        static bool Allowed(string p)
        {
            if (p == Exe || p == "README.txt") return true; string[] q = p.Split('/'); if (q.Length != 2 || q[1].Length < 5 || q[1][0] == '.') return false;
            foreach (char c in q[1]) if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_' || c == '-' || c == '.')) return false;
            return q[0] == "data" ? q[1].ToLowerInvariant() != "relay.txt" && (q[1].EndsWith(".txt") || q[1].EndsWith(".dat")) : q[0] == "logos" && q[1].EndsWith(".png");
        }
        public Item Find(string path) { foreach (Item i in Files) if (i.Path == path) return i; return null; }
    }

    /// <summary>
    /// Looks on the relay for a newer release and fetches the files that are different, on a thread of its own, into the folder "update\new". They are put in place when the program starts the next time (Install), before anything
    /// is open. Nothing here ever stops the game: without a connection, or when something fails, everything stays as it is and is tried again later.
    /// </summary>
    sealed class Updater
    {
        public enum Is { Nothing, Fetching, Ready }
        readonly string root, site, key; readonly object gate = new object(); Is state; ReleaseList found; long got, all; DateTime last = DateTime.MinValue; Thread work;
        /// <summary>A live game is running: it needs the line for itself.</summary>
        public volatile bool Hold;
        public Updater(string root, string relay, string key) { this.root = root; this.key = key; site = UpdateKey.Modulus == "" || relay == "" ? "" : "http" + relay.Substring(2); }
        public Is State { get { lock (gate) return state; } }
        public ReleaseList Found { get { lock (gate) return found; } }
        public int Percent { get { lock (gate) return all == 0 ? 0 : (int)(got * 100 / all); } }

        /// <summary>Looks now, unless it has just looked or is at it.</summary>
        public void Look()
        {
            if (site == "") return; lock (gate) { if (state != Is.Nothing || work != null && work.IsAlive || (DateTime.UtcNow - last).TotalSeconds < 60) return; last = DateTime.UtcNow; }
            work = new Thread(delegate() { try { Fetch(); } catch (Exception) { lock (gate) { state = Is.Nothing; found = null; } } }); work.IsBackground = true; work.Name = "update"; work.Priority = ThreadPriority.BelowNormal; work.Start();
        }
        /// <summary>The program cannot start: gives an update that may repair it the time to arrive.</summary>
        public void Wait(int ms) { Look(); if (work != null) work.Join(ms); }

        HttpWebResponse Ask(string path)
        {
            if (site.StartsWith("https:")) ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            HttpWebRequest q = (HttpWebRequest)WebRequest.Create(site + path); q.Timeout = 15000; q.ReadWriteTimeout = 30000; q.AllowAutoRedirect = false; q.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore); if (key != "") q.Headers["X-Relay-Key"] = key;
            HttpWebResponse a = (HttpWebResponse)q.GetResponse(); if (a.StatusCode != HttpStatusCode.OK) { a.Close(); throw new WebException("status"); } return a;
        }
        void Fetch()
        {
            byte[] raw; using (HttpWebResponse a = Ask("/update")) using (Stream s = a.GetResponseStream()) { MemoryStream m = new MemoryStream(); byte[] b = new byte[8192]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 65536) throw new InvalidDataException(); } raw = m.ToArray(); }
            ReleaseList r = ReleaseList.Read(raw); if (r.Number <= Release.Number) return; string dir = New(root);
            List<ReleaseList.Item> want = Different(root, r), miss = new List<ReleaseList.Item>(); if (want.Count == 0) return; Directory.CreateDirectory(dir); long sum = 0;
            foreach (ReleaseList.Item i in want) if (!Same(Path.Combine(dir, i.Hash), i)) { miss.Add(i); sum += i.Size; }
            lock (gate) { found = r; all = sum; got = 0; state = Is.Fetching; }
            foreach (ReleaseList.Item i in miss)
            {
                string part = Path.Combine(dir, i.Hash + ".part"), whole = Path.Combine(dir, i.Hash); while (Hold) Thread.Sleep(300);
                using (HttpWebResponse a = Ask("/update/" + i.Hash)) using (Stream s = a.GetResponseStream()) using (FileStream f = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] b = new byte[65536]; int n; long sofar = 0; while ((n = s.Read(b, 0, b.Length)) > 0) { sofar += n; if (sofar > i.Size) throw new InvalidDataException(); f.Write(b, 0, n); lock (gate) got += n; while (Hold) Thread.Sleep(300); }
                }
                if (!Same(part, i)) { File.Delete(part); throw new InvalidDataException(); } if (File.Exists(whole)) File.Delete(whole); File.Move(part, whole);
            }
            string t = Path.Combine(dir, "release.part"); File.WriteAllBytes(t, raw); if (File.Exists(Listed(root))) File.Delete(Listed(root)); File.Move(t, Listed(root)); lock (gate) state = Is.Ready;       // the list comes last: with it everything is there
        }

        // ------------------------------------------------------------------ files
        static string Own(string root) { return Path.Combine(root, "update"); } static string New(string root) { return Path.Combine(Own(root), "new"); } static string Listed(string root) { return Path.Combine(New(root), "release.txt"); } static string Installed(string root) { return Path.Combine(Own(root), "installed.txt"); }
        /// <summary>The program may have been given another name.</summary>
        static string Place(string root, string path) { return path == ReleaseList.Exe ? Application.ExecutablePath : Path.Combine(root, path.Replace('/', '\\')); }
        static string Hash(string file) { using (SHA256 h = SHA256.Create()) using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); }
        static bool Same(string file, ReleaseList.Item i) { return File.Exists(file) && new FileInfo(file).Length == i.Size && Hash(file) == i.Hash; }
        /// <summary>The README invites the player to change these.</summary>
        static bool Players(string path) { return path == "data/skins.txt" || path.StartsWith("logos/"); }
        static ReleaseList Before(string root) { try { return File.Exists(Installed(root)) ? ReleaseList.Read(File.ReadAllBytes(Installed(root))) : null; } catch (Exception) { return null; } }
        static List<ReleaseList.Item> Different(string root, ReleaseList r)
        {
            List<ReleaseList.Item> l = new List<ReleaseList.Item>(); ReleaseList old = Before(root);
            foreach (ReleaseList.Item i in r.Files) { string p = Place(root, i.Path); ReleaseList.Item o = old == null ? null : old.Find(i.Path); if (Players(i.Path) && o != null && o.Hash == i.Hash && File.Exists(p)) continue; if (!Same(p, i)) l.Add(i); }       // what the player changed himself stays, as long as the release did not change it too
            return l;
        }

        /// <summary>At the very start of the program: puts a fetched release in place and starts it. True: this program ends. If one file cannot be replaced, all go back to where they were.</summary>
        public static bool Install(string root, string[] args)
        {
            if (root == null || UpdateKey.Modulus == "" || !File.Exists(Listed(root))) return false;
            foreach (string s in args) { int id; if (s.StartsWith("after:") && int.TryParse(s.Substring(6), out id)) try { using (Process p = Process.GetProcessById(id)) p.WaitForExit(15000); } catch (ArgumentException) { } catch (InvalidOperationException) { } }
            List<string[]> moved = new List<string[]>(); string exe = Application.ExecutablePath;
            try
            {
                using (new FileStream(Path.Combine(Own(root), "lock"), FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                {
                    if (!File.Exists(Listed(root))) return false; ReleaseList r; List<ReleaseList.Item> l;
                    try { r = ReleaseList.Read(File.ReadAllBytes(Listed(root))); l = Different(root, r); if (r.Number <= Release.Number || l.Count == 0) throw new InvalidDataException(); foreach (ReleaseList.Item i in l) if (!Same(Path.Combine(New(root), i.Hash), i)) throw new InvalidDataException(); }
                    catch (InvalidDataException) { Clear(New(root)); return false; } catch (FormatException) { Clear(New(root)); return false; }
                    foreach (string d in Directory.GetDirectories(Own(root), "old-*")) Clear(d); string old = Path.Combine(Own(root), "old-" + Release.Number); if (Directory.Exists(old)) old += "-" + DateTime.UtcNow.Ticks; ReleaseList had = Before(root);
                    l.Sort(delegate(ReleaseList.Item a, ReleaseList.Item b) { return (a.Path == ReleaseList.Exe).CompareTo(b.Path == ReleaseList.Exe); });       // the program last
                    try
                    {
                        foreach (ReleaseList.Item i in l)
                        {
                            string to = Place(root, i.Path), away = Path.Combine(old, i.Path.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(to)); Directory.CreateDirectory(Path.GetDirectoryName(away));
                            ReleaseList.Item o = had == null ? null : had.Find(i.Path); if (Players(i.Path) && File.Exists(to) && (o == null || !Same(to, o))) File.Copy(to, to + ".yours", true);
                            bool was = File.Exists(to); if (was) File.Move(to, away); moved.Add(new string[] { to, was ? away : null }); File.Copy(Path.Combine(New(root), i.Hash), to);
                        }
                        File.Copy(Listed(root), Installed(root), true); ProcessStartInfo go = new ProcessStartInfo(exe, "updated"); go.WorkingDirectory = Path.GetDirectoryName(exe); go.UseShellExecute = false; Process.Start(go).Dispose();
                    }
                    catch (Exception)
                    {
                        for (int k = moved.Count - 1; k >= 0; k--) { if (File.Exists(moved[k][0])) File.Delete(moved[k][0]); if (moved[k][1] != null) File.Move(moved[k][1], moved[k][0]); }
                        try { if (had != null) File.WriteAllBytes(Installed(root), had.Raw); else File.Delete(Installed(root)); } catch (IOException) { } throw;
                    }
                    Clear(New(root)); return true;
                }
            }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } catch (System.ComponentModel.Win32Exception) { return false; }       // another window has a file open, or Windows does not let us write here: the old program goes on
        }
        static void Clear(string dir) { try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
}

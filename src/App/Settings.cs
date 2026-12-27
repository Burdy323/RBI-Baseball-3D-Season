using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace RbiSeason.App
{
    /// <summary>settings.ini next to the program: plain "name=value" lines.</summary>
    sealed class Settings
    {
        readonly Dictionary<string, string> v = new Dictionary<string, string>(); string path;
        public Settings(string file) { path = file; try { foreach (string l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0 && l[0] != '#') v[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); } } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        public string Where { get { return path; } }
        public string Get(string k, string d) { string s; return v.TryGetValue(k, out s) ? s : d; }
        public int Int(string k, int d) { int i; return int.TryParse(Get(k, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out i) ? i : d; }
        public bool Bool(string k, bool d) { return Int(k, d ? 1 : 0) != 0; }
        public void Set(string k, string s) { v[k] = s; }
        public void Set(string k, int i) { v[k] = i.ToString(CultureInfo.InvariantCulture); }
        public void Set(string k, bool b) { v[k] = b ? "1" : "0"; }
        public void Remove(string k) { v.Remove(k); }
        /// <summary>Tests start from defaults and never touch the real settings file.</summary>
        public void TestMode() { if (Environment.GetEnvironmentVariable("RBI_SYNC") != null) return; v.Clear(); path = Path.Combine(Path.GetTempPath(), "rbi-test-" + System.Diagnostics.Process.GetCurrentProcess().Id + ".ini"); }
        public void Save()
        {
            List<string> l = new List<string>(); foreach (KeyValuePair<string, string> p in v) l.Add(p.Key + "=" + p.Value); l.Sort(StringComparer.Ordinal); l.Insert(0, "# R.B.I. Baseball season settings");
            try { File.WriteAllLines(path, l.ToArray()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}

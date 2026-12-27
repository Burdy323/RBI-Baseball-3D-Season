using System;
using System.Collections.Generic;
using RbiSeason.Game;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// All ballparks one can play in besides the cartridge's own. A park is found by the code of its club: class RbiSeason.Parks.BAL is its shape (Grounds), RbiSeason.Parks.BALPicture its picture for the console (ParkPicture).
    /// </summary>
    static class Sites
    {
        public const string Auto = "AUTO", Original = "ORIGINAL";
        /// <summary>The clubs whose parks are there, by name of the club.</summary>
        public static readonly string[] Codes = Find();
        static string[] Find()
        {
            List<string> l = new List<string>(); l.Add("BOS"); foreach (string c in "ATL BAL CAL CHA CHN CIN CLE DET HOU KCA LAN MIL MIN MON NYA NYN OAK PHI PIT SDN SEA SFN SLN TEX TOR".Split(' ')) if (Type.GetType("RbiSeason.Parks." + c) != null) l.Add(c); l.Sort(string.CompareOrdinal); return l.ToArray();
        }
        static readonly Dictionary<string, Grounds> built = new Dictionary<string, Grounds>();
        /// <summary>The park of a club; null: there is none, play in the cartridge's own.</summary>
        public static Grounds Of(string club)
        {
            lock (built) { Grounds p; if (built.TryGetValue(club, out p)) return p; if (club == "BOS") p = new FenwayGround(); else { Type t = Type.GetType("RbiSeason.Parks." + club); p = t == null ? null : (Grounds)Activator.CreateInstance(t); } built[club] = p; return p; }
        }
        /// <summary>The console's picture of the park in which this console plays.</summary>
        public static ParkPicture Picture(Machine m, FieldMap ground, CartGame g)
        {
            Grounds p = (Grounds)m.Park; if (p.Code == "BOS") return new FenwayPicture(m, ground, g); return (ParkPicture)Activator.CreateInstance(Type.GetType("RbiSeason.Parks." + p.Code + "Picture"), m, ground, g);
        }
        /// <summary>What the setting BALLPARK means for a game in this club's town.</summary>
        public static Grounds Choose(string setting, string home) { return setting == Original ? null : Of(setting == Auto || Array.IndexOf(Codes, setting) < 0 ? home : setting); }
        /// <summary>The next choice: AUTO, all parks, the cartridge's own.</summary>
        public static string Next(string setting, int d) { int n = Codes.Length + 2, i = setting == Original ? n - 1 : Array.IndexOf(Codes, setting) + 1; i = (i + d + n) % n; return i == 0 ? Auto : i == n - 1 ? Original : Codes[i - 1]; }
    }
}

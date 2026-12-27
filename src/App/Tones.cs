using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// The players' own skin tones in the modern 3D view, from the file skins.txt beside the player data: tone 1 (fair) to 6 (deep brown), player, name. The cartridge has one skin colour for everybody;
    /// tone 1 is exactly that one as our light shows it, the others are steps from there. Who is not in the file, and the umpires, have tone 1.
    /// </summary>
    static class Tones
    {
        public const int Fair = 1, Deep = 6;
        static readonly int[] skin = { 0, 0, 0xE6AB82, 0xC98E66, 0xA36C48, 0x815238, 0x69422F }, hair = { 0, 0x3A2418, 0x2E1C13, 0x21150F, 0x17100D, 0x120D0B, 0x0F0B0A };
        static readonly int first = Body.Blend(Ppu.Rgb[RbiSeason.Game.Uniform.Skin], 0xFFCDA6, .82);
        static Dictionary<string, int> of; static string from; static readonly object gate = new object();

        static Dictionary<string, int> Read(string path)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(); try
            {
                if (File.Exists(path)) foreach (string l in File.ReadAllLines(path, Encoding.UTF8)) { string[] f = l.Split('\t'); int n; if (f.Length > 1 && int.TryParse(f[0], out n) && n >= Fair && n <= Deep) d[f[1].Trim()] = n; }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { } return d;
        }
        /// <summary>The tone of this player (his id in the player data; null: not known).</summary>
        public static int Of(string path, string id) { int n; lock (gate) { if (of == null || from != path) { of = Read(path); from = path; } return id != null && of.TryGetValue(id, out n) ? n : Fair; } }

        /// <summary>base0: the skin of the cartridge as this picture shows it (0xRRGGBB). A step keeps whatever the picture did to it, so all of them fade alike.</summary>
        public static int Skin(int base0, int tone) { if (tone <= Fair || tone > Deep) return base0; int r = 0; for (int i = 0; i < 24; i += 8) r |= Math.Min(255, (int)Math.Round((base0 >> i & 255) * (double)(skin[tone] >> i & 255) / Math.Max(1, first >> i & 255))) << i; return r; }
        /// <summary>Hair and eyebrows: the darker the skin, the nearer to black.</summary>
        public static int Hair(int tone) { return hair[tone < Fair || tone > Deep ? Fair : tone]; }
    }
}

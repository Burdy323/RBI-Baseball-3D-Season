using System;

namespace RbiSeason.App
{
    /// <summary>
    /// Watches how many pictures a second this PC really draws during a game. When it stays below Few, the 3D graphics get lighter step by step: less smoothing, no occlusion, fewer pixels, and at last the classic view.
    /// Nothing is written into the settings, and nothing gets heavier again by itself (it would go up and down); a change of the graphics settings or a new start of the program begins anew.
    /// </summary>
    sealed class Ease
    {
        public const int Few = 27, Last = 5; const double Span = 1.2;
        /// <summary>0 as the settings say; 1 to Last lighter and lighter.</summary>
        public int Level { get; private set; } public bool Classic { get; private set; }
        /// <summary>Pictures a second, 0 as long as it is not known.</summary>
        public int Rate { get; private set; }
        double span, quiet = 1.5; int count; bool keep;
        public int Aa(int wish) { wish = Math.Max(0, Math.Min(3, wish)); return Level == 0 ? wish : Level == 1 ? Math.Min(1, wish) : 0; }
        public int Ao(int wish) { wish = Math.Max(0, Math.Min(3, wish)); return Level == 0 ? wish : Level == 1 ? Math.Min(1, wish) : 0; }
        public float Scale { get { return Level < 2 ? 1 : Level == 2 ? .75f : Level == 3 ? .55f : Level == 4 ? .4f : .3f; } }
        public void Reset() { Level = 0; Classic = keep = false; Settle(1.5); }
        /// <summary>The player has chosen 3D himself: he keeps it, however slow it is.</summary>
        public void Wanted() { if (Classic) { Classic = false; keep = true; } Settle(1); }
        void Settle(double t) { quiet = t; span = 0; count = 0; }
        /// <summary>Once a picture of a running game, with the real time since the last one. True: something has just been made lighter.</summary>
        public bool Picture(double took, bool three, bool may)
        {
            if (took > 1.5) { Settle(1); return false; }       // a halt (a ballpark is loaded, the window was moved), not a slow PC
            if (quiet > 0) { quiet -= took; return false; } span += took; count++; if (span < Span) return false; double rate = count / span; Rate = Math.Max(1, (int)Math.Round(rate)); span = 0; count = 0; if (!three || !may || rate >= Few) return false;
            if (Level < Last) { Level = Math.Min(Last, Level + (rate < 7 ? 3 : rate < 14 ? 2 : 1)); Settle(.4); return true; } if (rate >= 18 || keep) return false; Classic = true; Settle(1); return true;
        }
    }
}

using System;

namespace RbiSeason.App
{
    /// <summary>How many frames of the console are due with this picture.</summary>
    static class Pace
    {
        /// <summary>due: frames not made yet, this picture's time already added. usual: the usual time of a picture, kept by the caller, 0 at the beginning.
        /// On a screen of 60 pictures a second every picture gets exactly one frame, although the console makes 60.1: the little that is left over is forgotten slowly. On every other screen the time is only added up. No time is thrown away because one picture came unevenly.</summary>
        public static int Frames(ref double due, ref double usual, double took)
        {
            usual = usual <= 0 ? took : usual + (took - usual) * .05; if (Math.Abs(usual * 60 - 1) > .04) { int n = Math.Max(0, (int)due); due -= n; return n; }
            int k = Math.Max(0, (int)Math.Floor(due + .5)); due = (due - k) * .97; return k;
        }
    }
}

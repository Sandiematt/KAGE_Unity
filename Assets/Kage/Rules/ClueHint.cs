using System;
using System.Collections.Generic;

namespace Kage.Rules
{
    /// <summary>
    /// The prompt over a clue (SAN-143, GLOSSARY: clue): while Kage walks up to a clue that hasn't been opened, its label shows over it. It
    /// shows from <see cref="Range"/> metres away, never during an encounter (a clue doesn't open then either), and not once the clue is opened.
    /// </summary>
    public static class ClueHint
    {
        /// <summary>How near Kage must be, in metres along the road.</summary>
        public const double Range = 2.6;

        /// <summary>The clue whose prompt shows at <paramref name="kageX"/> (the nearest unopened one in range), or null.</summary>
        public static StretchClue Find(IEnumerable<StretchClue> clues, double kageX, Func<StretchClue, bool> opened, bool inEncounter)
        {
            if (clues == null || inEncounter) return null;
            StretchClue best = null;
            double bestDistance = double.MaxValue;
            foreach (var c in clues)
            {
                if (c == null || (opened != null && opened(c))) continue;
                double d = Math.Abs(c.X - kageX);
                if (d > Range || d >= bestDistance) continue;
                best = c;
                bestDistance = d;
            }
            return best;
        }
    }
}

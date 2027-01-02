namespace Kage.CombatLab
{
    /// <summary>What Corrupted Rem does that is cut together from his own drawings (docs/act4-sprite-moves/corrupted_rem.md, Tools/kage_combat/characters/corrupted_rem_p3.py).</summary>
    public static partial class SpriteSplices
    {
        static partial void OfActFour(Table t)
        {
            t.For("CorruptedRem");
            // The domain: until frame 74 he prays on the body of phase II, and when the dark lets go of him he is the other one.
            t.Clip(RemAbilities.EclipseDomain).Cut(RemAbilities.EclipseDomain + ".dark", 0, 36).Cut(RemAbilities.EclipseDomain, 0, 37);
            TenFalls(t.Clip(RemAbilities.TenfoldBeats), RemAbilities.TenfoldBeats);
        }

        /// <summary>
        /// The ten, 250 frames out of fourteen drawings. In the clip: 0 the left arm is up, 1 and 2 it falls, 3 the right one is up, 4 and 5 it falls, 6 the left one again, 7 as 3, 8 and 9 both rise, 10 and 11 both fall,
        /// 12 and on they have fallen. An arm is down on the exposure of its beat (40, 68, 94, 118, 130, 152, 163, 174, 194 and 228, two frames to an exposure), and the other one waits, up, for the next.
        /// </summary>
        static void TenFalls(SpriteSplice ten, string of)
        {
            int[] beats = { 20, 34, 47, 59, 65, 76, 82, 87, 97, 114 };
            int at = 0;
            void Show(int exposure, int until) { for (; at < until; at++) ten.Cut(of, exposure, exposure); }
            for (int i = 0; i < beats.Length - 1; i++)
            {
                bool left = i % 2 == 0;
                Show(i == 0 ? 0 : left ? 6 : 3, beats[i] - 1);      // it hangs there
                Show(left ? 1 : 4, beats[i]);                       // and falls
                Show(left ? 2 : 5, beats[i] + 2);
            }
            Show(3, beats[^1] - 7);
            Show(8, beats[^1] - 5);
            Show(9, beats[^1] - 1);
            Show(10, beats[^1]);
            Show(11, beats[^1] + 2);
            Show(13, 125);
        }
    }
}
